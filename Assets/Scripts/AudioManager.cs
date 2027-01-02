using UnityEngine;
using System.Collections.Generic;

// Audio engine for Tower Kingdom.
//
//   * four buses (master, music, sfx, voice), each with its own volume
//   * one entry point: PlayId("cbt_melee_body") -> AudioCatalog row -> file name
//   * licence gate: a row without an approved licence never plays, no fallback
//   * repetition control, per-sound voice caps, priority-based dropping
//   * music ducks under voice and under combat, then recovers
//
// Every number here is a constant so the map (AUDIO-MAP-AR.md) and this file
// cannot drift apart. Reasons for the numbers are in the map.
public static class AudioManager
{
    // ---- limits ----
    public const int SfxVoices = 12;            // simultaneous one-shots
    public const int StartsPerFrame = 3;        // new one-shots started per frame
    public const int PendingCap = 16;           // overflow waits one frame, sorted by priority
    public const int LoopVoices = 6;            // ambience + war drums + construct/tank/cavalry loops (Adam approved all 58 sounds 2026-12-27, all wired)

    // ---- ducking ----
    public const float DuckUnderVoice = 0.45f;  // -7 dB
    public const float DuckUnderCombat = 0.65f; // -3.7 dB
    public const float DuckAttack = 0.12f;      // seconds to duck
    public const float DuckRelease = 0.90f;     // seconds to recover
    public const float CombatStartsPerSecond = 6f;

    // Development switch: when true, the old generated tones in SoundFx still
    // play for cues the catalogue cannot serve. Off by default, so a missing or
    // unlicensed file is silence and never a synthesized stand-in.
    // static readonly, not const: a const false lets the compiler prove the
    // tone switch in SoundFx unreachable and emit a CS0162 warning for every
    // statement in it, which reads as a broken project in a first build.
    public static readonly bool LegacyToneFallback = false;

    public const bool AutoMusic = true;         // menu/battle theme follow the match state
    public static bool MusicExplicit;           // an explicit PlayMusic wins over AutoMusic

    // Muse, 24 Dec: nothing audible before the player interacts or enters a match.
    // The mixer boots before any scene object exists, so the gate lives here and not
    // in the UI: every play path checks it, and it latches on the first touch or when
    // a match starts. It never goes back to false.
    public static bool Armed;
    public static void Arm() { Armed = true; }

    const string ClipFolder = "Audio/";
    const string PrefMaster = "aud_master";
    const string PrefMusic = "aud_music";
    const string PrefSfx = "aud_sfx";
    const string PrefVoice = "aud_voice";

    static bool ready;
    static Transform root;
    static System.Random rnd = new System.Random(20261224);

    static AudioSource[] sfx = new AudioSource[SfxVoices];
    static string[] sfxId = new string[SfxVoices];

    static AudioSource[] mus = new AudioSource[2];
    static float[] musVol = new float[2];
    static float[] musTo = new float[2];
    static float[] musGain = new float[2];
    static string[] musIdOf = new string[2];
    static int musOn = -1;
    static int musLast = -1;
    static float musFade = 1.4f;

    static AudioSource[] voc = new AudioSource[2];
    static int vocIx;
    // rank of the line now playing, so a warning can cut an acknowledgement (Kesho 2026-12-30
    // 07:10 EET via main: a warning interrupts, an acknowledgement never queues)
    static int vocRank;

    static AudioSource tapSrc;                 // Instinct 188627: the one building-tap voice
    static AudioSource[] loop = new AudioSource[LoopVoices];
    static string[] loopId = new string[LoopVoices];
    static float[] loopScale = new float[LoopVoices];   // per-loop volumeScale from PlayId (1 = catalogue gain); set on every StartLoop, reset on stop
    static int loopIx;

    static float[] lastPlay;
    static int[] live;
    static bool[] missLogged;
    static Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    static Dictionary<string, int> index = new Dictionary<string, int>();
    static List<string> noSuch = new List<string>();

    static float volMaster = 1f, volMusic = 0.8f, volSfx = 1f, volVoice = 1f;
    static float duck = 1f, rate, combatOverride;
    static int budgetFrame = -1;
    static int startsThisFrame;

    static string[] pendId = new string[PendingCap];
    static float[] pendVol = new float[PendingCap];
    static int[] pendPri = new int[PendingCap];
    static int pendN;

    static float overSince = -1f, musicPoll;

    // ------------------------------------------------------------------ setup
    // The mixer starts with the app, before any scene object exists, so a sound
    // asked for on the very first frame already has a bus to play on.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (ready) return;
        Init(null);
    }

    // Read-only, so a diagnostic can print it from outside without the member leaving this class
    // (main, 2027-01-02 14:50 EET).
    public static bool Ready { get { return ready; } }

    // An activity recreate keeps the process and the statics alive while the objects they guard
    // are destroyed. `ready` staying true meant the second launch had no audio host at all and the
    // game never came back. Reset on every Awake; it costs one object creation (main, 2027-01-02
    // 14:50 EET).
    public static void ResetForRecreate() { ready = false; root = null; }

    public static void Init(GameObject host)
    {
        if (ready) return;
        ready = true;

        GameObject go = new GameObject("Audio");
        if (host != null) go.transform.SetParent(host.transform, false);
        else UnityEngine.Object.DontDestroyOnLoad(go);
        root = go.transform;
        go.AddComponent<AudioDriver>();

        for (int i = 0; i < SfxVoices; i++) sfx[i] = NewSource(root, "Sfx" + i, false);
        for (int i = 0; i < 2; i++) mus[i] = NewSource(root, "Music" + i, true);
        for (int i = 0; i < 2; i++) voc[i] = NewSource(root, "Voice" + i, false);
        for (int i = 0; i < LoopVoices; i++) loop[i] = NewSource(root, "Loop" + i, true);
        tapSrc = NewSource(root, "BuildingTap", false);

        volMaster = PlayerPrefs.GetFloat(PrefMaster, 1f);
        volMusic = PlayerPrefs.GetFloat(PrefMusic, 0.8f);
        volSfx = PlayerPrefs.GetFloat(PrefSfx, 1f);
        volVoice = PlayerPrefs.GetFloat(PrefVoice, 1f);

        int n = AudioCatalog.All.Length;
        lastPlay = new float[n];
        live = new int[n];
        missLogged = new bool[n];
        for (int i = 0; i < n; i++)
        {
            lastPlay[i] = -999f;
            index[AudioCatalog.All[i].id] = i;
        }

        int ok = 0, no = 0;
        for (int i = 0; i < n; i++)
        {
            if (AudioCatalog.All[i].Approved) ok++; else no++;
        }
        Debug.Log("Audio: " + n + " catalogue entries, " + ok + " licensed and playable, "
                  + no + " silent until a licensed file lands.");
    }

    static AudioSource NewSource(Transform parent, string name, bool looping)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = looping;
        s.spatialBlend = 0f;
        s.dopplerLevel = 0f;
        s.volume = 0f;
        return s;
    }

    // ------------------------------------------------------------------ buses
    static string PrefKey(AudioBus bus)
    {
        if (bus == AudioBus.Master) return PrefMaster;
        if (bus == AudioBus.Music) return PrefMusic;
        if (bus == AudioBus.Sfx || bus == AudioBus.Ui) return PrefSfx;
        return PrefVoice;
    }

    public static void SetVolume(AudioBus bus, float v)
    {
        v = Mathf.Clamp01(v);
        if (bus == AudioBus.Master) volMaster = v;
        else if (bus == AudioBus.Music) volMusic = v;
        else if (bus == AudioBus.Sfx || bus == AudioBus.Ui) volSfx = v;
        else volVoice = v;
        PlayerPrefs.SetFloat(PrefKey(bus), v);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    public static float GetVolume(AudioBus bus)
    {
        if (bus == AudioBus.Master) return volMaster;
        if (bus == AudioBus.Music) return volMusic;
        if (bus == AudioBus.Sfx || bus == AudioBus.Ui) return volSfx;
        return volVoice;
    }

    // ------------------------------------------------------------ entry point
    // The one place a sound is asked for. The id is the catalogue row, and the
    // row names the source file; nothing plays that is not in the catalogue.
    public static bool PlayId(string id, float volumeScale = 1f)
    {
        if (!ready || id == null || id.Length == 0) return false;
        if (!Armed) return false;              // gate: silence until the first interaction

        int ix;
        if (!index.TryGetValue(id, out ix))
        {
            if (!noSuch.Contains(id)) { noSuch.Add(id); Debug.LogWarning("Audio: no catalogue entry for \"" + id + "\""); }
            return false;
        }

        SoundDef d = AudioCatalog.All[ix];
        if (!d.Approved) return false;                 // licence gate: silent, never a stand-in

        AudioClip c = Clip(ix);
        if (c == null) return false;

        if (d.bus == AudioBus.Voice) return StartVoice(ix, c, volumeScale);
        if (d.loop) return StartLoop(ix, c, volumeScale);

        float now = Time.unscaledTime;
        if (now - lastPlay[ix] < d.minInterval) return false;       // same sound too soon
        if (live[ix] >= Mathf.Max(1, d.maxVoices)) return false;    // same sound already at its cap

        NewFrame();
        if (startsThisFrame >= StartsPerFrame) { Enqueue(ix, volumeScale, d.priority); return true; }
        StartOne(ix, c, volumeScale);
        return true;
    }

    // Instinct 188627 (Adam: a distinct sound per building on tap): one UI
    // voice only - opening another building cuts the previous tap sound,
    // level is fixed (no distance, no jitter). Kit sounds already in the
    // catalogue are reused for the kinds without their own file yet;
    // hospital/farm/fishery/hunterhut/meatstore/dragonroost play
    // Instinct's own bld_<kind>_tap files (hospital's file arrived after
    // 188627, so the temporary ui_upgrade is not used). Returns false for
    // kinds with no mapped sound (archertower/cookhouse/wall/...) so the
    // caller can fall back; the previous tap is cut either way. The
    // licence gate still applies: a row without an approved licence is
    // silent, never a stand-in.
    public static bool PlayBuildingTap(string kind)
    {
        if (!ready || kind == null) return false;
        if (tapSrc != null) tapSrc.Stop();     // cut whatever building was open
        string id; float pitch = 1f, maxDur = 0f;
        switch (kind)
        {
            case "sawmill":    id = "eco_chop_wood"; break;
            case "elixirmine":   id = "eco_mine_iron"; break;
            case "forge":
            case "knighthall": id = "cbt_melee_stone"; pitch = 0.85f; break; // stone hammering, pitched down a little
            case "barracks":   id = "cbt_war_horn"; maxDur = 0.5f; break;     // short, half a second
            case "archery":    id = "cbt_arrow_shot"; break;
            case "king":
            case "centralcastle": id = "cbt_king_slam"; break;
            case "port":       id = "cbt_ship_cannon"; break;
            case "elixirstore":  id = "eco_gold_tick"; break;
            case "waterworks": id = "bld_tank_fill"; break; // loop row, played once here, not looped
            case "hospital": case "farm": case "fishery":
            case "hunterhut": case "meatstore": case "dragonroost":
            // the four the audio fill covered (Kesho, 2026-12-29): before this they fell through to
            // `return false` and the tap was silent even though the building was tappable
            case "bowworkshop": case "cookhouse": case "archertower": case "wall":
                id = "bld_" + kind + "_tap"; break;
            default: return false;
        }
        if (!Armed || tapSrc == null) return true;   // mapped, just gated
        int ix;
        if (!index.TryGetValue(id, out ix)) return true;
        SoundDef d = AudioCatalog.All[ix];
        if (!d.Approved) return true;                // licence gate: silent
        AudioClip c = Clip(ix);
        if (c == null) return true;
        tapSrc.clip = c;
        tapSrc.loop = false;
        tapSrc.pitch = pitch;
        tapSrc.volume = Mathf.Clamp01(d.gain * volSfx * volMaster);
        tapSrc.Play();
        // Instinct 188895: a row's maxDur trims playback (bld_tank_fill = 1 s),
        // the file itself is never changed. The tap's own cap wins when shorter.
        float cap = d.maxDur > 0f && (maxDur <= 0f || d.maxDur < maxDur) ? d.maxDur : maxDur;
        if (cap > 0f) tapSrc.SetScheduledEndTime(AudioSettings.dspTime + cap);
        lastPlay[ix] = Time.unscaledTime;
        return true;
    }

    // Every catalogue row's clip is loaded once and counted, so a build can say in one line that
    // the whole set is present - the check the audio remaster was installed against
    // (Kesho, 2026-12-29). Returns how many rows have no file.
    public static int AuditClips()
    {
        if (!ready) return -1;
        int missing = 0, approved = 0, pending = 0;
        // AudioCatalog.All is an array, not a List: .Length, not .Count (run 52491637211, CS1061)
        // Only an APPROVED row needs a file. A pending row has no licence yet and is silent on
        // purpose (the boot line says "silent until a licensed file lands"), so counting it as a
        // missing clip would make the check fail every run and say nothing true.
        for (int i = 0; i < AudioCatalog.All.Length; i++)
        {
            if (!AudioCatalog.All[i].Approved) { pending++; continue; }
            approved++;
            if (Clip(i) == null) missing++;
        }
        Debug.Log("[TKAUDIO] catalogue=" + AudioCatalog.All.Length + " approved=" + approved +
                  " approvedMissing=" + missing + " pending=" + pending +
                  " files=" + clipCache.Count);
        return missing;
    }

    static AudioClip Clip(int ix)
    {
        SoundDef d = AudioCatalog.All[ix];
        AudioClip c;
        if (clipCache.TryGetValue(d.file, out c)) return c;
        c = Resources.Load<AudioClip>(ClipFolder + d.file);
        if (c == null)
        {
            if (!missLogged[ix])
            {
                missLogged[ix] = true;
                Debug.LogWarning("Audio: file missing for " + d.id + " (" + ClipFolder + d.file + ")");
            }
            return null;
        }
        clipCache[d.file] = c;
        return c;
    }

    static float Jitter(float amount)
    {
        if (amount <= 0f) return 0f;
        return (float)(rnd.NextDouble() * 2.0 - 1.0) * amount;
    }

    static int FreeSlot(int priority)
    {
        for (int i = 0; i < SfxVoices; i++) if (sfxId[i] == null) return i;

        int worst = -1, worstPri = 99;
        float worstLeft = 999f;
        for (int i = 0; i < SfxVoices; i++)
        {
            if (sfxId[i] == null) continue;
            SoundDef od = AudioCatalog.Get(sfxId[i]);
            int p = od != null ? od.priority : 1;
            float left = sfx[i].clip != null ? sfx[i].clip.length - sfx[i].time : 0f;
            if (p < worstPri || (p == worstPri && left < worstLeft))
            {
                worstPri = p; worst = i; worstLeft = left;
            }
        }
        if (worst >= 0 && worstPri < priority) { Release(worst); return worst; }
        return -1;   // everything busy is at least as important: drop the new one
    }

    static void StartOne(int ix, AudioClip c, float volumeScale)
    {
        SoundDef d = AudioCatalog.All[ix];
        int slot = FreeSlot(d.priority);
        if (slot < 0) return;

        AudioSource s = sfx[slot];
        s.Stop();
        cutT[slot] = 0f;          // a reused slot never inherits an unfinished fade
        s.clip = c;
        s.loop = false;
        s.pitch = 1f + Jitter(d.pitchVar);
        s.volume = Mathf.Clamp01(d.gain * volumeScale * (1f + Jitter(d.volVar)) * volSfx * volMaster);
        s.Play();
        if (d.maxDur > 0f) s.SetScheduledEndTime(AudioSettings.dspTime + d.maxDur);

        sfxId[slot] = d.id;
        live[ix] = live[ix] + 1;
        lastPlay[ix] = Time.unscaledTime;
        startsThisFrame = startsThisFrame + 1;
        rate = rate + 1f;
    }

    static void Release(int slot)
    {
        if (sfxId[slot] == null) return;
        int ix;
        if (index.TryGetValue(sfxId[slot], out ix)) live[ix] = Mathf.Max(0, live[ix] - 1);
        sfxId[slot] = null;
    }

    static void NewFrame()
    {
        if (Time.frameCount == budgetFrame) return;
        budgetFrame = Time.frameCount;
        startsThisFrame = 0;
        FlushPending();
    }

    static void Enqueue(int ix, float vol, int pri)
    {
        if (pendN < PendingCap)
        {
            pendId[pendN] = AudioCatalog.All[ix].id;
            pendVol[pendN] = vol;
            pendPri[pendN] = pri;
            pendN++;
            return;
        }
        int worst = -1, wp = 99;
        for (int i = 0; i < pendN; i++) if (pendPri[i] < wp) { wp = pendPri[i]; worst = i; }
        if (worst >= 0 && wp < pri)
        {
            pendId[worst] = AudioCatalog.All[ix].id;
            pendVol[worst] = vol;
            pendPri[worst] = pri;
        }
    }

    static void FlushPending()
    {
        if (pendN == 0) return;
        for (int i = 0; i < pendN; i++)
            for (int j = i + 1; j < pendN; j++)
                if (pendPri[j] > pendPri[i])
                {
                    string ti = pendId[i]; pendId[i] = pendId[j]; pendId[j] = ti;
                    float tv = pendVol[i]; pendVol[i] = pendVol[j]; pendVol[j] = tv;
                    int tp = pendPri[i]; pendPri[i] = pendPri[j]; pendPri[j] = tp;
                }
        int n = pendN;
        pendN = 0;
        for (int i = 0; i < n; i++)
        {
            if (startsThisFrame >= StartsPerFrame) break;   // the rest are dropped, lowest priority last
            int ix;
            if (!index.TryGetValue(pendId[i], out ix)) continue;
            if (!AudioCatalog.All[ix].Approved) continue;
            if (Time.unscaledTime - lastPlay[ix] < AudioCatalog.All[ix].minInterval) continue;
            if (live[ix] >= Mathf.Max(1, AudioCatalog.All[ix].maxVoices)) continue;
            AudioClip c = Clip(ix);
            if (c == null) continue;
            StartOne(ix, c, pendVol[i]);
        }
    }

    // ---------------------------------------------------------------- voice
    static bool VoiceBusy()
    {
        for (int i = 0; i < voc.Length; i++) if (voc[i].isPlaying) return true;
        return false;
    }

    static bool StartVoice(int ix, AudioClip c, float volumeScale)
    {
        SoundDef d = AudioCatalog.All[ix];
        float now = Time.unscaledTime;
        if (now - lastPlay[ix] < d.minInterval) return false;
        if (VoiceBusy())
        {
            // A line never queues. A higher-ranked line cuts the one playing; anything else is
            // dropped. The catalogue carries the rank: acknowledgements 4, warnings and the
            // single lines 6.
            if (d.priority <= vocRank) return false;
            for (int i = 0; i < voc.Length; i++) if (voc[i] != null) voc[i].Stop();
        }

        AudioSource s = voc[vocIx];
        vocIx = (vocIx + 1) % voc.Length;
        s.Stop();
        s.clip = c;
        s.pitch = 1f;
        s.volume = Mathf.Clamp01(d.gain * volumeScale * volVoice * volMaster);
        s.Play();
        lastPlay[ix] = now;
        vocRank = d.priority;
        return true;
    }

    // ---------------------------------------------------------------- loops
    // Loops that must not be stolen while they are running: the battle bed and the
    // war drums are the two highest-priority ambience loops. No ducking between
    // them; Adam did not ask for a mix decision, so both simply play.
    // ---- battle bed (Adam): gain = base * engagement * proximity, clamped.
    // Engagement is the square root of the engaged count so the first few units are
    // what the ear notices; proximity falls to 0.35 as the camera pulls out, which
    // reads as stepping away from a fight rather than as a fader.
    public static int BattleEngaged;            // units currently engaged, set by the battle each frame
    public static float BattleCamDist = 40f;    // camera distance from the focus, set by the camera
    public static float BattleBedGain()
    {
        float e = Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(0, BattleEngaged) / 24f));
        float p = Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(Mathf.InverseLerp(28f, 60f, BattleCamDist))); // far end 60: the camera tops out at 59.2, so pull-back reaches 0.35
        return 0.30f * e * p;   // base 0.30 stays under the music's 0.65 and under every alert
    }

    static bool ProtectedLoop(string id)
    {
        return id == "wld_amb_battle" || id == "wld_war_drums";
    }
    static bool StartLoop(int ix, AudioClip c, float volumeScale = 1f)
    {
        SoundDef d = AudioCatalog.All[ix];
        // Already looping: keep playing, but take the caller's latest scale
        // (Battle re-asks every frame / 4 Hz while the loop condition holds).
        for (int i = 0; i < LoopVoices; i++) if (loopId[i] == d.id) { loopScale[i] = volumeScale; return true; }

        int slot = -1;
        for (int i = 0; i < LoopVoices; i++) if (loopId[i] == null) { slot = i; break; }
        if (slot < 0)
        {
            // Adam: the battle bed and the war drums exist for the fight, so they are
            // the last loops to lose their voice. World ambience gives up first. If
            // every slot is protected, fall back to round-robin rather than refuse.
            slot = loopIx;
            for (int i = 0; i < LoopVoices; i++)
            {
                int k = (loopIx + i) % LoopVoices;
                if (!ProtectedLoop(loopId[k])) { slot = k; break; }
            }
            loopIx = (slot + 1) % LoopVoices;
            loop[slot].Stop();
            loopId[slot] = null;
            loopScale[slot] = 1f;
        }
        AudioSource s = loop[slot];
        s.clip = c;
        s.loop = true;
        s.pitch = 1f;
        s.volume = Mathf.Clamp01(d.gain * volumeScale * (d.bus == AudioBus.Music ? volMusic : volSfx) * volMaster);
        s.Play();
        loopId[slot] = d.id;
        loopScale[slot] = volumeScale;
        return true;
    }

    public static void StopLoop(string id)
    {
        for (int i = 0; i < LoopVoices; i++)
            if (loopId[i] == id)
            {
                loop[i].Stop();
                loopId[i] = null;
                loopScale[i] = 1f;
            }
    }

    // A one-shot can be cut too, not only a loop. The chest opening runs longer than the reveal
    // panel (the legendary clip is 2.5 s against a 1.6 s reveal), so leaving the screen mid-reveal
    // has to silence it. The ramp is applied in Tick, so the cut never clicks.
    static float[] cutT = new float[SfxVoices];
    static float[] cutDur = new float[SfxVoices];
    static float[] cutV0 = new float[SfxVoices];

    public static void StopId(string id, float fade = 0.12f)
    {
        if (id == null || id.Length == 0) return;
        StopLoop(id);
        if (!ready) return;
        for (int i = 0; i < SfxVoices; i++)
        {
            if (sfxId[i] != id || sfx[i] == null || !sfx[i].isPlaying) continue;
            if (fade <= 0f) { sfx[i].Stop(); Release(i); continue; }
            cutV0[i] = sfx[i].volume;
            cutDur[i] = fade;
            cutT[i] = fade;
        }
    }

    public static void StopAllLoops()
    {
        for (int i = 0; i < LoopVoices; i++)
        {
            loop[i].Stop();
            loopId[i] = null;
            loopScale[i] = 1f;
        }
    }

    // Match exit (EndMatch / quit-to-home): Battle.Update stops running when
    // the match ends, so the in-match stop conditions for these four loops
    // never fire again and they would loop over the result/home screens.
    // Stop them here and clear the engagement edge state, so the next match
    // gets its horn/shout/drums rising edge instead of inheriting a stale
    // wasEngaged. The ambience bed is not touched: callers keep their
    // SetAmbience(null). In-match behaviour is unchanged.
    public static void StopBattleLoops()
    {
        BattleEngaged = 0;
        wasEngaged = false;
        combatOverride = 0f;
        if (!ready) return;
        StopLoop("wld_war_drums");
        StopLoop("bld_construct_loop");
        StopLoop("bld_burning_loop");
        StopLoop("bld_tank_fill");
        StopLoop("unt_cavalry_gallop");
    }

    // Muse, 24 Dec: ONE ambience at a time, never four. The game asks for a choice every
    // frame; changing the choice stops the bed that was playing and starts the new one, and
    // asking for the same bed twice does nothing. That makes "four beds at once" impossible
    // by construction rather than by everybody remembering to stop the others.
    public static string CurrentAmbience;
    const string SeaBed = "wld_amb_sea";

    public static void SetAmbience(string id)
    {
        if (id == CurrentAmbience) return;
        if (CurrentAmbience != null) StopLoop(CurrentAmbience);
        CurrentAmbience = null;
        if (id == null) return;
        if (PlayId(id)) { CurrentAmbience = id; return; }
        // A bed the catalogue refuses (no verified licence) falls back to the sea, which is
        // the one world bed licensed today, so a missing licence never leaves the arena
        // silent. The forest and the river are wired but closed until their licence lands.
        if (id != SeaBed && PlayId(SeaBed)) CurrentAmbience = SeaBed;
    }

    // ---------------------------------------------------------------- music
    public static bool PlayMusic(string id, float fade = 1.4f)
    {
        // An explicit choice wins over the automatic theme, but only when the
        // track actually starts: a missing or unlicensed file must not silence
        // the automatic music as a side effect.
        bool started = StartMusic(id, fade);
        if (started) MusicExplicit = true;
        return started;
    }

    static bool StartMusic(string id, float fade)
    {
        if (!ready) return false;
        if (!Armed) return false;              // gate: the theme cannot start on its own at launch
        if (id == null || id.Length == 0 || !index.ContainsKey(id)) return false;
        SoundDef d = AudioCatalog.Get(id);
        if (d == null || !d.Approved) return false;
        AudioClip c = Clip(index[id]);
        if (c == null) return false;

        if (musOn >= 0 && mus[musOn].clip == c && mus[musOn].isPlaying) return true;

        int next = musLast == 0 ? 1 : 0;
        musFade = Mathf.Max(0.05f, fade);
        if (musOn >= 0) musTo[musOn] = 0f;

        mus[next].Stop();
        mus[next].clip = c;
        mus[next].loop = true;
        mus[next].volume = 0f;
        mus[next].Play();
        musVol[next] = 0f;
        musTo[next] = 1f;
        musGain[next] = d.gain;
        musIdOf[next] = d.id;
        musOn = next;
        musLast = next;
        return true;
    }

    public static void StopMusic(float fade = 0.8f)
    {
        MusicExplicit = true;
        musFade = Mathf.Max(0.05f, fade);
        if (musOn >= 0) musTo[musOn] = 0f;
        musOn = -1;
    }

    static void ApplyMusicVolume()
    {
        for (int i = 0; i < 2; i++)
        {
            if (mus[i]==null || !mus[i].isPlaying) continue;
            mus[i].volume = Mathf.Clamp01(musVol[i] * musGain[i] * volMusic * volMaster * duck);
        }
    }

    // ---------------------------------------------------------------- ducking
    public static void SetCombatIntensity(float v)
    {
        combatOverride = Mathf.Clamp01(v);
    }

    public static float MusicDuck { get { return duck; } }

    // ------------------------------------------------------------------ tick
    static bool wasEngaged;
    public static void Tick(float dt)
    {
        if (!ready) return;
        if (dt <= 0f) dt = 0.016f;
        NewFrame();   // pending one-shots drain next frame even with no new PlayId (audit BUG-5)
        // War drums + horn + shout follow real engagement only (Adam: battle
        // sound only while fighting). Rising edge = horn and shout once;
        // drums loop while engaged and stop when the fight ends.
        bool engagedNow = BattleEngaged > 0;
        if (engagedNow && !wasEngaged) { PlayId("cbt_war_horn"); PlayId("cbt_attack_shout"); PlayId("wld_war_drums"); }
        if (!engagedNow && wasEngaged) StopLoop("wld_war_drums");
        wasEngaged = engagedNow;

        for (int i = 0; i < SfxVoices; i++)
        {
            if (cutT[i] <= 0f) continue;
            cutT[i] -= dt;
            if (cutT[i] <= 0f) { cutT[i] = 0f; sfx[i].Stop(); Release(i); cutV0[i] = 0f; }
            else sfx[i].volume = cutV0[i] * (cutT[i] / Mathf.Max(0.001f, cutDur[i]));
        }

        for (int i = 0; i < SfxVoices; i++)
            if (sfxId[i] != null && !sfx[i].isPlaying) Release(i);

        for (int i = 0; i < 2; i++)
        {
            if (mus[i]==null || !mus[i].isPlaying) continue;
            if (Mathf.Abs(musVol[i] - musTo[i]) > 0.001f)
            {
                musVol[i] = Mathf.MoveTowards(musVol[i], musTo[i], dt / musFade);
                if (musVol[i] <= 0.001f && musTo[i] <= 0f)
                {
                    mus[i].Stop();
                    musVol[i] = 0f;
                }
            }
        }

        rate = rate * Mathf.Exp(-dt);   // start rate decays with a 1 s time constant
        bool voiceOn = VoiceBusy();
        bool combat = rate >= CombatStartsPerSecond || combatOverride > 0.5f;
        float target = voiceOn ? DuckUnderVoice : (combat ? DuckUnderCombat : 1f);
        float step = target < duck ? dt / DuckAttack : dt / DuckRelease;
        duck = Mathf.MoveTowards(duck, target, step);

        ApplyMusicVolume();

        for (int i = 0; i < LoopVoices; i++)
            if (loopId[i] != null)
            {
                SoundDef ld = AudioCatalog.Get(loopId[i]);
                if (ld != null)
                {
                    // The battle bed is not a fixed level: it follows how big the
                    // fight is and how close the camera is (Adam). Everything else
                    // keeps its catalogue gain.
                    float g = loopId[i] == "wld_amb_battle" ? BattleBedGain() : ld.gain;
                    loop[i].volume = Mathf.Clamp01(g * loopScale[i] * (ld.bus == AudioBus.Music ? volMusic : volSfx) * volMaster);
                    // Instinct 188895: a trimmed loop repeats only its first
                    // maxDur seconds (bld_tank_fill = 1 s); file untouched.
                    if (ld.maxDur > 0f && loop[i].isPlaying && loop[i].time >= ld.maxDur)
                        loop[i].time = 0f;
                }
            }

        if (AutoMusic && !MusicExplicit) AutoMusicTick(dt);
    }

    static void AutoMusicTick(float dt)
    {
        musicPoll -= dt;
        if (musicPoll > 0f) return;
        musicPoll = 0.5f;

        GameBootstrap g = GameBootstrap.Instance;
        BattleManager b = g != null ? g.battle : null;
        bool inBattle = b != null && b.running;
        string want = inBattle ? "mus_battle" : "mus_menu";

        if (!inBattle && b != null && b.over)
        {
            if (overSince < 0f) overSince = Time.unscaledTime;
            if (Time.unscaledTime - overSince < 6f) want = null;   // let the result sting finish
        }
        else overSince = -1f;

        if (want != null && want != CurrentMusic) StartMusic(want, 1.6f);
    }

    public static string CurrentMusic
    {
        get
        {
            if (musOn < 0) return null;
            return musIdOf[musOn];
        }
    }

    // ------------------------------------------------------ legacy call names
    // Old cue names still used by Battle.cs and GameBootstrap.cs. Each maps to
    // one catalogue id; where one old cue covered several real sounds, the split
    // is listed in AUDIO-MAP-AR.md (the call sites need a one-line change).
    public static bool PlayLegacy(string name)
    {
        switch (name)
        {
            case "click": return PlayId("ui_click");
            case "error": return PlayId("ui_error");
            case "train": return PlayId("unt_train_queued");
            case "spawn": return PlayId("unt_unit_spawn");
            case "hit": return PlayId("cbt_melee_body");
            case "shoot": return PlayId("cbt_arrow_shot");
            case "tower": return PlayId("cbt_tower_arrow");
            case "magic": return PlayId("cbt_magic_cast");
            case "boom": return PlayId("cbt_building_destroyed");
            case "die": return PlayId("cbt_unit_die");
            case "win": return PlayId("fb_win");
            case "lose": return PlayId("fb_lose");
        }
        return false;
    }

    // HitFx (if present) calls this with a weapon class.
    public static bool PlayHit(string weapon)
    {
        switch (weapon)
        {
            case "arrow": return PlayId("cbt_arrow_hit");
            case "siege": return PlayId("cbt_catapult_impact");
            case "magic": return PlayId("cbt_magic_cast");
            case "claw": return PlayId("cbt_dragon_fire");
        }
        return PlayId("cbt_melee_body");
    }

    // ------------------------------------------------------------------ proof
    public static string LicenceReport()
    {
        return string.Join("\n", AudioCatalog.LicenceReport());
    }

    public static void LogLicenceReport()
    {
        string[] lines = AudioCatalog.LicenceReport();
        for (int i = 0; i < lines.Length; i++) Debug.Log("AUDIO " + lines[i]);
    }

    public static string Map()
    {
        return AudioCatalog.Map();
    }
}

// Runs the mixer every frame. Created by AudioManager.Init, never by hand.
public class AudioDriver : MonoBehaviour
{
    void Update()
    {
        // the first touch of any kind opens the gate; a match start opens it too
        if (!AudioManager.Armed && (Input.GetMouseButtonDown(0) || Input.touchCount > 0))
            AudioManager.Arm();
        AudioManager.Tick(Time.unscaledDeltaTime);
    }
}
