// CavalryHorse.cs — Tower Kingdom
//
// The cavalry unit's horse. The Arabian pack's own clips (idle / walk / run / canter / jump)
// drive the horse, and the game's own rider parts are mounted on the horse's chest bone.
// Kesho, 2026-12-29: "Retire the procedural gait for cavalry and drive the horse from the
// pack's own clips. They are real horse motion, better than what we build by hand."
//
// Why this replaces CacheCavalryRig for cavalry: the old horse was a hand-built gait. The
// rig cache drove 16 bones named HorseBody / HorseLegFL / HorseKneeFL / ... and the Arabian
// is a different skeleton (53 bones, spine_04 / chest / rearUpr.L / frontToe.R ...), so the
// old gait cannot run on it and the pack's clips can. cavRigReady now stays false for
// cavalry by design and the procedural pass in Battle.cs skips them.
//
// What stays ours: the rider. Rider, Rider_Torso, Rider_Head, Rider_ArmL, Rider_ArmR,
// Rider_LegL, Rider_LegR come from the old cavalry model, are mounted on the chest bone,
// and the right arm still swings so the rider's blow lands where Battle.cs lands the damage
// (rate * 0.45 into the attack cycle).
//
// No attack, rear, death or trot clip ships with the pack, so:
//   * attacking  the horse holds its idle pose while the rider swings
//   * dying      Battle.cs' timed fall runs (the horse has no Animator, so that block
//                already applies); it is extended there to roll a horse onto its side

using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class CavalryHorse : MonoBehaviour
{
    // How far the rider's lowest point sits above the chest bone, in metres. The chest bone
    // is the horse's back at the shoulder; the rider is placed by measuring his own bounds,
    // never by assuming where his pivot is.
    const float SeatClear = 0.10f;
    // The rider's swing, in degrees, at full extension.
    const float ArmSwingDeg = 40f;

    Entity owner;
    Animation player;            // legacy Animation on the imported horse (null if the import failed)
    Animator anim;               // the driver the pack actually needs: a controller built in the
                                 // editor step, one state per clip (Kesho, 2026-12-29)
    Transform chest;             // spine_04 or chest: where the rider sits
    GameObject rider;            // the game's rider parts, mounted on the chest
    Transform armR;              // rider's right arm, the one that swings
    Quaternion armRBase;
    string idleClip, moveClip, playing;
    // gait by distance (Kesho via main, 2026-12-30 18:46 EET): walk when the target is close, run
    // when it is far. The pack ships idle, walk, run and canter, so all three moving clips are kept
    // separately instead of collapsing to one moveClip.
    string walkClip, runClip, canterClip;
    bool gaitFar;            // hysteresis state: once far, stay far until the target is close
    float lastGaitLog = -99f;
    // ===== two-level LOD by mesh swap (main, 2026-12-30 14:02 EET) =====
    // One Animator, one skeleton, one draw: the LOD0 and LOD2 meshes are bound to the same 53-bone
    // rig, so the far level is the same SkinnedMeshRenderers wearing the cheaper mesh rather than a
    // second rig with a second Animator. Two levels, not three: LOD1 at 7,999 tris sits between two
    // things that are both cheap and only buys a threshold to argue about.
    class LodPart { public SkinnedMeshRenderer smr; public Mesh near; public Mesh far; }
    readonly List<LodPart> lodParts = new List<LodPart>();
    SkinnedMeshRenderer lodBody;   // the renderer the screen-height verdict is measured on
    bool lodFar; string lodDrawn = "none";
    float clipOffset;            // the ground compensation currently applied, in metres
    bool reported;

    // one rider carrier per civilisation, built once: the old cavalry model with the old
    // horse's meshes removed, so only the rider parts are instantiated per unit
    static GameObject carrierLight, carrierDark;

    public static CavalryHorse Attach(Entity e)
    {
        if (e == null || e.model == null) return null;
        var h = e.model.GetComponent<CavalryHorse>();
        if (h == null) h = e.model.AddComponent<CavalryHorse>();
        h.Build(e);
        return h;
    }

    void Build(Entity e)
    {
        owner = e;
        player = GetComponentInChildren<Animation>();   // legacy import puts one on the model root
        anim = GetComponentInChildren<Animator>();
        // the pack's import may carry no Animator at all; the controller is generic and the
        // clips bind to the bones by name, so an Animator added here drives it just the same
        if (anim == null) anim = gameObject.AddComponent<Animator>();
        if (anim != null)
        {
            if (anim.runtimeAnimatorController == null)
                anim.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Controllers/mx_horse");
            if (anim.runtimeAnimatorController != null) anim.applyRootMotion = false;
        }
        BindTextures();
        FindBones();
        FindClips();
        BuildLodMeshes(e);
        MountRider(e);
        FixBodyScale();
        // One measurement that separates the two faults behind a horse arriving at the wrong size:
        // the root or armature scaled up, or a child - the rider - scaled up. The body mesh's own
        // height against the assembled height answers it, and the authored body is 2.08 m in both
        // packages (hr_v2/dark and hr_v2/light are the same 20,824 vertices and the same world
        // bounds, measured out of the FBX). Run 53196183044: darkcavalry assembled 295.67 m against
        // the light horse's 2.73 m from identical geometry (main, 2027-01-01 23:17 EET).
        {
            float bodyH = 0f, allH = 0f;
            if (lodBody != null && lodBody.sharedMesh != null) bodyH = lodBody.bounds.size.y;
            var rrs = GetComponentsInChildren<Renderer>(true);
            foreach (var r in rrs) if (r != null) allH = Mathf.Max(allH, r.bounds.size.y);
            Debug.Log("[TKHORSE] SCALE " + Models.SourceOf(gameObject) +
                      " bodyHeight=" + bodyH.ToString("F2") + "m assembledHeight=" + allH.ToString("F2") + "m" +
                      " rootScale=" + transform.localScale.x.ToString("F3") +
                      " riderScale=" + (rider != null ? rider.transform.localScale.x.ToString("F4") : "-") +
                      " renderers=" + rrs.Length);
        }
        if (!reported)
        {
            reported = true;
            Debug.Log("[TKHORSE] " + name + ": player=" + (player != null || anim != null) +
                      " driver=" + (anim != null && anim.runtimeAnimatorController != null ? "animator" : player != null ? "legacy" : "none") +
                      " clips idle=" + (idleClip ?? "NONE") + " move=" + (moveClip ?? "NONE") +
                      " chest=" + (chest != null ? chest.name : "NONE") +
                      " rider=" + (rider != null) + " armR=" + (armR != null));
        }
    }

    // A package whose mesh nodes inherit the armature's Lcl Scaling draws a 2.08 m body at 214.87 m:
    // measured on run 53207493065, the dark body reads bodyHeight=214.87 m against the light horse's
    // 1.98 m, with rootScale=1.000 on both and 434 identical Lcl Scaling entries in each FBX. So the
    // scale is not in the file and not in the spawn - it arrives through the rig - and the correction
    // is the ratio between what the mesh says it is (its authored box) and what the bones make it.
    // Applied once per instance, printed with both numbers, and skipped when the two already agree
    // within a factor of two, so a package that is right is never touched.
    // The horse body's authored height in metres, read out of both hr_v2 packages.
    public const float HorseBodyAuthoredMetres = 2.08f;
    void FixBodyScale()
    {
        if (lodBody == null) return;
        float drawn = lodBody.bounds.size.y;
        if (drawn <= 0.01f) return;
        // Measured against the checked-in table, not against the mesh's own local box: the light
        // package's localBounds reads 0.02 m because its mesh space is already the armature's, so
        // dividing by it shrank a correct 1.98 m horse to 2 cm on run 53218451242. The reference is
        // the authored height of THIS model, read out of its FBX once by tools/unit_heights.py
        // (main, 2027-01-02 02:12 EET) - and the horse constant below is only the fallback for a
        // model whose row is missing or unread.
        float authored = UnitHeights.HeightOf(Models.SourceOf(gameObject));
        if (authored <= 0f) authored = HorseBodyAuthoredMetres;
        float f = authored / drawn;
        if (f > 0.5f && f < 2f) return;
        transform.localScale = transform.localScale * f;
        Debug.Log("[TKHORSE] BODYSCALE " + Models.SourceOf(gameObject) +
                  " authored=" + authored.ToString("F2") + "m drawn=" + drawn.ToString("F2") + "m" +
                  " factor=" + f.ToString("F4") + " rootScaleNow=" + transform.localScale.x.ToString("F4") +
                  " - the rig carried a scale the mesh nodes did not, corrected once on this instance");
    }

    // The one line the harness quotes as proof that the pack's clips are actually driving the
    // horse: the names it resolved, which driver plays them, and whether a clip is running now.
    public string ClipLine()
    {
        string now = "NONE";
        if (anim != null && anim.runtimeAnimatorController != null && anim.layerCount > 0)
        {
            var st = anim.GetCurrentAnimatorStateInfo(0);
            foreach (var c in anim.runtimeAnimatorController.animationClips)
                if (c != null && st.IsName(c.name)) { now = c.name; break; }
        }
        else if (player != null && player.isPlaying && player.clip != null) now = player.clip.name;
        return "clips idle=" + (idleClip ?? "NONE") + " move=" + (moveClip ?? "NONE") +
               " player=" + (player != null || anim != null) +
               " driver=" + (anim != null && anim.runtimeAnimatorController != null ? "animator" : player != null ? "legacy" : "none") +
               " playing=" + now;
    }

    // ---- the horse's own material: base colour, normal, and the packed metallic/smoothness
    // map the pack ships for the Standard shader (R = metallic, A = smoothness) ----
    void BindTextures()
    {
        // The pack ships one base colour per side and the dark one was never loaded: both civs wore
        // the light horse's albedo (main, 2026-12-30 17:17 EET, from the review).
        bool dark = owner != null && owner.civ == 1;
        var baseTex = Resources.Load<Texture2D>(dark ? "Models/hr_v2/textures/rig_basecolor_dark"
                                                     : "Models/hr_v2/textures/rig_basecolor");
        var normTex = Resources.Load<Texture2D>("Models/hr_v2/textures/rig_normal");
        // There is no grab_metallic_smoothness in the package - the line that asked for it resolved
        // to null on every horse and said nothing. Removed rather than left as a silent miss; if the
        // pack ever ships one, bind it here and log it.
        if (baseTex == null)
            Debug.LogError("[TKHORSE] " + name + ": no base colour sheet for " + (dark ? "the dark side" : "the light side"));
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                // Mat_Team_cloth is the one material the pack provides for the team colour. The old
                // loop painted the basecolour over every material including that one, which threw
                // the team colour away (main, 2026-12-30 17:17 EET). Anything named for the team
                // keeps its own map and its own colour.
                string mn = m.name == null ? "" : m.name.ToLowerInvariant();
                bool teamMat = mn.Contains("team") || mn.Contains("cloth") || mn.Contains("tabard") || mn.Contains("banner");
                if (teamMat) continue;
                if (baseTex != null) m.mainTexture = baseTex;
                if (normTex != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", normTex);
                    m.EnableKeyword("_NORMALMAP");
                }
                mats[i] = m;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    void FindBones()
    {
        chest = null;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (n == "chest") { chest = t; break; }          // the pack's own name for the seat
            if (n == "spine_04" && chest == null) chest = t;  // fallback the pack also ships
        }
    }

    void FindClips()
    {
        idleClip = moveClip = null;
        // The pack imports with no legacy Animation component at all, so the clips have to come
        // from the controller the editor step built (mx_horse). That is what "clips idle=NONE"
        // was: nothing was ever being played (Kesho, 2026-12-29).
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            string canterA = null, runA = null, walkA = null;
            foreach (var c in anim.runtimeAnimatorController.animationClips)
            {
                if (c == null) continue;
                string n = c.name.ToLowerInvariant();
                if (n.Contains("idle")) idleClip = c.name;
                else if (n.Contains("canter")) { canterA = c.name; canterClip = c.name; }
                else if (n.Contains("run")) { runA = c.name; runClip = c.name; }
                else if (n.Contains("walk")) { walkA = c.name; walkClip = c.name; }
            }
            moveClip = canterA ?? runA ?? walkA ?? idleClip;
            if (idleClip != null) anim.Play(idleClip, 0, 0f);
            return;
        }
        if (player == null) return;
        string canter = null, run = null, walk = null;
        foreach (AnimationState st in player)
        {
            string n = st.name.ToLowerInvariant();
            if (n.Contains("idle")) idleClip = st.name;
            else if (n.Contains("canter")) { canter = st.name; canterClip = st.name; }
            else if (n.Contains("run")) { run = st.name; runClip = st.name; }
            else if (n.Contains("walk")) { walk = st.name; walkClip = st.name; }
            // the pack's clips are cycles; jump is the one that must not loop
            st.wrapMode = n.Contains("jump") ? WrapMode.Once : WrapMode.Loop;
        }
        // a real horse at a walk is too slow for a unit at gameplay speed; the canter is the
        // gait that reads, and run is the fallback when a delivery has no canter
        moveClip = canter ?? run ?? walk;
    }

    // ---- the rider: the game's own parts, taken from the old cavalry model and mounted on
    // the horse's chest bone so he rides the pack's motion ----
    static GameObject RiderCarrier(int civ)
    {
        GameObject cached = civ == 1 ? carrierDark : carrierLight;
        if (cached != null) return cached;
        var holder = new GameObject("RiderTemplateHolder");
        var src = Models.Spawn(civ == 1 ? "cavalry_dark" : "cavalry_blue", holder.transform,
                               Vector3.zero, 0f, 1f);
        if (src == null) { Destroy(holder); return null; }
        // drop the old horse: every renderer that is not part of the rider goes. The armature
        // that carried the parts stays - it is transforms only, and the rider hangs off it.
        foreach (var r in src.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            if (r.gameObject == src) continue;          // never destroy the carrier root itself
            if (IsRiderPart(r.transform)) continue;
            // DestroyImmediate, not Destroy (main, 2026-12-30 16:43 EET: Kesho found no rider on
            // the horse and two horses intersecting at the same spot). Destroy is deferred to the
            // end of the frame, and MountRider instantiates this carrier in that same frame, so the
            // first copy of the template still carried the old horse - the second horse, facing the
            // unit instead of the horse. The template has to be clean the moment it is cached.
            DestroyImmediate(r.gameObject);
        }
        src.name = "RiderCarrier";
        src.transform.SetParent(null, false);
        DontDestroyOnLoad(src);
        Destroy(holder);
        if (civ == 1) carrierDark = src; else carrierLight = src;
        return src;
    }

    static bool IsRiderPart(Transform t)
    {
        while (t != null)
        {
            if (t.name == "Rider" || t.name.StartsWith("Rider_")) return true;
            t = t.parent;
        }
        return false;
    }

    void MountRider(Entity e)
    {
        if (chest == null)
        {
            Debug.LogError("[TKHORSE] " + name + ": no chest/spine_04 bone, the rider has nowhere to sit");
            return;
        }
        var carrier = RiderCarrier(e.civ);
        if (carrier == null)
        {
            Debug.LogError("[TKHORSE] " + name + ": no rider source for civ " + e.civ);
            return;
        }
        rider = Instantiate(carrier, chest, false);
        rider.name = "Rider";
        // The chest bone lives in the rig's own space, not in metres: both horse packages carry
        // Lcl Scaling 100 on the armature (measured in the FBX: 81 nodes, 28 at 100,
        // purebind_armature 100, chest 1), so a rider parented here at scale 1 was drawn at
        // 100 x the unit's inner scale - 95.000 at level 1, the number the seat log printed, with
        // the same line reporting a 125.60 m tall rider. The rider is a world-metre object, so the
        // inherited scale is cancelled here from the bone's own lossy scale: computed from the
        // rig, never typed, so a horse that ships a different chain needs no code change
        // (main, 2026-12-31 02:27 EET: the rider takes 1/chest.lossyScale at seat time).
        Vector3 bs = chest.lossyScale;
        rider.transform.localScale = new Vector3(bs.x!=0f?1f/bs.x:1f,
                                                 bs.y!=0f?1f/bs.y:1f,
                                                 bs.z!=0f?1f/bs.z:1f);
        BattleManager.TintTeam(rider, e.team);   // the rider keeps his own materials, in team colours
        rider.transform.rotation = transform.rotation;   // face the horse's forward, not the bone's axes
        // place him by measurement: his lowest point sits just above the chest bone
        // Bounds of the rider's own geometry. A SkinnedMeshRenderer's .bounds is computed from its
        // bones, and the carrier's parts hang off the old cavalry armature: that reported a 125.6 m
        // tall rider (run 119, `seat: chest y=0.98 rider bottom was -91.94 top 33.66`), so the seat
        // placement pushed the real figure ~92 m below the saddle and there was nothing on the
        // horse to see. localBounds is the authored mesh box and does not depend on the bones.
        Bounds b = new Bounds(); bool has = false; string parts = "";
        foreach (var r in rider.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled) continue;
            Bounds rb;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null)
            {
                var lb = smr.localBounds;
                Vector3 ls = smr.transform.lossyScale;
                rb = new Bounds(smr.transform.TransformPoint(lb.center),
                                new Vector3(Mathf.Abs(lb.size.x * ls.x), Mathf.Abs(lb.size.y * ls.y), Mathf.Abs(lb.size.z * ls.z)));
            }
            else rb = r.bounds;
            if (!has) { b = rb; has = true; } else b.Encapsulate(rb);
            if (parts.Length < 220) parts += r.gameObject.name + "(" + rb.size.y.ToString("F2") + "m) ";
        }
        if (has)
        {
            Vector3 target = new Vector3(chest.position.x, chest.position.y + SeatClear, chest.position.z);
            rider.transform.position += new Vector3(target.x - b.center.x,
                                                    target.y - b.min.y,
                                                    target.z - b.center.z);
        }
        foreach (var t in rider.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Rider_ArmR") { armR = t; break; }
        }
        if (armR != null) armRBase = armR.localRotation;
        if (has)
            Debug.Log("[TKHORSE] seat: chest y=" + chest.position.y.ToString("F2") +
                      " rider bottom was " + b.min.y.ToString("F2") +
                      " top " + b.max.y.ToString("F2") + " height " + b.size.y.ToString("F2") +
                      " -> bottom now " + (chest.position.y + SeatClear).ToString("F2") +
                      " boneScale " + chest.lossyScale.x.ToString("F3") + " riderScale " +
                      rider.transform.lossyScale.x.ToString("F3") + " parts=[" + parts.Trim() + "]");
        else
            Debug.LogError("[TKHORSE] " + name + ": the rider has no enabled renderer - nothing to seat");
    }

    // the same world-axis trick the old rig used: a rotation about the unit's own right axis,
    // converted into the part's parent space, so it swings forward whichever way the unit faces
    static void SwingAbout(Transform t, Quaternion baseQ, Vector3 worldAxis, float deg)
    {
        if (t == null || t.parent == null) return;
        Vector3 axisParent = Quaternion.Inverse(t.parent.rotation) * worldAxis;
        t.localRotation = Quaternion.AngleAxis(deg, axisParent) * baseQ;
    }

    // ===== the two-level mesh swap =====
    // Screen height, not metres: this game's LOD system works in screen height and the camera zooms
    // from 15.7 m to 73.1 m (camZoom 0.45 to 2.1), so a fixed distance would be wrong at one end.
    // 52 degree field of view, a 2.14 m horse spans 2.194/distance of the frame height: 14.0% at
    // 15.7 m, 6.3% at 34.8 m, 3.2% at 67.9 m. The swap fires at 6%, the midpoint of the zoom range,
    // so the player gets LOD0 when pinched in and LOD2 at or near the default framing.
    const float HorseLodSwap = 0.06f;   // confirmed by main, 2026-12-30 14:03 EET - not a placeholder
    static string CleanName(string n)
    {
        if (string.IsNullOrEmpty(n)) return n;
        int i = n.LastIndexOf(".00");
        return (i > 0 && i == n.Length - 4) ? n.Substring(0, i) : n;
    }
    void BuildLodMeshes(Entity e)
    {
        lodParts.Clear();
        if (e == null || e.model == null) return;
        string path = Models.SourceOf(e.model);
        if (string.IsNullOrEmpty(path) || path == "-" || !path.EndsWith("_LOD0")) return;
        // SourceOf answers with the Resources path INCLUDING "Models/", so concatenating another one
        // asked for Models/Models/hr_v2/... and found nothing - the run at 13:27 logged "no LOD2 at
        // Models/Models/hr_v2/light/arabian-horse-light_LOD2" and the horse drew LOD0 at every
        // distance. Models.ResPath is the one place that prefixing happens now.
        path = Models.ResPath(path);
        string stem = path.Substring(0, path.Length - 5);
        var farPrefab = Resources.Load<GameObject>(Models.ResPath(stem + "_LOD2"));
        if (farPrefab == null)
        {
            Debug.Log("[TKHORSE] no LOD2 at Models/" + stem + "_LOD2 - the horse stays on LOD0 at every distance");
            return;
        }
        var tmp = Instantiate(farPrefab);
        var farBy = new Dictionary<string, Mesh>();
        foreach (var r in tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r == null || r.sharedMesh == null) continue;
            string k = CleanName(r.gameObject.name);
            if (!farBy.ContainsKey(k)) farBy[k] = r.sharedMesh;
        }
        var own = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        int matched = 0;
        foreach (var r in own)
        {
            if (r == null || r.sharedMesh == null) continue;
            Mesh far;
            if (!farBy.TryGetValue(CleanName(r.gameObject.name), out far)) continue;
            // A mesh swap is only safe if the far mesh binds to the same number of bones as this
            // renderer drives: a different bindpose count is the one thing that would draw the horse
            // inside-out. Echo confirmed the bone list and order are identical across all six files
            // (main, 2026-12-30 14:08 EET); this refuses the swap anyway if a future delivery breaks it.
            if (far.bindposes.Length != r.bones.Length)
            {
                Debug.LogError("[TKHORSE] " + r.gameObject.name + " NOT swapped: far mesh binds " +
                               far.bindposes.Length + " bones, this renderer drives " + r.bones.Length);
                continue;
            }
            var part = new LodPart(); part.smr = r; part.near = r.sharedMesh; part.far = far;
            lodParts.Add(part); matched++;
        }
        Destroy(tmp);
        // The instrument measures the horse's BODY, not whichever renderer happened to come first:
        // a run reported mesh=Tack_BitBar, a 12 cm bit bar, so the screen-height verdict described
        // the tack and not the horse (main, 2026-12-30 20:56 EET). Named part first, then the
        // largest renderer, then whatever there is, and the choice is printed so the line is
        // self-describing.
        // The body is the LARGEST SKINNED PART, not a part whose name contains "body": the run of
        // 2026-12-30 picked Tack_Blanket that way, because no mesh in this horse is called Body, and
        // reported the animal as 167% of the frame height. Size is taken in WORLD space now: a part
        // authored small and scaled up by its own transform (this horse's body is, at a bone scale
        // of 95) has a tiny local box and a large one on screen, which is how localBounds volume
        // came to pick a 60 cm saddle blanket over the animal (main 2026-12-31 02:23 EET).
        // Why the volume rule did not take (main, 2026-12-31 04:41 EET): it compared the VOLUME of
        // each part's localBounds, and those boxes are authored in each part's own space. This
        // horse's body is authored in the rig's 100x space while the tack is not, so the two
        // numbers are not comparable and the saddle blanket kept winning. Vertex count is the one
        // size measure no transform, bone scale or authored box can fake: the animal's body mesh
        // has thousands of vertices and every tack part has hundreds. It is also cheap - read once
        // at Attach, never per frame.
        // The candidate list was the bug this time (run 52888593410, main 2026-12-31 04:41 EET):
        // the choice was made over lodParts, and lodParts only holds renderers that HAVE a far mesh
        // - the log said "26 of 27 skinned renderers have a far mesh", so the one left out was the
        // animal's body and the largest thing on offer was a 722-vertex saddle seat. The comparison
        // was right; the list was wrong. The body is chosen from EVERY skinned renderer now, and
        // the top three are printed so the next log names the loser as well as the winner.
        lodBody = null;
        {
            var top = new List<KeyValuePair<int, SkinnedMeshRenderer>>();
            foreach (var r in own)
            {
                if (r == null || r.sharedMesh == null) continue;
                int vc = r.sharedMesh.vertexCount;
                top.Add(new KeyValuePair<int, SkinnedMeshRenderer>(vc, r));
            }
            top.Sort((a, b) => b.Key.CompareTo(a.Key));
            if (top.Count > 0) lodBody = top[0].Value;
            string topNames = "";
            for (int ti = 0; ti < top.Count && ti < 3; ti++)
                topNames += " " + CleanName(top[ti].Value.gameObject.name) + "=" + top[ti].Key;
            if (topNames.Length > 0)
                Debug.Log("[TKHORSE] body candidates by vertex count:" + topNames);
        }
        if (lodBody == null && lodParts.Count > 0) lodBody = lodParts[0].smr;
        Debug.Log("[TKHORSE] LOD instrument measures part=" +
                  (lodBody != null ? CleanName(lodBody.gameObject.name) : "none") +
                  " mesh=" + (lodBody != null && lodBody.sharedMesh != null ? lodBody.sharedMesh.name : "none") +
                  " vertices=" + (lodBody != null && lodBody.sharedMesh != null ? lodBody.sharedMesh.vertexCount : 0) +
                  " - chosen by vertex count, the body, not the tack");
        Debug.Log("[TKHORSE] LOD meshes: " + matched + " of " + own.Length +
                  " skinned renderers have a far mesh; swap at " + (HorseLodSwap * 100f).ToString("0") +
                  "% of screen height (confirmed by main 2026-12-30 14:03 EET)");
    }
    // What the horse is drawing right now, and why - the line the proof quotes.
    public string LodLine()
    {
        if (lodParts.Count == 0) return "lod=single mesh (" + (lodDrawn == "none" ? "no far mesh" : lodDrawn) + ")";
        // measure when asked, never report a frame from before the camera moved: the near capture
        // and the far capture are the same horse under two cameras, and the number has to follow
        // the camera or the verdict describes the wrong moment
        float now = MeasurePct();
        if (now >= 0f) lastLodPct = now;
        // ToString("2") is not a format - it prints the literal "2", so every run so far reported
        // "screenHeight=2%" at both zooms whatever the horse actually measured (2026-12-30 20:56 EET)
        return "lod=" + (lodFar ? "LOD2" : "LOD0") + " screenHeight=" + (lastLodPct * 100f).ToString("0.0") +
               "% threshold=" + (HorseLodSwap * 100f).ToString("0") + "% mesh=" + lodDrawn +
               " body=" + (lodBody != null ? CleanName(lodBody.gameObject.name) : "none") +
               " parts=" + lodParts.Count;
    }
    float lastLodPct;
    // how much of the frame height the horse's body covers right now, or -1 when the camera cannot
    // see it. One function, so the frame loop and the proof line cannot measure different things.
    // A skinned renderer's authored bounds, in world space, without the rig-inflated runtime bounds.
    static Bounds LocalBoundsOf(SkinnedMeshRenderer smr)
    {
        var lb = smr.localBounds;
        Vector3 c = smr.transform.TransformPoint(lb.center);
        Vector3 e2 = smr.transform.TransformVector(lb.size);
        return new Bounds(c, new Vector3(Mathf.Abs(e2.x), Mathf.Abs(e2.y), Mathf.Abs(e2.z)));
    }
    float MeasurePct()
    {
        var g = GameBootstrap.Instance;
        if (g == null || g.Cam == null) return -1f;
        var cam = g.Cam;
        var b = new Bounds(transform.position, Vector3.one);
        if (lodBody != null && lodBody.enabled)
        {
            // the body alone, from its authored local bounds: the tack is a 12 cm part and the
            // runtime bounds of a skinned renderer are inflated by the rig
            b = LocalBoundsOf(lodBody);
        }
        else
        {
            bool first = true;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                var rb = r is SkinnedMeshRenderer ? LocalBoundsOf((SkinnedMeshRenderer)r) : r.bounds;
                if (first) { b = rb; first = false; } else b.Encapsulate(rb);
            }
        }
        Vector3 a = cam.WorldToViewportPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        Vector3 c = cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, b.center.z));
        if (a.z <= 0f || c.z <= 0f) return -1f;
        return Mathf.Abs(c.y - a.y);
    }
    void UpdateLod()
    {
        if (lodParts.Count == 0) return;
        float measured = MeasurePct();
        if (measured < 0f) return;
        lastLodPct = measured;
        bool wantFar = lastLodPct < HorseLodSwap;
        if (wantFar == lodFar && lodDrawn != "none") return;
        lodFar = wantFar;
        for (int i = 0; i < lodParts.Count; i++)
        {
            var p = lodParts[i];
            if (p.smr == null) continue;
            p.smr.sharedMesh = wantFar ? p.far : p.near;
        }
        lodDrawn = lodBody != null && lodBody.sharedMesh != null ? lodBody.sharedMesh.name
                 : (lodParts.Count > 0 && lodParts[0].smr != null && lodParts[0].smr.sharedMesh != null
                    ? lodParts[0].smr.sharedMesh.name : "none");
        Debug.Log("[TKHORSE] lod -> " + (wantFar ? "LOD2" : "LOD0") + " at " + (lastLodPct * 100f).ToString("0.0") +
                  "% of screen height (swap at " + (HorseLodSwap * 100f).ToString("0") + "%) body mesh=" + lodDrawn);
    }

    // ===== per-clip ground compensation (main, 2026-12-30 13:21 EET; Echo's measurements) =====
    // The five takes were authored in place, so each one sits at a different height once it is
    // played: idle -3.7 cm, walk +3.6, canter -7.9, run +14.8, jump -7.9. A negative number means
    // the clip sits that far BELOW the ground - the horse is buried - so it is raised by the same
    // amount; a positive one means it floats and is lowered. One table, one place to flip every
    // sign if Echo's convention turns out to be the other way round.
    static float ClipGroundOffset(string clip)
    {
        if (string.IsNullOrEmpty(clip)) return 0f;
        string n = clip.ToLowerInvariant();
        if (n.Contains("idle")) return 0.037f;
        if (n.Contains("walk")) return -0.036f;
        if (n.Contains("canter")) return 0.079f;
        if (n.Contains("run")) return -0.148f;
        if (n.Contains("jump")) return 0.079f;
        return 0f;
    }
    // Applied to the transform that carries the animation, not to the entity: the unit's own
    // position is the game's business and the rider hangs off the chest bone, so moving the animated
    // root moves the whole horse and rider together and touches nothing else.
    void ApplyClipGroundOffset(string clip)
    {
        Transform t = anim != null ? anim.transform : (player != null ? player.transform : null);
        if (t == null) return;
        float want = ClipGroundOffset(clip);
        if (Mathf.Abs(want - clipOffset) < 0.0001f) return;
        Vector3 p = t.localPosition;
        t.localPosition = new Vector3(p.x, p.y - clipOffset + want, p.z);
        clipOffset = want;
    }

    void Play(string clip, float fade)
    {
        if (clip == null || clip == playing) return;
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            playing = clip;
            ApplyClipGroundOffset(clip);
            anim.CrossFade(clip, fade);
            return;
        }
        if (player == null) return;
        playing = clip;
        ApplyClipGroundOffset(clip);
        player.CrossFade(clip, fade);
    }

    void Update()
    {
        if (owner == null) return;
        UpdateLod();
        if (owner.dead)
        {
            if (playing != null) { if (player != null) player.Stop(); playing = null; }   // the fall is Battle.cs' job
            return;
        }
        int st = owner.animState;
        if (st == 2)
        {
            // attacking: the horse stands while the rider swings (the pack has no attack clip)
            Play(idleClip, 0.12f);
            SwingRider();
            return;
        }
        float sp = owner.vel.magnitude;
        if (sp > 0.15f)
        {
            // Gait by the distance still to cover, with hysteresis so it cannot flicker.
            // Far: canter (the pack's reading gallop), falling back to run then walk.
            // Near: walk, falling back to run then canter if a delivery has no walk.
            // 8 m to go far, 6 m to go near - a 2 m band, because the cavalry's melee range is
            // 1.45 m and a band narrower than the model's own length would flip twice a stride at
            // gameplay zoom. The state, not the raw distance, is what picks the clip.
            float dist = owner.target != null ? Vector3.Distance(owner.Pos, owner.target.Pos) : 0f;
            if (gaitFar && dist < 6f) gaitFar = false;
            else if (!gaitFar && dist > 8f) gaitFar = true;
            string gait = gaitFar ? (canterClip ?? runClip ?? walkClip)
                                  : (walkClip ?? runClip ?? canterClip);
            if (gait == null) gait = moveClip;
            Play(gait, 0.16f);
            if (Time.time - lastGaitLog > 2f)
            {
                lastGaitLog = Time.time;
                Debug.Log("[TKHORSE] gait: dist=" + dist.ToString("F1") + " far=" + gaitFar +
                          " clip=" + (gait ?? "NONE") + " walk=" + (walkClip ?? "NONE") +
                          " run=" + (runClip ?? "NONE") + " canter=" + (canterClip ?? "NONE"));
            }
            if (player != null && gait != null)
            {
                var stt = player[gait];
                if (stt != null) stt.speed = Mathf.Clamp(sp / 2.2f, 0.55f, 1.7f); // stride matches ground speed
            }
        }
        else Play(idleClip, 0.20f);
        if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, armRBase, Time.deltaTime * 8f);
    }

    void SwingRider()
    {
        if (armR == null || owner == null) return;
        float rate = Mathf.Max(0.2f, owner.rate);
        float phase = Mathf.Clamp01(1f - owner.attackCd / rate);       // 0..1 through the cycle
        // Battle.cs lands the hit at 45% of the cycle (pendingHits t = rate * 0.45), so the
        // arm reaches full extension there and is back down by the end
        float a = Mathf.Sin(Mathf.Clamp01(phase / 0.9f) * Mathf.PI) * ArmSwingDeg;
        SwingAbout(armR, armRBase, owner.transform.right, -a);
    }
}
