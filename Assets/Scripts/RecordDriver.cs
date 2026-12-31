using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.IO;

// Scripted walkthrough recorder, active only with -tkRecord.
// Captures frames + Arabic caption track for ffmpeg assembly.
public class RecordDriver : MonoBehaviour
{
    GameBootstrap game;
    string outDir;
    int frame; int tick;
    bool recording; bool proofMode; bool clipMode; bool clip6Mode; bool clip7Mode; bool clip8Mode; bool clip9Mode; AudioCapture audioCap;
    Text caption;
    System.Collections.Generic.List<string> captions = new System.Collections.Generic.List<string>();

    void Start()
    {
        bool active = false; bool tailMode=false; proofMode=false; clipMode=false;
        foreach (var a in System.Environment.GetCommandLineArgs()){
            if (a == "-tkRecord") active = true;
            if (a == "-tkRecordTail") { active=true; tailMode=true; } if (a == "-tkRecordProof") { active=true; proofMode=true; }
            if (a == "-tkClip3" || a == "-tkClip4" || a == "-tkClip5") { active=true; clipMode=true; }
            if (a == "-tkClip6") { active=true; clipMode=true; clip6Mode=true; }
            // 2026-12-26 (Instinct 187090): clip7 = clip6 staging/tour into a
            // fresh dir, so the cut record-frames-clip6/ stays untouched.
            if (a == "-tkClip7") { active=true; clipMode=true; clip6Mode=true; clip7Mode=true; }
            // 2026-12-26 (Instinct 187090): clip8 = re-record after the sidebar
            // polish fixes, showing the NEW side bar + build menu in use.
            if (a == "-tkClip8") { active=true; clipMode=true; clip8Mode=true; }
            // 2026-12-26 (Instinct 187149): clip9 = flat-card proof where the
            // bridge fight is the clip, not the last seconds: short UI tour,
            // then ~30 s of three battalions a side marching and fighting.
            if (a == "-tkClip9") { active=true; clipMode=true; clip9Mode=true; } }
        if (!active) { enabled = false; return; }
        PlayerPrefs.SetInt("civChosen",0); PlayerPrefs.Save();
        game = GameBootstrap.Instance;
        outDir = Path.Combine(Application.dataPath,
            (tailMode?"../../record-frames-tail":proofMode?"../../record-frames-proof":clip9Mode?"../../record-frames-clip9":clip8Mode?"../../record-frames-clip8":clip7Mode?"../../record-frames-clip7":clip6Mode?"../../record-frames-clip6":clipMode?"../../record-frames-clip5":"../../record-frames"));
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);
        // caption bar (camera-space canvas so it renders into capture RT)
        var go = new GameObject("CaptionCanvas", typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = game.Cam; c.planeDistance = game.Cam.nearClipPlane + 0.01f; c.sortingOrder = 50;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2048, 932);
        var bar = UiFactory.PanelImg(go.transform, "CaptionBar", new Vector2(.5f, 0),
            new Vector2(0, 64), new Vector2(1500, 104), new Color(0.03f, 0.07f, 0.20f, 0.92f));
        caption = UiFactory.Label(bar.transform, "", 44, UiFactory.Gold,
            new Vector2(.5f, .5f), Vector2.zero, new Vector2(1460, 96));
        if(clipMode) go.SetActive(false); // gfx3 clip: no commentary bar
        recording = !clipMode; // clip starts capturing once the battle is set up
        var cap=game.Cam.gameObject.AddComponent<AudioCapture>(); cap.path=Path.Combine(outDir,"audio.wav"); audioCap=cap;
        // software-GL recording: no shadows/AA, thin forest (phone build keeps full detail)
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.antiAliasing = 0;
        int ti=0;
        foreach(var treeGo in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None)){
            string n=treeGo.name;
            if(!clipMode && (n=="ForestTree"||n.StartsWith("bush_detailed")||n.StartsWith("rock_detailed")||
                n.StartsWith("stone_wall")) && (ti++%6)!=0)
                treeGo.SetActive(false);
            var sea=treeGo.GetComponent<SeaSurface>();
            if(sea!=null) sea.enabled=false; // shader animates water; skip CPU vertex waves
        }
        Time.captureFramerate = 20; // fixed timestep: every captured frame = 1/30s game time, no stutter
        Application.targetFrameRate = 20;
        game.Cam.enabled=false; // manual Render in capture only: half the software-GL cost
        StartCoroutine(CaptureLoop());
        StartCoroutine(clip9Mode?RunClip9():clip8Mode?RunClip8():clipMode?RunClip3():proofMode?RunProof():tailMode?RunTail():Run());
    }

    void SetCaption(string t)
    {
        UiFactory.SetText(caption, t);
        captions.Add(frame + "\t" + t);
        File.WriteAllLines(Path.Combine(outDir, "captions.txt"), captions.ToArray());
    }

    IEnumerator CaptureLoop()
    {
        int W=clipMode?1280:854, H=clipMode?720:389;
        var rt = new RenderTexture(W, H, 24);
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        while (recording || clipMode)
        {
            yield return null; // batchmode: end-of-frame never fires
            if(!recording) continue;
            if(!clipMode && (++tick%2)!=0) continue; // capture every 2nd frame (10fps), minterpolate to 30 on encode
            var cam = game.Cam;
            if(clipMode) cam.farClipPlane=700f; // top-down ending sits ~195 m up
            float prevAspect = cam.aspect;
            cam.aspect = (float)W / H;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = prevAspect;
            File.WriteAllBytes(Path.Combine(outDir, "f" + frame.ToString("D5") + ".jpg"),
                tex.EncodeToJPG(85));
            frame++;
        }
    }

    void Tap(string objName)
    {
        var go = GameObject.Find(objName);
        if (go == null) { Debug.LogWarning("[TKREC] missing " + objName); return; }
        var ped = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerClickHandler);
    }

    bool preBattle=true;
    IEnumerator Wait(float s) { yield return new WaitForSeconds(s*(proofMode?1.0f:0.55f)); } // proof: full 4:30 uncut take at natural pace

    IEnumerator Run()
    {
        SetCaption("مملكة الأبراج، سجل دخولك الأول");
        yield return Wait(2.2f);
        Tap("GoogleLoginButton");
        SetCaption("جاري تحميل المملكة...");
        for(int i=0;i<40 && GameObject.Find("CivCard_light")==null;i++) yield return Wait(0.5f);
        yield return Wait(1.2f);
        SetCaption("اختر فصيلك، النور أو الظلام");
        yield return Wait(2.2f);
        Tap("Pick_light");
        SetCaption("القائمة الرئيسية، العب ضد الكمبيوتر");
        yield return Wait(2.2f);
        game.ShowScreen("cards");
        SetCaption("جنودك، مستويات وتطوير");
        yield return Wait(2.2f);
        game.ShowUnitDetail(0);
        SetCaption("تفاصيل الجندي، قوي ضد مين وضعيف ضد مين");
        yield return Wait(2.2f);
        game.ShowScreen("campaign");
        SetCaption("الحملة، 10 مراحل، من بوابة الفجر لعرش التنين");
        yield return Wait(2f);
        game.ShowBuildingDetail("forge");
        SetCaption("تفاصيل المباني، حدادة الأقزام والتحسين");
        yield return Wait(2f);
        game.ShowScreen("home");
        yield return Wait(1.2f);
        preBattle=false;
        SetCaption("المعركة وقت الغروب، موارد فوق وجيشك على اليمين");
        for(int i=0;i<20 && GameObject.Find("PlayButton")==null;i++) yield return Wait(0.5f);
        Tap("PlayButton");
        yield return Wait(2.6f);
        SetCaption("الخريطة الكبيرة، مناطق 5 قواعد وكباري بعيدة عن المدن");
        game.SetCamForTest(0.75f, -34f);
        yield return Wait(2f);
        game.SetCamForTest(2.6f, 0f); // whole big map, 5 base zones
        yield return Wait(2f);
        game.SetCamForTest(0.85f, -30f);
        SetCaption("قائمة البناء، اختر مبنى");
        Tap("BuildMenuButton");
        yield return Wait(2f);
        Tap("BuildMenuButton"); // close menu
        SetCaption("بنبني مستشفى، شوف البناء وهو بيطلع");
        game.battle.elixirP = 5000f;
        var hosp = game.PlaceBuilding(0, "hospital", new Vector3(6f, 0, -24f));
        if (hosp != null) hosp.constructT = 6f;
        yield return Wait(3.2f);
        SetCaption("المس مبنى التدريب عشان تدرب جنود");
        for (int i = 0; i < 3; i++)
        {
            game.battle.elixirP = 5000f;
            var def = UnitDef.DefsFor(game.playerCiv)[i];
            game.SelectBuilding(game.battle.FindBuilding(0, def.buildingKind));
            yield return Wait(1.4f);
            Tap("SelAction"); // opens per-soldier training cards
            yield return Wait(1.2f);
            Tap("TrainBtn_"+def.kind);
            yield return Wait(0.6f);
            Tap("TrainingClose");
            yield return Wait(0.5f);
        }
        game.SelectBuilding(null);
        yield return Wait(3.6f);
        SetCaption("الجنود طلعوا وقفوا برا المبنى على الاستعداد، وكل كتيبة ليها كارتها");
        game.SetCamForTest(0.9f, -28f);
        yield return Wait(3.6f);
        // big armies meet at the bridge, camera zooms CLOSE on the fight
        game.battle.elixirP=9000f; game.battle.elixirC=9000f;
        foreach(var d in UnitDef.DefsFor(game.playerCiv)) game.battle.TryTrainCount(0,d,5,1);
        foreach(var d in UnitDef.DefsFor(1-game.playerCiv)) game.battle.TryTrainCount(1,d,5,1);
        SetCaption("جيوش كبيرة بتتقابل عند الكوبري البعيد عن المدن");
        game.SetCamForTest(1.35f, 4f, 0f);
        yield return Wait(5f);
        // v2.2: cavalry gallops head-first across the single marble bridge,
        // camera close so Adam can verify direction + gait + marble
        // fresh cavalry battalions at both bridge mouths (queue timing in
        // the training segment must not leave the bridge empty on camera)
        var cavBat=game.battle.SpawnBattalion(0,UnitDef.DefsFor(game.playerCiv)[3],1,
            new Vector3(BattleManager.BridgeX-1.4f,0,-24f),5);
        var cavBat2=game.battle.SpawnBattalion(1,UnitDef.DefsFor(1-game.playerCiv)[3],1,
            new Vector3(BattleManager.BridgeX+1.4f,0,24f),5);
        foreach(var m in cavBat.members) m.hp=m.maxHp=100000f;
        foreach(var m in cavBat2.members) m.hp=m.maxHp=100000f;
        // v2.3 Adam: close-up SLOW gallop, head-first, legs/knees/tail/rider
        // moving, formation spaced (no teleport pile like v2.2). Offset lanes
        // so the two battalions pass side by side on the marble bridge.
        game.battle.OrderBattalion(cavBat,new Vector3(BattleManager.BridgeX-1.4f,0,16f));
        game.battle.OrderBattalion(cavBat2,new Vector3(BattleManager.BridgeX+1.4f,0,-16f));
        SetCaption("الفرسان من قريب وببطء، راس الحصان قدام ورجليه بتعدو");
        game.battle.speedMul=0.45f;
        for(int seg=0;seg<6;seg++){
            float cz=-13f+seg*4.6f;
            game.SetCamForTest(0.34f, BattleManager.BridgeX, cz);
            yield return Wait(3.4f);
        }
        game.battle.speedMul=1f;
        SetCaption("الكتيبتين بيعدوا جنب بعض على الكوبري الرخام");
        game.SetCamForTest(0.5f, BattleManager.BridgeX, 4f);
        yield return Wait(4f);
        SetCaption("زووم قريب على القتال، فرسان ورماة ودبابات في المقدمة");
        game.SetCamForTest(0.55f, BattleManager.BridgeX, 0f);
        yield return Wait(5f);
        SetCaption("الرماة بيحافظوا على المسافة والفرسان بيطاردوهم");
        game.SetCamForTest(0.62f, BattleManager.BridgeX-3f, -4f);
        yield return Wait(4f);
        // v2.2 movement audit parade: EVERY type moving close-up, head-first,
        // natural gait, no jumping/sliding (Adam asked to see each one)
        {
            var parade=new System.Collections.Generic.List<Entity>();
            float px=BattleManager.BridgeX-2f;
            foreach(var d in UnitDef.DefsFor(game.playerCiv)){
                var u=game.battle.SpawnUnit(0,d,new Vector3(px,0,-13f-parade.Count*2.0f));
                u.hp=u.maxHp=100000f; parade.Add(u); px+=1f; if(px>BattleManager.BridgeX+2f) px=BattleManager.BridgeX-2f;
            }
            SetCaption("من قريب، سياف ورامي وقزم وفارس ومنجنيق، مشي طبيعي");
            foreach(var u in parade){ u.rallying=true; u.holdPosition=false; u.target=null; u.hasOrder=true;
                u.orderPos=new Vector3(u.Pos.x,0,13f); }
            game.SetCamForTest(0.42f,BattleManager.BridgeX,-7f);
            yield return Wait(5f);
            game.SetCamForTest(0.42f,BattleManager.BridgeX,0f);
            yield return Wait(4f);
            var parade2=new System.Collections.Generic.List<Entity>();
            var hero=game.battle.SpawnHero(0); if(hero!=null) parade2.Add(hero);
            game.battle.crystalHearts[0]=5;
            var octo=game.battle.SpawnOcto(0); if(octo!=null) parade2.Add(octo);
            var spy=game.battle.SpawnSpy(0); if(spy!=null){ spy.kind="swordsman"; parade2.Add(spy); } // parade only: walk the line
            var hospP=game.PlaceBuilding(0,"hospital",new Vector3(14f,0,-36f));
            if(hospP!=null){ hospP.constructT=0f;
                var med=game.battle.SpawnMedic(0,hospP); if(med!=null){ med.kind="swordsman"; parade2.Add(med); } }
            var sawP=game.battle.FindBuilding(0,"sawmill");
            if(sawP!=null){ var wk=game.battle.SpawnWorker(0,"lumberjack",sawP);
                if(wk!=null){ wk.kind="swordsman"; parade2.Add(wk); } }
            float qx=BattleManager.BridgeX-2f; int qn=0;
            foreach(var u in parade2){
                u.hp=u.maxHp=100000f;
                u.transform.position=new Vector3(qx,0,-13f-qn*2.0f); u.vel=Vector3.zero; qn++;
                u.rallying=true; u.holdPosition=false; u.target=null; u.hasOrder=true;
                u.orderPos=new Vector3(qx,0,13f); qx+=1f; if(qx>BattleManager.BridgeX+2f) qx=BattleManager.BridgeX-2f;
            }
            var deerP=game.battle.SpawnDeer(new Vector3(qx,0,-14f));
            deerP.orderPos=new Vector3(qx,0,13f); deerP.stateT=30f;
            SetCaption("بطل ومحارب خارق وجاسوس وإسعاف وعامل وغزال، كلهم طبيعي");
            game.SetCamForTest(0.42f,BattleManager.BridgeX,-8f);
            yield return Wait(5f);
            game.SetCamForTest(0.42f,BattleManager.BridgeX,-1f);
            yield return Wait(4f);
            var shipP=game.battle.SpawnShip(0);
            if(shipP!=null) shipP.transform.position=new Vector3(-14f,0.1f,0f);
            var roostP=game.PlaceBuilding(0,"dragonroost",new Vector3(-14f,0,-36f));
            if(roostP!=null) roostP.constructT=0f;
            var dragP=game.battle.SpawnDragon(0);
            if(dragP!=null){ dragP.transform.position=new Vector3(-12f,5.5f,-14f);
                dragP.rallying=true; dragP.holdPosition=false; dragP.target=null; dragP.hasOrder=true;
                dragP.orderPos=new Vector3(16f,5.5f,-4f); }
            SetCaption("السفينة ماشية بمقدمتها والتنين بيطير طبيعي");
            game.SetCamForTest(0.6f,-4f,-7f);
            yield return Wait(5f);
            game.SetCamForTest(0.6f,6f,-5f);
            yield return Wait(4f);
        }
        // v2.2 battalion: 30 soldiers + leader in front, formation march
        // across the marble bridge, then a subset splits off (long-press)
        {
            var swordDef=UnitDef.DefsFor(game.playerCiv)[0];
            var bat=game.battle.SpawnBattalion(0,swordDef,1,
                new Vector3(BattleManager.BridgeX,0,-24f),30);
            foreach(var m in bat.members){ m.hp=m.maxHp=100000f; }
            game.SelectBattalion(bat.id);
            SetCaption("كتيبة كاملة، 30 جندي والقائد قدامهم بعلم ذهبي");
            game.SetCamForTest(0.6f,BattleManager.BridgeX,-20f);
            yield return Wait(3.6f);
            game.HandleRtsTap(new Vector3(BattleManager.BridgeX,0,10f));
            SetCaption("المس مكان، الكتيبة تتحرك في تشكيل وتعبر الكوبري الرخام");
            game.SetCamForTest(0.55f,BattleManager.BridgeX,-10f);
            yield return Wait(5f);
            game.SetCamForTest(0.55f,BattleManager.BridgeX,-1f);
            yield return Wait(5f);
            game.OpenSubsetSlider(bat.id);
            SetCaption("ضغطة طويلة، سلايدر تختار بيه جزء من الكتيبة");
            yield return Wait(3f);
            game.ConfirmSubset(6);
            game.HandleRtsTap(new Vector3(BattleManager.BridgeX-10f,0,4f));
            SetCaption("الجزء المختار انفصل ومشي لوحده، والباقي كمل");
            game.SetCamForTest(0.6f,BattleManager.BridgeX-4f,0f);
            yield return Wait(4.5f);
        }
        SetCaption("جندي وقع جريح، النقالة جاية تنقذه قبل ما ينزف");
        Entity victim=null;
        foreach(var e in game.battle.entities) if(e.team==0&&e.isUnit&&e.Alive&&e.def!=null){ victim=e; break; }
        var hosp2=game.PlaceBuilding(0,"hospital",new Vector3(-6f,0,-24f));
        if(hosp2!=null) hosp2.constructT=0f;
        if(victim!=null){ victim.transform.position=new Vector3(-2f,0,-20f); game.battle.Damage(victim,99999f,1,"archer"); }
        game.SetCamForTest(0.65f,-3f,-21f);
        yield return Wait(5f);
        SetCaption("داخل المستشفى، الجرحى على الأسِرّة بيتعالجوا");
        game.ShowHospitalInterior(hosp2);
        yield return Wait(3.4f);
        Tap("HospitalClose");
        SetCaption("تدريب بالكمية، سلايدر لكل جندي بالتكلفة والوقت");
        { var kh=game.battle.FindBuilding(0,"knighthall");
          if(kh==null){ kh=game.PlaceBuilding(0,"knighthall",new Vector3(14f,0,-27f)); if(kh!=null) kh.constructT=0f; }
          game.ShowTrainingPanel(kh); }
        yield return Wait(3.4f);
        Tap("TrainingClose");
        SetCaption("الحدادة، تطوير الدروع والأسلحة والدروع الواقية");
        game.ShowForgePanel();
        yield return Wait(3.4f);
        Tap("ForgeClose");
        SetCaption("محطة الماء قريبة من النهر، العمال بيحفروا القناة والخزان بيتملى");
        var ww=game.PlaceBuilding(0,"waterworks",new Vector3(8f,0,-9f));
        if(ww!=null) ww.constructT=0f;
        var fishery=game.PlaceBuilding(0,"fishery",new Vector3(-10f,0,-9f));
        if(fishery!=null) fishery.constructT=0f;
        var cook=game.PlaceBuilding(0,"cookhouse",new Vector3(14f,0,-24f));
        if(cook!=null) cook.constructT=0f;
        game.battle.meat[0]=100; game.battle.fish[0]=100;
        game.SetCamForTest(0.8f,2f,-10f);
        yield return Wait(4.5f);
        SetCaption("صيادين السمك والطباخين، وجبات الجيش فوق على الشاشة");
        game.SetCamForTest(0.7f,-8f,-9f);
        yield return Wait(4f);
        SetCaption("لفافة النار، انفجار ودخان وموجة صدمة");
        game.battle.CastMeteor(new Vector3(BattleManager.BridgeX,0,0f),0,true);
        yield return Wait(2.2f);
        SetCaption("مبنى الخوارق، لمستنا، التنين");
        game.battle.elixirP = 5000f; game.battle.mana[0] = 50f;
        var roost = game.PlaceBuilding(0, "dragonroost", new Vector3(-6f, 0, -24f));
        if (roost != null) roost.constructT = 0f;
        game.SelectBuilding(roost);
        yield return Wait(1.6f);
        Tap("SelAction"); // dragon trained from the building
        game.SelectBuilding(null);
        game.SetCamForTest(1.0f, -24f);
        yield return Wait(3.6f);
        SetCaption("آبار المانا وصندوق الكنز في نص الخريطة");
        game.SetCamForTest(0.9f, 0f);
        yield return Wait(2.6f);
        SetCaption("الميناء الحربي، سفن النور والظلام في النهر");
        var shipA=game.battle.SpawnShip(0); var shipB=game.battle.SpawnShip(1);
        if(shipA!=null) shipA.transform.position=new Vector3(-7f,0.1f,0);
        if(shipB!=null) shipB.transform.position=new Vector3(7f,0.1f,0);
        game.SnapCamForTest(0.85f,0f);
        yield return Wait(3.6f);
        SetCaption("البحر التركوازي حوالين الجزيرة، موج ولمعة ورغوة");
        game.SnapCamForTest(2.6f,0f);
        yield return Wait(3.6f);
        SetCaption("إيقاف مؤقت");
        Tap("PauseButton");
        for(int i=0;i<75;i++) yield return null; // paused: count frames, game time frozen
        game.SetPaused(false);
        SetCaption("نهاية الماتش، النتيجة والمكافآت");
        game.battle.speedMul = 60f; // cups patch removed the match clock (timeLeft)
        float waited = 0f;
        while (!game.battle.over && waited < 45f)
        {
            game.battle.elixirP = 5000f;
            foreach (var d in UnitDef.DefsFor(game.playerCiv)) game.battle.TryTrain(0, d);
            yield return Wait(0.8f);
            waited += 0.8f;
        }
        yield return Wait(2.6f);
        SetCaption("دي مملكة الأبراج، قولنا رأيك قبل ما تحمل");
        yield return Wait(2.2f);
        recording = false;
        Time.captureFramerate = 0;
        yield return Wait(0.5f);
        File.WriteAllText(Path.Combine(outDir, "done.txt"), frame.ToString());
        Debug.Log("[TKREC] DONE frames=" + frame);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    // tail-only recording (recovery): wells -> port -> sea -> pause -> result
    IEnumerator RunTail()
    {
        yield return Wait(2f);
        game.StartBattle();
        game.battle.fogOff=true; // proof: show enemy clearly
        game.battle.elixirP=9000f;
        SetCaption("آبار المانا وصندوق الكنز في نص الخريطة");
        game.SetCamForTest(0.9f, 0f);
        yield return Wait(2.6f);
        SetCaption("الميناء الحربي، سفن النور والظلام في النهر");
        var shipA=game.battle.SpawnShip(0); var shipB=game.battle.SpawnShip(1);
        if(shipA!=null) shipA.transform.position=new Vector3(-7f,0.1f,0);
        if(shipB!=null) shipB.transform.position=new Vector3(7f,0.1f,0);
        game.SnapCamForTest(0.85f,0f);
        yield return Wait(3.6f);
        SetCaption("البحر التركوازي حوالين الجزيرة، موج ولمعة ورغوة");
        game.SnapCamForTest(2.6f,0f);
        yield return Wait(3.6f);
        SetCaption("إيقاف مؤقت");
        Tap("PauseButton");
        for(int i=0;i<75;i++) yield return null; // paused: count frames, game time frozen
        game.SetPaused(false);
        SetCaption("نهاية الماتش، النتيجة والمكافآت");
        game.battle.speedMul = 60f; // cups patch removed the match clock (timeLeft)
        float waited = 0f;
        while (!game.battle.over && waited < 45f)
        {
            game.battle.elixirP = 5000f;
            foreach (var d in UnitDef.DefsFor(game.playerCiv)) game.battle.TryTrain(0, d);
            yield return Wait(0.8f);
            waited += 0.8f;
        }
        yield return Wait(2.6f);
        SetCaption("دي مملكة الأبراج، قولنا رأيك قبل ما تحمل");
        yield return Wait(2.2f);
        recording = false;
        Time.captureFramerate = 0;
        yield return Wait(0.5f);
        File.WriteAllText(Path.Combine(outDir, "done.txt"), frame.ToString());
        Debug.Log("[TKREC] DONE frames=" + frame);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    // v2.6 proof: bridge horses on deck (not emerging from under it),
    // shot soldiers answer the shooter, soldier walks around a solid rock,
    // new forge item icons/cards.
    IEnumerator RunProof()
    {
        // 9 shots: loading, faction, menu, buildings catalogue, wide map both bases,
        // river close, top bar + build menu, dragon, battle clash. Device audio captured.
        AudioManager.Arm();
        SetCaption("1/9 شاشة التحميل بالتصميم الجديد");
        Tap("GoogleLoginButton");
        yield return Wait(4f);
        SetCaption("2/9 اختيار الفصيل، النور شمال والظلام يمين، والاختيار نهائي");
        yield return Wait(4f);
        Tap("Pick_light");
        yield return Wait(2f);
        SetCaption("3/9 القائمة الرئيسية بالتصميم الجديد");
        yield return Wait(4f);
        game.ShowScreen("buildings");
        SetCaption("4/9 كتالوج المباني، صفحتين");
        yield return Wait(4f);
        game.ShowScreen("home");
        yield return Wait(1f);
        game.StartBattle();
        yield return Wait(3f);
        game.battle.fogOff=true;
        game.battle.elixirP=9000f; game.battle.mana[0]=50f; game.battle.iron[0]=500;
        SetCaption("5/9 الخريطة الواسعة، القاعدتين بعاد عن بعض");
        game.SnapCamForTest(2.8f,0f,0f);
        yield return Wait(5f);
        SetCaption("6/9 مية النهر من قريب، عميقة مش شفافة");
        game.SnapCamForTest(0.45f,0f,0f);
        yield return Wait(5f);
        SetCaption("7/9 الشريط العلوي وقائمة البناء بالتابات المرسومة");
        game.SnapCamForTest(0.7f,0f,-40f);
        Tap("BuildMenuButton");
        yield return Wait(5f);
        Tap("BuildMenuButton");
        yield return Wait(1f);
        // dragon
        var roost=game.PlaceBuilding(0,"dragonroost",new Vector3(-10f,0,-34f));
        if(roost!=null){ roost.constructT=0f; roost.buildingLevel=2; }
        game.battle.crystalHearts[0]=5;
        var dragon=game.battle.SpawnDragon(0);
        SetCaption("8/9 التنين وصل");
        game.SnapCamForTest(0.6f,-10f,-30f);
        yield return Wait(6f);
        // battle clash with sound
        var bat=game.battle.SpawnBattalion(0,UnitDef.DefsFor(game.playerCiv)[0],1,new Vector3(-14f,0,-20f),10);
        var foe=game.battle.SpawnBattalion(1,UnitDef.DefsFor(1-game.playerCiv)[0],1,new Vector3(-14f,0,-8f),10);
        foreach(var m in bat.members) m.hp=m.maxHp=5000f;
        foreach(var m in foe.members){ m.hp=m.maxHp=5000f; m.fogSeen=true; }
        game.battle.OrderBattalion(bat,new Vector3(-14f,0,-8f));
        game.battle.OrderBattalion(foe,new Vector3(-14f,0,-20f));
        SetCaption("9/9 اشتباك كتيبتين، اسمع صوت السيوف");
        game.SnapCamForTest(0.5f,-14f,-14f);
        yield return Wait(12f);
        SetCaption("دي التعديلات، راجع وقولنا قبل أي تحميل");
        yield return Wait(3f);
        recording = false;
        Time.captureFramerate = 0;
        yield return Wait(0.5f);
        if(audioCap!=null) audioCap.Save();
        File.WriteAllText(Path.Combine(outDir, "done.txt"), frame.ToString());
        Debug.Log("[TKREC] DONE frames=" + frame);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    // gfx3 (Instinct 186114) / final clip (186136/186138): 46 s proof clip,
    // no commentary/music. Opens on the exact default StartBattle camera,
    // orbits the light base (units moving), passes close by a garrisoned
    // archer tower so the archers on its top (+4.6, ClampToLand hold)
    // are clearly visible, slow orbit on a bridge fight, then rises to a
    // top-down frame of the whole island and holds. Staging/camera only.
    // captureFramerate=20, every frame captured at 1280x720 -> 20 fps clip.
    IEnumerator RunClip3()
    {
        Tap("GoogleLoginButton");
        yield return new WaitForSeconds(4.2f);
        Tap("Pick_light");
        yield return new WaitForSeconds(0.8f);
        game.StartBattle();
        yield return new WaitForSeconds(2.0f);
        // camera numbers (Instinct 186132/186136), raw from the live rig:
        // rig offset (-19,25,-15)*zoom from pan, yaw 0 (GameBootstrap).
        Vector3 defCam=game.Cam.transform.position;
        Vector3 oldCam=new Vector3(0,0,-30f)+new Vector3(-19f,25f,-15f)*0.85f; // gfx4 start (rejected)
        Vector3 newCam=defCam; // camtwr start: pan (0,-50) zoom 1.7 yaw -51.71
        Entity castle=null;
        foreach(var e in game.battle.entities) if(e.kind=="king"&&e.team==0) castle=e;
        Debug.Log("[CLIP4CAM] defaultCamActual="+defCam.ToString("F2")
            +" pan="+game.CamPanForTest.ToString("F2")+" zoom=2.1 yaw="+game.CamYaw.ToString("F2")
            +" newCamComputed="+newCam.ToString("F2")
            +" oldCamPan(0,-42)Zoom0.55="+oldCam.ToString("F2")
            +" castleCentre="+(castle!=null?castle.Pos.ToString("F2"):"null"));
        if(castle!=null){
            Debug.Log("[CLIP4CAM] distToCastleCentre new="+Vector3.Distance(newCam,castle.Pos).ToString("F2")
                +" old="+Vector3.Distance(oldCam,castle.Pos).ToString("F2"));
            // nearest point on the castle model itself (every renderer
            // bounds), plus the nearest renderer by bounds centre, so the
            // "nearest castle tower" figure is measured, not assumed.
            float bestNew=1e9f,bestOld=1e9f; string bnNew="",bnOld="";
            float bcNew=1e9f,bcOld=1e9f; string bcnNew="",bcnOld="";
            foreach(var r in castle.model.GetComponentsInChildren<Renderer>(true)){
                if(r.bounds.size.sqrMagnitude<0.01f) continue;
                float dn=Vector3.Distance(newCam,r.bounds.ClosestPoint(newCam));
                float dol=Vector3.Distance(oldCam,r.bounds.ClosestPoint(oldCam));
                if(dn<bestNew){bestNew=dn;bnNew=r.name+" centre="+r.bounds.center.ToString("F1")+" size="+r.bounds.size.ToString("F1");}
                if(dol<bestOld){bestOld=dol;bnOld=r.name+" centre="+r.bounds.center.ToString("F1")+" size="+r.bounds.size.ToString("F1");}
                float cn=Vector3.Distance(newCam,r.bounds.center);
                float co=Vector3.Distance(oldCam,r.bounds.center);
                if(cn<bcNew){bcNew=cn;bcnNew=r.name+" centre="+r.bounds.center.ToString("F1")+" size="+r.bounds.size.ToString("F1");}
                if(co<bcOld){bcOld=co;bcnOld=r.name+" centre="+r.bounds.center.ToString("F1")+" size="+r.bounds.size.ToString("F1");}
            }
            Debug.Log("[CLIP4CAM] nearestCastleModelPoint new="+bestNew.ToString("F2")+" ("+bnNew+")"
                +" old="+bestOld.ToString("F2")+" ("+bnOld+")");
            Debug.Log("[CLIP4CAM] nearestCastleRendererCentre new="+bcNew.ToString("F2")+" ("+bcnNew+")"
                +" old="+bcOld.ToString("F2")+" ("+bcnOld+")");
            float bvNew=1e9f,bvOld=1e9f,bhNew=1e9f,bhOld=1e9f;
            Vector3 bpNew=Vector3.zero,bpOld=Vector3.zero,bhpNew=Vector3.zero,bhpOld=Vector3.zero;
            foreach(var mf in castle.model.GetComponentsInChildren<MeshFilter>(true)){
                if(mf.sharedMesh==null) continue;
                var vs=mf.sharedMesh.vertices;
                for(int i=0;i<vs.Length;i++){
                    Vector3 w=mf.transform.TransformPoint(vs[i]);
                    float dn=Vector3.Distance(newCam,w), dol=Vector3.Distance(oldCam,w);
                    if(dn<bvNew){bvNew=dn;bpNew=w;}
                    if(dol<bvOld){bvOld=dol;bpOld=w;}
                    if(w.y>15f){
                        if(dn<bhNew){bhNew=dn;bhpNew=w;}
                        if(dol<bhOld){bhOld=dol;bhpOld=w;}
                    }
                }
            }
            Debug.Log("[CLIP4CAM] nearestCastleMeshVertex new="+bvNew.ToString("F2")+" at="+bpNew.ToString("F1")
                +" old="+bvOld.ToString("F2")+" at="+bpOld.ToString("F1"));
            Debug.Log("[CLIP4CAM] nearestCastleHighVertex(y>15,tower/roof) new="+bhNew.ToString("F2")+" at="+bhpNew.ToString("F1")
                +" old="+bhOld.ToString("F2")+" at="+bhpOld.ToString("F1"));
            // footprint corners (34x30 at castle centre): corner-tower line
            foreach(float cx in new[]{-17f,17f}) foreach(float cz in new[]{-15f,15f}){
                var corner=castle.Pos+new Vector3(cx,0,cz);
                Debug.Log("[CLIP4CAM] footprintCorner="+corner.ToString("F1")
                    +" distNew="+Vector3.Distance(newCam,corner).ToString("F2")
                    +" distOld="+Vector3.Distance(oldCam,corner).ToString("F2")
                    +" horizNew="+Vector2.Distance(new Vector2(newCam.x,newCam.z),new Vector2(corner.x,corner.z)).ToString("F2")
                    +" horizOld="+Vector2.Distance(new Vector2(oldCam.x,oldCam.z),new Vector2(corner.x,corner.z)).ToString("F2"));
            }
        }
        yield return Wait(3f);
        Vector3 defLook=new Vector3(0,0,-46f);
        // camtwr: castle-complete-in-frame as NUMBERS - project every
        // castle renderer-bounds corner + build-plot corners through the
        // actual start camera at clip aspect 16:9 (viewport 0..1).
        if(castle!=null){
            var cam=game.Cam; float prevAsp=cam.aspect; cam.aspect=16f/9f;
            cam.transform.position=defCam; cam.transform.LookAt(defLook);
            float mnx=9,mxx=-9,mny=9,mxy=-9; int behind=0;
            foreach(var r in castle.model.GetComponentsInChildren<Renderer>(true)){
                if(r.bounds.size.sqrMagnitude<0.01f) continue;
                var b=r.bounds;
                for(int i=0;i<8;i++){
                    var wp=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                    var vp=cam.WorldToViewportPoint(wp);
                    if(vp.z<=0) behind++;
                    mnx=Mathf.Min(mnx,vp.x); mxx=Mathf.Max(mxx,vp.x);
                    mny=Mathf.Min(mny,vp.y); mxy=Mathf.Max(mxy,vp.y);
                }
            }
            Debug.Log("[CLIP5CAM] castleBoundsViewport x="+mnx.ToString("F3")+".."+mxx.ToString("F3")
                +" y="+mny.ToString("F3")+".."+mxy.ToString("F3")+" behind="+behind
                +" margins L="+mnx.ToString("F3")+" R="+(1-mxx).ToString("F3")
                +" B="+mny.ToString("F3")+" T="+(1-mxy).ToString("F3"));
            foreach(var pp in new[]{new Vector3(-30,0,-26),new Vector3(30,0,-26),new Vector3(-30,0,-78),new Vector3(30,0,-78),new Vector3(0,0,0),new Vector3(0,0,-20)}){
                var vp=cam.WorldToViewportPoint(pp);
                Debug.Log("[CLIP5CAM] plotPoint="+pp.ToString("F0")+" viewport=("+vp.x.ToString("F3")+","+vp.y.ToString("F3")+")");
            }
            cam.aspect=prevAsp;
        }
        // camtwr tower family at raw scale 1 (import-scale check):
        foreach(var mn in new[]{"building_tower_A_blue","building_tower_A_red","dark_tower","dark_barracks","brk_v4/barracks-v4-red_LOD0"}){
            var probe=Models.Spawn(mn,transform,new Vector3(0,-50f,0),0,1f);
            if(probe!=null){
                var prs=probe.GetComponentsInChildren<Renderer>(true);
                if(prs.Length>0){ var pb=prs[0].bounds;
                    for(int i=1;i<prs.Length;i++) pb.Encapsulate(prs[i].bounds);
                    Debug.Log("[CLIP5TOWER] rawScale1 "+mn+" size="+pb.size.ToString("F2")
                        +" centreYrel="+(pb.center.y+50f).ToString("F2")+" topYrel="+(pb.max.y+50f).ToString("F2")); }
                Destroy(probe);
            }
        }
        game.battle.fogOff=true;
        RenderSettings.fog=false;
        // clip6 (mapchk re-record): gfx5 staging had NO sawmill/forge/
        // hospital/dark-base buildings to show - a match starts castle-
        // only and the CPU builds one building per 14 s. Stage the full
        // CPU build plan (Battle.cs aiBuild slots, corrected archertower
        // +-23,49.5 and port 9,11.5) for BOTH sides, mirrored, finished
        // (constructT=0), so the clip shows the new ~3.4 m family and
        // the full-size dark base. Camera path/timing/units unchanged.
        if(clip6Mode){
            float bs=BattleManager.BaseShift;
            var plan=new System.Collections.Generic.List<System.Tuple<string,float,float>>{
                System.Tuple.Create("FIRST",-14f,27f+bs),
                System.Tuple.Create("archery",0f,27f+bs),
                System.Tuple.Create("hunterhut",23f,43f+bs),
                System.Tuple.Create("sawmill",-24f,32f+bs),
                System.Tuple.Create("forge",24f,32f+bs),
                System.Tuple.Create("elixirstore",-23f,43f+bs),
                System.Tuple.Create("elixirmine",-23f,48.5f+bs),
                System.Tuple.Create("knighthall",14f,27f+bs),
                System.Tuple.Create("archertower",-23f,37.5f+bs),
                System.Tuple.Create("archertower",23f,37.5f+bs),
                System.Tuple.Create("farm",-8f,20f+bs),
                System.Tuple.Create("hospital",8f,20f+bs),
                System.Tuple.Create("archertower",-30f,40f+bs),
                System.Tuple.Create("archertower",30f,40f+bs),
                System.Tuple.Create("port",9f,BattleManager.RiverHalf+2.8f),
                System.Tuple.Create("dragonroost",0f,16f+bs),
            };
            for(int team=0;team<2;team++){
                float s=team==0?-1f:1f;
                string first="barracks"; // 188656: no church, dark first building is barracks
                foreach(var step in plan){
                    string kind=step.Item1=="FIRST"?first:step.Item1;
                    var pos=new Vector3(step.Item2,0,s*step.Item3);
                    bool legal=game.CanBuildAt(team,kind,pos);
                    var e=game.PlaceBuilding(team,kind,pos);
                    if(e!=null){ e.constructT=0f; e.hp=e.maxHp; }
                    string bounds="null";
                    if(e!=null&&e.model!=null){
                        var rs=e.model.GetComponentsInChildren<Renderer>(true);
                        if(rs.Length>0){ var b=rs[0].bounds;
                            for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds);
                            bounds="size="+b.size.ToString("F2")+" topY="+b.max.y.ToString("F2"); }
                    }
                    Debug.Log("[CLIP6STAGE] team="+team+" kind="+kind
                        +" pos="+pos.ToString("F1")+" canBuildAt="+legal
                        +" placed="+(e!=null)+" "+bounds);
                }
            }
        }
        // garrison staging (186138): a real archer tower built on the
        // light field + real archers sent up by SendArchersToTower, so
        // the clip shows the ClampToLand tower-top hold at +4.6.
        var garTower=game.PlaceBuilding(0,"archertower",new Vector3(-18f,0,-28f));
        if(garTower!=null){ garTower.constructT=0f; garTower.hp=garTower.maxHp; }
        var garArc=game.battle.SpawnBattalion(0,UnitDef.DefsFor(game.playerCiv)[1],1,
            new Vector3(-18f,0,-23f),3); // +leader = 4 = garrison cap, all go up
        if(garArc!=null) foreach(var m in garArc.members){ m.hp=m.maxHp=6000f; m.fogSeen=true; }
        int garSent=garTower!=null?game.battle.SendArchersToTower(garTower):0;
        Debug.Log("[CLIP4GARRISON] tower="+(garTower!=null?garTower.Pos.ToString("F2"):"null")
            +" sent="+garSent+" garrison="+(garTower!=null?garTower.garrison:0));
        if(garTower!=null&&garTower.model!=null){
            var trs=garTower.model.GetComponentsInChildren<Renderer>(true);
            if(trs.Length>0){ var tb=trs[0].bounds;
                for(int i=1;i<trs.Length;i++) tb.Encapsulate(trs[i].bounds);
                Debug.Log("[CLIP4GARRISON] towerModelBounds centre="+tb.center.ToString("F2")
                    +" size="+tb.size.ToString("F2")+" topY="+tb.max.y.ToString("F2")); }
        }
        // two battalions that march to the right bridge and fight there;
        // hp padded so the fight lasts the whole segment
        var batA=game.battle.SpawnBattalion(0,UnitDef.DefsFor(game.playerCiv)[0],1,
            new Vector3(BattleManager.BridgeX,0,-26f),12);
        var batB=game.battle.SpawnBattalion(1,UnitDef.DefsFor(1-game.playerCiv)[0],1,
            new Vector3(BattleManager.BridgeX,0,26f),12);
        var arcA=game.battle.SpawnBattalion(0,UnitDef.DefsFor(game.playerCiv)[1],1,
            new Vector3(BattleManager.BridgeX-6f,0,-30f),6);
        var arcB=game.battle.SpawnBattalion(1,UnitDef.DefsFor(1-game.playerCiv)[1],1,
            new Vector3(BattleManager.BridgeX+6f,0,30f),6);
        foreach(var b in new[]{batA,batB,arcA,arcB})
            if(b!=null) foreach(var m in b.members){ m.hp=m.maxHp=6000f; m.fogSeen=true; }
        game.battle.OrderBattalion(batA,new Vector3(BattleManager.BridgeX,0,10f));
        game.battle.OrderBattalion(batB,new Vector3(BattleManager.BridgeX,0,-10f));
        game.battle.OrderBattalion(arcA,new Vector3(BattleManager.BridgeX-6f,0,-4f));
        game.battle.OrderBattalion(arcB,new Vector3(BattleManager.BridgeX+6f,0,4f));
        Debug.Log("[CLIP4] albedoLoaded="+(Resources.Load<Texture2D>("Textures/terrain_albedo")!=null)
            +" darkVegObjects="+GameBootstrap.DarkVegCount);
        game.camOverride=true;
        recording=true;
        float t=0f; bool garLogged=false; bool barLogged=false;
        Vector3 baseC=new Vector3(0,6f,-52f);
        Vector3 fightC=new Vector3(BattleManager.BridgeX,1f,0f);
        Vector3 towerTop=new Vector3(-18f,garTower!=null?garTower.Pos.y+garTower.modelTopY:14f,-28f); // scale-fix measured top
        while(t<47f){ // 186140: +1s so opening static hold is 3.5s
            float dt=Time.deltaTime; t+=dt;
            Vector3 pos, look;
            if(t<3.5f){ // 186140: FIRST 3s+ COMPLETELY STATIC at match-start camera (pan 0,-30 zoom 0.85), no orbit/movement
                pos=defCam; look=defLook; // camtwr match-start frame
            } else if(t<12f){ // glide out and orbit the light base
                float a=Mathf.Lerp(-1.2f,0.2f,Mathf.Clamp01((t-6f)/6f));
                Vector3 orbitPos=baseC+new Vector3(Mathf.Sin(a)*58f,34f,Mathf.Cos(a)*58f);
                float k=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-3.5f)/2.5f));
                pos=Vector3.Lerp(defCam,orbitPos,k);
                look=Vector3.Lerp(defLook,baseC,k);
            } else if(t<20f){ // close pass: garrisoned tower, archers on top
                float a=Mathf.Lerp(-0.85f,0.25f,Mathf.Clamp01((t-15f)/5f));
                Vector3 closePos=towerTop+new Vector3(Mathf.Sin(a)*9.5f,11f,Mathf.Cos(a)*9.5f);
                float a0=0.2f;
                Vector3 startPos=baseC+new Vector3(Mathf.Sin(a0)*58f,34f,Mathf.Cos(a0)*58f);
                float k=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-12f)/3f));
                pos=Vector3.Lerp(startPos,closePos,k);
                look=Vector3.Lerp(baseC,towerTop+new Vector3(0,0.6f,0),k);
                if(!garLogged&&t>=17f){
                    garLogged=true;
                    if(garTower!=null) foreach(var e in game.battle.entities)
                        if(e.garrisonTower==garTower){
                            int en=0,tot=0;
                            foreach(var r in e.GetComponentsInChildren<Renderer>(true)){ tot++; if(r.enabled) en++; }
                            Debug.Log("[CLIP4GARRISON] t="+t.ToString("F1")+" archerPos="+e.Pos.ToString("F2")
                                +" towerTopY="+(garTower.Pos.y+garTower.modelTopY).ToString("F2")
                                +" renderersEnabled="+en+"/"+tot+" modelActive="+(e.model!=null&&e.model.activeSelf));
                        }
                }
            } else if(t<35f){ // glide to the bridge, slow orbit on the fight
                float k=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-20f)/4f));
                float a=Mathf.Lerp(0.6f,2.6f,Mathf.Clamp01((t-20f)/15f));
                Vector3 orbitPos=fightC+new Vector3(Mathf.Sin(a)*34f,20f,Mathf.Cos(a)*34f);
                Vector3 startPos=towerTop+new Vector3(Mathf.Sin(0.25f)*9.5f,11f,Mathf.Cos(0.25f)*9.5f);
                pos=Vector3.Lerp(startPos,orbitPos,k);
                look=Vector3.Lerp(towerTop,fightC,k);
            } else { // rise to top-down of the whole island, hold
                float k=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-35f)/9f));
                float a=2.6f;
                Vector3 startPos=fightC+new Vector3(Mathf.Sin(a)*34f,20f,Mathf.Cos(a)*34f);
                pos=Vector3.Lerp(startPos,new Vector3(0,195f,0.01f),k);
                look=Vector3.Lerp(fightC,Vector3.zero,k);
            }
            if(!barLogged&&t>=30f){
                barLogged=true;
                var cam2=game.Cam; float pa=cam2.aspect; cam2.aspect=16f/9f;
                cam2.transform.position=pos; cam2.transform.LookAt(look);
                var rects=new System.Collections.Generic.List<Rect>(); int bars=0;
                foreach(var e in game.battle.entities){
                    if(e==null||!e.isUnit||!e.Alive||e.barRoot==null||!e.barRoot.gameObject.activeSelf) continue;
                    var vp=cam2.WorldToViewportPoint(e.barRoot.position);
                    if(vp.z<=0||vp.x<0||vp.x>1||vp.y<0||vp.y>1) continue;
                    float wpx=0.024f*e.BarWidth/1.15f*1280f; // UpdateBarTransform frac
                    rects.Add(new Rect(vp.x*1280f-wpx/2f,(1-vp.y)*720f-4f,wpx,8f)); bars++;
                }
                int overlaps=0,pairs=0;
                for(int i=0;i<rects.Count;i++) for(int j=i+1;j<rects.Count;j++){ pairs++;
                    if(rects[i].Overlaps(rects[j])) overlaps++; }
                Debug.Log("[CLIP5BAR] t="+t.ToString("F1")+" visibleBars="+bars
                    +" unitBarPx="+(0.024f*1280f).ToString("F1")
                    +" overlappingPairs="+overlaps+"/"+pairs);
                cam2.aspect=pa;
            }
            game.camOverridePos=pos; game.camOverrideLook=look;
            yield return null;
        }
        recording=false;
        Time.captureFramerate=0;
        yield return new WaitForSeconds(0.5f);
        File.WriteAllText(Path.Combine(outDir,"done.txt"),frame.ToString());
        Debug.Log("[CLIP4] DONE frames="+frame+" seconds="+(frame/20f));
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    // clip8 (2026-12-26, Instinct 187090): 30-60 s real recording after the
    // sidebar polish fixes — new side bar populated (5 real battalions,
    // scroll ladder), build menu soldiers/economy/defense tabs, training
    // panel with the quantity slider moving, then battalions marching to a
    // bridge fight. captureFramerate=20, frames 1280x720, AR.
    void ClickBtn(string objName)
    {
        var go = GameObject.Find(objName);
        if (go == null) { Debug.LogWarning("[CLIP8] missing " + objName); return; }
        var b = go.GetComponent<Button>();
        if (b != null) b.onClick.Invoke();
        Debug.Log("[CLIP8] click " + objName + " frame=" + frame);
    }
    IEnumerator RunClip8()
    {
        Loc.SetLangSession(Loc.Ar);
        Tap("GoogleLoginButton");
        yield return new WaitForSeconds(4.2f);
        Tap("Pick_light");
        yield return new WaitForSeconds(0.8f);
        game.playerCiv = 0;
        game.StartBattle();
        yield return new WaitForSeconds(2.0f);
        var b = game.battle;
        b.fogOff = true;
        RenderSettings.fog = false;
        b.elixirP = 1500f; b.wood[0] = 240; b.iron[0] = 180; b.mana[0] = 50f;
        b.crystalHearts[0] = 3; b.water[0] = 320f; b.meat[0] = 140;
        b.fish[0] = 95; b.meals[0] = 120f;
        var barracks = game.PlaceBuilding(0, "barracks", new Vector3(-27f, 0, -33f));
        if (barracks != null) { barracks.constructT = 0f; barracks.buildingLevel = 1; }
        var kinds = new[] { "swordsman", "archer", "knight", "swordsman", "archer" };
        Battalion first = null;
        for (int i = 0; i < kinds.Length; i++)
        {
            var bat = b.SpawnBattalion(0, UnitDef.Get(kinds[i]), 1,
                new Vector3(-16f + i * 8f, 0, -34f));
            if (i == 0) first = bat;
            if (bat != null) foreach (var m in bat.members) { m.hp = m.maxHp = 6000f; m.fogSeen = true; }
        }
        var foe = b.SpawnBattalion(1, UnitDef.DefsFor(1 - game.playerCiv)[0], 1,
            new Vector3(BattleManager.BridgeX, 0, 24f));
        if (foe != null) foreach (var m in foe.members) { m.hp = m.maxHp = 6000f; m.fogSeen = true; }
        Vector3 defCam = game.Cam.transform.position;
        Vector3 defLook = new Vector3(0, 0, -46f);
        game.camOverride = true;
        game.camOverridePos = defCam; game.camOverrideLook = defLook;
        game.RefreshBattleHud();
        yield return new WaitForSeconds(0.5f);
        recording = true;
        Debug.Log("[CLIP8] recording start battalions=" + b.BattalionCount(0));
        yield return new WaitForSeconds(5f);            // side bar in battle
        ClickBtn("BattalionScrollDown");
        yield return new WaitForSeconds(2.5f);          // ladder scrolls
        ClickBtn("BattalionScrollUp");
        yield return new WaitForSeconds(2f);
        ClickBtn("BuildMenuButton");
        yield return new WaitForSeconds(4.5f);          // build menu, soldiers
        ClickBtn("BuildTab_economy");
        yield return new WaitForSeconds(5.5f);          // 9 economy cards
        ClickBtn("BuildTab_defense");
        yield return new WaitForSeconds(3.5f);
        ClickBtn("BuildMenuButton");                    // close menu
        yield return new WaitForSeconds(1f);
        if (barracks != null) game.ShowTrainingPanel(barracks);
        yield return new WaitForSeconds(3.5f);          // training panel
        var tp = GameObject.Find("TrainingPanel");
        var slider = tp != null ? tp.GetComponentInChildren<Slider>() : null;
        if (slider != null)
        {
            float t = 0f;
            while (t < 3f) { t += Time.deltaTime;
                slider.value = Mathf.Lerp(30f, 10f, t / 3f); yield return null; }
            yield return new WaitForSeconds(1.5f);      // cost line at 10
            t = 0f;
            while (t < 2f) { t += Time.deltaTime;
                slider.value = Mathf.Lerp(10f, 30f, t / 2f); yield return null; }
            yield return new WaitForSeconds(1.5f);
        }
        ClickBtn("TrainingClose");
        yield return new WaitForSeconds(1f);
        if (first != null) game.SelectBattalion(first.id);
        if (first != null) b.OrderBattalion(first, new Vector3(BattleManager.BridgeX, 0, 8f));
        if (foe != null) b.OrderBattalion(foe, new Vector3(BattleManager.BridgeX, 0, -8f));
        float gt = 0f;
        Vector3 fightC = new Vector3(BattleManager.BridgeX, 1f, 0f);
        while (gt < 9f)                                 // glide to the bridge fight
        {
            gt += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gt / 5f));
            float a = Mathf.Lerp(0.4f, 1.6f, Mathf.Clamp01(gt / 9f));
            Vector3 orbit = fightC + new Vector3(Mathf.Sin(a) * 36f, 22f, Mathf.Cos(a) * 36f);
            game.camOverridePos = Vector3.Lerp(defCam, orbit, k);
            game.camOverrideLook = Vector3.Lerp(defLook, fightC, k);
            yield return null;
        }
        recording = false;
        Time.captureFramerate = 0;
        yield return new WaitForSeconds(0.5f);
        File.WriteAllText(Path.Combine(outDir, "done.txt"), frame.ToString());
        Debug.Log("[CLIP8] DONE frames=" + frame + " seconds=" + (frame / 20f));
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
    // clip9 (2026-12-26, Instinct 187149): flat dark-card sidebar/tabs in a
    // short tour, then the army is the clip: 3 battalions a side march to
    // the right bridge and fight there for ~30 s of a ~50 s recording.
    IEnumerator RunClip9()
    {
        Loc.SetLangSession(Loc.Ar);
        Tap("GoogleLoginButton");
        yield return new WaitForSeconds(4.2f);
        Tap("Pick_light");
        yield return new WaitForSeconds(0.8f);
        game.playerCiv = 0;
        game.StartBattle();
        yield return new WaitForSeconds(2.0f);
        var b = game.battle;
        b.fogOff = true;
        RenderSettings.fog = false;
        b.elixirP = 1500f; b.wood[0] = 240; b.iron[0] = 180; b.mana[0] = 50f;
        b.crystalHearts[0] = 3; b.water[0] = 320f; b.meat[0] = 140;
        b.fish[0] = 95; b.meals[0] = 120f;
        var barracks = game.PlaceBuilding(0, "barracks", new Vector3(-27f, 0, -33f));
        if (barracks != null) { barracks.constructT = 0f; barracks.buildingLevel = 1; }
        var kinds = new[] { "swordsman", "archer", "knight", "swordsman", "archer" };
        var mine = new System.Collections.Generic.List<Battalion>();
        for (int i = 0; i < kinds.Length; i++)
        {
            var bat = b.SpawnBattalion(0, UnitDef.Get(kinds[i]), 1,
                new Vector3(11f + i * 8f, 0, -30f));
            if (bat != null) { mine.Add(bat);
                foreach (var m in bat.members) { m.hp = m.maxHp = 3000f; m.fogSeen = true; } }
        }
        var foes = new System.Collections.Generic.List<Battalion>();
        var foeDefs = UnitDef.DefsFor(1 - game.playerCiv);
        for (int i = 0; i < 3; i++)
        {
            var foe = b.SpawnBattalion(1, foeDefs[Mathf.Min(i, foeDefs.Length - 1)], 1,
                new Vector3(19f + i * 8f, 0, 22f));
            if (foe != null) { foes.Add(foe);
                foreach (var m in foe.members) { m.hp = m.maxHp = 3000f; m.fogSeen = true; } }
        }
        Vector3 defCam = game.Cam.transform.position;
        Vector3 defLook = new Vector3(0, 0, -46f);
        game.camOverride = true;
        game.camOverridePos = defCam; game.camOverrideLook = defLook;
        game.RefreshBattleHud();
        yield return new WaitForSeconds(0.5f);
        recording = true;
        Debug.Log("[CLIP9] recording start mine=" + mine.Count + " foes=" + foes.Count);
        yield return new WaitForSeconds(4f);            // flat-card side bar
        ClickBtn("BattalionScrollDown");
        yield return new WaitForSeconds(2f);
        ClickBtn("BattalionScrollUp");
        yield return new WaitForSeconds(1.5f);
        ClickBtn("BuildMenuButton");
        yield return new WaitForSeconds(3f);            // soldiers tab, flat tabs
        ClickBtn("BuildTab_economy");
        yield return new WaitForSeconds(3f);
        ClickBtn("BuildTab_defense");
        yield return new WaitForSeconds(2f);
        ClickBtn("BuildMenuButton");                    // close menu
        yield return new WaitForSeconds(0.8f);
        if (barracks != null) game.ShowTrainingPanel(barracks);
        yield return new WaitForSeconds(3f);
        ClickBtn("TrainingClose");
        yield return new WaitForSeconds(0.8f);
        // the fight: three battalions a side, ordered across the bridge
        for (int i = 0; i < 3 && i < mine.Count; i++)
            b.OrderBattalion(mine[i], new Vector3(19f + i * 8f, 0, 10f));
        for (int i = 0; i < foes.Count; i++)
            b.OrderBattalion(foes[i], new Vector3(19f + i * 8f, 0, -10f));
        if (mine.Count > 0) game.SelectBattalion(mine[0].id);
        float gt = 0f;
        Vector3 fightC = new Vector3(BattleManager.BridgeX, 1f, 0f);
        while (gt < 30f)                               // march + bridge fight
        {
            gt += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gt / 5f));
            float a = Mathf.Lerp(0.4f, 2.2f, Mathf.Clamp01(gt / 30f));
            Vector3 orbit = fightC + new Vector3(Mathf.Sin(a) * 34f, 20f, Mathf.Cos(a) * 34f);
            game.camOverridePos = Vector3.Lerp(defCam, orbit, k);
            game.camOverrideLook = Vector3.Lerp(defLook, fightC, k);
            yield return null;
        }
        recording = false;
        Time.captureFramerate = 0;
        yield return new WaitForSeconds(0.5f);
        File.WriteAllText(Path.Combine(outDir, "done.txt"), frame.ToString());
        Debug.Log("[CLIP9] DONE frames=" + frame + " seconds=" + (frame / 20f));
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}

// Captures the actual device mix (AudioListener output) to a WAV beside the frames.
public class AudioCapture : MonoBehaviour
{
    public string path; System.Collections.Generic.List<float> samples=new System.Collections.Generic.List<float>();
    public int channels=2; public int rate=48000;
    void Awake(){ rate=AudioSettings.outputSampleRate; }
    void OnAudioFilterRead(float[] data,int ch){ channels=ch; lock(samples){ samples.AddRange(data); } }
    public void Save(){
        if(path==null) return;
        float[] data; lock(samples){ data=samples.ToArray(); }
        using(var fs=new System.IO.FileStream(path,System.IO.FileMode.Create))
        using(var bw=new System.IO.BinaryWriter(fs)){
            int byteRate=rate*channels*2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36+data.Length*2);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16);
            bw.Write((short)1); bw.Write((short)channels); bw.Write(rate); bw.Write(byteRate);
            bw.Write((short)(channels*2)); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(data.Length*2);
            foreach(var v in data) bw.Write((short)(UnityEngine.Mathf.Clamp(v,-1f,1f)*32767f));
        }
        Debug.Log("[TKREC] audio samples="+data.Length+" ch="+channels+" rate="+rate);
    }
}
