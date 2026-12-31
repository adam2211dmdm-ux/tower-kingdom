using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkLeakProbe -tkPhase before|after (2026-12-25, Instinct 186658):
// memory-leak measurement. Same full-plan + unbounded auto-train +
// speedMul 60 shape as TKPerfAudit -tkPerfMatch (the run whose RSS
// climbed ~20 MB per waited-second with a flat entity count), but
// bounded to ~40 real seconds and sampling, every ~4 real seconds:
// RSS, GC heap, Unity total allocated/reserved, mono used/reserved,
// and a census of live Unity objects by type (GameObject / Material /
// Mesh / Texture2D / Renderer / ParticleSystem / AudioClip /
// MeshFilter) so the growing type names itself. Same driver and same
// measurement before and after the fix. Inert without its arg.
// No APK, sends nothing, no phone test.
public class TKLeakProbe : MonoBehaviour
{
    static string phase = "before";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        bool on = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-tkLeakProbe") on = true;
            if (args[i] == "-tkPhase" && i + 1 < args.Length) phase = args[i + 1];
        }
        if (!on) return;
        var go = new GameObject("TKLeakProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<TKLeakProbe>();
    }
    static string F(float v) { return v.ToString("F1"); }
    static long MB(long b) { return b / (1024 * 1024); }

    void Sample(GameBootstrap game, float realT, int frames)
    {
        long rss = 0;
        try { rss = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64; } catch { }
        int alive = 0, dead = 0;
        foreach (var e in game.battle.entities) { if (e.Alive) alive++; else dead++; }
        int sceneTransforms = 0;
        foreach (var root in game.gameObject.scene.GetRootGameObjects())
            sceneTransforms += root.GetComponentsInChildren<Transform>(true).Length;
        Debug.Log("[LEAK]|SAMPLE|phase=" + phase
            + "|real=" + F(realT) + "|frames=" + frames
            + "|rssMB=" + MB(rss)
            + "|gcMB=" + MB(System.GC.GetTotalMemory(false))
            + "|unityAllocMB=" + MB(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong())
            + "|unityReservedMB=" + MB(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong())
            + "|monoUsedMB=" + MB(UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong())
            + "|monoHeapMB=" + MB(UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong())
            + "|entities=" + game.battle.entities.Count + "|alive=" + alive
            + "|deadRetained=" + dead + "|deadReleased=" + game.battle.deadReleased
            + "|sceneTransforms=" + sceneTransforms
            + "|gameObjects=" + Resources.FindObjectsOfTypeAll<GameObject>().Length
            + "|materials=" + Resources.FindObjectsOfTypeAll<Material>().Length
            + "|meshes=" + Resources.FindObjectsOfTypeAll<Mesh>().Length
            + "|textures=" + Resources.FindObjectsOfTypeAll<Texture2D>().Length
            + "|renderTextures=" + Resources.FindObjectsOfTypeAll<RenderTexture>().Length
            + "|renderers=" + Resources.FindObjectsOfTypeAll<Renderer>().Length
            + "|meshFilters=" + Resources.FindObjectsOfTypeAll<MeshFilter>().Length
            + "|particleSystems=" + Resources.FindObjectsOfTypeAll<ParticleSystem>().Length
            + "|audioClips=" + Resources.FindObjectsOfTypeAll<AudioClip>().Length
            + "|audioSources=" + Resources.FindObjectsOfTypeAll<AudioSource>().Length
            + "|textMeshes=" + Resources.FindObjectsOfTypeAll<TextMesh>().Length
            + "|canvases=" + Resources.FindObjectsOfTypeAll<Canvas>().Length);
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[LEAK] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        game.battle.fogOff = true;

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
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
            {
                var e = game.PlaceBuilding(team, step.Item1 == "FIRST" ? first : step.Item1,
                              new Vector3(step.Item2, 0, s * step.Item3));
                if (e != null) e.constructT = 0;
            }
            var w = game.PlaceBuilding(team, "waterworks", new Vector3(24f, 0, s * 74f));
            if (w != null) w.constructT = 0;
            var wl = game.PlaceBuilding(team, "wall", new Vector3(36f, 0, s * 18f));
            if (wl != null) wl.constructT = 0;
            yield return null;
        }
        for (int i = 0; i < 5; i++) yield return null;
        var cam = game.Cam;
        cam.transform.position = new Vector3(58, 30, -28);
        cam.transform.LookAt(new Vector3(8, 0, -66), Vector3.up);
        Debug.Log("[LEAK] BEGIN phase=" + phase + " entities=" + game.battle.entities.Count);
        System.GC.Collect();
        yield return null;

        float t0 = Time.realtimeSinceStartup;
        int frame0 = Time.frameCount;
        Sample(game, 0f, 0);
        game.battle.speedMul = 60f;
        game.battle.running = true;
        float lastSample = 0f;
        while (Time.realtimeSinceStartup - t0 < 40f && !game.battle.over)
        {
            game.battle.elixirP = 5000f;
            foreach (var d in UnitDef.DefsFor(game.playerCiv)) game.battle.TryTrain(0, d);
            yield return new WaitForSecondsRealtime(0.8f);
            float realT = Time.realtimeSinceStartup - t0;
            if (realT - lastSample >= 4f)
            {
                lastSample = realT;
                Sample(game, realT, Time.frameCount - frame0);
            }
        }
        game.battle.running = false;
        Sample(game, Time.realtimeSinceStartup - t0, Time.frameCount - frame0);
        // force a full GC + unload, then sample again: what survives is retained
        System.GC.Collect();
        var op = Resources.UnloadUnusedAssets();
        while (!op.isDone) yield return null;
        System.GC.Collect();
        yield return null;
        Sample(game, Time.realtimeSinceStartup - t0, Time.frameCount - frame0);
        Debug.Log("[LEAK] DONE phase=" + phase);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
