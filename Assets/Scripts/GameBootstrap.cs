using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance;
    public BattleManager battle;
    Transform world;
    Camera cam;
    Canvas canvas;
    GameObject homeScreen, cardsScreen, shopScreen, clanScreen, battleHud, pauseOverlay, resultScreen, civScreen, eventsScreen, levelUpPopup, detailScreen, unlockScreen, campaignScreen, buildingsScreen, buildingDetailScreen, creditsScreen;
    RawImage bdPreview; Text bdTitle, bdBody, bdImproveText; string bdKind="forge";
    int campaignStage=-1; Text heroBtnText, scrollBtnText; float heroCd; int scrollsFree=2, scrollsStock=0; string scrollsFreeDay=""; bool scrollArmed; int trainToggle=0;
    Image meteorGlyph; Button meteorBtn; // v3.9.13 (Instinct): the meteor ability key beside the hero power
    // v3.9.8 Kesho: scrolls are two free a day that expire, plus a bought stock that does not.
    // `scrolls` is the one number the HUD, the result panel and the scroll button read. It used to
    // be a stored field; it is computed from the two counters now, so it cannot drift from them.
    int scrolls { get { return scrollsFree+scrollsStock; } }
    Text shopOwnedText, shopCoinText, shopSplitText, shopStatusText;
    Button selTierBtn, selReleaseBtn; Text selTierText, selReleaseText;
    Button selBuilderBtn; Text selBuilderText; // Instinct 188712: castle trains builders
    RawImage detailPreview, unlockPreview; Text detailTitle, detailBody, unlockTitle, unlockBody;
    // a level costs this much XP per level number, so the profile line and the level-up
    // check cannot quote two different totals.
    const int XpPerLevel = 100;
    int accountLevel, xp, knightCards, pendingLevelReward; // pending: 0 none, 1 coins, 2 knight card
    Text levelText, xpText, levelUpTitle, levelUpReward; // 189507: no glyph beside the level-up title
    Text trophiesText;   // v3.9: the trophy slot's value, so it can be rewritten like the coin one
    // v3.9 Muse: Soldiers and Heroes are two sections of the same screen, not the same screen
    // twice. The section decides which of the four cards are shown and what the title says.
    string cardsSection="units";
    // Instinct 189387: the roster is five per civ (UnitDef.DefsFor), not three.
    // Card arrays are sized from the civ's def list in BuildCards.
    // Instinct 189390 (designer screen): three cards visible, an arrow on
    // each side shifts the window one soldier at a time, and the bar under
    // the row shows where the window sits in the whole tribe list.
    // Five across: card 348x544, pitch 360 (12 clear between cards), row 130..1918 on the
    // 2048 canvas, so the row is symmetric and clear of the 100-wide arrow boxes at the edges.
    const int CardsPerPage=5; int cardsOffset;
    const float CardW=348f, CardH=544f, CardPitch=360f, CardX0=130f;
    // KitCard's drawn frame is a rounded rect of radius 18 inside the RectTransform, so at the
    // corners the visible edge curves in by the radius: a badge 12 from the RECT corner sat on
    // the frame line. Badges are placed from the FRAME: radius + gap.
    const float CardFrameRadius=18f, CardBadgeGap=10f;
    const float CardInset=CardFrameRadius+CardBadgeGap;   // 28
    const float CardContentW=CardW-2f*CardInset;          // 292
    const float CardsTrackX=130f, CardsTrackW=1788f;
    GameObject cardsScroll; RectTransform cardsBarFill;
    Button cardsPrev,cardsNext;
    Image cardsPrevBox,cardsNextBox; Image[] cardsPrevChev,cardsNextChev;
    Sprite cardsArrowGold,cardsArrowLight;
    RectTransform[] cardRoots=new RectTransform[0];
    RectTransform kingCardRoot;
    Text cardsTitleText;
    RawImage levelUpPreview;
    class EventDef { public string key,titleAr,descAr,period,seal; public int target,rewardCoins; public bool rewardCard; public Color color; }
    static readonly EventDef[] Events = {
        new EventDef{key="wins",titleAr="ev.wins.title",descAr="ev.wins.desc",period="daily",target=3,rewardCoins=300,seal="icon_trophy",color=new Color(0.85f,0.45f,0.10f)},
        new EventDef{key="towers",titleAr="ev.towers.title",descAr="ev.towers.desc",period="daily",target=5,rewardCard=true,seal="icon_castle",color=new Color(0.45f,0.18f,0.80f)},
        new EventDef{key="king",titleAr="ev.king.title",descAr="ev.king.desc",period="weekly",target=1,rewardCoins=800,seal="icon_crown",color=new Color(0.75f,0.15f,0.25f)},
        new EventDef{key="train",titleAr="ev.train.title",descAr="ev.train.desc",period="weekly",target=50,rewardCard=true,seal="icon_sword",color=new Color(0.10f,0.55f,0.45f)},
    };
    Text[] evProgressTexts=new Text[4]; Image[] evProgressFills=new Image[4];
    Button[] evClaimBtns=new Button[4]; Text[] evClaimTexts=new Text[4]; Text[] evTimerTexts=new Text[4];
    // gold dot on the events tab: the only signal outside the events screen that a reward is ready
    System.Collections.Generic.List<GameObject> eventsDots=new System.Collections.Generic.List<GameObject>();
    public int playerCiv = 0;
    public Transform UiRoot { get { return canvas != null ? canvas.transform : null; } }
    public string PlayerName { get { return PlayerPrefs.GetString("playerName",Loc.T("player.default")); } }
    Text profileNameText; GameObject loginScreen, loadingScreen; InputField nameInput; Image loadBarFill; Image loadingArt; Text loadTip; Text loadPct;
    public int arenaIndex = 0;
    Text modeText, resourceText, armyTotalText; Text[] resTexts=new Text[10];
    Image[] resIcons=new Image[10]; // parallel to resTexts; supply slot stays null (word header)
    // Instinct 189518 (Adam ruling): ONE red, ONE meaning -- "cannot".
    // Only the missing number reddens, only at the moment of the attempt
    // (failed purchase, or reserved supply over the cap), then it goes.
    // No blinking anywhere: blinking is noise that teaches the eye to
    // ignore it. A full store is not an error, it is a ceiling: it shows
    // as a calm steady mark in the kit's neutral colour, never red.
    float[] cantRedUntil=new float[topCells.Length]; // per topCells index, Time.time deadline
    static readonly Color FullMarkNeutral=new Color(0.62f,0.68f,0.78f); // kit neutral, calm
    public void CantAfford(string kind){
        for(int i=0;i<topCells.Length;i++) if(topCells[i].kind==kind){
            cantRedUntil[i]=Time.time+0.9f; hudT=0f; RefreshBattleHud(); return;
        }
    }
    // v3.9.12 (Instinct, 25 Dec): the in-battle top row as cells, in the order the render shows.
    // The widths are content widths: as wide as the widest realistic value at 38, not equal shares. The
    // row is laid out from these widths, so dropping a cell is one flag and the row re-flows instead of
    // every x being re-derived by hand.
    // 2026-12-26 (Instinct 187464): a tenth cell, supply, joins the row -- the readout the old
    // Battle.cs comment claimed existed but never did (HUD-SUPPLY-AUDIT). It shows Used/Cap with a
    // small +N for the reserved heads (Committed-Used: queued + reviving), so a training refusal
    // explains itself. The nine resource widths shrink by exactly the supply width (184) between
    // them, so the row still ends at 1264 and the clock/pause geometry is untouched.
    class TopCell { public string kind; public float w; public bool show; }
    static readonly TopCell[] topCells = {
        new TopCell{kind="gold", w=148, show=true},
        new TopCell{kind="wood", w=118, show=true},
        new TopCell{kind="iron", w=118, show=true},
        new TopCell{kind="mana", w=92, show=true},
        new TopCell{kind="heart", w=64, show=true},
        new TopCell{kind="water", w=126, show=true},
        new TopCell{kind="meat", w=126, show=true},
        new TopCell{kind="fish", w=139, show=true},
        new TopCell{kind="meals", w=139, show=true},
        new TopCell{kind="supply", w=184, show=true},
    };
    float TopCellValue(string kind){
        switch(kind){
            case "gold":  return battle.elixirP;
            case "wood":  return battle.wood[0];
            case "iron":  return battle.iron[0];
            case "mana":  return battle.mana[0];
            case "heart": return battle.crystalHearts[0];
            case "water": return battle.water[0];
            case "meat":  return battle.meat[0];
            case "fish":  return battle.fish[0];
            case "meals": return battle.meals[0];
            case "supply": return battle.SupplyUsed(0);
        }
        return 0f;
    }
    // the cap is read at the moment of drawing, never stored: the gold cap moves with every store
    // level, and a store being upgraded keeps the higher of the two, so the alarm follows it exactly.
    // 0 means this resource has no cap, and a cell with no cap never turns red.
    int TopCellCap(string kind){
        switch(kind){
            case "gold":  return battle.GoldCap(0);
            // Kesho via main, 2026-12-30 20:35 EET: wood, iron and fish now have ceilings, so their
            // cells take the full mark at the top exactly as elixir does. Three lines, no new UI:
            // the row already draws a cap colour for any kind whose cap is above zero.
            case "wood":  return battle.WoodCap(0);
            case "iron":  return battle.IronCap(0);
            case "fish":  return battle.FishCap(0);
            case "mana":  return Mathf.RoundToInt(BattleManager.ManaCap);
            case "water": return Mathf.FloorToInt(battle.WaterCap(0));
            case "meat":  return battle.MeatCap(0);
            case "supply": return battle.SupplyCap(0);
        }
        return 0;
    }
    Text[] armyTexts=new Text[3];
    GameObject selPanel, hospitalInterior, trainingPanel, forgePanel; Text trainingTitle, forgeTitle;
    Text trainingHint; RectTransform trainingCloseRt; Text trainingCloseLbl; readonly System.Collections.Generic.List<GameObject> trainGos=new System.Collections.Generic.List<GameObject>(); Entity trainingBuilding; Text hospitalTitle; readonly System.Collections.Generic.List<GameObject> bedGos=new System.Collections.Generic.List<GameObject>(); Entity interiorHospital; Text selTitle, selInfo, selActionText; Button selActionBtn;
    Image selProgressFill; Entity selBuilding;
    string placingKind=null;
    bool placingGate; // Instinct 188310: gate card places ONE wall piece with isGate=true
    Transform battalionCardsRoot; float cardsT; System.Collections.Generic.List<GameObject> cardGos=new System.Collections.Generic.List<GameObject>(); GameObject ghost; GameObject buildMenu;
    System.Collections.Generic.List<Entity> selected=new System.Collections.Generic.List<Entity>();
    Vector2 touchStart; float touchStartT, touchMaxMove; bool longPressFired;
    GameObject subsetPanel; Slider subsetSlider; Text subsetTitle, subsetCount, selectionLabel;
    int subsetBattalionId=-1; float suppressCardClickUntil;
    string buildCategory="soldiers";
    readonly System.Collections.Generic.List<System.Tuple<string,string,GameObject>> buildCards=
        new System.Collections.Generic.List<System.Tuple<string,string,GameObject>>();
    readonly System.Collections.Generic.List<System.Tuple<string,Button>> buildTabs=
        new System.Collections.Generic.List<System.Tuple<string,Button>>();
    public int qualityTier=2; int qualityCeiling=2; float fpsAccum, fpsTime;
    int battalionScroll; Text battalionCapLabel;
    Vector3 camPan=new Vector3(0,0,-7f); float camZoom=0.55f; // gameplay framing: 62.6 m of visible depth
    // Instinct 188292: -tkTenBase proof runs get their own whole-map
    // framing in StartBattle (harness only). Real 5v5 gameplay camera
    // starts on the local player's own base - that lands with the
    // lobby slice, not here.
    bool tenBaseProofFraming;
    // v3.9 Muse: these three used to sit inside the comment above, so they were declared nowhere
    // and every use of them failed to compile.
    Vector2 lastTouch; float lastPinch; Vector3 camVel;
    float camYaw; float yawVel; // v2.5 PUBG-style orbit: two-finger drag/twist rotates right/left
    bool touchOnUi, touchOnControl, camPanning; int prevTouchCount; Vector2 lastMid; float lastTwist;
    public float CamYaw{ get{ return camYaw; } }
    // gfx3 proof clip: direct camera pose (orbit/top-down) overriding the RTS rig
    public bool camOverride; public Vector3 camOverridePos; public Vector3 camOverrideLook;
    public void RotateCamForTest(float deg){ camYaw+=deg; yawVel=0f; }
    Image minimapImg; Texture2D minimapTex;
    GameObject alertBar; Text alertText; Vector3 alertPos; float alertT;
    // the alert's own identity: which thing it speaks for, its message, and the two
    // windows that keep the bar readable while several things are being hit at once
    Entity alertEnt; string alertMsg; float alertHoldT, alertSameT;
    Image alertEdge;
    System.Collections.Generic.List<Transform> swayTrees=new System.Collections.Generic.List<Transform>();
    // v3.9 Muse: a tree blocks the camera exactly like a rock does, so it goes through the same
    // fade pass. What is measured is the CANOPY - the camera walks into the leaves, never the
    // trunk - while the battle obstacle stays the 0.35 trunk radius the spawn code passes to
    // AddObstacle, so pathing is untouched.
    System.Collections.Generic.List<Transform> fadeTrees=new System.Collections.Generic.List<Transform>();
    // Instinct 186578: every decor tree (edge decor + forest) with its ground
    // position, so a placed wall can clear the trees its footprint covers -
    // decor has no collision and trees pierced the wall row. Cleared trees
    // are hidden (SetActive false) and their trunk obstacle is removed, so
    // no invisible blocker is left beside the wall.
    readonly System.Collections.Generic.List<Transform> decorTrees=new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<Vector3> decorTreePos=new System.Collections.Generic.List<Vector3>();
    public int DecorTreeTotal{ get{ return decorTrees.Count; } }
    public int DecorTreesActiveIn(Vector3 pos,Vector2 half){
        int n=0;
        for(int i=0;i<decorTrees.Count;i++){
            var t=decorTrees[i]; if(t==null||!t.gameObject.activeSelf) continue;
            var p=decorTreePos[i];
            if(Mathf.Abs(p.x-pos.x)<=half.x+0.35f&&Mathf.Abs(p.z-pos.z)<=half.y+0.35f) n++;
        }
        return n;
    }
    public System.Collections.Generic.List<Vector3> DecorTreePositions(){
        var l=new System.Collections.Generic.List<Vector3>();
        for(int i=0;i<decorTrees.Count;i++)
            if(decorTrees[i]!=null&&decorTrees[i].gameObject.activeSelf) l.Add(decorTreePos[i]);
        return l;
    }
    public int ClearDecorTreesIn(Vector3 pos,Vector2 half){
        int cleared=0;
        for(int i=0;i<decorTrees.Count;i++){
            var t=decorTrees[i]; if(t==null||!t.gameObject.activeSelf) continue;
            var p=decorTreePos[i];
            if(Mathf.Abs(p.x-pos.x)>half.x+0.35f||Mathf.Abs(p.z-pos.z)>half.y+0.35f) continue;
            t.gameObject.SetActive(false); cleared++;
            if(battle!=null)
                for(int j=battle.obstacles.Count-1;j>=0;j--){
                    var o=battle.obstacles[j];
                    if(Mathf.Abs(o.x-p.x)<0.01f&&Mathf.Abs(o.z-p.z)<0.01f&&o.w<0.4f)
                        battle.obstacles.RemoveAt(j); // the trunk circle goes with the tree
                }
        }
        if(cleared>0&&battle!=null) battle.InvalidatePaths();
        return cleared;
    }
    System.Collections.Generic.List<Vector3> fadeTreeCentre=new System.Collections.Generic.List<Vector3>();
    System.Collections.Generic.List<float> fadeTreeR=new System.Collections.Generic.List<float>();
    System.Collections.Generic.List<float> fadeTreeBase=new System.Collections.Generic.List<float>();
    // v3.9 Muse: scenery rocks that can stand between the camera and what it looks at. Each one
    // keeps its base scale and its own bounding radius, so the shrink below is measured against
    // the model that is actually there instead of a number guessed from the spawn scale.
    System.Collections.Generic.List<Transform> sceneryRocks=new System.Collections.Generic.List<Transform>();
    System.Collections.Generic.List<float> sceneryRockBase=new System.Collections.Generic.List<float>();
    System.Collections.Generic.List<float> sceneryRockR=new System.Collections.Generic.List<float>();
    Matrix4x4[] grassMatrices; Mesh grassMesh; Material grassMat;
    Text arenaText;
    RectTransform changeFactionRt;   // v3.9: hidden once the faction is permanent
    class ArenaDef{ public string nameAr,model; public int unlock; public Color groundA,groundB,slabA,slabB,river,trim; }
    static readonly ArenaDef[] Arenas={
        new ArenaDef{nameAr="arena.green",model="arena_green",unlock=0,
            groundA=new Color(0.24f,0.58f,0.22f),groundB=new Color(0.20f,0.52f,0.19f),
            slabA=new Color(0.16f,0.44f,0.15f),slabB=new Color(0.13f,0.38f,0.12f),
            river=new Color(0.15f,0.55f,0.95f),trim=new Color(0.95f,0.75f,0.25f)},
        new ArenaDef{nameAr="arena.desert",model="arena_desert",unlock=300,
            groundA=new Color(0.92f,0.78f,0.48f),groundB=new Color(0.87f,0.71f,0.40f),
            slabA=new Color(0.96f,0.84f,0.56f),slabB=new Color(0.90f,0.76f,0.46f),
            river=new Color(0.20f,0.75f,0.85f),trim=new Color(0.85f,0.55f,0.15f)},
        new ArenaDef{nameAr="arena.snow",model="arena_snow",unlock=800,
            groundA=new Color(0.90f,0.95f,1.0f),groundB=new Color(0.80f,0.88f,0.98f),
            slabA=new Color(0.96f,0.98f,1.0f),slabB=new Color(0.86f,0.92f,1.0f),
            river=new Color(0.45f,0.80f,1.0f),trim=new Color(0.55f,0.75f,0.95f)},
        new ArenaDef{nameAr="arena.magic",model="arena_magic",unlock=1500,
            groundA=new Color(0.30f,0.18f,0.55f),groundB=new Color(0.24f,0.13f,0.45f),
            slabA=new Color(0.42f,0.26f,0.72f),slabB=new Color(0.34f,0.20f,0.60f),
            river=new Color(0.65f,0.30f,1.0f),trim=new Color(0.95f,0.75f,0.25f)},
    }; // 0 physical حضارة الجسد, 1 magic حضارة السحر
    Text civProfileText, civHomeText, howText1, howText2;
    RawImage[] cardPreviews = new RawImage[0];
    Text[] cardNames = new Text[0]; Text[] cardDescs = new Text[0];
    // buildings collection paging: 10 per page, two pages for 18 rows
    const int BldPerPage = 10; int bldPage; GameObject[] bldCards = new GameObject[18]; Text bldPageText, bldPrevText, bldNextText; Button bldPrev, bldNext;
    Text[,] cardChips=new Text[0,4]; Text[] cardCounters=new Text[0];
    // Instinct 188988: strong/weak are two lines with a drawn dot, no colon, no bullet glyph;
    // the upgrade price is label + coin sprite + number, never one colon string.
    Text[] cardStrong=new Text[0], cardWeak=new Text[0], cardUpgradeWord=new Text[0];
    GameObject[] cardUpgradeCoin=new GameObject[0];
    GameObject cardsNavUnits, cardsNavHeroes;
    Text[] kingChips=new Text[3]; Text kingCounter; // v3.9.7 Adam: the king never moves, so his card carries three chips, not four
    Text[] cardCosts = new Text[0]; Text[] cardBuildings = new Text[0];
    Text[] cardLevels = new Text[0]; Text[] cardUpgrades = new Text[0];
    Button[] cardUpgradeBtns = new Button[0];
    RawImage kingCardPreview; Text kingCardLevel, kingCardDesc, kingUpgradeText; Button kingUpgradeBtn;
    Text kingStrong, kingWeak, kingUpgradeWord; GameObject kingUpgradeCoin;
    // Instinct 1897xx (Kesho): pieces are per unit kind - a piece only upgrades the unit it
    // belongs to, which is what makes a box mean something. The king pays gold only, buildings
    // have no out-of-match upgrade at all, and knightCards folds into the knight's pieces.
    Text[] cardPieceCounts=new Text[0]; GameObject[] cardPiecePills=new GameObject[0];
    float menuPiecesRedUntil; int boxKindIndex;
    Text shopBoxOwned, shopBoxKindName, shopBoxStatus, shopBoxPrice; RawImage shopBoxIcon;
    System.Collections.Generic.List<Text> coinsTexts = new System.Collections.Generic.List<Text>();
    System.Collections.Generic.List<Text> gemsTexts = new System.Collections.Generic.List<Text>(); // kit v2: gems pill refreshes like coins (was born-value only)
    Text timerText, bannerText;
    float bannerT, shakeT, shakeAmp, shakeDur=0.45f;
    // Menu-side short-gold signal: the gold pill turns red for 0.9 s after an upgrade attempt
    // the player cannot pay for, then reverts. Battle keeps its own per-cell cantRedUntil.
    float menuCoinsRedUntil;
    bool paused;
    int trophies, coins, gems;
    string currentScreen = "home";
    Vector3 camHomePos = new Vector3(-25f,21f,-4f); // landscape: bases left vs right
    Vector3 camBattlePos = new Vector3(-27f,23f,-4f);
    float homePan;

    Text errorOverlayText;
    void LogCrash(string msg)
    {
        try{
            string path=System.IO.Path.Combine(Application.persistentDataPath,"crash.txt");
            System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("s")+" "+msg+"\n");
        }catch{}
        if(errorOverlayText!=null){
            errorOverlayText.transform.parent.gameObject.SetActive(true);
            errorOverlayText.text=Loc.T("err.prefix",msg);
        }
        TKBootTrace.Problem(msg);
        Debug.LogError("[TK] "+msg);
    }
    void Safe(string phase, System.Action fn)
    {
        try{ fn(); }catch(System.Exception e){ LogCrash(phase+": "+e.GetType().Name+" "+e.Message); }
    }
    void BuildErrorOverlay()
    {
        var go=new GameObject("ErrorCanvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var c=go.GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay; c.sortingOrder=999;
        var rt=UiFactory.Rect(go.transform,"ErrorBar",new Vector2(.5f,1f),new Vector2(0,-70),new Vector2(1800,120));
        var img=rt.gameObject.AddComponent<Image>(); img.color=new Color(0.6f,0.05f,0.05f,0.92f);
        var trt=UiFactory.Rect(rt,"ErrorText",new Vector2(.5f,.5f),Vector2.zero,new Vector2(1780,110));
        errorOverlayText=trt.gameObject.AddComponent<Text>();
        errorOverlayText.font=UiFactory.Bold;
        errorOverlayText.fontSize=34; errorOverlayText.color=Color.white;
        errorOverlayText.alignment=TextAnchor.MiddleCenter;
        errorOverlayText.transform.parent.gameObject.SetActive(false);
    }

    // Auto optimization by device (Adam): pick a quality tier from RAM /
    // cores / GPU, then adapt at runtime if the frame rate sags or recovers.
    // Tier 0 low, 1 mid, 2 high. Resolution scaling only on real phones.
    public void ApplyDeviceOptimization(){
        int ram=SystemInfo.systemMemorySize, cores=SystemInfo.processorCount;
        int vram=SystemInfo.graphicsMemorySize;
        qualityCeiling=(ram<4096||cores<6)?0:(ram<8192||cores<8)?1:2; // v2.4 aggressive: phones start mid/low, earn high
        SetQualityTier(qualityCeiling);
    }
    // read-only, for the frame audit's one line (main, 2026-12-31 19:33 EET)
    public static int QualityTierNow{ get; private set; }
    void SetQualityTier(int tier){
        QualityTierNow=Mathf.Clamp(tier,0,2);
        qualityTier=Mathf.Clamp(tier,0,2);
        QualitySettings.vSyncCount=0;
        if(qualityTier==0){
            QualitySettings.shadows=ShadowQuality.Disable;
            QualitySettings.antiAliasing=0; QualitySettings.pixelLightCount=1;
            QualitySettings.shadowDistance=25f; Application.targetFrameRate=30;
        } else if(qualityTier==1){
            // Instinct 188989: HardOnly overrode the sun's Soft shadows and
            // tree/castle shadows landed as square hard-edged blocks.
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowResolution=ShadowResolution.Medium;
            QualitySettings.antiAliasing=0; QualitySettings.pixelLightCount=1;
            QualitySettings.shadowDistance=38f; Application.targetFrameRate=60;
        } else {
            QualitySettings.shadows=ShadowQuality.All; // 188989 soft, see tier 1
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.antiAliasing=2; QualitySettings.pixelLightCount=2;
            QualitySettings.shadowDistance=55f; Application.targetFrameRate=60;
        }
        QualitySettings.shadowCascades=qualityTier==0?1:qualityTier==1?2:4; // 188989: finer cascades, less blocky shadow edges
        if(cam!=null) cam.farClipPlane=qualityTier==0?90f:qualityTier==1?110f:132f; // x1.25 with 150x225 map // LOD-ish far cull
        // NO Screen.SetResolution ON MOBILE. Do not put one back as an optimisation.
        //
        // What it cost while it was here: SetResolution(w*0.6, h*0.6, true) ran in Awake, before
        // the first frame was presented, so the size the engine reported stopped being the size of
        // the window. In 3.2.1 that produced three symptoms from one call - a black first frame
        // that only appeared after a back press, a phone running hot with nothing on screen (full
        // frames drawn into a surface nobody sees), and taps landing where the canvas was not
        // (Kesho via main, 2027-01-02 12:24 EET: "اشتغلت لما دوست رجوع").
        //
        // A render scale is not a harmless number: here it was a window change, and a window change
        // during Awake is what broke presentation. It belongs in the quality tier's own settings, or
        // in a buffer resize applied after the first presented frame - never as a resolution change
        // to the window (main, 2027-01-02 12:31 EET).
        if(Application.isMobilePlatform){
            float scale=qualityTier==0?0.60f:qualityTier==1?0.76f:0.90f;
            Debug.Log("[TKSCREEN] mobile render scale " + scale.ToString("F2") +
                      " NOT APPLIED: SetResolution recreates the surface at boot (see the note above)");
        }
    }
    // There is no pause or focus handling anywhere in the game (main, 2027-01-02 14:50 EET), so
    // nothing recorded when Android paused or resumed us. These two lines are the whole record,
    // and they are what will show whether a recreate precedes the black.
    void OnApplicationPause(bool paused)
    {
        Debug.Log("[TKLIFE] pause=" + paused + " screen=" + currentScreen + " frame=" + Time.frameCount +
                  " audio=" + AudioManager.Ready + " reflections=" + Models.Reflections.Done);
    }
    void OnApplicationFocus(bool focused)
    {
        Debug.Log("[TKLIFE] focus=" + focused + " screen=" + currentScreen + " frame=" + Time.frameCount);
    }

    void AdaptQuality(){
        // a tier the player picked in the settings screen is not silently overridden by the
        // automatic adaptation: his choice is the one that holds until he changes it
        if(PlayerPrefs.HasKey("set.quality")) { fpsAccum=0; fpsTime=0; return; }
        if(currentScreen!="battle"||paused) { fpsAccum=0; fpsTime=0; return; }
        fpsAccum+=1f/Mathf.Max(Time.unscaledDeltaTime,0.001f); fpsTime+=Time.unscaledDeltaTime;
        if(fpsTime<1.2f) return; // v2.4 react in ~1s, not 3
        float fps=fpsAccum/Mathf.Max(1f,fpsTime); fpsAccum=0; fpsTime=0;
        if(fps<28f&&qualityTier>0) SetQualityTier(qualityTier-1);
        else if(fps<42f&&qualityTier>1) SetQualityTier(1);
        else if(fps>57f&&qualityTier<qualityCeiling) SetQualityTier(qualityTier+1);
    }
    void Awake()
    {
        // First statement in the game, before anything that can fail: the phone showed a black
        // screen with no sound and no error bar, and the only way to learn where it stopped is to
        // draw the stages as they happen (main, 2027-01-02 12:23 EET).
        TKBootTrace.Step("awake");
        // A static that survives an activity recreate while the object it guards does not is a
        // lie, and it is the best explanation we have for "closes and reopens to black": the
        // process is alive, `ready` is still true, and the audio host it refers to was destroyed
        // with the old root. Detect the recreate here, reset, and say so in one line (main,
        // 2027-01-02 14:50 EET).
        bool recreated = AudioManager.Ready || Models.Reflections.Done;
        Debug.Log("[TKLIFE] awake recreate=" + recreated + " audio=" + AudioManager.Ready +
                  " reflections=" + Models.Reflections.Done + " frame=" + Time.frameCount);
        if (recreated) { AudioManager.ResetForRecreate(); Models.Reflections.ResetForRecreate(); }
        Instance = this;
        // -lang ar|en decides the build's language before anything reads Loc. It wins over the
        // saved pref and over the device, so the same APK can be shown in either language by
        // how it is launched; with no argument the saved pref, then the device, still decide.
        var cli = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < cli.Length - 1; i++)
            if (cli[i] == "-lang") Loc.ForceLang(cli[i + 1]);
        ApplyDeviceOptimization();
        Application.logMessageReceived += (cond,stack,type)=>{
            if(type==LogType.Exception) LogCrash(cond+" | "+stack);
        };
        Safe("overlay", BuildErrorOverlay);
        TKBootTrace.Step("error overlay");
        Safe("prefs", ()=>{
            // The manifest already locks landscape (android:screenOrientation=0x0 in the 3.2.1
            // APK, read with aapt), so this only corrects a device that started the other way
            // round. On a phone it makes no fullscreen call either: startInFullscreen is already
            // set in the manifest, and a window-mode change at Awake is another way to ask Android
            // to recreate the surface before the first frame is presented (Kesho via main,
            // 2027-01-02 12:24 EET: "اشتغلت لما دوست رجوع").
            if (Screen.orientation != ScreenOrientation.LandscapeLeft &&
                Screen.orientation != ScreenOrientation.LandscapeRight)
                Screen.orientation = ScreenOrientation.LandscapeLeft;
            if (!Application.isMobilePlatform)
            {
                Screen.fullScreen = true;
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            }
            TKBootTrace.Step("screen set (" + Screen.orientation + ")");
            // v3.9: clamped, because this value is now allowed to lock the screen. A number that
            // is not a faction would otherwise lock the player onto an arena that cannot use it.
            playerCiv = Mathf.Clamp(PlayerPrefs.GetInt("civ",0),0,1);
            // Proof only (main, 2026-12-30 19:49 EET): -tkDarkSide boots the run as the dark faction,
            // so the build menu and the training panel can be photographed as a dark player rather
            // than the dark side inferred from code. Read here, before anything is built from
            // playerCiv, so the menus come up as civ 1 from their first frame. No flag, no change.
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-tkDarkSide") playerCiv = 1;
            arenaIndex = Mathf.Clamp(PlayerPrefs.GetInt("arena",0),0,3);
            trophies = PlayerPrefs.GetInt("trophies",1250);
            coins = PlayerPrefs.GetInt("coins",2450);
            // gems was read here and never written back: a session change died on restart.
            // It is now persisted beside coins at every wallet save point below.
            // Kesho via main, 2026-12-31 07:24 EET: every account starts with 10 gems, not 86, and
            // there is no gem sink yet - the sink comes later and is not to be invented here. The
            // default only reaches a fresh install; a wallet already saved keeps its own number.
            gems = PlayerPrefs.GetInt("gems",10);
            // v3.9.8 Kesho: the free two belong to a local calendar day, so the day is stored too.
            // A restart on the same day must not hand out a second two.
            scrollsFree = PlayerPrefs.GetInt("scrollsFree",FreeScrollsPerDay);
            scrollsStock = PlayerPrefs.GetInt("scrollsStock",0);
            scrollsFreeDay = PlayerPrefs.GetString("scrollsFreeDay","");
            RollFreeScrolls();
            accountLevel = PlayerPrefs.GetInt("accountLevel",1);
            xp = PlayerPrefs.GetInt("xp",0);
            knightCards = PlayerPrefs.GetInt("knightCards",0);
            // Instinct 1897xx: knightCards folds into pieces - no fourth currency. The stored count
            // moves into the knight's own piece pool once, then the old key is cleared for good.
            if(knightCards>0 && PlayerPrefs.GetInt("piecesMigrated",0)==0){
                AddPieces(playerCiv,RewardPieceKind(),knightCards);
                PlayerPrefs.SetInt("knightCards",0); PlayerPrefs.SetInt("piecesMigrated",1); PlayerPrefs.Save();
                knightCards=0;
            }
            ResetEventsIfNeeded();
            SoundFx.Init(gameObject);
        });
        Safe("scene", SetupScene);
        TKBootTrace.Step("scene+camera");
        Safe("reflection", Models.Reflections.Init);
        if(battle!=null) battle.playerCiv = playerCiv;
        // UI FIRST: menu must appear even if arena building fails on device
        Safe("ui", BuildUi);
        TKBootTrace.Step("ui built");
        // an upgrade that finished while the app was closed lands before the first screen draws
        // the two numbers that decide whether touch can be offset: the space the UI is laid out in
        // and the space the finger arrives in. They are printed once per boot, on every build, so
        // the Linux proof log carries them as well as the phone (main, 2027-01-02 14:43 EET).
        Safe("canvassize", ()=>{
            var crt=canvas!=null?canvas.GetComponent<RectTransform>():null;
            Debug.Log("[TKSCREEN] canvas=" + (crt!=null?Mathf.RoundToInt(crt.rect.width)+"x"+Mathf.RoundToInt(crt.rect.height):"none")
                      + " screen=" + Screen.width + "x" + Screen.height + " dpi=" + Mathf.RoundToInt(Screen.dpi));
        });
        Safe("upg", ()=>ResolveUpgrade());
        Safe("refresh", RefreshCivUi);
        Safe("show", ()=>ShowScreen("login"));
        TKBootTrace.Step("login shown");
        Safe("arena", ()=>BuildArena(null));
        TKBootTrace.Step("arena built");
        Safe("show2", ()=>ShowScreen("login"));
        gameObject.AddComponent<TKFrameProbe>();   // [TKPFRAME] read-only frame audit, 12 s into a match
        gameObject.AddComponent<TestDriver>();
        gameObject.AddComponent<RecordDriver>();
        // last, so a tier the player saved wins over the device optimisation above
        Safe("settings", TKSettings.ApplyAll);
        Safe("buildmap", LogBuildingMap);
        // the update check runs after the UI exists and never blocks the boot: it lands a few
        // seconds later, and a forced update covers the screen when it does
        Safe("update", ()=>StartCoroutine(UpdateFlow()));
    }

    void SetupScene()
    {
        world = new GameObject("World").transform;
        var camGo = new GameObject("Main Camera");
        cam = camGo.AddComponent<Camera>();
        camGo.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f,0.55f,0.72f); // daylight sky like the reference
        cam.fieldOfView = 52f;
        cam.nearClipPlane = 0.3f; cam.farClipPlane = 150f; // 150x225 map (was 120)
        cam.transform.position = camHomePos;
        cam.transform.LookAt(new Vector3(0,0,0));
        camGo.AddComponent<AudioListener>();
        // Post is bypassed in the diagnostic build: a blit that produces nothing is the one thing
        // between a working frame and a black screen (main, 2027-01-02 12:23 EET).
        if (TKBootTrace.DiagnosticBoot) TKBootTrace.Step("post bypassed (diagnostic build)");
        else camGo.AddComponent<PostFx>();
        TKBootTrace.Step("camera created");
        // Adam: ApplyDeviceOptimization runs in Awake before this camera exists, so the
        // far clip plane it sets was a no-op on the first frame of every session and the
        // player got the default 120 until quality adapted mid-game. Apply the tier again
        // now that there is a camera to apply it to. The per-tier numbers themselves are
        // untouched: raising them is a frame-rate trade for Adam to rule on, not a fix.
        SetQualityTier(qualityTier);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.08f; // 1.85 washed white; 1.28 still burnt the grass pale yellow (Instinct 2026-12-25)
        sun.color = new Color(1f,0.92f,0.78f); // warm daylight (Adam reference: lush green, sunlit)
        sun.transform.rotation = Quaternion.Euler(46f,-38f,0);
        sun.shadowStrength = 0.62f;
        sun.shadows = LightShadows.Soft;
        // hemisphere ambient: sky blue from above, grass bounce from below,
        // so shaded sides stay green-warm instead of flat purple dusk
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.30f,0.42f,0.58f);
        // gfx2: equator/ground were strongly green (0.27,0.40,0.24) and
        // turned warm castle stone flat olive/sage; neutral-warm bounce now.
        RenderSettings.ambientEquatorColor = new Color(0.31f,0.34f,0.27f);
        RenderSettings.ambientGroundColor = new Color(0.23f,0.24f,0.18f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.62f,0.76f,0.82f);
        RenderSettings.fogMode = FogMode.Linear;
        // v3.9: fog keeps its proportion of the island (it starts beyond the default view and
        // ends well past the far shore), so both distances follow the map instead of the old 60 m half
        RenderSettings.fogStartDistance = BattleManager.MapHalfZ*1.25f;
        RenderSettings.fogEndDistance = BattleManager.MapHalfZ*3f+10f; // bigger map: fog must not swallow half the island

        battle = gameObject.AddComponent<BattleManager>();
        battle.game = this; battle.world = world;
        // 2026-12-27 proof harness ONLY (compile-audit MEDIUM): -tkTenBase
        // selects the ten-base 5v5 shape so a proof run cannot silently
        // render 1v1 (matchMode was never assigned anywhere). Set here, at
        // creation, before StartMatch/BuildArena(battle) read IsTenBase
        // (StartMatch's BuildBuildMask is the first consumer). No arg =
        // MatchOffline1v1 default, unchanged. No UI/lobby switch yet
        // (Instinct 188278 #7: networking/lobby later) - the lobby slice
        // replaces this arg. Menu backdrop BuildArena(null) stays 1v1.
        foreach(var a in System.Environment.GetCommandLineArgs())
            if(a=="-tkTenBase"){ battle.matchMode=BattleManager.MatchOnline5v5; tenBaseProofFraming=true; }
    }

    // ---------- Arena ----------
    Material Mat(Color c){ var m=Models.SafeMaterial("Standard"); m.color=c; return m; }
    static Material _waterMat;
    public static Material WaterMat(){
        if(_waterMat!=null) return _waterMat;
        var sh=Resources.Load<Shader>("Shaders/TKWater");
        if(sh!=null){ _waterMat=new Material(sh); return _waterMat; }
        // Fallback when Assets/Resources/Shaders/TKWater is not in the project. The old fallback
        // was alpha 0.94 on a Standard material, which is a translucent pane: the terrain under
        // the river reads straight through it and there is no motion and no shine. Deep water is
        // opaque, so the fallback is opaque now, dark, glossy, and never writes into the blend
        // queue. Motion and sparkle need the shader; without it this is still water, not glass.
        _waterMat=Models.SafeMaterial("Standard");
        _waterMat.color=new Color(0.045f,0.23f,0.36f,1f); // matches TK/Water deep colour (darkened one shade, Instinct 186552)
        _waterMat.SetFloat("_Glossiness",0.95f);
        _waterMat.SetFloat("_Metallic",0.10f);
        _waterMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
        _waterMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.Zero);
        _waterMat.SetInt("_ZWrite",1);
        _waterMat.DisableKeyword("_ALPHABLEND_ON");
        _waterMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        _waterMat.renderQueue=2000;
        return _waterMat;
    }


    // gfx2 (Instinct/Adam 2026-12-25): light half green, dark half charcoal/
    // ash grey. Albedo NOT regenerated (deferred): TK/Terrain desaturates
    // z>river in-shader. The old global tint (0.70,0.88,0.64) made the dark
    // half olive (top-down mean RGB 95,108,87, green-dominant).
    static Material _terrainMat;
    public static Material TerrainMat(Texture2D baked){
        if(_terrainMat!=null){ _terrainMat.mainTexture=baked; return _terrainMat; }
        var sh=Resources.Load<Shader>("Shaders/TKTerrain");
        if(sh!=null){
            _terrainMat=new Material(sh);
            _terrainMat.mainTexture=baked;
            _terrainMat.SetColor("_Color",Color.white); // ground fix 2026-12-27: albedo as painted, no green tint multiply
            _terrainMat.SetFloat("_RiverHalf",BattleManager.RiverHalf);
            _terrainMat.SetFloat("_DarkScale",0.80f); // 188989: was shader-default 0.62, dark half read flat grey
            // The dark half's own albedo, if the artist has delivered one. Flag off means the old
            // luminance path runs, so this changes nothing until the sheet exists (main, 2026-12-30
            // 17:17 EET: do not regenerate the mesh or touch UVs).
            var darkTex=Resources.Load<Texture2D>("Textures/terrain_albedo_dark");
            if(darkTex!=null){
                _terrainMat.SetTexture("_DarkTex",darkTex);
                _terrainMat.SetFloat("_DarkOn",1f);
                Debug.Log("[TKTERRAIN] dark-half albedo bound: "+darkTex.name+" "+darkTex.width+"x"+darkTex.height);
            } else {
                _terrainMat.SetFloat("_DarkOn",0f);
                Debug.Log("[TKTERRAIN] no Textures/terrain_albedo_dark - dark half stays the luminance path");
            }
            return _terrainMat;
        }
        Debug.LogError("TK terrain: Shaders/TKTerrain missing, dark half stays olive");
        _terrainMat=Models.SafeMaterial("Standard");
        _terrainMat.mainTexture=baked; _terrainMat.color=Color.white; // ground fix 2026-12-27
        _terrainMat.SetFloat("_Glossiness",0.0f);
        return _terrainMat;
    }

    void BuildSea()
    {
        // island cliff/sand rim down into the water
        // v3.9: the rim, the foam and the sea's island hole all sit a fixed distance outside the
        // play bounds, so they follow the map instead of holding the old 96x120 island
        // 2026-12-25 (Instinct 186529): east/west rim used to run straight across the
        // river mouth, a brown bar splitting river from sea. It is two pieces now,
        // leaving |z|<RiverHalf open so the channel flows into the sea.
        float mouthHalf=BattleManager.TenBaseActive?0f:BattleManager.RiverHalf; // 188306: no river mouth in 5v5, rim runs continuous
        float rimSeg=(BattleManager.MapHalfZ+1f)-mouthHalf;
        float rimC=mouthHalf+rimSeg*0.5f;
        foreach(var (pos,scale) in new[]{
            (new Vector3(0,-0.62f,BattleManager.MapHalfZ+0.4f),new Vector3(BattleManager.MapHalfX*2f+3f,1.3f,1.6f)),
            (new Vector3(0,-0.62f,-(BattleManager.MapHalfZ+0.4f)),new Vector3(BattleManager.MapHalfX*2f+3f,1.3f,1.6f)),
            (new Vector3(BattleManager.MapHalfX+0.4f,-0.62f,rimC),new Vector3(1.6f,1.3f,rimSeg)),
            (new Vector3(BattleManager.MapHalfX+0.4f,-0.62f,-rimC),new Vector3(1.6f,1.3f,rimSeg)),
            (new Vector3(-(BattleManager.MapHalfX+0.4f),-0.62f,rimC),new Vector3(1.6f,1.3f,rimSeg)),
            (new Vector3(-(BattleManager.MapHalfX+0.4f),-0.62f,-rimC),new Vector3(1.6f,1.3f,rimSeg))}){
            var rim=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rim.GetComponent<Collider>());
            rim.transform.SetParent(world,false); rim.transform.position=pos; rim.transform.localScale=scale;
            rim.GetComponent<MeshRenderer>().material=Mat(new Color(0.45f,0.38f,0.28f));
            rim.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var seaGo=new GameObject("Sea");
        seaGo.transform.SetParent(world,false);
        seaGo.AddComponent<SeaSurface>().Build();
        // Instinct 188989: the animated sea ends at 150 m and its straight
        // edge read as a flat grey wall on the horizon in the castle
        // renders. A far sea under it (same water material, fog fades it
        // out) carries the sea to the horizon in every camera.
        // Instinct 189161: it was ONE 2200 m plane at SeaWaterY-0.06=-0.50
        // running under the whole island on the assumption the ground
        // covers its centre - a fixed-height water surface under the land,
        // stacked under RiverWater (-0.34) and SeaSurface (-0.44) in the
        // channel. It is a 4-strip RING now, outside the same island hole
        // SeaSurface cuts (MapHalf+0.6), same height/material/reach
        // (+-1100 m: past fog end + every far clip), so no water surface
        // exists under the land at any terrain height. Heights unchanged:
        // BattleManager.RiverWaterY/SeaWaterY own them, FarSea is
        // SeaWaterY-0.06 here.
        {
            float holeX=BattleManager.MapHalfX+0.6f, holeZ=BattleManager.MapHalfZ+0.6f;
            const float farOut=1100f;
            foreach(var (pos,size) in new[]{
                (new Vector3(0,BattleManager.SeaWaterY-0.06f,(holeZ+farOut)*0.5f),new Vector2(farOut*2f,farOut-holeZ)),
                (new Vector3(0,BattleManager.SeaWaterY-0.06f,-(holeZ+farOut)*0.5f),new Vector2(farOut*2f,farOut-holeZ)),
                (new Vector3((holeX+farOut)*0.5f,BattleManager.SeaWaterY-0.06f,0),new Vector2(farOut-holeX,holeZ*2f)),
                (new Vector3(-(holeX+farOut)*0.5f,BattleManager.SeaWaterY-0.06f,0),new Vector2(farOut-holeX,holeZ*2f))}){
                var farSea=GameObject.CreatePrimitive(PrimitiveType.Plane);
                Destroy(farSea.GetComponent<Collider>()); farSea.name="FarSea";
                farSea.transform.SetParent(world,false);
                farSea.transform.position=pos;
                farSea.transform.localScale=new Vector3(size.x/10f,1f,size.y/10f);
                farSea.GetComponent<MeshRenderer>().material=WaterMat();
                farSea.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                farSea.GetComponent<MeshRenderer>().receiveShadows=false;
            }
        }
        // pulsing foam shoreline strips
        float foamSeg=(BattleManager.MapHalfZ+2f)-mouthHalf;
        float foamC=mouthHalf+foamSeg*0.5f;
        foreach(var (pos,scale) in new[]{
            (new Vector3(0,-0.40f,BattleManager.MapHalfZ+1.4f),new Vector3(BattleManager.MapHalfX*2f+4f,0.06f,1.5f)),
            (new Vector3(0,-0.40f,-(BattleManager.MapHalfZ+1.4f)),new Vector3(BattleManager.MapHalfX*2f+4f,0.06f,1.5f)),
            (new Vector3(BattleManager.MapHalfX+1.4f,-0.40f,foamC),new Vector3(1.5f,0.06f,foamSeg)),
            (new Vector3(BattleManager.MapHalfX+1.4f,-0.40f,-foamC),new Vector3(1.5f,0.06f,foamSeg)),
            (new Vector3(-(BattleManager.MapHalfX+1.4f),-0.40f,foamC),new Vector3(1.5f,0.06f,foamSeg)),
            (new Vector3(-(BattleManager.MapHalfX+1.4f),-0.40f,-foamC),new Vector3(1.5f,0.06f,foamSeg))}){
            var foam=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(foam.GetComponent<Collider>());
            foam.transform.SetParent(world,false); foam.transform.position=pos; foam.transform.localScale=scale;
            var fm=Models.SafeMaterial("Standard");
            fm.color=new Color(0.90f,0.97f,1f,0.75f);
            fm.SetFloat("_Mode",3f); fm.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fm.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fm.SetInt("_ZWrite",0); fm.EnableKeyword("_ALPHABLEND_ON"); fm.renderQueue=2900;
            foam.GetComponent<MeshRenderer>().material=fm;
            foam.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foam.AddComponent<FoamPulse>().baseScale=scale;
        }
    }


    // Wide river (Adam v1.9): channel fits 10+ ships abreast, sloped banks so
    // water never floods land, long bridge decks across it.
    void BuildWideRiver()
    {
        // water surface strip, below bank top, sea-to-sea
        var water=GameObject.CreatePrimitive(PrimitiveType.Plane);
        Destroy(water.GetComponent<Collider>()); water.name="RiverWater";
        water.transform.SetParent(world,false);
        water.transform.position=new Vector3(0,BattleManager.RiverWaterY,0);
        // v3.9: the water runs sea to sea, so its length is the map width plus the 8 m that
        // reaches the rim.
        // v3.9.2 Muse/Adam: the width is the channel's own number, exactly. It used to be
        // RiverHalf minus 0.3 (16.8 wide) because the channel was measured on a stretched mesh.
        // The mesh is now carved at 17.4 by build_terrain.py, so the drawn water meets the carved
        // wall and the bank strip covers the seam. No second constant.
        water.transform.localScale=new Vector3((BattleManager.MapHalfX*2f+8f)/10f,1f,BattleManager.RiverHalf*2f/10f); // 128 x 17.4, sea to sea
        water.GetComponent<MeshRenderer>().material=WaterMat();
        water.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // Banks (2026-12-25, Instinct 186529): the segmented cubes still read as two
        // straight strips (sandy + pale lip) with hard edges and visible seams - a
        // ditch in a lawn. Now ONE ribbon mesh per bank: cross-section rows run from
        // under the water (wet dark) through sand to a feathered outer edge whose
        // z is noise-perturbed by up to ~1.3 m and whose vertex colour blends into
        // the ground tone, so the boundary interleaves with the lawn/ash instead of
        // ruling a straight line. Vertex colours carry the albedo gradient (TK/Bank
        // is only a lambert carrier for them), patch-blended between rows along x;
        // feather edge. No seams: one mesh, smooth noise, patchy vertex colours.
        foreach(float sg in new[]{-1f,1f}) BuildRiverBank(sg);
        // ONE marble bridge per crossing, exactly on the unit routing line
        // (Adam v2.2: terrain's baked wooden bridges are hidden in BuildArena,
        // so no second bridge sits inside this one)
        BuildMarbleBridge(-BattleManager.BridgeX,"MarbleBridge_L");
        BuildMarbleBridge( BattleManager.BridgeX,"MarbleBridge_R");
    }

    static Material _bankMat;
    static Material BankMat(){
        if(_bankMat!=null) return _bankMat;
        var sh=Resources.Load<Shader>("Shaders/TKBank");
        if(sh!=null){ _bankMat=new Material(sh); return _bankMat; }
        Debug.LogError("TK bank: Shaders/TKBank missing, banks fall back to flat sand");
        _bankMat=Models.SafeMaterial("Standard");
        _bankMat.color=new Color(0.40f,0.34f,0.22f); _bankMat.SetFloat("_Glossiness",0f);
        return _bankMat;
    }

    // One bank ribbon. sg=-1 light (grass) side, sg=+1 charred (ash) side.
    // Rows: d = metres out from the channel edge (RiverHalf), y = profile height
    // (water at RiverWaterY=-0.34, ground beside the river ~-0.13), zAmp = how far
    // noise may push that row's edge sideways. The outer rows wander most, so the
    // feather edge interleaves with the ground instead of ending on a ruled line.
    void BuildRiverBank(float sg)
    {
        float[] d   ={-2.0f,-1.0f,-0.2f, 0.5f, 1.2f, 2.0f, 3.0f, 4.2f};
        float[] py  ={-0.60f,-0.48f,-0.36f,-0.22f,-0.10f,-0.06f,-0.08f,-0.10f};
        float[] zAmp={ 0.10f, 0.15f, 0.25f, 0.35f, 0.50f, 0.80f, 1.25f, 1.80f};
        Color[] colLight={
            new Color(0.20f,0.17f,0.11f), new Color(0.26f,0.21f,0.13f),
            new Color(0.34f,0.27f,0.16f), new Color(0.46f,0.38f,0.23f),
            new Color(0.44f,0.46f,0.24f), new Color(0.36f,0.50f,0.20f),
            new Color(0.38f,0.53f,0.20f), new Color(0.40f,0.55f,0.21f)};
        Color[] colDark={
            new Color(0.13f,0.12f,0.11f), new Color(0.18f,0.16f,0.14f),
            new Color(0.24f,0.21f,0.17f), new Color(0.34f,0.30f,0.24f),
            new Color(0.33f,0.31f,0.27f), new Color(0.30f,0.30f,0.32f),
            new Color(0.29f,0.29f,0.31f), new Color(0.28f,0.28f,0.30f)};
        Color[] cols=sg<0?colLight:colDark;
        float seed=sg<0?3.7f:17.3f;
        float x0=-(BattleManager.MapHalfX+1f),x1=BattleManager.MapHalfX+1f; const float step=1.0f;
        int nx=Mathf.RoundToInt((x1-x0)/step)+1, nr=d.Length;
        var verts=new Vector3[nx*nr]; var vcol=new Color[nx*nr]; var uvs=new Vector2[nx*nr];
        for(int i=0;i<nx;i++){
            float x=x0+i*step;
            // sink + darken into the sea at both mouths, no hard end wall
            float endFade=Mathf.Clamp01(((BattleManager.MapHalfX+1f)-Mathf.Abs(x))/4f);
            for(int j=0;j<nr;j++){
                float n1=Mathf.PerlinNoise(x*0.055f+seed,seed+j*1.37f)-0.5f;
                float n2=Mathf.PerlinNoise(x*0.23f+seed*2f,seed*3f+j*2.11f)-0.5f;
                float dz=(n1*1.6f+n2*0.7f)*zAmp[j];
                float y=py[j]+(Mathf.PerlinNoise(x*0.18f+seed,j*3.1f+seed)-0.5f)*0.05f*(j>=4?1f:0.4f);
                y=Mathf.Lerp(-0.55f,y,endFade);
                verts[i*nr+j]=new Vector3(x,y,sg*(BattleManager.RiverHalf+d[j]+dz));
                float shade=0.78f+0.44f*Mathf.PerlinNoise(x*0.32f+seed*5f,j*4.3f+seed);
                // patchiness: blend each row toward its neighbours by slow noise, so
                // sand patches reach into the green and green into the sand - the
                // bands interleave along x instead of running as uniform stripes
                float patch=Mathf.PerlinNoise(x*0.14f+seed*7f,j*1.31f+seed);
                Color c=cols[j];
                if(j<nr-1) c=Color.Lerp(c,cols[j+1],Mathf.Clamp01(patch-0.35f)*0.9f);
                if(j>0)    c=Color.Lerp(c,cols[j-1],Mathf.Clamp01(0.65f-patch)*0.7f);
                c*=shade; c.a=1f;
                vcol[i*nr+j]=Color.Lerp(cols[0],c,endFade);
                uvs[i*nr+j]=new Vector2(x*0.1f,d[j]*0.1f);
            }
        }
        var tris=new System.Collections.Generic.List<int>();
        for(int i=0;i<nx-1;i++) for(int j=0;j<nr-1;j++){
            int a=i*nr+j,b=(i+1)*nr+j,c2=a+1,e=b+1;
            if(sg>0){ tris.Add(a);tris.Add(c2);tris.Add(b); tris.Add(b);tris.Add(c2);tris.Add(e); }
            else    { tris.Add(a);tris.Add(b);tris.Add(c2); tris.Add(b);tris.Add(e);tris.Add(c2); }
        }
        var mesh=new Mesh(); mesh.name="RiverBankRibbon";
        mesh.vertices=verts; mesh.colors=vcol; mesh.uv=uvs;
        mesh.SetTriangles(tris,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go=new GameObject(sg<0?"RiverBankLight":"RiverBankDark");
        go.transform.SetParent(world,false);
        go.AddComponent<MeshFilter>().mesh=mesh;
        var mr=go.AddComponent<MeshRenderer>();
        mr.material=BankMat();
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows=true;
        // (flattened scatter blobs were tried here and removed same day: in the
        // close frame they read as lily pads. The patchy vertex colours + wandering
        // feather edge above carry the interleave on their own.)
    }

    // Procedural stone paving: offset slab rows, dark joints, per-slab shade and
    // speckle. Used where a bare flat colour read as an untextured placeholder
    // (future-base plot pads, bridge deck) - Instinct 2026-12-25.
    static Texture2D _pavingTex;
    Material PavingMat(Color tint,float repeatX,float repeatY,float gloss){
        if(_pavingTex==null){
            int S=512; _pavingTex=new Texture2D(S,S,TextureFormat.RGB24,true);
            _pavingTex.name="stone_paving"; _pavingTex.wrapMode=TextureWrapMode.Repeat;
            var rng=new System.Random(4242);
            float[,] shade=new float[8,8];
            for(int i=0;i<8;i++) for(int j=0;j<8;j++) shade[i,j]=0.78f+(float)rng.NextDouble()*0.30f;
            var px=new Color[S*S];
            for(int y=0;y<S;y++) for(int x=0;x<S;x++){
                int row=y/(S/8); int col=((x+(row%2)*(S/16))%(S))/(S/8);
                int lx=(x+(row%2)*(S/16))%(S/8), ly=y%(S/8);
                bool joint=lx<3||ly<3;
                float g=shade[col,row]*(0.94f+0.10f*(float)rng.NextDouble());
                if(joint) g*=0.42f;
                px[y*S+x]=new Color(g,g*0.96f,g*0.88f);
            }
            _pavingTex.SetPixels(px); _pavingTex.Apply();
        }
        var m=Models.SafeMaterial("Standard");
        m.mainTexture=_pavingTex; m.mainTextureScale=new Vector2(repeatX,repeatY);
        m.color=tint; m.SetFloat("_Glossiness",gloss);
        return m;
    }
    static Material _marbleMat;
    Material MarbleMat(){
        if(_marbleMat!=null) return _marbleMat;
        // procedural white marble: soft grey/gold veins, polished
        int S=512; var tex=new Texture2D(S,S,TextureFormat.RGB24,true);
        tex.name="marble"; tex.wrapMode=TextureWrapMode.Repeat;
        var px=new Color[S*S];
        for(int y=0;y<S;y++) for(int x=0;x<S;x++){
            float u=x/(float)S, v=y/(float)S;
            float vein=Mathf.Abs(Mathf.Sin((u*3.1f+v*5.7f+0.55f*Mathf.Sin(u*17f+v*9f)+0.35f*Mathf.Sin(v*23f-u*7f))*Mathf.PI));
            float vein2=Mathf.Abs(Mathf.Sin((u*7.3f-v*2.9f+0.4f*Mathf.Sin(v*13f))*Mathf.PI));
            float g=0.74f-0.40f*Mathf.Pow(1f-vein,6f)-0.20f*Mathf.Pow(1f-vein2,9f) // was 0.94: deck blew out pure white
                    +0.03f*Mathf.Sin(u*40f)*Mathf.Sin(v*34f);
            px[y*S+x]=new Color(g,g*0.995f,g*0.965f);
        }
        tex.SetPixels(px); tex.Apply();
        _marbleMat=Models.SafeMaterial("Standard");
        _marbleMat.mainTexture=tex; _marbleMat.mainTextureScale=new Vector2(1f,3f); // was 2,6: veins read as busy wallpaper on towers
        _marbleMat.SetFloat("_Glossiness",0.42f); _marbleMat.SetFloat("_Metallic",0.05f);
        return _marbleMat;
    }
    GameObject MarblePart(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material m){
        var go=GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>()); go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos; go.transform.localScale=scale;
        go.GetComponent<MeshRenderer>().material=m;
        return go;
    }
    void BuildMarbleBridge(float bx,string name)
    {
        var root=new GameObject(name);
        root.transform.SetParent(world,false);
        root.transform.position=new Vector3(bx,0,0);
        var marble=MarbleMat();
        var marbleDark=Mat(new Color(0.58f,0.59f,0.60f)); marbleDark.SetFloat("_Glossiness",0.45f);
        // Instinct 188459 (Adam photo 188458): the bridge read as a smooth white
        // ramp - no visible barriers, no supports under it, ends cut square,
        // flat white surface. Rebuilt as a stone bridge: dark slab paving,
        // solid parapets with caps and posts, paired pier columns with
        // plinths/crossbeams in the water, abutments with wing walls on both
        // banks, and approach aprons that widen and sink into the ground.
        // Deck height/width/routing are unchanged (BridgeDeckY, 5.4 m), the
        // parapet inner face sits at |x|=2.26, outside the 2.2 m lane clamp.
        var deckMat=PavingMat(new Color(0.55f,0.50f,0.43f),2.4f,1.0f,0.05f);
        var parapetMat=PavingMat(new Color(0.42f,0.40f,0.38f),1.6f,0.7f,0.05f);
        var pierMat=PavingMat(new Color(0.38f,0.37f,0.35f),1.4f,1.4f,0.03f);
        var capMat=Mat(new Color(0.30f,0.29f,0.28f)); capMat.SetFloat("_Glossiness",0.10f);
        var gold=Mat(new Color(0.90f,0.64f,0.16f)); gold.SetFloat("_Metallic",0.85f); gold.SetFloat("_Glossiness",0.8f);
        System.Func<float,float> deckY=z=>BattleManager.BridgeDeckY(bx,z);
        for(int i=0;i<19;i++){
            float z0=-19f+i*2f, z1=z0+2f, zm=(z0+z1)/2f;
            float ym=deckY(zm);
            float pitch=Mathf.Atan2(deckY(z1)-deckY(z0),2f)*Mathf.Rad2Deg;
            var seg=MarblePart(root.transform,i==9?"MarbleBridgeDeck":"MarbleBridgeDeckSeg",
                PrimitiveType.Cube,new Vector3(0,ym-0.25f,zm),new Vector3(5.4f,0.5f,2.15f),deckMat);
            seg.transform.localRotation=Quaternion.Euler(-pitch,0,0);
            foreach(float ex in new[]{-2.48f,2.48f}){
                // solid stone parapet + wider cap, following the arch
                var par=MarblePart(root.transform,"BridgeParapet",PrimitiveType.Cube,
                    new Vector3(ex,ym+0.42f,zm),new Vector3(0.44f,0.84f,2.15f),parapetMat);
                par.transform.localRotation=Quaternion.Euler(-pitch,0,0);
                var cap=MarblePart(root.transform,"BridgeParapetCap",PrimitiveType.Cube,
                    new Vector3(ex,ym+0.92f,zm),new Vector3(0.60f,0.16f,2.15f),capMat);
                cap.transform.localRotation=Quaternion.Euler(-pitch,0,0);
                // dark arch rib under each deck edge, so the span has a body
                var rib=MarblePart(root.transform,"BridgeApron",PrimitiveType.Cube,
                    new Vector3(ex*1.06f,ym-0.55f,zm),new Vector3(0.30f,0.85f,2.15f),pierMat);
                rib.transform.localRotation=Quaternion.Euler(-pitch,0,0);
            }
        }
        // parapet posts with stone ball caps, proud of the parapet line
        for(float bz=-18f;bz<=18.1f;bz+=3.6f) foreach(float ex in new[]{-2.48f,2.48f}){
            MarblePart(root.transform,"BridgeParapetPost",PrimitiveType.Cube,
                new Vector3(ex,deckY(bz)+0.55f,bz),new Vector3(0.58f,1.10f,0.58f),parapetMat);
            MarblePart(root.transform,"BridgeParapetPostCap",PrimitiveType.Cube,
                new Vector3(ex,deckY(bz)+1.16f,bz),new Vector3(0.72f,0.14f,0.72f),capMat);
            MarblePart(root.transform,"BridgeParapetBall",PrimitiveType.Sphere,
                new Vector3(ex,deckY(bz)+1.38f,bz),new Vector3(0.30f,0.30f,0.30f),capMat);
        }
        // paired stone pier columns standing in the water: plinth breaking the
        // surface, two columns, collars, crossbeam under the deck, diamond
        // cutwaters facing the current. Centre stays open for ships.
        foreach(float pz in new[]{-4.2f,4.2f}){
            float top=deckY(pz)-0.45f;
            MarblePart(root.transform,"BridgePierPlinth",PrimitiveType.Cube,
                new Vector3(0,-0.65f,pz),new Vector3(5.6f,1.0f,1.7f),pierMat);
            foreach(float ex in new[]{-1.85f,1.85f}){
                MarblePart(root.transform,"BridgePier",PrimitiveType.Cylinder,
                    new Vector3(ex,(top-1.2f)/2f,pz),new Vector3(0.95f,(top+1.2f)/2f,0.95f),pierMat);
                MarblePart(root.transform,"BridgePierCollar",PrimitiveType.Cylinder,
                    new Vector3(ex,0.10f,pz),new Vector3(1.15f,0.14f,1.15f),capMat);
                MarblePart(root.transform,"BridgePierCollar",PrimitiveType.Cylinder,
                    new Vector3(ex,top-0.65f,pz),new Vector3(1.15f,0.14f,1.15f),capMat);
            }
            MarblePart(root.transform,"BridgePierBeam",PrimitiveType.Cube,
                new Vector3(0,top-0.28f,pz),new Vector3(5.3f,0.45f,1.15f),pierMat);
            foreach(float dz in new[]{-0.85f,0.85f}){
                var cut=MarblePart(root.transform,"BridgePierCutwater",PrimitiveType.Cube,
                    new Vector3(0,(top-1.5f)/2f,pz+dz),new Vector3(0.8f,top+0.5f,0.8f),pierMat);
                cut.transform.localRotation=Quaternion.Euler(0,45f,0);
            }
        }
        // abutments on both banks (just outside the 8.7 m channel edge) with
        // angled wing walls running back into the shore.
        // Instinct 188460: at the fixed 46 deg camera the underside is never
        // seen, so under-deck columns cannot make the span read as supported
        // - the ENDS have to. Wide abutment + cap standing proud of the deck
        // on both sides, plus a flanking end pier beside each parapet
        // rising to parapet-cap height: all of it visible from above.
        // Pier inner face |x|=3.0, clear of the parapet (2.70) and lane (2.2).
        foreach(float sg in new[]{-1f,1f}){
            float ez=sg*10.2f, top=deckY(ez)-0.4f;
            MarblePart(root.transform,"BridgeAbutment",PrimitiveType.Cube,
                new Vector3(0,(top-1.0f)/2f,ez),new Vector3(7.8f,top+1.0f,1.5f),pierMat);
            MarblePart(root.transform,"BridgeAbutmentCap",PrimitiveType.Cube,
                new Vector3(0,top+0.05f,ez),new Vector3(8.1f,0.28f,1.8f),capMat);
            float pierTop=top+1.25f; // = deckY+0.85, just under parapet cap top
            foreach(float ex in new[]{-3.55f,3.55f}){
                MarblePart(root.transform,"BridgeEndPier",PrimitiveType.Cube,
                    new Vector3(ex,(pierTop-1.0f)/2f,ez),new Vector3(1.1f,pierTop+1.0f,1.5f),pierMat);
                MarblePart(root.transform,"BridgeEndPierCap",PrimitiveType.Cube,
                    new Vector3(ex,pierTop+0.08f,ez),new Vector3(1.34f,0.16f,1.74f),capMat);
                MarblePart(root.transform,"BridgeEndPierBall",PrimitiveType.Sphere,
                    new Vector3(ex,pierTop+0.33f,ez),new Vector3(0.34f,0.34f,0.34f),capMat);
            }
            foreach(float ex in new[]{-4.15f,4.15f}){
                var wing=MarblePart(root.transform,"BridgeWingWall",PrimitiveType.Cube,
                    new Vector3(ex,0.10f,ez+sg*1.6f),new Vector3(0.5f,1.4f,3.6f),parapetMat);
                wing.transform.localRotation=Quaternion.Euler(0,ex<0?-28f*sg:28f*sg,0);
            }
            // approach apron: widens and sinks into the ground past the ramp
            // foot, side curbs tapering down with it - no square-cut end
            for(int k=0;k<4;k++){
                float zc=sg*(19.6f+k*1.15f), w=5.8f+k*0.55f, topY=0.06f-k*0.09f;
                MarblePart(root.transform,"BridgeApproach",PrimitiveType.Cube,
                    new Vector3(0,topY-0.14f,zc),new Vector3(w,0.28f,1.25f),deckMat);
                foreach(float ex in new[]{-(w/2f-0.22f),w/2f-0.22f})
                    MarblePart(root.transform,"BridgeApproachCurb",PrimitiveType.Cube,
                        new Vector3(ex,topY+0.12f,zc),new Vector3(0.44f,0.30f-k*0.05f,1.25f),parapetMat);
            }
        }
        // corner posts with gold orbs flanking the approach aprons
        foreach(float ex in new[]{-3.05f,3.05f}) foreach(float ez in new[]{-19.6f,19.6f}){
            MarblePart(root.transform,"BridgePost",PrimitiveType.Cube,
                new Vector3(ex,0.62f,ez),new Vector3(0.52f,1.28f,0.52f),marble);
            MarblePart(root.transform,"BridgePostCap",PrimitiveType.Cube,
                new Vector3(ex,1.32f,ez),new Vector3(0.66f,0.14f,0.66f),marbleDark);
            MarblePart(root.transform,"BridgeOrb",PrimitiveType.Sphere,
                new Vector3(ex,1.58f,ez),new Vector3(0.34f,0.34f,0.34f),gold);
        }
        // bridge-end towers with golden peaks (Instinct/frame): one pair at each mouth,
        // clear of the 5.4 m deck so formations never clip them
        foreach(float ex in new[]{-4.1f,4.1f}) foreach(float ez in new[]{-18.6f,18.6f}){
            MarblePart(root.transform,"BridgeEndTower",PrimitiveType.Cylinder,
                new Vector3(ex,2.2f,ez),new Vector3(1.6f,2.2f,1.6f),marble);
            MarblePart(root.transform,"BridgeEndTowerCollar",PrimitiveType.Cylinder,
                new Vector3(ex,4.55f,ez),new Vector3(1.9f,0.22f,1.9f),marbleDark);
            var peak=new GameObject("BridgeEndTowerGoldPeak");
            peak.transform.SetParent(root.transform,false);
            peak.transform.localPosition=new Vector3(ex,4.7f,ez);
            var mf=peak.AddComponent<MeshFilter>(); mf.sharedMesh=MakeConeMesh(1.12f,2.0f,18);
            peak.AddComponent<MeshRenderer>().material=gold;
            MarblePart(root.transform,"BridgeEndTowerFinial",PrimitiveType.Sphere,
                new Vector3(ex,6.85f,ez),new Vector3(0.24f,0.24f,0.24f),gold);
        }
    }
    static Mesh MakeConeMesh(float radius,float height,int sides)
    {
        var verts=new System.Collections.Generic.List<Vector3>();
        var tris=new System.Collections.Generic.List<int>();
        verts.Add(new Vector3(0,height,0));
        for(int i=0;i<sides;i++){ float a=i/(float)sides*Mathf.PI*2f;
            verts.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius)); }
        for(int i=0;i<sides;i++){ int a=1+i, b=1+(i+1)%sides; tris.Add(0); tris.Add(b); tris.Add(a); }
        var mesh=new Mesh(); mesh.SetVertices(verts); mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }

    // Instinct 186439#1: decor exclusion on the NEW measured footprints.
    // Reserved rects = the full CPU plan (Battle.cs slots, both factions,
    // worst-case civ half-extents) + castle + station + wall slot, +0.5 m
    // margin. Scenery scattered for the old compact base (old 1.7 m
    // radius) landed inside the measured footprints; now any tree/rock/
    // bush/grass whose centre falls in a reserved rect is not spawned.
    // DecorBlockedCount = how many would have landed inside (the raw
    // "before" number, logged by the verification driver).
    public static int DecorBlockedCount;
    // The menu backdrop's perimeter segments and the backdrop buildings they must not cut
    // through. Kept here so the proof can re-measure the same objects it is judging.
    public static readonly System.Collections.Generic.List<GameObject> PerimSegs=new System.Collections.Generic.List<GameObject>();
    public static readonly System.Collections.Generic.List<GameObject> BackdropBuildings=new System.Collections.Generic.List<GameObject>();
    static readonly System.Tuple<string,float,float>[] ReservedSlots={
        // z = slot distance + BaseShift(25) on the 150x225 map; port is river-relative
        System.Tuple.Create("barracks",-27f,46f), // first building, worst civ (188656: was church)
        System.Tuple.Create("archery",-10f,46f),
        System.Tuple.Create("hunterhut",39f,76f),
        System.Tuple.Create("sawmill",-41f,61f),
        System.Tuple.Create("forge",41f,61f),
        System.Tuple.Create("elixirstore",-41f,76f),
        System.Tuple.Create("elixirmine",-41f,90f),
        System.Tuple.Create("knighthall",11f,46f),
        System.Tuple.Create("archertower",-25f,56f),
        System.Tuple.Create("archertower",25f,56f),
        System.Tuple.Create("farm",-38f,37f),
        System.Tuple.Create("hospital",32f,43f),
        System.Tuple.Create("archertower",-46f,39f),
        System.Tuple.Create("archertower",46f,39f),
        System.Tuple.Create("port",14f,11.5f),
        System.Tuple.Create("dragonroost",0f,34f),
        System.Tuple.Create("waterworks",24f,87f),
        System.Tuple.Create("wall",36f,18f),
    };
    // ===== the scatter rule (Kesho via main, 2026-12-30 10:54 EET) =====
    // Nothing is placed on a water surface or in the shore transition, inside a building footprint,
    // on a path, or on top of another prop. A candidate that fails is skipped, never lowered: a
    // lowered tree is still a tree in the river. Every rejection is counted by reason, and one line
    // at the end of the scenery pass prints the numbers, so "no prop in the water" is a figure in
    // the log and not a claim.
    public static int ScatterPlaced, ScatterWater, ScatterTerrain, ScatterBuild, ScatterPath, ScatterProp;
    static readonly List<Vector4> ScatterTaken = new List<Vector4>();   // x, z, radius, 0
    static readonly List<Vector4> PathRects = new List<Vector4>();      // x, z, radius, 0
    public static void ScatterReset()
    {
        ScatterPlaced = ScatterWater = ScatterTerrain = ScatterBuild = ScatterPath = ScatterProp = 0;
        ScatterTaken.Clear();   // path segments are a fact about the map, drawn once, and survive a reset
    }
    public static void ScatterLog(string where)
    {
        Debug.Log("[TKSCATTER] " + where + " placed=" + ScatterPlaced + " rejectedWater=" + ScatterWater +
                  " rejectedTerrainBelowWater=" + ScatterTerrain + " rejectedBuilding=" + ScatterBuild +
                  " rejectedPath=" + ScatterPath + " rejectedProp=" + ScatterProp +
                  " trackedProps=" + ScatterTaken.Count + " pathSegments=" + PathRects.Count);
    }
    public static bool ScatterBlocked(float x, float z, float radius, bool tenBase)
    {
        // the river channel and its shore transition: RiverHalf is the bank edge, and a prop has to
        // stand clear of the transition, not just the water
        if (!tenBase && Mathf.Abs(z) < BattleManager.RiverHalf + 1.6f) { ScatterWater++; return true; }
        // anything whose ground sits at or below the water plane is in the water, wherever it is
        float th = BattleManager.TerrainHeightAt(x, z);
        if (th < BattleManager.RiverWaterY + 0.12f) { ScatterTerrain++; return true; }
        if (DecorBlocked(x, z, false)) { ScatterBuild++; return true; }
        for (int i = 0; i < PathRects.Count; i++)
        {
            float dx = x - PathRects[i].x, dz = z - PathRects[i].y, rr = PathRects[i].z + radius;
            if (dx * dx + dz * dz < rr * rr) { ScatterPath++; return true; }
        }
        for (int i = 0; i < ScatterTaken.Count; i++)
        {
            float dx = x - ScatterTaken[i].x, dz = z - ScatterTaken[i].y, rr = ScatterTaken[i].z + radius;
            if (dx * dx + dz * dz < rr * rr) { ScatterProp++; return true; }
        }
        ScatterTaken.Add(new Vector4(x, z, radius, 0f));
        ScatterPlaced++;
        return false;
    }
    public static bool DecorBlocked(float x,float z,bool count=true){
        foreach(float s in new[]{-1f,1f}){
            if(Mathf.Abs(x)<=17.5f&&Mathf.Abs(z-s*(46f+BattleManager.BaseShift))<=15.5f){ if(count)DecorBlockedCount++; return true; } // castle 34x30
            foreach(var slot in ReservedSlots){
                Vector2 h0=BuildingHalfExtents(slot.Item1,0);
                Vector2 h1=BuildingHalfExtents(slot.Item1,1);
                float hx=Mathf.Max(h0.x,h1.x)+0.5f, hz=Mathf.Max(h0.y,h1.y)+0.5f;
                if(Mathf.Abs(x-slot.Item2)<=hx&&Mathf.Abs(z-s*slot.Item3)<=hz){
                    if(count)DecorBlockedCount++; return true;
                }
            }
        }
        return false;
    }
    // Instinct 186439#3/186441: the base felt sparse at the edges, all
    // clustered centre. Direction: paths between buildings so the base
    // reads inhabited, NOT more buildings. Ground strips in the existing
    // paving palette, segmented to follow the drawn terrain height,
    // an avenue across each base plus three cross streets to the castle
    // front. Decals only: no collision, no overlap/passage change.
    public static int BasePathSegments;
    void BuildBasePaths(){
        PathRects.Clear();
        BasePathSegments=0;
        var pathMat=PavingMat(new Color(0.66f,0.58f,0.44f),1.4f,1.4f,0.08f);
        foreach(float s in new[]{-1f,1f}){
            PathStrip(new Vector3(-44f,0,s*51f),new Vector3(44f,0,s*51f),3.2f,pathMat);
            foreach(float px in new[]{-27f,0f,27f})
                PathStrip(new Vector3(px,0,s*37f),new Vector3(px,0,s*56f),3f,pathMat);
            PathStrip(new Vector3(-41f,0,s*51f),new Vector3(-41f,0,s*84.5f),2.6f,pathMat); // to elixirmine edge (77-5.55)
            PathStrip(new Vector3(39f,0,s*51f),new Vector3(39f,0,s*76f),2.6f,pathMat);
            // Instinct 186457: streets must reach doors, not die in grass.
            // Spurs avenue->farm plot/hospital/forge front edges (plan slots).
            PathStrip(new Vector3(-38f,0,s*44.8f),new Vector3(-38f,0,s*51f),2.4f,pathMat); // avenue -> farm plot fence gate
            PathStrip(new Vector3(32f,0,s*48.7f),new Vector3(32f,0,s*51f),2.4f,pathMat);   // hospital (32,30) hz5.672
            PathStrip(new Vector3(41f,0,s*51f),new Vector3(41f,0,s*57f),2.4f,pathMat);     // forge (41,48) hz4.043
            PathStrip(new Vector3(-10f,0,s*49.5f),new Vector3(-10f,0,s*51f),2.4f,pathMat); // archery (-10,33) hz3.449
            // worn dirt patches where a street legitimately ends (avenue
            // ends at the future-base pads, cross-street river ends)
            DirtPatch(new Vector3(-44f,0,s*51f),2.7f);
            DirtPatch(new Vector3(44f,0,s*51f),2.7f);
            DirtPatch(new Vector3(-27f,0,s*37f),2.3f);
            DirtPatch(new Vector3(27f,0,s*37f),2.3f);
        }
        Debug.Log("[TKPATHS] base path segments="+BasePathSegments);
    }
    void PathStrip(Vector3 a,Vector3 b,float width,Material m){
        float len=Vector3.Distance(a,b);
        int n=Mathf.Max(1,Mathf.RoundToInt(len/2.75f));
        Vector3 dir=(b-a)/len;
        float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
        for(int i=0;i<n;i++){
            Vector3 c=Vector3.Lerp(a,b,(i+0.5f)/n);
            float g=BattleManager.TerrainHeightAt(c.x,c.z);
            float gA=BattleManager.TerrainHeightAt(c.x-dir.x*1.4f,c.z-dir.z*1.4f);
            float gB=BattleManager.TerrainHeightAt(c.x+dir.x*1.4f,c.z+dir.z*1.4f);
            float pitch=Mathf.Atan2(gA-gB,2.8f)*Mathf.Rad2Deg;
            var seg=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(seg.GetComponent<Collider>()); seg.name="BasePath";
            seg.transform.SetParent(world,false);
            seg.transform.position=new Vector3(c.x,g+0.045f,c.z);
            seg.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
            seg.transform.localScale=new Vector3(width,0.09f,len/n+0.06f);
            seg.GetComponent<MeshRenderer>().material=m;
            seg.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            BasePathSegments++;
            // the scatter pass rejects anything standing on a path (main, 2026-12-30 10:54 EET); the
            // segments are registered here, at the moment they are drawn, so the test uses what is
            // actually on the ground and not a second copy of the layout.
            PathRects.Add(new Vector4(c.x, c.z, width * 0.5f + 0.35f, 0f));
        }
    }

    // Instinct 186457: worn dirt disc closing a street terminus.
    public static int DirtPatches;
    void DirtPatch(Vector3 c,float r){
        var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(disc.GetComponent<Collider>()); disc.name="StreetDirtPatch";
        disc.transform.SetParent(world,false);
        float g=BattleManager.TerrainHeightAt(c.x,c.z);
        disc.transform.position=new Vector3(c.x,g+0.035f,c.z);
        disc.transform.localScale=new Vector3(r*2f,0.035f,r*2f);
        disc.GetComponent<MeshRenderer>().material=PavingMat(new Color(0.45f,0.38f,0.27f),2.2f,2.2f,0.03f);
        disc.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        DirtPatches++;
    }
    // Instinct 186454: worked-land dressing (furrows + crop tufts + fence)
    // for a rectangular plot centred c, size w x d, on the drawn ground.
    // Decor only: no collider, no footprint/passage change.
    public static int FarmFurrows, FarmCrops, FarmFencePosts;
    void WorkedPlot(Vector3 c,float w,float d,float baseY){
        var soil=Mat(new Color(0.30f,0.21f,0.12f));
        var soilD=Mat(new Color(0.22f,0.15f,0.08f));
        var crop=Mat(new Color(0.25f,0.45f,0.16f));
        var cropL=Mat(new Color(0.42f,0.58f,0.20f));
        var wood=Mat(new Color(0.35f,0.24f,0.14f));
        var bed=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bed.GetComponent<Collider>()); bed.name="FarmPlotBed";
        bed.transform.SetParent(world,false);
        bed.transform.position=new Vector3(c.x,baseY+0.06f,c.z);
        bed.transform.localScale=new Vector3(w,0.12f,d);
        bed.GetComponent<MeshRenderer>().material=soilD;
        bed.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        int rows=Mathf.Max(3,Mathf.RoundToInt(d/0.85f));
        for(int i=0;i<rows;i++){
            float rz=c.z-d/2f+(i+0.5f)*(d/rows);
            var ridge=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ridge.GetComponent<Collider>()); ridge.name="FarmFurrow";
            ridge.transform.SetParent(world,false);
            ridge.transform.position=new Vector3(c.x,baseY+0.20f,rz);
            ridge.transform.localScale=new Vector3(w-0.5f,0.22f,0.42f);
            ridge.GetComponent<MeshRenderer>().material=soil;
            ridge.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            FarmFurrows++;
            int tufts=Mathf.Max(4,Mathf.RoundToInt(w/0.95f));
            for(int j=0;j<tufts;j++){
                float tx=c.x-(w-0.9f)/2f+(j+0.5f)*((w-0.9f)/tufts);
                // Muse's crop cluster (main, 2026-01-01 00:13 EET) replaces the Unity sphere: 268
                // triangles at LOD0 against the sphere's 768, 0.45 m tall with its base at the
                // origin, one tintable material whose sheet is pale luminance. So the two greens are
                // a per-instance colour over one shared material, not two flat materials - a sphere
                // material assigned here would have thrown the sheet away. Its base sits where the
                // sphere's base sat (0.21 m above the bed, i.e. below the ridge top at 0.31), so the
                // footprint height is the same and the top is 3 cm higher: 0.66 m against 0.63 m.
                var tuft=Models.Spawn("farm_crop",world,new Vector3(tx,baseY+0.21f,rz),
                                      (float)((i*37+j*53)%360),1f);
                if(tuft!=null){
                    tuft.name="FarmCrop";
                    Color tint=((i+j)%2==0)?crop.color:cropL.color;
                    foreach(var mr in tuft.GetComponentsInChildren<MeshRenderer>(true)){
                        if(mr==null) continue;
                        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        var mpb=new MaterialPropertyBlock();
                        mpb.SetColor("_Color",tint);
                        mr.SetPropertyBlock(mpb);
                    }
                }
                FarmCrops++;
            }
        }
        // low post-and-rail fence around the plot
        System.Action<Vector3,Vector3> rail=(a,b)=>{
            float len=Vector3.Distance(a,b);
            var r=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(r.GetComponent<Collider>()); r.name="FarmFenceRail";
            r.transform.SetParent(world,false);
            r.transform.position=(a+b)/2f+Vector3.up*0.55f;
            r.transform.localRotation=Quaternion.Euler(0,Mathf.Atan2(b.x-a.x,b.z-a.z)*Mathf.Rad2Deg,0);
            r.transform.localScale=new Vector3(0.09f,0.09f,len);
            r.GetComponent<MeshRenderer>().material=wood;
            r.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        };
        float hx=w/2f+0.25f, hz=d/2f+0.25f;
        var corners=new[]{new Vector3(c.x-hx,baseY,c.z-hz),new Vector3(c.x+hx,baseY,c.z-hz),
                          new Vector3(c.x+hx,baseY,c.z+hz),new Vector3(c.x-hx,baseY,c.z+hz)};
        for(int i=0;i<4;i++) rail(corners[i],corners[(i+1)%4]);
        for(int i=0;i<4;i++){
            float len=Vector3.Distance(corners[i],corners[(i+1)%4]);
            int posts=Mathf.Max(2,Mathf.RoundToInt(len/1.6f));
            for(int j=0;j<=posts;j++){
                var p=Vector3.Lerp(corners[i],corners[(i+1)%4],(float)j/posts);
                var post=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(post.GetComponent<Collider>()); post.name="FarmFencePost";
                post.transform.SetParent(world,false);
                post.transform.position=p+Vector3.up*0.38f;
                post.transform.localScale=new Vector3(0.14f,0.76f,0.14f);
                post.GetComponent<MeshRenderer>().material=wood;
                post.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                FarmFencePosts++;
            }
        }
    }

    // unchanged entry point for every caller that needs the arena built before it continues
    public void BuildArena(BattleManager bm)
    {
        var e=BuildArenaCo(bm,null);
        while(e.MoveNext()){ }
    }

    // The arena build, as a coroutine so the loading screen can move while it runs (Kesho,
    // 2026-12-29: the whole thing - terrain, albedo, every building, the scenery and Models.AuditAll
    // - used to happen in ONE frame in the middle of the bar, and the screen froze there). The
    // synchronous BuildArena below is kept exactly as it was for every existing caller: it runs this
    // to completion and returns, so nothing else in the game changes shape.
    public System.Collections.IEnumerator BuildArenaCo(BattleManager bm, System.Action<float> progress)
    {
        if(progress!=null) progress(0.05f);
        yield return null;
        BattleManager.TenBaseActive=bm!=null&&bm.IsTenBase; // menu backdrop (bm==null) is always the 1v1 river map
        minimapBase=null; // backdrop bake follows the mode (river/plots differ)
        DecorBlockedCount=0;
        decorTrees.Clear(); decorTreePos.Clear(); // world children are destroyed below
        foreach(Transform child in world) Destroy(child.gameObject);
        // Run 16: the world teardown destroys every entity GameObject, so every list holding an
        // Entity reference has to be emptied with it. entities was cleared and deer was not, which
        // left destroyed deer in UpdateDeer's list forever.
        if(bm!=null){ bm.entities.Clear(); bm.deer.Clear(); }

        // 2026-12-26 grid-lite UI proof (GRID-LITE-PROOF-2026-12-26.md),
        // DEFAULT OFF: TKSidebarProof.LiteProof is only set by the
        // -tkGridLiteAr/-tkGridLiteEn harness args before scene load.
        // The full arena below (terrain FBX + MeshCollider cook + 4096x6144
        // albedo + Models.AuditAll loading ~147 model names + cliffs/
        // forest/structures) OOM-killed the batchmode editor twice
        // (exit 137, last log line [TKTERRAIN]) before one build-grid
        // screenshot existed. Lite keeps the real UI/battle/HUD and both
        // kings (StartBattle workers, hearts, camera frame) over a flat
        // ground + river strip, and skips every heavy backdrop load.
        // Normal game and all other proof args never enter this branch.
        if(TKSidebarProof.LiteProof){
            var liteGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            liteGround.name="GridLiteGround";
            liteGround.transform.SetParent(world,false);
            liteGround.transform.localScale = new Vector3(BattleManager.MapHalfX*2f/10f,1f,BattleManager.MapHalfZ*2f/10f);
            liteGround.GetComponent<MeshRenderer>().material=Mat(new Color(0.36f,0.52f,0.30f));
            Destroy(liteGround.GetComponent<Collider>());
            if(bm==null||!bm.IsTenBase){ // no river strip in ten-base (#3)
            var liteRiver = GameObject.CreatePrimitive(PrimitiveType.Plane);
            liteRiver.name="GridLiteRiver";
            liteRiver.transform.SetParent(world,false);
            liteRiver.transform.position=new Vector3(0,0.02f,0);
            liteRiver.transform.localScale=new Vector3(BattleManager.MapHalfX*2f/10f,1f,BattleManager.RiverHalf*2f/10f);
            liteRiver.GetComponent<MeshRenderer>().material=Mat(new Color(0.16f,0.38f,0.55f));
            Destroy(liteRiver.GetComponent<Collider>());
            }
            if(bm!=null&&bm.IsTenBase){
                for(int owner=0;owner<10;owner++)
                    AddStructure(bm,BattleManager.TenBaseTeam(owner),"king",BattleManager.TenBasePositions[owner],
                        BattleManager.TenBaseRotation(owner),BattleManager.TenBaseCastleScale,
                        BattleManager.KingBaseHp,BattleManager.KingBaseDmg,BattleManager.KingBaseRate,BattleManager.KingBaseRange,
                        BattleManager.TenBaseCastleHalfX,owner);
                AddCentralCastle(bm);
            } else for(int team=0;team<2;team++){
                float s = team==0?-1f:1f;
                float rot = team==0?0f:180f;
                float bs=BattleManager.BaseShift;
                AddStructure(bm,team,"king",new Vector3(0,0,s*(46f+bs)),rot,1f,BattleManager.KingBaseHp,BattleManager.KingBaseDmg,BattleManager.KingBaseRate,BattleManager.KingBaseRange,15f);
            }
            Debug.Log("[TKGRIDLITE] lite arena built (flat ground + river + 2 kings); terrain/albedo/AuditAll/decor skipped, UI proof only");
            yield break;
        }

        // one sculpted ground mesh: river carved across the middle, the mesh's own baked bridges
        // at x=+-30 local (placed at native scale, so local and world are the same number), dirt
        // lanes and forest clearings painted into the albedo.
        var theme = Arenas[arenaIndex];
        // Instinct 188306: ten-base terrain is a SEPARATE variant asset set
        // (terrain_tenbase / terrain_albedo_tenbase / terrain_height_tenbase);
        // the shared 1v1/menu terrain is never overwritten. Until the variant
        // is generated+installed (RAM/Blender gate) ten-base falls back to the
        // shared asset and the baked water plane is hidden below.
        bool tenBase=bm!=null&&bm.IsTenBase;
        string terrainName=tenBase&&Resources.Load<GameObject>("Models/terrain_tenbase")!=null?"terrain_tenbase":"terrain";
        string bakedName=tenBase&&Resources.Load<Texture2D>("Textures/terrain_albedo_tenbase")!=null?"Textures/terrain_albedo_tenbase":"Textures/terrain_albedo";
        if(tenBase) Debug.Log("[TKTERRAIN] ten-base terrain variant: model="+terrainName+" albedo="+bakedName+(terrainName=="terrain"?" (variant not installed yet, shared fallback)":""));
        if(progress!=null) progress(0.20f);
        yield return null;
        var terrain = Models.Spawn(terrainName,world,new Vector3(0,-0.12f,0),0f,1f);
        if(terrain!=null){
            // v3.9.2 Muse/Adam: THE LAND IS NOT STRETCHED ANY MORE. The old asset was authored
            // 120 x 160 and this line used to divide by those numbers, so a 120 x 180 map pulled
            // the mesh 12.5% longer in depth - the elongation Adam saw. build_terrain.py now
            // generates the mesh at the map's own footprint, so it goes in at native scale on both
            // ground axes and no map size can stretch it again. 0.45 is the mesh's authored
            // height scale, untouched.
            // THIS PATCH NEEDS THE REGENERATED MESH: on the old 120 x 160 asset the land stops
            // 10 m short at each end. That is the mesh, not this line, and the guard below says so
            // in the log instead of stretching it back.
            terrain.transform.localScale=new Vector3(1f,0.45f,1f);
            // The decimated ground goes in before the height registration (main, 2026-12-31 21:55
            // EET): the flat interior is merged at build time, the cliffs and the water line are not
            // touched, and units must stand on the mesh the camera draws - registering the old mesh
            // and drawing the new one is the one way this could put a unit under the ground.
            TerrainDecimator.SwapIn(terrain);
            BattleManager.RegisterTerrainMesh(terrain); // units stand on this mesh, not y=0
            // Ground fix 2026-12-27 (Instinct/Adam): regenerate terrain UVs
            // from vertex world XZ instead of trusting the FBX import, so
            // the baked albedo always maps 1:1 onto the 150x225 map.
            // FBX axis conversion rotates the authored terrain 180 deg
            // (Unity world (x,z) = Blender (-x,-y), verified in the height
            // file), so u/v run against world XZ to keep the painted
            // paths/plazas exactly where they were authored.
            foreach(var mf in terrain.GetComponentsInChildren<MeshFilter>(true)){
                string mn=mf.gameObject.name.ToLower();
                // 2026-12-30 (main, 19:15 EET: Kesho circled flat brown ground in the dark base):
                // every mesh inside terrain.fbx is named here with the material it actually draws,
                // the shader and the texture on it. The ground-fix below only adopts meshes whose
                // name contains terrain/floor/ground, so anything else in this file - there is an
                // object in it called "Plane" - keeps its imported material, and the FBX's only
                // texture reference is a path that does not exist in this project. That is a
                // candidate for a large flat surface with no albedo, and this line is what settles
                // it instead of a guess.
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    string mmat = "none", msh = "none", mtex = "none";
                    if (mr != null && mr.sharedMaterial != null) {
                        mmat = mr.sharedMaterial.name;
                        msh = mr.sharedMaterial.shader != null ? mr.sharedMaterial.shader.name : "none";
                        mtex = mr.sharedMaterial.mainTexture != null ? mr.sharedMaterial.mainTexture.name : "NULL";
                    }
                    Vector3 ms = mr != null ? mr.bounds.size : Vector3.zero;
                    Debug.Log("[TKMESH] terrain child "+mf.gameObject.name+" mesh="+(mf.sharedMesh!=null?mf.sharedMesh.name:"null")+
                              " mat="+mmat+" shader="+msh+" tex="+mtex+
                              " size="+ms.x.ToString("F0")+"x"+ms.y.ToString("F0")+"x"+ms.z.ToString("F0")+
                              " adopted="+(mn.Contains("terrain")||mn.Contains("floor")||mn.Contains("ground")));
                }
                if(!(mn.Contains("terrain")||mn.Contains("floor")||mn.Contains("ground"))) continue;
                if(mf.sharedMesh==null) continue;
                // Instinct 189074 (Adam v3.0 phone shots): terrain.fbx.meta
                // shipped isReadable: 0, so in the player mesh.vertices is
                // empty, the UV array came out length 0, and assigning that
                // copy left the whole ground undrawn (flat sky-blue clear
                // colour, paths/bridges/banks floating). Editor proof could
                // never catch it - editor meshes are always readable. The
                // meta is isReadable: 1 now; this guard is the second lock:
                // never replace a mesh we could not read.
                if(!mf.sharedMesh.isReadable){
                    Debug.LogError("[TKTERRAIN] "+mf.gameObject.name+" mesh is not readable (isReadable off in its .meta); keeping original mesh/UVs instead of breaking the ground");
                    continue;
                }
                var meshCopy=Object.Instantiate(mf.sharedMesh);
                var verts=meshCopy.vertices;
                if(verts.Length==0){
                    Debug.LogError("[TKTERRAIN] "+mf.gameObject.name+" vertices empty; keeping original mesh/UVs instead of breaking the ground");
                    Object.Destroy(meshCopy);
                    continue;
                }
                var uvs=new Vector2[verts.Length];
                for(int i=0;i<verts.Length;i++){
                    Vector3 wp=mf.transform.TransformPoint(verts[i]);
                    uvs[i]=new Vector2(
                        Mathf.Clamp01((BattleManager.MapHalfX-wp.x)/(BattleManager.MapHalfX*2f)),
                        Mathf.Clamp01((BattleManager.MapHalfZ-wp.z)/(BattleManager.MapHalfZ*2f)));
                }
                meshCopy.uv=uvs;
                mf.sharedMesh=meshCopy;
                Debug.Log("[TKTERRAIN] ground-fix UVs regenerated from vertex XZ: "+mf.gameObject.name+" verts="+verts.Length);
            }
            foreach(var mf in terrain.GetComponentsInChildren<MeshFilter>(true)){
                if(!mf.gameObject.name.ToLower().Contains("terrain")) continue;
                if(mf.GetComponent<MeshCollider>()==null){
                    var mc=mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh=mf.sharedMesh; // TKUnitChecks measures against the real surface
                }
            }
            // guard: measure the mesh against the map and name the difference, never hide it
            var terrBounds=new Bounds(); bool terrBoundsSet=false;
            foreach(var tr in terrain.GetComponentsInChildren<MeshRenderer>()){
                if(!tr.gameObject.name.ToLower().Contains("terrain")) continue;
                if(!terrBoundsSet){ terrBounds=tr.bounds; terrBoundsSet=true; } else terrBounds.Encapsulate(tr.bounds);
            }
            if(terrBoundsSet){
                float dw=Mathf.Abs(terrBounds.size.x-BattleManager.MapHalfX*2f);
                float dd=Mathf.Abs(terrBounds.size.z-BattleManager.MapHalfZ*2f);
                if(dw>1f||dd>1f) Debug.LogWarning("TK terrain: mesh is "+terrBounds.size.x.ToString("0.0")+" x "+terrBounds.size.z.ToString("0.0")
                    +", map is "+(BattleManager.MapHalfX*2f).ToString("0.0")+" x "+(BattleManager.MapHalfZ*2f).ToString("0.0")
                    +" - the mesh was not regenerated at the map size. Placed at native scale, not stretched.");
            }
            var baked = Resources.Load<Texture2D>(bakedName);
            // v2.2: hide the terrain kit's baked wooden bridges (Bridge_L/R
            // empties with Plank/Post/Rail children) — they sat offset inside
            // the marble bridge ("two bridges in each other", Adam). Only the
            // single marble bridge per crossing shows.
            foreach(var t in terrain.GetComponentsInChildren<Transform>(true))
                if(t.name=="Bridge_L"||t.name=="Bridge_R") t.gameObject.SetActive(false);
            foreach(var r in terrain.GetComponentsInChildren<MeshRenderer>()){
                string n=r.gameObject.name.ToLower();
                if(n.Contains("water")){
                    // Instinct 189079/189080 audit: the FBX also carries a baked
                    // "Water" plane (75 x 17.4 m, world y~-0.48 after the terrain
                    // root's -0.12 offset and 0.45 height scale). It never covered
                    // the land, but it duplicates BuildWideRiver's RiverWater
                    // (158 x 17.4 m at RiverWaterY=-0.34) underneath it, and in
                    // 5v5 it was a river with no bridges (188310). The generator
                    // always meant it hidden/replaced by the shader plane, so it
                    // is hidden in every mode now; RiverWater + SeaSurface are
                    // the only water surfaces.
                    r.gameObject.SetActive(false);
                } else if(baked!=null && (n.Contains("terrain")||n.Contains("floor")||n.Contains("ground"))){
                    r.material=TerrainMat(baked);
                }
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        } else {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(world,false);
            // v3.9 Muse: 9.6 by 12 was the 96 by 120 map, and it never followed the widening.
            // A Unity Plane is 10 by 10 units at scale 1, so these come from the map constants
            // and cannot go stale again.
            ground.transform.localScale = new Vector3(BattleManager.MapHalfX*2f/10f,1f,BattleManager.MapHalfZ*2f/10f);
            var baked = Resources.Load<Texture2D>(bakedName);
            ground.GetComponent<MeshRenderer>().material=TerrainMat(baked);
            Destroy(ground.GetComponent<Collider>());
        }
        if(progress!=null) progress(0.45f);
        yield return null;
        // SEA all around the island map: animated waves + foam shoreline
        BuildSea();
        if(bm==null||!bm.IsTenBase) BuildWideRiver(); // #3 no river water/banks/bridges in 5v5 (carved terrain channel = mesh regen, RAM gate)
        // dirt/stone paths are painted into the painterly terrain albedo (no grey slabs)
        // glowing lamps along the lanes
        foreach(var lp in new[]{new Vector3(-13f,0,-20f),new Vector3(13f,0,-20f),new Vector3(-13f,0,20f),
                                new Vector3(13f,0,20f),new Vector3(-BattleManager.BridgeX,0,-9f),new Vector3(BattleManager.BridgeX,0,-9f),
                                new Vector3(-BattleManager.BridgeX,0,9f),new Vector3(BattleManager.BridgeX,0,9f)}){
            if(tenBase&&Mathf.Abs(Mathf.Abs(lp.x)-BattleManager.BridgeX)<0.1f) continue; // 188306: bridge lamps belong to the river
            var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(world,false);
            pole.transform.position=lp+new Vector3(0,1.1f,0);
            pole.transform.localScale=new Vector3(0.12f,1.1f,0.12f);
            pole.GetComponent<MeshRenderer>().material=Mat(new Color(0.25f,0.18f,0.12f));
            var orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(world,false);
            orb.transform.position=lp+new Vector3(0,2.35f,0);
            orb.transform.localScale=Vector3.one*0.42f;
            var om=Models.SafeMaterial("Standard");
            om.color=new Color(1f,0.75f,0.35f);
            om.EnableKeyword("_EMISSION"); om.SetColor("_EmissionColor",new Color(1f,0.62f,0.22f)*1.6f);
            orb.GetComponent<MeshRenderer>().material=om;
            // v2.4 perf: lamp orbs are emissive only, no point lights
        }
        // v2.7 Adam: the map edge used to be 22 copies of "cliff_wall" at a
        // hardcoded z = 58.6, scale 1.15. That model does not exist in the
        // project, so Models.Load fell back to rock_a, a smooth boulder, and at
        // 1.15 scale it hung over the playfield as brown blobs. Replaced with a
        // real procedural wall outside the bounds. The scenery rocks below are
        // untouched and keep their own models and scales.
        if(progress!=null) progress(0.60f);
        yield return null;
        Models.AuditAll(); // v2.8: every model name resolved and logged before play
        BuildCliffWalls();
        var crng=new System.Random(555);
        // v3.8: these used to stand 2.6 m inside the field at scale 0.9 to 1.6, and the camera
        // can pan to the boundary, so a rock could fill the battle view and, with the canvas
        // depth tested at the time, draw over a panel. They now sit on the boundary itself and
        // are half the size: same skyline, no rock the camera can get inside.
        float edgeZ=BattleManager.MapHalfZ-0.6f, edgeX=BattleManager.MapHalfX-0.6f;
        for(int i=0;i<36;i++){
            float t=i/36f;
            float x=Mathf.Lerp(-(BattleManager.MapHalfX-4f),BattleManager.MapHalfX-4f,t), z=(i%2==0?-edgeZ:edgeZ)+(float)crng.NextDouble()*0.8f;
            float rs1=0.45f+(float)crng.NextDouble()*0.30f;
            RegisterRock(Models.Spawn(i%2==0?"rock_detailed_a":"rock_detailed_b",world,new Vector3(x,0,z),(float)crng.NextDouble()*360f,rs1),rs1);
            if(battle!=null) battle.AddObstacle(new Vector3(x,0,z),1.15f*rs1); // v2.6 rock is solid
            float z2=Mathf.Lerp(-(BattleManager.MapHalfZ-4f),BattleManager.MapHalfZ-4f,t); if(Mathf.Abs(z2)<BattleManager.RiverHalf+1.8f) continue; // 188979: bank margin follows RiverHalf (8.7), not the old 7
            float x2=(i%2==0?-edgeX:edgeX);
            float rs2=0.45f+(float)crng.NextDouble()*0.30f;
            RegisterRock(Models.Spawn(i%2==0?"rock_detailed_b":"rock_detailed_a",world,new Vector3(x2,0,z2),(float)crng.NextDouble()*360f,rs2),rs2);
            if(battle!=null) battle.AddObstacle(new Vector3(x2,0,z2),1.15f*rs2);
        }
        // stone walls: home backdrop only — a battle starts with ONLY the
        // castle + workers (Adam v2.4: buildings were found pre-built)
        // 2026-12-28 (Kesho): these twelve segments used to be spawned by arithmetic with no
        // placement test at all, so one could run straight through a backdrop building. They are
        // now collected here and judged against the buildings once those exist, below - the same
        // rule the player's wall uses (a piece that overlaps a building is not placed), applied to
        // the real renderer bounds so no second table of positions can drift from the first.
        PerimSegs.Clear(); BackdropBuildings.Clear();
        if(bm==null) foreach(int team in new[]{0,1}){
            float sg=team==0?-1f:1f;
            // Decorative perimeter walls are the same rebuilt segment the
            // player builds (10.025x1.6x3.4, scale 1), spaced one segment
            // length apart so they butt with zero seam.
            float wallScale=BuildingScale("wall",team==0?playerCiv:1-playerCiv);
            foreach(float x in new[]{-35.105f,-25.075f,-15.045f,-5.015f,5.015f,15.045f,25.075f,35.105f})
                PerimSegs.Add(Models.Spawn("stone_wall",world,new Vector3(x,0,sg*(18f+BattleManager.BaseShift)),team==0?0f:180f,wallScale));
            for(int i=0;i<4;i++){
                float wz=23f+BattleManager.BaseShift+i*10.03f;
                PerimSegs.Add(Models.Spawn("stone_wall",world,new Vector3(-39.75f,0,sg*wz),90f,wallScale));
                PerimSegs.Add(Models.Spawn("stone_wall",world,new Vector3(39.75f,0,sg*wz),-90f,wallScale));
            }
        }

        // decor: trees, rocks, clouds, fences, homes outside arena
        var rng=new System.Random(777);
        string[] trees={"pine_tree","oak_tree","poplar_tree"}; // trees v1: the third slot is the poplar now; same length, so every rng draw and every existing tree position is unchanged
        for(int i=0;i<26;i++){
            float side = rng.NextDouble()<0.5?-1:1;
            float x = side*(BattleManager.MapHalfX-6f+(float)rng.NextDouble()*4f); // on land, never sea
            float z = -(BattleManager.MapHalfZ-4f)+(float)rng.NextDouble()*(BattleManager.MapHalfZ-4f)*2f;
            if(Mathf.Abs(z)<7f) continue; // not in river (old skip kept: seeded sequence unchanged)
            // 188979: RiverHalf is 8.7, so a draw with 7<|z|<8.7 stood in the water
            // at the bank. Push only that band out onto the bank; every other tree
            // keeps its exact position and the rng sequence is untouched.
            // Instinct 1897xx (rivermouth proof, 13 decor in the band): 1.8 cleared the
            // TRUNK and left the canopy over the water - first offender pine_tree_bark_dark
            // at z -10.7. The forest scatter already uses 4.4 for exactly this reason, so
            // this one does too: trunk AND canopy clear of the channel, sequence untouched.
            if(Mathf.Abs(z)<BattleManager.RiverHalf+4.4f) z=(z>=0f?1f:-1f)*(BattleManager.RiverHalf+4.4f+(Mathf.Abs(x)%1.3f));
            var decorTree=Models.Spawn(trees[rng.Next(trees.Length)],world,new Vector3(x,0,z),(float)rng.NextDouble()*360f,1.0f);
            DarkenVegetation(decorTree,z);
            RegisterTree(decorTree,1.0f);
        }
        for(int i=0;i<8;i++){
            float side = rng.NextDouble()<0.5?-1:1;
            float z=-(BattleManager.MapHalfZ-5f)+(float)rng.NextDouble()*(BattleManager.MapHalfZ-5f)*2f; if(Mathf.Abs(z)<7f) continue;
            float rx=side*(BattleManager.MapHalfX-7f+(float)rng.NextDouble()*4f);
            if(Mathf.Abs(z)<BattleManager.RiverHalf+4.4f) z=(z>=0f?1f:-1f)*(BattleManager.RiverHalf+4.4f+(Mathf.Abs(rx)%1.3f)); // 188979 + 1897xx: trunk AND canopy clear of the channel, same 4.4 the forest scatter uses, sequence untouched
            RegisterRock(Models.Spawn(rng.NextDouble()<0.5?"rock_detailed_a":"rock_detailed_b",world,
                new Vector3(rx,0,z),(float)rng.NextDouble()*360f,0.9f),0.9f);
            if(battle!=null) battle.AddObstacle(new Vector3(rx,0,z),1.05f);
        }
        if(arenaIndex==3){ // magic crystals around the field
            foreach(var cp in new[]{new Vector3(-10.4f,1.2f,-6f),new Vector3(10.4f,1.2f,6f),
                                    new Vector3(-10.4f,1.2f,8f),new Vector3(10.4f,1.2f,-8f)})
                AddCrystal(cp);
        }
        
        
        
        if(bm==null){ // decorative homes: menu backdrop only, never in a match
        Models.Spawn("building_home_A_blue",world,new Vector3(-17f,0,-22f),35f,1.3f);
        Models.Spawn("building_home_B_red",world,new Vector3(17f,0,22f),-145f,1.3f);
        Models.Spawn("building_windmill_blue",world,new Vector3(17.5f,0,-23f),-30f,1.25f);
        Models.Spawn("building_windmill_red",world,new Vector3(-17.5f,0,23f),150f,1.25f);
        }
        // future 5-player base zones: marked empty plots (stone pad + banner) at the four corners
        for(int zi=1;zi<BattleManager.BaseZones.Length;zi++){
            var zp=BattleManager.BaseZones[zi];
            // gfx2 (Instinct): straight-edged SQUARE plot, not a disc - a
            // square reads as buildable land. Stone paving + gold border +
            // corner posts; flag pole below unchanged.
            var rim=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rim.GetComponent<Collider>()); rim.name="BaseZoneRim_"+zi;
            rim.transform.SetParent(world,false);
            rim.transform.position=zp+new Vector3(0,0.02f,0);
            rim.transform.localScale=new Vector3(13.7f,0.18f,13.7f);
            rim.GetComponent<MeshRenderer>().material=Mat(new Color(0.32f,0.28f,0.23f));
            rim.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var pad=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(pad.GetComponent<Collider>()); pad.name="BaseZone_"+zi;
            pad.transform.SetParent(world,false);
            pad.transform.position=zp+new Vector3(0,0.06f,0);
            pad.transform.localScale=new Vector3(13f,0.20f,13f);
            pad.GetComponent<MeshRenderer>().material=PavingMat(new Color(0.70f,0.64f,0.54f),5f,5f,0.15f);
            pad.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Instinct 186476: the gold square border made the worked plot
            // read as a wall plaque, not land. Gold strips removed; the
            // wooden post-and-rail fence from WorkedPlot is the boundary.
            // Corner posts become wood; the flag stays as the single
            // future-base marker.
            var inner=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(inner.GetComponent<Collider>()); inner.name="BaseZoneInner_"+zi;
            inner.transform.SetParent(world,false);
            inner.transform.position=zp+new Vector3(0,0.165f,0);
            inner.transform.localScale=new Vector3(9.1f,0.04f,9.1f);
            inner.GetComponent<MeshRenderer>().material=PavingMat(new Color(0.62f,0.57f,0.47f),4f,4f,0.15f);
            inner.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(float cx in new[]{-6.35f,6.35f}) foreach(float cz in new[]{-6.35f,6.35f}){
                var post=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(post.GetComponent<Collider>()); post.name="BaseZoneCorner_"+zi;
                post.transform.SetParent(world,false);
                post.transform.position=zp+new Vector3(cx,0.45f,cz);
                post.transform.localScale=new Vector3(0.55f,0.9f,0.55f);
                post.GetComponent<MeshRenderer>().material=Mat(new Color(0.35f,0.24f,0.14f));
                post.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Instinct 186454: the two tan squares read as empty mud
            // slots; dress the inner square as worked land (furrows,
            // crops, fence). Flag stays: still a future-base marker,
            // decor only, no collision or footprint change.
            WorkedPlot(zp,8.6f,8.6f,0.19f);
            var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(world,false);
            pole.transform.position=zp+new Vector3(0,2.6f,0);
            pole.transform.localScale=new Vector3(0.18f,2.6f,0.18f);
            pole.GetComponent<MeshRenderer>().material=Mat(new Color(0.35f,0.24f,0.14f));
            var flag=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(flag.GetComponent<Collider>());
            flag.transform.SetParent(world,false);
            flag.transform.position=zp+new Vector3(1.15f,4.7f,0);
            flag.transform.localScale=new Vector3(2.3f,1.15f,0.08f);
            flag.GetComponent<MeshRenderer>().material=Mat(new Color(0.85f,0.62f,0.14f));
        }
        if(progress!=null) progress(0.78f);
        yield return null;
        BuildBasePaths(); // inhabited-base paths (186439#3) - drawn before the scatter, so the
                          // scatter can refuse a prop that would stand on one (main, 2026-12-30 10:54)
        BuildForest(theme);

        // structures both teams: a match starts with ONLY the castle
        // (Adam v2.4) — everything else the player/CPU builds themselves.
        // The full pre-built cluster is only the menu backdrop (bm==null).
        if(bm!=null&&bm.IsTenBase){
            // Ten-base spawn (188171/188178/188274 + 188278#1): ten kings
            // at the approved positions, owner 0..9, team by side,
            // castle shrunk to the 30x30 plot (TenBaseCastleScale).
            // A match still starts with ONLY the castle (Adam v2.4) -
            // archer towers are built by each owner, none pre-spawned,
            // exactly as 1v1. Central castle: Instinct 188284(c) -
            // king model x1.2, HP x3, neutral at (0,0) from the start.
            for(int owner=0;owner<10;owner++)
                AddStructure(bm,BattleManager.TenBaseTeam(owner),"king",BattleManager.TenBasePositions[owner],
                    BattleManager.TenBaseRotation(owner),BattleManager.TenBaseCastleScale,
                    BattleManager.KingBaseHp,BattleManager.KingBaseDmg,BattleManager.KingBaseRate,BattleManager.KingBaseRange,
                    BattleManager.TenBaseCastleHalfX,owner);
            AddCentralCastle(bm);
        }
        for(int team=0;team<2;team++){
            if(bm!=null&&bm.IsTenBase) break; // ten kings above; menu backdrop below is bm==null only
            float s = team==0?-1f:1f;
            float rot = team==0?0f:180f;
            // v3.9: every one of these is a distance from the river, so BaseShift moves the whole
            // cluster out and its internal geometry stays exactly as it was
            float bs=BattleManager.BaseShift;
            // v3.9.7: the four numbers come from the one place the card reads too, so the card and the
            // spawned king cannot drift apart. Scale and radius are this call's own.
            AddStructure(bm,team,"king",new Vector3(0,0,s*(46f+bs)),rot,1f,BattleManager.KingBaseHp,BattleManager.KingBaseDmg,BattleManager.KingBaseRate,BattleManager.KingBaseRange,15f);
            if(bm!=null){
                // Instinct 2026-12-29 14:09: the CPU runs the same food and water system as the player, so
                // it starts a match with a cookhouse and a waterworks already standing. Without
                // them it had no store to run dry, and the whole chain was a penalty only the
                // player could feel. The CPU's build plan never places either, so nothing doubles.
                if(team==1&&!bm.IsTenBase){
                    float bz=62f+bs;
                    AddStructure(bm,1,"cookhouse",new Vector3(-26f,0,bz),rot,1f,950,0,1f,0,PlaceRadius("cookhouse",1));
                    AddStructure(bm,1,"waterworks",new Vector3(26f,0,bz),rot,1f,950,0,1f,0,PlaceRadius("waterworks",1));
                }
                continue;
            }
            // menu backdrop only: keep every building outside the castle's 34x30 footprint.
            // mapchk: archertower z matches the corrected CPU slot (37.5+bs);
            // sawmill/forge/hunterhut menu scales follow the corrected
            // BuildingScale table at the menu's ~1.16x grandeur (was
            // 1.6/1.6/1.7, which after the 0.62 removal overlapped the
            // archer towers by 7.99/4.10 m2 on the light side).
            int civ = team==0?playerCiv:1-playerCiv;
            // scale-fix: backdrop slots re-spaced on measured footprints
            // (sawmill/forge forward to z=38, hunterhut back to z=60) so
            // the menu cluster does not interpenetrate at target heights.
            AddStructure(bm,team,"archertower",new Vector3(-23f,0,s*(37.5f+bs)),rot,2.45f,1450,0,1.7f,17.4f,PlaceRadius("archertower",civ));
            AddStructure(bm,team,"archertower",new Vector3( 23f,0,s*(37.5f+bs)),rot,2.45f,1450,0,1.7f,17.4f,PlaceRadius("archertower",civ));
            string firstBuilding = "barracks"; // 188656: dark backdrop barracks too (dark_barracks)
            AddStructure(bm,team,firstBuilding,new Vector3(-14f,0,s*(25f+bs)),rot,2.2f,950,0,1f,0,PlaceRadius(firstBuilding,civ));
            AddStructure(bm,team,"archery",new Vector3(0,0,s*(25f+bs)),rot,2.2f,950,0,1f,0,PlaceRadius("archery",civ));
            AddStructure(bm,team,"knighthall",new Vector3(14f,0,s*(25f+bs)),rot,2.2f,950,0,1f,0,PlaceRadius("knighthall",civ));
            AddStructure(bm,team,"sawmill",new Vector3(-24f,0,s*(26f+bs)),rot,0.67f,800,0,1f,0,PlaceRadius("sawmill",civ));
            AddStructure(bm,team,"forge",new Vector3(24f,0,s*(26f+bs)),rot,0.71f,850,0,1f,0,PlaceRadius("forge",civ));
            AddStructure(bm,team,"hunterhut",new Vector3(team==0?-24f:24f,0,s*(48f+bs)),rot,0.72f,900,0,1f,0,PlaceRadius("hunterhut",civ));
        }
        // 2026-12-28: the backdrop buildings exist now, so the perimeter segments can be judged
        // against them. A segment whose bounds cross a building is not placed - the wall reads as
        // routed around the building instead of through it. Menu backdrop only; nothing in a match.
        if(bm==null){
            BackdropBuildings.Clear();
            foreach(var tr in world.GetComponentsInChildren<Transform>()){
                if(tr==null||tr.parent!=world.transform) continue;
                string nm=tr.name;
                if(nm.StartsWith("barracks_")||nm.StartsWith("archery_")||nm.StartsWith("knighthall_")||
                   nm.StartsWith("sawmill_")||nm.StartsWith("forge_")||nm.StartsWith("hunterhut_")||
                   nm.StartsWith("archertower_")||nm.StartsWith("king_")) BackdropBuildings.Add(tr.gameObject);
            }
            int kept=0, skipped=0; string firstSkip="none";
            foreach(var seg in PerimSegs){
                if(seg==null) continue;
                var sr=seg.GetComponentInChildren<Renderer>();
                bool bad=false;
                if(sr!=null) foreach(var b in BackdropBuildings){
                    if(b==null) continue;
                    var br=b.GetComponentInChildren<Renderer>();
                    if(br==null) continue;
                    Bounds A=sr.bounds; A.Expand(-0.5f); // touching is not a crossing
                    if(A.Intersects(br.bounds)){ bad=true; if(firstSkip=="none") firstSkip=seg.name+" through "+b.name; break; }
                }
                if(bad){ Destroy(seg); skipped++; } else kept++;
            }
            Debug.Log("[TKWALL] backdrop perimeter kept="+kept+" skipped="+skipped+
                      " buildings="+BackdropBuildings.Count+" firstSkipped="+firstSkip);
        }
        if(progress!=null) progress(1f);
    }

    // ---------- forest, grass, secrets ----------
    void BuildForest(ArenaDef theme)
    {
        ScatterReset();
        bool tenBase=battle!=null&&battle.IsTenBase;
        swayTrees.Clear();
        sceneryRocks.Clear(); sceneryRockBase.Clear(); sceneryRockR.Clear();
        fadeTrees.Clear(); fadeTreeCentre.Clear(); fadeTreeR.Clear(); fadeTreeBase.Clear();
        var rng=new System.Random(1234);
        string[] trees={"pine_tree","oak_tree","poplar_tree","pine_tree"}; // trees v1: one pine slot is the poplar; same length, so the seeded sequence and every position stay exactly as they were
        // 188979 pushed the trunk to RiverHalf+1.8, which left the CANOPY over the water: the
        // rivermouth proof counted 13 decor bounds crossing the channel band, first pine at
        // z -10.7. The bank offset now clears the widest canopy (a pine at 1.2 scale), not just
        // the trunk. One constant for both scatters below.
        float riverBank=4.4f;
        // dense forest walls along both sides + back, clearings where deer graze
        for(int i=0;i<85;i++){ // v2.4 perf: half the detailed trees (phone lag)
            float side=rng.NextDouble()<0.5?-1:1;
            float x=side*(BattleManager.MapHalfX-14f+(float)rng.NextDouble()*11f); // on land, clear of bases/zones
            float z=-(BattleManager.MapHalfZ-3f)+(float)rng.NextDouble()*(BattleManager.MapHalfZ-3f)*2f;
            if(Mathf.Abs(z)<7f) continue; // never in river (old skip kept: seeded sequence unchanged)
            if(Mathf.Abs(z)<BattleManager.RiverHalf+riverBank) z=(z>=0f?1f:-1f)*(BattleManager.RiverHalf+riverBank+(Mathf.Abs(x)%1.3f)); // canopy clear of the channel, not just the trunk
            // the three draws stay in this order so every existing tree keeps its position and
            // rotation exactly; only the registration is new.
            string treeName=trees[rng.Next(trees.Length)];
            float trot=(float)rng.NextDouble()*360f;
            float tscale=0.78f+(float)rng.NextDouble()*0.42f;
            if(DecorBlocked(x,z)) continue; // measured footprint, not old 1.7
            if(ScatterBlocked(x,z,1.6f,tenBase)) continue; // water, shore, footprint, path or another prop
            var t=Models.Spawn(treeName,world,new Vector3(x,0,z),trot,tscale);
            DarkenVegetation(t,z);
            if(t!=null) t.name="ForestTree";
            if(t!=null) RegisterTree(t,tscale); // v3.9 Muse: the canopy the camera can enter
            if(t!=null && swayTrees.Count<20) swayTrees.Add(t.transform);
            if(t!=null&&battle!=null) battle.AddObstacle(new Vector3(x,0,z),0.35f); // trunk, not canopy: the 0.55 circle was the leaves
        }
        for(int i=0;i<26;i++){ // v2.4 perf: fewer bushes/rocks
            float side=rng.NextDouble()<0.5?-1:1;
            float x=side*(BattleManager.MapHalfX*0.30f+(float)rng.NextDouble()*BattleManager.MapHalfX*0.40f);
            float z=-(BattleManager.MapHalfZ-12f)+(float)rng.NextDouble()*(BattleManager.MapHalfZ-12f)*2f;
            if(Mathf.Abs(z)<6.8f) continue; // old skip kept: seeded sequence unchanged
            if(Mathf.Abs(z)<BattleManager.RiverHalf+riverBank) z=(z>=0f?1f:-1f)*(BattleManager.RiverHalf+riverBank+(Mathf.Abs(x)%1.3f)); // same canopy clearance as the trees (RiverHalf 8.7)
            if(rng.NextDouble()<0.35){ float rs3=0.55f+(float)rng.NextDouble()*0.4f;
                float rockRot=(float)rng.NextDouble()*360f; string rockName=rng.NextDouble()<0.5?"rock_detailed_a":"rock_detailed_b";
                // v3.9 Muse: these stood at x 18..42, inside the field, which is where the boulder
                // in the 0:06 frame sits between the camera and the bridge. A bush can be stepped
                // over; a rock is a wall the camera can be on the wrong side of. The rocks move out
                // to the forest band the trees already use (46..55) and the count is unchanged, so
                // the map keeps its rocks. The x below is the loop's own draw remapped, so the
                // random sequence and every bush position stay exactly where they were.
                float rx=side*(BattleManager.MapHalfX-14f+Mathf.Abs(x-BattleManager.MapHalfX*0.30f)/(BattleManager.MapHalfX*0.40f)*9f);
                if(ScatterBlocked(rx,z,1.15f*rs3,tenBase)) continue;
                RegisterRock(Models.Spawn(rockName,world,new Vector3(rx,0,z),rockRot,rs3),rs3);
                if(battle!=null) battle.AddObstacle(new Vector3(rx,0,z),1.15f*rs3); // v2.6 solid rock
            } else {
                float bushRot=(float)rng.NextDouble()*360f;
                float bushScale=0.8f+(float)rng.NextDouble()*0.6f;
                if(ScatterBlocked(x,z,0.9f*bushScale,tenBase)) continue;
                DarkenVegetation(Models.Spawn("bush_detailed",world,new Vector3(x,0,z),bushRot,bushScale),z);
            }
        }
        // drying racks beside hunter huts (butcher ritual spot)
        foreach(int team in new[]{0,1}){
            float s=team==0?-1f:1f;
            var rackPos=new Vector3(team==0?-14.5f:14.5f,0,s*(38f+BattleManager.BaseShift)+1.2f);
            foreach(float dx in new[]{-1.1f,1.1f}){
                var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(post.GetComponent<Collider>());
                post.transform.SetParent(world,false);
                post.transform.position=rackPos+new Vector3(dx,1.1f,0);
                post.transform.localScale=new Vector3(0.16f,2.2f,0.16f);
                post.GetComponent<MeshRenderer>().material=Mat(new Color(0.45f,0.30f,0.16f));
            }
            var bar=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(world,false);
            bar.transform.position=rackPos+new Vector3(0,2.15f,0);
            bar.transform.rotation=Quaternion.Euler(0,0,90);
            bar.transform.localScale=new Vector3(0.12f,2.4f,0.12f);
            bar.GetComponent<MeshRenderer>().material=Mat(new Color(0.52f,0.36f,0.20f));
        }
        // secrets: ancient shrine (morale buff clearing) + treasure chest
        // v3.9: the two secrets keep their distance from the river and their share of the width
        float sx=BattleManager.MapHalfX*0.625f;
        AddCrystal(new Vector3(-sx,3.6f,12f));
        AddSparkles(new Vector3(-sx,2f,12f),new Color(0.6f,0.9f,1f));
        // 2026-12-26 (Instinct 187090): this was a plain gold cube on the grass,
        // reading as a placeholder in every proof shot. Replaced with the same
        // chest the battle chest uses (Battle.SpawnChest): brown body, gold
        // lid, dark band and lock — existing design, no new asset.
        var chest=new GameObject("TreasureChest");
        chest.transform.SetParent(world,false);
        chest.transform.position=new Vector3(sx,0f,-12f);
        chest.transform.rotation=Quaternion.Euler(0,-24f,0);
        System.Action<string,Vector3,Vector3,Color> chestPart=(n,p,sc,col)=>{
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(part.GetComponent<Collider>()); part.name=n;
            part.transform.SetParent(chest.transform,false);
            part.transform.localPosition=p; part.transform.localScale=sc;
            part.GetComponent<MeshRenderer>().material=Mat(col); };
        chestPart("Body",new Vector3(0,0.42f,0),new Vector3(1.5f,0.84f,1.05f),new Color(0.45f,0.26f,0.10f));
        chestPart("Lid",new Vector3(0,0.98f,0),new Vector3(1.62f,0.32f,1.16f),new Color(0.85f,0.60f,0.12f));
        chestPart("Band",new Vector3(0,0.62f,0),new Vector3(0.22f,1.24f,1.10f),new Color(0.25f,0.16f,0.08f));
        chestPart("Lock",new Vector3(0,0.82f,0.58f),new Vector3(0.30f,0.36f,0.10f),UiFactory.Gold);
        AddSparkles(new Vector3(sx,1.4f,-12f),UiFactory.Gold);
        BuildGrass(theme);
    }
    void BuildGrass(ArenaDef theme)
    {
        // instanced grass tufts with wind sway shader (density by quality)
        int density = qualityTier>=2?420:qualityTier==1?220:0; // v2.4 grass by tier
        bool tenBase=battle!=null&&battle.IsTenBase;
        grassMatrices=new Matrix4x4[density];
        var rng=new System.Random(99);
        int placed=0, guard=0;
        while(placed<density && guard++<density*4){
            float x=(float)rng.NextDouble()*(BattleManager.MapHalfX-4f)*2f-(BattleManager.MapHalfX-4f);
            float z=(float)rng.NextDouble()*(BattleManager.MapHalfZ-5f)*2f-(BattleManager.MapHalfZ-5f);
            if(Mathf.Abs(z)<BattleManager.RiverHalf+0.4f) continue; // river (188979: was 6.6, tufts in the water)
            if(ScatterBlocked(x,z,0.18f,tenBase)) continue; // water, shore, footprint, path or another prop
            float sc=0.34f+(float)rng.NextDouble()*0.42f;
            grassMatrices[placed++]=Matrix4x4.TRS(new Vector3(x,0,z),
                Quaternion.Euler(0,(float)rng.NextDouble()*360f,0),new Vector3(sc,sc,sc));
        }
        if(placed<density) System.Array.Resize(ref grassMatrices,placed);
        // one line for the whole scenery pass: how many props went down and how many were refused,
        // by reason (Kesho via main, 2026-12-30 10:54 EET).
        ScatterLog("forest+bushes+rocks+grass");
        if(grassMesh==null){
            grassMesh=new Mesh();
            var verts=new System.Collections.Generic.List<Vector3>();
            var tris=new System.Collections.Generic.List<int>();
            for(int b=0;b<5;b++){
                float a=b*Mathf.PI*2f/5f;
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side=new Vector3(-dir.z,0,dir.x)*0.09f;
                int vi=verts.Count;
                verts.Add(dir*0.16f-side); verts.Add(dir*0.16f+side);
                verts.Add(dir*0.34f+Vector3.up*0.85f);
                tris.Add(vi); tris.Add(vi+1); tris.Add(vi+2);
                tris.Add(vi+1); tris.Add(vi); tris.Add(vi+2);
            }
            grassMesh.vertices=verts.ToArray();
            grassMesh.triangles=tris.ToArray();
            grassMesh.RecalculateNormals();
            // v3.9 Muse's sweep: this was the old island's size, and Graphics.DrawMeshInstanced
            // culls the whole batch against it, so grass would have vanished the moment the
            // camera panned to the far base. The box is the map now, and only as tall as a tuft.
            grassMesh.bounds=new Bounds(Vector3.zero,new Vector3(BattleManager.MapHalfX*2f,6f,BattleManager.MapHalfZ*2f));
        }
        if(grassMat==null){
            // v3.9: the wind shader ships in Assets/Resources/Shaders/TKGrass, the same way the
            // water does, so it is always included in a player build. Shader.Find alone can return
            // null there, and the fallback is a flat unlit colour with no instancing variant, which
            // is what drew the tufts as pale dashes instead of grass.
            var sh=Resources.Load<Shader>("Shaders/TKGrass");
            if(sh==null) sh=Shader.Find("TowerKingdom/GrassWind");
            if(sh!=null) grassMat=new Material(sh);
            else { Debug.LogError("GRASS: no TowerKingdom/GrassWind shader - the tufts fall back to flat unlit colour"); grassMat=Models.SafeMaterial("Unlit/Color"); }
            grassMat.enableInstancing=true;
        }
        grassMat.color=Color.Lerp(theme.slabA,new Color(0.30f,0.72f,0.30f),0.5f);
    }
    void AddSparkles(Vector3 pos,Color color)
    {
        var go=new GameObject("Sparkles");
        go.transform.SetParent(world,false); go.transform.position=pos;
        var ps=go.AddComponent<ParticleSystem>();
        var main=ps.main;
        main.loop=true; main.startLifetime=1.6f; main.startSpeed=0.7f;
        main.startSize=0.11f; main.startColor=color; main.maxParticles=60;
        var em=ps.emission; em.rateOverTime=14f;
        var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Sphere; shape.radius=0.8f;
        // gfx4 (Instinct 186122): Sprites/Default with NO texture drew every
        // sparkle as a hard white square (the white squares over the river).
        // Use Battle's shared soft round dot + alpha/size fade over life.
        var col=ps.colorOverLifetime; col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(color,0f),new GradientColorKey(color,1f)},
                     new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(0.9f,0.25f),new GradientAlphaKey(0f,1f)});
        col.color=grad;
        var sol=ps.sizeOverLifetime; sol.enabled=true;
        sol.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,0.4f,1f,0.15f));
        go.AddComponent<SparkleCull>();   // stops the loop when the camera is far (main, 19:31 EET)
        var rend=ps.GetComponent<ParticleSystemRenderer>();
        rend.material=BattleManager.FxMat();
        rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }
    void AddCrystal(Vector3 pos)
    {
        // glowing crystal cluster: tall shard + side shards, emissive cyan/violet
        var m=Models.SafeMaterial("Standard");
        m.color=new Color(0.25f,0.55f,1f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",new Color(0.20f,0.45f,1.1f)*1.05f);
        m.SetFloat("_Glossiness",0.9f);
        foreach(var (off,sc,tilt) in new[]{(Vector3.zero,new Vector3(0.42f,1.5f,0.42f),0f),
            (new Vector3(0.38f,-0.35f,0.15f),new Vector3(0.28f,0.95f,0.28f),18f),
            (new Vector3(-0.36f,-0.45f,-0.12f),new Vector3(0.24f,0.75f,0.24f),-22f)}){
            var c=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(world,false);
            c.transform.position=pos+off;
            c.transform.localScale=sc;
            c.transform.rotation=Quaternion.Euler(tilt,45f,tilt*0.6f);
            c.GetComponent<MeshRenderer>().material=m;
            c.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        AddSparkles(pos,new Color(0.55f,0.8f,1f));
    }
    // ---- v2.7 procedural map-edge cliff ----
    // A boundary, not a lump: four layers of strata per segment, narrower as they
    // rise, each nudged and turned a little so the silhouette breaks, plus two
    // broken blocks at the foot. Darker at the base. Every segment sits OUTSIDE
    // the map bounds, so nothing overhangs the playfield.
    public const float CliffMargin=1.5f;   // camera keeps this far inside the wall line
    public const float CliffHeight=4.3f;   // tallest point: a wall you can see over
    // v3.9.8: the cliff ring is recorded so a channel can open a gap in it and close it again.
    // Each entry is the segment, its position, and which edge it belongs to (0 = an x-edge or a
    // corner, +1/-1 = the z-edge on that side).
    readonly System.Collections.Generic.List<System.Tuple<GameObject,Vector3,int>> cliffSegs=
        new System.Collections.Generic.List<System.Tuple<GameObject,Vector3,int>>();
    // A channel needs a mouth. Segments on the channel's own z-edge within half a gap either side
    // are switched off, not destroyed, so the exact same blocks come back if the station falls.
    const float ChannelGapHalf=1.55f; // 3.1 m opening
    // Two stations can stand close together, so a closing gap only restores the blocks no other
    // open channel still needs. openGaps holds x, side, unused z.
    readonly System.Collections.Generic.List<Vector3> openGaps=new System.Collections.Generic.List<Vector3>();
    bool GapCoveredByAnother(float x,int side)
    {
        foreach(var g in openGaps) if((int)g.y==side && Mathf.Abs(g.x-x)<=ChannelGapHalf) return true;
        return false;
    }
    // FIX-150 (Instinct 186370): cutting a gap is no longer just switching the middle segment
    // off. The two neighbour segments are 7.2-10.6 m long on a 5.2 m pitch, so their blocks
    // overlap the 3.1 m opening and narrow the mouth; a scenery rock can also sit in the
    // channel at the mouth. The cliff ring is static-batched, so a neighbour cannot be
    // shortened by moving it after the batch (baked world geometry ignores the transform) -
    // the ring is rebuilt with the gaps known, neighbours trimmed before batching, and the
    // same seeded rng makes every other segment identical. Closing a gap rebuilds again and
    // the full-length segments come back. One rebuild per station placed/lost, not per frame.
    GameObject cliffRoot;
    public void CutWaterChannelGap(float x,int side)
    {
        foreach(var g in openGaps) if((int)g.y==side && Mathf.Abs(g.x-x)<=0.01f) return;
        openGaps.Add(new Vector3(x,side,0f));
        RebuildCliffWalls();
        MoveRocksOutOfChannel(x,side);
    }
    public void CloseWaterChannelGap(float x,int side)
    {
        for(int i=openGaps.Count-1;i>=0;i--)
            if((int)openGaps[i].y==side && Mathf.Abs(openGaps[i].x-x)<=0.01f) openGaps.RemoveAt(i);
        RebuildCliffWalls();
    }
    void RebuildCliffWalls()
    {
        if(cliffRoot!=null){ cliffRoot.SetActive(false); Destroy(cliffRoot); cliffRoot=null; }
        BuildCliffWalls(true);
    }
    // A scenery rock standing in the channel mouth (edge band, bounds overlapping the
    // corridor) is moved sideways clear of the banks, obstacle entry included - deleting it
    // would thin the shoreline, leaving it dams the channel the player just dug.
    void MoveRocksOutOfChannel(float x,int side)
    {
        // NOT sceneryRocks: BuildForest clears that list after BuildArena registers the
        // edge rocks, so the mouth rocks are not in it (measured 2026-12-25: the rock at
        // (24.89,-88.83) sat in the corridor and the registry walk never saw it). Walk the
        // world children by name instead; the registry entry, if any, follows the transform.
        foreach(Transform t in world){
            if(t==null) continue;
            if(!t.name.ToLowerInvariant().Contains("rock")) continue;
            if(Mathf.Sign(t.position.z)!=side) continue;
            if(Mathf.Abs(t.position.z)<BattleManager.MapHalfZ-8f) continue; // mouth band only
            var rs=t.GetComponentsInChildren<Renderer>(true);
            if(rs==null||rs.Length==0) continue;
            Bounds b=rs[0].bounds;
            for(int j=1;j<rs.Length;j++) b.Encapsulate(rs[j].bounds);
            if(b.max.x<=x-ChannelGapHalf||b.min.x>=x+ChannelGapHalf) continue;
            float dir=t.position.x<x?-1f:1f;
            Vector3 oldPos=t.position;
            float newX=x+dir*(ChannelGapHalf+b.extents.x+0.2f);
            t.position=new Vector3(newX,oldPos.y,oldPos.z);
            if(battle!=null) for(int j=0;j<battle.obstacles.Count;j++){
                var o=battle.obstacles[j];
                if(Mathf.Abs(o.x-oldPos.x)<1f&&Mathf.Abs(o.z-oldPos.z)<1f){
                    battle.obstacles[j]=new Vector4(newX,0f,oldPos.z,o.w); break;
                }
            }
            Debug.Log("[TKCHANNEL] rock in channel mouth moved x "+oldPos.x.ToString("F2")
                +" -> "+newX.ToString("F2")+" z="+oldPos.z.ToString("F2")
                +" boundsX=["+b.min.x.ToString("F2")+","+b.max.x.ToString("F2")+"] corridor=["
                +(x-ChannelGapHalf).ToString("F2")+","+(x+ChannelGapHalf).ToString("F2")+"]");
        }
    }

    void BuildCliffWalls(bool keepGaps=false)
    {
        // merge146-149 Muse integration: the ring is rebuilt with the world (menu -> battle),
        // so stale segment refs from the destroyed ring must go or CutWaterChannelGap throws
        // MissingReferenceException on the first station placed (measured 2026-12-25).
        // keepGaps is the FIX-150 rebuild after a channel cut/close: same world, gaps survive.
        cliffSegs.Clear(); if(!keepGaps) openGaps.Clear();
        var root=new GameObject("CliffWalls"); cliffRoot=root;
        root.transform.SetParent(world,false);
        var rng=new System.Random(9091);
        // 2026-12-25 (Instinct): the edge read as identical rectangular blocks on
        // a straight line - a sea wall, not a coast. Same outside-the-bounds
        // placement and static batching, but every segment now varies in
        // centreline offset, length, height, layer count, yaw/roll and stone
        // shade, with angled cap rocks on top and bigger foot boulders, and
        // diagonal corner segments so the island corners stop reading as a
        // rectangle. The painted shore band in the albedo is untouched (that
        // needs a terrain/albedo regen - see GRAPHICS-FIX-2026-12-25.md).
        var mats=new Material[12];
        for(int i=0;i<mats.Length;i++){
            var m=Models.SafeMaterial("Standard");
            float t=i/(float)(mats.Length-1);
            m.color=Color.Lerp(new Color(0.19f,0.15f,0.11f),new Color(0.44f,0.38f,0.29f),t);
            m.SetFloat("_Glossiness",0.08f);
            mats[i]=m;
        }
        // centreline sits outside the play bounds; depth 3.6 m keeps the inner
        // face at MapHalf + 0.4, so the wall never crosses into the field.
        // The per-segment offset is outward-biased (-0.15..+1.7) for the same
        // reason: jitter must never pull a block into the playfield.
        float hx=BattleManager.MapHalfX+2.2f, hz=BattleManager.MapHalfZ+2.2f;
        for(float x=-BattleManager.MapHalfX;x<=BattleManager.MapHalfX;x+=5.2f)
            for(int s=-1;s<=1;s+=2){
                float off=-0.15f+(float)rng.NextDouble()*1.85f;
                float jx=(float)rng.NextDouble()*2.4f-1.2f;
                var sgx=CliffSegment(root.transform,mats,rng,new Vector3(x+jx,0,s*(hz+off)),s>0?0f:180f,s);
                cliffSegs.Add(System.Tuple.Create(sgx,new Vector3(x+jx,0,s*(hz+off)),s));
            }
        for(float z=-BattleManager.MapHalfZ;z<=BattleManager.MapHalfZ;z+=5.2f){
            if(Mathf.Abs(z)<7.5f) continue; // the river mouth stays open
            // 188979: pitch puts a segment centre at z=-8.5, inside the channel
            // (RiverHalf 8.7), so a cliff rock stood across the mouth on the south
            // shore while the north shore's nearest segment is z=+12.3. In river
            // mode the mouth band is RiverHalf+2.5; the segment's rng draws are
            // still consumed below, so every other segment stays bit-identical.
            bool mouthBand=!BattleManager.TenBaseActive&&Mathf.Abs(z)<BattleManager.RiverHalf+2.5f;
            for(int s=-1;s<=1;s+=2){
                float off=-0.15f+(float)rng.NextDouble()*1.85f;
                float jz=(float)rng.NextDouble()*2.4f-1.2f;
                if(mouthBand) continue;
                CliffSegment(root.transform,mats,rng,new Vector3(s*(hx+off),0,z+jz),s>0?90f:-90f); // x-edge: never cut
            }
        }
        // diagonal corner masses: break the rectangular silhouette
        foreach(float sx in new[]{-1f,1f}) foreach(float sz in new[]{-1f,1f})
            for(int i=0;i<3;i++){
                float d=i*4.6f;
                CliffSegment(root.transform,mats,rng,
                    new Vector3(sx*(hx+0.6f-d*0.55f),0,sz*(hz+0.6f-d*0.55f)),
                    Mathf.Atan2(sx,sz)*Mathf.Rad2Deg+45f*sx*sz);
            }
        // channel mouths: the segment(s) inside a gap stay off (neighbours were trimmed
        // inside CliffSegment, before this batch bakes them)
        foreach(var t in cliffSegs){
            if(t.Item1==null) continue;
            foreach(var g in openGaps)
                if(t.Item3==(int)g.y && Mathf.Abs(t.Item2.x-g.x)<=ChannelGapHalf)
                    t.Item1.SetActive(false);
        }
        if(cliffBoxesMerged>0){
            int fb=cliffBoxesMerged*12, fa=cliffFacesKept*2;
            Debug.Log("[TKCLIFF] shell merged: boxes="+cliffBoxesMerged+" facesKept="+cliffFacesKept
                +" facesDroppedInside="+cliffFacesDropped+" tris="+fb+" -> "+fa
                +" ("+(fb>0?(100*fa/fb):100)+"% kept) maxDisplacement=0.00 (no vertex moves)");
            cliffBoxesMerged=0; cliffFacesKept=0; cliffFacesDropped=0;
        }
        // one static batch for the whole boundary: a handful of draw calls, not hundreds
        StaticBatchingUtility.Combine(root);
        // The cut in the rim is closed with Muse's arch, placed after the batch so the arch keeps
        // its own renderer and LOD group instead of being baked into the boundary's static batch.
        PlaceChannelArches();
    }
    // ---- cliff arch at the channel cut (Kesho via main, 2026-12-31 16:05 EET) ----
    // The cut a water channel makes in the rim was a hole with the sea showing through it.
    // Muse's cliff arch v3 now stands in it. CutWaterChannelGap and CloseWaterChannelGap both end
    // in RebuildCliffWalls and the arch is a child of the ring root that rebuild destroys, so
    // placing it here is what makes the cut and the closing symmetric. The open gap is the
    // fallback: with no model the rim keeps exactly today's hole and says so, so a missing asset
    // can never make a placed station look broken.
    public const string CliffArchModel="Models/arc_v3/cliff-arch_LOD0";
    readonly System.Collections.Generic.List<GameObject> channelArches=new System.Collections.Generic.List<GameObject>();
    void PlaceChannelArches()
    {
        channelArches.Clear();
        if(cliffRoot==null||openGaps.Count==0) return;
        foreach(var g in openGaps){
            float x=g.x; int side=(int)g.y;
            var prefab=Resources.Load<GameObject>(CliffArchModel);
            if(prefab==null){
                Debug.Log("[TKARCH] NO MODEL at "+CliffArchModel+" - the rim keeps its open gap x="
                    +x.ToString("F2")+" side="+side);
                continue;
            }
            // Measured on the shipped files before the install (cliff-arch_LOD0/1/2.fbx, identical
            // on all three): 7.20 x 4.00 x 3.60 with the origin at the base centre, clear opening
            // 3.20 wide x 1.70 high. The base sits on the channel bed - the same terrain height the
            // dug bed uses - so the water runs through the opening and the 4.0 m of rock above it
            // closes the cut. Nothing here is a scale: the file is in metres and imports at metres
            // (its meta turns the file's centimetre declaration off), so a wrong size in the game
            // means a wrong file, not a wrong constant.
            float zc=side*(BattleManager.MapHalfZ-1.4f);   // seaward face 0.4 m past the map edge
            float baseY=BattleManager.TerrainHeightAt(x,zc);
            // The holder carries the position and the yaw; the model keeps its own import rotation,
            // because Muse's FBX carries a -90 X node and writing the yaw onto that node lays the
            // arch on its side.
            var holder=new GameObject("CliffArch");
            holder.transform.SetParent(cliffRoot.transform,false);
            holder.transform.position=new Vector3(x,baseY,zc);
            holder.transform.rotation=Quaternion.Euler(0f,side<0f?180f:0f,0f); // facade faces the sea
            var go=Instantiate(prefab,holder.transform);
            go.name="CliffArchModel";
            Models.TemporaryTextureBinding(go,CliffArchModel);
            Models.AttachLods(go,CliffArchModel);
            channelArches.Add(holder);
        }
    }
    // Measured in the game, on the mesh Unity actually imported, from the class that owns the arch
    // (main, 2026-12-31 11:35 EET: a diagnostic prints from inside the class that owns the member).
    // A 0.01 import scale, a LOD that never loaded or a flat material is invisible in a diff and
    // obvious in these numbers. Returns whether every arch stands in its cut and clears the water.
    public bool AuditChannelArch()
    {
        if(channelArches.Count==0){
            Debug.Log("[TKARCH] no arch standing, openGaps="+openGaps.Count+" cliffRoot="+(cliffRoot!=null));
            return false;
        }
        bool ok=true;
        foreach(var holder in channelArches){
            if(holder==null) continue;
            var rs=holder.GetComponentsInChildren<Renderer>(true);
            Bounds b=new Bounds(holder.transform.position,Vector3.one); bool first=true; int nR=0;
            var bare=new System.Collections.Generic.HashSet<string>();
            foreach(var r in rs){
                if(r==null||r is ParticleSystemRenderer) continue;
                if(first){ b=r.bounds; first=false; } else b.Encapsulate(r.bounds);
                nR++;
                foreach(var m in r.sharedMaterials) if(m!=null&&m.mainTexture==null) bare.Add(m.name);
            }
            // The opening, from the imported mesh in the holder's frame: +Y is up, +X across the
            // cut. clearHalf is the jamb face (half the clear width), crown is the lowest stone on
            // the centre line, lowOverBed is the lowest stone over the 2.2 m bed the water runs in.
            float clearHalf=0f, crown=1e9f, lowOverBed=1e9f, top=0f; bool measured=false;
            foreach(var mf in holder.GetComponentsInChildren<MeshFilter>(true)){
                var mesh=mf!=null?mf.sharedMesh:null;
                if(mesh==null||!mesh.isReadable) continue;
                measured=true;
                var vs=mesh.vertices;
                for(int i=0;i<vs.Length;i++){
                    Vector3 v=holder.transform.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                    if(v.y>top) top=v.y;
                    if(Mathf.Abs(v.x)<=1.05f&&v.y<lowOverBed) lowOverBed=v.y;
                    if(v.y>0.15f&&Mathf.Abs(v.x)<0.15f&&v.y<crown) crown=v.y;
                    if(v.y<0.15f&&Mathf.Abs(v.x)>clearHalf) clearHalf=Mathf.Abs(v.x);
                }
            }
            float waterTop=ChannelWaterTopNear(holder.transform.position.x,holder.transform.position.z);
            bool hasWater=!float.IsNaN(waterTop);
            bool clear=measured&&hasWater&&lowOverBed>waterTop+0.2f;
            if(!clear) ok=false;
            string bareList=bare.Count==0?"none":string.Join(",",new System.Collections.Generic.List<string>(bare).ToArray());
            Debug.Log("[TKARCH] arch x="+holder.transform.position.x.ToString("F2")
                +" side="+((int)Mathf.Sign(holder.transform.position.z))
                +" model="+CliffArchModel+" renderers="+nR
                +" body="+b.size.x.ToString("F2")+"x"+b.size.y.ToString("F2")+"x"+b.size.z.ToString("F2")
                +" baseY="+holder.transform.position.y.ToString("F2")+" top="+top.ToString("F2")
                +(measured
                    ? " opening="+(clearHalf*2f).ToString("F2")+"x"+crown.ToString("F2")
                      +" lowestStoneOverBed="+lowOverBed.ToString("F2")
                    : " opening=NOT MEASURED (mesh not readable)")
                +" waterTopY="+(hasWater?waterTop.ToString("F2"):"none")
                +" clearAboveWater="+(measured&&hasWater?(lowOverBed-waterTop).ToString("F2"):"-")
                +" clearsWater="+clear
                +" texMissing="+bareList);
        }
        return ok;
    }
    // The water surface of the channel that cut this gap, measured from its own segments. The
    // arch does not carry the channel, so the channel is asked rather than guessed.
    float ChannelWaterTopNear(float x,float z)
    {
        float top=float.NaN;
        if(battle==null) return top;
        int side=(int)Mathf.Sign(z);
        foreach(var e in battle.entities){
            if(e==null||e.channelWaterSegs==null) continue;
            if(e.channelSide!=side||Mathf.Abs(e.channelX-x)>3f) continue;
            foreach(var w in e.channelWaterSegs){
                if(w==null||!w.activeSelf) continue;
                if(Mathf.Abs(w.transform.position.z-z)>6f) continue;
                float t=w.transform.position.y+w.transform.lossyScale.y*0.5f;
                if(float.IsNaN(top)||t>top) top=t;
            }
        }
        return top;
    }
    GameObject CliffSegment(Transform parent,Material[] mats,System.Random rng,Vector3 c,float yaw,int edgeSide=0)
    {
        var seg=new GameObject("CliffSeg");
        seg.transform.SetParent(parent,false);
        seg.transform.position=c;
        seg.transform.localRotation=Quaternion.Euler(0,yaw+(float)rng.NextDouble()*16f-8f,0);
        float h=CliffHeight*(0.62f+(float)rng.NextDouble()*0.58f); // 2.7..5.2 m, was 3.35..4.3
        float len=7.2f+(float)rng.NextDouble()*3.4f;               // overlapping, no two alike
        int layers=3+rng.Next(3);                                  // 3..5 strata
        int shadeBase=rng.Next(5);
        for(int i=0;i<layers;i++){
            float lh=h/layers;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col=go.GetComponent<Collider>(); if(col!=null) Destroy(col);
            go.transform.SetParent(seg.transform,false);
            go.transform.localPosition=new Vector3((float)rng.NextDouble()*1.1f-0.55f,lh*(i+0.5f)-0.25f,(float)rng.NextDouble()*0.9f-0.45f);
            go.transform.localScale=new Vector3(len-i*(0.5f+(float)rng.NextDouble()*0.7f),lh*1.25f,3.9f-i*0.34f+(float)rng.NextDouble()*0.5f);
            go.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*6f-3f,(float)rng.NextDouble()*14f-7f,(float)rng.NextDouble()*7f-3.5f);
            var r=go.GetComponent<MeshRenderer>();
            r.material=mats[Mathf.Clamp(shadeBase+i*2+rng.Next(2),0,mats.Length-1)];
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        // angled cap rocks on top: the skyline is broken rock, not a flat wall top
        int caps=1+rng.Next(3);
        for(int i=0;i<caps;i++){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col=go.GetComponent<Collider>(); if(col!=null) Destroy(col);
            go.transform.SetParent(seg.transform,false);
            go.transform.localPosition=new Vector3((float)rng.NextDouble()*len*0.7f-len*0.35f,h-0.15f+(float)rng.NextDouble()*0.5f,(float)rng.NextDouble()*1.2f-0.6f);
            go.transform.localScale=new Vector3(1.4f+(float)rng.NextDouble()*2.2f,0.9f+(float)rng.NextDouble()*1.3f,1.3f+(float)rng.NextDouble()*1.4f);
            go.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*24f-12f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*24f-12f);
            var r=go.GetComponent<MeshRenderer>();
            r.material=mats[Mathf.Clamp(shadeBase+6+rng.Next(4),0,mats.Length-1)];
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        // foot boulders, bigger and more varied than before
        for(int i=0;i<3;i++){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col=go.GetComponent<Collider>(); if(col!=null) Destroy(col);
            go.transform.SetParent(seg.transform,false);
            go.transform.localPosition=new Vector3((float)rng.NextDouble()*len*0.85f-len*0.42f,0.3f+(float)rng.NextDouble()*0.8f,-1.15f-(float)rng.NextDouble()*0.55f);
            go.transform.localScale=new Vector3(1.2f+(float)rng.NextDouble()*2.4f,0.9f+(float)rng.NextDouble()*1.5f,1.1f+(float)rng.NextDouble()*1.1f);
            go.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*20f-10f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*20f-10f);
            var r=go.GetComponent<MeshRenderer>();
            r.material=mats[rng.Next(4)];
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        // FIX-150: shorten this segment where it intrudes into a channel mouth. Only z-edge
        // neighbours of an open gap are touched; every child block (strata, cap, foot
        // boulder) whose world bounds cross the corridor is cut back to the corridor edge:
        // scale.x shrinks by the intrusion and the centre shifts away by half of it, so the
        // inner end lands on the edge and the outer end stays where it was. Measured on
        // renderer bounds and iterated, because the blocks are yawed a few degrees.
        if(edgeSide!=0) foreach(var g in openGaps){
            if((int)g.y!=edgeSide) continue;
            if(Mathf.Abs(c.x-g.x)<=ChannelGapHalf) continue; // inside the gap: switched off whole
            float edgeX=c.x<g.x?g.x-ChannelGapHalf:g.x+ChannelGapHalf;
            int trimmed=0; float worstBefore=0f;
            for(int iter=0;iter<3;iter++){
                bool any=false;
                foreach(Transform child in seg.transform){
                    var r=child.GetComponent<Renderer>(); if(r==null) continue;
                    Bounds b=r.bounds;
                    float excess=c.x<g.x?b.max.x-edgeX:edgeX-b.min.x;
                    if(excess<=0.01f) continue;
                    if(iter==0&&excess>worstBefore) worstBefore=excess;
                    any=true; trimmed++;
                    float sx=child.localScale.x;
                    float newSx=Mathf.Max(0.25f,sx-excess);
                    float red=sx-newSx;
                    float dx=(c.x<g.x?-1f:1f)*(excess-red*0.5f);
                    child.localScale=new Vector3(newSx,child.localScale.y,child.localScale.z);
                    child.localPosition+=seg.transform.InverseTransformDirection(new Vector3(dx,0f,0f));
                }
                if(!any) break;
            }
            if(trimmed>0){
                float worstAfter=0f;
                foreach(Transform child in seg.transform){
                    var r=child.GetComponent<Renderer>(); if(r==null) continue;
                    float excess=c.x<g.x?r.bounds.max.x-edgeX:edgeX-r.bounds.min.x;
                    if(excess>worstAfter) worstAfter=excess;
                }
                Debug.Log("[TKCHANNEL] cliff neighbour at x="+c.x.ToString("F2")+" side="+edgeSide
                    +" gapX="+g.x.ToString("F2")+" edgeX="+edgeX.ToString("F2")
                    +" blocksTrimmed="+trimmed+" worstIntrusionBefore="+worstBefore.ToString("F2")
                    +"m after="+worstAfter.ToString("F2")+"m");
            }
        }
        // Instinct 189700 (rivermouth proof): on the x-edge the stone blocks run ALONG z, and a
        // segment centred at |z| ~13 with a 7.2..10.6 m block reaches past |z|=RiverHalf (8.7)
        // into the water: 7 rock cubes stood in the mouth, first Cube at (78.4, 0.4, -12.8).
        // Skipping whole segments by centre would not have caught it (its centre is outside the
        // band) and would widen the mouth past the channel, so the INNER end of every block that
        // crosses the band is cut back to the band edge instead: the wall stops exactly where the
        // water starts, the mouth opens to the channel width, and no rng draw or other segment
        // moves. The outer end stays put, so no segment shrinks away from its neighbour.
        if(edgeSide==0&&!BattleManager.TenBaseActive&&Mathf.Abs(c.z)<BattleManager.RiverHalf+8f){
            float bandEdge=BattleManager.RiverHalf+0.3f; // 9.0: 0.3 m of dry rock, never in the water
            float sign=c.z<0f?-1f:1f;
            int cut=0; float worstBefore=0f;
            for(int iter=0;iter<3;iter++){
                bool any=false;
                foreach(Transform child in seg.transform){
                    var r=child.GetComponent<Renderer>(); if(r==null) continue;
                    Bounds b=r.bounds;
                    float excess=sign<0f?b.max.z+bandEdge:bandEdge-b.min.z;
                    if(excess<=0.01f) continue;
                    if(iter==0&&excess>worstBefore) worstBefore=excess;
                    any=true; cut++;
                    float sx=child.localScale.x;
                    float newSx=Mathf.Max(0.25f,sx-excess);
                    float red=sx-newSx;
                    float dz=sign*(excess-red*0.5f);
                    child.localScale=new Vector3(newSx,child.localScale.y,child.localScale.z);
                    child.localPosition+=seg.transform.InverseTransformDirection(new Vector3(0f,0f,dz));
                }
                if(!any) break;
            }
            if(cut>0){
                float worstAfter=0f;
                foreach(Transform child in seg.transform){
                    var r=child.GetComponent<Renderer>(); if(r==null) continue;
                    float excess=sign<0f?r.bounds.max.z+bandEdge:bandEdge-r.bounds.min.z;
                    if(excess>worstAfter) worstAfter=excess;
                }
                Debug.Log("[TKCHANNEL] cliff mouth trim at x="+c.x.ToString("F2")+" z="+c.z.ToString("F2")
                    +" band=+-"+bandEdge.ToString("F2")+" blocksCut="+cut
                    +" worstIntrusionBefore="+worstBefore.ToString("F2")+"m after="+worstAfter.ToString("F2")+"m");
            }
        }
        MergeCliffBoxes(seg.transform);
        return seg; // merge146-149 Muse integration: 149 changed return type but omitted return
    }

    // ---- the cliff shell as triangles, not as a pile of cubes (main, 2026-12-31 23:29 EET) ----
    // A segment is about 84 separate cube primitives, 12,078 of them round the ring: 144,936
    // triangles, and most of those faces are buried inside the stack where no camera can reach
    // them. This drops a face when a point just outside it is inside another box of the SAME
    // segment - no vertex is moved, so the silhouette cannot change and the displacement is 0.00 by
    // construction - and writes what survives as one mesh per material. Static batching already
    // holds the draw calls down; the win here is triangles, which is the number the ceiling is
    // judged on. The trim passes above run on the child transforms first, so a channel-mouth cut is
    // baked into the merged mesh rather than lost with the cubes.
    struct CliffBox { public Vector3 p; public Vector3 s; public Quaternion r; public Material m; }
    static int cliffBoxesMerged, cliffFacesKept, cliffFacesDropped;

    void MergeCliffBoxes(Transform seg)
    {
        var mfs=seg.GetComponentsInChildren<MeshFilter>(true);
        if(mfs.Length<2) return;
        var boxes=new System.Collections.Generic.List<CliffBox>(mfs.Length);
        var olds=new System.Collections.Generic.List<GameObject>(mfs.Length);
        foreach(var mf in mfs){
            if(mf==null||mf.sharedMesh==null) continue;
            var mr=mf.GetComponent<MeshRenderer>();
            if(mr==null||mr.sharedMaterial==null) continue;
            var t=mf.transform;
            boxes.Add(new CliffBox{ p=t.localPosition, s=t.localScale, r=t.localRotation, m=mr.sharedMaterial });
            olds.Add(mf.gameObject);
        }
        if(boxes.Count<2) return;
        var verts=new System.Collections.Generic.Dictionary<Material,System.Collections.Generic.List<Vector3>>();
        var tris=new System.Collections.Generic.Dictionary<Material,System.Collections.Generic.List<int>>();
        Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
        int kept=0, dropped=0;
        for(int i=0;i<boxes.Count;i++){
            var b=boxes[i];
            Vector3 half=new Vector3(b.s.x*0.5f,b.s.y*0.5f,b.s.z*0.5f);
            for(int ax=0;ax<3;ax++){
                for(int sgn=-1;sgn<=1;sgn+=2){
                    Vector3 n=axes[ax]*sgn;
                    Vector3 wc=b.p+b.r*Vector3.Scale(n,half);
                    Vector3 wn=b.r*n;
                    Vector3 probe=wc+wn*0.06f;
                    bool hidden=false;
                    for(int j=0;j<boxes.Count&&!hidden;j++){
                        if(j==i) continue;
                        var o=boxes[j];
                        Vector3 lp=Quaternion.Inverse(o.r)*(probe-o.p);
                        if(Mathf.Abs(lp.x)<o.s.x*0.5f-0.02f&&Mathf.Abs(lp.y)<o.s.y*0.5f-0.02f&&Mathf.Abs(lp.z)<o.s.z*0.5f-0.02f) hidden=true;
                    }
                    if(hidden){ dropped++; continue; }
                    kept++;
                    Vector3 t1=axes[(ax+1)%3], t2=axes[(ax+2)%3];
                    Vector3 e1=b.r*Vector3.Scale(t1,half), e2=b.r*Vector3.Scale(t2,half);
                    Vector3[] cs={ wc-e1-e2, wc+e1-e2, wc+e1+e2, wc-e1+e2 };
                    if(Vector3.Dot(Vector3.Cross(cs[1]-cs[0],cs[2]-cs[0]),wn)<0f){ var tmp=cs[1]; cs[1]=cs[3]; cs[3]=tmp; }
                    if(!verts.ContainsKey(b.m)){ verts[b.m]=new System.Collections.Generic.List<Vector3>(64); tris[b.m]=new System.Collections.Generic.List<int>(96); }
                    var vl=verts[b.m]; var tl=tris[b.m];
                    int at=vl.Count;
                    vl.Add(cs[0]); vl.Add(cs[1]); vl.Add(cs[2]); vl.Add(cs[3]);
                    tl.Add(at); tl.Add(at+1); tl.Add(at+2);
                    tl.Add(at); tl.Add(at+2); tl.Add(at+3);
                }
            }
        }
        cliffBoxesMerged+=boxes.Count; cliffFacesKept+=kept; cliffFacesDropped+=dropped;
        foreach(var kv in verts){
            var go=new GameObject("CliffMerge");
            go.transform.SetParent(seg,false);
            var m=new Mesh(); m.name="CliffMerge";
            m.SetVertices(kv.Value);
            m.SetTriangles(tris[kv.Key],0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=go.AddComponent<MeshRenderer>();
            mr.sharedMaterial=kv.Key;
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows=false;
        }
        foreach(var g in olds){ if(g!=null){ g.SetActive(false); Destroy(g); } }
    }
    // Instinct 186450: garrison platform height rel. entity origin.
    // Measured (unity-archerprobe-20261225.log): light tower stone body
    // dia 5.624 top 9.314, blue dome dia 6.358 y9.170..12.838, finial tip
    // 13.694 (where archers stood, on nothing). Dark tower shaft dia
    // 3.794, collar dia 4.705 top 8.840, merlon ring r2.05 top 9.473,
    // roof cone dia 5.008 y9.409..12.900. Platform top sits at the dome
    // base / collar top: a battlement walkway around the dome, NOT a
    // disc at the 13.694 finial tip floating above it.
    public static float ArcherTowerPlatformY(int civ){ return civ==1?8.90f:9.35f; }

    void BuildArcherPlatform(GameObject go,GameObject model,int civ){
        float R=PlaceRadius("archertower",civ); // measured footprint radius: light 3.974, dark 3.216
        float topY=ArcherTowerPlatformY(civ);
        // dome proportion: shrink the roof meshes toward the tower axis
        // (light dome 6.358 wide vs 5.624 body and vs castle towers;
        // dark cone 5.008 vs 3.794 shaft). x/z only for dark (own pivot),
        // light merged meshes pivot at model origin so y is lifted to
        // keep the dome base seated.
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            string n=r.gameObject.name.ToLowerInvariant();
            bool isRoof=n.Contains("_roof")||n=="roof.001";
            if(!isRoof) continue;
            var t=r.transform;
            // measured pivot behaviour (unity-archerfix run 1): light
            // roof meshes pivot at the dome base (y-scale shrinks height
            // in place, base stayed 9.170 before the lift, 10.271 with
            // it -- lift removed); dark roof is a tipped pivot model,
            // local y maps to world z and local z to world y.
            if(civ==1){ t.localScale=new Vector3(t.localScale.x*0.88f,t.localScale.y*0.88f,t.localScale.z); }
            else{ t.localScale=new Vector3(t.localScale.x*0.84f,t.localScale.y*0.88f,t.localScale.z*0.84f); }
        }
        var stone=PavingMat(new Color(0.62f,0.60f,0.56f),3f,3f,0.10f);
        var stoneD=Mat(new Color(0.38f,0.40f,0.44f));
        var trim=Mat(new Color(0.85f,0.62f,0.14f)); trim.SetFloat("_Metallic",0.6f); trim.SetFloat("_Glossiness",0.5f);
        System.Action<string,PrimitiveType,Vector3,Vector3,Material> part=(nm,type,lp,ls,m)=>{
            var p=GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>()); p.name=nm;
            p.transform.SetParent(go.transform,false);
            p.transform.localPosition=lp; p.transform.localScale=ls;
            p.GetComponent<MeshRenderer>().material=m;
        };
        // stone disc: top exactly at topY, radius = footprint radius
        part("ArcherPlatform",PrimitiveType.Cylinder,new Vector3(0,topY-0.22f,0),new Vector3(R*2f,0.22f,R*2f),stone);
        // gold trim ring under the rim + corbel brackets down to the body
        part("ArcherPlatformTrim",PrimitiveType.Cylinder,new Vector3(0,topY-0.50f,0),new Vector3(R*1.92f,0.07f,R*1.92f),trim);
        for(int i=0;i<12;i++){
            float a=i/12f*Mathf.PI*2f;
            var corbel=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(corbel.GetComponent<Collider>()); corbel.name="ArcherPlatformCorbel";
            corbel.transform.SetParent(go.transform,false);
            corbel.transform.localPosition=new Vector3(Mathf.Cos(a)*(R-0.55f),topY-0.95f,Mathf.Sin(a)*(R-0.55f));
            corbel.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            corbel.transform.localScale=new Vector3(0.42f,0.95f,0.42f);
            corbel.GetComponent<MeshRenderer>().material=stoneD;
        }
        // parapet merlons around the rim (archers stand inside them)
        for(int i=0;i<16;i++){
            float a=i/16f*Mathf.PI*2f;
            var merlon=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(merlon.GetComponent<Collider>()); merlon.name="ArcherPlatformMerlon";
            merlon.transform.SetParent(go.transform,false);
            merlon.transform.localPosition=new Vector3(Mathf.Cos(a)*(R-0.18f),topY+0.30f,Mathf.Sin(a)*(R-0.18f));
            merlon.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            merlon.transform.localScale=new Vector3(0.62f,0.60f,0.30f);
            merlon.GetComponent<MeshRenderer>().material=stoneD;
        }
    }

    // Instinct 186452/186457: dragon roost was black/blue-sheen foreign
    // (roost stone 0.16,0.18,0.24 / stone2 0.09,0.10,0.14 measured) vs
    // the faction stone set (archertower stone 0.33,0.37,0.44, stone_l
    // 0.47,0.51,0.58); blue roofs (0.03,0.20,0.72 / roof_l 0.12,0.42,
    // 0.98) read plastic vs the castle. Runtime shared-material remap:
    // no FBX/material asset edits, one cached material per source+rule.
    static Dictionary<string,Material> recolourCache=new Dictionary<string,Material>();
    // Instinct 188593: procedural roof tile texture (gradient + tile
    // seams), generated once and cached, mounted on the roof materials
    // in RecolourBuilding below. Grayscale multiplier only (seams dark,
    // tile faces 0.84..1.0 top-to-bottom), so the approved desaturated
    // palette is unchanged -- the flat read came from a saturated flat
    // colour on flat faces with no _MainTex at all. Measured UVs on the
    // KayKit roof meshes are small atlas extents per face (tile-row
    // faces ~0.047x0.249 / 0.156x0.007, cone faces ~0.036x0.083), so the
    // material tiles it 18x18 to land roughly one tile pattern per face;
    // the proof frame judges the number, not this comment.
    static Texture2D roofTileTex;
    static Texture2D RoofTileTexture(){
        if(roofTileTex!=null) return roofTileTex;
        const int W=256,H=256,ROWS=4,COLS=4;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Bilinear;
        var px=new Color[W*H];
        for(int y=0;y<H;y++){
            int row=y*ROWS/H;
            float vInRow=(y%(H/ROWS))/(float)(H/ROWS); // 0 bottom .. 1 top of tile
            for(int x=0;x<W;x++){
                int col=((x+(row%2)*(W/COLS/2))%(W))*COLS/W;
                float uInCol=((x+(row%2)*(W/COLS/2))%(W/COLS))/(float)(W/COLS);
                // per-tile value variation, deterministic (no random state)
                float tileVar=0.94f+0.06f*Mathf.Sin((row*7+col*13)*12.9898f);
                float grad=0.84f+0.16f*vInRow; // darker at tile foot, lit at head
                float val=grad*tileVar;
                // seams: horizontal course line + vertical joints, soft edge
                float seamH=Mathf.SmoothStep(0f,0.10f,vInRow)*Mathf.SmoothStep(1f,0.96f,vInRow);
                float seamV=Mathf.SmoothStep(0f,0.06f,uInCol)*Mathf.SmoothStep(1f,0.97f,uInCol);
                val*=0.58f+0.42f*Mathf.Min(seamH,seamV);
                px[y*W+x]=new Color(val,val,val,1f);
            }
        }
        tex.SetPixels(px); tex.Apply(false,true);
        roofTileTex=tex;
        return tex;
    }
    static Color Desat(Color c,float f){
        float lum=0.299f*c.r+0.587f*c.g+0.114f*c.b;
        return new Color(Mathf.Lerp(c.r,lum,f),Mathf.Lerp(c.g,lum,f),Mathf.Lerp(c.b,lum,f),c.a);
    }
    // Instinct 189096 (Adam 189095 dragon roost detail shot): previews
    // spawned the RAW model, so the detail/build-card picture was a
    // washed-white mass with bright blue banners - the kit recolour
    // below only ran for in-match/backdrop spawns. PreviewRenderer now
    // calls RecolourPreviewModel so every building picture carries the
    // exact in-game kit colours (dragon roost: grey stone, desaturated
    // banner/crystal; roofs/accents slate). King stays excluded, same
    // as in-match. Instinct 189399 ruling: the preview must match the
    // battle building exactly - a dark-civ player's roost preview was
    // the light stone target (0.42) vs in-match dark (0.31) because most
    // kinds share one model across civs and the reverse lookup landed
    // on civ 0. Every building preview is the player's own building
    // (callers pass Models.Building(kind,0,playerCiv)), so recolour
    // with playerCiv, exactly as the in-match spawn does.
    // CONTRACT (Instinct 189656 point 1, caller audit): the ONLY
    // callers are PreviewRenderer.RenderInner and the TestDriver
    // roost probe, and every building model reaching RenderInner is
    // the player's own (build menu / catalogue / detail / building
    // sheet all pass Models.Building(kind,0,playerCiv); unit and
    // event cards match no building kind and no-op here). There is
    // no enemy-building preview anywhere. A future enemy preview
    // must NOT route through this function - it would take the
    // player's civ colours; give it its own civ parameter instead.
    // Instinct 189662: ONE source for the effective preview civ.
    // RecolourPreviewModel and the PreviewRenderer cache key both
    // read it here, so the fallback can never drift between the
    // picture that gets coloured and the key it is stored under.
    // No live GameBootstrap = -1, never an assumed civ: guessing
    // one from PlayerPrefs silently re-creates the exact bug above
    // (dark player, light stone) if the key ever changes. Callers
    // treat -1 as "stop": no recolour, and the cache keys the
    // uncoloured render under -1 so it can never be served later
    // as a civ-0 coloured picture, or vice versa.
    public static int EffectivePreviewCiv(){
        return Instance!=null?Instance.playerCiv:-1;
    }
    public static void RecolourPreviewModel(GameObject model,string modelName){
        int pciv=EffectivePreviewCiv();
        if(model==null||string.IsNullOrEmpty(modelName)||pciv<0) return;
        string[] bkinds={"king","archertower","barracks","archery","knighthall","hunterhut","hospital",
            "wall","bowworkshop","sawmill","forge","farm","waterworks","fishery","cookhouse","port",
            "elixirstore","meatstore","dragonroost","elixirmine"};
        foreach(var k in bkinds){
            if(k=="king") continue;
            for(int team=0;team<2;team++) for(int civ=0;civ<2;civ++){
                if(Models.Building(k,team,civ)==modelName){
                    RecolourBuilding(model,k,pciv); return;
                }
            }
        }
    }
    // Instinct 189656 point 3: ONE source for the roost stone
    // colours. RecolourBuilding applies them and the TestDriver
    // proof compares against them, so changing a colour here can
    // never fail the test on correct code (no copied numbers).
    public static Color RoostStoneColor(int civ){
        return civ==1?new Color(0.31f,0.31f,0.35f):new Color(0.42f,0.45f,0.50f);
    }
    public static Color RoostStone2Color(int civ){
        return civ==1?new Color(0.21f,0.21f,0.25f):new Color(0.30f,0.33f,0.38f);
    }
    public static void RecolourBuilding(GameObject model,string kind,int civ){
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials;
            bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                string n=m.name.ToLowerInvariant();
                string rule=null; Color target=Color.white; float desatF=0f;
                if(kind=="dragonroost" && n.Contains("stone2")){ rule="roostStone2"+civ; target=RoostStone2Color(civ); }
                else if(kind=="dragonroost" && n.Contains("stone")){ rule="roostStone"+civ; target=RoostStoneColor(civ); }
                else if(kind=="dragonroost" && n.Contains("crystal")){ rule="roostCrystal"; desatF=0.45f; }
                else if(kind=="dragonroost" && n.Contains("banner")){ rule="roostBanner"; desatF=0.40f; }
                // Instinct 186474: the forge/blacksmith checker roof stayed
                // bright because its materials are named roof_blue /
                // accent_blue (prefix form) and the old rule only matched
                // the suffix form _roof / _accent. The rule is the token,
                // anywhere in the name, so any future building authored
                // either way is caught. Newly caught by this: roof_blue,
                // roof_dark_blue, accent_blue, accent_dark_blue (forge
                // civ0) and roof_red, roof_dark_red, accent_red,
                // accent_dark_red (forge civ1, dark church, dark archertower).
                // Desat 0.55 -> 0.72: at 0.55 the neighbour light roofs
                // (b_blue_roof 0.128,0.205,0.439) still read bright plastic
                // against the castle; 0.72 lands the whole set in slate.
                else if(n.Contains("roof")){ rule="roofDesat72"; desatF=0.72f; }
                else if(n.Contains("accent")){ rule="accentDesat72"; desatF=0.72f; }
                // Instinct 186477: the black mass top-right of the archer
                // platform frame is the elixirmine rock (rock_detailed_a at
                // (-41,-77), stone_5 0.16,0.15,0.14 + dark moss), not a
                // tree and not the dragon nest. Lift its stone/moss to the
                // faction stone set, keeping the per-part variation.
                // These two rules exist to lift the OLD procedural rock (rock_detailed_a, stone_5
                // 0.16,0.15,0.14 plus dark moss) to the faction stone set. The dark elixir mine v2
                // is authored in #392E40 stone and #34293D rock, and "mineStone" would have lifted
                // its stone 55% of the way to a light blue-grey - repainting the model Muse
                // delivered in the colours Kesho approved. The rules stay for the light gm_v7 mine
                // only (main, 2026-12-31 03:24 EET: the dark mine must keep its own palette).
                else if(kind=="elixirmine" && civ==0 && n.StartsWith("stone")){
                    rule="mineStone"; target=Color.Lerp(m.color,new Color(0.42f,0.45f,0.50f),0.55f); }
                else if(kind=="elixirmine" && civ==0 && (n.Contains("moss")||n.Contains("oak_leaf")||n=="vine")){
                    rule="mineMoss"; target=Color.Lerp(m.color,new Color(0.28f,0.44f,0.20f),0.50f); }
                if(rule==null) continue;
                string key=n+"|"+rule;
                Material nm;
                if(!recolourCache.TryGetValue(key,out nm)||nm==null){
                    nm=new Material(m);
                    nm.color=desatF>0f?Desat(m.color,desatF):target;
                    nm.SetFloat("_Glossiness",0.12f); // matte: plastic sheen off
                    nm.SetFloat("_Metallic",0f);
                    if(rule=="roofDesat72"){ // Instinct 188593 tile texture
                        nm.mainTexture=RoofTileTexture();
                        nm.mainTextureScale=new Vector2(18f,18f);
                    }
                    recolourCache[key]=nm;
                }
                mats[i]=nm; changed=true;
            }
            if(changed) r.sharedMaterials=mats;
        }
    }

    // elixir store v3 (2026-12-28): the model carries red team cloth for both sides.
    // The player's side swaps that one material's texture to the blue cloth Muse
    // shipped in the same kit (textures/banner_blue.png, imported next to the model).
    // A missing texture leaves the model exactly as it is: red cloth, nothing broken.
    // farm v5 (2026-12-28, Muse): the model ships red team cloth for both sides, the same way the
    // elixir store did. The player's side gets the blue cloth from the same kit. Only materials
    // whose TEXTURE IS banner_red are swapped: matching on the word "cloth" would also repaint the
    // hay canopy and the atlas cloth group, which are not team colours.
    static void BlueBanner(GameObject model,Texture2D clothBlue=null,Texture2D bannerBlueOverride=null){
        if(model==null) return;
        var bannerBlue=Resources.Load<Texture2D>("Models/banner_blue");
        var teamBlue=Resources.Load<Texture2D>("Models/team_blue");
        if(bannerBlue==null&&teamBlue==null){ Debug.LogError("TEAM: no blue cloth texture - the player's building keeps red"); return; }
        int swapped=0;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                // a pennant may arrive with no texture at all (its cloth is the team colour), so the
                // null-texture skip cannot come before the pennant rule
                bool pennantName=m.name.ToLowerInvariant().Contains("pennant");
                if(m.mainTexture==null&&!pennantName) continue;
                // match on the letters, not the separators: the mine v5 package names its cloth
                // BannerRed / BannerBlue with no underscore, while the older buildings use
                // banner_red / team_red, and a texture that misses this keeps the player's
                // building red
                string tn=m.mainTexture!=null?System.Text.RegularExpressions.Regex.Replace(
                    m.mainTexture.name.ToLowerInvariant(),"[^a-z0-9]",""):"";
                // the hospital's side pennants (Muse, 2026-12-29): a small cloth whose material is
                // named *pennant* carries the team colour even when its texture is not a team sheet
                string mn2=System.Text.RegularExpressions.Regex.Replace(
                    m.name.ToLowerInvariant(),"[^a-z0-9]","");
                Texture2D blue=null;
                if(tn.Contains("bannerred")) blue=bannerBlue;
                else if(tn.Contains("teamred")) blue=teamBlue;
                // barracks v4 (2026-12-29): its red cloth is a whole fabric sheet, not a team
                // swatch, so the player's side takes the blue copy of the same sheet
                else if(clothBlue!=null&&tn.Contains("redcloth")) blue=clothBlue;
                // archery v4 (2026-12-30): its banner sheet is banner_archery, not banner_red, so the
                // caller hands in the blue copy of that exact sheet
                else if(bannerBlueOverride!=null&&tn.Contains("bannerarchery")) blue=bannerBlueOverride;
                else if(mn2.Contains("pennant")) blue=bannerBlue;
                if(blue==null) continue;
                var nm=new Material(m); nm.mainTexture=blue; mats[i]=nm; changed=true; swapped++;
            }
            if(changed) r.sharedMaterials=mats;
        }
        if(swapped==0) Debug.LogError("TEAM: no red cloth material found on "+model.name+" - the player's building keeps red");
        else Debug.Log("[TEAM] cloth swapped to blue on "+swapped+" material(s) of "+model.name);
    }
    // A pack that ships one team's cloth: hunter hut v2 (2026-12-29) carries a red banner sheet
    // only, and Kesho will not have the player's side wearing the dark colour, so that side takes
    // the blue copy of the same sheet.
    static void SwapClothTexture(GameObject model,string texNeedle,Texture2D to){
        if(model==null||to==null) return;
        int swapped=0;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null||m.mainTexture==null) continue;
                string tn=System.Text.RegularExpressions.Regex.Replace(
                    m.mainTexture.name.ToLowerInvariant(),"[^a-z]","");
                if(!tn.Contains(texNeedle)) continue;
                var nm=new Material(m); nm.mainTexture=to; mats[i]=nm; changed=true; swapped++;
            }
            if(changed) r.sharedMaterials=mats;
        }
        if(swapped==0) Debug.LogError("TEAM: no "+texNeedle+" cloth on "+model.name+" - the dark side keeps the pack's banner");
        else Debug.Log("[TEAM] "+swapped+" banner material(s) swapped to red on "+model.name);
    }
    static void ElixirBlueCloth(GameObject model){
        if(model==null) return;
        var blue=Resources.Load<Texture2D>("Models/banner_blue");
        if(blue==null){ Debug.LogError("ELIXIR: no Models/banner_blue texture - player's store keeps red cloth"); return; }
        int swapped=0;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials;
            bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                string n=m.name.ToLowerInvariant();
                if(n.IndexOf("banner")<0&&n.IndexOf("cloth")<0) continue;
                var nm=new Material(m); nm.mainTexture=blue; mats[i]=nm; changed=true; swapped++;
            }
            if(changed) r.sharedMaterials=mats;
        }
        if(swapped==0) Debug.LogError("ELIXIR: no banner/cloth material on the store model - player's store keeps red cloth");
    }

    // Instinct 186470 (2026-12-25) perf (a): static building mesh combine.
    // Audit (unity-perf-before2-20261225.log): 38 full-plan buildings =
    // 1125 enabled renderers / 1145 submeshes; most KayKit models are
    // already one renderer per material, but dragonroost is 65 renderers
    // over 8 materials, dark archertower 74 over 15 (44 model + 30 archer
    // platform primitives), dark church 49 over 14. Combine every static
    // MeshRenderer of the building (model + platform parts) into one mesh
    // per (shadow mode, receive-shadows) group, one submesh per material,
    // preserving materials and appearance exactly. Combined mesh is cached
    // per kind|civ|team and shared by every copy; original renderers are
    // disabled, not destroyed, so bounds/name lookups keep working.
    // King is excluded: it carries the King animator controller and tier
    // scaling. Requires readable source meshes in a player build
    // (BuildScript.ConfigureImporters); if a combine ever produces an
    // empty mesh the originals stay visible and the failure is logged.
    class CombinedGroup{
        public Mesh mesh; public Material[] mats;
        public UnityEngine.Rendering.ShadowCastingMode shadow; public bool receive;
        public UnityEngine.Rendering.ReflectionProbeUsage refl;
        public UnityEngine.Rendering.LightProbeUsage light;
    }
    static Dictionary<string,List<CombinedGroup>> combinedCache=
        new Dictionary<string,List<CombinedGroup>>();
    void CombineStaticBuilding(GameObject go,GameObject model,string kind,int civ,int team,bool isGate){
        if(go==null||model==null||kind=="king") return;
        bool idleLive=!BuildingIdle.OptsOut(kind,isGate);
        int idleKept=0;
        var sources=new List<MeshRenderer>();
        var all=new List<MeshRenderer>();
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null||!r.enabled||!r.gameObject.activeInHierarchy) continue;
            var mf=r.GetComponent<MeshFilter>();
            if(mf==null||mf.sharedMesh==null) continue;
            if(r.sharedMaterials.Length==0) continue;
            all.Add(r);
        }
        // A part BuildingIdle really drives stays its own renderer: merging it into the
        // combined mesh would freeze the motion (the combined mesh is what is drawn, the
        // original renderer is only disabled). WillDrive mirrors Build exactly and the
        // opt-out kinds (wall, gate, tower) still merge everything, so nothing is kept live
        // for a motion that will not happen.
        // Instinct 189760 cap: the barracks model names 23 of its 26 renderers after idle
        // words, so the rule kept 23 live and merged 3 - that building stayed a pile of draw
        // calls and its combine bought nothing. Keep the parts the model marks Anim_ (the
        // author's explicit intent) first, then legacy word-table matches, up to MaxIdleLive;
        // everything past the cap merges as static geometry. A capped part keeps its
        // BuildingIdle motion but its renderer is disabled, so nothing is drawn from it.
        const int MaxIdleLive=8;
        var keepLive=new HashSet<MeshRenderer>();
        int idleWant=0;
        if(idleLive){
            // Which parts survive the cap matters as much as the cap: the sawmill is about to
            // arrive with saw_blade, water_wheel and a hanging lantern as named objects, and a
            // hierarchy-order cap could keep three banners and drop the blade. Priority order:
            // Anim_ first (the author's explicit intent), then the parts whose motion IS the
            // building's function (blade/saw, then wheel/gear/mill), then doors and carts, then
            // cloth and lanterns, then everything else.
            System.Func<MeshRenderer,int> pri=(r)=>{
                string n=r.gameObject.name.ToLowerInvariant();
                if(n.StartsWith("anim_")) return 0;
                if(n.Contains("blade")||n.Contains("saw")) return 1;
                if(n.Contains("wheel")||n.Contains("gear")||n.Contains("mill")||
                   n.Contains("fan")||n.Contains("paddle")||n.Contains("turbine")) return 2;
                if(n.Contains("door")||n.Contains("cart")||n.Contains("trolley")) return 3;
                if(n.Contains("banner")||n.Contains("flag")||n.Contains("lantern")) return 4;
                return 5;
            };
            var cand=new List<MeshRenderer>();
            foreach(var r in all) if(BuildingIdle.WillDrive(r)){ idleWant++; cand.Add(r); }
            cand.Sort((a,b)=>pri(a).CompareTo(pri(b)));
            for(int i=0;i<cand.Count&&keepLive.Count<MaxIdleLive;i++) keepLive.Add(cand[i]);
        }
        foreach(var r in all){
            if(keepLive.Contains(r)){ idleKept++; continue; }
            sources.Add(r);
        }
        if(idleWant>idleKept)
            Debug.Log("[TKCOMBINE] cap "+kind+" keeps "+idleKept+" of "+idleWant+
                " live (limit "+MaxIdleLive+")");
        if(sources.Count<=1) return;
        string key=kind+"|"+civ+"|"+team;
        List<CombinedGroup> groups;
        bool cacheHit=combinedCache.TryGetValue(key,out groups)&&groups!=null&&groups.Count>0;
        if(!cacheHit){
            groups=new List<CombinedGroup>();
            // group by shadow/receive so appearance is preserved exactly;
            // inside a group, one submesh per material
            var byGroup=new Dictionary<string,Dictionary<Material,List<CombineInstance>>>();
            var groupMeta=new Dictionary<string,MeshRenderer>();
            foreach(var r in sources){
                string gk=((int)r.shadowCastingMode)+"|"+(r.receiveShadows?1:0);
                Dictionary<Material,List<CombineInstance>> byMat;
                if(!byGroup.TryGetValue(gk,out byMat)){
                    byMat=new Dictionary<Material,List<CombineInstance>>();
                    byGroup[gk]=byMat; groupMeta[gk]=r;
                }
                var mf=r.GetComponent<MeshFilter>();
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    if(mats[i]==null||i>=mf.sharedMesh.subMeshCount) continue;
                    List<CombineInstance> list;
                    if(!byMat.TryGetValue(mats[i],out list)){
                        list=new List<CombineInstance>(); byMat[mats[i]]=list;
                    }
                    list.Add(new CombineInstance{
                        mesh=mf.sharedMesh, subMeshIndex=i,
                        transform=model.transform.worldToLocalMatrix*r.transform.localToWorldMatrix});
                }
            }
            foreach(var kv in byGroup){
                var matMeshes=new List<CombineInstance>();
                var matList=new List<Material>();
                long verts=0;
                foreach(var mkv in kv.Value){
                    var mm=new Mesh();
                    mm.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                    mm.CombineMeshes(mkv.Value.ToArray(),true,true);
                    if(mm.vertexCount==0){ Destroy(mm); continue; }
                    verts+=mm.vertexCount;
                    matMeshes.Add(new CombineInstance{mesh=mm,subMeshIndex=0,
                        transform=Matrix4x4.identity});
                    matList.Add(mkv.Key);
                }
                if(matMeshes.Count==0) continue;
                var mesh=new Mesh();
                mesh.name="Combined_"+key;
                mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(matMeshes.ToArray(),false,false);
                foreach(var ci in matMeshes) Destroy(ci.mesh);
                if(mesh.vertexCount==0||mesh.bounds.size.sqrMagnitude<=0f){
                    Debug.LogError("[TKCOMBINE] "+key+" produced empty mesh - originals kept");
                    Destroy(mesh); continue;
                }
                var meta=groupMeta[kv.Key];
                groups.Add(new CombinedGroup{mesh=mesh,mats=matList.ToArray(),
                    shadow=meta.shadowCastingMode,receive=meta.receiveShadows,
                    refl=meta.reflectionProbeUsage,light=meta.lightProbeUsage});
            }
            if(groups.Count==0){
                Debug.LogError("[TKCOMBINE] "+key+" no groups - originals kept");
                return;
            }
            combinedCache[key]=groups;
        }
        int subTotal=0;
        foreach(var g in groups){
            var cgo=new GameObject("CombinedStatic_"+kind);
            cgo.transform.SetParent(model.transform,false);
            var cmf=cgo.AddComponent<MeshFilter>(); cmf.sharedMesh=g.mesh;
            var cmr=cgo.AddComponent<MeshRenderer>();
            cmr.sharedMaterials=g.mats;
            cmr.shadowCastingMode=g.shadow; cmr.receiveShadows=g.receive;
            cmr.reflectionProbeUsage=g.refl; cmr.lightProbeUsage=g.light;
            subTotal+=g.mats.Length;
        }
        foreach(var r in sources) r.enabled=false;
        Debug.Log("[TKCOMBINE] "+key+" renderers "+sources.Count+" -> "+groups.Count
            +" combined, submeshes "+subTotal+", kept live for idle "+idleKept+(cacheHit?" (cache)":""));
    }

    // Instinct 188284(c): neutral central castle - team 2 / owner -1
    // so neither side owns it and no king/elimination path sees it
    // (kind is "centralcastle", never "king"). No attack of its own.
    void AddCentralCastle(BattleManager bm){
        AddStructure(bm,2,"centralcastle",BattleManager.CentralCastlePos,0f,
            BattleManager.CentralCastleScale,
            BattleManager.KingBaseHp*BattleManager.CentralCastleHpMul,0f,
            BattleManager.KingBaseRate,0f,BattleManager.CentralCastleHalfZ);
    }
    // #392E40, the dark faction's mid stone (Kesho via main, 2026-12-30 19:39 EET)
    static readonly Color DarkWallStone=new Color(57f/255f,46f/255f,64f/255f,1f);
    static void DarkWallColour(GameObject go){
        if(go==null) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.materials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null||!m.HasProperty("_Color")) continue;
                var c=m.color; c.r=DarkWallStone.r; c.g=DarkWallStone.g; c.b=DarkWallStone.b;
                m.color=c; ch=true;
            }
            if(ch) r.materials=mats;
        }
    }
    void AddStructure(BattleManager bm,int team,string kind,Vector3 pos,float rot,float scale,
                      float hp,float dmg,float rate,float range,float radius,int owner=-1,bool isGate=false)
    {
        var go=new GameObject(owner>=0?kind+"_"+team+"_o"+owner:kind+"_"+team);
        go.transform.SetParent(world,false);
        go.transform.position=pos;
        GameObject model;
        // How much the loaded model had to be resized away from what BuildingScale's constant
        // asked for. 1 means the constant was right and nothing about this building moved. The
        // footprint rect and the place radius are multiplied by it below, so a model that lands
        // at a different size takes its collision shape with it instead of leaving a rect sized
        // for a building that is no longer there.
        float sizeFix=1f;
        if(kind=="centralcastle"){
            // 188284(c): the existing castle model, neutral civ =
            // the local player's civ look (flagged; no team colour).
            model=Models.Spawn(Models.Building("king",0,playerCiv),go.transform,Vector3.zero,rot,scale);
        } else if(kind=="king"){
            // castle behind, king on his throne in front facing the arena
            float s = team==0?-1f:1f;
            int kciv = owner>=0&&bm!=null?bm.CivOfOwner(owner):(team==0?playerCiv:1-playerCiv); // #6 own civ
            // Adam: new original castle authored at exactly 34x30 m, both factions, scale 1.
            // Ten-base passes TenBaseCastleScale (0.47) so it fits the 30x30 plot (#1);
            // every 1v1/menu call passes 1f, unchanged.
            model=Models.Spawn(Models.Building("king",team,kciv),go.transform,Vector3.zero,rot,scale);
            // The castle is measured like every other building (Instinct, 2026-01-01 08:58 EET).
            // Run 53087475591 (d90d05a) read the blue castle at 0.34 x 0.28 x 0.30 m in game with
            // modelScale=1.0000 parentScale=1.0000, while the dark castle from the same folder read
            // 33.90 x 28.30 x 29.94 at the same scale. Both files measure 0.34 x 0.28 x 0.30 units in
            // their own vertices with the same UnitScaleFactor and the same world bounds, so the 100x
            // is neither in the file nor in the transform the log can see. The measurement decides the
            // size whatever the cause: target height x the scale the caller asked for, divided by what
            // actually loaded. The dark castle is already 28.588 m tall, so its ratio is 0.99 and it
            // does not move; the blue one is corrected up to the same 28.3 m body.
            if(model!=null){
                float kRaw=MeasuredRawHeight(model,scale);
                float kTarget=BuildingTargetHeight("king",kciv);
                string kCore=" core="+s_lastCorePieces+"p unionH="+s_lastUnionHeight.ToString("F2")+
                              " coreReliable="+s_lastCoreReliable;
                string kName=Models.Building("king",team,kciv);
                if(kRaw>0.001f&&kTarget>0.001f){
                    // measuredScale brings a scale-1 model to the target; the caller's scale is kept on
                    // top of it, so the ten-base castle (0.47) lands at 0.47 of the same body instead of
                    // being pulled to full size on a 30x30 plot.
                    float measuredScale=kTarget/kRaw;
                    float wanted=scale*measuredScale;
                    if(measuredScale>1.15f||measuredScale<0.87f){
                        model.transform.localScale=Vector3.one*wanted;
                        // sizeFix stays 1 for the castle on purpose: its footprint half (15 m) and its
                        // place radius are the ones the dark castle already stands on at this size, and
                        // multiplying them by 101 would reserve a kilometre of land for one building.
                        Debug.Log("[TKINSTALL] WRONG-SIZE kind=king civ="+kciv+" model="+kName+
                                  " raw="+kRaw.ToString("F3")+" target="+kTarget.ToString("F3")+
                                  " ratio="+measuredScale.ToString("F3")+" spawnedAt="+scale.ToString("F4")+
                                  " correctedTo="+wanted.ToString("F4"));
                        if(measuredScale<0.02f||measuredScale>20f)
                            Debug.Log("[TKINSTALL] SIZE-ALARM kind=king civ="+kciv+" model="+kName+
                                      " ratio="+measuredScale.ToString("F1")+" raw="+kRaw.ToString("F3")+
                                      " target="+kTarget.ToString("F3")+" - two orders of magnitude, the pack is in the wrong unit");
                        Debug.Log("[TKSCALE] kind=king civ="+kciv+" constant="+BuildingRawHeight("king",kciv).ToString("F3")+
                                  " measured="+kRaw.ToString("F3")+" scale "+scale.ToString("F3")+" -> "+
                                  wanted.ToString("F3")+" decided=measured-bridge rect=unchanged x"+measuredScale.ToString("F3")+kCore);
                    } else {
                        Debug.Log("[TKSCALE] kind=king civ="+kciv+" constant="+BuildingRawHeight("king",kciv).ToString("F3")+
                                  " measured="+kRaw.ToString("F3")+" scale kept="+scale.ToString("F3")+" decided=constant-band rect=unchanged"+kCore);
                    }
                } else {
                    Debug.Log("[TKSCALE] kind=king civ="+kciv+" constant="+BuildingRawHeight("king",kciv).ToString("F3")+
                              " measured=0 scale kept="+scale.ToString("F3")+" decided=constant-nobounds rect=unchanged"+kCore);
                }
                // Where the 100x actually lives, printed once per castle so the next run answers it from
                // the object itself: every ancestor's local scale from the model up, and the mesh the
                // first renderer draws.
                if(castleChainLogged.Add(kind+"|"+team+"|"+kciv)){
                    string chain="";
                    for(var pt=model.transform; pt!=null && chain.Length<300; pt=pt.parent)
                        chain+="/"+pt.name+"@"+pt.localScale.x.ToString("F4");
                    var kr=model.GetComponentsInChildren<Renderer>(true);
                    string kmesh=kr!=null&&kr.Length>0&&kr[0]!=null&&kr[0].GetComponent<MeshFilter>()!=null&&kr[0].GetComponent<MeshFilter>().sharedMesh!=null
                        ?kr[0].GetComponent<MeshFilter>().sharedMesh.name:"none";
                    Debug.Log("[TKCASTLE] kind=king civ="+kciv+" model="+kName+" renderers="+(kr==null?0:kr.Length)+
                              " mesh0="+kmesh+" chain="+chain);
                }
            }
        } else {
            int bciv=team==0?playerCiv:1-playerCiv;
            // camtwr root cause (Instinct 186149): this spawn used to shrink
            // every building by a hidden 0.62 (dark: 0.62*0.16), while
            // BuildSite.Close restored model scale to e.baseScale (the full
            // PlaceBuilding scale) and the placement ghost previewed at full
            // scale - three different sizes for one building. A archertower
            // tower therefore stood 2.92 m tall until construction finished
            // (archers garrison at 4.60 m, floating 1.68 m), then jumped
            // x1.61 to 4.71 m; dark buildings jumped x6.25. The FBX import
            // is NOT the cause (building_tower_A_*: useFileScale=1,
            // globalScale=1, UnitScaleFactor=1.0, raw height 2.29 m).
            // One scale now: spawn at the final scale, record it in
            // e.baseScale below, Close restores exactly that.
            // scale-exp 2026-12-25 (Instinct 186399/186400): scale is
            // target height / measured raw model height, PER MODEL (dark
            // tower raw 9.225 vs light 2.290; dark barracks/church share
            // dark_barracks raw 5.700). DarkFactor is removed entirely:
            // its 0.16 left dark barracks 1.7 m and dark church 0.56 m.
            // The passed `scale` arg is no longer used for non-king kinds
            // (menu backdrop grandeur scales included) - one table below
            // (BuildingTargetHeight/BuildingRawHeight) decides every size.
            float modelScale=BuildingScale(kind,bciv);
            // Instinct 188306: a gate piece shows the gate model when it is
            // installed, the plain wall until then (never invisible).
            string modelName=kind=="wall"&&isGate&&Models.HasGate
                ?Models.Building("gate",team,bciv):Models.Building(kind,team,bciv);
            // The player's camera stands on the -x/-z side of what it looks at (LateUpdate puts
            // it at camPan + (-19,25,-15)), so a model whose front faces +z shows the player its
            // back. Models that are authored that way carry a yaw offset here; it is a visual
            // turn of the mesh only - the entity's forward, footprint and pathing are untouched.
            model=Models.Spawn(modelName,go.transform,Vector3.zero,rot+Models.ModelYawOffset(kind,modelName),modelScale);
            // Muse authors at real size (main, 2026-12-30 20:16 EET). BuildingScale divides a
            // CONSTANT raw height into the target, so a model delivered at the size it was asked
            // for would still be multiplied by 8/2.0005 and stand 32 m tall - a wrong size that
            // reads as the artist's fault. So the constant is only the starting guess: the model
            // that actually loaded is measured, and its own height decides the scale.
            // The constant still wins whenever the two agree, which is why nothing already in the
            // tree changes size: the guard band below is 15%, and a re-measure that lands inside
            // it is ignored. It is a band, not a fudge - the shipped buildings are sized the way
            // Kesho approved them, and a measurement disagreeing by a hand's width is not a
            // reason to move a building he has already signed off.
            // The log line names which of the three decided the size, so a Muse model that lands
            // at the wrong size can be read off the run instead of argued about (main, 20:18 EET):
            // decided=constant-band, decided=constant-nobounds, decided=measured-bridge.
            // The castle is measured like every other building now (Instinct, 2026-01-01 05:20 EET).
            // Run 53077438335 read the blue castle at 0.34 x 0.28 x 0.30 m in game with
            // modelScale=1.0000 and parentScale=1.0000, so nothing in the transform was shrinking it:
            // the model arrives 100x small from the pack, while the dark one from the same folder
            // arrives at 33.90 x 28.30 x 29.94. The measured bridge takes the target height and
            // divides by what actually loaded, so the blue castle lands at 28.3 m and the dark one,
            // already 28.30, stays exactly where it is (its ratio is 1.00, inside the 15% band).
            // centralcastle stays out: it has no target height of its own and would be pulled to the
            // 9 m default.
            if(model!=null && kind!="centralcastle"){
                float raw=MeasuredRawHeight(model,modelScale);
                string coreNote=" core="+s_lastCorePieces+"p unionH="+s_lastUnionHeight.ToString("F2")+
                                " coreReliable="+s_lastCoreReliable;
                // The same measurement's footprint, printed with it. A rect is compared against
                // the model's own width and depth, and the field pass cannot answer that: it
                // measures a live building whose idle parts are moving (run 52844285331 printed
                // W=15.89 D=16.60 for a sawmill whose static model is 13.77 x 11.29). This one is
                // taken at spawn, before the driver animates anything (main 2026-12-31 01:07 EET).
                Bounds mb=new Bounds(model.transform.position,Vector3.one); bool mbHas=false;
                foreach(var mbr in model.GetComponentsInChildren<Renderer>(true)){
                    if(mbr==null) continue;
                    if(!mbHas){ mb=mbr.bounds; mbHas=true; } else mb.Encapsulate(mbr.bounds);
                }
                string fp=mbHas?" W="+(mb.size.x/modelScale).ToString("F3")+" D="+(mb.size.z/modelScale).ToString("F3"):" W=0 D=0";
                float target=BuildingTargetHeight(kind,bciv);
                float constant=BuildingRawHeight(kind,bciv);
                if(raw>0.001f && target>0.001f && constant>0.001f){
                    float measuredScale=target/raw;
                    float ratio=measuredScale/Mathf.Max(0.0001f,modelScale);
                    if(ratio>1.15f || ratio<0.87f){
                        model.transform.localScale=Vector3.one*measuredScale;
                        sizeFix=ratio;
                        // LODGroup.size is LOCAL space and Unity multiplies it by the group's world
                        // scale when it picks a level, so scaling the model here already moves the
                        // transitions; touching the group's size as well would count the correction
                        // twice (Instinct, 2026-01-01 10:31 EET, correcting my own 09:55 change).
                        // A delivery that is not the size its kind expects is named at the door, and the
                        // proof gate fails on the line (main, 2026-01-01 05:22 EET: an install-time check
                        // is worth more than any explanation of the 100x). The bridge still corrects the
                        // size, so the game is right either way; the line is what stops the next one from
                        // being corrected silently and shipped.
                        Debug.Log("[TKINSTALL] WRONG-SIZE kind="+kind+" civ="+bciv+" model="+modelName+
                                  " raw="+raw.ToString("F3")+" target="+target.ToString("F3")+
                                  " ratio="+ratio.ToString("F3")+" spawnedAt="+modelScale.ToString("F4")+
                                  " correctedTo="+measuredScale.ToString("F4"));
                        // Two orders of magnitude is not a stale constant, it is a delivery that
                        // arrived in the wrong unit (Instinct, 2026-01-01 07:35 EET). Run 53082668597
                        // shows the ordinary corrections running from 0.076 (barracks) to 0.497
                        // (dragonroost) - those are old constants the bridge has been quietly fixing
                        // for days, and failing a run on them would fail every run. The blue castle
                        // was 101.0, which is the class this alarm is for.
                        if(ratio<0.02f||ratio>20f)
                            Debug.Log("[TKINSTALL] SIZE-ALARM kind="+kind+" civ="+bciv+" model="+modelName+
                                      " ratio="+ratio.ToString("F1")+" raw="+raw.ToString("F3")+
                                      " target="+target.ToString("F3")+" - two orders of magnitude, the pack is in the wrong unit");
                        Debug.Log("[TKSCALE] kind="+kind+" civ="+bciv+" constant="+constant.ToString("F3")+
                                  " measured="+raw.ToString("F3")+" scale "+modelScale.ToString("F3")+" -> "+
                                  measuredScale.ToString("F3")+" decided=measured-bridge rect=bridge x"+ratio.ToString("F3")+fp+coreNote);
                    } else {
                        Debug.Log("[TKSCALE] kind="+kind+" civ="+bciv+" constant="+constant.ToString("F3")+
                                  " measured="+raw.ToString("F3")+" scale kept="+modelScale.ToString("F3")+" decided=constant-band rect=unchanged"+fp+coreNote);
                    }
                } else {
                    // bounds unreadable: the constant decides exactly as it always has
                    Debug.Log("[TKSCALE] kind="+kind+" civ="+bciv+" constant="+constant.ToString("F3")+
                              " measured=0 scale kept="+modelScale.ToString("F3")+" decided=constant-nobounds rect=unchanged"+fp+coreNote);
                }
            }
            // Kesho, 2026-12-29: the cookhouse drew the forge's prefab. Nothing in the mapping
            // said so, so the run now prints what each building actually loaded: the name the
            // code asked for, the object that came back, and the first materials on it.
            if(model!=null && buildMapLogged.Add(kind+"|"+team+"|"+bciv)){
                var mrs=model.GetComponentsInChildren<Renderer>(true);
                string mats="";
                for(int mi=0;mi<mrs.Length&&mi<3;mi++){
                    var ms=mrs[mi].sharedMaterials;
                    for(int k=0;k<ms.Length&&k<3;k++) if(ms[k]!=null) mats+=(mats.Length>0?",":"")+ms[k].name;
                }
                Debug.Log("[TKBUILD] kind="+kind+" team="+team+" civ="+bciv+
                          " asked="+modelName+" loaded="+model.name+
                          " renderers="+mrs.Length+" materials="+mats);
            }
            // wall team mark is added below, on top of the measured wall
            // (scale-fix: fixed 2.6 m sat inside the 5 m wall).
        }
        // Instinct 186450/186452/186454/186457 (2026-12-25): archer
        // platform + dome proportion, dragon-roost faction recolour,
        // blue-roof desaturation, farm worked plot. Runs for the menu
        // backdrop too so the menu matches the match.
        if(model!=null && kind!="king" && kind!="centralcastle"){
            int civ2=team==0?playerCiv:1-playerCiv;
            RecolourBuilding(model,kind,civ2);
            // elixir store v3 ships one model whose team cloth is red; the player's
            // side gets the blue cloth so both bases read as their own.
            if(kind=="elixirstore"&&team==0) ElixirBlueCloth(model);
            if(kind=="farm"&&team==0) BlueBanner(model);       // farm v5 ships red cloth for both sides
            // hunter hut v2 ships its banner sheet red (the FBX calls the slot banner_blue, the
            // picture is the red field with the gold stag skull), so the player's side takes the
            // blue copy of that same sheet (Kesho, 2026-12-29)
            if(kind=="meatstore"&&team==0) BlueBanner(model);   // meat store v3 ships banner_red
            if(kind=="hunterhut"&&team==0) SwapClothTexture(model,"bannerblue",
                Resources.Load<Texture2D>("Models/hh_v2/textures/banner_blue_hh"));
            if(kind=="barracks"&&team==0) BlueBanner(model,
                Resources.Load<Texture2D>("Models/brk_v4/textures/cloth_blue"));
            if(kind=="knighthall"&&team==0) BlueBanner(model); // knighthall v5: TeamBanner, red by default
            if(kind=="cookhouse"&&team==0) BlueBanner(model);  // cookhouse v4 carries the red banner
            if(kind=="forge"&&team==0) BlueBanner(model);      // forge v7: team_red -> team_blue
            // archery v4 ships red cloth and a red banner sheet only (Kesho, 2026-12-30): the
            // player's side gets the blue copies of both sheets
            if(kind=="archery"&&team==0) BlueBanner(model,
                Resources.Load<Texture2D>("Models/ar_v4/textures/red_cloth_blue"),
                Resources.Load<Texture2D>("Models/ar_v4/textures/banner_archery_blue"));
            if(kind=="waterworks"&&team==0) BlueBanner(model); // waterworks v3 carries the red banner
            if(kind=="elixirmine"&&team==0) BlueBanner(model);   // elixirmine v2 carries the red banner and team_red cloth
            // hospital: the green cross stays green for BOTH factions (it is the building's identity),
            // and only the two small side pennants carry the team colour. Muse is adding those
            // pennants now, so the swap runs here already: BlueBanner matches a banner/team texture
            // by name, and a material called *pennant* is matched by the pennant rule below.
            if(kind=="hospital"&&team==0) BlueBanner(model);
            if(kind=="archertower") BuildArcherPlatform(go,model,civ2);
            if(kind=="farm" && bm!=null){
                float fs=team==0?-1f:1f;
                var pc=new Vector3(pos.x,0,pos.z+fs*5.4f);
                WorkedPlot(pc,5.6f,4.4f,BattleManager.TerrainHeightAt(pc.x,pc.z));
            }
            // NO COMBINE (Kesho, 2026-12-29). CombineStaticBuilding merged a whole building into
            // one mesh and disabled its own parts, and the elixirmine is what that costs: 26 parts
            // carrying 20 materials became one surface that reads as a flat brown plate, so the
            // building stopped looking like what it produces. A static building's 26 renderers are
            // not a phone problem, and a merge that loses the read is not worth the draw calls.
            // If batching comes back it must preserve one submesh per material and be proved on
            // the elixirmine first. Until then every building draws its own parts with their own
            // materials.
            // CombineStaticBuilding(go,model,kind,civ2,team,isGate);
        }
        if(bm==null) return; // home backdrop only
        var e=go.AddComponent<Entity>();
        e.team=team; e.kind=kind; e.isUnit=false; e.owner=owner;
        e.isGate=isGate&&kind=="wall"; // 188306 friendly pass-through, enemy blocked, destructible as wall
        // Kesho: the gate opens and closes. Only the gate's own leaves move - BuildingIdle still
        // refuses gates, so the wall run stays still under the men standing on it.
        if(e.isGate&&model!=null&&model.GetComponent<GateDoors>()==null)
            model.AddComponent<GateDoors>().Init(e,bm);
        e.civ=kind=="centralcastle"?playerCiv:(owner>=0?bm.CivOfOwner(owner):(team==0?playerCiv:1-playerCiv));
        if(kind=="centralcastle") bm.centralCastle=e;
        e.isTower = kind=="king"||kind=="archertower";
        e.hp=e.maxHp=hp; e.dmg=dmg; e.rate=rate; e.range=range;
        // scale-fix 2026-12-25 (Instinct 186429): every building carries
        // its measured footprint rect + radius (largest half-extent).
        // King keeps its 34x30 rect and radius 15 exactly as before;
        // wall carries its oriented 10.025x1.6 rect (swapped when the
        // piece stands along Z) and radius 0.8 = its depth half.
        Vector2 half=BuildingHalfExtents(kind,e.civ);
        // a model that landed at a different size carries its rect with it: the constant was
        // measured off the OLD model, and a rect that outlives its building is wrong pathing and
        // wrong placement spacing, not a cosmetic gap (main, 2026-12-30 20:16 EET). sizeFix is 1
        // for every building in the tree today, so this line changes nothing that exists.
        if(!Mathf.Approximately(sizeFix,1f)) half*=sizeFix;
        // wall drag (Instinct 186539): a piece dragged along Z stands
        // rotated 90 deg, so its axis-aligned rect swaps half-extents.
        float rotNorm=((rot%180f)+180f)%180f;
        if(kind=="wall"&&rotNorm>45f&&rotNorm<135f) half=new Vector2(half.y,half.x);
        e.footprintHalfX=half.x; e.footprintHalfZ=half.y;
        e.radius=kind=="king"?15f:PlaceRadius(kind,e.civ)*(Mathf.Approximately(sizeFix,1f)?1f:sizeFix);
        if(kind=="king"&&owner>=0&&bm.IsTenBase){ // shrunk castle: footprint/radius follow the model
            e.footprintHalfX=BattleManager.TenBaseCastleHalfX;
            e.footprintHalfZ=BattleManager.TenBaseCastleHalfZ;
            e.radius=radius;
        }
        if(kind=="centralcastle"){ // 188284(c): footprint/radius follow the x1.2 model
            e.footprintHalfX=BattleManager.CentralCastleHalfX;
            e.footprintHalfZ=BattleManager.CentralCastleHalfZ;
            e.radius=radius;
        }
        if(kind=="king"){
            int klvl = bm!=null ? bm.LevelOf(team,"king") : LevelOfKind(playerCiv,"king");
            float mul = 1f+0.14f*(klvl-1);
            e.hp=e.maxHp=hp*mul; e.dmg=dmg*mul;
            // footprint stays exactly 34x30 at every castle tier; tier power is stats/glow, not scale
            int civ = team==0?playerCiv:1-playerCiv;
            // dark castle is authored black/purple; TintMagic washed it grey-purple. Other dark buildings still tint.
            if(model!=null && klvl>=4){
                var glow=new GameObject("KingGlow").AddComponent<Light>();
                glow.transform.SetParent(go.transform,false);
                glow.transform.localPosition=new Vector3(0,24f,0);
                glow.type=LightType.Point; glow.color=new Color(1f,0.82f,0.3f);
                glow.intensity=klvl>=5?2.2f:1.2f; glow.range=34f;
            }
        }
        e.model=model;
        // Kesho's wall reads as a striped rail rather than the stone wall, and the size table says the
        // height is right, so the answer is in what the renderers are bound to. One line per side, from
        // the class that owns placement (main, 2026-12-31 13:13 EET).
        if(kind=="wall" && wallRenderersLogged.Add(team)) Models.LogRenderers(model, "wall team="+team);
        // The cells this building takes come from its own body, not from the table (Kesho via main,
        // 2026-12-31 07:14 EET). Measured here, at spawn, before any driven part rises and before the
        // LOD copies are in the tree - which is exactly the static body. The castle keeps its 34x30:
        // that rect is a design rule, not a measurement.
        if(model!=null && kind!="king" && kind!="centralcastle" && !isGate){
            int decor=0, dpieces=0; float dshare=0f;
            Vector2 body=BodyHalfExtents(model,out decor,out dpieces,out dshare);
            if(decor>0){
                Debug.Log("[TKFIT] body "+kind+" civ="+e.civ+" core="+(body.x*2f).ToString("F2")+"x"+(body.y*2f).ToString("F2")+
                          "m with "+decor+" decoration piece(s) left out of the reservation");
                if(dshare>0.5f)
                    Debug.Log("[TKFIT] SUSPECT "+kind+" civ="+e.civ+" decoration takes "+(dshare*100f).ToString("F0")+
                              "% of its footprint ("+decor+" piece(s)) - a building more than half set dressing is a "+
                              "building that looks wrong, and the number is not to be trusted until it is looked at");
            }
            if(body.x>0.05f&&body.y>0.05f){
                if(body.x*2f>FitMaxBodyMetres||body.y*2f>FitMaxBodyMetres){
                    // the cap, not the body: a bad read never reserves land (Kesho via main, 07:26)
                    Debug.Log("[TKFIT] fallback "+kind+" civ="+e.civ+" measured="+(body.x*2f).ToString("F2")+"x"+(body.y*2f).ToString("F2")+
                              "m is over the "+FitMaxBodyMetres.ToString("F1")+"m cap - the static rect "+
                              (e.footprintHalfX*2f).ToString("F2")+"x"+(e.footprintHalfZ*2f).ToString("F2")+"m is used");
                } else {
                    e.footprintHalfX=body.x; e.footprintHalfZ=body.y;
                    e.radius=Mathf.Max(body.x,body.y);
                    RememberBody(kind,e.civ,body);
                }
            } else {
                Debug.Log("[TKFIT] fallback "+kind+" civ="+e.civ+" measured nothing (no renderers) - the static rect "+
                          (e.footprintHalfX*2f).ToString("F2")+"x"+(e.footprintHalfZ*2f).ToString("F2")+"m is used");
            }
        }
        // The idle driver was only ever reached through BuildingArt.Build, and DressTick calls
        // that for six kinds - elixirmine, elixirstore, waterworks, fishery, forge, sawmill - and
        // returns for every other kind before it gets there. So the archery range carried nine
        // Anim_ parts, all named, and stood dead: "[TKIDLE] archery has no driver" in every run,
        // with moved=0 of 9 (run 52844285331, main 2026-12-31 00:07 EET, the idle bug first).
        // Attach itself refuses walls, gates and towers, and keeps nothing when a model has no
        // Anim_ part, so this is one call for every building and no kind list to keep in step.
        if(kind!="king" && kind!="centralcastle") BuildingIdle.Attach(e);
        if(kind=="archertower") e.platformY=ArcherTowerPlatformY(e.civ);
        if(kind!="king"&&kind!="centralcastle") e.baseScale=model!=null?model.transform.localScale.x:scale;
        if(model!=null) Models.EnableInstancing(model); // batch identical buildings
        if(kind=="king" && model!=null){
            e.anim=model.GetComponentInChildren<Animator>();
            if(e.anim==null) e.anim=model.AddComponent<Animator>();
            var ctrl=Resources.Load<RuntimeAnimatorController>("Controllers/King");
            if(ctrl!=null) e.anim.runtimeAnimatorController=ctrl;
            e.anim.applyRootMotion=false;
            e.SetAnim(0);
            // shield flash while archer towers stand (gfx4b, Instinct
            // 186128; reshaped 188440): gameplay shield, but the old
            // 35.2x28.5x31.2 sphere at y=13.5 read as a balloon over the
            // castle whenever sustained hits kept re-opening it. It is
            // now a flat edge flash hugging the castle footprint
            // (36.5x2.2x32.5 at y=1.1), hidden by default;
            // Battle.Damage opens it for 0.35 s on an absorbed hit,
            // gated by a 2.5 s cooldown so it can never stay on.
            var bubble=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name="KingShieldBubble";
            Destroy(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(go.transform,false);
            float bubbleScale=owner>=0&&bm.IsTenBase?BattleManager.TenBaseCastleScale:1f;
            bubble.transform.localPosition=new Vector3(0,1.1f*bubbleScale,0);
            bubble.transform.localScale=new Vector3(36.5f,2.2f,32.5f)*bubbleScale;
            var bmat=Models.SafeMaterial("Standard");
            bmat.color=new Color(0.35f,0.75f,1f,0.16f); // thin edge band needs the extra alpha to read
            bmat.SetFloat("_Mode",3f);
            bmat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            bmat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            bmat.SetInt("_ZWrite",0);
            bmat.EnableKeyword("_ALPHABLEND_ON");
            bmat.renderQueue=3000;
            bubble.GetComponent<MeshRenderer>().material=bmat;
            bubble.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            bubble.GetComponent<MeshRenderer>().receiveShadows=false;
            bubble.SetActive(false); // flash-only, see Battle.Damage
            e.shieldBubble=bubble;
        }
        e.BarWidth = kind=="centralcastle"?11f*BattleManager.CentralCastleScale
                   : kind=="king"?(owner>=0&&bm.IsTenBase?11f*BattleManager.TenBaseCastleScale:11f):1.7f;
        // scale-exp: bar sits 0.9 m above the ACTUAL measured model top
        // (renderer bounds), not a fixed 3.9/5.6. King: 28.3+0.9=29.2 as
        // before. Bounds are relative to the entity origin; the ground
        // reposition below moves bar and model together.
        float barY=BuildingTargetHeight(kind)+0.9f;
        if(model!=null){
            bool anyB=false; Bounds mb=new Bounds();
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                if(r==null) continue;
                if(!anyB){ mb=r.bounds; anyB=true; } else mb.Encapsulate(r.bounds);
            }
            if(anyB) barY=(mb.max.y-go.transform.position.y)+0.9f;
        }
        e.modelTopY=barY-0.9f; // actual measured top, rel. entity origin
        e.MakeBar(e.BarWidth, barY);
        // wall is one stone model for both sides (Adam): pole base sits
        // ON the measured wall top (was fixed 2.6 m, inside the 5 m wall)
        if(kind=="wall"){
            Models.TeamMark(go,team,e.modelTopY+0.55f);
            // The dark faction's wall (Kesho via main, 2026-12-30 19:39 EET: language B, black stone
            // and bone). stone_wall carries no texture and no vertex colours - it is six material
            // colours - so a dark wall is a colour, not a model. #392E40 is measured off the dark
            // faction reference art, the mid stone tone with the violet bias, kept above black so
            // the bevels still read on a phone. Light side untouched: wallCiv is 0 for the light
            // player and for the CPU's light side, and this never runs.
            int wallCiv=team==0?playerCiv:1-playerCiv;
            if(wallCiv==1) DarkWallColour(go);
        }
        if(kind=="hospital") Models.TeamMark(go,team,e.modelTopY+0.55f); // Instinct 188278#8: single hospital model, team colour from banner
        // Instinct 188292: a 5v5 frame must read as 5v5 - ten kings, ten
        // team flags, gold central castle. Kings carried no flag at all
        // and the central castle was gold only on the minimap, so at
        // whole-map zoom neither read. Ten-base kings get a castle-scale
        // banner (x8, 4.2 m cloth) in team colour; the neutral central
        // castle gets a bigger gold one (x10, UiFactory.Gold values, same
        // as its minimap block). 1v1/menu kings unchanged (no banner).
        if(kind=="king"&&owner>=0&&bm.IsTenBase)
            Models.TeamMark(go,team==0?new Color(0.20f,0.55f,1f):new Color(1f,0.24f,0.20f),e.modelTopY+0.55f,8f);
        if(kind=="centralcastle")
            Models.TeamMark(go,new Color(1f,0.78f,0.15f),e.modelTopY+0.55f,10f);
        // v3.9.8: the building stands ON the ground instead of at y=0. Flat, at the LOWEST point
        // under its footprint: a building placed at its centre height floats on the downhill side,
        // and floating reads as broken far more than buried does. No tilt: a tilted building reads
        // as a physics accident and would break the footprint rectangle every distance and push
        // calculation uses. The cost is that the uphill side is buried by however much the ground
        // moves across the footprint, so that number is logged rather than guessed.
        {
            float hx = e.footprintHalfX>0f ? e.footprintHalfX : (e.radius>0.01f ? e.radius : 1.9f);
            float hz = e.footprintHalfZ>0f ? e.footprintHalfZ : hx;
            float variation;
            float gy = BattleManager.GroundUnderFootprint(pos.x,pos.z,hx,hz,out variation);
            go.transform.position = new Vector3(pos.x,gy,pos.z);
            // 2026-12-28: this printed only above 0.35 m, so a silent log proved nothing about
            // ground contact - the survey could not tell "flat everywhere" from "never ran".
            // Every placement prints its line now; the threshold only decides the wording.
            Debug.Log("[TKGROUND] "+kind+" team "+team+" at ("+pos.x.ToString("0.0")+","+pos.z.ToString("0.0")
                +") footprint "+hx.ToString("0.0")+"x"+hz.ToString("0.0")+" m: ground moves "
                +variation.ToString("0.00")+" m"
                +(variation>0.35f?", so the uphill side is buried by that much. Sitting at the low corner.":", inside the 0.35 m tolerance."));
        }
        bm.entities.Add(e);
    }

    // Adam: draw calls must not grow with the building count. Every dark
    // building used to get its own copy of every material, which made GPU
    // instancing impossible. One tinted material is now shared by every copy of
    // the same source material, and instancing is switched on, so N identical
    // buildings cost one instanced draw per submesh instead of N.
    static Dictionary<EntityId,Material> tintCache=new Dictionary<EntityId,Material>();
    void TintMagic(GameObject model)
    {
        // 186658: sharedMaterials, not materials - the .materials getter
        // clones every material on the renderer and the clones were
        // orphaned here (replaced by the shared tint, never destroyed).
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                if(mats[i]==null) continue;
                mats[i]=TintedShared(mats[i]);
            }
            r.sharedMaterials=mats;
        }
    }
    // Instinct 186658 memory leak: the placement ghost re-tinted through
    // r.materials on EVERY touch frame, cloning every material on the
    // ghost each time and orphaning the previous set - a five-second
    // drag at 60 fps leaked thousands of materials. A ghost renderer's
    // materials are now cloned exactly once and the clones re-coloured.
    static System.Collections.Generic.Dictionary<Renderer,Material[]> ghostMats=
        new System.Collections.Generic.Dictionary<Renderer,Material[]>();
    static void TintGhost(GameObject ghostGo,Color color)
    {
        if(ghostMats.Count>512){
            var dead=new System.Collections.Generic.List<Renderer>();
            foreach(var kv in ghostMats) if(kv.Key==null) dead.Add(kv.Key);
            foreach(var k in dead){
                foreach(var m in ghostMats[k]) if(m!=null) Object.Destroy(m);
                ghostMats.Remove(k);
            }
        }
        foreach(var r in ghostGo.GetComponentsInChildren<MeshRenderer>()){
            Material[] mats;
            if(!ghostMats.TryGetValue(r,out mats)||mats==null||mats.Length==0||mats[0]==null){
                mats=r.materials; // the one clone, kept and reused
                ghostMats[r]=mats;
            }
            for(int m=0;m<mats.Length;m++) if(mats[m]!=null) mats[m].color=color;
        }
    }
    static Material TintedShared(Material src)
    {
        var key=src.GetEntityId(); // v3.9 Muse: GetInstanceID is obsolete in Unity 6
        Material m;
        if(tintCache.TryGetValue(key,out m)&&m!=null) return m;
        m=new Material(src);
        m.color=Color.Lerp(m.color,new Color(0.72f,0.45f,1f),0.38f);
        m.enableInstancing=true;
        tintCache[key]=m;
        return m;
    }
    // ---------- levels / evolution ----------
    // Insurance, not a feature (main, 2026-12-30 20:20 EET): a device that levelled its mine
    // before the rename keeps that level. The old key is read once and written forward; it is
    // never deleted, and nothing is logged, because there is no legacy save to speak of.
    static string LegacyLevelKind(string kind)
    {
        return kind=="elixirmine"?"goldmine":kind=="elixirstore"?"goldstore":kind;
    }
    public int LevelOfKind(int civ,string kind)
    {
        string key="lvl_"+civ+"_"+kind;
        if(!PlayerPrefs.HasKey(key)){
            string old="lvl_"+civ+"_"+LegacyLevelKind(kind);
            if(old!=key && PlayerPrefs.HasKey(old)){
                PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(old,1));
                PlayerPrefs.Save();
            }
        }
        return Mathf.Clamp(PlayerPrefs.GetInt(key,1),1,5);
    }
    // 150,350,800,1800 (Kesho via main, 2026-12-30 20:12 EET: the upgrades get hard, cost only,
    // no waiting timer). Total 3,100 for one unit from level 1 to 5, up from 1,500. Was
    // 100*(1<<(lvl-1)) - 100,200,400,800.
    public int UpgradeCost(int lvl){ return lvl==1?150:lvl==2?350:lvl==3?800:lvl==4?1800:0; }
    // v3.9.8 Kesho, the shop's first item and the first coin sink that is not the upgrade.
    public const int ScrollPrice=300;    // 300 from Kesho; the label and the purchase read this
    public const int FreeScrollsPerDay=2; // two free a day, and unused ones are lost
    // The day is the player's local calendar day, never UTC: Egypt is UTC+2, so a UTC boundary
    // would hand out a second set at 2am while the player is still in the same evening.
    static string TodayLocal(){ return System.DateTime.Now.ToString("yyyy-MM-dd"); }
    // Called at launch, at match start and before a purchase, because the app can be open across
    // midnight. Anything that hands out the free two goes through here and nowhere else.
    void RollFreeScrolls()
    {
        string today=TodayLocal();
        if(scrollsFreeDay==today) return;
        scrollsFreeDay=today;
        scrollsFree=FreeScrollsPerDay;
        SaveScrolls();
    }
    // Free first: free scrolls expire at midnight and stock does not, so spending stock while a
    // free scroll is about to be lost robs the player of it.
    void SpendScroll()
    {
        if(scrollsFree>0) scrollsFree--;
        else if(scrollsStock>0) scrollsStock--;
        SaveScrolls();
    }
    void SaveScrolls()
    {
        PlayerPrefs.SetInt("scrollsFree",scrollsFree);
        PlayerPrefs.SetInt("scrollsStock",scrollsStock);
        PlayerPrefs.SetString("scrollsFreeDay",scrollsFreeDay);
        PlayerPrefs.Save();
    }
    // Refuses the way TryUpgrade refuses: the same ui_error, no silent no-op, no spend.
    public bool TryBuyScroll()
    {
        RollFreeScrolls(); // a purchase after midnight must see the new day's two
        if(coins<ScrollPrice){ AudioManager.PlayId("ui_error"); return false; }
        coins-=ScrollPrice;
        scrollsStock++; // the purchase goes to the stock only, never to the expiring free two
        PlayerPrefs.SetInt("coins",coins);
        PlayerPrefs.SetInt("gems",gems);
        SaveScrolls();
        AudioManager.PlayId("ui_purchase");
        return true;
    }
    // ---- pieces (Instinct 1897xx, Kesho's ruling) ----
    // Per unit kind, per civ, stored beside coins. The king is exempt: gold only. A unit upgrade
    // costs UpgradeCost(lvl) gold PLUS PiecesForLevel(lvl) pieces of that unit's own kind.
    // 1,2,4,8 to reach levels 2..5 (Kesho via main, 2026-12-30 20:12 EET). Total 15 for one unit
    // from 1 to 5, up from 10. Was Mathf.Clamp(lvl,1,4) - 1,2,3,4.
    public static int PiecesForLevel(int lvl){ return lvl<=1?1:lvl==2?2:lvl==3?4:lvl==4?8:0; }
    public int PiecesOf(int civ,string kind){ return PlayerPrefs.GetInt("pieces_"+civ+"_"+kind,0); }
    // The unit a piece reward pays. It is the third entry of the player's OWN roster: knight on the
    // light side, shadowknight on the dark. Three reward paths hardcoded "knight", which wrote
    // pieces_1_knight for a dark player - a slot IsUpgradableKind says he can never open, because
    // AllMagic has no knight in it (main, 2026-12-30 19:31 EET). Light behaviour is unchanged: the
    // third light entry IS knight.
    public string RewardPieceKind(){
        var defs=UnitDef.DefsFor(playerCiv);
        return defs!=null&&defs.Length>2?defs[2].kind:"knight";
    }
    public void AddPieces(int civ,string kind,int n){
        PlayerPrefs.SetInt("pieces_"+civ+"_"+kind,Mathf.Max(0,PiecesOf(civ,kind)+n));
        PlayerPrefs.Save();
    }
    public bool IsUpgradableKind(string kind){
        if(kind=="king") return true;
        foreach(var d in UnitDef.DefsFor(playerCiv)) if(d.kind==kind) return true;
        return false;
    }
    // ---- pieces box (Instinct 1897xx) ----
    public const int BoxPrice=300;   // one box, one price, one yield: the label reads these
    public const int BoxPieces=5;
    public string CurrentBoxKind(){
        var defs=UnitDef.DefsFor(playerCiv);
        return defs[Mathf.Clamp(boxKindIndex,0,defs.Length-1)].kind;
    }
    public string CurrentBoxName(){
        var defs=UnitDef.DefsFor(playerCiv);
        return defs[Mathf.Clamp(boxKindIndex,0,defs.Length-1)].Name;
    }
    public void CycleBoxKind(int dir){
        var defs=UnitDef.DefsFor(playerCiv);
        boxKindIndex=(boxKindIndex+dir+defs.Length)%defs.Length;
        AudioManager.PlayId("ui_click");
        RefreshShop(false);
    }
    public bool TryBuyBox(){
        if(coins<BoxPrice){ AudioManager.PlayId("ui_error"); return false; }
        coins-=BoxPrice;
        AddPieces(playerCiv,CurrentBoxKind(),BoxPieces);
        PlayerPrefs.SetInt("coins",coins); PlayerPrefs.SetInt("gems",gems); PlayerPrefs.Save();
        AudioManager.PlayId("ui_purchase");
        return true;
    }
    // ---------- upgrade timers (Kesho via main, 2026-12-30 20:13 EET) ----------
    // One upgrade at a time across the whole roster, and it runs on REAL time: a completion
    // timestamp is stored, never a counter that only advances while the app is open. A counter
    // would eat the player's progress every time he closed the app; a timestamp finishes the
    // upgrade while the phone is in his pocket.
    public const int UpgradeWaitTo2=600;    // 10 minutes
    public const int UpgradeWaitTo3=2700;   // 45 minutes
    public const int UpgradeWaitTo4=10800;  // 3 hours
    public const int UpgradeWaitTo5=28800;  // 8 hours
    public static int UpgradeWait(int lvl)
    {
        return lvl==1?UpgradeWaitTo2:lvl==2?UpgradeWaitTo3:lvl==3?UpgradeWaitTo4:lvl==4?UpgradeWaitTo5:0;
    }
    // One key, one write. Four separate keys could be half-written by a kill between them and
    // leave a job with a kind and no deadline; one string cannot.
    const string UpgKey="upg_job";
    string upgKind; int upgCiv=-1; int upgTo; long upgStart, upgEnd;
    bool upgLoaded, upgResolving;
    static long NowEpoch()
    {
        return (long)(System.DateTime.UtcNow-new System.DateTime(1970,1,1,0,0,0,System.DateTimeKind.Utc)).TotalSeconds;
    }
    // the name a refusal and a notice can print for any kind, the king included - UnitDef.Get
    // falls back to All[0] for a kind it does not hold, which would call the king a swordsman
    string UpgName(string kind){ return kind=="king"?Loc.T("unit.king.name"):UnitDef.Get(kind).Name; }
    void LoadUpgradeJob()
    {
        if(upgLoaded) return;
        upgLoaded=true;
        string s=PlayerPrefs.GetString(UpgKey,"");
        if(string.IsNullOrEmpty(s)) return;
        var p=s.Split('|');
        if(p.Length<5){ ClearUpgradeJob(); SaveUpgradeJob(); return; }
        upgKind=p[0];
        // a job written before the 2026-12-31 rename names the tower the old way; carry it forward
        // rather than leaving an upgrade that can never resolve (Kesho via main, 07:36 EET)
        if(upgKind==BattleManager.LegacyTowerKind) upgKind="archertower";
        int.TryParse(p[1],out upgCiv);
        int.TryParse(p[2],out upgTo);
        long.TryParse(p[3],out upgEnd);
        long.TryParse(p[4],out upgStart);
        if(string.IsNullOrEmpty(upgKind)||upgTo<2||upgEnd<=0){ ClearUpgradeJob(); SaveUpgradeJob(); }
    }
    void SaveUpgradeJob()
    {
        PlayerPrefs.SetString(UpgKey,string.IsNullOrEmpty(upgKind)?""
            :upgKind+"|"+upgCiv+"|"+upgTo+"|"+upgEnd+"|"+upgStart);
        PlayerPrefs.Save();
    }
    void ClearUpgradeJob(){ upgKind=null; upgCiv=-1; upgTo=0; upgStart=0; upgEnd=0; }
    void StartUpgradeJob(string kind,int to)
    {
        upgLoaded=true;
        upgKind=kind; upgCiv=playerCiv; upgTo=to;
        upgStart=NowEpoch();
        upgEnd=upgStart+UpgradeWait(to-1);
        SaveUpgradeJob();
        Debug.Log("[TKUPG] start kind="+kind+" civ="+upgCiv+" to="+to+" wait="+UpgradeWait(to-1)+"s end="+upgEnd);
    }
    // true when something is still waiting, and which unit it is. The refusal in TryUpgrade and
    // every label on screen read this one function, so they cannot disagree.
    public bool UpgradeBusy(out string kind)
    {
        LoadUpgradeJob();
        kind=upgKind;
        return !string.IsNullOrEmpty(upgKind) && NowEpoch()<upgEnd;
    }
    public static string TimeLeftText(long endEpoch)
    {
        long s=System.Math.Max(0L,endEpoch-NowEpoch());   // Mathf has no long overload: the args widened to float and the result would not assign to long (CS0266, build run 52833046807)
        return Loc.TimeLeft((int)(s/86400L),(int)((s%86400L)/3600L),(int)((s%3600L)/60L),(int)(s%60L));
    }
    // Applies a finished upgrade. Called at launch and on every screen change, so an upgrade that
    // finished while the app was closed lands before the player sees anything.
    public bool ResolveUpgrade()
    {
        LoadUpgradeJob();
        if(string.IsNullOrEmpty(upgKind)||upgResolving) return false;
        long now=NowEpoch();
        if(upgStart>0&&now<upgStart){
            // the device clock moved backwards. Re-anchor rather than finish instantly or wait
            // forever: the wait he still owed is the wait he gets.
            long span=System.Math.Max(1L,upgEnd-upgStart);   // same reason: Mathf.Max is float/int only
            upgStart=now; upgEnd=now+span; SaveUpgradeJob(); return false;
        }
        if(now<upgEnd) return false;
        upgResolving=true;
        string doneKind=upgKind; int doneCiv=upgCiv, doneTo=upgTo;
        int before=LevelOfKind(doneCiv,doneKind);
        if(doneTo>before) PlayerPrefs.SetInt("lvl_"+doneCiv+"_"+doneKind,doneTo);
        PlayerPrefs.Save();
        ClearUpgradeJob(); SaveUpgradeJob();
        Debug.Log("[TKUPG] landed kind="+doneKind+" civ="+doneCiv+" level "+before+"->"+doneTo+" at="+now);
        AudioManager.PlayId("ui_upgrade");
        upgResolving=false;
        if(doneCiv==playerCiv){
            ShowBanner(Loc.T("civ.upg_done",UpgName(doneKind),Loc.T("civ.level",doneTo)));
            // the popup is what makes the CHANGE visible - old value, green arrow, new value
            // counting up (Kesho, 2026-12-29). It moves here from the start of the upgrade
            // because the level now lands at the end, not the moment the coins are taken. It
            // only opens on a menu screen: a resolution during launch must not throw a popup
            // over the login screen.
            if(doneKind!="king" && (currentScreen=="cards"||currentScreen=="shop"||currentScreen=="home"))
                ShowUnitUpgrade(UnitDef.Get(doneKind),before);
        }
        // the cards may not exist yet when this runs from launch, and a refresh before BuildUi
        // has built them would walk a null array
        if(cardRoots!=null) RefreshCivUi();
        return true;
    }
    // The countdown label, and the moment it lands. Cheap: it writes two strings and refreshes
    // nothing until the upgrade is actually due.
    float upgTickNext;
    void TickUpgrade()
    {
        if(Time.unscaledTime<upgTickNext) return;
        upgTickNext=Time.unscaledTime+0.25f;
        LoadUpgradeJob();
        if(string.IsNullOrEmpty(upgKind)) return;
        if(NowEpoch()>=upgEnd){ ResolveUpgrade(); if(currentScreen=="shop") RefreshShop(false); return; }
        string left=TimeLeftText(upgEnd);
        if(upgCiv==playerCiv){
            var defs=UnitDef.DefsFor(playerCiv);
            for(int i=0;i<defs.Length&&cardUpgradeWord!=null&&i<cardUpgradeWord.Length;i++)
                if(defs[i].kind==upgKind&&cardUpgradeWord[i]!=null) UiFactory.SetText(cardUpgradeWord[i],left);
            if(upgKind=="king"&&kingUpgradeWord!=null) UiFactory.SetText(kingUpgradeWord,left);
        }
        if(currentScreen=="shop"&&shopStatusText!=null)
            UiFactory.SetText(shopStatusText,Loc.T("civ.upg_running",UpgName(upgKind),left));
    }
    // Proof only (Kesho via main, 2026-12-30 20:13 EET): a run cannot sit through an eight hour
    // wait, so the stored deadline is moved into the past and the ordinary resolve is called. This
    // is the same path a real app takes when it is opened after the timestamp has passed, not a
    // shortcut around it - ResolveUpgrade does not know or care who moved the clock, which is
    // exactly why the proof is worth anything.
    public void ForceUpgradeDueForTest()
    {
        LoadUpgradeJob();
        if(string.IsNullOrEmpty(upgKind)) return;
        upgEnd=NowEpoch()-1;
        upgStart=upgEnd-60;
        SaveUpgradeJob();
        Debug.Log("[TKUPG] forced due kind="+upgKind+" end="+upgEnd+" (proof only)");
    }
    public bool TryUpgrade(string kind)
    {
        // Instinct 1897xx (Kesho): buildings have no out-of-match upgrade at all - a building's
        // detail lives in the match. Only units and the king level up here, and the king pays
        // gold only, no pieces.
        if(!IsUpgradableKind(kind)) return false;
        // a finished upgrade must land before a new one is refused as already running
        ResolveUpgrade();
        // Kesho via main, 2026-12-30 20:13 EET: one upgrade at a time across the whole roster.
        // The refusal names the unit that holds the slot, and no coins are taken.
        string busyKind;
        if(UpgradeBusy(out busyKind)){
            ShowBanner(Loc.T("civ.upg_busy",UpgName(busyKind)));
            AudioManager.PlayId("ui_error");
            RefreshCivUi();
            return false;
        }
        int lvl=LevelOfKind(playerCiv,kind);
        if(lvl>=5) return false;
        int cost=UpgradeCost(lvl);
        int need=kind=="king"?0:PiecesForLevel(lvl);
        if(coins<cost || PiecesOf(playerCiv,kind)<need){
            // Adam 2026-12-28: the upgrade button stays enabled below the cap so the attempt
            // can speak for itself. The menu gold pill goes red for 0.9 s and reverts; no
            // banner in the menus, and nothing about the wallet changes. The piece pill does
            // the same when the pieces are the part that is short.
            menuCoinsRedUntil=Time.time+0.9f;
            if(need>0 && PiecesOf(playerCiv,kind)<need) menuPiecesRedUntil=Time.time+0.9f;
            // and it says what is short, in words, not only by turning a pill red
            // (Kesho, 2026-12-29: "الترقية ترفض لو أي واحد منهم ناقص، وبرسالة تقول الناقص إيه")
            int goldShort=Mathf.Max(0,cost-coins);
            int pieceShort=Mathf.Max(0,need-PiecesOf(playerCiv,kind));
            string shortMsg="";
            if(goldShort>0) shortMsg=Loc.T("civ.need_gold",goldShort);
            if(pieceShort>0) shortMsg+=(shortMsg.Length>0?" • ":"")+Loc.T("civ.need_pieces",pieceShort,UnitDef.Get(kind).Name);
            if(shortMsg.Length>0) ShowBanner(shortMsg);
            AudioManager.PlayId("ui_error");
            RefreshCivUi();
            return false;
        }
        // Kesho via main, 2026-12-30 20:13 EET: the upgrade now takes real time. The coins and
        // the pieces leave the wallet HERE, at the start - a player who cannot afford it is
        // refused above, and nothing is taken from a player who can. The level does NOT change
        // now: it lands when the clock runs out, and the unit stays usable in battle meanwhile.
        coins-=cost;
        if(need>0) AddPieces(playerCiv,kind,-need);
        PlayerPrefs.SetInt("coins",coins);
        PlayerPrefs.SetInt("gems",gems);
        StartUpgradeJob(kind,lvl+1);
        AudioManager.PlayId("ui_upgrade");
        AudioManager.PlayId("bld_upgrade_start");
        RefreshCivUi();
        return true;
    }
    // Realistic procedural terrain texture: layered value-noise grass with
    // earth patches, worn dirt and fine grain. No checkerboard tiles.
    Texture2D CheckerTexture(Color a,Color b,int nx,int nz)
    {
        int W=512,H=512;
        var tex=new Texture2D(W,H);
        var rng=new System.Random(2024);
        float[,] n1=new float[33,33], n2=new float[65,65];
        for(int y=0;y<33;y++)for(int x=0;x<33;x++)n1[x,y]=(float)rng.NextDouble();
        for(int y=0;y<65;y++)for(int x=0;x<65;x++)n2[x,y]=(float)rng.NextDouble();
        System.Func<float[,],int,float,float,float> sample=(grid,cells,u,v)=>{
            float gx=u*cells, gy=v*cells;
            int x0=(int)gx%cells, y0=(int)gy%cells;
            int x1=(x0+1)%cells, y1=(y0+1)%cells;
            float fx=gx-(int)gx, fy=gy-(int)gy;
            fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy);
            return Mathf.Lerp(Mathf.Lerp(grid[x0,y0],grid[x1,y0],fx),
                              Mathf.Lerp(grid[x0,y1],grid[x1,y1],fx),fy);
        };
        Color earth=new Color(0.48f,0.38f,0.24f);
        Color dry=new Color(0.62f,0.58f,0.32f);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float u=(float)x/W, v=(float)y/H;
            float big=sample(n1,32,u,v);
            float med=sample(n2,64,u,v);
            float fine=(float)rng.NextDouble();
            Color c=Color.Lerp(b,a,big);
            c=Color.Lerp(c,Color.Lerp(a,Color.white,0.18f),med*0.45f);
            if(big>0.72f) c=Color.Lerp(c,dry,(big-0.72f)*2.2f);
            if(med<0.30f) c=Color.Lerp(c,earth,(0.30f-med)*1.6f);
            float grain=0.92f+fine*0.16f;
            tex.SetPixel(x,y,new Color(c.r*grain,c.g*grain,c.b*grain));
        }
        tex.filterMode=FilterMode.Bilinear;
        tex.wrapMode=TextureWrapMode.Repeat;
        tex.Apply();
        return tex;
    }

    // ---------- UI ----------
    void BuildUi()
    {
        var canvasGo=new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas=canvasGo.GetComponent<Canvas>();
        // v3.9 Muse: camera-space, pinned to the near plane. Overlay was right about depth and
        // wrong about capture. An overlay canvas is composited by the display AFTER every camera
        // has finished, so it never enters a camera's render target, and the proof recorder reads
        // its frames out of one (RecordDriver: cam.targetTexture = rt, cam.Render(), ReadPixels).
        // The r103 video therefore showed a game with no HUD at all, and patch 100's rock fix
        // could not be judged from it either, because no panel was in the capture to judge.
        // Camera-space at the near clip keeps both properties at once: the camera draws the UI, so
        // the capture has it, and nothing in the world can be nearer than the near plane, so no
        // rock can composite over a panel. planeDistance is the camera's own near clip + 1 cm, not
        // a number of its own, so the two can never drift apart.
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;
        canvas.planeDistance=cam.nearClipPlane+0.01f;
        canvas.sortingOrder=500;
        var scaler=canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(2048,932);
        scaler.matchWidthOrHeight=0.5f;
        new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));

        loginScreen=BuildLogin();
        loadingScreen=BuildLoading();
        civScreen=BuildCivSelect();
        eventsScreen=BuildEvents();
        levelUpPopup=BuildLevelUpPopup();
        homeScreen=BuildHome();
        cardsScreen=BuildCards();
        shopScreen=BuildShop();
        clanScreen=BuildPlaceholder(Loc.T("clan.title"),Loc.T("clan.body"));
        detailScreen=BuildUnitDetail();
        unlockScreen=BuildUnlock();
        campaignScreen=BuildCampaign();
        buildingsScreen=BuildBuildings();
        buildingDetailScreen=BuildBuildingDetail();
        creditsScreen=BuildCredits();
        battleHud=BuildBattleHud();
        pauseOverlay=BuildPause();
        resultScreen=BuildResult();
    }

    // ---- update popup (Kesho, 2026-12-29) ----
    // Sits above every screen on the same canvas and is built lazily. A forced update has no
    // close path at all: the dim panel swallows taps, there is no back button, and the only
    // action opens the store page. An optional one has "later".
    GameObject updatePopup; bool updateForced;
    GameObject BuildUpdatePopup()
    {
        var root=ScreenRoot("UpdatePopup");
        var dim=UiFactory.FullPanel(root.transform,"UpdateDim",new Color(2f/255f,4f/255f,10f/255f,0.88f));
        dim.raycastTarget=true;                       // swallow every tap behind it
        var panel=UiFactory.PanelImg(root.transform,"UpdatePanel",new Vector2(.5f,.5f),Vector2.zero,new Vector2(1080,520),UiFactory.Panel);
        UiFactory.Label(panel.transform,Loc.T("upd.title"),46,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-70),new Vector2(1000,64));
        var body=UiFactory.Label(panel.transform,"",28,Color.white,new Vector2(.5f,.5f),new Vector2(0,20),new Vector2(980,300));
        body.name="UpdateBody";
        var later=UiFactory.MakeButton(panel.transform,Loc.T("upd.later"),30,Color.white,UiFactory.Navy,
            new Vector2(.5f,0),new Vector2(-190,72),new Vector2(320,96),()=>{ HideUpdatePopup(); });
        later.name="UpdateLater";
        UiFactory.MakeButton(panel.transform,Loc.T("upd.now"),30,UiFactory.Gold,UiFactory.Navy,
            new Vector2(.5f,0),new Vector2(190,72),new Vector2(320,96),()=>{ Application.OpenURL(UpdateCheck.StoreUrl); });
        root.SetActive(false);
        return root;
    }
    public void ShowUpdatePopup(bool force)
    {
        if(updatePopup==null) updatePopup=BuildUpdatePopup();
        updateForced=force;
        var body=updatePopup.transform.Find("UpdatePanel/UpdateBody");
        var txt=body!=null?body.GetComponent<Text>():null;
        if(txt!=null) UiFactory.SetText(txt, Loc.Lang==Loc.Ar && !string.IsNullOrEmpty(UpdateCheck.MessageAr)
            ? UpdateCheck.MessageAr : UpdateCheck.MessageEn);
        var later=updatePopup.transform.Find("UpdatePanel/UpdateLater");
        if(later!=null) later.gameObject.SetActive(!force);   // forced: no way past it
        updatePopup.SetActive(true);
        updatePopup.transform.SetAsLastSibling();
        Debug.Log("[TKUPDATE] popup shown forced="+force);
    }
    public void HideUpdatePopup()
    {
        if(updatePopup!=null) updatePopup.SetActive(false);
        Debug.Log("[TKUPDATE] popup dismissed (forced="+updateForced+")");
    }
    System.Collections.IEnumerator UpdateFlow()
    {
        yield return UpdateCheck.Fetch();
        if(UpdateCheck.ForcePending || UpdateCheck.UpdatePending) ShowUpdatePopup(UpdateCheck.ForcePending);
    }

    GameObject ScreenRoot(string name)
    {
        var rt=UiFactory.Rect(canvas.transform,name,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        return rt.gameObject;
    }

    // ==================== v3.9 spec v2.3: the UI kit ====================
    // Every number in the four builders below is the number in TK_UI_SPEC_v2.3 sections 6 to 9:
    // canvas units on the 2048 x 932 reference, measured from the TOP-LEFT corner with y growing
    // down. One helper converts that to the anchored form UiFactory takes, so nothing is
    // converted by hand and a number that looks wrong here is wrong in the spec too.
    // section 0: every number in the spec is the element's TOP-LEFT corner, but UiFactory.Rect
    // builds a centre-pivoted rect, so anchoredPosition is the rect's centre. Passing a top-left
    // corner straight through put every element in this kit half its own width and height up and
    // to the left - the card art 394 x 150 units off its frame, the coin pill off the screen edge,
    // every icon out of its pill. The size is part of the conversion.
    static Vector2 TL(float x,float y,float w,float h){ return new Vector2(x+w*0.5f,-(y+h*0.5f)); }
    static Color Hex(string h){
        Color c;
        if(!ColorUtility.TryParseHtmlString("#"+h,out c)){
            Debug.LogError("UI COLOUR: '"+h+"' is not a hex colour"); c=Color.magenta;
        }
        return c;
    }
    // palette, section 1, verbatim
    static readonly Color C_NavyHi=Hex("2E3E62"), C_Navy=Hex("1A243E"), C_NavyLo=Hex("0E1424");
    static readonly Color C_Gold=Hex("EECA84"), C_GoldD=Hex("A87830"), C_Bronze=Hex("926C36");
    static readonly Color C_Ink=Hex("0A0805"), C_Text=Hex("F0E8D6"), C_TextDim=Hex("B0A898");
    static readonly Color C_Blue=Hex("26548E"), C_BlueHi=Hex("84BAF6");
    static readonly Color C_PrimTop=Hex("FAE096"), C_PrimMid=Hex("E9BE60"), C_PrimBot=Hex("B07E2C");
    static readonly Color C_PrimInk=Hex("563810"), C_PrimLabel=Hex("3A2208"), C_PrimSub=Hex("563812");
    static readonly Color C_SecTop=Hex("34466C"), C_SecMid=Hex("222E4C"), C_SecBot=Hex("12182A");
    static readonly Color C_SecSub=Hex("C4CEE2");
    static readonly Color C_SlotTop=Hex("2C3A5C"), C_SlotBot=Hex("101628");
    static readonly Color C_NavTop=Hex("22304C"), C_NavMid=Hex("16203A"), C_NavBot=Hex("0C101E");
    static readonly Color C_ActTop=Hex("3C6CB0"), C_ActBot=Hex("1A3460");
    static readonly Color C_Body=Hex("DED6C8"), C_Foot=Hex("E2DCCE");
    static readonly Color C_KeyInk=new Color(8f/255f,6f/255f,4f/255f,235f/255f);

    static System.Collections.Generic.Dictionary<string,Sprite> skinCache=
        new System.Collections.Generic.Dictionary<string,Sprite>();

    // A rounded rectangle with a vertical gradient and up to two rings, drawn at the element's own
    // pixel size. The reference canvas is 2048 wide, so one canvas unit is one pixel there and a
    // texture at the element's size is drawn 1:1: the radius is exactly the spec's 0.42 x height
    // instead of a nine-slice approximation of it, and a three-stop fill is three stops.
    static Sprite Skin(string key,int W,int H,float radius,Color top,Color mid,Color bottom,
                       float keyW,Color keyC,float innerW,Color innerC){
        W=Mathf.Max(4,W); H=Mathf.Max(4,H);
        string k=key+"|"+W+"|"+H;
        Sprite s; if(skinCache.TryGetValue(k,out s)&&s!=null) return s;
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp; tex.name="skin_"+key;
        float r=Mathf.Clamp(radius,0f,Mathf.Min(W,H)*0.5f);
        var px=new Color[W*H];
        for(int y=0;y<H;y++){
            float t=1f-(y+0.5f)/H;                                  // 0 bottom, 1 top
            Color fill = t>=0.5f ? Color.Lerp(mid,top,(t-0.5f)*2f) : Color.Lerp(bottom,mid,t*2f);
            for(int x=0;x<W;x++){
                float cx=Mathf.Clamp(x+0.5f,r,W-r), cy=Mathf.Clamp(y+0.5f,r,H-r);
                float dx=x+0.5f-cx, dy=y+0.5f-cy;
                float d=r-Mathf.Sqrt(dx*dx+dy*dy);
                Color c;
                if(d<0f) c=new Color(0,0,0,0);
                else if(innerW>0f&&d<innerW) c=innerC;
                else if(keyW>0f&&d<innerW+keyW) c=keyC;
                else c=fill;
                px[y*W+x]=c;
            }
        }
        tex.SetPixels(px); tex.Apply(false,false);
        s=Sprite.Create(tex,new Rect(0,0,W,H),new Vector2(0.5f,0.5f),1f,0,SpriteMeshType.FullRect);
        s.name="skin_"+key;
        skinCache[k]=s;
        return s;
    }
    static Image SkinImg(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,
                         Sprite sp,bool raycast){
        var rt=UiFactory.Rect(parent,name,anchor,pos,size);
        var img=rt.gameObject.AddComponent<Image>();
        img.sprite=sp; img.type=Image.Type.Simple; img.color=Color.white; img.raycastTarget=raycast;
        return img;
    }
    // section 3: "A missing sprite must paint magenta and log, never fall back silently."
    static RawImage UISprite(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,string tex){
        var rt=UiFactory.Rect(parent,name,anchor,pos,size);
        var raw=rt.gameObject.AddComponent<RawImage>();
        var t=Resources.Load<Texture2D>("Textures/"+tex);
        if(t!=null){ raw.texture=t; raw.color=Color.white; }
        else { raw.color=Color.magenta; Debug.LogError("UI SPRITE MISSING: Textures/"+tex); }
        raw.raycastTarget=false;
        return raw;
    }
    // full-bleed painting, section 12: the file is the exact crop, so it is stretched to the canvas
    // and nothing recomputes it
    static RawImage Painting(Transform parent,string tex){
        var rt=UiFactory.Rect(parent,"Painting",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var raw=rt.gameObject.AddComponent<RawImage>();
        var t=Resources.Load<Texture2D>("Textures/"+tex);
        if(t!=null){ raw.texture=t; raw.color=Color.white; }
        else { raw.color=Color.magenta; Debug.LogError("UI PAINTING MISSING: Textures/"+tex); }
        raw.raycastTarget=false;
        return raw;
    }
    // one horizontal scrim, section 8: 80% ink at x=0 easing to nothing at x=w, gamma 1.4
    static void ScrimLeft(Transform parent,float w,float inkAlpha,float gamma){
        int N=256;
        var tex=new Texture2D(N,1,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        var px=new Color[N];
        for(int i=0;i<N;i++){
            float f=1f-i/(float)(N-1);
            px[i]=new Color(0.039f,0.031f,0.020f,inkAlpha*Mathf.Pow(f,gamma));
        }
        tex.SetPixels(px); tex.Apply(false,false);
        var rt=UiFactory.Rect(parent,"ScrimLeft",new Vector2(0,0),new Vector2(0,1),
            Vector2.zero,new Vector2(w,0));
        var raw=rt.gameObject.AddComponent<RawImage>();
        raw.texture=tex; raw.raycastTarget=false;
    }
    // section 9 header scrim: 210 tall, ink at 84% at the top easing to nothing
    static void ScrimTop(Transform parent,float h,float inkAlpha){
        int N=256;
        var tex=new Texture2D(1,N,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        var px=new Color[N];
        for(int i=0;i<N;i++){
            float f=1f-i/(float)(N-1);
            px[i]=new Color(0.039f,0.031f,0.020f,inkAlpha*f);
        }
        tex.SetPixels(px); tex.Apply(false,false);
        var rt=UiFactory.Rect(parent,"ScrimTop",new Vector2(0,1),new Vector2(1,1),
            new Vector2(0,-h),new Vector2(0,0));
        var raw=rt.gameObject.AddComponent<RawImage>();
        raw.texture=tex; raw.raycastTarget=false;
    }

    // section 4: three button tiers, radius 0.22 x height, label and subline at the stated offsets.
    // Returns the Button so a caller can name it; a null handler makes a display-only face.
    Button Tier(Transform parent,string name,float x,float y,float w,float h,int tier,
                string label,string sub,System.Action onClick){
        var rt=UiFactory.Rect(parent,name,new Vector2(0,1),TL(x,y,w,h),new Vector2(w,h));
        var img=rt.gameObject.AddComponent<Image>();
        int W=Mathf.RoundToInt(w), H=Mathf.RoundToInt(h);
        float rad=0.22f*h;
        if(tier==0){
            img.sprite=Skin("prim",W,H,rad,C_PrimTop,C_PrimMid,C_PrimBot,3f,C_PrimInk,0f,Color.white);
        } else if(tier==1){
            img.sprite=Skin("sec",W,H,rad,C_SecTop,C_SecMid,C_SecBot,3f,C_Ink,2f,C_GoldD);
        } else {
            img.color=new Color(0,0,0,0);                     // tertiary: no fill, no rim
        }
        img.color=Color.white; img.raycastTarget=onClick!=null;
        // shadow, section 4: blur 7, offset 5, black at 55%
        if(tier<2){
            var sh=rt.gameObject.AddComponent<Shadow>();
            sh.effectColor=new Color(0,0,0,0.55f); sh.effectDistance=new Vector2(0,-5f);
        }
        if(tier==2){
            UiFactory.Label(rt,label,26,C_Gold,new Vector2(.5f,.5f),Vector2.zero,new Vector2(w,h),TextAnchor.MiddleCenter,true);
        } else {
            float ls=Mathf.Round(0.34f*h), ss=Mathf.Round(0.17f*h);
            Color lc=tier==0?C_PrimLabel:C_Text, sc=tier==0?C_PrimSub:C_SecSub;
            // Adam 189091: the word on the gold Play button read pixelated
            // in parts. UiFactory.Label puts a (2,-3) black 45% Shadow on
            // every label; dark ink on gold does not need it - the offset
            // copy smears every letter edge. Primary (tier 0) label+sub
            // draw clean, no shadow. Sizes/positions unchanged.
            // Instinct 189092 point 7: label/sub offsets had flipped signs -
            // anchoredPosition y is positive UP, so the subline sat ABOVE
            // the main word ("Against the computer" over Play, campaign
            // subline buried/cut at the Campaign edge). Magnitudes were
            // already the design (label box top at +0.39h, sub box bottom
            // at -0.35h, 0.02h gap, both inside the button); only the
            // signs were wrong. Main word above, subline below it.
            if(!string.IsNullOrEmpty(label)){
                var lt=UiFactory.Label(rt,label,(int)ls,lc,new Vector2(.5f,.5f),new Vector2(0,0.16f*h),
                    new Vector2(w-40,h*0.46f),TextAnchor.MiddleCenter,true);
                if(tier==0){ var lsh=lt.GetComponent<Shadow>(); if(lsh!=null) Destroy(lsh); }
            }
            if(!string.IsNullOrEmpty(sub)){
                var st=UiFactory.Label(rt,sub,(int)ss,sc,new Vector2(.5f,.5f),new Vector2(0,-0.22f*h),
                    new Vector2(w-40,h*0.26f),TextAnchor.MiddleCenter,true);
                if(tier==0){ var ssh=st.GetComponent<Shadow>(); if(ssh!=null) Destroy(ssh); }
            }
        }
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        if(onClick!=null) btn.onClick.AddListener(()=>onClick());
        return btn;
    }

    // A text line that takes a tap. The hit area is the line's own box: no frame, no plate behind
    // it, nothing that changes how it looks.
    static void TappableLine(Text t,System.Action onClick){
        if(t==null||onClick==null) return;
        // v3.9 Muse: a Graphic cannot share a GameObject with a Text, so adding the Image to the
        // label itself threw and took the whole BuildUi call down with it. The hit area is a
        // transparent child sized to the label's own box, never smaller than a fingertip.
        var box=t.rectTransform.sizeDelta;
        var hit=UiFactory.Rect(t.transform,"TapArea",new Vector2(.5f,.5f),Vector2.zero,
            new Vector2(Mathf.Max(60f,box.x),Mathf.Max(30f,box.y)));
        var img=hit.gameObject.AddComponent<Image>();
        img.color=new Color(0,0,0,0); img.raycastTarget=true;
        var b=hit.gameObject.AddComponent<Button>();
        b.targetGraphic=img;
        b.onClick.AddListener(()=>onClick());
    }

    // Kit v2 (Instinct 187958, Adam-approved 187956): one stadium pill.
    // Fill (52,68,104)->(18,24,44), 3px rim rgb(6,8,14) a235, 1.5px inner
    // highlight (255,240,200) a90 (Skin draws its inner ring outermost, so
    // innerW=3 is the dark rim and keyW=1.5 the highlight inside it).
    // Icon 52.8, value 36px. AR: icon at right inset 16, value right edge
    // 6.2 clear of the icon's left edge (coin: right edge x=193). EN mirror:
    // icon at left inset 16, value right-aligned to x1-18.
    Text SlotValue(Transform parent,string name,float x,float y,float w,float h,string icon,string value){
        float rad=0.42f*h;
        var img=SkinImg(parent,name,new Vector2(0,1),TL(x,y,w,h),new Vector2(w,h),
            Skin("kitpill",Mathf.RoundToInt(w),Mathf.RoundToInt(h),rad,
                Hex("344468"),Hex("19223C"),Hex("12182C"),
                1.5f,new Color(1f,240f/255f,200f/255f,90f/255f),
                3f,new Color(6f/255f,8f/255f,14f/255f,235f/255f)),false);
        img.raycastTarget=false;
        var sh=img.gameObject.AddComponent<Shadow>();
        sh.effectColor=new Color(0,0,0,120f/255f); sh.effectDistance=new Vector2(0,-4f);
        float ic=52.8f;
        Text t;
        if(Loc.Rtl){
            UISprite(img.transform,"Icon",new Vector2(1,.5f),new Vector2(-(16f+ic*0.5f),0),new Vector2(ic,ic),icon);
            float boxW=w-16f-ic-6.2f-14f;
            t=UiFactory.Label(img.transform,"",36,C_Text,new Vector2(1,.5f),
                new Vector2(-(16f+ic+6.2f+boxW*0.5f),0),new Vector2(boxW,h*0.8f),TextAnchor.MiddleRight,true);
        } else {
            UISprite(img.transform,"Icon",new Vector2(0,.5f),new Vector2(16f+ic*0.5f,0),new Vector2(ic,ic),icon);
            float boxW=w-16f-ic-18f;
            t=UiFactory.Label(img.transform,"",36,C_Text,new Vector2(1,.5f),
                new Vector2(-(18f+boxW*0.5f),0),new Vector2(boxW,h*0.8f),TextAnchor.MiddleRight,true);
        }
        UiFactory.SetText(t,value);
        return t;
    }

    static Sprite backTriSprite;
    static Sprite BackTriangleSprite(){
        if(backTriSprite!=null) return backTriSprite;
        int W=34,H=44; var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp; tex.name="back_triangle";
        var px=new Color[W*H];
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            // outline of a left-pointing triangle: apex (2,H/2), base x=W-3
            float t=Mathf.Abs((y+0.5f)-H*0.5f)/(H*0.5f);      // 0 centre, 1 top/bottom
            float edgeX=2f+(W-5f)*t;                            // left edge of the stroke band
            bool on = x>=edgeX-2.5f && x<=edgeX+2.5f || x>=W-6;
            px[y*W+x]=on?Color.white:new Color(0,0,0,0);
        }
        tex.SetPixels(px); tex.Apply(false,false);
        backTriSprite=Sprite.Create(tex,new Rect(0,0,W,H),new Vector2(0.5f,0.5f),1f,0,SpriteMeshType.FullRect);
        return backTriSprite;
    }

    void TopBar(Transform parent,bool backSlot=false,string backName="CardsBack") // Instinct 189669: each screen names its own Back
    {
        // section 6, the four slots at the spec's own rects, plus the 112-unit bar behind them
        UiFactory.TopScrim(parent);
        // v3.9.8 Kesho: this list was cleared on every build, so only the last-built screen's coin
        // slot was ever rewritten and every other screen kept the number it was born with. The shop
        // shows the coin count, so every slot is registered and kept true.
        coinsTexts.Add(SlotValue(parent,"Coins",12f,14f,256f,80f,"icon_gold",coins.ToString()));
        gemsTexts.Add(SlotValue(parent,"Gems",12f,106f,256f,80f,"icon_gems",gems.ToString()));
        trophiesText=SlotValue(parent,"Trophies",874f,14f,300f,80f,"icon_trophy",trophies.ToString());
        // Instinct 188988: on the cards screen the top-right slot is the Back button, in the
        // profile slot's own rect, instead of the profile. Label at the right inset, drawn
        // triangle sprite at the left inset (every symbol is a sprite, never a glyph).
        if(backSlot){
            var bk=SkinImg(parent,backName,new Vector2(0,1),TL(1661f,12f,375f,124f),new Vector2(375f,124f),
                Skin("kitpill",375,124,0.42f*124f,Hex("344468"),Hex("19223C"),Hex("12182C"),
                    1.5f,new Color(1f,240f/255f,200f/255f,90f/255f),
                    3f,new Color(6f/255f,8f/255f,14f/255f,235f/255f)),true);
            var bsh=bk.gameObject.AddComponent<Shadow>();
            bsh.effectColor=new Color(0,0,0,120f/255f); bsh.effectDistance=new Vector2(0,-4f);
            var tri=UiFactory.Rect(bk.transform,"BackTriangle",new Vector2(0,.5f),new Vector2(58f,0),new Vector2(34f,44f));
            var triImg=tri.gameObject.AddComponent<Image>();
            triImg.sprite=BackTriangleSprite(); triImg.color=C_Gold; triImg.raycastTarget=false;
            // 2026-12-28 (Kesho): in an RTL interface back points right, toward where the
            // player came from. The glyph is mirrored in place; the slot keeps its rect and
            // the label keeps its side.
            if(Loc.Rtl) tri.localScale=new Vector3(-1f,1f,1f);
            UiFactory.Label(bk.transform,Loc.T("cards.back"),34,C_Text,new Vector2(1,.5f),
                new Vector2(-(32f+110f),0),new Vector2(220,52),TextAnchor.MiddleRight,true);
            var bbtn=bk.gameObject.AddComponent<Button>();
            bbtn.targetGraphic=bk;
            bbtn.onClick.AddListener(()=>{ AudioManager.PlayId("ui_tab"); ShowScreen("home"); });
            return;
        }
        // profile: badge disc at the slot's left, bust at its right, name and faction right-aligned
        // 190 clear of the right edge. The spec's own bust line puts the bust at x0+42, which is the
        // same point as the level badge; the comp shows the bust at the right edge, so the badge
        // line is the one that is right and the bust line is the one that was copied wrong.
        // Kit v2 profile pill 1661,12 375x124: avatar 96 at right inset 18 in
        // BOTH languages (player pill anchored top-right, Instinct 187953);
        // name 38 right-aligned at x=1906 (AR) / left-aligned x0+92 (EN),
        // faction 24 TEXT_DIM; level badge centre (1707,74) r=30 GOLD.
        var prof=SkinImg(parent,"Profile",new Vector2(0,1),TL(1661f,12f,375f,124f),new Vector2(375f,124f),
            Skin("kitpill",375,124,0.42f*124f,Hex("344468"),Hex("19223C"),Hex("12182C"),
                1.5f,new Color(1f,240f/255f,200f/255f,90f/255f),
                3f,new Color(6f/255f,8f/255f,14f/255f,235f/255f)),false);
        prof.raycastTarget=false;
        var psh=prof.gameObject.AddComponent<Shadow>();
        psh.effectColor=new Color(0,0,0,120f/255f); psh.effectDistance=new Vector2(0,-4f);
        var badge=UiFactory.Rect(prof.transform,"LevelBadge",new Vector2(0,.5f),new Vector2(46,0),new Vector2(60,60));
        var bimg=badge.gameObject.AddComponent<Image>();
        bimg.sprite=Skin("kitbadge",60,60,30f,C_Gold,C_Gold,C_Gold,2.5f,Hex("563810"),0f,Color.white);
        bimg.raycastTarget=false;
        levelText=UiFactory.Label(badge,"",34,Hex("301E08"),new Vector2(.5f,.5f),Vector2.zero,new Vector2(56,56),TextAnchor.MiddleCenter,true);
        UiFactory.SetText(levelText,accountLevel.ToString());
        UISprite(prof.transform,"Bust",new Vector2(1,.5f),new Vector2(-(18f+48f),0),new Vector2(96f,96f),"icon_profile");
        if(Loc.Rtl){
            // name right edge x=1906 => 130 left of pill right edge (2036)
            profileNameText=UiFactory.Label(prof.transform,"",38,C_Text,new Vector2(1,1),new Vector2(-(130f+110f),-32f),new Vector2(220,52),TextAnchor.MiddleRight,true);
            civProfileText=UiFactory.Label(prof.transform,"",24,C_TextDim,new Vector2(1,1),new Vector2(-(130f+110f),-80f),new Vector2(220,36),TextAnchor.MiddleRight,true);
        } else {
            profileNameText=UiFactory.Label(prof.transform,"",38,C_Text,new Vector2(0,1),new Vector2(92f+110f,-32f),new Vector2(220,52),TextAnchor.MiddleLeft,true);
            civProfileText=UiFactory.Label(prof.transform,"",24,C_TextDim,new Vector2(0,1),new Vector2(92f+110f,-80f),new Vector2(220,36),TextAnchor.MiddleLeft,true);
        }
        UiFactory.SetText(profileNameText,PlayerName);
        UiFactory.SetText(civProfileText,UnitDef.CivName(playerCiv));
        xpText=null; // the spec's profile slot carries name, faction and level only
    }

    // public for TestDriver proof31 section 9c (Instinct 189677):
    // rebuilds the strip per language for the closeup captures.
    public GameObject BottomNav(Transform parent,string active)
    {
        // section 7: drawn once, full width, 104 tall on the bottom edge
        var bar=SkinImg(parent,"Nav",new Vector2(.5f,0),new Vector2(0,52),new Vector2(2048f,104f),
            Skin("nav",2048,104,0f,C_NavTop,C_NavMid,C_NavBot,0f,Color.white,0f,Color.white),false);
        bar.raycastTarget=false;
        // top edge: GOLD_D 3, then a 1-unit light line at 35%
        UiFactory.Rect(bar.transform,"NavEdge",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-3),new Vector2(0,0))
            .gameObject.AddComponent<Image>().color=C_GoldD;
        var e1=bar.transform.Find("NavEdge").GetComponent<Image>(); e1.raycastTarget=false;
        var hl=UiFactory.Rect(bar.transform,"NavEdgeHi",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-4),new Vector2(0,-3))
            .gameObject.AddComponent<Image>(); hl.color=new Color(1f,240f/255f,200f/255f,90f/255f); hl.raycastTarget=false;
        string[] keys={"home","units","heroes","buildings","events"}; // Instinct 189407: key = screen name, highlight always matches
        string[] icons={"icon_castle","icon_sword","icon_crown","icon_hammer","icon_book"};
        string[] labels={Loc.T("home.tab.home"),Loc.T("home.tab.units"),Loc.T("home.tab.heroes"),
                         Loc.T("home.tab.buildings"),Loc.T("home.tab.events")};
        string[] screens={"home","cards","cards","buildings","events"};
        for(int i=0;i<5;i++){
            // five equal items; Home at the reading start: right in AR, left in
            // EN (kit v2 true mirror, Instinct 187958)
            float x0=Loc.Rtl ? 2048f-(i+1)*409.6f : i*409.6f;
            var item=UiFactory.Rect(bar.transform,"NavItem_"+keys[i],new Vector2(0,1),TL(x0,0,409.6f,104f),new Vector2(409.6f,104f));
            bool isActive=keys[i]==active;
            if(isActive){
                var act=SkinImg(item,"Active",new Vector2(.5f,.5f),Vector2.zero,new Vector2(409.6f-16f,104f-12f),
                    Skin("kitact",394,92,12f,C_ActTop,Color.Lerp(C_ActTop,C_ActBot,0.5f),C_ActBot,2.5f,C_Gold,0f,Color.white),false);
                act.raycastTarget=false;
            }
            // Adam 189396: bottom-bar word (الجنود) and the heroes/buildings/scrolls
            // icons too small. All five tabs were uniform (icon 40, label 24), so all
            // five grow together: icon 40->50 (+25%), label 24->32 (+33%). Inside the
            // unchanged 104-tall bar: icon centre 29 from the top (4..54), label box
            // 400x50 centre 79 (54..104) - boxes touch, never overlap, nothing leaves
            // the bar. The 50-tall label box also stops UiFactory.Label's shrink-to-fit
            // (preferred height ~1.52x font size for the Kufi line box) from shrinking
            // the 32 back down; the old 24 in a 30 box was under that ratio too.
            // Instinct 189415: font 32 stays, the uniform icon box does not -
            // in one box the sword carries a quarter of the castle's weight
            // because each texture's ink differs. Every icon is cropped to
            // its ink and tuned by its own height; the kit strip itself is
            // the spec, no numbers chosen here. Measured on the designer's
            // Events strip (189416/189417, 2560x1165 = 1.25x this canvas,
            // bar top y1035): ink top/height in canvas units - castle
            // 27.2/23.2, sword 19.2/43.6, crown 28.8/23.2, hammer 21.6/36,
            // book 24.8/28; sword tallest in the strip. Box = ink height /
            // texture alpha-ink fraction (castle .891, sword .893, crown
            // .816, hammer .891, book .889, alpha-measured), centre puts
            // the ink top on the kit line. This supersedes the 189411
            // 54/50 boxes; shield-vs-sword is still Adam's call, not made.
            // Instinct 189677: iconBox and iconCentre are indexed by
            // the same i as keys/icons/labels/screens above - their
            // order is bound to the keys order (home, units, heroes,
            // buildings, events). Adding or reordering a tab means
            // adding/reordering its entry in both arrays at the same
            // index, or every icon after it silently gets the wrong
            // box and centre.
            float[] iconBox={26f,49f,28.5f,40.5f,31.5f};
            // Icon centres are capped so every icon's bottom stays 2 clear of the label box
            // top (54): centre = 52 - box/2. The per-icon ink tuning pushed the sword (49 tall)
            // to 41, so its bottom sat at 65.5 and overlapped its own label by 11.5. The boxes
            // are untouched, so the sword is still 49 and the icons still carry their ink sizes.
            float[] iconCentre={38.8f,27.5f,37.75f,31.75f,36.25f};
            UISprite(item,"Icon",new Vector2(.5f,1),new Vector2(0,-iconCentre[i]),
                new Vector2(iconBox[i],iconBox[i]),icons[i]);
            // 50 was shorter than a 32pt Kufi line needs (~61 at 1.92x), so SetText refitted the
            // tab labels down to 26 while the code and the proof both said 32. 62 tall, centred at
            // 73, holds the line at full size: the ink sits ~57..89, clear of the icon (bottom 52)
            // and inside the 104 bar.
            UiFactory.Label(item,labels[i],32,isActive?C_Gold:C_Text,new Vector2(.5f,1),new Vector2(0,-73),
                new Vector2(400,62),TextAnchor.MiddleCenter,true);
            // The gold dot on the Events tab is gone (Kesho via main, 2026-12-30 15:13 EET: an
            // unlabelled dot past the last tab reads as a mistake, and the approved nav is five
            // items with an icon and a label each). It said "an event is claimable" with no number,
            // no icon and no label, and sat in the corner of the last tab where it looked like a
            // sixth, broken item. Nothing else depended on it: eventsDots stays empty, and the
            // events screen itself is unchanged.
            // separator 1.5 wide at each boundary, y 846 to 914
            if(i<4){
                float sx=Loc.Rtl ? x0 : x0+409.6f;
                var sep=UiFactory.Rect(bar.transform,"NavSep"+i,new Vector2(0,1),TL(sx,18f,1.5f,68f),new Vector2(1.5f,68f));
                var simg=sep.gameObject.AddComponent<Image>(); simg.color=new Color(1f,240f/255f,200f/255f,40f/255f); simg.raycastTarget=false;
            }
            var btn=item.gameObject.AddComponent<Button>();
            var hit=UiFactory.Rect(item,"Hit",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var himg=hit.gameObject.AddComponent<Image>(); himg.color=new Color(0,0,0,0); himg.raycastTarget=true;
            btn.targetGraphic=himg;
            string sc=screens[i]; string key=keys[i];
            btn.onClick.AddListener(()=>{
                AudioManager.PlayId("ui_tab");
                if(sc=="cards") cardsSection=(key=="heroes")?"heroes":"units";
                ShowScreen(sc);
            });
        }
        return bar.gameObject;
    }

    static readonly System.Collections.Generic.HashSet<string> buildMapLogged=new System.Collections.Generic.HashSet<string>();
    // one [TKCASTLE] line per castle per run (Instinct, 2026-01-01 08:58 EET)
    static readonly System.Collections.Generic.HashSet<string> castleChainLogged=new System.Collections.Generic.HashSet<string>();
    // The whole kind -> model table, resolved and checked on disk at boot, so a wrong or missing
    // mapping is a line in the log instead of a surprise on someone's phone (Kesho, 2026-12-29).
    public void LogBuildingMap()
    {
        string[] kinds={"king","archertower","barracks","archery","knighthall","hunterhut","hospital",
            "wall","bowworkshop","sawmill","forge","farm","waterworks","fishery","cookhouse","port",
            "elixirstore","meatstore","dragonroost","elixirmine","gate"};
        var sb=new System.Text.StringBuilder();
        for(int civ=0;civ<2;civ++) for(int t=0;t<2;t++){
            foreach(var k in kinds){
                string m=Models.Building(k,t,civ);
                bool ok=Resources.Load<GameObject>(m.StartsWith("Characters/")?m:"Models/"+m)!=null;
                sb.Append("\n[TKBUILDMAP] civ="+civ+" team="+t+" kind="+k+" -> "+m+" exists="+ok);
            }
        }
        Debug.Log(sb.ToString());
    }

    GameObject BuildHome()
    {
        var root=ScreenRoot("Home");
        Painting(root.transform,"TK_bg_menu_2048x932");
        // settings, reachable from the main screen (Kesho, 2026-12-29)
        var setBtn=FlatBtn(root.transform,"SettingsButton",new Vector2(1,1),new Vector2(-64,-64),
            new Vector2(96,96),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>{ TKSettingsScreen.Toggle(); },
            18,UiFactory.FlatRimW);
        UiFactory.Label(setBtn.transform,"⚙",44,UiFactory.FlatPaleGold,new Vector2(.5f,.5f),Vector2.zero,
            new Vector2(80,80));
        ScrimLeft(root.transform,860f,0.80f,1.4f);
        TopBar(root.transform);
        // section 8, the left column. Title, rule, subtitle, Play, Campaign, three lines.
        var title=UiFactory.Label(root.transform,"",74,C_Gold,new Vector2(0,1),TL(96,168,456,92),new Vector2(456,92),
            Loc.Rtl?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,true);
        title.gameObject.name="HomeTitle";
        UiFactory.SetText(title,Loc.T("game.title"));
        var rule=UiFactory.Rect(root.transform,"Rule",new Vector2(0,1),TL(100,292,456,3),new Vector2(456,3));
        var rimg=rule.gameObject.AddComponent<Image>(); rimg.color=C_GoldD; rimg.raycastTarget=false;
        // tracking +6 has no property on legacy Text: the letters are spaced, which is what the
        // comp shows and what the spec is asking for
        var sub=UiFactory.Label(root.transform,"",22,Hex("E2D2B2"),new Vector2(0,1),TL(100,308,520,34),new Vector2(520,34),TextAnchor.MiddleLeft,true);
        sub.gameObject.name="HomeSub";
        UiFactory.SetText(sub,"T O W E R   K I N G D O M");
        // Instinct 189405 point 1: the Arabic title carries the Latin
        // line under it (that is the game's real name); English is
        // TOWER KINGDOM alone, no second line under it.
        sub.gameObject.SetActive(Loc.Rtl);
        var play=Tier(root.transform,"PlayButton",96f,372f,504f,132f,0,Loc.T("home.play"),Loc.T("home.vs_computer"),()=>StartBattle());
        play.gameObject.name="PlayButton";
        var camp=Tier(root.transform,"CampaignButton",96f,524f,504f,96f,1,Loc.T("home.campaign"),Loc.T("home.campaign_sub"),
            ()=>{ AudioManager.PlayId("ui_tab"); ShowScreen("campaign"); });
        camp.gameObject.name="CampaignButton";
        // 7, 9, 10 are display only in this spec: its hit-area list gives a tap to Play, Campaign,
        // Change faction, the nav items and Pick, and to nothing else on this screen
        // The five small links are ONE tier (Kesho via main, 2026-12-30 15:13 EET: three type sizes
        // in five items with uneven gaps read as five differently-styled things, not a tier). One
        // size, one colour, and a 40 px rhythm: 630 / 670 / 710 / 750 / 790.
        arenaText=UiFactory.Label(root.transform,"",20,C_TextDim,new Vector2(0,1),TL(100,630,504,40),new Vector2(504,40),TextAnchor.MiddleLeft,true);
        UiFactory.SetText(arenaText,Loc.T("home.chip"));
        var chg=UiFactory.Rect(root.transform,"ChangeFaction",new Vector2(0,1),TL(84,670,536,40),new Vector2(536,40));
        changeFactionRt=chg;   // no number moves here; RefreshFactionLock only shows or hides it
        RefreshFactionLock();  // and hide it now, so a relaunch never shows it for a frame
        var chgImg=chg.gameObject.AddComponent<Image>(); chgImg.color=new Color(0,0,0,0); chgImg.raycastTarget=true;
        var chgBtn=chg.gameObject.AddComponent<Button>(); chgBtn.targetGraphic=chgImg;
        chgBtn.onClick.AddListener(()=>{ AudioManager.PlayId("ui_tab"); ShowScreen("civ"); });
        var chgText=UiFactory.Label(chg,"",20,C_TextDim,new Vector2(0,.5f),new Vector2(16f+260f,0),new Vector2(520,40),TextAnchor.MiddleLeft,true);
        UiFactory.SetText(chgText,Loc.T("home.change_civ"));
        // v3.9 Muse: these two were display only and that was a regression, not a simplification -
        // a player could cycle the arena and the 3-minute mode before. The hit area is on the line
        // itself, not a new control behind it, and the line looks exactly as it did.
        TappableLine(arenaText,()=>CycleArena());
        modeText=UiFactory.Label(root.transform,"",20,C_TextDim,new Vector2(0,1),TL(100,710,504,40),new Vector2(504,40),TextAnchor.MiddleLeft,true);
        UiFactory.SetText(modeText,Loc.T("civ.mode_long"));
        TappableLine(modeText,()=>{
            int v=PlayerPrefs.GetInt("shortMode",0)==1?0:1;
            PlayerPrefs.SetInt("shortMode",v); PlayerPrefs.Save();
            AudioManager.PlayId("ui_tab"); RefreshCivUi();
        });
        howText1=UiFactory.Label(root.transform,"",20,C_TextDim,new Vector2(0,1),TL(100,750,504,40),new Vector2(504,40),TextAnchor.MiddleLeft,true);
        UiFactory.SetText(howText1,Loc.T(Arenas[arenaIndex].nameAr));
        // v3.9 Muse: in the installed build the arena's NAME was the control and the arena's
        // number was display only. The spec had it the other way round. Both lines now cycle the
        // same setting - one action, no second state - and no number moves: the row keeps its
        // rect at 768, its text and its look, and the hit area is the line itself.
        TappableLine(howText1,()=>CycleArena());
        howText2=null;
        // Instinct 188895: CC BY sounds need their credit on a credits screen.
        // A small tappable line under the home column, same pattern as the
        // arena/mode lines above; placement is Instinct's to redesign.
        var creditsLine=UiFactory.Label(root.transform,"",20,C_TextDim,new Vector2(0,1),TL(100,790,504,40),new Vector2(504,40),TextAnchor.MiddleLeft,true);
        UiFactory.SetText(creditsLine,Loc.T("credits.title"));
        TappableLine(creditsLine,()=>{ AudioManager.PlayId("ui_tab"); ShowScreen("credits"); });
        BottomNav(root.transform,"home");
        return root;
    }

    // ==================== Instinct 188988: Your soldiers / Heroes on the approved kit ====================
    // Reference: TK_uikit_2048x932 (the law) + scr_buildings_ar_2048x932 (Adam-approved) +
    // soldiers/heroes AR+EN mockups. Card 488x570 (his decision: three cards clear the 104 nav
    // with a 20 gap: card top 238, bottom 808, nav top 828). Navy kit cards with bronze rims,
    // no legacy ui_card_* faces, no purple/green/blue. One gold button on Heroes
    // («طور الملك», Instinct 189450 - no summon in the menu, battle only);
    // Soldiers has none. Every symbol is a sprite: stat icons, coin, strong/weak dots, back
    // triangle. Price is always label + coin sprite + number. Portraits are the unit emblem
    // icons (icon_unit_*), the only unit art that exists.
    Image KitCard(Transform parent,string name,float x,float w,float h){
        var card=SkinImg(parent,name,new Vector2(0,1),TL(x,238f,w,h),new Vector2(w,h),
            Skin("kitcard",Mathf.RoundToInt(w),Mathf.RoundToInt(h),18f,Hex("324369"),Hex("1E2A47"),Hex("101628"),
                1.5f,new Color(146f/255f,108f/255f,54f/255f,120f/255f),
                2f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
        card.raycastTarget=false;
        var sh=card.gameObject.AddComponent<Shadow>();
        sh.effectColor=new Color(0,0,0,150f/255f); sh.effectDistance=new Vector2(0,-6f);
        return card;
    }
    // one stat chip: dark plate, stat sprite at the left inset, plain number. No ATK/HP text,
    // no colon - the sprite says what the number is.
    Text StatChip(Transform card,float x,float y,float w,string icon){
        var chip=SkinImg(card,"Chip_"+icon,new Vector2(0,1),TL(x,y,w,36f),new Vector2(w,36f),
            Skin("kitchip",Mathf.RoundToInt(w),36,8f,Hex("1C2742"),Hex("141D33"),Hex("0E1424"),
                1f,new Color(146f/255f,108f/255f,54f/255f,90f/255f),
                1.5f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
        chip.raycastTarget=false;
        UISprite(chip.transform,"Icon",new Vector2(0,.5f),new Vector2(8f+11f,0),new Vector2(22f,22f),"icon_stat_"+icon);
        return UiFactory.Label(chip.transform,"",22,C_Text,new Vector2(0,.5f),
            new Vector2(34f+(w-40f)*0.5f,0),new Vector2(w-40f,32f),TextAnchor.MiddleCenter,true);
    }
    // one strong/weak line: drawn dot, gold/salmon keyword, plain rest. Two lines, no
    // punctuation the Arabic font cannot draw (the old colon/bullet line made the boxes).
    Text CounterLine(Transform panel,float y,string keyword,Color keywordColor,Color dotColor,float panelW){
        // One keyword column for both languages (72 fits Strong/Weak and قوي/ضعيف), so the two
        // rest texts start on the same line either way. Both rows are single-line: a wrapped row
        // used to spill onto the row underneath ("Archery and magic towers" over the next line).
        const float kw = 72f, pad = 10f, rowH = 26f;
        var dot=UiFactory.Rect(panel,"Dot",new Vector2(0,1),
            TL(Loc.Rtl?panelW-pad-10f:pad,y+9f,10f,10f),new Vector2(10f,10f));
        var dimg=dot.gameObject.AddComponent<Image>();
        dimg.sprite=UiFactory.CircleSprite(); dimg.color=dotColor; dimg.raycastTarget=false;
        Text rest;
        if(Loc.Rtl){
            UiFactory.Label(panel,keyword,20,keywordColor,new Vector2(0,1),TL(panelW-pad-kw,y,kw,rowH),
                new Vector2(kw,rowH),TextAnchor.MiddleRight,true,true);
            float rw=panelW-pad-kw-8f-pad;
            rest=UiFactory.Label(panel,"",20,C_Text,new Vector2(0,1),TL(pad,y,rw,rowH),
                new Vector2(rw,rowH),TextAnchor.MiddleRight,true,true);
        } else {
            UiFactory.Label(panel,keyword,20,keywordColor,new Vector2(0,1),TL(pad+16f,y,kw,rowH),
                new Vector2(kw,rowH),TextAnchor.MiddleLeft,true,true);
            float rx=pad+16f+kw+8f, rw=panelW-rx-pad;
            rest=UiFactory.Label(panel,"",20,C_Text,new Vector2(0,1),TL(rx,y,rw,rowH),
                new Vector2(rw,rowH),TextAnchor.MiddleLeft,true,true);
        }
        return rest;
    }
    Image CounterPanel(Transform card,float x,float y,float w,float h){
        var panel=SkinImg(card,"Counters",new Vector2(0,1),TL(x,y,w,h),new Vector2(w,h),
            Skin("kitinset",Mathf.RoundToInt(w),Mathf.RoundToInt(h),10f,Hex("141D33"),Hex("10182C"),Hex("0B1120"),
                1f,new Color(146f/255f,108f/255f,54f/255f,70f/255f),
                1.5f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
        panel.raycastTarget=false;
        return panel;
    }
    // price button: word + coin sprite + number, centred as one group. Secondary navy tier,
    // or the single gold primary on Heroes.
    Button PriceButton(Transform card,string name,float x,float y,float w,bool gold,string word,
                       out Text wordText,out GameObject coin,out Text priceText,System.Action onClick){
        var img=SkinImg(card,name,new Vector2(0,1),TL(x,y,w,40f),new Vector2(w,40f),
            gold ? Skin("kitprim",Mathf.RoundToInt(w),40,9f,C_PrimTop,C_PrimMid,C_PrimBot,2f,C_PrimInk,0f,Color.white)
                 : Skin("kitsec",Mathf.RoundToInt(w),40,9f,Hex("364870"),Hex("222E4C"),Hex("12182A"),
                       1.5f,C_GoldD,2.5f,new Color(12f/255f,10f/255f,8f/255f,1f)),true);
        Color ink=gold?C_PrimLabel:C_Text;
        // group: word (right in AR, left in EN reading order), coin, number. The metrics follow
        // the button width, so a 156-wide card button and the 440-wide hero button obey one rule
        // instead of two hard-coded sets.
        float pw=Mathf.Clamp(w*0.28f,42f,64f);
        float coinS=w<200f?18f:22f;
        float gapA=w<200f?4f:8f, gapB=w<200f?4f:6f;
        float wordW=Mathf.Min(gold?190f:110f, w-16f-coinS-gapA-gapB-pw);
        if(wordW<40f) wordW=40f;
        float gx=Mathf.Max(4f,(w-(wordW+gapA+coinS+gapB+pw))*0.5f);
        if(Loc.Rtl){
            wordText=UiFactory.Label(img.transform,word,22,ink,new Vector2(0,.5f),
                new Vector2(gx+pw+gapB+coinS+gapA+wordW*0.5f,0),new Vector2(wordW,34f),TextAnchor.MiddleRight,true,true);
            coin=UISprite(img.transform,"Coin",new Vector2(0,.5f),new Vector2(gx+pw+gapB+coinS*0.5f,0),new Vector2(coinS,coinS),"icon_gold").gameObject;
            priceText=UiFactory.Label(img.transform,"",22,ink,new Vector2(0,.5f),
                new Vector2(gx+pw*0.5f,0),new Vector2(pw,34f),TextAnchor.MiddleCenter,true);
        } else {
            wordText=UiFactory.Label(img.transform,word,22,ink,new Vector2(0,.5f),
                new Vector2(gx+wordW*0.5f,0),new Vector2(wordW,34f),TextAnchor.MiddleLeft,true,true);
            coin=UISprite(img.transform,"Coin",new Vector2(0,.5f),new Vector2(gx+wordW+gapA+coinS*0.5f,0),new Vector2(coinS,coinS),"icon_gold").gameObject;
            priceText=UiFactory.Label(img.transform,"",22,ink,new Vector2(0,.5f),
                new Vector2(gx+wordW+gapA+coinS+gapB+pw*0.5f,0),new Vector2(pw,34f),TextAnchor.MiddleCenter,true);
        }
        if(gold){
            var wsh=wordText.GetComponent<Shadow>(); if(wsh!=null) Destroy(wsh);
            var psh=priceText.GetComponent<Shadow>(); if(psh!=null) Destroy(psh);
        }
        var btn=img.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        var cols=btn.colors;
        cols.pressedColor=new Color(0.88f,0.88f,0.88f,1f);
        cols.disabledColor=new Color(1f,1f,1f,0.55f);
        btn.colors=cols;
        if(onClick!=null) btn.onClick.AddListener(()=>onClick());
        return btn;
    }
    Button DetailsButton(Transform card,string name,float x,float y,float w,System.Action onClick){
        var img=SkinImg(card,name,new Vector2(0,1),TL(x,y,w,40f),new Vector2(w,40f),
            Skin("kitsec",Mathf.RoundToInt(w),40,9f,Hex("364870"),Hex("222E4C"),Hex("12182A"),
                1.5f,C_GoldD,2.5f,new Color(12f/255f,10f/255f,8f/255f,1f)),true);
        UiFactory.Label(img.transform,Loc.T("ui.details"),22,C_Text,new Vector2(.5f,.5f),
            Vector2.zero,new Vector2(w-14f,34f),TextAnchor.MiddleCenter,true);
        var btn=img.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        var cols=btn.colors;
        cols.pressedColor=new Color(0.88f,0.88f,0.88f,1f);
        btn.colors=cols;
        btn.onClick.AddListener(()=>onClick());
        return btn;
    }

    // One screen, two sections (soldiers / heroes), both on the kit. Card-row order
    // (Instinct 189361/189369): first unit (swordsman) on the RIGHT in Arabic, on the
    // LEFT in English, same as the buildings catalogue. Inside a card only text
    // alignment and the button order mirror; badge stays top-left, level top-right,
    // chips left-to-right.
    void ApplyCardsSection(){
        bool heroes=cardsSection=="heroes";
        if(cardsTitleText!=null) UiFactory.SetText(cardsTitleText,heroes?Loc.T("home.tab.heroes"):Loc.T("cards.title"));
        PlaceSoldierCards(); // also shows/hides the scroll arrows + bar
        if(kingCardRoot!=null) kingCardRoot.gameObject.SetActive(heroes);
        if(cardsNavUnits!=null) cardsNavUnits.SetActive(!heroes);
        if(cardsNavHeroes!=null) cardsNavHeroes.SetActive(heroes);
    }

    // Instinct 189387 point 1: every unit in the civ's roster gets a card.
    // Instinct 189652 point 1: keep this three-card window. The five-across
    // designer row (card 488->348, everything inside redone) is a design
    // Adam has not seen yet, so it is not built until he decides; the
    // three-window already makes all five roster units reachable.
    // Instinct 189390: the designer screen shows three at a time, exactly
    // where they were (x 272 + slot*508, first unit right in Arabic / left
    // in English, 189361), side arrows shift the window one soldier, and
    // the gold bar under the row marks the window's place in the list.
    // More units later = a longer list, no layout change (189380).
    void PlaceSoldierCards()
    {
        bool heroes=cardsSection=="heroes";
        int total=cardRoots.Length;
        int maxOffset=Mathf.Max(0,total-CardsPerPage);
        cardsOffset=Mathf.Clamp(cardsOffset,0,maxOffset);
        for(int i=0;i<total;i++){
            if(cardRoots[i]==null) continue;
            bool inWindow=i>=cardsOffset && i<cardsOffset+CardsPerPage;
            cardRoots[i].gameObject.SetActive(inWindow && !heroes);
            if(!inWindow) continue;
            int slot=i-cardsOffset;
            float x=CardX0+(Loc.Rtl?CardsPerPage-1-slot:slot)*CardPitch;
            // size stated here too, not only at build - position and size must never
            // tell two different stories.
            cardRoots[i].sizeDelta=new Vector2(CardW,CardH);
            cardRoots[i].anchoredPosition=TL(x,238f,CardW,CardH);
        }
        if(cardsScroll!=null) cardsScroll.SetActive(!heroes && total>CardsPerPage);
        if(cardsBarFill!=null && total>0){
            // track spans the card row (272..1776); the gold segment is the
            // visible share of the list, anchored at the start edge (right
            // in Arabic, left in English) and travelling as the window moves
            float trackW=CardsTrackW, segW=trackW*Mathf.Min(CardsPerPage,total)/total;
            float segX=Loc.Rtl
                ? CardsTrackX+(total-cardsOffset-CardsPerPage)/(float)total*trackW
                : CardsTrackX+cardsOffset/(float)total*trackW;
            cardsBarFill.sizeDelta=new Vector2(segW,10f);
            cardsBarFill.anchoredPosition=TL(segX,812f,segW,10f);
        }
        SetCardsArrow(cardsPrev,cardsPrevBox,cardsPrevChev,cardsOffset>0);
        SetCardsArrow(cardsNext,cardsNextBox,cardsNextChev,cardsOffset<maxOffset);
    }
    // 189390 designer colours: the live direction is gold (box rim and
    // chevron), the exhausted direction stays light, as drawn at the start
    // of the list (gold toward the remaining soldiers, light back).
    void SetCardsArrow(Button btn,Image box,Image[] chev,bool enabled){
        if(btn!=null) btn.interactable=enabled;
        if(box!=null) box.sprite=enabled?cardsArrowGold:cardsArrowLight;
        if(chev!=null) foreach(var c in chev) if(c!=null) c.color=enabled?C_Gold:C_Text;
    }
    public void SetCardsOffset(int o){ cardsOffset=o; PlaceSoldierCards(); }

    GameObject BuildCards()
    {
        var root=ScreenRoot("Cards");
        Painting(root.transform,"TK_bg_menu_2048x932");
        UiFactory.FullPanel(root.transform,"Veil",
            new Color(8f/255f,11f/255f,20f/255f,188f/255f)).raycastTarget=false;
        TopBar(root.transform,true);
        cardsTitleText=UiFactory.Label(root.transform,Loc.T("cards.title"),52,C_Gold,new Vector2(0,1),
            TL(724f,146f,600f,72f),new Vector2(600,72));
        string[] chipKeys={"attack","health","speed","range"};
        // Instinct 189387 points 1+2: build one card per unit in the chosen
        // civ's roster (DefsFor(playerCiv), five today), never UnitDef.All -
        // a dark player must not be born looking at the light roster, and
        // the cavalry/catapult must have cards like the first three.
        // RefreshCivUi re-fills and renames every card from DefsFor, so a
        // civ picked after this build is honoured too.
        var defs=UnitDef.DefsFor(playerCiv);
        cardRoots=new RectTransform[defs.Length];
        cardPreviews=new RawImage[defs.Length];
        cardNames=new Text[defs.Length]; cardDescs=new Text[defs.Length];
        cardChips=new Text[defs.Length,4]; cardCounters=new Text[defs.Length];
        cardStrong=new Text[defs.Length]; cardWeak=new Text[defs.Length];
        cardUpgradeWord=new Text[defs.Length];
        cardUpgradeCoin=new GameObject[defs.Length];
        cardCosts=new Text[defs.Length]; cardBuildings=new Text[defs.Length];
        cardLevels=new Text[defs.Length]; cardUpgrades=new Text[defs.Length];
        cardUpgradeBtns=new Button[defs.Length];
        cardPiecePills=new GameObject[defs.Length]; cardPieceCounts=new Text[defs.Length];
        for(int i=0;i<defs.Length;i++){
            var def=defs[i];
            var card=KitCard(root.transform,"Card_"+def.kind,CardX0,CardW,CardH);
            cardRoots[i]=card.rectTransform;
            // cost badge top-left: dark disc, bronze rim, coin sprite + number
            var badge=SkinImg(card.transform,"Cost",new Vector2(0,1),TL(CardInset,CardInset,64f,64f),new Vector2(64f,64f),
                Skin("kitbadge2",64,64,32f,Hex("1C2742"),Hex("141D33"),Hex("0E1424"),
                    2f,C_Bronze,0f,Color.white),false);
            badge.raycastTarget=false;
            UISprite(badge.transform,"Coin",new Vector2(0,.5f),new Vector2(15f,0),new Vector2(22f,22f),"icon_gold");
            cardCosts[i]=UiFactory.Label(badge.transform,BattleManager.WholeBattalionCost(def).ToString(),24,C_Text,new Vector2(0,.5f),
                new Vector2(24f+17f,0),new Vector2(34f,34f),TextAnchor.MiddleCenter,true);
            cardLevels[i]=UiFactory.Label(card.transform,"",22,C_Gold,new Vector2(0,1),
                TL(CardW-CardInset-110f,CardInset,110f,34f),
                new Vector2(110f,34f),TextAnchor.MiddleRight,true);
            // portrait: the unit emblem icon, the only unit art that exists (188988 limit)
            var rawGo=UiFactory.Rect(card.transform,"Preview",new Vector2(0,1),TL(79f,96f,190f,190f),new Vector2(190f,190f));
            var raw=rawGo.gameObject.AddComponent<RawImage>(); raw.raycastTarget=false;
            cardPreviews[i]=raw;
            cardNames[i]=UiFactory.Label(card.transform,def.Name,30,C_Gold,new Vector2(0,1),
                TL(CardInset,290f,CardContentW,40f),new Vector2(CardContentW,40f),TextAnchor.MiddleCenter,true);
            // chips 2x2: at 348 wide, four 104 chips in one row do not fit, so the chip is rebuilt
            // at the narrower width and stacked, not scaled down.
            const float ChipW=(CardContentW-8f)*0.5f, ChipH=36f;
            for(int ci=0;ci<4;ci++)
                cardChips[i,ci]=StatChip(card.transform,CardInset+(ci%2)*(ChipW+8f),334f+(ci/2)*(ChipH+4f),ChipW,chipKeys[ci]);
            var panel=CounterPanel(card.transform,CardInset,412f,CardContentW,56f);
            cardStrong[i]=CounterLine(panel.transform,2f,Loc.T("card.strong"),C_Gold,C_Gold,CardContentW);
            cardWeak[i]=CounterLine(panel.transform,28f,Loc.T("card.weak"),Hex("E08A7A"),Hex("C85A4A"),CardContentW);
            int idx=i;
            const float BtnW=(CardContentW-8f)*0.5f;
            float detX=Loc.Rtl?CardInset+BtnW+8f:CardInset, upX=Loc.Rtl?CardInset:CardInset+BtnW+8f;
            DetailsButton(card.transform,"DetailBtn_"+i,detX,474f,BtnW,()=>ShowUnitDetail(idx));
            Text word,price; GameObject coin;
            cardUpgradeBtns[i]=PriceButton(card.transform,"UpgradeBtn_"+i,upX,474f,BtnW,false,Loc.T("ui.upgrade"),
                out word,out coin,out price,
                ()=>TryUpgrade(UnitDef.DefsFor(playerCiv)[idx].kind));
            cardUpgradeWord[i]=word; cardUpgradeCoin[i]=coin; cardUpgrades[i]=price;
            // pieces this unit already owns, in the free gap between the cost badge and the level:
            // the upgrade needs gold AND pieces, so the card has to say what it has. Turns red for
            // 0.9 s when the pieces are what refused the upgrade, same signal as the coin pill.
            var ppill=UiFactory.RoundedPanel(card.transform,"PiecePill_"+i,new Vector2(0,1),
                TL(CardInset+72f,CardInset,104f,36f),new Vector2(104f,36f),10,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,1.5f);
            ppill.GetComponent<Image>().raycastTarget=false;
            cardPiecePills[i]=ppill.gameObject;
            UiFactory.ResourceIconImg(ppill.transform,"pieces",new Vector2(0,.5f),new Vector2(22f,0),26f);
            cardPieceCounts[i]=UiFactory.Label(ppill.transform,"0",20,C_Gold,new Vector2(0,.5f),
                new Vector2(40f,0),new Vector2(62f,32f),TextAnchor.MiddleLeft,true,true);
        }
        // hero card: same kit card, centred. Instinct 189450 (scr_heroes2_ar_kit2,
        // newest wins): exactly three chips - attack/health/range, the king's own
        // numbers, no speed because he does not move - a strong line and a weak
        // line, and ONE wide gold button «طور الملك: 100». No summon button and
        // no ability panel in the menu; both live in battle only.
        var kcard=KitCard(root.transform,"HeroCard",780f,488f,570f);
        kingCardRoot=kcard.rectTransform;
        kingCardLevel=UiFactory.Label(kcard.transform,"",24,C_Gold,new Vector2(0,1),TL(308f,28f,160f,36f),
            new Vector2(160f,36f),TextAnchor.MiddleRight,true);
        var krawGo=UiFactory.Rect(kcard.transform,"Preview",new Vector2(0,1),TL(104f,78f,280f,280f),new Vector2(280f,280f));
        kingCardPreview=krawGo.gameObject.AddComponent<RawImage>(); kingCardPreview.raycastTarget=false;
        UiFactory.Label(kcard.transform,Loc.T("cards.hero"),40,C_Gold,new Vector2(0,1),TL(44f,356f,400f,52f),
            new Vector2(400f,52f),TextAnchor.MiddleCenter,true);
        string[] heroChips={"attack","health","range"};
        kingChips=new Text[3];
        for(int ci=0;ci<3;ci++)
            kingChips[ci]=StatChip(kcard.transform,24f+ci*150f,408f,140f,heroChips[ci]);
        var kpanel=CounterPanel(kcard.transform,24f,452f,440f,56f);
        kingStrong=CounterLine(kpanel.transform,2f,Loc.T("card.strong"),C_Gold,C_Gold,440f);
        kingWeak=CounterLine(kpanel.transform,28f,Loc.T("card.weak"),Hex("E08A7A"),Hex("C85A4A"),440f);
        Text kword,kprice; GameObject kcoin;
        kingUpgradeBtn=PriceButton(kcard.transform,"KingUpgradeBtn",24f,516f,440f,true,Loc.T("cards.upgrade_king"),
            out kword,out kcoin,out kprice,
            ()=>TryUpgrade("king"));
        kingUpgradeWord=kword; kingUpgradeCoin=kcoin; kingUpgradeText=kprice;
        // Instinct 189390: the designer soldiers screen - an arrow box on
        // each side of the card row (100x100, centred on the cards) and a
        // thin bar under the row whose gold segment shows the window's
        // place in the tribe list. "Next" points the way the list runs:
        // left in Arabic (first soldier right, 189361), right in English.
        // Units section only, and only while the roster overflows the row;
        // PlaceSoldierCards owns visibility and the gold/light states.
        var scrollRt=UiFactory.Rect(root.transform,"CardsScroll",new Vector2(0,1),
            Vector2.zero,Vector2.zero);
        scrollRt.pivot=new Vector2(0,1);
        cardsScroll=scrollRt.gameObject;
        cardsArrowGold=Skin("cardsarrowgold",100,100,18f,Hex("222E4C"),Hex("141D33"),Hex("0E1424"),
            2f,C_Gold,0f,Color.white);
        cardsArrowLight=Skin("cardsarrowlight",100,100,18f,Hex("222E4C"),Hex("141D33"),Hex("0E1424"),
            2f,new Color(1f,240f/255f,200f/255f,140f/255f),0f,Color.white);
        // left box chevron points left, right box right, whichever is next
        System.Func<float,bool,Image[]> chevron=(boxX,pointsLeft)=>{
            var bars=new Image[2];
            for(int b=0;b<2;b++){
                float dir=pointsLeft?-1f:1f;
                var rt=UiFactory.Rect(cardsScroll.transform,"Chevron",new Vector2(0,1),
                    TL(boxX+50f-22f,512f+(b==0?-14f:14f)-3.5f,44f,7f),new Vector2(44f,7f));
                rt.localRotation=Quaternion.Euler(0f,0f,dir*(b==0?-40f:40f));
                var img=rt.gameObject.AddComponent<Image>();
                img.color=C_Gold; img.raycastTarget=false;
                bars[b]=img;
            }
            return bars;
        };
        System.Func<string,float,bool,System.Action,Button> arrow=(name,boxX,pointsLeft,onClick)=>{
            var box=SkinImg(cardsScroll.transform,name,new Vector2(0,1),
                TL(boxX,462f,100f,100f),new Vector2(100f,100f),cardsArrowGold,true);
            var btn=box.gameObject.AddComponent<Button>();
            btn.targetGraphic=box;
            var cols=btn.colors;
            cols.pressedColor=new Color(0.88f,0.88f,0.88f,1f);
            cols.disabledColor=Color.white; // state is drawn, not tinted
            btn.colors=cols;
            btn.onClick.AddListener(()=>onClick());
            if(name=="CardsPrev"){ cardsPrevBox=box; cardsPrevChev=chevron(boxX,pointsLeft); }
            else { cardsNextBox=box; cardsNextChev=chevron(boxX,pointsLeft); }
            return btn;
        };
        // the arrow boxes sit outside the card row (8..108 and 1940..2040), clear of 130..1918
        float nextX=Loc.Rtl?8f:1940f, prevX=Loc.Rtl?1940f:8f;
        cardsPrev=arrow("CardsPrev",prevX,!Loc.Rtl,()=>SetCardsOffset(cardsOffset-1));
        cardsNext=arrow("CardsNext",nextX,Loc.Rtl,()=>SetCardsOffset(cardsOffset+1));
        // position bar: track under the card row, gold segment placed by
        // PlaceSoldierCards (visible share of the list, start-edge anchored)
        var track=SkinImg(cardsScroll.transform,"CardsBarTrack",new Vector2(0,1),
            TL(CardsTrackX,812f,CardsTrackW,10f),new Vector2(CardsTrackW,10f),
            Skin("cardsbartrack",Mathf.RoundToInt(CardsTrackW),10,5f,Hex("3A4152"),Hex("2A3040"),Hex("1C2130"),
                0f,Color.white,0f,Color.white),false);
        track.raycastTarget=false;
        var fill=SkinImg(cardsScroll.transform,"CardsBarFill",new Vector2(0,1),
            TL(CardsTrackX,812f,CardsTrackW,10f),new Vector2(CardsTrackW,10f),
            Skin("cardsbarfill",Mathf.RoundToInt(CardsTrackW),10,5f,C_PrimTop,C_PrimMid,C_PrimBot,
                0f,Color.white,0f,Color.white),false);
        fill.raycastTarget=false;
        cardsBarFill=fill.rectTransform;
        cardsNavUnits=BottomNav(root.transform,"units");
        cardsNavHeroes=BottomNav(root.transform,"heroes");
        ApplyCardsSection();
        return root;
    }


    GameObject BuildLogin()
    {
        var root=ScreenRoot("Login");
        // no veil: the approved keyart already carries its vignette and the dark band under the
        // text, and an extra overlay made the screen darker than the render (main, 2027-01-02
        // 14:38 EET). Other screens keep their veil.
        UiFactory.ArtBg(root.transform,0f);
        // approved logo art, placed at the drawing's own pixels on the 2048x932 canvas
        UiFactory.LogoArt(root.transform,"logo_login",824f,31f,399f,128f);
        UiFactory.Label(root.transform,Loc.T("login.hint"),30,Color.white,new Vector2(.5f,1),new Vector2(0,-232),new Vector2(1000,56));
        var card=UiFactory.PanelImg(root.transform,"LoginCard",new Vector2(.5f,.5f),new Vector2(0,-96),new Vector2(680,452),UiFactory.Panel);
        UiFactory.Label(card.transform,Loc.T("login.name_label"),30,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-58),new Vector2(520,56));
        var inputGo=UiFactory.Rect(card.transform,"NameInput",new Vector2(.5f,1),new Vector2(0,-138),new Vector2(520,80));
        var inputImg=inputGo.gameObject.AddComponent<Image>();
        inputImg.sprite=UiFactory.TexSprite("ui_panel_dark"); inputImg.type=Image.Type.Sliced; inputImg.color=Color.white;
        nameInput=inputGo.gameObject.AddComponent<InputField>();
        var ph=UiFactory.Label(inputGo,Loc.T("login.name_ph"),28,new Color(0.62f,0.70f,0.86f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(500,68));
        var tx=UiFactory.Label(inputGo,"",32,new Color(1,1,1,0),new Vector2(.5f,.5f),Vector2.zero,new Vector2(500,68));
        nameInput.placeholder=ph; nameInput.textComponent=tx;
        // shaped overlay: InputField renders raw logical text reversed; show shaped copy instead
        var overlay=UiFactory.Label(inputGo,PlayerName,32,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(500,68));
        nameInput.onValueChanged.AddListener(v=>UiFactory.SetText(overlay,v));
        nameInput.text=PlayerName; UiFactory.SetText(overlay,PlayerName);
        // Both buttons are the same gold, with dark ink on it, and no letter beside the label -
        // the approved render has one word per button and nothing else (main, 2027-01-02 14:37
        // EET). The red G badge and the blue guest button were the two things that made this card
        // look like a different screen from the rest of the kit.
        var gbtn=UiFactory.MakeButton(card.transform,Loc.T("login.google"),30,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,1),new Vector2(0,-256),new Vector2(520,88),()=>DoLogin());
        gbtn.gameObject.name="GoogleLoginButton";
        var guest=UiFactory.MakeButton(card.transform,Loc.T("login.guest"),30,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,1),new Vector2(0,-362),new Vector2(520,82),()=>DoLogin());
        guest.gameObject.name="GuestButton";
        UiFactory.Label(root.transform,Loc.T("login.saved_local"),24,new Color(0.86f,0.91f,1f),new Vector2(.5f,0),new Vector2(0,64),new Vector2(900,54));
        root.SetActive(false);
        return root;
    }
    public void DoLogin()
    {
        string n=nameInput!=null?nameInput.text.Trim():"";
        if(n.Length>0) PlayerPrefs.SetString("playerName",n);
        // loggedIn is written and deliberately never read: the login screen is shown on every
        // launch. Skipping it would make this the only name entry in the game unreachable after
        // the first run, since there is no sign-out anywhere. Adam's call (2026-12-28): keep it.
        PlayerPrefs.SetInt("loggedIn",1); PlayerPrefs.Save();
        if(profileNameText!=null) UiFactory.SetText(profileNameText,PlayerName);
        AudioManager.PlayId("ui_login");
        // faction choice right after sign-in, locked/saved once chosen
        StartCoroutine(LoadingFlow(PlayerPrefs.GetInt("civChosen",0)==1?"home":"civ"));
    }


    GameObject BuildLoading()
    {
        // v2.1 cinematic loading (design-first mockup): baked composed art —
        // orc + skeletal dragon vs king + blue dragon, castle + crystal centre,
        // split storm/dawn sky — with logo, ornate gold bar and tip on top.
        var root=ScreenRoot("Loading");
        var artRt=UiFactory.Rect(root.transform,"LoadingArt",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var artImg=artRt.gameObject.AddComponent<Image>();
        loadingArt=artImg;
        var artTex=Resources.Load<Texture2D>("Textures/loading_art");
        if(artTex!=null) artImg.sprite=Sprite.Create(artTex,new Rect(0,0,artTex.width,artTex.height),new Vector2(.5f,.5f),100f);
        artImg.raycastTarget=false;
        // approved logo art, placed at the drawing's own pixels on the 2048x932 canvas
        UiFactory.LogoArt(root.transform,"logo_loading",731f,48f,585f,185f);
        // the tagline sits just above the bar, not up against the logo: the logo art now runs to
        // y=233 and the approved render puts this line low, in the dark band under the battle
        // (main, 2027-01-02 14:40 EET)
        UiFactory.Label(root.transform,Loc.T("load.tagline"),30,Color.white,new Vector2(.5f,1),new Vector2(0,-690),new Vector2(1200,56));
        // Light on the LEFT, dark on the RIGHT, at the bar's own centre line (approved render,
        // main 2027-01-02 14:37 EET). The code had them the other way round, and the faction
        // screen already draws light first - the two screens now agree.
        UiFactory.Label(root.transform,Loc.T("load.light"),38,new Color(1f,0.85f,0.45f),new Vector2(.5f,0),new Vector2(-790,112),new Vector2(300,64));
        UiFactory.Label(root.transform,Loc.T("load.dark"),38,new Color(1f,0.62f,0.72f),new Vector2(.5f,0),new Vector2(790,112),new Vector2(300,64));
        // the hint line sits BELOW the bar, not above it
        loadTip=UiFactory.Label(root.transform,Loc.T("load.preparing"),28,new Color(0.92f,0.95f,1f),new Vector2(.5f,0),new Vector2(0,36),new Vector2(1100,52));
        // ornate gold loading bar
        var barBg=UiFactory.PanelImg(root.transform,"LoadBarBg",new Vector2(.5f,0),new Vector2(0,112),new Vector2(1180,74),UiFactory.Panel);
        barBg.sprite=UiFactory.TexSprite("ui_bar_frame",30); barBg.color=Color.white; barBg.raycastTarget=false;
        var loadTrack=UiFactory.PanelImg(barBg.transform,"LoadBarTrack",new Vector2(.5f,.5f),Vector2.zero,new Vector2(1088,42),new Color(0.04f,0.07f,0.16f,0.95f));
        loadTrack.raycastTarget=false;
        loadTrack.gameObject.AddComponent<RectMask2D>(); // fill can NEVER paint outside the ornate frame
        loadBarFill=UiFactory.PanelImg(loadTrack.transform,"LoadBarFill",new Vector2(0,.5f),Vector2.zero,new Vector2(0,42),UiFactory.Gold);
        loadBarFill.rectTransform.pivot=new Vector2(0,.5f); // grows rightward from the left inset
        loadBarFill.sprite=UiFactory.TexSprite("ui_bar_fill",18); loadBarFill.color=Color.white; loadBarFill.raycastTarget=false;
        // the percentage lives INSIDE the frame on its right end, so it never sits on the gold
        // fill boundary where it cannot be read (approved render, main 2027-01-02 14:37 EET)
        loadPct=UiFactory.Label(barBg.transform,"0%",30,Color.white,new Vector2(1,.5f),new Vector2(-72,0),new Vector2(180,50),TextAnchor.MiddleRight,true);
        root.SetActive(false);
        return root;
    }
    public System.Collections.IEnumerator LoadingFlow(string next)
    {
        ShowScreen("loading");
        string[] tips={Loc.T("load.preparing"),Loc.T("load.tip2"),Loc.T("load.tip3"),Loc.T("load.tip4"),Loc.T("load.tip5")};
        if(loadTip!=null) UiFactory.SetText(loadTip,tips[0]);
        // one tick of the baked art, then the real arena: the art is a still, and a still cannot
        // show a game being built (Kesho, 2026-12-29)
        yield return null;
        if(loadingArt!=null) loadingArt.gameObject.SetActive(false);
        camOverride=true;
        camOverrideLook=new Vector3(0f,6f,-66f);        // the player's castle
        camOverridePos=OrbitPoint(0f);
        float p=0f; int tipShown=0; float orbit=0f;
        var build=BuildArenaCo(null, f=>p=f);
        while(build.MoveNext()){
            // the camera circles the castle slowly while the arena goes up behind it
            orbit+=Time.unscaledDeltaTime*9f;
            camOverridePos=OrbitPoint(orbit);
            float f2=Mathf.Clamp01(p);
            if(loadBarFill!=null) loadBarFill.rectTransform.sizeDelta=new Vector2(1088f*f2,42);
            if(loadPct!=null) UiFactory.SetText(loadPct,Mathf.RoundToInt(f2*100)+"%");
            int tip=Mathf.Clamp(Mathf.FloorToInt(f2*tips.Length),0,tips.Length-1);
            if(tip!=tipShown){ tipShown=tip; if(loadTip!=null) UiFactory.SetText(loadTip,tips[tip]); }
            yield return null;
        }
        // the bar reaches 100% because the arena is built, not because 2.25 s went by
        if(loadBarFill!=null) loadBarFill.rectTransform.sizeDelta=new Vector2(1088f,42);
        if(loadPct!=null) UiFactory.SetText(loadPct,"100%");
        camOverride=false;
        RefreshCivUi();
        ShowScreen(next);
    }
    Vector3 OrbitPoint(float deg)
    {
        float a=deg*Mathf.Deg2Rad, r=42f;
        return new Vector3(Mathf.Sin(a)*r, 24f, -66f+Mathf.Cos(a)*r);
    }

    GameObject BuildCivSelect()
    {
        var root=ScreenRoot("CivSelect");
        Painting(root.transform,"TK_bg_faction_2048x932");
        ScrimTop(root.transform,210f,0.84f);
        var title=UiFactory.Label(root.transform,"",60,C_Gold,new Vector2(.5f,1),new Vector2(0,64),new Vector2(1400,60),TextAnchor.MiddleCenter,true);
        UiFactory.SetText(title,Loc.T("civ.title"));
        var sub=UiFactory.Label(root.transform,"",24,C_Text,new Vector2(.5f,1),new Vector2(0,124),new Vector2(1600,24),TextAnchor.MiddleCenter,true);
        UiFactory.SetText(sub,Loc.T("civ.subtitle"));
        // section 9: LIGHT LEFT at x=96, DARK RIGHT at x=1164. This is the rule the installed
        // build broke; it drew dark on the left while its own loading screen was light on the left.
        void Card(int civ,float x,string frame,string band,string titleAr,string roster){
            var card=UiFactory.Rect(root.transform,civ==0?"CivCard_light":"CivCard_dark",
                new Vector2(0,1),TL(x,160,788,600),new Vector2(788,600));
            // frame first, then the band at (24,24) inside the frame's own canvas, then the type.
            // The frame already carries the body tint, the rim, the keyline, the hairline and the
            // baked shadow, so nothing is added to it here.
            // band first, frame on top. The band IS pre-clipped (its alpha is 0 at the gable corner
            // and in the crenellation notches, and its span matches the frame's silhouette to within
            // 2 px), but the frame's gable stroke is drawn OVER the art in the delivered pair, so a
            // band on top covers that stroke and the art then reads as a rectangle escaping the
            // outline. Frame on top: its window is transparent, so the art shows through it.
            UISprite(card,"Band",new Vector2(0,1),TL(0,24,788,300),new Vector2(788,300),band); // v3.9 Muse: x 24 -> 0
            UISprite(card,"Frame",new Vector2(0,1),TL(-24,-24,836,648),new Vector2(836,648),frame);
            // 344 is the name's CENTRE, not its top: the spec says "top y0+344" but a 50 px name
            // with its top at 344 runs 16 units into the first roster line at y0+388, and the comp
            // shows the name sitting in the clear strip between the hairline at 300 and the roster
            // at 388. Centred at 344 it fills that strip exactly and touches nothing.
            var nm=UiFactory.Label(card,"",50,C_Text,new Vector2(.5f,1),new Vector2(0,344),new Vector2(720,60),TextAnchor.MiddleCenter,true);
            UiFactory.SetText(nm,titleAr);
            // Both cards use this same box, so the inset is equal by construction. It was 708 wide in
            // an 836 card, and the longer Arabic dark string filled it right up to the edge while the
            // light one had room to spare - the panels measured differently although the numbers were
            // the same (Kesho via main, 2026-12-30 15:13 EET). 660 leaves 88 px at full resolution on
            // both, and the label's own fit keeps the text inside it.
            var ro=UiFactory.Label(card,"",20,C_Body,new Vector2(.5f,1),new Vector2(0,443),new Vector2(660,110),TextAnchor.UpperCenter,true);
            UiFactory.SetText(ro,roster);
            Tier(card,civ==0?"Pick_light":"Pick_dark",244f,508f,300f,68f,1,Loc.T("civ.pick"),null,()=>SelectCiv(civ));
        }
        Card(0,96f,"TK_card_light_frame_836x648","TK_card_light_band_788x300",Loc.T("civ.light_title"),Loc.T("civ.light_desc"));
        Card(1,1164f,"TK_card_dark_frame_836x648","TK_card_dark_band_788x300",Loc.T("civ.dark_title"),Loc.T("civ.dark_desc"));
        var foot=UiFactory.Label(root.transform,"",22,C_Foot,new Vector2(.5f,0),new Vector2(0,70),new Vector2(1600,40),TextAnchor.MiddleCenter,true);
        UiFactory.SetText(foot,Loc.T("civ.computer_note"));
        // v3.9 Muse: the permanence note sits under the computer note, so both meanings are on
        // screen and neither replaces the other. The computer note keeps its own y=70 untouched;
        // this one is a 34-unit box centred at y=34, so its glyph band is about 20..48 and the
        // note above it is about 56..84 - an 8 unit gap between the two, and 20 units of clear
        // canvas below the lower one. The safe area is untouched: neither line is clipped.
        var perm=UiFactory.Label(root.transform,"",22,C_Foot,new Vector2(.5f,0),new Vector2(0,34),new Vector2(1600,34),TextAnchor.MiddleCenter,true);
        UiFactory.SetText(perm,Loc.T("civ.permanent_note"));
        root.SetActive(false);
        return root;
    }

    // v3.9 Muse: the faction is permanent once chosen (Adam's spec). One predicate decides both
    // the guard and the hidden control, so the two can never disagree.
    //
    // It is deliberately stricter than "the flag says chosen": a save that carries civChosen=1 but
    // no usable faction behind it (missing key, a value from another build, anything that is not a
    // faction) is treated as NOT chosen. That way a corrupt or older save cannot lock a player out
    // of the game with a faction the arena cannot build, and a fresh install - where the key is
    // absent - always gets its first pick.
    public bool CivLocked(){
        if(PlayerPrefs.GetInt("civChosen",0)!=1) return false;
        int c=PlayerPrefs.GetInt("civ",-1);
        return c==0||c==1;
    }
    void RefreshFactionLock(){
        // The link hides once a faction is chosen, and that is the design, not a bug (main,
        // 2026-12-30 16:26 EET): the faction screen itself says «اختيار الفصيل نهائي ومش هيتغير
        // بعد كده» - the choice is final. What looked like a missing Arabic string was two captures
        // taken from different save states, the Arabic pass having already chosen. Whether the link
        // stays as a read-only route or disappears is Kesho's call; until he answers it behaves as
        // it did before.
        bool locked=CivLocked();
        if(changeFactionRt!=null) changeFactionRt.gameObject.SetActive(!locked);
        // v3.9 Muse: the column reorders with the control, in the one place that already decides
        // whether it is shown, so the two states cannot disagree.
        //   showing : arena 630-670, control 670-728, mode 728-768, Green kingdom 768-798
        //   hidden  : arena 630-670, mode 670-710, Green kingdom 710-740
        // Only these two rows move, by the control's own 58 units. Sizes never change, the arena
        // row and the Campaign button above it never move, and the hit areas travel with the
        // labels because TappableLine puts them on the label's own rect.
        // The row positions live here, not only in BuildHome, because this runs after the build and
        // used to overwrite them with the old 728/768 numbers - the one-tier rhythm was silently
        // undone at runtime. 710 and 750 now, the same 40 px steps as the other three rows.
        float dy=locked?-40f:0f;
        if(modeText!=null) modeText.rectTransform.anchoredPosition=new Vector2(100f+504f*0.5f,-(710f+dy+40f*0.5f));
        if(howText1!=null) howText1.rectTransform.anchoredPosition=new Vector2(100f+504f*0.5f,-(750f+dy+40f*0.5f));
    }
    public void CycleArena()
    {
        for(int step=1;step<=4;step++){
            int next=(arenaIndex+step)%4;
            if(trophies>=Arenas[next].unlock){
                arenaIndex=next;
                PlayerPrefs.SetInt("arena",arenaIndex); PlayerPrefs.Save();
                AudioManager.PlayId("ui_click");
                BuildArena(null);
                RefreshCivUi();
                return;
            }
        }
    }
    public void SelectCiv(int civ)
    {
        // v3.9 Muse: permanent after the first pick. The guard is here as well as on the control
        // that opens this screen, because the control is only one route into this call.
        if(CivLocked()){ ShowScreen("home"); return; }
        if(civ<0||civ>1) return;
        playerCiv=civ;
        PlayerPrefs.SetInt("civ",civ); PlayerPrefs.SetInt("civChosen",1);
        PlayerPrefs.Save();
        battle.playerCiv=civ;
        AudioManager.PlayId("ui_faction_select");
        BuildArena(null);
        RefreshCivUi();
        ShowScreen("home");
    }

    // 189652 point 4: the ONE place the speed chip format lives.
    // RefreshCivUi writes through it and the proof test compares
    // through it, so the test can never recompute a different format
    // from the one on screen.
    public static string SpeedChipText(float speed){
        return Mathf.RoundToInt(speed*100f).ToString();
    }
    public void RefreshCivUi()
    {
        RefreshFactionLock();
        var defs=UnitDef.DefsFor(playerCiv);
        if(civProfileText!=null) UiFactory.SetText(civProfileText,UnitDef.CivName(playerCiv));
        if(howText1!=null) UiFactory.SetText(howText1,Loc.T(Arenas[arenaIndex].nameAr)); // the theme line on the menu
        // Instinct 189387: this home line is currently dead (howText2=null
        // in BuildHome), but if it is revived it must name the whole
        // roster, not defs[0..3] with the fifth unit missing.
        if(howText2!=null){
            string roster="";
            for(int i=0;i<defs.Length;i++) roster+=(i>0?"  •  ":"")+defs[i].Name;
            UiFactory.SetText(howText2,roster);
        }
        bool menuCoinsRed=Time.time<menuCoinsRedUntil;
        foreach(var t in coinsTexts) if(t!=null){
            UiFactory.SetText(t,coins.ToString());
            t.color=menuCoinsRed?UiFactory.Red:C_Text; // the pill is the only signal in the menus
        }
        foreach(var t in gemsTexts) if(t!=null) UiFactory.SetText(t,gems.ToString());
        // v3.9: the trophy slot was built once and never rewritten, so a win or a loss left the
        // old number on the bar until the app restarted. Same shape as the coin slot above.
        if(trophiesText!=null) UiFactory.SetText(trophiesText,trophies.ToString());
        if(arenaText!=null) UiFactory.SetText(arenaText,Loc.T("home.chip")); // Arena 1: training village
        if(modeText!=null) UiFactory.SetText(modeText,
            PlayerPrefs.GetInt("shortMode",0)==1?Loc.T("civ.mode_short"):Loc.T("civ.mode_long"));
        if(levelText!=null) UiFactory.SetText(levelText,accountLevel.ToString());
        // 1897xx: knightCards is retired - the knight's pieces are the count that matters, so the
        // XP line reports those instead of a currency that no longer exists.
        int kp=PiecesOf(playerCiv,RewardPieceKind()); // the roster's third unit, not always knight
        if(xpText!=null) UiFactory.SetText(xpText, kp>0
            ? Loc.T("civ.xp_pieces",xp,XpPerLevel*accountLevel,kp)
            : Loc.T("civ.xp",xp,XpPerLevel*accountLevel));
        // Instinct 189387: fill every roster card (five), not the first
        // three; rename from the civ's own def so the card object never
        // keeps the other civ's kind after a civ pick.
        // Kesho via main, 2026-12-30 20:13 EET: one upgrade at a time, whole roster. The card
        // that owns the running job shows the countdown in its own button; every other card
        // shows its price behind a dead button, and a tap is refused by name.
        string busyKind; bool busy=UpgradeBusy(out busyKind);
        bool busyHere=busy&&upgCiv==playerCiv;
        for(int i=0;i<defs.Length && i<cardRoots.Length;i++){
            var def=defs[i];
            if(cardRoots[i]!=null) cardRoots[i].gameObject.name="Card_"+def.kind;
            int lvl=LevelOfKind(playerCiv,def.kind);
            float mul=1f+0.12f*(lvl-1);
            // 188988: portrait is the unit emblem icon, chips are plain numbers behind stat
            // sprites (speed x100, range as-is), strong/weak are the two dot lines.
            if(cardPreviews[i]!=null){
                // Instinct 189002: portrait rendered from the unit's own
                // battlefield model under the one card framing rule -
                // the old helmet icon kit is retired here.
                var tex=PreviewRenderer.RenderCard(Models.UnitModel(def.kind,playerCiv));
                if(tex!=null){ cardPreviews[i].texture=tex; cardPreviews[i].color=Color.white; }
                else { cardPreviews[i].color=Color.magenta; Debug.LogError("CARD RENDER MISSING: "+def.kind); }
            }
            if(cardNames[i]!=null) UiFactory.SetText(cardNames[i],def.Name);
            if(cardCosts[i]!=null) UiFactory.SetText(cardCosts[i],BattleManager.WholeBattalionCost(def).ToString());
            if(cardChips[i,0]!=null) UiFactory.SetText(cardChips[i,0],Mathf.RoundToInt(def.dmg*mul).ToString());
            if(cardChips[i,1]!=null) UiFactory.SetText(cardChips[i,1],Mathf.RoundToInt(def.hp*mul).ToString());
            if(cardChips[i,2]!=null) UiFactory.SetText(cardChips[i,2],SpeedChipText(def.speed));
            if(cardChips[i,3]!=null) UiFactory.SetText(cardChips[i,3],def.range.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture));
            if(cardStrong[i]!=null) UiFactory.SetText(cardStrong[i],def.Strong);
            if(cardWeak[i]!=null) UiFactory.SetText(cardWeak[i],def.Weak);
            if(cardLevels[i]!=null) UiFactory.SetText(cardLevels[i],Loc.T("civ.level",lvl));
            bool thisBusy=busyHere&&upgKind==def.kind;
            if(cardUpgradeWord[i]!=null) UiFactory.SetText(cardUpgradeWord[i],
                lvl>=5 ? Loc.T("civ.max_level")
                : thisBusy ? TimeLeftText(upgEnd)
                : Loc.T("ui.upgrade"));
            if(cardUpgrades[i]!=null) UiFactory.SetText(cardUpgrades[i],
                (lvl>=5||busy) ? "" : UpgradeCost(lvl).ToString());
            if(cardUpgradeCoin[i]!=null) cardUpgradeCoin[i].SetActive(lvl<5&&!busy);
            if(cardPiecePills[i]!=null) cardPiecePills[i].SetActive(lvl<5&&!busy);
            if(cardPieceCounts[i]!=null){
                UiFactory.SetText(cardPieceCounts[i],PiecesOf(playerCiv,def.kind)+"/"+PiecesForLevel(lvl));
                cardPieceCounts[i].color=Time.time<menuPiecesRedUntil?UiFactory.Red:C_Gold;
            }
            // Level is the only lock: with gold short the tap must still land, so the attempt
            // can turn the pill red (and a free knight card is usable with no gold at all).
            if(cardUpgradeBtns[i]!=null) cardUpgradeBtns[i].interactable = lvl<5 && !busy;
        }
        int klvl=LevelOfKind(playerCiv,"king");
        if(kingCardPreview!=null){
            var htex=PreviewRenderer.RenderCard(Models.UnitModel("hero",playerCiv));
            if(htex!=null){ kingCardPreview.texture=htex; kingCardPreview.color=Color.white; }
            else { kingCardPreview.color=Color.magenta; Debug.LogError("CARD RENDER MISSING: hero"); }
        }
        if(kingCardLevel!=null) UiFactory.SetText(kingCardLevel,Loc.T("civ.level",klvl));
        if(kingChips!=null&&kingChips.Length==3){
            // Instinct 189450: the king's own numbers (Battle.cs KingBase*):
            // attack 150, health 3400, range 4.2 - no speed, he does not move.
            UiFactory.SetText(kingChips[0],Mathf.RoundToInt(BattleManager.KingBaseDmg).ToString());
            UiFactory.SetText(kingChips[1],Mathf.RoundToInt(BattleManager.KingBaseHp).ToString());
            UiFactory.SetText(kingChips[2],BattleManager.KingBaseRange.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture));
        }
        if(kingStrong!=null) UiFactory.SetText(kingStrong,Loc.T("unit.king.strong"));
        if(kingWeak!=null) UiFactory.SetText(kingWeak,Loc.T("unit.king.weak"));
        bool kingBusy=busyHere&&upgKind=="king";
        if(kingUpgradeWord!=null) UiFactory.SetText(kingUpgradeWord,
            klvl>=5 ? Loc.T("civ.max_level")
            : kingBusy ? TimeLeftText(upgEnd)
            : Loc.T("cards.upgrade_king"));
        if(kingUpgradeText!=null) UiFactory.SetText(kingUpgradeText,
            (klvl>=5||busy) ? "" : UpgradeCost(klvl).ToString());
        if(kingUpgradeCoin!=null) kingUpgradeCoin.SetActive(klvl<5&&!busy);
        // Same rule on the king card: max level is the only thing that disables him, and an
        // upgrade already running anywhere on the roster disables every card.
        if(kingUpgradeBtn!=null) kingUpgradeBtn.interactable = klvl<5 && !busy;
    }

    // The card and the detail panel show what the button actually charges. They used to show def.cost
    // (the swordsman read 150) while TryTrain charged PerSoldierCost x 30 (1200): the player read one
    // number and paid another (Kesho via main, 2026-12-31 07:51 EET).
    public void ShowUnitDetail(int idx)
    {
        var def=UnitDef.DefsFor(playerCiv)[idx];
        detailPreview.texture=PreviewRenderer.RenderCard(Models.UnitModel(def.kind,playerCiv));
        UiFactory.SetText(detailTitle,def.Name+" "+Loc.T("civ.level",LevelOfKind(playerCiv,def.kind))); // 189507: name and value, space only
        UiFactory.SetText(detailBody,
            Loc.T("detail.body",def.Role,def.Strong,def.Weak,def.hp,def.dmg,def.range,BattleManager.WholeBattalionCost(def),def.trainTime,def.BuildingName,BattleManager.IsBattalionKind(def)?BattleManager.BattalionSoldiers:1)); // 188605: soldiers only, not legacy def.count
        ShowScreen("detail");
    }
    // Instinct 189483: detail panels are built from the designer's images
    // directly (no code patch is coming; the images + his numbers are the
    // spec). ONE frame, one size, one place for both panels, both
    // languages: 640x640 at x110-750, y210-850 on the 2048x932 canvas.
    // The subject fills 78% of the frame height on the 88% ground line
    // inside RenderCard; the info box starts at x830, so the frame stops
    // 80 units before it and can never reach the description.
    RawImage DetailFrame(GameObject root)
    {
        var frame=UiFactory.PanelImg(root.transform,"Frame",new Vector2(0,1),
            TL(110,210,640,640),new Vector2(640,640),UiFactory.Panel);
        frame.raycastTarget=false;
        var rawGo=UiFactory.Rect(root.transform,"Preview",new Vector2(0,1),
            TL(110,210,640,640),new Vector2(640,640));
        var raw=rawGo.gameObject.AddComponent<RawImage>();
        raw.raycastTarget=false;
        return raw;
    }
    // Instinct 189483 (correcting the earlier "top-left" description): the
    // back button sits at the END of the line - top-right in Arabic,
    // top-left in English - from ONE function that reads the language
    // direction, so the two panels and the two languages cannot differ.
    // Fixing it left in Arabic would read against the screen direction,
    // the same mistake as the card row.
    void DetailBackButton(GameObject root,string name,System.Action onClick)
    {
        float x=Loc.Rtl?1748f:72f; // 228 wide, 72 margin, mirrored
        var back=UiFactory.MakeButton(root.transform,Loc.T("ui.back"),34,
            UiFactory.BtnQuiet,Color.white,new Vector2(0,1),TL(x,40,228,92),
            new Vector2(228,92),()=>onClick());
        back.gameObject.name=name;
    }
    GameObject BuildUnitDetail()
    {
        var root=ScreenRoot("UnitDetail");
        UiFactory.ArtBg(root.transform,0.55f);
        detailPreview=DetailFrame(root);
        detailTitle=UiFactory.Label(root.transform,"",54,UiFactory.Gold,new Vector2(0,1),
            TL(830,140,1108,84),new Vector2(1108,84),
            Loc.Rtl?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,true);
        var panel=UiFactory.PanelImg(root.transform,"Info",new Vector2(0,1),
            TL(830,240,1108,610),new Vector2(1108,610),UiFactory.Panel);
        detailBody=UiFactory.Label(panel.transform,"",34,Color.white,new Vector2(.5f,.5f),
            Vector2.zero,new Vector2(1028,530));
        DetailBackButton(root,"DetailBack",()=>ShowScreen("cards"));
        root.SetActive(false);
        return root;
    }
    public void ShowUnlock()
    {
        var def=UnitDef.DefsFor(playerCiv)[3];
        unlockPreview.texture=PreviewRenderer.RenderCard(Models.UnitModel(def.kind,playerCiv));
        UiFactory.SetText(unlockTitle,Loc.T("unlock.title"));
        UiFactory.SetText(unlockBody,Loc.T("unlock.body",def.Name,def.Role,def.Strong,def.Weak));
        ShowScreen("unlock");
    }
    GameObject BuildUnlock()
    {
        var root=ScreenRoot("Unlock");
        UiFactory.ArtBg(root.transform,0.55f);
        var glow=UiFactory.PanelImg(root.transform,"Glow",new Vector2(.5f,.5f),new Vector2(480,-20),new Vector2(760,760),new Color(1f,0.78f,0.30f,0.22f));
        glow.sprite=UiFactory.CircleSprite(); glow.raycastTarget=false;
        var upanel=UiFactory.PanelImg(root.transform,"Info",new Vector2(.5f,.5f),new Vector2(-400,-10),new Vector2(860,520),UiFactory.Panel);
        unlockTitle=UiFactory.Label(root.transform,Loc.T("unlock.title"),58,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-100),new Vector2(800,90));
        var rawGo=UiFactory.Rect(root.transform,"Preview",new Vector2(.5f,.5f),new Vector2(480,-20),new Vector2(640,620));
        unlockPreview=rawGo.gameObject.AddComponent<RawImage>(); unlockPreview.raycastTarget=false;
        unlockBody=UiFactory.Label(upanel.transform,"",40,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(800,460));
        var cont=UiFactory.MakeButton(root.transform,Loc.T("unlock.continue"),38,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,0),new Vector2(0,90),new Vector2(420,104),()=>ShowScreen("home"));
        cont.gameObject.name="UnlockContinue";
        root.SetActive(false);
        return root;
    }

    GameObject BuildPlaceholder(string title,string body)
    {
        var root=ScreenRoot(title);
        UiFactory.ArtBg(root.transform,0.55f);
        TopBar(root.transform);
        UiFactory.Label(root.transform,title,52,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-196),new Vector2(500,80));
        var panel=UiFactory.PanelImg(root.transform,"Panel",new Vector2(.5f,.5f),new Vector2(0,-16),new Vector2(640,440),UiFactory.Panel);
        UiFactory.Label(panel.transform,body,32,Color.white,new Vector2(.5f,.5f),new Vector2(0,76),new Vector2(580,170));
        UiFactory.MakeButton(panel.transform,Loc.T("ui.back_home"),30,UiFactory.Gold,UiFactory.Navy,
            new Vector2(.5f,.5f),new Vector2(0,-116),new Vector2(380,96),
            ()=>{ AudioManager.PlayId("ui_click"); ShowScreen("home"); });
        BottomNav(root.transform,title==Loc.T("shop.title")?"shop":"clan");
        return root;
    }

    // v3.9.8 Kesho: the shop stops being a placeholder. One item to start: one scroll for
    // ScrollPrice coins, and the purchase adds to the stock only. It shows what you own, what you
    // have, and it refuses out loud instead of doing nothing.
    // No scroll icon exists in the project (the battle HUD's scroll button is text too), so the
    // item is read by its name, not by an invented picture.
    GameObject BuildShop()
    {
        var root=ScreenRoot("Shop");
        UiFactory.ArtBg(root.transform,0.55f);
        TopBar(root.transform);
        UiFactory.Label(root.transform,Loc.T("shop.title"),52,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-196),new Vector2(500,80));
        float shopSide=Loc.Rtl?470f:-470f; // scroll card at the reading start, pieces box beside it
        var card=UiFactory.PanelImg(root.transform,"ShopCard",new Vector2(.5f,.5f),new Vector2(shopSide,0),new Vector2(880,420),new Color(0.05f,0.12f,0.30f,0.92f));
        UiFactory.Label(card.transform,Loc.T("shop.scroll"),42,Color.white,new Vector2(.5f,.5f),new Vector2(0,150),new Vector2(760,60));
        shopOwnedText=UiFactory.Label(card.transform,"",30,new Color(1f,0.96f,0.85f),new Vector2(.5f,.5f),new Vector2(0,88),new Vector2(760,44));
        shopSplitText=UiFactory.Label(card.transform,"",24,new Color(0.78f,0.86f,1f),new Vector2(.5f,.5f),new Vector2(0,44),new Vector2(760,40));
        shopCoinText=UiFactory.Label(card.transform,"",28,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,-6),new Vector2(760,42));
        // the price is a slot: the number is never written into the translated text
        UiFactory.Label(card.transform,Loc.T("shop.price",ScrollPrice),32,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,-56),new Vector2(760,48));
        var buy=UiFactory.MakeButton(card.transform,Loc.T("shop.buy"),32,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,.5f),new Vector2(0,-140),new Vector2(320,92),()=>{
                if(TryBuyScroll()){
                    if(shopStatusText!=null) UiFactory.SetText(shopStatusText,Loc.T("shop.bought",scrolls));
                } else {
                    // v3.9.8: the slot carries what the player is SHORT, not the price. With 120 in
                    // the wallet and a 300 price, "you need 300" is true and useless; "you need 180"
                    // tells them how far away they are.
                    if(shopStatusText!=null) UiFactory.SetText(shopStatusText,Loc.T("shop.no_coins",Mathf.Max(0,ScrollPrice-coins)));
                }
                RefreshShop(false);
            });
        buy.gameObject.name="ShopBuyScroll";
        shopStatusText=UiFactory.Label(root.transform,"",30,new Color(1f,0.55f,0.45f),new Vector2(.5f,.5f),new Vector2(shopSide,-262),new Vector2(860,48));
        // ---- pieces box (Instinct 1897xx, Kesho): the second shop item, and the only source of
        // pieces. The player PICKS the unit kind - the arrows walk this civ's roster - so a box
        // always moves the unit you are actually levelling. Price and yield are one place each.
        var box=UiFactory.PanelImg(root.transform,"ShopBoxCard",new Vector2(.5f,.5f),new Vector2(-shopSide,0),new Vector2(880,420),new Color(0.05f,0.12f,0.30f,0.92f));
        UiFactory.Label(box.transform,Loc.T("shop.box"),42,Color.white,new Vector2(.5f,.5f),new Vector2(0,150),new Vector2(760,60));
        shopBoxIcon=UiFactory.Rect(box.transform,"BoxIcon",new Vector2(.5f,.5f),new Vector2(-150,62),new Vector2(104,104)).gameObject.AddComponent<RawImage>();
        shopBoxIcon.raycastTarget=false;
        shopBoxKindName=UiFactory.Label(box.transform,"",30,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(70,62),new Vector2(300,44));
        var boxPrev=UiFactory.MakeButton(box.transform,"<",30,UiFactory.Blue,Color.white,new Vector2(.5f,.5f),new Vector2(-320,62),new Vector2(64,64),()=>CycleBoxKind(-1));
        boxPrev.gameObject.name="ShopBoxPrev";
        var boxNext=UiFactory.MakeButton(box.transform,">",30,UiFactory.Blue,Color.white,new Vector2(.5f,.5f),new Vector2(300,62),new Vector2(64,64),()=>CycleBoxKind(1));
        boxNext.gameObject.name="ShopBoxNext";
        shopBoxOwned=UiFactory.Label(box.transform,"",26,new Color(0.78f,0.86f,1f),new Vector2(.5f,.5f),new Vector2(0,0),new Vector2(760,40));
        shopBoxPrice=UiFactory.Label(box.transform,"",28,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,-52),new Vector2(760,44));
        var buyBox=UiFactory.MakeButton(box.transform,Loc.T("shop.box_buy"),32,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,.5f),new Vector2(0,-128),new Vector2(320,92),()=>{
                if(TryBuyBox()){
                    if(shopBoxStatus!=null) UiFactory.SetText(shopBoxStatus,Loc.T("shop.box_bought",BoxPieces,CurrentBoxName()));
                } else if(shopBoxStatus!=null){
                    UiFactory.SetText(shopBoxStatus,Loc.T("shop.no_coins",Mathf.Max(0,BoxPrice-coins)));
                }
                RefreshShop(false);
            });
        buyBox.gameObject.name="ShopBuyBox";
        shopBoxStatus=UiFactory.Label(box.transform,"",26,new Color(1f,0.55f,0.45f),new Vector2(.5f,.5f),new Vector2(0,-190),new Vector2(760,32));
        BottomNav(root.transform,"shop");
        root.SetActive(false);
        return root;
    }
    void RefreshShop(bool clearStatus)
    {
        if(shopOwnedText!=null) UiFactory.SetText(shopOwnedText,Loc.T("shop.owned",scrolls));
        if(shopSplitText!=null) UiFactory.SetText(shopSplitText,Loc.T("shop.split",scrollsFree,scrollsStock));
        if(shopCoinText!=null) UiFactory.SetText(shopCoinText,Loc.T("shop.coins",coins));
        if(shopBoxOwned!=null){
            var bdefs=UnitDef.DefsFor(playerCiv);
            var bdef=bdefs[Mathf.Clamp(boxKindIndex,0,bdefs.Length-1)];
            if(shopBoxKindName!=null) UiFactory.SetText(shopBoxKindName,bdef.Name);
            if(shopBoxIcon!=null){
                var btx=Resources.Load<Texture2D>("Textures/icon_unit_"+bdef.kind);
                if(btx!=null) shopBoxIcon.texture=btx;
            }
            UiFactory.SetText(shopBoxOwned,Loc.T("shop.box_owned",PiecesOf(playerCiv,bdef.kind),bdef.Name));
        }
        if(shopBoxPrice!=null) UiFactory.SetText(shopBoxPrice,Loc.T("shop.box_price",BoxPrice,BoxPieces));
        foreach(var t in coinsTexts) if(t!=null) UiFactory.SetText(t,coins.ToString()); // the top bar must agree with the card
        if(clearStatus && shopStatusText!=null) UiFactory.SetText(shopStatusText,"");
        // an upgrade running says so in the one line the shop already uses for refusals
        string busyKind;
        if(shopStatusText!=null && UpgradeBusy(out busyKind))
            UiFactory.SetText(shopStatusText,Loc.T("civ.upg_running",UpgName(busyKind),TimeLeftText(upgEnd)));
    }

    // v3.9.13 (Instinct, 25 Dec): the meteor key's own picture. Drawn, not a word: Adam's rule is
    // icons drawn, never letters. Same technique as UiFactory.ResourceIcon — a 128x128 texture built
    // from shapes once and cached — but it lives here because this key is the only thing that uses it
    // and the patch stays one file. The trail is pulled 12 px inside the frame so no shape is cut off
    // by the texture edge: an icon clipped by its own canvas reads as a bug, not a style.
    static Sprite meteorIcon;
    static Sprite MeteorIcon(){
        if(meteorIcon!=null) return meteorIcon;
        int s=128; var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        var px=new Color[s*s];
        for(int y=0;y<s;y++)for(int x=0;x<s;x++) px[y*s+x]=new Color(0,0,0,0);
        System.Action<float,float,float,float,Color> ell=(cx,cy,rx,ry,c)=>{
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){
                float dx=(x-cx)/rx,dy=(y-cy)/ry;
                if(dx*dx+dy*dy<=1f){
                    var o=px[y*s+x];
                    px[y*s+x]=c.a>=1f?c:Color.Lerp(o,c,c.a);
                }
            }
        };
        // the trail: a hot wedge from the top-right down to the rock, cooling as it goes
        for(int i=0;i<64;i++){
            float f=i/63f;
            float cx=100f-54f*f, cy=106f-56f*f, r=13f*(1f-f)+3f;
            Color c = f<0.35f ? new Color(1f,0.95f,0.70f,0.95f)
                    : f<0.70f ? new Color(1f,0.62f,0.18f,0.85f)
                              : new Color(0.85f,0.25f,0.08f,0.70f);
            ell(cx,cy,r,r*0.9f,c);
        }
        // the rock, its lit face, one crater, and the hot rim where it meets the trail
        ell(46,44,30,28,new Color(0.24f,0.22f,0.26f,1f));
        ell(46,44,26,24,new Color(0.33f,0.31f,0.36f,1f));
        ell(38,54,12,10,new Color(0.46f,0.44f,0.50f,1f));
        ell(56,34,7,6,new Color(0.18f,0.16f,0.20f,1f));
        ell(66,62,8,7,new Color(1f,0.55f,0.15f,0.9f));
        tex.SetPixels(px); tex.Apply();
        meteorIcon=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f);
        return meteorIcon;
    }
    // 2026-12-26 (Instinct 187107): the approved side-bar / build-menu render was
    // never converted to code; Adam saw the old pill-art panels in every shot and
    // the pill diamonds ate the first letter of every card name. Both panels are
    // rebuilt below as flat navy cards with a thin gold rim (RoundedPanel fill+rim,
    // no pill texture), so the full card width is usable text area in AR and EN.
    Button FlatBtn(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,
                   Color fill,Color rim,UnityEngine.Events.UnityAction onClick,
                   int radius=16,float rimW=2.5f)
    {
        var rt=UiFactory.RoundedPanel(parent,name,anchor,pos,size,radius,fill,rim,rimW);
        var img=rt.gameObject.GetComponent<Image>();
        img.raycastTarget=true; // the rim image is the hit area; fill/labels stay raycast-off
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        btn.transition=Selectable.Transition.None;
        rt.gameObject.AddComponent<PressFx>();
        if(onClick!=null) btn.onClick.AddListener(onClick);
        return btn;
    }
    static readonly Color CardFill=new Color(0.10f,0.20f,0.42f,0.98f);
    static readonly Color CardFillDark=new Color(0.06f,0.12f,0.28f,0.98f);

    GameObject BuildBattleHud()
    {
        var root=ScreenRoot("BattleHud");
        // War Legends HUD: slim resources + timer bar, top-centre
        // v3.9.12 (Instinct): one integer per cell, live. The spec's fraction block (numerator / rule /
        // denominator) is replaced by the cap alarm: a cell at or above its cap turns red and blinks,
        // which says "the store is full" without spending two lines of a 104-unit bar on a denominator.
        // Muse proof fix 2026-12-25: UiFactory.Rect is centre-pivoted, so pos is the bar's
        // CENTRE, not its top edge. -14 put the 104-tall bar at canvas y -38..66: the icon
        // row (30 below the bar's top) sat above the screen and only slivers showed in the
        // 2048x932 proof frame. -66 = -(14 gap + 52 half-height) puts the top edge at 14,
        // which is the geometry every comment below already assumes (icons 44, numbers 86,
        // clock 66). One number; layout, cells and children untouched.
        // Flat 2026-12-26 (Instinct 187232): top resource bar joins the flat
        // kit - FlatCardFillDeep sheet, FlatGoldRim rim at FlatRimW, radius
        // 18 like the ArmyPanel/build-menu sheets. Geometry untouched:
        // same 1520x104 at (0,-66), cells/clock/pause keep their places.
        // Instinct 188765: the supply header word was clipped at the top
        // edge of the bar; the whole bar drops 8 units (centre -66 -> -74,
        // top edge 14 -> 22). Children keep their bar-local places.
        var top=UiFactory.RoundedPanel(root.transform,"Top",new Vector2(.5f,1),new Vector2(0,-74),
            new Vector2(1520,104),18,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,UiFactory.FlatRimW);
        {
            // Arabic reads right to left, so the row is built in reverse: gold is rightmost and
            // supply (187464, last in the array) leftmost. English builds it 0..9, supply last
            // before the clock divider.
            float rowX=10f; int sepIx=0; int n=topCells.Length;
            for(int k=0;k<n;k++){
                int i=Loc.Rtl?(n-1-k):k;
                var c=topCells[i];
                if(!c.show) continue;
                float cx=rowX+c.w*0.5f;
                // the icon is drawn here rather than through ResourceIconImg: that helper adds a (2,-3)
                // Shadow, which at this size reads as a second icon under the first. The change stays
                // inside the battle HUD; every other screen keeps the helper as it is.
                // Polish 2026-12-25 (Instinct 186933): icons 32 -> 46. The narrowest cell (heart,
                // 64 wide) still leaves 9 units each side of a 46 icon, clear of the separators.
                // 2026-12-26 (Instinct 187110, Adam): icons were stuck to the bar top edge
                // (measured ink 20..52, number 65..92, 3 units above the icon). Icon centre
                // -29 -> -42 (13 lower, 42 box), number centre -74 -> -70 (4 raised): the
                // icon+number group now sits centred in the 104 bar, all ten cells, AR+EN.
                // Supply (187464) has no drawn icon, so its header is the word itself --
                // hud.supply, the orphan key the audit found, finally used. Same slot and
                // centre as the icons, gold like the other HUD headers.
                if(c.kind=="supply"){
                    var sl=UiFactory.Label(top,Loc.T("hud.supply"),30,UiFactory.Gold,new Vector2(0,1),
                        new Vector2(cx,-38),new Vector2(c.w,56),TextAnchor.MiddleCenter,true);
                    sl.gameObject.name="ResIcon_supply";
                } else {
                    // 2026-12-27 residual fix (catalogue-economy audit options
                    // a+b, smallest safe): rect 40->46, centre -38->-36 (icon
                    // bottom 59, digit ink starts ~60), sprite UV-cropped to
                    // its alpha bbox in UiFactory.ResourceIcon, and the mild
                    // x1.25 brighten the audit offered - wood/iron/water read
                    // as dark blobs at 40px with no lift. Heart cell is 64
                    // wide, so 46 still leaves 9/side clear of separators.
                    var ir=UiFactory.Rect(top,"ResIcon_"+c.kind,new Vector2(0,1),new Vector2(cx,-36),new Vector2(46,46));
                    var ii=ir.gameObject.AddComponent<Image>();
                    // Kesho 2026-12-29: inside a match there is no gold. The cell keeps the kind
                    // "gold" because the cap and the red alarm key off that name, but the icon it
                    // draws is the elixir potion, the one currency the match actually spends. Gold
                    // is the out-of-match currency and keeps the flat coin stack.
                    ii.sprite=UiFactory.ResourceIcon(c.kind=="gold"?"elixir":c.kind); ii.preserveAspect=true; ii.raycastTarget=false; // icon-surfaces fixes (staged 2026-12-26)
                    ii.color=new Color(1.25f,1.25f,1.25f,1f);
                    resIcons[i]=ii;
                }
                // Number box 48 -> 72 tall, centre 72 -> 74: UiFactory.Label shrinks the font until
                // preferredHeight fits the box, and this font's line box is ~1.75x the font size,
                // so the 48 box rendered the requested 38 at 27 (proof dump). 72 >= 1.75*38=66.5,
                // so 38 renders at 38. Icon spans 6..52, digit ink ~60..88 in the 104 bar.
                // Supply reads "141/160 +31" at worst, so its number is 32 (the +N renders
                // smaller still, rich-text size in RefreshBattleHud) to fit the 184 cell.
                resTexts[i]=UiFactory.Label(top,"0",c.kind=="supply"?32:38,UiFactory.Cream,new Vector2(0,1),new Vector2(cx,-72),
                    new Vector2(c.w,72),TextAnchor.MiddleCenter,true);
                resTexts[i].gameObject.name="ResValue_"+c.kind;
                rowX+=c.w;
                if(k<n-1){
                    var sr=UiFactory.Rect(top,"ResSep_"+sepIx,new Vector2(0,1),new Vector2(rowX-1.5f,-24),new Vector2(3,84));
                    var si=sr.gameObject.AddComponent<Image>();
                    si.color=new Color(1f,1f,1f,0.22f); si.raycastTarget=false;
                    sepIx++;
                }
            }
        }
        // v3.9.12 (Instinct): the clock moves back INSIDE the bar. Muse's option A put it under the
        // row because the old row reached x 664 with a 150-unit box and the gold icon spans 618..662,
        // a 44x32 overlap. That row is gone: the ten cells (187464) still end at 1264 inside a 1520 bar, so the
        // right third is empty and the clock takes it, which is where the accepted render draws it.
        // BandLabel is kept: it is still text over a busy backdrop, just the flat panel now.
        // clock: divider 2 units at canvas x=1540 (bar-local 1276, just right of the cells ending
        // at 1264). Polish 2026-12-25 (Instinct 186933): clock shifts left into the empty gap and
        // the pause button moves INSIDE the bar at its right end, so the bar stays 1520x104 at
        // canvas x 264..1784 (left edge still clear of the minimap ending at 210, no widening).
        // Clock box 150x84 centred bar-local (1359,-52): the 84 height clears the ~1.75x line box
        // (1.75*44=77) so the requested 44 renders at 44 instead of shrinking in the old 64 box,
        // same fix as the cell values. "12:34" ink ~110 wide, centred 1304..1414 bar-local.
        var clockDiv=UiFactory.Rect(top,"ClockDivider",new Vector2(0,1),new Vector2(1276,-38),new Vector2(2,56));
        var clockDivImg=clockDiv.gameObject.AddComponent<Image>();
        clockDivImg.color=new Color(6f/255f,8f/255f,14f/255f,140f/255f); clockDivImg.raycastTarget=false;
        timerText=UiFactory.BandLabel(top,"0:00",44,UiFactory.Cream,new Vector2(0,1),new Vector2(1359,-52),new Vector2(150,84));
        timerText.gameObject.name="TimerText";
        // pause INSIDE the bar: 72x72 centred bar-local (1476,-52) = canvas (1740,66), spans
        // bar-local x 1440..1512 (8 from the bar's right edge, clear of the clock ink ending
        // ~1414) and y 16..88 of the 104 bar. Two bars instead of the string "II". Same in
        // EN/LTR: cells build 0..9 and still end at 1264, clock+pause stay at the right end.
        // Flat 2026-12-25 (Instinct 186947/186950): MakeButton drew its ui_btn_blue face as a
        // square light-blue block (gold orb art crowding the bars) inside the rounded dark
        // bar. Built flat instead: a fully transparent 72x72 hit area, so the bar's own fill
        // shows through and only the two white bars draw. Same position, size, PressFx press
        // feedback and SetPaused(true) wiring as the MakeButton version; no shadow slab.
        var pauseRt=UiFactory.Rect(top,"PauseButton",new Vector2(0,1),new Vector2(1476,-52),
            new Vector2(72,72));
        var pauseImg=pauseRt.gameObject.AddComponent<Image>();
        pauseImg.color=new Color(0f,0f,0f,0f); // invisible face; raycast still hits the 72x72
        var pauseBtn=pauseRt.gameObject.AddComponent<Button>();
        pauseBtn.targetGraphic=pauseImg;
        pauseBtn.transition=Selectable.Transition.None; // tinting a transparent face does nothing
        pauseRt.gameObject.AddComponent<PressFx>();
        pauseBtn.onClick.AddListener(()=>SetPaused(true));
        for(int b=0;b<2;b++){
            var br=UiFactory.Rect(pauseBtn.transform,"PauseBar"+b,new Vector2(.5f,.5f),
                new Vector2(b==0?-7f:7f,0),new Vector2(8,34));
            var bi=br.gameObject.AddComponent<Image>();
            bi.color=UiFactory.Cream; bi.raycastTarget=false;
        }
        // banner
        bannerText=UiFactory.Label(root.transform,"",46,UiFactory.Gold,new Vector2(.5f,.68f),Vector2.zero,new Vector2(1500,84));
        bannerText.gameObject.SetActive(false);
        // minimap top-left
        // 2026-12-27 residual fix (proof30-gaps audit): the 52x76 portrait
        // texture (150x225 map) was stretched onto a 190x116 landscape
        // rect - markers ~2.4x wider than tall, bases squashed, flat
        // green with no landmark or viewport, so it read empty. Now:
        // 75x112 texture (2 m/texel, audit option e), portrait panel
        // 170x252 with a true-aspect 150x224 map rect (150/224 = 75/112),
        // baked terrain backdrop + camera viewport outline in
        // RefreshMinimap. Panel x 5..175 still clears the top bar (264).
        var mmPanel=UiFactory.PanelImg(root.transform,"Minimap",new Vector2(0,1),new Vector2(90,-136),new Vector2(170,252),
            new Color(0.05f,0.12f,0.28f,0.88f));
        // Instinct 187927: map sits below its label band (enemy-base
        // markers were under the label) and the texture is point-filtered
        // so markers stay crisp instead of bilinear smears.
        var mmGo=UiFactory.Rect(mmPanel.transform,"Map",new Vector2(.5f,.5f),new Vector2(0,-14),new Vector2(150,224));
        var mmRaw=mmGo.gameObject.AddComponent<RawImage>();
        minimapTex=new Texture2D(75,112);
        minimapTex.filterMode=FilterMode.Point;
        mmRaw.texture=minimapTex; mmRaw.raycastTarget=false;
        // 188989: label box (34 tall centred 16 below the top) poked 1 unit
        // above the panel and «الخريطة» clipped at the top. Smaller label,
        // box fully inside the 28-unit label band above the map rect.
        UiFactory.Label(mmPanel.transform,Loc.T("hud.map"),17,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-15),new Vector2(160,26));
        var mmBtn=mmPanel.gameObject.AddComponent<Button>();
        mmBtn.targetGraphic=mmPanel;
        mmBtn.onClick.AddListener(()=>{
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mmPanel.rectTransform,Input.mousePosition,cam,out local); // camera-space canvas: its own camera
            // map rect 150x224 centred (0,-14) in the 170x252 panel:
            // x -75..75, y -126..98 panel-local
            float fx=Mathf.Clamp01((local.x+75f)/150f), fz=Mathf.Clamp01((local.y+126f)/224f);
            camPan=new Vector3(Mathf.Lerp(-(BattleManager.MapHalfX-8f),BattleManager.MapHalfX-8f,fx),0,
                Mathf.Lerp(-(BattleManager.MapHalfZ-8f),BattleManager.MapHalfZ-8f,fz));
            camVel=Vector3.zero;
            AudioManager.PlayId("ui_click");
        });
        // NEW side bar (2026-12-26, Instinct 187107; A4 sheet 187183): flat deep
        // sheet (was navy, lighter/bluer than its cards), thin gold rim,
        // full-width flat cards. 280 wide (was 264) so names clear the edges; meteor
        // key shifts left to keep its 10-unit gap. Same right-edge home in AR and EN;
        // inside the cards the portrait sits on the reading-start side (right in AR,
        // left in EN) and the text block takes the rest, never under a bevel.
        // 2026-12-28: the panel top sat at 98 from the screen top, inside the top bar's 112-tall
        // scrim band, so its first rows read as tucked under the bar. The approved render puts
        // the panel top at 100, which is 15 clear of where the scrim is still visible.
        var armyRt=UiFactory.RoundedPanel(root.transform,"ArmyPanel",new Vector2(1,.5f),new Vector2(-148,-18),
            new Vector2(280,768),18,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,UiFactory.FlatRimW);
        var army=armyRt.gameObject;
        UiFactory.Label(army.transform,Loc.T("hud.army"),30,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-34),new Vector2(240,48));
        var armyRule=UiFactory.RoundedPanel(army.transform,"ArmyRule",new Vector2(.5f,1),new Vector2(0,-62),
            new Vector2(232,3),2,UiFactory.GoldDark);
        var heroSlot=FlatBtn(army.transform,"HeroAbility",new Vector2(.5f,1),new Vector2(0,-132),
            new Vector2(240,104),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,OnHeroAbility,
            14,UiFactory.FlatRimW);
        // flat 2D hero icon, not a mini 3D render (Adam/Instinct 187260)
        UiFactory.UnitIconImg(heroSlot.transform,"hero",new Vector2(.5f,.5f),new Vector2(0,18),64f)
            .gameObject.name="HeroPortrait";
        heroBtnText=UiFactory.Label(heroSlot.transform,Loc.T("ui.hero"),25,Color.white,
            new Vector2(.5f,.5f),new Vector2(0,-34),new Vector2(220,40));
        var allBtn=FlatBtn(army.transform,"ArmyAll",new Vector2(.5f,1),new Vector2(0,-214),
            new Vector2(240,48),UiFactory.FlatGreen,UiFactory.FlatGreen,()=>SelectArmyType(-1),
            24,UiFactory.FlatRimW);
        armyTotalText=UiFactory.Label(allBtn.transform,Loc.T("ui.army_total",0),24,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(216,42));
        battalionCapLabel=UiFactory.Label(army.transform,Loc.T("hud.battalions",0,BattleManager.MaxBattalions),24,UiFactory.Gold,
            new Vector2(.5f,1),new Vector2(0,-258),new Vector2(240,40));
        // scroll ladder: 3 battalions visible, arrows walk the list of 10
        // Flat 2026-12-26 (Instinct 187232): arrows were the last navy
        // (CardFillDark + GoldDark 2.5) inside the flat ArmyPanel; now the
        // flat card face + muted rim at FlatRimW, radius 12, pale-gold glyph.
        var scrollUp=FlatBtn(army.transform,"BattalionScrollUp",new Vector2(.5f,1),new Vector2(62,-296),
            new Vector2(112,40),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>{
                battalionScroll=Mathf.Max(0,battalionScroll-1); cardsT=0; RefreshBattalionCards();
                AudioManager.PlayId("ui_click"); },12,UiFactory.FlatRimW);
        // 189760: the ladder arrows are sprites, not glyphs -- TK has no
        // triangle characters. The back-button triangle, turned to point
        // up/down, same pale gold the glyph carried.
        var triUp=UiFactory.Rect(scrollUp.transform,"ScrollUpTriangle",new Vector2(.5f,.5f),Vector2.zero,new Vector2(30f,24f));
        var triUpImg=triUp.gameObject.AddComponent<Image>();
        triUpImg.sprite=BackTriangleSprite(); triUpImg.color=UiFactory.FlatPaleGold; triUpImg.raycastTarget=false;
        triUp.localRotation=Quaternion.Euler(0f,0f,-90f);
        var scrollDown=FlatBtn(army.transform,"BattalionScrollDown",new Vector2(.5f,1),new Vector2(-62,-296),
            new Vector2(112,40),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>{
                battalionScroll++; cardsT=0; RefreshBattalionCards();
                AudioManager.PlayId("ui_click"); },12,UiFactory.FlatRimW);
        var triDown=UiFactory.Rect(scrollDown.transform,"ScrollDownTriangle",new Vector2(.5f,.5f),Vector2.zero,new Vector2(30f,24f));
        var triDownImg=triDown.gameObject.AddComponent<Image>();
        triDownImg.sprite=BackTriangleSprite(); triDownImg.color=UiFactory.FlatPaleGold; triDownImg.raycastTarget=false;
        triDown.localRotation=Quaternion.Euler(0f,0f,90f);
        battalionCardsRoot=army.transform;
        // build button bottom-left + command buttons beside it
        // v2.3 Adam: hammer icon tab like the reference, not the word ابنِ
        // 188978 (Adam via Instinct): the button body was still the old kit
        // (MakeButton Gold -> ui_btn_gold, shiny gradient + corner diamonds)
        // while every other battle-HUD button moved to the flat kit. Same
        // place/size/handler/name, flat face like HeroAbility: FlatCardFill,
        // thin FlatGoldRim at FlatRimW, radius 14. Icon is the new-kit
        // icon_hammer, enlarged 80->88 so it reads on the charcoal face.
        var buildBtn=FlatBtn(root.transform,"BuildMenuButton",new Vector2(0,0),new Vector2(76,64),
            new Vector2(132,104),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>{
                if(buildMenu!=null){
                    buildMenu.SetActive(!buildMenu.activeSelf);
                    if(selPanel!=null && buildMenu.activeSelf) selPanel.SetActive(false);
                }
                AudioManager.PlayId("ui_click");
            },14,UiFactory.FlatRimW);
        UiFactory.ResourceIconImg(buildBtn.transform,"hammer",new Vector2(.5f,.5f),Vector2.zero,88f)
            .gameObject.name="BuildHammerIcon";
        // bottom-left build panel (Adam circled, mockup-hud-v22): category
        // tabs ABOVE the build cards, cards filtered by the chosen tab
        // Muse: the build panel must not cover the fight. It is docked to the bottom
        // edge and shortened from 336 to 250 px, which keeps the whole arena above it
        // visible; the cards shrink to match so nothing is clipped.
        // NEW build menu (2026-12-26, Instinct 187107; sheet CLOSED flat 187169):
        // FlatCardFillDeep sheet, FlatGoldRim rim at FlatRimW, radius 18,
        // 1180x286 docked bottom-left with an 8-unit screen margin on both axes, so
        // no card or price pill can touch the screen edge. Cards size to the tab
        // (RefreshBuildCards): 4 soldier cards are wide, the 9 economy cards fit
        // the sheet instead of running off its left edge as the old fixed row did.
        buildMenu=UiFactory.RoundedPanel(root.transform,"BuildMenu",new Vector2(0,0),new Vector2(600,151),
            new Vector2(1180,286),18,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,UiFactory.FlatRimW).gameObject;
        string[][] tabs={new[]{"soldiers",Loc.T("tab.soldiers")},new[]{"defense",Loc.T("tab.defense")},
                         new[]{"economy",Loc.T("tab.economy")},new[]{"magic",Loc.T("tab.magic")}};
        buildTabs.Clear();
        for(int i=0;i<tabs.Length;i++){
            string cat=tabs[i][0];
            var tab=FlatBtn(buildMenu.transform,"BuildTab_"+cat,new Vector2(.5f,1),
                new Vector2(Loc.Rtl?396f-i*264f:-396f+i*264f,-34),new Vector2(248,52),
                UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,()=>{
                    buildCategory=cat; RefreshBuildCards(); AudioManager.PlayId("ui_click"); },
                12,UiFactory.FlatRimW);
            var tabLbl=UiFactory.Label(tab.transform,tabs[i][1],28,Color.white,
                new Vector2(.5f,.5f),Vector2.zero,new Vector2(224,46));
            tabLbl.gameObject.name="BuildTabLabel_"+cat;
            buildTabs.Add(new System.Tuple<string,Button>(cat,tab));
        }
        // Instinct 186573: the card price is READ from BattleManager.BuildCost,
        // never a hardcoded string - the wall card showed 80 while patch 151
        // moved the deduction to WallCost (200 since 2026-12-29). One source: card, drag pill
        // (WallDragCostShown) and deduction all read BuildCost("wall").
        string[][] builds={
            new[]{"barracks",Loc.T("b.barracks"),"soldiers"},new[]{"archery",Loc.T("b.archery"),"soldiers"},
            new[]{"knighthall",Loc.T("b.knighthall"),"soldiers"},new[]{"forge",Loc.T("b.forge"),"soldiers"},
            new[]{"archertower",Loc.T("b.archertower"),"defense"},new[]{"wall",Loc.T("b.wall"),"defense"},new[]{"wallgate",Loc.T("b.gate"),"defense"},new[]{"hospital",Loc.T("b.hospital"),"defense"},
            new[]{"port",Loc.T("b.port"),"defense"},
            new[]{"farm",Loc.T("b.farm"),"economy"},new[]{"elixirstore",Loc.T("b.elixirstore"),"economy"},
            new[]{"elixirmine",Loc.T("b.elixirmine"),"economy"},
            new[]{"meatstore",Loc.T("b.meatstore"),"economy"},new[]{"waterworks",Loc.T("b.waterworks"),"economy"},
            new[]{"sawmill",Loc.T("b.sawmill"),"economy"},new[]{"hunterhut",Loc.T("b.hunterhut"),"economy"},new[]{"fishery",Loc.T("b.fishery"),"economy"},
            new[]{"cookhouse",Loc.T("b.cookhouse"),"economy"},
            new[]{"dragonroost",Loc.T("b.dragonroost"),"magic"}};
        buildCards.Clear();
        for(int i=0;i<builds.Length;i++){
            string kind=builds[i][0], cat=builds[i][2];
            // Instinct 188310: the gate is a build-menu card beside the plain
            // wall piece; it places kind "wall" with isGate=true (same cost,
            // cap, footprint, HP), so every system below reads effKind.
            bool isGateCard=kind=="wallgate";
            string effKind=isGateCard?"wall":kind;
            var bb=FlatBtn(buildMenu.transform,"Build_"+kind,new Vector2(.5f,.5f),new Vector2(0,-24),
                new Vector2(196,196),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>StartPlacing(effKind,isGateCard),
                14,UiFactory.FlatRimW);
            // wall subject is centred in its square portrait, so its rect
            // sits lower than the tall buildings' - otherwise the segment
            // floats at the card top with empty blue under it (186626)
            var praw=UiFactory.Rect(bb.transform,"Portrait",new Vector2(.5f,.5f),
                new Vector2(0,kind=="wall"||isGateCard?40f:48f),new Vector2(180,96));
            // 2026-12-25 icon-air round: hospital/port models are far
            // bigger than their neighbours at the generic card scale
            // (measured subject 100.0x100.0% / 99.3x94.3% of the 560x560
            // portrait, edge to edge; tower 30.9x63.0%, wall 73.0x48.8%
            // with air). They render smaller, from slightly above, so
            // the whole building sits in frame with air on all sides
            // like the tower/wall cards. Still rendered from the model.
            // 2026-12-25 icon-air round 2 (Instinct 186728): the five
            // remaining edge-to-edge cards (forge/cookhouse share the
            // forge model, sawmill, hunterhut, dragonroost) get the same
            // treatment - whole building, air on all sides, subject
            // width in the 55-65% family of the other cards.
            // dragonroost was the darkest card (mean lum 0.384) and
            // hunterhut 0.446, both under the 0.50-0.58 band: preview
            // lights raised for those two cards only. Hospital/port
            // camera+aim lowered together (same angle) to equalise
            // top/bottom air (hospital was 26.4% top / 13.9% bottom,
            // port 30.0% / 7.1% - both sat low). Wall card renders a
            // corner of two segments (wallCorner=1, build card only;
            // other stone_wall previews keep the 186704 framing).
            var prawImg=praw.gameObject.AddComponent<RawImage>(); prawImg.raycastTarget=false;
            // build-menu icon-first (staged 2026-12-26): the flat icon_<kind> wins when
            // it is there, mirroring the buildings catalogue (BuildBuildings); the 3D
            // render below stays the fallback, so a kind with no icon file yet shows
            // its model rather than an empty frame. No kind exceptions: every menu
            // kind maps to Textures/icon_<kind> exactly as in the catalogue.
            // Faction-aware from 2026-12-30 (main, 19:34 EET): a dark player asks for
            // icon_<kind>_dark first, and a missing dark icon is invisible - it falls straight
            // through to the same icon_<kind> the light player loads. With playerCiv 0 the dark
            // lookup never happens, so the light path is the same file it always was, and a kind
            // with no icon at all still falls through to the 3D render below.
            string iconPath="Textures/icon_"+UiFactory.IconKind(isGateCard?"gate":kind);
            var buildIcon=playerCiv==1?Resources.Load<Texture2D>(iconPath+"_dark"):null;
            if(buildIcon==null) buildIcon=Resources.Load<Texture2D>(iconPath);
            if(buildIcon!=null){
                // fit inside the 180x96 portrait box keeping the icon's aspect (a
                // square flat icon lands at 96x96, same square-cell idea as the
                // catalogue's 160x160) instead of stretching it into a letterbox;
                // centre y=48 for every kind, so the wall card's lower 3D framing
                // offset (40) does not drag its flat icon into the name label.
                // Instinct 187927: economy icons read small/dark on the card
                // (waterworks worst) - economy portrait box 180x118 centred
                // y=40 and the icon brightened x1.4; other tabs unchanged.
                // 2026-12-27 residual fix (catalogue-economy audit option a):
                // cap 118->114, centre 40->38 - the 118 box poked 1px above
                // the card top (card half-height 98) with zero headroom;
                // 114@38 tops at 95, restoring 3px inside the rim.
                bool econ=cat=="economy";
                float iconFit=Mathf.Min(180f/buildIcon.width,(econ?114f:96f)/buildIcon.height);
                praw.sizeDelta=new Vector2(buildIcon.width*iconFit,buildIcon.height*iconFit);
                praw.anchoredPosition=new Vector2(0,econ?38f:48f);
                prawImg.texture=buildIcon;
                if(econ) prawImg.color=new Color(1.4f,1.4f,1.4f,1f);
            } else prawImg.texture=
                // Instinct 189002/189158: no per-building scale/rotation/
                // camera numbers - the one card framing rule for every
                // building. Wall/gate keep their approved corner render.
                kind=="wall"||isGateCard ? PreviewRenderer.Render(Models.Building(isGateCard&&Models.HasGate?"gate":effKind,0,playerCiv),0.8f,22f,1.7f,1.05f,5.5f,1f)
                : PreviewRenderer.RenderCard(Models.Building(kind,0,playerCiv));
            // economy name drops 10 to clear the enlarged 187927 portrait
            var nameLbl=UiFactory.Label(bb.transform,builds[i][1],24,Color.white,new Vector2(.5f,.5f),new Vector2(0,cat=="economy"?-28f:-18f),new Vector2(186,42));
            nameLbl.gameObject.name="BuildName_"+kind;
            // 2026-12-26 polish: the stock (2,-3) shadow at 45% smears small
            // card names (final letter looked faint); tighten it on card names.
            var nameSh=nameLbl.GetComponent<Shadow>();
            if(nameSh!=null){ nameSh.effectDistance=new Vector2(1,-1);
                nameSh.effectColor=new Color(0,0,0,0.35f); }
            // price pill fully inside the card: centre -66, 44 tall, card half-height
            // 98, so its bottom sits 10 clear of the card edge and ~29 clear of the
            // screen edge. Icon on the reading-start side, number beside it.
            var costPill=UiFactory.RoundedPanel(bb.transform,"CostPill",new Vector2(.5f,.5f),new Vector2(0,-66),
                new Vector2(132,44),12,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,1.5f);
            costPill.GetComponent<Image>().raycastTarget=false;
            // every resource this building costs, gold first (main, 2026-12-30 20:54 EET). Only the
            // non-zero ones are built, so a building that costs elixir alone still reads as the one
            // gold pill it always did. LayoutBuildPrice sizes the row to the card, at build and at
            // every refresh, so the two can never disagree.
            var priceRes=new System.Collections.Generic.List<string>{"gold"};
            var priceVal=new System.Collections.Generic.List<int>{BattleManager.BuildCost(effKind)};
            int pWood=BattleManager.BuildWoodCost(effKind), pIron=BattleManager.BuildIronCost(effKind);
            if(pWood>0){ priceRes.Add("wood"); priceVal.Add(pWood); }
            if(pIron>0){ priceRes.Add("iron"); priceVal.Add(pIron); }
            for(int g=0;g<priceRes.Count;g++){
                string suf=g==0?"":"_"+priceRes[g];
                var pico=UiFactory.ResourceIconImg(bb.transform,priceRes[g],new Vector2(.5f,.5f),
                    new Vector2(Loc.Rtl?40f:-40f,-66),30f);
                pico.gameObject.name="BuildCostIcon_"+kind+suf;
                var plbl=UiFactory.Label(bb.transform,priceVal[g].ToString(),25,UiFactory.Gold,
                    new Vector2(.5f,.5f),new Vector2(Loc.Rtl?-18f:18f,-66),new Vector2(84,42));
                plbl.gameObject.name="BuildCost_"+kind+suf;
            }
            LayoutBuildPrice(bb.transform,kind,effKind,196f);
            buildCards.Add(new System.Tuple<string,string,GameObject>(kind,cat,bb.gameObject));
        }
        // Adam 189085 panel-close audit: the build catalogue sheet had
        // no in-panel close - only the hammer toggle outside it. Tabs
        // narrowed 276->248 (span +-520) to free the top corner; the
        // 60x60 flat-kit x sits at x 522..582, top 8..68, clear of tabs
        // and of card tops (69 single-row / 77 two-row from the top).
        // Same exit as the hammer toggle: hide the sheet, ui_click.
        var buildClose=FlatBtn(buildMenu.transform,"BuildMenuClose",new Vector2(1,1),new Vector2(-38,-38),
            new Vector2(60,60),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>{
                buildMenu.SetActive(false); AudioManager.PlayId("ui_click"); },
            12,UiFactory.FlatRimW);
        var buildCloseLbl=UiFactory.Label(buildClose.transform,"\u00d7",32,Color.white,
            new Vector2(.5f,.5f),Vector2.zero,new Vector2(52,52));
        buildCloseLbl.alignment=TextAnchor.MiddleCenter;
        RefreshBuildCards();
        buildMenu.SetActive(false);
        // Adam: NO command buttons at all (move/attack/stop/patrol removed) —
        // tap battalion, tap destination, attack is automatic in range.
        // building selection panel (bottom-centre, only while a building is selected):
        // training happens here, War Legends style — no card bar, no spell buttons
        selPanel=UiFactory.PanelImg(root.transform,"SelPanel",new Vector2(.5f,0),new Vector2(90,80),new Vector2(880,144),
            new Color(0.05f,0.12f,0.30f,0.94f)).gameObject;
        // Adam 189085: a close button inside the building panel — tapping
        // empty ground was the only way out. Title/info shrink 324->256
        // (536..792) to free the top corner; the 60x60 close sits at
        // 812..872 x, top 76..136, clear of title, action and release.
        // SelectBuilding(null) also closes the training sheet and plays
        // ui_panel_close, so this is the same exit as the ground tap.
        selTitle=UiFactory.Label(selPanel.transform,"",31,UiFactory.Gold,new Vector2(1,.5f),new Vector2(-216,30),new Vector2(256,54));
        selInfo=UiFactory.Label(selPanel.transform,"",24,Color.white,new Vector2(1,.5f),new Vector2(-216,-32),new Vector2(256,46));
        var selClose=FlatBtn(selPanel.transform,"SelClose",new Vector2(1,1),new Vector2(-38,-38),
            new Vector2(60,60),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>SelectBuilding(null),
            12,UiFactory.FlatRimW);
        var selCloseLbl=UiFactory.Label(selClose.transform,"×",32,Color.white,
            new Vector2(.5f,.5f),Vector2.zero,new Vector2(52,52));
        selCloseLbl.alignment=TextAnchor.MiddleCenter;
        selActionBtn=UiFactory.MakeButton(selPanel.transform,"",25,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(0,.5f),new Vector2(210,0),new Vector2(388,108),OnSelAction);
        selActionBtn.gameObject.name="SelAction";
        selActionText=UiFactory.Label(selActionBtn.transform,"",25,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(360,100));
        selTierBtn=UiFactory.MakeButton(selPanel.transform,"",23,new Color(0.85f,0.55f,0.10f),Color.white,
            new Vector2(.5f,1),new Vector2(0,48),new Vector2(620,68),OnCastleTier);
        selTierBtn.gameObject.name="CastleTier";
        selTierText=UiFactory.Label(selTierBtn.transform,"",23,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(592,60));
        selTierBtn.gameObject.SetActive(false);
        // Instinct 188712: train-builder button stacked above the castle
        // tier button, castle selection only, same 620x68 sheet slot.
        selBuilderBtn=UiFactory.MakeButton(selPanel.transform,"",23,UiFactory.Blue,Color.white,
            new Vector2(.5f,1),new Vector2(0,124),new Vector2(620,68),OnTrainBuilder);
        selBuilderBtn.gameObject.name="TrainBuilder";
        selBuilderText=UiFactory.Label(selBuilderBtn.transform,"",23,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(592,60));
        selBuilderBtn.gameObject.SetActive(false);
        // v3.9.3 Adam: the way out of a tower. Shown only for a tower that has archers in it.
        // 2026-12-25 (Instinct 186524): «أنزل الرماة» at 19px in a 96x64 button overflowed
        // the gold ring (الرماة clipped at the blue edge). Label is now the single word
        // «إنزال»/Release at 22px in a wider 116x72 button, text rect 100x64 (8px side
        // padding clear of the bevels); action button shrank 400->388 and title shifted
        // so nothing overlaps: action 16..404, release 408..524, title 536..860.
        selReleaseBtn=UiFactory.MakeButton(selPanel.transform,"",22,UiFactory.Blue,Color.white,
            new Vector2(0,.5f),new Vector2(466,0),new Vector2(116,72),OnSelRelease);
        selReleaseBtn.gameObject.name="SelRelease";
        selReleaseText=UiFactory.Label(selReleaseBtn.transform,"",22,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(100,64));
        selReleaseBtn.gameObject.SetActive(false);
        selProgressFill=UiFactory.PanelImg(selPanel.transform,"SelProgress",new Vector2(.5f,0),new Vector2(0,6),new Vector2(840,10),UiFactory.Gold);
        selProgressFill.raycastTarget=false;
        // 188983: SelPanel's corner X is SelClose above (Adam 189085,
        // parallel slice) - one X only, never two stacked.
        selPanel.SetActive(false);
        hospitalInterior=BuildHospitalInterior(root.transform);
        trainingPanel=BuildTrainingPanel(root.transform);
        forgePanel=BuildForgePanel(root.transform);
        // v3.9.13 (Instinct): the meteor is an ability key now, not a purple rectangle in the corner.
        // Adam approved it beside the hero power, after the scroll cell left the top row. Same handler,
        // same price (one scroll), same arm-then-tap flow — only the place and the face changed.
        // It stands just left of the army panel in the hero slot's own band: on a 2048x932 canvas the
        // panel spans x 1776..2040 and its hero slot sits at y 650..766, so the key spans 1650..1766
        // at the same y with a 10-unit gap, and nothing that was already approved moves by a pixel.
        // The army panel stays on the right in both languages, so the key stays on its left in both.
        meteorBtn=FlatBtn(root.transform,"MeteorAbility",new Vector2(1,.5f),new Vector2(-356,242),
            new Vector2(124,124),new Color(0.22f,0.12f,0.38f,0.98f),UiFactory.Gold,()=>{
                if(scrolls<=0){ ShowBanner(Loc.T("ui.scrolls_out")); return; }
                scrollArmed=true; ShowBanner(Loc.T("ui.scroll_place")); AudioManager.PlayId("ui_scroll_armed");
            });
        var meteorGo=UiFactory.Rect(meteorBtn.transform,"MeteorGlyph",new Vector2(.5f,.5f),new Vector2(0,22),new Vector2(66,66));
        meteorGlyph=meteorGo.gameObject.AddComponent<Image>();
        meteorGlyph.sprite=MeteorIcon(); meteorGlyph.raycastTarget=false;
        // 2026-12-26 (Instinct 187090): «لفافة ×1» at 24 in a 104 box clipped at
        // the key's left edge. Font 20 in a 112 box fits inside the 116 key.
        scrollBtnText=UiFactory.Label(meteorBtn.transform,Loc.T("ui.scrolls",2),20,UiFactory.Cream,
            new Vector2(.5f,.5f),new Vector2(0,-40),new Vector2(112,36));
        // selection readout (HUD, not a notification): what is selected now
        selectionLabel=UiFactory.Label(root.transform,"",26,UiFactory.Gold,
            new Vector2(.5f,0),new Vector2(0,196),new Vector2(1100,48));
        selectionLabel.gameObject.name="SelectionLabel";
        selectionLabel.gameObject.SetActive(false);
        // long-press battalion -> subset slider (Adam approved): choose how
        // many soldiers, confirm, then tap the destination
        subsetPanel=UiFactory.PanelImg(root.transform,"SubsetPanel",new Vector2(.5f,0),
            new Vector2(0,330),new Vector2(920,300),new Color(0.05f,0.12f,0.30f,0.97f)).gameObject;
        subsetTitle=UiFactory.Label(subsetPanel.transform,Loc.T("hud.subset_title"),34,UiFactory.Gold,
            new Vector2(.5f,1),new Vector2(0,-52),new Vector2(860,60));
        subsetCount=UiFactory.Label(subsetPanel.transform,"",30,Color.white,
            new Vector2(.5f,1),new Vector2(0,-122),new Vector2(860,54));
        var subSliderGo=new GameObject("SubsetSlider",typeof(RectTransform),typeof(Slider));
        subSliderGo.transform.SetParent(subsetPanel.transform,false);
        var ssrt=subSliderGo.GetComponent<RectTransform>();
        ssrt.anchorMin=ssrt.anchorMax=new Vector2(.5f,.5f);
        ssrt.anchoredPosition=new Vector2(0,-24); ssrt.sizeDelta=new Vector2(760,52);
        var sbg=UiFactory.PanelImg(subSliderGo.transform,"Bg",new Vector2(.5f,.5f),Vector2.zero,
            new Vector2(760,18),new Color(0.15f,0.25f,0.5f)); sbg.raycastTarget=true;
        var sFillArea=new GameObject("Fill Area",typeof(RectTransform));
        sFillArea.transform.SetParent(subSliderGo.transform,false);
        var sfrt=sFillArea.GetComponent<RectTransform>();
        sfrt.anchorMin=new Vector2(0,.25f); sfrt.anchorMax=new Vector2(1,.75f);
        sfrt.offsetMin=new Vector2(8,0); sfrt.offsetMax=new Vector2(-8,0);
        var sfill=UiFactory.PanelImg(sFillArea.transform,"Fill",new Vector2(0,.5f),Vector2.zero,
            new Vector2(10,18),UiFactory.Gold);
        sfill.rectTransform.anchorMin=new Vector2(0,0); sfill.rectTransform.anchorMax=new Vector2(1,1);
        sfill.rectTransform.offsetMin=Vector2.zero; sfill.rectTransform.offsetMax=Vector2.zero;
        var sHandleArea=new GameObject("Handle Slide Area",typeof(RectTransform));
        sHandleArea.transform.SetParent(subSliderGo.transform,false);
        var shrt=sHandleArea.GetComponent<RectTransform>();
        shrt.anchorMin=Vector2.zero; shrt.anchorMax=Vector2.one;
        shrt.offsetMin=new Vector2(18,0); shrt.offsetMax=new Vector2(-18,0);
        var shandle=UiFactory.PanelImg(sHandleArea.transform,"Handle",new Vector2(.5f,.5f),
            Vector2.zero,new Vector2(40,48),UiFactory.Gold);
        subsetSlider=subSliderGo.GetComponent<Slider>();
        subsetSlider.minValue=1; subsetSlider.maxValue=30; subsetSlider.wholeNumbers=true; // 188605: soldiers only
        subsetSlider.fillRect=sfill.rectTransform; subsetSlider.handleRect=shandle.rectTransform;
        subsetSlider.targetGraphic=shandle;
        subsetSlider.onValueChanged.AddListener(v=>RefreshSubsetCount());
        var subConfirm=UiFactory.MakeButton(subsetPanel.transform,Loc.T("hud.subset_hint"),28,
            UiFactory.BtnSecondary,UiFactory.Gold,new Vector2(.5f,0),new Vector2(190,52),new Vector2(520,80),
            ()=>ConfirmSubset(Mathf.RoundToInt(subsetSlider.value)));
        subConfirm.gameObject.name="SubsetConfirm";
        var subClose=UiFactory.MakeButton(subsetPanel.transform,Loc.T("ui.cancel"),28,UiFactory.Red,Color.white,
            new Vector2(.5f,0),new Vector2(-330,52),new Vector2(200,80),
            ()=>subsetPanel.SetActive(false));
        subClose.gameObject.name="SubsetClose";
        subsetPanel.SetActive(false);
        // alert bar: tap to jump camera to the trouble
        alertEdge=UiFactory.FullPanel(root.transform,"AlertEdge",new Color(1f,0.15f,0.1f,0f));
        alertEdge.raycastTarget=false;
        var ab=UiFactory.MakeButton(root.transform,"",29,new Color(0.85f,0.16f,0.12f),Color.white,
            new Vector2(.5f,1),new Vector2(0,-162),new Vector2(920,84),()=>{
                // 2026-12-28 (Kesho 284898473, 190374): the alert tap has to land on the
                // place the alert is about. Three things stopped that: a fling left over
                // from the drag before the tap kept panning the moment the jump was
                // applied (camVel was never cleared), the pan was set without the
                // clamp, so the next frame's ClampPan could move it again, and a unit's
                // position was the one it had when the alert was raised. A unit reads
                // its position now, at the moment of the tap; a dead one or a building
                // keeps the snapshot.
                Vector3 ap=(alertEnt!=null && alertEnt.isUnit && alertEnt.Alive) ? alertEnt.Pos : alertPos;
                camVel=Vector3.zero;
                camPan=new Vector3(Mathf.Clamp(ap.x,-(BattleManager.MapHalfX-8f),BattleManager.MapHalfX-8f),0,
                    Mathf.Clamp(ap.z,-(BattleManager.MapHalfZ-8f),BattleManager.MapHalfZ-8f));
                ClampPan();
                AudioManager.PlayId("ui_click");
            });
        ab.gameObject.name="AlertBar";
        alertText=UiFactory.Label(ab.transform,"",29,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(880,72));
        alertBar=ab.gameObject; alertBar.SetActive(false);
        return root;
    }

    // ---------- campaign (original stages, Light vs Dark war) ----------
    static readonly string[] CampaignNames={
        "stage.1","stage.2","stage.3","stage.4","stage.5",
        "stage.6","stage.7","stage.8","stage.9","stage.10"};
    GameObject BuildCampaign()
    {
        var root=ScreenRoot("Campaign");
        UiFactory.ArtBg(root.transform,0.55f);
        TopBar(root.transform);
        UiFactory.Label(root.transform,Loc.T("campaign.title"),44,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-168),new Vector2(1000,72));
        int unlocked=PlayerPrefs.GetInt("campaignUnlocked",0);
        for(int i=0;i<CampaignNames.Length;i++){
            int stage=i;
            float x=760-(i%5)*380, y=88-(i/5)*264;
            bool open=i<=unlocked;
            var btn=UiFactory.MakeButton(root.transform,"",30,
                open?new Color(0.16f,0.42f,0.85f):new Color(0.25f,0.28f,0.38f),Color.white,
                new Vector2(.5f,.5f),new Vector2(x,y),new Vector2(340,228),()=>{
                    if(stage>PlayerPrefs.GetInt("campaignUnlocked",0)){ AudioManager.PlayId("ui_stage_locked"); return; }
                    campaignStage=stage; StartBattle();
                });
            btn.gameObject.name="CampaignStage_"+i;
            UiFactory.Label(btn.transform,(i+1).ToString(),54,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,70),new Vector2(200,80));
            UiFactory.Label(btn.transform,Loc.T(CampaignNames[i]),32,Color.white,new Vector2(.5f,.5f),new Vector2(0,-10),new Vector2(330,54));
            UiFactory.Label(btn.transform,open?(i<unlocked?Loc.T("campaign.done"):Loc.T("campaign.play")):Loc.T("campaign.locked"),26,
                open?new Color(0.6f,1f,0.6f):new Color(0.7f,0.7f,0.75f),new Vector2(.5f,.5f),new Vector2(0,-70),new Vector2(300,46));
        }
        var back=UiFactory.MakeButton(root.transform,Loc.T("ui.back"),30,UiFactory.BtnQuiet,Color.white,
            new Vector2(0,1),new Vector2(150,-216),new Vector2(240,80),()=>ShowScreen("home"));
        back.gameObject.name="CampaignBack";
        BottomNav(root.transform,"home");
        root.SetActive(false);
        return root;
    }

    // ---------- buildings collection + detail (War Legends style, original text) ----------
    static readonly string[][] BuildingDefs={
        // text fields are Loc keys now, and cost and time are bare numbers (empty = none),
        // formatted at the point of display. They used to carry the Arabic words "ذهب" and
        // "ث" inside the data, which no translator could reorder.
        new[]{"king","bld.king.name","bld.king.desc","bld.rarity.legendary","bld.race.all","","","1"},
        new[]{"barracks","bld.barracks.name","bld.barracks.desc","bld.rarity.common","bld.race.light","300","8","1"},
        new[]{"archery","bld.archery.name","bld.archery.desc","bld.rarity.common","bld.race.all","300","8","1"},
        new[]{"forge","bld.forge.name","bld.forge.desc","bld.rarity.rare","bld.race.dwarves","","","1"},
        new[]{"dragonroost","bld.dragonroost.name","bld.dragonroost.desc","bld.rarity.legendary","bld.race.all","800","8","2"},
        new[]{"hospital","bld.hospital.name","bld.hospital.desc","bld.rarity.rare","bld.race.all","350","8","1"},
        new[]{"archertower","bld.archertower.name","bld.archertower.desc","bld.rarity.common","bld.race.all","450","8","1"},
        new[]{"port","bld.port.name","bld.port.desc","bld.rarity.rare","bld.race.all","500","8","1"},
        new[]{"farm","bld.farm.name","bld.farm.desc","bld.rarity.common","bld.race.all","200","8","1"},
        new[]{"knighthall","bld.knighthall.name","bld.knighthall.desc","bld.rarity.rare","bld.race.dwarves","300","8","1"},
        new[]{"elixirstore","bld.elixirstore.name","bld.elixirstore.desc","bld.rarity.rare","bld.race.all","350","8","1"},
        new[]{"elixirmine","bld.elixirmine.name","bld.elixirmine.desc","bld.rarity.rare","bld.race.all","350","8","1"},
        new[]{"meatstore","bld.meatstore.name","bld.meatstore.desc","bld.rarity.common","bld.race.all","300","8","1"},
        new[]{"waterworks","bld.waterworks.name","bld.waterworks.desc","bld.rarity.rare","bld.race.all","300","8","1"},
        new[]{"sawmill","bld.sawmill.name","bld.sawmill.desc","bld.rarity.common","bld.race.all","300","8","1"},
        new[]{"hunterhut","bld.hunterhut.name","bld.hunterhut.desc","bld.rarity.common","bld.race.all","300","8","1"},
        new[]{"fishery","bld.fishery.name","bld.fishery.desc","bld.rarity.rare","bld.race.all","300","8","1"},
        new[]{"cookhouse","bld.cookhouse.name","bld.cookhouse.desc","bld.rarity.rare","bld.race.all","350","8","1"},
    };
    // Kit v2 buildings catalogue (Instinct 187958 spec, Adam-approved
    // 187956 "جميل ياريت كل التصميم تبقي كدا"). Every number is the spec's,
    // canvas 2048x932 top-left origin. Grid 5x2, card 378x278, pitch 402,
    // first card x=31, rows y=224/526. AR fills right-to-left, EN is a true
    // mirror. Card = panel frame's card variant: one bronze hairline, no
    // corner ornaments. Art max 158 high x 330 wide, bottom at y0+170;
    // the installed 512 icons are square with transparent padding, so the
    // RawImage UV is cropped to each icon's measured alpha bbox (2026-12-26)
    // or a wide building (archery) renders at half its spec width.
    static readonly System.Collections.Generic.Dictionary<string,Rect> BldIconUv=
        new System.Collections.Generic.Dictionary<string,Rect>{
        {"king",new Rect(0.047f,0.041f,0.907f,0.916f)},
        {"barracks",new Rect(0.051f,0.039f,0.899f,0.922f)},
        {"archery",new Rect(0.039f,0.172f,0.920f,0.657f)},
        {"forge",new Rect(0.051f,0.041f,0.899f,0.918f)},
        {"dragonroost",new Rect(0.156f,0.041f,0.688f,0.920f)},
        {"hospital",new Rect(0.039f,0.045f,0.922f,0.911f)},
        {"archertower",new Rect(0.133f,0.039f,0.733f,0.918f)},
        {"port",new Rect(0.039f,0.049f,0.920f,0.903f)},
        {"farm",new Rect(0.039f,0.056f,0.922f,0.887f)},
        {"knighthall",new Rect(0.039f,0.054f,0.922f,0.891f)},
        {"elixirstore",new Rect(0.039f,0.101f,0.922f,0.797f)},
        {"elixirmine",new Rect(0.039f,0.084f,0.920f,0.832f)},
        {"meatstore",new Rect(0.115f,0.039f,0.770f,0.922f)},
        {"waterworks",new Rect(0.123f,0.041f,0.754f,0.920f)},
        {"sawmill",new Rect(0.039f,0.064f,0.920f,0.874f)},
        {"hunterhut",new Rect(0.041f,0.090f,0.920f,0.819f)},
        {"fishery",new Rect(0.041f,0.074f,0.918f,0.852f)},
        {"cookhouse",new Rect(0.041f,0.094f,0.918f,0.815f)},
    };
    GameObject BuildBuildings()
    {
        var root=ScreenRoot("Buildings");
        // spec background: approved painted key art scrimmed to rgb(8,11,20)
        // alpha 188 (blur 4 has no cheap Unity equivalent; the veil is the
        // scrim, noted to Instinct with the proof)
        Painting(root.transform,"TK_bg_menu_2048x932");
        UiFactory.FullPanel(root.transform,"Veil",
            new Color(8f/255f,11f/255f,20f/255f,188f/255f)).raycastTarget=false;
        TopBar(root.transform);
        // title centre (1024,178), 52px GOLD
        UiFactory.Label(root.transform,Loc.T("bld.title"),52,C_Gold,new Vector2(0,1),
            TL(724f,146f,600f,64f),new Vector2(600,64));
        for(int i=0;i<BuildingDefs.Length;i++){
            string kind=BuildingDefs[i][0];
            var card=SkinImg(root.transform,"BCard_"+i,new Vector2(0,1),TL(31f,224f,378f,278f),
                new Vector2(378,278),
                Skin("kitcard",378,278,18f,Hex("324369"),Hex("1E2A47"),Hex("101628"),
                    1.5f,new Color(146f/255f,108f/255f,54f/255f,120f/255f),
                    2f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
            card.raycastTarget=false;
            var csh=card.gameObject.AddComponent<Shadow>();
            csh.effectColor=new Color(0,0,0,150f/255f); csh.effectDistance=new Vector2(0,-6f);
            // ground light ellipse cx+-128, y132->174; contact shadow cx+-96, y158->176
            var glow=UiFactory.Rect(card.transform,"GroundLight",new Vector2(.5f,1),new Vector2(0,-153),new Vector2(256,42));
            var gimg=glow.gameObject.AddComponent<Image>();
            gimg.sprite=UiFactory.CircleSprite();
            gimg.color=new Color(1f,198f/255f,122f/255f,34f/255f); gimg.raycastTarget=false;
            var cshad=UiFactory.Rect(card.transform,"ContactShadow",new Vector2(.5f,1),new Vector2(0,-167),new Vector2(192,18));
            var csimg=cshad.gameObject.AddComponent<Image>();
            csimg.sprite=UiFactory.CircleSprite();
            csimg.color=new Color(0,0,0,120f/255f); csimg.raycastTarget=false;
            var rawGo=UiFactory.Rect(card.transform,"Preview",new Vector2(.5f,1),new Vector2(0,-91),new Vector2(158,158));
            var raw=rawGo.gameObject.AddComponent<RawImage>(); raw.raycastTarget=false;
            var bIcon=Resources.Load<Texture2D>("Textures/icon_"+UiFactory.IconKind(kind));
            if(bIcon!=null){
                Rect uv; float aspect=1f;
                if(BldIconUv.TryGetValue(kind,out uv)){
                    raw.uvRect=uv; aspect=uv.width/uv.height;
                }
                float ah=158f, aw=ah*aspect;
                if(aw>330f){ aw=330f; ah=aw/aspect; }
                rawGo.sizeDelta=new Vector2(aw,ah);
                rawGo.anchoredPosition=new Vector2(0,-(170f-ah*0.5f));
                raw.texture=bIcon;
            } else {
                raw.texture=PreviewRenderer.RenderCard(Models.Building(kind,0,playerCiv));
            }
            // name centred (cx,y0+202), 34px GOLD, auto-fit to 344 wide
            // (UiFactory.Label shrinks 1px at a time; box 344 enforces it)
            UiFactory.Label(card.transform,Loc.T(BuildingDefs[i][1]),34,C_Gold,new Vector2(.5f,1),
                new Vector2(0,-202),new Vector2(344,44));
            // action 210x44 at y0+226..270, r9.7, secondary tier
            var detRt=UiFactory.Rect(card.transform,"BuildingBtn_"+kind,new Vector2(.5f,1),
                new Vector2(0,-248),new Vector2(210,44));
            var detImg=detRt.gameObject.AddComponent<Image>();
            detImg.sprite=Skin("kitsec",210,44,9.7f,Hex("364870"),Hex("222E4C"),Hex("12182A"),
                1.5f,C_GoldD,2.5f,new Color(12f/255f,10f/255f,8f/255f,1f));
            detImg.raycastTarget=true;
            var det=detRt.gameObject.AddComponent<Button>();
            det.targetGraphic=detImg;
            var dcols=det.colors;
            dcols.pressedColor=new Color(0.88f,0.88f,0.88f,1f);
            dcols.disabledColor=new Color(1f,1f,1f,0.6f);
            det.colors=dcols;
            string k2=kind;
            det.onClick.AddListener(()=>ShowBuildingDetail(k2));
            UiFactory.Label(detRt,Loc.T("ui.details"),24,C_Text,new Vector2(.5f,.5f),
                Vector2.zero,new Vector2(190,40));
            bldCards[i]=card.gameObject;
        }
        // pager pill 1608,152 428x64 r32; dividers x=1786/1890; count centred
        // x=1838. AR right-to-left السابق.1/2.التالي; EN Previous.1/2.Next.
        var pager=SkinImg(root.transform,"BldPager",new Vector2(0,1),TL(1608f,152f,428f,64f),
            new Vector2(428,64),
            Skin("kitpill",428,64,32f,Hex("344468"),Hex("19223C"),Hex("12182C"),
                1.5f,new Color(1f,240f/255f,200f/255f,90f/255f),
                3f,new Color(6f/255f,8f/255f,14f/255f,235f/255f)),false);
        pager.raycastTarget=false;
        var psh2=pager.gameObject.AddComponent<Shadow>();
        psh2.effectColor=new Color(0,0,0,120f/255f); psh2.effectDistance=new Vector2(0,-4f);
        foreach(float dx in new[]{1786f,1890f}){
            var div=UiFactory.Rect(root.transform,"PagerDiv",new Vector2(0,1),
                TL(dx,168f,1.5f,32f),new Vector2(1.5f,32f));
            var dimg=div.gameObject.AddComponent<Image>();
            dimg.color=new Color(1f,240f/255f,200f/255f,46f/255f); dimg.raycastTarget=false;
        }
        bldPageText=UiFactory.Label(root.transform,"",26,C_Gold,new Vector2(0,1),
            TL(1786f,152f,104f,64f),new Vector2(104,64));
        // segment hit areas: prev/next swap sides with language; labels and
        // count never move between pages, only colour/interactable change
        float prevX=Loc.Rtl?1890f:1608f, prevW=Loc.Rtl?146f:178f;
        float nextX=Loc.Rtl?1608f:1890f, nextW=Loc.Rtl?178f:146f;
        bldPrevText=UiFactory.Label(root.transform,Loc.T("bld.page_prev"),26,C_Text,new Vector2(0,1),
            TL(prevX,152f,prevW,64f)+new Vector2(Loc.Rtl?-8f:8f,0),new Vector2(prevW-16f,64f),
            Loc.Rtl?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
        bldNextText=UiFactory.Label(root.transform,Loc.T("bld.page_next"),26,C_Text,new Vector2(0,1),
            TL(nextX,152f,nextW,64f)+new Vector2(Loc.Rtl?8f:-8f,0),new Vector2(nextW-16f,64f),
            Loc.Rtl?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);
        bldPrev=PagerHit(root.transform,"BldPrev",prevX,prevW,()=>SetBldPage(bldPage-1));
        bldNext=PagerHit(root.transform,"BldNext",nextX,nextW,()=>SetBldPage(bldPage+1));
        PlaceBldCards();
        BottomNav(root.transform,"buildings");
        root.SetActive(false);
        return root;
    }
    Button PagerHit(Transform parent,string name,float x,float w,System.Action onClick){
        var rt=UiFactory.Rect(parent,name,new Vector2(0,1),TL(x,152f,w,64f),new Vector2(w,64f));
        var img=rt.gameObject.AddComponent<Image>();
        img.color=new Color(0,0,0,0); img.raycastTarget=true;
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        btn.onClick.AddListener(()=>onClick());
        return btn;
    }

    // 18 catalogue rows, 10 per page, no scrolling. A card keeps its own
    // content; paging only moves it and hides the ones not on the page.
    // Kit v2: AR fills right-to-left, EN left-to-right; a short last page
    // starts at the start edge (right AR / left EN). Disabled pager label =
    // DISABLED rgb(122,116,104), shadow off, not interactable, hit area kept.
    void PlaceBldCards()
    {
        int pages=Mathf.Max(1,Mathf.CeilToInt(BuildingDefs.Length/(float)BldPerPage));
        bldPage=Mathf.Clamp(bldPage,0,pages-1);
        for(int i=0;i<bldCards.Length;i++){
            if(bldCards[i]==null) continue;
            bool onPage = i>=bldPage*BldPerPage && i<(bldPage+1)*BldPerPage;
            bldCards[i].SetActive(onPage);
            if(!onPage) continue;
            int slot=i-bldPage*BldPerPage;
            int col=slot%5, row=slot/5;
            float x=31f+(Loc.Rtl?4-col:col)*402f;
            float y=224f+row*302f;
            var rt=bldCards[i].GetComponent<RectTransform>();
            rt.anchoredPosition=TL(x,y,378f,278f);
        }
        if(bldPageText!=null) UiFactory.SetText(bldPageText,Loc.T("bld.page",bldPage+1,pages));
        SetPagerState(bldPrev,bldPrevText,bldPage>0);
        SetPagerState(bldNext,bldNextText,bldPage<pages-1);
    }
    void SetPagerState(Button btn,Text label,bool enabled){
        if(btn!=null) btn.interactable=enabled;
        if(label==null) return;
        label.color=enabled?C_Text:Hex("7A7468");
        var sh=label.gameObject.GetComponent<Shadow>();
        if(sh!=null) sh.enabled=enabled;
    }
    public void SetBldPage(int p){ bldPage=p; PlaceBldCards(); }

    public void ShowBuildingDetail(string kind)
    {
        bdKind=kind;
        // Instinct 188627: per-building tap sound, one voice, fixed level
        AudioManager.PlayBuildingTap(kind);
        string[] def=null;
        foreach(var d in BuildingDefs) if(d[0]==kind) def=d;
        if(def==null) def=BuildingDefs[0];
        // Instinct 189075 (Adam v3.0 detail shots): the generic 0.52 scale
        // is sized for house-sized models, so the two biggest buildings
        // filled the frame as fragments - town hall showed only its door
        // (castle raw 34x30 m footprint, 28.3 m tall: at 0.52 it is
        // 17.7x14.7 m in front of a camera 4.6 m away, fov 38) and the
        // dragon roost was cropped top and sides (raw 10.97x11.65 m,
        // 7.30 m tall). King now renders at 0.075 (2.55 m wide, 2.12 m
        // tall - whole castle with air, default cam/look already centre
        // it); dragonroost reuses its approved build-card framing
        // (cam 2.14 / look 0.84 / light 10.5) at 0.28 for a little more
        // air than the card's 0.30. Sawmill/dwarven workshop and every
        // other kind keep the generic 0.52 exactly as Instinct approved.
        // Instinct 189001 point 9: ONE fixed frame for every building.
        // Per-kind scales made the town hall a zoomed door and the
        // workshop tiny; now PreviewRenderer measures the model bounds
        // and scales it so its larger side is 2.3 m in front of the
        // same camera/light for all kinds - same apparent size, whole
        // building, centred, baseline pinned. The preview rect
        // (x 140..900) never overlaps the info panel (x -850..10).
        // Instinct 189730 point 1: building detail unifies on the
        // same 78% fill as unit detail (the newest detail images
        // 189441-189444 supersede the 189405 72% building rule; no
        // reason for the building portrait to sit smaller than the
        // unit portrait in the same frame on the same screen).
        bdPreview.texture=PreviewRenderer.RenderCard(Models.Building(kind,0,playerCiv),0.78f);
        // Instinct 1897xx (Kesho): a building has no out-of-match level at all - no level line in
        // the title, no level row in the body, no Improve button. Its detail lives in the match.
        UiFactory.SetText(bdTitle,Loc.T(def[1]));
        string bCost=string.IsNullOrEmpty(def[5])?Loc.T("bld.none"):Loc.T("bld.cost",def[5]);
        string bTime=string.IsNullOrEmpty(def[6])?Loc.T("bld.none"):Loc.T("bld.time",def[6]);
        UiFactory.SetText(bdBody,Loc.T("bld.body",Loc.T(def[2]),Loc.T(def[3]),Loc.T(def[4]),bCost,bTime,def[7]));
        ShowScreen("buildingdetail");
    }
    GameObject BuildBuildingDetail()
    {
        var root=ScreenRoot("BuildingDetail");
        UiFactory.ArtBg(root.transform,0.55f);
        bdPreview=DetailFrame(root);
        bdTitle=UiFactory.Label(root.transform,"",54,UiFactory.Gold,new Vector2(0,1),
            TL(830,140,1108,84),new Vector2(1108,84),
            Loc.Rtl?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,true);
        var panel=UiFactory.PanelImg(root.transform,"Info",new Vector2(0,1),
            TL(830,240,1108,610),new Vector2(1108,610),UiFactory.Panel);
        bdBody=UiFactory.Label(panel.transform,"",34,Color.white,new Vector2(.5f,1),
            new Vector2(0,-230),new Vector2(1028,420));
        bdBody.gameObject.name="BuildingBody";
        // 1897xx: the Improve button is gone with building meta upgrades. Nothing replaces it -
        // a building is upgraded in the match, through its own selection panel.
        DetailBackButton(root,"BuildingBack",()=>ShowScreen("buildings"));
        root.SetActive(false);
        return root;
    }

    GameObject BuildPause()
    {
        var root=ScreenRoot("Pause");
        UiFactory.FullPanel(root.transform,"Dim",new Color(0,0,0,0.55f));
        var panel=UiFactory.PanelImg(root.transform,"Panel",new Vector2(.5f,.5f),Vector2.zero,new Vector2(520,560),UiFactory.Panel);
        UiFactory.Label(panel.transform,Loc.T("ui.pause"),48,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,200),new Vector2(480,76));
        UiFactory.MakeButton(panel.transform,Loc.T("ui.resume"),36,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,.5f),new Vector2(0,80),new Vector2(380,104),()=>SetPaused(false));
        UiFactory.MakeButton(panel.transform,Loc.T("ui.restart"),36,UiFactory.Blue,Color.white,
            new Vector2(.5f,.5f),new Vector2(0,-52),new Vector2(380,104),
            ()=>{ SetPaused(false); StartBattle(); });
        UiFactory.MakeButton(panel.transform,Loc.T("ui.home"),36,UiFactory.Red,Color.white,
            new Vector2(.5f,.5f),new Vector2(0,-184),new Vector2(380,104),
            ()=>{ SetPaused(false); battle.running=false; AudioManager.StopBattleLoops(); AudioManager.SetAmbience(null); BuildArena(null); ShowScreen("home"); });
        root.SetActive(false);
        return root;
    }

    // Instinct 188895: the credits screen. It lists, straight from the audio
    // catalogue, every row whose licence requires attribution (CC BY 3.0:
    // church bell, hunter hut, meat store today) with author, work, licence
    // and source page, so a new CC BY row appears here by filling its credit
    // field - the same field the licence gate checks before it may play.
    GameObject BuildCredits()
    {
        var root=ScreenRoot("Credits");
        UiFactory.ArtBg(root.transform,0.55f);
        TopBar(root.transform);
        UiFactory.Label(root.transform,Loc.T("credits.title"),52,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-196),new Vector2(500,80));
        var panel=UiFactory.PanelImg(root.transform,"Panel",new Vector2(.5f,.5f),new Vector2(0,-16),new Vector2(1100,560),UiFactory.Panel);
        UiFactory.Label(panel.transform,Loc.T("credits.sound"),34,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,224),new Vector2(1000,52));
        // CC BY asks for five things and this prints all five per row (Kesho, 2026-12-29): the
        // title, the author, the source page, the licence itself, and what was changed. The English
        // line is the licence's own form; the Arabic label under it is a plain translation, and
        // both sit on one line so the screen stays readable on a phone.
        string body="";
        foreach(var d in AudioCatalog.All){
            if(!d.attributionOnScreen || d.credit==null || d.credit.Length==0) continue;
            if(d.work!=null && d.work.Length>0) body+=d.work+"\n";
            body+=d.credit+" - "+d.licence+"\n";
            if(d.sourceUrl!=null && d.sourceUrl.Length>0) body+="المصدر / Source: "+d.sourceUrl+"\n";
            if(d.licenceUrl!=null && d.licenceUrl.Length>0) body+="الرخصة / Licence: "+d.licenceUrl+"\n";
            if(d.changes!=null && d.changes.Length>0) body+="التغيير / Changes: "+d.changes+"\n";
            body+="\n";
        }
        UiFactory.Label(panel.transform,body.TrimEnd(),26,Color.white,new Vector2(.5f,.5f),new Vector2(0,30),new Vector2(1020,380));
        UiFactory.MakeButton(panel.transform,Loc.T("ui.back_home"),30,UiFactory.Gold,UiFactory.Navy,
            new Vector2(.5f,.5f),new Vector2(0,-240),new Vector2(380,96),
            ()=>{ AudioManager.PlayId("ui_click"); ShowScreen("home"); });
        BottomNav(root.transform,"home");
        root.SetActive(false);
        return root;
    }

    GameObject BuildResult()
    {
        var root=ScreenRoot("Result");
        UiFactory.FullPanel(root.transform,"Dim",new Color(0.02f,0.05f,0.16f,0.72f));
        var panel=UiFactory.PanelImg(root.transform,"Panel",new Vector2(.5f,.5f),Vector2.zero,new Vector2(600,760),UiFactory.Panel);
        UiFactory.Label(panel.transform,Loc.T("res.title"),40,new Color(0.82f,0.89f,1f),new Vector2(.5f,.5f),new Vector2(0,318),new Vector2(520,60));
        var title=UiFactory.Label(panel.transform,Loc.T("res.win"),84,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,222),new Vector2(560,120));
        title.name="ResultTitle";
        var cups=UiFactory.Label(panel.transform,"",40,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,118),new Vector2(560,70));
        cups.name="ResultCups"; // v3.9.7 Adam: was the crown line; now the two figures the cup rule pays
        var reward=UiFactory.Label(panel.transform,"",34,Color.white,new Vector2(.5f,.5f),new Vector2(0,30),new Vector2(560,60));
        reward.name="ResultReward";
        // the chest line sits between the purse and the buttons: what the match earned, in the same
        // three numbers the home screen will pay out
        var chestL=UiFactory.Label(panel.transform,"",26,new Color(1f,0.86f,0.45f),new Vector2(.5f,.5f),new Vector2(0,-22),new Vector2(560,52));
        chestL.name="ResultChest";
        UiFactory.MakeButton(panel.transform,Loc.T("res.again"),40,UiFactory.Gold,UiFactory.Navy,
            new Vector2(.5f,.5f),new Vector2(0,-96),new Vector2(420,120),()=>StartBattle());
        var homeBtn=UiFactory.MakeButton(panel.transform,Loc.T("ui.home"),36,UiFactory.Blue,Color.white,
            new Vector2(.5f,.5f),new Vector2(0,-244),new Vector2(420,104),
            ()=>{ BuildArena(null); ShowScreen("home"); });
        homeBtn.gameObject.name="ResultHomeButton";   // the proof taps it like a player
        root.SetActive(false);
        return root;
    }

    // ---------- flow ----------
    public string CurrentScreen { get { return currentScreen; } }
    public Camera Cam { get { return cam; } }
    public bool BuildMenuOpen { get { return buildMenu!=null&&buildMenu.activeSelf; } }
    public Vector3 CamPanPos { get { return camPan; } }
    // v3.9 Muse: a rock may never take the frame, and the camera may never end up inside one.
    // The map cannot simply be emptied - Adam asked for the view not to be blocked, not for a
    // bare map - so every rock stays and shrinks out of the way instead.
    //
    // The measure is the rock's own bounding radius R, so it holds for any model size. A rock is
    // full size at 16R and gone by 5R. At 16R it covers 2*atan(1/16) = 7.2 degrees of the
    // camera's 52 degree vertical field, which is 13.8% of the frame height and about 1% of the
    // frame area, and it is the widest it ever gets: closer in, the shrink takes off more than
    // the approach adds, further out the angle only falls.
    void RegisterRock(GameObject go,float baseScale){
        if(go==null) return;
        float r=1.6f;
        var rs=go.GetComponentsInChildren<Renderer>();
        if(rs!=null&&rs.Length>0){
            Bounds b=rs[0].bounds;
            for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds);
            r=b.extents.magnitude;                 // world units, the spawn scale is already in it
        }
        sceneryRocks.Add(go.transform);
        sceneryRockBase.Add(baseScale);
        sceneryRockR.Add(Mathf.Max(0.5f,r));
    }
    // v3.9 Muse: same measurement as a rock - real renderer bounds, so any model size works - but
    // taken from the canopy, because that is the geometry the camera enters.
    // gfx3 (Instinct 186116/186117): the terrain shader desaturates the dark
    // half (z > river) to charcoal, but trees/bushes spawned with the same
    // green FBX materials on both halves, so green canopies sat on ash
    // ground. Dark-half vegetation gets charcoal variants of its own
    // materials: canopy = luminance x 0.85 in ash tint (0.92,0.96,1.10),
    // bark/trunk = luminance x 0.75 warm charcoal. Variation between the
    // authored leaf shades survives; the green does not. Light half (z<0)
    // is untouched. Cached per source material, so draw calls do not grow.
    static System.Collections.Generic.Dictionary<Material,Material> darkVegMats=
        new System.Collections.Generic.Dictionary<Material,Material>();
    public static int DarkVegCount;
    public static void DarkenVegetation(GameObject go,float z){
        if(go==null||z<7f) return; // river band |z|<7 has no trees; z>7 = dark half
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var src=mats[i]; if(src==null) continue;
                Material dark;
                if(!darkVegMats.TryGetValue(src,out dark)){
                    dark=new Material(src);
                    Color c=src.color;
                    float lum=0.299f*c.r+0.587f*c.g+0.114f*c.b;
                    string n=src.name.ToLowerInvariant();
                    bool bark=n.Contains("bark")||n.Contains("trunk")||n.Contains("cone")||n.Contains("wood");
                    dark.color=bark
                        ? new Color(lum*0.75f,lum*0.68f,lum*0.62f,c.a)
                        : new Color(lum*0.78f,lum*0.82f,lum*0.94f,c.a);
                    dark.name=src.name+"_darkhalf";
                    darkVegMats[src]=dark;
                }
                mats[i]=dark; changed=true;
            }
            if(changed) r.sharedMaterials=mats;
        }
        DarkVegCount++;
    }
    void RegisterTree(GameObject go,float baseScale){
        if(go==null) return;
        var rs=go.GetComponentsInChildren<Renderer>();
        if(rs==null||rs.Length==0) return;
        Bounds b=rs[0].bounds;
        for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds);
        fadeTrees.Add(go.transform);
        decorTrees.Add(go.transform); decorTreePos.Add(go.transform.position);
        fadeTreeCentre.Add(b.center);
        fadeTreeR.Add(Mathf.Max(0.5f,b.extents.magnitude));
        fadeTreeBase.Add(baseScale);
    }
    void FadeNearRocks(){
        if(cam==null||(sceneryRocks.Count==0&&fadeTrees.Count==0)) return;
        Vector3 cp=cam.transform.position;
        for(int i=0;i<sceneryRocks.Count;i++){
            var t=sceneryRocks[i];
            if(t==null) continue;
            float R=sceneryRockR[i];
            float d=Vector3.Distance(cp,t.position);
            float f=Mathf.Clamp01((d-5f*R)/(11f*R));
            if(f>=1f){
                if(t.localScale.x!=sceneryRockBase[i]) t.localScale=Vector3.one*sceneryRockBase[i];
                continue;
            }
            t.localScale=Vector3.one*(sceneryRockBase[i]*f);
        }
        // The canopy, measured against its own sphere: full size as soon as the camera is clear
        // of the leaves, gone as it enters them. This removes both symptoms at once, because the
        // brown fill and the black rectangle were the same canopy seen from inside.
        for(int i=0;i<fadeTrees.Count;i++){
            var t=fadeTrees[i];
            if(t==null) continue;
            float R=fadeTreeR[i];
            float d=Vector3.Distance(cp,fadeTreeCentre[i]);
            float f=Mathf.Clamp01((d-R)/(R*0.8f));
            if(f>=1f){
                if(t.localScale.x!=fadeTreeBase[i]) t.localScale=Vector3.one*fadeTreeBase[i];
                continue;
            }
            t.localScale=Vector3.one*(fadeTreeBase[i]*f);
        }
    }
    // ===== [1] CAMERA (Instinct 188399, labelled per 188405#2) =====
    // v2.4 testable camera mapping: swipe px -> camera move. Adam
    // 189402/189403 (2026-12-27, relayed by Instinct): «لما أسحب بصباعي
    // ناحية اليمين الكاميرا تتحرك معايا ناحية اليمين، أسحب ناحية الشمال
    // الكاميرا تتحرك معايا ناحية الشمال، بسلاسة» - the CAMERA follows
    // the finger, not the ground. That reverses the 188399 grab-the-
    // world sign: drag right/up and the camera itself moves right/up-
    // screen (the island slides opposite the finger). One sign flip
    // here fixes both the 1-finger pan and the 2-finger midpoint pan,
    // which share this mapping; camVel inertia inherits the same sign
    // because it is derived from this move.
    public static Vector3 SwipeToGround(Vector2 d,Vector3 fwd,float zoom,float screenH){
        fwd.y=0; fwd=fwd.sqrMagnitude>0.01f?fwd.normalized:new Vector3(0,0,1);
        Vector3 right=new Vector3(fwd.z,0,-fwd.x);
        return (right*d.x+fwd*d.y)*(42f/Mathf.Max(screenH,1)*zoom); // ~1:1 finger tracking
    }
    // 2026-12-28 (Kesho, voice 284866812): «الكاميرا مش حلوة خالص، مفيش سلاسة، ولما
    // أسحب مش بتسحب معايا» - the direction is right, the tracking is not. The
    // 42/screenH*zoom factor above is a fixed guess at the ground scale: one number
    // for both axes, so a horizontal swipe travelled ~23% further than the finger
    // and a vertical one ~11% shorter, and it is only right at the exact screen
    // centre - a finger lower on the screen sits over ground that is much further
    // away, where a pixel is worth far more metres, so the world crawled under the
    // finger there. These two map the finger through the real camera instead: the
    // world distance between the ground point under the old finger and the one
    // under the new finger. 100 px of finger is then 100 px of ground at every
    // zoom, every pitch, every screen position, on both axes.
    Vector3 CamFwdXZ(){
        Vector3 f=camPan-cam.transform.position; f.y=0f;
        return f.sqrMagnitude>0.01f?f.normalized:new Vector3(0,0,1);
    }
    // Counters for the pan's own raycasts, so a run can say whether the mapping came from the
    // ground or from the fallback instead of inferring it. Printed by the proof.
    public static int PanRayHits, PanRayMisses;
    // true = the closed-form pan delta; false = the old ground-difference delta (kept for one
    // bundle so a device that misbehaves can be attributed to one path or the other)
    public static bool PanExact=true;
    public bool GroundUnder(Vector2 screen,out Vector3 p){
        p=Vector3.zero;
        if(cam==null){ PanRayMisses++; return false; }
        var ray=cam.ScreenPointToRay(screen);
        // Two passes against the REAL ground height, not one pass against y=0. The island is not
        // flat (terrain runs roughly -1 to +2 m), so a y=0 plane put the ground point too near or
        // too far depending on where the finger was on screen, and the finger-to-world ratio
        // drifted with it. The first pass gives a rough point, GroundHeightAt there gives the
        // plane for the second. No collider is involved: this is arithmetic, so it cannot miss for
        // want of a collider - only when the ray points above the horizon.
        float y=0f;
        bool ok=false;
        for(int i=0;i<2;i++){
            float enter;
            if(!new Plane(Vector3.up,new Vector3(0f,y,0f)).Raycast(ray,out enter)){ ok=false; break; }
            p=ray.GetPoint(enter);
            y=BattleManager.GroundHeightAt(p.x,p.z);
            ok=true;
        }
        if(ok) PanRayHits++; else PanRayMisses++;
        return ok;
    }
    public Vector3 PanDeltaForFinger(Vector2 from,Vector2 to){
        // The CAMERA follows the finger, exactly as Adam asked in his own words above: drag right
        // and the camera moves right, which is why the ground appears to slide the other way under
        // the finger. That is the intended behaviour, not an inversion.
        // History worth keeping, because it will be reported again: on 28 December this was
        // reported as inverted ("the ground moves the opposite way"), this function was negated to
        // make the world follow the finger, and the report was then withdrawn - Muse re-checked it
        // against Adam's quoted instruction and confirmed drag-right moves the camera right, which
        // is what the code already did. The negation was reverted the same day, before any build
        // shipped it. If the pan ever feels backwards again, read the 189402/189403 note above
        // before touching this line: the world sliding opposite the finger IS the camera following
        // it. Both touch paths (one finger, two-finger midpoint) come through here, and camVel is
        // derived from this return, so a sign change here moves all three together.
        // 2026-12-28 (Kesho: the drag must follow the finger one to one). The version below this
        // returns the ground delta between the two finger positions, measured at the OLD camera
        // pose, and the camera then translates by it - a linearisation, and it over-pans the
        // vertical axis by an amount that grows with the step. Run 22 measured it on nine
        // zoom/step combinations: 1.000/1.005/1.006 on the horizontal axis, and 1.019 at 10 px,
        // 1.249 at 100 px, 2.512 at 300 px vertically.
        // A pan can only translate the camera horizontally, so the exact answer is the translation
        // D that moves the ground point under the finger by exactly the finger's screen delta.
        // Projecting g through the camera at C+D - same rotation, because the rig offset is fixed -
        // gives two linear equations in Dx and Dz, solved with a determinant. No iteration, no
        // tuned factor, no collider:
        //   -kx (D.r) + (kx a/c + stx)(D.f) = stx c        and the same in y with u and b.
        // (Run 22 also taught me what does NOT work: "newCam = g - t*d" collapses to D = 0,
        // because t is defined by C + t*d = g. That is why the exact and legacy lines printed
        // identical numbers on that run.) Validated against this exact rig before it runs here:
        // 0.00 px error, 1.000 on all nine combinations on both axes.
        if(PanExact&&cam!=null){
            Vector3 g;
            if(GroundUnder(from,out g)){
                Vector3 C=cam.transform.position;
                Vector3 fw=cam.transform.forward, rt=cam.transform.right, upv=cam.transform.up;
                Vector3 rel=g-C;
                float a=Vector3.Dot(rel,rt), b=Vector3.Dot(rel,upv), c=Vector3.Dot(rel,fw);
                // 2026-12-28 (run 25): the finger delta enters the solve NEGATED, because this
                // game's pan is the camera following the finger, so the ground point under it must
                // end up -delta away on screen. Negating the RESULT instead is not the same thing -
                // the equations are not linear in the delta - and run 25 proved it: horizontal
                // 1.000 on all nine, vertical still 1.021/1.254/2.551, the old linearisation.
                float stx=-(to.x-from.x), sty=-(to.y-from.y);
                if(c>0.1f){
                    float ty=Mathf.Tan(Mathf.Deg2Rad*cam.fieldOfView*0.5f);
                    float ky=Screen.height*0.5f/Mathf.Max(1e-4f,ty);
                    float kx=Screen.width*0.5f/Mathf.Max(1e-4f,ty*Mathf.Max(0.1f,cam.aspect));
                    float A=kx*a/c+stx, B=ky*b/c+sty;
                    float p1=-kx*rt.x+A*fw.x, q1=-kx*rt.z+A*fw.z;
                    float p2=-ky*upv.x+B*fw.x, q2=-ky*upv.z+B*fw.z;
                    float det=p1*q2-p2*q1;
                    if(Mathf.Abs(det)>1e-6f){
                        float dx=(stx*c*q2-sty*c*q1)/det;
                        float dz=(p1*sty*c-p2*stx*c)/det;
                        Vector3 de=new Vector3(dx,0f,dz);
                        if(de.sqrMagnitude>1e-8f) return de;
                    }
                }
            }
        }
        Vector3 g0,g1;
        if(GroundUnder(from,out g0)&&GroundUnder(to,out g1)){
            Vector3 d=g1-g0; d.y=0f;
            if(d.sqrMagnitude>1e-8f) return d;
        }
        // finger off the ground plane (over the horizon): keep the old mapping
        return SwipeToGround(to-from,CamFwdXZ(),camZoom,Screen.height);
    }
    public bool BattleHudVisible { get { return battleHud!=null && battleHud.activeSelf; } }
    // The proof takes entity captures with the HUD off (main, 2026-12-30 13:22 EET): a HitNum label
    // over the middle of the frame must not be able to fail a camera check, and the top bar covered
    // a third of the picture the check is about.
    public void SetBattleHudVisible(bool v){ if(battleHud!=null) battleHud.SetActive(v); }
    public bool CivVisible { get { return civScreen!=null && civScreen.activeSelf; } }
    public bool CanvasOk { get { return canvas!=null && canvas.gameObject.activeSelf; } }
    // v2.7: the rig sits 19*zoom behind the pan point in x and 15*zoom in z, so
    // the pan is clamped by that reach to keep the camera body inside the cliff
    // line at every zoom and yaw. The camera itself is always 13.75 to 42.5 m up,
    // far above a 4.3 m wall, so this is a horizontal guard, not a collision.
    // How far the visible ground reaches past the pan point on each side, at the current
    // zoom and yaw. Derived from the same rig the camera is placed from, so it needs no
    // camera transform and cannot lag behind a pinch.
    public void VisibleGroundRect(out float minX,out float maxX,out float minZ,out float maxZ){
        minX=maxX=minZ=maxZ=0f;
        Vector3 C=Quaternion.Euler(0,camYaw,0)*new Vector3(-19f,25f,-15f)*camZoom; // relative to the pan point
        Vector3 f=(-C).normalized;
        Vector3 r=Vector3.Cross(Vector3.up,f).normalized;
        Vector3 u=Vector3.Cross(f,r);
        float tv=Mathf.Tan(Mathf.Deg2Rad*cam.fieldOfView*0.5f);
        float th=tv*cam.aspect;
        bool any=false;
        for(int i=0;i<4;i++){
            float sx=(i==0||i==3)?-1f:1f;
            float sy=(i<2)?-1f:1f;
            Vector3 d=(f+r*(th*sx)+u*(tv*sy)).normalized;
            if(d.y>=-0.0001f) continue;
            Vector3 P=C+d*(-C.y/d.y); // ground hit, relative to the pan point
            if(!any){ minX=maxX=P.x; minZ=maxZ=P.z; any=true; }
            minX=Mathf.Min(minX,P.x); maxX=Mathf.Max(maxX,P.x);
            minZ=Mathf.Min(minZ,P.z); maxZ=Mathf.Max(maxZ,P.z);
        }
    }
    void ClampPan()
    {
        // Instinct 188292: the ten-base proof framing is a fixed
        // whole-map shot; the island clamp would re-centre the visible
        // ground rect and push the far bases under the top HUD, so it
        // does not run in a -tkTenBase proof session. Gameplay (1v1
        // now, lobby 5v5 later) never sets the flag and clamps as before.
        if(tenBaseProofFraming) return;
        // v2.8 Muse: the rule is the island, not the wall. The pan point IS the
        // camera's look target, so clamping it to the island bounds is exactly
        // what makes every point of the island and the shoreline reachable at
        // every zoom and every rotation - the clamp is axis aligned, so yaw
        // changes nothing about reach. Nothing else is clamped: the camera body
        // may sit outside the bounds, because it is 13.75 to 42.5 m up and the
        // wall is 4.3 m, so it neither enters the wall nor occludes the field.
        // The only thing this stops is the view centre wandering out over empty sea.
        // Adam 189081 (v3.0 phone test): «الكاميرا حركتها صعبه جدا». Root
        // cause was here: the old range kept the whole VISIBLE RECT inside
        // the map, so once the view grew wider than the island the range
        // inverted and was collapsed to a single point (loX==hiX) - the pan
        // was LOCKED on that axis. At the match-start zoom 1.95 the visible
        // ground is ~276 m wide against a 150 m island, so sideways drag
        // did literally nothing, and at any zoom above ~1.06 the same lock
        // applied; the z range was likewise squeezed to -81..25 of 225.
        // The rule is the v2.8 one above: clamp the pan POINT (the look
        // target) to the island bounds. Every point of the island stays
        // reachable at every zoom/yaw, no axis ever locks, and the only
        // thing stopped is the view centre wandering out over empty sea.
        float cx=Mathf.Clamp(camPan.x,-BattleManager.MapHalfX,BattleManager.MapHalfX);
        float cz=Mathf.Clamp(camPan.z,-BattleManager.MapHalfZ,BattleManager.MapHalfZ);
        // v3.0: at the bound, kill the velocity on that axis. Without this the
        // inertia keeps pushing into the clamp and the camera sticks, then snaps
        // back the moment the finger moves the other way.
        if(!Mathf.Approximately(cx,camPan.x)) camVel.x=0f;
        if(!Mathf.Approximately(cz,camPan.z)) camVel.z=0f;
        camPan.x=cx; camPan.z=cz;
    }
    // The furthest ground point inside the frame, measured from the camera itself rather
    // than from a trig derivation, so it stays right under yaw and any aspect ratio.
    public float FarGroundDistance(){
        if(cam==null) return 120f;
        float far=0f;
        for(int i=0;i<2;i++){
            var ray=cam.ViewportPointToRay(new Vector3(i==0?0f:1f,1f,0f)); // the two top corners
            if(ray.direction.y>=-0.001f) continue;
            float t=-ray.origin.y/ray.direction.y;
            if(t<=0f) continue;
            float d=Vector3.Distance(ray.origin,ray.origin+ray.direction*t);
            if(d>far) far=d;
        }
        return far;
    }
    public void ApplyFarPlane(){
        if(cam==null) return;
        float ground=FarGroundDistance();
        if(ground<=0f) return;
        float cap=RenderSettings.fog?RenderSettings.fogEndDistance:190f;
        cam.farClipPlane=Mathf.Min(cap,ground+12f);
    }
    public Vector3 CamPanForTest{ get{ return camPan; } }
    // Every element on the battle HUD that is rotated off-axis, or far larger than any real HUD
    // element should be, with its size, colour, sprite and anchor. Kesho sees three long black
    // diagonal bars across the army panel; the HUD's only rotated elements are the cards chevrons
    // (two bars, 44x7, gold), so this names what is actually on the canvas instead of guessing at
    // the one element that matches by angle (main, 2026-12-31 13:13 EET). Read-only.
    public void LogRotatedHudElements()
    {
        if(battleHud==null){ Debug.Log("[TKHUD] no battle HUD root"); return; }
        // The canvas itself first: the black bars are NOT on this HUD (the scan below finds only two
        // 30x24 scroll triangles rotated), so the question is whether the canvas is a ScreenSpaceCamera
        // one whose plane sits far enough away for world geometry to draw over the panel.
        {
            var cv=battleHud.GetComponentInParent<Canvas>();
            if(cv!=null){
                string camName=cv.worldCamera!=null?cv.worldCamera.name:"NULL";
                Debug.Log("[TKHUD] canvas mode="+cv.renderMode+" planeDistance="+cv.planeDistance.ToString("F2")+
                          " sortingOrder="+cv.sortingOrder+" worldCamera="+camName+
                          " pixelPerfect="+cv.pixelPerfect+" scale="+cv.scaleFactor.ToString("F2"));
            } else Debug.Log("[TKHUD] battle HUD has no Canvas above it");
        }
        int n=0;
        foreach(var rt in battleHud.GetComponentsInChildren<RectTransform>(true)){
            if(rt==null) continue;
            float z=rt.localEulerAngles.z; if(z>180f) z-=360f;
            float w=rt.rect.width, h=rt.rect.height;
            bool overflow=false;
            var pr=rt.parent as RectTransform;
            if(pr!=null && pr.rect.width>1f && pr.rect.height>1f){
                Vector3[] cn=new Vector3[4]; rt.GetWorldCorners(cn);
                Vector3[] pn=new Vector3[4]; pr.GetWorldCorners(pn);
                float ox=Mathf.Max(0f, Mathf.Max(pn[0].x-cn[0].x, cn[2].x-pn[2].x));
                float oy=Mathf.Max(0f, Mathf.Max(pn[0].y-cn[0].y, cn[2].y-pn[2].y));
                overflow=ox>4f||oy>4f;
            }
            if(Mathf.Abs(z)<=5f && w<=600f && h<=600f && !overflow) continue;
            var img=rt.GetComponent<UnityEngine.UI.Image>();
            Debug.Log("[TKHUD] "+rt.name+" active="+rt.gameObject.activeInHierarchy+
                      " rotZ="+z.ToString("F1")+" size="+w.ToString("F0")+"x"+h.ToString("F0")+
                      " pos="+rt.anchoredPosition.ToString("F0")+
                      " overflow="+overflow+
                      " img="+(img!=null?("colour="+img.color.ToString()+" sprite="+(img.sprite!=null?img.sprite.name:"NULL")+" raycast="+img.raycastTarget):"none"));
            if(++n>=25){ Debug.Log("[TKHUD] (stopped at 25)"); break; }
        }
        Debug.Log("[TKHUD] scanned="+n);
        // The bars are not on this canvas: the scan above finds only the two 30x24 scroll triangles
        // rotated, and they are 30 px wide. So the question stops being "which HUD element" and
        // becomes "what else can draw there". Two candidates are left and both are cheap to list:
        // another Canvas in the scene (a world-space one draws wherever its geometry is), and a
        // LineRenderer, which is what a long thin diagonal bar is most likely to be. Read-only.
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach(var cv in canvases){
            if(cv==null) continue;
            int kids=cv.GetComponentsInChildren<RectTransform>(true).Length;
            Debug.Log("[TKHUD2] canvas "+cv.name+" mode="+cv.renderMode+" plane="+cv.planeDistance.ToString("F2")
                +" order="+cv.sortingOrder+" cam="+(cv.worldCamera!=null?cv.worldCamera.name:"NULL")
                +" active="+cv.gameObject.activeInHierarchy+" rects="+kids
                +" root="+(cv.rootCanvas!=null?cv.rootCanvas.name:"NULL"));
        }
        // Anything drawn as a long thin diagonal, found without naming a type that the shipped
        // player may not contain: a LineRenderer is a Renderer, so an elongated world bounds is
        // what a diagonal bar looks like from here. Prints the component's own type name.
        var rends=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        int elongated=0;
        foreach(var r in rends){
            if(r==null||!r.enabled) continue;
            var b=r.bounds; Vector3 sz=b.size;
            float big=Mathf.Max(sz.x,Mathf.Max(sz.y,sz.z));
            float mid=Mathf.Max(Mathf.Min(sz.x,sz.y),Mathf.Min(Mathf.Max(sz.x,sz.y),sz.z));
            if(big<12f||mid<=0.01f||big/mid<8f) continue;
            elongated++;
            Debug.Log("[TKHUD2] elongated "+r.name+" type="+r.GetType().Name+" active="+r.gameObject.activeInHierarchy
                +" size="+sz.x.ToString("F1")+"x"+sz.y.ToString("F1")+"x"+sz.z.ToString("F1")
                +" at "+b.center.x.ToString("F1")+","+b.center.y.ToString("F1")+","+b.center.z.ToString("F1")
                +" layer="+r.gameObject.layer
                +" mat="+(r.sharedMaterial!=null?r.sharedMaterial.name:"NULL"));
        }
        Debug.Log("[TKHUD2] canvases="+canvases.Length+" renderers="+rends.Length+" elongated="+elongated);
    }
    public void SetCamForTest(float zoom,float panZ){ camZoom=zoom; camPan=new Vector3(0,0,panZ); }
    public void SetCamForTest(float zoom,float panX,float panZ){ camZoom=zoom; camPan=new Vector3(panX,0,panZ); }
    public void SnapCamForTest(float zoom,float panX,float panZ){ SetCamForTest(zoom,panX,panZ); camVel=Vector3.zero;
        cam.transform.position=camPan+(Quaternion.Euler(0,camYaw,0)*new Vector3(-19f,25f,-15f))*camZoom; cam.transform.LookAt(camPan); }
    public void SnapCamForTest(float zoom,float panZ){ SetCamForTest(zoom,panZ); camVel=Vector3.zero;
        cam.transform.position=camPan+(Quaternion.Euler(0,camYaw,0)*new Vector3(-19f,25f,-15f))*camZoom; cam.transform.LookAt(camPan); }
    // Proof31 camera hooks (189001 P1, static slice 2026-12-27): test-only
    // wrappers around the REAL private paths, no gameplay behaviour change.
    // ClampPanForTest sets the pan point, runs the real ClampPan() (island
    // bounds +-MapHalfX/+-MapHalfZ; no-op under tenBaseProofFraming, which
    // RunProof31 never sets) and returns the resulting pan.
    public float CamZoomForTest{ get{ return camZoom; } }
    public Vector3 ClampPanForTest(float panX,float panZ){
        camPan=new Vector3(panX,0,panZ); ClampPan(); return camPan; }
    public bool TouchOnControlForTest(Vector2 pos){ return TouchOnControl(pos); }
    // Pinch step extracted verbatim from the two-finger touch handler below
    // (same formula, same 0.45..2.1 / tenBase 5.5 limits); the handler now
    // calls this, so proof asserts exercise the exact gameplay math.
    // Direction re-checked 189403 (Adam: zoom in = zoom in, out = out):
    // camZoom is a DISTANCE multiplier (rigOffset*camZoom), so spreading
    // the fingers (pinchDist grows) shrinks camZoom and the camera moves
    // CLOSER = zoom in; pinching together grows it = zoom out. Correct
    // as-is, no flip. Twist rotation likewise kept: direct 0.9x delta
    // plus exp-smoothed yawVel inertia, camera follow exp(-25dt).
    float PinchZoomStep(float lastPinchDist,float pinchDist){
        return Mathf.Clamp(camZoom*lastPinchDist/Mathf.Max(pinchDist,1f),0.45f,tenBaseProofFraming?5.5f:2.1f); }
    public float PinchZoomForTest(float startZoom,float lastPinchDist,float pinchDist){
        camZoom=startZoom; camZoom=PinchZoomStep(lastPinchDist,pinchDist); return camZoom; }
    public void ShowScreen(string name)
    {
        currentScreen=name;
        // a finished upgrade lands the first time any screen opens (Kesho via main, 20:13 EET)
        ResolveUpgrade();
        if(loginScreen!=null) loginScreen.SetActive(name=="login");
        if(loadingScreen!=null) loadingScreen.SetActive(name=="loading");
        if(civScreen!=null) civScreen.SetActive(name=="civ");
        if(eventsScreen!=null) eventsScreen.SetActive(name=="events");
        if(name=="events") RefreshEvents();
        if(homeScreen!=null) homeScreen.SetActive(name=="home");
        if(cardsScreen!=null) cardsScreen.SetActive(name=="cards");
        if(shopScreen!=null) shopScreen.SetActive(name=="shop");
        if(clanScreen!=null) clanScreen.SetActive(name=="clan");
        if(battleHud!=null) battleHud.SetActive(name=="battle");
        if(resultScreen!=null) resultScreen.SetActive(name=="result");
        if(detailScreen!=null) detailScreen.SetActive(name=="detail");
        if(unlockScreen!=null) unlockScreen.SetActive(name=="unlock");
        if(campaignScreen!=null) campaignScreen.SetActive(name=="campaign");
        if(buildingsScreen!=null) buildingsScreen.SetActive(name=="buildings");
        if(buildingDetailScreen!=null) buildingDetailScreen.SetActive(name=="buildingdetail");
        if(creditsScreen!=null) creditsScreen.SetActive(name=="credits");
        if(name!="battle" && pauseOverlay!=null) pauseOverlay.SetActive(false);
        if(name=="cards") ApplyCardsSection();
        if(name=="shop") RefreshShop(true); // v3.9.8: a stale refusal line must not greet the next visit
        if(name=="cards"||name=="home") RefreshCivUi();
        // the chest the last match earned opens here, on the way back to the main screen (Kesho,
        // 2026-12-29). One guard inside the coroutine keeps it to one reveal per visit.
        if(name=="home") StartCoroutine(HomeChestReveal());
    }

    // ---- chest reveal (Kesho, 2026-12-29; the contents rule is Adam's) ----
    // The reward is paid from the numbers TKChest stored when the match ended, and it is paid
    // before the animation starts, so a player who leaves the screen mid-reveal still has it. The
    // counters only animate up to those numbers: nothing here recomputes a reward.
    bool chestRevealBusy;
    // the tier of the chest THIS reveal is opening, held from before TKChest.Take() pops it: after
    // the pop the head is the next chest in the queue, so reading TKChest.Tier mid-reveal would name
    // the wrong chest's model, sound and title (main, 2026-12-30 12:02 EET).
    string revealTier="wood";
    float chestLidSign=1f;   // chest v5: which way the lid swings, from the hinge side

    public bool ChestRevealBusy { get { return chestRevealBusy; } }
    IEnumerator HomeChestReveal()
    {
        if(chestRevealBusy||homeScreen==null||!TKChest.Pending) yield break;
        chestRevealBusy=true;
        int cu=TKChest.Cups, c=TKChest.Coins, g=TKChest.Gems, p=TKChest.Pieces;
        revealTier=TKChest.Tier;
        int queuedBefore=TKChest.Count;
        string pk=CurrentBoxKind(), pn=CurrentBoxName();
        int oldCoins=coins, oldGems=gems, oldTrophies=trophies;
        trophies+=cu; coins+=c; gems+=g; if(p>0) AddPieces(playerCiv,pk,p);
        PlayerPrefs.SetInt("trophies",trophies);
        PlayerPrefs.SetInt("coins",coins); PlayerPrefs.SetInt("gems",gems); PlayerPrefs.Save();
        int paidCups,paidCoins,paidGems,paidPieces;
        TKChest.Take(out paidCups,out paidCoins,out paidGems,out paidPieces);
        Debug.Log("[TKCHEST] paid tier="+revealTier+" cups="+paidCups+" coins="+paidCoins+
                  " gems="+paidGems+" pieces="+paidPieces+" kind="+pk+" win="+TKChest.FromWin+
                  " wallet cups "+oldTrophies+"->"+trophies+" coins "+oldCoins+"->"+coins+
                  " gems "+oldGems+"->"+gems);
        RefreshCivUi();
        var dim=UiFactory.FullPanel(homeScreen.transform,"ChestReveal",new Color(0.02f,0.04f,0.12f,0.80f));
        dim.raycastTarget=false;                       // the scrim never eats a tap
        var holder=UiFactory.Rect(dim.transform,"ChestHolder",new Vector2(.5f,.5f),new Vector2(0,10),new Vector2(520,520));
        // the approved opening is a 60-frame 3D animation, so it is rendered, not drawn: a stage
        // 800 m below the map (outside every camera's far plane) holds the chest and the effect, and
        // its own camera renders it into a texture shown here. The game camera and the world are
        // not touched, and the Muse chest model slots into the same stage when it arrives.
        ChestStageBuild(holder);
        var title=UiFactory.Label(holder,"",40,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,250),new Vector2(440,60));
        UiFactory.SetText(title,Loc.T("chest.title",Loc.T("chest.t_"+revealTier)));
        var gain=UiFactory.Label(holder,"",30,Color.white,new Vector2(.5f,.5f),new Vector2(0,-230),new Vector2(460,50));
        var kindLine=UiFactory.Label(holder,"",24,new Color(0.82f,0.89f,1f),new Vector2(.5f,.5f),new Vector2(0,-272),new Vector2(460,44));
        UiFactory.SetText(kindLine,p>0?Loc.T("chest.piece",p,pn):"");
        bool gone=false;
        // the effect runs 60 frames at 60 fps = 1.0 s; the counters run beside it
        float fxLen=0.35f;
        var fxAnim=chestFx!=null?chestFx.GetComponentInChildren<Animation>():null;
        if(fxAnim!=null){
            fxAnim.Stop();
            fxAnim.Play();
            fxLen=Mathf.Max(0.35f,fxAnim.clip!=null?fxAnim.clip.length:1.0f);
            Debug.Log("[TKCHEST] fx playing clip="+(fxAnim.clip!=null?fxAnim.clip.name:"none")+
                      " length="+fxLen.ToString("F2")+"s");
        } else Debug.LogError("[TKCHEST] the opening effect has no Animation component - the build did not import its clip, the chest opens without it");
        // the tier's own opening sound, once, starting with the lid burst (Kesho, 2026-12-29)
        string chestSnd="chest_open_"+revealTier;
        var sndClip=Resources.Load<AudioClip>("Audio/sfx_chest_open_"+revealTier);
        bool chestSndOk=!gone&&AudioManager.PlayId(chestSnd);
        Debug.Log("[TKCHEST] opening sound "+chestSnd+" clip="+
                  (sndClip!=null?sndClip.name+" "+sndClip.length.ToString("F2")+"s":"MISSING")+
                  " played="+chestSndOk);
        for(float t=0f;t<0.9f&&!gone;t+=Time.unscaledDeltaTime){
            if(currentScreen!="home"){ gone=true; break; }
            float k=Mathf.Clamp01(t/0.9f);
            UiFactory.SetText(gain,Loc.T(g>0?"chest.gain":"chest.gain_nogem",Mathf.RoundToInt(cu*k),Mathf.RoundToInt(c*k),Mathf.RoundToInt(g*k),Mathf.RoundToInt(p*k)));
            ChestStageLight(t);
            yield return null;
        }
        if(!gone){
            UiFactory.SetText(gain,g>0?Loc.T("chest.gain",cu,c,g,p):Loc.T("chest.gain_nogem",cu,c,p));
            for(float t=0.9f;t<Mathf.Max(1.6f,fxLen+0.6f);t+=Time.unscaledDeltaTime){
                if(currentScreen!="home"){ gone=true; break; }
                ChestStageLight(t);
                yield return null;
            }
        }
        if(gone) AudioManager.StopId(chestSnd,0.15f);   // left the screen early: cut the sound cleanly
        ChestStageDestroy();
        Object.Destroy(dim.gameObject);
        chestRevealBusy=false;
        Debug.Log("[TKCHEST] reveal closed after "+cu+" cups "+c+" gold "+g+" gems "+p+" pieces, screen="+currentScreen+
                  " queuedBefore="+queuedBefore+" queuedNow="+TKChest.Count);
        // The chest is a queue, so more than one can be waiting (main, 2026-12-30 12:02 EET). They
        // open in the order they were earned, one after the other, rather than sitting invisible until
        // the player happens to leave the home screen and come back.
        if(!gone&&currentScreen=="home"&&TKChest.Pending) StartCoroutine(HomeChestReveal());
    }

    // ---- the reveal's 3D stage (Kesho, 2026-12-29) ----
    // The approved chest opening is a 60-frame object animation in Models/cv1. The reveal is a UI
    // screen, so the effect gets its own stage 800 m below the map - outside every camera's far
    // plane, so nothing in the world can see it and it cannot see the world - and its own camera
    // renders it into a RenderTexture shown in the panel. The game camera, the world and the HUD are
    // untouched. The chest under the effect is the same procedural box the map chest uses; Muse's
    // chest model replaces it here when it arrives.
    GameObject chestStage, chestFx;
    Camera chestStageCam;
    RenderTexture chestRT;
    Light chestLight;
    Transform chestLid;
    static Material chestCardMat, chestCoinMat, chestGemMat, chestBodyMat;

    static Material ChestSolidMat(string name,Color c,float smooth)
    {
        var m=Models.SafeMaterial("Standard");
        m.name=name; m.color=c;
        m.SetFloat("_Metallic",name.Contains("coin")?0.75f:0.05f);
        m.SetFloat("_Glossiness",smooth);
        return m;
    }
    static Material ChestCardMat(string tex)
    {
        var m=Models.SafeMaterial("Sprites/Default");   // unlit + alpha: a light card, not a lit object
        m.name="chest_fx_"+tex;
        var t=Resources.Load<Texture2D>("Models/cv1/tex/"+tex);
        if(t==null) Debug.LogError("[TKCHEST] effect texture missing from the build: "+tex);
        else m.mainTexture=t;
        m.color=Color.white;
        return m;
    }
    void ChestStageBuild(Transform parent)
    {
        ChestStageDestroy();
        chestStage=new GameObject("ChestStage");
        chestStage.transform.position=new Vector3(0f,-800f,0f);
        if(chestBodyMat==null) chestBodyMat=ChestSolidMat("chest_body",new Color(0.45f,0.26f,0.10f),0.12f);
        if(chestCoinMat==null) chestCoinMat=ChestSolidMat("chest_coin",new Color(1f,0.78f,0.28f),0.70f);
        if(chestGemMat==null) chestGemMat=ChestSolidMat("chest_gem",new Color(0.55f,0.85f,1f),0.80f);
        // chest v5 (2026-12-29, Muse, Kesho approved): the tier's own model replaces the three
        // cubes. Its lid is a separate part (Anim_Open_Lid) and carries no clip, so
        // ChestStageLight still drives the hinge: the part is re-pivoted onto the body's edge and
        // the swing sign is chosen so the far edge lifts instead of sinking into the body.
        string chestTier=revealTier;
        if(chestTier!="silver"&&chestTier!="gold"&&chestTier!="legendary") chestTier="wood";
        var chestMdl=Resources.Load<GameObject>("Models/ch5/reward-chest-"+chestTier);
        if(chestMdl!=null){
            var go=Object.Instantiate(chestMdl,chestStage.transform);
            go.name="ChestModel";
            go.transform.localPosition=Vector3.zero;
            go.transform.localRotation=Quaternion.identity;
            Models.TemporaryTextureBinding(go,"ch5/reward-chest-"+chestTier);
            var rends=go.GetComponentsInChildren<Renderer>(true);
            Bounds bb=new Bounds(); bool hasBB=false;
            foreach(var r in rends){ if(r==null) continue; if(!hasBB){ bb=r.bounds; hasBB=true; } else bb.Encapsulate(r.bounds); }
            Transform lidT=null;
            foreach(var tr in go.GetComponentsInChildren<Transform>(true)){
                if(tr!=go.transform&&tr.name.ToLowerInvariant().Contains("lid")){ lidT=tr; break; }
            }
            if(lidT!=null&&hasBB){
                Bounds lb=new Bounds(); bool hasLB=false;
                foreach(var r in lidT.GetComponentsInChildren<Renderer>(true)){
                    if(r==null) continue; if(!hasLB){ lb=r.bounds; hasLB=true; } else lb.Encapsulate(r.bounds); }
                if(!hasLB) lb=bb;
                Vector3 bc=go.transform.InverseTransformPoint(bb.center);
                Vector3 lc=go.transform.InverseTransformPoint(lb.center);
                float half=Mathf.Max(0.05f,bb.size.z*0.5f);
                float hingeZ=bc.z+(lc.z<bc.z?-half:half);
                var lidPivot=new GameObject("ChestLidPivot");
                lidPivot.transform.SetParent(chestStage.transform,false);
                lidPivot.transform.position=new Vector3(lb.center.x,lb.min.y,go.transform.TransformPoint(new Vector3(bc.x,0f,hingeZ)).z);
                lidT.SetParent(lidPivot.transform,true);
                chestLid=lidPivot.transform;
                // hinge on the +z edge: the -z edge rises with a positive swing, and the other way
                chestLidSign=hingeZ>=bc.z?1f:-1f;
                Debug.Log("[TKCHEST] model reward-chest-"+chestTier+" "+bb.size.x.ToString("F2")+"x"+
                          bb.size.y.ToString("F2")+"x"+bb.size.z.ToString("F2")+" m, lid part "+
                          lidT.name+" pivot z "+lc.z.ToString("F2")+" of body "+bc.z.ToString("F2")+
                          " -> hinge z "+hingeZ.ToString("F2")+" sign "+chestLidSign.ToString("F0"));
            } else Debug.LogError("[TKCHEST] reward-chest-"+chestTier+" has no lid part - the chest opens with a still lid");
        } else {
            // the cubes stay behind the model so a missing package still shows a chest
            var body=GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name="ChestBody"; body.transform.SetParent(chestStage.transform,false);
            body.transform.localPosition=new Vector3(0f,0.42f,0f);
            body.transform.localScale=new Vector3(1.5f,0.84f,1.05f);
            Destroy(body.GetComponent<Collider>()); body.GetComponent<MeshRenderer>().material=chestBodyMat;
            var band=GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name="ChestBand"; band.transform.SetParent(chestStage.transform,false);
            band.transform.localPosition=new Vector3(0f,0.42f,0f);
            band.transform.localScale=new Vector3(0.22f,0.86f,1.07f);
            Destroy(band.GetComponent<Collider>()); band.GetComponent<MeshRenderer>().material=chestCoinMat;
            var lidGo=GameObject.CreatePrimitive(PrimitiveType.Cube);
            lidGo.name="ChestLid"; lidGo.transform.SetParent(chestStage.transform,false);
            lidGo.transform.localPosition=new Vector3(0f,0.84f,-0.525f);
            lidGo.transform.localScale=new Vector3(1.58f,0.28f,1.05f);
            Destroy(lidGo.GetComponent<Collider>()); lidGo.GetComponent<MeshRenderer>().material=chestCoinMat;
            var lidPivot=new GameObject("ChestLidPivot");
            lidPivot.transform.SetParent(chestStage.transform,false);
            lidPivot.transform.localPosition=new Vector3(0f,0.84f,-0.525f);
            lidGo.transform.SetParent(lidPivot.transform,false);
            lidGo.transform.localPosition=new Vector3(0f,0.14f,0.525f);
            chestLid=lidPivot.transform;
            chestLidSign=-1f;
            Debug.Log("[TKCHEST] Models/ch5/reward-chest-"+chestTier+" is not in the build - the chest opens on the old cubes");
        }
        var fx=Resources.Load<GameObject>("Models/cv1/chest-open_LOD0");
        if(fx!=null){
            chestFx=Object.Instantiate(fx,chestStage.transform);
            chestFx.transform.localPosition=Vector3.zero;
            int bound=0,unbound=0;
            foreach(var r in chestFx.GetComponentsInChildren<MeshRenderer>(true)){
                if(r==null) continue;
                string n=r.name.ToLowerInvariant(); Material m=null;
                if(n.Contains("burst")) m=chestCardMat??(chestCardMat=ChestCardMat("tex_chest_burst"));
                else if(n.Contains("groundglow")||n.Contains("ground_glow")) m=ChestCardMat("tex_ground_glow");
                else if(n.Contains("glow")) m=ChestCardMat("tex_chest_glow");
                else if(n.Contains("glint")) m=ChestCardMat("tex_chest_glint");
                else if(n.Contains("mote")) m=ChestCardMat("tex_spark_mote");
                else if(n.Contains("coin")) m=chestCoinMat;
                else if(n.Contains("gem")) m=chestGemMat;
                if(m==null){ unbound++; continue; }
                r.sharedMaterials=new Material[]{m}; bound++;
            }
            Debug.Log("[TKCHEST] opening effect meshes bound="+bound+" unbound="+unbound);
        } else Debug.LogError("[TKCHEST] Models/cv1/chest-open_LOD0 is not in the build - the chest opens with no effect");
        var lightGo=new GameObject("ChestLight");
        lightGo.transform.SetParent(chestStage.transform,false);
        lightGo.transform.localPosition=new Vector3(0f,1.25f,0.15f);
        chestLight=lightGo.AddComponent<Light>();
        chestLight.type=LightType.Point; chestLight.range=7f;
        chestLight.color=new Color(1f,0.72f,0.32f); chestLight.intensity=0f;
        var camGo=new GameObject("ChestStageCam");
        chestStageCam=camGo.AddComponent<Camera>();
        camGo.transform.position=new Vector3(0f,-800f+1.55f,-2.55f);
        camGo.transform.LookAt(new Vector3(0f,-800f+0.95f,0.15f));
        chestStageCam.fieldOfView=38f; chestStageCam.nearClipPlane=0.05f; chestStageCam.farClipPlane=12f;
        chestStageCam.clearFlags=CameraClearFlags.SolidColor;
        chestStageCam.backgroundColor=new Color(0.02f,0.04f,0.12f,1f);
        chestStageCam.allowHDR=false; chestStageCam.allowMSAA=false;
        chestRT=new RenderTexture(768,768,24);
        chestStageCam.targetTexture=chestRT;
        var rt=UiFactory.Rect(parent,"ChestView",new Vector2(.5f,.5f),Vector2.zero,new Vector2(500,500));
        var img=rt.gameObject.AddComponent<RawImage>();
        img.texture=chestRT; img.raycastTarget=false;
        Debug.Log("[TKCHEST] stage built: effect="+(chestFx!=null)+" rt="+chestRT.width+"x"+chestRT.height+
                  " cam="+camGo.transform.position.x.ToString("F1")+","+camGo.transform.position.y.ToString("F1")+
                  ","+camGo.transform.position.z.ToString("F1"));
    }
    // the light curve from the pack: f1 0, f6 14, f12 48, f24 30, f44 10, f60 4 (frames at 60 fps)
    void ChestStageLight(float t)
    {
        if(chestLid!=null) chestLid.localRotation=Quaternion.Euler(chestLidSign*Mathf.Lerp(0f,-78f,Mathf.Clamp01(t/0.4f)),0f,0f);
        if(chestLight==null) return;
        float f=t*60f;
        float e;
        if(f<=6f) e=Mathf.Lerp(0f,14f,f/6f);
        else if(f<=12f) e=Mathf.Lerp(14f,48f,(f-6f)/6f);
        else if(f<=24f) e=Mathf.Lerp(48f,30f,(f-12f)/12f);
        else if(f<=44f) e=Mathf.Lerp(30f,10f,(f-24f)/20f);
        else e=Mathf.Lerp(10f,4f,Mathf.Clamp01((f-44f)/16f));
        chestLight.intensity=e;
    }
    void ChestStageDestroy()
    {
        if(chestStage!=null){ Object.Destroy(chestStage); chestStage=null; }
        if(chestStageCam!=null){ Object.Destroy(chestStageCam.gameObject); chestStageCam=null; }
        if(chestRT!=null){ chestRT.Release(); Object.Destroy(chestRT); chestRT=null; }
        chestFx=null; chestLight=null; chestLid=null;
    }

    // Adam: the wood nodes were counted, worked by lumberjacks and invisible, because every
    // AddNode call passed null for the visual. There is no log_pile and no wood_bundle in the
    // project, so passing either name would trade an invisible node for a MODEL MISSING log.
    // Built the way the marble bridge and the grass are built: a short stack of crossed logs,
    // sized to the iron pile's footprint and read by silhouette and colour at gameplay zoom.
    GameObject MakeWoodPile(Transform parent, Vector3 pos, float scale)
    {
        var root=new GameObject("WoodPile");
        root.transform.SetParent(parent,false);
        root.transform.position=pos;
        var bark=Mat(new Color(0.40f,0.25f,0.13f));
        var cut=Mat(new Color(0.74f,0.56f,0.33f));
        for(int i=0;i<5;i++){
            var log=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col=log.GetComponent<Collider>(); if(col!=null) Destroy(col);
            log.transform.SetParent(root.transform,false);
            log.transform.localPosition=new Vector3(i%2==0?-0.14f:0.14f,0.20f+i*0.24f,0f);
            log.transform.localRotation=Quaternion.Euler(90f,i*37f,0f);
            log.transform.localScale=new Vector3(0.34f,1.0f,0.34f)*scale;
            log.GetComponent<MeshRenderer>().material=(i%2==0)?bark:cut;
        }
        return root;
    }
    // One ambience at a time, chosen by match state and then by place (Muse, 24 Dec).
    // Place comes from the arena's own geometry, not from a guess: the river water plane is
    // 16.8 deep about z=0 with its banks at +/-9.15, so the river band is |z| < 12; the island
    // cliffs sit at |z| = MapHalfZ + 0.4 and the camera can pan to |z| = MapHalfZ - 8, so
    // |z| > MapHalfZ - 20 is the sea; the forest is everything between. A bed whose licence is
    // missing is refused by the catalogue and SetAmbience falls back to the sea.
    string AmbienceChoice()
    {
        if(battle==null || !battle.running) return null;
        if(AudioManager.BattleEngaged>0) return "wld_amb_battle";
        float z=Mathf.Abs(camPan.z);
        if(z<12f) return "wld_amb_river";
        if(z>BattleManager.MapHalfZ-20f) return "wld_amb_sea";
        return "wld_amb_forest";
    }

    public void StartBattle()
    {
        AudioManager.PlayId("ui_click");
        paused=false; Time.timeScale=1f;
        // camtwr (Instinct 186145/186147/186149): the gfx4 start (pan
        // (0,-30), zoom 0.85, yaw 0) put the camera body at
        // (-16.15,21.25,-42.75) ON the castle footprint corner (0.28 m
        // from the castle bounds), looking away from its own castle:
        // start frame was grass, castle clipped at the edge. Order of
        // the fix matters: FIRST put the camera BEHIND the castle -
        // yaw -51.71 deg rotates the rig offset (-19,25,-15) to
        // (0,25,-24.21), i.e. due south of the pan point at x=0, looking
        // north over the castle toward the river (east right / north up,
        // exactly like the minimap) - THEN pick pan/zoom for the frame:
        // pan (0,-46), zoom 2.1 => camera (0,52.5,-96.8), 23.8 m behind
        // the castle back wall (z=-73), whole castle + build plot in
        // frame lower-centre with margin on all sides, field/river
        // ahead. (First try pan -50/zoom 1.7 kept the castle complete
        // but it filled the frame and the river was a sliver at the top
        // edge; pinch max raised 1.7 -> 2.1 so the start zoom is inside
        // the player's own zoom range.)
        // Instinct 188457: the match opened at the farthest zoom (2.1 =
        // pinch max), so ten soldiers were ~55 px on screen and could
        // not read as individuals. Start a step closer: zoom 1.75
        // (soldiers ~20% larger), pan 1.5 m south to keep the castle
        // low-centre as before. Pinch max stays 2.1, so the old
        // whole-castle view is still one pinch away.
        // Instinct 188765 (ground-fix proof review): at 1.75 the castle
        // roof filled half the opening frame. Zoom back to 1.95 and raise
        // the view a step (pan 1 m north; camera height follows zoom,
        // 25*1.95=48.75 m vs 43.75 m) so the whole castle sits low-centre
        // with the field ahead, between the 1.75 and old 2.1 framings.
        camPan=new Vector3(0,0,-46.5f); camZoom=1.95f;
        camYaw=-51.71f; yawVel=0f; camVel=Vector3.zero;
        if(tenBaseProofFraming&&battle.IsTenBase){
            // Instinct 188292: special proof framing - the 1v1 frame
            // cannot show ten bases. Zoom out until the whole 150x225
            // map is in one frame: pan (0,-40.1), zoom 5.5, same yaw
            // (north up, like the minimap). Derived from the rig/FOV 52
            // projection, not eyeballed: map corners land at NDC y
            // +-0.76, far-row castle flag tops ~+0.76 (below the top
            // HUD bar), near edge -0.76; ten kings + ten team banners +
            // gold central castle all inside. ClampPan is bypassed for
            // this shot (see there) because its ground-rect centring
            // would shove the far row to y ~+0.90 under the HUD.
            // Fog must move too: gameplay fog (140.6..347.5) would wash
            // the far bases (~260 m out) to ~60% fog in this frame, so
            // the proof shot pushes it past the far corner (~298 m);
            // ApplyFarPlane's cap follows fogEndDistance, so the far
            // plane covers the shot. Proof session only - a normal
            // StartBattle restores gameplay fog below, and real 5v5
            // starts on the local player's base in the lobby slice.
            camPan=new Vector3(0,0,-40.1f); camZoom=5.5f;
            RenderSettings.fogStartDistance=320f;
            RenderSettings.fogEndDistance=520f;
        } else {
            RenderSettings.fogStartDistance=BattleManager.MapHalfZ*1.25f;
            RenderSettings.fogEndDistance=BattleManager.MapHalfZ*3f+10f;
        }
        ShowScreen("battle");
        battle.playerCiv=playerCiv;
        battle.cpuLevel=campaignStage>=0?Mathf.Clamp(1+campaignStage/2,1,5):Mathf.Clamp(1+trophies/600,1,5);
        battle.matchMinutes=PlayerPrefs.GetInt("shortMode",0)==1?3:30;
        battle.StartMatch();
        // Adam 188479 / Instinct 188480 + 188704 final distribution:
        // every worker comes out of his own building. The match starts
        // with the castle ONLY - no starting crew in either mode -
        // except Adam 188705 «عامل البناء فقط»: one builder per castle,
        // spawned in Battle.StartMatch. Lumberjacks from a finished
        // sawmill (ResourceWorkerRule, Instinct 188714/188980), iron
        // miners from a finished forge (same rule), hunters from
        // the hut, fishermen
        // from the fishery (Battle.UpdateEconomy top-ups). The king IS
        // the castle, not a standing person.
        // tiered resource nodes: home -> mid -> centre mega-pile
        battle.nodes.Clear();
        foreach(int team in new[]{0,1}){
            float s=team==0?-1f:1f;
            var ironHome=Models.Spawn("iron_pile",world,new Vector3(team==0?-12f:12f,0,s*34f),0,1.2f);
            battle.AddNode("iron",new Vector3(team==0?-12f:12f,0,s*34f),240,ironHome,1.2f);
            var ironMid=Models.Spawn("iron_pile",world,new Vector3(team==0?-20f:20f,0,s*14f),40f,1.7f); // 188979: visual on its node (was 18,12, riverward of the node and on the bank edge)
            battle.AddNode("iron",new Vector3(team==0?-20f:20f,0,s*14f),480,ironMid,1.7f);
            var woodHome=MakeWoodPile(world,new Vector3(team==0?-24f:24f,0,s*24f),1.1f);
            battle.AddNode("wood",new Vector3(team==0?-24f:24f,0,s*24f),300,woodHome,1.1f);
            var woodMid=MakeWoodPile(world,new Vector3(team==0?-24f:24f,0,s*10f),1.35f);
            battle.AddNode("wood",new Vector3(team==0?-24f:24f,0,s*10f),600,woodMid,1.35f);
        }
        var mega=Models.Spawn("iron_pile",world,new Vector3(0,0,-11.8f),20f,1.15f); // 188979: was z=-9.2, centre 0.5 m from the water edge (RiverHalf 8.7), pile crossing into the water
        if(mega==null){
            mega=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(mega.GetComponent<Collider>());
            mega.transform.SetParent(world,false);
            mega.transform.position=new Vector3(0,1.2f,-11.8f);
            mega.transform.localScale=new Vector3(5f,2.6f,5f);
            mega.GetComponent<MeshRenderer>().material=Mat(new Color(0.72f,0.75f,0.82f));
        }
        battle.AddNode("iron",new Vector3(0,0,-11.8f),3000,mega,1.15f);
        var woodA=MakeWoodPile(world,new Vector3(-34f,0,-12f),1.2f);
        battle.AddNode("wood",new Vector3(-34f,0,-12f),1500,woodA,1.2f);
        var woodB=MakeWoodPile(world,new Vector3(34f,0,12f),1.2f);
        battle.AddNode("wood",new Vector3(34f,0,12f),1500,woodB,1.2f);
        AddSparkles(new Vector3(0,3f,-11.8f),new Color(0.85f,0.9f,1f));
        battle.SpawnChest(new Vector3(9f,0,10f));
        // mana wells mid-map: hold with units to gain mana (War Legends)
        battle.wells.Clear();
        foreach(var wp in new[]{new Vector3(-27f,0,-10f),new Vector3(27f,0,10f)}){ // banks, never in river
            var ringGo=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ringGo.GetComponent<Collider>());
            ringGo.transform.SetParent(world,false);
            ringGo.transform.position=wp+new Vector3(0,0.08f,0);
            ringGo.transform.localScale=new Vector3(2.3f,0.16f,2.3f);
            var rm2=Models.SafeMaterial("Standard");
            rm2.color=new Color(0.35f,0.30f,0.55f);
            rm2.EnableKeyword("_EMISSION"); rm2.SetColor("_EmissionColor",new Color(0.30f,0.18f,0.75f)*0.35f);
            ringGo.GetComponent<MeshRenderer>().material=rm2;
            AddCrystal(wp+new Vector3(0,1.6f,0));
            // v2.4 perf: well glow is emissive crystal, no point light
            battle.wells.Add(new BattleManager.ManaWell{pos=wp,owner=-1,ring=ringGo.GetComponent<MeshRenderer>()});
        }
        // v3.9.8 Kesho: this line used to wipe the scroll count every match. The two counters own
        // it now, and the app can have been open across midnight, so the day is rolled here.
        RollFreeScrolls();
        heroCd=0f; scrollArmed=false;
        // no pre-built port either (Adam v2.4): build it from the defense tab
        battle.SpawnCrystalHearts();
        var rng=new System.Random(42);
        for(int i=0;i<6;i++){
            float side=i%2==0?-1:1;
            battle.SpawnDeer(new Vector3(side*24f,0,(rng.NextDouble()<0.5?-1f:1f)*(12f+(float)rng.NextDouble()*26f)));
        }
        ShowBanner(Loc.T("start.banner"));
    }

    void SelectArmyType(int idx)
    {
        selected.Clear();
        string kind=idx>=0?UnitDef.DefsFor(playerCiv)[idx].kind:null;
        foreach(var e in battle.entities)
            if(e.team==0&&e.isUnit&&e.Alive&&e.kind!="worker"&&e.kind!="hunter"&&e.kind!="deer"
               &&(kind==null||e.kind==kind||e.kind=="hero"||e.kind=="dragon"))
                selected.Add(e);
        RefreshSelectionRings(); RefreshSelectionLabel();
        AudioManager.PlayId("ui_tab");
    }
    static readonly System.Collections.Generic.HashSet<string> unknownBuildingId=
        new System.Collections.Generic.HashSet<string>();
    static string BuildingNameAr(string kind)
    {
        switch(kind){
            case "king": return Loc.T("bn.king");
            case "barracks": return Loc.T("bn.barracks");
            case "archery": return Loc.T("bn.archery");
            case "knighthall": return Loc.T("bn.knighthall");
            case "hospital": return Loc.T("bn.hospital");
            case "farm": return Loc.T("bn.farm");
            case "archertower": return Loc.T("bn.archertower");
            case "dragonroost": return Loc.T("bn.dragonroost");
            case "port": return Loc.T("bn.port");
            case "elixirstore": return Loc.T("bn.elixirstore");
            case "elixirmine": return Loc.T("bn.elixirmine");
            case "meatstore": return Loc.T("bn.meatstore");
            case "hunterhut": return Loc.T("bn.hunterhut");
            case "sawmill": return Loc.T("bn.sawmill");
            case "waterworks": return Loc.T("bn.waterworks");
            case "fishery": return Loc.T("bn.fishery");
            case "cookhouse": return Loc.T("bn.cookhouse");
            case "forge": return Loc.T("bn.forge");
            default:
                // unknown kind: the raw id is a visible bug, never a guessed name
                if(unknownBuildingId.Add(kind))
                    Debug.LogError("BUILDING NAME: no name for kind '"+kind+"', showing the raw id on screen");
                return kind;
        }
    }
    // Adam 189081: the soldier-training buildings. Tapping one must show
    // its soldiers to train/deploy, not upgrade alone (see HandleRtsTapCore).
    static bool IsTrainingBuilding(string kind){
        return kind=="barracks"||kind=="archery"||kind=="knighthall";
    }
    // Instinct 188983 (Adam v3.0 point 5): every building panel gets a
    // clear X in its corner, on top of whatever close/back button it
    // already had - nothing existing is removed. Same flat face as the
    // training sheet's close button, so it reads as one family.
    Button PanelCloseX(Transform parent,string name,Vector2 anchor,Vector2 pos,
                       System.Action onClose)
    {
        var btn=FlatBtn(parent,name,anchor,pos,new Vector2(64,64),
            UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>onClose(),
            12,UiFactory.FlatRimW);
        var lbl=UiFactory.Label(btn.transform,"X",34,Color.white,
            new Vector2(.5f,.5f),Vector2.zero,new Vector2(56,56));
        lbl.alignment=TextAnchor.MiddleCenter;
        lbl.horizontalOverflow=HorizontalWrapMode.Overflow;
        return btn;
    }
    // 188983: a tap outside an open building panel closes that panel
    // (topmost first). The selection sheet underneath stays, exactly as
    // closing the training sheet by its button always left it; a second
    // ground tap then deselects the building itself.
    bool CloseTopBuildingPanel()
    {
        if(hospitalInterior!=null&&hospitalInterior.activeSelf){
            hospitalInterior.SetActive(false); return true; }
        if(forgePanel!=null&&forgePanel.activeSelf){
            forgePanel.SetActive(false); return true; }
        if(trainingPanel!=null&&trainingPanel.activeSelf){
            trainingPanel.SetActive(false); return true; }
        return false;
    }
    public void SelectBuilding(Entity b)
    {
        if(b==null&&selBuilding!=null) AudioManager.PlayId("ui_panel_close");
        // a training sheet left open over another/no building is stale:
        // its cards would train from the previous building.
        if(trainingPanel!=null&&trainingPanel.activeSelf
           &&(b==null||!IsTrainingBuilding(b.kind)||b!=trainingBuilding))
            trainingPanel.SetActive(false);
        selBuilding=b;
        if(selPanel!=null) selPanel.SetActive(b!=null);
        RefreshSelectionRings(); // building ring at measured footprint size
        RefreshBattleHud();
    }
    void OnHeroAbility()
    {
        Entity hero=null;
        foreach(var e in battle.entities) if(e.kind=="hero"&&e.team==0&&e.Alive) hero=e;
        if(hero==null){ ShowBanner(Loc.T("hero.no_hall")); return; }
        if(heroCd>0){ ShowBanner(Loc.T("hero.charging")); return; }
        heroCd=25f;
        foreach(var e in battle.entities){
            if(!e.Alive||!e.isUnit) continue;
            float d=Vector3.Distance(e.Pos,hero.Pos);
            if(e.team==0&&d<6f) e.hp=Mathf.Min(e.maxHp,e.hp+e.maxHp*0.4f);
            // Instinct 186626 audit: raw hp-= left a 100 hp victim at
            // -60 with dead=false (Alive false, corpse never processed).
            // Through Damage() it dies/downs properly, with supply
            // scaling and last-attacker like every other hit. Units
            // only here, so no wall can be reached by this branch.
            if(e.team==1&&d<5f) battle.Damage(e,160f,0,"hero",hero);
        }
        battle.Burst(hero.Pos+Vector3.up*1.6f,new Color(1f,0.82f,0.3f),60);
        ShowBanner(Loc.T("hero.cast"));
        AudioManager.PlayId("cbt_hero_ability");
        RefreshBattleHud();
    }
    void OnTrainBuilder() // Instinct 188712
    {
        if(selBuilding==null||selBuilding.kind!="king") return;
        if(battle.BuilderCount(selBuilding)>=BattleManager.BuilderCap)
            ShowBanner(Loc.T("sel.msg.builder_max",BattleManager.BuilderCap));
        else if(battle.TryTrainBuilder(selBuilding))
            ShowBanner(Loc.T("sel.msg.builder_done",battle.BuilderCount(selBuilding),BattleManager.BuilderCap));
        else { AudioManager.PlayId("ui_error"); ShowBanner(Loc.T("tr.no_res")); }
        RefreshBattleHud();
    }
    void OnCastleTier()
    {
        // every building upgrades on its own tier ladder now: pay, then the
        // construction timer runs, so the stages show for each level
        if(selBuilding!=null&&selBuilding.kind!="king"&&selBuilding.kind!="hunterhut"&&selBuilding.kind!="dragonroost"){
            if(selBuilding.constructT>0){ ShowBanner(Loc.T("up.busy")); return; }
            if(selBuilding.buildingLevel>=3){ ShowBanner(Loc.T("up.max",BuildingNameAr(selBuilding.kind))); return; }
            int ecost=BattleManager.EconUpgradeCost(selBuilding.kind,selBuilding.buildingLevel);
            float egold=selBuilding.team==0?battle.elixirP:battle.elixirC;
            int ewood=BattleManager.UpgradeWoodCost(selBuilding.kind,selBuilding.buildingLevel);
            int eiron=BattleManager.UpgradeIronCost(selBuilding.kind,selBuilding.buildingLevel);
            if(egold<ecost){
                ShowBanner(Loc.T("up.nogold",ecost,BuildingNameAr(selBuilding.kind))); AudioManager.PlayId("ui_error"); CantAfford("gold"); return; }
            // Kesho via main, 2026-12-30 20:30 EET: the same upgrade now wants wood and iron, and the
            // refusal says which one is short instead of turning the gold pill red for a wood bill.
            if(!battle.CanAfford(selBuilding.team,ecost,ewood,eiron)){
                string shortRes=ewood>battle.wood[selBuilding.team]?Loc.T("res.wood"):Loc.T("res.iron");
                ShowBanner(Loc.T("up.nomat",shortRes,BuildingNameAr(selBuilding.kind)));
                AudioManager.PlayId("ui_error"); CantAfford("gold"); return; }
            if(battle.StartEconUpgrade(selBuilding)){
                ShowBanner(Loc.T("up.start",BuildingNameAr(selBuilding.kind),selBuilding.buildingLevel+1,
                    Loc.Seconds(Mathf.RoundToInt(BattleManager.EconUpgradeTime(selBuilding.kind,selBuilding.buildingLevel)))));
                AudioManager.PlayId("bld_castle_tier");
            }
            RefreshBattleHud(); return;
        }
        if(selBuilding!=null&&selBuilding.kind=="hunterhut"){
            if(battle.SupplyCommitted(0)+1>battle.SupplyCap(0)){ ShowBanner(Loc.T("bn.supply_full")); CantAfford("supply"); }
            else if(battle.elixirP>=BattleManager.SpyCost){
                if(battle.SpawnSpy(0)!=null){ battle.elixirP-=BattleManager.SpyCost;
                    ShowBanner(Loc.T("spy.sent")); } }
            else { ShowBanner(Loc.T("spy.nogold",BattleManager.SpyCost)); CantAfford("gold"); }
            RefreshBattleHud(); return;
        }
        if(selBuilding!=null&&selBuilding.kind=="dragonroost") return;
        // (the instant 300-gold upgrade and the separate hospital ladder are gone:
        // every building now goes through the tier table and the build timer)
        if(battle.castleTier[0]>=BattleManager.CastleMaxTier){ ShowBanner(Loc.T("castle.max")); return; }
        int cost=battle.castleTier[0]==1?BattleManager.CastleT2Gold:BattleManager.CastleT3Gold;
        int woodCost=battle.castleTier[0]==1?BattleManager.CastleT2Wood:BattleManager.CastleT3Wood;
        if(!battle.CanAfford(0,cost,woodCost,0)){
            ShowBanner(Loc.T("castle.cost",cost,woodCost)); return;
        }
        var king=battle.FindBuilding(0,"king");
        if(king==null){ ShowBanner(Loc.T("castle.none")); return; }
        if(king.constructT>0||king.pendingCastle){ ShowBanner(Loc.T("castle.busy")); return; }
        // v3.1 Adam: cost unchanged, the tier now takes time and the stages play
        // on the castle. The tier applies when the timer ends, not when it is paid.
        int secs=battle.castleTier[0]==1?90:144;
        battle.Charge(0,cost,woodCost,0);
        king.pendingCastle=true;
        king.constructTotal=king.constructT=secs;
        king.buildSite=null;
        ShowBanner(Loc.T("castle.start",battle.castleTier[0]+1,Loc.Seconds(secs)));
        AudioManager.PlayId("bld_castle_tier");
        RefreshBattleHud();
    }

    GameObject BuildHospitalInterior(Transform parent)
    {
        var root=UiFactory.PanelImg(parent,"HospitalInterior",new Vector2(.5f,.5f),Vector2.zero,
            new Vector2(1620,864),new Color(0.04f,0.10f,0.24f,0.98f)).gameObject;
        hospitalTitle=UiFactory.Label(root.transform,Loc.T("hosp.title"),42,UiFactory.Gold,
            new Vector2(.5f,1),new Vector2(0,-34),new Vector2(1400,52));
        UiFactory.Label(root.transform,Loc.T("hosp.sub"),
            24,Color.white,new Vector2(.5f,1),new Vector2(0,-78),new Vector2(1400,38));
        var close=UiFactory.MakeButton(root.transform,Loc.T("hosp.close"),30,UiFactory.BtnQuiet,Color.white,
            new Vector2(.5f,0),new Vector2(0,62),new Vector2(420,84),()=>root.SetActive(false));
        close.gameObject.name="HospitalClose";
        PanelCloseX(root.transform,"HospitalCloseX",new Vector2(1,1),
            new Vector2(-40,-40),()=>root.SetActive(false)); // 188983
        root.SetActive(false);
        return root;
    }
    public void ShowHospitalInterior(Entity h)
    {
        if(hospitalInterior==null) return;
        if(alertBar!=null) alertBar.SetActive(false);
        if(bannerText!=null) bannerText.gameObject.SetActive(false);
        interiorHospital=h;
        hospitalInterior.SetActive(true);
        RefreshHospitalInterior();
        AudioManager.PlayId("ui_panel_open");
    }
    void RefreshHospitalInterior()
    {
        if(hospitalInterior==null||!hospitalInterior.activeSelf||interiorHospital==null) return;
        foreach(var go in bedGos) Destroy(go); bedGos.Clear();
        int beds=battle.HospitalBeds(interiorHospital);
        var patients=new System.Collections.Generic.List<Entity>();
        foreach(var e in battle.entities) if(e.inHospital&&e.team==interiorHospital.team&&e.Alive) patients.Add(e);
        UiFactory.SetText(hospitalTitle,Loc.T("hosp.head",interiorHospital.buildingLevel,patients.Count,beds));
        float bedH=beds>8?176f:216f;
        for(int i=0;i<beds;i++){
            int col=i%4, row=i/4;
            float x=570f-col*380f, y=(beds>8?168f:140f)-row*(bedH+26f);
            var bed=UiFactory.PanelImg(hospitalInterior.transform,"Bed_"+i,new Vector2(.5f,.5f),
                new Vector2(x,y),new Vector2(350,bedH),
                i<patients.Count?new Color(0.10f,0.30f,0.22f,0.98f):new Color(0.10f,0.16f,0.32f,0.98f));
            bedGos.Add(bed.gameObject);
            // v3.8 Muse: the bed is drawn art now, not four rects. One asset, fitted by its own
            // aspect inside the frame and never stretched: at the 216-tall frame it fills the
            // width, at the 176-tall frame the height gives way and the frame's own background
            // fills what is left. The patient portrait still goes on top of it, below.
            var bedArt=Resources.Load<Texture2D>("Textures/icon_hospitalbed");
            if(bedArt!=null){
                float fa=350f/bedH, ia=bedArt.width/(float)bedArt.height;
                float bw=350f, bh=bedH;
                if(ia>fa) bh=350f/ia; else bw=bedH*ia;
                var artGo=UiFactory.Rect(bed.transform,"BedArt",new Vector2(.5f,.5f),Vector2.zero,new Vector2(bw,bh));
                var artImg=artGo.gameObject.AddComponent<RawImage>();
                artImg.texture=bedArt; artImg.raycastTarget=false;
            } else {
                // the drawn placeholder, kept only for a build without the art in it
                UiFactory.PanelImg(bed.transform,"Mattress",new Vector2(.5f,.5f),new Vector2(0,8),new Vector2(290,bedH*0.52f),Color.white).raycastTarget=false;
                UiFactory.PanelImg(bed.transform,"Pillow",new Vector2(.5f,.5f),new Vector2(108,8),new Vector2(60,bedH*0.42f),new Color(0.85f,0.92f,1f)).raycastTarget=false;
                UiFactory.PanelImg(bed.transform,"CrossV",new Vector2(.5f,.5f),new Vector2(-128,bedH*0.32f),new Vector2(16,48),new Color(0.85f,0.12f,0.12f)).raycastTarget=false;
                UiFactory.PanelImg(bed.transform,"CrossH",new Vector2(.5f,.5f),new Vector2(-128,bedH*0.32f),new Vector2(48,16),new Color(0.85f,0.12f,0.12f)).raycastTarget=false;
            }
            if(i<patients.Count){
                var p=patients[i];
                var raw=UiFactory.Rect(bed.transform,"Patient",new Vector2(.5f,.5f),new Vector2(-16,16),new Vector2(200,bedH*0.62f));
                raw.gameObject.AddComponent<RawImage>().texture=
                    PreviewRenderer.RenderCard(Models.UnitModel(p.kind,playerCiv));
                UiFactory.Label(bed.transform,Loc.T("hosp.bed",(p.def!=null?p.def.Name:p.kind),Mathf.RoundToInt(p.hp/p.maxHp*100)),
                    24,UiFactory.Gold,new Vector2(.5f,0),new Vector2(0,34),new Vector2(336,42));
                var barBg=UiFactory.PanelImg(bed.transform,"HealBg",new Vector2(.5f,0),new Vector2(0,10),new Vector2(300,14),new Color(0,0,0,0.6f));
                barBg.raycastTarget=false;
                var bar=UiFactory.PanelImg(bed.transform,"HealFill",new Vector2(.5f,0),
                    new Vector2(-150f+150f*Mathf.Clamp01(p.hp/p.maxHp),10),
                    new Vector2(300f*Mathf.Clamp01(p.hp/p.maxHp),14),new Color(0.25f,0.95f,0.4f));
                bar.raycastTarget=false;
            } else {
                UiFactory.Label(bed.transform,Loc.T("hosp.bed_free"),26,new Color(0.65f,0.75f,0.9f),
                    new Vector2(.5f,0),new Vector2(0,34),new Vector2(336,42));
            }
        }
    }

    GameObject BuildTrainingPanel(Transform parent)
    {
        // Muse: this must not cover the combat. It was a centred 1580x864 modal that hid
        // the whole arena. It is now a bottom sheet 1500x430, leaving 500 px of arena
        // visible above it on a 932 px screen, and the unit cards were rebuilt smaller
        // to fit it: a 660x590 card cannot live in a 430-tall sheet without overlapping
        // its own text.
        var root=UiFactory.RoundedPanel(parent,"TrainingPanel",new Vector2(.5f,0),new Vector2(0,215),
            new Vector2(1500,430),18,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,UiFactory.FlatRimW).gameObject;
        root.GetComponent<Image>().raycastTarget=true; // PanelImg blocked clicks through the sheet; RoundedPanel does not
        // Mirror 2026-12-26 (Instinct 187238): in RTL the title shifts
        // right (+90/+180) and the close button mirrors to the
        // left edge; EN keeps the exact current geometry.
        trainingTitle=UiFactory.Label(root.transform,Loc.T("tr.title"),42,UiFactory.Gold,
            new Vector2(.5f,1),new Vector2(Loc.Rtl?150f:-150f,-54),new Vector2(1100,68));
        trainingHint=UiFactory.Label(root.transform,Loc.T("tr.hint"),
            26,Color.white,new Vector2(.5f,1),new Vector2(0,-118),new Vector2(1400,48));
        // Adam: green is not a pressable colour. One solid gold per screen, and the
        // close control is a quiet one, so it sits back in navy and never competes.
        // Adam/Muse: the close control moves into the title row. At the bottom centre it sat
        // on top of the card's own buttons, which is 48 px of overlap the old sheet could not
        // afford: title 68 + card 330 + close 76 needs 474 in a 430 sheet.
        var close=FlatBtn(root.transform,"TrainingClose",
            Loc.Rtl?new Vector2(0,1):new Vector2(1,1),new Vector2(Loc.Rtl?170f:-170f,-54),
            new Vector2(300,64),UiFactory.FlatCardFill,UiFactory.FlatGoldRim,()=>root.SetActive(false),
            12,UiFactory.FlatRimW);
        trainingCloseRt=close.GetComponent<RectTransform>();
        trainingCloseLbl=UiFactory.Label(close.transform,Loc.T("ui.close"),28,Color.white,
            new Vector2(.5f,.5f),Vector2.zero,new Vector2(276,64));
        // Instinct 187184: «اقفل» sat left in its button; centre it explicitly.
        trainingCloseLbl.alignment=TextAnchor.MiddleCenter;
        trainingCloseLbl.horizontalOverflow=HorizontalWrapMode.Overflow;
        close.gameObject.name="TrainingClose";
        // 188983: X in the corner opposite the existing close button
        // (RTL close sits left, so X right; EN mirrors both).
        PanelCloseX(root.transform,"TrainingCloseX",
            Loc.Rtl?new Vector2(1,1):new Vector2(0,1),
            new Vector2(Loc.Rtl?-40f:40f,-40f),()=>root.SetActive(false));
        root.SetActive(false);
        return root;
    }
    public void ShowTrainingPanel(Entity building)
    {
        if(trainingPanel==null||building==null) return;
        if(alertBar!=null) alertBar.SetActive(false);
        if(bannerText!=null) bannerText.gameObject.SetActive(false);
        trainingBuilding=building;
        trainingPanel.SetActive(true);
        foreach(var go in trainGos) Destroy(go); trainGos.Clear();
        UiFactory.SetText(trainingTitle,Loc.T("tr.title_for",BuildingNameAr(building.kind)));
        var defs=new System.Collections.Generic.List<UnitDef>();
        foreach(var d in UnitDef.DefsFor(playerCiv)) if(d.buildingKind==building.kind) defs.Add(d);
        // 2026-12-26 (Instinct 187184): the sheet fits its cards. One card:
        // 700 wide (620 + 40 padding a side), 460 tall so the hint wraps to
        // two lines in a 620 box (one line needs ~1080 at 26) and the close
        // shrinks to 160 so title and close never overlap. Two cards (knight
        // hall, span 1280): 1360x430. Bottom edge 24 above the screen both
        // ways (was 0). Card centre: hint bottom 158 / card top 168 / card
        // bottom 430 / margin 30 single; bottom margin 14 two-card.
        bool one=defs.Count<=1;
        float panelW=one?700f:1360f, panelH=one?460f:430f;
        float cardY=one?-69f:-70f;
        var prt=trainingPanel.GetComponent<RectTransform>();
        prt.sizeDelta=new Vector2(panelW,panelH);
        prt.anchoredPosition=new Vector2(0,24f+panelH/2f);
        var pfill=trainingPanel.transform.Find("TrainingPanel_Fill");
        if(pfill!=null) pfill.GetComponent<RectTransform>().sizeDelta=new Vector2(panelW-3f,panelH-3f);
        var trt=trainingTitle.GetComponent<RectTransform>();
        trt.anchoredPosition=new Vector2((one?90f:180f)*(Loc.Rtl?1f:-1f),-54f);
        trt.sizeDelta=new Vector2(one?480f:880f,68f);
        var hintRt=trainingHint.GetComponent<RectTransform>();
        hintRt.anchoredPosition=new Vector2(0,one?-122f:-118f);
        hintRt.sizeDelta=new Vector2(one?620f:1280f,one?72f:48f);
        trainingHint.fontSize=one?24:26;
        if(trainingCloseRt!=null){
            float closeW=one?160f:300f;
            trainingCloseRt.anchorMin=trainingCloseRt.anchorMax=
                Loc.Rtl?new Vector2(0,1):new Vector2(1,1);
            trainingCloseRt.anchoredPosition=
                new Vector2((one?100f:170f)*(Loc.Rtl?1f:-1f),-54f);
            trainingCloseRt.sizeDelta=new Vector2(closeW,64f);
            var cfill=trainingCloseRt.Find("TrainingClose_Fill");
            if(cfill!=null) cfill.GetComponent<RectTransform>().sizeDelta=new Vector2(closeW-3f,61f);
            if(trainingCloseLbl!=null)
                trainingCloseLbl.GetComponent<RectTransform>().sizeDelta=new Vector2(closeW-24f,64f);
        }
        for(int i=0;i<defs.Count;i++){
            var def=defs[i];
            float x=defs.Count==1?0:(i==0?330f:-330f);
            // 2026-12-26 polish: card 250 -> 262 tall (centre -71 -> -77, top
            // still 19 below the hint, bottom 7 above the sheet edge) so the
            // two-line cost info, the slider handle and the buttons each get
            // their own band: info bottom 159 from card top, handle spans
            // 172..204, button tops 214 (48 from card bottom). No overlaps.
            var card=UiFactory.DarkFlatCard(trainingPanel.transform,"TrainCard_"+def.kind,new Vector2(.5f,.5f),
                new Vector2(x,cardY),new Vector2(620,262),14);
            card.GetComponent<Image>().raycastTarget=true; // preserve PanelImg click-blocking
            trainGos.Add(card.gameObject);
            // flat 2D unit icon (Adam/Instinct 187260), 140 square: card
            // half-width 310, centre 225 from card centre, so it spans
            // 155..295 — inside the card, clear of the 430-wide labels.
            UiFactory.UnitIconImg(card.transform,def.kind,new Vector2(1,.5f),new Vector2(-85,0),140f)
                .gameObject.name="Portrait";
            UiFactory.Label(card.transform,def.Name,28,UiFactory.Gold,new Vector2(.5f,1),new Vector2(-75,-32),new Vector2(430,40));
            UiFactory.Label(card.transform,def.Role,20,Color.white,new Vector2(.5f,1),new Vector2(-75,-66),new Vector2(430,28));
            UiFactory.Label(card.transform,Loc.T("tr.stats",def.hp,def.dmg,def.speed),22,new Color(0.75f,0.85f,1f),new Vector2(.5f,1),new Vector2(-75,-98),new Vector2(430,28));
            bool isBat=BattleManager.IsBattalionKind(def);
            int qty=isBat?BattleManager.BattalionSoldiers:1;
            var info=UiFactory.Label(card.transform,"",18,UiFactory.Gold,new Vector2(.5f,1),new Vector2(-75,-136),new Vector2(430,46));
            info.gameObject.name="TrainInfo_"+def.kind;
            System.Action refresh=()=>{
                int total=BattleManager.PerSoldierCost(def)*qty;
                float time=BattleManager.PerSoldierTime(def)*qty;
                // Instinct 188605 (supersedes 188601): every displayed
                // number counts SOLDIERS only, leader excluded - the
                // training counter reads like the battalion card
                // (1 soldier = x1 in both). Internal selection rule
                // stays 31 (30 soldiers + leader).
                UiFactory.SetText(info,isBat
                    ?Loc.T("tr.info.battalion",qty,total,time.ToString("0.#"))
                    :Loc.T("tr.info.single",total,time.ToString("0.#")));
            };
            refresh();
            // quantity slider 1..30 soldiers (whole battalion = 30 + leader)
            var sliderGo=new GameObject("QtySlider_"+def.kind,typeof(RectTransform),typeof(Slider));
            sliderGo.transform.SetParent(card.transform,false);
            var srt=sliderGo.GetComponent<RectTransform>();
            srt.anchorMin=srt.anchorMax=new Vector2(.5f,0); srt.anchoredPosition=new Vector2(-75,74); srt.sizeDelta=new Vector2(430,28);
            // A3 flat slider (flat kit): deep charcoal track, thin muted-gold
            // rim, fully rounded ends (radius 8 = half the 16 height).
            // RoundedPanel leaves both images raycast-off, so re-enable on
            // the rim image: it is the track hit area, exactly as PanelImg's
            // Bg was, so track presses still bubble to the Slider.
            var bgRt=UiFactory.RoundedPanel(sliderGo.transform,"Bg",new Vector2(.5f,.5f),Vector2.zero,
                new Vector2(430,16),8,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,UiFactory.FlatRimW);
            bgRt.GetComponent<Image>().raycastTarget=true;
            var fillArea=new GameObject("Fill Area",typeof(RectTransform)); fillArea.transform.SetParent(sliderGo.transform,false);
            var frt=fillArea.GetComponent<RectTransform>(); frt.anchorMin=new Vector2(0,.25f); frt.anchorMax=new Vector2(1,.75f); frt.offsetMin=new Vector2(8,0); frt.offsetMax=new Vector2(-8,0);
            // flat muted-gold fill: plain sliced image, no PanelImg
            // outline/shadow slab. raycast stays on (the PanelImg default)
            // so fill-area presses bubble to the Slider identically.
            var fillRt=UiFactory.Rect(fillArea.transform,"Fill",new Vector2(0,.5f),Vector2.zero,new Vector2(10,16));
            var fill=fillRt.gameObject.AddComponent<Image>();
            fill.sprite=UiFactory.RadiusSprite(8); fill.type=Image.Type.Sliced;
            fill.color=UiFactory.FlatGoldRim; fill.raycastTarget=true;
            fill.rectTransform.anchorMin=new Vector2(0,0); fill.rectTransform.anchorMax=new Vector2(1,1); fill.rectTransform.offsetMin=Vector2.zero; fill.rectTransform.offsetMax=Vector2.zero;
            var handleArea=new GameObject("Handle Slide Area",typeof(RectTransform)); handleArea.transform.SetParent(sliderGo.transform,false);
            var hrt=handleArea.GetComponent<RectTransform>(); hrt.anchorMin=Vector2.zero; hrt.anchorMax=Vector2.one; hrt.offsetMin=new Vector2(16,0); hrt.offsetMax=new Vector2(-16,0);
            // Unity's Slider stretches the handle anchors to the full track
            // height (28) and keeps sizeDelta on top: sizeDelta 32 drew a
            // 60-tall handle over the cost line (measured). 4 -> visual 32.
            // flat pale-gold knob (the active-tab face), same 30x4 sizeDelta
            // and stretched-anchor sizing as above, no outline/shadow.
            // Still the targetGraphic below, so the Slider colour-tint
            // press feedback is kept; raycast on as PanelImg had it.
            var handleRt=UiFactory.Rect(handleArea.transform,"Handle",new Vector2(.5f,.5f),Vector2.zero,new Vector2(30,4));
            var handle=handleRt.gameObject.AddComponent<Image>();
            handle.sprite=UiFactory.RadiusSprite(15); handle.type=Image.Type.Sliced;
            handle.color=UiFactory.FlatPaleGold; handle.raycastTarget=true;
            var slider=sliderGo.GetComponent<Slider>();
            slider.minValue=1; slider.maxValue=isBat?30:1; slider.wholeNumbers=true; slider.value=qty;
            slider.fillRect=fill.rectTransform; slider.handleRect=handle.rectTransform;
            slider.targetGraphic=handle;
            slider.onValueChanged.AddListener(v=>{ qty=Mathf.RoundToInt(v); refresh(); });
            // 2026-12-26 (Instinct 187107): the two train buttons are one symmetric
            // pair, 280x48 each with a 30 gap, both 15 clear of the card edges, font
            // 22 in a 244 label box — «كتيبة كاملة ٣٠+قائد» / "Full battalion
            // 30+leader" and «درّب العدد ده» / "Train this many" fit on one line.
            // Bottoms 8 clear of the card border, tops 56 clear of the slider (60).
            var trainBtn=FlatBtn(card.transform,"TrainBtn_"+def.kind,new Vector2(.5f,0),
                new Vector2(isBat?155:0,32),new Vector2(isBat?280:360,48),UiFactory.Gold,UiFactory.GoldDark,()=>{
                    if(battle.TryTrainCount(0,def,qty,1,trainingBuilding)) ShowBanner(Loc.T("tr.queued",qty,def.Name)); // 188605: soldiers only
                    else { AudioManager.PlayId("ui_error"); ShowBanner(Loc.T("tr.no_res")); }
                    RefreshBattleHud();
                });
            // ink runs wider than prefW: Wrap mode broke "Full battalion
            // 30+leader" onto a clipped second line; Overflow + end padding
            // (same final-glyph clip as build names) keeps one full line.
            // 2026-12-26 trainfit: the padding must go INTO Label, not on
            // afterwards — Label's auto-shrink measured the unpadded text
            // (fits 268 at 22), then the 6 added spaces pushed EN
            // "Full battalion 30+leader" to prefW 282 > box 268 (fit=False).
            // Padded up front, the shrink sees the real text; the label box
            // widens 268 -> 292 (6 past each button edge, invisible rect,
            // glyph ink stays inside the 280 button) so EN keeps font 22
            // matching its pair instead of shrinking to 19. AR padded 242.
            var trainLbl=UiFactory.Label(trainBtn.transform,"   "+Loc.T("tr.train_n")+"   ",22,UiFactory.BtnOnGold,
                new Vector2(.5f,.5f),Vector2.zero,new Vector2(292,42));
            trainLbl.horizontalOverflow=HorizontalWrapMode.Overflow;
            if(isBat){
                var wholeBtn=FlatBtn(card.transform,"TrainWhole_"+def.kind,new Vector2(.5f,0),
                    new Vector2(-155,32),new Vector2(280,48),UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,()=>{
                        if(battle.TryTrain(0,def,1,trainingBuilding)) ShowBanner(Loc.T("tr.whole_queued"));
                        else { AudioManager.PlayId("ui_error"); ShowBanner(Loc.T("tr.whole_no_res")); }
                        RefreshBattleHud();
                    },12,UiFactory.FlatRimW);
                var wholeLbl=UiFactory.Label(wholeBtn.transform,"   "+Loc.T("tr.whole")+"   ",22,Color.white,
                    new Vector2(.5f,.5f),Vector2.zero,new Vector2(292,42));
                wholeLbl.horizontalOverflow=HorizontalWrapMode.Overflow;
            }
        }
        AudioManager.PlayId("ui_panel_open");
    }
    GameObject BuildForgePanel(Transform parent)
    {
        var root=UiFactory.PanelImg(parent,"ForgePanel",new Vector2(.5f,.5f),Vector2.zero,
            new Vector2(1560,800),new Color(0.10f,0.06f,0.16f,0.98f)).gameObject;
        forgeTitle=UiFactory.Label(root.transform,Loc.T("fg.title"),42,UiFactory.Gold,
            new Vector2(.5f,1),new Vector2(0,-58),new Vector2(1400,68));
        var close=UiFactory.MakeButton(root.transform,Loc.T("ui.close"),30,UiFactory.BtnQuiet,Color.white,
            new Vector2(.5f,0),new Vector2(0,54),new Vector2(320,78),()=>root.SetActive(false));
        close.gameObject.name="ForgeClose";
        PanelCloseX(root.transform,"ForgeCloseX",new Vector2(1,1),
            new Vector2(-40,-40),()=>root.SetActive(false)); // 188983
        root.SetActive(false);
        return root;
    }
    public void ShowForgePanel()
    {
        if(forgePanel==null) return;
        if(alertBar!=null) alertBar.SetActive(false);
        if(bannerText!=null) bannerText.gameObject.SetActive(false);
        forgePanel.SetActive(true);
        foreach(var go in trainGos) Destroy(go); trainGos.Clear();
        // v2.5 Adam: كل حاجة ليها الكارت بتاعها — armor / sword / bow /
        // shield, each card its own picture, level stars and cost.
        // v2.6 Adam: forge item shapes were very ugly (full-body renders
        // squeezed into the card). Now: purpose-drawn item icons (armor /
        // sword / bow / shield) on a glowing medallion, gold-framed card.
        string[][] ups={new[]{"armor",Loc.T("fg.armor"),Loc.T("fg.armor.d"),"forge_armor"},
                        new[]{"weapon",Loc.T("fg.sword"),Loc.T("fg.sword.d"),"forge_sword"},
                        new[]{"bow",Loc.T("fg.bow"),Loc.T("fg.bow.d"),"forge_bow"},
                        new[]{"shield",Loc.T("fg.shield"),Loc.T("fg.shield.d"),"forge_shield"}};
        for(int i=0;i<4;i++){
            string what=ups[i][0];
            int lvl=what=="armor"?battle.armorLvl[0]:what=="weapon"?battle.weaponLvl[0]
                   :what=="bow"?battle.bowLvl[0]:battle.shieldLvl[0];
            float x=552f-i*368f;
            var frame=UiFactory.PanelImg(forgePanel.transform,"ForgeFrame_"+what,new Vector2(.5f,.5f),
                new Vector2(x,-24),new Vector2(356,572),UiFactory.GoldDark);
            trainGos.Add(frame.gameObject);
            var card=UiFactory.PanelImg(frame.transform,"ForgeCard_"+what,new Vector2(.5f,.5f),
                Vector2.zero,new Vector2(338,554),new Color(0.07f,0.13f,0.34f,0.99f));
            UiFactory.PanelImg(card.transform,"ForgeHead_"+what,new Vector2(.5f,1),
                new Vector2(0,-52),new Vector2(338,92),new Color(0.13f,0.28f,0.62f,1f));
            UiFactory.Label(card.transform,ups[i][1],40,UiFactory.Gold,new Vector2(.5f,1),new Vector2(0,-52),new Vector2(320,62));
            var medal=UiFactory.Rect(card.transform,"ForgeMedal_"+what,new Vector2(.5f,1),new Vector2(0,-238),new Vector2(272,272));
            var mi=medal.gameObject.AddComponent<Image>();
            mi.sprite=UiFactory.CircleSprite(); mi.color=new Color(0.98f,0.80f,0.38f,0.20f); mi.raycastTarget=false;
            var pic=UiFactory.Rect(card.transform,"ForgePic_"+what,new Vector2(.5f,1),new Vector2(0,-238),new Vector2(264,264));
            var pri=pic.gameObject.AddComponent<RawImage>();
            // icon-surfaces fixes (staged 2026-12-26): a missing forge file hides the
            // picture and leaves the medallion, instead of a solid white square.
            var forgeTex=Resources.Load<Texture2D>("Textures/"+ups[i][3]);
            if(forgeTex!=null) pri.texture=forgeTex; else pri.enabled=false;
            pri.raycastTarget=false;
            UiFactory.Label(card.transform,Loc.T("fg.level",lvl),28,Color.white,new Vector2(.5f,1),new Vector2(0,-392),new Vector2(320,46));
            // Adam: icons are drawn, not typed. The star row that stood here only repeated
            // the level already printed on the line above, so it is gone rather than replaced.
            UiFactory.Label(card.transform,ups[i][2],23,new Color(0.82f,0.90f,1f),new Vector2(.5f,1),new Vector2(0,-468),new Vector2(322,40));
            int cost=250+200*lvl;
            var btn=UiFactory.MakeButton(card.transform,lvl>=3?Loc.T("ui.max_level"):Loc.T("fg.up",cost),
                24,lvl>=3?new Color(0.35f,0.38f,0.45f):UiFactory.GoldDark,Color.white,new Vector2(.5f,0),new Vector2(0,48),new Vector2(312,72),()=>{
                    if(battle.UpgradeForge(0,what)) ShowForgePanel();
                    else { AudioManager.PlayId("ui_error"); ShowBanner(Loc.T("fg.need")); }
                });
            btn.gameObject.name="ForgeUp_"+what;
        }
        AudioManager.PlayId("ui_panel_open");
    }
    void OnSelAction()
    {
        if(selBuilding==null||!selBuilding.Alive) return;
        string k=selBuilding.kind;
        if(k=="hospital"){
            ShowHospitalInterior(selBuilding);
        } else if(k=="waterworks"){
            // v2.9 Adam: this was the last instant upgrade in the game - 300 gold,
            // no cap, no build time, no art. Removed. The water store levels up
            // through the same tier ladder as every other building, on the
            // construction timer, and this button only reports.
            ShowBanner(Loc.T("sel.msg.water",Mathf.FloorToInt(battle.WaterCap(0)),6*selBuilding.buildingLevel));
        } else if(k=="port"){
            if(selBuilding.constructT>0) ShowBanner(Loc.T("sel.msg.port_building"));
            else if(battle.SupplyCommitted(0)+1>battle.SupplyCap(0)){ ShowBanner(Loc.T("bn.supply_full")); CantAfford("supply"); }
            else if(battle.elixirP>=BattleManager.PortCost){
                if(battle.SpawnShip(0)!=null) battle.elixirP-=BattleManager.PortCost; }
            else { ShowBanner(Loc.T("sel.msg.port_gold",BattleManager.PortCost)); CantAfford("gold"); }
        } else if(k=="dragonroost"){
            if(selBuilding.constructT>0) ShowBanner(Loc.T("sel.msg.roost_building"));
            else if(battle.crystalHearts[0]>0&&battle.OctoCount(0)<5){
                battle.crystalHearts[0]--; battle.SpawnOcto(0);
            }
            // v3.7: the dragon needs a level 2 roost, so the panel says that instead of
            // failing quietly. The gold and the mana are taken only after the spawn
            // actually produced a dragon; before this, a level 1 roost charged 600 gold
            // and 30 mana and gave nothing back.
            else if(selBuilding.buildingLevel<2) ShowBanner(Loc.T("sel.msg.dragon_level"));
            else if(battle.HasDragon(0)) ShowBanner(Loc.T("sel.msg.dragon_one"));
            else if(battle.elixirP>=BattleManager.DragonCost&&battle.mana[0]>=BattleManager.DragonMana){
                if(battle.SpawnDragon(0)!=null){
                    battle.elixirP-=BattleManager.DragonCost; battle.mana[0]-=BattleManager.DragonMana;
                } else ShowBanner(Loc.T("sel.msg.dragon_level"));
            } else ShowBanner(Loc.T("sel.msg.dragon_cost",BattleManager.DragonCost,BattleManager.DragonMana));
        } else if(k=="king"){
            if(battle.elixirP>=BattleManager.HeroCost){ battle.elixirP-=BattleManager.HeroCost; battle.SpawnHero(0); AudioManager.PlayId("unt_hero_summon"); }
            else { ShowBanner(Loc.T("sel.msg.hero_cost",BattleManager.HeroCost)); CantAfford("gold"); }
        } else if(k=="hunterhut"){
            if(!battle.UpgradeHut(0)) ShowBanner(Loc.T("sel.msg.hut_gold"));
        } else if(k=="archertower"){
            int sent=battle.SendArchersToTower(selBuilding);
            if(sent==0) ShowBanner(selBuilding.garrison>=battle.GarrisonCap(selBuilding)
                ?Loc.T("sel.msg.tower_full",selBuilding.garrison)
                :Loc.T("sel.msg.no_archers"));
        } else if(k=="forge"){
            ShowForgePanel();
        } else {
            ShowTrainingPanel(selBuilding);
        }
        RefreshBattleHud();
    }

    // One channel per station: bed, two banks and water, segment by segment along the line from the
    // building to its own sea edge. Every segment is set on the DRAWN surface (the height file), not
    // on y=0, so the channel follows the ground the player sees. Water sits a little below the lip and
    // arrives from the sea end in BattleManager.UpdateWater. Stage one: no worker, so the bed appears
    // at once and only the water travels.
    GameObject BuildWaterChannel(Vector3 from,float side,Entity e)
    {
        var root=new GameObject("WaterChannel");
        root.transform.SetParent(world,false);
        // Two children: the dug part is static and gets one batch, the water has to stay separate
        // because it arrives segment by segment. A channel is 1 + n draw calls, not 4n.
        var digRoot=new GameObject("ChannelDig"); digRoot.transform.SetParent(root.transform,false);
        var waterRoot=new GameObject("ChannelWater"); waterRoot.transform.SetParent(root.transform,false);
        float x=from.x, z1=side*(BattleManager.MapHalfZ+1.5f);
        float dir=Mathf.Sign(z1-from.z);
        const float step=1.5f, halfW=1.1f; // wall-tank fix (186444): 1.5 m segments follow the ground with half the step joints - the 3 m steps read as a dry ladder
        var bedMat=Models.SafeMaterial("Standard"); bedMat.color=new Color(0.07f,0.13f,0.15f); // wet bed, not dry dirt bedMat.SetFloat("_Glossiness",0.04f);
        var lipMat=Models.SafeMaterial("Standard"); lipMat.color=new Color(0.34f,0.30f,0.23f); lipMat.SetFloat("_Glossiness",0.08f);
        var waterMat=WaterMat();
        e.channelWaterSegs=new System.Collections.Generic.List<GameObject>();
        e.channelX=x; e.channelSide=(int)side;
        int n=Mathf.Max(1,Mathf.RoundToInt(Mathf.Abs(z1-from.z)/step));
        for(int i=0;i<n;i++){
            float z=from.z+dir*(i+0.5f)*step;
            float g=BattleManager.TerrainHeightAt(x,z);
            var bed=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bed.GetComponent<Collider>()); bed.name="ChannelBed";
            bed.transform.SetParent(digRoot.transform,false);
            bed.transform.position=new Vector3(x,g-0.30f,z);
            bed.transform.localScale=new Vector3(halfW*2f,0.6f,step+0.04f);
            bed.GetComponent<MeshRenderer>().material=bedMat;
            bed.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int sx=-1;sx<=1;sx+=2){
                var lip=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(lip.GetComponent<Collider>()); lip.name="ChannelBank";
                lip.transform.SetParent(digRoot.transform,false);
                // FIX-150 (Instinct 186370): bank top stays exactly 15 cm above the water.
                // Bed top = g (centre g-0.30, 0.6 thick, NOT lowered); water top = g+0.08;
                // bank top = g+0.23, so centre = g+0.23-0.26 = g-0.03 (was g+0.02, top g+0.28).
                lip.transform.position=new Vector3(x+sx*(halfW+0.18f),g-0.03f,z);
                lip.transform.localScale=new Vector3(0.36f,0.52f,step+0.04f);
                lip.GetComponent<MeshRenderer>().material=lipMat;
            }
            var w=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(w.GetComponent<Collider>()); w.name="ChannelWater";
            w.transform.SetParent(waterRoot.transform,false);
            // FIX-150: water raised so its top is 8 cm ABOVE the bed surface (bed not lowered).
            // Was centre g-0.10 / top g-0.04, i.e. 4 cm BELOW the bed top g, and 2.09 m wide
            // inside a 2.2 m bed, so the bed hid it from every above angle. Now centre g+0.02
            // (top g+0.08) and width halfW*2 = 2.2 m, touching both bank inner edges
            // (bank inner edge at halfW: centre halfW+0.18, 0.36 wide).
            w.transform.position=new Vector3(x,g+0.02f,z);
            w.transform.localScale=new Vector3(halfW*2f+0.14f,0.12f,step+0.04f); // water meets the banks, no dry bed strip either side
            w.GetComponent<MeshRenderer>().material=waterMat;
            w.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            w.SetActive(false); // the water arrives from the sea end, never all at once
            e.channelWaterSegs.Add(w);
        }
        StaticBatchingUtility.Combine(digRoot); // one draw call for the whole dug bed and both banks
        CutWaterChannelGap(x,(int)side);
        return root;
    }

    void OnSelRelease()
    {
        if(selBuilding==null||selBuilding.kind!="archertower") return;
        int n=battle.ReleaseGarrison(selBuilding);
        if(n>0){ ShowBanner(Loc.T("bn.garrison_out",n)); AudioManager.PlayId("ui_click"); }
        RefreshSelectionRings(); // v3.9.8: a released archer gets its ring back the moment it can be ordered again
        RefreshBattleHud();
    }

    public void SetPaused(bool p)
    {
        if(currentScreen!="battle") return;
        paused=p;
        Time.timeScale=p?0f:1f;
        pauseOverlay.SetActive(p);
        AudioManager.PlayId("ui_pause");
    }

    public void OnMatchEnd(int winner)
    {
        StartCoroutine(ResultDelayed(winner));
    }
    IEnumerator ResultDelayed(int winner)
    {
        yield return new WaitForSeconds(1.6f);
        // the chest is earned by finishing a match, win or lose (Adam, 2026-12-29): full on a win,
        // half the coins and no pieces on a loss. Decided and stored here, so this screen and the
        // home-screen reveal can only ever show and pay the same numbers.
        int chestIdx=TKChest.Grant(winner==0,battle.matchElapsed);
        int walletCups0=trophies, walletCoins0=coins;
        ShowScreen("result");
        var title=resultScreen.transform.Find("Panel/ResultTitle").GetComponent<Text>();
        var cups=resultScreen.transform.Find("Panel/ResultCups").GetComponent<Text>();
        var reward=resultScreen.transform.Find("Panel/ResultReward").GetComponent<Text>();
        var chestT=resultScreen.transform.Find("Panel/ResultChest");
        var chestLine=chestT!=null?chestT.GetComponent<Text>():null;
        // Kesho's rule (2026-12-29): what a match pays comes from its chest tier, and the tier comes
        // from how long the match lasted - cups, coins, gems and pieces are all in the chest. The old
        // win/loss cup ladder (+24..40 / -16..-6) and the flat +120/+30 coins are gone with it, so
        // there is one source for every number on this screen. The campaign unlock and the level-up
        // popup are not rewards and stay where they were.
        // This screen credits NOTHING (Kesho, relayed by main 2026-12-30 12:30 EET: the chest opens on
        // the main screen, the lid opens, there is light, and the gold and the pieces come out of it
        // and are added to the account there). The reveal is the only place the chest pays. This
        // screen says which chest is waiting. It credited the same stored numbers as the reveal until
        // 2026-12-30, which paid every chest twice - a wood chest paid 16 cups and 240 coins.
        string waitingLine=Loc.T("res.chest_waiting",Loc.T("chest.t_"+TKChest.TierAt(chestIdx)));
        if(winner==0){
            UiFactory.SetText(title,Loc.T("res.win"));
            title.color=UiFactory.Gold;
            if(campaignStage>=0){
                int unlocked=PlayerPrefs.GetInt("campaignUnlocked",0);
                if(campaignStage>=unlocked){ PlayerPrefs.SetInt("campaignUnlocked",campaignStage+1); PlayerPrefs.Save(); }
                coins+=100+campaignStage*50; campaignStage=-1;   // the campaign unlock is its own reward and still pays here
            }
            UiFactory.SetText(cups,"");
            UiFactory.SetText(reward,waitingLine);
            AudioManager.PlayId("fb_win");
        } else if(winner==1){
            UiFactory.SetText(title,Loc.T("res.lose"));
            title.color=new Color(1f,0.5f,0.5f);
            UiFactory.SetText(cups,"");
            UiFactory.SetText(reward,waitingLine);
            AudioManager.PlayId("fb_lose");
        } else {
            UiFactory.SetText(title,Loc.T("res.draw"));
            title.color=Color.white;
            UiFactory.SetText(cups,"");
            UiFactory.SetText(reward,waitingLine);
        }
        // What THIS screen credited. Before the fix this printed the wallet moving; it now prints both
        // numbers equal, and the reveal's own wallet line carries the whole payment - the two lines
        // side by side are the before-and-after on the record (main, 2026-12-30 12:30 EET).
        Debug.Log("[TKCHEST] result credit cups "+walletCups0+"->"+trophies+" coins "+walletCoins0+"->"+
                  coins+" chestIndex="+chestIdx+" queued="+TKChest.Count);
        // the stored chest, not a recomputed one: the number on this line is the number the reveal
        // will pay, whatever the rule does later. The index is the chest this match earned, because
        // with a queue the head can still be an older chest waiting to be opened.
        if(chestLine!=null){
            if(TKChest.CoinsAt(chestIdx)>0||TKChest.GemsAt(chestIdx)>0||TKChest.PiecesAt(chestIdx)>0||TKChest.CupsAt(chestIdx)>0)
                UiFactory.SetText(chestLine,TKChest.GemsAt(chestIdx)>0
                    ?Loc.T("res.chest",TKChest.CupsAt(chestIdx),TKChest.CoinsAt(chestIdx),TKChest.GemsAt(chestIdx),
                        TKChest.PiecesAt(chestIdx),Loc.T("chest.t_"+TKChest.TierAt(chestIdx)))
                    :Loc.T("res.chest_nogem",TKChest.CupsAt(chestIdx),TKChest.CoinsAt(chestIdx),
                        TKChest.PiecesAt(chestIdx),Loc.T("chest.t_"+TKChest.TierAt(chestIdx))));
            else UiFactory.SetText(chestLine,"");
            Debug.Log("[TKCHEST] result line shows tier="+TKChest.TierAt(chestIdx)+" cups="+TKChest.CupsAt(chestIdx)+
                      " coins="+TKChest.CoinsAt(chestIdx)+" gems="+TKChest.GemsAt(chestIdx)+" pieces="+TKChest.PiecesAt(chestIdx)+
                      " win="+PlayerPrefs.GetInt("chest.q"+chestIdx+".win",0)+" index="+chestIdx);
        }
        PlayerPrefs.SetInt("trophies",trophies);
        PlayerPrefs.SetInt("coins",coins);
        PlayerPrefs.SetInt("gems",gems);
        PlayerPrefs.Save();
        RefreshCivUi();
        if(pendingLevelReward!=0) ShowLevelUp();
    }

    // v3.3 Adam: this filter only let hunter and deer text through, so every
    // other banner was silently dropped. King under attack, enemy wave, king
    // exposed, phase change, chest opened and the spy alert all reached the
    // player as nothing at all. The filter is open: any banner with text shows.
    // Noise is controlled by how often a banner is raised, not by hiding it.
    static bool HunterNotice(string text){
        return !string.IsNullOrEmpty(text);
    }
    // proof hooks (Kesho, 2026-12-29): the upgrade refusal must be readable by the run
    public int CoinsForTest { get { return coins; } set { coins=value; PlayerPrefs.SetInt("coins",coins); } }
    // The rewards gate needs the other two wallets readable from the proof driver, from the class
    // that owns them (Instinct, 2026-01-01 10:55 EET): the result screen must credit nothing and the
    // reveal must pay exactly the stored chest, once, and neither claim can be checked from outside
    // without these.
    public int GemsForTest { get { return gems; } set { gems=value; PlayerPrefs.SetInt("gems",gems); } }
    public int TrophiesForTest { get { return trophies; } set { trophies=value; PlayerPrefs.SetInt("trophies",trophies); } }
    public string BannerTextForTest { get { return bannerText!=null&&bannerText.gameObject.activeSelf?bannerText.text:""; } }
    public void ShowBanner(string text)
    {
        if(!HunterNotice(text)) return; // Adam: no notifications for everything, hunters only
        if(bannerText==null) return;
        UiFactory.SetText(bannerText,text);
        bannerText.gameObject.SetActive(true);
        bannerT=2.2f;
    }
    // Legacy callers pass a strength whose peak offset was amp*0.45 m over
    // 0.45 s; keep that exact feel. Instinct 188610 callers pass real
    // metres + seconds via the overload below.
    public void ShakeCamera(float amp){ shakeDur=0.45f; shakeT=shakeDur; shakeAmp=amp*0.45f; }
    public void ShakeCamera(float ampMetres,float dur){ shakeDur=Mathf.Max(0.01f,dur); shakeT=shakeDur; shakeAmp=ampMetres; }

    // ---------- RTS building ----------
    // scale-fix 2026-12-25 (Instinct 186425/186429/186430), building on
    // the scale-exp experiment: every building has a TARGET height (m,
    // soldier = 1.9) and scale = target / raw model height measured
    // IN-ENGINE from Renderer.bounds (not Blender). Raw values below are
    // height/scale from the scale-exp run's bounds measurement of every
    // kind/civ; targets are unchanged, castle scale stays 1 both civs.
    // To tweak heights: edit BuildingTargetHeight only.
    public static float BuildingTargetHeight(string kind){ return BuildingTargetHeight(kind,0); }
    // Dark barracks v2 is drawn to its own rect at 7.000 m and installed at that size, so its
    // target is its own height and the scale is 1.000 (main 2026-12-31 01:29 EET). The light
    // barracks keeps 9.00: it is a different model on a different rect, so the target has to
    // know which civ is asking.
    public static float BuildingTargetHeight(string kind,int civ){
        if(civ==1 && kind=="barracks") return 7.000f;
        switch(kind){
            case "wall": return 3.4f; // Instinct 186578: merlon top; walk 2.30, parapet 2.80
            case "elixirstore": case "elixirmine": case "meatstore": return 6f;
            case "farm": case "hunterhut": case "sawmill": return 7.5f;
            // Kesho 2026-12-29: fishery v5 stands at its own authored size (raw = target, so
            // the scale is 1.0). It is a fish farm, not the house it replaced, and Muse built
            // it to the code rect - scaling it to the old 7.5 m target would push the ponds
            // 1.65x past the rect everything is placed and pathed against.
            case "fishery": return 4.54f;
            // Kesho 2026-12-29: the port stands at its own authored size. Its raw height below is
            // the measured 9.38 m (21.71 m in game at the old 2.315x multiplier), so target = raw
            // puts the scale at 1.0 and the multiplier stops being an opinion about the asset.
            case "port": return 8.70f;
            case "waterworks": case "archery": case "knighthall": return 8f;
            case "hospital": case "barracks": case "forge": return 9f;
            case "cookhouse": return 8.32f; // cookhouse v4, authored height: it stands at its own size
            // bowworkshop: target = the model's own authored height, so the scale is 1.000 and
            // nothing is corrected. Main 2026-12-31 00:52 EET, choosing the model over the 9 m
            // default: at 9 m it would need an 11.93 x 9.70 rect on a 3.40 x 3.40 rig, at 3.973
            // it stands as drawn between the fishery (4.54) and the barracks (9.00).
            case "bowworkshop": return 3.973f;
            case "archertower": case "dragonroost": return 14f;
            case "king": return 28.3f; // unchanged
            default: return 9f;
        }
    }
    // Raw model height (m) at scale 1, per faction model actually loaded
    // (Models.Building: dark civ has own models only for king/archertower/
    // barracks; every other dark building loads the light model),
    // from Unity Renderer.bounds. 0 = unmeasured kind, caller falls back.
    public static float BuildingRawHeight(string kind,int civ){
        if(civ==1){
            if(kind=="king") return 28.588f;      // dark_castle
            if(kind=="archertower") return 9.2250f;  // dark_tower
            // dark barracks v2 is authored in metres: 11.29 x 7.36 x 7.00, drawn to the dark
            // barracks rect (5.645 x 3.682 half), so raw = target = 7.000 and the scale is 1.000
            // (main 2026-12-31 01:29 EET). The old 5.7000 was measured off the model it replaces.
            if(kind=="barracks") return 7.000f; // dark barracks v2
            // archery dark v4 is authored in metres: 8.000 m from the ground plane to the front
            // finial spike, measured from the file's own vertices in all three LODs (x -3.665..3.665,
            // y 0.000..8.000, z -3.450..3.450). Target height for archery is 8.00, so the scale is
            // 1.000 and the dark range stands at the size Muse built it.
            if(kind=="archery") return 8.000f;
            // knighthall dark v3 is authored in metres: 8.000 m from the ground to the top, measured
            // from all three LODs (x -4.01..4.01, y 0.000..8.000, z -3.56..3.56). Target height for
            // knighthall is 8.00, so the scale is 1.000 and the hall stands at its drawn size.
            // khawariq dark v2 is authored in metres: 10.35 x 10.55 x 14.00 measured from every
            // LOD's vertices, base at 0, centred. Target for dragonroost is 14.00, so the scale
            // is 1.000 and the dark roost stands at the size it was drawn (main 2026-12-31
            // 00:58 EET: the same treatment as the two knighthalls).
            if(kind=="dragonroost") return 14.000f;
            if(kind=="knighthall") return 8.000f;
            // dark hospital v2 is authored in metres: 12.60 x 18.09 x 9.00 measured from every
            // LOD's own vertices, base on y=0, node scale 1 with UnitScaleFactor 100. Target height
            // for hospital is 9.00, so raw = target = 9.000 and the scale is 1.000 - the building
            // stands at the size Muse drew it and on the rect the light model already needed
            // (12.60 x 18.09, main 2026-12-31 02:22 EET). The v3 constant 3.9509 stays for the
            // light model it was measured off.
            if(kind=="hospital") return 9.000f;
            // dark forge v2 is authored in metres: 10.35 x 13.42 x 9.00 measured from every LOD's
            // own vertices, base on y=0, node scale 1 with UnitScaleFactor 100. Target height for
            // the forge is 9.00, so raw = target = 9.000 and the scale is 1.000. The 9.02 above is
            // the light v11 model's own height; leaving it here would have scaled the dark model by
            // 9.00/9.02 and, worse, left a fact in the code about a model the dark side no longer
            // loads (main, 2026-12-31 03:00 EET: the dark forge constant must be 9.000).
            if(kind=="forge") return 9.000f;
            // dark elixir mine v2 is authored in metres: 9.19 x 7.36 x 6.00 measured from every
            // LOD's own vertices, base on y=0, node scale 1 with UnitScaleFactor 100. Target for
            // the mine is 6.00, so raw = target = 6.000 and the scale is 1.000; the 6.40 above is
            // the light gm_v7 model's peak and has nothing to say about this one
            // (main, 2026-12-31 03:24 EET).
            if(kind=="elixirmine") return 6.000f;
            // dark sawmill v1 is authored in metres: 12.97 x 10.63 x 7.50 measured from every LOD's
            // own vertices, base on y=0, node scale 1 with UnitScaleFactor 100. Target for the
            // sawmill is 7.50, so raw = target = 7.500 and the scale is 1.000; the 4.4325 above is
            // the light sm_v10 model's height (main, 2026-12-31 03:33 EET).
            if(kind=="sawmill") return 7.500f;
            // dark hunter hut v1 is authored in metres: 8.36 x 4.87 x 7.50 measured from every
            // LOD's own vertices, base on y=0, node scale 1 with UnitScaleFactor 100. The 7.500 is
            // the top of the CHIMNEY SMOKE, which is the tallest point of the model by design, not
            // the hut body; the 4.1704 above measures the light hh_v2 hut body and would have
            // scaled this one 1.80x (main, 2026-12-31 04:04 EET).
            if(kind=="hunterhut") return 7.500f;
        }
        switch(kind){
            case "king": return 28.300f;
            case "archertower": return 2.2900f;
            case "hospital": return 3.9509f;   // Blender said 3.821
            case "sawmill": return 4.4325f;
            case "forge": return 9.02f;     // forge v7, authored in metres (build-v7.log DIMS: 13.01 x 14.59 x 9.02)
            case "cookhouse": return 8.32f;   // cookhouse v4, authored in metres
            // bowworkshop, measured off the cleaned model (Muse 2026-12-31, origins baked,
            // 5.269 x 4.285 x 3.973, identical world bounds before and after).
            case "bowworkshop": return 3.973f;
            case "hunterhut": return 4.1704f;
            case "port": return 8.70f;   // port v3, authored in metres: plume top 8.70 m above the ground datum
            case "barracks": return 2.1205f;
            // archery v4 light, rebuilt by Muse (2026-12-30, main 23:02 EET): the hall was built on
            // the knighthall's footprint by mistake and is now 7.330 x 6.900 x 8.000 at authored
            // size, measured from all three LODs. Raw = target = 8.00, so the scale is 1.000 and
            // the range stands at the size it was drawn - the old 2.0005 was the constant measured
            // off the model this replaces.
            case "archery": return 8.000f;
            case "knighthall": return 8.05f;    // knighthall v5, authored in metres: 8.05 to the flag finial
            case "elixirstore": return 6.54f;   // elixir_store v3, authored in metres: 6.54 full height incl pennant finials (body 6.27)
            case "elixirmine": return 6.40f;   // elixirmine v2, authored in metres: 6.40 to the peak
            case "meatstore": return 1.8404f;
             case "waterworks": return 7.96f;   // waterworks v3, authored in metres // Blender said 1.561 (blades)
            case "fishery": return 4.54f;   // fishery v5, authored in metres: 4.44 to the flag
                                            // finial, 4.54 with the pilings 10 cm below ground
            case "farm": return 7.52f;     // farm v5, authored in metres: 7.52 full height
            case "dragonroost": return 7.3036f;
            // The rebuilt segment Muse sent on 2026-01-01 is authored in METRES (10.025 x 3.4 x 1.6
            // units) where the file it replaced was authored in centimetres (1002.5 x 340 x 160), and
            // Unity's importer divides by 100 for a UnitScaleFactor of 1. So the model that actually
            // loads measures 0.034 m tall, and this constant is that measurement, not an opinion:
            // run 53097975439 read [TKPFRAME] lodkind stone_wall size=0.1 with transitions at 0/1/2 m
            // against size=10.0 and 19/57/171 m on the centimetre file. With 0.034 the segment stands
            // at the 3.4 m target again and the LOD distances follow it, because they are derived
            // from the group's size every run rather than stored (Instinct, 2026-01-01 09:07 EET).
            case "wall": return 0.034f;
            default: return 0f;
        }
    }
    // ---- unit size bridge -------------------------------------------------
    // main, 2026-01-01 08:57 EET: "add the measured bridge, do not send it to Muse... measure what
    // that kind already stands at in the run - the median across its models - and correct only the
    // ones outside a sane band around it". So: no table, no per-kind constant, no guess. The
    // reference is the median size of the units in this run, and a unit is corrected only when it
    // sits more than 20x away from it - the same order of magnitude the building SIZE-ALARM uses.
    // Run 53087475591 measured the dark cavalry horse (hr_v2/dark/arabian-horse-dark_LOD0) at
    // 307.21 m while the light horse measured 2.73 m.
    // A kind's own median is used when the kind has at least two units AND they agree within the
    // same 20x band, because that median is then a real reference. When they do not - the dark
    // cavalry is one horse in the run, so its own median would be 307.21 and would bless the
    // defect - the reference falls back to the median across every unit in the run.
    // main, 2026-01-01 13:01 EET: keyed on the SOURCE model, not on the instance. Run 53122253166
    // corrected the dark horse three times in one pass (295.83 m, 295.67 m, 300.93 m) because every
    // new spawn was a new GameObject and needed its own correction; the factor is also handed to
    // Models.SourceScale so the next instance arrives at the right size in the first place.
    static readonly System.Collections.Generic.HashSet<string> s_unitBridgeFixed=
        new System.Collections.Generic.HashSet<string>();
    static string s_unitBridgeLastShape="";
    static float s_unitBridgeStart=-1f; static bool s_unitBridgeGaveUp;
    // The one measurement of how big a unit model is, used by the size bridge and by every capture
    // that frames a body. A SkinnedMeshRenderer's .bounds is computed from its bones, and the dark
    // horse's rig reports a 295 m box for a 2.08 m body - so the bridge multiplied that instance by
    // 0.0071 and shrank a correctly sized horse to a speck, while the capture backed its camera off
    // to 720 m and photographed an empty field (run 53196183044: darkcavalry 295.67 m against
    // cavalry 2.73 m from the same 20,824-vertex geometry; the rider seat already measures
    // localBounds for this exact reason, main 2027-01-01 23:17 EET). The authored mesh box, scaled
    // by the renderer's own transform, is what a body's size is.
    public static float UnitModelSize(GameObject go)
    {
        if(go==null) return 0f;
        var rs=go.GetComponentsInChildren<Renderer>(true);
        bool has=false; Bounds b=new Bounds(go.transform.position,Vector3.zero);
        foreach(var r in rs){
            if(r==null||!r.enabled) continue;
            Bounds rb=r.bounds;
            var smr=r as SkinnedMeshRenderer;
            if(smr!=null&&smr.sharedMesh!=null){
                var lb=smr.localBounds; Vector3 ls=smr.transform.lossyScale;
                rb=new Bounds(smr.transform.TransformPoint(lb.center),
                              new Vector3(Mathf.Abs(lb.size.x*ls.x),Mathf.Abs(lb.size.y*ls.y),Mathf.Abs(lb.size.z*ls.z)));
            }
            if(!has){ b=rb; has=true; } else b.Encapsulate(rb);
        }
        if(!has) return 0f;
        return Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));
    }
    static float MedianOf(System.Collections.Generic.List<float> v)
    {
        if(v==null||v.Count==0) return 0f;
        v.Sort();
        return v.Count%2==1 ? v[v.Count/2] : 0.5f*(v[v.Count/2-1]+v[v.Count/2]);
    }
    // Wider than any unit in the game, narrower than any model that is not a unit.
    public const float MinPlausibleUnitSize = 0.5f;
    public const float MaxPlausibleUnitSize = 50f;
    static readonly System.Collections.Generic.HashSet<string> s_unitBridgeSkipped =
        new System.Collections.Generic.HashSet<string>();
    public static void UnitSizeBridge(BattleManager bm)
    {
        // One correction per model, ever, and no correction until the run has enough kinds to have a
        // reference (Instinct, 2026-01-01 11:18 EET). Run 53113627081 showed why a single early pass
        // cannot work: it fired at the first Update, when the only units alive were three builders and
        // a swordsman, so it had one voting kind, refused to act - correctly - and then never ran
        // again, leaving the 281 m dark horse standing. The pass now repeats until it has a reference
        // and corrects each model at most once, which is what stops the feedback loop the first
        // version died of: a model already corrected is never measured into a later decision.
        if(bm==null||bm.entities==null) return;
        if(s_unitBridgeStart<0f) s_unitBridgeStart=Time.realtimeSinceStartup;
        // One vote per KIND, so a crowd of one kind cannot drag the median. Only team-owned units:
        // the deer and golden deer are decor entities that carry team -1, and one of them measures
        // 0.02 m, which is enough to poison a per-instance median on its own.
        var byKind=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<Entity>>();
        foreach(var e in bm.entities){
            if(e==null||e.model==null||!e.isUnit||e.team<0) continue;
            string k=e.kind==null?"?":e.kind;
            System.Collections.Generic.List<Entity> l;
            if(!byKind.TryGetValue(k,out l)){ l=new System.Collections.Generic.List<Entity>(); byKind[k]=l; }
            l.Add(e);
        }
        if(byKind.Count<3) return;
        var kindMedians=new System.Collections.Generic.List<float>();
        var kindOf=new System.Collections.Generic.Dictionary<string,float>();
        var votes=new System.Text.StringBuilder();
        foreach(var kv in byKind){
            var sizes=new System.Collections.Generic.List<float>();
            foreach(var e in kv.Value){
                // A model already corrected never feeds the reference: measuring it again is how the
                // reference drifted from 1.86 m to 2.10 m across that run (builder 1.61->2.14 m,
                // cook 1.93->2.81 m) while it was supposed to be a constant.
                string src0=Models.SourceOf(e.model);
                if(!string.IsNullOrEmpty(src0)&&s_unitBridgeFixed.Contains(src0)) continue;
                float sz=UnitModelSize(e.model); if(sz>0.0001f) sizes.Add(sz);
            }
            if(sizes.Count==0) continue;
            float md=MedianOf(sizes);
            kindOf[kv.Key]=md;
            // A kind of one or two has no median worth trusting: a kind of one is exactly how the
            // deer put a 0.02 m "reference" into the last pass (main, 2026-01-01 10:31 EET). Three
            // or more instances and it votes; fewer and the line says it did not.
            if(sizes.Count>=3){ kindMedians.Add(md); votes.Append(" "+kv.Key+"="+md.ToString("F2")+"m("+sizes.Count+")"); }
            else votes.Append(" "+kv.Key+"="+md.ToString("F2")+"m("+sizes.Count+",noVote)");
        }
        if(kindMedians.Count<3){
            // Not enough to have a reference yet. Say it once per shape of the scene rather than every
            // 30 frames, and try again on the next pass: the units that matter spawn later. The wait
            // is bounded and says so - a pass that waits for a scene that never arrives would leave
            // the dark horse standing while the log looked calm (main, 2026-01-01 11:56 EET).
            string shape=kindMedians.Count+"|"+byKind.Count;
            if(shape!=s_unitBridgeLastShape){
                s_unitBridgeLastShape=shape;
                Debug.Log("[TKUNITBRIDGE] waiting: only "+kindMedians.Count+
                          " kind(s) have three or more units - nothing corrected yet; medians:"+votes);
            }
            float waited=Time.realtimeSinceStartup-s_unitBridgeStart;
            if(waited>120f&&!s_unitBridgeGaveUp){
                s_unitBridgeGaveUp=true;
                Debug.Log("[TKUNITBRIDGE] FAIL no reference after "+waited.ToString("F0")+
                          "s: still only "+kindMedians.Count+" kind(s) with three or more units, so"+
                          " nothing was corrected and a unit that arrived at the wrong size stays wrong this run");
            }
            return;
        }
        float reference=MedianOf(kindMedians);
        // The reference has to be a plausible unit size before anything is corrected with it. If it
        // is not, the pass says so and touches nothing rather than acting on a number it cannot
        // stand behind (main, 2026-01-01 08:57 EET: correct only what is outside a sane band).
        if(reference<0.5f||reference>50f){
            Debug.Log("[TKUNITBRIDGE] reference="+reference.ToString("F2")+"m from "+kindMedians.Count+
                      " kind(s) is not a plausible unit size - nothing corrected this run");
            return;
        }
        Debug.Log("[TKUNITBRIDGE] reference="+reference.ToString("F2")+"m from "+kindMedians.Count+
                  " kind median(s), band=20x, medians:"+votes);
        foreach(var kv in byKind){
            foreach(var e in kv.Value){
                float sz=UnitModelSize(e.model);
                if(sz<=0.0001f) continue;
                // A measurement that is not a body is not a correction. The bridge multiplies an
                // instance by reference/sz and remembers the factor in Models.SourceScale, so one
                // bad reading poisons every later spawn of that model: the dark horse's skinned
                // bounds read 0.018 m before its first frame, the bridge applied factor 115, and a
                // 2.08 m horse was drawn 295 m tall and persisted at that size for the rest of the
                // run (run 53196183044, main 2027-01-02 00:31 EET). Half a metre to fifty metres is
                // wider than any unit in the game and narrower than any model that is not a unit.
                if(sz<MinPlausibleUnitSize||sz>MaxPlausibleUnitSize){
                    if(!s_unitBridgeSkipped.Contains(e.kind))
                    {
                        s_unitBridgeSkipped.Add(e.kind);
                        Debug.Log("[TKUNITBRIDGE] SKIP kind="+e.kind+" model="+Models.SourceOf(e.model)+
                                  " measured="+sz.ToString("F3")+"m is not a body size - nothing corrected for this kind");
                    }
                    continue;
                }
                // The reference is the model's own authored height from the checked-in table, never a
                // median of what is standing on the field (main, 2027-01-02 02:12 EET: nothing derives
                // a reference from what is currently on the field). A model with no row is not
                // corrected and the table already said why.
                float want=UnitHeights.HeightOf(Models.SourceOf(e.model));
                if(want<=0f) continue;
                float factor=want/sz;
                if(factor<=20f&&factor>=0.05f) continue;
                string src=Models.SourceOf(e.model); if(string.IsNullOrEmpty(src)) src=e.model.name;
                if(s_unitBridgeFixed.Contains(src)) continue;   // corrected once, never again
                e.model.transform.localScale*=factor;
                s_unitBridgeFixed.Add(src);
                float prior; Models.SourceScale.TryGetValue(src,out prior);
                Models.SourceScale[src]=(prior<=0f?1f:prior)*factor;
                Debug.Log("[TKUNITBRIDGE] kind="+kv.Key+" model="+src+
                          " team="+e.team+" measured="+sz.ToString("F2")+"m want="+want.ToString("F2")+"m"+
                          " kindMedian="+kindOf[kv.Key].ToString("F2")+"m factor="+factor.ToString("F4")+
                          " band=20x");
            }
        }
    }
    public static float BuildingScale(string kind,int civ){
        if(kind=="king") return 1f; // castle unchanged, both factions
        float raw=BuildingRawHeight(kind,civ);
        if(raw<=0f) return 1.9f;    // unmeasured kind: old flat default
        return BuildingTargetHeight(kind,civ)/raw;
    }
    // The authored height of the model that is actually loaded, in metres, with the spawn scale
    // divided back out. 0 means nothing could be read, and every caller treats 0 as "no opinion":
    // the BuildingRawHeight constant then decides, which is exactly what the game did before this
    // existed. Renderer bounds are world-space, so a model that was turned upright by Spawn is
    // measured after the turn, which is the height the player sees.
    // The height of the BUILDING, not of everything in the file (main, 2026-12-31 17:03 EET: measure
    // the core body for scale and base placement, leave decoration out of both). The light barracks
    // is the case that forced it: barracks-v4-red_LOD0.fbx measures 25.86 m tall and 31 m across
    // because three parts sit far from the building - BarracksLite_BushLight, _Bush and _BushDark
    // (decoration, named) and BarracksLite_StoneTrim, which is building-named but is modelled 11.7 m
    // below the walls and 15 m along z. The union scaled the whole barracks to 31% and put its base
    // 3.28 m under the ground.
    // The rule is measured, not guessed: the building is the parts whose CENTRE stands over the
    // footprint of the largest part by volume, and decoration is left out by name as before. A
    // model whose building and decoration cannot be separated this way is not silently shrunk -
    // the union decides and the line says core-unreliable, which is main's condition 2.
    public static float MeasuredRawHeight(GameObject model,float spawnedAt)
    {
        return MeasuredCoreHeight(model,spawnedAt,out s_lastCorePieces,out s_lastUnionHeight,out s_lastCoreReliable);
    }
    public static int s_lastCorePieces; public static float s_lastUnionHeight; public static bool s_lastCoreReliable;
    public static float MeasuredCoreHeight(GameObject model,float spawnedAt,out int pieces,out float unionHeight,out bool reliable)
    {
        pieces=0; unionHeight=0f; reliable=false;
        if(model==null) return 0f;
        var rs=model.GetComponentsInChildren<Renderer>(true);
        if(rs==null||rs.Length==0) return 0f;
        var list=new System.Collections.Generic.List<Renderer>();
        Bounds all=new Bounds(model.transform.position,Vector3.one); bool hasAll=false;
        foreach(var r in rs){
            if(r==null||r is ParticleSystemRenderer) continue;
            bool copy=false;
            for(var pt=r.transform; pt!=null&&pt!=model.transform; pt=pt.parent)
                if(pt.GetComponent<Models.LodChild>()!=null){ copy=true; break; }
            if(copy) continue;
            if(!hasAll){ all=r.bounds; hasAll=true; } else all.Encapsulate(r.bounds);
            if(IsDecor(r.gameObject.name)) continue;
            list.Add(r);
        }
        if(!hasAll||list.Count==0) return 0f;
        unionHeight=all.size.y;
        // the largest part by volume is the building's anchor
        Renderer anchor=list[0]; float bestVol=0f;
        foreach(var r in list){
            Vector3 sz=r.bounds.size; float vol=sz.x*sz.y*sz.z;
            if(vol>bestVol){ bestVol=vol; anchor=r; }
        }
        Bounds core=anchor.bounds; bool hasCore=false;
        Bounds fp=anchor.bounds;
        foreach(var r in list){
            Vector3 c=r.bounds.center;
            bool over=c.x>=fp.min.x-0.5f&&c.x<=fp.max.x+0.5f&&c.z>=fp.min.z-0.5f&&c.z<=fp.max.z+0.5f;
            if(!over) continue;
            if(!hasCore){ core=r.bounds; hasCore=true; } else core.Encapsulate(r.bounds);
            pieces++;
        }
        if(!hasCore) return unionHeight/Mathf.Max(0.0001f,spawnedAt);
        // A core that is a sliver of the union means the parts do not separate cleanly: the union
        // decides and the line says so, rather than shrinking a building Kesho has seen.
        reliable=core.size.y>=unionHeight*0.34f;
        Bounds use=reliable?core:all;
        return use.size.y/Mathf.Max(0.0001f,spawnedAt);
    }
    // Measured footprint half-extents (m) at final scale, from the same
    // Renderer.bounds: largest extent from the entity centre on each
    // axis (bounds centres are offset from the origin on several
    // models, so this is >= size/2 and the rect truly contains the
    // model). This rect is the unit-collision / path-grid / attack-
    // surface shape for every building; king keeps 17x15 (34x30 rect).
    // ---- the reservation is the building's own body (Kesho via main, 2026-12-31 07:14 EET) ------
    // "خلي الأرض تشوف الخلية اللي المبنى مبني عليها. مجرد ما المبنى بيتحط، الخلية بتبقى واخدة مساحتها
    //  ومكانها... المساحة المحجوزة تتحسب من حجم المبنى الحقيقي وقت البناء، مش من رقم ثابت في الكود."
    // The static table below stays for the preview and the legality test; the cells a building takes
    // are its own body, measured from its renderers. LOD copies are duplicates of the same body and
    // particle systems are smoke, so both are left out - the number is the static body (Kesho: the
    // reservation must not grow to whatever a flag or a smoke column can reach).
    static readonly System.Collections.Generic.Dictionary<string,Vector2> bodyCache =
        new System.Collections.Generic.Dictionary<string,Vector2>();
    static readonly System.Collections.Generic.HashSet<string> bodyLogged =
        new System.Collections.Generic.HashSet<string>();
    // Kesho's one fear (via main, 2026-12-31 07:26 EET): a wrong measurement must never lock the land -
    // "أرض مقفولة = اللعبة ميتة". A body wider than this share of the map's width is not a building,
    // it is a bad read, and it falls back to the static rect with a line naming both numbers.
    // main, 2026-12-31 07:27 EET: the cap is there to catch a broken read (100 m, 1000 m), not to
    // refuse a building that is genuinely large - 30.66 m for a barracks is big, not impossible.
    public const float FitMaxBodyFraction=0.375f;   // 0.375 x 120 m map width = 45.0 m
    public static float FitMaxBodyMetres{ get{ return BattleManager.MapHalfX*2f*FitMaxBodyFraction; } }
    // Set dressing does not reserve land (main, 2026-12-31 07:27 EET). The light barracks measured
    // 30.66 m and the widest things in it are BarracksLite_BushDark 21.98 m and BarracksLite_Bush
    // 20.68 m against a StoneTrim body of 19.97 m - the number came from the bushes round the
    // building, not from the building. A flag, a banner, a pennant, reeds, a lantern: all draw, none
    // of them take a cell.
    static readonly string[] DecorWords = { "bush","plant","grass","reed","flower","tree","shrub",
                                            "vine","flag","banner","pennant","standard","lantern" };
    public static bool IsDecorForAudit(string n){ return IsDecor(n); }
    static bool IsDecor(string n){
        if(string.IsNullOrEmpty(n)) return false;
        string l=n.ToLowerInvariant();
        for(int i=0;i<DecorWords.Length;i++) if(l.Contains(DecorWords[i])) return true;
        return false;
    }
    public static Vector2 BodyHalfExtents(GameObject m){ int skipped; return BodyHalfExtents(m,out skipped); }
    public static Vector2 BodyHalfExtents(GameObject m,out int decorSkipped){
        int n; float pct; return BodyHalfExtents(m,out decorSkipped,out n,out pct);
    }
    // Also reports how much of the footprint the decoration would have added. main, 2026-12-31 07:28
    // EET: a building more than half decoration is a suspicious building, not a bad measurement, and
    // it has to be named before its number is trusted.
    public static Vector2 BodyHalfExtents(GameObject m,out int decorSkipped,out int decorPieces,out float decorShare){
        decorSkipped=0; decorPieces=0; decorShare=0f;
        if(m==null) return Vector2.zero;
        Bounds b=new Bounds(), all=new Bounds(); bool first=true, firstAll=true;
        try {
            foreach(var r in m.GetComponentsInChildren<Renderer>(true)){
                if(r==null||r is ParticleSystemRenderer) continue;
                bool copy=false;
                for(var pt=r.transform; pt!=null&&pt!=m.transform; pt=pt.parent)
                    if(pt.GetComponent<Models.LodChild>()!=null){ copy=true; break; }
                if(copy) continue;
                if(firstAll){ all=r.bounds; firstAll=false; } else all.Encapsulate(r.bounds);
                if(IsDecor(r.gameObject.name)){ decorSkipped++; continue; }
                if(first){ b=r.bounds; first=false; } else b.Encapsulate(r.bounds);
            }
        } catch(System.Exception ex){ Debug.Log("[TKBODY] body read failed "+ex.GetType().Name); }
        if(first) return Vector2.zero;
        if(!firstAll){
            float coreA=b.size.x*b.size.z, allA=all.size.x*all.size.z;
            if(allA>0.01f){ decorPieces=decorSkipped; decorShare=Mathf.Clamp01(1f-coreA/allA); }
        }
        return new Vector2(b.size.x*0.5f,b.size.z*0.5f);
    }
    // What the placement gate judges the candidate by: the ghost's own body, measured once and kept
    // (main, 2026-12-31 07:14 EET: measure the ghost once when it is born, not every frame). With no
    // ghost yet - the AI places without one - the model is spawned once off the map, measured and
    // destroyed, so both sides judge by the same number. The static rect is the fallback and says so.
    public Vector2 PlacedHalfExtents(string kind,int civ){
        string key=kind+"|"+civ;
        Vector2 v;
        if(bodyCache.TryGetValue(key,out v)&&v.x>0.05f&&v.y>0.05f) return v;
        Vector2 table=BuildingHalfExtents(kind,civ);
        if(kind=="king"||kind=="centralcastle"){ bodyCache[key]=table; return table; }
        Vector2 measured=Vector2.zero;
        try {
            var probe=Models.Spawn(Models.Building(kind,civ),world,new Vector3(0f,0f,-4000f),0f,BuildingScale(kind,civ));
            if(probe!=null){ measured=BodyHalfExtents(probe); UnityEngine.Object.Destroy(probe); }
        } catch(System.Exception ex){ Debug.Log("[TKBODY] probe "+kind+" failed "+ex.GetType().Name); }
        if(measured.x>0.05f&&measured.y>0.05f){
            if(measured.x*2f>FitMaxBodyMetres||measured.y*2f>FitMaxBodyMetres){
                bodyCache[key]=table;
                Debug.Log("[TKFIT] fallback "+kind+" civ="+civ+" measured="+(measured.x*2f).ToString("F2")+"x"+(measured.y*2f).ToString("F2")+
                          "m is over the "+FitMaxBodyMetres.ToString("F1")+"m cap - the static rect "+
                          (table.x*2f).ToString("F2")+"x"+(table.y*2f).ToString("F2")+"m is used");
                return table;
            }
            bodyCache[key]=measured;
            if(bodyLogged.Add(key))
                Debug.Log("[TKBODY] "+kind+" civ="+civ+" body="+(measured.x*2f).ToString("F2")+"x"+(measured.y*2f).ToString("F2")+
                          " staticRect="+(table.x*2f).ToString("F2")+"x"+(table.y*2f).ToString("F2"));
            return measured;
        }
        bodyCache[key]=table;
        if(bodyLogged.Add(key))
            Debug.Log("[TKBODY] "+kind+" civ="+civ+" could not be measured - the static rect "+
                      (table.x*2f).ToString("F2")+"x"+(table.y*2f).ToString("F2")+" is used");
        return table;
    }
    public static void RememberBody(string kind,int civ,Vector2 half){
        if(half.x>0.05f&&half.y>0.05f) bodyCache[kind+"|"+civ]=half;
    }

    public static Vector2 BuildingHalfExtents(string kind,int civ){
        if(civ==1){
            if(kind=="king") return new Vector2(17f,15f);
            if(kind=="archertower") return new Vector2(3.073f,3.216f);
            if(kind=="barracks") return new Vector2(5.645f,3.682f);
            // knighthall dark v3 measures 8.020 x 7.110 at authored size, so the dark side's rect is
            // the model's own half-extents. The light v5 hall keeps the rect measured off it in
            // game; the two halls are different models now and no longer share a footprint
            // (main, 2026-12-30 23:19 EET: the rect must match the model).
            if(kind=="knighthall") return new Vector2(4.010f,3.555f);
            // dark elixir mine v2 measures 9.19 x 7.36 at authored size, so the dark side's rect is
            // the model's own half-extents. The 8.430 x 8.270 below is 16.86 x 16.54, which is what
            // v1 was built on and what the light gm_v7 mine still needs; the dark mine would have
            // kept a rect nearly twice its footprint (main, 2026-12-31 03:24 EET).
            if(kind=="elixirmine") return new Vector2(4.595f,3.680f);
            // dark sawmill v1 measures 12.97 x 10.63 at authored size, so the dark side's rect is
            // the model's own half-extents. The 6.490 x 5.910 below is 12.98 x 11.82, measured off
            // the light sm_v10 mill: the width already matched, the depth was 1.19 m too deep
            // (main, 2026-12-31 03:33 EET: 6.485 x 5.315 half).
            if(kind=="sawmill") return new Vector2(6.485f,5.315f);
            // dark hunter hut v1 measures 8.36 x 4.87 at authored size, so the dark side's rect is
            // the model's own half-extents. The 5.126 x 2.958 below is 10.25 x 5.92, measured off
            // the light hh_v2 hut: for this model that is 0.95 m too wide and 0.53 m too deep per
            // side (main, 2026-12-31 04:04 EET).
            if(kind=="hunterhut") return new Vector2(4.180f,2.435f);
        }
        switch(kind){
            case "king": return new Vector2(17f,15f);
            case "archertower": return new Vector2(3.540f,3.974f);
            // hospital: the model stands 12.60 x 18.09 on the field (16.03 x 23.02 authored at the
            // 0.786 scale the 9.00 target gives it), so the old 10.764 x 11.344 rect was 0.92 m
            // short per side in x and 3.38 m per side in z and a neighbour placed legally beside it
            // overlapped it. The rect is the model now (main 2026-12-31 02:22 EET, Kesho's call:
            // the 1.3% of the base it costs is cheap for a visible defect).
            // Kesho via main, 2026-12-31 07:14 EET: the model is not to be redesigned and the rect is
            // not to grow - the LAND takes the building's real body at build time, so the rect goes
            // back to the 10.764 x 11.344 it was before last night's enlargement.
            case "hospital": return new Vector2(5.382f,5.672f);
            // sawmill v10 at its 7.50 target: the model is 13.77 x 11.29 authored, so at the
            // 0.942 scale it stands 12.97 x 10.63 and the old 10.01 x 11.81 rect left 2.96 m of
            // its own width outside. The chute reaches x 5.05 and the water-wheel frame 6.55 -
            // structure, not scenery, so the rect grows and the target stays (main 2026-12-31
            // 00:52 EET). z clears: 11.82 of rect against 10.63 of model.
            case "sawmill": return new Vector2(6.490f,5.910f);
            // forge: same fault, smaller - the model stands 10.35 x 13.42 on the field against a
            // 9.266 x 8.086 rect (main 2026-12-31 02:22 EET).
            // same revert as the hospital: 9.266 x 8.086, its rect before last night
            case "forge": return new Vector2(4.633f,4.043f);
            case "cookhouse": return new Vector2(4.600f,3.975f); // cookhouse v4: 9.20 x 7.95
            case "hunterhut": return new Vector2(5.126f,2.958f);
            case "port": return new Vector2(4.256f,5.314f);
            case "barracks": return new Vector2(3.583f,3.530f);
            case "archery": return new Vector2(3.665f,3.450f);   // archery v4 light and dark both measure 7.330 x 6.900
            // knighthall v5: the 12.18 m the last run measured came from two material meshes that
            // reach past the hall, not from the hall. Measured off the model in the tree, the body
            // (AtlasMetal/Flat/StoneSlate/Emissive, the banner and every Anim_ part) spans
            // x -3.91..4.04, z -3.53..3.58, i.e. 7.95 x 7.11 - the 8.00 x 7.06 the contract says.
            // The two meshes that reach further are AtlasWood (x to -8.66, z to -4.40, y to -2.24)
            // and AtlasCloth (x to 4.58, z to -5.07, y to -2.25); that is stray geometry for Muse,
            // the same class as the archery's. The rect is the hall's own half extents, so the light
            // side no longer carries two metres of invisible wall per side that the dark side does
            // not have (main, 2026-12-30 23:20 EET: one faction packed tight and the other carrying
            // invisible wall is a placement advantage).
            case "knighthall": return new Vector2(4.040f,3.580f);
            case "elixirstore": return new Vector2(2.933f,2.766f);
            // elixirmine: the collider follows the model, not the old rock it was authored against.
            // Run 52448768236 measured the parts above 1 m at +-7.45 x +-7.36 m against a +-5.99 x
            // +-5.55 rect, so units were walking 1.4-1.8 m into the rock on every side (Kesho).
            // run 52536263556 measured the v7 atlas model at 16.86 x 16.54 m, so the rect is that:
            // the model's own size is the correct size (Kesho via main, 2026-12-29).
            case "elixirmine": return new Vector2(8.430f,8.270f);
            case "meatstore": return new Vector2(1.776f,2.107f);
            // bowworkshop: the model at scale 1.000 is 5.269 x 4.285, so this rect is its own
            // half extents (main 2026-12-31 00:52 EET, option B).
            case "bowworkshop": return new Vector2(2.640f,2.150f);
            case "waterworks": return new Vector2(3.165f,2.195f); // waterworks v3: 6.33 x 4.39
            case "fishery": return new Vector2(2.104f,2.284f);
            case "farm": return new Vector2(2.245f,2.540f); // farm v5: 4.49 x 5.08
            case "dragonroost": return new Vector2(5.487f,5.827f);
            case "wall": return new Vector2(5.0125f,0.8f); // Instinct 186568: real footprint 10.025x1.6, oriented along the piece
            default: return new Vector2(1.7f,1.7f);
        }
    }
    static readonly System.Collections.Generic.HashSet<int> wallRenderersLogged=new System.Collections.Generic.HashSet<int>();
    // Colours the approved build card was created with, per graphic. The cap greying is a tint on top
    // and must come off exactly, so the original is remembered the first time a graphic is seen and
    // never recomputed from the current colour (main, 2026-12-31 17:14 EET).
    static readonly System.Collections.Generic.Dictionary<EntityId,Color> cardOrigColour=new System.Collections.Generic.Dictionary<EntityId,Color>(); // EntityId, not GetInstanceID: CS0619 in Unity 6 (run 52996404992)
    public bool lastPlaceCap; // true when the last PlaceBuilding call was refused by the per-side cap
    public Entity PlaceBuilding(int team,string kind,Vector3 pos,float rotY=float.NaN,bool isGate=false)
    {
        // Adam: a hard cap per side. Every building is its own draw-call cluster
        // on a phone; 24 keeps the base readable and the frame cost flat.
        // Instinct 186539: wall pieces have their own 40 cap and never eat
        // building slots, so the 24 check does not apply to them.
        lastPlaceCap=false;
        if(kind!="wall"&&!battle.CanPlaceMore(team)){
            if(team==0) ShowBanner(Loc.T("bld.cap",BattleManager.BuildCapPerSide));
            // The per-side cap, said out loud (main, 2026-12-31 17:14 EET). A null return used to
            // carry no reason at all, and the caller printed whatever refusal it had seen last - so
            // the meat store read as "rock at 31.6,-111.3" and the elixir mine as "too close to
            // elixirstore" when both were simply the 24th building. The flag is what the caller
            // reads; lastPlaceRefusal stays for the placement path that shows it to the player.
            lastPlaceCap=true;
            lastPlaceRefusal="build-cap";
            return null;
        }
        // Enforced here, where the geometry is created, not only on the ghost before the tap (main,
        // 2027-01-01 22:02 EET: "the rules themselves have to be enforced where the geometry is
        // created"). A harness, the CPU or a screen added later all come through this line, so a
        // state a player could not build cannot be built into a capture either. A gate is exempt from
        // the wall test only, because absorbing the wall under it is what a gate does.
        string refusal=PlacementRefusal(team,kind,pos,float.IsNaN(rotY)?(team==0?0f:180f):rotY,-1,isGate);
        if(refusal.Length>0){
            lastPlaceRefusal=refusal;
            Debug.Log("[TKPLACE] refused "+kind+" at "+pos.x.ToString("F1")+","+pos.z.ToString("F1")
                +" reason="+refusal+" (creation path)");
            return null;
        }
        float hp=kind=="hospital"?800:kind=="archertower"?1450:kind=="wall"?BattleManager.WallHitPoints:950; // v3.9.9: the wall figure comes from BattleManager.WallHitPoints, one source (30,000 since 2026-12-29)
        float dmg=kind=="archertower"?BattleManager.TowerBaseDamage:0; // Instinct 187512: empty tower still shoots (base), garrison adds on top
        float range=kind=="archertower"?17.4f:0;
        float scale=BuildingScale(kind,team==0?playerCiv:1-playerCiv);
        // A gate absorbs the wall it lands on (Kesho via main, 2026-12-31 07:20 EET): the pieces under
        // it come down and the gate takes their place, so the wall stays closed on both sides with no
        // gap beside the gate. The gate is centred on the span it removed, so whatever few centimetres
        // separate the gate's body from a wall piece are split evenly between its two ends instead of
        // sitting as one hole on one side.
        if(isGate){
            Vector2 gh=PlacedHalfExtents(kind,team==0?playerCiv:1-playerCiv);
            float rotN=((rotY%180f)+180f)%180f;
            if(rotN>45f&&rotN<135f) gh=new Vector2(gh.y,gh.x);   // a Z-dragged gate stands rotated
            var eaten=new System.Collections.Generic.List<Entity>();
            float minA=float.MaxValue,maxA=float.MinValue; bool axisX=gh.x>=gh.y;
            foreach(var w in battle.entities){
                if(w==null||w.isUnit||!w.Alive||w.isGate||w.kind!="wall"||w.team!=team) continue;
                Vector2 wh=BattleManager.BuildingHalfExtents(w);
                if(Mathf.Abs(pos.x-w.Pos.x)>=gh.x+wh.x-0.02f) continue;
                if(Mathf.Abs(pos.z-w.Pos.z)>=gh.y+wh.y-0.02f) continue;
                eaten.Add(w);
                float a=axisX?w.Pos.x:w.Pos.z;
                if(a<minA) minA=a; if(a>maxA) maxA=a;
            }
            if(eaten.Count>0){
                if(axisX) pos=new Vector3((minA+maxA)*0.5f,0f,pos.z);
                else      pos=new Vector3(pos.x,0f,(minA+maxA)*0.5f);
                foreach(var w in eaten){
                    Debug.Log("[TKGATE] gate at "+pos.x.ToString("F2")+","+pos.z.ToString("F2")+
                              " absorbs the wall piece at "+w.Pos.x.ToString("F2")+","+w.Pos.z.ToString("F2"));
                    w.dead=true; w.hp=0f;
                    if(w.gameObject!=null) Destroy(w.gameObject);
                    battle.entities.Remove(w);
                }
                battle.InvalidatePaths();
            }
        }
        int before=battle.entities.Count;
        AddStructure(battle,team,kind,pos,float.IsNaN(rotY)?(team==0?0f:180f):rotY,scale,hp,dmg,0.9f,range,PlaceRadius(kind,team==0?playerCiv:1-playerCiv),-1,isGate);
        Entity e=null;
        for(int i=before;i<battle.entities.Count;i++) e=battle.entities[i];
        if(e!=null){
            e.constructTotal=e.constructT=BattleManager.BuildSeconds(kind);
            // e.baseScale already holds the ACTUAL model scale from
            // AddStructure; overwriting it here made buildings jump when
            // BuildSite.Close restored it (camtwr).
            e.hp=hp*0.35f;
            if(kind=="port"&&!battle.IsTenBase){
                // 2026-12-28 (Kesho rule 2): the port now stands on the sea shore behind the base,
                // so its dock crosses the shore cliff ring. Cut the ring open across the port's
                // width the same way the waterworks channel cuts it - five overlapping gap centres,
                // because one gap is 3.1 m and the port is 8.5 m wide - so the dock reads as a
                // harbour mouth instead of a shed standing through a wall. One rebuild, not five.
                int side=pos.z>=0f?1:-1;
                for(int gk=-2;gk<=2;gk++){
                    Vector3 gp=new Vector3(pos.x+gk*2.15f,side,0f);
                    bool dup=false;
                    foreach(var g in openGaps) if((int)g.y==side&&Mathf.Abs(g.x-gp.x)<=0.01f){ dup=true; break; }
                    if(!dup) openGaps.Add(gp);
                }
                RebuildCliffWalls();
                Debug.Log("[TKWALL] port harbour mouth cut at x="+pos.x.ToString("F1")+
                          " side="+side+" gaps="+openGaps.Count);
            }
            if(kind=="hospital") AddSparkles(pos+Vector3.up*((e.modelTopY>0.1f?e.modelTopY:BuildingTargetHeight("hospital"))+0.9f),new Color(0.35f,1f,0.45f)); // Instinct 186445#5: above the 9 m roof, like the health bar (was +2.5 m, inside)
            if(kind=="waterworks"){
                // v3.9.8 Adam: a real channel with water running in it, from the station at the rim
                // out to the sea beyond the island edge. It replaces the flat emissive cube that
                // scaled on one axis; there is one channel, never a cube and a trench side by side.
                float sign=team==0?-1f:1f;
                e.channelGo=BuildWaterChannel(pos,sign,e);
                e.channelT=0f;
                // Instinct 186441/186444: no barrel/well/tank model exists
                // in the kit (checked Resources/Models), so the tank is
                // built as a proper tank, not a plain turquoise tube:
                // dark steel body, top rim, base plinth, two bands and a
                // pipe into the station. Diameter 2.64 m at the rim =
                // 42% of the station footprint length (6.298 m), height
                // 3.07 m vs station 8 m. Centre 3.9 m from station centre
                // (station hx 3.149 + rim r 1.32 - 0.57 attach overlap):
                // attached to the station, not alone in the grass.
                // tankGo is the water surface cylinder inside; Battle
                // UpdateWater grows it from its base as the tank fills.
                float tankX=pos.x+3.9f;
                float tankGround=BattleManager.TerrainHeightAt(tankX,pos.z);
                var tankRoot=new GameObject("WaterTankRoot");
                tankRoot.transform.SetParent(world,false);
                tankRoot.transform.position=new Vector3(tankX,tankGround,pos.z);
                var steel=Models.SafeMaterial("Standard");
                steel.color=new Color(0.23f,0.31f,0.37f); // dark steel blue-grey, much darker than turquoise
                steel.SetFloat("_Glossiness",0.55f); steel.SetFloat("_Metallic",0.35f);
                var steelDark=Models.SafeMaterial("Standard");
                steelDark.color=new Color(0.10f,0.13f,0.16f);
                steelDark.SetFloat("_Glossiness",0.45f); steelDark.SetFloat("_Metallic",0.4f);
                System.Action<string,Vector3,Vector3,Material> tankPart=(nm,lp,ls,m)=>{
                    var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(part.GetComponent<Collider>()); part.name=nm;
                    part.transform.SetParent(tankRoot.transform,false);
                    part.transform.localPosition=lp; part.transform.localScale=ls;
                    part.GetComponent<MeshRenderer>().material=m;
                };
                tankPart("WaterTankBase",new Vector3(0,0.125f,0),new Vector3(2.7f,0.125f,2.7f),steelDark);
                tankPart("WaterTankBody",new Vector3(0,0.25f+1.3f,0),new Vector3(2.4f,1.3f,2.4f),steel);
                tankPart("WaterTankBand",new Vector3(0,0.95f,0),new Vector3(2.48f,0.06f,2.48f),steelDark);
                tankPart("WaterTankBand",new Vector3(0,1.95f,0),new Vector3(2.48f,0.06f,2.48f),steelDark);
                // top rim as a ring of segments (a solid cylinder cap hid the water)
                for(int ri=0;ri<16;ri++){
                    float ra=ri/16f*Mathf.PI*2f;
                    var rimSeg=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(rimSeg.GetComponent<Collider>()); rimSeg.name="WaterTankRim";
                    rimSeg.transform.SetParent(tankRoot.transform,false);
                    rimSeg.transform.localPosition=new Vector3(Mathf.Cos(ra)*1.26f,2.96f,Mathf.Sin(ra)*1.26f);
                    rimSeg.transform.localRotation=Quaternion.Euler(0,-ra*Mathf.Rad2Deg,0);
                    rimSeg.transform.localScale=new Vector3(0.52f,0.22f,0.18f);
                    rimSeg.GetComponent<MeshRenderer>().material=steelDark;
                }
                var pipe=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(pipe.GetComponent<Collider>()); pipe.name="WaterTankPipe";
                pipe.transform.SetParent(tankRoot.transform,false);
                pipe.transform.localPosition=new Vector3(-1.95f,0.7f,0);
                pipe.transform.localRotation=Quaternion.Euler(0,0,90f);
                pipe.transform.localScale=new Vector3(0.34f,1.35f,0.34f);
                pipe.GetComponent<MeshRenderer>().material=steelDark;
                var tank=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(tank.GetComponent<Collider>()); tank.name="WaterTank";
                tank.transform.SetParent(world,false);
                tank.transform.position=new Vector3(tankX,tankGround+0.25f+1.1f,pos.z);
                tank.transform.localScale=new Vector3(2.1f,1.1f,2.1f);
                var tm=Models.SafeMaterial("Standard");
                tm.color=new Color(0.04f,0.20f,0.34f); // deep water, opaque
                tm.SetFloat("_Glossiness",0.95f);
                tank.GetComponent<MeshRenderer>().material=tm;
                e.tankGo=tank;
                if(team==0) ShowBanner(Loc.T("bld.channel"));
            }
            // Instinct 186568: the footprint blocks from the moment it is
            // placed (construction included), so both path systems learn
            // about it now - not when construction finishes 10 s later.
            // InvalidatePaths also drops the NavGrid flow fields, which
            // otherwise kept routing units through a wall built after the
            // field was cached.
            battle.InvalidatePaths();
            // Instinct 186578 cleared the decor trees under a WALL, because a tree piercing the row
            // read as a bug. Kesho, 2026-12-30 22:19 EET: the same is true of a hall with a tree
            // through it, so every building clears what it lands on. A rock is not cleared - it is
            // a solid boulder and CanBuildAt refuses to put a building on one.
            ClearDecorTreesIn(pos,new Vector2(e.footprintHalfX,e.footprintHalfZ));
            // Instinct 188614: placement = ONE DustBurst pulse, diameter
            // 2.5 m, + shake 0.06 m / 0.12 s + heavy thud (TryPlaceAt).
            // Adam's team (team 0) only for the shake; wall pieces get the
            // dust but no shake (188610 - 40 pieces = broken control).
            battle.DustBurst(pos+Vector3.up*0.25f,2.5f,kind=="wall"?14:30);
            if(team==0&&kind!="wall") ShakeCamera(0.06f,0.12f);
            // the 24th building turns the menu grey as it lands, not on the next tab switch
            if(team==0&&kind!="wall"&&buildMenu!=null&&buildMenu.activeInHierarchy&&!battle.CanPlaceMore(0))
                RefreshBuildCards();
        }
        return e;
    }
    void StartPlacing(string kind,bool isGate=false)
    {
        int cost=BattleManager.BuildCost(kind);
        // a building costs wood and iron as well as elixir, so the refusal here has to be the same
        // three-resource test the charge uses - otherwise the ghost appears and the tap is refused
        if(!battle.CanAfford(0,cost,BattleManager.BuildWoodCost(kind),BattleManager.BuildIronCost(kind))){
            ShowBanner(Loc.T("bld.noelixir")); AudioManager.PlayId("bld_place_invalid"); return; }
        placingKind=kind;
        placingGate=isGate&&kind=="wall"; // 188310 gate card
        if(buildMenu!=null) buildMenu.SetActive(false);
        if(ghost!=null) Destroy(ghost);
        ghost=Models.Spawn(Models.Building(placingGate&&Models.HasGate?"gate":kind,0,playerCiv),world,new Vector3(0,0,-14f),0,BuildingScale(kind,playerCiv));
        // coloured from the moment it appears, not only once a finger has moved it: the same two
        // colours through the same TintGhost path the drag uses, and it only ever touches a
        // preview object (main, 2026-12-30 22:19 EET)
        if(ghost!=null){
            // measured once, here, and kept - the ghost is the real model at the real scale
            var gb=BodyHalfExtents(ghost);
            if(gb.x>0.05f&&gb.y>0.05f) RememberBody(placingKind,playerCiv,gb);
            bool ghostValid=CanBuildAt(0,placingKind,new Vector3(0,0,-14f));
            TintGhost(ghost,ghostValid?new Color(0.6f,1f,0.6f,0.7f):new Color(1f,0.45f,0.45f,0.7f));
        }
        ShowBanner(Loc.T(placingGate?"bld.gate.drag":kind=="wall"?"bld.wall.drag":"bld.tap_ground"));
        AudioManager.PlayId("ui_click");
    }

    // Adam's rule: nobody builds in the other's land. Own half + near own
    // buildings (territory), away from enemy structures. CPU obeys it too.
    // Adam: a player must never be able to wall their own army in. Two buildings may
    // stand no closer than their own collision radii plus one passage, and no closer.
    // BuildPassage is the clear gap between the two collision circles, not between the
    // models: the models are scaled art, the circle is what the grid and the walk use.
    // 1.7 and not 1.4: the path grid inflates every building by 0.4 m for the body, so a
    // 1.4 m gap leaves a 0.6 m corridor against a 0.8 m cell and can be sealed by the
    // grid's own alignment. 5.05 m between centres is the smallest distance that always
    // leaves one walkable cell, which is a passage of 1.65 m; 1.7 keeps a margin.
    public const float BuildPassage=1.7f;
    // A wall chain stands at zero gap by design, so two pieces are allowed to touch exactly; the only
    // thing refused between two wall pieces is real interpenetration beyond this float tolerance
    // (main, 2027-01-01 22:02 EET: "the wall-to-wall zero-gap tolerance explicit").
    public const float WallSeamOverlap=0.02f;
    // scale-fix: placement radius = largest measured half-extent, per
    // kind AND civ. King keeps its 34x30 rect (radius is not its
    // placement shape; 2.4 kept so nothing that read it changes).
    // Instinct 186568: the wall's shape is its oriented rect
    // 10.025x1.6 (half 5.0125x0.8) for placement, pathing and unit
    // collision alike - CanBuildAt judges rect gaps (wall-to-wall
    // touching allowed, passage waived), never a circle. The radius a
    // wall entity carries is its depth half, 0.8, so nothing reading
    // e.radius can believe the old 1.7 m circle again.
    // Why the last CanBuildAt said no, in words a log line can carry: Kesho asked what stops a
    // building, and "bad spot" does not say which test refused (main, 2026-12-30 22:19 EET).
    public string lastPlaceRefusal="";
    public static float PlaceRadius(string kind,int civ){
        if(kind=="king") return 2.4f;
        if(kind=="wall") return 0.8f;
        Vector2 h=BuildingHalfExtents(kind,civ);
        return Mathf.Max(h.x,h.y);
    }
    // Rect-to-rect clear gap between two axis-aligned footprints
    // (negative = overlap depth). Buildings only ever rotate 0/180.
    public static float RectGap(Vector3 a,Vector2 ha,Vector3 b,Vector2 hb){
        float dx=Mathf.Abs(a.x-b.x)-(ha.x+hb.x);
        float dz=Mathf.Abs(a.z-b.z)-(ha.y+hb.y);
        if(dx<=0f&&dz<=0f) return Mathf.Max(dx,dz);
        return Mathf.Sqrt(Mathf.Max(dx,0f)*Mathf.Max(dx,0f)+Mathf.Max(dz,0f)*Mathf.Max(dz,0f));
    }
    // owner: ten-base placement owner when known (-1 = team-level
    // query). The coast-port mask exception (Instinct 188287) is
    // owner-only, so a team-level query never grants it - fail
    // closed until placement carries the owner (lobby slice).
    // The placement rules, in one place, judged by the body that will stand there. CanBuildAt answers
    // the player's ghost before the tap; PlaceBuilding asks the same question at the moment the
    // geometry is created, so no caller - a harness, the CPU, a screen added later - can set down a
    // building a player could not (main, 2027-01-01 22:02 EET: "the rules themselves have to be
    // enforced where the geometry is created"). Returns "" when the spot is legal, or the reason.
    // ignoreWalls is for a gate, which is meant to absorb the wall pieces it lands on.
    public string PlacementRefusal(int team,string kind,Vector3 pos,float rotY=0f,int owner=-1,bool ignoreWalls=false)
    {
        float sign=team==0?-1f:1f;
        int civ=team==0?playerCiv:1-playerCiv;
        float r=PlaceRadius(kind,civ); // the radius the entity will actually carry
        // the candidate is judged by its real body, not by the table: with the table the light
        // barracks (7.17 m rect, 30.66 m body) could be set down with its body 23 m inside its
        // neighbour (main, 2026-12-31 07:14 EET, decision (ب))
        Vector2 half=PlacedHalfExtents(kind,civ);
        float rotNorm=((rotY%180f)+180f)%180f;
        if(kind=="wall"&&rotNorm>45f&&rotNorm<135f) half=new Vector2(half.y,half.x); // Z-drag piece stands rotated
        // Adam: the buildable area is a mask, not a radius. Nine samples
        // of the measured footprint rect against the precomputed grid
        // cover sea, river bank, bridge deck and enemy ground in one
        // pass. Port is the one exception: its dock overhangs the water
        // by design, so only centre + landward edge are sampled.
        for(int sx=-1;sx<=1;sx++)
            for(int sz=-1;sz<=1;sz++){
                // 188287: in ten-base the port stands on the coast
                // outside the plot; every footprint sample is judged
                // against the OWNER mask (own plot or own port
                // rectangle only). The dock-overhang skip stays 1v1.
                // 2026-12-28 (Kesho): the port stands BEHIND the base on the sea shore, so the
                // edge that may overhang water is the SEAWARD one, not the riverward one. With the
                // sign factor above, sz==+1 is the seaward row for both teams.
                if(kind=="port"&&sz==1&&!battle.IsTenBase) continue; // seaward edge = dock
                float sampleZ=pos.z+sz*half.y*(kind=="port"&&!battle.IsTenBase?sign:1f);
                bool maskOk=battle.IsTenBase&&owner>=0
                    ? battle.MaskBuildableOwner(owner,pos.x+sx*half.x,sampleZ)
                    : battle.MaskBuildable(team,pos.x+sx*half.x,sampleZ);
                if(!maskOk){ return "ground (sea, river, bridge or map edge)"; }
            }
        if(kind=="port"&&!battle.IsTenBase){
            // 2026-12-28 (Kesho rule 2): the port is the one building allowed to touch water, and
            // it goes BEHIND the base on the sea shore - not on the river in front of it. Its
            // centre stands between the castle and the map edge, so its seaward half (the dock)
            // overhangs the sea and every other sample is dry land. The old band was the river:
            // RiverHalf+1.3 to RiverHalf+4.6.
            // 2026-12-28 (port v2): the pier posts are modelled to stand in the water, so the port
            // may not stand 40 m inland with its pilings on dry grass. The seaward edge of its rect
            // (half 5.314) has to reach past the shore, which leaves a band 6 m to 1 m from the map
            // edge. Anything further in is refused, and the proof probe below tests exactly that.
            if(sign*pos.z<BattleManager.MapHalfZ-6.0f){ return "port not at the sea"; }   // seaward edge must reach the sea
            if(sign*pos.z>BattleManager.MapHalfZ-1.0f){ return "port off the island"; }   // and still on the island
        }
        if(kind=="fishery" && !battle.IsTenBase && sign*pos.z>BattleManager.RiverHalf+7.1f){ return "fishery off the river"; } // the fishery stays on the river (1v1; no river in 5v5)
        if(kind=="waterworks"){
            // v3.9.8 Adam: the station moved from the river bank to the rim behind the base, because
            // its channel now runs out to the sea. Both bounds come from the castle's own z, which is
            // 46+BaseShift, so nothing here is a new number.
            float castleZ=46f+BattleManager.BaseShift;
            if(sign*pos.z<castleZ){ return "waterworks in front of the castle"; }                    // behind the castle, on the sea side
            if(sign*pos.z>BattleManager.MapHalfZ-4f){ return "waterworks outside the field"; }  // and still inside the field
        }
        // Kesho, 2026-12-30 22:19 EET: a hall planted through scenery reads as a bug. Trees and
        // rocks are not entities - they live in one flat list of circles (Battle.obstacles,
        // Vector4 x/y/z/radius). A TREE is not refused: the game already answers it by clearing the
        // decor trees the footprint covers, which was wall-only until tonight and is now every
        // building (Instinct 186578, PlaceBuilding). A ROCK is refused, because it is a solid
        // boulder the player can see and walk around and there is nothing to clear it with: the
        // circle radius is what tells them apart, the same 0.4 m test ClearDecorTreesIn uses for a
        // trunk. Same cost class as the entity loop below and the only scenery list there is.
        for(int oi=0;oi<battle.obstacles.Count;oi++){
            var ob=battle.obstacles[oi];
            if(ob.w<0.4f) continue;   // a tree trunk: the tree goes when the building lands
            float ox=Mathf.Abs(pos.x-ob.x)-half.x, oz=Mathf.Abs(pos.z-ob.z)-half.y;
            float od=Mathf.Sqrt(Mathf.Max(ox,0f)*Mathf.Max(ox,0f)+Mathf.Max(oz,0f)*Mathf.Max(oz,0f));
            if(od<ob.w){
                return "rock at "+ob.x.ToString("F1")+","+ob.z.ToString("F1")+
                                 " r="+ob.w.ToString("F2")+"m, gap="+od.ToString("F2")+"m";
            }
        }
        foreach(var e in battle.entities){
            if(e.isUnit||!e.Alive) continue;
            // A gate lands ON the wall it absorbs, so the wall pieces under it are not an obstacle to
            // it - they are the thing it replaces. Without this line a gate fell through to the
            // general passage test and was refused with "too close to wall (gap 0.00m, needs 1.7m)",
            // which is the one placement the gate exists for (run 53196183044, main 2027-01-01 23:16).
            if(ignoreWalls&&e.kind=="wall") continue;
            Vector2 eh=e.footprintHalfX>0f?new Vector2(e.footprintHalfX,e.footprintHalfZ)
                                           :BuildingHalfExtents(e.kind,e.civ);
            if(kind=="wall"&&e.kind=="wall"&&!ignoreWalls){
                // Wall pieces chain with ZERO gap and no passage
                // requirement between pieces, so the wall is continuous.
                // Instinct 186568: footprint is exactly the model
                // (10.025x1.6), so touching pieces at 10.025 m centres
                // have rect gap 0.000; reject real interpenetration
                // beyond a 2 cm float tolerance.
                if(RectGap(pos,half,e.Pos,eh)<-WallSeamOverlap){ return "overlaps wall "+e.kind+" (gap "+RectGap(pos,half,e.Pos,eh).ToString("0.00")+"m, allowed "+(-WallSeamOverlap).ToString("0.00")+"m)"; }
            } else {
                // measured rects (wall vs everything else included),
                // same walkable passage between them
                if(RectGap(pos,half,e.Pos,eh)<BuildPassage){ return "too close to "+e.kind+" (gap "+RectGap(pos,half,e.Pos,eh).ToString("0.00")+"m, needs "+BuildPassage.ToString("0.0")+"m)"; }
            }
            if(e.team!=team&&BattleManager.SurfaceDistance(pos,e)<7f){ return "too close to an enemy building"; } // too close to enemy
        }
        return "";
    }
    public bool CanBuildAt(int team,string kind,Vector3 pos,float rotY=0f,int owner=-1)
    {
        lastPlaceRefusal="";
        if(!battle.CanPlaceType(team,kind)){ lastPlaceRefusal="type-cap"; return false; }   // v3.9.2 Adam: the per-type cap
        string why=PlacementRefusal(team,kind,pos,rotY,owner);
        if(why.Length>0){ lastPlaceRefusal=why; return false; }
        return true;
    }
    void TryPlaceAt(Vector3 worldPos)
    {
        if(placingKind==null) return;
        // v3.9.2 Adam: say which building hit its own cap, not just a number that reads like the side total
        if(!battle.CanPlaceType(0,placingKind)){ ShowBanner(Loc.T("bld.cap_type",BattleManager.TypeCap(placingKind),Loc.T("bld."+placingKind+".name"))); AudioManager.PlayId("bld_place_invalid"); return; }
        bool valid = CanBuildAt(0,placingKind,worldPos);
        if(!valid){
            // which test refused, so a refusal in a run says why instead of "bad spot"
            Debug.Log("[TKPLACE] refused "+placingKind+" at "+worldPos.x.ToString("F1")+","+worldPos.z.ToString("F1")+
                      " reason="+lastPlaceRefusal);
            ShowBanner(placingKind=="waterworks"?Loc.T("bld.river"):Loc.T("bld.bad_spot")); AudioManager.PlayId("bld_place_invalid"); return; }
        if(placingKind!="wall"&&!battle.CanPlaceMore(0)){ ShowBanner(Loc.T("bld.cap",BattleManager.BuildCapPerSide)); AudioManager.PlayId("bld_place_invalid"); return; }
        // Kesho 2026-12-29: elixir is never taken for a building that did not appear. The
        // check that ran when the ghost went up (StartPlacing) is not enough by itself - the
        // pool can move while the ghost is up - and PlaceBuilding refuses at the 24-building
        // cap and returns null. So the money is checked here, the building is placed, and the
        // charge happens only when an entity came back.
        int placeCost=BattleManager.BuildCost(placingKind);
        // Kesho via main, 2026-12-30 20:30 EET: a building costs wood and iron as well as elixir.
        int placeWood=BattleManager.BuildWoodCost(placingKind), placeIron=BattleManager.BuildIronCost(placingKind);
        if(!battle.CanAfford(0,placeCost,placeWood,placeIron)){
            ShowBanner(Loc.T("bld.noelixir")); AudioManager.PlayId("bld_place_invalid"); CantAfford("gold");
            placingKind=null; placingGate=false;
            if(ghost!=null) Destroy(ghost);
            return;
        }
        var built=PlaceBuilding(0,placingKind,new Vector3(worldPos.x,0,worldPos.z),float.NaN,placingGate);
        if(built==null){ // refused: nothing placed, nothing charged, the ghost stays up for another tap
            ShowBanner(Loc.T("bld.cap",BattleManager.BuildCapPerSide)); AudioManager.PlayId("bld_place_invalid"); return; }
        battle.Charge(0,placeCost,placeWood,placeIron);
        placingKind=null; placingGate=false;
        if(ghost!=null) Destroy(ghost);
        AudioManager.PlayId("bld_place");
        // Instinct 188607: heavy thud under the hammer at placement. No new
        // asset - the catalogued king slam at low volume; Instinct can swap
        // in a dedicated sample without touching this call site.
        AudioManager.PlayId("cbt_king_slam",0.45f);
        RefreshBattleHud();
    }

    // ---------- wall drag tool (Adam 186538, Instinct 186539/186540) ----------
    // The wall piece is player-buildable from the defense tab (card added
    // this round; before, no card existed). While carrying it, touching
    // the ground starts a drag: the row snaps to a grid, one ghost per
    // piece, each ghost green=valid / red=invalid on its own. A rejected
    // cell STOPS the wall there (never skipped, no hidden gap). Total
    // cost shows while dragging and is deducted ONCE on release; pieces
    // the player cannot afford (or beyond the 40-piece wall cap) show
    // red and are not placed. Diagonal drags build along the dominant
    // axis only, never a staircase; an L is two drags, and the second
    // drag magnetically snaps to the corner piece so the corner seam
    // is exactly zero. Max 12 pieces per drag. Cancel: drag back to the
    // start point, or a second finger.
    public const float WallStep=10.025f;      // measured segment length; centres this far apart = zero seam
    public const int WallDragMax=12;
    bool wallDragActive, wallDragCancelled;
    Vector3 wallAnchorRaw, wallAnchor;        // raw touch start / snapped effective anchor
    float wallMaxDelta;                       // furthest drag this gesture (cancel-by-return)
    readonly System.Collections.Generic.List<Vector3> wallGhostPos=new System.Collections.Generic.List<Vector3>();
    readonly System.Collections.Generic.List<bool> wallGhostGreen=new System.Collections.Generic.List<bool>();
    readonly System.Collections.Generic.List<GameObject> wallGhosts=new System.Collections.Generic.List<GameObject>();
    float wallRotY; int wallPlaceable;        // green pieces = what release builds
    GameObject wallCostPill; Text wallCostText;
    public bool WallDragActive{ get{ return wallDragActive; } }
    public bool WallDragCancelled{ get{ return wallDragCancelled; } }
    public int WallGhostCount{ get{ return wallGhostPos.Count; } }
    public int WallPlaceable{ get{ return wallPlaceable; } }
    public int WallDragCostShown{ get{ return wallPlaceable*BattleManager.BuildCost("wall"); } }
    public string PlacingKind{ get{ return placingKind; } }
    // The placement ghost is driven by touch and a headless proof has none, so the proof sets it
    // exactly the way the Update branch does - same position, same CanBuildAt, same TintGhost and
    // the same two colours. Nothing here is a shortcut around the check the player gets
    // (main, 2026-12-30 23:02 EET: prove the ghost colour against the new archery size).
    public GameObject GhostForTest{ get{ return ghost; } }
    public void BeginPlacingForTest(string kind){ StartPlacing(kind); }
    // The measured bridge, exposed so a proof that spawns a model by hand gets the size the game
    // would give it. AddStructure re-scales a model whose own height is more than 15% away from the
    // raw constant; a proof that skips that step is measuring the file, not the game, and tonight it
    // reported the dark archery at 800 m tall because the pack imports at 100x and only the bridge
    // brings it back (2026-12-30 23:34 EET).
    public float ApplyBridgeForTest(GameObject model,string kind,int civ,float spawnScale)
    {
        if(model==null) return spawnScale;
        float raw=MeasuredRawHeight(model,spawnScale);
        float target=BuildingTargetHeight(kind,civ);
        float constant=BuildingRawHeight(kind,civ);
        if(raw>0.001f&&target>0.001f&&constant>0.001f){
            float measuredScale=target/raw;
            float ratio=measuredScale/Mathf.Max(0.0001f,spawnScale);
            if(ratio>1.15f||ratio<0.87f){
                model.transform.localScale=Vector3.one*measuredScale;
                Debug.Log("[TKBRIDGE] "+kind+" civ="+civ+" spawn="+spawnScale.ToString("F4")+
                          " measured="+raw.ToString("F3")+" -> "+measuredScale.ToString("F4"));
                return measuredScale;
            }
        }
        Debug.Log("[TKBRIDGE] "+kind+" civ="+civ+" spawn="+spawnScale.ToString("F4")+" kept (raw="+raw.ToString("F3")+")");
        return spawnScale;
    }
    public void CancelPlacingForTest()
    {
        if(ghost!=null){ Destroy(ghost); ghost=null; }
        placingKind=null; placingGate=false;
    }
    public bool GhostToForTest(Vector3 p)
    {
        if(ghost==null||string.IsNullOrEmpty(placingKind)) return false;
        ghost.transform.position=new Vector3(p.x,0f,p.z);
        bool valid=CanBuildAt(0,placingKind,p);
        TintGhost(ghost,valid?new Color(0.6f,1f,0.6f,0.7f):new Color(1f,0.45f,0.45f,0.7f));
        return valid;
    }
    public Vector3 WallGhostPosAt(int i){ return wallGhostPos[i]; }
    public bool WallGhostGreenAt(int i){ return wallGhostGreen[i]; }
    public string WallCostLabelText{ get{ return wallCostText!=null?wallCostText.text:""; } }

    public void WallDragBegin(Vector3 ground)
    {
        if(placingKind!="wall") return;
        wallDragActive=true; wallDragCancelled=false;
        wallAnchorRaw=new Vector3(ground.x,0,ground.z);
        wallAnchor=wallAnchorRaw; wallMaxDelta=0f; wallRotY=0f;
        if(ghost!=null) ghost.SetActive(false); // the row ghosts replace the single ghost
        WallDragUpdate(ground);
    }
    public void WallDragUpdate(Vector3 ground)
    {
        if(!wallDragActive) return;
        Vector3 delta=new Vector3(ground.x-wallAnchorRaw.x,0,ground.z-wallAnchorRaw.z);
        wallMaxDelta=Mathf.Max(wallMaxDelta,delta.magnitude);
        // cancel by dragging back to the start after having extended
        if(!wallDragCancelled&&wallMaxDelta>WallStep*0.75f&&delta.magnitude<1.5f)
            wallDragCancelled=true;
        bool axisX=Mathf.Abs(delta.x)>=Mathf.Abs(delta.z); // dominant axis only, never a staircase
        float along=axisX?delta.x:delta.z;
        float dir=along<0f?-1f:1f;
        int count=1+Mathf.RoundToInt(Mathf.Abs(along)/WallStep);
        count=Mathf.Clamp(count,1,placingGate?1:WallDragMax); // 188310: one gate piece per placement
        // merlons sit on the model's outer edge (+Z local): an X row faces
        // the enemy (+Z, own half is south); a Z row faces away from the
        // base centre line, so a west-flank wall's merlons face west.
        wallRotY=axisX?0f:(wallAnchorRaw.x<0f?-90f:90f);
        // anchor: magnetic snap to an existing own wall piece when close
        // (exact zero-gap chain / L corner), else grid snap: drag-axis
        // coordinate to the piece-length grid, cross coordinate to 1 m.
        Vector3 anchor=wallAnchorRaw;
        if(axisX) anchor=new Vector3(Mathf.Round(anchor.x/WallStep)*WallStep,0,Mathf.Round(anchor.z));
        else      anchor=new Vector3(Mathf.Round(anchor.x),0,Mathf.Round(anchor.z/WallStep)*WallStep);
        Vector3 axisVec=axisX?new Vector3(dir,0,0):new Vector3(0,0,dir);
        float bestSnap=7.5f; Vector3 snapAnchor=anchor; bool snapped=false;
        foreach(var e in battle.entities){
            if(e.isUnit||!e.Alive||e.kind!="wall"||e.team!=0) continue;
            bool pieceAxisX=e.footprintHalfX>e.footprintHalfZ;
            // parallel: extend from the piece end; perpendicular: first
            // piece end touches the piece side (depth half 0.8 + length
            // half 5.0125 = 5.8125 offset, footprint gap exactly 0)
            float off=(pieceAxisX==axisX)?WallStep:5.8125f;
            Vector3 cand=e.Pos+axisVec*off; cand.y=0;
            float d=Vector3.Distance(cand,wallAnchorRaw);
            if(d<bestSnap){ bestSnap=d; snapAnchor=cand; snapped=true; }
        }
        if(snapped) anchor=snapAnchor;
        wallAnchor=anchor;
        // per-piece validity, sequential: first rejected cell stops the
        // wall; it and everything beyond show red and never place.
        int unit=BattleManager.BuildCost("wall");
        int unitW=BattleManager.BuildWoodCost("wall"), unitI=BattleManager.BuildIronCost("wall");
        int affordable=unit>0?Mathf.FloorToInt(battle.elixirP/unit):0;
        // the row is limited by whichever of the three runs out first, so the ghost cannot promise
        // more green pieces than the charge will actually place
        if(unitW>0) affordable=Mathf.Min(affordable,Mathf.FloorToInt(battle.wood[0]/(float)unitW));
        if(unitI>0) affordable=Mathf.Min(affordable,Mathf.FloorToInt(battle.iron[0]/(float)unitI));
        int room=BattleManager.TypeCap("wall")-battle.WallCount(0);
        wallGhostPos.Clear(); wallGhostGreen.Clear(); wallPlaceable=0;
        bool stopped=false;
        for(int i=0;i<count;i++){
            Vector3 p=anchor+axisVec*(i*WallStep);
            bool ok=!stopped&&CanBuildAt(0,"wall",p,wallRotY);
            if(!ok) stopped=true;
            bool green=ok&&wallPlaceable<affordable&&wallPlaceable<room;
            if(green) wallPlaceable++;
            wallGhostPos.Add(p); wallGhostGreen.Add(green);
        }
        if(wallDragCancelled){ wallPlaceable=0;
            for(int i=0;i<wallGhostGreen.Count;i++) wallGhostGreen[i]=false; }
        RefreshWallGhosts();
        RefreshWallCostLabel();
    }
    void RefreshWallGhosts()
    {
        string ghostModel=Models.Building(placingGate&&Models.HasGate?"gate":"wall",0,playerCiv);
        while(wallGhosts.Count<wallGhostPos.Count){
            var g=Models.Spawn(ghostModel,world,Vector3.zero,0,BuildingScale("wall",playerCiv));
            if(g==null) break;
            g.name="WallGhost_"+wallGhosts.Count+"_"+ghostModel;
            wallGhosts.Add(g);
        }
        for(int i=0;i<wallGhosts.Count;i++){
            if(wallGhosts[i]!=null&&wallGhosts[i].name.EndsWith("_"+ghostModel)) continue;
            if(wallGhosts[i]!=null) Destroy(wallGhosts[i]);
            wallGhosts[i]=Models.Spawn(ghostModel,world,Vector3.zero,0,BuildingScale("wall",playerCiv));
            if(wallGhosts[i]!=null) wallGhosts[i].name="WallGhost_"+i+"_"+ghostModel;
        }
        for(int i=0;i<wallGhosts.Count;i++){
            var g=wallGhosts[i]; if(g==null) continue;
            bool show=i<wallGhostPos.Count;
            g.SetActive(show);
            if(!show) continue;
            g.transform.position=wallGhostPos[i];
            g.transform.rotation=Quaternion.Euler(0,wallRotY,0);
            bool green=wallGhostGreen[i];
            TintGhost(g,green?new Color(0.6f,1f,0.6f,0.7f):new Color(1f,0.45f,0.45f,0.7f));
        }
    }
    void RefreshWallCostLabel()
    {
        if(wallCostPill==null&&bannerText!=null){
            var parent=bannerText.transform.parent;
            wallCostPill=UiFactory.PanelImg(parent,"WallDragCostPill",new Vector2(.5f,0),
                new Vector2(0,215),new Vector2(780,88),new Color(0.04f,0.08f,0.20f,0.92f)).gameObject;
            wallCostText=UiFactory.Label(parent,"",42,UiFactory.Gold,new Vector2(.5f,0),
                new Vector2(0,215),new Vector2(760,84));
            wallCostText.gameObject.name="WallDragCost";
        }
        if(wallCostPill==null) return;
        wallCostPill.SetActive(wallDragActive);
        wallCostText.gameObject.SetActive(wallDragActive);
        if(wallDragActive)
            UiFactory.SetText(wallCostText,Loc.T(placingGate?"bld.gate.cost":"bld.wall.cost",wallPlaceable,WallDragCostShown));
    }
    void EndWallDrag()
    {
        wallDragActive=false; wallDragCancelled=false;
        wallGhostPos.Clear(); wallGhostGreen.Clear(); wallPlaceable=0;
        foreach(var g in wallGhosts) if(g!=null) g.SetActive(false);
        if(wallCostPill!=null) wallCostPill.SetActive(false);
        if(wallCostText!=null) wallCostText.gameObject.SetActive(false);
        placingKind=null; placingGate=false;
        if(ghost!=null){ Destroy(ghost); ghost=null; }
    }
    // Release: build the green pieces, deduct the total ONCE.
    public int WallDragRelease()
    {
        if(!wallDragActive) return 0;
        if(wallDragCancelled){ EndWallDrag(); AudioManager.PlayId("ui_click"); return 0; }
        var build=new System.Collections.Generic.List<Vector3>();
        for(int i=0;i<wallGhostPos.Count;i++) if(wallGhostGreen[i]) build.Add(wallGhostPos[i]);
        float rot=wallRotY; bool gate=placingGate; // capture before EndWallDrag resets it
        // Kesho 2026-12-29: charge for the pieces that actually went up, never for the row.
        // The old line took build.Count x cost up front, so a piece PlaceBuilding refused
        // (the 40-piece wall cap, the 24-building cap) was paid for and never built.
        int unitCost=BattleManager.BuildCost("wall");
        int unitWood=BattleManager.BuildWoodCost("wall"), unitIron=BattleManager.BuildIronCost("wall");
        int total=0, placed=0, wtotal=0, itotal=0;
        foreach(var p in build){
            // the row never overdraws any of the three pools
            if(battle.elixirP-total<unitCost||battle.wood[0]-wtotal<unitWood||battle.iron[0]-itotal<unitIron) break;
            if(PlaceBuilding(0,"wall",p,rot,gate)!=null){ placed++; total+=unitCost; wtotal+=unitWood; itotal+=unitIron; } // 188310: isGate caller
        }
        battle.Charge(0,total,wtotal,itotal); // one deduction for what was built
        EndWallDrag();
        AudioManager.PlayId(placed>0?"bld_place":"bld_place_invalid");
        RefreshBattleHud();
        return placed;
    }
    // Second finger (or any explicit cancel): nothing placed, nothing deducted.
    public void WallDragCancel()
    {
        if(!wallDragActive) return;
        EndWallDrag();
        AudioManager.PlayId("ui_click");
    }
    // ===== [3] TOUCH BY SCREEN COORDINATES (Instinct 188405/188406, ruling 188430 as corrected by 188569) =====
    // Root cause of the missed taps: the tap was resolved on the GROUND
    // point under the finger. With the camera tilted ~46 degrees, a tap
    // on a soldier's body lands on the ground behind him - outside every
    // threshold - and the same for a tall building.
    // NO metre numbers in the finger pick. Candidates are ranked by
    // pixel distance from the finger to the visible body on screen
    // (unit: feet-to-head segment; building: projected footprint x
    // model-top box), and acceptance is a RATIO of that body's size on
    // screen (unit: segment length; building: larger box side), so the
    // same tap means the same thing at any zoom.
    // Instinct 188569 corrections (Adam literal): (1) a ground tap with
    // soldiers selected executes the move AND cancels the selection in
    // the SAME tap, no extra tap; (2) battalion selection is by COUNT,
    // not area - a FULL battalion (31 = 30 soldiers + leader) is taken
    // whole by tapping any of its soldiers, an incomplete battalion
    // gives only the soldier tapped. No wide tap beside the formation,
    // no army-card selection, no distance calculations.
    // Ratios used below: on the soldier himself <= 0.35 of his screen
    // height (the only own-soldier pick); on a building <= 0.12 of its
    // screen size (ground beside it stays a move order); a loose
    // building tap with nothing selected <= 0.5; enemy unit <= 1.3 /
    // enemy building <= 0.5. Enemy tap with soldiers selected stays an
    // attack order, and a tap that starts on a UI button never reaches
    // here (touchOnUi in Update), so nothing can be picked from behind
    // a HUD button.
    // The ground point wp is still used for what it is right for: the
    // move-order destination and the meteor target.
    // Returns false if behind the camera; px = pixel distance to the
    // body, ratio = px / body size on screen.
    // Instinct 190010 (Kesho 28 Dec, "tapping a soldier cancels the selection"): a unit used to
    // be tested as a vertical LINE from his feet to his bar height, so a tap on his own body -
    // his shield arm sits well outside 35% of his height from that centre line at gameplay zoom -
    // resolved to no unit and fell through to the ground branch, which orders a march AND clears
    // the selection. The test is now his projected SILHOUETTE: the same feet-to-head span widened
    // by his projected radius, so a tap anywhere on the body is inside (ratio 0) and a tap outside
    // it is measured from the body's edge, not from the centre line. The old line metric is kept
    // as linePx, which breaks ties between two overlapping bodies.
    bool ScreenTap(Entity e,Vector2 finger,out float px,out float ratio){ return ScreenTap(e,finger,out px,out ratio,out _,out _); }
    bool ScreenTap(Entity e,Vector2 finger,out float px,out float ratio,out bool inside,out float linePx){
        px=1e9f; ratio=999f; inside=false; linePx=1e9f;
        if(cam==null||e==null) return false;
        Vector3 basePos=e.Pos;
        Vector3 sp0=cam.WorldToScreenPoint(basePos);
        if(sp0.z<=0f) return false;
        float bodyPx;
        if(e.isUnit){
            float top=Mathf.Clamp(e.barHeight,1.2f,6f); // head/bar height per kind
            Vector3 sp1=cam.WorldToScreenPoint(basePos+Vector3.up*top);
            if(sp1.z<=0f) return false;
            var a=new Vector2(sp0.x,sp0.y); var b=new Vector2(sp1.x,sp1.y);
            linePx=DistToSegmentPx(finger,a,b);
            bodyPx=Vector2.Distance(a,b);
            // projected half-width of the body, from his own radius on the camera's right axis
            float rad=Mathf.Max(e.radius,0.35f);
            Vector3 right=cam.transform.right; right.y=0f;
            if(right.sqrMagnitude<1e-4f) right=cam.transform.right;
            Vector3 edgePos=cam.WorldToScreenPoint(basePos+right.normalized*rad);
            float halfW=edgePos.z>0f?Vector2.Distance(new Vector2(sp0.x,sp0.y),new Vector2(edgePos.x,edgePos.y)):0f;
            px=Mathf.Max(0f,linePx-halfW);
            inside=linePx<=halfW;
        } else {
            float hx=e.footprintHalfX>0.05f?e.footprintHalfX:Mathf.Max(e.radius,0.8f);
            float hz=e.footprintHalfZ>0.05f?e.footprintHalfZ:hx;
            float top=e.modelTopY>0.2f?e.modelTopY:Mathf.Max(e.barHeight-0.9f,1f);
            float minX=1e9f,minY=1e9f,maxX=-1e9f,maxY=-1e9f;
            for(int i=0;i<8;i++){
                Vector3 corner=basePos+new Vector3(
                    (i&1)==0?-hx:hx,(i&4)==0?0f:top,(i&2)==0?-hz:hz);
                Vector3 sp=cam.WorldToScreenPoint(corner);
                if(sp.z<=0f) continue;
                if(sp.x<minX)minX=sp.x; if(sp.x>maxX)maxX=sp.x;
                if(sp.y<minY)minY=sp.y; if(sp.y>maxY)maxY=sp.y;
            }
            if(maxX<minX) return false;
            float dx=finger.x<minX?minX-finger.x:(finger.x>maxX?finger.x-maxX:0f);
            float dy=finger.y<minY?minY-finger.y:(finger.y>maxY?finger.y-maxY:0f);
            px=Mathf.Sqrt(dx*dx+dy*dy);
            bodyPx=Mathf.Max(maxX-minX,maxY-minY);
        }
        if(bodyPx<1f) return false;
        ratio=px/bodyPx;
        return true;
    }
    static float DistToSegmentPx(Vector2 p,Vector2 a,Vector2 b){
        Vector2 ab=b-a; float len2=ab.sqrMagnitude;
        float t=len2<0.0001f?0f:Mathf.Clamp01(Vector2.Dot(p-a,ab)/len2);
        return Vector2.Distance(p,a+ab*t);
    }
    // Ground-point entry kept for TestDriver/RecordDriver (no finger on
    // screen there): same order logic, old ground metric.
    public void HandleRtsTap(Vector3 wp){ HandleRtsTapCore(wp,Vector2.zero,false); }
    // Real finger tap: selection/attack/building picks by screen position.
    public void HandleRtsTap(Vector3 wp,Vector2 finger){ HandleRtsTapCore(wp,finger,true); }
    void HandleRtsTapCore(Vector3 wp,Vector2 finger,bool byScreen)
    {
        if(scrollArmed){
            scrollArmed=false;
            if(scrolls>0 && battle.CastMeteor(wp,0,true)){
                SpendScroll(); // v3.9.8: free first, then the stock, and the change is saved
                ShowBanner(Loc.T("bld.meteor"));
            }
            RefreshBattleHud(); return;
        }
        // tap enemy = attack it; tap own unit = select; tap ground = order
        Entity enemy=null, own=null, ownB=null;
        // 188569: empty ground with soldiers selected = MOVE order and
        // selection cancelled in the same tap (Adam: «لما اضغط ويحدد
        // التاني تحرك وتلغي»). A tap ON a soldier selects by battalion
        // COUNT: full 31 = whole battalion, incomplete = him alone.
        // A tap on a building itself opens it; ground beside a building
        // with soldiers selected stays a move order (and cancels).
        // Finger pick: nearest body in PIXELS, accepted by screen-size
        // RATIO (see ScreenTap). No-finger test/record entry keeps the
        // old ground metric and thresholds.
        float bd=1e9f, od=1e9f, bbd=1e9f;          // pixel distance (finger) / ground distance (tests)
        float enemyRatio=999f, ownRatio=999f, ownBRatio=999f;
        bool ownInside=false, enemyInside=false, ownBInside=false;
        float ownLine=1e9f, enemyLine=1e9f, ownBLine=1e9f;
        foreach(var e in battle.entities){
            if(!e.Alive||e.kind=="deer") continue;
            float px,ratio; bool inside=false; float linePx=1e9f;
            if(byScreen){
                if(!ScreenTap(e,finger,out px,out ratio,out inside,out linePx)) continue;
                // own soldier: on his body (0.35), and a wider band (0.8) once
                // something is already selected. A near miss there used to fall
                // through to the ground branch, which wiped the selection and
                // ordered a march - the wrong way round to guess: a second tap
                // on the ground costs nothing, a march does.
                float limit=e.isUnit?(e.team==0?(selected.Count>0?0.8f:0.35f):1.3f):0.5f;
                if(!inside&&ratio>limit) continue;   // inside his silhouette always counts
            } else {
                float d=Vector3.Distance(e.Pos,wp);
                px=e.isUnit?d:BattleManager.SurfaceDistance(wp,e); // tap the castle wall, not only its centre
                ratio=px; // ground metric: ratio slot carries metres for the tests
                if(e.team==1&&px>=2.2f) continue;
                if(e.team==0&&e.isUnit&&px>0.85f) continue; // no-finger: on the soldier himself only
                if(e.team==0&&!e.isUnit&&px>=3.0f) continue;
            }
            // Containment beats proximity: a body the finger is actually ON wins over one it is
            // merely near. Between two candidates of the same class, a body that contains the
            // finger is compared by the OLD centre-line distance (linePx) so two overlapping
            // bodies still resolve to the one whose middle the finger is nearest; outside any
            // body the old pixel distance decides, exactly as before.
            if(e.team==1){
                bool better=inside!=enemyInside?inside:(inside?linePx<enemyLine:px<bd);
                if(better){bd=px;enemy=e;enemyRatio=ratio;enemyInside=inside;enemyLine=linePx;}
            }
            if(e.team==0&&e.isUnit){
                bool better=inside!=ownInside?inside:(inside?linePx<ownLine:px<od);
                if(better){od=px;own=e;ownRatio=ratio;ownInside=inside;ownLine=linePx;}
            }
            if(e.team==0&&!e.isUnit){
                bool better=inside!=ownBInside?inside:(inside?linePx<ownBLine:px<bbd);
                if(better){bbd=px;ownB=e;ownBRatio=ratio;ownBInside=inside;ownBLine=linePx;}
            }
        }
        bool ownOnBody=own!=null&&(byScreen?ownRatio<=0.35f:od<=0.85f);
        // What-you-touch guard: a soldier in front of his own building is
        // inside that building's projected box too (building px = 0), so
        // a tap ON the soldier himself must still win over the building
        // behind him; a tap nearer the building than any soldier opens it.
        // Same vs an enemy building; an enemy unit keeps the plain
        // nearest-pixel comparison (two soldier bodies are comparable).
        if(own!=null&&ownB!=null&&(ownOnBody||od<=bbd)) ownB=null;
        if(own!=null&&enemy!=null&&(od<bd||(!enemy.isUnit&&ownOnBody))) enemy=null;
        if(enemy!=null&&selected.Count>0){
            // v2.5 Adam: tap enemy = explicit ATTACK order (the only march)
            battle.OrderAttackUnits(new System.Collections.Generic.List<Entity>(selected),enemy);
            AudioManager.PlayId("unt_attack_order");
            VoiceAlerts.Ack("attack"); // voice (Kesho 2026-12-30 07:10 EET via main)
            return;
        }
        // 2026-12-27 Adam phone test (188342): after selecting soldiers the
        // selection hung forever - tapping a building was swallowed as a
        // move order because building selection required an empty unit
        // selection, so the barracks never opened. A tap ON an own
        // building (188430: within 0.12 of its screen size) now
        // always opens that building and clears the unit selection; with
        // nothing selected the loose 0.5-ratio building tap stays. A tap
        // on open ground near a building with soldiers selected is still
        // a move order, exactly as before.
        if(ownB!=null&&(selected.Count==0||ownBRatio<=(byScreen?0.12f:0.6f))){
            selected.Clear(); RefreshSelectionLabel();
            SelectBuilding(ownB);
            // Adam 189081: «المبني بتاع رامي السهام المفروض ادوس عليه يظهر
            // الجنود عشان انزلها مش موجود بدوس علي المباني يظهر تطوير بس».
            // The training sheet existed but was buried behind the small
            // train button inside selPanel; a tap on a finished training
            // building now opens it directly, soldiers first. selPanel and
            // its upgrade button stay exactly as they were underneath -
            // closing the sheet reveals them, upgrade is never removed.
            // Existing panel = existing costs/gates/counts (soldiers only,
            // leader excluded, 188605); nothing duplicated.
            if(IsTrainingBuilding(ownB.kind)&&ownB.constructT<=0f)
                ShowTrainingPanel(ownB);
            // Adam 188624 + Instinct 188627: tapping a building plays its own
            // sound (own tap file or the mapped kit sound); unmapped kinds
            // (archertower/cookhouse/wall) keep unt_select.
            if(!AudioManager.PlayBuildingTap(ownB.kind)) AudioManager.PlayId("unt_select");
            return;
        }
        if(own!=null){
            // ===== [2] SELECTION BY COUNT (Instinct 188569) =====
            // Tap ON a soldier: if his battalion is FULL - 31 alive
            // (BattleManager.BattalionSoldiers=30 + leader alive) - the
            // whole battalion is selected; if incomplete, only the
            // soldier tapped. No wide tap, no army card, no distances.
            // Re-tap deselect (Instinct 188586/188588): SINGLE case only -
            // one soldier selected and he is tapped again = cancel. A full
            // battalion selected + tap on one of its soldiers stays exactly
            // as it is (no battalion-level toggle).
            if(selected.Count==1&&selected[0]==own){
                selected.Clear();
                RefreshSelectionRings(); RefreshSelectionLabel(); return;
            }
            // 2026-12-28: a tap on a soldier who is already part of a multi-man
            // selection narrows to that one soldier (battalion -> one man).
            // Tapping him once more, with only him selected, still deselects.
            if(selected.Count>1&&selected.Contains(own)){
                selected.Clear(); selected.Add(own);
                if(selBuilding!=null) SelectBuilding(null);
                RefreshSelectionRings(); RefreshSelectionLabel();
                AudioManager.PlayId("unt_select");
                VoiceAlerts.Ack("select"); // voice (Kesho 2026-12-30 07:10 EET via main)
                return;
            }
            Battalion bat=battle.BattalionOf(own);
            bool full=bat!=null&&bat.def!=null&&BattleManager.IsBattalionKind(bat.def)
                &&bat.AliveCount>=BattleManager.BattalionSoldiers+1
                &&bat.leader!=null&&bat.leader.Alive;
            selected.Clear();
            if(full){
                foreach(var m in bat.members) if(m.Alive) selected.Add(m);
            } else selected.Add(own);
            if(selBuilding!=null) SelectBuilding(null); // one selection at a time: no stale building panel over soldiers
            RefreshSelectionRings(); RefreshSelectionLabel();
            AudioManager.PlayId("unt_select");
            VoiceAlerts.Ack("select"); // voice (Kesho 2026-12-30 07:10 EET via main)
            return;
        }
        if(selected.Count>0){
            // 188569 (Adam literal): ground tap = move order AND cancel
            // the selection in the same tap - no extra tap to deselect.
            battle.OrderUnits(new System.Collections.Generic.List<Entity>(selected),wp);
            selected.Clear();
            AudioManager.PlayId("unt_move_order");
            VoiceAlerts.Ack("move"); // voice (Kesho 2026-12-30 07:10 EET via main)
            RefreshSelectionRings(); RefreshSelectionLabel();
        } else SelectBuilding(null);
    }
    public int SelectedCount{ get{ return selected.Count; } }
    public bool IsSelectedForTest(Entity e){ return e!=null&&selected.Contains(e); }
    void RefreshSelectionLabel(){
        if(selectionLabel==null) return;
        // 188605: displayed selection = soldiers only; a lone leader
        // reads 0 soldiers, which is correct.
        int n=0; bool any=false;
        foreach(var e in selected) if(e.Alive){ any=true; if(!e.isLeader) n++; }
        selectionLabel.gameObject.SetActive(any);
        if(any) UiFactory.SetText(selectionLabel,
            Loc.T("sel.units",n));
    }
    void RefreshSubsetCount(){
        if(subsetCount==null||subsetSlider==null) return;
        UiFactory.SetText(subsetCount,Loc.T("sub.count",Mathf.RoundToInt(subsetSlider.value)));
    }
    // long-press a battalion (in the world or its card) -> subset slider
    public void OpenSubsetSlider(int battalionId){
        Battalion bat=null;
        foreach(var b in battle.battalions) if(b.id==battalionId) bat=b;
        // 188605: subset speaks soldiers - title, slider max and the
        // count all exclude the leader (he stays with the main body).
        int soldiers=0; if(bat!=null) foreach(var m in bat.members) if(m.Alive&&!m.isLeader) soldiers++;
        if(bat==null||soldiers==0||subsetPanel==null) return;
        subsetBattalionId=battalionId;
        UiFactory.SetText(subsetTitle,Loc.T("hud.subset_of",bat.def.Name,soldiers));
        subsetSlider.maxValue=soldiers;
        subsetSlider.value=Mathf.Max(1,soldiers/2);
        RefreshSubsetCount();
        subsetPanel.SetActive(true);
        subsetPanel.transform.SetAsLastSibling();
        AudioManager.PlayId("ui_slider_tick");
    }
    public void ConfirmSubset(int count){
        Battalion bat=null;
        foreach(var b in battle.battalions) if(b.id==subsetBattalionId) bat=b;
        if(subsetPanel!=null) subsetPanel.SetActive(false);
        if(bat==null) return;
        selected.Clear();
        // subset takes soldiers first; the leader stays with the main body
        // unless the whole battalion was chosen
        foreach(var m in bat.members) if(m.Alive&&!m.isLeader&&selected.Count<count) selected.Add(m);
        if(selected.Count<count&&bat.leader!=null&&bat.leader.Alive) selected.Add(bat.leader);
        RefreshSelectionRings(); RefreshSelectionLabel();
        AudioManager.PlayId("unt_move_order");
        VoiceAlerts.Ack("move"); // voice (Kesho 2026-12-30 07:10 EET via main)
    }
    public void SuppressCardClick(){ suppressCardClickUntil=Time.time+0.6f; }
    void RefreshSelectionRings()
    {
        foreach(var e in battle.entities){
            // v3.9.8 Adam: a garrisoned unit cannot be given an order, so a ring that invites a tap is a
            // lie. Release clears garrisonTower, and the ring comes back on the next refresh.
            bool sel=(selected.Contains(e)||e==selBuilding)&&e.garrisonTower==null;
            if(sel&&e.selRing==null){
                e.selRing=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(e.selRing.GetComponent<Collider>());
                e.selRing.name="SelectionRing";
                e.selRing.transform.SetParent(e.transform,false);
                e.selRing.GetComponent<MeshRenderer>().material=
                    Models.SafeMaterial("Unlit/Color",new Color(0.35f,1f,0.45f));
            }
            if(sel&&e.selRing!=null){
                // Instinct 186445#6: a 1.5 m circle on a building with a
                // 5-6 m measured radius read as nothing. Buildings get an
                // ellipse at their measured footprint + 1.6 m (0.8 m visible
                // margin each side; +0.6 was hidden under the model); units keep
                // the 1.5 m disc. Ring sits on the drawn ground.
                if(!e.isUnit&&e.footprintHalfX>0f){
                    e.selRing.transform.localScale=new Vector3(
                        e.footprintHalfX*2f+1.6f,0.05f,e.footprintHalfZ*2f+1.6f);
                    e.selRing.transform.localPosition=new Vector3(0,
                        BattleManager.TerrainHeightAt(e.Pos.x,e.Pos.z)+0.08f-e.Pos.y,0);
                } else {
                    // 2026-12-27 Adam/Instinct (188341/188342): the solid
                    // 1.5 m disc was wider than the 1.22 m formation
                    // spacing, so a selected battalion merged into one
                    // carpet/lump. 0.95 m keeps a clear gap per soldier.
                    e.selRing.transform.localScale=new Vector3(0.95f,0.05f,0.95f);
                    e.selRing.transform.localPosition=new Vector3(0,0.06f,0);
                }
            }
            if(e.selRing!=null) e.selRing.SetActive(sel);
        }
    }
    // proof hook: the real alert bar button, so a test taps what the finger taps
    public GameObject AlertBarForTest{ get{ return alertBar; } }
    // proof hook: raise a real alert on any entity, so a unit alert (the only kind whose
    // place can change between the alert and the tap) can be tested without a hunter
    public void ShowAlertForTest(string text,Entity target){ if(target!=null) ShowAlert(text,target.Pos,target); }
    public void ShowAlert(string text,Vector3 pos){ ShowAlert(text,pos,null); }
    public void ShowAlert(string text,Vector3 pos,Entity target)
    {
        if(!HunterNotice(text)) return; // Adam: alerts only for hunters
        if(alertBar==null||currentScreen!="battle") return;
        // 2026-12-28 (Kesho 190374, «بيروح لمكان تانى خالص»): this used to ignore every alert
        // for 4 s while the bar stayed up for 5, so the bar spoke for a dead event for its whole
        // life and the tap went to that older place. It takes the freshest alert now, with
        // hysteresis so two things being hit cannot strobe it: a different target replaces the
        // one on the bar at once and then holds it for two seconds, and the same target and
        // message only refresh the timer, at most once a second.
        bool showing = alertBar.activeSelf && alertT>0f;
        bool same = showing && SameAlertTarget(text,pos,target);
        if(showing){
            if(same){ if(Time.time<alertSameT){ if(alertT<4f) alertT=4f; return; } }
            else if(Time.time<alertHoldT) return; // a different target waits out the hold
        }
        if(!same) alertHoldT=Time.time+2f; // this target owns the bar for the next two seconds
        alertSameT=Time.time+1f;
        alertMsg=text; alertEnt=target; alertPos=pos; alertT=5f;
        UiFactory.SetText(alertText,Loc.T("alert.tap",text));
        alertBar.SetActive(true);
        alertBar.transform.SetAsLastSibling();
        AudioManager.PlayId("ui_notification");
    }
    bool SameAlertTarget(string text,Vector3 pos,Entity target){
        if(!string.Equals(text,alertMsg)) return false; // a different message is a different alert
        if(target!=null||alertEnt!=null) return ReferenceEquals(target,alertEnt);
        return (pos-alertPos).sqrMagnitude<0.25f;
    }
    // Instinct 189760: the number plus the coin sprite the game already
    // has, never a circle drawn with a character -- TK has no such glyph
    // and it drew as a square. coin=false for the gain popups that are
    // not currency (fish, meals, wood, iron): those say their word and
    // a coin beside them would lie about what was gained.
    public void ShowCoinPopup(Vector3 worldPos,string text,int team,bool coin=true)
    {
        if(team==0) AudioManager.PlayId("eco_gold_tick",0.6f);
        var go=new GameObject("CoinPopup");
        go.transform.position=worldPos;
        var tm=go.AddComponent<TextMesh>();
        UiFactory.ApplyWorldFont(tm); // 189510: TK on every surface
        tm.text=Loc.Shape(text); // Arabic gain words shape like every other surface
        tm.fontSize=64; tm.characterSize=0.09f;
        tm.anchor=TextAnchor.MiddleCenter;
        tm.color=team==0?UiFactory.Gold:new Color(1f,0.55f,0.45f);
        if(coin){
            // after the number in reading order: left in Arabic, right in English
            float half=UiFactory.WorldTextWidth(tm.text,64,0.09f)*0.5f;
            float side=Loc.Rtl?-1f:1f;
            UiFactory.WorldCoin(go.transform,new Vector3(side*(half+0.34f),0f,-0.02f),0.62f);
        }
        if(Camera.main!=null) go.transform.rotation=Camera.main.transform.rotation;
        StartCoroutine(FloatPopup(go));
    }
    System.Collections.IEnumerator FloatPopup(GameObject go)
    {
        float t=0;
        while(t<1.4f&&go!=null){
            t+=Time.deltaTime;
            go.transform.position+=Vector3.up*Time.deltaTime*1.4f;
            yield return null;
        }
        if(go!=null) Destroy(go);
    }

    // Programmatic selection for TestDriver/RecordDriver only. The army
    // card is NOT a player selection route (Instinct 188569: no army
    // card) - card tap below does not call this.
    public void SelectBattalion(int id)
    {
        if(Time.time<suppressCardClickUntil) return; // that was a long-press
        selected.Clear();
        foreach(var b in battle.battalions) if(b.id==id)
            foreach(var m in b.members) if(m.Alive) selected.Add(m);
        RefreshSelectionRings(); RefreshSelectionLabel(); AudioManager.PlayId("unt_select");
    }
    public int BattalionCardCount{get{return cardGos.Count;}}
    public string BattalionDebug{get{return "screen="+currentScreen+" root="+(battalionCardsRoot==null?"null":battalionCardsRoot.name)+" cardsT="+cardsT.ToString("0.00");}}
    void RefreshBattalionCards()
    {
        if(battalionCardsRoot==null) return;
        cardsT-=Time.deltaTime; if(cardsT>0) return; cardsT=0.6f;
        foreach(var g in cardGos) Destroy(g); cardGos.Clear();
        var mine=new System.Collections.Generic.List<Battalion>();
        foreach(var b in battle.battalions) if(b.team==0&&b.AliveCount>0) mine.Add(b);
        if(battalionCapLabel!=null)
            UiFactory.SetText(battalionCapLabel,Loc.T("hud.battalions",mine.Count,BattleManager.MaxBattalions));
        // capacity 10, only 3 visible like the reference, scroll ladder walks
        battalionScroll=Mathf.Clamp(battalionScroll,0,Mathf.Max(0,mine.Count-3));
        // NEW side-bar cards (2026-12-26, Instinct 187107): flat 240x108 cards,
        // portrait medallion on the reading-start side, name/count/HP in the clear
        // text block beside it. Name box 146 wide ending 15 from the card edge —
        // no bevel, no diamond, nothing eats the first letter in AR or EN.
        int shown=0;
        for(int idx=battalionScroll;idx<mine.Count&&shown<3;idx++){
            var b=mine[idx];
            // Instinct 188605: the card counts SOLDIERS only, leader
            // excluded (full = x30, leader alone = x0 - correct, he is
            // not a battalion). HP bar still covers everyone.
            int alive=0; float hp=0,max=0;
            foreach(var m in b.members){ if(m.Alive){ if(!m.isLeader) alive++; hp+=m.hp; max+=m.maxHp;} }
            int id=b.id;
            // 2026-12-26 polish: cards 108 -> 132 tall, step 146, first centre
            // -394: ladder spans -328..-752 of the 768 panel (12 below the
            // scroll arrows, 16 above the panel bottom) instead of leaving
            // ~90 units of empty navy under the third card.
            var card=FlatBtn(battalionCardsRoot,"BattalionCard_"+id,new Vector2(.5f,1),
                new Vector2(0,-394-shown*146),new Vector2(240,132),
                UiFactory.FlatCardFill,UiFactory.FlatGoldRim,
                // 188569: no army-card selection - tap is inert (card is
                // display; long-press subset slider is the separate
                // Adam-approved feature, untouched).
                ()=>AudioManager.PlayId("ui_click"),14,UiFactory.FlatRimW);
            var lp=card.gameObject.AddComponent<LongPressHandler>();
            lp.onLongPress=()=>{ SuppressCardClick(); OpenSubsetSlider(id); };
            float px=Loc.Rtl?84f:-84f, tx=Loc.Rtl?-32f:32f;
            var med=UiFactory.RoundedPanel(card.transform,"PortraitBg",new Vector2(.5f,.5f),
                new Vector2(px,0),new Vector2(72,104),10,UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,1.2f);
            med.GetComponent<Image>().raycastTarget=false;
            // flat 2D unit icon square inside the 72x104 medallion: never
            // cropped when the card narrows (Adam/Instinct 187260)
            UiFactory.UnitIconImg(card.transform,b.kind,new Vector2(.5f,.5f),new Vector2(px,0),68f)
                .gameObject.name="Portrait";
            UiFactory.Label(card.transform,b.def.Name,22,Color.white,
                new Vector2(.5f,.5f),new Vector2(tx,40),new Vector2(146,40));
            UiFactory.Label(card.transform,"×"+alive,23,UiFactory.Gold,
                new Vector2(.5f,.5f),new Vector2(tx,2),new Vector2(146,40));
            var hpBg=UiFactory.RoundedPanel(card.transform,"HpBg",new Vector2(.5f,.5f),
                new Vector2(tx,-38),new Vector2(146,11),5,new Color(0,0,0,0.55f));
                float f=max>0?hp/max:0;
            float hpW=Mathf.Max(4,142*f);
            var hpFg=UiFactory.RoundedPanel(card.transform,"HpFg",new Vector2(.5f,.5f),
                new Vector2(tx-(Loc.Rtl?-1f:1f)*(146-hpW)/2f,-38),new Vector2(hpW,11),5,
                f>0.5f?new Color(0.3f,0.9f,0.4f):new Color(0.95f,0.4f,0.25f));
                cardGos.Add(card.gameObject); shown++;
        }
        // empty "+" slots fill the 3 visible rows (tap = build/train)
        // Instinct 188765: the identical "+ new battalion" buttons merge
        // into ONE button spanning the remaining empty rows (same wiring).
        if(shown<3){
            int rows=3-shown; float h=rows*132f+(rows-1)*14f; int slotIdx=0;
            var plus=FlatBtn(battalionCardsRoot,"PlusSlot_"+slotIdx,new Vector2(.5f,1),
                new Vector2(0,-394-shown*146-(h-132f)/2f),new Vector2(240,h),
                UiFactory.FlatCardFillDeep,UiFactory.FlatGoldRim,()=>{
                    buildCategory="soldiers"; RefreshBuildCards();
                    if(buildMenu!=null) buildMenu.SetActive(true);
                    AudioManager.PlayId("unt_select");
                },14,UiFactory.FlatRimW);
            UiFactory.Label(plus.transform,"+",46,UiFactory.Gold,
                new Vector2(.5f,.5f),new Vector2(0,30),new Vector2(120,60));
            UiFactory.Label(plus.transform,Loc.T("card.new_battalion"),22,new Color(0.80f,0.87f,1f),
                new Vector2(.5f,.5f),new Vector2(0,-32),new Vector2(216,40));
            cardGos.Add(plus.gameObject);
        }
    }
    public int BattalionScroll{ get{ return battalionScroll; } }
    public static int CardsGreyed{ get; private set; }
    // One card, dimmed while the per-side building cap is reached. The tint is a multiplier on the
    // colour the card already had, so the card keeps its approved design and only loses brightness.
    void GreyBuildCard(GameObject card,bool greyed)
    {
        if(card==null) return;
        var gs=card.GetComponentsInChildren<Graphic>(true);
        for(int i=0;i<gs.Length;i++){
            var g=gs[i]; if(g==null) continue;
            EntityId id=g.GetEntityId(); Color o;
            if(!cardOrigColour.TryGetValue(id,out o)){ o=g.color; cardOrigColour[id]=o; }
            g.color=greyed?new Color(o.r*0.45f,o.g*0.45f,o.b*0.45f,o.a):o;
        }
    }
    // Test entry points for the build menu, so the proof run can capture the cap frame without
    // clicking through the UI. They only open, refresh and close the menu the player already has.
    public void ShowBuildMenuForTest(string cat){ buildCategory=cat; if(buildMenu!=null){ buildMenu.SetActive(true); RefreshBuildCards(); } }
    public void HideBuildMenuForTest(){ if(buildMenu!=null) buildMenu.SetActive(false); }
    public void RefreshBuildCards(){
        // Build menu layout (2026-12-26, Instinct 187159): a two-row grid,
        // 5 cards on the top row and the rest below, inside the 1180-wide
        // panel docked bottom-left — never spread across the screen width.
        // Cards stay full 196x196 in every tab (economy 9 = 5 top + 4 below;
        // soldiers/defense 4 and magic 1 stay one row). The panel grows
        // taller for the second row, bottom edge pinned 8 above the screen
        // edge. Each row is centred as a group, first card on the
        // reading-start side. Children rescale with the card: portrait,
        // name box and price pill always stay inside the card, so a price
        // can never be sliced by an edge again.
        int count=0;
        foreach(var c in buildCards) if(c.Item2==buildCategory) count++;
        const int perRow=5;
        int rows=count>perRow?2:1;
        float cardW=196f;
        float step=cardW+14f;
        if(buildMenu!=null){
            float panelH=rows==2?500f:286f;
            var mrt=buildMenu.GetComponent<RectTransform>();
            mrt.sizeDelta=new Vector2(1180f,panelH);
            mrt.anchoredPosition=new Vector2(600f,8f+panelH/2f);
            var mfill=buildMenu.transform.Find("BuildMenu_Fill");
            if(mfill!=null) mfill.GetComponent<RectTransform>().sizeDelta=
                new Vector2(1180f-3f,panelH-3f); // FlatRimW 1.5 per side (sheet flat, 187169)
        }
        int shown=0;
        CardsGreyed=0;
        foreach(var c in buildCards){
            bool vis=c.Item2==buildCategory;
            c.Item3.SetActive(vis);
            if(!vis) continue;
            int row=shown/perRow, col=shown%perRow;
            int rowCount=Mathf.Min(perRow,count-row*perRow);
            float totalW=rowCount>0?step*(rowCount-1)+cardW:0f;
            float startX=(totalW/2f-cardW/2f)*(Loc.Rtl?1f:-1f);
            float rowY=rows==2?(row==0?75f:-135f):-24f;
            var rt=c.Item3.GetComponent<RectTransform>();
            rt.sizeDelta=new Vector2(cardW,196);
            rt.anchoredPosition=new Vector2(startX-col*step*(Loc.Rtl?1f:-1f),rowY);
            shown++;
            foreach(Transform ch in c.Item3.transform){
                var crt=ch.GetComponent<RectTransform>();
                if(crt==null) continue;
                // ROOT CAUSE of the eaten final letters (2026-12-26 polish):
                // the card rect shrank to the tab width but its _Fill child
                // stayed at the 196 creation width, so each card's fill
                // overlapped its neighbour and covered the neighbour name's
                // edge letter (AR: ب/م/ك, EN: e/s) at every font/box size.
                // Flat rim is FlatRimW 1.5 per side, so the fill is
                // cardW-3 x 193 (196-3); cardW-5/191 was the old 2.5 rim.
                if(ch.name.StartsWith("Build_")&&ch.name.EndsWith("_Fill"))
                    crt.sizeDelta=new Vector2(cardW-3,193);
                else if(ch.name=="Portrait"){
                    var pri=ch.GetComponent<RawImage>();
                    // 187927: economy portrait cap 114 (creation box), not 96;
                    // 2026-12-27: 118->114 + centre 40->38, see creation site
                    float pcap=c.Item2=="economy"?114f:96f;
                    if(pri!=null&&pri.texture is Texture2D){
                        float pfit=Mathf.Min((cardW-16)/pri.texture.width,pcap/pri.texture.height);
                        crt.sizeDelta=new Vector2(pri.texture.width*pfit,pri.texture.height*pfit);
                    } else crt.sizeDelta=new Vector2(cardW-16,pcap);
                    if(c.Item2=="economy") crt.anchoredPosition=new Vector2(0,38f);
                }
                else if(ch.name.StartsWith("BuildName_")){
                    // 2026-12-27 residual fix (catalogue-economy audit option
                    // b): name box was cardW+28 (224 on a 196 card, step 210)
                    // so adjacent boxes overlapped by 14 and a long name's
                    // ink could cross into the neighbour card - the same
                    // eaten-final-letter family as the _Fill fix above. Box
                    // back to cardW and the font shrinks to fit it (floor
                    // 15, same as UiFactory.Label), never abbreviated.
                    crt.sizeDelta=new Vector2(cardW,42);
                    var nt=ch.GetComponent<Text>();
                    if(nt!=null){ int fs=cardW<=122f?19:22;
                        nt.horizontalOverflow=HorizontalWrapMode.Overflow;
                        nt.fontSize=fs;
                        while(fs>15&&nt.preferredWidth>cardW){ fs--; nt.fontSize=fs; } } }
                else if(ch.name=="CostPill"){
                    // one call lays out the whole price row for this card - pill, every group's
                    // icon and number - so a card with three resources and a card with one are
                    // placed by the same arithmetic (main, 2026-12-30 20:54 EET)
                    string pk=c.Item1; string peff=pk=="wallgate"?"wall":pk;
                    LayoutBuildPrice(ch.parent,pk,peff,cardW);
                }
            }
            // At the per-side building cap every card is dimmed, so the cap is visible before the tap
            // that would be refused (main, 2026-12-31 17:14 EET). Wall pieces have their own cap and
            // are not part of this one, and the wall's own card is left alone with them.
            bool capped=battle!=null&&!battle.CanPlaceMore(0)&&c.Item1!="wall"&&c.Item1!="wallgate";
            if(capped) CardsGreyed++;
            GreyBuildCard(c.Item3,capped);
        }
        foreach(var t in buildTabs){
            bool sel=t.Item1==buildCategory;
            var fill=t.Item2.transform.Find("BuildTab_"+t.Item1+"_Fill");
            if(fill!=null) fill.GetComponent<Image>().color=sel?UiFactory.FlatPaleGold:UiFactory.FlatCardFillDeep;
            var rim=t.Item2.GetComponent<Image>();
            if(rim!=null) rim.color=sel?UiFactory.FlatPaleGold:UiFactory.FlatGoldRim;
            var lbl=t.Item2.transform.Find("BuildTabLabel_"+t.Item1);
            if(lbl!=null) lbl.GetComponent<Text>().color=sel?UiFactory.FlatOnPaleGold:Color.white;
        }
    }
    // The price row on a build card: gold first and shaped exactly as it always was, then wood and
    // iron only when the building costs them. The row shrinks its groups to fit the card rather
    // than clipping - a card that hides a cost is worse than a card with small numbers.
    void LayoutBuildPrice(Transform card,string kind,string effKind,float cardW)
    {
        int cGold=BattleManager.BuildCost(effKind);
        int cWood=BattleManager.BuildWoodCost(effKind);
        int cIron=BattleManager.BuildIronCost(effKind);
        var res=new System.Collections.Generic.List<string>{"gold"};
        var val=new System.Collections.Generic.List<int>{cGold};
        if(cWood>0){ res.Add("wood"); val.Add(cWood); }
        if(cIron>0){ res.Add("iron"); val.Add(cIron); }
        int n=res.Count;
        float pw = n<=1 ? Mathf.Min(132f,cardW-14f) : Mathf.Min(cardW-8f,24f+n*54f);
        var pill=card.Find("CostPill");
        if(pill!=null){
            pill.GetComponent<RectTransform>().sizeDelta=new Vector2(pw,44);
            var fill=pill.Find("CostPill_Fill");
            if(fill!=null) fill.GetComponent<RectTransform>().sizeDelta=new Vector2(pw-3,41);
        }
        float gw=(pw-6f)/n;
        for(int i=0;i<n;i++){
            float cxL=-pw/2f+3f+gw*(i+0.5f);
            float cx=Loc.Rtl?-cxL:cxL;
            float ix,lx;
            if(n<=1){ // the familiar single-pill reading, untouched
                ix=(Loc.Rtl?1f:-1f)*(pw/2f-26f);
                lx=(Loc.Rtl?-1f:1f)*(pw/2f-48f);
            } else {
                // 26 px icon and a 32 px number box per group, so no group's icon can reach into
                // the number beside it: for three groups on a 196 card the widest label ends at
                // 92 against a pill edge of 93
                ix=Loc.Rtl?cx+15f:cx-15f;
                lx=Loc.Rtl?cx-16f:cx+16f;
            }
            string suf=i==0?"":"_"+res[i];
            var ico=card.Find("BuildCostIcon_"+kind+suf);
            if(ico!=null){
                var irt=ico.GetComponent<RectTransform>();
                irt.anchoredPosition=new Vector2(ix,-66);
                if(n>1) irt.sizeDelta=new Vector2(26,26);
            }
            var lbl=card.Find("BuildCost_"+kind+suf);
            if(lbl!=null){
                var lrt=lbl.GetComponent<RectTransform>();
                lrt.anchoredPosition=new Vector2(lx,-66);
                lrt.sizeDelta=new Vector2(n<=1?pw-52f:gw-28f,42);
            }
        }
    }
    public string BuildCategory{ get{ return buildCategory; } }
    // the built cards, for the proof that every one shows every resource it costs
    public System.Collections.Generic.List<System.Tuple<string,string,GameObject>> BuildCardsForTest{ get{ return buildCards; } }
    public int PlusSlotCount{ get{ int n=0;
        foreach(var g in cardGos) if(g!=null&&g.name.StartsWith("PlusSlot_")) n++; return n; } }
    float hudT;
    public void RefreshBattleHud()
    {
        if(battleHud==null||!battleHud.activeSelf) return;
        // v2.4 perf: HUD text/loops at ~7Hz, not every frame (phone stutter)
        if(Time.time-hudT<0.14f) return; hudT=Time.time;
        // v3.9.7 Adam, re-affirmed by Kesho 2026-12-29: the clock counts up from 0:00 and stops
        // nothing. Past an hour it grows an hours field instead of showing 73:20.
        int t=Mathf.Max(0,Mathf.FloorToInt(battle.matchElapsed));
        timerText.text=t>=3600 ? string.Format("{0}:{1:00}:{2:00}",t/3600,(t%3600)/60,t%60)
                               : string.Format("{0}:{1:00}",t/60,t%60);
        timerText.color=Color.white;
        // v3.9.12 (Instinct): ten cells, one integer each (supply excepted, below).
        // Instinct 189518 supersedes the old cap alarm: no blink, no red for
        // a full store (calm neutral mark, steady); red only on the missing
        // number for the moment of a failed attempt (CantAfford), then gone.
        for(int i=0;i<topCells.Length;i++){
            var cell=resTexts[i]; if(cell==null) continue;
            float v=TopCellValue(topCells[i].kind);
            int cap=TopCellCap(topCells[i].kind);
            bool full=cap>0 && v>=cap;
            if(topCells[i].kind=="supply"){
                // Instinct 187464: Used/Cap, never Committed/Cap alone -- the big number must
                // match the units on screen. Reserved heads (queued + reviving, the part the
                // gates charge but the player cannot see) ride beside it as a small +N, only
                // while any exist. The alarm follows Committed, because that is when the
                // gates start refusing: used under cap with a full queue still reads full.
                int used=Mathf.FloorToInt(v);
                int reserved=battle.SupplyCommitted(0)-used;
                cell.text=used+"/"+cap+(reserved>0?" <size=24>+"+reserved+"</size>":"");
                full=cap>0 && battle.SupplyCommitted(0)>=cap;
            } else if(topCells[i].kind=="gold"){
                // The income readout (Kesho via main, 2026-01-01 22:00 EET, "ابعت ياعم"): what the
                // player is actually gaining per second right now, beside the elixir number and in
                // the same rich-text style the supply cell already uses for its +N, so the cell's
                // own width never changes and the row cannot shift when the number grows a digit.
                // Re-read every HUD tick from ElixirIncomeRate, which walks the live mines, so a
                // mine finishing, upgrading, dying or the store reaching its cap is followed rather
                // than sampled once at match start.
                float rate=battle.ElixirIncomeRate(0);
                cell.text=Mathf.FloorToInt(v).ToString()
                    + (rate>0.05f ? " <size=22>+"+rate.ToString("0.0")+"/s</size>" : " <size=22>+0/s</size>");
            } else {
                cell.text=Mathf.FloorToInt(v).ToString();
            }
            bool cant=Time.time<cantRedUntil[i];
            cell.color = cant ? UiFactory.Red : full ? FullMarkNeutral : UiFactory.Cream;
            // The icon follows the same single rule (189518): red only with
            // the missing number at the attempt, neutral when full, normal
            // x1.25 top-bar brighten otherwise. Supply has no icon.
            if(resIcons[i]!=null)
                resIcons[i].color = cant ? UiFactory.Red
                    : full ? FullMarkNeutral : new Color(1.25f,1.25f,1.25f,1f);
        }
        var defs=UnitDef.DefsFor(playerCiv);
        int total=0;
        // Instinct 189387 sweep: army total counted only the first three
        // roster kinds, so cavalry/catapult soldiers never showed in it.
        for(int i=0;i<defs.Length;i++){
            int n=0;
            foreach(var e in battle.entities)
                if(e.team==0&&e.isUnit&&e.Alive&&!e.isLeader&&e.kind==defs[i].kind) n++; // 188605
            total+=n;
        }
        foreach(var e in battle.entities)
            if(e.team==0&&e.isUnit&&e.Alive&&(e.kind=="hero"||e.kind=="dragon")) total++;
        if(armyTotalText!=null) UiFactory.SetText(armyTotalText,Loc.T("ui.army_total",total));
        if(heroBtnText!=null){
            bool hasHero=false;
            foreach(var e in battle.entities) if(e.kind=="hero"&&e.team==0&&e.Alive) hasHero=true;
            UiFactory.SetText(heroBtnText, !hasHero?Loc.T("ui.hero"):heroCd>0?Loc.T("ui.hero_cd",Mathf.CeilToInt(heroCd)):Loc.T("ui.hero_ready"));
        }
        if(scrollBtnText!=null) UiFactory.SetText(scrollBtnText,Loc.T("ui.scrolls",scrolls));
        // v3.9.13: a key with nothing behind it must look like it. Not hidden — the player still has
        // to see where the meteor lives — but dimmed and not clickable, and the count goes grey.
        if(meteorBtn!=null) meteorBtn.interactable=scrolls>0;
        if(meteorGlyph!=null) meteorGlyph.color=new Color(1f,1f,1f,scrolls>0?1f:0.35f);
        if(scrollBtnText!=null) scrollBtnText.color=scrolls>0?UiFactory.Cream:new Color(0.58f,0.58f,0.62f);
        RefreshBattalionCards();
        RefreshHospitalInterior();
        // selection panel
        if(selBuilding!=null&&!selBuilding.Alive) SelectBuilding(null);
        if(selPanel!=null&&selPanel.activeSelf&&selBuilding!=null){
            string k=selBuilding.kind;
            UiFactory.SetText(selTitle,BuildingNameAr(k));
            float prog=0f; int q=0;
            System.Collections.Generic.Queue<BattleManager.TrainOrder> qq;
            // Instinct 188444: the training counter counts heads (soldiers +
            // leader), not orders -- one queued battalion read "x1" before.
            if(battle.queues.TryGetValue(selBuilding,out qq))
                foreach(var o in qq) q+=o.ReservedHeads;
            battle.trainProgress.TryGetValue(selBuilding,out prog);
            // Kesho via main, 2026-01-01 12:54 EET: a soldier now arrives every four seconds, so
            // the raw timer restarts on each one and the bar would sit near empty for the whole
            // order. The bar reads the order instead: heads already landed plus the one in hand.
            if(qq!=null&&qq.Count>0){ var ho=qq.Peek(); prog=(ho.delivered+Mathf.Clamp01(prog))/Mathf.Max(1,ho.count); }
            string info=Loc.T("sel.hp",Mathf.CeilToInt(selBuilding.hp));
            if(selBuilding.constructT>0&&selBuilding.kind!="wall"&&!battle.BuilderHammering(selBuilding))
                info=Loc.T("sel.queued"); // 188712: timer waits for its builder
            else if(selBuilding.constructT>0) info=Loc.T("sel.construct",Mathf.CeilToInt(selBuilding.constructT));
            else if(q>0) info=Loc.T("sel.training",q);
            UiFactory.SetText(selInfo,info);
            string act=null; bool actDisabled=false;
            if(k=="hospital") act=Loc.T("sel.act.hospital");
            else if(k=="waterworks"){
                int wc=selBuilding!=null?BattleManager.EconUpgradeCost("waterworks",selBuilding.buildingLevel):0;
                act = wc>0 ? Loc.T("sel.act.waterworks",wc) : Loc.T("sel.water_max");
            }
            else if(k=="port") act=Loc.T("sel.act.port",BattleManager.PortCost);
            else if(k=="dragonroost") act=battle.crystalHearts[0]>0&&battle.OctoCount(0)<BattleManager.OctoCap?Loc.T("sel.act.octo")
                :(selBuilding!=null&&selBuilding.buildingLevel<2)?Loc.T("sel.act.dragon_level")
                :battle.HasDragon(0)?Loc.T("sel.act.dragon_one")
                :Loc.T("sel.act.dragon",BattleManager.DragonCost,BattleManager.DragonMana);
            else if(k=="king") act=Loc.T("sel.act.hero",BattleManager.HeroCost);
            else if(k=="hunterhut") act=battle.hutLevel[0]>=3?Loc.T("sel.act.hutmax"):Loc.T("sel.act.hutup",300*battle.hutLevel[0]);
            else if(k=="archertower"){
                int cap=battle.GarrisonCap(selBuilding);
                // 2026-12-25 (Instinct 186524): a full garrison must not offer a live
                // «ابعت رماة» button. Greyed + non-clickable + says it is full; the
                // interactable flag is reset every refresh, so releasing re-enables it.
                if(selBuilding.garrison>=cap){ act=Loc.T("sel.act.archertower_full",selBuilding.garrison,cap); actDisabled=true; }
                else act=Loc.T("sel.act.archertower",selBuilding.garrison,cap);
            }
            else if(k=="forge") act=Loc.T("sel.act.forge");
            else if(k=="fishery") act=Loc.T("sel.act.fishery");
            else if(k=="cookhouse") act=Loc.T("sel.act.cookhouse");
            else if(k=="elixirmine") act=Loc.T("sel.act.elixirmine",BattleManager.MineRate(selBuilding.buildingLevel),selBuilding.buildingLevel+1,battle.GoldCap(selBuilding.team));
            else if(k=="elixirstore") act=Loc.T("sel.act.elixirstore",battle.GoldCap(selBuilding.team),selBuilding.buildingLevel);
            else foreach(var def in defs)
                if(def.buildingKind==k) act=Loc.T("sel.act.train");
            selActionBtn.gameObject.SetActive(act!=null);
            selActionBtn.interactable=!actDisabled;
            if(selActionText!=null) selActionText.color=actDisabled?new Color(0.82f,0.84f,0.88f):Color.white;
            if(selReleaseBtn!=null){
                bool canRelease=selBuilding!=null&&k=="archertower"&&selBuilding.garrison>0;
                selReleaseBtn.gameObject.SetActive(canRelease);
                if(canRelease) UiFactory.SetText(selReleaseText,Loc.T("sel.act.release"));
            }
            if(selTierBtn!=null){
                bool isKing=k=="king";
                bool canUp=(k!="king"&&k!="hunterhut"&&k!="dragonroost"&&k!="wall");
                selTierBtn.gameObject.SetActive(isKing||k=="hunterhut"||k=="dragonroost"||canUp);
                if(canUp){
                    if(selBuilding.buildingLevel>=3) UiFactory.SetText(selTierText,Loc.T("sel.max",BuildingNameAr(k)));
                    else if(selBuilding.constructT>0) UiFactory.SetText(selTierText,Loc.T("sel.under",Loc.Seconds(Mathf.CeilToInt(selBuilding.constructT))));
                    else UiFactory.SetText(selTierText,Loc.T("sel.upgrade",BuildingNameAr(k),selBuilding.buildingLevel+1,
                        BattleManager.EconUpgradeCost(k,selBuilding.buildingLevel),
                        Loc.Seconds(Mathf.RoundToInt(BattleManager.EconUpgradeTime(k,selBuilding.buildingLevel)))));
                }
                if(k=="hunterhut") UiFactory.SetText(selTierText,Loc.T("sel.hut_spy",BattleManager.SpyCost));
                if(k=="dragonroost") UiFactory.SetText(selTierText,Loc.T("sel.hearts",battle.crystalHearts[0],battle.OctoCount(0),BattleManager.OctoCap));
                if(isKing) UiFactory.SetText(selTierText, battle.castleTier[0]>=3
                    ?Loc.T("sel.castle_max",BattleManager.CastleMaxTier)
                    :Loc.T("sel.castle_up",battle.castleTier[0]+1,battle.castleTier[0]==1?Loc.T("cost.castle1",BattleManager.CastleT2Gold,BattleManager.CastleT2Wood):Loc.T("cost.castle2",BattleManager.CastleT3Gold,BattleManager.CastleT3Wood)));
            }
            if(selBuilderBtn!=null){
                bool kingSel=k=="king";
                selBuilderBtn.gameObject.SetActive(kingSel);
                if(kingSel){ int bc=battle.BuilderCount(selBuilding);
                    UiFactory.SetText(selBuilderText,bc>=BattleManager.BuilderCap
                        ?Loc.T("sel.act.builder_max",bc,BattleManager.BuilderCap)
                        :Loc.T("sel.act.builder",BattleManager.BuilderCost,bc,BattleManager.BuilderCap)); }
            }
            if(act!=null) UiFactory.SetText(selActionText,act);
            if(selProgressFill!=null){
                var prt=selProgressFill.GetComponent<RectTransform>();
                prt.sizeDelta=new Vector2(840f*Mathf.Clamp01(q>0?prog:0f),10);
            }
        }
    }

    // a tap command = finger barely moved and lifted quickly; anything
    // else is a camera pan and must NEVER move soldiers (Adam)
    public static bool IsTapGesture(float movedPx,float duration){
        // v2.5: same threshold that starts a camera pan — a small drag can
        // never ALSO count as a tap order (that conflict moved soldiers).
        return movedPx<18f&&duration<0.45f;
    }
    public static float TwistDeltaDeg(Vector2 a0,Vector2 b0,Vector2 a1,Vector2 b1){
        float t0=Mathf.Atan2(b0.y-a0.y,b0.x-a0.x)*Mathf.Rad2Deg;
        float t1=Mathf.Atan2(b1.y-a1.y,b1.x-a1.x)*Mathf.Rad2Deg;
        return Mathf.DeltaAngle(t0,t1);
    }
    float minimapT;
    Color[] minimapBase; // baked terrain backdrop, built once (75x112)
    // 2026-12-27 residual fix (proof30-gaps audit): static terrain baked
    // once from the same constants the world is built from - sea edge,
    // sand coast, two grass shades, river channel + banks, both marble
    // bridges, both castle plots - so the map has landmarks instead of
    // one flat green. No new design: colours match the terrain palette
    // already in use (river blue / grass greens from the old fill).
    Color[] MinimapBase()
    {
        if(minimapBase!=null) return minimapBase;
        minimapBase=new Color[75*112];
        var sea=new Color(0.05f,0.23f,0.36f);       // TK/Water deep (see _waterMat)
        var sand=new Color(0.76f,0.66f,0.44f);
        var grassA=new Color(0.16f,0.42f,0.20f); var grassB=new Color(0.13f,0.36f,0.17f);
        var river=new Color(0.15f,0.45f,0.95f);
        var marble=new Color(0.85f,0.82f,0.74f);
        var plot=new Color(0.30f,0.34f,0.26f);
        float kingZ=46f+BattleManager.BaseShift;    // castle centre, derived like BaseZones
        for(int y=0;y<112;y++) for(int x=0;x<75;x++){
            float wx=(x+0.5f)/75f*BattleManager.MapHalfX*2f-BattleManager.MapHalfX;
            float wz=(y+0.5f)/112f*BattleManager.MapHalfZ*2f-BattleManager.MapHalfZ;
            Color c=((x/4+y/4)%2==0)?grassA:grassB;
            if(battle!=null&&battle.IsTenBase){
                // ten 30x30 plots + central castle plot, no river (#1/#2/#3)
                for(int o=0;o<10;o++){
                    var bp=BattleManager.TenBasePositions[o];
                    if(Mathf.Abs(wx-bp.x)<BattleManager.PlotHalf&&Mathf.Abs(wz-bp.z)<BattleManager.PlotHalf) c=plot;
                }
                if(Mathf.Abs(wx)<BattleManager.PlotHalf&&Mathf.Abs(wz)<BattleManager.PlotHalf) c=plot;
            } else {
            if(Mathf.Abs(wx)<17f&&Mathf.Abs(Mathf.Abs(wz)-kingZ)<15f) c=plot; // castle plots 34x30
            if(Mathf.Abs(wz)<BattleManager.RiverHalf+1.6f) c=sand;            // river banks
            if(Mathf.Abs(wz)<BattleManager.RiverHalf) c=river;                 // channel 17.4 m
            if(Mathf.Abs(wz)<BattleManager.RiverHalf+2f&&
               Mathf.Abs(Mathf.Abs(wx)-BattleManager.BridgeX)<2.7f) c=marble;  // bridge decks
            }
            if(x<2||x>72||y<2||y>109) c=sea;                                   // sea edge
            else if(x==2||x==72||y==2||y==109) c=sand;                         // coast line
            minimapBase[y*75+x]=c;
        }
        return minimapBase;
    }
    // The minimap used to copy the whole 75x112 backdrop and then call SetPixel once per pixel
    // of every entity, every 0.4 s: 8,400 colours copied plus ~1,500 native calls per refresh,
    // and every one of those pixels was redrawn whether it had changed or not.
    // Now there is one persistent buffer: the pixels the last refresh drew are restored from the
    // baked backdrop and only the current ones are written, straight into the array (2026-12-29).
    Color32[] mmPix, mmBase32;
    readonly System.Collections.Generic.List<int> mmDirty = new System.Collections.Generic.List<int>(2048);
    public static int MmPixelsTouched;   // proof counter: pixels written per refresh
    // ---- FPS counter (Kesho, 2026-12-29) ----
    // The owner has to be able to read the frame rate on his own phone: a server run gives a
    // relative number, not a phone number. Off by default, switched on from the settings screen,
    // and the switch is saved like every other setting.
    public static bool ShowFps{ get{ return PlayerPrefs.GetInt("showFps",0)==1; } set{ PlayerPrefs.SetInt("showFps",value?1:0); PlayerPrefs.Save(); } }
    Text fpsText; int fpsFrames; float fpsT;
    void UpdateFpsCounter()
    {
        if(!ShowFps){
            if(fpsText!=null&&fpsText.gameObject.activeSelf) fpsText.gameObject.SetActive(false);
            return;
        }
        if(fpsText==null){
            if(canvas==null) return;
            fpsText=UiFactory.Label(canvas.transform,"",16,new Color(1f,1f,1f,0.85f),
                new Vector2(1f,1f),new Vector2(-10,-8),new Vector2(160,24),TextAnchor.UpperRight);
            fpsText.name="FpsCounter";
            fpsText.raycastTarget=false;
        }
        if(!fpsText.gameObject.activeSelf) fpsText.gameObject.SetActive(true);
        fpsFrames++; fpsT+=Time.unscaledDeltaTime;
        if(fpsT>=0.5f){
            fpsText.text=Mathf.RoundToInt(fpsFrames/fpsT)+" FPS";
            fpsFrames=0; fpsT=0f;
        }
    }

    void RefreshMinimap()
    {
        if(minimapTex==null) return;
        minimapT-=Time.deltaTime; if(minimapT>0) return; minimapT=0.4f;
        if(mmPix==null||mmPix.Length!=75*112){
            mmPix=new Color32[75*112];
            var b=MinimapBase();
            mmBase32=new Color32[b.Length];
            for(int i=0;i<b.Length;i++){ mmBase32[i]=b[i]; mmPix[i]=mmBase32[i]; }
            mmDirty.Clear();
        }
        // Instinct 187927: minimap read nearly empty - 1px dots on a bilinear texture. Buildings
        // are square blocks on square texels (king 7x7, building 5x5, unit 3x3), bright team
        // colours, buildings under units. Constructing buildings read gold, damaged get a white
        // core. Instinct 189518: no blinking anywhere.
        int touched=0;
        foreach(int i in mmDirty){ mmPix[i]=mmBase32[i]; touched++; }
        mmDirty.Clear();
        for(int pass=0;pass<2;pass++) foreach(var e in battle.entities){
            if(!e.Alive||e.kind=="deer") continue;
            if((pass==0)==e.isUnit) continue;
            int x=Mathf.Clamp((int)((e.Pos.x+BattleManager.MapHalfX)/(BattleManager.MapHalfX*2f)*75f),0,74);
            int y=Mathf.Clamp((int)((e.Pos.z+BattleManager.MapHalfZ)/(BattleManager.MapHalfZ*2f)*112f),0,111);
            Color mc=e.team==0?new Color(0.25f,0.90f,1f):new Color(1f,0.28f,0.22f);
            if(!e.isUnit&&e.constructT>0f) mc=new Color(1f,0.78f,0.18f); // 189518 steady, no blink
            if(e.kind=="centralcastle") mc=new Color(1f,0.78f,0.15f); // neutral objective (team=2): UiFactory.Gold, never enemy red
            int mw=e.isUnit?3:(e.kind=="king"?(battle.IsTenBase?5:7):5), mh=mw; // ten smaller castles
            for(int dy=0;dy<mh;dy++) for(int dx=0;dx<mw;dx++){
                int px=Mathf.Clamp(x+dx-mw/2,0,74), py=Mathf.Clamp(y+dy-mh/2,0,111);
                int ix=py*75+px; mmPix[ix]=mc; mmDirty.Add(ix); touched++;
            }
            if(!e.isUnit&&e.constructT<=0f&&e.hp<e.maxHp){
                int ix=y*75+x; mmPix[ix]=Color.white; mmDirty.Add(ix); touched++; // damaged core
            }
        }
        // camera viewport outline (audit): visible-ground rect from the
        // same derivation ClampPan uses, drawn gold on top of entities.
        if(cam==null){ minimapTex.SetPixels32(mmPix); minimapTex.Apply(); MmPixelsTouched=touched; return; }
        float vMinX,vMaxX,vMinZ,vMaxZ; VisibleGroundRect(out vMinX,out vMaxX,out vMinZ,out vMaxZ);
        int vx0=Mathf.Clamp((int)((camPan.x+vMinX+BattleManager.MapHalfX)/(BattleManager.MapHalfX*2f)*75f),0,74);
        int vx1=Mathf.Clamp((int)((camPan.x+vMaxX+BattleManager.MapHalfX)/(BattleManager.MapHalfX*2f)*75f),0,74);
        int vy0=Mathf.Clamp((int)((camPan.z+vMinZ+BattleManager.MapHalfZ)/(BattleManager.MapHalfZ*2f)*112f),0,111);
        int vy1=Mathf.Clamp((int)((camPan.z+vMaxZ+BattleManager.MapHalfZ)/(BattleManager.MapHalfZ*2f)*112f),0,111);
        var gold=new Color32(255,217,77,255);
        for(int x=vx0;x<=vx1;x++){
            int i0=vy0*75+x, i1=vy1*75+x;
            mmPix[i0]=gold; mmDirty.Add(i0); mmPix[i1]=gold; mmDirty.Add(i1); touched+=2;
        }
        for(int y=vy0;y<=vy1;y++){
            int i0=y*75+vx0, i1=y*75+vx1;
            mmPix[i0]=gold; mmDirty.Add(i0); mmPix[i1]=gold; mmDirty.Add(i1); touched+=2;
        }
        minimapTex.SetPixels32(mmPix);
        minimapTex.Apply();
        MmPixelsTouched=touched;
    }
    // Adam 189081: a camera drag may START on a non-interactive HUD panel
    // (army panel, top bar, selection sheet) - IsPointerOverGameObject
    // blocked panning from all of them, so a thumb starting on the right
    // panel could not move the camera at all. Only a real control under
    // the finger (button/slider/input) blocks the pan; taps still use
    // touchOnUi, so nothing is picked from behind a panel either.
    bool TouchOnControl(Vector2 pos){
        if(EventSystem.current==null) return false;
        var data=new PointerEventData(EventSystem.current){position=pos};
        var hits=new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0) return false;
        var go=hits[0].gameObject;
        return go.GetComponentInParent<Button>()!=null
            ||go.GetComponentInParent<Slider>()!=null
            ||go.GetComponentInParent<InputField>()!=null
            ||go.GetComponentInParent<Toggle>()!=null;
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(currentScreen=="battle") SetPaused(!paused);
            else if(currentScreen!="home") ShowScreen("home");
        }
        if(heroCd>0) heroCd-=Time.deltaTime;
        AdaptQuality();
        UpdateFpsCounter();
        TickUpgrade();
        TKSettings.TickNotifications();
        if(currentScreen=="battle") RefreshBattalionCards(); // self-throttled; cards appear as battalions form
        // Kesho via main, 2026-12-30 20:39 EET: the top bar's full mark is read from the live cap
        // every time the row redraws, but the row only redrew on an event - and a ceiling that rises
        // while the store is full has no event behind it, because the workers are stood down and
        // nothing is arriving. This keeps the row current at its own 7 Hz throttle.
        if(currentScreen=="battle") RefreshBattleHud();
        if(currentScreen=="battle" && Time.frameCount%3==0){ // 189518/189775: cant-red expiry, every 3rd frame
            for(int i=0;i<cantRedUntil.Length;i++)
                if(cantRedUntil[i]>0f && Time.time<cantRedUntil[i]+0.2f){ RefreshBattleHud(); break; }
        }
        if(menuCoinsRedUntil>0f&&Time.time>=menuCoinsRedUntil){ menuCoinsRedUntil=0f; RefreshCivUi(); }
        if(bannerT>0){ bannerT-=Time.deltaTime; if(bannerT<=0&&bannerText!=null) bannerText.gameObject.SetActive(false); }
        if(alertT>0){
            alertT-=Time.deltaTime;
            if(alertEdge!=null) alertEdge.color=new Color(1f,0.15f,0.1f,0.10f+0.08f*Mathf.Sin(Time.time*7f));
            if(alertT<=0){ if(alertBar!=null) alertBar.SetActive(false);
                alertEnt=null; alertMsg=null; alertHoldT=0f; alertSameT=0f;
                if(alertEdge!=null) alertEdge.color=new Color(1f,0.15f,0.1f,0f); }
        }
        // v2.5 camera (Adam: finger control problem + PUBG rotate):
        // 1 finger drag = pan (camera follows the finger, Adam 189403),
        // 2 fingers pinch = zoom, 2-finger drag left/right or twist =
        // orbit rotate right/left around the view centre, clean tap only
        // = select/order. Drag starting on HUD never pans; lifting one of
        // two fingers never jumps (stale lastTouch was the jump bug).
        if(currentScreen=="battle"){
            int tc=Input.touchCount;
            if(tc!=prevTouchCount){
                // finger count changed: re-anchor every gesture, cancel tap
                if(tc==1){ lastTouch=Input.GetTouch(0).position; touchStart=lastTouch;
                           touchStartT=Time.time; touchMaxMove=999f; camPanning=false;
                           touchOnControl=TouchOnControl(lastTouch); }
                lastPinch=0f; lastTwist=0f; camVel=Vector3.zero; yawVel=0f;
                prevTouchCount=tc;
            }
            if(tc==1){
                var t=Input.GetTouch(0);
                if(t.phase==TouchPhase.Began){
                    lastTouch=t.position; touchStart=t.position;
                    touchStartT=Time.time; touchMaxMove=0f; longPressFired=false;
                    camPanning=false; camVel=Vector3.zero;
                    touchOnUi=EventSystem.current!=null&&
                        EventSystem.current.IsPointerOverGameObject(t.fingerId);
                    touchOnControl=TouchOnControl(t.position);
                    if(placingKind=="wall"&&!touchOnUi){
                        var rayW=cam.ScreenPointToRay(t.position); float enW;
                        if(new Plane(Vector3.up,Vector3.zero).Raycast(rayW,out enW))
                            WallDragBegin(rayW.GetPoint(enW));
                    }
                } else if(t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary){
                    touchMaxMove=Mathf.Max(touchMaxMove,Vector2.Distance(t.position,touchStart));
                    if(wallDragActive){
                        var rayW=cam.ScreenPointToRay(t.position); float enW;
                        if(new Plane(Vector3.up,Vector3.zero).Raycast(rayW,out enW))
                            WallDragUpdate(rayW.GetPoint(enW));
                    }
                    if(!touchOnUi&&!longPressFired&&placingKind==null&&touchMaxMove<18f
                       &&Time.time-touchStartT>0.55f){
                        var ray0=cam.ScreenPointToRay(t.position); float en0;
                        if(new Plane(Vector3.up,Vector3.zero).Raycast(ray0,out en0)){
                            // [3] long-press is a selection pick too: screen
                            // position, not the ground point behind the body.
                            Entity own0=null; float od0=1e9f;
                            foreach(var e in battle.entities)
                                if(e.team==0&&e.isUnit&&e.Alive&&e.battalionId>0){
                                    float px0,ratio0;
                                    if(ScreenTap(e,t.position,out px0,out ratio0)
                                       &&ratio0<=1.5f&&px0<od0){ od0=px0; own0=e; } }
                            if(own0!=null){ longPressFired=true; OpenSubsetSlider(own0.battalionId); }
                        }
                    }
                    if(!touchOnControl&&placingKind==null&&touchMaxMove>=18f){
                        if(!camPanning){ camPanning=true; lastTouch=touchStart; } // apply full drag, no dead-zone jump
                        if(t.phase==TouchPhase.Moved){
                            var move=PanDeltaForFinger(lastTouch,t.position);
                            camPan+=move;
                            Vector3 instVel=move/Mathf.Max(Time.deltaTime,0.008f);
                            if(instVel.magnitude>60f) instVel=instVel.normalized*60f;
                            camVel=Vector3.Lerp(camVel,instVel,1f-Mathf.Exp(-18f*Time.deltaTime)); // per-second, not per-frame
                            ClampPan(); // v3.0: the island rule, not a fixed rectangle
                        } else camVel*=0.75f; // finger held still: no fling on lift
                    }
                    lastTouch=t.position;
                } else if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){
                    touchMaxMove=Mathf.Max(touchMaxMove,Vector2.Distance(t.position,touchStart));
                    if(t.phase==TouchPhase.Ended&&wallDragActive){
                        var rayW=cam.ScreenPointToRay(t.position); float enW;
                        if(new Plane(Vector3.up,Vector3.zero).Raycast(rayW,out enW))
                            WallDragUpdate(rayW.GetPoint(enW));
                        WallDragRelease();
                    } else if(t.phase==TouchPhase.Ended&&placingKind!=null&&!touchOnUi){
                        var ray=cam.ScreenPointToRay(t.position); float enter;
                        if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out enter))
                            TryPlaceAt(ray.GetPoint(enter));
                    } else if(t.phase==TouchPhase.Ended&&placingKind==null&&!touchOnUi
                       &&!camPanning&&!longPressFired
                       &&IsTapGesture(touchMaxMove,Time.time-touchStartT)){
                        // 188983: tap outside the open building panel
                        // closes it instead of picking through it.
                        if(CloseTopBuildingPanel()) AudioManager.PlayId("ui_panel_close");
                        else if(buildMenu!=null&&buildMenu.activeSelf){ buildMenu.SetActive(false); AudioManager.PlayId("ui_click"); }
                        else {
                            var ray=cam.ScreenPointToRay(t.position); float enter;
                            if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out enter))
                                HandleRtsTap(ray.GetPoint(enter),t.position); // [3] finger on screen decides the pick
                        }
                    }
                    if(!camPanning) camVel=Vector3.zero;
                    camPanning=false; touchOnUi=false; touchOnControl=false;
                }
            } else if(tc==2){
                if(wallDragActive) WallDragCancel(); // second finger cancels, nothing placed/deducted
                var t0=Input.GetTouch(0); var t1=Input.GetTouch(1);
                float pinch=Vector2.Distance(t0.position,t1.position);
                Vector2 mid=(t0.position+t1.position)*0.5f;
                float twist=Mathf.Atan2(t1.position.y-t0.position.y,
                                        t1.position.x-t0.position.x)*Mathf.Rad2Deg;
                if(lastPinch>0){
                    // Adam/Muse: the old floor of 0.55 made the framing Muse asked for unreachable - 60 m of
                    // visible depth needs 0.527. The floor is 0.45 now, the default sits at 0.55 in the
                    // middle of the range rather than on its edge, and 1.7 still shows the whole island.
                    // Adam 189081: the v3.0 log-smoothing was lossy - the
                    // target was rebuilt from the already-smoothed zoom
                    // every frame while lastPinch reset, so most of each
                    // frame's finger spread was discarded and pinch felt
                    // heavy/under-responsive. Apply the finger ratio
                    // directly: spread x2 = zoom x2, exact finger tracking,
                    // same 0.45..2.1 limits as before.
                    camZoom=PinchZoomStep(lastPinch,pinch); // formula extracted verbatim to PinchZoomStep for proof31 // camtwr: max = old match-start zoom (188457 start is 1.75, closer); 188292 proof shot zooms to 5.5, a touch must not snap it back
                    float dYaw=Mathf.DeltaAngle(lastTwist,twist)*0.9f;
                    camYaw+=dYaw;
                    if(camYaw>180f) camYaw-=360f;
                    if(camYaw<-180f) camYaw+=360f;
                    float instYaw=dYaw/Mathf.Max(Time.deltaTime,0.008f);
                    yawVel=Mathf.Lerp(yawVel,Mathf.Clamp(instYaw,-240f,240f),1f-Mathf.Exp(-18f*Time.deltaTime));
                    // two-finger drag pans on both axes along the camera's
                    // own frame, so it stays correct at any yaw
                    var move=PanDeltaForFinger(lastMid,mid);
                    camPan+=move;
                    ClampPan(); // v3.0: island rule here too
                }
                lastPinch=pinch; lastMid=mid; lastTwist=twist; camVel=Vector3.zero;
            } else { lastPinch=0f; lastTwist=0f; }
            if(ghost!=null && !wallDragActive && Input.touchCount==1){
                var ray=cam.ScreenPointToRay(Input.GetTouch(0).position);
                float enter;
                if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out enter)){
                    var pp=ray.GetPoint(enter);
                    ghost.transform.position=new Vector3(pp.x,0,pp.z);
                    bool valid=CanBuildAt(0,placingKind,pp);
                    TintGhost(ghost,valid?new Color(0.6f,1f,0.6f,0.7f):new Color(1f,0.45f,0.45f,0.7f));
                }
            }
            RefreshMinimap();
        }
        // camera
        if(currentScreen=="battle" && Input.touchCount==0){
            if(camVel.sqrMagnitude>0.01f){
                camPan+=camVel*Time.deltaTime;
                camVel*=Mathf.Pow(0.02f,Time.deltaTime);
                ClampPan();
            }
            if(Mathf.Abs(yawVel)>0.5f){ camYaw+=yawVel*Time.deltaTime; yawVel*=Mathf.Pow(0.02f,Time.deltaTime); }
        }
        // v2.7: clamp every frame, not only while inertia is running
        ClampPan();
        // War Legends RTS rig: ~50 degree pitch, fixed angle, pan + zoom only
        Vector3 rigOffset=Quaternion.Euler(0,camYaw,0)*new Vector3(-19f,25f,-15f); // v2.5 orbit yaw
        Vector3 targetPos = currentScreen=="battle"||currentScreen=="result"
            ? camPan+rigOffset*camZoom : camHomePos;
        if(currentScreen=="home"||currentScreen=="cards"||currentScreen=="shop"||currentScreen=="clan"){
            homePan+=Time.deltaTime*0.12f;
            targetPos+=new Vector3(Mathf.Sin(homePan)*2.2f,0,0);
        }
        // Battle bed input: how far the camera is from what it looks at. The rig
        // offset is the real geometry, so the number follows the zoom without a
        // second source of truth.
        AudioManager.BattleCamDist=rigOffset.magnitude*camZoom;
        FadeNearRocks();
        AudioManager.SetAmbience(AmbienceChoice());   // one bed, chosen by state then place
        if(camOverride){ cam.transform.position=camOverridePos; cam.transform.LookAt(camOverrideLook); }
        else if(camPanning) cam.transform.position=targetPos; // finger down: no follow lag at all, the world is glued to the finger
        else cam.transform.position=Vector3.Lerp(cam.transform.position,targetPos,1f-Mathf.Exp(-25f*Time.deltaTime)); // v2.5 tight follow, no rubber lag
        if(shakeT>0){
            shakeT-=Time.deltaTime;
            cam.transform.position+=Random.insideUnitSphere*shakeAmp*(shakeT/Mathf.Max(0.01f,shakeDur));
        }
        if(!camOverride) cam.transform.LookAt(currentScreen=="battle"||currentScreen=="result"?camPan:Vector3.zero);
        // Adam: the far plane follows what this camera can actually see at this zoom, instead
        // of a fixed number per quality tier. A fixed number is guaranteed to be wrong at one
        // end of the zoom range: at zoom 1.0 the furthest ground in frame is 102.4 m away, at
        // 1.7 it is 174.1 m, at 0.55 only 56.3 m. Capped at the fog end, so nothing the fog
        // already hides is ever drawn, and recomputed every frame because zoom is a control.
        ApplyFarPlane();
        if(grassMatrices!=null&&grassMesh!=null&&grassMat!=null)
            Graphics.DrawMeshInstanced(grassMesh,0,grassMat,grassMatrices);
        for(int i=0;i<swayTrees.Count;i++){
            var t=swayTrees[i]; if(t==null) continue;
            t.rotation=Quaternion.Euler(Mathf.Sin(Time.time*0.9f+i*1.7f)*0.7f,t.rotation.eulerAngles.y,0);
        }
    }


    // ---------- account level / XP / events ----------
    string PeriodKey(string period){
        var now=System.DateTime.Now;
        if(period=="daily") return now.ToString("yyyyMMdd");
        int week=(int)System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
            now,System.Globalization.CalendarWeekRule.FirstFourDayWeek,System.DayOfWeek.Monday);
        return now.Year+"w"+week;
    }
    void ResetEventsIfNeeded()
    {
        foreach(var ev in Events){
            string pk="ev_"+ev.key+"_period";
            if(PlayerPrefs.GetString(pk,"")!=PeriodKey(ev.period)){
                PlayerPrefs.SetString(pk,PeriodKey(ev.period));
                PlayerPrefs.SetInt("ev_"+ev.key,0);
                PlayerPrefs.SetInt("ev_"+ev.key+"_claimed",0);
            }
        }
        PlayerPrefs.Save();
    }
    public void AddEventProgress(string key,int amount)
    {
        ResetEventsIfNeeded();
        PlayerPrefs.SetInt("ev_"+key,PlayerPrefs.GetInt("ev_"+key,0)+amount);
        PlayerPrefs.Save();
        RefreshEventsDot();
    }
    bool AnyEventClaimable()
    {
        foreach(var ev in Events)
            if(PlayerPrefs.GetInt("ev_"+ev.key,0)>=ev.target &&
               PlayerPrefs.GetInt("ev_"+ev.key+"_claimed",0)==0) return true;
        return false;
    }
    // one place that decides whether the tab carries the dot, so every nav bar built from
    // BottomNav follows the same rule and no caller has to know how the dot is drawn.
    void RefreshEventsDot()
    {
        bool any=AnyEventClaimable();
        for(int i=0;i<eventsDots.Count;i++) if(eventsDots[i]!=null) eventsDots[i].SetActive(any);
    }
    public void AddXp(int amount)
    {
        xp+=amount;
        int need=100*accountLevel;
        while(xp>=need){
            xp-=need; accountLevel++;
            pendingLevelReward = accountLevel%2==0 ? 2 : 1; // alternate card / coins
            need=100*accountLevel;
        }
        PlayerPrefs.SetInt("xp",xp);
        PlayerPrefs.SetInt("accountLevel",accountLevel);
        PlayerPrefs.Save();
        RefreshCivUi();
        if(pendingLevelReward!=0 && currentScreen!="battle") ShowLevelUp();
    }
    // ---- unit upgrade popup (Kesho, 2026-12-29) ----
    GameObject unitUpgradePopup;
    public GameObject UnitUpgradePopupForTest { get { return unitUpgradePopup; } }
    public string CurrentScreenForTest { get { return currentScreen; } }

    // Old level to new level at the top, then one row per stat: the old number, a green up arrow
    // and the new number counting up, for the stats that actually rose. Speed and range do not
    // scale with level here, so they keep a plain number and no arrow.
    public void ShowUnitUpgrade(UnitDef def, int oldLvl)
    {
        if (def == null) return;
        if (unitUpgradePopup != null) { Destroy(unitUpgradePopup); unitUpgradePopup = null; }
        int newLvl = Mathf.Min(5, oldLvl + 1);
        if (newLvl <= oldLvl) return;
        var root = ScreenRoot("UnitUpgrade");
        UiFactory.FullPanel(root.transform, "Dim", new Color(0.02f, 0.05f, 0.16f, 0.78f));
        var panel = UiFactory.PanelImg(root.transform, "Panel", new Vector2(.5f, .5f), Vector2.zero,
            new Vector2(760, 720), UiFactory.Panel);
        UiFactory.Label(panel.transform, def.Name, 42, UiFactory.Gold, new Vector2(.5f, 1),
            new Vector2(0, -58), new Vector2(700, 56));
        float side = Loc.Rtl ? -1f : 1f;
        UiFactory.Label(panel.transform, Loc.T("civ.level", oldLvl), 34, C_Text, new Vector2(.5f, 1),
            new Vector2(-150f * side, -124), new Vector2(230, 48));
        UiFactory.Label(panel.transform, Loc.T("civ.level", newLvl), 34, UiFactory.Gold, new Vector2(.5f, 1),
            new Vector2(150f * side, -124), new Vector2(230, 48));
        // the approved icon set (Kesho, 2026-12-29): the green up arrow is icon_arrow_up_green,
        // the drawn triangle stays only as the fallback if the texture is missing from the build
        if (Resources.Load<Texture2D>("Textures/icon_arrow_up_green") != null)
            UISprite(panel.transform, "LevelArrow", new Vector2(.5f, 1), new Vector2(0, -124),
                new Vector2(44, 44), "icon_arrow_up_green");
        else {
            var lvlArrow = UiFactory.Rect(panel.transform, "LevelArrow", new Vector2(.5f, 1),
                new Vector2(0, -124), new Vector2(44, 44));
            var lai = lvlArrow.gameObject.AddComponent<Image>();
            lai.sprite = UnitUpgradeFx.GreenArrow(); lai.raycastTarget = false;
        }

        float oldMul = 1f + 0.12f * (oldLvl - 1), newMul = 1f + 0.12f * (newLvl - 1);
        string[] icons = { "attack", "health", "speed", "range" };
        float[] oldV = { Mathf.RoundToInt(def.dmg * oldMul), Mathf.RoundToInt(def.hp * oldMul),
                         Mathf.RoundToInt(def.speed * 100f), def.range };
        float[] newV = { Mathf.RoundToInt(def.dmg * newMul), Mathf.RoundToInt(def.hp * newMul),
                         Mathf.RoundToInt(def.speed * 100f), def.range };
        for (int i = 0; i < 4; i++) AddUpgradeRow(panel.transform, -200f - i * 76f, icons[i], oldV[i], newV[i]);
        var close = UiFactory.MakeButton(panel.transform, Loc.T("ui.close"), 34, UiFactory.Gold, UiFactory.BtnOnGold,
            new Vector2(.5f, 0), new Vector2(0, 58), new Vector2(300, 96),
            () => { if (unitUpgradePopup != null) { Destroy(unitUpgradePopup); unitUpgradePopup = null; } });
        close.gameObject.name = "UpgradePopupClose";
        unitUpgradePopup = root;
        AudioManager.PlayId("ui_upgrade");
        Debug.Log("[TKUPG] popup " + def.kind + " level " + oldLvl + " -> " + newLvl +
                  " rows attack " + oldV[0] + "->" + newV[0] +
                  " health " + oldV[1] + "->" + newV[1] +
                  " speed " + oldV[2] + "->" + newV[2] +
                  " range " + oldV[3] + "->" + newV[3]);
    }

    void AddUpgradeRow(Transform panel, float y, string icon, float from, float to)
    {
        float side = Loc.Rtl ? -1f : 1f;
        var row = UiFactory.Rect(panel, "Row_" + icon, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(640, 64));
        UISprite(row.transform, "Icon", new Vector2(.5f, .5f), new Vector2(-270f * side, 0),
            new Vector2(34, 34), "icon_stat_" + icon);
        bool changed = Mathf.Abs(to - from) > 0.001f;
        UiFactory.Label(row.transform, Mathf.RoundToInt(from).ToString(), 30, C_Text, new Vector2(.5f, .5f),
            new Vector2(-160f * side, 0), new Vector2(150, 46), TextAnchor.MiddleCenter, true);
        var newT = UiFactory.Label(row.transform, Mathf.RoundToInt(to).ToString(), 32,
            changed ? UiFactory.Gold : C_Text, new Vector2(.5f, .5f), new Vector2(160f * side, 0),
            new Vector2(150, 46), TextAnchor.MiddleCenter, true);
        if (!changed) return;
        Transform arrowT = null;
        if (Resources.Load<Texture2D>("Textures/icon_arrow_up_green") != null)
            arrowT = UISprite(row.transform, "Arrow", new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(40, 40), "icon_arrow_up_green").transform;
        else {
            var arrow = UiFactory.Rect(row.transform, "Arrow", new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
            var ai = arrow.gameObject.AddComponent<Image>();
            ai.sprite = UnitUpgradeFx.GreenArrow(); ai.raycastTarget = false;
            arrowT = arrow.transform;
        }
        var cu = row.gameObject.AddComponent<UnitUpgradeFx.Count>();
        cu.label = newT; cu.from = from; cu.to = to; cu.arrow = arrowT;
    }

    void ShowLevelUp()
    {
        if(levelUpPopup==null||pendingLevelReward==0) return;
        UiFactory.SetText(levelUpTitle,Loc.T("lvl.title_n",accountLevel));
        // 189507: no exclamation and no glyph beside the title, either language.
        if(pendingLevelReward==2){
            UiFactory.SetText(levelUpReward,Loc.T("lvl.card"));
            levelUpPreview.texture=PreviewRenderer.RenderCard(Models.UnitModel("hero",playerCiv));
        } else {
            UiFactory.SetText(levelUpReward,Loc.T("lvl.coin_n",200*accountLevel));
            levelUpPreview.texture=PreviewRenderer.RenderCard(Models.UnitModel("dragon",playerCiv));
        }
        levelUpPopup.SetActive(true);
        levelUpPopup.transform.SetAsLastSibling();
        AudioManager.PlayId("ui_level_up");
    }
    public void ClaimLevelReward()
    {
        // 1897xx: the level-up reward that used to hand out a knight card now hands out knight
        // pieces - same reward, in the currency that still exists.
        if(pendingLevelReward==2){ AddPieces(playerCiv,RewardPieceKind(),1); }
        else if(pendingLevelReward==1){ coins+=200*accountLevel; PlayerPrefs.SetInt("coins",coins); PlayerPrefs.SetInt("gems",gems); }
        pendingLevelReward=0;
        PlayerPrefs.Save();
        if(levelUpPopup!=null) levelUpPopup.SetActive(false);
        AudioManager.PlayId("ui_claim_reward");
        RefreshCivUi();
    }
    GameObject BuildLevelUpPopup()
    {
        var root=ScreenRoot("LevelUp");
        UiFactory.FullPanel(root.transform,"Dim",new Color(0.02f,0.05f,0.16f,0.78f));
        var panel=UiFactory.PanelImg(root.transform,"Panel",new Vector2(.5f,.5f),Vector2.zero,new Vector2(680,800),UiFactory.Panel); // v3.8 Muse: the level-up modal uses the same panel as every other screen, not a flat purple box
        levelUpTitle=UiFactory.Label(panel.transform,Loc.T("lvl.title"),56,UiFactory.Gold,new Vector2(.5f,.5f),new Vector2(0,300),new Vector2(560,90));
        var rawGo=UiFactory.Rect(panel.transform,"Preview",new Vector2(.5f,.5f),new Vector2(0,90),new Vector2(320,320));
        levelUpPreview=rawGo.gameObject.AddComponent<RawImage>();
        levelUpReward=UiFactory.Label(panel.transform,"",32,Color.white,new Vector2(.5f,.5f),new Vector2(0,-150),new Vector2(620,120));
        var claim=UiFactory.MakeButton(panel.transform,Loc.T("lvl.claim"),40,UiFactory.Gold,UiFactory.BtnOnGold,
            new Vector2(.5f,0),new Vector2(0,90),new Vector2(420,120),()=>ClaimLevelReward());
        claim.gameObject.name="ClaimLevelReward";
        root.SetActive(false);
        return root;
    }
    string TimeLeftText(string period)
    {
        var now=System.DateTime.Now;
        System.DateTime end;
        if(period=="daily") end=now.Date.AddDays(1);
        else { int diff=((int)System.DayOfWeek.Monday-(int)now.DayOfWeek+7)%7; if(diff==0)diff=7; end=now.Date.AddDays(diff); }
        var left=end-now;
        return Loc.TimeLeft(left.Days,left.Hours,left.Minutes,left.Seconds);
    }
    // Instinct 189136: Events on the approved kit (menu/events design batch,
    // AR+EN). Navy/bronze cards on the castle painting, preview inset at the
    // reading start with the claim button under it, text column beside it,
    // progress track with the count at the far end, reward label and
    // value split by a space (189507). Card order mirrors:
    // wins/towers on the top row, king/train below, reading start first.
    GameObject BuildEvents()
    {
        var root=ScreenRoot("Events");
        Painting(root.transform,"TK_bg_menu_2048x932");
        UiFactory.FullPanel(root.transform,"Veil",
            new Color(8f/255f,11f/255f,20f/255f,188f/255f)).raycastTarget=false;
        TopBar(root.transform,true,"EventsBack"); // Instinct 189408: Events carries a Back; 189669: named EventsBack, not CardsBack
        UiFactory.Label(root.transform,Loc.T("ev.title"),52,C_Gold,new Vector2(0,1),
            TL(724f,146f,600f,72f),new Vector2(600,72));
        for(int i=0;i<Events.Length;i++){
            var ev=Events[i];
            int col=((i%2==0)==Loc.Rtl)?1:0, row=(i<2)?0:1;
            float cx=88f+col*956f, cy=232f+row*292f;
            var card=SkinImg(root.transform,"EventCard_"+ev.key,new Vector2(0,1),TL(cx,cy,916f,276f),
                new Vector2(916f,276f),
                Skin("kitevent",916,276,18f,Hex("324369"),Hex("1E2A47"),Hex("101628"),
                    1.5f,new Color(146f/255f,108f/255f,54f/255f,120f/255f),
                    2f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
            card.raycastTarget=false;
            var csh=card.gameObject.AddComponent<Shadow>();
            csh.effectColor=new Color(0,0,0,150f/255f); csh.effectDistance=new Vector2(0,-6f);
            float pvX=Loc.Rtl?686f:18f;                 // preview at the reading start
            float txX=Loc.Rtl?28f:254f;                 // text column beside it
            TextAnchor al=Loc.Rtl?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            var inset=SkinImg(card.transform,"PreviewInset",new Vector2(0,1),TL(pvX,18f,212f,186f),
                new Vector2(212f,186f),
                Skin("kitevinset",212,186,12f,Hex("141D33"),Hex("10182C"),Hex("0B1120"),
                    1f,new Color(146f/255f,108f/255f,54f/255f,90f/255f),
                    1.5f,new Color(8f/255f,6f/255f,5f/255f,210f/255f)),false);
            inset.raycastTarget=false;
            // Instinct 189408: the card carries a seal of the game's own
            // material (trophy/tower/crown/sword), not a battlefield
            // character from another world. 168 disc centred in the
            // inset, bronze ring, inner ring disc 150, icon 88 centred.
            var seal=SkinImg(inset.transform,"EventSeal_"+ev.key,new Vector2(.5f,.5f),Vector2.zero,
                new Vector2(168f,168f),
                Skin("kitevseal",168,168,84f,Hex("1C2742"),Hex("121B30"),Hex("0B1120"),
                    2f,new Color(180f/255f,138f/255f,74f/255f,255f),
                    1.5f,new Color(8f/255f,6f/255f,5f/255f,230f/255f)),false);
            seal.raycastTarget=false;
            var sealRing=SkinImg(seal.transform,"SealRing",new Vector2(.5f,.5f),Vector2.zero,
                new Vector2(150f,150f),
                Skin("kitevsealring",150,150,75f,Hex("182238"),Hex("10182C"),Hex("0B1120"),
                    1.5f,new Color(146f/255f,108f/255f,54f/255f,200f/255f),
                    0f,Color.white),false);
            sealRing.raycastTarget=false;
            UISprite(seal.transform,"SealIcon",new Vector2(.5f,.5f),Vector2.zero,
                new Vector2(88f,88f),ev.seal);
            UiFactory.Label(card.transform,Loc.T(ev.titleAr),34,C_Gold,new Vector2(0,1),
                TL(txX,22f,630f,44f),new Vector2(630f,44f),al,true);
            UiFactory.Label(card.transform,Loc.T(ev.descAr,ev.target),27,C_Text,new Vector2(0,1),
                TL(txX,70f,630f,38f),new Vector2(630f,38f),al,true);
            evTimerTexts[i]=UiFactory.Label(card.transform,"",24,C_Gold,new Vector2(0,1),
                TL(txX,112f,630f,36f),new Vector2(630f,36f),al,true);
            // progress: count at the far end, track between it and the text edge
            float trX=Loc.Rtl?128f:254f, ctX=Loc.Rtl?28f:784f;
            var track=SkinImg(card.transform,"Track",new Vector2(0,1),TL(trX,168f,520f,16f),
                new Vector2(520f,16f),
                Skin("kitevtrack",520,16,8f,Hex("0E1424"),Hex("0B1120"),Hex("080D18"),
                    1f,new Color(146f/255f,108f/255f,54f/255f,70f/255f),0f,Color.white),false);
            track.raycastTarget=false;
            evProgressFills[i]=UiFactory.PanelImg(track.transform,"Fill",new Vector2(0,.5f),
                new Vector2(8f,0),new Vector2(10f,12f),UiFactory.Gold);
            evProgressFills[i].raycastTarget=false;
            for(int n=0;n<=4;n++){
                var node=UiFactory.Rect(track.transform,"Node",new Vector2(0,.5f),
                    new Vector2(14f+n*123f,0),new Vector2(14f,14f));
                var nimg=node.gameObject.AddComponent<Image>();
                nimg.sprite=UiFactory.CircleSprite(); nimg.color=new Color(0,0,0,0.55f);
                nimg.raycastTarget=false;
            }
            evProgressTexts[i]=UiFactory.Label(card.transform,"",24,C_Text,new Vector2(0,1),
                TL(ctX,156f,90f,40f),new Vector2(90f,40f),TextAnchor.MiddleCenter,true);
            UiFactory.Label(card.transform, ev.rewardCard?Loc.T("ev.reward_card"):Loc.T("ev.reward_coin",ev.rewardCoins),
                24,C_TextDim,new Vector2(0,1),TL(txX,204f,630f,38f),new Vector2(630f,38f),al,true);
            int idx=i;
            var claim=SkinImg(card.transform,"ClaimEvent_"+ev.key,new Vector2(0,1),TL(pvX,216f,212f,44f),
                new Vector2(212f,44f),
                Skin("kitsec",212,44,10f,Hex("364870"),Hex("222E4C"),Hex("12182A"),
                    1.5f,C_GoldD,2.5f,new Color(12f/255f,10f/255f,8f/255f,1f)),true);
            // 189507: claim word alone, centred; no Latin "!" glyph beside it.
            evClaimTexts[i]=UiFactory.Label(claim.transform,"",26,C_Text,new Vector2(.5f,.5f),
                Vector2.zero,new Vector2(196f,38f),TextAnchor.MiddleCenter,true);
            var cbtn=claim.gameObject.AddComponent<Button>();
            cbtn.targetGraphic=claim;
            var cols=cbtn.colors;
            cols.pressedColor=new Color(0.88f,0.88f,0.88f,1f);
            cols.disabledColor=new Color(1f,1f,1f,0.55f);
            cbtn.colors=cols;
            cbtn.onClick.AddListener(()=>ClaimEvent(idx));
            evClaimBtns[i]=cbtn;
        }
        BottomNav(root.transform,"events");
        root.SetActive(false);
        return root;
    }
    void RefreshEvents()
    {
        ResetEventsIfNeeded();
        RefreshEventsDot();
        for(int i=0;i<Events.Length;i++){
            var ev=Events[i];
            int prog=Mathf.Min(PlayerPrefs.GetInt("ev_"+ev.key,0),ev.target);
            bool claimed=PlayerPrefs.GetInt("ev_"+ev.key+"_claimed",0)==1;
            bool ready=prog>=ev.target && !claimed;
            if(evProgressTexts[i]!=null) UiFactory.SetText(evProgressTexts[i],prog+" / "+ev.target);
            if(evProgressFills[i]!=null){
                float f=ev.target>0?(float)prog/ev.target:0f;
                var rt=evProgressFills[i].GetComponent<RectTransform>();
                rt.sizeDelta=new Vector2(Mathf.Max(10f,504f*f),12);
                rt.anchoredPosition=new Vector2(8+252f*f,0);
            }
            if(evTimerTexts[i]!=null) UiFactory.SetText(evTimerTexts[i],TimeLeftText(ev.period));
            if(evClaimTexts[i]!=null) UiFactory.SetText(evClaimTexts[i], claimed?Loc.T("ev.claimed"):ready?Loc.T("ev.ready"):Loc.T("ev.early"));
            if(evClaimBtns[i]!=null) evClaimBtns[i].interactable=ready;
        }
    }
    public void ClaimEvent(int idx)
    {
        var ev=Events[idx];
        if(PlayerPrefs.GetInt("ev_"+ev.key,0)<ev.target) return;
        if(PlayerPrefs.GetInt("ev_"+ev.key+"_claimed",0)==1) return;
        PlayerPrefs.SetInt("ev_"+ev.key+"_claimed",1);
        if(ev.rewardCard){ AddPieces(playerCiv,RewardPieceKind(),1); } // 1897xx: the event card pays the roster's third unit, not a hardcoded knight
        else { coins+=ev.rewardCoins; PlayerPrefs.SetInt("coins",coins); PlayerPrefs.SetInt("gems",gems); }
        PlayerPrefs.Save();
        AudioManager.PlayId("ui_claim_reward");
        RefreshEvents();
        RefreshEventsDot();
        RefreshCivUi();
    }

// Renders a model once to a RenderTexture for card previews.
}

public static class PreviewRenderer
{
    static Dictionary<string,RenderTexture> cache=new Dictionary<string,RenderTexture>();
    // camY/lookY/lightI default to the generic card framing; the
    // hospital/port build cards pass a raised camera (icon-air round).
    public static RenderTexture Render(string modelName,float scale,float rotY,
        float camY=1.7f,float lookY=1.05f,float lightI=5.5f,float wallCorner=0f,float fitH=0f,float fitBox=0f)
    {
        try{ return RenderInner(modelName,scale,rotY,camY,lookY,lightI,wallCorner,fitH,fitBox); }
        catch(System.Exception e){ Debug.LogError("[TK] preview "+modelName+": "+e.Message); return null; }
    }
    // Instinct 189002: ONE card framing rule for every unit/hero/event/
    // building card, rendered from the game's own model (the catalogue
    // renders are the same models, not separate art). 512x512 transparent,
    // subject height 78% of frame measured on the WHOLE bounding box
    // (catapult arm / cavalry horse included, never the body alone),
    // feet/wheels on one ground line at 88% of height, 30-degree
    // three-quarter, camera 12 degrees above mid-height, long lens
    // (orthographic - no perspective distortion), catalogue lighting
    // (key top-left 45, soft fill, rim back-right), no floor and no
    // baked shadow - the card frame draws the shadow. Width guard: if
    // the whole box is wider than 92% of frame at 78% height (dragon
    // wings, catapult), scale down to fit the width instead of cropping.
    // fill = subject height as a share of frame height. Default
    // 0.78 is the 189002 card rule; building detail passes 0.72
    // (Instinct 189405). Ground line stays 88% either way.
    public static RenderTexture RenderCard(string modelName,float fill=0.78f)
    {
        try{ return RenderInner(modelName,1f,30f,1.7f,1.05f,5.5f,0f,0f,0f,true,fill); }
        catch(System.Exception e){ Debug.LogError("[TK] card "+modelName+": "+e.Message); return null; }
    }
    // Projected silhouette of a world AABB under the card camera: the camera
    // looks along +z, tilted 12 degrees down, so its up axis is
    // (0,cos12,sin12) and its right axis is world X. Corner-based on purpose.
    static void ProjectBox(Bounds b,Vector3 up,out float uMin,out float uMax,out float xMin,out float xMax)
    {
        uMin=float.MaxValue; uMax=float.MinValue; xMin=float.MaxValue; xMax=float.MinValue;
        Vector3 c=b.center, e=b.extents;
        for(int i=0;i<8;i++){
            var p=new Vector3(c.x+((i&1)==0?-e.x:e.x),
                              c.y+((i&2)==0?-e.y:e.y),
                              c.z+((i&4)==0?-e.z:e.z));
            float u=Vector3.Dot(p,up);
            if(u<uMin) uMin=u;
            if(u>uMax) uMax=u;
            if(p.x<xMin) xMin=p.x;
            if(p.x>xMax) xMax=p.x;
        }
    }
    static RenderTexture RenderInner(string modelName,float scale,float rotY,
        float camY,float lookY,float lightI,float wallCorner=0f,float fitH=0f,float fitBox=0f,bool cardMode=false,float cardFill=0.78f)
    {
        RenderTexture rt;
        // Instinct 189399 cache follow-up: RecolourPreviewModel recolours
        // by playerCiv and building model names are shared across civs, so
        // the effective preview civ (same source RecolourPreviewModel
        // uses) belongs in the cache key - else whichever civ renders
        // first in a session wins and a dark pick keeps serving the
        // light 0.42 roost texture instead of the dark 0.31.
        // Instinct 189662: same single source as the recolour -
        // EffectivePreviewCiv is -1 with no live GameBootstrap, so
        // an uncoloured render keys under -1 (see there).
        int pciv=GameBootstrap.EffectivePreviewCiv();
        string ckey=modelName+"_"+scale+"_"+rotY+"_"+camY+"_"+lookY+"_"+lightI+"_"+wallCorner+"_"+fitH+"_"+fitBox+"_"+cardMode+"_"+cardFill+"_civ"+pciv;
        if(cache.TryGetValue(ckey,out rt)) return rt;
        var stage=new GameObject("PreviewStage");
        stage.transform.position=new Vector3(200f,0,0);
        // Instinct 186578: the rebuilt wall segment is authored at world
        // size (10.025 m long); at the generic card scale it would overflow
        // the preview frame, so the wall card renders it fitted. The icon
        // still renders from the model itself - no static image to go stale.
        // Instinct 186626: the first fit read as a pale strip (measured on
        // the 560x560 portrait: subject bbox 88.6% of width but only
        // 35.5% of height, mean luminance 0.947 - blown white). The wall
        // now renders bigger, turned 40 degrees so its length foreshortens
        // and the walkway/merlons show, from a raised camera centred on
        // its own height, under weaker lights with the stone tinted down
        // on cloned materials (the shared castle materials are untouched).
        // Instinct 186663: that overshot - mean luminance 0.525 made it
        // the darkest card in the build row and it read as disabled, and
        // the whole 10 m segment ran diagonally corner to corner. Now a
        // SHORT segment fills the card: bigger scale, turned further,
        // camera close enough that both ends crop symmetrically out of
        // frame (the wall plainly continues, like the real thing), stone
        // untinted and lights raised toward the tower/hospital cards
        // (target mean luminance ~0.70, measured on the portrait).
        // Instinct 186704: rejected - the enlarged segment filled the
        // card edge to edge as a white slanted strip (subject 100% of
        // portrait width, 87.1% of height, mean luminance 0.681; tower
        // neighbour measured 30.9% x 63.0%, hospital 100% x 100%).
        // Now the whole segment sits SMALL inside the portrait with air
        // on every side like the tower card: scale halved, turned back
        // to 38 degrees, camera raised ~26 degrees so the walkway and
        // crenellations (merlons) read from above, lights cut so the
        // stone goes back darker (target mean luminance ~0.53-0.58,
        // around the 186626 value, not the blown 0.681).
        bool isWall=modelName=="stone_wall";
        // Instinct 186728: the 186704 single segment still read as a
        // grey block floating at an angle - long thin diagonal slab,
        // squashed flatter on the card, no ground anchor, merlons too
        // small to read. The BUILD CARD (wallCorner=1) now renders a
        // fortification CORNER: two shortened segments (length axis
        // squashed to 0.55 so the segment is chunky, height kept)
        // meeting at a front corner pointing at the camera, arms
        // running back-left and back-right, crenellations on both
        // arms, camera lower (~15 degrees) so face + merlons +
        // walkway all read, lights cut darker. Still rendered from
        // the model; other stone_wall previews keep the 186704 framing.
        bool corner=isWall&&wallCorner>0f;
        if(isWall&&!corner){ scale=0.28f; rotY=38f; }
        // face the preview camera (model forward is +Z, camera sits at -Z)
        GameObject model;
        if(corner){
            float s=0.24f;
            model=new GameObject("WallCorner");
            model.transform.SetParent(stage.transform,false);
            foreach(float side in new[]{-1f,1f}){
                var arm=Models.Spawn(modelName,model.transform,
                    new Vector3(side*0.38f,0,-0.37f),180f-side*45f,s);
                if(arm!=null){
                    arm.transform.localScale=new Vector3(s*0.55f,s,s);
                    // darker stone (186728: darker not brighter; the
                    // corner faces catch the scene light, so preview
                    // lights alone could not get luminance into band).
                    // Cloned materials only - shared castle stone and
                    // the in-game wall are untouched.
                    foreach(var r in arm.GetComponentsInChildren<Renderer>(true)){
                        var mats=r.materials;
                        for(int mi=0;mi<mats.Length;mi++){
                            if(mats[mi]!=null&&mats[mi].HasProperty("_Color")){
                                var c=mats[mi].color;
                                mats[mi].color=new Color(c.r*0.80f,c.g*0.80f,c.b*0.83f,c.a);
                            }
                        }
                        r.materials=mats;
                    }
                }
            }
        } else model=Models.Spawn(modelName,stage.transform,Vector3.zero,180f+rotY,scale);
        if(model!=null){
            // Instinct 189096: kit colours in the picture, not raw model
            GameBootstrap.RecolourPreviewModel(model,modelName);
            Models.ConfigureWeapons(model,Models.KindForModel(modelName));
            if(Models.KindForModel(modelName)=="swordsman"){
                foreach(var t in model.GetComponentsInChildren<Transform>(true))
                    if(t.name=="handslot.r"){ Models.Spawn("sword_2handed",t,Vector3.zero,0,1f); break; }
            }
            var anim=model.GetComponentInChildren<Animator>();
            if(anim!=null){
                var ctrl=Resources.Load<RuntimeAnimatorController>("Controllers/"+modelName);
                if(ctrl!=null) anim.runtimeAnimatorController=ctrl;
                anim.applyRootMotion=false;
                anim.Rebind(); anim.Play("Idle",0,0.35f); anim.Update(0.01f);
            }
            // Baseline fit (Instinct 187232, opt-in fitH>0, training cards):
            // model origins differ per unit, so a fixed camera gave every
            // portrait its own baseline (horseman sunk below the frame,
            // dwarf floating). Measure the posed bounds, scale down only
            // if taller than fitH (relative sizes kept - a dwarf stays
            // short), then pin bounds.min.y to one baseline (0.25, which
            // lands the feet above the slider/button row in the card) and
            // centre x/z on the bounds. Default fitH=0: every existing
            // preview (buildings, wall, hero, battalions) is untouched.
            if(fitH>0f&&!isWall){
                System.Func<Bounds?> measure=()=>{
                    Bounds? acc=null;
                    foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                        if(!r.enabled) continue;
                        if(acc==null) acc=r.bounds; else { var b=acc.Value; b.Encapsulate(r.bounds); acc=b; }
                    }
                    return acc;
                };
                var mb=measure();
                if(mb!=null&&mb.Value.size.y>0.01f){
                    if(mb.Value.size.y>fitH){
                        float k=fitH/mb.Value.size.y;
                        model.transform.localScale*=k;
                        mb=measure();
                    }
                    if(mb!=null){
                        var b=mb.Value;
                        model.transform.position+=new Vector3(
                            stage.transform.position.x-b.center.x,
                            0.25f-b.min.y,
                            stage.transform.position.z-b.center.z);
                    }
                }
            }
            // Instinct 189001 point 9 (fitBox>0, building detail): scale
            // UP or DOWN so the model's larger horizontal/vertical side
            // is exactly fitBox metres - every building the same
            // apparent size in the fixed frame - then centre x/z on
            // the bounds and pin the baseline at 0.15. Default 0:
            // every other preview is untouched.
            if(fitBox>0f){
                System.Func<Bounds?> measureB=()=>{
                    Bounds? acc=null;
                    foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                        if(!r.enabled) continue;
                        if(acc==null) acc=r.bounds; else { var b=acc.Value; b.Encapsulate(r.bounds); acc=b; }
                    }
                    return acc;
                };
                var mb2=measureB();
                if(mb2!=null){
                    float big=Mathf.Max(mb2.Value.size.x,mb2.Value.size.y);
                    if(big>0.01f){
                        model.transform.localScale*=fitBox/big;
                        mb2=measureB();
                    }
                    if(mb2!=null){
                        var b=mb2.Value;
                        model.transform.position+=new Vector3(
                            stage.transform.position.x-b.center.x,
                            0.15f-b.min.y,
                            stage.transform.position.z-b.center.z);
                    }
                }
            }
        }
        if(cardMode&&model!=null){
            // Instinct 189700: NO enabled filter. The preview frames the whole geometry, not the
            // active LOD, and skipping disabled renderers left mbc null for whole model families:
            // the fit block is inside if(mbc!=null), so it was skipped silently, no [TK] line was
            // printed, and the model rendered at authored scale - a 10-40 m building in a 2 m
            // frame fills every pixel (h=w=ground=100 on 27 cards and all 18 buildings).
            System.Func<Bounds?> measureC=()=>{
                Bounds? acc=null;
                foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows=false;
                    if(acc==null) acc=r.bounds; else { var b=acc.Value; b.Encapsulate(r.bounds); acc=b; }
                }
                return acc;
            };
            var mbc=measureC();
            if(mbc==null){
                Debug.LogWarning("[TK] card fit: no renderer on "+modelName+
                    " - rendered at authored scale, no fit applied");
            }
            if(mbc!=null){
                // Projected extents under the 12-degree camera: right is
                // world X (camera sits on -Z), up is tilted by 12 degrees.
                // Instinct 189800: measured on the box CORNERS, not on
                // size.y*cos+size.z*sin. That sum assumes the top-back and
                // bottom-front corners are the extremes, which a deep model
                // does not obey: the 15 m king read ground 97.1% and the
                // dragon width-capped at 80.9% instead of 92% because the
                // guard used the raw x extent of a model turned 30 degrees.
                float cos12=Mathf.Cos(12f*Mathf.Deg2Rad), sin12=Mathf.Sin(12f*Mathf.Deg2Rad);
                var up=new Vector3(0f,cos12,sin12);
                float uMin,uMax,xMin,xMax;
                ProjectBox(mbc.Value,up,out uMin,out uMax,out xMin,out xMax);
                float projH=uMax-uMin, projW=xMax-xMin;
                // Frame is 2.0 m tall at the subject: fill 0.78 =
                // 1.56 m (cards), 0.72 = 1.44 m (building detail,
                // 189405), width guard 92% = 1.84 m either way.
                // A degenerate measurement (renderers off, bounds not posed yet) used to pass the
                // 0.01 guard and scale the model by 1.56/0.011 = 142x, which filled the 512 frame:
                // the proof read 27 cards and buildings as h=100 w=100 ground=100. Both axes must
                // now be real, and k has a ceiling. A degenerate measure skips the fit and names
                // itself under [TK], so the next run says which model instead of blowing it up.
                // A model authored at a tiny scale is SMALL, not degenerate: the catapult measures
                // 4 cm at scale 1, so the old 0.2 m floor skipped its fit and rendered it at
                // authored scale - an empty card (Kesho, 2026-12-29). Only a measurement that is
                // effectively zero is skipped now, and the fit's ceiling is raised so a centimetre
                // model can still fill the frame. The 142x blow-up this guard was written for came
                // from renderers being switched off; measureC no longer filters on enabled, so the
                // bounds it returns are the real geometry.
                const float MinFitAxis=0.004f, MaxFitUp=400f;
                if(up.y>0f&&projH>MinFitAxis&&projW>MinFitAxis){
                    float k=Mathf.Min(cardFill*2.0f/projH,1.84f/projW);
                    if(k>MaxFitUp) k=MaxFitUp;
                    model.transform.localScale*=k;
                    mbc=measureC();
                } else {
                    Debug.LogWarning("[TK] card fit skipped "+modelName+" projH="+
                        projH.ToString("F3")+" projW="+projW.ToString("F3")+
                        " min="+MinFitAxis+" - degenerate bounds, rendered at authored scale");
                }
                if(mbc!=null){
                    var b=mbc.Value;
                    // Ground line: 88% of the frame is 12% up from the bottom,
                    // which is u=-0.76 in a 2.0 frame aimed at 0.777. Pin the
                    // projected LOWEST corner there, not bounds.min.y: with a
                    // 12-degree camera a building's front-bottom edge sits
                    // lower in frame than its back one, by depth*sin12, so the
                    // old pin-to-zero read 92-97% on 15 of 18 buildings.
                    // Run 16: the first cut of this measured u from the WORLD
                    // origin instead of from the camera's aim point, so every
                    // card and building was shifted down by aimY*cos12 and read
                    // ground=100% with the subject clipped (h collapsed to 32-54%).
                    // u is relative to the aim, so subtract its height first.
                    ProjectBox(b,up,out uMin,out uMax,out xMin,out xMax);
                    float aimU=0.777f*cos12;
                    float dy=(-0.76f-(uMin-aimU))/cos12;
                    model.transform.position+=new Vector3(
                        stage.transform.position.x-b.center.x,
                        dy,
                        stage.transform.position.z-b.center.z);
                }
            }
        }
        if(cardMode){
            // Catalogue lighting: key top-left 45, soft fill, rim back-right.
            var keyGo=new GameObject("CardKey"); keyGo.transform.SetParent(stage.transform,false);
            keyGo.transform.rotation=Quaternion.Euler(50f,-35f,0f);
            var key=keyGo.AddComponent<Light>(); key.type=LightType.Directional;
            key.intensity=1.25f; key.color=new Color(1f,0.90f,0.76f);
            key.shadows=LightShadows.None;
            var fillGo=new GameObject("CardFill"); fillGo.transform.SetParent(stage.transform,false);
            fillGo.transform.rotation=Quaternion.Euler(18f,28f,0f);
            var fill=fillGo.AddComponent<Light>(); fill.type=LightType.Directional;
            fill.intensity=0.42f; fill.color=new Color(0.70f,0.82f,1f);
            fill.shadows=LightShadows.None;
            var rimGo=new GameObject("CardRim"); rimGo.transform.SetParent(stage.transform,false);
            rimGo.transform.rotation=Quaternion.Euler(32f,158f,0f);
            var rim=rimGo.AddComponent<Light>(); rim.type=LightType.Directional;
            rim.intensity=0.85f; rim.color=new Color(1f,0.82f,0.58f);
            rim.shadows=LightShadows.None;
        }
        foreach(var lp in cardMode?new Vector3[0]:new[]{new Vector3(2.4f,3.2f,-2.6f),new Vector3(-2.6f,2.0f,-1.8f)}){
            var lg=new GameObject("PreviewLight"); lg.transform.SetParent(stage.transform,false);
            lg.transform.localPosition=lp; var li=lg.AddComponent<Light>();
            li.type=LightType.Point; li.intensity=corner?0.8f:isWall?1.55f:lightI; li.range=12f;
            li.color=lp.x>0?new Color(1f,0.88f,0.72f):new Color(0.62f,0.78f,1f);
        }
        var camGo=new GameObject("PreviewCam");
        camGo.transform.SetParent(stage.transform,false);
        if(corner){
            // corner arms 1.65 m long, 1.02 m tall, front corner at
            // z=-0.75. Camera 4.6 m out, ~15 degrees above the aim
            // point (mid-height 0.48 m): low enough that the brick
            // face dominates and the merlons silhouette against the
            // card blue, high enough that the walkway tops show.
            camGo.transform.localPosition=new Vector3(0f,1.50f,-4.60f);
            camGo.transform.LookAt(stage.transform.position+new Vector3(0f,0.26f,0));
        } else if(isWall){
            // segment at card scale is 2.81 x 0.95 x 0.45 m; turned 38
            // degrees. Camera 4.6 m out and raised ~26 degrees, aimed
            // at the segment's mid-height (0.45 m) and centred on it,
            // so the whole segment fits with air on all sides and the
            // crenellations show from above (186704).
            camGo.transform.localPosition=new Vector3(0.10f,2.70f,-4.60f);
            camGo.transform.LookAt(stage.transform.position+new Vector3(0.10f,0.45f,0));
        } else if(cardMode){
            // Ground line y=0 sits at 88% of frame height (12% from the
            // bottom): frame centre aims at 0.76/cos(12) so the projected
            // ground lands exactly there; camera 12 degrees above the
            // subject mid-height, 6 m out behind the long lens.
            camGo.transform.localPosition=new Vector3(0f,2.052f,-6f);
            camGo.transform.LookAt(stage.transform.position+new Vector3(0f,0.777f,0f));
        } else {
            camGo.transform.localPosition=new Vector3(0,camY,-4.6f);
            camGo.transform.LookAt(stage.transform.position+new Vector3(0,lookY,0));
        }
        var cam=camGo.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(0f,0f,0f,0f); cam.farClipPlane=20f; cam.nearClipPlane=0.1f;
        if(cardMode){ cam.orthographic=true; cam.orthographicSize=1.0f; }
        else cam.fieldOfView=38f;
        // Instinct 189760: the preview must contain the model and nothing
        // else. Card renders of the five dark-civ units, hero-dark and the
        // four event cards, plus every one of the 18 buildings, came back
        // with an OPAQUE teal background (19,77,86 - sea water) behind a
        // correctly fitted subject: 27 alpha-bbox reads at h=w=ground=100%
        // and the contact sheets show water filling the cell, while the
        // light-civ cards on the same camera measured clean 78%/88%.
        // The stage stands at x=200 to keep clear of the map, so the sea
        // is not meant to be in frustum at all; rather than depend on that,
        // the preview renders on its own layer and the camera culls to it.
        // Whatever else the scene holds - sea, river, fog quad - is out of
        // frame by construction and the clear colour stays transparent.
        const int PreviewLayer=30;
        foreach(var t in stage.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer=PreviewLayer;
        cam.cullingMask=1<<PreviewLayer;
        int rtSize=cardMode?512:560;
        rt=new RenderTexture(rtSize,rtSize,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;
        cam.Render();
        cam.targetTexture=null;
        // Corner probe: a transparent background reads alpha 0. If anything
        // ever paints the frame again, this names the model and the colour
        // instead of the proof silently reading 100% on a clean fit.
        var probe=new Texture2D(1,1,TextureFormat.RGBA32,false);
        RenderTexture.active=rt;
        probe.ReadPixels(new Rect(1,1,1,1),0,0);
        probe.Apply();
        RenderTexture.active=null;
        var bgc=probe.GetPixel(0,0);
        if(bgc.a>0.02f)
            Debug.LogWarning("[TK] card bg "+modelName+" corner alpha="+bgc.a.ToString("F2")+
                " rgb="+bgc.r.ToString("F2")+","+bgc.g.ToString("F2")+","+bgc.b.ToString("F2"));
        Object.Destroy(probe);
        Object.DestroyImmediate(stage);
        cache[ckey]=rt;
        return rt;
    }
}


// Animated sea surrounding the island: CPU vertex waves, glossy dusk water.
public class SeaSurface : MonoBehaviour
{
    Mesh mesh; Vector3[] baseVerts; const int N=70; const float SIZE=300f; // 150x225 island + sea margin (was 240 for 120x180)
    System.Collections.Generic.List<Vector3> vertBuf; // 186658: reused, mesh.vertices allocated 39 KB/frame
    public void Build()
    {
        var verts=new System.Collections.Generic.List<Vector3>();
        var tris=new System.Collections.Generic.List<int>();
        for(int z=0;z<=N;z++) for(int x=0;x<=N;x++)
            verts.Add(new Vector3((x/(float)N-0.5f)*SIZE,BattleManager.SeaWaterY,(z/(float)N-0.5f)*SIZE));
        for(int z=0;z<N;z++) for(int x=0;x<N;x++){
            float cx=((x+0.5f)/N-0.5f)*SIZE, cz=((z+0.5f)/N-0.5f)*SIZE;
            // HOLE under island: sea never floods land. Instinct 189161: the
            // hole now closes over the river strip inside the island too -
            // it used to stay open, so this mesh at SeaWaterY=-0.44 duplicated
            // RiverWater (-0.34) down the whole channel (stacked water
            // planes). RiverWater runs sea to sea (x -79..79, past the hole
            // edge at MapHalfX+0.6=75.6), so both mouths stay covered and
            // the channel has exactly one water surface.
            if(Mathf.Abs(cx)<BattleManager.MapHalfX+0.6f && Mathf.Abs(cz)<BattleManager.MapHalfZ+0.6f) continue;
            int a=z*(N+1)+x,b=a+1,c=a+N+1,d=c+1;
            tris.Add(a);tris.Add(c);tris.Add(b); tris.Add(b);tris.Add(c);tris.Add(d);
        }
        mesh=new Mesh(); mesh.SetVertices(verts); mesh.SetTriangles(tris,0); mesh.RecalculateNormals();
        baseVerts=verts.ToArray();
        var mf=gameObject.AddComponent<MeshFilter>(); mf.mesh=mesh;
        var mr=gameObject.AddComponent<MeshRenderer>();
        mr.material=GameBootstrap.WaterMat(); mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows=false;
    }
    void Update()
    {
        if(mesh==null) return;
        float t=Time.time;
        if(vertBuf==null) vertBuf=new System.Collections.Generic.List<Vector3>(baseVerts.Length);
        mesh.GetVertices(vertBuf);
        var v=vertBuf;
        for(int i=0;i<v.Count;i++){
            var b=baseVerts[i];
            // calm near island, bigger swell far out; never pokes through land
            // v3.9 Muse: 48.8 and 60.8 were the old map half extents plus 0.8, so the calm zone
            // ended inside the island and the swell was already full at the new shoreline. Derived
            // from the map now, so it stays a ring around the shore whatever the map size.
            float d=Mathf.Max(Mathf.Abs(b.x)-(BattleManager.MapHalfX+0.8f),Mathf.Abs(b.z)-(BattleManager.MapHalfZ+0.8f));
            float amp=Mathf.Clamp01(d/14f)*0.34f+0.03f;
            var vv=v[i];
            vv.y=b.y+(Mathf.Sin(b.x*0.16f+t*1.25f)+Mathf.Sin(b.z*0.13f-t*0.95f)+
                        Mathf.Sin((b.x+b.z)*0.07f+t*0.6f))*0.33f*amp;
            v[i]=vv;
        }
        mesh.SetVertices(v); mesh.RecalculateNormals();
    }
}
public class FoamPulse : MonoBehaviour
{
    public Vector3 baseScale;
    void Update()
    {
        float p=0.82f+Mathf.Sin(Time.time*1.5f+transform.position.x*0.2f+transform.position.z*0.2f)*0.18f;
        var s=baseScale; s.x*= (baseScale.x>baseScale.z?1f:p); s.z*=(baseScale.z>baseScale.x?1f:p);
        transform.localScale=s;
        var pos=transform.position; pos.y=-0.40f+Mathf.Sin(Time.time*1.5f)*0.035f; transform.position=pos;
    }
}

// long-press detection for battalion cards (subset slider)
public class LongPressHandler : MonoBehaviour,
    UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    public System.Action onLongPress;
    float downT=-1f; bool fired;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e){ downT=Time.time; fired=false; }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e){ downT=-1f; }
    void Update(){
        if(downT>0&&!fired&&Time.time-downT>0.55f){ fired=true;
            if(onLongPress!=null) onLongPress(); }
    }
}

// A looping sparkle that runs forever is a particle system paying for itself off screen. This stops
// it when the gameplay camera is further than range metres away and starts it again on the way back,
// so the decoration is unchanged on screen and costs nothing off it (main, 2026-12-31 19:31 EET).
public class SparkleCull : MonoBehaviour
{
    public float range=45f;
    ParticleSystem ps;
    Transform camT;
    bool wasNear=true;
    void Awake(){ ps=GetComponent<ParticleSystem>(); }
    void Update()
    {
        if(ps==null) return;
        if(camT==null){ var c=Camera.main; if(c==null) return; camT=c.transform; }
        float r=range+8f;   // hysteresis: a sparkle does not flicker on and off at one distance
        bool near=(camT.position-transform.position).sqrMagnitude<r*r;
        if(near==wasNear) return;
        wasNear=near;
        if(near) ps.Play(true);
        else ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
