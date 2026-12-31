using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkPerfAudit / -tkPerfMatch / -tkPerfFrames (2026-12-25, Instinct
// 186470/186472/186474/186477): performance audit driver. Full plan both
// factions (same 36 placements as TKArcherFix), renderer/draw-call/frame
// numbers, per-type tables, material dump, black-mass identification.
// -tkPerfMatch: full-plan accelerated match, unbounded player auto-train
// (the shape that OOM-killed at entities=517), frequent entity logging.
// -tkPerfFrames: audit + proof frames + regression checks.
// Perf-cap fields (2026-12-25, Instinct 186835/186836): after the
// supply-cap fix TryTrain is refused at cap, so every FRAME/MATCH/
// MATCH-RESULT line prints alive (SupplyUsed, living units) +
// committed (SupplyCommitted) + cap per team and the harness's own
// team-0 TryTrain accepted/refused counts beside the timing. A
// [PERF]|FULLFIELD| line verifies peak alive0 == cap0; without that
// the match number is not full-field evidence. No SpawnBattalion
// bypass: the army is whatever the gate admits.
// Frame-cost-at-cap (2026-12-25, Instinct 186846/186847): the FRAME
// section's avgMs was measured at alive0=10 (buildings + starting
// units), so RunMatch now records real frame time inside the match
// loop itself. CapMonitor already samples SupplyUsed(0) every frame;
// it also records that frame's realtime dt, bucketed by alive0 == 140
// exactly (literal, = cap0 in this tree). Each MATCH line carries the
// interval since the previous MATCH line (all frames + the 140
// bucket: n/avg/p95); a final [PERF]|FRAME140| line carries the
// cumulative bucket. Note speedMul=60: per-frame sim step is 60x, so
// this is accelerated-match frame cost, not normal-speed frame cost.
// Speed-1 baseline (2026-12-25 night, Adam asked why tomorrow):
// -tkPerfMatch1 = same RunMatch shape/bucket at speedMul=1, early stop
// once the alive0==140 bucket holds 400 frames, waited cap 900s.
// Bucket frames also track alive1 min/max (extra SupplyUsed(1) scan
// only on bucket frames). Battle.cs/TKUnitChecks.cs untouched.
// Inert without its arg. No APK, sends nothing.
public class TKPerfAudit : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkPerfAudit" || a == "-tkPerfMatch" || a == "-tkPerfMatch1" || a == "-tkPerfFrames")
            {
                var go = new GameObject("TKPerfAudit");
                DontDestroyOnLoad(go);
                go.AddComponent<TKPerfAudit>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }
    static string C(Color c) { return c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3"); }
    static bool HasArg(string s)
    {
        foreach (var a in System.Environment.GetCommandLineArgs()) if (a == s) return true;
        return false;
    }

    // team-0 harness TryTrain counters (RunMatch only; FRAME makes no
    // TryTrain calls, so both stay 0 there and are printed as 0)
    int trainAccepted = 0, trainRefused = 0;
    // per-frame peaks for team 0 during RunMatch (CapMonitor)
    int peakAlive0 = 0, peakCommitted0 = 0;
    bool capMonitorOn = false;

    // frame times (ms, realtime dt between CapMonitor iterations =
    // one rendered frame) during RunMatch: cumulative all-frames and
    // alive0==140-exactly bucket, plus per-MATCH-line interval copies
    // (cleared after each MATCH line prints)
    const int FrameBucketAlive = 140;
    readonly List<float> frameAllMs = new List<float>();
    readonly List<float> frame140Ms = new List<float>();
    readonly List<float> intervalAllMs = new List<float>();
    readonly List<float> interval140Ms = new List<float>();
    int bucketAlive1Min = -1, bucketAlive1Max = -1;

    // "|<prefix>N=..|<prefix>AvgMs=..|<prefix>P95Ms=.." (+P50/Max when
    // full); empty bucket prints N=0 and -1.000, never a fake 0.000.
    // p95 index matches the FRAME section: min(n-1, (int)(n*0.95))
    string FrameStats(string prefix, List<float> ms, bool full)
    {
        if (ms.Count == 0)
            return "|" + prefix + "N=0|" + prefix + "AvgMs=-1.000"
                + (full ? "|" + prefix + "P50Ms=-1.000" : "")
                + "|" + prefix + "P95Ms=-1.000"
                + (full ? "|" + prefix + "MaxMs=-1.000" : "");
        var sorted = new List<float>(ms);
        sorted.Sort();
        float sum = 0; foreach (var v in sorted) sum += v;
        string s = "|" + prefix + "N=" + sorted.Count
            + "|" + prefix + "AvgMs=" + F(sum / sorted.Count);
        if (full) s += "|" + prefix + "P50Ms=" + F(sorted[sorted.Count / 2]);
        s += "|" + prefix + "P95Ms="
            + F(sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * 0.95f))]);
        if (full) s += "|" + prefix + "MaxMs=" + F(sorted[sorted.Count - 1]);
        return s;
    }

    // alive = SupplyUsed (living units, deer excluded, buildings not
    // counted); committed = SupplyCommitted (alive + queued heads)
    string CapFields(GameBootstrap game)
    {
        return "|alive0=" + game.battle.SupplyUsed(0)
            + "|alive1=" + game.battle.SupplyUsed(1)
            + "|committed0=" + game.battle.SupplyCommitted(0)
            + "|committed1=" + game.battle.SupplyCommitted(1)
            + "|cap0=" + game.battle.SupplyCap(0)
            + "|cap1=" + game.battle.SupplyCap(1)
            + "|trainAccepted=" + trainAccepted
            + "|trainRefused=" + trainRefused;
    }

    IEnumerator CapMonitor(GameBootstrap game)
    {
        float prevFrame = -1f;
        while (capMonitorOn)
        {
            int a = game.battle.SupplyUsed(0);
            // frame time of the frame that just ran, bucketed by the
            // alive0 sampled at its end (same sample as the peak
            // tracking below; no extra entity scan for the timing)
            float nowFrame = Time.realtimeSinceStartup;
            if (prevFrame >= 0f)
            {
                float ms = (nowFrame - prevFrame) * 1000f;
                frameAllMs.Add(ms);
                intervalAllMs.Add(ms);
                if (a == FrameBucketAlive)
                {
                    frame140Ms.Add(ms);
                    interval140Ms.Add(ms);
                    int a1 = game.battle.SupplyUsed(1);
                    if (bucketAlive1Min < 0 || a1 < bucketAlive1Min) bucketAlive1Min = a1;
                    if (a1 > bucketAlive1Max) bucketAlive1Max = a1;
                }
            }
            prevFrame = nowFrame;
            if (a > peakAlive0)
            {
                peakAlive0 = a;
                // a peak over cap can only come from a direct spawn
                // that bypasses TryTrain (medic/hunter respawn etc.);
                // census the kinds so the extra head is identified,
                // not guessed
                int cap = game.battle.SupplyCap(0);
                if (a > cap)
                {
                    var kinds = new Dictionary<string, int>();
                    foreach (var e in game.battle.entities)
                    {
                        if (e.team != 0 || !e.isUnit || !e.Alive || e.kind == "deer") continue;
                        int n; kinds.TryGetValue(e.kind, out n); kinds[e.kind] = n + 1;
                    }
                    var parts = new List<string>();
                    foreach (var kv in kinds) parts.Add(kv.Key + "=" + kv.Value);
                    parts.Sort();
                    Debug.Log("[PERF]|PEAK-OVER-CAP|alive0=" + a + "|cap0=" + cap
                        + "|committed0=" + game.battle.SupplyCommitted(0)
                        + "|kinds=" + string.Join(",", parts.ToArray()));
                }
            }
            int c = game.battle.SupplyCommitted(0);
            if (c > peakCommitted0) peakCommitted0 = c;
            yield return null;
        }
    }

    Entity Place(GameBootstrap game, int team, string kind, Vector3 pos, ref int legalCount)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        if (legal) legalCount++;
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[PERF]|PLACE|team=" + team + "|kind=" + kind + "|canBuildAt=" + legal + "|placed=" + (e != null));
        if (e != null) e.constructT = 0;
        return e;
    }

    void Shot(GameBootstrap game, string name, Vector3 pos, Vector3 look, Vector3 up)
    {
        try
        {
            var cam = game.Cam;
            cam.transform.position = pos;
            cam.transform.LookAt(look, up);
            var rt = new RenderTexture(2048, 932, 24);
            float prevAspect = cam.aspect;
            cam.aspect = 2048f / 932f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(2048, 932, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 2048, 932), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = prevAspect;
            string dir = Path.Combine(Application.dataPath, "../../screenshots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
            Destroy(tex); Destroy(rt);
            Debug.Log("[PERF] SHOT " + name);
        }
        catch (System.Exception ex) { Debug.Log("[PERF] SHOT-FAIL " + name + " " + ex.Message); }
    }

    // renderer stats for a root: total/enabled renderers, submesh slots,
    // triangles (enabled only), unique materials, skinned count
    static void Stats(GameObject root, out int total, out int enabled, out int submeshes,
                      out long tris, out int mats, out int skinned)
    {
        total = 0; enabled = 0; submeshes = 0; tris = 0; skinned = 0;
        var matSet = new HashSet<Material>();
        if (root != null)
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                total++;
                if (r is SkinnedMeshRenderer) skinned++;
                bool on = r.enabled && r.gameObject.activeInHierarchy;
                if (!on) continue;
                enabled++;
                var sm = r.sharedMaterials;
                submeshes += sm.Length;
                foreach (var m in sm) if (m != null) matSet.Add(m);
                Mesh mesh = null;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null) mesh = mf.sharedMesh;
                var smr = r as SkinnedMeshRenderer;
                if (smr != null) mesh = smr.sharedMesh;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        tris += (long)mesh.GetIndexCount(i) / 3;
            }
        mats = matSet.Count;
    }

    static string UnityStatsDump()
    {
        // editor-only stats via reflection (driver is a runtime script)
        try
        {
            var t = System.Type.GetType("UnityEditor.UnityStats, UnityEditor");
            if (t == null) return "UnityStats-unavailable";
            var parts = new List<string>();
            foreach (var name in new[] { "drawCalls", "batches", "setPassCalls", "triangles",
                                         "vertices", "shadowCasters", "visibleSkinnedMeshes",
                                         "visibleAnimations", "usedTextureMemorySize",
                                         "renderTextureCount", "renderTextureBytes" })
            {
                var p = t.GetProperty(name, System.Reflection.BindingFlags.Public |
                                              System.Reflection.BindingFlags.Static);
                if (p != null) parts.Add(name + "=" + p.GetValue(null, null));
            }
            return string.Join(" ", parts.ToArray());
        }
        catch (System.Exception ex) { return "UnityStats-error:" + ex.Message; }
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[PERF] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;
        Debug.Log("[PERF] BEGIN graphicsDevice=" + SystemInfo.graphicsDeviceName
            + " deviceType=" + SystemInfo.graphicsDeviceType
            + " screen=" + Screen.width + "x" + Screen.height
            + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()]);

        float bs = BattleManager.BaseShift;
        var plan = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("FIRST", -27f, 21f + bs),
            System.Tuple.Create("archery", -10f, 21f + bs),
            System.Tuple.Create("hunterhut", 39f, 51f + bs),
            System.Tuple.Create("sawmill", -41f, 36f + bs),
            System.Tuple.Create("forge", 41f, 36f + bs),
            System.Tuple.Create("elixirstore", -41f, 51f + bs),
            System.Tuple.Create("elixirmine", -41f, 65f + bs),
            System.Tuple.Create("knighthall", 11f, 21f + bs),
            System.Tuple.Create("archertower", -25f, 31f + bs),
            System.Tuple.Create("archertower", 25f, 31f + bs),
            System.Tuple.Create("farm", -38f, 12f + bs),
            System.Tuple.Create("hospital", 32f, 18f + bs),
            System.Tuple.Create("archertower", -46f, 14f + bs),
            System.Tuple.Create("archertower", 46f, 14f + bs),
            System.Tuple.Create("port", 14f, BattleManager.RiverHalf + 2.8f),
            System.Tuple.Create("dragonroost", 0f, 9f + bs),
        };
        int legal = 0;
        Entity towerL = null, wallL = null, waterL = null, forgeL = null, knightL = null;
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
            {
                var e = Place(game, team, step.Item1 == "FIRST" ? first : step.Item1,
                              new Vector3(step.Item2, 0, s * step.Item3), ref legal);
                if (team == 0 && step.Item1 == "archertower" && step.Item2 == -25f) towerL = e;
                if (team == 0 && step.Item1 == "forge") forgeL = e;
                if (team == 0 && step.Item1 == "knighthall") knightL = e;
            }
            var w = Place(game, team, "waterworks", new Vector3(24f, 0, s * 74f), ref legal);
            var wl = Place(game, team, "wall", new Vector3(36f, 0, s * 18f), ref legal);
            if (team == 0) { waterL = w; wallL = wl; }
            yield return null;
        }
        for (int i = 0; i < 5; i++) yield return null;
        Debug.Log("[PERF]|PLAN|legal=" + legal + "/36|entities=" + game.battle.entities.Count);

        if (HasArg("-tkPerfMatch") || HasArg("-tkPerfMatch1"))
        {
            yield return StartCoroutine(RunMatch(game, HasArg("-tkPerfMatch1") ? 1f : 60f));
            Finish();
            yield break;
        }

        // ---- per-building-type renderer table ----
        var seen = new HashSet<string>();
        long bldTris = 0; int bldRend = 0, bldSub = 0, bldCount = 0;
        foreach (var e in game.battle.entities)
        {
            if (e.isUnit) continue;
            int t, en, sub, mats, sk; long tris;
            Stats(e.gameObject, out t, out en, out sub, out tris, out mats, out sk);
            int mt, men, msub, mmats, msk; long mtris;
            Stats(e.model, out mt, out men, out msub, out mtris, out mmats, out msk);
            bldRend += en; bldSub += sub; bldTris += tris; bldCount++;
            string key = e.kind + "|" + e.civ;
            if (seen.Contains(key)) continue;
            seen.Add(key);
            Debug.Log("[PERF]|BLDG|kind=" + e.kind + "|civ=" + e.civ + "|team=" + e.team
                + "|entityRenderers=" + en + "/" + t + "|entitySubmeshes=" + sub
                + "|modelRenderers=" + men + "/" + mt + "|modelSubmeshes=" + msub
                + "|uniqueMats=" + mats + "|skinned=" + sk + "|tris=" + tris);
        }
        Debug.Log("[PERF]|BLDG-TOTAL|buildings=" + bldCount + "|enabledRenderers=" + bldRend
            + "|submeshes=" + bldSub + "|tris=" + bldTris);

        // ---- whole-scene totals + decor breakdown ----
        {
            int t, en, sub, mats, sk; long tris;
            Stats(game.gameObject.scene.GetRootGameObjects().Length > 0 ? null : null,
                  out t, out en, out sub, out tris, out mats, out sk); // placeholder zero
            int allT = 0, allEn = 0, allSub = 0, allSk = 0; long allTris = 0;
            var allMats = new HashSet<Material>();
            var byName = new Dictionary<string, int>();
            foreach (var root in game.gameObject.scene.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    allT++;
                    if (!(r.enabled && r.gameObject.activeInHierarchy)) continue;
                    allEn++;
                    allSub += r.sharedMaterials.Length;
                    foreach (var m in r.sharedMaterials) if (m != null) allMats.Add(m);
                    if (r is SkinnedMeshRenderer) allSk++;
                    string nm = r.gameObject.name;
                    int c; byName.TryGetValue(nm, out c); byName[nm] = c + 1;
                }
            }
            Debug.Log("[PERF]|SCENE|renderersEnabled=" + allEn + "/" + allT
                + "|submeshes=" + allSub + "|uniqueMats=" + allMats.Count + "|skinned=" + allSk);
            var top = new List<KeyValuePair<string, int>>(byName);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < Mathf.Min(28, top.Count); i++)
                Debug.Log("[PERF]|SCENE-NAME|" + top[i].Key + "=" + top[i].Value);
        }

        // ---- frame time + draw calls, full plan, battle running ----
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        var cam = game.Cam;
        cam.transform.position = new Vector3(58, 30, -28);
        cam.transform.LookAt(new Vector3(8, 0, -66), Vector3.up);
        game.battle.speedMul = 1f;
        game.battle.running = true;
        for (int i = 0; i < 90; i++) yield return null; // warmup
        var times = new List<float>();
        string statsSample = "";
        float prev = Time.realtimeSinceStartup;
        for (int i = 0; i < 300; i++)
        {
            yield return null;
            float now = Time.realtimeSinceStartup;
            times.Add((now - prev) * 1000f);
            prev = now;
            if (i == 150) statsSample = UnityStatsDump();
        }
        game.battle.running = false;
        times.Sort();
        float sum = 0; foreach (var v in times) sum += v;
        float avg = sum / times.Count;
        float p50 = times[times.Count / 2];
        float p95 = times[Mathf.Min(times.Count - 1, (int)(times.Count * 0.95f))];
        float max = times[times.Count - 1];
        int entAlive = 0, entDead = 0;
        foreach (var e in game.battle.entities) { if (e.Alive) entAlive++; else entDead++; }
        Debug.Log("[PERF]|FRAME|frames=" + times.Count + "|avgMs=" + F(avg) + "|p50Ms=" + F(p50)
            + "|p95Ms=" + F(p95) + "|maxMs=" + F(max) + "|avgFps=" + F(1000f / avg)
            + "|entities=" + game.battle.entities.Count + "|alive=" + entAlive + "|dead=" + entDead
            + CapFields(game));
        Debug.Log("[PERF]|DRAW|" + statsSample);
        Debug.Log("[PERF]|DRAW2|" + UnityStatsDump());
        {
            // UnityStats reads 0 in batchmode (no Game view stats); estimate
            // draw calls as frustum-visible enabled submeshes from this camera.
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int visR = 0, visSub = 0, shadowSub = 0, totalEn = 0;
            foreach (var root in game.gameObject.scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    totalEn++;
                    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                        shadowSub += r.sharedMaterials.Length;
                    if (GeometryUtility.TestPlanesAABB(planes, r.bounds))
                    { visR++; visSub += r.sharedMaterials.Length; }
                }
            Debug.Log("[PERF]|DRAW-EST|cameraVisibleRenderers=" + visR
                + "|cameraVisibleSubmeshes=" + visSub
                + "|shadowCasterSubmeshesAll=" + shadowSub
                + "|enabledRenderersAll=" + totalEn);
        }

        // ---- per-unit-type renderer table (spawn, measure, remove) ----
        for (int civ = 0; civ < 2; civ++)
        {
            foreach (var def in UnitDef.DefsFor(civ))
            {
                var e = game.battle.SpawnUnit(civ, def, new Vector3(-55f + civ * 4f, 0, civ == 0 ? -80f : 80f));
                yield return null;
                int t, en, sub, mats, sk; long tris;
                Stats(e != null ? e.gameObject : null, out t, out en, out sub, out tris, out mats, out sk);
                int mt, men, msub, mmats, msk; long mtris;
                Stats(e != null ? e.model : null, out mt, out men, out msub, out mtris, out mmats, out msk);
                Debug.Log("[PERF]|UNIT|kind=" + def.kind + "|civ=" + civ
                    + "|entityRenderers=" + en + "/" + t + "|entitySubmeshes=" + sub
                    + "|modelRenderers=" + men + "/" + mt + "|modelSubmeshes=" + msub
                    + "|uniqueMats=" + mats + "|skinned=" + sk + "|tris=" + tris);
                if (e != null) game.battle.RemoveEntityForTest(e);
                yield return null;
            }
        }
        // special unit kinds reachable in the plan
        {
            var specials = new List<System.Tuple<string, Entity>>();
            specials.Add(System.Tuple.Create("hero0", game.battle.SpawnHero(0)));
            specials.Add(System.Tuple.Create("dragon0", game.battle.SpawnDragon(0)));
            specials.Add(System.Tuple.Create("ship0", game.battle.SpawnShip(0)));
            specials.Add(System.Tuple.Create("octo0", game.battle.SpawnOcto(0)));
            specials.Add(System.Tuple.Create("spy0", game.battle.SpawnSpy(0)));
            var hosp = game.battle.FindBuilding(0, "hospital");
            if (hosp != null) specials.Add(System.Tuple.Create("medic0", game.battle.SpawnMedic(0, hosp)));
            var hut = game.battle.FindBuilding(0, "hunterhut");
            if (hut != null) specials.Add(System.Tuple.Create("hunter0", game.battle.SpawnHunter(0, hut)));
            yield return null;
            foreach (var sp in specials)
            {
                if (sp.Item2 == null) { Debug.Log("[PERF]|UNIT|kind=" + sp.Item1 + "|NULL"); continue; }
                int t, en, sub, mats, sk; long tris;
                Stats(sp.Item2.gameObject, out t, out en, out sub, out tris, out mats, out sk);
                Debug.Log("[PERF]|UNIT|kind=" + sp.Item1 + "|entityKind=" + sp.Item2.kind
                    + "|entityRenderers=" + en + "/" + t + "|entitySubmeshes=" + sub
                    + "|uniqueMats=" + mats + "|skinned=" + sk + "|tris=" + tris);
                game.battle.RemoveEntityForTest(sp.Item2);
            }
            yield return null;
        }

        // ---- material dump: every building kind/civ, saturated colours ----
        {
            var dumped = new HashSet<string>();
            foreach (var e in game.battle.entities)
            {
                if (e.isUnit || e.model == null) continue;
                string bk = e.kind + "|" + e.civ;
                if (dumped.Contains(bk)) continue;
                dumped.Add(bk);
                var matsSeen = new HashSet<string>();
                foreach (var r in e.model.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || matsSeen.Contains(m.name)) continue;
                        matsSeen.Add(m.name);
                        Color c = m.color;
                        float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                        float mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        float sat = mx > 0.001f ? (mx - mn) / mx : 0f;
                        Debug.Log("[PERF]|MAT|bldg=" + e.kind + "|civ=" + e.civ + "|mat=" + m.name
                            + "|color=" + C(c) + "|sat=" + F(sat)
                            + "|gloss=" + (m.HasProperty("_Glossiness") ? F(m.GetFloat("_Glossiness")) : "-"));
                    }
            }
        }

        // ---- black mass top-right of archer-tower-platform frame ----
        {
            var c2 = game.Cam;
            c2.transform.position = new Vector3(-39, 23, -27);
            c2.transform.LookAt(new Vector3(-25, 9.5f, -43), Vector3.up);
            float prevAspect = c2.aspect;
            c2.aspect = 2048f / 932f;
            // mass centre approx x=1780/2048, y-from-top=400/932
            Vector2 probe = new Vector2(1780f / 2048f, 1f - 400f / 932f);
            var hits = new List<string>();
            foreach (var root in game.gameObject.scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Bounds b = r.bounds;
                    // viewport rect of the 8 bounds corners
                    float minX = 9, maxX = -9, minY = 9, maxY = -9; bool behind = false;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = new Vector3(
                            (i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y,
                            (i & 4) == 0 ? b.min.z : b.max.z);
                        Vector3 vp = c2.WorldToViewportPoint(corner);
                        if (vp.z < 0) { behind = true; break; }
                        minX = Mathf.Min(minX, vp.x); maxX = Mathf.Max(maxX, vp.x);
                        minY = Mathf.Min(minY, vp.y); maxY = Mathf.Max(maxY, vp.y);
                    }
                    if (behind) continue;
                    if (probe.x < minX || probe.x > maxX || probe.y < minY || probe.y > maxY) continue;
                    float depth = Vector3.Distance(c2.transform.position, b.center);
                    string path = r.gameObject.name;
                    var p = r.transform.parent;
                    int guard = 0;
                    while (p != null && guard++ < 4) { path = p.name + "/" + path; p = p.parent; }
                    string matInfo = "";
                    foreach (var m in r.sharedMaterials)
                        if (m != null) matInfo += m.name + "(" + C(m.color) + ") ";
                    hits.Add(depth.ToString("F1") + "|" + path
                        + "|boundsC=" + F(b.center.x) + "," + F(b.center.y) + "," + F(b.center.z)
                        + "|boundsSize=" + F(b.size.x) + "x" + F(b.size.y) + "x" + F(b.size.z)
                        + "|vpRect=" + F(minX) + ".." + F(maxX) + "," + F(minY) + ".." + F(maxY)
                        + "|mats=" + matInfo);
                }
            hits.Sort();
            Debug.Log("[PERF]|BLACKMASS|probe=" + F(probe.x) + "," + F(probe.y) + "|hits=" + hits.Count);
            for (int i = 0; i < Mathf.Min(14, hits.Count); i++)
                Debug.Log("[PERF]|BLACKMASS-HIT|depth=" + hits[i]);
            c2.aspect = prevAspect;
        }

        // ---- regression checks + frames ----
        if (HasArg("-tkPerfFrames"))
        {
            // dead-entity release: kill 6 fresh units, run 5 game-seconds,
            // they must leave the entity list (corpse fall is 1.4 s)
            {
                int before = game.battle.entities.Count;
                int relBefore = game.battle.deadReleased;
                var victims = new List<Entity>();
                for (int i = 0; i < 6; i++)
                    victims.Add(game.battle.SpawnUnit(0, UnitDef.DefsFor(0)[0],
                        new Vector3(-50f + i * 1.5f, 0, -20f)));
                int spawned = game.battle.entities.Count;
                foreach (var v in victims) if (v != null) game.battle.ForceKill(v);
                game.battle.speedMul = 4f;
                game.battle.running = true;
                yield return new WaitForSecondsRealtime(2.0f); // 8 game-seconds
                game.battle.running = false;
                game.battle.speedMul = 1f;
                int stillThere = 0;
                foreach (var v in victims)
                    if (v != null && game.battle.entities.Contains(v)) stillThere++;
                Debug.Log("[PERF]|DEADRELEASE|entitiesBefore=" + before
                    + "|afterSpawn=" + spawned
                    + "|afterKillWait=" + game.battle.entities.Count
                    + "|victimsStillListed=" + stillThere
                    + "|deadReleasedDelta=" + (game.battle.deadReleased - relBefore));
            }
            // archer platform intact: garrison 4, all drawn on platform
            var archerDefL = UnitDef.DefsFor(0)[1];
            for (int i = 0; i < 4; i++)
                game.battle.SpawnUnit(0, archerDefL, new Vector3(-25f + i * 1.2f, 0, -36f));
            int sent = towerL != null ? game.battle.SendArchersToTower(towerL) : 0;
            game.battle.running = true;
            for (int i = 0; i < 40; i++) yield return null;
            game.battle.running = false;
            int garr = 0, rendOn = 0, rendTot = 0;
            foreach (var e in game.battle.entities)
            {
                if (e.garrisonTower != towerL) continue;
                garr++;
                if (e.model != null)
                    foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
                    { rendTot++; if (r.enabled && r.gameObject.activeInHierarchy) rendOn++; }
            }
            int merlons = 0, corbels = 0; bool platform = false;
            if (towerL != null)
                foreach (Transform ch in towerL.transform)
                {
                    if (ch.name == "ArcherPlatformMerlon") merlons++;
                    if (ch.name == "ArcherPlatformCorbel") corbels++;
                    if (ch.name == "ArcherPlatform") platform = true;
                }
            // combined-mesh platform parts are under the model instead
            if (towerL != null && towerL.model != null)
                foreach (var r in towerL.model.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name.Contains("Combined")) platform = true;
            Debug.Log("[PERF]|REGRESS|garrisonSent=" + sent + "|garrisoned=" + garr
                + "|archerRenderersOn=" + rendOn + "/" + rendTot
                + "|platform=" + platform + "|merlons=" + merlons + "|corbels=" + corbels
                + "|wallAlive=" + (wallL != null && wallL.Alive)
                + "|tankGo=" + (waterL != null && waterL.tankGo != null)
                + "|channelGo=" + (waterL != null && waterL.channelGo != null)
                + "|farmFurrows=" + GameBootstrap.FarmFurrows
                + "|farmCrops=" + GameBootstrap.FarmCrops
                + "|farmFencePosts=" + GameBootstrap.FarmFencePosts
                + "|pathSegments=" + GameBootstrap.BasePathSegments
                + "|dirtPatches=" + GameBootstrap.DirtPatches);
            // gold frame / fence census in the scene
            int goldStrips = 0, goldCorners = 0, flags = 0;
            foreach (var root in game.gameObject.scene.GetRootGameObjects())
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("BaseZoneRing_")) goldStrips++;
                    if (tr.name.StartsWith("BaseZoneCorner_")) goldCorners++;
                }
            Debug.Log("[PERF]|FARMFRAME|goldStrips=" + goldStrips + "|cornerPosts=" + goldCorners);
            if (forgeL != null)
                foreach (var r in forgeL.model.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null) Debug.Log("[PERF]|FORGE-MAT|" + m.name + "|" + C(m.color));
            if (knightL != null)
                foreach (var r in knightL.model.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null) Debug.Log("[PERF]|KNIGHTHALL-MAT|" + m.name + "|" + C(m.color));

            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            Shot(game, "perf-base-topdown-20261225.png", new Vector3(0, 78, -48), new Vector3(0, 0, -48), new Vector3(0, 0, 1));
            Shot(game, "perf-gameplay-20261225.png", new Vector3(58, 30, -28), new Vector3(8, 0, -66), Vector3.up);
            Shot(game, "perf-tower-platform-20261225.png", new Vector3(-39, 23, -27), new Vector3(-25, 9.5f, -43), Vector3.up);
        }

        Debug.Log("[PERF] DONE");
        Finish();
    }

    IEnumerator RunMatch(GameBootstrap game, float speedMul)
    {
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = true;
        var cam = game.Cam;
        cam.transform.position = new Vector3(58, 30, -28);
        cam.transform.LookAt(new Vector3(8, 0, -66), Vector3.up);
        System.GC.Collect();
        Resources.UnloadUnusedAssets();
        yield return null;
        float t0 = Time.realtimeSinceStartup;
        trainAccepted = 0; trainRefused = 0;
        frameAllMs.Clear(); frame140Ms.Clear();
        bucketAlive1Min = -1; bucketAlive1Max = -1;
        intervalAllMs.Clear(); interval140Ms.Clear();
        peakAlive0 = game.battle.SupplyUsed(0);
        peakCommitted0 = game.battle.SupplyCommitted(0);
        capMonitorOn = true;
        StartCoroutine(CapMonitor(game));
        game.battle.speedMul = speedMul;
        game.battle.running = true;
        float waited = 0f; float lastLog = -99f;
        int peakEntities = 0, peakAlive = 0;
        while (!game.battle.over && waited < (speedMul <= 1f ? 900f : 360f)
            && !(speedMul <= 1f && frame140Ms.Count >= 400))
        {
            // unbounded auto-train, same shape as the OOM run (517);
            // since the supply-cap fix the gate refuses at cap, so
            // count accepted/refused instead of assuming they queue
            game.battle.elixirP = 5000f;
            foreach (var d in UnitDef.DefsFor(game.playerCiv))
            {
                if (game.battle.TryTrain(0, d)) trainAccepted++;
                else trainRefused++;
            }
            yield return new WaitForSecondsRealtime(0.8f);
            waited += 0.8f;
            // entity counts (buildings included) keep their own names;
            // alive0/alive1 in the log line are SupplyUsed via CapFields
            int entAlive0 = 0, entAlive1 = 0, dead = 0; float king0 = -1, king1 = -1;
            foreach (var e in game.battle.entities)
            {
                if (e.Alive) { if (e.team == 0) entAlive0++; else entAlive1++; }
                else dead++;
                if (e.kind == "king" && e.team == 0) king0 = e.hp;
                if (e.kind == "king" && e.team == 1) king1 = e.hp;
            }
            peakEntities = Mathf.Max(peakEntities, game.battle.entities.Count);
            peakAlive = Mathf.Max(peakAlive, entAlive0 + entAlive1);
            if (waited - lastLog >= 4f)
            {
                lastLog = waited;
                long rss = 0;
                try { rss = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024); }
                catch { }
                Debug.Log("[PERF]|MATCH|waited=" + F(waited) + "s|real=" + F(Time.realtimeSinceStartup - t0)
                    + "|over=" + game.battle.over + "|entAlive0=" + entAlive0 + "|entAlive1=" + entAlive1
                    + "|deadRetained=" + dead + "|entities=" + game.battle.entities.Count
                    + "|peakEntities=" + peakEntities + "|peakEntAlive=" + peakAlive
                    + "|kingHp0=" + F(king0) + "|kingHp1=" + F(king1) + "|rssMB=" + rss
                    + "|deadReleased=" + game.battle.deadReleased
                    + CapFields(game)
                    + "|peakAlive0=" + peakAlive0 + "|peakCommitted0=" + peakCommitted0
                    // frame cost over the interval since the previous
                    // MATCH line: all frames, then alive0==140 only
                    + FrameStats("frame", intervalAllMs, false)
                    + FrameStats("frame140", interval140Ms, false));
                intervalAllMs.Clear();
                interval140Ms.Clear();
            }
        }
        capMonitorOn = false;
        int cap0End = game.battle.SupplyCap(0);
        Debug.Log("[PERF]|MATCH-RESULT|" + (game.battle.over ? "PASS" : "FAIL")
            + "|matchCompleted=" + game.battle.over + "|waited=" + F(waited)
            + "|realSecs=" + F(Time.realtimeSinceStartup - t0)
            + "|peakEntities=" + peakEntities + "|peakEntAlive=" + peakAlive
            + "|entities=" + game.battle.entities.Count + "|screen=" + game.CurrentScreen
            + "|deadReleased=" + game.battle.deadReleased
            + CapFields(game)
            + "|peakAlive0=" + peakAlive0 + "|peakCommitted0=" + peakCommitted0);
        bool aliveEqualsCap = peakAlive0 == cap0End;
        Debug.Log("[PERF]|FULLFIELD|peakAlive0=" + peakAlive0
            + "|peakCommitted0=" + peakCommitted0 + "|cap0=" + cap0End
            + "|aliveEqualsCap=" + aliveEqualsCap
            + "|trainAccepted=" + trainAccepted + "|trainRefused=" + trainRefused
            + "|verdict=" + (aliveEqualsCap
                ? "FULLFIELD-VERIFIED peakAlive0 equals cap0; match number is a full-field number"
                : peakAlive0 > cap0End
                    ? "OVER-CAP peakAlive0 exceeded cap0 by " + (peakAlive0 - cap0End)
                        + " (direct-spawn bypass, see PEAK-OVER-CAP); aliveEqualsCap is False as defined, army was at/over cap, not under it"
                    : "NOT-FULLFIELD peakAlive0 never reached cap0; match number is NOT full-field evidence"));
        // the one extracted number: cumulative frame cost over frames
        // whose end-of-frame alive0 was exactly 140 (= cap0), beside
        // the all-frames cumulative for context. speedMul=60 caveat
        // is in the file header; llvmpipe relative only.
        Debug.Log("[PERF]|FRAME140|bucketAlive0=" + FrameBucketAlive
            + "|cap0=" + cap0End
            + FrameStats("frame140", frame140Ms, true)
            + FrameStats("frameAll", frameAllMs, true)
            + "|bucketAlive1Min=" + bucketAlive1Min
            + "|bucketAlive1Max=" + bucketAlive1Max
            + "|speedMul=" + speedMul.ToString("F0"));
        yield return new WaitForSecondsRealtime(2.2f);
        Debug.Log("[PERF]|MATCH-SCREEN|screen=" + game.CurrentScreen);
    }

    void Finish()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
