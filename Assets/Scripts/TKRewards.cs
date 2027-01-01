using UnityEngine;
using System.Collections;

// -tkRewards (main's gate 1, 2026-01-01 14:19 EET): the rewards checks in their own pass, because
// they have never printed once. They live at the end of the long walk, and the walk's process is
// ended by the map-shot coroutine that runs beside it - so the checks were never reached, and that
// was read as "not run" for a day. Here they are the only thing in the pass.
// What is checked, in order, with the numbers printed:
//   1. the match ends when the enemy king falls, not on a clock;
//   2. the result screen credits NOTHING to the wallets;
//   3. the match queued exactly one chest;
//   4. the reveal on the home screen paid exactly what that chest stored, once;
//   5. the queue is back to where it started and nothing pays a second time.
// Inert without its argument.
public class TKRewards : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkRewards") on = true;
        if (!on) return;
        var go = new GameObject("TKRewards");
        DontDestroyOnLoad(go);
        go.AddComponent<TKRewards>();
    }

    GameBootstrap g;
    int fails;
    void Check(string name, bool ok, string nums)
    {
        if (!ok) fails++;
        Debug.Log("[TKRW] " + (ok ? "PASS " : "FAIL ") + name + " | " + nums);
    }

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKRW] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.running = true;
        g.battle.over = false;

        int cups0 = g.TrophiesForTest, coins0 = g.CoinsForTest, gems0 = g.GemsForTest;
        int chest0 = TKChest.Count;
        float len0 = g.battle.matchElapsed;
        Debug.Log("[TKRW] BEFORE cups=" + cups0 + " coins=" + coins0 + " gems=" + gems0
            + " chests=" + chest0 + " matchSeconds=" + len0.ToString("F0"));

        Entity king = null;
        foreach (var e in g.battle.entities) if (e != null && e.kind == "king" && e.team == 1 && e.Alive) king = e;
        if (king == null) { Debug.Log("[TKRW] FATAL no enemy king"); yield break; }
        g.battle.ForceKill(king);
        float waited = 0f;
        while (!g.battle.over && waited < 8f) { yield return new WaitForSeconds(0.4f); waited += 0.4f; }
        Debug.Log("[TKRW] MATCH over=" + g.battle.over + " afterSeconds=" + waited.ToString("F1")
            + " matchSeconds=" + g.battle.matchElapsed.ToString("F0"));
        Check("the match ends when the enemy king falls", g.battle.over,
            "over=" + g.battle.over + " waited=" + waited.ToString("F1") + "s");

        // the result screen has to be up before its credit behaviour means anything
        float screenWait = 0f;
        while (g.CurrentScreen != "result" && screenWait < 6f) { yield return new WaitForSeconds(0.3f); screenWait += 0.3f; }
        Debug.Log("[TKRW] SCREEN screen=" + g.CurrentScreen + " waited=" + screenWait.ToString("F1"));
        Check("the result screen is up", g.CurrentScreen == "result", "screen=" + g.CurrentScreen);

        Check("the result screen credits nothing",
            g.TrophiesForTest == cups0 && g.CoinsForTest == coins0 && g.GemsForTest == gems0,
            "cups " + cups0 + "->" + g.TrophiesForTest + " coins " + coins0 + "->" + g.CoinsForTest
            + " gems " + gems0 + "->" + g.GemsForTest);
        Check("the match queued exactly one chest", TKChest.Count == chest0 + 1,
            "chests " + chest0 + "->" + TKChest.Count + " tier=" + TKChest.Tier
            + " matchSeconds=" + len0.ToString("F0"));

        bool pending = TKChest.Pending;
        int chCups = TKChest.Cups, chCoins = TKChest.Coins, chGems = TKChest.Gems, chPieces = TKChest.Pieces;
        Debug.Log("[TKRW] CHEST pending=" + pending + " tier=" + TKChest.Tier + " cups=" + chCups
            + " coins=" + chCoins + " gems=" + chGems + " pieces=" + chPieces);

        var homeBtn = GameObject.Find("ResultHomeButton");
        if (homeBtn == null)
        {
            Debug.Log("[TKRW] FATAL no ResultHomeButton on the result screen - the reveal cannot be driven");
            Debug.Log("[TKRW] RESULT fails=" + (fails + 1));
            yield break;
        }
        homeBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return new WaitForSeconds(0.30f);
        Check("the chest reveal opened on the home screen", pending && g.ChestRevealBusy,
            "pending=" + pending + " busy=" + g.ChestRevealBusy + " tier=" + TKChest.Tier);
        yield return new WaitForSeconds(0.55f);
        yield return new WaitForSeconds(1.6f);
        Check("the chest paid out", !TKChest.Pending, "pendingNow=" + TKChest.Pending);
        Check("the reveal paid exactly the stored chest",
            g.TrophiesForTest - cups0 == chCups && g.CoinsForTest - coins0 == chCoins
            && g.GemsForTest - gems0 == chGems,
            "cups +" + (g.TrophiesForTest - cups0) + " of " + chCups
            + ", coins +" + (g.CoinsForTest - coins0) + " of " + chCoins
            + ", gems +" + (g.GemsForTest - gems0) + " of " + chGems);
        Check("the queue is back to where it started", TKChest.Count == chest0,
            "chests=" + TKChest.Count + " expected=" + chest0);
        int cups1 = g.TrophiesForTest, coins1 = g.CoinsForTest, gems1 = g.GemsForTest;
        yield return new WaitForSecondsRealtime(2.0f);
        Check("nothing pays twice",
            g.TrophiesForTest == cups1 && g.CoinsForTest == coins1 && g.GemsForTest == gems1,
            "cups " + cups1 + "->" + g.TrophiesForTest + " coins " + coins1 + "->" + g.CoinsForTest
            + " gems " + gems1 + "->" + g.GemsForTest);

        Debug.Log("[TKRW] RESULT fails=" + fails + " cups=" + g.TrophiesForTest + " coins=" + g.CoinsForTest
            + " gems=" + g.GemsForTest + " chests=" + TKChest.Count);
        Debug.Log("[TKRW] DONE");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
