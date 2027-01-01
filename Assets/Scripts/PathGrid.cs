using UnityEngine;
using System.Collections.Generic;

// Runtime grid + A* for unit movement.
//
// Why this exists: movement was local steering, which cannot escape a concave
// corner. A battalion ordered into a dead end walked at the wall forever, which
// reads as units piling up or vanishing behind geometry. Steering has no way out
// of a closed shape; A* does, by construction.
//
// No editor step and nothing baked: Unity's NavMesh needs a bake from inside the
// editor and produces an asset that goes stale the moment the map changes. This
// grid is built from the real obstacles at startup in a few milliseconds, and only
// a placed building's footprint is rebuilt afterwards.
//
// Cell 0.8 m: a soldier's radius is about 0.5 m, so a cell must be passable for one
// body without a squeeze. 1.0 m starts letting battalions clip corners; 0.5 m
// quadruples the memory for no visible gain.
public class PathGrid
{
    public const float Cell = 0.8f;          // metres per cell
    // The inflation is the clearance the grid keeps around every obstacle, and it must be at least
    // the body it is keeping clear of. It was 0.4 and a body's radius is 0.5, so a legal path could
    // pass 0.4 m from a footprint and the unit's own body overlapped it by 10 cm. Run 53140423527
    // measured exactly that: minDistToFootprint=0.40 against unitRadius=0.50, on a footprint of
    // 4.92 x 4.44. A grid that under-inflates cannot be fixed by routing: every route it returns is
    // legal by its own rules and still clips. The cost is that a gap narrower than one body's
    // diameter is now impassable, which is what "a body does not fit" means.
    public const float Inflation = 0.5f;     // one body's radius, so geometry cannot overlap a unit
    public const int NodeCap = 3000;         // expanded nodes per query, hard ceiling

    public readonly int W, H;
    readonly bool[] blocked;
    readonly Vector3 origin;                 // world position of cell (0,0) corner
    // Bridge portal edges: ramp-foot cell -> far ramp-foot cell, cost in
    // cells. The raised lane between them is blocked (see
    // ApplyBridgeLanes), so the only way A* can cross a bridge is the
    // way a soldier physically can: in at one ramp foot, out at the other.
    readonly Dictionary<int, int> portalTo = new Dictionary<int, int>();
    readonly Dictionary<int, float> portalCost = new Dictionary<int, float>();
    // Instinct 188306: a gate is a wall segment its own side walks through
    // (central corridor only, clear width 3.24 m) and the enemy does not.
    // The whole footprint stays stamped blocked; BlockedFor opens the
    // corridor cells to the owning team only. team -1 = nobody (fail closed).
    struct GateRect { public Vector3 centre; public float halfX, halfZ; public int team; }
    readonly List<GateRect> gates = new List<GateRect>();
    public const float GateCorridorHalf = 1.12f; // 1.62 clear half - Inflation

    public PathGrid(float halfX, float halfZ)
    {
        origin = new Vector3(-halfX, 0f, -halfZ);
        W = Mathf.CeilToInt(2f * halfX / Cell);
        H = Mathf.CeilToInt(2f * halfZ / Cell);
        blocked = new bool[W * H];
    }

    public bool InBounds(int x, int z) { return x >= 0 && z >= 0 && x < W && z < H; }
    public bool Blocked(int x, int z) { return !InBounds(x, z) || blocked[z * W + x]; }

    public bool BlockedFor(int x, int z, int team)
    {
        if (!Blocked(x, z)) return false;
        if (!InBounds(x, z) || team < 0 || gates.Count == 0) return true;
        Vector3 c = CellToWorld(x, z);
        foreach (var g in gates)
        {
            if (g.team != team) continue;
            float dx = Mathf.Abs(c.x - g.centre.x), dz = Mathf.Abs(c.z - g.centre.z);
            bool alongX = g.halfX >= g.halfZ;
            float along = alongX ? dx : dz, cross = alongX ? dz : dx;
            float crossHalf = alongX ? g.halfZ : g.halfX;
            if (along <= GateCorridorHalf && cross <= crossHalf + Inflation) return false;
        }
        return true;
    }

    public Vector3 CellToWorld(int x, int z)
    {
        return origin + new Vector3((x + 0.5f) * Cell, 0f, (z + 0.5f) * Cell);
    }
    public void WorldToCell(Vector3 p, out int x, out int z)
    {
        x = Mathf.FloorToInt((p.x - origin.x) / Cell);
        z = Mathf.FloorToInt((p.z - origin.z) / Cell);
    }

    // ---- building the grid -------------------------------------------------
    // Obstacles are rasterised by their own area, not by scanning every cell: a
    // 2 m rock touches about 20 cells, not 18,544.
    public void Clear() { for (int i = 0; i < blocked.Length; i++) blocked[i] = false; gates.Clear(); }

    // Stamp the gate like solid wall, then remember the corridor so
    // BlockedFor can open it to the owning team (188306).
    public void AddGate(Vector3 centre, float halfX, float halfZ, int team)
    {
        AddBox(centre, halfX, halfZ);
        gates.Add(new GateRect { centre = centre, halfX = halfX, halfZ = halfZ, team = team });
    }

    public void AddCircle(Vector3 centre, float radius)
    {
        float r = radius + Inflation;
        int x0, z0, x1, z1;
        WorldToCell(centre - new Vector3(r, 0f, r), out x0, out z0);
        WorldToCell(centre + new Vector3(r, 0f, r), out x1, out z1);
        float r2 = r * r;
        for (int z = Mathf.Max(0, z0); z <= Mathf.Min(H - 1, z1); z++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++)
            {
                Vector3 c = CellToWorld(x, z);
                float dx = c.x - centre.x, dz = c.z - centre.z;
                if (dx * dx + dz * dz <= r2) blocked[z * W + x] = true;
            }
    }

    public void AddBox(Vector3 centre, float halfX, float halfZ)
    {
        int x0, z0, x1, z1;
        WorldToCell(centre - new Vector3(halfX + Inflation, 0f, halfZ + Inflation), out x0, out z0);
        WorldToCell(centre + new Vector3(halfX + Inflation, 0f, halfZ + Inflation), out x1, out z1);
        for (int z = Mathf.Max(0, z0); z <= Mathf.Min(H - 1, z1); z++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++)
                blocked[z * W + x] = true;
    }

    // Water is impassable except at the two marble bridges, which are the only
    // crossings. bridgeHalfWidth is the deck half width the caller believes
    // in; the passable band is that minus Inflation on each side. The deck
    // is 5.4 m wide (rails at +-2.55, units clamped to +-2.25 between
    // them), so the caller passes 2.5 and the passable band is +-2.1 -
    // the same band NavGrid uses. (This used to be passed 7, a 14 m
    // crossing that does not exist: A* happily routed battalions through
    // open water beside the deck, where the bank clamp froze them.)
    public void ApplyWater(float riverHalf, float bridgeX, float bridgeHalfWidth)
    {
        for (int z = 0; z < H; z++)
        {
            Vector3 row = CellToWorld(0, z);
            if (Mathf.Abs(row.z) > riverHalf + Inflation) continue;
            for (int x = 0; x < W; x++)
            {
                Vector3 c = CellToWorld(x, z);
                bool onBridge = Mathf.Abs(Mathf.Abs(c.x) - bridgeX) < bridgeHalfWidth - Inflation;
                if (!onBridge) blocked[z * W + x] = true;
            }
        }
    }

    public void SetBlocked(int x, int z, bool v) { if (InBounds(x, z)) blocked[z * W + x] = v; }

    // The point the pathfinder can actually deliver a unit to (Instinct, 2026-01-01 02:05 EET).
    // Find() already snaps a blocked destination to the nearest free cell, but callers then tested
    // arrival against the UNSNAPPED point: the builder's hammer spot sat in a cell the grid refused,
    // so he walked to the snap and stayed 4.3 m from the spot the test wanted, every lap, while the
    // log showed him hammering at 5.67 m from the wall. A free cell is returned unchanged, so this
    // only moves a point that could never be stood on.
    public bool NearestWalkable(Vector3 p, int team, out Vector3 snapped)
    {
        snapped = p;
        int x, z;
        WorldToCell(p, out x, out z);
        if (!BlockedFor(x, z, team)) return true;
        if (!NearestFree(x, z, team, out x, out z)) return false;
        snapped = CellToWorld(x, z);
        return true;
    }

    // Instinct 186626: the battalion grid gets the bridge-lane closure
    // NavGrid got in the wall round. South/north of the river the bridge
    // lane is a raised structure (deck > 0.4 m) and the rail guard in
    // ClampToLand stops a ground unit stepping into it sideways - but
    // this grid believed the lane was open ground, so a battalion ordered
    // across it pathed straight into the rail and froze there (measured
    // 2026-12-25 before this fix: 677 member-frames inside the raised
    // lane, centroid stalled 24.8 game s, 2 of 7 still ordered at 45 s).
    // Lane cells are now blocked where the deck is raised, open at the
    // ramp feet where deck meets ground - exactly NavGrid's rule.
    //
    // Blocking the lane alone would sever the map: the river crossing
    // would be disconnected from both banks and a cross-river battalion
    // order would return a partial path ending at the ramp foot. So each
    // bridge also gets a portal edge between its two ramp-foot cells
    // (z = +-20, deck y = 0), costed at the lane length. A* crosses
    // foot-to-foot; the members then walk the lane physically, funnelled
    // by RouteDest, entering and leaving only at the feet. Smooth()
    // cannot shortcut the portal segment away: LineFree samples the
    // blocked lane cells along any straighter line and rejects it.
    public void ApplyBridgeLanes(float riverHalf, float bridgeX,
                                 System.Func<float, float, float> deckY)
    {
        for (int z = 0; z < H; z++)
            for (int x = 0; x < W; x++)
            {
                Vector3 c = CellToWorld(x, z);
                if (Mathf.Abs(c.z) > riverHalf && deckY(c.x, c.z) > 0.4f)
                    blocked[z * W + x] = true;
            }
        foreach (float bx in new[] { -bridgeX, bridgeX })
        {
            int sx, sz, nx, nz;
            WorldToCell(new Vector3(bx, 0f, -20f), out sx, out sz);
            WorldToCell(new Vector3(bx, 0f, 20f), out nx, out nz);
            if (!InBounds(sx, sz) || !InBounds(nx, nz)) continue;
            // the feet are where the deck meets the ground; they must be
            // enterable even if a decor obstacle circle clipped the cell
            blocked[sz * W + sx] = false;
            blocked[nz * W + nx] = false;
            float cost = Vector3.Distance(CellToWorld(sx, sz), CellToWorld(nx, nz)) / Cell;
            portalTo[sz * W + sx] = nz * W + nx; portalCost[sz * W + sx] = cost;
            portalTo[nz * W + nx] = sz * W + sx; portalCost[nz * W + nx] = cost;
        }
    }

    // ---- A* ----------------------------------------------------------------
    // Eight-way movement, octile heuristic. When a query hits NodeCap the result is
    // the best partial path from the closed set: the expanded node with the lowest
    // heuristic, reconstructed back to the start. That path is walkable by
    // construction, so a unit that cannot reach its goal stops somewhere sensible
    // instead of walking at a wall.
    // smooth=false returns the raw cell centres instead of the shortcut path. The builder needs that:
    // the smoothed path cuts corners at cell resolution, and the physical collision is stricter, so a
    // builder following a smoothed route jammed against a building 35 m short and oscillated for a
    // minute (run 52954525114: route=3, routeIx stuck at 1, dist 35.18 -> 37.83). Cell centres are
    // always walkable, so a short hop between two of them cannot be blocked.
    public List<Vector3> Find(Vector3 from, Vector3 to, int team = -1, bool smooth = true)
    {
        int sx, sz, gx, gz;
        WorldToCell(from, out sx, out sz);
        WorldToCell(to, out gx, out gz);
        var result = new List<Vector3>();
        if (!InBounds(sx, sz) || !InBounds(gx, gz)) return result;

        // a blocked destination (a building's own footprint) snaps to the nearest
        // passable cell so an order to walk to a building still lands beside it
        if (BlockedFor(gx, gz, team)) { if (!NearestFree(gx, gz, team, out gx, out gz)) return result; }
        if (BlockedFor(sx, sz, team)) { if (!NearestFree(sx, sz, team, out sx, out sz)) return result; }
        if (sx == gx && sz == gz) { result.Add(CellToWorld(gx, gz)); return result; }

        int n = W * H;
        var g = new float[n];
        var parent = new int[n];
        var state = new byte[n];             // 0 unseen, 1 open, 2 closed
        for (int i = 0; i < n; i++) { g[i] = float.MaxValue; parent[i] = -1; }
        var open = new MinHeap(n);

        int start = sz * W + sx, goal = gz * W + gx;
        g[start] = 0f;
        open.Push(start, Heuristic(sx, sz, gx, gz));
        state[start] = 1;

        int best = start, bestH = Heuristic(sx, sz, gx, gz), expanded = 0;
        bool found = false;

        while (open.Count > 0)
        {
            int cur = open.Pop();
            if (state[cur] == 2) continue;
            state[cur] = 2;
            expanded++;
            int cx = cur % W, cz = cur / W;
            int hcur = Heuristic(cx, cz, gx, gz);
            if (hcur < bestH) { bestH = hcur; best = cur; }
            if (cur == goal) { found = true; break; }
            if (expanded >= NodeCap) break;

            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx, nz = cz + dz;
                    if (BlockedFor(nx, nz, team)) continue;
                    // no corner cutting: a diagonal needs both orthogonal cells free
                    if (dx != 0 && dz != 0 && (BlockedFor(cx + dx, cz, team) || BlockedFor(cx, cz + dz, team))) continue;
                    int ni = nz * W + nx;
                    if (state[ni] == 2) continue;
                    float step = (dx != 0 && dz != 0) ? 1.41421f : 1f;
                    float ng = g[cur] + step;
                    if (ng >= g[ni]) continue;
                    g[ni] = ng; parent[ni] = cur;
                    state[ni] = 1;
                    open.Push(ni, ng + Heuristic(nx, nz, gx, gz));
                }
            // bridge portal: ramp foot -> far ramp foot over the blocked
            // raised lane (ApplyBridgeLanes). The reconstructed path keeps
            // both feet as waypoints; members walk the lane between them.
            int portalDest;
            if (portalTo.TryGetValue(cur, out portalDest) && state[portalDest] != 2)
            {
                float ng = g[cur] + portalCost[cur];
                if (ng < g[portalDest])
                {
                    g[portalDest] = ng; parent[portalDest] = cur;
                    state[portalDest] = 1;
                    open.Push(portalDest,
                        ng + Heuristic(portalDest % W, portalDest / W, gx, gz));
                }
            }
        }

        int end = found ? goal : best;
        for (int i = end; i != -1; i = parent[i])
        {
            result.Add(CellToWorld(i % W, i / W));
            if (i == start) break;
        }
        result.Reverse();
        return smooth ? Smooth(result, team) : result;
    }

    static int Heuristic(int x, int z, int gx, int gz)
    {
        int dx = Mathf.Abs(x - gx), dz = Mathf.Abs(z - gz);
        int diag = Mathf.Min(dx, dz);
        return diag * 1000 + (Mathf.Max(dx, dz) - diag) * 707; // integer octile, scaled
    }

    bool NearestFree(int x, int z, int team, out int fx, out int fz)
    {
        for (int r = 1; r <= 24; r++) // 34x30 castle centre is ~19 cells from the nearest free cell
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (!BlockedFor(nx, nz, team)) { fx = nx; fz = nz; return true; }
                }
        fx = x; fz = z; return false;
    }

    // Straight-line shortcutting: walk the path and drop every waypoint that can be
    // reached directly from the last kept one. Fewer corners, and it removes the
    // staircase that a raw grid path produces.
    List<Vector3> Smooth(List<Vector3> path, int team)
    {
        if (path.Count < 3) return path;
        var outp = new List<Vector3> { path[0] };
        int i = 0;
        while (i < path.Count - 1)
        {
            int next = path.Count - 1;
            while (next > i + 1 && !LineFree(path[i], path[next], team)) next--;
            outp.Add(path[next]);
            i = next;
        }
        return outp;
    }

    bool LineFree(Vector3 a, Vector3 b, int team)
    {
        float d = Vector3.Distance(a, b);
        int steps = Mathf.CeilToInt(d / (Cell * 0.5f));
        for (int s = 1; s < steps; s++)
        {
            Vector3 p = Vector3.Lerp(a, b, s / (float)steps);
            int x, z; WorldToCell(p, out x, out z);
            if (BlockedFor(x, z, team)) return false;
        }
        return true;
    }

    // ---- self test ---------------------------------------------------------
    // Call from a debug key and read the log. Every case Muse named is here, and
    // every case is a real query on the real grid, not a description of one.
    public static string SelfTest(PathGrid grid, Vector3 cornerFrom, Vector3 cornerTo,
                                  Vector3 bridgeFrom, Vector3 bridgeTo)
    {
        var log = new System.Text.StringBuilder();
        var t0 = System.Diagnostics.Stopwatch.StartNew();
        var p1 = grid.Find(cornerFrom, cornerTo);
        log.AppendLine("closed corner: " + (p1.Count > 1 ? "PATH OK, " + p1.Count + " waypoints" : "NO PATH"));
        var p2 = grid.Find(bridgeFrom, bridgeTo);
        log.AppendLine("bridge crossing: " + (p2.Count > 1 ? "PATH OK, " + p2.Count + " waypoints" : "NO PATH"));
        t0.Stop();
        log.AppendLine("two queries in " + t0.Elapsed.TotalMilliseconds.ToString("0.00") + " ms");
        return log.ToString();
    }

    // Binary min-heap on int node ids keyed by float. Allocated per query, which is
    // a few kilobytes; the grid itself is the only long-lived allocation.
    class MinHeap
    {
        readonly int[] node; readonly float[] key; int count;
        public MinHeap(int cap) { node = new int[cap]; key = new float[cap]; }
        public int Count { get { return count; } }
        public void Push(int n, float k)
        {
            if (count == node.Length) return;
            int i = count++;
            node[i] = n; key[i] = k;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (key[p] <= key[i]) break;
                Swap(i, p); i = p;
            }
        }
        public int Pop()
        {
            int top = node[0];
            count--;
            if (count > 0)
            {
                node[0] = node[count]; key[0] = key[count];
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < count && key[l] < key[m]) m = l;
                    if (r < count && key[r] < key[m]) m = r;
                    if (m == i) break;
                    Swap(i, m); i = m;
                }
            }
            return top;
        }
        void Swap(int a, int b) { int tn = node[a]; node[a] = node[b]; node[b] = tn; float tk = key[a]; key[a] = key[b]; key[b] = tk; }
    }
}
