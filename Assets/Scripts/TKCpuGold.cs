using UnityEngine;
using System.Collections;

// -tkCpuGold (2026-12-25): runtime verification of CPU starting gold by
// level (Battle.cs StartMatch: elixirC=1000f+500f*Clamp(cpuLevel,1,5),
// player elixirP=1500). Patch-161 round verified this by source+arithmetic
// only; this harness actually starts matches headless and reads the fields
// back synchronously in the same call stack, before any Update tick can
// add passive gold or the AI can spend.
//   Row 1: full real entry path game.StartBattle() (cpuLevel derived by
//          GameBootstrap from campaignStage/trophies), read on return.
//   Rows 2-8: battle.cpuLevel set to 0..6 exactly as GameBootstrap sets it
//          before battle.StartMatch(), read on return. 0 and 6 are the
//          clamp edges. running=false + two yielded frames between rows
//          so BuildArena's deferred Destroy calls flush.
// Inert without the arg. Harness only; no game code touched.
public class TKCpuGold : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a != "-tkCpuGold") continue;
            var go = new GameObject("TKCpuGold");
            DontDestroyOnLoad(go);
            go.AddComponent<TKCpuGold>();
            return;
        }
    }

    static float ExpectedCpu(int level)
    {
        return 1000f + 500f * Mathf.Clamp(level, 1, 5);
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[CPUGOLD] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Debug.Log("[CPUGOLD] BEGIN t=" + Time.time.ToString("F3"));
        int pass = 0, fail = 0;

        // Row 1: real entry path. StartBattle sets cpuLevel itself, then
        // StartMatch, then spawns hunters/workers (no gold spent there).
        game.playerCiv = 0;
        game.StartBattle();
        var b = game.battle;
        if (b == null) { Debug.Log("[CPUGOLD] FATAL no battle after StartBattle"); yield break; }
        float expReal = ExpectedCpu(b.cpuLevel);
        bool okReal = Mathf.Abs(b.elixirC - expReal) < 0.001f
                   && Mathf.Abs(b.elixirP - 1500f) < 0.001f;
        if (okReal) pass++; else fail++;
        Debug.Log("[CPUGOLD] ROW path=StartBattle cpuLevelSetByGame=" + b.cpuLevel
            + " elixirC=" + b.elixirC.ToString("F3")
            + " elixirP=" + b.elixirP.ToString("F3")
            + " expectedC=" + expReal.ToString("F3") + " expectedP=1500.000"
            + " matchElapsed=" + b.matchElapsed.ToString("F3")
            + " entities=" + b.entities.Count
            + " " + (okReal ? "PASS" : "FAIL"));
        b.running = false;
        yield return null; yield return null;

        // Rows 2-8: cpuLevel 0..6 through StartMatch directly.
        for (int level = 0; level <= 6; level++)
        {
            b.cpuLevel = level;
            // poison the fields first so a stale read cannot fake a pass
            b.elixirC = -777f; b.elixirP = -888f;
            b.StartMatch();
            float exp = ExpectedCpu(level);
            bool ok = Mathf.Abs(b.elixirC - exp) < 0.001f
                   && Mathf.Abs(b.elixirP - 1500f) < 0.001f
                   && b.cpuLevel == level;
            if (ok) pass++; else fail++;
            Debug.Log("[CPUGOLD] ROW path=StartMatch cpuLevelSet=" + level
                + " cpuLevelReadBack=" + b.cpuLevel
                + " elixirC=" + b.elixirC.ToString("F3")
                + " elixirP=" + b.elixirP.ToString("F3")
                + " expectedC=" + exp.ToString("F3") + " expectedP=1500.000"
                + " matchElapsed=" + b.matchElapsed.ToString("F3")
                + " entities=" + b.entities.Count
                + " " + (ok ? "PASS" : "FAIL"));
            b.running = false;
            yield return null; yield return null;
        }

        Debug.Log("[CPUGOLD] SUMMARY pass=" + pass + " fail=" + fail + " total=" + (pass + fail));
        Debug.Log("[CPUGOLD] DONE");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
