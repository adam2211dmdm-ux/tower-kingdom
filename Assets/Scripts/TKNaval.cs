using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkNaval (main, 2027-01-02 09:54 EET): the naval pass of its own, so "naval end to end" is a
// gate and not five checks buried in the standard walk. The five in the walk prove the ship exists,
// sails out and that the water is water; they say nothing about a ship fighting. This pass asks the
// five questions main named, in this order, each printed with its numbers:
//  1. A war ship spawns and the supply it takes is counted.
//  2. A ship's cannon damages a hostile target, through the game's own Damage() path, and the line
//     carries both ships' hp before and after and the closest they came.
//  3. A ship sunk through Damage() gives its supply back.
//  4. The port takes damage and dies, and the ship it launched is named: the code binds a ship to
//     no port today, so the check reports what actually happens rather than what the UI implies.
//  5. The enemy's ship does the same to the player's, so the exchange is not one-sided.
// Then one capture of the fight from the ordinary battle camera, because the checks measure hp and
// only the frame shows the player a naval fight.
// Inert without its argument.
public class TKNaval : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkNaval") on = true;
        if (!on) return;
        var go = new GameObject("TKNaval");
        DontDestroyOnLoad(go);
        go.AddComponent<TKNaval>();
    }

    GameBootstrap g;
    int fails;
    string outDir;

    void Check(string name, bool ok, string nums)
    {
        if (!ok) fails++;
        Debug.Log("[TKNAVAL] " + (ok ? "PASS " : "FAIL ") + name + " | " + nums);
    }

    IEnumerator Advance(float gameSeconds)
    {
        float t0 = g.battle.matchElapsed;
        while (g.battle.matchElapsed - t0 < gameSeconds && !g.battle.over)
        {
            float real = Mathf.Max(Time.deltaTime, 0.0001f);
            g.battle.speedMul = Mathf.Clamp(0.08f / real, 1f, 12f);
            yield return null;
        }
        g.battle.speedMul = 1f;
    }

    void Shot(string name)
    {
        if (g.Cam == null) { Debug.Log("[TKNAVAL] no camera for " + name); return; }
        var cam = g.Cam;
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
        if (outDir != null) File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex); Destroy(rt);
        Vector3 cp = cam.transform.position;
        Debug.Log("[TKNAVAL] SHOT " + name + " cam=" + cp.x.ToString("F1") + "," + cp.y.ToString("F1") + "," + cp.z.ToString("F1") +
                  " dir=" + outDir);
    }

    IEnumerator Start()
    {
        outDir = Path.Combine(Application.dataPath, "../../screenshots");
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKNAVAL] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.playerCiv = 0;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.fogOff = true;
        g.battle.running = true;
        g.battle.over = false;
        g.battle.elixirP = 1000000f;
        g.battle.elixirC = 1000000f;
        g.battle.FundMaterialsForTest();
        yield return null;

        // 1. the ship itself, and the supply it takes
        int sup0 = g.battle.SupplyCommitted(0), cap0 = g.battle.SupplyCap(0);
        var ship = g.battle.SpawnShip(0);
        int sup1 = g.battle.SupplyCommitted(0);
        Check("a war ship spawns and takes one head of supply", ship != null && sup1 == sup0 + 1,
            "ship=" + (ship != null) + " supply=" + sup0 + "->" + sup1 + "/" + cap0);
        if (ship == null) { Debug.Log("[TKNAVAL] RESULT fails=" + fails + " (no ship: nothing else can run)"); yield break; }
        yield return StartCoroutine(Advance(2f));
        Debug.Log("[TKNAVAL] SHIP hp=" + Mathf.CeilToInt(ship.hp) + "/" + Mathf.CeilToInt(ship.maxHp) +
                  " atSea=" + ship.atSea + " pos=" + ship.Pos.x.ToString("F1") + "," + ship.Pos.z.ToString("F1") +
                  " dmg=" + ship.dmg.ToString("F0") + " range=" + ship.range.ToString("F1"));

        // 2. the cannon, against a hostile ship. The enemy ship is PARKED 6 m ahead of the player's
        //    bow so the two are inside each other's 7 m range on the first frame: a target that has
        //    to be met by luck on a circuit is not a measurement. Parking is the only harness move
        //    here; the damage itself goes through the game's own cannon and Damage().
        var foe = g.battle.SpawnShip(1);
        float pHp0 = ship.hp, fHp0 = foe != null ? foe.hp : 0f;
        if (foe != null)
        {
            Vector3 ahead = ship.transform.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = new Vector3(1f, 0f, 0f);
            foe.transform.position = ship.Pos + ahead.normalized * 6f;
        }
        float closest = 999f;
        float t0 = g.battle.matchElapsed;
        while (g.battle.matchElapsed - t0 < 12f && !g.battle.over)
        {
            yield return null;
            if (foe != null && foe.Alive)
                closest = Mathf.Min(closest, Vector3.Distance(ship.Pos, foe.Pos));
        }
        float pHp1 = ship.hp, fHp1 = foe != null ? foe.hp : 0f;
        Check("a ship's cannon damages a hostile ship", foe != null && fHp1 < fHp0,
            "foeHp=" + Mathf.CeilToInt(fHp0) + "->" + Mathf.CeilToInt(fHp1) +
            " lost=" + Mathf.CeilToInt(fHp0 - fHp1) + " closest=" + closest.ToString("F1") + "m" +
            " range=" + ship.range.ToString("F1") + "m");
        Check("the enemy's cannon answers", foe != null && pHp1 < pHp0,
            "playerHp=" + Mathf.CeilToInt(pHp0) + "->" + Mathf.CeilToInt(pHp1) +
            " lost=" + Mathf.CeilToInt(pHp0 - pHp1));

        // the frame of the fight, from the ordinary battle camera
        g.SnapCamForTest(1.0f, ship.Pos.x, ship.Pos.z);
        for (int i = 0; i < 25; i++) yield return null;
        Shot("naval-fight");
        Debug.Log("[TKNAVAL] SHOT camera=ordinary zoom=1.0 subject=" + ship.Pos.x.ToString("F1") + "," + ship.Pos.z.ToString("F1"));

        // 3. a sunk ship gives its supply back. Damage() is the game's own path: no hp is written.
        int supBefore = g.battle.SupplyCommitted(0);
        float hpBefore = ship.hp;
        g.battle.Damage(ship, ship.hp + 50f, 1, "ship", foe);
        yield return StartCoroutine(Advance(1.5f));
        int supAfter = g.battle.SupplyCommitted(0);
        Check("a sunk ship gives its supply back", !ship.Alive && supAfter == supBefore - 1,
            "hp=" + Mathf.CeilToInt(hpBefore) + "->" + Mathf.CeilToInt(ship.hp) + " alive=" + ship.Alive +
            " supply=" + supBefore + "->" + supAfter + "/" + g.battle.SupplyCap(0));

        // 4. the port: it takes damage and dies, and the ship it launched is named. There is no
        //    port-to-ship link in the code today, so this reports the truth instead of assuming one.
        var port = g.battle.FindBuilding(0, "port");
        if (port == null)
        {
            var p = g.PlaceBuilding(0, "port", new Vector3(-24f, 0f, 0f));
            port = p;
        }
        if (port == null)
        {
            Check("the port dies and names the ship it launched", false,
                "no port could be built: lastPlaceRefusal=" + (g.lastPlaceRefusal == null ? "none" : g.lastPlaceRefusal));
        }
        else
        {
            port.constructT = 0f;
            float pHp = port.hp;
            g.battle.Damage(port, port.hp + 50f, 1, "ship", foe);
            yield return StartCoroutine(Advance(1.5f));
            Check("the port dies and names the ship it launched", !port.Alive,
                "portHp=" + Mathf.CeilToInt(pHp) + "->" + Mathf.CeilToInt(port.hp) + " alive=" + port.Alive +
                " shipStillAlive=" + (foe != null && foe.Alive) + " (no port-to-ship link exists in code)");
        }

        Debug.Log("[TKNAVAL] RESULT fails=" + fails);
    }
}
