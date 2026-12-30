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
        MountRider(e);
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
        var baseTex = Resources.Load<Texture2D>("Models/hr_v1/textures/rig_basecolor");
        var normTex = Resources.Load<Texture2D>("Models/hr_v1/textures/rig_normal");
        var metalTex = Resources.Load<Texture2D>("Models/hr_v1/textures/grab_metallic_smoothness");
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                if (baseTex != null) m.mainTexture = baseTex;
                if (normTex != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", normTex);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (metalTex != null && m.HasProperty("_MetallicGlossMap"))
                {
                    m.SetTexture("_MetallicGlossMap", metalTex);
                    m.EnableKeyword("_METALLICGLOSSMAP");
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 1f);
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 1f);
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
                else if (n.Contains("canter")) canterA = c.name;
                else if (n.Contains("run")) runA = c.name;
                else if (n.Contains("walk")) walkA = c.name;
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
            else if (n.Contains("canter")) canter = st.name;
            else if (n.Contains("run")) run = st.name;
            else if (n.Contains("walk")) walk = st.name;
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
            Destroy(r.gameObject);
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
        BattleManager.TintTeam(rider, e.team);   // the rider keeps his own materials, in team colours
        rider.transform.rotation = transform.rotation;   // face the horse's forward, not the bone's axes
        // place him by measurement: his lowest point sits just above the chest bone
        Bounds b = new Bounds(); bool has = false;
        foreach (var r in rider.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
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
                      " top " + b.max.y.ToString("F2") + " -> bottom now " +
                      (chest.position.y + SeatClear).ToString("F2"));
    }

    // the same world-axis trick the old rig used: a rotation about the unit's own right axis,
    // converted into the part's parent space, so it swings forward whichever way the unit faces
    static void SwingAbout(Transform t, Quaternion baseQ, Vector3 worldAxis, float deg)
    {
        if (t == null || t.parent == null) return;
        Vector3 axisParent = Quaternion.Inverse(t.parent.rotation) * worldAxis;
        t.localRotation = Quaternion.AngleAxis(deg, axisParent) * baseQ;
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
            Play(moveClip, 0.16f);
            if (player != null && moveClip != null)
            {
                var stt = player[moveClip];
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
