using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class UnitDef {
    // the tower shoots TowerRange against the archer range in the unit table, and the banner says the ratio,
    // so the copy cannot drift from the number.
    public const float TowerRange = 17.4f;
    public string kind, nameAr, buildingKind, buildingAr;
    // cost is gone (Instinct, 2026-01-01 12:47 EET, main: "one source of a price is worth more than a
    // tidy struct"). It held 150 for a swordsman while the charge was 40 x 30, and every price the
    // player has ever seen on a card came from the wrong one of the two. PerSoldierCost is the only
    // price now, and WholeBattalionCost is the only way to read what a card charges.
    public float trainTime, hp, dmg, rate, speed, range;
    public bool ranged;
    public float dr;            // damage reduction 0..1; magic bypasses 40% of it (Kesho via main, 07:51 EET)
    public bool magic;          // the dark kingdom's damage is magic
    public float splashRadius;  // metres of area damage where the shot lands; 0 = single target
    public int count = 1; // battalion size
    public string roleAr, strongAr, weakAr;
    // civilization 0 = physical (حضارة الجسد), 1 = magic (حضارة السحر)
    // Kesho via main, 2026-12-31 07:42 EET, speed raised 8% at 07:51 EET: the light kingdom closes the
    // gap faster so it is not shot for free the whole way in. The two kingdoms are not the same numbers in two skins.
    // Light is physical - more health, more damage on one target, better at breaking stone, slower,
    // shorter reach. Dark is magic - less health, less single-target damage, worse against walls,
    // faster, longer reach, and its damage is magic: it ignores most of a target's damage reduction.
    // Both catapults carry area damage: a cannon is a cannon in either kingdom, and the light kingdom
    // was losing every open-field fight because dark was the only side with more than one area
    // weapon (Kesho via main, 2026-12-31 07:52 EET). The magic archer stays single-target: it is the
    // slow, not the area, and dark does not get three area units.
    // dr is damage reduction (0..1); magic bypasses 40% of it (AttackDamage). splashRadius is the
    // radius of the area damage a shot leaves where it lands.
    public static readonly UnitDef[] All = {
        new UnitDef{kind="swordsman",nameAr="unit.swordsman.name",buildingKind="barracks",buildingAr="unit.swordsman.bldg",
            trainTime=3f,hp=240,dmg=70,rate=2.0f,speed=1.512f,range=1.15f,ranged=false,count=4,dr=0.20f,
            roleAr="unit.swordsman.role",strongAr="unit.swordsman.strong",weakAr="unit.swordsman.weak"},
        new UnitDef{kind="archer",nameAr="unit.archer.name",buildingKind="archery",buildingAr="unit.archer.bldg",
            trainTime=3.5f,hp=210,dmg=46,rate=2.2f,speed=1.404f,range=5.4f,ranged=true,count=3,dr=0.10f,
            roleAr="unit.archer.role",strongAr="unit.archer.strong",weakAr="unit.archer.weak"},
        new UnitDef{kind="knight",nameAr="unit.knight.name",buildingKind="knighthall",buildingAr="unit.knight.bldg",
            trainTime=5f,hp=470,dmg=112,rate=2.0f,speed=1.1664f,range=1.25f,ranged=false,count=2,dr=0.35f,
            roleAr="unit.knight.role",strongAr="unit.knight.strong",weakAr="unit.knight.weak"},
        new UnitDef{kind="cavalry",nameAr="unit.cavalry.name",buildingKind="knighthall",buildingAr="unit.cavalry.bldg",
            trainTime=6f,hp=410,dmg=100,rate=1.9f,speed=2.16f,range=1.45f,ranged=false,count=2,dr=0.20f,
            roleAr="unit.cavalry.role",strongAr="unit.cavalry.strong",weakAr="unit.cavalry.weak"},
        new UnitDef{kind="catapult",nameAr="unit.catapult.name",buildingKind="forge",buildingAr="unit.catapult.bldg",
            trainTime=8f,hp=320,dmg=58,rate=4.2f,speed=0.864f,range=11.0f,ranged=true,count=1,dr=0.05f,
            splashRadius=3.0f,
            roleAr="unit.catapult.role",strongAr="unit.catapult.strong",weakAr="unit.catapult.weak"},
    };
    public static readonly UnitDef[] AllMagic = {
        new UnitDef{kind="firemage",nameAr="unit.firemage.name",buildingKind="barracks",buildingAr="unit.firemage.bldg",
            trainTime=4f,hp=175,dmg=40,rate=2.0f,speed=1.34f,range=6.4f,ranged=true,count=2,dr=0.10f,
            magic=true,splashRadius=2.2f,
            roleAr="unit.firemage.role",strongAr="unit.firemage.strong",weakAr="unit.firemage.weak"},
        new UnitDef{kind="magicarcher",nameAr="unit.magicarcher.name",buildingKind="archery",buildingAr="unit.magicarcher.bldg",
            trainTime=3.5f,hp=185,dmg=38,rate=2.1f,speed=1.45f,range=6.2f,ranged=true,count=3,dr=0.10f,
            magic=true,
            roleAr="unit.magicarcher.role",strongAr="unit.magicarcher.strong",weakAr="unit.magicarcher.weak"},
        new UnitDef{kind="shadowknight",nameAr="unit.shadowknight.name",buildingKind="knighthall",buildingAr="unit.shadowknight.bldg",
            trainTime=5f,hp=400,dmg=96,rate=2.1f,speed=1.22f,range=1.30f,ranged=false,count=2,dr=0.35f,
            magic=true,
            roleAr="unit.shadowknight.role",strongAr="unit.shadowknight.strong",weakAr="unit.shadowknight.weak"},
        new UnitDef{kind="darkcavalry",nameAr="unit.darkcavalry.name",buildingKind="knighthall",buildingAr="unit.darkcavalry.bldg",
            trainTime=6f,hp=360,dmg=88,rate=2.0f,speed=2.15f,range=1.50f,ranged=false,count=2,dr=0.20f,
            magic=true,
            roleAr="unit.darkcavalry.role",strongAr="unit.darkcavalry.strong",weakAr="unit.darkcavalry.weak"},
        new UnitDef{kind="darkcatapult",nameAr="unit.darkcatapult.name",buildingKind="forge",buildingAr="unit.darkcatapult.bldg",
            trainTime=8f,hp=290,dmg=50,rate=4.2f,speed=0.85f,range=11.8f,ranged=true,count=1,dr=0.05f,
            magic=true,splashRadius=3.0f,
            roleAr="unit.darkcatapult.role",strongAr="unit.darkcatapult.strong",weakAr="unit.darkcatapult.weak"},
    };
    // ===== the balance derivation base (Kesho via main, 2026-12-31 07:59 EET, Telegram 319212944) =====
    // Every unit that ships is priced off one base and its efficiency has to land in one band. This is
    // a check, not a convention: the proof logs [TKBAL] for every unit and the workflow fails the run
    // on a single [TKBAL] FAIL line, so a unit cannot ship without its derived values appearing.
    // The units that exist today are grandfathered: their numbers were approved before the base and
    // are not re-derived here, which is why the swordsman can sit outside the band and still pass.
    public const float BaseHpPerElixir = 8.0f;    // 1 elixir = 8 effective hp
    public const float BaseDpsPerElixir = 1.20f;  // 1 elixir = 1.20 effective dps
    public const float WorthDr = 1.00f;           // armour is worth its fraction in extra effective hp
    public const float WorthReachPerM = 0.05f;    // each metre of reach beyond melee is worth 5% dps
    public const float WorthSplashPerM = 0.35f;   // each metre of splash radius is worth 35% dps
    public const float WorthMagic = 0.15f;        // magic keeps part of the target's armour out
    public const float MeleeReach = 1.5f;
    public const float EffLowPct = 95f, EffHighPct = 103f;
    static readonly string[] Grandfathered = { "swordsman","archer","knight","cavalry","catapult",
        "firemage","magicarcher","shadowknight","darkcavalry","darkcatapult" };
    public static bool IsGrandfathered(string k){
        foreach(var g in Grandfathered) if(g==k) return true;
        return false;
    }
    public static float HpEffective(UnitDef d){ return d.hp*(1f+WorthDr*d.dr); }
    public static float DpsEffective(UnitDef d){
        float v=d.rate>0f?d.dmg/d.rate:0f;
        v*=1f+WorthReachPerM*Mathf.Max(0f,d.range-MeleeReach);
        v*=1f+WorthSplashPerM*d.splashRadius;
        if(d.magic) v*=1f+WorthMagic;
        return v;
    }
    public static float DerivedPrice(UnitDef d){
        return HpEffective(d)/BaseHpPerElixir + DpsEffective(d)/BaseDpsPerElixir;
    }
    public static float Efficiency(UnitDef d){
        float p=DerivedPrice(d);
        return p>0f?HpEffective(d)*DpsEffective(d)/(p*p):0f;
    }
    // the five text fields hold Loc keys; these read them through the table
    public string Name{ get{ return Loc.T(nameAr); } }
    public string BuildingName{ get{ return Loc.T(buildingAr); } }
    public string Role{ get{ return Loc.T(roleAr); } }
    public string Strong{ get{ return Loc.T(strongAr); } }
    public string Weak{ get{ return Loc.T(weakAr); } }
    public static UnitDef[] DefsFor(int civ){ return civ==1?AllMagic:All; }
    public static string CivName(int civ){ return civ==1?Loc.T("civ.dark"):Loc.T("civ.light"); }
    public static UnitDef Get(string kind){
        foreach(var d in All) if(d.kind==kind) return d;
        foreach(var d in AllMagic) if(d.kind==kind) return d;
        return All[0];
    }
}

public class Entity : MonoBehaviour
{
    public int team; // 0 player blue, 1 cpu red (side: targeting/no-friendly-fire key)
    public int owner=-1; // ten-base 5v5 (Instinct 188171/188178/188274): player 0..9, -1 legacy/neutral.
                         // team stays the side so same-side units never acquire each other;
                         // economy/caps/control move to owner, they are NOT switched yet.
    public string kind; // swordsman/archer/knight/archertower/king/barracks/archery/knighthall
    public bool isUnit, isTower;
    public bool isGate; // Instinct 188278#8: a gate is a wall segment with a gate in it (kind stays "wall"), never a new build-menu building.
    public bool frozen; // Instinct 188278#5: eliminated owner's units/buildings freeze in place (not removed, not neutral).
    public float hp, maxHp, dmg, rate, range, speed;
    public bool ranged, dead, kingActive, kingExposed;
    // the kingdom's damage type and the target's damage reduction (Kesho via main, 2026-12-31 07:42 EET)
    public bool magic; public float dr; public float splashRadius;
    public int lane; // -1 left bridge, +1 right bridge
    public int hunterState; // 0 exit,1 hunt,2 carry home,3 respawn wait
    public Entity deerTarget; public GameObject carriedDeer; public float stateT;
    // Kesho via main, 2026-12-30 20:39 EET: whether this worker is standing down because his store
    // is at its ceiling. Held only so the transition can be logged - the gate itself is recomputed
    // from the live cap every frame, so nothing has to be cleared when the ceiling rises.
    public bool storeStoodDown;
    public bool carriedGolden;
    public float constructT, constructTotal, baseScale=1f;
    public float builderWaitT; // seconds a builder has spent walking to a spot he cannot reach
    public Vector3 vel; public float gaitPhase; public float lastHurtT=-99f;
    // Instinct 188622 (supersedes 188457 ranges): a battalion stepping in
    // one frame at one exact speed reads as an army of copies. Each
    // soldier owns, fixed from spawn for the whole match: a gait phase
    // offset (0..0.7 of a cycle), an individual speed factor (+-3%) and
    // a small lateral slot offset (+-0.1 m, inside the 1.22 m spacing so
    // neighbours never cross). slotPos is the elastic slot-follow point.
    public float gaitRate=1f; public float gaitOffset; public Vector2 pathJitter;
    public float speedVar=1f; public Vector3 slotPos, slotTarget; public bool hasSlotPos;
    public int battalionId=-1; public bool rallying;
    public bool isLeader, joining; public int slot=-1; // v2.2 battalion: leader front, formation slot
    public int animState=-1; public Transform fluid; public float splashT, wakeT, shipAngle; public bool atSea;
    // ships (Kesho, 2026-12-29): a foam trail behind the hull, the sail that billows, and where on
    // the coastline path this ship is heading
    public TrailRenderer wakeTrail; public Transform sail; public Quaternion sailBase; public int seaIdx=-1;
    public BuildingIdle idle;   // the idle driver on this model, if any (catapults have one)
    public bool hasOrder, holdPosition, patrol; public Vector3 orderPos, patrolPos;
    public bool attackOrder; public Vector3 anchorPos; public bool hasAnchor; // v2.5 Adam: attack only on order or defensive range
    // Instinct 186788#3: the objective an attack order was given against,
    // kept apart from target (which a foe in weapon range overwrites).
    // Battalion members restore from Battalion.attackTarget; a lone unit
    // restores from here, so killing the foe it met on the way does not
    // evaporate the order mid-bridge. Only read while attackOrder is set;
    // every path that sets attackOrder also sets this.
    public Entity attackObjective;
    public Entity lastAttacker; public float provokedUntil=-99f; // v2.6: being shot provokes a defensive reply
    public bool downed, inHospital; public float bleedT; public Entity rescueTarget, carriedPatient;
    // Instinct 1897xx (todo-01MANZKJTXGSA9Q1PK9QFNAQWY): the hospital that took this patient in.
    // Without it, "patients" was a team-wide count, so a second hospital read full while empty and
    // its four beds were dead. Set at admission, cleared at discharge and at death.
    public Entity bedAt;
    public int buildingLevel=1; public int garrison; public Entity garrisonTower; public float channelT; public GameObject channelGo, tankGo;
    // v3.9.8: the channel is a real dug channel now, so the entity owns its water segments and the
    // cliff gap it cut, and both are undone when the station falls.
    public System.Collections.Generic.List<GameObject> channelWaterSegs; public float channelX; public int channelSide;
    // the builder's own path to the corner he builds from (main, 2026-12-31 10:32 EET), and the timer
    // that says a unit's ordered move has been stopped by a building long enough to answer it
    public System.Collections.Generic.List<Vector3> buildPath; public int buildPathIx; public Vector3 buildPathTarget; public float buildStuckT;
    // The walker's own route (main, 2026-01-01 13:31 EET: every unit that walks finds its own path,
    // and Kesho named the woodcutter because he simply stops when something appears across his route).
    // Only the builder held a path; every other walker steered straight and, when blocked, sidestepped
    // three times and stood still. These fields are the route a walker holds, the goal it was asked
    // for, the throttle that keeps the blocked test off the per-frame path, and the give-up latch.
    public System.Collections.Generic.List<Vector3> routePath; public int routeIx; public Vector3 routeGoal;
    public float routeReqT; public int routeTries; public bool routeGaveUp;
    public float blockedT;
    public float buildLogT;
    public float buildRouteT; public Vector3 buildRoutePos; // one-second route line: what he is walking to and how far he actually got
    public GameObject selRing; public GameObject teamRing;
    public TextMesh infoLabel; public GameObject infoBg;
    public GameObject shieldBubble; public float shieldFlashT; public float shieldCooldownT; // gfx4b hit-flash + 188440 re-trigger cooldown
    public UnitDef def;
    public Animator anim;
    public UnitAnimator uanim; // anim-only hook: null when the model has no valid humanoid avatar
    public float attackCd, deathT;
    public float releaseT; // perf (b): seconds since death, for dead-entity release
    public Entity target;
    public Entity targetCache; public float targetCacheAt; // AcquireTarget's answer, reused for TargetRefresh seconds
    public Transform barRoot; public MeshRenderer barFg; public Transform barFgT;
    public float radius = 0.55f;
    public float footprintHalfX, footprintHalfZ; // measured building rect (castle 34x30); scale-fix: every building
    public int civ; // faction model actually loaded (0 light, 1 dark)
    public float modelTopY; // measured model top rel. origin (garrison/wall-mark height)
    public float platformY; // archertower archer-platform top rel. origin (Instinct 186450)
    public GameObject model;
    // v2.3 cavalry rig (Adam: horse slid with no movement, came backwards):
    // procedural gallop drives every joint in LateUpdate, after the Animator
    public Transform cavBody,cavNeck,cavTail,cavRider,cavTorso,cavHead,cavArmL,cavArmR;
    public Transform[] cavLegs,cavKnees;
    public Quaternion cavBodyQ,cavNeckQ,cavTailQ,cavTorsoQ,cavHeadQ,cavArmLQ,cavArmRQ;
    public Quaternion[] cavLegQ,cavKneeQ;
    public Vector3 cavBodyP,cavRiderP;
    public float cavPhase,cavAmp; public bool cavRigReady;
    public Vector3 prevPos; public float groundY; public int groundFrame=-1; // v2.3 bridge ramp continuity
    public float stuckT; public Vector3 stuckPos; public float avoidSide; public int stuckN; public bool needsClamp; // v2.4 obstacle avoidance
    // v2.3 Adam: rig/animation for ALL models, every body part natural.
    // Pivot empties from Blender (*_LegL/R *_ArmL/R *_Torso *_Head,
    // Doctor0/1 for medics, Tentacle* for octo) driven procedurally in
    // LateUpdate after the Animator: walk/run stride from ground distance,
    // attack/chop strike, idle breathing. Death keeps clip + fall.
    public Transform[] rigLegs,rigArms,rigTorsos,rigHeads,rigTent;
    public Quaternion[] rigLegQ,rigArmQ,rigTorsoQ,rigHeadQ,rigTentQ;
    public float rigPhase,rigAmp; public bool rigReady;
    // the model brings its own animation (the motion-captured characters): its limbs are driven by
    // the Animator, so the procedural rig must not touch them
    public bool rigAnimDriven;
    public float strideLength=1.15f; // metres of ground per full leg cycle, measured per model in CacheRig
    // gold mine / gold store (economy patch): pendingLevel is the level an
    // upgrade is building towards, dressLevel is the procedural art level that
    // is actually on screen, mineBind marks a worker that belongs to a mine.
    public int pendingLevel, dressLevel; public Entity mineBind; public GameObject econArt;
    public Entity workBind; // Instinct 188599: the ONE building this worker belongs to
                            // (Adam: each worker comes out of his own building); the
                            // hammer label counts bound workers, never the whole team.
    public bool mineOrphan; // legacy orphan flag; 188686 mine crew dies with the mine, so no new orphans
    public bool boundDead; // Adam 188686/188687: died WITH his building - never revives, never rebinds
    // Once a builder is in hammer range he stays latched to the site until it is finished or he is
    // pushed clear of the building (Instinct, 2026-12-31 21:45 EET). Without this the half-plane
    // test flipped on a few centimetres of drift and every flip cost a full 20 s lap: run
    // 53022004512 cycled 16.33 / 19.97 / 18.31 / 4.23 m for a whole minute while constructT crawled.
    public bool builderLatch;
    public float buildSpotT;          // throttle for the one-second site diagnostic
    public Vector3 builderLatchPos;   // where he was standing when the latch was set
    public Entity builderSite; // Instinct 188712: the ONE site this builder is building
    public Entity siteBuilder; // Instinct 188712: builder claimed on this site, null = queued
    // castle tier and forge equipment are separate ladders from building levels,
    // but they take time now too, so they wait for the same construction timer
    public bool pendingCastle, pendingForge; public string forgeWhat;
    public Vector3 mineSpot;
    public BuildSite buildSite; // construction stages while constructT>0
    public float dustT;
    public float hammerT;  // kept for the old fixed-beat path; unused since the sound moved onto the swing
    public bool hammerHit;  // builder: the strike sound for this swing has already played
    public float modelBaseScale=1f, modelInnerScale=0.95f, fogT=1f, spawnT=1f; public bool fogSeen=true;
    // 2026-12-25 fog fix: fog hides renderers, never shrinks the model (see LateUpdate).
    public Renderer[] fogRenderers; public bool[] fogRendererWasEnabled;
    public GameObject fogModelRef; public bool fogVisApplied, fogVisState=true; public GameObject leaderMark;

    public bool Alive { get { return !dead && hp > 0; } }
    // A unit that dies has its model destroyed, and any check still holding the entity then threw
    // NullReferenceException on transform.position - one crash cost a whole run's worth of checks
    // (main, 2026-12-30 13:22 EET: a harness that dies at check 40 and reports nothing about 41 to
    // 300 is worse than one that fails 40). Pos answers with the last place it stood instead.
    Vector3 lastPos;
    public Vector3 Pos {
        get {
            // The first guard was not enough: Entity is a MonoBehaviour, so `transform` is the
            // built-in Component property, and READING it on a destroyed object throws before any
            // null test can run (run 52744569693, proof-en: Entity.get_Pos -> Component.get_transform
            // -> NullReferenceException, which cost the rest of that pass). The read is inside the
            // try, so a dead unit answers with the last place it stood.
            try { if (transform != null) lastPos = transform.position; }
            catch (System.Exception) { }
            return lastPos;
        }
    }

    public int spawnLevel=1; // the level this soldier was born at: the unit pool is keyed by it
    // A pooled unit is a soldier who died and came back: same GameObject, same model, same rig.
    // Every field a spawn decides is put back to its starting value here, one line per field, so
    // nothing of the previous life survives. The model, its rig arrays and the bars stay on
    // purpose - they belong to the model being reused, and the pool is keyed by
    // kind+civ+team+level, so the visuals match the new soldier exactly.
    public void ResetForReuse(int team, string kind, UnitDef def)
    {
        this.team=team; this.kind=kind; this.def=def;
        owner=-1; isUnit=true; isTower=false; isGate=false; frozen=false;
        hp=maxHp=dmg=rate=range=speed=0f; ranged=false; dead=false; kingActive=false; kingExposed=false;
        lane=0; hunterState=0; deerTarget=null; carriedDeer=null; stateT=0f; carriedGolden=false;
        constructT=constructTotal=0f; baseScale=1f; builderWaitT=0f;
        vel=Vector3.zero; gaitPhase=0f; lastHurtT=-99f; gaitRate=1f; gaitOffset=0f; pathJitter=Vector2.zero;
        speedVar=1f; slotPos=Vector3.zero; slotTarget=Vector3.zero; hasSlotPos=false;
        battalionId=-1; rallying=false; isLeader=false; joining=false; slot=-1;
        animState=-1; fluid=null; splashT=0f; wakeT=0f; shipAngle=0f; atSea=false;
        wakeTrail=null; sail=null; seaIdx=-1;
        hasOrder=false; holdPosition=false; patrol=false; orderPos=Vector3.zero; patrolPos=Vector3.zero;
        attackOrder=false; anchorPos=Vector3.zero; hasAnchor=false; attackObjective=null;
        lastAttacker=null; provokedUntil=-99f;
        downed=false; inHospital=false; bleedT=0f; rescueTarget=null; carriedPatient=null; bedAt=null;
        buildingLevel=1; garrison=0; garrisonTower=null; channelT=0f; channelX=0f; channelSide=0;
        if(channelWaterSegs!=null) channelWaterSegs.Clear();
        shieldBubble=null; shieldFlashT=0f; shieldCooldownT=0f;
        attackCd=0f; deathT=0f; releaseT=0f;
        target=null; targetCache=null; targetCacheAt=0f;
        radius=0.55f; footprintHalfX=0f; footprintHalfZ=0f; civ=0; modelTopY=0f; platformY=0f;
        prevPos=Vector3.zero; groundY=0f; groundFrame=-1;
        stuckT=0f; stuckPos=Vector3.zero; avoidSide=0f; stuckN=0; needsClamp=false;
        pendingLevel=0; dressLevel=0; mineBind=null; econArt=null; workBind=null;
        mineOrphan=false; boundDead=false; builderSite=null; siteBuilder=null;
        pendingCastle=false; pendingForge=false; forgeWhat=null; mineSpot=Vector3.zero; buildSite=null;
        dustT=0f; hammerT=0f; hammerHit=false; modelBaseScale=1f; fogT=team==1?0f:1f; spawnT=1f; fogSeen=team!=1;
        fogModelRef=null; fogVisApplied=false; fogVisState=true; leaderMark=null;
        // the model is kept, but a death pose left it turned and sunk: put it back where a
        // fresh spawn puts it, standing upright at the origin of its parent
        if(model!=null){
            model.transform.localPosition=Vector3.zero;
            model.transform.localRotation=Quaternion.identity;
        }
        if(infoLabel!=null) infoLabel.gameObject.SetActive(false);
        if(infoBg!=null) infoBg.SetActive(false);
        if(selRing!=null) selRing.SetActive(false);
    }

    public void SetAnim(int state){ if(state==animState) return; animState=state; if(anim!=null) anim.SetInteger("State",state); if(uanim!=null) uanim.Play(state); }

    public float barHeight = 2.05f;
    static int barStaggerCounter;
    public void MakeBar(float width, float height)
    {
        // gfx2 (Instinct 186105): a second MakeBar (dragon after SpawnUnit)
        // used to leave the old bar alive = doubled bars. One bar per entity.
        if(barRoot!=null) Destroy(barRoot.gameObject);
        BarWidth = width; barHeight = height;
        barRoot = new GameObject("Bar").transform;
        barRoot.SetParent(transform,false);
        // camtwr (Instinct health-bar check): the gfx2 fix DID reach this
        // build (one bar, screen-horizontal, constant screen size), but in
        // a tight cluster 48.6 px-wide bars on ~18 px unit spacing still
        // merged into one dash (34/55 overlapping pairs measured at the
        // bridge fight). Narrower bar (below) + a deterministic 5-step
        // height stagger for units separates neighbouring bars while
        // keeping every bar above its own head.
        float stagger=isUnit?((barStaggerCounter++%5)-2)*0.16f:0f;
        barRoot.localPosition = new Vector3(0,height+stagger,0);
        var bg = Quad(barRoot,new Color(0,0,0,0.55f),width,0.16f,Vector3.zero);
        var fgGo = Quad(barRoot, team==0?new Color(0.2f,0.55f,1f):new Color(1f,0.25f,0.25f),width-0.04f,0.11f,new Vector3(0,0,-0.01f));
        barFg = fgGo.GetComponent<MeshRenderer>(); barFgT = fgGo.transform;
        barFgT.localScale = new Vector3(width-0.04f,0.11f,1f);
        RefreshBar();
    }
    // Screen-horizontal, camera-facing, CONSTANT SCREEN SIZE (Instinct
    // 186105): world width = frac of the frustum width at the bar's depth,
    // so zoom does not change its pixel size. Unit bar (BarWidth 1.15) =
    // 2.4% of screen width (camtwr, was 3.8%); bigger bars scale by BarWidth, capped 13%.
    // Clamp only stops absurd sizes at point-blank / map-wide distance.
    public void UpdateBarTransform(Camera cam)
    {
        if(barRoot==null||cam==null||!barRoot.gameObject.activeInHierarchy) return;
        barRoot.rotation = cam.transform.rotation; // screen-horizontal billboard
        float dist = Vector3.Distance(cam.transform.position, barRoot.position);
        float frustumW = cam.orthographic
            ? 2f*cam.orthographicSize*cam.aspect
            : 2f*dist*Mathf.Tan(cam.fieldOfView*0.5f*Mathf.Deg2Rad)*cam.aspect;
        float frac = Mathf.Min(0.13f, 0.024f*BarWidth/1.15f); // camtwr: 2.4% screen width per unit bar (was 3.8%, merged in clusters)
        float worldW = Mathf.Clamp(frac*frustumW, 0.45f, 6.5f);
        float sc = worldW/Mathf.Max(0.01f,BarWidth);
        barRoot.localScale = new Vector3(sc,sc,sc);
    }
    // Instinct 186658: one shared Unlit material per colour. Quad used
    // to mint a fresh material per bar/pip/flag and Destroy(gameObject)
    // never destroys materials, so every spawn leaked its bar set.
    static System.Collections.Generic.Dictionary<Color,Material> quadMatCache=
        new System.Collections.Generic.Dictionary<Color,Material>();
    public static Material QuadMaterial(Color color)
    {
        Material m;
        if(quadMatCache.TryGetValue(color,out m)&&m!=null) return m;
        m = Models.SafeMaterial("Unlit/Color"); m.color = color;
        quadMatCache[color]=m;
        return m;
    }
    public static GameObject Quad(Transform parent, Color color, float w, float h, Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent,false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(w,h,1f);
        go.GetComponent<MeshRenderer>().sharedMaterial = QuadMaterial(color);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }
    public void RefreshBar()
    {
        if(barRoot==null) return;
        // Instinct 187365: while a building is under construction the bar
        // slot shows construction progress (gold), not health - the
        // scaffold says "still building" from far, this bar says how
        // much is left up close. No transparency on the building.
        bool constructing = !isUnit && constructT>0f && constructTotal>0f;
        // Instinct 187927: this slot's bar was ~70x5 px and hid behind the
        // top HUD / inside the stage walls - the player could not tell
        // waiting from stuck. BuildSite now owns a big gold progress bar
        // above the front scaffold; this slot is only the fallback for a
        // construction with no BuildSite (model-less entity).
        barRoot.gameObject.SetActive(Alive && ((constructing && buildSite==null) || (!constructing && (hp < maxHp || downed))));
        if(barFgT!=null){
            float f = downed ? Mathf.Clamp01(bleedT/60f)
                : constructing ? 1f-Mathf.Clamp01(constructT/constructTotal)
                : Mathf.Clamp01(hp/maxHp);
            // shared-material swap, not .material.color (186658: the
            // .material getter clones once per bar and the clone leaks)
            if(barFg!=null) barFg.sharedMaterial = QuadMaterial(downed ? new Color(1f,0.15f,0.15f)
                : constructing ? new Color(1f,0.78f,0.25f)
                : (team==0?new Color(0.2f,0.55f,1f):new Color(1f,0.25f,0.25f)));
            float full = barFgT.localScale.x; // stored below via userData hack: recompute from name width
            barFgT.localScale = new Vector3(Mathf.Max(0.001f, BarWidth*f), barFgT.localScale.y, 1f);
            barFgT.localPosition = new Vector3(-BarWidth*(1f-f)/2f, 0, -0.01f);
        }
        UpdateBarTransform(Camera.main);
    }
    public float BarWidth = 1.1f;
}

public class Projectile : MonoBehaviour
{
    public Entity target; public float dmg; public string fromKind; public int team; public Vector3 from; public float t, dur;
    public bool wizardFx;   // a mage's shot: play the wizard impact where it lands
    public System.Action<Entity,float,int> onHit;
    void Update()
    {
        if(target==null || !target.Alive){ Destroy(gameObject); return; }
        t += Time.deltaTime/dur;
        Vector3 to = target.Pos + Vector3.up*(target.isUnit?1.1f:1.8f);
        Vector3 p = Vector3.Lerp(from,to,Mathf.Clamp01(t));
        p.y += Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI)*1.1f;
        Vector3 prev = transform.position;
        transform.position = p;
        if((p-prev).sqrMagnitude>0.0001f) transform.rotation = Quaternion.LookRotation(p-prev);
        if(t>=1f){
            if(wizardFx) WizardFx.Spawn(WizardFxInstance.Kind.Impact, target.Pos+Vector3.up*1.0f, Quaternion.identity, null);
            if(onHit!=null) onHit(target,dmg,team);
            Destroy(gameObject);
        }
    }
}

public class FxFlash : MonoBehaviour
{
    float targetScale, dur, t; bool flat; Light li; Vector3 startScale; float startIntensity;
    MeshRenderer rend; Material ownMat;
    public int poolKind=-1; // >=0: hand the object back to the FX pool instead of destroying it
    public void Init(float scale,float duration,bool flatRing=false,Light light=null){
        targetScale=scale; dur=duration; flat=flatRing; li=light;
        startScale=transform.localScale; if(li!=null) startIntensity=li.intensity;
        // 186658: capture the material Burst assigned and animate THAT.
        // The .material getter clones an assigned runtime material, so
        // the old code orphaned Burst's original on the first frame and
        // leaked one material per flash/ring even after Destroy was added.
        rend=GetComponent<MeshRenderer>();
        if(li==null&&rend!=null) ownMat=rend.sharedMaterial;
    }
    public void Rewind(){ t=0f; } // a pooled object starts its life again from zero
    void Update(){
        t+=Time.deltaTime; float k=Mathf.Clamp01(t/Mathf.Max(dur,0.01f));
        float e=1f-Mathf.Pow(1f-k,2.2f);
        if(li!=null){ li.intensity=startIntensity*(1f-k); }
        else if(flat) transform.localScale=new Vector3(
            Mathf.Lerp(startScale.x,targetScale,e),startScale.y,Mathf.Lerp(startScale.z,targetScale,e));
        else transform.localScale=Vector3.one*Mathf.Lerp(startScale.x,targetScale,e);
        if(ownMat!=null){ var c=ownMat.color; c.a*=(1f-k*0.85f); ownMat.color=c; }
        if(k>=1f){
            // 186658: Burst minted this flash/ring material per call and
            // Destroy(gameObject) alone retained it forever - one leaked
            // material per burst, several bursts per second in a fight.
            if(poolKind>=0){ FxPool.Return(poolKind,gameObject); return; } // the pool keeps the material too
            if(ownMat!=null) Destroy(ownMat);
            Destroy(gameObject);
        }
    }
}
// Returns a pooled particle object when its effect is over.
public class PooledFx : MonoBehaviour
{
    public int kind; float until; bool armed;
    public void Arm(float seconds){ until=Time.time+seconds; armed=true; }
    void Update(){
        if(!armed) return;
        if(Time.time<until) return;
        armed=false;
        FxPool.Return(kind,gameObject);
    }
}
// 2026-12-28 (VFX bundle): Burst and FxLayer used to mint a GameObject, a ParticleSystem and
// one or two materials per layer and destroy them a second later, dozens of times a second in
// a fight. The pool keeps those objects and reconfigures them. What an effect LOOKS like is
// still decided by the numbers its caller passes; nothing here changes a colour or a lifetime.
// The counters exist so a run can print what it actually cost instead of claiming it.
public static class FxPool
{
    // K-prefixed: a const and a method cannot share a name in one type (CS0102, run 19)
    public const int KFlash=0, KRing=1, KLight=2, KParticles=3;
    public static int Created, Reused, Returned;
    static readonly System.Collections.Generic.Stack<GameObject>[] free={
        new System.Collections.Generic.Stack<GameObject>(), new System.Collections.Generic.Stack<GameObject>(),
        new System.Collections.Generic.Stack<GameObject>(), new System.Collections.Generic.Stack<GameObject>()};
    static Transform root;
    static Transform Root(){
        if(root!=null) return root;
        var go=new GameObject("FxPool"); Object.DontDestroyOnLoad(go); root=go.transform; return root;
    }
    public static void ResetCounters(){ Created=0; Reused=0; Returned=0; }
    static GameObject Take(int kind,System.Func<GameObject> mint){
        var st=free[kind];
        while(st.Count>0){
            var g=st.Pop();
            if(g==null) continue;
            Reused++; g.transform.SetParent(Root(),false); g.SetActive(true);
            return g;
        }
        Created++;
        var n=mint(); n.transform.SetParent(Root(),false);
        return n;
    }
    public static void Return(int kind,GameObject go){
        if(go==null) return;
        Returned++;
        if(kind==KParticles){
            var ps=go.GetComponent<ParticleSystem>();
            if(ps!=null){ ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); ps.Clear(); }
        }
        go.SetActive(false);
        free[kind].Push(go);
    }
    // same unlit alpha-blended material Burst built per call, minted once per pooled object
    static Material AlphaMat(int queue){
        var m=Models.SafeMaterial("Unlit/Color");
        m.color=Color.white;
        m.SetFloat("_Mode",3f); m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite",0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue=queue;
        return m;
    }
    public static GameObject Flash(){
        return Take(KFlash,()=>{
            var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var c=g.GetComponent<Collider>(); if(c!=null) Object.Destroy(c);
            var mr=g.GetComponent<MeshRenderer>();
            mr.sharedMaterial=AlphaMat(3000);
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            g.AddComponent<FxFlash>().poolKind=KFlash;
            return g;
        });
    }
    public static GameObject Ring(){
        return Take(KRing,()=>{
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var c=g.GetComponent<Collider>(); if(c!=null) Object.Destroy(c);
            var mr=g.GetComponent<MeshRenderer>();
            mr.sharedMaterial=AlphaMat(2990);
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            g.AddComponent<FxFlash>().poolKind=KRing;
            return g;
        });
    }
    public static GameObject LightFx(){
        return Take(KLight,()=>{
            var g=new GameObject("FxLight");
            var li=g.AddComponent<Light>();
            li.type=LightType.Point;
            g.AddComponent<FxFlash>().poolKind=KLight;
            return g;
        });
    }
    public static GameObject ParticleFx(){
        return Take(KParticles,()=>{
            var g=new GameObject("FxLayer");
            var ps=g.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var rend=ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial=BattleManager.FxMat();
            rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            g.AddComponent<PooledFx>().kind=KParticles;
            return g;
        });
    }
}
public class Battalion { public int id,team; public string kind; public UnitDef def;
    public System.Collections.Generic.List<Entity> members=new System.Collections.Generic.List<Entity>();
    public Vector3 rally;
    // v2.2 Adam battalion system: 30 soldiers + leader in front, formation
    // behind him, multiple battalions, dead auto-replaced into the same
    // incomplete battalion, subset split via long-press slider.
    public Entity leader; public int targetCount=31; public Entity attackTarget;
    // Instinct 187077 defensive recall: while recalling, attackTarget is the
    // enemy unit threatening the CPU king; preRecallTarget is the building
    // objective to restore when the threat leaves the king's radius.
    public bool recalling; public Entity preRecallTarget;
    // Instinct 187080: recall ended while attacking was still gated (grace
    // clock, <3 threat) or with no push target standing - this battalion owes
    // the plan a push order on the first AI tick attacking becomes allowed,
    // instead of holding at base for the rest of the match (run 1 passive
    // middle, 187077). Only recall-released battalions carry this; ordinary
    // guard battalions are untouched.
    public bool pushAfterRecall;
    // A* path this battalion is walking. Movement falls back to plain steering
    // whenever path is null, so a failed query can never freeze a unit.
    public System.Collections.Generic.List<Vector3> path; public int pathIx; public Vector3 pathDest; // v2.5 explicit attack order only
    public Vector3 dest, facing=new Vector3(0,0,1); public bool hasDest;
    public int replacePending; public float replaceT;
    public int AliveCount{ get{ int n=0; foreach(var m in members) if(m.Alive) n++; return n; } } }
public class BattleManager : MonoBehaviour
{
    // ---------- balance numbers the copy also states (v3.2) ----------
    // Every number below is the one the code already used. The copy reads these, so a
    // change here changes the text and the rule together, and neither can drift.
    public const float ChestGold = 350f;  public const int ChestWood = 60;
    public const int LumberTick = 12;     public const int IronTick = 10;  public const int IronGoldTick = 25;
    public const int FishTick = 14;       public const float MealTick = 24f;
    // Kesho via main, 2026-12-30 20:39 EET: every resource has a ceiling, so nothing climbs all
    // match. Wood, iron and fish have no store building, so their ceiling comes from the building
    // that produces them and scales with its level: 400 / 800 / 1,200 of wood by sawmill level,
    // 250 / 500 / 750 of iron by forge level, 400 / 800 / 1,200 of fish by fishery level. Upgrading
    // the producer therefore does two things - the crew works faster and there is more room to hold
    // what they bring - and a player stuck at a ceiling has an obvious move already in the game.
    // At the cap the worker finishes the trip he is on and does not set out again, and the fishery
    // stops casting. Nothing is deleted and nothing is sold: the counter is full and the man stands
    // down, which is a thing the player can see rather than a number that quietly vanishes.
    public const int WoodPerLevel = 400;   // 400 / 800 / 1200
    public const int IronPerLevel = 250;   // 250 / 500 / 750
    public const int FishPerLevel = 400;   // 400 / 800 / 1200
    // The base term is not decoration: a match starts with 100 wood and 50 iron and no sawmill, so
    // the stock has to have somewhere to sit before the first building goes up. A building that is
    // mid-upgrade keeps counting at its CURRENT level, so the ceiling never dips while a level is
    // going up - a ceiling that drops would show the store as over-full for the length of the build.
    public int WoodCap(int team){
        int n=0;
        foreach(var e in entities) if(e.team==team&&e.kind=="sawmill"&&e.Alive) n+=WoodPerLevel*Mathf.Clamp(e.buildingLevel,1,3);
        return Mathf.Max(WoodPerLevel,n);
    }
    public int IronCap(int team){
        int n=0;
        foreach(var e in entities) if(e.team==team&&e.kind=="forge"&&e.Alive) n+=IronPerLevel*Mathf.Clamp(e.buildingLevel,1,3);
        return Mathf.Max(IronPerLevel,n);
    }
    public int FishCap(int team){
        int n=0;
        foreach(var e in entities) if(e.team==team&&e.kind=="fishery"&&e.Alive) n+=FishPerLevel*Mathf.Clamp(e.buildingLevel,1,3);
        return Mathf.Max(FishPerLevel,n);
    }
    // Kesho via main, 2026-12-30 20:34 EET: meals are a stock that fills and stops, not a number
    // that climbs all match. Nothing consumes them above this.
    public const float MealCap = 500f;
    // The cookhouse fallback when there is no meat: 24 fish for 12 meals, half a meal a fish
    // against the mixed recipe's one, so it is always the worse deal and always the fallback.
    public const int FishOnlyCost = 24;   public const int FishOnlyMeals = 12;
    public const int GoldenDeerMult = 5;
    public const float ManaCap = 100f;   // the mana bar the HUD shows out of, and the clamp in the regen loop
    public const int CastleT2Gold = 700;  public const int CastleT2Wood = 80;
    public const int CastleT3Gold = 1200; public const int CastleT3Wood = 160;
    public const int CastleMaxTier = 3;   public const int OctoCap = 5;
    public const int SpyCost = 150;       public const int PortCost = 250;
    // Where in the build swing the strike lands, as a fraction of the clip (main, 2026-12-30 19:25
    // EET). "Standing Melee Attack Downward" is a wind-up, a downward strike and a recover; 0.55 is
    // the estimate from that structure, and the next proof logs the right hand's lowest point over a
    // full cycle so the number can be replaced with a measurement instead of an estimate.
    public const float BuildContact = 0.55f;
    public const int BuilderCost = 150;   public const int BuilderCap = 3; // Instinct 188712: per castle, starting builder counts
    public const int DragonCost = 600;    public const int DragonMana = 30;  public const int HeroCost = 700; // Instinct 2026-12-29 14:09: 700 (was 400)
    // 186658: per-frame entity snapshots. Nine Update* methods copied
    // the whole entity list every frame (~2 KB x 9 x 60 fps of GC churn
    // at full army). A 32-slot ring of reusable lists gives the same
    // snapshot semantics - nested snapshots take different slots, and
    // real nesting depth is a handful - with no per-frame allocation.
    readonly System.Collections.Generic.List<Entity>[] snapRing=new System.Collections.Generic.List<Entity>[32];
    int snapIx;
    System.Collections.Generic.List<Entity> SnapshotEntities()
    {
        var l=snapRing[snapIx];
        if(l==null){ l=new System.Collections.Generic.List<Entity>(); snapRing[snapIx]=l; }
        snapIx=(snapIx+1)%snapRing.Length;
        l.Clear(); l.AddRange(entities);
        return l;
    }
    public GameBootstrap game;
    public Transform world;
    public List<Entity> entities = new List<Entity>();
    public bool running, over;
    public float matchElapsed, elixirP, elixirC, aiTimer; // v3.9.7 Adam: the clock counts up; there is no countdown
    public int[] meat=new int[2]; public int[] crystalHearts=new int[2];
    // gold store levels: today's 2500, then 6400, then 12400 on top of the
    // 3600 base, so one store holds 6100 / 10000 / 16000 (Adam's numbers).
    // A store that is mid-upgrade stops counting until it is finished.
    public static int StoreGoldCap(int lvl){ return lvl<=1?2500:lvl==2?6400:12400; }
    // ---- buildable mask (Adam: bigger build area, not a bigger radius) ----
    // One byte per square metre over the whole map, computed once per match.
    // 0 = water, sea, river bank, bridge deck or outside the map; 1 = open land.
    // The own-half rule is applied per team at query time, so the same grid
    // serves both sides. A placement check samples the footprint's 3x3 corners:
    // nine byte lookups, no physics, no allocation.
    public const int BuildCapPerSide = 24;
    // merge146-149 Muse integration: patch 146 reads these but they did not exist on this tree
    // (card used literals 3400/150, spawn call 3400,150,1.6f,4.2f). Values unchanged.
    public const float KingBaseHp=3400f, KingBaseDmg=150f, KingBaseRate=1.6f, KingBaseRange=4.2f;
    byte[,] buildMask; int maskW, maskH; float maskMinX, maskMinZ;
    public void BuildBuildMask(){
        maskMinX=-MapHalfX; maskMinZ=-MapHalfZ;
        maskW=Mathf.CeilToInt(MapHalfX*2f)+1; maskH=Mathf.CeilToInt(MapHalfZ*2f)+1;
        buildMask=new byte[maskW,maskH];
        for(int ix=0;ix<maskW;ix++){
            float x=maskMinX+ix;
            for(int iz=0;iz<maskH;iz++){
                float z=maskMinZ+iz;
                bool land=Mathf.Abs(x)<MapHalfX-0.6f&&Mathf.Abs(z)<MapHalfZ-0.6f;
                bool river=!IsTenBase&&Mathf.Abs(z)<RiverHalf+0.35f; // #3 no dividing river in 5v5
                bool bridge=!IsTenBase&&Mathf.Abs(z)<RiverHalf+2.5f&&Mathf.Abs(Mathf.Abs(x)-BridgeX)<7f;
                buildMask[ix,iz]=(byte)((land&&!river&&!bridge)?1:0);
            }
        }
    }
    public bool MaskBuildable(int team,float x,float z){
        if(buildMask==null) return false;
        int ix=Mathf.RoundToInt(x-maskMinX), iz=Mathf.RoundToInt(z-maskMinZ);
        if(ix<0||iz<0||ix>=maskW||iz>=maskH) return false;
        if(buildMask[ix,iz]==0) return false;
        if(IsTenBase){
            // #1 fixed plot: team-level query (placement has no owner
            // yet) accepts any same-team plot; MaskBuildableOwner is
            // the per-player rule once placement carries an owner.
            for(int o=0;o<10;o++) if(TenBaseTeam(o)==team&&InOwnPlot(o,new Vector3(x,0,z))) return true;
            return false;
        }
        float sign=team==0?-1f:1f;
        return sign*z>RiverHalf+0.35f; // own half only, enemy ground stays enemy ground
    }
    public bool MaskBuildableOwner(int owner,float x,float z){
        if(!IsTenBase) return MaskBuildable(owner>=0&&owner<10?TenBaseTeam(owner):0,x,z);
        if(owner<0||owner>9) return false;
        // Instinct 188287 (option 2): the port stands on the coast
        // OUTSIDE the plot at natural size, so its rectangle is a mask
        // exception for its OWNER ONLY - teammates included in the ban.
        // The seaward half is water (mask 0), so the exception is
        // judged before the land mask; another owner's port rectangle
        // is never buildable, even where it might touch a plot.
        Vector3 p=new Vector3(x,0,z);
        if(InPortException(owner,p)) return true;
        for(int o=0;o<10;o++) if(o!=owner&&InPortException(o,p)) return false;
        if(buildMask==null) return false;
        int ix=Mathf.RoundToInt(x-maskMinX), iz=Mathf.RoundToInt(z-maskMinZ);
        if(ix<0||iz<0||ix>=maskW||iz>=maskH||buildMask[ix,iz]==0) return false;
        return InOwnPlot(owner,p);
    }
    public int BuildingCount(int team){
        // Instinct 186539/186540: wall pieces do NOT eat the 24 building
        // slots; they have their own 40-piece cap (TypeCap("wall")).
        int n=0; foreach(var e in entities) if(!e.isUnit&&e.team==team&&e.Alive&&e.kind!="wall") n++;
        return n;
    }
    public int WallCount(int team){ return TypeCount(team,"wall"); }
    public bool CanPlaceMore(int team){ return BuildingCount(team)<BuildCapPerSide; }
    // v3.9.2 Adam: a per-type cap on top of the 24. Two of each for the stores, the hunter, the
    // kitchen, the hospital, the mines, the water and the food producers; four archer towers;
    // one of everything else (the three barracks, the forge, the war port, the dragon roost).
    // The cap is a placement rule only: a building that already stands is never removed, so if a
    // cap is ever lowered the player simply cannot place another until the count falls below it.
    public static int TypeCap(string kind){
        switch(kind){
            case "wall": return 40; // Instinct 186539/186540: wall has its OWN cap of 40 pieces, separate from the 24 building cap
            case "archertower": return 4; // v3.9.3 Adam: four towers, not two
            case "elixirstore": case "meatstore": case "sawmill":
            case "hunterhut": case "cookhouse": case "fishery": case "farm":
            case "hospital":
            case "elixirmine": case "waterworks":
                return 2;
            default: return 1;
        }
    }
    public int TypeCount(int team,string kind){
        int n=0; foreach(var e in entities) if(!e.isUnit&&e.team==team&&e.Alive&&e.kind==kind) n++;
        return n;
    }
    public bool CanPlaceType(int team,string kind){ return TypeCount(team,kind)<TypeCap(kind); }
    public int GoldCap(int team){
        int n=0;
        foreach(var e in entities){
            if(e.team!=team||e.kind!="elixirstore"||!e.Alive) continue;
            if(e.constructT>0&&e.pendingLevel<=0) continue; // a brand new store counts when it is finished
            // Adam: a store being upgraded must not drop the ceiling mid-match.
            // For the whole upgrade the cap sits on the higher of the two levels.
            int lvl=e.pendingLevel>0?Mathf.Max(e.buildingLevel,e.pendingLevel):e.buildingLevel;
            n+=StoreGoldCap(lvl);
        }
        return 3600+n;
    }
    public int MeatCap(int team){ int n=0; foreach(var e in entities) if(e.team==team&&e.kind=="meatstore"&&e.Alive&&e.constructT<=0)n+=500*Mathf.Clamp(e.buildingLevel,1,3); return 300+n; }
    public int OctoCount(int team){ int n=0; foreach(var e in entities) if(e.team==team&&e.kind=="octo"&&e.Alive)n++; return n; }
    public int[] castleTier={1,1};
    public class ManaWell{ public Vector3 pos; public int owner=-1; public MeshRenderer ring; }
    public System.Collections.Generic.List<ManaWell> wells=new System.Collections.Generic.List<ManaWell>();
    // v3.9.7 Adam: no crowns and no overtime. A match ends when a king falls, and nothing else.
    // v3.9.5 Adam: what the match actually did, counted where it already happens. Three counters,
    // two functions, one line each. Nothing displays them yet - they exist so a result screen can
    // tell the truth later. Indexed by team: kills BY that team, units OF that team lost,
    // buildings OF that team destroyed.
    public int[] kills=new int[2];
    public int[] losses=new int[2];
    public int[] razed=new int[2];
    // training queues per building entity
    // Kesho via main, 2026-01-01 12:54 EET: a soldier leaves training one at a time and goes
    // straight into the shortest same-kind battalion; only when none is short do the soldiers
    // accumulate into a new one. `remaining` is what has not arrived yet, and supply reserves
    // only that - a delivered head is living, so reserving it as well counted it twice.
    // `forming` is the new battalion this order is building, and `leaderSpawned` says whether
    // the free leader that belongs to it has been placed: an order whose soldiers all filled
    // short battalions never needs one.
    public class TrainOrder{ public UnitDef def; public int lane; public int count; public int remaining;
        public int delivered; public Battalion forming; public bool leaderSpawned;
        public Entity attackTarget; public Vector3 moveDest; public bool hasMoveDest;
        public int ReservedHeads{ get{ return remaining+(IsBattalionKind(def)&&!leaderSpawned?1:0); } } }
    public Dictionary<Entity,Queue<TrainOrder>> queues = new Dictionary<Entity,Queue<TrainOrder>>();
    public Dictionary<Entity,float> trainProgress = new Dictionary<Entity,float>();
    public Dictionary<Entity,Transform> trainBars = new Dictionary<Entity,Transform>();
    public System.Random rng = new System.Random(12345);
    public System.Collections.Generic.List<Battalion> battalions=new System.Collections.Generic.List<Battalion>();
    int nextBattalionId=1;
    public float speedMul = 1f; public bool fogOff; // for tests/proof recording
    // last projectile launch, centre-to-centre, for TKUnitChecks CHECK5 raw numbers
    public float lastFireDist=-1f; public Entity lastFireFrom, lastFireTarget;
    public int playerCiv = 0; // 0 physical, 1 magic; computer always plays the other
    public int CivOf(int team){ return team==0?playerCiv:1-playerCiv; }
    public int cpuLevel = 1;
    public int[] hutLevel = {1,1};
    public float aiBuildT=6f; float barT;
    float linesT=10f; // v3.9.14 (Instinct): the 10 s unit-count line, log only
    int aiNextPlanCost; // v3.9.14 (Instinct): the price of the next unbuilt plan step, read by the army gate
    // v3.9.14 (Instinct, 25 Dec, Muse): a plan step whose slot the map refuses twice in a row is dropped
    // instead of standing at the head of the plan and holding every step behind it forever.
    readonly System.Collections.Generic.HashSet<int> aiDropped = new System.Collections.Generic.HashSet<int>();
    int aiBlockedIdx=-1, aiBlockedCount;
    // Instinct 187512 (26 Dec): a dropped step is not dropped for the match.
    // It returns to the plan after this delay (the refusal can be temporary:
    // an enemy building near the slot, a friendly one breaking the passage),
    // and if the map refuses it twice again it drops for another delay.
    public const float AiDroppedRetrySeconds = 150f;
    readonly System.Collections.Generic.Dictionary<int,float> aiDroppedAt = new System.Collections.Generic.Dictionary<int,float>();
    bool AiStepDropped(int i){
        float at; return aiDroppedAt.TryGetValue(i,out at) && matchElapsed-at<AiDroppedRetrySeconds; }
    // Instinct 187512: the CPU king stays shielded until his first archertower
    // tower has actually stood (construction finished). Latched: once a
    // tower has stood, the normal rule applies and losing every tower
    // exposes him. A scaffold destroyed mid-build does not latch it.
    bool cpuFirstTowerStood;
    // Instinct 187512: an empty archer tower still shoots. Base damage is
    // one garrison archer's worth (34); each garrisoned archer adds 34 more.
    public const float TowerBaseDamage = 34f;
    public const float TowerGarrisonDamage = 34f;
    // v3.9 Muse: the 4 Hz engagement sampler below counts into this timer, and it was never
    // declared, so the whole file failed to compile.
    float engagedT;
    // crafting resources: wood (lumberjacks) + iron (miners) -> equipment tiers
    public int[] wood={0,0}, iron={0,0}, bowTier={0,0}, armorTier={0,0};
    public float[] water={0f,0f}; public float[] cookBank={0f,0f}; public int[] fish={0,0}; public float[] meals={120f,120f};
    // Gross elixir actually added, split by source (main, 2026-01-01 20:48 EET). The review read a
    // wallet delta of 3.25 elixir a second where the approved table says 2.0 passive plus 4/7/11 a
    // mine, and a delta cannot say whether the difference is income that never arrived or income
    // that arrived and was spent. These counters are the income itself.
    public float grossMineP, grossMineC, grossPassiveP, grossPassiveC;
    public int[] armorLvl={0,0}, weaponLvl={0,0}, shieldLvl={0,0}, bowLvl={0,0}; public float WaterCap(int team){ float cap=0; foreach(var e in entities) if(e.team==team&&e.kind=="waterworks"&&e.Alive&&e.constructT<=0) cap+=500f*e.buildingLevel; return cap; }
    public float[] mana={50f,50f};
    // Adam: food and water bite. supplyDmg/supplySpd scale a starving army,
    // hungerT counts how long a team has been short of either store.
    public float[] supplyDmg={1f,1f}, supplySpd={1f,1f}, hungerT={0f,0f};
    public int SupplyCap(int team){ int cap=70+castleTier[team]*30; // room for full 30+1 battalions
        foreach(var e in entities) if(e.team==team&&e.kind=="farm"&&e.Alive&&e.constructT<=0) cap+=40*Mathf.Clamp(e.buildingLevel,1,3);
        return cap; }
    // What elixir this side is ACTUALLY gaining per second right now, from every source that is
    // producing at this moment (Kesho via main, 2026-01-01 22:00 EET: an income readout on the HUD
    // beside the elixir cell). It is not the table: a mine under construction, a dead mine or a
    // store already at its cap contributes nothing, because nothing is being added. The same
    // function feeds the HUD and the proof, so the number on screen and the number in the log are
    // the same number and a disagreement is a defect rather than a rounding difference.
    public float ElixirIncomeRate(int team){
        float cap=GoldCap(team), cur=team==0?elixirP:elixirC;
        if(cur>=cap-0.01f) return 0f;                 // at the cap nothing is being added
        float r=PassiveElixirRate+(IsTenBase?0f:MatchTrickleElixirRate);
        foreach(var e in entities)
            if(e!=null&&e.kind=="elixirmine"&&e.Alive&&e.constructT<=0&&e.team==team)
                r+=MineRate(Mathf.Clamp(e.buildingLevel,1,3));
        return r;
    }
    public int SupplyUsed(int team){ int n=0;
        foreach(var e in entities) if(e.team==team&&e.isUnit&&e.Alive&&e.kind!="deer") n++; return n; }
    // Instinct 186788#1 supply-cap exploit: the train gate compared the cap
    // against SupplyUsed (living heads only), so queued orders were free --
    // 6 slots x 4 buildings x 31 heads queued at alive=7 and drained to 571
    // alive against cap 140 (measured TKSupplyCap before-fix). SupplyUsed
    // keeps its living-heads meaning (meals/water, garrison checks);
    // SupplyCommitted = living + queued/in-training + reviving heads
    // (187449 F2) is what every training gate compares against the cap.
    // The HUD top-bar supply cell (Instinct 187464) shows Used/Cap with
    // a small +N for the reserved part (Committed-Used); it does not
    // print Committed/Cap, so the big number matches the units on screen.
    // Battalion auto-replacements are deliberately NOT reserved here: each
    // replacement re-checks committed+1<=cap at spawn time, and reserving a
    // wiped battalion's whole targetCount would lock that supply for the
    // ~1.6s-per-head trickle back. A dead building's queue is cleared by
    // UpdateTraining, so its heads stop counting here at once.
    public int SupplyQueued(int team){ int n=0;
        foreach(var kv in queues){ if(kv.Key==null||kv.Key.team!=team||!kv.Key.Alive) continue;
            // Kesho via main, 2026-01-01 12:54 EET: the drip delivers one soldier at a time, so an
            // order reserves only the heads that have not landed. Counting o.count here as well
            // held every delivered soldier twice and closed the cap early.
            foreach(var o in kv.Value) n+=o.ReservedHeads; }
        return n; }
    // Instinct 187449 F2: a dead hunter/lumberjack/miner awaiting revive
    // still holds his supply slot -- count = living + revive queue, the
    // same rule the population gates got. Without this his slot was
    // re-sold during the 8-10 s corpse window and the ungated revive
    // landed at cap+1 per corpse. SupplyUsed keeps its living-only
    // meaning (meals/water); committed is what gates compare to cap.
    public int SupplyReviving(int team){ int n=0;
        foreach(var e in entities) if(e.team==team&&e.isUnit&&e.dead&&!e.boundDead&&
            (e.kind=="lumberjack"||e.kind=="miner"||e.kind=="hunter"||e.kind=="builder")) n++; return n; }
    public int SupplyCommitted(int team){ return SupplyUsed(team)+SupplyQueued(team)+SupplyReviving(team); }
    // same queue-blindness on the battalion panel cap (Adam: cannot exceed):
    // queued battalion orders count toward MaxBattalions before they spawn.
    // 2026-12-26 (Instinct 187090) 11/10 root cause: a catapult order was
    // exempt here AND in the TryTrain gate (IsBattalionKind), yet
    // SpawnBattalion still creates a Battalion for it and BattalionCount /
    // the army panel count it — so 10 battalions + 1 catapult read 11/10.
    // Every trained unit that becomes a Battalion now counts toward the cap.
    public int QueuedBattalions(int team){ int n=0;
        foreach(var kv in queues){ if(kv.Key==null||kv.Key.team!=team||!kv.Key.Alive) continue;
            foreach(var o in kv.Value) n++; }
        return n; }
    public bool CastMeteor(Vector3 pos,int team,bool free=false)
    {
        if(!free){ if(mana[team]<40f) return false; mana[team]-=40f; }
        var targets=new List<Entity>();
        foreach(var e in entities) if(e.team!=team&&e.kind!="centralcastle"&&e.Alive&&Vector3.Distance(e.Pos,pos)<5f) targets.Add(e); // 188284(c): neutral objective, AoE never damages it (explicit attack order only)
        // Instinct 186626 audit: the meteor reaches buildings, walls
        // included, and dealt its raw 260 to stone (measured: wall
        // 12000 -> 11740). A wall takes the table's default rate for an
        // unlisted attacker, like everything else that hits it.
        foreach(var e in targets)
            Damage(e,!e.isUnit&&e.kind=="wall"?260f*WallDamageMultiplier("meteor"):260f,team,"meteor");
        Burst(pos+Vector3.up*2f,new Color(1f,0.45f,0.1f),70);
        game.ShakeCamera(0.45f); AudioManager.PlayId("cbt_meteor");
        return true;
    }
    public static float ModelHeightCompensation(string modelName)
    {
        switch(modelName){
            case "goblin_archer": return 1.86f/1.35f; // 1.378
            case "dark_worker":   return 1.82f/1.56f; // 1.167
            case "orc_warrior":   return 2.01f/2.06f; // 0.976
            case "dark_mage":     return 1.74f/2.01f; // 0.866
            default: return 1f;
        }
    }
    // One place that gives a spawned unit model its animator and controller (Kesho 2026-12-29).
    // A Mixamo character takes its role controller (mx_soldier / mx_paladin / mx_brute /
    // mx_worker); everything else keeps the controller named after the model, exactly as before.
    // uanim is null when the model has no Animator/avatar/controller: the pivot animation stays.
    void AttachUnitAnimator(Entity e,string modelName,string kind)
    {
        if(e==null||e.model==null) return;
        e.anim=e.model.GetComponentInChildren<Animator>();
        if(e.anim==null){ e.uanim=null; return; }
        // the model decides first: kind is octo for both the octopus (a Castle Guard body) and
        // the beast, and only the model tells them apart (2026-12-29)
        string role=Models.MixamoRole(kind,e!=null?e.team:0);
        if(modelName!=null&&modelName.IndexOf("Warrok_dark_beast")>=0) role="beast";
        // the dark bodies run the light role's controller: same clips, same states
        string ctrlName=(role!=null&&Models.MixamoReady(role))?"mx_"+Models.MixamoCtrlRole(role):modelName;
        var ctrl=Resources.Load<RuntimeAnimatorController>("Controllers/"+ctrlName);
        if(ctrl!=null) e.anim.runtimeAnimatorController=ctrl;
        e.anim.applyRootMotion=false;
        e.uanim=UnitAnimator.Attach(e);
    }
    // Doc arms v2 (Kesho approved, 2026-12-29): the arm rig is its own file with no body in it, and
    // the arms are hung on the body's back so they move with the character, and the body is tinted
    // away from the swordsman's colour so the two read as two units.
    // The mount (main, 2026-12-30 07:26 EET): the arms file carries its OWN root bone
    // mixamorig:DocMount, and no Mixamo body has a bone by that name, so the old search inside the
    // body could only ever fail - it searched from the mesh node as well, and every Mixamo body's
    // mesh is called Fluid with the bones beside it, not under it. The arms are now hung on the
    // body's spine, found from the Animator (a humanoid avatar knows its own bones) or by name on
    // the model instance, never by looking for DocMount in the body.
    public void AttachDocArms(GameObject body,int team)
    {
        if(body==null) return;
        var arms=Resources.Load<GameObject>("Models/da_v2/doc_arms_LOD0");
        if(arms==null){ Debug.LogError("[TKOCTO] Models/da_v2/doc_arms_LOD0 is not in the build - the octopus has no arms"); return; }
        // the entity transform holds the whole model instance: the mesh root and its armature can
        // be siblings inside the FBX, so the search starts one level up, not at the mesh node
        Transform host=body.transform.parent!=null?body.transform.parent:body.transform;
        Transform mount=null;
        foreach(var a in host.GetComponentsInChildren<Animator>(true)){
            if(a==null||!a.isHuman) continue;
            mount=a.GetBoneTransform(HumanBodyBones.Chest);
            if(mount==null) mount=a.GetBoneTransform(HumanBodyBones.Spine);
            if(mount!=null) break;
        }
        if(mount==null){
            string[] prefer={"spine2","spine1","spine","chest"};
            for(int pi=0;pi<prefer.Length&&mount==null;pi++){
                foreach(var t in host.GetComponentsInChildren<Transform>(true)){
                    if(t==null) continue;
                    string n=t.name.ToLowerInvariant().Replace("mixamorig:","");
                    if(n.StartsWith(prefer[pi])){ mount=t; break; }
                }
            }
        }
        if(mount==null){
            Debug.LogError("[TKOCTO] "+body.name+" has no spine bone in its model instance - the arms are not mounted");
            return;
        }
        var go=Object.Instantiate(arms,mount,false);
        go.transform.localPosition=Vector3.zero;
        go.transform.localRotation=Quaternion.identity;
        Debug.Log("[TKOCTO] doc arms mounted on "+mount.name+" of "+body.name);
        foreach(var r in body.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                var nm=new Material(m);
                nm.color=Color.Lerp(nm.color,new Color(0.55f,0.35f,0.85f),0.45f);
                mats[i]=nm; ch=true;
            }
            if(ch) r.sharedMaterials=mats;
        }
    }
    // true when the model carries at least one renderer: a spawned prefab with no renderer is an
    // invisible unit, which is the failure this exists to catch
    public static bool HasAnyRenderer(GameObject go)
    {
        if(go==null) return false;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)) if(r!=null) return true;
        return false;
    }
    public void SwapModel(Entity e,string modelName,float scale)
    {
        scale*=ModelHeightCompensation(modelName);
        // Build the replacement first and destroy the old one after, so there is
        // never a frame with no model at all. A unit that swaps mid-life used to
        // blink for one frame here.
        var old=e.model;
        // v2.3 orientation audit: no 180 yaw for enemy (hero/dragon/octo
        // came backwards); facing is the entity transform's job.
        e.model=Models.Spawn(modelName,e.transform,Vector3.zero,0,scale);
        // A unit must never stand on the battlefield invisible (main, 2026-12-30 20:56 EET). If the
        // resolved model loads nothing, or loads something with no renderer on it, fall back to the
        // light model for the same kind and say so loudly, with the kind, the team, the civ and the
        // name that failed. If the dark path is what resolves to nothing the fallback never fires
        // and the line explains why; if it is not, the unit is still visible. Either way it is not
        // an empty object standing in the field.
        if(e.model==null || !HasAnyRenderer(e.model)){
            string fallback=Models.UnitModel(e.kind,0);
            Debug.LogError("[TKFALLBACK] unit model resolved to nothing kind="+e.kind+" team="+e.team+
                           " civ="+CivOf(e.team)+" asked="+(modelName==null?"<null>":modelName)+
                           " fallback="+fallback);
            if(e.model!=null){ Destroy(e.model); e.model=null; }
            modelName=fallback;
            e.model=Models.Spawn(modelName,e.transform,Vector3.zero,0,scale);
            if(e.model==null || !HasAnyRenderer(e.model))
                Debug.LogError("[TKFALLBACK] the fallback loaded nothing too kind="+e.kind+
                               " fallback="+fallback+" - the unit will be invisible");
        }
        e.spawnT=1f; e.modelBaseScale=1f; e.modelInnerScale=scale; e.fogModelRef=null; e.fogVisApplied=false;
        if(old!=null) Destroy(old);
        if(e.model!=null){
            if(e.model.GetComponentInChildren<Animator>()==null) e.model.AddComponent<Animator>();
            string mxRole=Models.MixamoRole(e.kind,e.team);
            if(mxRole!=null&&Models.MixamoReady(mxRole))
                e.modelInnerScale=Models.FitMixamo(e.model,e.transform,
                    Models.MixamoHeight(mxRole)*scale);
            AttachUnitAnimator(e,modelName,e.kind);
            if(mxRole!=null) MixamoWeapons.Dress(e.model,e.kind);
            TintTeam(e.model,e.team,e.kind);
            if(e.kind=="darkcatapult") RedSheetsForDark(e.model);
            // A swapped model is a new GameObject with no CavalryHorse on it, and Attach is only
            // called at spawn (Battle.cs, the IsCavalry branch). Re-attach here so a cavalry unit
            // that ever swaps keeps its rider and its LOD driver instead of becoming a bare horse
            // (main, 2026-12-30 17:17 EET - the asymmetry is a trap even if nothing swaps today).
            if(IsCavalry(e.kind)) CavalryHorse.Attach(e);
        }
        e.fluid=null; e.animState=-1; WrapFluid(e); CacheRig(e);
        e.uanim=UnitAnimator.Attach(e); // the old model is gone: rebuild or drop the driver
        // A building that swaps its model carries a new body, so its reservation is re-measured
        // (main, 2026-12-31 07:14 EET: recompute on any SwapModel). Units are not buildings and
        // keep the radius their stats gave them.
        if(e.model!=null && !e.isUnit && e.kind!="king" && e.kind!="centralcastle" && !e.isGate){
            Vector2 body=GameBootstrap.BodyHalfExtents(e.model);
            if(body.x>0.05f&&body.y>0.05f){
                e.footprintHalfX=body.x; e.footprintHalfZ=body.y;
                e.radius=Mathf.Max(body.x,body.y);
                InvalidatePaths();
                Debug.Log("[TKBODY] swap re-measured "+e.kind+" body="+(body.x*2f).ToString("F2")+"x"+(body.y*2f).ToString("F2"));
            }
        }
    }
    // ONE team-ring builder for every unit spawner (Instinct 186372: the medic fix copied
    // SpawnUnit's block into SpawnMedic, and SpawnShip had no ring at all - three hand-rolled
    // spawners, three chances to drift). SpawnUnit/SpawnMedic pass the same numbers they always
    // had (1.15 m disc, 3 cm up); the ship passes its hull-derived diameter and a water-relative
    // height. Colour, thickness and material live here only.
    void AddTeamRing(Entity e,float diameter,float localY)
    {
        var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(e.transform,false);
        ring.transform.localPosition=new Vector3(0,localY,0);
        ring.transform.localScale=new Vector3(diameter,0.03f,diameter);
        ring.GetComponent<MeshRenderer>().sharedMaterial=Entity.QuadMaterial(
            e.team==0?new Color(0.15f,0.45f,1f,0.9f):new Color(1f,0.2f,0.2f,0.9f));
        e.teamRing=ring;
    }
    // Hull beam at the waterline, measured from the hull renderers only (sails/mast are wider
    // than the hull and would inflate the ring). The ship spawns heading along +/-X with its
    // bow +Z local, so world Z is across the hull. Returns 0 when no hull renderer is found.
    static float ShipHullWidth(GameObject model)
    {
        if(model==null) return 0f;
        // Measure from the meshes through localToWorldMatrix, NOT renderer.bounds: at spawn
        // the renderer bounds are still the prefab's (measured 2026-12-25: hull width read
        // 1.48 m at spawn vs 2.69 m live, so the ring hid under the hull).
        bool found=false; Bounds b=new Bounds();
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            string n=r.gameObject.name.ToLowerInvariant();
            var m=r.sharedMaterial;
            string mn=m!=null?m.name.ToLowerInvariant():"";
            if(!n.Contains("hull")&&!mn.Contains("hull")) continue;
            var mf=r.GetComponent<MeshFilter>();
            if(mf==null||mf.sharedMesh==null) continue;
            Bounds lb=mf.sharedMesh.bounds;
            Matrix4x4 mtx=r.transform.localToWorldMatrix;
            for(int cx=0;cx<2;cx++) for(int cy=0;cy<2;cy++) for(int cz=0;cz<2;cz++){
                Vector3 corner=new Vector3(cx==0?lb.min.x:lb.max.x,
                                           cy==0?lb.min.y:lb.max.y,
                                           cz==0?lb.min.z:lb.max.z);
                Vector3 wp=mtx.MultiplyPoint3x4(corner);
                if(!found){ b=new Bounds(wp,Vector3.zero); found=true; }
                else b.Encapsulate(wp);
            }
        }
        return found?b.size.z:0f;
    }
    // ---- ships: pier clearance and the coastline circuit (Kesho, 2026-12-29) ----
    // The pier plinths stand at z = +-4.2 and span 3.35..5.05, 5.6 m wide, centred on each bridge.
    // The river channel is 17.4 m wide, so the piers leave a 6.7 m open centre gap and two 3.65 m
    // side gaps. A ship is about 1.8 m on the beam, so the centre gap takes it with room.
    const float PierZ=4.2f, PierHalfZ=0.85f, PierHalfX=2.8f;
    const float ShipHalfBeam=0.95f, ShipCentreGap=2.0f;
    // where the guard pushes a ship that somehow ends up inside the stone: clear of the plinth by
    // 10 cm on the centre-gap side
    static float PierSafeZ { get { return PierZ-PierHalfZ-ShipHalfBeam-0.10f; } }

    // The sea circuit used to be an ellipse inscribed in the MAP RECTANGLE, so its four diagonals
    // ran inland and a ship visibly cut across the beach and the cliff ring there.
    //
    // What the terrain actually is, read off the shipped height field (Assets/Resources/
    // Textures/terrain_height, 251x376 samples at 0.6 m): the island's ground runs all the way to
    // the map edge and RISES into a cliff ring there (up to +3.5 m at the boundary). The only
    // ground below the sea line (-0.44 m) anywhere in the file is the river channel. So there is no
    // water inside the map that a circuit could follow: the sea a ship can sail on is the water
    // plane OUTSIDE the map bounds, which is where the old ellipse's ends already were.
    //
    // The path is therefore a rounded rectangle standing 8 m outside the map on every bearing,
    // which is the nearest a full circuit can sit without crossing land, with the corners rounded
    // so the turn reads as a curve. One build per match, 96 points, nothing per frame.
    const float SeaPathInset = 8f;      // metres outside the map bounds
    const float SeaPathCorner = 20f;    // corner radius; the arc must clear the map corner, and with an
                                       // 8 m inset anything above 27 m would cut back inside the map
    static Vector3[] seaPath;
    public static Vector3[] SeaPath { get { if(seaPath==null) BuildSeaPath(); return seaPath; } }
    static void BuildSeaPath()
    {
        const int N=96;
        seaPath=new Vector3[N];
        float hx=MapHalfX+SeaPathInset, hz=MapHalfZ+SeaPathInset;
        float cx=hx-SeaPathCorner, cz=hz-SeaPathCorner;
        // walk the perimeter of the rounded rectangle: 4 straight runs + 4 quarter circles
        float runX=2f*cx, runZ=2f*cz, arc=Mathf.PI*0.5f*SeaPathCorner;
        float total=2f*runX+2f*runZ+4f*arc;
        for(int i=0;i<N;i++){
            float d=total*i/N;
            float x,z;
            if(d<runX){ x=-cx+ d; z=hz; }
            else if((d-=runX)<arc){ float a=Mathf.PI*0.5f*(d/arc); x=cx+Mathf.Sin(a)*SeaPathCorner; z=cz+Mathf.Cos(a)*SeaPathCorner; }
            else if((d-=arc)<runZ){ x=hx; z=cz-d; }
            else if((d-=runZ)<arc){ float a=Mathf.PI*0.5f*(d/arc); x=cx+Mathf.Cos(a)*SeaPathCorner; z=-cz-Mathf.Sin(a)*SeaPathCorner; }
            else if((d-=arc)<runX){ x=cx-d; z=-hz; }
            else if((d-=runX)<arc){ float a=Mathf.PI*0.5f*(d/arc); x=-cx-Mathf.Sin(a)*SeaPathCorner; z=-cz-Mathf.Cos(a)*SeaPathCorner; }
            else if((d-=arc)<runZ){ x=-hx; z=-cz+d; }
            else { d-=runZ; float a=Mathf.PI*0.5f*Mathf.Clamp01(d/arc); x=-cx-Mathf.Cos(a)*SeaPathCorner; z=cz+Mathf.Sin(a)*SeaPathCorner; }
            seaPath[i]=new Vector3(x,0f,z);
        }
        Debug.Log("[TKSHIP] sea path built: "+N+" points, rounded rectangle "+hx.ToString("0.0")+" x "+
                  hz.ToString("0.0")+" m ("+SeaPathInset+" m outside the map on every bearing), corner radius "+
                  SeaPathCorner.ToString("0"));
    }

    static Material wakeMat;
    static Material WakeMaterial()
    {
        if(wakeMat!=null) return wakeMat;
        var sh=Shader.Find("Sprites/Default");
        if(sh==null) sh=Shader.Find("Unlit/Transparent");
        if(sh==null) sh=Shader.Find("Standard");
        if(sh==null){ wakeMat=Models.SafeMaterial("Standard"); return wakeMat; }   // never a null material
        wakeMat=new Material(sh);
        wakeMat.color=Color.white;
        return wakeMat;
    }

    public Entity SpawnShip(int team)
    {
        // Instinct 187449 F1: spy and ship pass the same supply gate as
        // every other unit -- no exception, no unlimited repeat clicks
        // past the cap.
        if(SupplyCommitted(team)+1>SupplyCap(team)) return null;
        var go=new GameObject("Ship_"+team);
        go.transform.SetParent(world,false);
        float sx=team==0?-16f:16f;
        go.transform.position=new Vector3(sx,0.15f,0f);
        var e=go.AddComponent<Entity>();
        e.team=team; e.kind="ship"; e.isUnit=true; if(team==1){ e.fogT=0f; e.fogSeen=false; }
        e.hp=e.maxHp=900f; e.dmg=55f; e.rate=1.4f; e.range=7f; e.speed=1.15f; e.ranged=true; e.radius=1.1f;
        e.lane=team==0?1:-1;
        go.transform.rotation=Quaternion.LookRotation(new Vector3(e.lane,0,0)); // bow along heading at spawn
        var bowMark=new GameObject("BowMarker"); bowMark.transform.SetParent(go.transform,false);
        bowMark.transform.localPosition=new Vector3(0,1f,2.4f); // model bow is +Z (Blender -Y)
        // detailed Blender war ship (v1.8): Light blue sails / Dark purple sails
        // the dark ship is ship_red (Kesho, 2026-12-29): same geometry as the purple one (54,196
        // tris, 51,003 verts, same bbox), red #FF3333 cloth and paint, no textures at all - the
        // whole ship is flat materials, which is how it was always authored. The purple file stays
        // on disk until a run proves the red one, then it can go.
        var fbx=Models.Spawn(CivOf(team)==1?"ship_red":"ship_blue",go.transform,Vector3.zero,0f,0.85f); // v2.2 bow forward (was stern-first)
        if(fbx!=null){
            fbx.name="ShipModel";
            e.model=fbx; e.modelBaseScale=0.85f; e.BarWidth=1.8f; e.MakeBar(1.8f,4.6f);
            // team ring (Instinct 186372): radius = half the hull width at the waterline
            // + 0.25 m, so the disc clears the hull by a quarter metre each side; placed
            // 5 cm above the river surface, NOT off the ship origin (spawn y=0.15, sailing
            // y~0.02, river surface RiverWaterY). UpdateShips re-pins it flat on the water
            // every frame, so bob/pitch/roll and the river->sea surface step cannot lift it.
            float hullW=ShipHullWidth(fbx);
            if(hullW<=0.01f) hullW=1.5f; // fallback hull beam below, if the FBX hull is unnamed
            AddTeamRing(e,hullW+0.5f,RiverWaterY+0.05f-go.transform.position.y);
            // wake (Kesho, 2026-12-29): a real foam line behind the hull. One TrailRenderer per
            // ship, no per-frame allocation, and it stops emitting the moment the ship stops. The
            // five-particle stern puff stays on top of it as churn at the rudder.
            var wakeGo=new GameObject("Wake");
            wakeGo.transform.SetParent(go.transform,false);
            wakeGo.transform.localPosition=new Vector3(0f,RiverWaterY+0.03f-go.transform.position.y,-2.1f);
            var wakeTr=wakeGo.AddComponent<TrailRenderer>();
            wakeTr.time=1.7f; wakeTr.startWidth=1.7f; wakeTr.endWidth=0.12f; wakeTr.minVertexDistance=0.35f;
            wakeTr.numCapVertices=2; wakeTr.numCornerVertices=2;
            wakeTr.material=WakeMaterial();
            wakeTr.startColor=new Color(0.92f,0.97f,1f,0.80f);
            wakeTr.endColor=new Color(0.92f,0.97f,1f,0f);
            wakeTr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            wakeTr.receiveShadows=false;
            e.wakeTrail=wakeTr;
            // the sail is one transform in the model (ship_blue_sail_blue): a small billow on it
            // costs nothing and stops the ship reading as a rigid prop
            foreach(var str in fbx.GetComponentsInChildren<Transform>(true)){
                if(str==null) continue;
                if(str.name.ToLowerInvariant().Contains("sail")){ e.sail=str; e.sailBase=str.localRotation; break; }
            }
            entities.Add(e);
            if(team==0) game.ShowBanner(Loc.T("bn.ship_launch"));
            AudioManager.PlayId("unt_ship_launch");
            return e;
        }
        var model=new GameObject("ShipModel");
        model.transform.SetParent(go.transform,false);
        System.Func<PrimitiveType,Vector3,Vector3,Color,GameObject> part=(t,pos,scale,col)=>{
            var g=GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(model.transform,false);
            g.transform.localPosition=pos; g.transform.localScale=scale;
            var m=Models.SafeMaterial("Standard"); m.color=col;
            g.GetComponent<MeshRenderer>().material=m;
            return g;
        };
        Color hull=CivOf(team)==1?new Color(0.16f,0.12f,0.20f):new Color(0.42f,0.26f,0.14f);
        Color sail=CivOf(team)==1?new Color(0.45f,0.15f,0.65f):new Color(0.15f,0.40f,0.90f);
        part(PrimitiveType.Cube,new Vector3(0,0.35f,0),new Vector3(3.4f,0.7f,1.5f),hull);
        part(PrimitiveType.Cube,new Vector3(1.9f,0.55f,0),new Vector3(0.9f,0.5f,1.1f),hull).transform.rotation=Quaternion.Euler(0,0,-18f);
        part(PrimitiveType.Cube,new Vector3(-1.9f,0.55f,0),new Vector3(0.9f,0.5f,1.1f),hull).transform.rotation=Quaternion.Euler(0,0,18f);
        part(PrimitiveType.Cube,new Vector3(0,0.75f,0),new Vector3(3.0f,0.15f,1.3f),new Color(0.62f,0.45f,0.28f));
        part(PrimitiveType.Cylinder,new Vector3(0,2.0f,0),new Vector3(0.14f,1.5f,0.14f),new Color(0.35f,0.22f,0.12f));
        part(PrimitiveType.Cube,new Vector3(0,2.35f,0),new Vector3(0.08f,1.7f,1.5f),sail);
        part(PrimitiveType.Cube,new Vector3(0.55f,3.35f,0),new Vector3(1.1f,0.4f,0.06f),sail);
        part(PrimitiveType.Cylinder,new Vector3(1.2f,0.95f,0),new Vector3(0.22f,0.7f,0.22f),new Color(0.18f,0.18f,0.22f))
            .transform.rotation=Quaternion.Euler(0,0,90f);
        var lamp=part(PrimitiveType.Sphere,new Vector3(-1.7f,1.25f,0),Vector3.one*0.34f,new Color(1f,0.75f,0.3f));
        lamp.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        lamp.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor",new Color(1f,0.6f,0.2f)*1.4f);
        e.model=model;
        e.BarWidth=1.8f; e.MakeBar(1.8f,3.9f);
        // same ring rule as the FBX ship: fallback hull beam is 1.5 m (cube z scale above),
        // radius = 0.75+0.25, 5 cm above the river surface.
        AddTeamRing(e,1.5f+0.5f,RiverWaterY+0.05f-go.transform.position.y);
        entities.Add(e);
        if(team==0) game.ShowBanner(Loc.T("bn.ship_launch"));
        AudioManager.PlayId("unt_ship_launch");
        return e;
    }
    public Entity SpawnHero(int team)
    {
        foreach(var h in entities) if(h.kind=="hero"&&h.team==team&&h.Alive) return h;
        var hall=FindBuilding(team,"king"); if(hall==null) return null;
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"shadowknight":"knight"),
            hall.Pos+new Vector3(0,0,team==0?4f:-4f));
        e.kind="hero"; e.hp=e.maxHp=1600; e.dmg=130; e.speed=1.7f;
        SwapModel(e,Models.UnitModel("hero",CivOf(team)),1.05f);
        var glow=new GameObject("HeroGlow").AddComponent<Light>();
        glow.transform.SetParent(e.transform,false); glow.transform.localPosition=new Vector3(0,2.4f,0);
        glow.type=LightType.Point; glow.color=UiFactory.Gold; glow.intensity=1.6f; glow.range=6f;
        return e;
    }
    public bool HasDragon(int team)
    {
        foreach(var h in entities) if(h.kind=="dragon"&&h.team==team&&h.Alive) return true;
        return false;
    }
    public Entity SpawnDragon(int team)
    {
        foreach(var h in entities) if(h.kind=="dragon"&&h.team==team&&h.Alive) return h;
        var roost=FindBuilding(team,"dragonroost"); if(roost==null) return null;
        if(roost.buildingLevel<2) return null; // Adam: the dragon unlocks at a level, it does not scale
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"firemage":"knight"),
            roost.Pos+new Vector3(0,5.5f,team==0?3f:-3f));
        e.kind="dragon"; e.hp=e.maxHp=1200; e.dmg=100; e.rate=1.8f; e.range=6.5f;
        e.speed=3.1f; e.ranged=true; e.radius=1.3f;
        SwapModel(e,Models.UnitModel("dragon",CivOf(team)),0.55f);
        e.MakeBar(1.8f,2.2f);
        Burst(e.Pos,new Color(1f,0.55f,0.15f),50);
        AudioManager.PlayId("cbt_dragon_roar"); game.ShakeCamera(0.3f);
        if(team==0) game.ShowBanner(Loc.T("bn.dragon"));
        // voice (Kesho 2026-12-30 07:10 EET via main): the enemy's dragon is the warning; the
        // player's own dragon is already answered by the banner.
        if(team==1) VoiceAlerts.Say("dragon");
        return e;
    }

    public GameObject[] crystalHeartGo=new GameObject[2];
    public void SpawnCrystalHearts(){
        for(int team=0;team<2;team++){
            float sg=team==0?-1f:1f;
            var go=Models.Spawn("crystal_heart",world,new Vector3(6f,1.6f,sg*(30f+BaseShift)),0f,1f);
            if(go==null){ go=GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(world,false); go.transform.position=new Vector3(6f,1.6f,sg*(30f+BaseShift));
                go.transform.localScale=Vector3.one*1.4f;
                var m=Models.SafeMaterial("Standard"); m.color=new Color(0.9f,0.25f,0.55f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",new Color(1f,0.2f,0.5f)*1.8f);
                go.GetComponent<MeshRenderer>().material=m; }
            go.name="CrystalHeart_"+team; crystalHeartGo[team]=go;
        }
    }
    public Entity SpawnOcto(int team){
        if(OctoCount(team)>=5) return null; // capacity 5 only
        var roost=FindBuilding(team,"dragonroost"); if(roost==null) return null;
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"shadowknight":"knight"),BuildingGatePos(roost,1.6f));
        bool dark=CivOf(team)==1;
        e.kind="octo"; e.hp=e.maxHp=dark?800:900; e.dmg=dark?95:90; e.rate=1.6f; e.range=2.6f; e.speed=1.55f; e.radius=0.9f; // balance owner: soul reaper pays for its lifesteal with lower raw HP
        // the dark creature is Warrok now (2026-12-29, Kesho approved), replacing the soul reaper;
        // the light side keeps the octopus warrior
        // The soul reaper is retired: it is kept in the repo but is on no spawn path, so it can
        // never appear. If the beast package is missing from the build the slot shows the
        // octopus body as a visible stand-in and says so - never the old creature (main,
        // 2026-12-29: the fallback must be a temporary size or colour, not the reaper).
        // The Warrok model is not delivered yet (main, 2026-12-29), so the dark creature stands on a
        // model that IS in the build and says so once. A missing asset must never hold up a build.
        bool beastInBuild=Resources.Load<GameObject>("Models/wb_v1/Warrok_dark_beast")!=null;
        if(dark&&!beastInBuild)
            Debug.Log("[TKBEAST] Warrok is not in this build yet - the dark creature uses the octopus body");
        // the light octopus is a real body with the doc arms mounted on it (Kesho approved,
        // 2026-12-29), and its own colour so it never reads as the swordsman beside it
        // Kesho will not have the octopus read as the swordsman in another colour. The Castle
        // Guard body is one mesh with one material, so its helmet cannot be hidden by name;
        // the Peasant body has no helmet and a tunic instead of plate, and the four arms on its
        // back make it unmistakable from the gameplay camera (2026-12-29).
        if(!dark){
            // the raw Mixamo peasant, not the _Tpose copy whose embedded textures were stripped
            // and rewritten - Unity rejects that file, and the octopus body went with it
            // (main, 2026-12-30 08:07 EET). Peasant_Man.fbx imports clean.
            SwapModel(e,"Characters/Peasant_Man",1.15f);
            AttachDocArms(e.model,e.team);
        } else {
            SwapModel(e,beastInBuild?"Models/wb_v1/Warrok_dark_beast":"octo_warrior",1f);
            // The Warrok pack is authored in centimetres, so the body arrived 294 m tall and read
            // as a grey wall beside a soldier (main, 2026-12-30 10:48 EET: do not hand-scale it,
            // run it through the same normalisation the characters use). FitMixamo is that
            // normalisation: it measures the body, scales it to the role height and stands it on
            // the entity's ground point. The check that follows it lives in the proof.
            if(beastInBuild&&e.model!=null){
                float bk=Models.FitMixamo(e.model,e.model.transform,Models.MixamoHeight("beast"));
                Debug.Log("[TKBEAST] normalised to "+Models.MixamoHeight("beast").ToString("F2")+
                          "m, scale="+bk.ToString("F4"));
            }
        }
        e.MakeBar(1.6f,2.6f);
        Burst(e.Pos,new Color(0.6f,0.3f,1f),40); AudioManager.PlayId("cbt_octo_arrive");
        if(team==0) game.ShowBanner(CivOf(team)==1?Loc.T("bn.reaper"):Loc.T("bn.octo"));
        return e;
    }
    public Entity SpawnSpy(int team){
        if(SupplyCommitted(team)+1>SupplyCap(team)) return null; // F1, see SpawnShip
        var hut=FindHut(team); if(hut==null) return null;
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"magicarcher":"archer"),BuildingGatePos(hut,1.6f));
        e.kind="spy"; e.hp=e.maxHp=260; e.dmg=30; e.speed=1.95f; e.hunterState=0; e.stateT=0;
        e.workBind=hut; // Instinct 188923: the spy is the hut's man - if the hut falls he dies with it, like every worker
        SwapModel(e,"spy",0.95f);
        return e;
    }
    void UpdateSpies(float dt){
        foreach(var e in entities){
            if(e.kind!="spy"||!e.Alive) continue;
            int foe=1-e.team; float sg=foe==0?-1f:1f;
            var heartPos=new Vector3(9f,0,sg*42f);
            // enemy soldiers spot the spy inside their walls -> kill him
            bool spotted=false;
            foreach(var o in entities){
                if(o.team!=foe||!o.isUnit||!o.Alive||o.kind=="deer"||o.kind=="worker") continue;
                if(Vector3.Distance(o.Pos,e.Pos)<5.5f && Mathf.Sign(e.Pos.z)==sg && Mathf.Abs(e.Pos.z)>9f) spotted=true;
            }
            if(spotted && e.hunterState!=2){
                Damage(e,9999f,foe,"spy");
                if(e.team==0) game.ShowBanner(Loc.T("bn.spy_killed_ours"));
                if(e.team==0) VoiceAlerts.Say("spy"); // voice (Kesho 2026-12-30 07:10 EET via main): our spy was caught
                else game.ShowBanner(Loc.T("bn.spy_killed_theirs"));
                AudioManager.PlayId("cbt_spy_killed"); continue;
            }
            if(e.hunterState==0){ MoveToward(e,heartPos,dt);
                if(Vector3.Distance(e.Pos,heartPos)<1.6f){ e.hunterState=1; e.stateT=5f; } }
            else if(e.hunterState==1){ e.SetAnim(2); e.stateT-=dt; // mining/stealing crystal heart
                if(rng.NextDouble()<dt*3) Burst(heartPos+Vector3.up*1.6f,new Color(1f,0.35f,0.65f),5);
                if(e.stateT<=0){ e.hunterState=2; AudioManager.PlayId("cbt_spy_steal");
                    if(crystalHeartGo[foe]!=null) crystalHeartGo[foe].SetActive(false);
                    if(e.team==0) game.ShowBanner(Loc.T("bn.spy_stole")); } }
            else { var home=FindBuilding(e.team,"dragonroost")??FindHut(e.team);
                if(home==null) continue;
                MoveToward(e,home.Pos,dt);
                if(Vector3.Distance(e.Pos,home.Pos)<3f){
                    // Kesho via main, 2026-12-30 20:34 EET: the octopus cap of 5 is the sink, and a
                    // heart that can never be spent is just a counter going up. The spy still makes
                    // the trip and still dies delivering; only the sixth heart is not counted.
                    int have=e.team==0?crystalHearts[0]:crystalHearts[1];
                    bool room=have<OctoCap;
                    if(room){
                        if(IsTenBase&&e.owner>=0&&e.owner<10) crystalHeartsOwner[e.owner]++; else crystalHearts[e.team]++;
                    }
                    AudioManager.PlayId("cbt_heart_home");
                    if(e.team==0) game.ShowBanner(Loc.T(room?"bn.heart_home":"bn.heart_full"));
                    e.hp=0; e.dead=true; e.gameObject.SetActive(false);
                    // heart regrows in enemy village for next raid
                    if(crystalHeartGo[foe]!=null) crystalHeartGo[foe].SetActive(true);
                } }
        }
    }
    // treasure chest in mid-map: first unit to reach it opens it (gold burst)
    public GameObject chestGo; public bool chestOpened;
    public void SpawnChest(Vector3 pos)
    {
        chestOpened=false;
        chestGo=new GameObject("Chest"); chestGo.transform.SetParent(world,false);
        chestGo.transform.position=pos;
        var baseBox=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(baseBox.GetComponent<Collider>());
        baseBox.transform.SetParent(chestGo.transform,false);
        baseBox.transform.localPosition=new Vector3(0,0.45f,0);
        baseBox.transform.localScale=new Vector3(1.5f,0.9f,1.05f);
        baseBox.GetComponent<MeshRenderer>().material=Models.SafeMaterial("Standard",new Color(0.45f,0.26f,0.10f));
        var lid=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(lid.GetComponent<Collider>()); lid.name="Lid";
        lid.transform.SetParent(chestGo.transform,false);
        lid.transform.localPosition=new Vector3(0,1.05f,0);
        lid.transform.localScale=new Vector3(1.6f,0.35f,1.15f);
        lid.GetComponent<MeshRenderer>().material=Models.SafeMaterial("Standard",UiFactory.Gold);
        var glow=new GameObject("ChestGlow").AddComponent<Light>();
        glow.transform.SetParent(chestGo.transform,false);
        glow.transform.localPosition=new Vector3(0,1.6f,0);
        glow.type=LightType.Point; glow.color=UiFactory.Gold; glow.intensity=1.8f; glow.range=6f;
    }
    void UpdateChest()
    {
        if(chestGo==null||chestOpened) return;
        chestGo.transform.Rotate(0,18f*Time.deltaTime,0);
        foreach(var e in entities){
            if(!e.isUnit||!e.Alive||e.kind=="deer"||e.kind=="dragon") continue;
            if(Vector3.Distance(e.Pos,chestGo.transform.position)>2.0f) continue;
            chestOpened=true;
            var lid=chestGo.transform.Find("Lid");
            if(lid!=null){ lid.localPosition=new Vector3(0,1.5f,-0.75f); lid.localRotation=Quaternion.Euler(-105f,0,0); }
            Burst(chestGo.transform.position+Vector3.up*1.4f,UiFactory.Gold,70);
            Burst(chestGo.transform.position+Vector3.up*1.0f,new Color(1f,0.85f,0.3f),40);
            if(e.team==0){ elixirP+=ChestGold; wood[0]+=ChestWood; mana[0]=Mathf.Min(ManaCap,mana[0]+20f);
                game.ShowBanner(Loc.T("bn.chest_ours",Mathf.RoundToInt(ChestGold),ChestWood)); }
            else { elixirC+=350f; game.ShowAlert(Loc.T("bn.chest_theirs"),chestGo.transform.position); }
            game.ShowCoinPopup(chestGo.transform.position+Vector3.up*2.6f,"+350",e.team);
            AudioManager.PlayId("fb_chest");
            Destroy(chestGo,4f); chestGo=null;
            game.RefreshBattleHud();
            return;
        }
    }
    // tiered resource nodes: home (safe) -> mid -> centre mega-pile (contested)
    // ---- resource regeneration (Kesho via main, 2026-12-31 15:44 EET: "تمام" on the gradual refill) ----
    // Wood and iron piles come back. An emptied pile waits NodeEmptyWait, then refills linearly to its
    // own full amount over NodeRefillSeconds. Deer are NOT part of this and are untouched: a caught deer
    // is replaced on the spot by the hunter code, which is already infinite.
    // Both numbers are constants so the balance pass can tune them without touching a method, and
    // [TKNODE] prints them once per match so the record carries the numbers that were actually live.
    public const float NodeEmptyWait=30f;      // an emptied pile stays empty this long
    public const float NodeRefillSeconds=240f; // then 0 -> full over this long, linear
    public class ResNode{ public Vector3 pos; public int amount; public int maxAmount; public string type;
                          public GameObject visual; public float baseScale; public float emptyT; }
    public List<ResNode> nodes=new List<ResNode>();
    public void AddNode(string type,Vector3 pos,int amount,GameObject visual,float scale)
    { nodes.Add(new ResNode{type=type,pos=pos,amount=amount,maxAmount=amount,visual=visual,baseScale=scale}); }
    // One place decides whether a pile is empty, waiting or refilling, and it drives the visual from
    // the same number the harvest does - so a pile cannot be full in the data and invisible on screen,
    // or visible and empty. A pile with any amount above zero is harvestable again at once, which is
    // what BestNode already tests (it skips only at exactly zero).
    void UpdateNodes(float dt)
    {
        for(int i=0;i<nodes.Count;i++){
            var n=nodes[i];
            if(n==null) continue;
            if(n.amount>=n.maxAmount){ n.emptyT=0f; continue; }
            if(n.amount<=0){
                n.emptyT+=dt;
                if(n.emptyT<NodeEmptyWait) continue;
                n.amount=1;                       // the first unit of the refill: back on the map
                if(n.visual!=null) n.visual.SetActive(true);
            } else {
                // linear refill, and never past the pile's own full amount
                float perSec=n.maxAmount/NodeRefillSeconds;
                int before=n.amount;
                n.amount=Mathf.Min(n.maxAmount, n.amount+Mathf.Max(1,Mathf.RoundToInt(perSec*dt)));
                if(n.amount!=before && n.visual!=null){
                    float f=Mathf.Clamp01(n.amount/600f);
                    n.visual.transform.localScale=Vector3.one*n.baseScale*(0.35f+0.65f*f);
                }
                if(n.amount>=n.maxAmount) n.emptyT=0f;
            }
        }
    }
    public string NodeState()
    {
        int empty=0, refilling=0, full=0;
        for(int i=0;i<nodes.Count;i++){
            var n=nodes[i]; if(n==null) continue;
            if(n.amount<=0) empty++;
            else if(n.amount<n.maxAmount) refilling++;
            else full++;
        }
        return "emptyWait="+NodeEmptyWait.ToString("F0")+"s refill="+NodeRefillSeconds.ToString("F0")+"s"+
               " nodes="+nodes.Count+" empty="+empty+" refilling="+refilling+" full="+full;
    }
    ResNode BestNode(string type,int team)
    {
        // nearest non-depleted node to own base first; centre last
        ResNode best=null; float bd=1e9f;
        Vector3 home=new Vector3(0,0,team==0?-(38f+BaseShift):(38f+BaseShift));
        foreach(var n in nodes){
            if(n.type!=type||n.amount<=0) continue;
            float d=Vector3.Distance(n.pos,home);
            if(d<bd){bd=d;best=n;}
        }
        return best;
    }
    // Instinct 188599: per-building worker binding. A worker belongs to one
    // building of his job's kind, spawns/returns/revives there, and that
    // building's label counts only its own bound workers. Assignment picks
    // the least-bound finished building so two sawmills read 1+1, not 2+2.
    static bool BindCounts(Entity u){ return !u.boundDead&&(u.Alive||u.kind=="hunter"||u.kind=="lumberjack"||u.kind=="miner"); } // 188686
    public Entity LeastBoundBuilding(int team,string bkind,string job)
    {
        Entity best=null; int bestN=int.MaxValue;
        foreach(var b in entities){
            if(b.isUnit||b.kind!=bkind||b.team!=team||!b.Alive||b.constructT>0) continue;
            int n=0; foreach(var u in entities)
                if(u.kind==job&&u.team==team&&u.workBind==b&&u.mineBind==null&&BindCounts(u)) n++;
            if(n<bestN){ bestN=n; best=b; }
        }
        return best;
    }
    public Entity WorkHome(Entity e,string bkind)
    {
        if(e.boundDead) return null; // 188686: died with his building, no rebind/revive elsewhere
        var b=e.workBind;
        if(b!=null) // 188923: a bound worker NEVER transfers to another building of the same kind
            return (!b.isUnit&&b.kind==bkind&&b.team==e.team&&b.Alive)?b:null;
        e.workBind=LeastBoundBuilding(e.team,bkind,e.kind); // first binding only, for a never-bound worker
        return e.workBind;
    }
    void BalanceWorkerBinds(int team,string bkind,string job)
    {
        var buildings=new System.Collections.Generic.List<Entity>();
        foreach(var b in entities)
            if(!b.isUnit&&b.kind==bkind&&b.team==team&&b.Alive) buildings.Add(b); // incl. upgrading: binds survive it
        if(buildings.Count==0) return;
        foreach(var u in entities){
            if(u.kind!=job||u.team!=team||u.mineBind!=null||u.mineOrphan||!BindCounts(u)) continue; // 188682 orphan mine crew is not forge crew
            if(u.workBind==null) // first binding only
                u.workBind=LeastBoundBuilding(team,bkind,job);
        }
        // Instinct 188923: NO transfer between two buildings of the same
        // kind, ever. A newly finished building gets its OWN workers from
        // the crew top-up (spawned bound to it); an existing worker stays
        // his building's man until that building falls - and then he dies
        // with it (KillBoundWorkers), he does not move to the other one.
    }
    public Entity SpawnWorker(int team,string job,Entity home)
    {
        // Adam 189088: the builder spawned/idled/hammered at the gate on
        // the far side of his building (team 0 gate is +Z, camera looks
        // from the south-west), so Adam saw a building going up with no
        // worker on it. The builder now stands on the camera-facing
        // south-west corner, outside the scaffold. Other jobs keep the
        // gate exactly as before.
        Vector3 spawn=job=="builder"&&home!=null?BuilderSpot(home)
            :BuildingGatePos(home,1.6f,(entities.Count%5-2)*1.1f);
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"shadowknight":"swordsman"),spawn);
        e.kind=job; e.hp=e.maxHp=200; e.dmg=job=="builder"?0:15; e.speed=1.85f; e.ranged=false; e.hunterState=0;
        if(home!=null) e.owner=home.owner; // ten-base: worker belongs to the castle's owner (1v1: -1)
        // 188599 sawmill/forge crew; Adam 188705 builder binds to his castle
        if(home!=null&&(home.kind=="sawmill"||home.kind=="forge"||(job=="builder"&&home.kind=="king"))) e.workBind=home;
        SwapModel(e,Models.UnitModel("worker",CivOf(team)),0.95f);
        return e;
    }
    // Instinct 188712 (Adam approved «تمام»): the castle trains extra
    // builders for 150 gold, at most 3 per castle counting the starting
    // one (Adam 188705). Each builder builds ONE building at a time;
    // sites beyond the builder count wait in placement order and the
    // first builder to finish takes the head of the queue. A site's
    // timer only runs while its builder is on site hammering. Walls
    // are exempt - a dragged row rises as before; segment-by-segment
    // through one builder would take minutes. Dies with his castle
    // (188686 KillBoundWorkers covers kind "builder" on workBind).
    public int BuilderCount(Entity castle){
        int n=0; foreach(var e in entities)
            if(e.kind=="builder"&&e.workBind==castle&&!e.boundDead) n++;
        return n; }
    public bool TryTrainBuilder(Entity castle){
        if(castle==null||castle.kind!="king"||!castle.Alive) return false;
        if(BuilderCount(castle)>=BuilderCap) return false;
        if(SupplyCommitted(castle.team)+1>SupplyCap(castle.team)) return false;
        float gold=castle.team==0?elixirP:elixirC;
        if(gold<BuilderCost) return false;
        if(castle.team==0) elixirP-=BuilderCost; else elixirC-=BuilderCost;
        SpawnWorker(castle.team,"builder",castle);
        if(castle.team==0){ AudioManager.PlayId("unt_train_queued"); game.RefreshBattleHud(); }
        return true; }
    void AssignBuilders(){
        foreach(var e in entities){
            if(e.kind!="builder") continue;
            var s=e.builderSite;
            if(s!=null&&(e.dead||!s.Alive||s.constructT<=0)){
                if(s.siteBuilder==e) s.siteBuilder=null; e.builderSite=null; }
        }
        // sites in entities order = placement order = the queue; each
        // unclaimed site takes the nearest idle builder of its side.
        // owner -1 sites (placement does not stamp owner yet) match any
        // builder of the team, so ten-base construction cannot stall.
        foreach(var b in entities){
            if(b.isUnit||!b.Alive||b.constructT<=0||b.kind=="wall"||b.siteBuilder!=null) continue;
            Entity best=null; float bestD=1e9f;
            foreach(var e in entities){
                if(e.kind!="builder"||e.dead||!e.Alive||e.builderSite!=null) continue;
                if(e.team!=b.team) continue;
                if(b.owner>=0&&e.owner>=0&&b.owner!=e.owner) continue;
                float d=Vector3.Distance(e.Pos,b.Pos);
                if(d<bestD){ bestD=d; best=e; }
            }
            if(best!=null){ best.builderSite=b; b.siteBuilder=best; }
        }
    }
    public bool BuilderOnSite(Entity site){
        var e=site!=null?site.siteBuilder:null;
        return e!=null&&e.Alive&&!e.dead&&SurfaceDistance(e.Pos,site)<=2.0f;
    }
    // Adam via Instinct 189089/189090 (point 6): his rule is no building
    // starts until a free worker ARRIVES and builds. BuilderOnSite (within
    // 2 m of any wall) broke it: a builder passing the far/north wall on
    // his way to the visible south-west corner started the timer, scaffold
    // and progress bar while he was still walking - hidden behind the
    // building. The timer now runs only while he is actually hammering
    // (BuilderTick hunterState 1 at the corner / south half).
    public bool BuilderHammering(Entity site){
        var e=site!=null?site.siteBuilder:null;
        return e!=null&&e.Alive&&!e.dead&&e.builderSite==site&&e.hunterState==1;
    }
    // Adam 189088: where the builder visibly stands to build - the
    // south-west corner of the footprint, 1 m clear of both walls (the
    // scaffold stands 0.46 m out), on the side the default camera sees.
    // Same corner for both teams: the camera is Adam's either way.
    public Vector3 BuilderSpot(Entity b){
        if(b==null) return Vector3.zero;
        Vector2 h=BuildingHalfExtents(b);
        Vector3 corner=new Vector3(b.Pos.x-(h.x+1.0f),0f,b.Pos.z-(h.y+1.0f));
        if(!BuilderSpotBlocked(corner,b)) return SnapBuildSpot(corner,b);
        // Run 52910453295: the bow upgrade sat at constructT 45.00 with pending=True for a full minute,
        // and the timer check reported hammering=False while the builder walked. The corner he is told
        // to stand on is one metre off his own wall - and the starter village's buildings now reserve
        // the land their models actually occupy, so that corner can be inside a neighbour. He then walks
        // at a point he can never reach, BuilderHammering never turns true, and the site waits for ever.
        // The spot is now the first point on the camera-facing arc that is clear of every other
        // building's reservation, so there is always somewhere for him to stand.
        for(float r=1.0f;r<=7.0f;r+=1.0f){
            for(int a=0;a<=12;a++){
                float ang=Mathf.PI*(0.55f+0.9f*a/12f); // south-west round to south-east
                Vector3 q=new Vector3(b.Pos.x+Mathf.Cos(ang)*(h.x+r),0f,b.Pos.z-Mathf.Sin(ang)*(h.y+r));
                if(!BuilderSpotBlocked(q,b)) return SnapBuildSpot(q,b);
            }
        }
        return SnapBuildSpot(corner,b);
    }
    // The grid refuses more than the other buildings do: water, a wall, a tree, a neighbour's stamped
    // box. A spot the pathfinder cannot deliver him to is a spot he can never be at, and the arrival
    // test below would then fail for ever while he hammered in range (run 53047107657: hammering=True
    // at distSpot 4.30, surface 5.67, atSpot=False on every sample, 38 hard steps in one pass).
    // Snap to the point the grid will actually deliver him to; a free point is returned unchanged.
    Vector3 SnapBuildSpot(Vector3 p,Entity b){
        Vector3 snapped;
        if(Grid.NearestWalkable(p,b.team,out snapped)) return snapped;
        return p;
    }
    bool BuilderSpotBlocked(Vector3 p,Entity self){
        foreach(var o in entities){
            if(o==null||o==self||o.isUnit||!o.Alive) continue;
            Vector2 oh=BuildingHalfExtents(o);
            if(Mathf.Abs(p.x-o.Pos.x)<oh.x+0.35f&&Mathf.Abs(p.z-o.Pos.z)<oh.y+0.35f) return true;
        }
        return false;
    }
    // A builder walks the same grid the soldiers do. He used to steer straight at the corner, and with
    // the reserved land now the real model bodies a neighbour stopped him 49 m short and the site waited
    // for ever (run 52923520851: dist 54.76 -> 48.89 in 30 s, then frozen at 48.91 for the rest of the
    // minute, constructT 45.00, hammering=False). A straight line cannot go round a building; a path can.
    // The path is dropped and asked for again when the target moves, when it runs out, and when he has
    // made no progress for a second - so a new building on his route is answered by a new route.
    // The two fallback limits, named once (main, 2026-12-31 17:40 EET): routing is abandoned after
    // 8 s and the builder is stepped onto the site after 20 s. Both are seconds of walking, not
    // frames, so the numbers in the log and the numbers here are the same thing.
    const float BuilderStraightAfter=8f;
    const float BuilderStepAfter=20f;
    void BuilderWalk(Entity e,Vector3 spot,float dt)
    {
        if(e.buildPath==null || e.buildPathIx>=e.buildPath.Count ||
           Vector3.Distance(e.buildPathTarget,spot)>1.0f){
            e.buildPath=FindPathRaw(e.Pos,spot,e.team);
            e.buildPathIx=0; e.buildPathTarget=spot; e.buildStuckT=0f;
        }
        // A path of fewer than two points is not a route. PathGrid.Find returns the start cell alone
        // when it can reach nothing, and walking to your own cell is standing still - run 52940767224
        // froze the builder at dist=57.24 for the whole minute on exactly that. So a one-point answer
        // is treated as no answer and he walks straight at the corner, which is the old behaviour and
        // always makes progress until something is in the way.
        // Fallback (main, 2026-12-31 17:40 EET, after run 52979575919): after 8 s of walking without
        // arriving, routing is switched off and he walks straight at the spot. That run's own lines
        // show why it is needed: ix froze at 3 of 79, distWp circled between 0.12 and 1.26 m, net
        // movement 0.13 m/s against a 1.85 m/s walk, and the stuck timer stayed at 0.00 because it
        // measures progress to the site one frame at a time and a circle fakes half a metre of
        // progress every other frame. A path that does not arrive is worse than a straight line.
        bool usable=e.buildPath!=null&&e.buildPath.Count>=2&&e.builderWaitT<=BuilderStraightAfter;
        float before=Vector3.Distance(e.Pos,spot);
        if(!usable){
            MoveToward(e,spot,dt);
        } else {
            Vector3 wp=e.buildPath[Mathf.Min(e.buildPathIx,e.buildPath.Count-1)];
            // Advance on the nearest approach, not only on a frame that starts inside the radius
            // (main, 2026-12-31 18:03 EET). A unit circling a waypoint is inside it at the end of
            // every other frame and outside at the start, so a start-only test never fires: run
            // 52979575919 held the index at 3 of 79 for a whole minute while distWp went 0.12 to
            // 1.26 m. Checking after the step as well as before is what makes the circle count.
            bool closeBefore=Vector3.Distance(e.Pos,wp)<1.2f;
            MoveToward(e,wp,dt);
            bool closeAfter=Vector3.Distance(e.Pos,wp)<1.2f;
            if((closeBefore||closeAfter)&&e.buildPathIx<e.buildPath.Count-1) e.buildPathIx++;
        }
        float gained=before-Vector3.Distance(e.Pos,spot);
        if(gained<0.02f){
            e.buildStuckT+=dt;
            if(e.buildStuckT>1.0f){
                // Blocked on this waypoint: step past it and keep the rest of the route. Re-asking
                // the grid from the same cell returns the same route, which is the loop that kept
                // him 35 m short for a minute; the route is only thrown away when it runs out.
                e.buildStuckT=0f;
                if(usable && e.buildPathIx<e.buildPath.Count-1) e.buildPathIx++;
                else e.buildPath=null;
            }
        } else e.buildStuckT=0f;
        // One line a second, from inside the class that owns the walk (main, 2026-12-31 16:09 EET).
        // Three fixes were guesses because the only numbers were the distance to the corner and a
        // route index, and both looked innocent. This says which waypoint he is walking to, how far
        // it is, the walk speed he was given, the speed he actually achieved and how far he moved in
        // the last second - so a crawler names its own cause instead of being guessed at a fourth
        // time. Nothing here changes behaviour.
        if(Time.time>e.buildRouteT){
            e.buildRouteT=Time.time+1f;
            // main, 2026-01-01 13:01 EET: the NullReferenceException that killed the proof walk.
            // `usable` is computed before the stuck block below, and that block can set e.buildPath
            // to null; this line then indexed the null it had already been told was usable. The
            // walk died mid-pass, so the match-end and rewards checks after it never ran at all.
            Vector3 wpNow=(usable&&e.buildPath!=null&&e.buildPath.Count>0)
                ?e.buildPath[Mathf.Min(e.buildPathIx,e.buildPath.Count-1)]:spot;
            float moved=(e.buildRoutePos==Vector3.zero)?0f:Vector3.Distance(e.Pos,e.buildRoutePos);
            e.buildRoutePos=e.Pos;
            float spd=(e.team==0||e.team==1)?supplySpd[e.team]:1f;
            Debug.Log("[TKBLDROUTE] "+e.kind+" team="+e.team
                +" ix="+e.buildPathIx+"/"+(e.buildPath!=null?e.buildPath.Count:0)
                +" wp="+wpNow.x.ToString("F1")+","+wpNow.z.ToString("F1")
                +" distWp="+Vector3.Distance(e.Pos,wpNow).ToString("F2")
                +" moved1s="+moved.ToString("F2")+" vel="+e.vel.magnitude.ToString("F2")
                +" walk="+e.speed.ToString("F2")+" speedVar="+e.speedVar.ToString("F2")
                +" supply="+spd.ToString("F2")
                +" stuckT="+e.buildStuckT.ToString("F2")
                +" distSpot="+Vector3.Distance(e.Pos,spot).ToString("F2"));
        }
        // When he cannot get anywhere, say why from inside this class, at most every 5 s: a frozen
        // builder used to report only its distance, which cannot tell a dead builder from a bad route
        // from a corner inside a neighbour.
        if(e.buildStuckT>0.9f && Time.time>e.buildLogT){
            e.buildLogT=Time.time+5f;
            Vector3 here=e.Pos;
            Debug.Log("[TKBLDPATH] "+e.kind+" team="+e.team+" alive="+e.Alive+" dead="+e.dead+
                      " at "+here.x.ToString("F1")+","+here.z.ToString("F1")+
                      " spot="+spot.x.ToString("F1")+","+spot.z.ToString("F1")+
                      " dist="+Vector3.Distance(here,spot).ToString("F2")+
                      " route="+(e.buildPath!=null?e.buildPath.Count.ToString():"none")+
                      " usable="+usable+
                      " blockedHere="+BlockedForTest(here,e.team)+" blockedAtSpot="+BlockedForTest(spot,e.team));
        }
    }
    // The builder's own state, printed by the class that owns him (main, 2026-12-31 11:35 EET:
    // "diagnostics and check code print from inside the class that owns the member, never from the
    // driver reaching in"). The driver used to reconstruct this from the outside and got the subject
    // wrong: it printed spotBlocked from CanBuildAt, and a wall can never stand on a corner 1 m off a
    // wall, so that read True even when the corner was perfectly clear. This asks the builder's own
    // question - is the corner clear of other buildings - and adds the state that decides a stall:
    // whether he is alive at all, how far he still is, whether he has a route and how long he has
    // been stuck on it.
    // Is this point's cell blocked for this team in the movement grid? A frozen builder is almost
    // always one of three things - he is dead, his route is empty, or the cell he stands in is blocked
    // so no route can start there - and this names which, from inside the class that owns the grid.
    // One line per building kind actually standing: the model bound, the LOD the group is drawing at
    // gameplay distance, the spawn scale, the measured body against the reserved rect, and where the
    // base sits relative to the ground. Scale errors, a LOD that is not the one it should be, and a
    // model floating or buried are the three ways a building reads wrong without being the wrong
    // model, and all three are numbers (main, 2026-12-31 15:44 EET: sweep everything once).
    public void AuditModels()
    {
        var seen=new System.Collections.Generic.HashSet<string>();
        foreach(var e in entities){
            if(e==null||e.model==null||e.isUnit) continue;   // units are covered by the body dump
            string key=e.kind+"|"+e.team;
            if(!seen.Add(key)) continue;
            // The CORE body, decoration left out (main, 2026-12-31 17:03 EET). The union includes
            // decor flung metres from the building, which is what made the light barracks read as
            // BURIED by 3.28 m when its walls were standing on the ground. Both numbers are printed
            // so the difference is visible instead of argued about.
            Bounds b=new Bounds(e.Pos,Vector3.one); Bounds ball=b; bool first=true, firstAll=true;
            int decor=0;
            foreach(var r in e.model.GetComponentsInChildren<Renderer>(true)){
                if(r==null||r is ParticleSystemRenderer) continue;
                bool copy=false;
                for(var pt=r.transform;pt!=null&&pt!=e.model.transform;pt=pt.parent)
                    if(pt.GetComponent<Models.LodChild>()!=null){ copy=true; break; }
                if(copy) continue;
                if(firstAll){ ball=r.bounds; firstAll=false; } else ball.Encapsulate(r.bounds);
                if(GameBootstrap.IsDecorForAudit(r.gameObject.name)){ decor++; continue; }
                if(first){ b=r.bounds; first=false; } else b.Encapsulate(r.bounds);
            }
            if(first) b=ball;
            var lg=e.model.GetComponent<LODGroup>();
            string lod="none";
            if(lg!=null){
                var ls=lg.GetLODs(); int draw=-1;
                for(int i=0;i<ls.Length;i++)
                    if(ls[i].renderers!=null&&ls[i].renderers.Length>0&&ls[i].renderers[0]!=null&&ls[i].renderers[0].enabled){ draw=i; break; }
                lod="LOD"+draw+"/"+ls.Length;
            }
            Vector2 rect=BuildingHalfExtents(e);
            Debug.Log("[TKMODELAUDIT] "+e.kind+" team="+e.team+" model="+e.model.name+
                      " lod="+lod+" scale="+e.model.transform.localScale.x.ToString("F2")+
                      " body="+b.size.x.ToString("F2")+"x"+b.size.y.ToString("F2")+"x"+b.size.z.ToString("F2")+
                      " rect="+(rect.x*2f).ToString("F2")+"x"+(rect.y*2f).ToString("F2")+
                      " baseY="+(b.min.y-e.Pos.y).ToString("F2")+
                      " unionBaseY="+(ball.min.y-e.Pos.y).ToString("F2")+" decor="+decor+
                      ((b.min.y-e.Pos.y)>0.3f?" FLOATING":((b.min.y-e.Pos.y)<-0.3f?" BURIED":"")));
        }
    }
    // ---- texture audit (Kesho via main, 2026-12-31 15:32 EET: "راجع علي التكستشرات كلها") ----
    // The light wall rendered as six flat colours for who knows how long and nobody caught it until
    // Kesho circled stripes in a screenshot. This walks every model the match has spawned, counts the
    // distinct materials and how many of them carry no main texture, and prints one line per kind
    // that is short, then a single summary line. Deduplicated by material name, so the LOD copies do
    // not inflate the count, and it never modifies anything.
    public void AuditTextures()
    {
        // The UV column (main, 2026-12-31 16:11 EET): an untextured material is only half the
        // story, because a mesh with no uv channel will never take a sheet however many are bound.
        // The light wall is exactly that - six materials reported "textured" over a mesh with no
        // UVs at all, sampling one texel, which is why it went black instead of stony. Counted per
        // kind so the audit says "this kind cannot be textured" and not just "this material is bare".
        var perKind=new System.Collections.Generic.Dictionary<string,int[]>(); // [materials, bare, meshes, meshesWithUv]
        var bareNames=new System.Collections.Generic.Dictionary<string,string>();
        // The summary line caps the name list at 200 characters, so a model with fourteen bare slots
        // printed seven and looked complete (main, 2026-01-01 07:32 EET: he wants the full list, not
        // a sample). One line per bare slot, once per model and material, so the inventory is complete
        // and still short: [TKTEXSLOT] model=archery mat=iron mesh=ArcheryIron.
        var bareSlots=new System.Collections.Generic.HashSet<string>();
        foreach(var e in entities){
            if(e==null||e.model==null) continue;
            string tag=e.kind+(e.isUnit?(" team="+e.team):(" civ="+e.civ+" team="+e.team));
            var seen=new System.Collections.Generic.HashSet<string>();
            int mats=0, bare=0, meshes=0, uvMeshes=0;
            foreach(var r in e.model.GetComponentsInChildren<Renderer>(true)){
                if(r==null) continue;
                UnityEngine.Mesh me=null;
                var mf=r.GetComponent<MeshFilter>(); if(mf!=null) me=mf.sharedMesh;
                var sk=r as SkinnedMeshRenderer; if(me==null&&sk!=null) me=sk.sharedMesh;
                if(me!=null){
                    meshes++;
                    if(me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) uvMeshes++;
                }
                foreach(var m in r.sharedMaterials){
                    if(m==null) continue;
                    // Dedup by the material's OWN name: binding replaces a material with a copy, and
                    // Unity names the copy "X (Instance)", so the same material was counted twice -
                    // the light barracks read as 41 materials when its model carries 20 (Muse's list
                    // says 22 and the FBX says 20; the 41 was this audit's own arithmetic).
                    string mname=m.name; int inst=mname.IndexOf(" (Instance)");
                    if(inst>0) mname=mname.Substring(0,inst);
                    if(!seen.Add(mname)) continue;
                    mats++;
                    if(m.mainTexture==null){
                        bare++;
                        string key=e.kind;
                        if(bareSlots.Add(key+"|"+mname))
                            Debug.Log("[TKTEXSLOT] model="+key+" mat="+mname+" mesh="+(me!=null?me.name:"-")+
                                      " uv="+(me!=null&&me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)));
                        string prev; if(!bareNames.TryGetValue(key,out prev)||prev.Length<200)
                            bareNames[key]=(prev==null?"":prev)+" "+m.name;
                    }
                }
            }
            int[] acc; if(!perKind.TryGetValue(tag,out acc)){ acc=new int[4]; perKind[tag]=acc; }
            acc[0]+=mats; acc[1]+=bare; acc[2]+=meshes; acc[3]+=uvMeshes;
        }
        int totalMat=0, totalBare=0, totalMesh=0, totalUv=0; string offenders="";
        foreach(var kv in perKind){
            totalMat+=kv.Value[0]; totalBare+=kv.Value[1]; totalMesh+=kv.Value[2]; totalUv+=kv.Value[3];
            bool noUv=kv.Value[2]>0&&kv.Value[3]==0;
            // The castle prints whether or not it is short (Instinct, 2026-01-01 09:01 EET). Muse's
            // 19 dark sheets turned out to be byte-identical to files already in ca2/textures, and
            // the only reason neither of us could say whether they were bound is that this audit
            // lists offending kinds only - a clean castle printed no row at all, which reads the
            // same as a castle that was never audited.
            bool always=kv.Key.StartsWith("king");
            if(kv.Value[1]>0||noUv||always){
                string nm; bareNames.TryGetValue(kv.Key.Split(' ')[0],out nm);
                Debug.Log("[TKTEXAUDIT] "+kv.Key+" materials="+kv.Value[0]+" untextured="+kv.Value[1]
                    +" uv="+kv.Value[3]+"/"+kv.Value[2]+(noUv?" NO-UV-CHANNEL":"")+" ->"+(nm==null?"":nm));
                // A kind that is only here because it always prints - the castle - is not an offender
                // and must not appear in the summary list beside the ones that are (Instinct,
                // 2026-01-01 11:19 EET: run 53113627081 printed offenders=king(0/19) twice).
                if((kv.Value[1]>0||noUv)&&offenders.Length<400)
                    offenders+=kv.Key.Split(' ')[0]+"("+kv.Value[1]+"/"+kv.Value[0]+(noUv?",NOUV":"")+") ";
            }
        }
        Debug.Log("[TKTEXAUDIT] SUMMARY models="+perKind.Count+" materials="+totalMat+" untextured="+totalBare
                  +" meshes="+totalMesh+" withUv="+totalUv+
                  (totalBare>0||totalUv<totalMesh?" offenders="+offenders.Trim():" - every material carries a texture and every mesh has a uv channel"));
    }
    public bool BlockedForTest(Vector3 p,int team)
    {
        Grid.WorldToCell(p,out int cx,out int cz);
        return Grid.BlockedFor(cx,cz,team);
    }
    // One definition of "he is at the spot", so the tick and the log cannot disagree about it.
    public bool AtBuildSpot(Entity e, Entity site)
    {
        if(e==null||site==null) return false;
        Vector3 spot=BuilderSpot(site);
        return Vector3.Distance(e.Pos,spot)<=0.7f
            ||(SurfaceDistance(e.Pos,site)<=2.0f&&e.Pos.z<=site.Pos.z);
    }
    public string BuilderState(Entity site)
    {
        if(site==null) return "no site";
        var e=site.siteBuilder;
        Vector3 spot=BuilderSpot(site);
        // The same test BuilderTick uses (Instinct, 2026-12-31 21:45 EET). This line printed the
        // narrow 0.7 m test only, so every sample read atSpot=False while he was in hammer range
        // at 4.23 m and constructT was falling - a number that measured something else than the
        // behaviour it was quoted for.
        bool atSpot=AtBuildSpot(e,site);
        return "builder="+(e!=null?e.kind:"none")+
               " alive="+(e!=null&&e.Alive)+" dead="+(e!=null&&e.dead)+
               " dist="+(e!=null?Vector3.Distance(e.Pos,spot).ToString("F2"):"-")+
               " spot="+spot.x.ToString("F1")+","+spot.z.ToString("F1")+
               " spotClear="+!BuilderSpotBlocked(spot,site)+
               " atSpot="+atSpot+
               " route="+(e!=null&&e.buildPath!=null?e.buildPath.Count.ToString():"none")+
               " routeIx="+(e!=null?e.buildPathIx:0)+
               " stuckT="+(e!=null?e.buildStuckT.ToString("F2"):"-")+
               " hammering="+BuilderHammering(site)+
               " constructT="+site.constructT.ToString("F2")+
               " pending="+site.pendingLevel+
               // Run 52998076389: the bow upgrade advanced 43.67 -> 33.00 while the distance cycled
               // through the same four values every 20 s, so he hammers, leaves, comes back. These two
               // say whether the site still has him as its builder at the moment he is 16 m away -
               // which is the difference between losing the claim and walking a route that leaves.
               " claimed="+(site.siteBuilder!=null)+
               " claimedByHim="+(site.siteBuilder==e)+
               " builderSite="+(e.builderSite!=null?e.builderSite.kind:"none")+
               " latched="+(e!=null&&e.builderLatch)+
               " latchMoved="+(e!=null&&e.builderLatch?Vector3.Distance(e.Pos,e.builderLatchPos).ToString("F2"):"-");
    }
    void BuilderTick(Entity e,float dt)
    {
        if(e.dead){
            if(e.boundDead) return;
            e.deathT+=dt;
            if(e.deathT>10f&&SupplyUsed(e.team)+1<=SupplyCap(e.team)){
                var home=e.workBind;
                if(home!=null&&home.Alive){ e.dead=false; e.hp=e.maxHp; e.gameObject.SetActive(true);
                    e.transform.position=BuilderSpot(home); e.hunterState=0; } // 189088 visible corner
            }
            return;
        }
        if(!e.Alive) return;
        e.hasOrder=false; e.target=null; // never a soldier
        Entity site=e.builderSite; // 188712: his one claimed site, never a second
        if(site!=null&&site.Alive&&site.constructT>0){
            // 189088: hammer on the camera-facing corner. Stopping at the
            // first point within 2 m of the walls put him behind the
            // building whenever he approached from the far side; he now
            // walks to the corner, or hammers from the south half if the
            // corner itself is blocked by a neighbour.
            Vector3 spot=BuilderSpot(site);
            bool atSpot=AtBuildSpot(e,site);
            // Sticky arrival: once he has been in hammer range he stays there until the building is
            // done or something pushes him clear of its own footprint. Re-testing the half-plane
            // every frame is what sent him round the same five-node route again and again.
            // The latch holds while he is still where he arrived (Instinct, 2026-12-31 22:52 EET).
            // Run 53028669259 showed the first version releasing him the same frame he started: at the
            // hammer position he is 4.33 m from the corner spot, so SurfaceDistance is already wider
            // than site.radius and the latch let go, and the 20 s lap started again. Displacement is
            // the honest test - if nothing has pushed him more than the arrival radius, he is still
            // building there.
            if(!atSpot&&e.builderLatch&&Vector3.Distance(e.Pos,e.builderLatchPos)<=0.75f) atSpot=true;
            if(atSpot&&!e.builderLatch) e.builderLatchPos=e.Pos;
            e.builderLatch=atSpot;
            // Adam 189090: he hammers at the corner, and passing within 2 m of a wall is not
            // building. But a corner that a neighbour blocks can never be reached, and the site
            // then waited for ever - the proof run watched constructT 10.00 -> 10.00 across 15 s
            // with hammering=False. After six seconds of walking to it, any stopped position
            // within 2 m of the site counts. He still has to get there and stand, so walking past
            // a wall is still not building, and a site can no longer deadlock on a blocked corner.
            if(!atSpot){
                e.builderWaitT+=dt;
                if(e.builderWaitT>6f&&SurfaceDistance(e.Pos,site)<=2.0f) atSpot=true;
                // Hard fallback (main, 2026-12-31 17:40 EET): a builder that always builds is worth
                // more than a correct pathfinder that arrives next week. Twenty seconds of walking at
                // a spot he has not reached and he is put on it, and the line says so, so the next run
                // reports how often the fallback was needed instead of hiding it.
                if(!atSpot&&e.builderWaitT>BuilderStepAfter){
                    float was=Vector3.Distance(e.Pos,spot);
                    e.transform.position=new Vector3(spot.x,e.transform.position.y,spot.z);
                    e.vel=Vector3.zero; e.buildPath=null; e.buildStuckT=0f; e.builderWaitT=0f;
                    atSpot=true;
                    Debug.Log("[TKBLDSTEP] "+e.kind+" team="+e.team+" stepped onto the site after "
                        +BuilderStepAfter.ToString("F0")+"s of walking; distance was "+was.ToString("F2")
                        +"m, route was "+(e.buildPath!=null?e.buildPath.Count.ToString():"none"));
                }
            } else e.builderWaitT=0f;
            // One line a second from inside the block that decides it (Instinct, 2026-12-31 23:29
            // EET). Four fixes have been guesses because the only evidence was a 5 s sample of the
            // distance, which cannot show which of the four terms failed. This prints all of them:
            // the distance to the spot, the surface distance, the z test, the latch and how far he
            // has been moved, and where he stands against where the site is.
            if(Time.time>e.buildSpotT){
                e.buildSpotT=Time.time+1f;
                // Main, 2026-01-01 01:45 EET: the footprint radius, the computed hammer point and the
                // surface distance it produces go in every line, and so does whether the grid can even
                // deliver him to it. He stops at 5.67 m surface distance on every lap while the spot
                // is 1.0 m outside his wall and the grid only blocks half-extent plus 0.4 m, so one of
                // those three numbers is not what the code believes. This prints all of them.
                Vector2 fpH=BuildingHalfExtents(site);
                string pathEnd="none";
                if(e.buildPath!=null&&e.buildPath.Count>0){
                    Vector3 last=e.buildPath[e.buildPath.Count-1];
                    pathEnd=last.x.ToString("F1")+","+last.z.ToString("F1")+"@"+Vector3.Distance(last,spot).ToString("F1");
                }
                Debug.Log("[TKBLDSPOT] "+e.kind+" siteKind="+site.kind+" fp="+fpH.x.ToString("F2")+"x"+fpH.y.ToString("F2")
                    +" spot="+spot.x.ToString("F1")+","+spot.z.ToString("F1")
                    +" spotSurf="+SurfaceDistance(spot,site).ToString("F2")
                    +" spotBlocked="+BlockedForTest(spot,e.team)
                    +" pathEnd="+pathEnd
                    +" distSpot="+Vector3.Distance(e.Pos,spot).ToString("F2")
                    +" surface="+SurfaceDistance(e.Pos,site).ToString("F2")
                    +" zOK="+(e.Pos.z<=site.Pos.z)
                    +" atSpot="+atSpot+" latched="+e.builderLatch
                    +" moved="+(e.builderLatch?Vector3.Distance(e.Pos,e.builderLatchPos).ToString("F2"):"-")
                    +" hammering="+BuilderHammering(site)
                    +" waitT="+e.builderWaitT.ToString("F1")
                    +" pos="+e.Pos.x.ToString("F1")+","+e.Pos.z.ToString("F1")
                    +" site="+site.Pos.x.ToString("F1")+","+site.Pos.z.ToString("F1"));
            }
            if(!atSpot){ e.hunterState=0; BuilderWalk(e,spot,dt); }
            else {
                e.hunterState=1; e.vel=Vector3.zero; FaceToward(e,site.Pos,dt); e.SetAnim(4); // the build loop, not Attack
                // 2026-12-30 (main, 19:25 EET): the sound rides the swing, not a free-running timer.
                // It fires when the Build state's own clock crosses the contact fraction, so the hit
                // and the sound are one event and cannot drift apart. The construction loop stays
                // underneath as the bed. cbt_melee_stone is the catalogue's "strike on a building".
                float nt = 0f;
                if (e.anim != null) { nt = e.anim.GetCurrentAnimatorStateInfo(0).normalizedTime; nt -= Mathf.Floor(nt); }
                if (nt >= BuildContact && !e.hammerHit) { e.hammerHit = true; AudioManager.PlayId("cbt_melee_stone", 0.55f); }
                else if (nt < BuildContact * 0.5f && e.hammerHit) e.hammerHit = false;
            }
            return;
        }
        e.hunterState=0;
        var castle=e.workBind;
        if(castle==null||!castle.Alive){ e.SetAnim(0); e.vel=Vector3.zero; return; }
        int slot=0; foreach(var o in entities){ if(o==e) break;
            if(o.kind=="builder"&&o.workBind==castle&&!o.boundDead) slot++; }
        Vector3 idle=BuilderSpot(castle)+new Vector3((slot-1)*1.6f,0f,0f); // 189088
        if(Vector3.Distance(e.Pos,idle)>0.8f) MoveToward(e,idle,dt);
        else { e.SetAnim(0); e.vel=Vector3.zero; }
    }
    void UpdateWorkers(float dt)
    {
        for(int t=0;t<2;t++){ BalanceWorkerBinds(t,"sawmill","lumberjack"); BalanceWorkerBinds(t,"forge","miner"); }
        foreach(var e in SnapshotEntities()){
            if(e.mineBind!=null){ MineMinerTick(e,dt); continue; } // mine crew: stays at the shaft
            if(e.mineOrphan){ e.boundDead=true; e.mineOrphan=false; // 188923: no standing orphan - he died with his mine
                if(e.Alive) Kill(e); else { e.hp=0; e.dead=true; } continue; }
            if(e.kind=="builder"){ BuilderTick(e,dt); continue; } // Adam 188705
            if(e.kind!="lumberjack"&&e.kind!="miner") continue;
            if(e.dead){
                if(e.boundDead) continue; // 188686: ReleaseDead takes the corpse, no revive
                e.deathT+=dt;
                // F2: revive re-checks the cap before landing (his slot
                // is already reserved in SupplyCommitted, so this only
                // bites after a cap drop / ungated fill).
                if(e.deathT>10f&&SupplyUsed(e.team)+1<=SupplyCap(e.team)){
                    var home=WorkHome(e,e.kind=="lumberjack"?"sawmill":"forge"); // 188599: revive at HIS building
                    if(home!=null){ e.dead=false; e.hp=e.maxHp; e.gameObject.SetActive(true);
                        e.transform.position=home.Pos; e.hunterState=0; }
                }
                continue;
            }
            if(!e.Alive) continue;
            var homeB=WorkHome(e,e.kind=="lumberjack"?"sawmill":"forge"); // 188599
            if(homeB==null){ e.SetAnim(0); continue; } // unbound only; a bound worker died with his building (188686), never castle fallback
            var node=BestNode(e.kind=="lumberjack"?"wood":"iron",e.team);
            Vector3 workSpot = node!=null?node.pos
                : new Vector3(e.team==0?-15.5f:15.5f,0,e.team==0?-8f:8f);
            if(node!=null && Mathf.Abs(node.pos.z)<3f && e.team==0)
                game.ShowAlert(Loc.T("bn.middle_pile"),node.pos);
            if(e.kind=="miner" && e.hunterState==0 && (e.team==0?elixirP:elixirC)>=GoldCap(e.team)){ e.SetAnim(0); continue; } // gold store full
            // Kesho via main, 2026-12-30 20:35 EET: at the cap he stands down at his own building
            // instead of walking out for a load he cannot deposit.
            bool storeFull=e.kind=="lumberjack"?wood[e.team]>=WoodCap(e.team):iron[e.team]>=IronCap(e.team);
            if(storeFull!=e.storeStoodDown){
                e.storeStoodDown=storeFull;
                Debug.Log("[TKRES] "+(storeFull?"standdown":"resume")+" kind="+e.kind+" team="+e.team+
                          " stored="+(e.kind=="lumberjack"?wood[e.team]:iron[e.team])+
                          " cap="+(e.kind=="lumberjack"?WoodCap(e.team):IronCap(e.team))+
                          " t="+matchElapsed.ToString("F1"));
            }
            if(storeFull && e.hunterState==0){ MoveToward(e,homeB.Pos,dt); e.SetAnim(0); continue; }
            if(e.hunterState==0){ MoveToward(e,workSpot,dt);
                if(Vector3.Distance(e.Pos,workSpot)<1.2f){ e.hunterState=1;
                    // Instinct 188697 point 5: a lumberjack bound to a sawmill /
                    // miner bound to a forge works 25% faster (4 s -> 3.2 s cycle).
                    e.stateT=(homeB.kind=="sawmill"||homeB.kind=="forge")?4f/1.25f:4f; } }
            else if(e.hunterState==1){ e.SetAnim(2); e.stateT-=dt; // chop / mine
                // 188697 sweep: this decrement was missing entirely (spy/
                // fisherman/cook all have it), so a lumberjack/miner who
                // reached his node chopped forever and never deposited.
                if(e.team==0&&rng.NextDouble()<dt*0.8) AudioManager.PlayId(e.kind=="lumberjack"?"eco_chop_wood":"eco_mine_iron",0.7f);
                if(rng.NextDouble()<dt*2) Burst(workSpot+Vector3.up*1.2f,
                    e.kind=="lumberjack"?new Color(0.55f,0.38f,0.2f):new Color(0.75f,0.78f,0.85f),4);
                if(e.stateT<=0){
                    e.hunterState=2;
                    var n2=BestNode(e.kind=="lumberjack"?"wood":"iron",e.team);
                    if(n2!=null){
                        n2.amount-=12;
                        if(n2.visual!=null){
                            float f=Mathf.Clamp01(n2.amount/600f);
                            n2.visual.transform.localScale=Vector3.one*n2.baseScale*(0.35f+0.65f*f);
                            if(n2.amount<=0) n2.visual.SetActive(false);
                        }
                    }
                } }
            else if(e.hunterState==2){
                Vector3 homePos=homeB.Pos;
                MoveToward(e,homePos,dt); // carry log / iron back to his building (188480)
                if(Vector3.Distance(e.Pos,homePos)<2.6f){
                    // the ceiling can never lower what is already stored: a cap that fell - a
                    // sawmill destroyed - must not delete a stock on the next delivery
                    if(e.kind=="lumberjack"){ int wc=WoodCap(e.team); if(wood[e.team]<wc) wood[e.team]=Mathf.Min(wc,wood[e.team]+LumberTick); }
                    else { int ic=IronCap(e.team); if(iron[e.team]<ic) iron[e.team]=Mathf.Min(ic,iron[e.team]+IronTick);
                        if(e.team==0) elixirP=Mathf.Min(GoldCap(0),elixirP+IronGoldTick); else elixirC=Mathf.Min(GoldCap(1),elixirC+IronGoldTick); } // visible gold mining
                    game.ShowCoinPopup(homeB.Pos+Vector3.up*3f,
                        e.kind=="lumberjack"?Loc.T("bn.wood_tick",LumberTick):Loc.T("bn.iron_tick",IronTick,IronGoldTick),e.team,false); // 189760: wood/iron say their word, no coin beside them
                    CheckCraftTiers(e.team);
                    e.hunterState=0;
                    game.RefreshBattleHud();
                } }
        }
    }
    // ---------------- gold mine / gold store (Adam: economy only) ----------------
    // No combat value anywhere in this block: the mine makes gold, the store
    // raises the ceiling, the miners are the visible crew and nothing else.
    public bool econBusy;
    // Kesho approved the balance table on 2026-01-01 12:46 EET via main: 4 / 7 / 11 per second by mine
    // level. At 2/4/7 a level-1 mine paid 2/s, so a ten-minute match yielded about 3,400 elixir
    // against 2,600 of buildings - there was no army in that budget.
    public static int MineRate(int lvl){ return lvl<=1?4:lvl==2?7:11; }          // elixir per second
    // One source for the passive trickle both sides get (was a literal 1.2 in the regen loop). Kesho
    // approved 2.0 with the mine rates above.
    public const float PassiveElixirRate = 2.0f;
    // The 1v1 base trickle the regen loop pays on top of the passive above. It stayed a literal
    // 1.2 in that loop when the passive moved to the constant, so the match pays 3.2/s and the
    // readout showed 2.0/s: run 53218451242 read [TKRV] hud integral hudSum=20.0 walletDelta=32.0
    // over 10 s, DISAGREE on every interval (Instinct, 2027-01-02 09:48 EET). One constant now
    // feeds the payment, the readout and the gross counter, so the number on screen is the number
    // the wallet gets. Whether the extra 1.2 should keep being paid is Kesho's call, not this
    // constant's: remove it here and the readout follows on its own.
    public const float MatchTrickleElixirRate = 1.2f;
    // mine: 360 and 540 on purpose - at +2/s and +3/s that is 180s of payback
    // at every level (Adam: flat three minutes, income stays 2/4/7).
    // every building has three levels. Cost x1.8 and time x1.6 per level, on a
    // base number per tier, so a 200-gold farm is not priced like a 450 tower.
    // The gold mine and the gold store keep the numbers Adam approved.
    public static int BuildingTier(string kind){
        switch(kind){
            case "barracks": case "archery": case "knighthall": case "forge": return 0;
            case "archertower": case "hospital": case "port": return 1;
            case "dragonroost": return 3;
            default: return 2; // economy
        }
    }
    public static int TierBaseCost(int tier){ return tier==0?300:tier==1?400:tier==3?800:180; }
    public static float TierBaseTime(int tier){ return tier==0?45f:tier==1?60f:tier==3?90f:30f; }
    public static int EconUpgradeCost(string kind,int lvl){
        if(lvl>=3) return 0;
        if(kind=="elixirmine") return lvl==1?360:450;    // Instinct 2026-12-29 14:09: the third level is 450, not 540
        if(kind=="elixirstore") return lvl==1?500:1200;  // approved, do not re-tune
        int baseC=TierBaseCost(BuildingTier(kind));
        return lvl==1?baseC:Mathf.RoundToInt(baseC*1.8f/10f)*10;
    }
    public static float EconUpgradeTime(string kind,int lvl){
        if(lvl>=3) return 0f;
        if(kind=="elixirmine") return lvl==1?90f:120f;  // approved
        if(kind=="elixirstore") return lvl==1?45f:75f;  // approved
        float baseT=TierBaseTime(BuildingTier(kind));
        return lvl==1?baseT:baseT*1.6f;
    }
    // one entry point for the player UI and the CPU: pay, then the building
    // goes through the same construction timer as a fresh build, so the stages
    // show for every level (Adam).
    public bool StartEconUpgrade(Entity b){
        if(b==null||!b.Alive) return false;
        if(b.isUnit||b.kind=="king"||b.kind=="wall") return false; // castle keeps castleTier, walls do not upgrade
        if(b.constructT>0||b.pendingLevel>0||b.buildingLevel>=3) return false;
        int cost=EconUpgradeCost(b.kind,b.buildingLevel);
        // Kesho via main, 2026-12-30 20:30 EET: an upgrade costs wood and iron too, on the same
        // 1.5x / 2.7x ladder as the build. This is the one entry point the player and the CPU
        // both come through, so neither side can pay a different price.
        int uw=UpgradeWoodCost(b.kind,b.buildingLevel), ui=UpgradeIronCost(b.kind,b.buildingLevel);
        if(!CanAfford(b.team,cost,uw,ui)) return false;
        Charge(b.team,cost,uw,ui);
        b.pendingLevel=b.buildingLevel+1;
        b.constructTotal=b.constructT=EconUpgradeTime(b.kind,b.buildingLevel);
        b.buildSite=null;
        return true;
    }
    // income is paid by the mine, not by the miners: the crew size is Adam's
    // 2/3/4 for the look, the rate is 2/4/7 for the money. The ceiling is the
    // gold store: a full store stalls the mine and the crew stops swinging.
    void UpdateMines(float dt){
        foreach(var e in SnapshotEntities()){
            if(e.kind!="elixirmine"||!e.Alive||e.constructT>0) continue;
            int lvl=Mathf.Clamp(e.buildingLevel,1,3);
            float cap=GoldCap(e.team);
            float cur=e.team==0?elixirP:elixirC;
            bool full=cur>=cap-0.01f;
            if(!full){
                float gain=dt*MineRate(lvl);
                if(e.team==0){ elixirP=Mathf.Min(cap,elixirP+gain); grossMineP+=gain; }
                else { elixirC=Mathf.Min(cap,elixirC+gain); grossMineC+=gain; }
            }
            SyncMineMiners(e,lvl,full);
        }
    }
    int CountMineMiners(Entity mine){
        // Count the dead who will revive too (MineMinerTick brings a dead
        // bound miner back after 10 s, and ReleaseDead never releases
        // miners): counting Alive only spawned a replacement at once and
        // then the corpse revived on top of it, growing the crew +1 per
        // death cycle past want=lvl+1. Instinct decision 2026-12-26:
        // fix the count, keep both mechanisms.
        int n=0; foreach(var u in entities) if(u.mineBind==mine&&!u.boundDead) n++; // 188686
        return n;
    }
    Vector3 MineSpot(Entity mine,int i,int want){
        Vector3 fwd=mine.model!=null?mine.model.transform.forward:mine.transform.forward;
        fwd.y=0f; if(fwd.sqrMagnitude<0.001f) fwd=Vector3.forward; fwd.Normalize();
        Vector3 right=Vector3.Cross(Vector3.up,fwd);
        float a=want<=1?0f:Mathf.Lerp(-0.62f,0.62f,(float)i/Mathf.Max(1,want-1));
        float r=2.25f;
        return mine.Pos+fwd*(Mathf.Cos(a)*r)+right*(Mathf.Sin(a)*r);
    }
    void SyncMineMiners(Entity mine,int lvl,bool stalled){
        int want=lvl+1;
        int have=CountMineMiners(mine);
        for(int i=have;i<want;i++){
            // Instinct 188923: no orphan adoption, no transfer. A mine's
            // crew dies with that mine (KillBoundWorkers); a rebuilt or
            // second mine fields its OWN new miners, spawned bound to it.
            Entity w=SpawnWorker(mine.team,"miner",mine); if(w==null) break;
            w.mineBind=mine; w.mineOrphan=false;
            int idx=CountMineMiners(mine)-1;
            w.mineSpot=MineSpot(mine,idx,want);
            w.transform.position=w.mineSpot; w.prevPos=w.mineSpot;
            w.hunterState=stalled?0:1; w.SetAnim(stalled?0:2);
        }
    }
    void MineMinerTick(Entity u,float dt){
        if(u.boundDead) return; // 188686: died with his mine, no orphan adoption/revive
        var m=u.mineBind;
        if(m==null||!m.Alive){ // 188923: his mine is gone = he dies with it, never an orphan for another mine
            u.boundDead=true; u.mineOrphan=false;
            if(u.Alive) Kill(u); else { u.hp=0; u.dead=true; }
            return; }
        if(u.dead){
            u.deathT+=dt;
            if(u.deathT>10f&&SupplyUsed(u.team)+1<=SupplyCap(u.team)){ u.dead=false; u.hp=u.maxHp; u.gameObject.SetActive(true); // F2 cap recheck
                u.transform.position=u.mineSpot; u.hunterState=0; }
            return;
        }
        if(!u.Alive) return;
        Vector3 d=u.mineSpot-u.Pos; d.y=0f;
        if(d.sqrMagnitude>0.25f){ u.SetAnim(0); u.hunterState=0; MoveToward(u,u.mineSpot,dt); return; }
        // face the shaft he is working, then keep the pick going
        Vector3 to=m.Pos-u.Pos; to.y=0f;
        if(to.sqrMagnitude>0.001f)
            u.transform.rotation=Quaternion.Slerp(u.transform.rotation,Quaternion.LookRotation(to),Mathf.Min(1f,dt*6f));
        bool working=m.constructT<=0&&(u.team==0?elixirP:elixirC)<GoldCap(u.team)-0.01f;
        u.hunterState=working?1:0;
        u.SetAnim(working?2:0);
    }
    // what a level buys. Nothing here touches a unit stat: buildings only.
    void ApplyLevelBenefit(Entity e,int from,int to){
        int steps=Mathf.Max(1,to-from);
        if(e.kind=="archertower"){
            // the tower gets tougher and shoots further, the archers in it do not
            e.maxHp*=Mathf.Pow(1.35f,steps); e.hp=e.maxHp;
            e.range*=Mathf.Pow(1.08f,steps);
        } else {
            e.maxHp*=Mathf.Pow(1.3f,steps); e.hp=e.maxHp;
        }
    }
    // production buildings: 15% faster per level, one more queue slot per level
    public static float TrainTimeFactor(Entity b){
        if(b==null||BuildingTier(b.kind)!=0) return 1f;
        return Mathf.Pow(0.85f,Mathf.Clamp(b.buildingLevel,1,3)-1);
    }
    public static int QueueSlots(Entity b){
        if(b==null) return 6;
        return 6+Mathf.Clamp(b.buildingLevel,1,3)-1;
    }
    // hospital: every patient heals faster with the best hospital of that side
    public float HospitalHealMul(int team){
        int lvl=1;
        foreach(var h in entities) if(h.team==team&&h.kind=="hospital"&&h.Alive&&h.buildingLevel>lvl) lvl=h.buildingLevel;
        return 1f+0.35f*(lvl-1);
    }
    void DressTick(Entity e){
        // fishery v5 (2026-12-29): its 19 Anim_ parts (boats, nets, fish, banners, lantern,
        // drying rack) are driven by the same name-driven idle system, so it is dressed here
        // too. Nothing else about DressTick applies to it: BuildingArt.Build only builds the
        // procedural econ art for the three kinds above.
        // forge v11 and sawmill v10 joined on 2026-12-30: their parts are already named
        // Anim_Spin_SawBlade, Anim_Bob_Bellows, Anim_Rise_Sparks and so on, but this filter kept
        // the idle driver from ever reaching them, so both stood still (Kesho). BuildingArt.Build
        // only draws procedural econ art for the kinds that ask for it, so the two are safe here.
        if(e.kind!="elixirmine"&&e.kind!="elixirstore"&&e.kind!="waterworks"&&e.kind!="fishery"
           &&e.kind!="forge"&&e.kind!="sawmill") return;
        bool fresh=e.econArt==null;
        if(e.econArt!=null&&e.dressLevel==e.buildingLevel) return;
        // Adam: the mine takes 60s to build (the store keeps the standard 8s).
        // PlaceBuilding gives every building 8s, so the mine's real build time
        // is set here on its first construction frame, before the stages exist.
        if(fresh&&e.kind=="elixirmine"&&e.pendingLevel==0&&e.constructTotal<=8.5f)
            e.constructTotal=e.constructT=60f;
        e.dressLevel=e.buildingLevel;
        BuildingArt.Build(e);
        InvalidatePaths(); // the site blocks its footprint from the moment it is placed
    }
    void CheckCraftTiers(int team)
    {
        // Adam: there is no bowworkshop building and there will not be one outside
        // his spec. The wooden-to-metal bow upgrade is bound to the forge's own bow
        // level instead, so the branch is reachable: reach bow level 1 at the forge
        // and this fires. Test: upgrade the forge bow to level 1, the banner and the
        // "BOW TIER" log line must both appear.
        if(bowTier[team]==0 && wood[team]>=60 && bowLvl[team]>=1){
            bowTier[team]=1; wood[team]-=60;
            Debug.Log("BOW TIER: team "+team+" reached metal bows via forge bow level "+bowLvl[team]);
            if(team==0) game.ShowBanner(Loc.T("bn.bow_tier"));
            foreach(var e in entities) if(e.isUnit&&e.team==team&&e.ranged) e.dmg*=1.3f;
        }
        if(armorTier[team]<2 && iron[team]>=50*(armorTier[team]+1) && FindBuilding(team,"forge")!=null){
            iron[team]-=50*(armorTier[team]+1); armorTier[team]++;
            if(team==0) game.ShowBanner(Loc.T("bn.armor_tier",armorTier[team]));
            foreach(var e in entities)
                if(e.isUnit&&e.team==team&&(e.kind=="knight"||e.kind=="shadowknight")){
                    e.maxHp*=1.25f; e.hp*=1.25f;
                }
        }
    }
    // RTS construction: building rises over time, inactive until done
    float fireFxT;
    // War Legends HUD in-world: worker count over mines/workshops,
    // billboarded labels (Adam reference layout). No construction
    // seconds label (Instinct 187381): scaffold + gold progress bar
    // are the two construction signals; a ticking number is a third.
    void UpdateBuildingLabels()
    {
        // 188599: bind any not-yet-bound worker to his least-bound building
        // first, so the count below is per building from the first frame.
        foreach(var u in entities){
            if(!u.isUnit||u.mineBind!=null||u.mineOrphan||!BindCounts(u)) continue; // 188682
            string bk=u.kind=="miner"?"forge":u.kind=="lumberjack"?"sawmill":
                u.kind=="hunter"?"hunterhut":u.kind=="fisherman"?"fishery":
                u.kind=="cook"?"cookhouse":u.kind=="medic"?"hospital":null;
            if(bk!=null&&(u.workBind==null||!u.workBind.Alive||u.workBind.kind!=bk)) WorkHome(u,bk);
        }
        foreach(var e in entities){
            if(e.isUnit||!e.Alive) continue;
            string txt=null;
            if(e.constructT>0) txt=null; // 187381: no hourglass counter; label stays hidden until done
            else {
                string job=e.kind=="forge"?"miner":e.kind=="sawmill"?"lumberjack":
                    e.kind=="hunterhut"?"hunter":e.kind=="fishery"?"fisherman":
                    e.kind=="cookhouse"?"cook":e.kind=="hospital"?"medic":null;
                // Instinct 189760: words over the building, never a unicode
                // symbol -- the hammer/pick/arrow glyphs are not in TK and
                // drew as squares. Same numbers, same per-building binding.
                if(job!=null){
                    int n=0; foreach(var u in entities) if(u.workBind==e&&u.kind==job&&u.Alive) n++; // 188599: his building only
                    txt=Loc.T("hud.workers",n);
                } else if(e.kind=="elixirmine") txt=Loc.T("hud.mine_rate",MineRate(e.buildingLevel),Loc.T("ui.unit_sec")); // 189584: rate unit is ث in Arabic, the hardcoded "/s" was a bug
                else if(e.kind=="archertower"&&e.garrison>0) txt=Loc.T("hud.garrison",e.garrison,GarrisonCap(e));
            }
            if(txt==null){ if(e.infoLabel!=null) e.infoLabel.gameObject.SetActive(false);
                           if(e.infoBg!=null) e.infoBg.SetActive(false); continue; }
            if(e.infoLabel==null){
                e.infoBg=Entity.Quad(e.transform,new Color(0.03f,0.07f,0.18f,0.82f),1.5f,0.52f,new Vector3(0,4.55f,0));
                e.infoBg.name="InfoLabelBg";
                var go=new GameObject("InfoLabel"); go.transform.SetParent(e.transform,false);
                go.transform.localPosition=new Vector3(0,4.55f,-0.03f);
                e.infoLabel=go.AddComponent<TextMesh>();
                UiFactory.ApplyWorldFont(e.infoLabel); // 189510: TK on every surface
                e.infoLabel.fontSize=64; e.infoLabel.characterSize=0.085f;
                e.infoLabel.anchor=TextAnchor.MiddleCenter; e.infoLabel.alignment=TextAlignment.Center;
                e.infoLabel.color=new Color(1f,0.88f,0.45f);
            }
            e.infoLabel.gameObject.SetActive(true); e.infoBg.SetActive(true);
            string shaped=Loc.Shape(txt); // a word label must be shaped like every other Arabic surface
            if(e.infoLabel.text!=shaped){
                e.infoLabel.text=shaped;
                // the backing was sized for a symbol plus a digit; a word
                // is wider, so the quad follows the word (189760)
                float w=Mathf.Max(1.5f,UiFactory.WorldTextWidth(shaped,64,0.085f)+0.35f);
                e.infoBg.transform.localScale=new Vector3(w,0.52f,1f);
            }
            if(Camera.main!=null){
                e.infoLabel.transform.rotation=Camera.main.transform.rotation;
                e.infoBg.transform.rotation=Camera.main.transform.rotation;
            }
        }
    }
    public void UpdateConstruction(float dt)
    {
        AssignBuilders(); // 188712: claims/queue before any timer runs
        bool constructing=false;
        foreach(var ce in entities) if(!ce.isUnit&&ce.team==0&&ce.Alive&&ce.constructT>0
            &&(ce.kind=="wall"||BuilderHammering(ce))){ constructing=true; break; }
        if(constructing) AudioManager.PlayId("bld_construct_loop",0.6f); else AudioManager.StopLoop("bld_construct_loop");
        // Instinct 2026-12-27: one fire voice, level follows camera proximity to nearest burning building
        float fireD=float.MaxValue; Vector3 camP=Camera.main!=null?Camera.main.transform.position:Vector3.zero;
        foreach(var fe in entities) if(!fe.isUnit&&fe.Alive&&fe.constructT<=0&&fe.hp<=fe.maxHp*0.45f){ float d=Vector3.Distance(camP,fe.Pos); if(d<fireD) fireD=d; }
        if(fireD<float.MaxValue) AudioManager.PlayId("bld_burning_loop",Mathf.Clamp01(1.15f-fireD/70f)); else AudioManager.StopLoop("bld_burning_loop");
        UpdateBuildingLabels();
        fireFxT-=dt;
        if(fireFxT<=0){ fireFxT=0.35f;
            foreach(var e in entities){ // burning buildings: flame + smoke columns
                // Instinct 188444: a building under construction/upgrading never
                // burns. PlaceBuilding starts it at 35% hp, under this 45% fire
                // threshold, so every fresh site flamed for its whole build.
                if(e.isUnit||!e.Alive||e.constructT>0||e.hp>e.maxHp*0.45f) continue;
                FxLayer(e.Pos+Vector3.up*1.8f,new Color(1f,0.5f,0.12f),10,1.8f,0.42f,0.8f,-0.9f,
                        ParticleSystemShapeType.Cone,0.8f,20f);
                FxLayer(e.Pos+Vector3.up*2.6f,new Color(0.25f,0.24f,0.26f,0.6f),7,1.1f,0.7f,1.8f,-0.55f,
                        ParticleSystemShapeType.Cone,0.6f,16f);
            }
        }
        foreach(var e in entities){
            if(!e.isUnit) DressTick(e); // gold mine / store: procedural art per level
            if(e.isUnit||e.constructT<=0) continue;
            // Adam: the 35%-to-100% scale is not acceptable. The finished mesh is hidden and
            // three procedural stages are shown instead, faded in one after another.
            if(e.buildSite==null) e.buildSite=BuildSite.Begin(e,this);
            // 188712 + Adam 189090: queued or builder still walking - timer
            // waits, and a not-yet-started site shows no progress bar at
            // all (the bar standing over an empty site read as building
            // alone). Scaffold alpha already follows progress, so it only
            // rises once he hammers. A started site whose builder died or
            // left keeps its bar, frozen - progress made, work paused.
            // Walls exempt (see AssignBuilders).
            if(e.kind!="wall"&&!BuilderHammering(e)){
                if(e.buildSite!=null) e.buildSite.SetProgressBarVisible(e.constructT<e.constructTotal-0.001f);
                continue;
            }
            if(e.buildSite!=null) e.buildSite.SetProgressBarVisible(true);
            e.constructT-=dt;
            float f=1f-Mathf.Clamp01(e.constructT/e.constructTotal);
            if(e.buildSite!=null){
                e.buildSite.SetProgress(f);
                e.dustT-=dt;
                if(e.dustT<=0f&&f<0.995f){ e.dustT=0.5f; DustBurst(e.buildSite.DustPoint(),1.2f,8); } // 188614 small pulse, not Burst(7)
            }
            if(e.constructT<=0){
                if(e.team==1&&e.kind=="archertower"&&!cpuFirstTowerStood){
                    cpuFirstTowerStood=true; // 187512: from here the normal shield rule applies
                    Debug.Log("[TKTOWER] t="+matchElapsed.ToString("F1")+" first CPU archer tower stood");
                }
                // A building now occupies its footprint for real: the path grid has to
                // learn about it here, not at placement, or pathing would route straight
                // through every finished structure.
                InvalidatePaths();
                if(e.pendingLevel>0){ ApplyLevelBenefit(e,e.buildingLevel,e.pendingLevel); e.buildingLevel=e.pendingLevel; e.pendingLevel=0; }
                if(e.pendingCastle){ e.pendingCastle=false;
                    if(IsTenBase&&e.owner>=0&&e.owner<10) castleTierOwner[e.owner]++; else castleTier[e.team]++;
                    e.maxHp*=1.35f; e.hp=Mathf.Min(e.maxHp,e.hp+900f);
                    if(e.model!=null) e.model.transform.localScale*=1.12f;
                    if(e.team==0){ game.ShowBanner(Loc.T("bn.castle_tier",IsTenBase&&e.owner>=0&&e.owner<10?castleTierOwner[e.owner]:castleTier[e.team])); AudioManager.PlayId("bld_castle_tier"); } }
                if(e.pendingForge){ e.pendingForge=false; ApplyForgeUpgrade(e.team,e.forgeWhat); e.forgeWhat=null; }
                if(e.buildSite!=null){ e.buildSite.Close(); e.buildSite=null; }
                e.hp=e.maxHp;
                e.RefreshBar(); // 187365: gold progress bar leaves with the scaffold
                if(!e.isUnit) DressTick(e);
                // Instinct 188614: completion = two DustBurst pulses + a
                // golden flash of exactly 0.25 s (the reward signal) + shake
                // 0.09 m / 0.18 s. No Burst here at all: its sparks/embers
                // are what Adam read as fire. Shake is Adam's team (team 0)
                // only and never for wall pieces (188610).
                DustBurst(e.Pos+Vector3.up*0.25f,2.5f,e.kind=="wall"?14:30);
                DustBurst(e.Pos+Vector3.up*0.55f,1.8f,e.kind=="wall"?10:20);
                GoldFlash(e.Pos+Vector3.up*2f); // 0.25 s, flash sphere only
                if(e.team==0&&e.kind!="wall") game.ShakeCamera(0.09f,0.18f);
                if(e.team==0) AudioManager.PlayId("bld_complete");
            }
        }
        // hospital heal aura
        foreach(var h in SnapshotEntities()){
            if(h.kind!="hospital"||!h.Alive||h.constructT>0) continue;
            foreach(var e in entities){
                if(!e.isUnit||e.team!=h.team||!e.Alive||e.kind=="deer") continue;
                if(Vector3.Distance(e.Pos,h.Pos)<7f && e.hp<e.maxHp){
                    e.hp=Mathf.Min(e.maxHp,e.hp+55f*dt);
                    if(rng.NextDouble()<dt*2) Burst(e.Pos+Vector3.up*1.6f,new Color(0.35f,1f,0.45f),4);
                }
            }
        }
        // CPU builds its whole base from the castle (v2.4: nothing pre-built),
        // fixed slots around its castle, one building every ~14s if funded.
        aiBuildT-=dt;
        if(aiBuildT<=0){
            aiBuildT=14f;
            // Instinct 188656 (Adam 188655): no church building; the dark
            // team's first building is the barracks (dark_barracks model).
            string first="barracks";
            // every slot is outside the castle's 34x30 footprint plus the walkable passage
            // scale-fix 2026-12-25 (Instinct 186429): slots replanned on
            // measured footprints + 1.7 m passage. Old slots (5.5-14 m
            // apart) interpenetrated at target heights (13 overlapping
            // pairs measured). New layout spreads over x -46..46,
            // z 21..77 (castle rect x+-17 z43..73): worst-case civ
            // footprints (dark barracks first building, light archertower)
            // keep min rect gap 2.26 m, min centre distance 8.25 m, so
            // CanBuildAt holds sequentially for either civ. Port stays
            // on the shore band. Order of building is unchanged.
            var plan=new System.Collections.Generic.List<System.Tuple<string,Vector3>>{
                System.Tuple.Create(first,new Vector3(-27f,0,21f+BaseShift)),
                // 188479/188480: no starting crew, so the CPU's wood/iron
                // are zero until sawmill/forge stand - they move up right
                // after the army building (still behind the battalion
                // gate below, like every step after the first).
                System.Tuple.Create("sawmill",new Vector3(-41f,0,36f+BaseShift)),
                System.Tuple.Create("forge",new Vector3(41f,0,36f+BaseShift)),
                System.Tuple.Create("archery",new Vector3(-10f,0,21f+BaseShift)),
                // Instinct 187512 (26 Dec): the first archer tower stands
                // third, not ninth. Measured on the code constants (peace
                // model, CPU-TOWERS-AUDIT-2026-12-26): first tower placed at
                // dark L1-L5 524/356/244/146/48 s, light 202/48/48/48/48 s -
                // before half of the 30-minute match at every level, was
                // 1252/944/552 s dark. Order only: the battalion gate and
                // the reserve hold are untouched, so tower-vs-second-
                // battalion priority stays Adam's call (187512 point 5).
                // The second inner tower keeps its old place after knighthall.
                System.Tuple.Create("archertower",new Vector3(-25f,0,31f+BaseShift)),
                // Instinct 188481: with the castle-only start the CPU is
                // slow early, so the elixirmine moves up from step 8 to
                // step 6 (sawmill is already step 2 since 188479). It
                // stays behind archery + the first archer tower so
                // army/defence order is untouched; hunterhut and
                // elixirstore each slip one slot. The mine's 60 s build
                // and 2 gold/s then start two plan slots earlier.
                System.Tuple.Create("elixirmine",new Vector3(-41f,0,65f+BaseShift)),
                System.Tuple.Create("hunterhut",new Vector3(39f,0,51f+BaseShift)),
                System.Tuple.Create("elixirstore",new Vector3(-41f,0,51f+BaseShift)),
                System.Tuple.Create("knighthall",new Vector3(11f,0,21f+BaseShift)),
                System.Tuple.Create("archertower",new Vector3(25f,0,31f+BaseShift)),
                System.Tuple.Create("farm",new Vector3(-38f,0,12f+BaseShift)),
                System.Tuple.Create("archertower",new Vector3(-46f,0,14f+BaseShift)),
                System.Tuple.Create("archertower",new Vector3(46f,0,14f+BaseShift)),
            };
            // v3.9.14 (Instinct, 25 Dec, Muse): the surplus list. Everything that costs real gold and is not
            // what keeps the CPU alive — the hospital, the port and the dragon roost — is out of the base plan
            // and waits for gold above 1500 with no army order queued. The base is 4500 over 13 steps, the
            // surplus 1650 over 3. A late-game sink, not a plan: it must never hold the base or the army back.
            var surplus=new System.Collections.Generic.List<System.Tuple<string,Vector3>>{
                System.Tuple.Create("hospital",new Vector3(32f,0,18f+BaseShift)),
                System.Tuple.Create("port",new Vector3(14f,0,MapHalfZ-2.5f)), // 2026-12-28 Kesho: behind the base on the sea shore, not on the river
                System.Tuple.Create("dragonroost",new Vector3(0,0,9f+BaseShift)),
            };
            // Adam: army first, then economy investment, then the rest of the
            // plan. While it saves for the mine's first upgrade the CPU holds that
            // price (plus its 600 reserve) out of plan spending, so the economy
            // level is reached early without going broke on the way.
            // v3.9.14 (Instinct, 25 Dec, Muse): three things about the plan's gate, all of them measured.
            // 1) The reserve follows the NEXT thing to do, not a goal further down the road. While the plan
            //    still has a step, the reserve is 0 and the step only needs its own price; the mine's 960 is
            //    held only once the plan is finished and the mine upgrade is what comes next.
            // 2) The reserve no longer disappears while a building is being upgraded. `FindBuilding` requires
            //    constructT<=0, so upgrading the barracks used to make armyUp false for ~26 s, drop the reserve
            //    to 0 and let the plan spend gold it was not supposed to have. That window was an accident, and
            //    it is closed: this counts the building whether it is finished or still going up.
            // 3) A step the map refuses twice in a row is dropped from the plan instead of blocking it.
            bool armyUp=false;
            foreach(var e in entities) if(e.team==1&&e.Alive&&!e.isUnit&&e.kind=="barracks") armyUp=true;
            if(!CanPlaceMore(1)) plan.Clear(); // at the cap: stop trying, never burn gold on nothing
            aiNextPlanCost=0;
            for(int i=0;i<plan.Count;i++){
                if(AiStepDropped(i)) continue;
                bool occ0=false;
                foreach(var e in entities) if(e.team==1&&e.Alive&&!e.isUnit&&Vector3.Distance(e.Pos,plan[i].Item2)<3.6f) occ0=true;
                if(occ0) continue;
                aiNextPlanCost=BuildCost(plan[i].Item1);
                break;
            }
            var mineB=FindBuilding(1,"elixirmine");
            int econReserve=0;
            if(aiNextPlanCost==0&&armyUp&&!econBusy&&mineB!=null&&mineB.buildingLevel==1&&mineB.constructT<=0&&mineB.pendingLevel<=0)
                econReserve=EconUpgradeCost("elixirmine",1)+600;
            for(int i=0;i<plan.Count;i++){
                if(AiStepDropped(i)) continue;
                string kind=plan[i].Item1; Vector3 bp=plan[i].Item2;
                bool occupied=false;
                foreach(var e in entities) if(e.team==1&&e.Alive&&!e.isUnit&&Vector3.Distance(e.Pos,bp)<3.6f) occupied=true;
                if(occupied) continue;
                int cost=BuildCost(kind);
                // Instinct 187070 (25 Dec, Adam): the patch-171 gate on the plan itself. While no
                // battalion stands, the plan may not spend past its first step (the barracks
                // that trains the army) - measured on the patch-171 L3 match, plan buildings ate
                // the 2500 start gold (540 left at t=60, 40 at t=120) and the first CPU combat
                // unit was one darkcatapult at t=226, 4.4 s before the king died. Step 0 stays
                // exempt so a destroyed first building can be rebuilt; if the battalion is wiped
                // later the gate re-engages, same as 171. A queued order does not open it.
                if(i>0&&BattalionCount(1)==0){
                    Debug.Log("[TKPLAN] t="+matchElapsed.ToString("F1")+" step="+kind+
                              " gold="+Mathf.RoundToInt(elixirC)+" need="+cost+
                              " reserve="+econReserve+" gate=no-battalion");
                    break;
                }
                // Instinct 187074/187077: reserve (released at two battalions). Past step 0 the plan spends only
                // gold above CpuReserveGold() (step 0 exempt like the 187070 gate, so a
                // destroyed barracks can always be rebuilt - without it the
                // reserve could never be spent on a battalion at all). The econReserve
                // mine hold and the permanent reserve are both holds, not additive:
                // the plan must clear the larger one.
                int hold=i>0?Mathf.Max(econReserve,CpuReserveGold()):econReserve;
                // Kesho via main, 2026-12-30 20:30 EET: the CPU pays wood and iron on the same table
                // the player does. One test on all three resources, no allowance, no special case.
                int bw=BuildWoodCost(kind), bi=BuildIronCost(kind);
                if(!CanAfford(1,cost+hold,bw,bi)){
                    // v3.9.14 (Instinct, 25 Dec): the one line that turns the stall into a number. Log only:
                    // it prints what the plan asked for and what the account had, every 14 s tick it is blocked.
                    // 2026-12-30: wood and iron are in the line, so a stall on them is not read as a gold stall.
                    Debug.Log("[TKPLAN] t="+matchElapsed.ToString("F1")+" step="+kind+
                              " gold="+Mathf.RoundToInt(elixirC)+" need="+(cost+hold)+
                              " wood="+wood[1]+" needW="+bw+" iron="+iron[1]+" needI="+bi+
                              " reserve="+hold);
                    break;
                }
                if(!game.CanBuildAt(1,kind,bp)){
                    if(aiBlockedIdx==i){ if(++aiBlockedCount>=2){
                        aiDropped.Add(i); aiDroppedAt[i]=matchElapsed; // 187512: retry after AiDroppedRetrySeconds, not never
                        aiBlockedIdx=-1; aiBlockedCount=0; // a returning step gets two fresh refusals
                        Debug.Log("[TKPLAN] t="+matchElapsed.ToString("F1")+" step="+kind+" dropped retryAt="+(matchElapsed+AiDroppedRetrySeconds).ToString("F0"));
                    } }
                    else { aiBlockedIdx=i; aiBlockedCount=1; }
                    continue;
                }
                aiBlockedIdx=-1; aiBlockedCount=0;
                Charge(1,cost,bw,bi);
                game.PlaceBuilding(1,kind,bp);
                break;
            }
            // v3.9.14 (Instinct): the surplus pass. Only once the base has nothing left to place, only with
            // gold above 1500, and only with no army order in the queue — an order waiting means the army is
            // spending and the surplus keeps its hands off. It places at most one building per 14 s tick, the
            // same as the base, so it can never outrun the army.
            if(aiNextPlanCost==0&&elixirC>1500f&&SupplyQueued(1)==0&&BattalionCount(1)>0){ // 187070: surplus build spending waits for a battalion too
                for(int i=0;i<surplus.Count;i++){
                    string kind=surplus[i].Item1; Vector3 bp=surplus[i].Item2;
                    bool occupied=false;
                    foreach(var e in entities) if(e.team==1&&e.Alive&&!e.isUnit&&Vector3.Distance(e.Pos,bp)<3.6f) occupied=true;
                    if(occupied) continue;
                    int cost=BuildCost(kind);
                    int sw=BuildWoodCost(kind), si=BuildIronCost(kind);
                    if(!CanAfford(1,cost+CpuReserveGold(),sw,si)) break; // 187074/187077: surplus spends only above the reserve (0 once released)
                    if(!game.CanBuildAt(1,kind,bp)) continue;
                    Charge(1,cost,sw,si);
                    game.PlaceBuilding(1,kind,bp);
                    break;
                }
            }
            // Adam: army first, then economy investment, then the rest of the
            // plan. With the first military building standing, the CPU invests as
            // soon as it can pay for the upgrade plus a 600 reserve instead of
            // waiting for the plan to end. Mine first: the mine is what pays the
            // slip back.
            // v3.9.15 (Instinct 171, 25 Dec, Adam): the mine is the only upgrade allowed to run from the start of
            // the match - its 360 pays itself back in 180 s and nets +812 over a 30-minute match. Every other
            // upgrade waits until the CPU has a battalion actually standing on the field. No clock opens the gate:
            // a time limit measured from the start of the match opens before the CPU has an army at every level
            // (the plan alone runs to t=868 at L3 and ~1,600 at L1), which put the CPU straight back on the old
            // spending and cost it the first battalion outright at L1.
            // Measured on the L3 log of 25 Dec: the plan finished at t=877 with 16 gold in hand, and the CPU then
            // spent on upgrades - farm L2 180 at ~1,060, a 300 at ~1,140, a 300 at ~1,200, mine 360 + farm L3 320
            // at ~1,260 - and did not pay its first 990 order until ~1,355. The first battalion stood at t=1,370.
            // The same account, spending on nothing but the mine, pays that order at ~1,060. The upgrades cost the
            // army ~260 s. The supply ceiling went 140 -> 220 in that stretch while the CPU was using 11 slots of
            // it, so the 500 spent on those two farm levels bought room the army was not using.
            // The list also carried `barracks`, a building the dark civ never raises, so that entry could never
            // fire - while the barracks, the building it trains its army from, was missing.
            // Instinct 188656: church removed, firemage trains from the barracks, so
            // `barracks` is the slot for both civs now.
            // BattalionCount counts living battalions (Battalion.AliveCount>0), so a battalion still in the
            // training queue does not open the gate: the CPU waits for soldiers on the field, not for an order.
            if(!econBusy&&armyUp){
                bool batUp=BattalionCount(1)>0;
                foreach(string ek in new[]{"elixirmine","elixirstore","barracks","archery","knighthall","forge","archertower","hospital","farm"}){
                    if(!batUp&&ek!="elixirmine") continue;
                    var eb=FindBuilding(1,ek);
                    if(eb==null||eb.constructT>0||eb.pendingLevel>0||eb.buildingLevel>=3) continue;
                    int uc=EconUpgradeCost(ek,eb.buildingLevel);
                    // 187074/187077: econ upgrades spend only above the reserve
                    // while it is active (the old +600 hold is superseded whenever
                    // the reserve is larger); once released at two battalions
                    // (reserve 0) they spend freely, no +600 either. The patch-171
                    // gate on WHICH upgrades may run is unchanged.
                    int reserve=CpuReserveGold();
                    if(elixirC>=uc+(reserve>0?Mathf.Max(600,reserve):0)){ StartEconUpgrade(eb); break; }
                }
            }
        }
        econBusy=false;
        foreach(var e in entities) if(e.team==1&&!e.isUnit&&e.pendingLevel>0) econBusy=true;
    }
    // v3.6 Adam: build time follows cost. An 800 gold roost and a 180 gold farm
    // both taking 8 seconds read as a bug even though they were not one.
    public static float BuildSeconds(string kind){
        switch(kind){
            case "dragonroost": return 50f;
            case "port": return 40f;
            case "archertower": case "hospital": return 20f;
            case "barracks": case "archery": case "knighthall": case "forge": return 16f;
            case "elixirmine": return 20f; // main, 2026-12-30 18:35 EET: 60 -> 20, the four balance numbers
            default: return 10f;         // economy tier
        }
    }
    // ---------- v3.9.9 (Instinct): the wall's numbers, decided by Adam 2026-12-25 ----------
    // One source for the wall's hit points and price, so the placement code, the upgrade ladder
    // and the verification line can never disagree.
    // 12,000 is the AGENT'S OWN REVERT at 2026-12-29 14:12:47, not a user decision. The earlier
    // comment credited it to Kesho with a quote; main corrected that on 2026-12-30 15:21 EET - the
    // wall's hit points and the catapult multiplier are both unreviewed, and neither is his word.
    public const float WallHitPoints = 12000f;
    public const int WallCost = 200;            // was 250, 80 before that; 200 set at 14:09 and kept at the agent's 14:12 revert - not a user decision either
    // The wall's damage table. Adam approved a set of TIMES (28 min for one swordsman, 56 s for a
    // battalion of 30, 117 s for one catapult, 58 s for two) and these multipliers are the numbers
    // that reproduce them against 12,000 hp. Infantry 0.23 is Adam's 0.15 applied on top of the
    // existing 1.55 swordsman-vs-building bonus: he said 0.15, and 0.15 written literally would give
    // 43 minutes, which is not the time he approved. The catapult's 8 is literal and REPLACES the
    // generic 2.2 building bonus (8 x 2.2 would break a segment in 53 s, not 117).
    // Against a wall the generic building bonuses do not apply at all - see the damage block.
    public static float WallDamageMultiplier(string attackerKind){
        switch(attackerKind){
            // x8 is the AGENT'S OWN REVERT at 2026-12-29 14:12:47, not a user decision (main,
            // 2026-12-30 15:21 EET). At 12,000 hp a segment costs one catapult about two minutes,
            // which is the behaviour the balance review proposes on; nobody has approved either number.
            // Kesho via main, 2026-12-31 07:42 EET: the dark kingdom breaks stone worse than the light
            // one. Magic moves a wall less than a rock does, and that is the trade for its reach.
            case "catapult": return 8f;
            case "darkcatapult": return 5.5f;
            case "cavalry": return 0.10f;
            case "darkcavalry": return 0.08f;
            case "archer": return 0.10f;
            case "magicarcher": case "firemage": return 0.08f;
            case "swordsman": case "knight": case "hero": case "octo": return 0.23f;
            case "shadowknight": return 0.18f;
            // Instinct 186660/186664 (2026-12-25), decided rates replacing
            // the x0.23 default for these two attackers only: meteor is a
            // spell, not siege (x1.0); ship cannon x2.0, NOT x8 - it fires
            // every 1.4 s against the catapult's 4.2 s, so at x2.0 a wall
            // segment takes ~153 s from a ship vs ~117 s from a catapult
            // and the catapult stays the best siege.
            case "meteor": return 1.0f;
            case "ship": return 2.0f;
            default: return 0.23f; // anything else is treated as infantry until Adam says otherwise
        }
    }
    // Numbers first: the four times Adam approved, computed from the LIVE unit table and the LIVE
    // wall hit points, so a run proves them instead of a frame. A screenshot of a wall proves nothing
    // about whether a soldier can break it; this line does.
    public static string SecondsToBreak(string attackerKind,int count){
        var d=UnitDef.Get(attackerKind);
        if(d==null||d.rate<=0f) return "n/a";
        float dps=d.dmg/d.rate*WallDamageMultiplier(attackerKind)*Mathf.Max(1,count);
        if(dps<=0.0001f) return "never";
        return Mathf.RoundToInt(WallHitPoints/dps)+"s";
    }
    public static string WallBreakReport(){
        return "[TKWALL] wall hp "+WallHitPoints.ToString("0")
            +" | swordsman "+SecondsToBreak("swordsman",1)+" (x30 "+SecondsToBreak("swordsman",30)+")"
            +" | knight "+SecondsToBreak("knight",1)
            +" | archer "+SecondsToBreak("archer",1)
            +" | catapult "+SecondsToBreak("catapult",1)+" (x2 "+SecondsToBreak("catapult",2)+")";
    }
    // ---------- wood and iron on every building (Kesho via main, 2026-12-30 20:30 EET) ----------
    // Wood and iron had one-time sinks only - 80 and 160 wood for castle tiers, 60 for bows, 50 and
    // 100 iron for armour, 30 for a forge - so both piled up with nothing left to buy. They are now
    // a second and third cost on every building and every upgrade. Elixir stays primary: each of
    // these is priced at about half a minute of gathering, so a whole base costs roughly eleven
    // minutes of wood ON TOP of its elixir rather than instead of it.
    public static int BuildWoodCost(string kind){
        switch(kind){
            case "farm": return 20;
            case "dragonroost": return 80;
            case "port": return 50;
            case "archertower": return 45;
            case "elixirmine": case "elixirstore": case "cookhouse": case "hospital": return 35;
            case "wall": case "gate": return 10;  // per piece: Kesho's 10, so a 10-piece run is 100
            default: return 30;                    // the rest of the economy and army tier
        }
    }
    // Only the buildings that are plausibly metal. A 10-piece wall run is 50 iron.
    public static int BuildIronCost(string kind){
        switch(kind){
            case "wall": case "gate": return 5;
            case "forge": return 20;
            case "archertower": return 25;
            case "port": return 30;
            default: return 0;
        }
    }
    // Every upgrade costs more than the build did: 1.5x at level 2, 2.7x at level 3. The elixir
    // ladder is untouched (the base price, then 1.8x), so the wood share grows with each level.
    public static int UpgradeWoodCost(string kind,int lvl)
    {
        return Mathf.RoundToInt(BuildWoodCost(kind)*(lvl>=2?2.7f:1.5f));
    }
    public static int UpgradeIronCost(string kind,int lvl)
    {
        return Mathf.RoundToInt(BuildIronCost(kind)*(lvl>=2?2.7f:1.5f));
    }
    // One affordability test and one charge, used by the player's tap, the wall drag and the CPU's
    // plan and surplus alike, so the two sides can never be playing a different rule.
    public bool CanAfford(int team,int elixir,int wood,int iron)
    {
        return (team==0?elixirP:elixirC)>=elixir && this.wood[team]>=wood && this.iron[team]>=iron;
    }
    // The single place a build or an upgrade is paid for. The log line is the proof that wood and
    // iron are actually spent and not merely charged on paper: one line per purchase, both sides,
    // with what was paid and what is left.
    public void Charge(int team,int elixir,int wood,int iron)
    {
        if(team==0) elixirP-=elixir; else elixirC-=elixir;
        this.wood[team]-=wood;
        this.iron[team]-=iron;
        Debug.Log("[TKREC] team="+team+" t="+matchElapsed.ToString("F1")+" paid e="+elixir+
                  " w="+wood+" i="+iron+" left e="+Mathf.RoundToInt(team==0?elixirP:elixirC)+
                  " w="+this.wood[team]+" i="+this.iron[team]);
    }
    // Proof only. A test that funds a build should not have to know which resources a building
    // costs, and since 2026-12-30 a building costs wood and iron as well as elixir. This fills wood,
    // iron and fish to their current ceilings and leaves elixir alone, because the tests set elixir
    // deliberately and sometimes above its cap on purpose. Never called by gameplay.
    public void FundMaterialsForTest()
    {
        wood[0]=WoodCap(0); wood[1]=WoodCap(1);
        iron[0]=IronCap(0); iron[1]=IronCap(1);
        fish[0]=FishCap(0); fish[1]=FishCap(1);
    }
    public static int BuildCost(string kind){
        switch(kind){
            case "hospital": return 350;
            case "farm": return 200;
            case "archertower": return 450;
            case "wall": return WallCost; // Instinct 2026-12-29 14:09: 200 (was 250, was 80)
            case "hunterhut": return 300;
            case "dragonroost": return 800;
            case "port": return 500;
            case "elixirstore": return 350;
            case "elixirmine": return 350;
            case "meatstore": return 300;
            case "waterworks": return 300;
            case "fishery": return 300;
            case "cookhouse": return 350;
            default: return 300;
        }
    }
    public int matchMinutes = 30; // epic long war; short mode = 3
    public int phase = 0; // 0 early skirmish, 1 mid war, 2 late epic
    float phaseT, goldenT=200f, stormT=150f, fogT;
    public float moraleP=1f, moraleC=1f; // kill streaks raise army damage
    void UpdatePhases(float dt)
    {
        phaseT+=dt;
        int newPhase = matchMinutes<=3 ? (phaseT>120f?2:phaseT>60f?1:0)
                                       : (phaseT>1200f?2:phaseT>600f?1:0);
        if(newPhase!=phase){
            phase=newPhase;
            game.ShowBanner(phase==1?Loc.T("bn.phase2")
                                   :Loc.T("bn.phase3"));
            AudioManager.PlayId(phase==1?"wld_phase_2":"wld_phase_3"); game.ShakeCamera(0.3f);
            foreach(var e in entities) if(e.kind=="king") e.dmg*=1.35f; // king enrage
        }
        mana[0]=Mathf.Min(ManaCap,mana[0]+dt*1.1f);
        mana[1]=Mathf.Min(ManaCap,mana[1]+dt*1.1f);
        // Adam 13:28 (28 Dec): the match trickles 1.2 elixir per second to each side, on top of
        // mine income and under the same gold cap. He named the number when he set the 1500
        // start, so it is an instruction and not a balance guess. Mana above is deliberately
        // untouched and unrelated: do not couple the two rates.
        if(elixirP<GoldCap(0)){ elixirP=Mathf.Min(GoldCap(0),elixirP+dt*PassiveElixirRate); grossPassiveP+=dt*PassiveElixirRate; }
        if(elixirC<GoldCap(1)){ elixirC=Mathf.Min(GoldCap(1),elixirC+dt*PassiveElixirRate); grossPassiveC+=dt*PassiveElixirRate; }
        foreach(var w in wells){
            int near0=0,near1=0;
            foreach(var e in entities){
                if(!e.isUnit||!e.Alive||e.kind=="worker"||e.kind=="hunter") continue;
                if(Vector3.Distance(e.Pos,w.pos)<4.5f){ if(e.team==0)near0++; else near1++; }
            }
            int newOwner=near0>0&&near1==0?0:near1>0&&near0==0?1:w.owner;
            if(newOwner!=w.owner){
                AudioManager.PlayId("cbt_well_capture");
                w.owner=newOwner;
                if(w.ring!=null) w.ring.material.SetColor("_EmissionColor",
                    (w.owner==0?new Color(0.2f,0.5f,1f):new Color(1f,0.25f,0.2f))*1.2f);
                if(w.owner==0) game.ShowBanner(Loc.T("bn.well_ours"));
                else if(w.owner==1) game.ShowBanner(Loc.T("bn.well_theirs"));
            }
            if(w.owner>=0) mana[w.owner]=Mathf.Min(ManaCap,mana[w.owner]+dt*2.2f);
        }
        foreach(var e in entities){
            if(e.kind!="ship"||!e.Alive) continue;
            // sail: river -> out to the sea -> circuit around the island
            float t=Time.time;
            Vector3 pos=e.Pos; Vector3 heading;
            if(!e.atSea){
                float dir=e.lane>=0?1f:-1f;
                float laneZ=((Mathf.Abs(e.battalionId*3+e.team*5)%10)-4.5f)*1.05f; // 10 ship lanes across wide river
                // Kesho, 2026-12-29: two of the ten lanes fall inside a pier plinth, and ships have
                // no collision, so a lane change alone could never fix this. Inside the bridge
                // corridor the lane TARGET itself moves to the open centre gap the piers leave
                // (|z| < 3.35), so there is one pull on z, not two fighting each other; the guard
                // below means a ship cannot end a frame inside the stone however it got there.
                if(Mathf.Abs(Mathf.Abs(pos.x)-BridgeX)<14f)
                    laneZ=Mathf.Clamp(laneZ,-ShipCentreGap,ShipCentreGap);
                pos.x+=dir*e.speed*dt; pos.z=Mathf.Lerp(pos.z,laneZ,dt*(Mathf.Abs(Mathf.Abs(pos.x)-BridgeX)<14f?2.6f:1.5f));
                heading=new Vector3(dir,0,0);
                if(Mathf.Abs(Mathf.Abs(pos.x)-BridgeX)<PierHalfX+ShipHalfBeam &&
                   Mathf.Abs(Mathf.Abs(pos.z)-PierZ)<PierHalfZ+ShipHalfBeam){
                    pos.z=(pos.z>=0f?1f:-1f)*PierSafeZ;
                }
                // out at the river mouth the ship joins the coastline path, which follows the real
                // shore instead of an ellipse drawn inside the map rectangle
                if(Mathf.Abs(pos.x)>MapHalfX-8f){ e.atSea=true; e.seaIdx=-1; }
            } else {
                var path=SeaPath;
                if(e.seaIdx<0||e.seaIdx>=path.Length){
                    // join the path at the nearest point ahead of the ship
                    int best=0; float bestD=float.MaxValue;
                    for(int pi=0;pi<path.Length;pi++){
                        float d=(path[pi]-pos).sqrMagnitude;
                        if(d<bestD){ bestD=d; best=pi; }
                    }
                    e.seaIdx=best;
                }
                Vector3 wp=path[e.seaIdx];
                Vector3 to=wp-pos; to.y=0f;
                if(to.magnitude<3.2f){
                    e.seaIdx=(e.seaIdx+(e.lane>=0?1:-1)+path.Length)%path.Length;
                    wp=path[e.seaIdx]; to=wp-pos; to.y=0f;
                }
                heading=to.sqrMagnitude>0.0001f?to.normalized:new Vector3(e.lane>=0?1f:-1f,0f,0f);
                pos=Vector3.MoveTowards(pos,wp,e.speed*1.35f*dt);
            }
            pos.y=0.02f+Mathf.Sin(t*1.1f+e.battalionId*1.7f+e.team)*0.055f; // gentle bob on waves
            // v2.3 Adam: ships sailed sideways — heading now comes from the
            // ACTUAL movement delta (river lane drift + sea-circuit chord
            // included), bow always leads the motion, turn rate firmer.
            Vector3 delta=pos-e.Pos; delta.y=0;
            e.transform.position=pos;
            Vector3 bowDir=delta.sqrMagnitude>0.000001f?delta.normalized:heading;
            if(bowDir.sqrMagnitude>0.001f){
                var targetRot=Quaternion.LookRotation(bowDir.normalized)*
                    Quaternion.Euler(Mathf.Sin(t*0.9f+e.battalionId*1.7f+e.team)*1.4f,0,Mathf.Sin(t*0.75f)*2.0f); // gentle pitch+roll
                e.transform.rotation=Quaternion.Slerp(e.transform.rotation,targetRot,Mathf.Min(1f,dt*3.6f));
            }
            // team ring rides the WATER, not the hull: flat, centred on the ship, 5 cm above
            // the surface it is sailing on (river plane vs sea mesh differ by 10 cm).
            if(e.teamRing!=null){
                float wy=e.atSea?SeaWaterY:RiverWaterY;
                e.teamRing.transform.position=new Vector3(pos.x,wy+0.05f,pos.z);
                e.teamRing.transform.rotation=Quaternion.identity;
            }
            // wake: the trail only emits while the ship is actually moving, then the stern churn
            // and the bow spray ride on top of it
            if(e.wakeTrail!=null) e.wakeTrail.emitting=e.speed>0.05f;
            e.wakeT-=dt;
            if(e.wakeT<=0){ e.wakeT=0.16f;
                Burst(pos-e.transform.forward*1.9f+new Vector3(0,-0.05f,0),new Color(0.85f,0.95f,1f),5);
                Burst(pos+e.transform.forward*2.0f+new Vector3(0,0.02f,0),new Color(0.92f,0.97f,1f),3);
            }
            // sail billow: one transform, a few degrees, no cost worth counting
            if(e.sail!=null) e.sail.localRotation=e.sailBase*Quaternion.Euler(0f,Mathf.Sin(t*1.35f+e.team*1.9f)*3.2f,0f);
            // cannon fire while sailing
            Entity foe=null; float bd=e.range+2.5f;
            foreach(var f in entities){
                if(f.team==e.team||!f.Alive||f.kind=="deer") continue;
                float d=Vector3.Distance(f.Pos,e.Pos);
                if(d<bd){bd=d;foe=f;}
            }
            e.attackCd-=dt;
            if(foe!=null&&e.attackCd<=0){ e.attackCd=e.rate;
                // Instinct 186626 audit: the cannon wrote foe.hp directly,
                // bypassing Damage() entirely - no wall table, no supply
                // scaling, no king shield, no kill/down handling, no
                // last-attacker. It goes through Damage() now, wall
                // table included (ship rate x2.0 since Instinct 186664).
                Damage(foe,!foe.isUnit&&foe.kind=="wall"?e.dmg*WallDamageMultiplier(e.kind):e.dmg,
                       e.team,e.kind,e);
                // cannon explosion v1 (Echo, approved 191537) replaces the particle burst that
                // stood in for the hit: the crater ground, fireball, smoke and shards are one
                // asset now. The burst stays as the fallback if the asset fails to load.
                float cnDist=Vector3.Distance(Camera.main!=null?Camera.main.transform.position:foe.Pos,foe.Pos);
                var cnFx=CannonExplosionFx.Spawn(foe.Pos+Vector3.up*0.3f,cnDist);
                if(cnFx==null) Burst(foe.Pos+Vector3.up*1.2f,new Color(1f,0.6f,0.2f),14);
                AudioManager.PlayId("cbt_ship_cannon"); }
        }
        // fog of war: enemy units hidden until seen. v2.3 Adam: nothing
        // pops suddenly — hysteresis band + smooth scale fade in/out
        // (applied in LateUpdate), health bar fades with the model.
        fogT-=dt;
        if(fogT<=0){
            fogT=0.25f;
            foreach(var e in entities){
                if(e.team!=1||!e.isUnit||e.kind=="deer") continue;
                bool seen=false, engaged=false;
                // Muse v3.5, option B: an enemy is drawn while it is FIGHTING, even when
                // nothing of ours is close enough to "see" it. Being hit by something you
                // cannot see is the bug this closes. Everything else keeps its fog.
                if(e.target!=null && e.target.Alive && e.target.team!=e.team) engaged=true;
                // The player's own buildings watch too: a dragon crossing your base was
                // invisible because only friendly units counted as observers. The band
                // scales with the target's own speed so the fastest thing on the map cannot
                // cross it in one frame: a dragon at 8 m/s gets 25 m, a soldier about 11 m.
                float speed=Mathf.Max(e.vel.magnitude,e.speed);
                float band=9f+speed*2f;
                Vector3 ep=e.Pos;
                foreach(var f in entities){
                    if(f.team!=0||!f.Alive) continue;
                    float vis=(f.isUnit?band:band+3f);
                    float dx=f.Pos.x-ep.x, dy=f.Pos.y-ep.y, dz=f.Pos.z-ep.z;
                    float sq=dx*dx+dy*dy+dz*dz;          // squared: no square root per pair
                    if(sq<vis*vis) seen=true;
                    float reach=f.range+e.radius;        // inside one of ours: engaged either way
                    if(reach>0.01f && sq<reach*reach) engaged=true;
                    if(seen&&engaged) break;             // both answered
                }
                if(engaged){ e.fogSeen=true; e.fogT=1f; } // instant in, so no blind frame
                else e.fogSeen=seen&&e.Alive;             // out on the slow fade as before
            }
        }
        moraleP=Mathf.Lerp(moraleP,1f,dt*0.01f);
        moraleC=Mathf.Lerp(moraleC,1f,dt*0.01f);
        // golden deer event: worth 5x
        goldenT-=dt;
        if(goldenT<=0){
            goldenT=240f;
            // Instinct 187413: one living golden deer at a time. It is a
            // reward, not a resource source: if one is still on the field
            // when the timer fires, skip this cycle (timer already reset).
            bool goldenAlive=false;
            foreach(var e in entities) if(e.kind=="goldendeer"&&e.Alive){ goldenAlive=true; break; }
            if(!goldenAlive){
                float side=rng.NextDouble()<0.5?-1:1;
                var gd=SpawnDeer(new Vector3(side*24f,0,14f));
                gd.hp=gd.maxHp=120; gd.kind="goldendeer";
                // main, 2026-01-01 13:01 EET: the golden deer is this same deer relabelled, so it read
                // like every other deer. Its own tinted material copies make the event read as gold.
                Models.GoldenDeerTint(gd.model);
                game.ShowBanner(Loc.T("bn.golden_deer",GoldenDeerMult));
                Burst(gd.Pos+Vector3.up*1.5f,UiFactory.Gold,40);
            }
        }
        // magic storm: magic civilization damage up for a while
        stormT-=dt;
        if(stormT<=0){
            stormT=300f;
            game.ShowBanner(Loc.T("bn.magic_storm"));
            foreach(var e in entities)
                if(e.isUnit&&e.Alive&&CivOf(e.team)==1) e.dmg*=1.15f;
            AudioManager.PlayId("wld_magic_storm");
        }
    }
    public List<Entity> deer = new List<Entity>();
    public Entity FindHut(int team){
        // Instinct 188682: no castle fallback, ever. Hut destroyed (or
        // still building) = hunters stand where they are until a finished
        // hut exists again; that is what makes the building mean something.
        foreach(var e in entities) if(e.kind=="hunterhut"&&e.team==team&&e.Alive&&e.constructT<=0) return e;
        return null;
    }
    public int HunterCount(int team){
        int n=0; foreach(var e in entities) if(e.kind=="hunter"&&e.team==team&&e.Alive) n++; return n;
    }
    public bool UpgradeHut(int team)
    {
        int cost=300*hutLevel[team];
        if(hutLevel[team]>=3) return false;
        if(team==0){ if(elixirP<cost) return false; elixirP-=cost; }
        else { if(elixirC<cost) return false; elixirC-=cost; }
        hutLevel[team]++;
        // Instinct 187449 F4: the hut-upgrade bonus hunter stays, but
        // counted inside want (UpdateEconomy: huts*3 + hutLevel-1, same
        // shape as the hospital lvl2 bonus medic) and spawned by that
        // top-up -- no immediate spawn outside the accounting here.
        if(team==0){ AudioManager.PlayId("bld_hut_upgrade"); game.RefreshBattleHud(); }
        return true;
    }
    public Entity SpawnHunter(int team, Entity hut)
    {
        var def=UnitDef.Get(CivOf(team)==1?"magicarcher":"archer");
        var pos=BuildingGatePos(hut,1.6f,(entities.Count%3-1)*1.4f); // gate exit, outside measured footprint
        var e=SpawnUnit(team,def,pos);
        e.kind="hunter"; e.hp=e.maxHp=220; e.dmg=25; e.speed=2.0f; e.range=1.4f; e.ranged=false;
        if(hut!=null) e.owner=hut.owner; // ten-base: hunter belongs to the hut owner (1v1: -1)
        if(hut!=null&&hut.kind=="hunterhut") e.workBind=hut; // 188599
        // Instinct 188463/188470: hunters exist only once a hut is
        // built, and they wear the worker model (Models.UnitModel maps
        // "hunter" to it), never the archer model of their base def.
        SwapModel(e,Models.UnitModel("hunter",CivOf(team)),0.95f);
        e.hunterState=0; e.stateT=0;
        return e;
    }
    public Entity SpawnDeer(Vector3 pos)
    {
        var go=new GameObject("Deer");
        go.transform.SetParent(world,false); go.transform.position=pos;
        var e=go.AddComponent<Entity>();
        e.team=-1; e.kind="deer"; e.isUnit=true; e.hp=e.maxHp=60; e.speed=1.6f; e.radius=0.45f; e.modelBaseScale=0.9f;
        e.model=Models.Spawn("deer",go.transform,Vector3.zero,0f,0.9f);
        if(e.model!=null){
            // head must lead +Z (entity forward): self-correct model yaw,
            // a random spawn yaw made deer walk backwards/sideways (Adam)
            foreach(var t in e.model.GetComponentsInChildren<Transform>(true))
                if(t.name=="HeadPivot"){
                    Vector3 local=go.transform.InverseTransformPoint(t.position);
                    if(local.z<0) e.model.transform.localRotation*=
                        Quaternion.Euler(0,180f,0);
                    break;
                }
            go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360f,0);
        }
        if(e.model==null){
            var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform,false);
            body.transform.localPosition=new Vector3(0,0.75f,0);
            body.transform.localRotation=Quaternion.Euler(90,0,0);
            body.transform.localScale=new Vector3(0.55f,0.8f,0.55f);
            body.GetComponent<MeshRenderer>().material=Models.SafeMaterial("Standard",new Color(0.62f,0.42f,0.25f));
            e.model=body;
        }
        e.MakeBar(0.9f,1.55f);
        entities.Add(e); deer.Add(e);
        return e;
    }
    void UpdateDeer(float dt)
    {
        // v2.2 natural deer: smooth wander steering + acceleration, head leads,
        // no rotation snaps, no teleport clamps, never enters the river
        foreach(var d in deer){
            // Run 16: this threw NullReferenceException at Entity.get_Pos once per frame,
            // 4,067 times in one proof pass, from 12:01 onward - a destroyed Entity still in
            // the deer list. Alive is a field and stays true on a destroyed object, so the old
            // guard let it through and d.Pos (transform) blew up. Unity's fake-null makes the
            // first test catch a destroyed object.
            if(d==null||!d.Alive) continue;
            d.stateT-=dt;
            float side=d.Pos.x>=0?1f:-1f;
            if(d.stateT<=0){
                d.stateT=3f+(float)rng.NextDouble()*4f;
                float hz=(float)rng.NextDouble()*70f-35f;
                if(!IsTenBase&&Mathf.Abs(hz)<RiverHalf+4f) hz=(hz>=0?1f:-1f)*(RiverHalf+4f+(float)rng.NextDouble()*10f);
                d.orderPos=new Vector3(side*(18f+(float)rng.NextDouble()*20f),0,hz);
            }
            Entity nearHunter=null; float nd=1e9f;
            foreach(var o in entities) if(o.kind=="hunter"&&o.Alive){
                float dist=Vector3.Distance(d.Pos,o.Pos);
                if(dist<nd){nd=dist;nearHunter=o;}
            }
            Vector3 dest=d.orderPos; float targetSpeed=d.speed*0.5f; // calm graze-walk
            if(nearHunter!=null&&nd<7f){
                Vector3 away=d.Pos-nearHunter.Pos; away.y=0;
                if(away.sqrMagnitude>0.01f) dest=d.Pos+away.normalized*14f;
                targetSpeed=d.speed*2.1f; // flee gallop
            }
            // steer around the river and island edges instead of clamping
            if(!IsTenBase&&Mathf.Abs(dest.z)<RiverHalf+2f) dest.z=(d.Pos.z>=0?1f:-1f)*(RiverHalf+3f);
            dest.x=Mathf.Clamp(dest.x,-(MapHalfX-6f),MapHalfX-6f); dest.z=Mathf.Clamp(dest.z,-(MapHalfZ-8f),MapHalfZ-8f);
            Vector3 to=dest-d.Pos; to.y=0;
            if(to.magnitude<1.2f) targetSpeed=0f;
            Vector3 targetVel=to.sqrMagnitude>0.01f?to.normalized*targetSpeed:Vector3.zero;
            d.vel=Vector3.MoveTowards(d.vel,targetVel,2.2f*dt); // gentle accel/brake
            d.transform.position+=d.vel*dt;
            if(d.vel.magnitude>0.15f)
                d.transform.rotation=Quaternion.Slerp(d.transform.rotation,
                    Quaternion.LookRotation(d.vel),Mathf.Min(1f,dt*3.2f));
            AnimateDeer(d,d.vel.magnitude,dt);
        }
    }
    // Procedural quadruped gait: walk = 4-beat (FL,BR,FR,BL), trot = diagonal
    // pairs, gallop = front pair then hind pair + spine flex. Head counter-bobs,
    // tail flicks. No cartoon squash — amplitudes stay anatomical.
    void AnimateDeer(Entity d,float speed,float dt)
    {
        if(d.model==null) return;
        float freq=1.6f+speed*1.15f;
        d.gaitPhase+=dt*freq*Mathf.PI*2f;
        float ph=d.gaitPhase;
        float amp=Mathf.Clamp(0.22f+speed*0.07f,0.22f,0.50f);
        bool gallop=speed>3f, trot=!gallop&&speed>1.4f;
        float[] phases = gallop? new[]{0f,0.35f,Mathf.PI,Mathf.PI+0.35f}
                       : trot  ? new[]{0f,Mathf.PI,Mathf.PI,0f}
                               : new[]{0f,Mathf.PI*0.5f,Mathf.PI,Mathf.PI*1.5f};
        string[] legs={"LegFLPivot","LegFRPivot","LegBLPivot","LegBRPivot"};
        foreach(var t in d.model.GetComponentsInChildren<Transform>(true)){
            for(int i=0;i<4;i++) if(t.name==legs[i])
                t.localRotation=Quaternion.Euler(Mathf.Sin(ph+phases[i])*amp*57.3f,0,0);
            if(t.name=="HeadPivot")
                t.localRotation=Quaternion.Euler(Mathf.Sin(ph* (gallop?1f:2f)+0.6f)*(gallop?9f:4f),0,0);
            if(t.name=="BodyPivot")
                t.localRotation=Quaternion.Euler(gallop?Mathf.Sin(ph)*3.5f:Mathf.Sin(ph*2f)*1.2f,0,0);
            if(t.name=="TailPivot")
                t.localRotation=Quaternion.Euler(-18f+Mathf.Sin(ph*1.7f)*7f,Mathf.Sin(ph*0.9f)*10f,0);
        }
        var mp=d.model.transform.localPosition;
        mp.y=Mathf.Abs(Mathf.Sin(ph))*(gallop?0.055f:0.02f); // v2.2 no hopping
        d.model.transform.localPosition=mp;
    }
    void UpdateHunters(float dt)
    {
        foreach(var e in SnapshotEntities()){
            if(e.kind!="hunter") continue;
            if(e.dead){
                if(e.boundDead) continue; // 188686: died with his hut, no respawn
                e.deathT+=dt;
                if(e.deathT>8f&&SupplyUsed(e.team)+1<=SupplyCap(e.team)){ // respawn at the hut, F2 cap recheck
                    var hut=WorkHome(e,"hunterhut"); // 188599 respawn at HIS hut; 188682 none standing = stays dead, no castle respawn
                    if(hut!=null){
                        e.dead=false; e.hp=e.maxHp; e.deathT=0; e.hunterState=0;
                        e.gameObject.SetActive(true);
                        e.transform.position=BuildingGatePos(hut,1.6f);
                        e.SetAnim(0);
                    }
                }
                continue;
            }
            if(!e.Alive) continue;
            var myHut=WorkHome(e,"hunterhut"); // 188599 his hut; 188682 no castle fallback
            if(myHut==null){ e.SetAnim(0); continue; } // unbound only; a bound hunter died with his hut (188686)
            e.stateT-=dt;
            // Adam: a full meat store no longer stops the hunt - the meat that
            // does not fit is sold at the drying rack (see the sale below).
            if(e.hunterState==0){ // exit the gate, then hunt
                var gate=myHut.Pos+new Vector3(e.team==0?-3.2f:3.2f,0,0);
                MoveToward(e,gate,dt);
                if(Vector3.Distance(e.Pos,gate)<0.5f) e.hunterState=1;
            } else if(e.hunterState==1){ // hunt nearest deer
                if(e.deerTarget==null||!e.deerTarget.Alive){
                    Entity best=null; float bd=1e9f;
                    foreach(var d in deer){
                        if(!d.Alive) continue;
                        bool claimed=false;
                        foreach(var o in entities) if(o.kind=="hunter"&&o!=e&&o.deerTarget==d&&o.Alive) claimed=true;
                        if(claimed) continue;
                        float dist=Vector3.Distance(e.Pos,d.Pos);
                        if(dist<bd){bd=dist;best=d;}
                    }
                    e.deerTarget=best;
                }
                if(e.deerTarget==null){ MoveToward(e,myHut.Pos+new Vector3(e.team==0?-4f:4f,0,4f),dt); continue; }
                MoveToward(e,e.deerTarget.Pos,dt);
                if(Vector3.Distance(e.Pos,e.deerTarget.Pos)<1.1f){
                    // caught! carry it home on the shoulder
                    var d=e.deerTarget; e.deerTarget=null;
                    e.carriedGolden = d.kind=="goldendeer";
                    d.hp=0; d.dead=true; d.gameObject.SetActive(false);
                    deer.Remove(d);
                    e.carriedDeer=Models.Spawn("deer",e.transform,new Vector3(0,1.55f,0),90f,0.62f);
                    if(e.carriedDeer!=null) e.carriedDeer.transform.localRotation=Quaternion.Euler(0,90,70);
                    e.hunterState=2;
                    // a new deer wanders in at the side
                    float side=rng.NextDouble()<0.5?-1:1;
                    SpawnDeer(new Vector3(side*24f,0,(rng.NextDouble()<0.5?-1f:1f)*(12f+(float)rng.NextDouble()*26f)));
                }
            } else if(e.hunterState==3){ // fleeing attackers toward the gate
                Vector3 fleePos=myHut.Pos;
                MoveToward(e,fleePos,dt);
                e.speed=2.7f;
                if(Vector3.Distance(e.Pos,fleePos)<3f || Time.time-e.lastHurtT>6f){
                    e.speed=2.4f; e.hunterState=e.carriedDeer!=null?2:0;
                }
            } else if(e.hunterState==2){ // carry home on shoulders to the drying rack
                var rack=myHut.Pos+new Vector3(e.team==0?2.6f:-2.6f,0,1.2f);
                MoveToward(e,rack,dt);
                if(Vector3.Distance(e.Pos,rack)<0.9f){
                    // hang the deer on the rack, then butcher it (visible ritual)
                    if(e.carriedDeer!=null){
                        e.carriedDeer.transform.SetParent(world,false);
                        e.carriedDeer.transform.position=rack+new Vector3(0,1.15f,0);
                        e.carriedDeer.transform.rotation=Quaternion.Euler(0,90,180);
                    }
                    e.hunterState=4; e.stateT=3.2f;
                    e.SetAnim(2); // knife work
                }
            } else if(e.hunterState==4){ // butchering: knife strokes, then sale
                e.SetAnim(2);
                if(e.carriedDeer!=null)
                    e.carriedDeer.transform.rotation=Quaternion.Euler(
                        Mathf.Sin(Time.time*9f)*4f,90,180);
                if(rng.NextDouble()<dt*3) Burst(e.Pos+Vector3.up*1.2f,new Color(0.85f,0.35f,0.3f),3);
                if(e.stateT<=0){
                    if(e.carriedDeer!=null) Destroy(e.carriedDeer);
                    e.carriedDeer=null;
                    int gain=(90+phase*40)*(e.carriedGolden?GoldenDeerMult:1);
                    e.carriedGolden=false;
                    int meatIn=gain/6, room=Mathf.Max(0,MeatCap(e.team)-meat[e.team]);
                    int kept=Mathf.Min(meatIn,room);
                    meat[e.team]+=kept; // meat to storage
                    // Adam: what does not fit in the store is sold instead, at 40%
                    // of that catch's gold value (still capped by the gold store)
                    int sold=meatIn>0?Mathf.RoundToInt(gain*0.4f*(meatIn-kept)/meatIn):0;
                    if(e.team==0) elixirP=Mathf.Min(GoldCap(0),elixirP+gain+sold);
                    else elixirC=Mathf.Min(GoldCap(1),elixirC+gain+sold);
                    game.ShowCoinPopup(myHut.Pos+Vector3.up*3.4f,"+"+gain,e.team);
                    Burst(myHut.Pos+Vector3.up*2.2f,UiFactory.Gold,30);
                    if(e.team==0) AudioManager.PlayId("eco_hunt_catch");
                    e.SetAnim(0);
                    e.hunterState=0;
                    game.RefreshBattleHud();
                }
            }
        }
    } // scales with player trophies, set by GameBootstrap
    // The one place the old name survives, and it has to: a save written before 2026-12-31 keys this
    // building's level as "lvl_<civ>_princess", and a rename that ignores it silently resets the
    // player's tower to level 1. This string is data read once and copied forward, never written
    // again, and it is the only occurrence of the old name left in the tree (Kesho via main,
    // 2026-12-31 07:36 EET).
    public const string LegacyTowerKind = "princess";
    public int LevelOf(int team,string kind){
        if(team==1) return Mathf.Clamp(cpuLevel,1,5);
        int lvl=PlayerPrefs.GetInt("lvl_"+playerCiv+"_"+kind,0);
        if(lvl<=0 && kind=="archertower"){
            int old=PlayerPrefs.GetInt("lvl_"+playerCiv+"_"+LegacyTowerKind,0);
            if(old>0){
                lvl=old;
                PlayerPrefs.SetInt("lvl_"+playerCiv+"_"+kind,lvl);
                PlayerPrefs.Save();
                Debug.Log("[TKSAVE] carried the archer tower level over from the old key: "+old);
            }
        }
        return Mathf.Clamp(lvl<1?1:lvl,1,5);
    }
    // hits land at the swing/shoot moment of the attack clip, not on button-press frame
    class PendingHit { public float t; public Entity from; public Entity target; public float dmg; public string fromKind; public bool ranged; }
    List<PendingHit> pendingHits = new List<PendingHit>();

    public const float BridgeX = 33.75f; // 27 x1.25 with the 150x225 map (Adam/Instinct 187969/187977) // far from cities: bridge is a flank, not the only choke
    // v3.9 Adam/Muse: the map grows 25% wider and 50% deeper. 120x180 land, layout still ready for
    // future 5-player online: five base zones (south-centre = player now, corners = future players),
    // north-centre = CPU in 1v1.
    // v3.9.2 Adam/Muse: the two numbers that used to be written here - cluster centre 60 and castle
    // 66, bases 120 apart and castles 132 - are gone. The frame fixes the castle 32 m from each end
    // of a 180 map, which is 58, so the cluster centre is 52 and the bases stand 116 m apart. See
    // BaseDist below, which is the only place either number is written.
    public const float MapHalfX = 75f;   // 150 wide (was 120)
    public const float MapHalfZ = 112.5f; // 225 deep (was 180)
    // The base cluster was authored around a 40 m offset from the river, so every position in
    // it is still written as its distance from the river and BaseShift moves the whole cluster
    // out. The cluster keeps its internal geometry: only its distance from the middle changes.
    // v3.9.2 Adam/Muse: 60 -> 52. The frame fixes the castle 32 m from each end of a 180 map,
    // which is 58, and the king is written as 46+BaseShift, so BaseShift must be 12 and BaseDist,
    // which BaseShift is derived from, must be 52. This is not only an offset from the frame: the
    // code contradicted itself, with the king at 66 and the retreat home at 38+BaseShift = 58.
    // One constant moves the whole cluster by exactly 8 m and keeps its internal geometry. The
    // cost, stated plainly: the two bases now stand 116 m apart instead of 132.
    public const float BaseDist = 65f;              // cluster centre 52 x1.25: staging strip behind the walls, king at 46+25=71
    public const float BaseShift = BaseDist - 40f;
    public static readonly Vector3[] BaseZones = {
        // v3.9.2: the castle zone is derived from the same expression that places the king, not a
        // second copy of the number. A hard-coded -66 next to a derived 46+BaseShift is how the
        // castle and the code's idea of the base drifted 8 m apart in the first place.
        new Vector3(0,0,-(46f+BaseShift)), new Vector3(-59.375f,0,-45f), new Vector3(59.375f,0,-45f),
        new Vector3(-59.375f,0,67.5f), new Vector3(59.375f,0,67.5f) };

    // Ten-base grouped-team map (Adam/Instinct 188171 layout FINAL, 188178
    // distribution APPROVED, 188274 start order): five blue bases grouped on
    // one side, five red grouped on the other, open land between, castle in
    // the middle, no river dividing the island. This table is the single
    // source for the ten positions; index = owner (0..4 blue, 5..9 red,
    // red is the exact z-mirror). Nearest same-team 36.8 m, nearest
    // blue-red 88.0 m (front pair to front pair). Foundation only: spawn,
    // per-owner economy/caps, river/terrain removal and win/elimination are
    // not switched to this table yet (design picks + RAM compile gate).
    public static readonly Vector3[] TenBasePositions = {
        new Vector3(-36.8f,0,-75.87f), new Vector3(0f,0,-75.87f), new Vector3(36.8f,0,-75.87f),
        new Vector3(-18.4f,0,-44f),    new Vector3(18.4f,0,-44f),
        new Vector3(-36.8f,0, 75.87f), new Vector3(0f,0, 75.87f), new Vector3(36.8f,0, 75.87f),
        new Vector3(-18.4f,0, 44f),    new Vector3(18.4f,0, 44f) };
    public static readonly Vector3 CentralCastlePos = new Vector3(0f,0,0f);
    public static int TenBaseTeam(int owner){ return owner<5?0:1; }
    public static float TenBaseRotation(int owner){ return owner<5?0f:180f; }

    // ---- Instinct 188278 decisions (2026-12-27), executed as written ----
    // 1) Fixed plot per player inside the approved bounds; the castle
    //    shrinks to fit the plot with room around it for buildings.
    //    Distances are NOT touched (36.8 same-team / 88.0 blue-red).
    //    Plot 30x30: nearest centres are 36.8 m apart and the front/back
    //    rows are 31.87 m apart in z, so 30 m plots never overlap.
    //    Castle 34x30 -> 16x14 footprint (scale 0.47) leaves a building
    //    ring inside the plot on every side.
    // 2) Central castle: neutral, capturable, economic reward to holder.
    // 3) The dividing river is removed in ten-base; port sits on the
    //    coast (map edge), ships/fisheries stay as they are.
    // 4) CPU stays for offline / 1v1 only; disabled in online 5v5.
    // 5) King falls = owner eliminated; team wins when all five fall;
    //    the eliminated owner's units/buildings freeze (see Entity.frozen).
    // 6) Each of the ten players picks his own civ (civOfOwner).
    // 7) Networking AFTER the shape is fixed: no net code in this slice.
    // 8) Gate = wall segment (Entity.isGate, kind "wall"); hospital is
    //    ONE model for both teams, team colour from the banner (Models).
    public const int MatchOffline1v1=0, MatchOnline5v5=1;
    public int matchMode=MatchOffline1v1;
    public bool IsTenBase{ get{ return matchMode==MatchOnline5v5; } }
    public bool CpuEnabled{ get{ return !IsTenBase; } } // #4
    // #3 river removal in ten-base only: every pathing/build-mask site
    // reads RiverHalfNow (0 in 5v5, the const in 1v1, byte-identical
    // behaviour there). Sites where 0 would invert the test (bridge
    // routing, corridor/rail guards) are gated on IsTenBase instead.
    // The carved terrain channel + water/bridge visuals are NOT removed
    // here: that is terrain regeneration (Blender/RAM gate), and the
    // port/ship/fishery river sites stay untouched per decision 3.
    public float RiverHalfNow{ get{ return IsTenBase?0f:RiverHalf; } }
    // Static mirror for the static ground-height helpers (bridge deck
    // lift must not raise units over a river that is not there).
    // Set by StartMatch and by GameBootstrap.BuildArena (menu backdrop
    // resets it), so 1v1/menu always see false.
    public static bool TenBaseActive;
    public const float PlotHalf=15f; // 30x30 fixed plot (#1)
    public const float TenBaseCastleScale=0.47f; // 34x30 -> ~16x14 (#1)
    public const float TenBaseCastleHalfX=8f, TenBaseCastleHalfZ=7f;
    public bool InOwnPlot(int owner,Vector3 pos){
        if(owner<0||owner>9) return false;
        Vector3 c=TenBasePositions[owner];
        return Mathf.Abs(pos.x-c.x)<=PlotHalf && Mathf.Abs(pos.z-c.z)<=PlotHalf;
    }
    // #6 per-player civ; -1 = not picked yet, falls back to the side civ.
    public int[] civOfOwner={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1};
    public void SetOwnerCiv(int owner,int civ){ if(owner>=0&&owner<10) civOfOwner[owner]=civ==1?1:0; }
    public int CivOfOwner(int owner){
        if(owner>=0&&owner<10&&civOfOwner[owner]>=0) return civOfOwner[owner];
        return CivOf(owner>=0&&owner<10?TenBaseTeam(owner):0);
    }
    // Per-owner economy (ten-base spawn slice): owner-indexed pools
    // alongside the legacy side pools. In 5v5 the owner pools are
    // authoritative where the acting owner is known (central-castle
    // reward, gold trickle, castle tier, crystal hearts); team-level
    // spend sites whose entity carries no owner yet still fall back
    // to the side pool (elixirP/elixirC, wood[team], ...) until
    // building/unit placement stamps Entity.owner - flagged for
    // Instinct, not silently half-switched. Caps: per-owner cap is
    // the same formula over that owner's own stores/farms.
    // Instinct 188284 (a): per-owner caps CONFIRMED, no shared team
    // pool ("each place independent"); (b) 1500/50/120 start
    // confirmed; (d) team-level spend stays on the side pool until
    // lobby + local owner exist - do not build a temporary switch.
    // 1v1 never reads these arrays.
    public float[] goldOwner=new float[10];
    public int[] woodOwner=new int[10], ironOwner=new int[10];
    public float[] manaOwner=new float[10], mealsOwner=new float[10];
    public int[] castleTierOwner={1,1,1,1,1,1,1,1,1,1};
    public int[] crystalHeartsOwner=new int[10];
    public int GoldCapOwner(int owner){
        int n=0;
        foreach(var e in entities){
            if(e.owner!=owner||e.kind!="elixirstore"||!e.Alive) continue;
            if(e.constructT>0&&e.pendingLevel<=0) continue;
            int lvl=e.pendingLevel>0?Mathf.Max(e.buildingLevel,e.pendingLevel):e.buildingLevel;
            n+=StoreGoldCap(lvl);
        }
        return 3600+n;
    }
    public int SupplyCapOwner(int owner){
        int cap=70+castleTierOwner[Mathf.Clamp(owner,0,9)]*30;
        foreach(var e in entities) if(e.owner==owner&&e.kind=="farm"&&e.Alive&&e.constructT<=0) cap+=40*Mathf.Clamp(e.buildingLevel,1,3);
        return cap;
    }
    public void AddGoldOwner(int owner,float amount){
        if(owner<0||owner>9) return;
        goldOwner[owner]=Mathf.Clamp(goldOwner[owner]+amount,0f,GoldCapOwner(owner));
    }
    public bool SpendGoldOwner(int owner,float amount){
        if(owner<0||owner>9||goldOwner[owner]<amount) return false;
        goldOwner[owner]-=amount; return true;
    }
    public Entity FindKing(int owner){
        foreach(var e in entities) if(e.kind=="king"&&e.owner==owner&&e.Alive) return e;
        return null;
    }
    // #5 elimination
    public bool[] ownerEliminated=new bool[10];
    public bool IsFrozen(Entity e){ return e!=null&&(e.frozen||(e.owner>=0&&e.owner<10&&ownerEliminated[e.owner])); }
    public int EliminatedCount(int team){ int n=0; for(int i=0;i<10;i++) if(TenBaseTeam(i)==team&&ownerEliminated[i]) n++; return n; }
    public void EliminateOwner(int owner){
        if(owner<0||owner>9||ownerEliminated[owner]) return;
        ownerEliminated[owner]=true;
        foreach(var e in entities) if(e.owner==owner){
            e.frozen=true; e.vel=Vector3.zero; e.target=null;
            e.hasOrder=false; e.attackOrder=false; e.rallying=false;
            if(e.isUnit) e.SetAnim(0);
        }
        int team=TenBaseTeam(owner);
        if(EliminatedCount(team)>=5) EndMatch(1-team); // all five kings fell
    }
    // #2 central castle capture + reward. Narrow numbers (Instinct: take
    // any new decision in the narrowest scope and continue): sole owner
    // present inside 12 m for 10 s captures; holder earns 5 gold/s into
    // his side pool (per-owner economy switch lands with ten-base spawn).
    public int centralCastleOwner=-1;
    int captureOwner=-1; float captureProgress;
    public const float CentralCaptureRadius=12f, CentralCaptureSeconds=10f, CentralRewardGoldPerSec=5f;
    // Instinct 188284 (c): the central castle entity itself now spawns
    // at (0,0) from match start - existing king model at scale 1.2,
    // HP x3 a normal castle, neutral (team 2, owner -1), unowned at
    // start. Footprint follows the model: 17x15 half-extents x1.2.
    public const float CentralCastleScale=1.2f, CentralCastleHpMul=3f;
    public const float CentralCastleHalfX=20.4f, CentralCastleHalfZ=18f;
    public Entity centralCastle; // set by GameBootstrap.AddStructure
    void UpdateCentralCastle(float dt){
        if(!IsTenBase||over) return;
        if(centralCastle!=null&&!centralCastle.Alive) return; // razed: no capture, no reward
        int present=-1; bool contested=false;
        foreach(var e in entities){
            if(!e.isUnit||!e.Alive||e.owner<0||e.owner>9||IsFrozen(e)) continue;
            // Presence is measured from the footprint EDGE, not the
            // centre: at scale 1.2 the half-extents (20.4x18) exceed
            // the 12 m capture radius, so a centre rule could never
            // trigger - units are clamped out of the footprint.
            float edx=Mathf.Max(Mathf.Abs(e.Pos.x-CentralCastlePos.x)-CentralCastleHalfX,0f);
            float edz=Mathf.Max(Mathf.Abs(e.Pos.z-CentralCastlePos.z)-CentralCastleHalfZ,0f);
            if(Mathf.Sqrt(edx*edx+edz*edz)>CentralCaptureRadius) continue;
            if(present==-1) present=e.owner;
            else if(present!=e.owner){ contested=true; break; }
        }
        if(present>=0&&!contested&&present!=centralCastleOwner){
            if(captureOwner!=present){ captureOwner=present; captureProgress=0f; }
            captureProgress+=dt;
            if(captureProgress>=CentralCaptureSeconds){
                centralCastleOwner=present; captureOwner=-1; captureProgress=0f;
            }
        } else {
            captureProgress=Mathf.Max(0f,captureProgress-dt);
            if(captureProgress<=0f) captureOwner=-1;
        }
        if(centralCastleOwner>=0&&!ownerEliminated[centralCastleOwner])
            AddGoldOwner(centralCastleOwner,CentralRewardGoldPerSec*dt); // holder's own pool
    }
    // #3 coast port. Instinct 188287 picked option 2 over shrinking
    // the port into the plot: the port stands on the coast OUTSIDE
    // the plot at NATURAL size ("a port without sea looks wrong; the
    // plot is building land, not coast"). Centre on the coastline
    // (map edge) nearest the owner's base, seaward half over water
    // like the 1v1 dock. The port rectangle is a build-mask
    // exception for its owner only (MaskBuildableOwner); every other
    // player, same team included, is banned there - individual
    // ownership like the base. Ships/fisheries unchanged.
    // Half-extents mirror GameBootstrap.BuildingHalfExtents("port").
    public const float PortHalfX=4.256f, PortHalfZ=5.314f;
    public Vector3 CoastalPortPos(int owner){
        Vector3 c=TenBasePositions[Mathf.Clamp(owner,0,9)];
        float toSide=MapHalfX-Mathf.Abs(c.x), toEnd=MapHalfZ-Mathf.Abs(c.z);
        if(toSide<=toEnd) return new Vector3(c.x<0?-MapHalfX:MapHalfX,0,c.z);
        return new Vector3(c.x,0,c.z<0?-MapHalfZ:MapHalfZ);
    }
    public bool InPortException(int owner,Vector3 pos){
        if(owner<0||owner>9) return false;
        Vector3 c=CoastalPortPos(owner);
        return Mathf.Abs(pos.x-c.x)<=PortHalfX && Mathf.Abs(pos.z-c.z)<=PortHalfZ;
    }

    // Adam's sequence: break the towers first — the king is shielded and
    // untargetable while either of his archer towers still stands.
    public bool KingShielded(Entity king)
    {
        if(king==null || king.kind!="king") return false;
        // Instinct 187512: an early push must not close the match before
        // the CPU's first tower. Until one has stood, the CPU king is
        // shielded exactly as if a tower were already up. Player king
        // unchanged (his towers are his own choice).
        if(!IsTenBase&&king.team==1 && !cpuFirstTowerStood) return true; // CPU rule: 1v1 only (#4)
        foreach(var e in entities)
            if(e.kind=="archertower" && e.Alive &&
               (IsTenBase? e.owner==king.owner : e.team==king.team)) return true;
        return false;
    }
    void RefreshKingExposure()
    {
        foreach(var e in entities){
            if(e.kind!="king" || !e.Alive) continue;
            bool exposed = !KingShielded(e);
            if(exposed && !e.kingExposed){
                e.kingExposed=true; e.kingActive=true;
                if(e.shieldBubble!=null) e.shieldBubble.SetActive(false);
                game.ShowBanner(e.team==1 ? Loc.T("bn.king_exposed_ours") : Loc.T("bn.king_exposed_theirs"));
                AudioManager.PlayId("wld_king_exposed");
                game.ShakeCamera(0.25f);
            }
        }
    }
    // v3.2: a building that is still under construction is not a building yet.
    // This used to return it, so a dragon roost could spawn a dragon while half
    // built, and every "does this side have X" check answered yes before X stood.
    // Anything that genuinely needs the unfinished one calls FindBuildingAny.
    public Entity FindBuilding(int team,string kind){
        foreach(var e in entities) if(e.team==team && e.kind==kind && e.Alive && e.constructT<=0) return e;
        return null;
    }
    public Entity FindBuildingAny(int team,string kind){
        foreach(var e in entities) if(e.team==team && e.kind==kind && e.Alive) return e;
        return null;
    }
    public int UnitCount(int team){ int n=0; foreach(var e in entities) if(e.isUnit&&e.team==team&&e.Alive)n++; return n; }

    public void StartMatch()
    {
        // Run 16: deer are Entities that live in BOTH lists (SpawnDeer adds to entities and to
        // deer), and this reset cleared entities but not deer. The arena teardown destroys every
        // world child, so each deer Entity became a destroyed object still sitting in `deer`, and
        // UpdateDeer dereferenced it every frame - 4,067 NullReferenceExceptions in one proof
        // pass, starting the moment the proof restarted a dead match. Clear every list that holds
        // Entity references here, together, so a new parallel list cannot be forgotten again.
        entities.Clear(); deer.Clear();
        battalions.Clear(); obstacles.Clear(); queues.Clear(); trainProgress.Clear(); trainBars.Clear(); pendingHits.Clear();
        aiDropped.Clear(); aiDroppedAt.Clear(); aiBlockedIdx=-1; aiBlockedCount=0; cpuFirstTowerStood=false; aiBuildT=6f; // 187512: build pulse restarts with the match, no leftover from the last one
        running=true; over=false;
        BuildBuildMask();
        HitFx.Init(gameObject); // hit feedback pool: built once, never during a fight
        nav=new NavGrid(this); nav.BuildStatic(); // pathfinding grid: terrain once, buildings per order
        TenBaseActive=IsTenBase;
        ownerEliminated=new bool[10]; centralCastleOwner=-1; captureOwner=-1; captureProgress=0f; centralCastle=null;
        // ten-base: every owner starts on the player's 1500 (no CPU
        // level scaling in 5v5, #4); 1v1 side pools unchanged below.
        for(int o=0;o<10;o++){ goldOwner[o]=1500f; woodOwner[o]=0; ironOwner[o]=0;
            manaOwner[o]=50f; mealsOwner[o]=120f; castleTierOwner[o]=1; crystalHeartsOwner[o]=0; }
        matchElapsed=0f; elixirP=1500f; elixirC=1000f+500f*Mathf.Clamp(cpuLevel,1,5); aiTimer=55f; // Instinct 186865: CPU starting gold by level L1=1500 L2=2000 L3=2500 L4=3000 L5=3500 (player stays 1500; GoldCap base 3600) // v2.5 CPU builds first; first attack wave only after 150s grace (Adam) // war coins, funded by hunters
        hutLevel=new int[]{1,1}; phaseT=0f; armorLvl=new int[2]; weaponLvl=new int[2]; shieldLvl=new int[2]; bowLvl=new int[2]; aiPlanNext=null; aiPlanTarget=null; cpuReserveState=-1; cpuRecallActive=false;
        cpuRecallEpisode=0; cpuRecallAwaitAttack=false; cpuRecallReleaseT=-1f; cpuRecallReleaseEpisode=0;
        // Adam: nothing carries between matches - every resource starts clean
        // Kesho via main, 2026-12-30 20:30 EET: both sides start with 100 wood and 50 iron. A
        // stock, not an exemption list - the sawmill and the forge stay payable like anything else,
        // and the CPU's plan order is untouched. Per match by construction: these are match fields,
        // never PlayerPrefs, so a player cannot farm a fresh stock out of the save.
        wood=new int[]{100,100}; iron=new int[]{50,50}; fish=new int[2]; meat=new int[2]; crystalHearts=new int[2];
        kills=new int[2]; losses=new int[2]; razed=new int[2]; // v3.9.5: a counter that is not reset here shows a career total on a match screen
        bowTier=new int[2]; armorTier=new int[2];
        meals=new float[]{120f,120f}; cookBank=new float[2]; water=new float[2]; mana=new float[]{50f,50f};
        supplyDmg=new float[]{1f,1f}; supplySpd=new float[]{1f,1f}; hungerT=new float[2];
        game.BuildArena(this);
        // Adam 188705 «عامل البناء فقط» + Instinct 188704: castle alone
        // at start, no crew - except the builder, one per castle (1v1:
        // one per side; ten-base: one per owner), out of the castle
        // gate. Every other worker still comes from his own building.
        foreach(var k in SnapshotEntities())
            if(!k.isUnit&&k.kind=="king"&&k.Alive) SpawnWorker(k.team,"builder",k);
        Debug.Log(WallBreakReport()); // v3.9.9: the wall times, printed by the build itself
        AudioManager.Arm();                          // entering a match is an interaction
        AudioManager.SetAmbience("wld_amb_battle");  // the fight gets the bed first
        game.AddEventProgress("matches",1);
        game.AddXp(30);
        game.RefreshBattleHud();
    }

    public const int BattalionSoldiers=30; // +1 leader in front (Adam)
    public const int MaxBattalions=10; // panel capacity, cannot exceed (Adam)
    public int BattalionCount(int team){ int n=0;
        foreach(var b in battalions) if(b.team==team&&b.AliveCount>0) n++; return n; }
    public static bool IsBattalionKind(UnitDef def){ return def.kind!="catapult"&&def.kind!="darkcatapult"; }
    // Kesho approved these on 2026-01-01 12:46 EET via main. Per soldier; a battalion is 30 of them,
    // so the card reads 540 for a swordsman, not 150 and not 1,200. The two catapults are not
    // battalion kinds and charge their own 320.
    public static int PerSoldierCost(UnitDef def){
        switch(def.kind){
            case "swordsman": return 18; case "archer": return 20;
            case "knight": return 40; case "cavalry": return 34;
            case "firemage": return 22; case "magicarcher": return 21;
            case "shadowknight": return 38; case "darkcavalry": return 32;
            case "catapult": return 320; case "darkcatapult": return 320;
            default: return 320; } }
    // Kesho via main, 2026-01-01 12:48 EET: every battalion trains in two minutes flat - 30 soldiers at
    // 4 s each, for all eight battalion kinds. Training time no longer separates a swordsman from a
    // knight; price is the only thing that does now, and that is deliberate. The catapults are not
    // battalion kinds and keep their single unit at 30 s. A building upgrade still speeds training
    // (TrainTimeFactor: 0.85 per level), so a level-3 barracks turns a battalion in 87 s.
    public const float BattalionSoldierSeconds = 4f;   // 30 of them = the two minutes
    public const float CatapultTrainSeconds = 30f;
    public static float PerSoldierTime(UnitDef def){
        return IsBattalionKind(def)?BattalionSoldierSeconds:CatapultTrainSeconds; }
    public static int WholeBattalionCost(UnitDef def){
        return IsBattalionKind(def)?PerSoldierCost(def)*BattalionSoldiers:PerSoldierCost(def); }

    // train a WHOLE battalion at once: 30 soldiers + leader (Adam)
    public bool TryTrain(int team, UnitDef def, int lane=1, Entity atBuilding=null)
    {
        return TryTrainCount(team,def,IsBattalionKind(def)?BattalionSoldiers:1,lane,atBuilding);
    }
    // train soldier by soldier: any quantity 1..30 (+ leader included)
    // Instinct 188444: atBuilding pins the order to the building whose panel
    // the player opened. Without it FindBuilding queued on the FIRST finished
    // building of the kind, so with two barracks the queue/counter landed on
    // the other one. A pinned building that is dead/unfinished/wrong kind
    // refuses instead of silently queueing elsewhere. CPU/test callers pass
    // nothing and keep the FindBuilding behaviour.
    public bool TryTrainCount(int team,UnitDef def,int soldiers,int lane=1,Entity atBuilding=null)
    {
        if(!running||over||soldiers<=0) return false;
        if(IsBattalionKind(def)) soldiers=Mathf.Clamp(soldiers,1,BattalionSoldiers);
        else soldiers=1;
        int total=PerSoldierCost(def)*soldiers;
        float el=team==0?elixirP:elixirC;
        if(el<total) return false;
        var b=atBuilding;
        if(b!=null&&(b.team!=team||b.kind!=def.buildingKind||!b.Alive||b.constructT>0)) return false;
        if(b==null) b=FindBuilding(team,def.buildingKind);
        if(b==null) return false;
        // Kesho via main, 2026-01-01 12:54 EET: the cap counts battalions that exist now, not
        // orders. An order whose soldiers will fill a short battalion needs no free slot, so a
        // full panel with a short battalion of this kind still accepts training. Only the
        // leftovers that form a new battalion need a slot, and that is checked when they land.
        // A catapult is not a battalion kind and cannot fill one - it always needs its own slot.
        bool fillsShort=IsBattalionKind(def)&&ShortestBattalion(team,def,b.Pos)!=null;
        if(BattalionCount(team)+QueuedBattalions(team)>=MaxBattalions&&!fillsShort){
            if(team==0) game.ShowBanner(Loc.T("bn.battalion_cap",MaxBattalions)); return false; }
        int heads=soldiers+(IsBattalionKind(def)?1:0);
        if(SupplyCommitted(team)+heads>SupplyCap(team)){
            if(team==0) game.ShowBanner(Loc.T("bn.supply_full")); return false; }
        Queue<TrainOrder> q;
        if(!queues.TryGetValue(b,out q)){ q=new Queue<TrainOrder>(); queues[b]=q; }
        if(q.Count>=QueueSlots(b)) return false;
        q.Enqueue(new TrainOrder{def=def,lane=lane<0?-1:1,count=soldiers,remaining=soldiers,
            attackTarget=team==1?aiNextAttack:null,moveDest=aiNextMove,hasMoveDest=team==1&&aiNextHasMove});
        if(team==0) elixirP-=total; else elixirC-=total;
        if(team==0){ AudioManager.PlayId("unt_train_queued"); game.RefreshBattleHud(); }
        return true;
    }
    Entity aiNextAttack; Vector3 aiNextMove; bool aiNextHasMove;
    int AiBattalionSize(){ return Mathf.Clamp(5+cpuLevel*2,6,12); }
    // Instinct 187074 (25 Dec, Adam), amended 187077: the reserve basis is
    // unchanged - computed from code, not hard-coded: the swarm battalion the
    // CPU actually orders first/proactively (firemage dark / swordsman light)
    // at AiTrain size, plus 200. Dark L3: 11x90+200=1190 (Instinct's numbers;
    // literal cheapest magicarcher 550 was flagged and NOT adopted). By level
    // (dark/light): L1 830/480, L2 1010/560, L3 1190/640, L4-L5 1280/680.
    // 187077 release: the reserve holds only while BattalionCount(1)<2. Once
    // two battalions stand it is fully released (0 here, so build plan, econ
    // upgrades, hut upgrade and surplus pass spend freely); if the count
    // falls below 2 again the same condition re-engages it. Army orders and
    // per-soldier replacements stay exempt - they are what the reserve is for.
    int CpuReserveGold(){
        if(BattalionCount(1)>=2) return 0; // 187077: released after two battalions
        var swarm=UnitDef.Get(CivOf(1)==1?"firemage":"swordsman");
        return PerSoldierCost(swarm)*AiBattalionSize()+200; }
    // Instinct 187077 defensive recall radius, centre distance from the CPU
    // king. Grounded in the base layout, not a new balance number: the plan
    // archer tower slots (+-25, 31+BaseShift=43) sit 29.2 from the king centre
    // (0, 46+BaseShift=58), so an enemy closer to the king than his own
    // archer towers triggers the recall; on the front approach that is
    // z=28, just in front of the guard post (z=30) and the barracks/archery
    // line (z=33), well before ranged (5.8) or catapult (11.5) fire can
    // reach the king. Centre distance, not surface: the castle footprint is
    // 34x30, so a surface radius of 30 would trigger at the bridge.
    public const float CpuKingRecallRadius=30f;
    // Instinct 187080 hysteresis: enter recall at 30 (above, unchanged), exit
    // only when NO enemy combat unit remains within 45 of the CPU king centre
    // (explicitly 45, not 42 - a clear 15 m gap). 45 south of the king centre
    // (0,58) is z=13, still on the CPU half well before the bridge, so the
    // recall cannot be held open by units merely crossing midfield; it ends
    // once the rush is dead or has genuinely retreated out of the base.
    public const float CpuKingRecallExitRadius=45f;
    // Instinct 187083 (final recall patch): targeting while recall is active
    // is 30 m ALWAYS (CpuKingRecallRadius above) - enter/exit (30/45) say
    // whether a threat exists, targeting says who deserves it. 45 is
    // exit-only, never a chase radius: the 30-45 band holds recall open but
    // battalions are never ordered onto a unit out there.
    bool AiTrain(UnitDef def,int lane){ // CPU fields battalions too, sized to level (perf)
        return def!=null && TryTrainCount(1,def,AiBattalionSize(),lane); }
    bool AiTrainAttack(UnitDef def,int lane,Entity target){
        aiNextAttack=target; aiNextHasMove=false;
        bool ok=AiTrain(def,lane); aiNextAttack=null; return ok; }
    bool AiTrainDefend(UnitDef def,int lane,Vector3 dest){
        aiNextMove=dest; aiNextHasMove=true; aiNextAttack=null;
        bool ok=AiTrain(def,lane); aiNextHasMove=false; return ok; }
    void Update()
    {
        if(!running || over) return;
        float dt = Time.deltaTime*speedMul;
        // A unit that arrived at the wrong unit scale is caught from what it measures, not from
        // which file it came from (main, 2026-01-01 08:57 EET). Twice a second is enough: the
        // bridge is idempotent per model instance and does nothing once every unit is in band.
        if(Time.frameCount%30==0) GameBootstrap.UnitSizeBridge(this);
        // Battle bed input: how many units are actually engaged. Sampled four times
        // a second, not every frame: a living unit within 4 m of a living enemy
        // counts. At 4 Hz this is cheap even with sixty units, and a single frame
        // can never move the mix.
        engagedT -= dt;
        if(engagedT<=0f){
            engagedT=0.25f;
            // the same grid the target search uses: every pair in the list became a 3x3 cell
            // neighbourhood per unit (2026-12-29). The count is unchanged, the pass is not O(n^2).
            EnsureTargetGrid();
            int engaged=0;
            foreach(var a in entities){
                if(!a.Alive||a.downed||a.inHospital||!a.isUnit) continue;
                int gx=TgtIx(a.Pos.x), gz=TgtIz(a.Pos.z);
                bool near=false;
                for(int zz=gz-1;zz<=gz+1&&!near;zz++){
                    if(zz<0||zz>=TgtH) continue;
                    for(int xx=gx-1;xx<=gx+1&&!near;xx++){
                        if(xx<0||xx>=TgtW) continue;
                        foreach(var b in tgtBuckets[zz*TgtW+xx]){
                            if(b.team==a.team||!b.Alive||b.downed||b.inHospital||!b.isUnit) continue;
                            if(Vector3.Distance(a.Pos,b.Pos)<4f){ near=true; break; }
                        }
                    }
                }
                if(near) engaged++;
            }
            AudioManager.BattleEngaged=engaged;
            bool galloping=false;
            foreach(var ce in entities) if(ce.team==0&&ce.Alive&&ce.isUnit&&(ce.kind=="cavalry"||ce.kind=="darkcavalry")&&ce.vel.sqrMagnitude>0.25f){ galloping=true; break; }
            if(galloping) AudioManager.PlayId("unt_cavalry_gallop",0.55f); else AudioManager.StopLoop("unt_cavalry_gallop");
        }
        // v3.9.14 (Instinct, 25 Dec): every 10 s, where the units are — on the bridge band or out on the field,
        // per side. Log only. The band is the one the code already uses for a bridge deck (|z| <= RiverHalf+2,
        // the same bound as the build mask at :359), so this introduces no new number.
        linesT-=dt;
        if(linesT<=0f){
            linesT=10f;
            int bp=0,bc=0,sp=0,sc=0;
            foreach(var e in entities){
                if(!e.isUnit||!e.Alive||e.kind=="deer") continue;
                bool onBridge=Mathf.Abs(e.Pos.z)<=RiverHalf+2f;
                if(e.team==0){ if(onBridge) bp++; else sp++; } else { if(onBridge) bc++; else sc++; }
            }
            Debug.Log("[TKLINES] t="+matchElapsed.ToString("F0")+" bridge p="+bp+" c="+bc+
                      " field p="+sp+" c="+sc);
        }
        // war coins come only from hunters selling deer (tiny trickle so a wiped
        // economy can still recover and raid back)
        if(IsTenBase){
            // same 1.2/s base trickle per living owner; the CPU phase
            // scaling is a 1v1 difficulty lever and stays out of 5v5.
            for(int o=0;o<10;o++) if(!ownerEliminated[o]) AddGoldOwner(o,dt*1.2f);
        } else {
        float trickleP0=elixirP;
        elixirP = Mathf.Min(GoldCap(0), elixirP + dt*MatchTrickleElixirRate);
        grossPassiveP += elixirP-trickleP0;
        float trickleC0=elixirC;
        elixirC = Mathf.Min(GoldCap(1), elixirC + dt*(MatchTrickleElixirRate+phase*1.1f+cpuLevel*0.35f)); // harder as match goes on
        grossPassiveC += elixirC-trickleC0;
        }
        UpdateMines(dt); // gold mines: continuous income, capped by the gold store
        UpdatePhases(dt);
        // v3.9.7 Adam, re-affirmed by Kesho 2026-12-29: no countdown and no overtime. The clock runs
        // up and is only what the player reads and what the cup rule measures; the match ends when a
        // king falls. A ten-minute clock with a score-based winner was tried for one build and
        // rejected: the match stays live until the buildings are down, the enemy is inside and the
        // king is killed.
        matchElapsed += dt;
        UpdateTraining(dt);
        UpdateHunters(dt);
        UpdateConstruction(dt);
        UpdateSealedNotice(dt);   // "your wall is closed - build a gate" (Kesho via main, 2026-12-31 07:19 EET)
        UpdateNodes(dt);          // wood and iron refill (Kesho via main, 2026-12-31 15:44 EET)
        UpdateWorkers(dt);
        UpdateMedics(dt);   // stretcher rescue + bleeding + hospital healing
        UpdateWater(dt);    // channel digging + tank filling
        UpdateEconomy(dt);  // hunters/fishermen/cooks/meals/water drinking
        UpdateDeer(dt);
        // Instinct 187070: aiTimer starts at 55 s, so the first-battalion order above would wait
        // ~33 s after the barracks finished (measured: order ~t=55, battalion t=63.9). While no
        // battalion stands or is queued and a finished training building exists, do not let the
        // opening timer hold the order back; the normal reaction cadence resumes after.
        if(aiTimer>0.7f&&BattalionCount(1)==0&&QueuedBattalions(1)==0
           &&FindBuilding(1,"barracks")!=null) aiTimer=0.7f;
        UpdateAi(dt);
        UpdatePendingHits(dt);
        UpdateUnits(dt);
        UpdateSpies(dt);
        UpdateBattalions(dt);
        // hard collision/ground audit (Adam: nobody through a wall, nobody
        // under the ground): every land unit clamped to ground, out of the
        // river except on a bridge deck, out of building footprints/trees.
        foreach(var e in entities) if(e.isUnit&&e.kind!="ship") ClampToLand(e);
        UpdateChest();
        UpdateCentralCastle(dt); // Instinct 188278#2 (no-op outside ten-base)
        UpdateTowers(dt);
        barT-=dt; if(barT<=0){ barT=0.12f; foreach(var e in entities) e.RefreshBar(); } // v2.4 perf
        ReleaseDead(dt);
        game.RefreshBattleHud();
    }

    // Instinct 186470 (2026-12-25) perf (b): dead-entity cleanup. A dead
    // combat unit used to stay in `entities` (and its ~117-233 renderer
    // model in the scene, switched off) for the rest of the match, so every
    // per-frame entity scan and the retained object count grew without
    // bound - the full-plan accelerated match OOM-killed at entities=517.
    // Now a dead unit is released 3 game-seconds after death (corpse fall
    // is 1.4 s, so nothing visible changes): removed from entities/deer/
    // battalions and its GameObject destroyed. Excluded, because their
    // dead entity is revived in place: lumberjack/miner (UpdateWorkers/
    // MineMinerTick, 10 s) and hunter (UpdateHunters, 8 s). Dead buildings
    // stay: the rubble model is the visible remains. Fisherman/cook/medic
    // are re-spawned by count, so releasing theirs is safe.
    public int deadReleased;
    void ReleaseDead(float dt)
    {
        for(int i=entities.Count-1;i>=0;i--){
            var e=entities[i];
            if(e==null){ entities.RemoveAt(i); continue; }
            if(!e.dead||!e.isUnit) continue;
            if((e.kind=="lumberjack"||e.kind=="miner"||e.kind=="hunter"||e.kind=="builder")&&!e.boundDead) continue; // 188686 bound-dead releases
            e.releaseT+=dt;
            if(e.releaseT<3f) continue;
            entities.RemoveAt(i);
            deer.Remove(e);
            foreach(var bat in battalions) bat.members.Remove(e);
            deadReleased++;
            UnitPoolReturn(e);   // pooled when the pool is on and the unit is clean, destroyed otherwise
        }
    }

    // Kesho via main, 2026-01-01 12:54 EET: reinforcement fills before it forms, and it has to
    // look like it. One soldier leaves training every PerSoldierTime seconds (4 s, so the 30 of
    // a battalion are the two minutes) and goes straight into the shortest same-kind battalion.
    // When no same-kind battalion is short, the soldiers accumulate into a new battalion that
    // forms as they land, leader first; the leader is the free 31st head and costs no time.
    void UpdateTraining(float dt)
    {
        foreach(var kv in queues){
            var b=kv.Key; var q=kv.Value;
            if(!b.Alive){
                // Kesho via main, 2026-01-01 12:55 EET: a building that dies mid-order gives back
                // the soldiers that never arrived, at PerSoldierCost each. The ones already
                // delivered stay where they landed - they exist, they were paid for, and the
                // enemy can kill them. This is the only refund path in the tree.
                int undelivered=0, refund=0;
                foreach(var ro in q){ undelivered+=ro.remaining; refund+=PerSoldierCost(ro.def)*ro.remaining; }
                if(refund>0){
                    if(b.team==0) elixirP+=refund; else elixirC+=refund;
                    Debug.Log("[TKREFUND] team="+b.team+" building="+b.kind+" undelivered="+undelivered
                        +" refund="+refund+" elixir="+Mathf.RoundToInt(b.team==0?elixirP:elixirC));
                    if(b.team==0) game.RefreshBattleHud();
                }
                q.Clear(); HideTrainBar(b); continue;
            }
            if(q.Count==0){ HideTrainBar(b); continue; }
            var o=q.Peek();
            var def=o.def;
            float p; trainProgress.TryGetValue(b,out p);
            p += dt/(PerSoldierTime(def)*TrainTimeFactor(b));   // ONE soldier, not the whole order
            trainProgress[b]=p;
            // the bar is the order, not the current soldier: it walks 0->1 across the 30 of them
            ShowTrainBar(b,Mathf.Clamp01((o.delivered+p)/Mathf.Max(1,o.count)));
            if(p<1f) continue;
            p=0f; trainProgress[b]=0f;
            // Instinct 187449 F5 kept: the cap is re-checked as each head lands, because a farm
            // destroyed mid-order must not let the next soldier land over the current cap. The
            // order is held (bar full), never dropped - it was paid for.
            if(SupplyUsed(b.team)+SupplyReviving(b.team)+1>SupplyCap(b.team)){
                trainProgress[b]=1f; ShowTrainBar(b,1f); continue; }
            Vector3 gate=b.Pos+new Vector3(0,0,b.team==0?1.6f:-1.6f);
            bool isBat=IsBattalionKind(def);
            // 1) a short same-kind battalion is filled first
            var shortBat=isBat?ShortestBattalion(b.team,def,b.Pos):null;
            if(shortBat!=null){
                int slot=FreeSlot(shortBat);
                AddJoiningMember(shortBat,slot,o.lane,gate);
                o.remaining--; o.delivered++;
                Debug.Log("[TKREINF] route=short team="+b.team+" kind="+def.kind+" bat="+shortBat.id
                    +" slot="+slot+" alive="+shortBat.AliveCount+"/"+shortBat.targetCount
                    +" delivered="+o.delivered+"/"+o.count
                    +" supplyUsed="+SupplyUsed(b.team)+" supplyReserved="+SupplyQueued(b.team)
                    +" cap="+SupplyCap(b.team));
            } else if(isBat){
                // 2) nothing short: the soldiers accumulate into this order's own battalion
                if(o.forming!=null&&(!battalions.Contains(o.forming)||o.forming.AliveCount<=0)) o.forming=null;
                if(o.forming==null&&BattalionCount(b.team)>=MaxBattalions){
                    // panel full and nothing short: hold this soldier, the bar stays full
                    trainProgress[b]=1f; ShowTrainBar(b,1f); continue; }
                if(o.forming==null) o.forming=CreateBattalionShell(b.team,def,o.lane,gate,o.count+1);
                if(o.forming==null){ trainProgress[b]=1f; ShowTrainBar(b,1f); continue; }
                int slot;
                if(!o.leaderSpawned){ slot=0; o.leaderSpawned=true; }
                else slot=FreeSlot(o.forming);
                if(slot<0){ trainProgress[b]=1f; ShowTrainBar(b,1f); continue; }
                var e=AddJoiningMember(o.forming,slot,o.lane,gate);
                if(slot==0) MakeLeader(e);
                o.remaining--; o.delivered++;
                if(b.team==0&&slot==0) AudioManager.PlayId("unt_unit_spawn");
                Debug.Log("[TKREINF] route=form team="+b.team+" kind="+def.kind+" bat="+o.forming.id
                    +" slot="+slot+" alive="+o.forming.AliveCount+"/"+o.forming.targetCount
                    +" delivered="+o.delivered+"/"+o.count
                    +" supplyUsed="+SupplyUsed(b.team)+" supplyReserved="+SupplyQueued(b.team)
                    +" cap="+SupplyCap(b.team));
            } else {
                // catapult: not a battalion kind, one unit, its own battalion, exactly as before.
                // No slot means it is held, never lost - it was paid for.
                var nb=SpawnBattalion(b.team,def,o.lane,gate,1);
                if(nb==null){ trainProgress[b]=1f; ShowTrainBar(b,1f); continue; }
                o.remaining--; o.delivered++;
                if(o.attackTarget!=null&&o.attackTarget.Alive) OrderAttack(nb,o.attackTarget);
                else if(o.hasMoveDest) OrderBattalion(nb,o.moveDest);
                if(b.team==0) AudioManager.PlayId("unt_unit_spawn");
            }
            if(o.remaining>0) continue;
            // the order is complete: what it formed is a battalion now, and it takes the order
            q.Dequeue();
            o.leaderSpawned=true; // the free leader is never spawned when nothing had to form
            int formedId=o.forming!=null?o.forming.id:-1;
            if(o.forming!=null){
                var nb=o.forming; o.forming=null;
                if(o.attackTarget!=null&&o.attackTarget.Alive) OrderAttack(nb,o.attackTarget);
                else if(o.hasMoveDest) OrderBattalion(nb,o.moveDest);
            }
            if(b.team==0){
                game.AddEventProgress("train",o.count);
                if(formedId>=0) game.ShowBanner(Loc.T("bn.battalion_ready",def.Name,o.count));
            }
            Debug.Log("[TKREINF] order done team="+b.team+" kind="+def.kind+" count="+o.count
                +" formed="+(formedId>=0?formedId.ToString():"none")+" battalions="
                +BattalionCount(b.team)+"/"+MaxBattalions+" supplyUsed="+SupplyUsed(b.team)
                +" supplyReserved="+SupplyQueued(b.team)+" cap="+SupplyCap(b.team));
        }
    }
    void ShowTrainBar(Entity b,float f)
    {
        Transform bar;
        if(!trainBars.TryGetValue(b,out bar) || bar==null){
            bar=new GameObject("TrainBar").transform; bar.SetParent(b.transform,false);
            bar.localPosition=new Vector3(0,3.1f,0);
            Entity.Quad(bar,new Color(0,0,0,0.55f),1.7f,0.2f,Vector3.zero);
            var fg=Entity.Quad(bar,UiFactory.Gold,1.62f,0.14f,new Vector3(0,0,-0.01f));
            fg.name="fg";
            trainBars[b]=bar;
        }
        bar.gameObject.SetActive(true);
        var fgT=bar.Find("fg");
        fgT.localScale=new Vector3(Mathf.Max(0.01f,1.62f*f),0.14f,1f);
        fgT.localPosition=new Vector3(-1.62f*(1f-f)/2f,0,-0.01f);
        if(Camera.main!=null) bar.rotation=Camera.main.transform.rotation;
    }
    void HideTrainBar(Entity b){ Transform bar; if(trainBars.TryGetValue(b,out bar)&&bar!=null) bar.gameObject.SetActive(false); }

    // Formation slot offset: leader slot 0 in FRONT, soldiers in rows behind
    // him (6 abreast). Cavalry rows are wider so horses never overlap.
    public static Vector3 FormationOffset(UnitDef def,int slot){
        if(slot<=0) return Vector3.zero;
        bool cav=def!=null&&(def.kind=="cavalry"||def.kind=="darkcavalry");
        // v2.3 Adam: horses piled on each other — cavalry 4 abreast with
        // 1.5u columns, 2.8u rows and a 2.9u gap behind the leader (a horse
        // is ~3.4u long with lance); infantry keep 6 abreast.
        int cols=cav?4:6;
        int i=slot-1, col=i%cols, row=i/cols;
        // 2026-12-27 Adam phone test (188342): infantry marched as one
        // lump. Spacing 1.08x1.18 m with 1.15 m team discs and 1.5 m
        // selection discs meant every disc overlapped its neighbours.
        // Infantry now 1.22x1.32 m, gap 1.45 m (formation depth 6.73 m,
        // last row still clear of the training building at the 10.5 m
        // rally); discs shrunk below the spacing (team 0.78, selection
        // 0.95 in GameBootstrap). Cavalry numbers untouched.
        float sx=cav?1.5f:1.22f;
        float sz=cav?2.8f:1.32f;
        float gap=cav?2.9f:1.45f;
        return new Vector3((col-(cols-1)/2f)*sx,0,-gap-row*sz);
    }
    public static Vector3 SlotWorld(Battalion bat,Vector3 dest,int slot){
        Vector3 f=bat.facing.sqrMagnitude<0.01f?new Vector3(0,0,bat.team==0?1:-1):bat.facing.normalized;
        Vector3 right=new Vector3(f.z,0,-f.x);
        Vector3 off=FormationOffset(bat.def,slot);
        return dest+right*off.x+f*off.z;
    }
    public Battalion BattalionOf(Entity e){
        if(e==null||e.battalionId<=0) return null;
        foreach(var b in battalions) if(b.id==e.battalionId) return b;
        return null;
    }
    void MakeLeader(Entity e){
        e.isLeader=true; e.slot=0;
        e.maxHp*=1.6f; e.hp=Mathf.Min(e.maxHp,e.hp*1.6f); e.dmg*=1.3f;
        if(e.fluid!=null) e.fluid.localScale=Vector3.one*1.16f; // visibly bigger
        e.modelBaseScale=1.16f;
        if(e.transform.Find("LeaderMark")==null){
            var mark=new GameObject("LeaderMark"); mark.transform.SetParent(e.transform,false);
            e.leaderMark=mark;
            var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>()); pole.name="LeaderFlag";
            pole.transform.SetParent(mark.transform,false);
            pole.transform.localPosition=new Vector3(0.42f,2.15f,-0.25f);
            pole.transform.localScale=new Vector3(0.05f,1.15f,0.05f);
            pole.GetComponent<MeshRenderer>().sharedMaterial=Entity.QuadMaterial(new Color(0.35f,0.22f,0.10f));
            var flag=Entity.Quad(mark.transform,e.team==0?new Color(0.15f,0.45f,1f):new Color(0.85f,0.15f,0.20f),
                0.78f,0.5f,new Vector3(0.84f,3.05f,-0.25f));
            flag.name="LeaderBanner";
            var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>()); ring.name="LeaderRing";
            ring.transform.SetParent(mark.transform,false);
            ring.transform.localPosition=new Vector3(0,0.05f,0);
            ring.transform.localScale=new Vector3(1.55f,0.05f,1.55f);
            ring.GetComponent<MeshRenderer>().sharedMaterial=Entity.QuadMaterial(UiFactory.Gold);
        }
    }
    Entity SpawnBattalionMember(Battalion bat,int slot,Vector3 pos){
        var e=SpawnUnit(bat.team,bat.def,pos);
        e.battalionId=bat.id; e.slot=slot; e.rallying=true;
        e.dmg*=bat.team==0?moraleP:moraleC;
        if(e.ranged&&bowTier[bat.team]>0) e.dmg*=1.3f;
        if((bat.def.kind=="knight"||bat.def.kind=="shadowknight")&&armorTier[bat.team]>0){
            e.maxHp*=1f+0.25f*armorTier[bat.team]; e.hp=e.maxHp; }
        bat.members.Add(e);
        return e;
    }
    // Trained battalion: leader in front, 30 soldiers in formation behind
    // him, standing ready outside the training building (Adam).
    public Battalion SpawnBattalion(int team, UnitDef def, int lane, Vector3 basePos,int countOverride=0)
    {
        // 2026-12-26 (Instinct 187090): last line of the cap — direct spawns
        // bypassed TryTrain's gate entirely. Panel capacity cannot exceed.
        int soldiers=countOverride>0?countOverride:(IsBattalionKind(def)?BattalionSoldiers:1);
        var bat=CreateBattalionShell(team,def,lane,basePos,soldiers+(IsBattalionKind(def)?1:0));
        if(bat==null) return null;
        bool cav=def.kind=="cavalry"||def.kind=="darkcavalry";
        Vector3 rally=bat.rally;
        int total=bat.targetCount;
        for(int i=0;i<total;i++){
            Vector3 pos=SlotWorld(bat,rally,i);
            // 2026-12-26 (Instinct 187373, option A): sanitize cavalry row
            // slots at spawn with the leader's own SanitizeDest. The rally
            // point was already clean, but the 22.5 m-deep formation puts
            // 3 rows inside the cavalry hall footprint in the centre lane,
            // and the per-frame push then ejected horses out of the hall
            // in the first second. Cleaning the slot here (spawn pos,
            // orderPos and anchorPos all take the sanitized value below)
            // prevents the defect instead of treating it every frame.
            // No lane shift (option B) and no shape change; other kinds
            // keep their raw slots exactly as before.
            if(cav&&i>0) pos=SanitizeDest(pos,null);
            var e=SpawnBattalionMember(bat,i,pos);
            e.lane=lane;
            if(i==0&&IsBattalionKind(def)){ MakeLeader(e); bat.leader=e; }
            e.orderPos=pos; e.hasOrder=false;
            e.holdPosition=true; e.anchorPos=pos; e.hasAnchor=true; // v2.5 BOTH teams stand ready; nobody marches alone
            e.transform.rotation=Quaternion.LookRotation(bat.facing);
        }
        if(team==0) game.ShowBanner(Loc.T("bn.battalion_ready",def.Name,soldiers)); // 188605: soldiers only
        return bat;
    }
    // Kesho via main, 2026-01-01 12:54 EET: a battalion exists from the moment its first soldier
    // lands, not when a whole order pops at once, so the shell is created apart from its members.
    // Same rally, same id, same cap - only the members arrive over time.
    Battalion CreateBattalionShell(int team, UnitDef def, int lane, Vector3 basePos, int targetCount)
    {
        // 2026-12-26 (Instinct 187090): last line of the cap - direct spawns bypassed TryTrain's
        // gate entirely. Panel capacity cannot exceed.
        if(BattalionCount(team)>=MaxBattalions) return null;
        float dir=team==0?1f:-1f;
        int slotIdx=0; foreach(var b in battalions) if(b.team==team&&b.AliveCount>0) slotIdx++;
        // 2026-12-26 (Instinct 187368, option A): cavalry rally advances
        // 4.1 m toward the river (10.5 -> 14.6) so the last horse's body
        // clears the castle face by 2 m instead of intruding ~2.1 m into
        // it. Formation shape untouched (no B1/B2); other kinds unchanged.
        bool cav=def.kind=="cavalry"||def.kind=="darkcavalry";
        Vector3 rally=basePos+new Vector3((slotIdx%3-1)*8.5f,0,dir*(cav?14.6f:10.5f));
        rally=SanitizeDest(rally,null);
        var bat=new Battalion{id=nextBattalionId++,team=team,kind=def.kind,def=def,rally=rally,
            dest=rally,hasDest=false,facing=new Vector3(0,0,dir),targetCount=targetCount};
        battalions.Add(bat);
        return bat;
    }
    // A soldier that arrives mid-order (or as a paid replacement) is a normal entity: same spawn,
    // same living supply head, killable the instant it exists. It comes out of the training
    // building and walks to its formation slot with the `joining` flag the battalion tick drives.
    Entity AddJoiningMember(Battalion bat,int slot,int lane,Vector3 spawnPos)
    {
        var e=SpawnBattalionMember(bat,slot,spawnPos);
        e.joining=true; e.rallying=true; e.holdPosition=false; e.lane=lane;
        Vector3 anchor=bat.hasDest?bat.dest:(bat.leader!=null?bat.leader.Pos:bat.rally);
        e.orderPos=SlotWorld(bat,anchor,slot);
        if(IsCavalry(bat.def.kind)&&slot>0) e.orderPos=SanitizeDest(e.orderPos,null);
        e.hasOrder=true;
        return e;
    }
    // first free soldier slot (1..targetCount-1); slot 0 belongs to the leader
    public int FreeSlot(Battalion bat){
        for(int i=1;i<bat.targetCount;i++){
            bool used=false;
            foreach(var m in bat.members) if(m.Alive&&m.slot==i){ used=true; break; }
            if(!used) return i;
        }
        return -1;
    }
    // Kesho via main, 2026-01-01 12:53 EET: reinforcement fills before it forms. The shortest
    // same-kind battalion first, ties to the nearest to the building that trained the soldier.
    // Same kind only - a Battalion carries one def, and that def is its model, its formation and
    // its movement. AliveCount>0 is the same "exists" test the cap and the army panel use, so a
    // wiped battalion is never refilled and a short one keeps its slot.
    public Battalion ShortestBattalion(int team, UnitDef def, Vector3 from){
        Battalion best=null; int bestAlive=int.MaxValue; float bestD=float.MaxValue;
        foreach(var bat in battalions){
            if(bat.team!=team||bat.AliveCount<=0) continue;
            if(bat.def==null||bat.def.kind!=def.kind) continue;
            if(bat.AliveCount>=bat.targetCount) continue;
            if(FreeSlot(bat)<1) continue;
            int a=bat.AliveCount; float d=(bat.rally-from).sqrMagnitude;
            if(a<bestAlive||(a==bestAlive&&d<bestD)){ best=bat; bestAlive=a; bestD=d; }
        }
        return best;
    }
    // main, 2026-01-01 12:54 EET: while a training order of this kind is in flight the
    // per-battalion auto-buy stands down - the trained soldiers are the reinforcement, and buying
    // a head here as well would charge the player twice for the same soldier.
    public bool OrderInFlight(int team, string kind){
        foreach(var kv in queues){ if(kv.Key==null||kv.Key.team!=team||!kv.Key.Alive) continue;
            foreach(var o in kv.Value) if(o.remaining>0&&o.def!=null&&o.def.kind==kind) return true; }
        return false;
    }
    // destination hygiene: inside the island, never in the river off a
    // bridge, never inside a building footprint (Adam collision audit)
    public Vector3 SanitizeDest(Vector3 dest,Entity forUnit){
        dest.x=Mathf.Clamp(dest.x,-(MapHalfX-5f),MapHalfX-5f); dest.z=Mathf.Clamp(dest.z,-(MapHalfZ-5f),MapHalfZ-5f); dest.y=0;
        if(Mathf.Abs(dest.z)<RiverHalfNow){ // 0 in ten-base: centre is open land
            float bx=Mathf.Abs(dest.x+BridgeX)<Mathf.Abs(dest.x-BridgeX)?-BridgeX:BridgeX;
            if(Mathf.Abs(dest.x-bx)<=2.2f) dest.x=Mathf.Clamp(dest.x,bx-2.0f,bx+2.0f);
            else dest.z=(dest.z>=0?1f:-1f)*(RiverHalf+1.1f);
        }
        // Instinct 186445#1: rocks/trees are obstacles, not entities, so a
        // destination inside a rock used to survive sanitizing (d=0.00 in
        // the test). Push out of every obstacle circle too; two passes so
        // a push out of one cannot land inside another/building.
        for(int pass=0;pass<2;pass++){
            foreach(var o in obstacles){
                float rr=o.w+0.65f;
                float dx=dest.x-o.x, dz=dest.z-o.z;
                float d2=dx*dx+dz*dz;
                if(d2>=rr*rr) continue;
                float d=Mathf.Sqrt(d2);
                if(d<0.01f){ // dead centre: leave toward the unit, else +x
                    if(forUnit!=null){ dx=forUnit.Pos.x-o.x; dz=forUnit.Pos.z-o.z; d=Mathf.Sqrt(dx*dx+dz*dz); }
                    if(d<0.01f){ dx=1f; dz=0.35f; d=Mathf.Sqrt(dx*dx+dz*dz); }
                }
                dest.x=o.x+dx/d*rr; dest.z=o.z+dz/d*rr;
            }
            foreach(var b in entities){
                if(b.isUnit||!b.Alive) continue;
                dest=PushOutOfBuilding(dest,b,0.9f,forUnit!=null?forUnit.Pos:dest,forUnit!=null,forUnit);
            }
        }
        dest.y=0; return dest;
    }
    // tap destination: whole battalion marches there IN FORMATION, leader front
    public void RemoveEntityForTest(Entity e){ if(e==null) return; entities.Remove(e);
        var b=BattalionOf(e); if(b!=null) b.members.Remove(e);
        if(e.gameObject!=null) Destroy(e.gameObject); }
    public void OrderUnitForTest(Entity e,Vector3 dest){ e.orderPos=dest; e.hasOrder=true; e.holdPosition=false; e.attackOrder=false; e.target=null; }
    // v2.5 Adam: the ONLY way a battalion marches to attack — explicit order
    public void OrderAttack(Battalion bat,Entity target){
        if(bat==null||target==null) return;
        // Instinct 187080 measurement: seconds from recall END (release) to the
        // first subsequent CPU attack order on a building/push objective. This
        // is the single order path (restore, counter-push, retarget and newly
        // trained attack battalions all pass through here), so the first
        // building target ordered for team 1 while a release is unmeasured is
        // the number. Unit targets (recall threats) do not count.
        if(bat.team==1&&cpuRecallAwaitAttack&&!target.isUnit){
            Debug.Log("[TKRECALL] t="+matchElapsed.ToString("F1")+
                      " firstAttackAfterRelease dt="+(matchElapsed-cpuRecallReleaseT).ToString("F1")+
                      " episode="+cpuRecallReleaseEpisode+" target="+target.kind);
            cpuRecallAwaitAttack=false;
        }
        bat.attackTarget=target; bat.hasDest=false;
        foreach(var m in bat.members){
            if(!m.Alive||m.downed||m.inHospital||m.garrisonTower!=null) continue;
            m.attackOrder=true; m.target=target; m.attackObjective=target;
            m.hasOrder=false; m.holdPosition=false;
            m.rallying=false; m.joining=false; m.lane=target.Pos.x>=0?1:-1;
        }
    }
    public void OrderAttackUnits(System.Collections.Generic.List<Entity> units,Entity target){
        if(target==null) return;
        foreach(var e in units){ if(e==null||!e.Alive) continue;
            e.attackOrder=true; e.target=target; e.attackObjective=target;
            e.hasOrder=false; e.holdPosition=false; e.rallying=false; e.joining=false; }
    }
    public void OrderBattalion(Battalion bat,Vector3 dest){
        if(bat==null) return;
        dest=SanitizeDest(dest,bat.leader);
        Vector3 c=BattalionCentroid(bat);
        Vector3 f=dest-c; f.y=0;
        if(f.magnitude>1.2f) bat.facing=f.normalized;
        bat.dest=dest; bat.hasDest=true;
        // One path per battalion, not per unit: thirty soldiers share it and the
        // formation offsets are applied locally around each waypoint. That is what
        // keeps the whole system inside the frame budget.
        bat.path=FindBattalionPath(c,dest,bat.team); bat.pathIx=0; bat.pathDest=dest;
        foreach(var m in bat.members){
            if(!m.Alive||m.downed||m.inHospital||m.garrisonTower!=null) continue;
            m.holdPosition=false; m.rallying=false; m.patrol=false; m.joining=false;
            m.attackOrder=false; m.target=null; m.attackObjective=null;
            m.anchorPos=SlotWorld(bat,dest,m.slot); m.hasAnchor=true;
            m.orderPos=SlotWorld(bat,dest,m.slot); m.hasOrder=true;
            m.lane=dest.x>=0?1:-1;
        }
    }
    public Vector3 BattalionCentroid(Battalion bat){
        Vector3 c=Vector3.zero; int n=0;
        foreach(var m in bat.members) if(m.Alive){ c+=m.Pos; n++; }
        return n>0?c/n:bat.rally;
    }
    // order any selection: full battalions move as one; a subset (long-press
    // slider) splits into its own battalion with its own leader in front.
    public Battalion OrderUnits(System.Collections.Generic.List<Entity> units,Vector3 dest){
        Battalion result=null;
        var groups=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<Entity>>();
        foreach(var e in units){
            if(e==null||!e.Alive) continue;
            int id=e.battalionId;
            if(!groups.ContainsKey(id)) groups[id]=new System.Collections.Generic.List<Entity>();
            groups[id].Add(e);
        }
        foreach(var kv in groups){
            var bat=BattalionOf(kv.Value[0]);
            if(bat==null){
                foreach(var e in kv.Value){ e.holdPosition=false; e.rallying=false; e.attackOrder=false; e.target=null; e.attackObjective=null;
                    e.orderPos=SanitizeDest(dest,e); e.hasOrder=true; e.lane=dest.x>=0?1:-1; }
                continue;
            }
            if(kv.Value.Count>=bat.AliveCount){ OrderBattalion(bat,dest); result=bat; continue; }
            if(BattalionCount(bat.team)+QueuedBattalions(bat.team)>=MaxBattalions){
                // panel full (10): subset still moves, as a detachment of the
                // same battalion, leader of the detachment in front
                dest=SanitizeDest(dest,null);
                Vector3 f=dest-BattalionCentroid(bat); f.y=0;
                var tmp=new Battalion{team=bat.team,def=bat.def,
                    facing=f.magnitude>1.2f?f.normalized:bat.facing};
                int s2=0;
                foreach(var e in kv.Value){ e.holdPosition=false; e.rallying=false; e.attackOrder=false; e.target=null; e.attackObjective=null;
                    e.orderPos=SlotWorld(tmp,dest,s2++); e.hasOrder=true;
                    e.lane=dest.x>=0?1:-1; }
                result=bat; continue;
            }
            // subset split
            var sub=new Battalion{id=nextBattalionId++,team=bat.team,kind=bat.kind,def=bat.def,
                rally=dest,dest=dest,facing=bat.facing,targetCount=kv.Value.Count};
            battalions.Add(sub);
            bat.targetCount=Mathf.Max(bat.AliveCount-kv.Value.Count,1);
            int s=0;
            foreach(var e in kv.Value){
                bat.members.Remove(e);
                e.battalionId=sub.id; e.slot=s++;
                sub.members.Add(e);
                if(s==1){ if(!e.isLeader) MakeLeader(e); sub.leader=e; }
                else if(e.isLeader&&bat.leader==e){ /* old leader left with subset */ }
            }
            if(bat.leader!=null&&bat.leader.battalionId!=bat.id) bat.leader=null;
            EnsureLeader(bat);
            OrderBattalion(sub,dest);
            result=sub;
        }
        return result;
    }
    void EnsureLeader(Battalion bat){
        if(bat.leader!=null&&bat.leader.Alive&&bat.leader.battalionId==bat.id) return;
        Entity best=null;
        foreach(var m in bat.members) if(m.Alive&&(best==null||m.slot<best.slot)) best=m;
        bat.leader=best;
        if(best!=null&&!best.isLeader) MakeLeader(best);
    }
    float battalionT;
    void UpdateBattalions(float dt){
        battalionT-=dt; if(battalionT>0) return; battalionT=0.4f;
        foreach(var bat in new System.Collections.Generic.List<Battalion>(battalions)){
            bat.members.RemoveAll(m=>m==null||m.dead);
            // Kesho via main, 2026-01-01 12:54 EET: the cap counts battalions that exist now. A
            // battalion wiped out entirely leaves the count, frees its slot and keeps nothing:
            // its pending replacements are dropped with it, so the auto-buy cannot resurrect it
            // into an eleventh object after the freed slot was trained into. AliveCount>0 is the
            // same test BattalionCount and the army panel use - one definition of "exists".
            if(bat.AliveCount<=0){
                int before=BattalionCount(bat.team); int dropped=bat.replacePending;
                battalions.Remove(bat);
                bat.replacePending=0; bat.replaceT=0f;
                Debug.Log("[TKCAP] retire team="+bat.team+" bat="+bat.id+" kind="+bat.kind
                    +" countBefore="+before+" countAfter="+BattalionCount(bat.team)
                    +" pendingDropped="+dropped+" target="+bat.targetCount);
                continue;
            }
            if(bat.members.Count==0&&bat.replacePending<=0) continue;
            EnsureLeader(bat);
            // joining replacements/healed march to their formation slot
            foreach(var m in bat.members){
                if(!m.Alive||!m.joining||m.downed||m.inHospital) continue;
                Vector3 anchor=bat.hasDest?bat.dest:(bat.leader!=null?bat.leader.Pos:bat.rally);
                m.orderPos=SlotWorld(bat,anchor,m.slot);
                // 2026-12-26 (Instinct 187378): same defect as the 187373
                // spawn sanitize, second path — this 0.4 s recompute fed
                // joining cavalry replacements (and healed returners) the
                // raw slot, which sits inside the hall footprint when the
                // battalion still stands at the centre-lane rally, so the
                // horse marched into the hall and got pushed out per
                // frame. Clean it with the same SanitizeDest; without
                // this hunk the replacePending hunk below would be
                // overwritten on the next tick. Centre-lane bunching
                // stays as documented temporary state (187378#1: 10.5 m
                // bridge-foot-to-hall vs 22.5 m formation; re-measure on
                // the 150x225 map, no treatment now).
                if(IsCavalry(bat.def.kind)&&m.slot>0) m.orderPos=SanitizeDest(m.orderPos,null);
                m.hasOrder=true; m.holdPosition=false;
                if(Vector3.Distance(m.Pos,m.orderPos)<0.8f){ m.joining=false;
                    if(!bat.hasDest&&bat.team==0){ m.hasOrder=false; m.holdPosition=true; } }
            }
            // dead replaced: auto-train a soldier who joins the incomplete
            // battalion (paid per soldier, needs supply + training building)
            // main, 2026-01-01 12:54 EET: while a training order of this kind is in flight the
            // auto-buy stands down - the trained soldiers are the reinforcement, and buying a
            // head here as well would charge the player twice for the same soldier. It resumes
            // as soon as no such order is in flight, so a player who is not training is still
            // topped up.
            if(bat.replacePending>0&&!OrderInFlight(bat.team,bat.def.kind)){
                bat.replaceT-=0.4f;
                var bld=FindBuilding(bat.team,bat.def.buildingKind);
                int cost=PerSoldierCost(bat.def);
                float gold=bat.team==0?elixirP:elixirC;
                if(bat.replaceT<=0&&bld!=null&&gold>=cost&&SupplyCommitted(bat.team)+1<=SupplyCap(bat.team)
                   &&bat.AliveCount<bat.targetCount){
                    if(bat.team==0) elixirP-=cost; else elixirC-=cost;
                    bat.replacePending--; bat.replaceT=1.6f;
                    int freeSlot=1;
                    for(int i=1;i<bat.targetCount;i++){
                        bool used=false;
                        foreach(var m in bat.members) if(m.Alive&&m.slot==i) used=true;
                        if(!used){ freeSlot=i; break; } freeSlot=i+1;
                    }
                    float dir=bat.team==0?1f:-1f;
                    var e=SpawnBattalionMember(bat,freeSlot,
                        bld.Pos+new Vector3(0,0,dir*(BuildingRadius(bld)+1.4f)));
                    e.joining=true; e.rallying=true; e.holdPosition=false;
                    e.lane=bat.dest.x>=0?1:-1;
                    Vector3 anchor=bat.hasDest?bat.dest:(bat.leader!=null?bat.leader.Pos:bat.rally);
                    e.orderPos=SlotWorld(bat,anchor,freeSlot);
                    // 2026-12-26 (Instinct 187378): clean the replacement's
                    // first target the same way (see joining loop above);
                    // spawn itself is already outside the building front.
                    if(IsCavalry(bat.def.kind)&&freeSlot>0) e.orderPos=SanitizeDest(e.orderPos,null);
                    e.hasOrder=true;
                }
            }
        }
    }
    public void ForceKill(Entity t){ Kill(t); }
    public Entity SpawnUnit(int team, UnitDef def, Vector3 pos)
    {
        int lvlPool=LevelOf(team,def.kind);
        var pooled=UnitPoolTake(team,def,lvlPool);
        if(pooled!=null) return SpawnUnitReused(pooled,team,def,pos,lvlPool);
        var go=new GameObject("Unit_"+def.kind+"_"+team);
        go.transform.SetParent(world,false);
        // v2.6 Adam: red horses emerged from under the bridge. Root cause:
        // units spawned at y=0 even on the raised deck (rally z=3.5 -> deck
        // 4.2 high) and groundY only rose 1.5/s (0.675/s in slow-mo), so
        // they climbed THROUGH the deck for seconds. Born on the surface:
        pos.y=GroundHeightAt(pos.x,pos.z);
        go.transform.position=pos;
        go.transform.rotation=Quaternion.LookRotation(new Vector3(0,0,team==0?1f:-1f)); // born facing the enemy, never backwards
        var e=go.AddComponent<Entity>();
        e.team=team; e.kind=def.kind; e.def=def; e.isUnit=true; if(team==1){ e.fogT=0f; e.fogSeen=false; }
        int lvl=LevelOf(team,def.kind);
        e.spawnLevel=lvl;
        ApplyUnitStats(e,team,def,lvl);

        // Arabian horse v1 measured 0.91 m wide against the old model's 0.92 m, so the 0.8 m
        // collision circle is unchanged: it is the same horse footprint as before (Kesho asked
        // for it to be re-measured, and this is the measurement)

        string modelName=Models.UnitModel(def.kind,CivOf(team));
        // v2.3 Adam: enemy cavalry came backwards — the old team==1 yaw of
        // 180 flipped the model against its travel direction. Facing is the
        // entity transform's job (FaceToward); the model always spawns at 0.
        float innerScale=(0.95f+0.04f*(lvl-1))*ModelHeightCompensation(modelName);
        var model=Models.Spawn(modelName,go.transform,Vector3.zero,0,innerScale);
        // A unit must never stand on the battlefield invisible (main, 2026-12-30 20:56 EET). Same
        // guard as SwapModel, on the fresh-spawn path: if the resolved model loads nothing, or
        // loads something with no renderer, fall back to the light model for the kind and log the
        // kind, team, civ and the name that failed.
        if(model==null || !HasAnyRenderer(model)){
            string fallback=Models.UnitModel(def.kind,0);
            Debug.LogError("[TKFALLBACK] unit model resolved to nothing kind="+def.kind+" team="+team+
                           " civ="+CivOf(team)+" asked="+(modelName==null?"<null>":modelName)+
                           " fallback="+fallback);
            if(model!=null){ Destroy(model); model=null; }
            modelName=fallback;
            innerScale=(0.95f+0.04f*(lvl-1))*ModelHeightCompensation(modelName);
            model=Models.Spawn(modelName,go.transform,Vector3.zero,0,innerScale);
            if(model==null || !HasAnyRenderer(model))
                Debug.LogError("[TKFALLBACK] the fallback loaded nothing too kind="+def.kind+
                               " fallback="+fallback+" - the unit will be invisible");
        }
        e.model=model; e.modelInnerScale=innerScale;
        if(model!=null){
            // a Mixamo character is fitted to its role's height and stood on the ground point
            // (Kesho 2026-12-29); kit models keep the inner scale they were authored for
            string mxRole=Models.MixamoRole(def.kind,team);
            if(mxRole!=null&&Models.MixamoReady(mxRole))
                e.modelInnerScale=Models.FitMixamo(model,go.transform,
                    Models.MixamoHeight(mxRole)*innerScale);
            AttachUnitAnimator(e,modelName,def.kind);
            // The catapult is a unit, not a building, so the idle driver never reached it and its
            // banner and lantern stood still on the field (Kesho, 2026-12-29). Same driver here:
            // two parts per catapult, and its throw arm and wheels stay held by the hold list.
            if(def.kind=="catapult"||def.kind=="darkcatapult"){
                BuildingIdle.Attach(e);
                e.idle=model.GetComponentInChildren<BuildingIdle>(true);
            }
            AttachWeapon(model,def.kind);
            GroundDust.Attach(e);   // dust under the feet or hooves while it moves (Kesho, 2026-12-29)
            if(mxRole!=null) MixamoWeapons.Dress(model,def.kind); // the swordsman's sword and shield
            TintTeam(model,team,def.kind);
            if(def.kind=="darkcatapult") RedSheetsForDark(model);
            if(def.kind=="spy"&&team==1) DarkSpyMaterials(model); // the void face and the ember eyes
            // v2.4: shadow-knight shield sphere REMOVED — on Adam's phone it
            // rendered as opaque purple balls hiding the models on the bridge.
            // The 35% damage reduction stays (see Damage()).
        }
        AddTeamRing(e,0.78f,0.03f); // team disc 0.78 m (188341: 1.15 m discs overlapped at 1.22 m spacing = blue lump)
        WrapFluid(e);
        // the Arabian horse is driven by the pack's own clips and the rider is mounted on its
        // chest bone; the old hand-built gait (CacheCavalryRig) is retired for cavalry
        if(IsCavalry(def.kind)) CavalryHorse.Attach(e); else CacheRig(e);
        e.MakeBar(1.15f,2.05f);
        // evolution pips above the health bar; golden glow at max level
        for(int i=0;i<lvl;i++){
            var pip=Entity.Quad(e.barRoot, lvl>=5?UiFactory.Gold:new Color(0.55f,0.85f,1f),
                0.16f,0.16f,new Vector3((i-(lvl-1)/2f)*0.22f,0.24f,0));
            pip.transform.rotation=Quaternion.Euler(0,0,45f);
        }
        if(lvl>=5){
            var glow=new GameObject("EvoGlow").AddComponent<Light>();
            glow.transform.SetParent(go.transform,false);
            glow.transform.localPosition=new Vector3(0,1.6f,0);
            glow.type=LightType.Point; glow.color=new Color(1f,0.82f,0.3f);
            glow.intensity=0.9f; glow.range=3.5f;
        }
        e.groundY=pos.y; e.prevPos=pos; e.groundFrame=Time.frameCount;
        e.SetAnim(1);
        entities.Add(e);
        Burst(pos+Vector3.up*0.4f, team==0?UiFactory.Sky:UiFactory.Red, 10);
        return e;
    }

    // ---- unit pool (2026-12-29, Kesho: GC spikes cause hitches on a phone even when the
    // average frame rate looks fine) ----
    // A dead soldier's GameObject is not destroyed: it goes back into a pool keyed by
    // kind+civ+team+level, and the next soldier of that exact shape comes out of it. The first
    // unit out of the pool is checked field by field before it is used, and if anything of the
    // previous life is still on it the pool switches itself off and says so.
    public static bool UnitPoolOn=true;
    readonly Dictionary<string,Stack<Entity>> unitPool=new Dictionary<string,Stack<Entity>>();
    public static int PoolCreated,PoolReused,PoolReturned,PoolRejected;
    public static string PoolFirstLine="";
    string UnitPoolKey(int team,UnitDef def,int lvl){ return def.kind+"|"+CivOf(team)+"|"+team+"|"+lvl; }
    Entity UnitPoolTake(int team,UnitDef def,int lvl)
    {
        if(!UnitPoolOn||IsCavalry(def.kind)) return null;   // the horse's rider and clips are not pooled yet
        Stack<Entity> st;
        if(!unitPool.TryGetValue(UnitPoolKey(team,def,lvl),out st)||st.Count==0) return null;
        var e=st.Pop();
        if(e==null) return null;
        e.ResetForReuse(team,def.kind,def);
        bool clean = e.target==null && e.targetCache==null && e.battalionId==-1 && !e.hasAnchor
                     && !e.dead && e.releaseT==0f && !e.hasOrder && !e.attackOrder && !e.rallying
                     && e.bedAt==null && e.garrisonTower==null && !e.inHospital && !e.downed
                     && e.workBind==null && e.builderSite==null && !e.patrol;
        if(PoolReused==0){
            PoolFirstLine="[TKPOOL] first reuse kind="+def.kind+" clean="+clean+
                " target="+(e.target==null?"null":"SET")+" battalionId="+e.battalionId+
                " hasAnchor="+e.hasAnchor+" dead="+e.dead+" releaseT="+e.releaseT.ToString("F1")+
                " hasOrder="+e.hasOrder+" attackOrder="+e.attackOrder+" downed="+e.downed+
                " workBind="+(e.workBind==null?"null":"SET");
            Debug.Log(PoolFirstLine+(clean?"":" -> pool disabled, fresh spawns from here"));
        }
        if(!clean){ UnitPoolOn=false; PoolRejected++; return null; }
        PoolReused++;
        e.gameObject.SetActive(true);
        return e;
    }
    void UnitPoolReturn(Entity e)
    {
        if(!UnitPoolOn||IsCavalry(e.kind)||e.def==null){ Destroy(e.gameObject); return; }
        // An entity whose kind was retagged after it spawned is not the unit its def describes, so
        // it never enters the pool. SpawnDragon spawns a knight/firemage body and retags it to
        // "dragon"; SpawnHero does the same with "hero"; this method files an entity under its DEF
        // kind, so the dragon body went into the knight bucket and the next knight of that level
        // came out wearing it. Run 52853117588, unit sheet: team 0 kind=knight
        // model=Models/dr_v7/dragon-v7-blue_LOD0 size=7.39m transforms=139, team 1 kind=firemage
        // model=Models/dr_v7/dragon-v7-red_LOD0 size=7.18m transforms=139 - the dragon's own 139.
        // (main, 2026-12-31 02:26:10 EET: say where the size comes from, then fix it.)
        if(e.kind!=e.def.kind){ Destroy(e.gameObject); return; }
        string key=UnitPoolKey(e.team,e.def,e.spawnLevel);
        Stack<Entity> st;
        if(!unitPool.TryGetValue(key,out st)){ st=new Stack<Entity>(); unitPool[key]=st; }
        if(st.Count>=24){ Destroy(e.gameObject); return; }   // a cap, so a wiped army does not keep a second army in memory
        e.gameObject.SetActive(false);
        st.Push(e);
        PoolReturned++;
    }
    Entity SpawnUnitReused(Entity e,int team,UnitDef def,Vector3 pos,int lvl)
    {
        e.spawnLevel=lvl;
        e.civ=CivOf(team);
        ApplyUnitStats(e,team,def,lvl);
        // A reused entity comes back as the unit it is reused for, never as whatever it was last
        // retagged into. The model is re-asserted against this kind's own model name before the
        // entity is handed out, so no reuse can carry a model from its previous life (same defect,
        // same run and same source as the pool guard in UnitPoolReturn).
        string expected=Models.UnitModel(def.kind,CivOf(team));
        if(e.model==null||Models.SourceOf(e.model)!=Models.ResolvedPath(expected))
            SwapModel(e,expected,0.95f+0.04f*(lvl-1));
        pos.y=GroundHeightAt(pos.x,pos.z);
        e.transform.SetParent(world,false);
        e.transform.position=pos;
        e.transform.rotation=Quaternion.LookRotation(new Vector3(0,0,team==0?1f:-1f));
        e.groundY=pos.y; e.prevPos=pos; e.groundFrame=Time.frameCount;
        e.SetAnim(1);
        entities.Add(e);
        Burst(pos+Vector3.up*0.4f, team==0?UiFactory.Sky:UiFactory.Red, 10);
        return e;
    }

    // Everything about a soldier that a spawn decides: his numbers, his individual variance and
    // his collision radius. One place, so a fresh spawn and a reused one cannot drift apart.
    void ApplyUnitStats(Entity e,int team,UnitDef def,int lvl)
    {
        float mul=1f+0.12f*(lvl-1);
        if(team==1) mul*=0.92f+0.09f*cpuLevel; // easy at low trophies, hard later
        mul*=0.96f+(float)rng.NextDouble()*0.08f; // individual soldier variance
        e.hp=e.maxHp=def.hp*mul*(1f+0.12f*armorLvl[team]+0.08f*shieldLvl[team]);
        e.dmg=def.dmg*mul*(1f+0.12f*(def.ranged?bowLvl[team]:weaponLvl[team]));
        e.rate=def.rate; e.range=def.range; e.speed=def.speed; e.ranged=def.ranged;
        // armour is a damage reduction now, not only extra health: the dark kingdom's magic ignores
        // 60% of it (Kesho via main, 2026-12-31 07:42 EET). armorTier still adds health below and
        // now also thickens the plate, so a forge upgrade means something to a knight either way.
        e.dr=Mathf.Clamp01(def.dr+(IsTank(def.kind)?0.08f*armorTier[team]:0f));
        e.magic=def.magic; e.splashRadius=def.splashRadius;
        // Instinct 188622: fixed per soldier from spawn, never re-rolled
        e.speedVar=0.97f+(float)rng.NextDouble()*0.06f; // +-3% ground speed
        e.gaitRate=e.speedVar; // stride rhythm matches his own ground speed
        e.gaitOffset=(float)rng.NextDouble()*0.7f; // 0..0.7 of the cycle
        e.gaitPhase=e.gaitOffset*Mathf.PI*2f;
        e.pathJitter=new Vector2(((float)rng.NextDouble()-0.5f)*0.2f,0f); // +-0.1 m lateral only
        e.radius=IsCavalry(def.kind)?0.8f:(def.kind=="knight"||def.kind=="shadowknight")?0.62f:0.5f;
    }

    void AttachWeapon(GameObject model,string kind)
    {
        // show only this unit's embedded weapon (knight sword+shield, archer crossbow)
        Models.ConfigureWeapons(model,kind);
        if(kind!="swordsman") return;
        // Barbarian embeds axes only; attach the real 2H sword to the exact right hand slot
        Transform hand=null;
        foreach(var t in model.GetComponentsInChildren<Transform>(true)){
            if(t.name=="handslot.r") { hand=t; break; }
        }
        if(hand==null) foreach(var t in model.GetComponentsInChildren<Transform>(true)){
            if(t.name=="hand.r") { hand=t; break; }
        }
        if(hand==null) return;
        var w=Models.Spawn("sword_2handed",hand,Vector3.zero,0,1f);
        if(w!=null){
            w.transform.localPosition=Vector3.zero;
            w.transform.localRotation=Quaternion.identity;
            w.transform.localScale=Vector3.one;
        }
    }
    // Instinct 186658 (2026-12-25) memory leak, measured: materials
    // 6,354 -> 87,470 in 40.5 real seconds of the accelerated full-plan
    // match (+2,003/s, +231/frame) while entities, meshes, textures and
    // the GC heap stayed flat. This was the top allocator: r.materials
    // clones every material on the renderer, then new Material(mats[i])
    // cloned each clone again and orphaned the first set - two retained
    // Unity materials per renderer per spawn, and Unity objects are not
    // GC-collected, so a match leaked ~400 materials per soldier trained
    // and never gave them back. The tint is identical for every copy of
    // the same source material on the same team, so it is now shared
    // exactly like TintMagic's cache: one tinted material per source
    // material per team, assigned through sharedMaterials (no cloning).
    static System.Collections.Generic.Dictionary<string,Material> teamTintCache=
        new System.Collections.Generic.Dictionary<string,Material>();
    // Class legibility by VALUE, not hue (Kesho 2026-12-29). The field pass measured a soldier
    // at the battle-start camera as 16 px tall on a 576 px frame with the swordsman and the
    // archer silhouettes overlapping 73%, so the two classes read as one grey shape. Hue is
    // already spent on the team tint below, so the class is carried by lightness alone: the
    // swordsman is the baseline and each other class moves off it by a fixed value factor.
    // Kept inside 0.70..1.38 so a formation does not glow, and applied in HSV so the hue and
    // saturation of the authored material are untouched (scaling RGB directly would clip the
    // bright channels and wash the colour out instead of changing the value).
    static float ClassValueFactor(string kind)
    {
        switch(kind){
            case "archer":       return 1.20f;  // lighter than the swordsman
            case "knight":       return 0.78f;  // the heavy, darker
            case "shadowknight": return 0.70f;  // the heaviest, darkest
            case "firemage":     return 1.38f;  // the one clear step up: a caster reads bright
            case "magicarcher":  return 1.12f;
            default:             return 1.00f;  // swordsman and every other class: the baseline
        }
    }
    static Color ClassValue(string kind,Color c)
    {
        float f=ClassValueFactor(kind);
        if(Mathf.Abs(f-1f)<0.001f) return c;
        float h,s,v;
        Color.RGBToHSV(c,out h,out s,out v);
        return Color.HSVToRGB(h,s,Mathf.Clamp01(v*f));
    }
    // A material that carries a team or identity colour keeps its own colour (Kesho via main,
    // 2026-12-30 08:24 EET). The naming convention is fixed and shared with Echo and Muse:
    // Mat_Team*, *tabard*, *banner*, *cloth*. Everything else is neutral and still takes the 25%
    // team tint, and that tint is what makes one body read as two sides - so a neutral material
    // must never be exempted by accident. Every exempted material is named once in the log, so a
    // run shows what was left alone instead of leaving it to be discovered in a capture.
    static readonly HashSet<string> exemptLogged = new HashSet<string>();
    static string NormName(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return System.Text.RegularExpressions.Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");
    }
    static bool KeepsOwnColour(Material src)
    {
        string n = NormName(src.name);
        string t = src.mainTexture != null ? NormName(src.mainTexture.name) : "";
        bool named = n.Contains("team") || n.Contains("tabard") || n.Contains("banner") || n.Contains("cloth")
                  || t.Contains("tabard") || t.Contains("banner") || t.Contains("cloth");
        // Wizard effects v1 (approved via main, 2026-12-30 10:51 EET) are additive glow cards whose
        // colour IS the effect - a 25% team tint would wash the cast, the trail and the burst into
        // one colour. They are not units and no path tints them today; this keeps that true if one
        // ever does.
        if (n.Contains("wizard") || t.Contains("wizard")) named = true;
        if (named && exemptLogged.Add(src.name))
            Debug.Log("[TKTINT] material keeps its own colour: " + src.name);
        return named;
    }
    static Material TeamTintedShared(Material src,int team,string kind)
    {
        if (src != null && KeepsOwnColour(src)) return src;
        // one material per source material per team per class: the class factor makes two
        // classes that share a source material need different tints, so the class is in the key
        string key=src.GetEntityId()+"|"+team+"|"+(kind==null?"":kind);
        Material m;
        if(teamTintCache.TryGetValue(key,out m)&&m!=null) return m;
        m=new Material(src);
        Color c=ClassValue(kind,m.color);
        m.color = team==0 ? Color.Lerp(c,new Color(0.75f,0.85f,1f),0.25f)
                          : Color.Lerp(c,new Color(1f,0.72f,0.72f),0.25f);
        m.enableInstancing=true;
        teamTintCache[key]=m;
        return m;
    }
    // public static since 2026-12-29: the cavalry's rider parts are mounted on the horse by
    // CavalryHorse.cs and need the same team tint (and the same instancing) as the model
    public static void TintTeam(GameObject model,int team,string kind=null)
    {
        // subtle team tint on a shared material set so blue vs red reads instantly, plus the
        // per-class value band so the classes separate at the battle-start zoom
        foreach(var r in model.GetComponentsInChildren<Renderer>()){
            if(!(r is MeshRenderer)&&!(r is SkinnedMeshRenderer)) continue;
            var mats=r.sharedMaterials;
            bool changed=false;
            for(int i=0;i<mats.Length;i++){
                if(mats[i]==null) continue;
                mats[i]=TeamTintedShared(mats[i],team,kind);
                changed=true;
            }
            if(changed) r.sharedMaterials=mats;
        }
    }

    static bool IsCavalry(string k){ return k=="cavalry"||k=="darkcavalry"; }
    // Catapult v4 ships the BLUE team cloth and the Red pair beside it (measured: TeamBanner mean
    // RGB 53,69,129, TeamBannerRed 86,39,39), so the dark side takes the red sheets. BlueBanner's
    // rule does not match these names - they are "teambanner"/"teamcloth", not "bannerred"/
    // "teamred" - and it must not, because it would repaint the player's blue catapult. Matched on
    // the normalised texture name so the separators in a file name cannot break it.
    // Echo's dark spy (approved via main, 2026-12-30 09:51 EET) does not read unless two of its
    // materials are built here rather than imported: the head mesh is deleted and the hood holds a
    // recessed disc that must be UNLIT PURE BLACK (a lit or specular material turns it into a grey
    // egg), and the two ember eyes must emit (1.0, 0.045, 0.004) at strength 3.6, which is the
    // only thing that reads as a face at gameplay distance. Both are replaced after TintTeam, so
    // the team tint cannot touch them.
    static void DarkSpyMaterials(GameObject model)
    {
        if(model==null) return;
        var voidMat=new Material(Models.SafeMaterial("Unlit/Color"));
        voidMat.color=Color.black;
        var eyeMat=new Material(Models.SafeMaterial("Standard"));
        eyeMat.color=new Color(1f,0.045f,0.004f);
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor",new Color(1f,0.045f,0.004f)*3.6f);
        int vf=0, ee=0;
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                string n=NormName(m.name);
                if(n.Contains("voidface")){ mats[i]=voidMat; changed=true; vf++; }
                else if(n.Contains("embereyes")){ mats[i]=eyeMat; changed=true; ee++; }
            }
            if(changed) r.sharedMaterials=mats;
        }
        Debug.Log("[TKVSPY] dark spy materials: voidFace="+vf+" emberEyes="+ee);
    }
    static void RedSheetsForDark(GameObject model)
    {
        if(model==null) return;
        var banner=Resources.Load<Texture2D>("Models/cp_v4/textures/TeamBannerRed");
        var cloth=Resources.Load<Texture2D>("Models/cp_v4/textures/TeamClothRed");
        if(banner==null&&cloth==null){
            Debug.LogWarning("[TKCT] no red sheets for the dark catapult - it keeps the blue ones");
            return;
        }
        int swapped=0;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null||m.mainTexture==null) continue;
                string tn=System.Text.RegularExpressions.Regex.Replace(
                    m.mainTexture.name.ToLowerInvariant(),"[^a-z0-9]","");
                Texture2D to=null;
                if(tn=="teambanner") to=banner;
                else if(tn=="teamcloth") to=cloth;
                if(to==null) continue;
                var nm=new Material(m); nm.mainTexture=to; mats[i]=nm; changed=true; swapped++;
            }
            if(changed) r.sharedMaterials=mats;
        }
        Debug.Log("[TKCT] dark catapult red sheets swapped="+swapped);
    }    static bool IsTank(string k){ return k=="knight"||k=="shadowknight"||k=="hero"||k=="octo"; }
    // ---- target search: spatial hash + refresh interval (2026-12-29) ----
    // Before: every unit scanned the whole entity list every frame, and for every candidate it
    // scanned the whole list AGAIN to find the team's archertower. At 60 units that is up to 3,600
    // full-list passes a second. Now the answer comes from a 4 m grid (the 3x3 neighbourhood
    // spans 12 m, wider than the widest aggro of 8 m), the tower list is built once with the
    // grid, and an answer is reused for TargetRefresh seconds. A dead target is re-acquired at
    // once, never served from the cache.
    const float TgtCell=4f;
    const float TargetRefresh=0.25f;
    static int TgtW{ get{ return Mathf.CeilToInt((MapHalfX-3.5f)*2f/TgtCell)+1; } }
    static int TgtH{ get{ return Mathf.CeilToInt((MapHalfZ-3.5f)*2f/TgtCell)+1; } }
    List<Entity>[] tgtBuckets;
    readonly List<Entity>[] tgtArcherTower=new List<Entity>[10];
    int tgtFrame=-1;
    public static int TargetScans;   // proof counter: real scans, not units x frames
    int TgtIx(float x){ int i=Mathf.FloorToInt((x+(MapHalfX-3.5f))/TgtCell); return i<0?0:(i>=TgtW?TgtW-1:i); }
    int TgtIz(float z){ int i=Mathf.FloorToInt((z+(MapHalfZ-3.5f))/TgtCell); return i<0?0:(i>=TgtH?TgtH-1:i); }
    public int DeadRefsDropped; bool deadRefLogged;
    void EnsureTargetGrid()
    {
        if(tgtFrame==Time.frameCount) return;
        tgtFrame=Time.frameCount;
        if(tgtBuckets==null||tgtBuckets.Length!=TgtW*TgtH){
            tgtBuckets=new List<Entity>[TgtW*TgtH];
            for(int i=0;i<tgtBuckets.Length;i++) tgtBuckets[i]=new List<Entity>(4);
        }
        for(int i=0;i<tgtBuckets.Length;i++) tgtBuckets[i].Clear();
        for(int t=0;t<10;t++){ if(tgtArcherTower[t]==null) tgtArcherTower[t]=new List<Entity>(2); else tgtArcherTower[t].Clear(); }
        // 2026-12-29 (run 1370741): an entity whose GameObject was destroyed but which was still
        // in the list made e.Pos throw a NullReferenceException in Update on EVERY frame, so the
        // rest of the battle loop never ran and both proof passes sat to their 20-minute caps (the
        // walk never reached its Quit). One stale reference is dropped here, once, instead.
        for(int i=entities.Count-1;i>=0;i--){
            var e=entities[i];
            if(e==null){ entities.RemoveAt(i); continue; }
            if(!e.Alive) continue;
            Vector3 p;
            try{ p=e.Pos; }catch(System.Exception){ entities.RemoveAt(i); DeadRefsDropped++; continue; }
            tgtBuckets[TgtIz(p.z)*TgtW+TgtIx(p.x)].Add(e);
            if(e.team>=0&&e.team<10&&e.kind=="archertower") tgtArcherTower[e.team].Add(e);
        }
        if(DeadRefsDropped>0&&!deadRefLogged){
            deadRefLogged=true;
            Debug.Log("[TKREF] dropped " + DeadRefsDropped + " destroyed entities from the target grid (was an exception every frame)");
        }
    }
    Entity AcquireTarget(Entity e)
    {
        if(e.lastAttacker!=null&&e.lastAttacker.Alive&&Time.time<e.provokedUntil&&
           e.lastAttacker.isUnit&&Vector3.Distance(e.Pos,e.lastAttacker.Pos)<13f)
            return e.lastAttacker; // shot at: answer the shooter (v2.6)
        // a live answer from the last quarter second is reused; a dead one never is
        if(Time.time-e.targetCacheAt<TargetRefresh&&(e.targetCache==null||e.targetCache.Alive))
            return e.targetCache;
        EnsureTargetGrid();
        TargetScans++;
        Entity best=null; float bestD=1e9f;
        // v2.6 Adam: enemy shot his soldiers and they passed by with no reaction.
        // Defensive zone is at least 7 (leashed to the anchor, no auto-march).
        float aggro = Mathf.Max(e.range+2.4f,7f);
        int ax=TgtIx(e.Pos.x), az=TgtIz(e.Pos.z);
        var archertower = (e.team>=0&&e.team<10)?tgtArcherTower[e.team]:null;
        for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++){
            int gx=ax+dx, gz=az+dz;
            if(gx<0||gz<0||gx>=TgtW||gz>=TgtH) continue;
            foreach(var o in tgtBuckets[gz*TgtW+gx]){
                if(o.team==e.team||!o.Alive) continue;
                float d=SurfaceDistance(o.Pos,e); // range from the wall surface, not castle centre
                if(o.kind=="deer"||o.kind=="goldendeer"||o.kind=="hunter"||o.kind=="fisherman"||o.kind=="cook"||o.kind=="medic"||o.inHospital) continue; // workers are not defensive targets (v2.6 wider zone must not chase them)
                if(o.downed && d>4f) continue; // only finish downed enemies up close
                if(!e.ranged && (o.kind=="ship"||o.kind=="dragon")) continue; // melee never chases into water/air
                if(!o.isUnit || d>=aggro) continue;
                // think like a soldier: score = distance adjusted by counter matchup,
                // focus fire on wounded, and rush enemies attacking our own towers
                float score=d;
                if(IsCavalry(e.kind) && o.ranged) score-=4.5f;                    // cavalry hunts archers/mages
                if(IsTank(e.kind) && IsCavalry(o.kind)) score-=3.5f;              // tanks intercept cavalry
                if(e.kind=="swordsman" && o.ranged) score-=2.5f;                  // swarm rushes fragile
                if(e.ranged && IsTank(o.kind)) score+=2.0f;                       // archers prefer softer targets
                if(e.ranged && IsCavalry(o.kind)) score-=1.5f;                    // shoot charging cavalry first
                score -= (1f-o.hp/Mathf.Max(1f,o.maxHp))*3.0f;                    // focus fire: finish wounded
                if(archertower!=null)
                    foreach(var tw in archertower)                                   // defend our towers
                        if(tw.Alive && Vector3.Distance(o.Pos,tw.Pos)<9f){ score-=5f; break; }
                if(score<bestD){ best=o; bestD=score; }
            }
        }
        if(best==null){
            // v2.5 Adam: NO auto-march. A building is only a defensive target
            // if it is already inside weapon range (attacking one across the
            // map needs an explicit player/AI attack order).
            for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++){
                int gx=ax+dx, gz=az+dz;
                if(gx<0||gz<0||gx>=TgtW||gz>=TgtH) continue;
                foreach(var o in tgtBuckets[gz*TgtW+gx]){
                    if(o.team==e.team||!o.Alive||o.isUnit) continue;
                    if(o.kind=="centralcastle") continue; // 188284(c): neutral objective, captured by presence; explicit attack order only
                    if(o.kind=="king" && KingShielded(o)) continue;
                    float d=SurfaceDistance(e.Pos,o);
                    if(d<=e.range+0.6f && d<bestD){ best=o; bestD=d; }
                }
            }
        }
        e.targetCache=best; e.targetCacheAt=Time.time;
        return best;
    }

    // Instinct 186626 damage audit: ONE place computes what a unit's hit
    // is worth against a target - the wall table, the generic building
    // bonuses and the unit counters. The attack-order branch had all of
    // it; the hold-position branch had only the wall line (added in the
    // wall round) and dealt raw e.dmg for everything else, so a holding
    // swordsman hit an archer for x1 instead of x2 and a holding catapult
    // hit a building for x1 instead of x2.2 (measured 2026-12-25: hold
    // swordsman dmg 98.005 dropped an archer by 98.008, table says
    // 196.011). Both branches now call this; there is no second copy to
    // drift.
    float AttackDamage(Entity e,Entity t){
        float dmg=e.dmg;
        // damage reduction, and the one rule that makes the dark kingdom magic: its damage keeps part
        // of the target's armour out of the sum. The share was 60% and Kesho cut it to 40%: at 60% the
        // dark kingdom beat the light one in every open-field fight, which is not a balance
        // (Kesho via main, 2026-12-31 07:51 EET).
        if(t.isUnit && t.dr>0f) dmg*=1f-(e.magic?t.dr*0.6f:t.dr);
        // v3.9.9 (Adam): a wall is not a building for damage purposes. Its own table
        // replaces the generic building bonuses below, so a soldier chips stone and a
        // catapult breaks it. Gate segments go through the same line when they exist.
        bool wallTarget=!t.isUnit&&t.kind=="wall";
        if(wallTarget) dmg*=WallDamageMultiplier(e.kind);
        if(!t.isUnit&&!wallTarget&&e.kind=="swordsman") dmg*=1.55f;      // swarm DPS vs buildings
        if(!t.isUnit&&!wallTarget&&(e.kind=="knight"||e.kind=="shadowknight")) dmg*=1.30f; // tank vs towers
        if(t.isUnit&&(e.kind=="archer"||e.kind=="magicarcher")) dmg*=1.20f;   // snipers vs units
        if(t.isUnit&&e.kind=="swordsman"&&(t.kind=="archer"||t.kind=="magicarcher"||t.kind=="firemage")) dmg*=2.00f; // rush the fragile
        if(t.isUnit&&(e.kind=="cavalry"||e.kind=="darkcavalry")&&(t.ranged)) dmg*=1.6f; // cavalry tramples ranged
        if(t.isUnit&&(e.kind=="knight"||e.kind=="shadowknight")&&(t.kind=="cavalry"||t.kind=="darkcavalry")) dmg*=1.45f; // armored dwarf stops cavalry
        if(!t.isUnit&&!wallTarget&&(e.kind=="catapult"||e.kind=="darkcatapult")) dmg*=2.2f; // siege vs buildings
        return dmg;
    }
    // Proof hook for the faction pass (Kesho via main, 2026-12-31 07:42 EET). One call into the same
    // AttackDamage the real attack path uses, on two temporary bodies carrying the real UnitDef
    // numbers, so the run log shows the number the game would deal instead of a formula re-derived
    // in the test. The bodies are destroyed straight after and never join the match.
    public float ProofHit(string attacker,string defender,bool wall)
    {
        var a=UnitDef.Get(attacker); var d=UnitDef.Get(defender);
        if(a==null) return -1f;
        var go=new GameObject("proof-hit");
        var ea=go.AddComponent<Entity>();
        var eb=go.AddComponent<Entity>();
        ea.kind=attacker; ea.dmg=a.dmg; ea.magic=a.magic; ea.isUnit=true;
        if(wall){ eb.kind="wall"; eb.isUnit=false; }
        else if(d!=null){ eb.kind=defender; eb.dr=d.dr; eb.ranged=d.ranged; eb.isUnit=true; }
        else { Destroy(go); return -1f; }
        float v=AttackDamage(ea,eb);
        Destroy(go);
        return v;
    }
    void UpdateUnits(float dt)
    {
        EnsureTargetGrid(); // one grid per frame, shared by the target search and the engaged count
        foreach(var e in SnapshotEntities()){
            if(!e.isUnit||e.kind=="hunter"||e.kind=="deer"||e.kind=="ship"||e.kind=="spy"||e.kind=="medic"||e.downed||e.inHospital||e.garrisonTower!=null) continue; // ships sail in UpdatePhases
            if(IsFrozen(e)&&!e.dead) continue; // Instinct 188278#5: eliminated owner's units freeze in place
            if(e.dead){
                e.deathT+=dt; ClampToLand(e);
                // Adam: a dead unit used to switch off mid-stride with no death motion.
                // A model with no Animator falls where it stands; a clip-driven one keeps its clip.
                if(e.anim==null&&e.model!=null){
                    float df=Mathf.Clamp01(e.deathT/0.45f), ds=df*df;
                    // a horse drops onto its side, a soldier falls forward. The pack ships no
                    // death clip, so this timed fall is the death for the Arabian (Kesho)
                    bool horse=IsCavalry(e.kind);
                    Vector3 to=horse?new Vector3(0f,0f,88f):new Vector3(78f,0f,0f);
                    e.model.transform.localRotation=Quaternion.Slerp(e.model.transform.localRotation,Quaternion.Euler(to),ds);
                    var lp=e.model.transform.localPosition; lp.y=-0.12f*ds; e.model.transform.localPosition=lp;
                }
                if(e.deathT>1.4f && e.gameObject.activeSelf) e.gameObject.SetActive(false);
                continue;
            }
            if(!e.Alive) continue;
            e.attackCd-=dt;
            // RTS orders: move / attack-move / patrol / hold
            if(e.holdPosition&&!e.attackOrder){
                // v2.5 Adam: stand ready. Fight ONLY an enemy who enters
                // defensive range, chase at most a short leash from the
                // anchor, then walk back to formation. Never auto-march.
                if(!e.hasAnchor){ e.anchorPos=e.Pos; e.hasAnchor=true; }
                if(e.target==null||!e.target.Alive||
                   SurfaceDistance(e.Pos,e.target)>Mathf.Max(e.range+5.9f,9.5f))
                    e.target=AcquireTarget(e); // provoked reply is bounded: AcquireTarget only returns the shooter within 13
                var ht=e.target;
                if(ht!=null&&SurfaceDistance(e.Pos,ht)<=e.range){
                    FaceToward(e,ht.isUnit?ht.Pos:ClosestPointOnBuilding(e.Pos,ht),dt); e.SetAnim(2); e.vel=Vector3.zero;
                    if(e.attackCd<=0){ e.attackCd=e.rate;
                        // same table as attack orders (AttackDamage): wall
                        // multiplier, building bonuses and unit counters
                        pendingHits.Add(new PendingHit{t=e.rate*0.45f,from=e,target=ht,dmg=AttackDamage(e,ht),ranged=e.ranged}); }
                } else if(ht!=null&&ht.isUnit&&(Vector3.Distance(ht.Pos,e.anchorPos)<9f||(ht==e.lastAttacker&&Time.time<e.provokedUntil&&Vector3.Distance(e.Pos,ht.Pos)<13f))){
                    MoveToward(e,ht.Pos,dt); // short defensive step, leashed
                } else {
                    e.target=null;
                    if(Vector3.Distance(e.Pos,e.anchorPos)>0.6f) MoveToward(e,e.anchorPos,dt,1.7f); // hurry back to formation
                    else { e.SetAnim(0); e.vel=Vector3.zero; }
                }
                continue;
            }
            if(e.kind=="dragon"){ // v2.3 smooth wing flap, phase-advanced by dt
                // (was Time.time*7 + y set here AND in ClampToLand/MoveToward
                // fighting each other every frame = bobbing glitch)
                e.gaitPhase+=dt*(4.6f+e.vel.magnitude*0.9f);
                // wing wash: a thin trail off the wings while it moves, a few particles every
                // fifth of a second, no texture (Kesho, 2026-12-29)
                e.dustT-=dt;
                if(e.dustT<=0f&&e.vel.magnitude>0.4f){
                    e.dustT=0.2f;
                    Burst(e.Pos+Vector3.up*4.6f-Vector3.forward*0.8f,
                          new Color(0.86f,0.88f,0.92f,0.55f),3,true);
                }
                float flap=Mathf.Sin(e.gaitPhase)*34f;
                foreach(var wt in e.GetComponentsInChildren<Transform>()){
                    if(wt.name.Contains("WingL")) wt.localRotation=Quaternion.Euler(0,0,flap);
                    else if(wt.name.Contains("WingR")) wt.localRotation=Quaternion.Euler(0,0,-flap);
                }
            }
            if(e.hasOrder){
                // Follow the battalion path when there is one: each member aims at the
                // current waypoint plus its own formation offset, so the shape of the
                // battalion is preserved and no unit converges on one point.
                var pb=BattalionOf(e);
                bool atFinalWp=true;
                // Instinct 186626: InvalidatePaths (any building placed,
                // completed or destroyed, anywhere) nulls every battalion
                // path. Members then kept the last intermediate offset
                // point as their orderPos and completed the whole order
                // on reaching it - measured: sideways battalion stopped
                // at the bridge lane 13 game s in, cross-river battalion
                // stopped at the north ramp foot. A battalion with a
                // destination and no path re-queries from its centroid,
                // which also reroutes it around the new building.
                if(pb!=null&&pb.hasDest&&(pb.path==null||pb.path.Count==0)){
                    pb.path=FindBattalionPath(BattalionCentroid(pb),pb.dest,pb.team); pb.pathIx=0;
                }
                if(pb!=null&&pb.path!=null&&pb.path.Count>0&&pb.hasDest){
                    int last=pb.path.Count-1;
                    if(pb.pathIx<last&&Vector3.Distance(e.Pos,pb.path[pb.pathIx])<2.0f) pb.pathIx++;
                    Vector3 slot=SlotWorld(pb,pb.dest,e.slot);
                    Vector3 offset=slot-pb.dest; offset.y=0f;
                    Vector3 wp=pb.path[Mathf.Min(pb.pathIx,last)];
                    e.orderPos=wp+offset;
                    // Instinct 188457: small per-soldier path offset in
                    // formation space, so the battalion stops tracing one
                    // exact line. Corridor guards below still clamp the
                    // bridge lane after this.
                    Vector3 bf=pb.facing.sqrMagnitude<0.01f?new Vector3(0,0,pb.team==0?1:-1):pb.facing.normalized;
                    Vector3 br=new Vector3(bf.z,0,-bf.x);
                    e.orderPos+=br*e.pathJitter.x+bf*e.pathJitter.y;
                    // Instinct 186626: the formation offset is applied
                    // blindly around the waypoint, so a waypoint south of
                    // the bridge lane (z=-16) put the northern slots'
                    // targets at z=-13.3 - inside the raised lane - and
                    // those members walked into the rail and froze
                    // (measured: 982 member-frames in the lane, centroid
                    // stalled 31 game s, 0/7 arrived). A slot target may
                    // not sit inside the raised lane, and while the member
                    // or the waypoint is in the lane corridor on one side,
                    // the target stays at ramp-foot depth on that side:
                    // the formation compresses past the bridge instead of
                    // spearing into it, then reforms beyond it.
                    float bx=Mathf.Abs(e.Pos.x+BridgeX)<Mathf.Abs(e.Pos.x-BridgeX)?-BridgeX:BridgeX;
                    if(!IsTenBase&&Mathf.Abs(e.orderPos.x-bx)<=2.7f&&Mathf.Abs(e.orderPos.z)>RiverHalf
                       &&BridgeDeckY(e.orderPos.x,e.orderPos.z)>0.4f)
                        e.orderPos.z=Mathf.Sign(wp.z!=0f?wp.z:e.orderPos.z)*16.4f;
                    bool wpCorridor=!IsTenBase&&Mathf.Abs(wp.x-bx)<6.5f&&Mathf.Abs(wp.z)>RiverHalf&&Mathf.Abs(wp.z)<20f;
                    if(wpCorridor){
                        if(wp.z<0f) e.orderPos.z=Mathf.Min(e.orderPos.z,wp.z);
                        else e.orderPos.z=Mathf.Max(e.orderPos.z,wp.z);
                    }
                    bool memberCorridor=!IsTenBase&&Mathf.Abs(e.Pos.x-bx)<4.5f
                        &&Mathf.Abs(e.Pos.z)>RiverHalf&&Mathf.Abs(e.Pos.z)<20f;
                    if(memberCorridor&&Mathf.Sign(e.orderPos.z)==Mathf.Sign(e.Pos.z)
                       &&Mathf.Abs(e.orderPos.z)<16.4f)
                        e.orderPos.z=Mathf.Sign(e.Pos.z)*16.4f;
                    // Instinct 188622#3: elastic slot follow instead of a
                    // rigid offset - the aim point eases toward the slot
                    // (frame-rate independent), so the soldier settles
                    // into place instead of tracing the slot exactly.
                    // Snap on first use / a far jump (new order, teleport).
                    e.slotTarget=e.orderPos;
                    if(!e.hasSlotPos||Vector3.Distance(e.slotPos,e.orderPos)>6f){ e.slotPos=e.orderPos; e.hasSlotPos=true; }
                    else e.slotPos=Vector3.Lerp(e.slotPos,e.orderPos,1f-Mathf.Exp(-dt*3.5f));
                    e.orderPos=e.slotPos;
                    atFinalWp=pb.pathIx>=last;
                    if(pb.pathIx<last&&Vector3.Distance(e.Pos,e.orderPos)<0.8f) pb.pathIx++;
                }
                // Instinct 188622#3: 0.15 m arrival tolerance at the final
                // battalion slot (elastic follow settles him there);
                // intermediate waypoints / patrol keep the old 0.55 m.
                bool finalSlot=atFinalWp&&BattalionOf(e)!=null&&!e.patrol;
                float arriveTol=finalSlot?0.15f:0.55f;
                Vector3 arrivePt=finalSlot?e.slotTarget:e.orderPos; // tolerance vs the true slot, not the elastic point
                if(Vector3.Distance(e.Pos,arrivePt)<arriveTol){
                    if(e.patrol){ var tmp=e.orderPos; e.orderPos=e.patrolPos; e.patrolPos=tmp; }
                    // Instinct 186626: reaching an INTERMEDIATE waypoint's
                    // offset point used to complete the whole order - the
                    // member held there forever while the battalion walked
                    // on (portal paths have 4 waypoints; measured cross-
                    // river 0/7 arrived, one member left at the north
                    // foot). Only the final waypoint completes the order;
                    // at an intermediate one the member waits for the
                    // shared path index to advance.
                    else if(!atFinalWp){ e.vel=Vector3.zero; e.SetAnim(0); }
                    else { e.hasOrder=false; e.vel=Vector3.zero; e.rallying=false; e.hasSlotPos=false;
                        e.holdPosition=true; e.anchorPos=e.orderPos; e.hasAnchor=true; e.target=null; }
                } else {
                    // attack-move: engage enemies met on the way (v2.6 Adam:
                    // they passed right by an enemy shooting them — the old
                    // check only engaged inside weapon range, so a unit
                    // walked past a shooter 4-6 away doing nothing)
                    var near=e.rallying?null:AcquireTarget(e);
                    if(near!=null&&near.isUnit){
                        e.target=near;
                        if(Vector3.Distance(e.Pos,near.Pos)-near.radius>e.range){
                            MoveToward(e,near.Pos,dt); continue; } // close in, then fight below
                    } else { MoveToward(e,e.orderPos,dt); continue; }
                }
            }
            if(!e.attackOrder&&!e.hasOrder){
                // no order at all: stand and defend this spot (Adam)
                e.holdPosition=true; if(!e.hasAnchor){ e.anchorPos=e.Pos; e.hasAnchor=true; }
                e.SetAnim(0); continue;
            }
            if(e.attackOrder){
                // enemy who steps into weapon range on the way is fought first
                var nearFoe=AcquireTarget(e);
                if(nearFoe!=null&&nearFoe.isUnit&&
                   Vector3.Distance(e.Pos,nearFoe.Pos)-nearFoe.radius<=e.range+0.4f)
                    e.target=nearFoe;
                else if(e.target==null||!e.target.Alive){
                    // foe met on the way is dead: back to the objective.
                    // Battalion order first, then the unit's own objective
                    // (lone units have no battalion to restore from).
                    var bat=BattalionOf(e);
                    if(bat!=null&&bat.attackTarget!=null&&bat.attackTarget.Alive) e.target=bat.attackTarget;
                    else if(e.attackObjective!=null&&e.attackObjective.Alive) e.target=e.attackObjective;
                }
                if(e.target==null||!e.target.Alive){
                    var bat2=BattalionOf(e);
                    if(bat2!=null&&bat2.attackTarget!=null&&bat2.attackTarget.Alive) e.target=bat2.attackTarget;
                    else if(e.attackObjective!=null&&e.attackObjective.Alive) e.target=e.attackObjective;
                    else { e.attackOrder=false; e.attackObjective=null; e.holdPosition=true;
                           e.anchorPos=e.Pos; e.hasAnchor=true; e.SetAnim(0); continue; }
                }
            }
            var t=e.target;
            if(t==null){ e.SetAnim(0); continue; }
            // wounded soldiers retreat toward their castle to recover, then return
            if(e.isUnit && e.hp<e.maxHp*0.22f && !IsTank(e.kind) && e.kind!="dragon" &&
               Time.time-e.lastHurtT<4f){
                var home=FindBuilding(e.team,"king");
                if(home!=null && SurfaceDistance(e.Pos,home)>2f){
                    e.attackOrder=false; e.target=null; e.hasOrder=true;
                    e.orderPos=BuildingGatePos(home,1.8f,e.lane*3f);
                    MoveToward(e,e.orderPos,dt); continue;
                }
            }
            if(e.hp<e.maxHp && e.Pos.z*(e.team==0?-1f:1f)>18f && Time.time-e.lastHurtT>5f)
                e.hp=Mathf.Min(e.maxHp,e.hp+dt*e.maxHp*0.03f); // recover near home base
            // archers/mages kite: keep distance from melee closing in
            if(e.ranged && t.isUnit && !t.ranged){
                float td=Vector3.Distance(e.Pos,t.Pos);
                if(td<3.2f){
                    Vector3 away=e.Pos+(e.Pos-t.Pos).normalized*4f;
                    away.x=Mathf.Clamp(away.x,-28f,28f);
                    if(!IsTenBase&&Mathf.Abs(away.z)<RiverHalf+0.5f) away.z=(e.team==0?-1f:1f)*(RiverHalf+1.2f);
                    MoveToward(e,away,dt); continue;
                }
            }
            float dist=SurfaceDistance(e.Pos,t);
            Vector3 dest=t.isUnit?t.Pos:ClosestPointOnBuilding(e.Pos,t);
            // bridge routing
            bool eSide=e.Pos.z>RiverHalf, tSide=t.Pos.z>RiverHalf;
            bool eSideS=e.Pos.z<-RiverHalf, tSideS=t.Pos.z<-RiverHalf;
            if(!IsTenBase&&((eSide&&tSideS)||(eSideS&&tSide))){ // no bridge routing without a river
                float bx=e.lane!=0 ? e.lane*BridgeX
                    : (Mathf.Abs(e.Pos.x+BridgeX)<Mathf.Abs(e.Pos.x-BridgeX)?-BridgeX:BridgeX);
                // v2.3: route via ramp feet (RouteDest), never bridge centre
                dest=new Vector3(bx,0,Mathf.Sign(t.Pos.z)*20f);
                dist=Vector3.Distance(e.Pos,dest);
                if(dist<1.2f) dest=t.Pos;
                else { MoveToward(e,t.Pos,dt); continue; }
            }
            if(dist<=e.range){
                FaceToward(e,dest,dt);
                e.SetAnim(2);
                if(e.attackCd<=0){
                    e.attackCd=e.rate;
                    if(e.uanim!=null) e.uanim.SetCycleRate(e.rate); // clip length / rate: the swing ends with the cycle
                    // land the hit at the clip's swing/shoot moment (~45% into the cycle)
                    pendingHits.Add(new PendingHit{t=e.rate*0.45f, from=e, target=t, dmg=AttackDamage(e,t), ranged=e.ranged});
                }
            } else {
                Vector3 wasAt=e.Pos;
                MoveToward(e,dest,dt);
                // Kesho via main, 2026-12-31 10:32 EET: "the wall should enclose the city and close it,
                // so that no enemy gets in unless it breaks the wall or the gate." The grid already
                // stops him; what was missing is that his ordered target stayed the king behind the
                // wall, so he stood at the stone for the rest of the match. A unit whose ordered move
                // has been blocked for 0.6 s, with an enemy building inside its own reach, attacks that
                // building instead. The wall table decides the damage (AttackDamage -> WallDamage-
                // Multiplier), so a soldier chips stone and a catapult breaks it. No balance number
                // changes here: the wall's hit points and every multiplier stay as they are.
                if(!t.isUnit && Vector3.Distance(wasAt,e.Pos)<0.02f){
                    e.blockedT+=dt;
                    if(e.blockedT>0.6f){
                        // Kesho via main, 2026-12-31 10:35 EET: "a unit fights enemy units it meets first
                        // and never abandons a fight to hit a wall." The stone is only taken when the
                        // ordered target is a building (t.isUnit false, above), the move is blocked, AND
                        // no enemy unit is engaging - AcquireTarget here is the same scan the fight
                        // branch uses, and if it returns a unit the unit keeps that fight. An order at
                        // an enemy battalion therefore never touches a wall.
                        var engager=AcquireTarget(e);
                        bool unitEngaging=engager!=null&&engager.isUnit;
                        Entity blocker=null;
                        if(!unitEngaging){
                            float reach=e.range+0.6f;
                            foreach(var o in entities){
                                if(o==null||o==t||o==e||o.team==e.team||o.isUnit||!o.Alive) continue;
                                if(o.kind=="centralcastle") continue;              // neutral objective, order only
                                if(o.kind=="king" && KingShielded(o)) continue;
                                float od=SurfaceDistance(e.Pos,o);
                                if(od<reach){ reach=od; blocker=o; }
                            }
                        }
                        if(blocker!=null){
                            Debug.Log("[TKWALLATK] "+e.kind+" team="+e.team+" blocked at "+e.Pos.x.ToString("F1")+","+e.Pos.z.ToString("F1")+
                                      " target="+t.kind+" -> attacking "+blocker.kind+" at "+blocker.Pos.x.ToString("F1")+","+blocker.Pos.z.ToString("F1")+
                                      " engager=none");
                            e.target=blocker; e.attackObjective=blocker;
                            var bbat=BattalionOf(e);
                            if(bbat!=null && bbat.attackTarget==t){ bbat.attackTarget=blocker; bbat.path=null; }
                        }
                        e.blockedT=0f;
                    }
                } else e.blockedT=0f;
            }
        }
        foreach(var e in entities) if(e.isUnit&&e.Alive) AnimateFluid(e,dt);
        // separation, v2.7: spatial hash instead of every pair in the list
        SeparationPass();
    }

    // ---- separation, spatial hash (v2.7) ----
    // Before: every pair in the entity list, O(n^2), with ClampToLand called on
    // each overlapping pair and ClampToLand itself scanning every building and
    // every obstacle. At 200 units that was 19,900 pair tests per frame.
    // Now: units are bucketed into 2 m cells and each unit only looks at its
    // 3x3 neighbourhood, about 10 candidates each, so roughly 2,000 pair tests.
    const float SepCell=2f;
    // derived from the map, never a second copy of its size: the old 44.5/56.5 box
    // was the pre-120x180 map and left a third of the island unreachable.
    static int SepW{ get{ return Mathf.CeilToInt((MapHalfX-3.5f)*2f/SepCell)+1; } }
    static int SepH{ get{ return Mathf.CeilToInt((MapHalfZ-3.5f)*2f/SepCell)+1; } }
    List<Entity>[] sepBuckets;
    int SepIx(float x){ int i=Mathf.FloorToInt((x+(MapHalfX-3.5f))/SepCell); return i<0?0:(i>=SepW?SepW-1:i); }
    int SepIz(float z){ int i=Mathf.FloorToInt((z+(MapHalfZ-3.5f))/SepCell); return i<0?0:(i>=SepH?SepH-1:i); }
    static bool SepOn(Entity e){
        return e.isUnit&&e.Alive&&e.kind!="ship"&&!e.downed&&!e.inHospital&&e.garrisonTower==null;
    }
    void SeparationPass()
    {
        if(sepBuckets==null||sepBuckets.Length!=SepW*SepH){
            sepBuckets=new List<Entity>[SepW*SepH];
            for(int i=0;i<sepBuckets.Length;i++) sepBuckets[i]=new List<Entity>(4);
        }
        for(int i=0;i<sepBuckets.Length;i++) sepBuckets[i].Clear();
        foreach(var e in entities){
            if(!SepOn(e)) continue;
            sepBuckets[SepIz(e.Pos.z)*SepW+SepIx(e.Pos.x)].Add(e);
        }
        foreach(var a in entities){
            if(!SepOn(a)) continue;
            int ax=SepIx(a.Pos.x), az=SepIz(a.Pos.z);
            for(int dx=-1;dx<=1;dx++)
                for(int dz=-1;dz<=1;dz++){
                    int ix=ax+dx, iz=az+dz;
                    if(ix<0||iz<0||ix>=SepW||iz>=SepH) continue;
                    var bucket=sepBuckets[iz*SepW+ix];
                    for(int k=0;k<bucket.Count;k++){
                        var b=bucket[k];
                        if(b==a) continue;
                        // each pair once: the lower reference id does the work
                        if(b.GetHashCode()<a.GetHashCode()) continue;
                        Vector3 d=b.Pos-a.Pos; d.y=0;
                        float m=d.magnitude;
                        float want=(a.radius+b.radius)*((IsCavalry(a.kind)&&IsCavalry(b.kind))?0.95f:0.85f);
                        if(m<=0.001f||m>=want) continue;
                        float pa=IsCavalry(a.kind)?0.10f:0.30f, pb=IsCavalry(b.kind)?0.10f:0.30f;
                        a.transform.position-=d.normalized*(want-m)*pa;
                        b.transform.position+=d.normalized*(want-m)*pb;
                        a.needsClamp=true; b.needsClamp=true; // clamped once each, after the pass
                    }
                }
        }
        // v2.7: ClampToLand scans every building and every obstacle, so it used
        // to run twice per overlapping pair. Now each unit that moved is clamped
        // exactly once after the whole pass: 200 calls instead of about 1,200.
        foreach(var e in entities){
            if(!e.needsClamp) continue;
            e.needsClamp=false;
            ClampToLand(e);
        }
    }
    void UpdatePendingHits(float dt)
    {
        for(int i=pendingHits.Count-1;i>=0;i--){
            var h=pendingHits[i];
            h.t-=dt;
            if(h.t>0) continue;
            pendingHits.RemoveAt(i);
            if(h.from==null || !h.from.Alive || h.target==null || !h.target.Alive) continue;
            if(h.ranged) FireProjectile(h.from,h.target,h.dmg);
            else{
                Damage(h.target,h.dmg,h.from.team,h.from.kind,h.from);
                // The impact pack is spawned from a projectile's onHit, and a sword never makes a
                // projectile - which is why five of the six kinds failed their proof while the
                // archer passed (run 52844285331). Same spawn, same origin and same condition as
                // the ranged path at line 5894, so there is still one system and one place it is
                // decided.
                if(UnitImpactFx.Has(h.from.kind))
                    UnitImpactFx.Spawn(h.from.kind,h.target.Pos+Vector3.up*(h.target.isUnit?1.0f:1.6f),
                        Quaternion.LookRotation((h.target.Pos-h.from.Pos).sqrMagnitude>0.01f?(h.target.Pos-h.from.Pos):Vector3.forward),null);
            }
            PlayHitSound(h.from,h.target,h.ranged);
        }
    }

    // ---- fluid animation layer: procedural bob/lean/sway/lunge on a wrapper
    // transform so clips blend organically instead of robotic snapping ----
    // v3.9 Muse/Adam: a soldier's skin was left stretched - a thin sheet running off the man,
    // along his row, and it moved with the world and hid behind buildings, so it was geometry
    // and not a screen effect. A skinned mesh follows TRANSFORMS, not the object that owns them,
    // so the one thing a re-parent can break is a bone that is no longer part of the model it
    // belongs to: those vertices stay where the model used to be while the rest walk away, and
    // the triangles between them are the streak. Two changes, both at the wrap:
    //  1. the move is local only. The wrapper is identity under the entity, so keeping the
    //     model's own local position/rotation/scale is the same result as a world-stays move,
    //     without a matrix decomposition writing a scale into a rigged root;
    //  2. every skinned renderer under the model is re-bound to its own instance before
    //     anything animates it. A slot that cannot be found falls back to the model root, never
    //     to a transform that is no longer under it.
    public void WrapFluid(Entity e){
        if(e.model==null||e.fluid!=null) return;
        var w=new GameObject("Fluid"); w.transform.SetParent(e.transform,false);
        var lp=e.model.transform.localPosition;
        var lr=e.model.transform.localRotation;
        var ls=e.model.transform.localScale;
        e.model.transform.SetParent(w.transform,false);
        e.model.transform.localPosition=lp;
        e.model.transform.localRotation=lr;
        e.model.transform.localScale=ls;
        RebindSkins(e.model);
        e.fluid=w.transform; e.model=w;
    }

    // Re-point every SkinnedMeshRenderer at the bones of its own model instance, matched by
    // name. Bones that are already inside the model are left exactly as they are, so a rig that
    // was healthy before the wrap is untouched and costs one walk of the hierarchy.
    // v3.9 Muse: an unmatched bone is not evidence that it should point at the model root. A bone
    // bound to the root drags every vertex weighted to it to one single point, and that is the
    // spray of thin geometry at the horse's rear. Under both readings - a bone that belongs to
    // the model's own rig and should not be rebound, or a bone that needs a different matching
    // key - the root is the wrong place, so an unmatched bone is now left exactly as the model
    // shipped it and named in one warning instead.
    //
    // A destroyed bone reads as null in Unity, so a null entry is counted and named as null and
    // left alone rather than bound anywhere. That count is also how we learn whether the previous
    // instance's bones were still alive when the model was swapped.
    static readonly System.Collections.Generic.HashSet<string> bindWarned=new System.Collections.Generic.HashSet<string>();
    static void RebindSkins(GameObject root){
        if(root==null) return;
        var all=root.GetComponentsInChildren<Transform>(true);
        if(all.Length==0) return;
        var byName=new System.Collections.Generic.Dictionary<string,Transform>(all.Length);
        foreach(var t in all) if(t!=null&&!byName.ContainsKey(t.name)) byName[t.name]=t;
        int unmatched=0, nulls=0;
        var names=new System.Text.StringBuilder();
        foreach(var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            if(smr==null) continue;
            bool changed=false;
            var bones=smr.bones;
            if(bones!=null){
                for(int i=0;i<bones.Length;i++){
                    var b=bones[i];
                    if(b==null){ nulls++; if(names.Length<300) names.Append("null@").Append(i).Append(','); continue; }
                    if(b==root.transform||b.IsChildOf(root.transform)) continue;
                    Transform found=null;
                    byName.TryGetValue(b.name,out found);
                    if(found==null){ unmatched++; if(names.Length<300) names.Append(b.name).Append(','); continue; }
                    bones[i]=found; changed=true;
                }
            }
            var rb=smr.rootBone;
            if(rb!=null&&!(rb==root.transform||rb.IsChildOf(root.transform))){
                Transform found=null; byName.TryGetValue(rb.name,out found);
                if(found==null){ unmatched++; if(names.Length<300) names.Append("root:").Append(rb.name).Append(','); }
                else { smr.rootBone=found; changed=true; }
            }
            if(changed&&bones!=null) smr.bones=bones;
        }
        if(unmatched>0||nulls>0){
            string key=root.name+"|"+names.ToString();
            if(bindWarned.Add(key))
                Debug.LogWarning("BIND LEFT ALONE: "+root.name+" - "+unmatched+" bone(s) with no match inside this instance, "+nulls+" null bone(s). Left on the model's own binding, nothing moved to the root. Names: "+(names.Length>0?names.ToString().TrimEnd(','):"none"));
        }
    }

    // ---- v2.3 cavalry rig: real gallop, every joint (Adam: horse slid
    // with no movement and came backwards). The FBX hips were all named
    // "HorseLeg" so clip binding drove one leg; now unique pivots + knees
    // in the model AND this procedural layer in LateUpdate (runs after the
    // Animator, so the pose is guaranteed visible). Phase advances with
    // ground distance, so hooves never slide. ----
    // v3.8 Muse: the FBX is present (cavalry_blue.fbx with its controller) and still nothing
    // bound, because the contract was matched on the exact spelling. Assets in this project
    // disagree on separators - HorseLegFL, HorseLeg_FL, Horse_Leg.FL - so the match is now on
    // letters and digits only, and one contract covers every spelling of it.
    static string RigKey(string n){
        n=RigName(n); // v3.9 Muse: HorseLegFL.001 and HorseLegFL must collide, not differ
        var sb=new System.Text.StringBuilder(n.Length);
        for(int i=0;i<n.Length;i++){ char c=n[i]; if(char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c)); }
        return sb.ToString();
    }
    static string RigName(string n){
        // v2.5 ROOT CAUSE (Adam: red horse = one block): cavalry_dark.fbx
        // joints are named HorseLegFL.001 etc (Blender duplicate suffix),
        // exact matching found NOTHING, cavRigReady stayed false and the
        // enemy horse never animated. Strip the .NNN suffix everywhere.
        int dot=n.LastIndexOf('.');
        if(dot>0&&dot<n.Length-1){
            bool digits=true;
            for(int i=dot+1;i<n.Length;i++) if(!char.IsDigit(n[i])) digits=false;
            if(digits) return n.Substring(0,dot);
        }
        return n;
    }
    void CacheCavalryRig(Entity e){
        if(e.model==null) return;
        var legs=new Transform[4]; var knees=new Transform[4];
        string[] tags={"FL","FR","BL","BR"};
        foreach(var t in e.GetComponentsInChildren<Transform>(true)){
            string k=RigKey(t.name);
            if(k=="horsebody") e.cavBody=t;
            else if(k=="horseneck") e.cavNeck=t;
            else if(k=="horsetail") e.cavTail=t;
            else if(k=="rider") e.cavRider=t;
            else if(k=="ridertorso") e.cavTorso=t;
            else if(k=="riderhead") e.cavHead=t;
            else if(k=="riderarml") e.cavArmL=t;
            else if(k=="riderarmr") e.cavArmR=t;
            else {
                for(int i=0;i<4;i++){
                    string tag=tags[i].ToLowerInvariant();
                    if(k=="horseleg"+tag) legs[i]=t;
                    if(k=="horseknee"+tag) knees[i]=t;
                }
            }
        }
        e.cavLegs=legs; e.cavKnees=knees;
        if(e.cavBody!=null){ e.cavBodyQ=e.cavBody.localRotation; e.cavBodyP=e.cavBody.localPosition; }
        if(e.cavNeck!=null) e.cavNeckQ=e.cavNeck.localRotation;
        if(e.cavTail!=null) e.cavTailQ=e.cavTail.localRotation;
        if(e.cavRider!=null) e.cavRiderP=e.cavRider.localPosition;
        if(e.cavTorso!=null) e.cavTorsoQ=e.cavTorso.localRotation;
        if(e.cavHead!=null) e.cavHeadQ=e.cavHead.localRotation;
        if(e.cavArmL!=null) e.cavArmLQ=e.cavArmL.localRotation;
        if(e.cavArmR!=null) e.cavArmRQ=e.cavArmR.localRotation;
        e.cavLegQ=new Quaternion[4]; e.cavKneeQ=new Quaternion[4];
        for(int i=0;i<4;i++){
            if(legs[i]!=null) e.cavLegQ[i]=legs[i].localRotation;
            if(knees[i]!=null) e.cavKneeQ[i]=knees[i].localRotation;
        }
        e.cavPhase=Mathf.Abs(e.Pos.x*1.7f+e.Pos.z*2.3f)%6.28f; // de-sync the battalion
        e.cavRigReady=e.cavBody!=null&&legs[0]!=null&&legs[3]!=null&&knees[0]!=null;
    }
    static void RigRot(Entity e,Transform t,Quaternion baseQ,Vector3 axisWorld,float deg){
        if(t==null||t.parent==null) return;
        Vector3 axisParent=Quaternion.Inverse(t.parent.rotation)*axisWorld;
        t.localRotation=Quaternion.AngleAxis(deg,axisParent)*baseQ;
    }
    static void RigBob(Transform t,Vector3 baseP,float bob){
        if(t==null||t.parent==null) return;
        t.localPosition=baseP+Quaternion.Inverse(t.parent.rotation)*(Vector3.up*bob);
    }
    void CacheRig(Entity e){
        e.rigReady=false;
        if(e.model==null) return;
        var legs=new System.Collections.Generic.List<Transform>();
        var arms=new System.Collections.Generic.List<Transform>();
        var torsos=new System.Collections.Generic.List<Transform>();
        var heads=new System.Collections.Generic.List<Transform>();
        var tent=new System.Collections.Generic.List<Transform>();
        // scan only the CURRENT model wrapper: after SwapModel the old
        // model is pending Destroy and still a child this frame; caching
        // its pivots threw MissingReference every LateUpdate (v2.3)
        Transform scanRoot=e.fluid!=null?e.fluid:e.model.transform;
        // Kesho 2026-12-29: the motion-captured characters are skinned and driven by their own
        // Animator, and their limbs are the Mixamo bones (mixamorig:LeftLeg, mixamorig:RightArm),
        // not the procedural part names. They are rigged, just not by this code: the bones are
        // collected so the checks can measure the clip, and rigAnimDriven keeps the procedural
        // rig off them so it cannot fight the Animator for the same transforms.
        var anim=e.model.GetComponentInChildren<Animator>(true);
        bool animDriven=anim!=null&&anim.runtimeAnimatorController!=null;
        foreach(var t in scanRoot.GetComponentsInChildren<Transform>(true)){
            string n=RigKey(t.name); // .001 suffixes, underscores and dots all collapse here
            if(n.StartsWith("rider")||n.StartsWith("horse")) continue;
            if(n.EndsWith("legl")||n.EndsWith("legr")||n.EndsWith("leftleg")||n.EndsWith("rightleg")) legs.Add(t);
            else if(n.EndsWith("arml")||n.EndsWith("armr")||n.EndsWith("leftarm")||n.EndsWith("rightarm")) arms.Add(t);
            else if(n.EndsWith("torso")) torsos.Add(t);
            else if(n.EndsWith("head")) heads.Add(t);
            else if(n.StartsWith("tentacle")) tent.Add(t);
        }
        e.rigLegs=legs.ToArray(); e.rigArms=arms.ToArray();
        e.rigTorsos=torsos.ToArray(); e.rigHeads=heads.ToArray(); e.rigTent=tent.ToArray();
        System.Func<Transform[],Quaternion[]> bases=a=>{
            var q=new Quaternion[a.Length];
            for(int i=0;i<a.Length;i++) q[i]=a[i].localRotation;
            return q; };
        e.rigLegQ=bases(e.rigLegs); e.rigArmQ=bases(e.rigArms);
        e.rigTorsoQ=bases(e.rigTorsos); e.rigHeadQ=bases(e.rigHeads);
        e.rigTentQ=bases(e.rigTent);
        e.rigPhase=(Mathf.Abs(e.Pos.x*1.3f+e.Pos.z*2.9f)+e.gaitOffset*6.283f)%6.28f; // de-sync (188457: + own phase)
        e.rigReady=legs.Count>=2&&arms.Count>=2;
        e.rigAnimDriven=animDriven&&e.rigReady;
        // Adam: one fixed stride for every model meant feet slid whenever a model's legs
        // were shorter or longer than the assumption. Measure hip-to-sole instead.
        if(e.rigReady&&e.rigLegs[0]!=null&&e.model!=null){
            float bottom=float.MaxValue;
            foreach(var r in e.model.GetComponentsInChildren<Renderer>())
                if(r!=null) bottom=Mathf.Min(bottom,r.bounds.min.y);
            float hip=e.rigLegs[0].position.y;
            if(bottom<float.MaxValue&&hip>bottom) e.strideLength=Mathf.Clamp((hip-bottom)*2.2f,0.7f,2.4f);
        }
    }
    // Adam: the damage lands at 45% of the attack cycle (pendingHits t=rate*0.45),
    // so the strike has to peak there, not at the halfway point of a plain sine.
    static float StrikeCurve(float cyc){ return Mathf.Sin(Mathf.Pow(Mathf.Clamp01(cyc),0.868f)*Mathf.PI); }
    static void RigRot2(Transform t,Quaternion baseQ,Vector3 axisA,float degA,Vector3 axisB,float degB){
        if(t==null||t.parent==null) return;
        var inv=Quaternion.Inverse(t.parent.rotation);
        t.localRotation=Quaternion.AngleAxis(degA,inv*axisA)
            *Quaternion.AngleAxis(degB,inv*axisB)*baseQ;
    }
    // gfx2: every visible bar billboards + constant-screen-size each frame
    // (RefreshBar's 0.12 s cadence left bars tilted while the camera moved).
    public void UpdateBars(Camera cam=null){
        if(cam==null) cam=Camera.main;
        if(cam==null) return;
        foreach(var e in entities) if(e!=null) e.UpdateBarTransform(cam);
    }
    void LateUpdate(){
        UpdateBars();
        // Visibility/scale must settle even when no match is running (menu backdrop,
        // match end, proof capture). Gating this on `running` left freshly spawned
        // models at 1% scale with their team disc still showing - Adam's empty rings.
        float dt=Time.deltaTime*speedMul;
        // 2026-12-25 (Instinct/Adam empty rings): scale is FINAL from spawn and fog
        // never shrinks a model. The old code multiplied modelBaseScale by
        // max(0.01, spawnEase*fogT): every unseen enemy sat at scale 0.01
        // (boundsH 0.01-0.02 m, invisible) for the whole match until seen, and any
        // proof/idle frame of the dark base showed rings with no model in them.
        // Now: wrapper scale = modelBaseScale always; fog only toggles renderer
        // visibility (model full-size underneath), ring/bar hide with it. Gameplay
        // fog is unchanged - enemy base is still fogged in a real match - and
        // fogOff / not-running snaps fogT to visible so proof frames are never
        // caught mid-ramp.
        foreach(var e in entities){
            // a catapult's wheels turn only while it travels (Kesho, 2026-12-29)
            if(e.idle!=null) e.idle.motionGate=e.vel.magnitude>0.12f;
            if(e.shieldCooldownT>0f) e.shieldCooldownT-=Time.deltaTime;
            if(e.shieldBubble!=null && e.shieldBubble.activeSelf){
                e.shieldFlashT-=Time.deltaTime;
                if(e.shieldFlashT<=0f) e.shieldBubble.SetActive(false);
            }
            if(!e.isUnit||e.model==null) continue;
            e.spawnT=1f;
            bool inOwnBase=Mathf.Abs(e.Pos.x)<30f&&Mathf.Abs(e.Pos.z-(e.team==0?-BaseDist:BaseDist))<26f;
            // The player's own units are never fogged in their own base. Enemy units
            // there stay fogged, but their disc/bar hide with the model below.
            float fogTarget=(running&&!fogOff&&e.team==1&&e.kind!="deer"&&!e.fogSeen)?0f:1f;
            if(e.team==0&&inOwnBase) fogTarget=1f;
            e.fogT=(fogOff||!running)?fogTarget:Mathf.MoveTowards(e.fogT,fogTarget,dt*2.4f);
            e.model.transform.localScale=Vector3.one*e.modelBaseScale;
            // v3.9: the worker clip drives its root scale to 100 (cm bake), which put a
            // 150 m giant over the player base. The inner model scale is ours, not the
            // clip's: enforce the spawn scale every frame.
            // 2026-12-25 (TKUnitChecks CHECK2): the same clip also drives the inner root
            // POSITION y to +7.27 / -3.78 / -3.97 / -4.40 m on team0 lumberjacks/miners,
            // so they floated 7 m up or sank 4 m under while their discs stayed on the
            // ground. Inner y is ours too for worker-model kinds: pin it to 0. The fluid
            // wrapper above owns the legitimate bob, on the parent, untouched by this.
            if(e.fluid!=null && e.model.transform.childCount>0){
                var inner=e.model.transform.GetChild(0);
                if(Mathf.Abs(inner.localScale.x-e.modelInnerScale)>0.01f)
                    inner.localScale=Vector3.one*e.modelInnerScale;
                // 2026-12-25 (CHECK2, albedo loaded): dark models are authored
                // ~5 cm low - every team1 starter measured base diff
                // -0.04..-0.06 m while team0 sat -0.01..+0.03. Lift the dark
                // inner model 0.05 m; team0 worker kinds keep the y=0 pin.
                float innerY=(e.team==1&&e.kind!="ship"&&e.kind!="dragon")?0.05f:0f;
                if((innerY>0f||e.kind=="lumberjack"||e.kind=="miner"||e.kind=="worker"
                    ||e.kind=="fisherman"||e.kind=="cook"||e.kind=="builder")
                    && Mathf.Abs(inner.localPosition.y-innerY)>0.001f){
                    var ip=inner.localPosition; ip.y=innerY; inner.localPosition=ip;
                }
            }
            // Model GameObject active state belongs to hospital/garrison/carried
            // code (SetActive(false) there); the old unconditional SetActive(true)
            // here resurrected those models next frame. Fog uses renderer.enabled
            // instead, restoring each renderer's own spawn state when visible so
            // intentionally-hidden parts stay hidden.
            // ring/bar/renderers hide together: fog and hospital interior
            // hide the model, so none may leave a ring. Garrison does NOT
            // hide (gfx4, Instinct 186123): archers are on the tower top.
            bool vis=e.fogT>0.03f&&!e.inHospital; // gfx4: garrison archers stand VISIBLE on tower top (SendArchersToTower intent), ring+model together
            if(e.fogModelRef!=e.model){
                e.fogRenderers=e.model.GetComponentsInChildren<Renderer>(true);
                e.fogRendererWasEnabled=new bool[e.fogRenderers.Length];
                for(int i=0;i<e.fogRenderers.Length;i++)
                    e.fogRendererWasEnabled[i]=e.fogRenderers[i]!=null&&e.fogRenderers[i].enabled;
                e.fogModelRef=e.model; e.fogVisApplied=false;
            }
            if(!e.fogVisApplied||e.fogVisState!=vis){
                for(int i=0;i<e.fogRenderers.Length;i++)
                    if(e.fogRenderers[i]!=null)
                        e.fogRenderers[i].enabled=vis&&e.fogRendererWasEnabled[i];
                e.fogVisState=vis; e.fogVisApplied=true;
            }
            if(e.barRoot!=null){
                bool barVis=vis&&e.Alive&&(e.hp<e.maxHp||e.downed);
                if(e.barRoot.gameObject.activeSelf!=barVis)
                    e.barRoot.gameObject.SetActive(barVis);
            }
            bool ringVis=vis&&e.garrisonTower==null; // no floating disc on the tower platform (186450)
            if(e.teamRing!=null&&e.teamRing.activeSelf!=ringVis) e.teamRing.SetActive(ringVis);
            if(e.leaderMark!=null&&e.leaderMark.activeSelf!=vis) e.leaderMark.SetActive(vis);
            if(e.selRing!=null&&!vis&&e.selRing.activeSelf) e.selRing.SetActive(false);
        }
        foreach(var e in entities){
            if(!IsCavalry(e.kind)||!e.cavRigReady||e.dead||e.downed||e.inHospital) continue;
            float sp=e.vel.magnitude;
            float targetAmp=Mathf.Clamp01(sp/1.9f);
            e.cavAmp=Mathf.MoveTowards(e.cavAmp,targetAmp,dt*2.2f);
            // phase from ground distance: one gallop cycle per 2.6u travelled
            if(sp>0.05f) e.cavPhase+=dt*sp/2.6f*Mathf.PI*2f;
            float th=e.cavPhase, amp=e.cavAmp;
            Vector3 right=e.transform.right, fwd=e.transform.forward;
            bool attacking=e.animState==2&&sp<0.4f;
            float atk=attacking&&e.rate>0?StrikeCurve(1f-e.attackCd/e.rate):0f;
            // legs FL FR BL BR: rotary gallop phases, hip swing + knee fold
            float[] ph={0f,0.12f,0.50f,0.62f};
            for(int i=0;i<4;i++){
                float a=th+ph[i]*Mathf.PI*2f;
                float hip=36f*amp*Mathf.Sin(a)+(attacking?(i<2?-16f:16f)*atk:0f);
                float knee=(6f+44f*Mathf.Max(0f,Mathf.Sin(a-2.1f)))*amp+(attacking?10f*atk:0f);
                RigRot(e,e.cavLegs[i],e.cavLegQ[i],right,hip);
                RigRot(e,e.cavKnees[i],e.cavKneeQ[i],right,knee);
            }
            // body pitch + bob, neck counter-bobs so the head stays level-ish
            float pitch=-4.5f*amp*Mathf.Sin(th+0.2f)+3f*atk;
            RigRot(e,e.cavBody,e.cavBodyQ,right,pitch);
            RigBob(e.cavBody,e.cavBodyP,0.05f*amp*Mathf.Sin(th+0.6f)+0.008f*Mathf.Sin(Time.time*1.7f+e.cavPhase));
            RigRot(e,e.cavNeck,e.cavNeckQ,right,-pitch*1.6f-3f*amp*Mathf.Sin(th)+10f*atk);
            // tail streams back at gallop, sways side to side always
            if(e.cavTail!=null&&e.cavTail.parent!=null){
                Vector3 axP=Quaternion.Inverse(e.cavTail.parent.rotation)*right;
                Vector3 axF=Quaternion.Inverse(e.cavTail.parent.rotation)*fwd;
                e.cavTail.localRotation=Quaternion.AngleAxis(16f*Mathf.Sin(Time.time*1.9f+e.cavPhase),axF)
                    *Quaternion.AngleAxis(-24f*amp+7f*amp*Mathf.Sin(th+1.2f),axP)*e.cavTailQ;
            }
            // rider: rises/falls delayed vs horse, leans in, lance arm steady,
            // head counter-pitches; attack = torso thrust
            RigBob(e.cavRider,e.cavRiderP,0.04f*amp*Mathf.Sin(th+1.1f));
            RigRot(e,e.cavTorso,e.cavTorsoQ,right,8f+5f*amp*Mathf.Sin(th+1.1f)+16f*atk);
            RigRot(e,e.cavHead,e.cavHeadQ,right,-5f*amp*Mathf.Sin(th+1.1f)-6f*atk);
            RigRot(e,e.cavArmR,e.cavArmRQ,right,-18f+3f*amp*Mathf.Sin(th+1.1f)-26f*atk);
            RigRot(e,e.cavArmL,e.cavArmLQ,right,-30f+5f*amp*Mathf.Sin(th+1.1f));
        }
        // ---- all-models rig: walk/run, attack/chop, idle (Adam v2.3) ----
        foreach(var e in entities){
            if(!e.rigReady||e.rigAnimDriven||IsCavalry(e.kind)||e.dead||e.downed||e.inHospital) continue;
            if(e.rigLegs==null||e.rigLegs.Length==0||e.rigLegs[0]==null) continue; // model swapped away
            float sp=e.vel.magnitude;
            float targetAmp=Mathf.Clamp01(sp/1.6f);
            e.rigAmp=Mathf.MoveTowards(e.rigAmp,targetAmp,dt*3f);
            if(sp>0.05f) e.rigPhase+=dt*sp/e.strideLength*Mathf.PI*2f*e.gaitRate; // stride from ground distance over the model's own leg length, at his own rhythm (188457)
            float th=e.rigPhase, amp=e.rigAmp;
            Vector3 right=e.transform.right, up=Vector3.up, fwd=e.transform.forward;
            bool attacking=e.animState==2&&sp<0.45f;
            float atk=attacking&&e.rate>0?StrikeCurve(1f-e.attackCd/e.rate):0f;
            float breathe=Mathf.Sin(Time.time*1.7f+e.rigPhase);
            // legs: opposite swing; medic pair offset half a stride
            for(int i=0;i<e.rigLegs.Length;i++){
                float side=e.rigLegs[i].name.EndsWith("LegL")?0f:Mathf.PI;
                float pair=(i/2)*Mathf.PI;
                float swing=32f*amp*Mathf.Sin(th+side+pair)
                    +(attacking?(side==0f?-12f:12f)*atk:0f);
                RigRot(e,e.rigLegs[i],e.rigLegQ[i],right,swing);
            }
            // Adam: every worker used the same generic swing. Each job now drives the weapon
            // arm with its own cycle - anticipation, action, return. The tool is a child of the
            // arm pivot, so it stays in the hand through the whole cycle.
            float jobArm=0f, jobTorso=0f;
            bool working=(e.kind=="miner"||e.kind=="lumberjack"||e.kind=="hunter"||e.kind=="fisherman"||e.kind=="cook"||e.kind=="builder")
                          &&(e.hunterState==1||e.animState==2);
            if(working){
                float jspd=e.kind=="lumberjack"?1.35f:e.kind=="miner"?1.0f:e.kind=="cook"?0.8f:e.kind=="fisherman"?0.6f:1.6f;
                float jc=Mathf.Repeat(Time.time*jspd+e.rigPhase*0.37f,1f);
                float jobLift=jc<0.5f?Mathf.Sin(jc/0.5f*Mathf.PI*0.5f):1f-Mathf.Clamp01((jc-0.5f)/0.5f); // v3.9 Muse: was "up", which shadows the enclosing Vector3 up
                if(e.kind=="cook"){ jobArm=16f*Mathf.Sin(Time.time*2.2f); jobTorso=3f*Mathf.Sin(Time.time*1.1f); }  // stirring, no strike
                else if(e.kind=="fisherman"){ jobArm=46f*jobLift; jobTorso=-5f*jobLift; }                                     // cast then pull
                else { jobArm=70f*jobLift; jobTorso=9f*jobLift; }                                                              // pick, axe, hammer
            }
            // arms: counter-swing walking; weapon arm strikes/chops attacking
            for(int i=0;i<e.rigArms.Length;i++){
                bool left=e.rigArms[i].name.EndsWith("ArmL");
                float pair=(i/2)*Mathf.PI;
                float swing=left
                    ? 24f*amp*Mathf.Sin(th+pair)+18f*atk+3f*breathe*(1f-amp)+jobArm*0.22f
                    : -24f*amp*Mathf.Sin(th+pair)-78f*atk-3f*breathe*(1f-amp)-jobArm;
                float out_=(left?-7f:7f)*(0.4f+0.6f*amp)+10f*atk*(left?-1f:1f);
                RigRot2(e.rigArms[i],e.rigArmQ[i],right,swing,fwd,out_);
            }
            // torso: lean into run, twist with stride, twist into the strike
            for(int i=0;i<e.rigTorsos.Length;i++){
                float pitch=7f*amp+2.5f*amp*Mathf.Sin(th*2f)+14f*atk+2f*breathe*(1f-amp)+jobTorso;
                float yaw=6f*amp*Mathf.Sin(th)-16f*atk;
                RigRot2(e.rigTorsos[i],e.rigTorsoQ[i],right,pitch,up,yaw);
            }
            // head: counter-bobs, looks around idle, down into strike
            for(int i=0;i<e.rigHeads.Length;i++){
                float pitch=-4f*amp*Mathf.Sin(th*2f)+8f*atk+2f*breathe*(1f-amp);
                float yaw=(1f-amp)*9f*Mathf.Sin(Time.time*0.43f+e.rigPhase)+8f*atk;
                RigRot2(e.rigHeads[i],e.rigHeadQ[i],right,pitch,up,yaw);
            }
            // octo tentacles: always alive, lash on attack
            for(int i=0;i<e.rigTent.Length;i++){
                float sway=13f*Mathf.Sin(Time.time*2.3f+e.rigPhase+i*1.7f)-26f*atk;
                float lift=-10f*amp+16f*atk+6f*Mathf.Sin(th+i*1.3f)*amp;
                RigRot2(e.rigTent[i],e.rigTentQ[i],right,lift,fwd,sway);
            }
        }
    }
    void AnimateFluid(Entity e,float dt){
        if(e.fluid==null||e.kind=="ship"||e.kind=="deer") return;
        float sp=e.vel.magnitude; float norm=Mathf.Clamp01(sp/Mathf.Max(0.1f,e.speed));
        float t=Time.time+e.gaitOffset*17f; // 188622: idle phase per soldier, not per battalion
        Vector3 targetPos; Quaternion targetRot;
        if(e.kind=="dragon"){
            // no fluid bob: hover height has ONE source (ClampToLand)
            targetPos=Vector3.zero;
            targetRot=Quaternion.Euler(4f+norm*7f,0,Mathf.Sin(e.gaitPhase*0.5f)*3.5f);
        } else if(IsCavalry(e.kind)||e.kind=="catapult"||e.kind=="darkcatapult"){
            // v2.2 Adam: horse was jumping — the gallop clip carries the gait,
            // so NO extra fluid bob/lean/sway on cavalry (that double-bob read
            // as hopping). Only a whisper of attack pitch, feet stay planted.
            if(e.animState==2 && e.rate>0){
                float cyc=Mathf.Clamp01(1f-e.attackCd/e.rate);
                targetPos=new Vector3(0,0,0.03f*Mathf.Sin(cyc*Mathf.PI));
                targetRot=Quaternion.Euler(1.2f*Mathf.Sin(cyc*Mathf.PI),0,0);
            } else { targetPos=Vector3.zero; targetRot=Quaternion.identity; }
        } else if(e.animState==2 && e.rate>0){ // attack: forward strike only, NEVER steps back (Adam: no knockback look)
            float cyc=Mathf.Clamp01(1f-e.attackCd/e.rate);
            float lunge=0.045f*Mathf.Sin(cyc*Mathf.PI);
            targetPos=new Vector3(0,Mathf.Abs(Mathf.Sin(cyc*Mathf.PI))*0.015f,lunge);
            targetRot=Quaternion.Euler(lunge*22f,Mathf.Sin(cyc*Mathf.PI)*6f,0);
        } else if(norm>0.04f){ // run: stride-synced bob, forward lean, hip sway
            e.gaitPhase+=dt*(3.4f+norm*5.2f)*e.gaitRate; // 188457: own march rhythm
            float ph=e.gaitPhase;
            targetPos=new Vector3(Mathf.Sin(ph)*0.02f*norm,Mathf.Abs(Mathf.Sin(ph))*0.035f*norm,0); // v2.2 gentle, no hopping
            targetRot=Quaternion.Euler(2f+norm*4f,Mathf.Sin(ph)*2f*norm,Mathf.Sin(ph)*1.6f*norm);
        } else { // idle breathing
            targetPos=new Vector3(0,Mathf.Sin(t*1.7f)*0.018f,0);
            targetRot=Quaternion.Euler(Mathf.Sin(t*1.7f)*1.1f,Mathf.Sin(t*0.43f)*2.4f,Mathf.Sin(t*0.9f)*0.8f);
        }
        float k=Mathf.Min(1f,dt*9f);
        e.fluid.localPosition=Vector3.Lerp(e.fluid.localPosition,targetPos,k);
        e.fluid.localRotation=Quaternion.Slerp(e.fluid.localRotation,targetRot,k);
    }
    // Land units cross ONLY on bridges, and ONLY via the ramp feet.
    // v2.3 Adam: units walked UNDER the bridge then teleported on top —
    // the old waypoint aligned them at the bank (z=+-6.5) where the deck
    // is already ~3.2 high, so stepping sideways into the lane snapped
    // y 0->3.2. Now: align at the ramp foot (z=+-20, deck y=0), walk
    // straight up the lane over the arch, down the far ramp, then dest.
    // Formation column is preserved (laneX from the slot destination).
    Vector3 RouteDest(Entity e,Vector3 dest){
        if(IsTenBase) return dest; // #3 open land, no ramp-foot routing
        if(e.kind=="dragon"||e.kind=="ship") return dest;
        float ez=e.Pos.z, dz=dest.z;
        // Instinct 186626: a unit already ON the raised lane ordered
        // sideways to its own side had no route out - the rail guard
        // clamps it between the rails and it pushed east/west forever.
        // Leave the way it came in: down the lane to its own ramp foot,
        // then to the destination. (Cross-river orders keep the routing
        // below; a destination inside the lane corridor stays direct.)
        {
            float bx0=Mathf.Abs(e.Pos.x+BridgeX)<Mathf.Abs(e.Pos.x-BridgeX)?-BridgeX:BridgeX;
            bool onRaised=Mathf.Abs(e.Pos.x-bx0)<=2.7f&&Mathf.Abs(ez)>RiverHalf
                &&BridgeDeckY(bx0,ez)>0.4f;
            if(onRaised&&Mathf.Abs(dz)>RiverHalf&&Mathf.Sign(dz)==Mathf.Sign(ez)
               &&Mathf.Abs(dest.x-bx0)>2.7f)
                return new Vector3(bx0,0,Mathf.Sign(ez)*20f);
        }
        bool cross=(ez>RiverHalf&&dz<-RiverHalf)||(ez<-RiverHalf&&dz>RiverHalf)||(Mathf.Abs(ez)<=RiverHalf&&Mathf.Abs(dz)>RiverHalf);
        if(!cross) return dest;
        float bx=e.lane!=0?e.lane*BridgeX
            :(Mathf.Abs(e.Pos.x+BridgeX)<Mathf.Abs(e.Pos.x-BridgeX)?-BridgeX:BridgeX);
        float laneX=bx+Mathf.Clamp(dest.x-bx,-2.2f,2.2f);
        bool inLane=Mathf.Abs(e.Pos.x-bx)<=2.35f;
        if(Mathf.Abs(ez)>RiverHalf && (!inLane || Mathf.Abs(ez)>20.5f))
            return new Vector3(laneX,0,Mathf.Sign(ez)*20f);       // to the ramp foot first
        if(Mathf.Abs(dz)>RiverHalf)
            return new Vector3(laneX,0,Mathf.Sign(dz)*20f);       // up, over, down the far ramp
        return dest;
    }
    // v3.9 Adam: the map grew 1.5x in depth and the river is carved into the ground mesh, so the
    // carved channel is 17.4 m wide now. The drawn water was the thing that was wrong, not the
    // channel: a 5.6 m dry trench would have run beside the water for the length of the map. The
    // water, the banks, the port's shore, the channel's mouth at the sea and the waterworks limit
    // are all derived from this one number, so they cannot disagree again.
    public const float RiverHalf=8.7f; // wide river bank edge (17.4 m channel, 10+ ships); land units stay out except on bridge deck
    // Water surface heights, one source: BuildWideRiver draws the river plane at RiverWaterY and
    // SeaSurface builds its mesh at SeaWaterY; the ship team ring is placed off these, not off the
    // ship origin (which bobs at y~0.02, a third of a metre above the river surface).
    public const float RiverWaterY=-0.34f;
    public const float SeaWaterY=-0.44f;
    public static float BuildingRadius(Entity b){
        // scale-fix: largest measured half-extent (was fixed 1.2-2.4 m,
        // a fraction of the real footprint - units walked through walls)
        Vector2 h=BuildingHalfExtents(b);
        return Mathf.Max(h.x,h.y);
    }
    // Adam: the castle footprint is exactly 34x30 m. A circle cannot describe it:
    // radius 17 would seal the plaza sides, radius 2.7 let soldiers walk through
    // the walls. Collision/path/attack distance use the rectangle itself.
    public static Vector2 BuildingHalfExtents(Entity b){
        if(b!=null&&b.footprintHalfX>0f&&b.footprintHalfZ>0f)
            return new Vector2(b.footprintHalfX,b.footprintHalfZ);
        if(b==null||b.isUnit) return new Vector2(1.7f,1.7f);
        return GameBootstrap.BuildingHalfExtents(b.kind,b.civ);
    }
    public static Vector3 ClosestPointOnBuilding(Vector3 p,Entity b){
        Vector2 h=BuildingHalfExtents(b);
        return new Vector3(Mathf.Clamp(p.x,b.Pos.x-h.x,b.Pos.x+h.x),0f,
                           Mathf.Clamp(p.z,b.Pos.z-h.y,b.Pos.z+h.y));
    }
    public static float SurfaceDistance(Vector3 p,Entity b){
        if(b==null) return 9999f;
        if(b.isUnit){ Vector3 d=p-b.Pos; d.y=0f; return Mathf.Max(0f,d.magnitude-b.radius); }
        Vector2 h=BuildingHalfExtents(b);
        float dx=Mathf.Max(Mathf.Abs(p.x-b.Pos.x)-h.x,0f);
        float dz=Mathf.Max(Mathf.Abs(p.z-b.Pos.z)-h.y,0f);
        return Mathf.Sqrt(dx*dx+dz*dz);
    }
    public static Vector3 PushOutOfBuilding(Vector3 p,Entity b,float pad){
        return PushOutOfBuilding(p,b,pad,p,false);
    }
    // Instinct 188306: the gate opens for its own side, never the enemy,
    // and it is still a wall to damage (kind "wall", WallHitPoints).
    // Only the central corridor is open (clear width 3.24 m from the gate
    // model, half 1.62); the towers either side stay solid for everyone.
    public const float GateClearHalf=1.62f;
    public static bool GatePassableFor(Entity mover,Entity b){
        return mover!=null&&b!=null&&b.isGate&&b.Alive&&mover.team==b.team;
    }
    public static bool InGateCorridor(Vector3 p,Entity b,float pad){
        if(b==null||!b.isGate) return false;
        Vector2 h=BuildingHalfExtents(b);
        float dx=Mathf.Abs(p.x-b.Pos.x), dz=Mathf.Abs(p.z-b.Pos.z);
        bool alongX=h.x>=h.y;
        float along=alongX?dx:dz, cross=alongX?dz:dx;
        float crossHalf=alongX?h.y:h.x;
        return along<=Mathf.Max(0.2f,GateClearHalf-pad)&&cross<=crossHalf+pad;
    }
    // Instinct 186568: the wall does not block at the seam was real, and the
    // mechanism was this function. Smallest-penetration push-out on a thin
    // 10.025x1.6 piece: a unit reaching the seam between two pieces is
    // nearest the END face of each piece (ox ~0.4) and far from the side
    // face (oz ~1.2), so it was pushed sideways along the wall into the
    // neighbouring piece, whose push sent it back - ending the pass still
    // inside the stone, free to slide through on the next frames. The
    // footprint rect was already the model; the resolution axis was wrong.
    // Fix: resolve along the axis the unit actually crossed - if its
    // previous position was outside the rect on one axis only, push back
    // out through that face. Corner approaches (outside on both) and
    // teleports (inside on both) keep smallest-penetration.
    public static Vector3 PushOutOfBuilding(Vector3 p,Entity b,float pad,Vector3 prev,bool hasPrev,Entity mover=null){
        if(GatePassableFor(mover,b)&&InGateCorridor(p,b,pad)) return p; // 188306 friendly gate corridor
        Vector2 h=BuildingHalfExtents(b);
        float dx=p.x-b.Pos.x, dz=p.z-b.Pos.z;
        float ox=h.x+pad-Mathf.Abs(dx), oz=h.y+pad-Mathf.Abs(dz);
        if(ox<=0f||oz<=0f) return p;
        bool pushX;
        if(hasPrev){
            bool prevOutX=Mathf.Abs(prev.x-b.Pos.x)>h.x;
            bool prevOutZ=Mathf.Abs(prev.z-b.Pos.z)>h.y;
            if(prevOutZ&&!prevOutX){
                p.z=b.Pos.z+(prev.z>=b.Pos.z?1f:-1f)*(h.y+pad); return p;
            }
            if(prevOutX&&!prevOutZ){
                p.x=b.Pos.x+(prev.x>=b.Pos.x?1f:-1f)*(h.x+pad); return p;
            }
        }
        pushX=ox<oz;
        if(pushX) p.x=b.Pos.x+(dx>=0f?1f:-1f)*(h.x+pad);
        else p.z=b.Pos.z+(dz>=0f?1f:-1f)*(h.y+pad);
        return p;
    }
    public Vector3 BuildingGatePos(Entity b,float outside=1.6f,float xOff=0f){
        if(b==null) return Vector3.zero;
        float dir=b.team==0?1f:-1f; Vector2 h=BuildingHalfExtents(b);
        return new Vector3(b.Pos.x+xOff,0f,b.Pos.z+dir*(h.y+outside));
    }
    // v2.6 Adam: soldier penetrated a rock through its middle. Root cause:
    // rocks/bushes were spawned as decoration and NEVER registered here
    // (only trees were), and every obstacle shared a fixed 0.75 radius
    // smaller than the visual rock. Obstacles now carry their real radius.
    public NavGrid nav;
    // ---- move-order diagnosis (2026-12-29) ----
    // A unit that stops short of an order has one of four reasons, and the check could not tell
    // them apart: the cell is blocked, a building is in the way, the unit is dead, or it simply
    // never steered. These two read the same grid the movement uses, so the answer is the game's
    // own opinion rather than a second guess.
    public string BlockedReason(Vector3 p,int team){
        if(nav==null) return "no-nav";
        int ix=nav.Ix(p.x), iz=nav.Iz(p.z);
        if(!nav.WalkableFor(ix,iz,team)) return "cell-blocked";
        foreach(var e in entities){
            if(e==null||!e.Alive||e.isUnit) continue;
            var h=BattleManager.BuildingHalfExtents(e);
            if(Mathf.Abs(p.x-e.Pos.x)<=h.x+0.8f&&Mathf.Abs(p.z-e.Pos.z)<=h.y+0.8f) return "at-"+e.kind;
        }
        return "clear";
    }
    public float WalkableEdgeZ(float x,int team,float fromZ,float step){
        if(nav==null) return fromZ;
        float z=fromZ;
        for(int i=0;i<400;i++){
            float nz=z+step;
            if(!nav.WalkableFor(nav.Ix(x),nav.Iz(nz),team)) break;
            z=nz;
        }
        return z;
    }
    public float WalkableEdgeX(float z,int team,float fromX,float step){
        if(nav==null) return fromX;
        float x=fromX;
        for(int i=0;i<400;i++){
            float nx=x+step;
            if(!nav.WalkableFor(nav.Ix(nx),nav.Iz(z),team)) break;
            x=nx;
        }
        return x;
    }

    public System.Collections.Generic.List<Vector4> obstacles=new System.Collections.Generic.List<Vector4>();
    // ---- pathing: runtime grid + A*, no bake and nothing to rebuild by hand
    PathGrid pathGrid;
    public PathGrid Grid{
        get{
            if(pathGrid==null){
                pathGrid=new PathGrid(MapHalfX,MapHalfZ);
                foreach(var o in obstacles) pathGrid.AddCircle(new Vector3(o.x,0,o.z),o.w);
                // Read the entity's own collision radius instead of a constant. The 1.6
                // here was my invention and it disagreed with collision for the castle
                // (2.4) and for every player-placed building (1.7). The grid now believes
                // the same number the collision does. Placement clearance stays where it
                // is: it is deliberately larger and Adam has not ruled on it.
                // A DEAD building must not block: run 53156603801 destroyed a wall segment and the
                // path still refused to cross the gap (pathReachedInside=False unitsInside=0/13), and
                // this loop was the reason - it stamped every non-unit Entity in the list without
                // asking whether it was still standing, so the breach was never open to the grid even
                // though InvalidatePaths had been called on its death.
                foreach(var e in entities) if(!e.isUnit && e.Alive){
                    Vector2 h=BuildingHalfExtents(e);
                    if(e.isGate) pathGrid.AddGate(e.Pos,Mathf.Max(0.4f,h.x),Mathf.Max(0.4f,h.y),e.team); // 188306
                    else pathGrid.AddBox(e.Pos,Mathf.Max(0.4f,h.x),Mathf.Max(0.4f,h.y));
                }
                // Instinct 186626: the battalion grid now believes the same
                // bridge the collision does. Passable river band +-2.1 (was
                // +-6.6, open water beside the 5.4 m deck), raised lane
                // cells outside the river blocked like NavGrid, crossing
                // only foot-to-foot through the portal edge.
                if(!IsTenBase){ // #3 no water band / bridge lanes in 5v5
                    pathGrid.ApplyWater(RiverHalf,BridgeX,2.5f);
                    pathGrid.ApplyBridgeLanes(RiverHalf,BridgeX,BridgeDeckY);
                }
            }
            return pathGrid;
        }
    }
    // ---- the sealed-base notice (Kesho via main, 2026-12-31 07:19 EET) --------------------------
    // "لو السور مقفول ومفيش بوابة، الوحدات اللي جوه ميقدرورش يخرجوا، واللعبة بتطلع تنبيه ابني بوابة."
    // That notice did not exist anywhere in the code. The test is the one the units themselves
    // experience: with this team's walls standing and no gate of its own, can a soldier walk from
    // his king to the field's crossing point? One BFS over the same nav grid, gates opened for the
    // owner by WalkableFor, so the answer cannot disagree with what the soldiers do.
    int[] sealStamp = new int[NavGrid.W * NavGrid.H];
    int[] sealQ = new int[NavGrid.W * NavGrid.H];
    int sealGen;
    bool[] sealAlerted = new bool[2];
    float nextSealCheck;
    public bool BaseSealedFor(int team, out int walls, out int gates) {
        walls = 0; gates = 0;
        if (nav == null) return false;
        Entity king = null;
        foreach (var e in entities) {
            if (e == null || e.isUnit || !e.Alive || e.team != team) continue;
            if (e.isGate) gates++;
            if (e.kind == "wall") walls++;
            if (e.kind == "king") king = e;
        }
        // No walls, no gate, or a gate of its own: nothing to warn about. A gate that stands in the
        // wrong place is a different defect and is not this check's business.
        if (king == null || walls == 0 || gates > 0) return false;
        int sx = nav.Ix(king.Pos.x), sz = nav.Iz(king.Pos.z);
        int tx = nav.Ix(IsTenBase ? 0f : BridgeX), tz = nav.Iz(0f);
        if (++sealGen >= int.MaxValue) { sealGen = 1; System.Array.Clear(sealStamp, 0, sealStamp.Length); }
        int head = 0, tail = 0;
        int start = sz * NavGrid.W + sx;
        sealStamp[start] = sealGen; sealQ[tail++] = start;
        while (head < tail) {
            int c = sealQ[head++];
            int cx = c % NavGrid.W, cz = c / NavGrid.W;
            if (cx == tx && cz == tz) return false;
            for (int d = 0; d < 4; d++) {
                int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0);
                int nz = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                if (nx < 0 || nz < 0 || nx >= NavGrid.W || nz >= NavGrid.H) continue;
                int nc = nz * NavGrid.W + nx;
                if (sealStamp[nc] == sealGen) continue;
                if (!nav.WalkableFor(nx, nz, team)) continue;
                sealStamp[nc] = sealGen;
                if (tail < sealQ.Length) sealQ[tail++] = nc;
            }
        }
        return true;
    }
    void UpdateSealedNotice(float dt) {
        if (Time.time < nextSealCheck) return;
        nextSealCheck = Time.time + 2f;   // twice a second is plenty for a state that changes on placement
        for (int t = 0; t < 2; t++) {
            int walls, gates;
            bool sealedNow = BaseSealedFor(t, out walls, out gates);
            if (sealedNow && !sealAlerted[t]) {
                sealAlerted[t] = true;
                Debug.Log("[TKGATE] team=" + t + " sealed=true walls=" + walls + " gates=" + gates +
                          " - no route from the king to the crossing");
                if (t == 0 && game != null) game.ShowBanner(Loc.T("bld.sealed"));   // the player's own base
            } else if (!sealedNow && sealAlerted[t]) {
                sealAlerted[t] = false;
                Debug.Log("[TKGATE] team=" + t + " sealed=false walls=" + walls + " gates=" + gates);
            }
        }
    }

    public void InvalidatePaths(){
        pathGrid=null; foreach(var b in battalions) b.path=null;
        // Instinct 186568: NavGrid flow fields are cached per target cell and
        // were never dropped when a building appeared, so a field computed
        // before a wall was placed kept routing units through the stone.
        if(nav!=null) nav.ClearFields();
    }
    // Re-queried only when an order is given or the destination changes. The four
    // metre knock-off test lives at the call site because only the leader knows it.
    // the same grid query without the corner shortcut - the builder walks cell centres, which the
    // physical collision cannot wedge (see PathGrid.Find's smooth flag)
    public System.Collections.Generic.List<Vector3> FindPathRaw(Vector3 from,Vector3 to,int team=-1){
        try { return Grid.Find(from,to,team,false); }
        catch(System.Exception e){ Debug.LogWarning("[TK] FindPathRaw failed: "+e.GetType().Name); return null; }
    }
    public System.Collections.Generic.List<Vector3> FindPath(Vector3 from,Vector3 to,int team=-1){
        try { return Grid.Find(from,to,team); }
        catch(System.Exception e){
            // a path failure must never stop a unit, but it must not be invisible either:
            // a bare catch made a broken grid look exactly like "no route".
            Debug.LogWarning("[TK] FindPath failed from "+from+" to "+to+" team "+team+
                ": "+e.GetType().Name+": "+e.Message+"\n"+e.StackTrace);
            return null;
        }
    }
    // Instinct 186626: a battalion path queried from a centroid already
    // in the bridge corridor (on the deck / in the river lane) starts in
    // cells the raised-lane closure disconnects from both banks, so A*
    // routes it back out the way it came and the battalion oscillates
    // on the bridge (measured: centroid z -4.5 -> -8.3 -> -1.6 over
    // 75 game s, never crossing). Query from the ramp foot the
    // destination side dictates instead; RouteDest walks the members
    // over the lane to that foot.
    public System.Collections.Generic.List<Vector3> FindBattalionPath(Vector3 from,Vector3 dest,int team=-1){
        float bx=Mathf.Abs(from.x+BridgeX)<Mathf.Abs(from.x-BridgeX)?-BridgeX:BridgeX;
        if(!IsTenBase&&Mathf.Abs(from.x-bx)<=3.5f&&Mathf.Abs(from.z)<20f){
            float footSign=Mathf.Abs(dest.z)>RiverHalf?Mathf.Sign(dest.z):Mathf.Sign(from.z);
            if(footSign==0f) footSign=1f;
            from=new Vector3(bx,0,footSign*20f);
        }
        return FindPath(from,dest,team);
    }
    public void AddObstacle(Vector3 pos,float radius=0.75f){ obstacles.Add(new Vector4(pos.x,pos.y,pos.z,radius)); }
    // Adam collision/ground audit: ground clamp (never under the earth),
    // island bounds, river only on a bridge deck between the rails, never
    // inside a building/wall footprint, never inside a tree trunk.
    // Real terrain height, sampled from the actual terrain mesh vertices in
    // BuildArena (0.6 m grid, bilinear). ClampToLand used to return 0 everywhere
    // except the bridge deck while the regenerated terrain rises metres above
    // that, so units were buried by exactly the local height - Adam's picture.
    static float[] terrainH; static int terrainW, terrainD;
    public static void RegisterTerrainMesh(GameObject terrain)
    {
        var previous=terrainH; int pw=terrainW, pd=terrainD; terrainH=null;
        if(terrain==null) return;
        const float step=0.6f;
        int w=Mathf.RoundToInt(MapHalfX*2f/step)+1, d=Mathf.RoundToInt(MapHalfZ*2f/step)+1;
        var grid=new float[w*d]; var seen=new bool[w*d];
        foreach(var mf in terrain.GetComponentsInChildren<MeshFilter>(true)){
            if(!mf.gameObject.name.ToLower().Contains("terrain")) continue;
            var mesh=mf.sharedMesh; if(mesh==null) continue;
            var verts=mesh.vertices;
            for(int i=0;i<verts.Length;i++){
                Vector3 wp=mf.transform.TransformPoint(verts[i]);
                int ix=Mathf.Clamp(Mathf.RoundToInt((wp.x+MapHalfX)/step),0,w-1);
                int iz=Mathf.Clamp(Mathf.RoundToInt((wp.z+MapHalfZ)/step),0,d-1);
                int k=iz*w+ix;
                if(!seen[k]||wp.y>grid[k]) grid[k]=wp.y;
                seen[k]=true;
            }
        }
        // fill any hole from the nearest filled neighbour (mesh spacing == grid)
        for(int pass=0;pass<4;pass++)
            for(int iz=0;iz<d;iz++) for(int ix=0;ix<w;ix++){
                int k=iz*w+ix; if(seen[k]) continue;
                float sum=0f; int n=0;
                if(ix>0&&seen[k-1]){sum+=grid[k-1];n++;}
                if(ix<w-1&&seen[k+1]){sum+=grid[k+1];n++;}
                if(iz>0&&seen[k-w]){sum+=grid[k-w];n++;}
                if(iz<d-1&&seen[k+w]){sum+=grid[k+w];n++;}
                if(n>0){grid[k]=sum/n;seen[k]=true;}
            }
        terrainH=grid; terrainW=w; terrainD=d;
        float mn=1e9f,mx=-1e9f; foreach(var v in grid){mn=Mathf.Min(mn,v);mx=Mathf.Max(mx,v);}
        if(mn==0f&&mx==0f&&previous!=null){ terrainH=previous; terrainW=pw; terrainD=pd; Debug.Log("[TKTERRAIN] flat arena ignored, keeping real terrain grid"); return; }
        Debug.Log("[TKTERRAIN] grid "+w+"x"+d+" h "+mn.ToString("F2")+".."+mx.ToString("F2")
            +" at40,0="+TerrainHeightAt(40f,0f).ToString("F2")+" at0,-58="+TerrainHeightAt(0f,-58f).ToString("F2"));
    }
    // ================= ground height: the file, not the mesh =================
    // v3.9.8: the ground the player sees and the ground the code believed in were two different
    // things. RegisterTerrainMesh reads mesh.vertices, and terrain.fbx.meta carries isReadable: 0,
    // so that grid comes back empty and TerrainHeightAt returned 0 - every unit stood at y=0 under
    // a surface that rises over a metre. The terrain generator writes terrain_height.txt beside
    // the mesh; it is the only source that works, and it is now the first one tried.
    //
    // The values in that file are FINAL Unity world Y. The generator already applied the FBX
    // 180 degree rotation and the mesh placement (scale 0.45, offset -0.12). Nothing is applied
    // here: no rotation, no scale, no ground_z. Compensating twice is the way to bury the map.
    //
    // Format: lines starting with '#' are comments; the first other line is
    // "minX minZ step cols rows"; then `rows` lines of `cols` values, row 0 at z=minZ, x ascending.
    static float[] hfVals; static float hfMinX, hfMinZ, hfStep; static int hfCols, hfRows;
    public static bool HeightFromFile { get { return hfVals!=null; } }
    static bool hfTried; static bool hfTenBase; // mode the loaded file belongs to
    static void LoadHeightFile()
    {
        // Instinct 188306: ten-base gets its OWN terrain variant; the shared
        // 1v1/menu asset is never overwritten. Until the variant files are
        // installed (RAM/Blender gate) ten-base falls back to the shared
        // height file, exactly as today, and says so in the log.
        bool ten=TenBaseActive;
        if(hfTried&&hfTenBase==ten) return;
        hfTried=true; hfTenBase=ten; hfVals=null;
        // 2026-12-28 (Kesho): 94k float parses at load is a stutter on a phone before it is
        // anything else, so the heights are packed. Format: "TKHF", version byte, three reserved,
        // minX/minZ/step as float32, cols/rows as uint16, then cols*rows int16 millimetres,
        // row-major, z ascending, x ascending. Reading it is a byte walk, not a parse.
        var bin=ten?Resources.Load<TextAsset>("Textures/terrain_height_tenbase"):null;
        if(bin==null) bin=Resources.Load<TextAsset>("Textures/terrain_height");
        if(bin!=null&&bin.bytes!=null&&bin.bytes.Length>=24&&
           bin.bytes[0]=='T'&&bin.bytes[1]=='K'&&bin.bytes[2]=='H'&&bin.bytes[3]=='F'){
            var b=bin.bytes;
            hfMinX=System.BitConverter.ToSingle(b,8);
            hfMinZ=System.BitConverter.ToSingle(b,12);
            hfStep=System.BitConverter.ToSingle(b,16);
            hfCols=System.BitConverter.ToUInt16(b,20);
            hfRows=System.BitConverter.ToUInt16(b,22);
            int need=24+hfCols*hfRows*2;
            if(hfStep<=0f||hfCols<2||hfRows<2||b.Length<need){
                Debug.LogError("[TKHEIGHT] terrain_height.bytes is out of range or short: cols="+hfCols+
                    " rows="+hfRows+" step="+hfStep.ToString("0.##")+" bytes="+b.Length+" need="+need+
                    ". Ground height is unknown and units will stand at y=0.");
                return;
            }
            var packed=new float[hfCols*hfRows];
            for(int i=0;i<packed.Length;i++) packed[i]=System.BitConverter.ToInt16(b,24+i*2)*0.001f;
            hfVals=packed;
            float pmn=1e9f,pmx=-1e9f; foreach(var h in packed){ if(h<pmn)pmn=h; if(h>pmx)pmx=h; }
            Debug.Log("[TKHEIGHT] ground height from terrain_height.bytes: "+hfCols+"x"+hfRows+" step "+
                hfStep.ToString("0.##")+" m, int16 mm, "+b.Length+" bytes, world Y "+pmn.ToString("F2")+".."+pmx.ToString("F2"));
            return;
        }
        var ta=ten?Resources.Load<TextAsset>("Textures/terrain_height_tenbase"):null;
        if(ten&&ta==null) Debug.Log("[TKHEIGHT] terrain_height_tenbase not installed yet; ten-base using shared terrain_height (fallback, 188306)");
        if(ta==null) ta=Resources.Load<TextAsset>("Textures/terrain_height");
        if(ta==null){
            Debug.LogError("[TKHEIGHT] Resources/Textures/terrain_height.txt is MISSING. Ground height is "
                +"unknown, so units stand at y=0 under the drawn surface - the exact silent failure this "
                +"file exists to stop. Expected format: '#' comments, then \"minX minZ step cols rows\", "
                +"then rows*cols values of final Unity world Y.");
            return;
        }
        var lines=new List<string>();
        foreach(var raw in ta.text.Split('\n')){
            var line=raw.Trim();
            if(line.Length==0||line[0]=='#') continue;
            lines.Add(line);
        }
        if(lines.Count<2){ Debug.LogError("[TKHEIGHT] terrain_height.txt has no data rows."); return; }
        var head=lines[0].Split(new[]{' ','\t'},System.StringSplitOptions.RemoveEmptyEntries);
        if(head.Length<5){ Debug.LogError("[TKHEIGHT] terrain_height.txt header is not \"minX minZ step cols rows\": "+lines[0]); return; }
        var inv=System.Globalization.CultureInfo.InvariantCulture;
        if(!float.TryParse(head[0],System.Globalization.NumberStyles.Float,inv,out hfMinX)
         ||!float.TryParse(head[1],System.Globalization.NumberStyles.Float,inv,out hfMinZ)
         ||!float.TryParse(head[2],System.Globalization.NumberStyles.Float,inv,out hfStep)
         ||!int.TryParse(head[3],out hfCols)||!int.TryParse(head[4],out hfRows)){
            Debug.LogError("[TKHEIGHT] terrain_height.txt header does not parse: "+lines[0]); return; }
        if(hfStep<=0f||hfCols<2||hfRows<2){ Debug.LogError("[TKHEIGHT] terrain_height.txt header is out of range: "+lines[0]); return; }
        if(lines.Count-1<hfRows){
            Debug.LogError("[TKHEIGHT] terrain_height.txt is SHORT: header says "+hfRows+" rows, the file has "+(lines.Count-1)+".");
            return; }
        var vals=new float[hfCols*hfRows];
        for(int r=0;r<hfRows;r++){
            var cells=lines[r+1].Split(new[]{' ','\t'},System.StringSplitOptions.RemoveEmptyEntries);
            if(cells.Length<hfCols){
                Debug.LogError("[TKHEIGHT] terrain_height.txt row "+r+" has "+cells.Length+" values, header says "+hfCols+".");
                return; }
            for(int c=0;c<hfCols;c++){
                if(!float.TryParse(cells[c],System.Globalization.NumberStyles.Float,inv,out vals[r*hfCols+c])){
                    Debug.LogError("[TKHEIGHT] terrain_height.txt row "+r+" col "+c+" is not a number: "+cells[c]);
                    return; }
            }
        }
        hfVals=vals;
        float mn=1e9f,mx=-1e9f; foreach(var v in hfVals){mn=Mathf.Min(mn,v);mx=Mathf.Max(mx,v);}
        if(mx-mn<0.0005f)
            Debug.LogError("[TKHEIGHT] terrain_height.txt is FLAT ("+mn.ToString("F3")+".."+mx.ToString("F3")+"). Every unit will stand on one plane; the generator did not read a real height map.");
        else
            Debug.Log("[TKHEIGHT] ground height from terrain_height.txt: "+hfCols+"x"+hfRows+" step "+hfStep.ToString("0.##")
                +" m, world Y "+mn.ToString("F2")+".."+mx.ToString("F2")+", "+(hfCols*hfRows)+" samples");
    }
    // 2026-12-28 (parent's call): the survey's reference is the height file itself, not a
    // collider ray. The built player has no terrain collider and its terrain mesh is unreadable,
    // so a ray answers nothing at all - which is why CHECK2 reported NO_TERRAIN_HIT for every
    // point and could not fail. This returns the nearest RAW sample in the file, so a check
    // against it catches a wrong header, a transposed grid or a clamped edge; it is the data the
    // mesh was built from, read directly.
    public static bool RawFileHeightAt(float x,float z,out float y)
    {
        y=0f;
        if(!hfTried||hfTenBase!=TenBaseActive) LoadHeightFile();
        if(hfVals==null) return false;
        int ix=Mathf.Clamp(Mathf.RoundToInt((x-hfMinX)/hfStep),0,hfCols-1);
        int iz=Mathf.Clamp(Mathf.RoundToInt((z-hfMinZ)/hfStep),0,hfRows-1);
        y=hfVals[iz*hfCols+ix];
        return true;
    }
    // the grid's own step, for callers that have to reason about quantization rather than guess
    public static float HeightFileStep{ get{ if(!hfTried||hfTenBase!=TenBaseActive) LoadHeightFile(); return hfStep; } }
    // the bridge lifts the walkable ground over the file height on its lane, by design
    public static bool OnBridgeLane(float x,float z){
        if(TenBaseActive) return false;
        float bx=Mathf.Abs(x+BridgeX)<Mathf.Abs(x-BridgeX)?-BridgeX:BridgeX;
        return Mathf.Abs(x-bx)<=2.7f&&Mathf.Abs(z)<=19f;
    }
    // Bilinear over the file grid, clamped at the edges. No compensation of any kind.
    static float HeightFromFileAt(float x,float z)
    {
        float fx=(x-hfMinX)/hfStep, fz=(z-hfMinZ)/hfStep;
        fx=Mathf.Clamp(fx,0f,hfCols-1.001f); fz=Mathf.Clamp(fz,0f,hfRows-1.001f);
        int ix=(int)fx, iz=(int)fz; float tx=fx-ix, tz=fz-iz;
        int k=iz*hfCols+ix;
        float a=hfVals[k], b=hfVals[k+1], c=hfVals[k+hfCols], d=hfVals[k+hfCols+1];
        return Mathf.Lerp(Mathf.Lerp(a,b,tx),Mathf.Lerp(c,d,tx),tz);
    }
    static bool meshHeightWarned;
    public static float TerrainHeightAt(float x,float z)
    {
        if(!hfTried||hfTenBase!=TenBaseActive) LoadHeightFile();
        if(hfVals!=null) return HeightFromFileAt(x,z);
        // fallback: the mesh grid. Empty whenever the terrain model is not readable, which it is not.
        if(terrainH==null){
            if(!meshHeightWarned){
                meshHeightWarned=true;
                Debug.LogError("[TKHEIGHT] no ground height source at all: terrain_height.txt failed to load and the "
                    +"terrain mesh grid is empty (the model is not readable). Every unit is standing at y=0.");
            }
            return 0f;
        }
        const float step=0.6f;
        float fx=Mathf.Clamp((x+MapHalfX)/step,0f,terrainW-1.001f);
        float fz=Mathf.Clamp((z+MapHalfZ)/step,0f,terrainD-1.001f);
        int ix=(int)fx, iz=(int)fz; float tx=fx-ix, tz=fz-iz;
        int k=iz*terrainW+ix;
        float a=terrainH[k], b=terrainH[k+1], c=terrainH[k+terrainW], dd=terrainH[k+terrainW+1];
        return Mathf.Lerp(Mathf.Lerp(a,b,tx),Mathf.Lerp(c,dd,tx),tz);
    }
    // v3.9.8: the lowest ground under a building footprint, on a 5x5 sweep. The four corners alone
    // are not enough: the height field is bilinear on a 0.6 m mesh, so a footprint wider than one
    // cell can have its lowest point at an interior cell corner. 25 samples once per building is
    // nothing. `variation` is how much the ground moves across the footprint, which is exactly how
    // deep the uphill side gets buried when the building sits flat at the low corner.
    public static float GroundUnderFootprint(float x,float z,float halfX,float halfZ,out float variation)
    {
        float lo=TerrainHeightAt(x,z), hi=lo;
        for(int i=0;i<5;i++){
            float px=x+Mathf.Lerp(-halfX,halfX,i/4f);
            for(int j=0;j<5;j++){
                float pz=z+Mathf.Lerp(-halfZ,halfZ,j/4f);
                float h=TerrainHeightAt(px,pz);
                if(h<lo) lo=h;
                if(h>hi) hi=h;
            }
        }
        variation=hi-lo;
        return lo;
    }
    public static float GroundHeightAt(float x,float z)
    {
        float ground=TerrainHeightAt(x,z);
        float bx=Mathf.Abs(x+BridgeX)<Mathf.Abs(x-BridgeX)?-BridgeX:BridgeX;
        // BridgeDeckY is 0 off the lane; max() there would lift the river bed to 0.
        if(!TenBaseActive&&Mathf.Abs(x-bx)<=2.7f&&Mathf.Abs(z)<=19f) return Mathf.Max(ground,BridgeDeckY(x,z));
        return ground;
    }
    public static float BridgeDeckY(float x,float z){
        float bx=Mathf.Abs(x+BridgeX)<Mathf.Abs(x-BridgeX)?-BridgeX:BridgeX;
        if(Mathf.Abs(x-bx)>2.7f||Mathf.Abs(z)>19f) return 0f;
        float t=Mathf.Clamp01(1f-Mathf.Abs(z)/19f);
        return 4.6f*t*t*(3f-2f*t); // smooth arch + ramps to y=0 at |z|=19, ships pass underneath
    }
    void ClampToLand(Entity e){
        var p=e.transform.position;
        // gfx4b (186125): garrison archers stand ON the tower top.
        // SendArchersToTower placed them at tower.Pos.y+4.6, but this
        // clamp ran every frame and forced y back to terrain, so they
        // sank inside the tower (stage E measured unitY=-0.23, gap 4.83)
        // on top of the old ring/renderer hide. Hold the top here.
        if(e.garrisonTower!=null){
            if(e.garrisonTower.Alive){
                // scale-fix: on the measured tower top (14 m archertower;
                // fixed 4.6 m was inside the tower)
                float topY=e.garrisonTower.platformY>0.1f?e.garrisonTower.platformY
                                                          :GameBootstrap.ArcherTowerPlatformY(e.garrisonTower.civ);
                p.y=e.garrisonTower.Pos.y+topY; e.groundY=p.y;
                e.groundFrame=Time.frameCount;
                e.transform.position=p; e.prevPos=p; return;
            }
            e.garrisonTower=null; // tower fell: fall through to ground
        }
        if(e.kind=="dragon"){ // single smooth hover source, no bobbing fight
            float targetY=5.5f+Mathf.Sin(e.gaitPhase)*0.14f;
            e.groundY=e.groundFrame<0?targetY:Mathf.MoveTowards(e.groundY,targetY,1.2f*Time.deltaTime*speedMul+0.001f);
            e.groundFrame=Time.frameCount;
            p.y=e.groundY; e.transform.position=p; e.prevPos=p; return; }
        // v2.3 rail guard: nobody steps sideways onto/off the raised deck.
        // Entry/exit only at the ramp feet where the deck meets the ground.
        {
            float bx=Mathf.Abs(p.x+BridgeX)<Mathf.Abs(p.x-BridgeX)?-BridgeX:BridgeX;
            float deckH=BridgeDeckY(bx,p.z);
            if(!IsTenBase&&deckH>0.4f && Mathf.Abs(p.z)<18.5f && e.prevPos!=Vector3.zero){
                float prevDx=e.prevPos.x-bx, dx=p.x-bx;
                if(Mathf.Abs(prevDx)>2.7f && Mathf.Abs(dx)<=2.7f)
                    p.x=bx+Mathf.Sign(prevDx)*2.78f;              // blocked by the rail, stays below/beside
                else if(Mathf.Abs(prevDx)<=2.7f && Mathf.Abs(dx)>2.3f)
                    p.x=bx+Mathf.Clamp(dx,-2.3f,2.3f);            // stays between the rails on deck
            }
        }
        // ground height is continuous: y approaches the deck/ground height
        // at a bounded rate (legit ramp slope needs <0.9/s), so no teleport
        // snap even if a push-out moves a unit across the lane boundary.
        if(e.kind=="ship"){ p.y=Mathf.MoveTowards(p.y,0.1f,Time.deltaTime*speedMul*0.6f); } // eased, never snapped; v3.9 Muse: dt is not in scope here
        else if(e.groundFrame!=Time.frameCount){
            float targetY=GroundHeightAt(p.x,p.z);
            // gfx4b: leaving a garrison (tower fell / released) - groundY
            // is still tower-top height; snap down instead of floating
            // down at 1.5 m/s. Deck units are safe: targetY includes deck.
            if(e.groundY-targetY>2f) e.groundY=targetY;
            if(e.groundFrame<0){ e.groundY=targetY; } // first clamp: snap to surface, never rise through deck/ground
            else {
            float maxStep=Mathf.Max(0.02f,1.5f*Time.deltaTime*speedMul);
            e.groundY=Mathf.MoveTowards(e.groundY,targetY,maxStep); }
            e.groundFrame=Time.frameCount;
            p.y=e.groundY;
        } else p.y=e.groundY;
        p.x=Mathf.Clamp(p.x,-(MapHalfX-3.5f),MapHalfX-3.5f); p.z=Mathf.Clamp(p.z,-(MapHalfZ-3.5f),MapHalfZ-3.5f);
        if(e.kind!="ship"&&Mathf.Abs(p.z)<RiverHalfNow){ // 0 in ten-base
            float bx=Mathf.Abs(p.x+BridgeX)<Mathf.Abs(p.x-BridgeX)?-BridgeX:BridgeX;
            if(Mathf.Abs(p.x-bx)<=3.1f) p.x=Mathf.Clamp(p.x,bx-2.25f,bx+2.25f); // between marble rails
            else p.z=p.z>=0?RiverHalf:-RiverHalf; // pushed to bank, never into water
        }
        // v2.7: the medic was created without a def, so it walked through every
        // rock and building. Every unit collides now; ships still do not.
        bool combat=(e.isUnit&&e.kind!="ship")||e.def!=null;
        if(combat&&!e.inHospital&&e.garrisonTower==null){
            for(int pass=0;pass<2;pass++)
            foreach(var b in entities){
                if(b.isUnit||!b.Alive) continue;
                p=PushOutOfBuilding(p,b,e.radius*0.8f,e.prevPos,e.prevPos!=Vector3.zero,e);
            }
            foreach(var o in obstacles){
                float rr=o.w+e.radius*0.7f;
                float dx=p.x-o.x, dz=p.z-o.z;
                if(dx>rr||dx<-rr||dz>rr||dz<-rr) continue;
                float d2=dx*dx+dz*dz;
                if(d2<rr*rr){ float d=Mathf.Sqrt(d2);
                    if(d<0.01f){ dx=(e.slot%2==0)?1f:-1f; dz=0.35f; d=Mathf.Sqrt(dx*dx+dz*dz); } // dead centre: still pushed out
                    p.x=o.x+dx/d*rr; p.z=o.z+dz/d*rr; }
            }
            // re-apply river rule after building push-out
            if(Mathf.Abs(p.z)<RiverHalfNow){ // re-apply river rule (off in ten-base)
                float bx=Mathf.Abs(p.x+BridgeX)<Mathf.Abs(p.x-BridgeX)?-BridgeX:BridgeX;
                if(Mathf.Abs(p.x-bx)<=3.1f) p.x=Mathf.Clamp(p.x,bx-2.25f,bx+2.25f);
                else p.z=p.z>=0?RiverHalf:-RiverHalf;
            }
        }
        // Instinct 186445#4: y was sampled BEFORE the building/obstacle
        // push-outs above moved x/z, so a unit pushed onto higher ground
        // stayed buried by the height difference. Re-sample at the final
        // x/z: rise at once to the surface (never under it), descend at
        // the old bounded rate. Note the base plateau surface itself is
        // y=-0.12 (terrain mesh offset), so standing ON it is y=-0.12.
        if(e.kind!="ship"&&e.kind!="dragon"&&e.garrisonTower==null){
            float surfY=GroundHeightAt(p.x,p.z);
            if(p.y<surfY){ e.groundY=surfY; p.y=surfY; }
        }
        e.transform.position=p;
        e.prevPos=p;
    }
    // v2.7: an order whose target sits inside a rock or a building used to walk
    // into it, get pushed out, and never arrive, so the order ran forever. The
    // destination is resolved to the nearest point outside the blocking circle,
    // which means the unit arrives at the edge and the order completes.
    Vector3 ResolveDest(Entity e,Vector3 dest)
    {
        foreach(var o in obstacles){
            float rr=o.w+e.radius+0.25f;
            float dx=dest.x-o.x, dz=dest.z-o.z;
            if(dx*dx+dz*dz>=rr*rr) continue;
            float m=Mathf.Sqrt(dx*dx+dz*dz);
            if(m<0.01f){ dx=0f; dz=1f; m=1f; }
            dest.x=o.x+dx/m*rr; dest.z=o.z+dz/m*rr;
        }
        foreach(var bb in entities){
            if(bb.isUnit||!bb.Alive) continue;
            dest=PushOutOfBuilding(dest,bb,e.radius+0.25f,e.Pos,true,e);
        }
        return dest;
    }
    // The walkers that take a route. Combat units are not here: a battalion already holds its own
    // path, and giving it a second one would be two answers to one question. These are the units
    // whose whole job is to arrive somewhere - the woodcutter Kesho named is the first of them.
    static readonly System.Collections.Generic.HashSet<string> RouteKinds=
        new System.Collections.Generic.HashSet<string>{"lumberjack","miner","cook","fisherman","spy","builder","hunter"};
    void MoveToward(Entity e,Vector3 dest,float dt,float speedBoost=1f)
    {
        dest=RouteDest(e,dest);
        Vector3 d=dest-e.Pos; d.y=0;
        if(d.magnitude<6f){ dest=ResolveDest(e,dest); d=dest-e.Pos; d.y=0; }
        if(d.magnitude<0.05f){
            e.vel=Vector3.Lerp(e.vel,Vector3.zero,Mathf.Min(1f,dt*6f));
            e.transform.position+=e.vel*dt;
            e.SetAnim(0); return;
        }
        // v2.4 pathfinding steering (Adam: soldier stuck walking into a
        // rock instead of finding a free path): look ahead along the desired
        // direction; any rock/tree/building blocking the line adds a
        // tangential steer around it (consistent side per unit, no jitter),
        // plus a stuck detector that sidesteps if progress stalls.
        // A held route replaces the straight line for the walkers that hold one. The goal is compared
        // every frame and the route is dropped the moment the goal moves more than a metre, so a unit
        // never walks last minute's route to this minute's target.
        if(e.routePath!=null){
            if(Vector3.Distance(e.routeGoal,dest)>1.0f){ e.routePath=null; }
            else if(e.routeIx<e.routePath.Count){
                Vector3 wp=e.routePath[e.routeIx];
                float dwp=Vector3.Distance(e.Pos,wp);
                // advance on nearest approach, before or after the step: a unit circling a waypoint is
                // inside it at the end of every other frame and outside at the start, and a start-only
                // test never fires (run 52979575919 held the index at 3 of 79 for a whole minute).
                if(dwp<1.3f&&e.routeIx<e.routePath.Count-1){ e.routeIx++; wp=e.routePath[e.routeIx]; dwp=Vector3.Distance(e.Pos,wp); }
                if(e.routeIx>=e.routePath.Count-1&&dwp<1.3f) e.routePath=null; // end of the route
                else { dest=wp; d=dest-e.Pos; d.y=0; if(d.magnitude<0.02f) d=Vector3.forward*0.02f; }
            } else e.routePath=null;
        }
        Vector3 desired=d.normalized;
        // v2.7: a flow field, when the order has one, replaces the straight line.
        // No field means exactly the behaviour that shipped before this patch.
        if(nav!=null&&e.hasOrder&&!e.attackOrder&&d.magnitude>3f){
            Vector3 nd=nav.DirFor(e.Pos,dest,e.team);
            if(nd.sqrMagnitude>0.001f) desired=nd.normalized;
        }
        if(e.kind!="dragon"&&e.kind!="ship"){
            if(e.avoidSide==0f) e.avoidSide=((e.slot>=0?e.slot:(int)(e.Pos.x*10f+e.Pos.z))%2==0)?1f:-1f;
            Vector3 steer=Vector3.zero;
            System.Action<Vector3,float> avoid=(oPos,oRad)=>{
                Vector3 to=oPos-e.Pos; to.y=0;
                float dist=to.magnitude;
                float look=oRad+2.6f;
                if(dist>look||dist<0.01f) return;
                float ahead=Vector3.Dot(to.normalized,desired);
                if(ahead<0.35f) return; // only what's in front blocks the path
                float lateral=Mathf.Abs(to.x*desired.z-to.z*desired.x);
                float clear=oRad+e.radius+0.35f;
                if(lateral>clear) return; // path already passes clear of it
                Vector3 tangent=new Vector3(-desired.z,0,desired.x)*e.avoidSide;
                float strength=(1f-dist/look)*(1f-lateral/Mathf.Max(clear,0.01f));
                steer+=tangent*strength*1.6f + (-to.normalized)*strength*0.35f;
            };
            foreach(var o in obstacles) avoid(new Vector3(o.x,0,o.z),o.w);
            foreach(var bb in entities){
                if(bb.isUnit||!bb.Alive) continue;
                if(GatePassableFor(e,bb)) continue; // 188306: walk through own gate, do not steer around it
                if(SurfaceDistance(dest,bb)<0.6f) continue; // destination building: approach its wall
                avoid(ClosestPointOnBuilding(e.Pos,bb),0.2f);
            }
            // stuck? barely moved while far from dest -> commit to a sidestep
            e.stuckT+=dt;
            if(e.stuckT>0.9f){
                if(Vector3.Distance(e.Pos,e.stuckPos)<0.35f&&d.magnitude>2.2f){
                    // v2.7: flipping sides forever was a guess with no memory.
                    // Three tries, then stop thrashing and let the flow field
                    // (or the resolve below) find a way. A unit that is truly
                    // boxed in now stands still instead of vibrating.
                    e.stuckN++;
                    if(e.stuckN<=3){
                        e.avoidSide=-e.avoidSide;
                        steer+=new Vector3(-desired.z,0,desired.x)*e.avoidSide*2.2f;
                    } else if(RouteKinds.Contains(e.kind) && e.routePath==null && !e.routeGaveUp){
                        // The three sidesteps failed: this is the "stops when something appears" case
                        // Kesho named. Ask the grid for a real route. The ask is throttled to one per
                        // half second per unit and only ever happens from here - a unit on a clear
                        // line never reaches this branch, so it never asks and never gives up.
                        e.routeReqT-=dt;
                        if(e.routeReqT<=0f){
                            e.routeReqT=0.5f;
                            var rp=FindPathRaw(e.Pos,dest,e.team);
                            if(rp!=null&&rp.Count>=2){
                                e.routePath=rp; e.routeIx=0; e.routeGoal=dest; e.stuckN=0; e.routeTries=0;
                                Debug.Log("[TKROUTE] request kind="+e.kind+" team="+e.team+" points="+rp.Count+
                                          " from="+e.Pos.x.ToString("F1")+","+e.Pos.z.ToString("F1")+
                                          " goal="+dest.x.ToString("F1")+","+dest.z.ToString("F1"));
                            } else {
                                // A query that comes back with nothing is not a try: the grid is rebuilt
                                // when a building lands, so the next ask can succeed. Only four asks.
                                e.routeTries++;
                                if(e.routeTries>=4){
                                    e.routeGaveUp=true;
                                    Debug.Log("[TKROUTE] GAVE UP kind="+e.kind+" team="+e.team+" asks=4"+
                                              " at="+e.Pos.x.ToString("F1")+","+e.Pos.z.ToString("F1")+
                                              " goal="+dest.x.ToString("F1")+","+dest.z.ToString("F1")+
                                              " - standing still rather than thrashing");
                                }
                            }
                        }
                    }
                } else { e.stuckN=0; e.routeGaveUp=false; } // it moved: forget the failures and the latch
                e.stuckT=0f; e.stuckPos=e.Pos;
            }
            if(steer.sqrMagnitude>0.001f)
                desired=(desired+steer).normalized;
        }
        // smooth acceleration/deceleration, no snapping (animation fluidity)
        float teamSpd=(e.team==0||e.team==1)?supplySpd[e.team]:1f; // starving army walks slower
        float targetSpeed=e.speed*e.speedVar*speedBoost*teamSpd*Mathf.Clamp01(d.magnitude/2.6f+0.18f); // 188622: +-3% per soldier
        Vector3 targetVel=desired*targetSpeed;
        // steering with limited turn rate: units arc into turns, never snap
        float maxDelta=(1.1f+e.speed*0.75f)*dt; // gentle acceleration, no dashing
        e.vel=Vector3.MoveTowards(e.vel,targetVel,maxDelta);
        e.transform.position += e.vel*dt;
        // keep in arena, river only on bridges
        ClampToLand(e);
        // dragon hover y: ClampToLand only (single source, v2.3)
        // splash foam at bridge banks while crossing
        e.splashT-=dt;
        if(!IsTenBase&&e.kind!="dragon"&&Mathf.Abs(e.Pos.z)>RiverHalf-1.2f&&Mathf.Abs(e.Pos.z)<RiverHalf+0.6f&&
           Mathf.Abs(Mathf.Abs(e.Pos.x)-BridgeX)<1.8f&&e.vel.magnitude>0.8f&&e.splashT<=0){
            e.splashT=0.28f;
            SplashFx(e.Pos+new Vector3(0,0.15f,0),12);
        }
        FaceToward(e,e.Pos+e.vel,dt);
        e.SetAnim(1);
        if(e.anim!=null) e.anim.speed=Mathf.Clamp(e.vel.magnitude/Mathf.Max(0.1f,e.speed),0.35f,1.15f)*e.gaitRate; // stride matched, no sliding; 188457: x own gait rate so legs/arms stop rising together
    }
    void FaceToward(Entity e,Vector3 dest,float dt)
    {
        Vector3 d=dest-e.Pos; d.y=0;
        if(d.sqrMagnitude<0.001f) return;
        var target=Quaternion.LookRotation(d);
        // v2.2 Adam: horse looked like it walked backwards — facing lagged the
        // velocity at bridge waypoints. Cavalry turns fast, and any unit whose
        // facing is >100deg off its travel direction snaps round quickly, so
        // the head always leads the movement.
        float rate=IsCavalry(e.kind)?11f:7.5f;
        if(Vector3.Dot(e.transform.forward,d.normalized)<-0.17f) rate=Mathf.Max(rate,14f);
        e.transform.rotation=Quaternion.Slerp(e.transform.rotation,target,Mathf.Min(1f,dt*rate));
    }

    void UpdateTowers(float dt)
    {
        foreach(var e in entities){
            if(e.isUnit||!e.Alive||e.dmg<=0||e.constructT>0) continue; // 187512: a scaffold does not shoot
            if(IsFrozen(e)) continue; // Instinct 188278#5: frozen buildings do not shoot
            if(e.kind=="king"&&KingShielded(e)) continue; // seated, shielded, waiting
            e.attackCd-=dt;
            Entity best=null; float bestD=1e9f;
            foreach(var o in entities){
                if(o.team==e.team||!o.Alive||!o.isUnit) continue;
                float d=Vector3.Distance(e.Pos,o.Pos);
                if(d<e.range&&d<bestD){best=o;bestD=d;}
            }
            if(best!=null&&e.attackCd<=0){
                e.attackCd=e.rate;
                if(e.kind=="king"){
                    // final boss: sceptre slam — heavy AoE around the throne
                    e.SetAnim(2);
                    bool magic = CivOf(e.team)==1;
                    var targets=new List<Entity>();
                    foreach(var o in entities)
                        if(o.team!=e.team&&o.Alive&&o.isUnit&&Vector3.Distance(e.Pos,o.Pos)<e.range+0.8f) targets.Add(o);
                    foreach(var o in targets) Damage(o,e.dmg,e.team);
                    Burst(e.Pos+Vector3.up*0.6f, magic?new Color(0.75f,0.35f,1f):new Color(1f,0.8f,0.25f), 42);
                    game.ShakeCamera(0.22f);
                    AudioManager.PlayId("cbt_king_slam");
                } else {
                    FireProjectile(e,best,e.dmg);
                    AudioManager.PlayId(CivOf(e.team)==1?"cbt_tower_magic":"cbt_tower_arrow");
                }
            }
        }
    }

    // Area damage around a landing shot. Same falloff and same wall rule the dragon's fireball has
    // carried since it was written, now shared so every splash in the game is one rule: the primary
    // target takes the full hit, a neighbour takes 60% of it, and a wall that is only a neighbour is
    // judged by WallDamageMultiplier on top of that. Splash never damages the neutral central castle;
    // o==t keeps an explicit attack order on it working.
    //
    // Instinct 186626 audit carried over: a wall standing beside the primary target used to take the
    // raw 0.6 splash (measured 43.903 off a 73.173 firemage hit, table says 4.390). When the primary
    // target is itself a wall, d already carries the table rate and neighbours take the plain 0.6
    // falloff of it; when it is not, a splash-neighbour wall gets the table rate on top of the falloff.
    // fk is the real attacker - a dragon's splash was once reported as "firemage" and triggered
    // firemage counters.
    //
    // Armour now reduces splash too, and magic keeps 40% of it in the sum (Kesho via main,
    // 2026-12-31 07:51 EET). The primary target is skipped: its d already came out of AttackDamage.
    void SplashDamage(Entity t,float d,int team,string fk,Entity from,float radius)
    {
        var splash=new List<Entity>();
        foreach(var o in entities)
            if(o.team!=team&&o.Alive&&(o==t||o.kind!="centralcastle")&&Vector3.Distance(t.Pos,o.Pos)<radius) splash.Add(o);
        bool primaryWall=!t.isUnit&&t.kind=="wall";
        foreach(var o in splash){
            float amt=o==t?d:d*0.6f;
            if(o!=t&&!primaryWall&&!o.isUnit&&o.kind=="wall")
                amt*=WallDamageMultiplier(fk);
            if(o!=t&&o.isUnit&&o.dr>0f)
                amt*=1f-((from!=null&&from.magic)?o.dr*0.6f:o.dr);
            Damage(o,amt,team,fk,from);
        }
    }

    void FireProjectile(Entity from,Entity to,float dmg)
    {
        // the catapult's throw arm swings as the shot leaves (Kesho, 2026-12-29)
        if(from!=null&&(from.kind=="catapult"||from.kind=="darkcatapult")&&from.idle!=null) from.idle.ThrowPulse();
        var go=new GameObject("Projectile");
        go.transform.SetParent(world,false);
        Vector3 start=from.Pos+Vector3.up*(from.isUnit?1.35f:2.6f);
        go.transform.position=start;
        bool magic = CivOf(from.team)==1;
        bool fire = from.kind=="firemage"||from.kind=="dragon";
        GameObject arrow=null;
        if(magic){
            // glowing energy orb (fireball for the fire mage)
            arrow=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(arrow.GetComponent<Collider>());
            arrow.transform.SetParent(go.transform,false);
            arrow.transform.localScale=Vector3.one*(from.kind=="dragon"?0.85f:fire?0.55f:0.34f);
            arrow.GetComponent<MeshRenderer>().sharedMaterial=Entity.QuadMaterial(
                fire?new Color(1f,0.45f,0.1f):new Color(0.75f,0.4f,1f)); // 186658: was a leaked material per shot
            arrow.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        } else {
            arrow=Models.Spawn("arrow",go.transform,Vector3.zero,0,1.4f);
        }
        if(arrow==null){
            var cap=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(go.transform,false);
            cap.transform.localScale=new Vector3(0.09f,0.35f,0.09f);
            cap.transform.localRotation=Quaternion.Euler(90,0,0);
            cap.GetComponent<MeshRenderer>().sharedMaterial=Entity.QuadMaterial(UiFactory.Gold);
        }
        // glowing trail behind every projectile
        var trail=go.AddComponent<TrailRenderer>();
        trail.time=fire?0.42f:0.30f;
        trail.startWidth=from.kind=="dragon"?0.55f:fire?0.34f:0.13f;
        trail.endWidth=0.01f;
        trail.material=FxMat();
        Color tc=fire?new Color(1f,0.5f,0.12f,0.85f):magic?new Color(0.75f,0.4f,1f,0.8f):new Color(1f,0.9f,0.6f,0.55f);
        trail.startColor=tc; trail.endColor=new Color(tc.r,tc.g,tc.b,0f);
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // Wizard effects v1 (Echo, approved via main 2026-12-30 10:51 EET) were installed but nothing
        // in the game ever spawned them - only the proof harness did. Kesho asked why the mage casts
        // and nothing plays (main, 2026-12-30 17:32 EET), so the three states are wired to the real
        // attack path here: the cast in the hand as the shot leaves, the projectile riding the shot
        // in flight, and the impact where it lands (in Projectile.Update).
        bool wizard = from.kind=="firemage" || from.kind=="magicarcher";
        if(wizard){
            Vector3 hand = start + (to.Pos-start).normalized*0.35f;
            WizardFx.Spawn(WizardFxInstance.Kind.Cast, hand, Quaternion.LookRotation((to.Pos-start).normalized), null);
            // the flying model rides the projectile object, so it turns and lands with the shot
            WizardFx.Spawn(WizardFxInstance.Kind.Projectile, start, go.transform.rotation, go.transform);
        }
        if(from.kind=="dragon") FireCone(start,to.Pos+Vector3.up*1f);
        else if(from.kind=="ship"){ Burst(start,new Color(1f,0.72f,0.32f),16);
            FxLayer(start+Vector3.up*0.2f,new Color(0.85f,0.85f,0.88f,0.6f),12,1.6f,0.4f,1.2f,-0.3f,
                    ParticleSystemShapeType.Sphere,0.3f); } // cannon muzzle flash + smoke
        else if(magic) MagicSwirl(start,new Color(0.75f,0.4f,1f),14);
        lastFireDist=Vector3.Distance(new Vector3(from.Pos.x,0,from.Pos.z),new Vector3(to.Pos.x,0,to.Pos.z));
        lastFireFrom=from; lastFireTarget=to;
        var p=go.AddComponent<Projectile>();
        p.target=to; p.dmg=dmg; p.team=from.team; p.fromKind=from.kind; p.from=start;
        p.dur=Mathf.Clamp(Vector3.Distance(start,to.Pos)/11f,0.22f,0.7f);
        p.wizardFx=wizard;
        if(fire){
            // exploding fireball: splash damage around the impact. The radius is the shooter's own
            // splashRadius when the table gives it one, and the dragon's long-standing 1.7 m when it
            // does not (Kesho via main, 2026-12-31 07:42 EET: the radius is a parameter, not a constant).
            string fk2=from.kind;
            float sr=from.splashRadius>0f?from.splashRadius:1.7f;
            p.onHit=(t,d,team)=>{
                Burst(t.Pos+Vector3.up*0.8f,new Color(1f,0.5f,0.12f),34);
                AudioManager.PlayId("cbt_fireball_burst");
                SplashDamage(t,d,team,fk2,from,sr);
            };
        } else {
            string fk=from.kind;
            bool siege=fk=="catapult"||fk=="darkcatapult";
            p.onHit=(t,d,team)=>{
                if(magic){ Burst(t.Pos+Vector3.up*1.1f,new Color(0.75f,0.4f,1f),12); MagicSwirl(t.Pos+Vector3.up*0.6f,new Color(0.8f,0.45f,1f),16); }
                if(siege) CatapultImpact(t.Pos+Vector3.up*(t.isUnit?1.0f:1.6f),d); // stone impact, scaled to the hit
                // Unit impact pack fx_v1 (Echo via main, 2026-12-30 18:56 EET): the six units that had
                // no attack impact of their own now play one, here, on the same path as the stone
                // impact and the magic bursts - not a second system. Origin is the hit point on the
                // target, which is what the pack was built around.
                if(UnitImpactFx.Has(fk))
                    UnitImpactFx.Spawn(fk,t.Pos+Vector3.up*(t.isUnit?1.0f:1.6f),
                        Quaternion.LookRotation((t.Pos-from.Pos).sqrMagnitude>0.01f?(t.Pos-from.Pos):Vector3.forward),null);
                AudioManager.PlayId(magic?"cbt_magic_cast"
                    :fk=="dragon"?"cbt_dragon_fire"
                    :(fk=="catapult"||fk=="darkcatapult")?"cbt_catapult_impact"
                    :"cbt_arrow_hit");
                // a shooter with a splashRadius in the table leaves area damage where its shot lands,
                // on the same falloff and wall rule the fireball already used (Kesho via main, 07:42 EET)
                if(from.splashRadius>0f) SplashDamage(t,d,team,fk,from,from.splashRadius);
                else Damage(t,d,team,fk,from);
            };
        }
    }

    // one place decides which impact sound an attack makes: the weapon class
    // picks the launch, the target picks the body. Adam: every boom was a
    // building collapse before this, because one cue name covered everything.
    static void PlayHitSound(Entity from,Entity target,bool ranged)
    {
        string fk=from==null?"":from.kind;
        bool siege=fk=="catapult"||fk=="darkcatapult";
        if(ranged){
            AudioManager.PlayId(siege?"cbt_catapult_launch":"cbt_arrow_shot");
            return;
        }
        if(target!=null&&!target.isUnit){ AudioManager.PlayId("cbt_melee_stone"); return; }
        if(target!=null&&(target.kind=="knight"||target.kind=="shadowknight")){ AudioManager.PlayId("cbt_melee_armor"); return; }
        AudioManager.PlayId("cbt_melee_body");
    }
    public void Damage(Entity t,float dmg,int fromTeam,string fromKind="",Entity attacker=null)
    {
        if(t!=null&&t.kind=="octo"&&t.Alive) InkBurst(t.Pos);   // ink on every hit (Kesho, 2026-12-29)
        // ground dust where the hit lands (Kesho, 2026-12-29): a siege hit throws a real cloud, a
        // blade throws a small one. The pool caps itself, so a crowded fight recycles rather than grows.
        if(t!=null) GroundDust.Puff(t.transform.position, (fromKind=="catapult"||fromKind=="darkcatapult")?1f:0.35f);
        DamageCore(t,dmg,fromTeam,fromKind,attacker);
    }
    void DamageCore(Entity t,float dmg,int fromTeam,string fromKind="",Entity attacker=null)
    {
        if(t==null||!t.Alive||over) return;
        if(fromTeam==0||fromTeam==1) dmg*=supplyDmg[fromTeam]; // starving army hits softer
        if(t.kind=="king" && KingShielded(t)){
            // gfx4b (186128): flash appears only at the hit moment.
            // Instinct 188440: every absorbed hit used to reset the
            // 0.45 s timer, so sustained fire kept the 35 m sphere on
            // permanently (Adam's balloon). Now a hit can only OPEN the
            // flash when it is closed AND its 2.5 s cooldown has run
            // out; hits while it is open or cooling down never extend
            // it. The absorb itself (burst + sound below) is unchanged
            // on every hit - this gate is visual only.
            if(t.shieldBubble!=null && !t.shieldBubble.activeSelf && t.shieldCooldownT<=0f){
                t.shieldFlashT=0.35f;
                t.shieldCooldownT=2.5f;
                t.shieldBubble.SetActive(true);
            }
            Burst(t.Pos+Vector3.up*2.2f,new Color(0.4f,0.8f,1f),6); // shield absorbs it
            AudioManager.PlayId("cbt_shield_absorb");
            return;
        }
        if(t.kind=="ship") AudioManager.PlayId("cbt_ship_hit");
        // counters: armoured knights shrug off tower arrows and resist magic
        if(t.kind=="knight"||t.kind=="shadowknight"){
            if(fromKind=="archertower") dmg*=0.45f;
            if(fromKind=="firemage"||fromKind=="magicarcher") dmg*=0.70f;
        }
        if(t.kind=="swordsman" && (fromKind=="firemage")) dmg*=1.30f; // AoE melts swarms
        t.lastHurtT=Time.time;
        if(attacker!=null&&attacker.Alive&&attacker.isUnit&&attacker.team!=t.team){
            t.lastAttacker=attacker; t.provokedUntil=Time.time+6f; // v2.6 reply to shooter
            // battalion mates nearby answer too (they saw him get shot)
            if(t.battalionId>0) foreach(var m in entities)
                if(m.battalionId==t.battalionId&&m.Alive&&m!=t&&Vector3.Distance(m.Pos,t.Pos)<8f){
                    m.lastAttacker=attacker; m.provokedUntil=Time.time+6f; }
        }
        if(t.team==0 && fromTeam==1){
            if(t.kind=="hunter") game.ShowAlert(Loc.T("bn.hunters_attacked"),t.Pos,t);
            else if(t.kind=="king") game.ShowAlert(Loc.T("bn.king_attacked"),t.Pos,t);
            else if(!t.isUnit) game.ShowAlert(Loc.T("bn.bldg_attacked"),t.Pos,t);
            // voice (Kesho 2026-12-30 07:10 EET via main): the two alarms that have a recorded
            // line. The building alarm has none, so it stays silent here.
            if(t.kind=="king") VoiceAlerts.Warn("king");
            else if(t.kind=="tower") VoiceAlerts.Warn("tower");
            else if(!t.isUnit) VoiceAlerts.Warn("building"); // the line main supplied 2026-12-30 07:33 EET
        }
        if(t.kind=="hunter" && t.Alive) t.hunterState=3; // flee to hut
        // shadow knight energy shield absorbs part of every hit
        if(t.kind=="shadowknight" && (fromKind=="firemage"||fromKind=="magicarcher")) dmg*=0.80f;
        if(t.downed && fromTeam!=t.team){ t.hp=0; Kill(t); game.RefreshBattleHud(); return; } // enemy hit while down kills
        t.hp-=dmg;
        // category 3: pooled sparks + flash + damage number + impact sound, at
        // the impact point. No GameObject is created and no clip is loaded here.
        HitFx.Impact(fromKind,t.Pos+Vector3.up*(t.isUnit?1.1f:1.6f),Mathf.RoundToInt(dmg),t.team==0,t.isUnit);
        // Instinct 188607/188610: shake on BIG hits only, judged by weapon
        // TYPE (catapult / dragon / meteor), never a damage number - the
        // numbers move with upgrades, so a threshold would drift on its
        // own. Meteor shakes at cast (BattleManager meteor, 0.45) and its
        // AoE calls Damage per target, so it is not repeated here.
        // ShakeCamera resets, never accumulates.
        if(fromKind=="catapult"||fromKind=="darkcatapult"||fromKind=="dragon")
            game.ShakeCamera(0.16f);
        if(t.hp<=0){
            // battalion soldiers fall wounded: 60s bleeding bar, medics can rescue
            bool canDown=t.isUnit && !t.downed && t.def!=null &&
                FindBuilding(t.team,"hospital")!=null;
            if(canDown){
                t.hp=1f; t.downed=true; t.bleedT=60f; t.vel=Vector3.zero; t.target=null; t.hasOrder=false;
                t.SetAnim(3);
                Burst(t.Pos+Vector3.up*0.6f,new Color(0.85f,0.15f,0.15f),16);
                AudioManager.PlayId("cbt_unit_downed");
                if(t.team==0) game.ShowBanner(Loc.T("bn.wounded_down",Loc.Seconds(Mathf.RoundToInt(t.bleedT))));
            } else { if(t.isUnit&&(fromTeam==0||fromTeam==1)&&fromTeam!=t.team) kills[fromTeam]++; Kill(t); }
            if(fromKind=="octo"){ // soul reaper steals souls: heal + strengthen per kill
                AudioManager.PlayId("cbt_soul_steal");
                foreach(var r in entities) if(r.kind=="octo"&&r.team==fromTeam&&r.Alive){
                    r.hp=Mathf.Min(r.maxHp,r.hp+70f); r.dmg+=6f;
                    Burst(r.Pos+Vector3.up*1.8f,new Color(0.55f,0.95f,0.75f),18); }
            }
        }
        game.RefreshBattleHud();
    }

    // Adam 188684-188687 via Instinct 188686: a worker dies WITH his
    // building, in the same moment - he does not stand idle (188682
    // superseded), does not continue from the castle, and does not
    // rebind to a second building of the same kind. The barracks is
    // the one exception Adam named: soldiers trained there live on.
    // Jobs covered are every workBind job (sawmill/lumberjack,
    // forge/miner, hunterhut/hunter, fishery/fisherman,
    // cookhouse/cook, hospital/medic) plus the elixirmine crew on
    // mineBind. boundDead makes the death final: no revive, no
    // rebind, no supply/label/crew count, corpse released by
    // ReleaseDead like any other.
    void KillBoundWorkers(Entity b)
    {
        if(b==null||b.isUnit||b.kind=="barracks") return; // Adam 188687: barracks exempt
        foreach(var u in SnapshotEntities()){
            if(!u.isUnit||u.boundDead) continue;
            if(u.workBind!=b&&u.mineBind!=b) continue;
            if(u.kind!="lumberjack"&&u.kind!="miner"&&u.kind!="hunter"&&
               u.kind!="fisherman"&&u.kind!="cook"&&u.kind!="medic"&&
               u.kind!="builder"&&u.kind!="spy") continue; // 188923: spy dies with his hut too
            u.boundDead=true; u.mineOrphan=false;
            if(u.carriedPatient!=null){ // medic drops his patient: visible, still downed
                var p=u.carriedPatient; u.carriedPatient=null;
                p.transform.position=u.Pos;
                if(p.model!=null) p.model.SetActive(true);
            }
            u.rescueTarget=null;
            if(u.Alive) Kill(u);
            else { u.hp=0; u.dead=true; } // already dead awaiting revive: stays dead
        }
    }

    void Kill(Entity t)
    {
        // v3.9.5 Adam: every death in the game comes through here, so the loss and the razing are
        // counted in one place. Deer and other neutral things carry team -1 and are not counted.
        if(t.team==0||t.team==1){ if(t.isUnit) losses[t.team]++; else razed[t.team]++; }
        // haptics on the events that matter, and only when the switch is on (Kesho, 2026-12-29):
        // losing one of the player's own units is a short buzz, losing a building is a longer one
        if(t.team==0) TKSettings.Buzz();
        if(t.kind=="octo") InkBurst(t.Pos);   // ink on death too (Kesho, 2026-12-29)
        t.hp=0; t.dead=true; t.deathT=0; t.vel=Vector3.zero; ClampToLand(t);
        // Garrison and hospital hide a unit's model. If it dies while hidden nothing
        // else restores it, and the corpse is never drawn: the same class of defect
        // as a unit that vanishes. Bring the model back before the death plays.
        if(t.model!=null&&!t.model.activeSelf) t.model.SetActive(true);
        // v3.9.3 Adam: a garrisoned archer who is killed must also leave the tower's count, or the
        // tower keeps the damage of an archer who is no longer standing in it.
        if(t.garrisonTower!=null){
            var gt=t.garrisonTower;
            if(gt.garrison>0){ gt.garrison--; gt.dmg=TowerBaseDamage+TowerGarrisonDamage*gt.garrison; } // 187512
            SetUnitRenderers(t,true);        // v3.9.8: a hidden garrisoned archer still dies visibly
            t.garrisonTower=null;
            RefreshGarrisonVisual(gt);       // and the next one in line takes the platform
        }
        t.inHospital=false; t.bedAt=null; t.garrisonTower=null; // 1897xx: a dead patient holds no bed
        // v3.9.3 Adam: a tower that dies lets its archers go. Before this, they stayed frozen on
        // the spot, untargetable and still eating supply, for the rest of the match.
        if(!t.isUnit && t.garrison>0) ReleaseGarrison(t);
        // v3.9.8: a station that falls takes its channel with it, and the cliff gap closes again.
        if(!t.isUnit && t.kind=="waterworks" && (t.channelGo!=null || t.channelWaterSegs!=null)){
            if(t.channelWaterSegs!=null) foreach(var cw in t.channelWaterSegs) if(cw!=null) Destroy(cw);
            t.channelWaterSegs=null;
            if(t.channelGo!=null){ Destroy(t.channelGo); t.channelGo=null; }
            game.CloseWaterChannelGap(t.channelX,t.channelSide);
        }
        if(!t.isUnit) InvalidatePaths(); // the footprint is free again
        if(!t.isUnit) KillBoundWorkers(t); // Adam 188686: his workers die with him (barracks exempt, 188687)
        var deadBat=BattalionOf(t);
        if(deadBat!=null&&t.isUnit&&IsBattalionKind(deadBat.def)){
            deadBat.replacePending++; deadBat.replaceT=Mathf.Max(deadBat.replaceT,1.2f);
            if(deadBat.leader==t) deadBat.leader=null; // EnsureLeader promotes the next in front
        }
        if(t.isUnit){
            if(t.team==0) moraleC=Mathf.Min(1.25f,moraleC+0.01f);
            else if(t.team==1) moraleP=Mathf.Min(1.25f,moraleP+0.01f);
            t.SetAnim(3);
            Burst(t.Pos+Vector3.up*0.8f,t.team==0?UiFactory.Sky:UiFactory.Red,14);
            AudioManager.PlayId("cbt_unit_die");
            // unit death v1 (Echo, approved 191718): the dust puff, ring and clumps at the body's
            // own scale, over the colour burst. Sized from the model that is about to fall.
            float udDist=Vector3.Distance(Camera.main!=null?Camera.main.transform.position:t.Pos,t.Pos);
            UnitDeathFx.Spawn(t.Pos,udDist,UnitHeightOf(t));
        } else if(t.kind=="king"){
            // THE KING HAS FALLEN — instant defeat for his side, whatever the score
            t.SetAnim(3);
            if(t.shieldBubble!=null) t.shieldBubble.SetActive(false);
            Burst(t.Pos+Vector3.up*1.6f,new Color(1f,0.85f,0.3f),60);
            // Kesho: the king gets the dust too, on top of the gold burst and the shake
            float kdDist=Vector3.Distance(Camera.main!=null?Camera.main.transform.position:t.Pos,t.Pos);
            UnitDeathFx.Spawn(t.Pos,kdDist,UnitHeightOf(t));
            AudioManager.PlayId("cbt_king_falls");
            game.ShakeCamera(0.5f);
            if(t.barRoot!=null) t.barRoot.gameObject.SetActive(false);
            if(t.team==1){ game.AddEventProgress("king",1); game.AddXp(60); }
            game.ShowBanner(t.team==1 ? Loc.T("bn.king_fell_ours") : Loc.T("bn.king_fell_theirs"));
            // Instinct 188278#5: in 5v5 a fallen king eliminates only his
            // owner (units/buildings freeze); the team wins when all five
            // fall. Offline 1v1 keeps instant defeat exactly as before.
            if(IsTenBase&&t.owner>=0&&t.owner<10) EliminateOwner(t.owner);
            else EndMatch(t.team==1?0:1);
            return;
        } else {
            // structure destroyed: swap to rubble model. The demolition effect is sized from the
            // building that is about to disappear, so its footprint is measured first.
            float dmFoot=StructureFootprint(t);
            if(t.model!=null) Destroy(t.model);
            t.model=Models.Spawn("building_destroyed",t.transform,Vector3.zero,t.team==0?0:180,1.5f);
            CollapseFx(t.Pos,dmFoot);
            AudioManager.PlayId(t.isTower?"cbt_tower_destroyed":"cbt_building_destroyed");
            game.ShakeCamera(0.35f);
            if(t.barRoot!=null) t.barRoot.gameObject.SetActive(false);
            HideTrainBar(t);
            if(t.isTower){
                // v3.9.7 Adam: a fallen tower scores nothing and ends nothing. It still removes a
                // shield from the king below, which is the whole point of the tower.
                if(t.team==1){ game.AddEventProgress("towers",1); game.AddXp(15); }
                game.ShowBanner(t.team==1?Loc.T("bn.tower_down_ours"):Loc.T("bn.tower_down_theirs"));
                RefreshKingExposure(); // both archer towers down -> king exposed
            } else {
                game.ShowBanner(t.team==1 ? Loc.T("bn.train_bldg_ours") : Loc.T("bn.train_bldg_theirs"));
            }
        }
        game.RefreshBattleHud();
    }

    int aiPlanLane; UnitDef aiPlanNext; Entity aiPlanTarget; // combo push: tank first, ranged behind
    int cpuReserveState=-1; bool cpuRecallActive; // 187077 transition logging only
    // 187080: recall episode counter + release->first-attack measurement state.
    int cpuRecallEpisode; bool cpuRecallAwaitAttack; float cpuRecallReleaseT=-1f; int cpuRecallReleaseEpisode;
    void UpdateAi(float dt)
    {
        if(!CpuEnabled) return; // Instinct 188278#4: no CPU in online 5v5
        aiTimer-=dt;
        if(aiTimer>0) return;
        aiTimer = cpuLevel>=4?0.45f:cpuLevel>=2?0.7f:1.0f; // reaction scales with trophies
        var defs=UnitDef.DefsFor(CivOf(1));
        // read the field: what battalions is the player pushing, and where?
        int swarm=0,tanks=0,ranged=0; float threatX=0; int threat=0;
        foreach(var e in entities){
            if(!e.isUnit||e.team!=0||!e.Alive||e.Pos.z<=-1f) continue;
            threat++; threatX+=e.Pos.x;
            if(e.kind=="swordsman") swarm++;
            else if(e.kind=="knight"||e.kind=="shadowknight") tanks++;
            else ranged++;
        }
        int threatLane = threatX>=0?1:-1;
        // weakest player archer tower = push lane
        int pushLane=1; float weakest=1e9f; Entity pushTarget=null;
        foreach(var e in entities)
            if(e.isTower&&e.team==0&&e.Alive&&e.hp<weakest){ weakest=e.hp; pushLane=e.Pos.x>=0?1:-1; pushTarget=e; }
        if(pushTarget==null) pushTarget=FindBuilding(0,"king");
        System.Func<string,UnitDef> byKind=(k)=>{
            foreach(var d in defs) if(d.kind==k) return d; return null; };
        UnitDef tank=byKind("knight")??byKind("shadowknight");
        UnitDef swarmDef=byKind("swordsman")??byKind("firemage");
        UnitDef rangedDef=byKind("archer")??byKind("magicarcher");
        UnitDef mage=byKind("firemage");
        // v2.5: enemy does not rush. Grace period to build; if the player
        // pushes first (threat>=3) the CPU may answer earlier.
        // Adam: the build has no difficulty setting (grepped: none), so the ladder
        // is derived from cpuLevel - 1 easy, 3 normal, 5 hard.
        // grace 210/150/110 s, first real push at 600/420/300 gold.
        float diffT=Mathf.Clamp01((cpuLevel-1)/4f);
        float graceSec=Mathf.Lerp(210f,110f,diffT);
        int pushGold=Mathf.RoundToInt(Mathf.Lerp(600f,300f,diffT));
        bool canAttack = phaseT>graceSec || threat>=3;
        // Instinct 187077 (25 Dec, Adam): reserve release + defensive recall,
        // checked every AI tick before any training branch (incl. the planned
        // combo below) can return early and starve it.
        // Log only on transitions, so the match log proves both fired.
        int batCount1=BattalionCount(1);
        int reserveState=batCount1>=2?0:1;
        if(cpuReserveState>=0&&reserveState!=cpuReserveState)
            Debug.Log("[TKRESERVE] t="+matchElapsed.ToString("F1")+" battalions1="+batCount1+
                      " reserve="+CpuReserveGold()+(reserveState==0?" released":" re-engaged"));
        cpuReserveState=reserveState;
        // Defensive recall is a TARGETING change, not a positioning one: while
        // any enemy combat unit is within CpuKingRecallRadius of the CPU king,
        // every CPU battalion targets the threatening enemy unit nearest its
        // own centroid instead of its building objective (OrderAttack is the
        // same order path the AI already uses; movement follows the target).
        // Workers/deer are not threats, mirroring AcquireTarget's exclusion.
        // Instinct 187080 hysteresis: ENTER at 30, EXIT only when no enemy
        // combat unit remains within CpuKingRecallExitRadius (45) of the king
        // centre - threats hovering at 29-30 flickered START/END every few
        // seconds in both 187077 runs.
        // Instinct 187083 (final recall patch): enter/exit answer "is there a
        // threat" (30 in / 45 out, unchanged), targeting answers "who
        // deserves it" - the targeting pool is 30 m ALWAYS while recall is
        // active, START tick and after alike. The 187080 round's 45 m pool
        // is retired: a battalion whose centroid sat south could pick an
        // outer (30-45 m) attacker nearer itself over the unit actually on
        // the king. The 30-45 band now only holds recall open; it is never
        // chased. If recall is active but nobody is inside 30, the
        // battalion clears its stale attack order and holds defensively
        // where it stands (recalling/preRecallTarget untouched, so the END
        // restore/counter-push below still works) until a threat re-enters
        // 30 or the band clears and recall ends.
        // On END (187080): a battalion with a live pre-recall building
        // objective gets it back; one whose objective fell OR who never had
        // one (guard battalion - run 1's long passive middle) takes the plan
        // push objective (pushTarget, the existing weakest-tower/king
        // retarget rule) instead of holding at base. Attack-allowed gating is
        // respected exactly: canAttack (grace clock / threat>=3) still gates
        // the counter-push, as do the defence gate, patch-171 econ gate and
        // reserve logic (none touched - this only orders existing battalions,
        // it spends nothing). If attacking is not yet allowed, or no push
        // target stands, the battalion holds defensively where it stands and
        // carries pushAfterRecall, so the first later tick canAttack opens
        // it is ordered onto the then-current push target (loop below).
        var cpuKing=FindBuildingAny(1,"king");
        var kingThreats=new System.Collections.Generic.List<Entity>(); // within exit radius 45 (exit set; targeting pool is its 30 m subset, 187083)
        int threatsInEnterRadius=0;
        float nearestThreatD=1e9f;
        if(cpuKing!=null&&cpuKing.Alive){
            foreach(var e in entities){
                if(!e.isUnit||e.team!=0||!e.Alive||e.downed||e.inHospital) continue;
                if(e.kind=="deer"||e.kind=="goldendeer"||e.kind=="hunter"||e.kind=="fisherman"||
                   e.kind=="cook"||e.kind=="medic"||e.kind=="lumberjack"||e.kind=="miner"||
                   e.kind=="builder"||e.kind=="spy") continue;
                float d=Vector3.Distance(e.Pos,cpuKing.Pos);
                if(d<=CpuKingRecallExitRadius){
                    kingThreats.Add(e);
                    if(d<=CpuKingRecallRadius){ threatsInEnterRadius++; if(d<nearestThreatD) nearestThreatD=d; }
                }
            }
        }
        bool recallNow = cpuRecallActive ? kingThreats.Count>0 : threatsInEnterRadius>0;
        if(recallNow){
            if(!cpuRecallActive){
                cpuRecallEpisode++;
                // A new START before any post-release attack order closes the
                // previous episode's measurement honestly as none.
                if(cpuRecallAwaitAttack){
                    Debug.Log("[TKRECALL] t="+matchElapsed.ToString("F1")+
                              " firstAttackAfterRelease dt=none episode="+cpuRecallReleaseEpisode+
                              " interruptedByRecallSTART waited="+(matchElapsed-cpuRecallReleaseT).ToString("F1"));
                    cpuRecallAwaitAttack=false;
                }
                Debug.Log("[TKRECALL] t="+matchElapsed.ToString("F1")+" START episode="+cpuRecallEpisode+
                          " threats="+threatsInEnterRadius+
                          " battalions1="+batCount1+" nearestKingDist="+nearestThreatD.ToString("F1")+
                          " radius="+CpuKingRecallRadius.ToString("F0")+
                          " exitRadius="+CpuKingRecallExitRadius.ToString("F0"));
            }
            cpuRecallActive=true;
            foreach(var bat in battalions){
                if(bat.team!=1) continue;
                if(bat.AliveCount==0){ bat.recalling=false; bat.preRecallTarget=null; bat.pushAfterRecall=false; continue; }
                if(!bat.recalling){ bat.recalling=true; bat.preRecallTarget=bat.attackTarget; }
                Vector3 c=BattalionCentroid(bat);
                Entity best=null; float bestD=1e9f;
                foreach(var th in kingThreats){
                    // Instinct 187083: targeting pool is 30 m ALWAYS while
                    // recall is active, START tick and after alike - only
                    // enemy combat units within CpuKingRecallRadius of the
                    // king centre are ever ordered. The 30-45 band holds
                    // recall open (exit set) but is never chased.
                    if(cpuKing!=null&&
                       Vector3.Distance(th.Pos,cpuKing.Pos)>CpuKingRecallRadius) continue;
                    float d=Vector3.Distance(c,th.Pos);
                    if(d<bestD){ bestD=d; best=th; }
                }
                if(best!=null){ if(bat.attackTarget!=best) OrderAttack(bat,best); }
                else if(bat.attackTarget!=null){
                    // Recall held open by the 30-45 band alone: nobody inside
                    // 30 to order. Clear the stale attack order and hold
                    // defensively where the battalion stands (same member
                    // clear as the gated END hold below) instead of chasing
                    // a target outside 30. recalling/preRecallTarget stay
                    // set, so END restore/counter-push still works; the
                    // next tick with a threat inside 30 re-orders at once.
                    // attackTarget=null also keeps the dead-target retarget
                    // loop below from ordering a building mid-recall. The
                    // attackTarget guard makes this a one-time clear: once
                    // holding, members keep the standard leashed defensive
                    // fight (AcquireTarget) undisturbed.
                    bat.attackTarget=null;
                    foreach(var m in bat.members){
                        if(!m.Alive||m.downed||m.inHospital||m.garrisonTower!=null) continue;
                        m.attackOrder=false; m.attackObjective=null; m.target=null;
                        m.hasOrder=false; m.holdPosition=true; m.anchorPos=m.Pos; m.hasAnchor=true;
                    }
                }
            }
        } else {
            if(cpuRecallActive){
                Debug.Log("[TKRECALL] t="+matchElapsed.ToString("F1")+" END episode="+cpuRecallEpisode+
                          " battalions1="+batCount1+" canAttack="+canAttack+
                          " pushTarget="+(pushTarget!=null?pushTarget.kind:"none"));
                // Arm the release->first-attack measurement BEFORE the restore /
                // counter-push orders below, so an immediate order logs dt=0.
                cpuRecallAwaitAttack=true; cpuRecallReleaseT=matchElapsed;
                cpuRecallReleaseEpisode=cpuRecallEpisode;
            }
            cpuRecallActive=false;
            foreach(var bat in battalions){
                if(bat.team!=1||!bat.recalling) continue;
                bat.recalling=false;
                Entity restore=bat.preRecallTarget; bat.preRecallTarget=null;
                if(bat.AliveCount==0){ bat.pushAfterRecall=false; continue; }
                if(restore!=null&&restore.Alive){ bat.pushAfterRecall=false; OrderAttack(bat,restore); }
                else if(canAttack&&pushTarget!=null){ bat.pushAfterRecall=false; OrderAttack(bat,pushTarget); }
                else {
                    // Attack gated (grace, threat<3) or no push target: hold
                    // defensively now, owe the plan a push when the gate opens.
                    bat.pushAfterRecall=true;
                    bat.attackTarget=null;
                    foreach(var m in bat.members){
                        if(!m.Alive||m.downed||m.inHospital||m.garrisonTower!=null) continue;
                        m.attackOrder=false; m.attackObjective=null; m.target=null;
                        m.hasOrder=false; m.holdPosition=true; m.anchorPos=m.Pos; m.hasAnchor=true;
                    }
                }
            }
            // Deferred counter-push: recall-released battalions whose push was
            // gated at END take the current plan push objective on the first
            // tick attacking is allowed. Runs before any training branch can
            // return early, same as the recall check itself.
            if(canAttack&&pushTarget!=null)
                foreach(var bat in battalions){
                    if(bat.team!=1||!bat.pushAfterRecall||bat.AliveCount==0) continue;
                    bat.pushAfterRecall=false;
                    OrderAttack(bat,pushTarget);
                }
        }
        // finish a planned combo (archers behind the knight tank)
        if(aiPlanNext!=null){
            if(AiTrainAttack(aiPlanNext,aiPlanLane,aiPlanTarget)) aiPlanNext=null;
            return;
        }
        // Instinct 187070 (25 Dec, Adam): with the plan gated until a battalion stands, the first
        // battalion must actually be ordered promptly - proactive training was otherwise behind
        // the grace clock (160 s at L3) and the aiNextPlanCost+200 gate, so the gated gold would
        // just sit while the player rushes at ~t=140. As soon as a training building stands
        // finished and no battalion is alive or queued, order the swarm battalion (firemage
        // 11x90=990 at L3) to a guard post; grace still governs attacking, not existing.
        // Fallback: any battalion kind whose building stands (first building destroyed, or the
        // swarm order unaffordable) - catapults excluded, they are not battalions. If nothing
        // can be ordered the gold is simply held (plan/econ/hut gates) until it can.
        if(BattalionCount(1)==0&&QueuedBattalions(1)==0){
            var guard=new Vector3(threatLane*14f,0,30f);
            if(swarmDef!=null&&FindBuilding(1,swarmDef.buildingKind)!=null
               &&AiTrainDefend(swarmDef,threatLane,guard)) return;
            foreach(var d in defs){
                if(!IsBattalionKind(d)||d==swarmDef) continue;
                if(FindBuilding(1,d.buildingKind)!=null&&AiTrainDefend(d,threatLane,guard)) return;
            }
        }
        // battalions whose attack target fell pick the next weakest tower/king
        foreach(var bat in battalions){
            if(bat.team!=1||bat.AliveCount==0) continue;
            if(bat.attackTarget!=null&&!bat.attackTarget.Alive){
                Entity nt=null; float nw=1e9f;
                foreach(var e2 in entities) if(e2.team==0&&e2.isTower&&e2.Alive&&e2.hp<nw){ nw=e2.hp; nt=e2; }
                if(nt==null) nt=FindBuilding(0,"king");
                if(nt!=null&&canAttack) OrderAttack(bat,nt);
                else bat.attackTarget=null;
            }
        }
        bool mistake = cpuLevel<=1 && rng.NextDouble()<0.35;
        if(threat>=3){
            // defend the threatened tower with the right counter battalion
            UnitDef cavDef=byKind("cavalry")??byKind("darkcavalry");
            UnitDef counter = swarm>=3 ? (mage??rangedDef)          // AoE/ranged melts swarms
                            : tanks>=2 ? (mage??swarmDef)           // magic/swarm vs tanks
                            : ranged>=2 ? (cavDef??tank)            // cavalry tramples ranged
                            : rangedDef;
            if(mistake) counter=defs[rng.Next(defs.Length)];
            var guardPos=new Vector3(threatLane*14f,0,30f);
            if(counter!=null && AiTrainDefend(counter,threatLane,guardPos)) return;
            foreach(var d in defs) if(AiTrainDefend(d,threatLane,guardPos)) return;
            return;
        }
        if(threat>=1 && elixirC>=120f){
            var counter = swarm>=2?(mage??rangedDef):tanks>=1?swarmDef:tank;
            if(counter!=null) AiTrainDefend(counter,threatLane,new Vector3(threatLane*14f,0,30f));
            return;
        }
        // multi-front: raid the player's hunters while the lane push develops
        if(canAttack && cpuLevel>=2 && elixirC>=500f && rng.NextDouble()<0.45){
            var raid=swarmDef;
            if(raid!=null && AiTrainAttack(raid,-1,pushTarget)){
                foreach(var e in entities)
                    if(e.isUnit&&e.team==1&&e.Alive&&e.lane==-1&&e.Pos.z>14f) e.lane=-1;
                // 2026-12-28 (Kesho, voice 284898473): the alert carries the place the
                // attack is going, not a lane midpoint near the river - tapping a wave
                // alert used to jump the camera to the middle of the map. The raid's
                // objective is the player's hunters, so that is where it points.
                Entity raidSpot=null;
                foreach(var h in entities)
                    if(h.team==0&&h.Alive&&h.kind=="hunter"){ raidSpot=h; break; }
                if(raidSpot==null) raidSpot=FindBuilding(0,"hunterhut");
                game.ShowAlert(Loc.T("bn.wave"),raidSpot!=null?raidSpot.Pos:new Vector3(-8.7f,0,10f),raidSpot);
                VoiceAlerts.Warn("wave"); // voice (Kesho 2026-12-30 07:10 EET via main)
                return;
            }
        }
        // CPU garrisons its towers with archers. Instinct 187512: no dice -
        // a finished tower below garrison cap rotates archers in on the
        // next AI tick, every tick, until full. (Base damage means it is
        // never silent while it waits for them.)
        foreach(var tw in entities)
            if(tw.team==1&&tw.kind=="archertower"&&tw.Alive&&tw.constructT<=0&&tw.garrison<GarrisonCap(tw))
                SendArchersToTower(tw);
        // flank wave: cavalry across the FAR bridge while main army pushes
        if(canAttack && cpuLevel>=2 && elixirC>=640f && rng.NextDouble()<0.5){
            var cav=byKind("cavalry")??byKind("darkcavalry");
            if(cav!=null && AiTrainAttack(cav,-pushLane,pushTarget)){
                game.ShowAlert(Loc.T("bn.flank"),pushTarget!=null?pushTarget.Pos:new Vector3(-pushLane*16.5f,0,8f));
                return;
            }
        }
        // no threat: hold elixir, then push weakest lane with tank + ranged combo
        // 187070: hut spend waits for a battalion; 187074/187077: and spends only above the reserve (0 once released)
        if(elixirC>=300*hutLevel[1]+CpuReserveGold() && hutLevel[1]<3 && BattalionCount(1)>0 && rng.NextDouble()<0.5f){ UpgradeHut(1); return; }
        if(!canAttack) return; // build + defend only during grace
        // v3.9.14 (Instinct, 25 Dec, Muse): three things were wrong in the four lines this replaces.
        // 1) `tank!=null` is a lookup in the unit table, not a building check: the knight push was taken
        //    whenever the civ HAD a knight, whether or not a knighthall stood. The hall itself is checked now.
        // 2) When that push failed - no hall, or under the 1210 an 11-knight order costs - control left the
        //    whole block, so the swordsman fallback below was unreachable exactly when it was needed. It is a
        //    real fallback now: the knight line is tried, and on failure the swordsman line is tried too.
        // 3) The fallback also required cpuLevel>=3, so easy and normal fields produced no army at all.
        //    The level may scale the price of a push, never whether the CPU is allowed to have an army.
        if(elixirC>=aiNextPlanCost+200f){ // the plan first: its next step's price plus 200 held
            bool ordered=false;
            var hall=FindBuilding(1,"knighthall");
            if(hall!=null && tank!=null && elixirC>=pushGold)
                ordered=AiTrainAttack(tank,pushLane,pushTarget);
            if(ordered){
                aiPlanNext=rangedDef; aiPlanLane=pushLane; aiPlanTarget=pushTarget;
                game.ShowAlert(Loc.T("bn.wave"),pushTarget!=null?pushTarget.Pos:new Vector3(pushLane*16.5f,0,8f));
                VoiceAlerts.Warn("wave"); // voice (Kesho 2026-12-30 07:10 EET via main)
            } else if(swarmDef!=null && elixirC>=260f){
                AiTrainAttack(swarmDef,pushLane,pushTarget);
            }
        }
    }


    public int HospitalBeds(Entity h){ return 4+(h.buildingLevel-1)*4; }
    // Instinct 1897xx: HIS patients, not the team's. A hospital with four empty beds must read 0/4
    // even when the other hospital is full.
    public int HospitalPatients(Entity h){ int n=0; foreach(var e in entities) if(e.inHospital&&e.bedAt==h&&e.Alive) n++; return n; }
    public Entity SpawnMedic(int team,Entity hospital)
    {
        var go=new GameObject("Medic_"+team); go.transform.SetParent(world,false);
        go.transform.position=hospital.Pos+new Vector3(3f,0,team==0?3f:-3f);
        var e=go.AddComponent<Entity>();
        e.team=team; e.kind="medic"; e.isUnit=true; if(team==1){ e.fogT=0f; e.fogSeen=false; }
        if(hospital!=null&&hospital.kind=="hospital") e.workBind=hospital; // 188599
        e.hp=e.maxHp=420f; e.dmg=0; e.rate=2f; e.range=1f; e.speed=1.95f; e.radius=0.8f;
        e.model=Models.Spawn(CivOf(team)==1?"medic_team_dark":"medic_team",go.transform,Vector3.zero,0,0.92f);
        e.modelInnerScale=0.92f; // v3.9.3: LateUpdate enforces modelInnerScale; default 0.95 would grow medics
        if(e.model!=null){ e.anim=e.model.GetComponentInChildren<Animator>();
            if(e.anim==null) e.anim=e.model.AddComponent<Animator>();
            var ctrl=Resources.Load<RuntimeAnimatorController>("Controllers/"+(CivOf(team)==1?"medic_team_dark":"medic_team"));
            if(ctrl!=null) e.anim.runtimeAnimatorController=ctrl; e.anim.applyRootMotion=false; }
        e.MakeBar(1.2f,2.05f);
        AddTeamRing(e,0.78f,0.03f); // same disc as SpawnUnit, via the one builder
        // Instinct 189900 (Adam 28 Dec): the enemy medic spawned with its back to the player. It
        // was the only spawner that never set a rotation, while SpawnShip sets one explicitly at
        // spawn. A healer turned toward its own hospital reads as doing its job; if the hospital
        // sits right on top of him and the direction is degenerate, face the camera side rather
        // than leaving him at identity. Model forward is +Z, the same convention the ship uses.
        {
            Vector3 faceDir = hospital != null ? hospital.Pos - go.transform.position : Vector3.zero;
            faceDir.y = 0f;
            if (faceDir.sqrMagnitude < 0.01f) faceDir = Vector3.back;
            go.transform.rotation = Quaternion.LookRotation(faceDir.normalized);
        }
        WrapFluid(e); CacheRig(e);
        entities.Add(e); return e;
    }
    void UpdateMedics(float dt)
    {
        // bleeding countdown + hospital healing
        foreach(var e in entities){
            if(e.downed && e.Alive && !e.inHospital){
                e.bleedT-=dt; e.RefreshBar();
                if(e.bleedT<=0){ e.hp=0; AudioManager.PlayId("cbt_bleed_death"); Kill(e);
                    if(e.team==0) game.ShowBanner(Loc.T("bn.bleed_out")); }
            }
            if(e.inHospital && e.Alive){
                e.hp=Mathf.Min(e.maxHp,e.hp+dt*e.maxHp*0.045f*HospitalHealMul(e.team));
                if(e.hp>=e.maxHp){
                    // Instinct 1897xx: walk out of the hospital that healed him, not the first one
                    // of that kind the lookup happens to return.
                    var h=e.bedAt!=null&&e.bedAt.Alive?e.bedAt:FindBuilding(e.team,"hospital");
                    e.inHospital=false; e.bedAt=null; e.downed=false; e.bleedT=0;
                    if(e.model!=null) e.model.SetActive(true);
                    if(h!=null) e.transform.position=h.Pos+new Vector3(4f,0,e.team==0?4f:-4f);
                    e.holdPosition=false; e.joining=e.battalionId>0; e.hasOrder=e.joining;
                    e.SetAnim(1); // marches back and rejoins his battalion
                    if(e.team==0) game.ShowBanner(Loc.T("bn.healed"));
                }
            }
        }
        // Instinct 187425+187444: medics wanted = sum over alive finished
        // hospitals of (1 + level bonus), capped by available supply. The
        // lvl>=2 bonus medic is a designed upgrade reward and stays, but
        // counted inside want: lvl1 hospital = 1, lvl2 = 2, two lvl2 = 4.
        // want and have are both team-wide -- before 187425, want was per
        // hospital while have counted the whole team, so two lvl-1
        // hospitals fielded one medic total. Medics already above want
        // are left alone; only spawning stops. One spawn per team per
        // frame, at the hospital whose turn it is.
        for(int team=0;team<2;team++){
            var hospitals=new System.Collections.Generic.List<Entity>();
            foreach(var h in entities) if(h.kind=="hospital"&&h.team==team&&h.Alive&&h.constructT<=0) hospitals.Add(h);
            int want=0, have=0;
            foreach(var h in hospitals) want+=1+(h.buildingLevel>=2?1:0);
            foreach(var e in entities) if(e.kind=="medic"&&e.team==team&&e.Alive) have++;
            if(have<want&&SupplyCommitted(team)+1<=SupplyCap(team))
                SpawnMedic(team,hospitals[have%hospitals.Count]);
        }
        foreach(var m in entities){
            if(m.kind!="medic"||!m.Alive) continue;
            var h=WorkHome(m,"hospital"); // 188599: HIS hospital
            if(h==null){ m.SetAnim(0); continue; } // unbound only; bound medic died with his hospital (188686)
            if(m.carriedPatient!=null){
                var p=m.carriedPatient;
                if(!p.Alive){ m.carriedPatient=null; continue; }
                p.transform.position=m.Pos; p.bleedT=Mathf.Min(60f,p.bleedT+dt*0.5f); // stabilized on stretcher
                if(Vector3.Distance(m.Pos,h.Pos)<4.2f){
                    if(HospitalPatients(h)<HospitalBeds(h)){
                        p.inHospital=true; p.bedAt=h; p.downed=false; AudioManager.PlayId("cbt_hospital_bed");
                        if(p.model!=null) p.model.SetActive(false); // inside, visible in interior view
                        p.transform.position=h.Pos;
                        m.carriedPatient=null;
                        if(m.team==0) game.ShowBanner(Loc.T("bn.in_bed"));
                    } else { m.SetAnim(0); if(m.team==0&&rng.NextDouble()<dt*0.2) game.ShowBanner(Loc.T("bn.beds_full")); }
                } else MoveToward(m,h.Pos+new Vector3(3f,0,m.team==0?3f:-3f),dt);
                continue;
            }
            if(m.rescueTarget==null||!m.rescueTarget.Alive||!m.rescueTarget.downed){
                m.rescueTarget=null; float bd=1e9f;
                foreach(var e in entities){
                    if(e.team!=m.team||!e.downed||!e.Alive||e.inHospital) continue;
                    bool claimed=false;
                    foreach(var o in entities) if(o.kind=="medic"&&o!=m&&(o.rescueTarget==e||o.carriedPatient==e)) claimed=true;
                    if(claimed) continue;
                    float d=Vector3.Distance(m.Pos,e.Pos);
                    if(d<bd){ bd=d; m.rescueTarget=e; }
                }
            }
            if(m.rescueTarget!=null){
                var p=m.rescueTarget;
                if(Vector3.Distance(m.Pos,p.Pos)<1.6f){
                    m.carriedPatient=p; m.rescueTarget=null; AudioManager.PlayId("cbt_medic_pickup");
                    if(p.model!=null) p.model.SetActive(false); // lying on the stretcher model
                    if(m.team==0) game.ShowBanner(Loc.T("bn.stretcher"));
                } else MoveToward(m,p.Pos,dt);
            } else {
                var idle=h.Pos+new Vector3(4.5f,0,m.team==0?3f:-3f);
                if(Vector3.Distance(m.Pos,idle)>1.2f) MoveToward(m,idle,dt); else m.SetAnim(0);
            }
        }
    }
    void UpdateWater(float dt)
    {
        bool filling=false;
        foreach(var fw in entities) if(fw.kind=="waterworks"&&fw.team==0&&fw.Alive&&fw.constructT<=0&&fw.channelT>=1f&&water[0]<WaterCap(0)){ filling=true; break; }
        if(filling) AudioManager.PlayId("bld_tank_fill",0.5f); else AudioManager.StopLoop("bld_tank_fill");
        foreach(var w in entities){
            if(w.kind!="waterworks"||!w.Alive||w.constructT>0) continue;
            if(w.channelT<1f){
                // v3.9.8 Adam: the water runs in from the SEA end toward the building, because the sea
                // is what feeds it. The bed is already there (stage one has no worker); only the water
                // arrives, segment by segment, starting at the mouth.
                w.channelT=Mathf.Min(1f,w.channelT+dt/18f);
                if(w.channelWaterSegs!=null&&w.channelWaterSegs.Count>0){
                    int n=w.channelWaterSegs.Count;
                    int show=Mathf.Clamp(Mathf.CeilToInt(w.channelT*n),0,n);
                    for(int i=0;i<n;i++){
                        bool on = i>=n-show; // segments are built building-first, so the sea end is last
                        if(w.channelWaterSegs[i]!=null && w.channelWaterSegs[i].activeSelf!=on)
                            w.channelWaterSegs[i].SetActive(on);
                    }
                }
                if(w.channelT>=1f && w.team==0) game.ShowBanner(Loc.T("bn.channel_done"));
                continue;
            }
            float cap=WaterCap(w.team);
            if(water[w.team]<cap){
                // Kesho via main, 2026-12-30 20:33 EET: 3 a second a level, not 6. At 100 heads the
                // army drinks 2.8 a second, so level 1 sits a hair above break-even and the tank
                // drains as the army grows. The old 6 filled 500 in 83 s and threw the rest away.
                // Break-even is about 107 heads a level.
                water[w.team]=Mathf.Min(cap,water[w.team]+dt*3f*w.buildingLevel);
                if(w.tankGo!=null){ var s=w.tankGo.transform.localScale;
                    // wall-tank fix: tankGo is the WATER inside the fixed
                    // outer tank. Full water height 2.2 m (scaleY 1.1,
                    // cylinder height = 2*scaleY); it grows from its base,
                    // so centre = base + scaleY, never through the floor.
                    float baseY=w.tankGo.transform.position.y-s.y;
                    s.y=(0.15f+0.85f*Mathf.Clamp01(water[w.team]/Mathf.Max(1f,cap)))*1.1f;
                    w.tankGo.transform.localScale=s;
                    var tp=w.tankGo.transform.position; tp.y=baseY+s.y;
                    w.tankGo.transform.position=tp; }
            }
        }
    }

    public Entity SpawnFisherman(int team,Entity home)
    {
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"shadowknight":"swordsman"),BuildingGatePos(home,1.6f));
        e.kind="fisherman"; e.hp=e.maxHp=200; e.dmg=10; e.speed=1.85f; e.hunterState=0; e.def=null;
        if(home!=null&&home.kind=="fishery") e.workBind=home; // 188599
        SwapModel(e,Models.UnitModel("worker",CivOf(team)),0.95f);
        return e;
    }
    public Entity SpawnCook(int team,Entity home)
    {
        var e=SpawnUnit(team,UnitDef.Get(CivOf(team)==1?"shadowknight":"swordsman"),BuildingGatePos(home,1.6f,1.5f));
        e.kind="cook"; e.hp=e.maxHp=200; e.dmg=10; e.speed=1.8f; e.hunterState=0; e.def=null;
        if(home!=null&&home.kind=="cookhouse") e.workBind=home; // 188599
        SwapModel(e,Models.UnitModel("worker",CivOf(team)),0.98f);
        return e;
    }
    void UpdateEconomy(float dt)
    {
        // Adam 188479 / Instinct 188480: every worker from his building;
        // wood/iron are zero until the sawmill/forge stand.
        // Instinct 188714 correction 2, numbers centralised 188980 in
        // ResourceWorkerRule (Models.cs) - read them there, not here.
        // A finished sawmill fields its lumberjacks per that rule;
        // per-owner counting keeps ten-base
        // owners from starving each other. 2 keeps the old starting
        // income. Only FINISHED sawmills count toward the want, so a
        // second sawmill under construction fields nobody early. A
        // finished forge fields its iron miners per the same rule.
        // Dead-awaiting-revive count
        // (UpdateWorkers revives them at their building after 10 s),
        // mine crew excluded (mineBind), supply gate like
        // fisherman/cook (F2). Spawn at the owner's least-bound sawmill
        // so two sawmills split the crew, never all on one (188599).
        foreach(var b in SnapshotEntities()){
            if(b.kind!="sawmill"||!b.Alive||b.constructT>0) continue;
            int want=0; foreach(var s in entities)
                if(s.kind=="sawmill"&&s.team==b.team&&s.owner==b.owner
                   &&s.Alive&&s.constructT<=0)
                    want+=ResourceWorkerRule.WorkersForLevel(s.buildingLevel); // 188980: one constant source (Models.cs)
            int have=0; foreach(var e in entities)
                if(e.kind=="lumberjack"&&e.team==b.team&&e.owner==b.owner
                   &&e.mineBind==null&&BindCounts(e)) have++;
            Entity least=null; int leastN=int.MaxValue;
            foreach(var s in entities){
                if(s.kind!="sawmill"||s.team!=b.team||s.owner!=b.owner
                   ||!s.Alive||s.constructT>0) continue;
                int n=0; foreach(var e in entities)
                    if(e.kind=="lumberjack"&&e.team==s.team&&e.workBind==s
                       &&e.mineBind==null&&BindCounts(e)) n++;
                if(n<leastN){ leastN=n; least=s; }
            }
            if(have<want&&b==least
               &&SupplyCommitted(b.team)+1<=SupplyCap(b.team))
                SpawnWorker(b.team,"lumberjack",b);
        }
        foreach(var b in SnapshotEntities()){
            if(b.kind!="forge"||!b.Alive||b.constructT>0) continue;
            // Instinct 188714/188980: forge miners per
            // ResourceWorkerRule, same shape as the sawmill top-up.
            int want=0; foreach(var s in entities)
                if(s.kind=="forge"&&s.team==b.team&&s.owner==b.owner
                   &&s.Alive&&s.constructT<=0)
                    want+=ResourceWorkerRule.WorkersForLevel(s.buildingLevel); // 188980: same rule as sawmill
            int have=0; foreach(var e in entities)
                if(e.kind=="miner"&&e.team==b.team&&e.owner==b.owner&&e.mineBind==null&&!e.mineOrphan&&BindCounts(e)) have++; // 188682 orphan stands, not forge crew
            Entity least=null; int leastN=int.MaxValue;
            foreach(var s in entities){
                if(s.kind!="forge"||s.team!=b.team||s.owner!=b.owner
                   ||!s.Alive||s.constructT>0) continue;
                int n=0; foreach(var e in entities)
                    if(e.kind=="miner"&&e.team==s.team&&e.workBind==s
                       &&e.mineBind==null&&BindCounts(e)) n++;
                if(n<leastN){ leastN=n; least=s; }
            }
            if(have<want&&b==least
               &&SupplyCommitted(b.team)+1<=SupplyCap(b.team)) SpawnWorker(b.team,"miner",b);
        }
        // each meat building (hunter hut) keeps 3 hunters hunting deer
        foreach(var hut in SnapshotEntities()){
            if(hut.kind!="hunterhut"||!hut.Alive||hut.constructT>0) continue;
            // Dead hunters count: UpdateHunters revives the corpse at the
            // hut after 8 s (ReleaseDead never releases hunters), so an
            // Alive-only count spawned a replacement and then the corpse
            // revived on top of it — +1 hunter permanently per death
            // cycle past the stated 3 per hut. Instinct 2026-12-26:
            // count alive + awaiting-revive, keep both mechanisms.
            int have=0; foreach(var e in entities) if(e.kind=="hunter"&&e.team==hut.team&&!e.boundDead) have++; // 188686
            int huts=0; foreach(var e in entities) if(e.kind=="hunterhut"&&e.team==hut.team&&e.Alive) huts++;
            int want=huts*3+(hutLevel[hut.team]-1); // F4: upgrade bonus inside want
            if(have<want&&hut==LeastBoundBuilding(hut.team,"hunterhut","hunter")) SpawnHunter(hut.team,hut); // 188599
        }
        // fishery: 3 fishermen go to the water, catch fish, return to building
        foreach(var f in SnapshotEntities()){
            if(f.kind!="fishery"||!f.Alive||f.constructT>0) continue;
            int have=0; foreach(var e in entities) if(e.kind=="fisherman"&&e.team==f.team&&e.Alive) have++;
            int shops=0; foreach(var e in entities) if(e.kind=="fishery"&&e.team==f.team&&e.Alive) shops++;
            // F2: fisherman/cook die outright (no revive), so their
            // automatic replacement is the respawn form of the same
            // bug -- it passes the supply gate like the medic does.
            if(have<shops*3&&f==LeastBoundBuilding(f.team,"fishery","fisherman")&&SupplyCommitted(f.team)+1<=SupplyCap(f.team)) SpawnFisherman(f.team,f); // 188599
        }
        foreach(var e in entities){
            if(e.kind!="fisherman"||!e.Alive) continue;
            var home=WorkHome(e,"fishery"); if(home==null){ e.SetAnim(0); continue; } // unbound only; bound fisherman died with his fishery (188686)
            float sign=e.team==0?-1f:1f;
            var spot=new Vector3(home.Pos.x,0,sign*(RiverHalf+0.8f)); // river bank / sea shore
            if(e.hunterState==0){
                // Kesho via main, 2026-12-30 20:35 EET: a full fish store stops him setting out.
                // He finishes the trip he is on; the deposit below is clamped so a full store can
                // never be overrun by the one load in flight.
                if(fish[e.team]>=FishCap(e.team)){
                    if(!e.storeStoodDown){ e.storeStoodDown=true;
                        Debug.Log("[TKRES] standdown kind=fisherman team="+e.team+" stored="+fish[e.team]+
                                  " cap="+FishCap(e.team)+" t="+matchElapsed.ToString("F1")); }
                    MoveToward(e,home.Pos,dt); e.SetAnim(0); continue; }
                if(e.storeStoodDown){ e.storeStoodDown=false;
                    Debug.Log("[TKRES] resume kind=fisherman team="+e.team+" stored="+fish[e.team]+
                              " cap="+FishCap(e.team)+" t="+matchElapsed.ToString("F1")); }
                MoveToward(e,spot,dt);
                if(Vector3.Distance(e.Pos,spot)<1.0f){ e.hunterState=1; e.stateT=5f; } }
            else if(e.hunterState==1){ e.SetAnim(2); e.stateT-=dt; // cast net / rod
                if(rng.NextDouble()<dt*3) SplashFx(spot+new Vector3(0,0.2f,-sign*1.2f),10);
                if(e.stateT<=0) e.hunterState=2; }
            else { MoveToward(e,home.Pos,dt);
                if(Vector3.Distance(e.Pos,home.Pos)<2.6f){
                    int fc=FishCap(e.team);
                    if(fish[e.team]<fc) fish[e.team]=Mathf.Min(fc,fish[e.team]+FishTick);
                    game.ShowCoinPopup(home.Pos+Vector3.up*3f,Loc.T("bn.fish_tick",FishTick),e.team,false); // 189760: fish is not coin
                    e.hunterState=0; game.RefreshBattleHud(); } }
        }
        // cookhouse: cooks take fish + meat from stores and make meals
        foreach(var c in SnapshotEntities()){
            if(c.kind!="cookhouse"||!c.Alive||c.constructT>0) continue;
            int have=0; foreach(var e in entities) if(e.kind=="cook"&&e.team==c.team&&e.Alive) have++;
            int shops=0; foreach(var e in entities) if(e.kind=="cookhouse"&&e.team==c.team&&e.Alive) shops++;
            if(have<shops*2&&c==LeastBoundBuilding(c.team,"cookhouse","cook")&&SupplyCommitted(c.team)+1<=SupplyCap(c.team)) SpawnCook(c.team,c); // F2, see fisherman; 188599
            c.stateT-=dt;
            if(c.stateT<=0){
                c.stateT=6f;
                // Kesho via main, 2026-12-30 20:34 EET: the mixed recipe takes 24 fish, not 8. At ten
                // cycles a minute that is 240 fish a minute, which is what one fishery on the bank
                // produces - so the normal pairing of a fishery and a cookhouse consumes the whole
                // catch and fish has nowhere to back up. 8 meat + 24 fish for 24 meals is one meal
                // a unit; the fish-only fallback below is half a meal a fish, so the mixed recipe is
                // always the better deal and is tested first.
                if(meat[c.team]>=8 && fish[c.team]>=24){
                    meat[c.team]-=8; fish[c.team]-=24;
                    meals[c.team]=Mathf.Min(MealCap,meals[c.team]+MealTick);
                    Burst(c.Pos+Vector3.up*2.2f,new Color(1f,0.75f,0.35f),14);
                    if(c.team==0) game.ShowCoinPopup(c.Pos+Vector3.up*3.2f,Loc.T("bn.meal_tick",Mathf.RoundToInt(MealTick)),0,false); // 189760: meals are not coin
                    game.RefreshBattleHud();
                } else if(fish[c.team]>=FishOnlyCost){
                    fish[c.team]-=FishOnlyCost;
                    meals[c.team]=Mathf.Min(MealCap,meals[c.team]+FishOnlyMeals);
                    Burst(c.Pos+Vector3.up*2.2f,new Color(0.55f,0.82f,0.92f),10);
                    if(c.team==0) game.ShowCoinPopup(c.Pos+Vector3.up*3.2f,Loc.T("bn.meal_tick",FishOnlyMeals),0,false);
                    game.RefreshBattleHud();
                }
            }
        }
        foreach(var e in entities){
            if(e.kind!="cook"||!e.Alive) continue;
            var home=WorkHome(e,"cookhouse"); if(home==null){ e.SetAnim(0); continue; } // unbound only; bound cook died with his cookhouse (188686)
            e.stateT-=dt;
            if(e.hunterState==0){ MoveToward(e,home.Pos+new Vector3(2.2f,0,0),dt);
                if(Vector3.Distance(e.Pos,home.Pos+new Vector3(2.2f,0,0))<0.8f){ e.hunterState=1; e.stateT=3f; } }
            else if(e.hunterState==1){ e.SetAnim(2); if(e.stateT<=0) e.hunterState=2; }
            else { MoveToward(e,home.Pos+new Vector3(-2.2f,0,0),dt);
                if(Vector3.Distance(e.Pos,home.Pos+new Vector3(-2.2f,0,0))<0.8f) e.hunterState=0; }
        }
        // meals deplete with army size; hungry or thirsty army weakens, then dies
        for(int team=0;team<2;team++){
            int army=SupplyUsed(team);
            // Cookhouse payout (Muse): every 10 meals ACTUALLY EATEN pays 5 gold, once,
            // with a popup. Consumption only: not production, not stock, not time. The
            // remainder under 10 is carried, never rounded off. No scaling for extra
            // cookhouses or levels: one rate, written here and in the balance table.
            // Instinct 2026-12-29 14:09: 0.022, not 0.045. A hundred-man army eats 2.2 meals a second,
            // and the cookhouse makes 240 a minute, so the chain feeds an army instead of
            // starving it. The 5-per-10-meals payout is untouched and follows this rate.
            float wanted=dt*army*0.022f;
            float eaten=Mathf.Min(meals[team],wanted);
            meals[team]=Mathf.Max(0f,meals[team]-wanted);
            cookBank[team]+=eaten;
            if(cookBank[team]>=10f){
                int pays=Mathf.FloorToInt(cookBank[team]/10f);
                cookBank[team]-=pays*10f;            // the remainder stays, never discarded
                float pay=5f*pays;
                if(team==0) elixirP=Mathf.Min(GoldCap(0),elixirP+pay);
                else elixirC=Mathf.Min(GoldCap(1),elixirC+pay);
                if(team==0){
                    var kh=FindBuilding(0,"cookhouse")??FindBuilding(0,"king");
                    if(kh!=null&&game!=null) game.ShowCoinPopup(kh.Pos+Vector3.up*2.6f,"+"+Mathf.RoundToInt(pay),0);
                }
            }
            water[team]=Mathf.Max(0f,water[team]-dt*army*0.028f); // soldiers drink from tank
            // Adam: food and water now bite. A store only counts once the team has the
            // building that supplies it (cookhouse / waterworks) - a team with no such
            // building has no store to run dry, and the CPU never builds either.
            bool noMeal=FindBuilding(team,"cookhouse")!=null && meals[team]<=0f;
            bool noWater=WaterCap(team)>0f && water[team]<=0f;
            bool both=noMeal&&noWater, shortOf=(noMeal||noWater);
            supplyDmg[team]=both?0.5f:(shortOf?0.7f:1f);
            supplySpd[team]=both?0.7f:(shortOf?0.85f:1f);
            hungerT[team]=shortOf?hungerT[team]+dt:0f;
            // 60 s of shortage before the first hit point is lost, then a ramp that
            // reaches 6% of max HP per second after two more minutes.
            float drain=hungerT[team]>60f?Mathf.Min(0.06f,(hungerT[team]-60f)/120f*0.06f):0f;
            if(drain>0f) foreach(var e in entities){
                if(e.team!=team||!e.isUnit||!e.Alive||e.kind=="deer") continue;
                e.hp-=e.maxHp*drain*dt;
                if(e.hp<=0f) Kill(e);
            }
            if(team==0 && meals[0]<=0 && army>4 && rng.NextDouble()<dt*0.05)
                game.ShowBanner(Loc.T("bn.army_hungry"));
        }
    }
    // forge upgrades: armor / weapons / shields, visual gold trim + stats
    // v3.1 Adam: the forge used to apply its equipment tier the instant the gold
    // was spent. Costs are unchanged; it now runs on the construction timer, so
    // the three build stages play on the forge itself.
    public bool UpgradeForge(int team,string what)
    {
        int lvl=what=="armor"?armorLvl[team]:what=="weapon"?weaponLvl[team]:what=="bow"?bowLvl[team]:shieldLvl[team];
        if(lvl>=3) return false;
        var fb=FindBuilding(team,"forge"); // every forge upgrade, bows included, happens at the forge
        if(fb==null||fb.constructT>0||fb.pendingForge) return false;
        int cost=250+200*lvl;
        if(team==0){ if(elixirP<cost||iron[team]<30) return false; elixirP-=cost; iron[team]-=30; }
        else { if(elixirC<cost) return false; elixirC-=cost; }
        fb.pendingForge=true; fb.forgeWhat=what;
        fb.constructTotal=fb.constructT=(lvl==0?45f:72f);
        fb.buildSite=null;
        return true;
    }
    void ApplyForgeUpgrade(int team,string what)
    {
        if(what=="armor") armorLvl[team]++; else if(what=="weapon") weaponLvl[team]++; else if(what=="bow") bowLvl[team]++; else shieldLvl[team]++;
        foreach(var e in entities){
            // Instinct 189900 (Adam 28 Dec): the medic and the ship are the only units that
            // hand-roll their spawn, and they carry def == null, so this filter excluded them
            // from every forge card - no damage, no hp. The filter was over-broad: nothing in
            // this loop reads e.def at all (the trim below only touches model materials, and
            // the stat maths uses e.ranged), so there is nothing to split off. A medic's dmg is
            // 0, so the weapon card scales zero and the armour card gives it the hp it should
            // have had all along.
            if(!e.isUnit||e.team!=team||!e.Alive) continue;
            if(what=="weapon"&&!e.ranged) e.dmg*=1.12f;       // sword card: melee
            else if(what=="bow"&&e.ranged) e.dmg*=1.12f;      // bow card: ranged
            else if(what=="armor"||what=="shield") { e.maxHp*=what=="armor"?1.12f:1.08f; e.hp*=what=="armor"?1.12f:1.08f; }
            // visual: golden trim grows with upgrade level
            if(e.model!=null) foreach(var r in e.model.GetComponentsInChildren<MeshRenderer>()){
                if(r.material!=null && r.material.HasProperty("_Color")){
                    var col=r.material.color;
                    r.material.color=new Color(Mathf.Min(1f,col.r+0.10f),Mathf.Min(1f,col.g+0.07f),col.b*0.92f,col.a);
                }
            }
            Burst(e.Pos+Vector3.up*1.6f,UiFactory.Gold,10);
        }
        if(team==0){
            game.ShowBanner(what=="armor"?Loc.T("bn.armor_up",armorLvl[team])
                :what=="weapon"?Loc.T("bn.sword_up",weaponLvl[team])
                :what=="bow"?Loc.T("bn.bow_up",bowLvl[team])
                :Loc.T("bn.shield_up",shieldLvl[team]));
            AudioManager.PlayId("bld_forge_upgrade"); game.RefreshBattleHud();
        }
    }

    public int GarrisonCap(Entity tower){ return 4+(tower.buildingLevel-1); }
    public int SendArchersToTower(Entity tower)
    {
        if(tower==null||tower.kind!="archertower") return 0;
        int sent=0;
        var cands=new List<Entity>();
        foreach(var e in entities)
            if(e.team==tower.team&&e.Alive&&e.isUnit&&e.ranged&&e.def!=null&&
               e.garrisonTower==null&&!e.downed&&!e.inHospital) cands.Add(e);
        cands.Sort((a,c)=>Vector3.Distance(a.Pos,tower.Pos).CompareTo(Vector3.Distance(c.Pos,tower.Pos)));
        foreach(var e in cands){
            if(tower.garrison>=GarrisonCap(tower)) break;
            e.garrisonTower=tower; tower.garrison++; sent++;
            // visible on top of the tower in a ring, ring sized to the
            // measured tower footprint, feet on the measured top
            // Instinct 186450: archers stand ON the stone platform at
            // the dome base (platformY), spread on a ring inside the
            // parapet -- was ring r1.59 at the 13.694 dome/finial tip
            // with no platform under them.
            float ang=(tower.garrison-1)*(Mathf.PI*2f/Mathf.Max(1,GarrisonCap(tower)))+0.4f;
            float ringR=0.86f*(tower.radius>0.01f?tower.radius:3.974f);
            float topY=tower.platformY>0.1f?tower.platformY:GameBootstrap.ArcherTowerPlatformY(tower.civ);
            e.transform.position=tower.Pos+new Vector3(Mathf.Cos(ang)*ringR,topY,Mathf.Sin(ang)*ringR);
            e.holdPosition=true; e.hasOrder=false; e.vel=Vector3.zero; e.SetAnim(0);
        }
        if(sent>0){
            tower.range=UnitDef.TowerRange; // TowerRange / ArcherRange = 3x archer range from tower height
            tower.dmg=TowerBaseDamage+TowerGarrisonDamage*tower.garrison; tower.rate=1.7f; // 187512: base + garrison, never zero
            RefreshGarrisonVisual(tower); // Instinct 186450: all archers drawn on the platform
            if(tower.team==0) game.ShowBanner(Loc.T("bn.garrison_up",tower.garrison+"/"+GarrisonCap(tower),Mathf.RoundToInt(UnitDef.TowerRange/UnitDef.Get("archer").range)));
        }
        return sent;
    }
    // v3.9.3 Adam: garrison was a one-way trip. A garrisoned archer had no way out of the tower,
    // and when his tower died he stayed frozen at that spot: skipped by UpdateUnits, skipped by the
    // target picker, still counted in SupplyUsed. He is an ordinary unit again, standing beside it.
    // v3.9.8 Adam: four archers on a 2.36 m tower, each still wearing a 1.5 m selection disc, read as
    // one blue blob. One of them is drawn; the rest are alive, still garrisoned, still counted in
    // tower.dmg, and come back whole when the garrison is released.
    void SetUnitRenderers(Entity e,bool on)
    {
        if(e.model==null) return;
        foreach(var r in e.model.GetComponentsInChildren<Renderer>(true)) r.enabled=on;
    }
    // Instinct 186450: ALL garrisoned archers are drawn, standing on
    // the platform ring (the old one-drawn rule left three floating
    // team discs at dome-tip height and read as a bug). Team discs
    // stay hidden while garrisoned (LateUpdate ring rule below).
    public void RefreshGarrisonVisual(Entity tower)
    {
        if(tower==null) return;
        foreach(var e in entities){
            if(e.garrisonTower!=tower||!e.Alive) continue;
            SetUnitRenderers(e,true);
            if(e.teamRing!=null) e.teamRing.SetActive(false);
        }
    }
    public int ReleaseGarrison(Entity tower)
    {
        if(tower==null) return 0;
        int n=0;
        float r=(tower.radius>0.01f?tower.radius:1.7f)+1.2f;
        foreach(var e in entities){
            if(e.garrisonTower!=tower) continue;
            float ang=n*1.9f;
            e.garrisonTower=null;
            e.holdPosition=false; e.joining=e.battalionId>0; e.hasOrder=e.joining;
            e.vel=Vector3.zero; e.hunterState=0;
            if(e.model!=null) e.model.SetActive(true);
            SetUnitRenderers(e,true); // v3.9.8: a released archer comes back drawn, ring and all
            e.transform.position=tower.Pos+new Vector3(Mathf.Cos(ang)*r,0f,Mathf.Sin(ang)*r);
            ClampToLand(e);
            e.SetAnim(1); // walks back to his battalion
            n++;
        }
        tower.garrison=0; tower.dmg=TowerBaseDamage; // 187512: empty tower keeps its base shot
        return n;
    }
    public void EndMatch(int winner) // 0 player,1 cpu,-1 draw
    {
        if(over) return;
        over=true; running=false;
        // voice (Kesho 2026-12-30 07:10 EET via main): the result line. A draw has no clip, so
        // it stays silent rather than borrowing one.
        if(winner==0) VoiceAlerts.Say("win"); else if(winner==1) VoiceAlerts.Say("lose");
        // 187080: a release with no subsequent attack order before match end
        // is reported as none, not silently dropped.
        if(cpuRecallAwaitAttack){
            Debug.Log("[TKRECALL] t="+matchElapsed.ToString("F1")+
                      " firstAttackAfterRelease dt=none episode="+cpuRecallReleaseEpisode+
                      " matchEnded waited="+(matchElapsed-cpuRecallReleaseT).ToString("F1"));
            cpuRecallAwaitAttack=false;
        }
        // v3.9.14 (Instinct, 25 Dec): the match's own epitaph. Log only. Nothing here changes a number or a
        // rule. It answers the three questions a run has to answer: did it end, after how long, and with how
        // many units left on each side. winner and matchElapsed are both already in this method's scope.
        {
            int pu=0,cu=0;
            foreach(var e in entities) if(e.isUnit&&e.Alive&&e.kind!="deer"){ if(e.team==0) pu++; else cu++; }
            Debug.Log("[TKMATCH] over t="+matchElapsed.ToString("F1")+"s winner="+winner+
                      " playerUnits="+pu+" cpuUnits="+cu+
                      " playerGold="+Mathf.RoundToInt(elixirP)+" cpuGold="+Mathf.RoundToInt(elixirC));
        }
        AudioManager.StopBattleLoops(); // drums/construct/tank/gallop stop here: Update no longer runs to stop them
        AudioManager.SetAmbience(null);
        if(winner==0){ game.AddEventProgress("wins",1); game.AddXp(40); }
        game.OnMatchEnd(winner);
    }

    // ---- layered FX: core flash + sparks + smoke + shockwave ring + light ----
    static Material _fxMat;
    public static Material FxMat(){ // gfx4: shared soft-dot particle material
        if(_fxMat!=null) return _fxMat;
        var sh=Shader.Find("Sprites/Default");
        _fxMat=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
        // v3.9: a sprite material with no texture draws every particle as a hard white square,
        // which is what the white blobs on the field were. One soft round dot is generated here
        // and reused, so a spark reads as a spark at any size.
        _fxMat.mainTexture=FxDot();
        return _fxMat;
    }
    static Texture2D _fxDot;
    static Texture2D FxDot(){
        if(_fxDot!=null) return _fxDot;
        const int S=64;
        var t=new Texture2D(S,S,TextureFormat.RGBA32,false);
        t.name="FxDot";
        t.wrapMode=TextureWrapMode.Clamp;
        var px=new Color[S*S];
        for(int y=0;y<S;y++) for(int x=0;x<S;x++){
            float dx=(x+0.5f)/S*2f-1f, dy=(y+0.5f)/S*2f-1f;
            float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
            a*=a;                       // soft core, no hard rim
            px[y*S+x]=new Color(1f,1f,1f,a);
        }
        t.SetPixels(px); t.Apply();
        _fxDot=t;
        return t;
    }
    ParticleSystem FxLayer(Vector3 pos,Color color,int count,float speed,float size,float life,
                           float gravity,ParticleSystemShapeType shapeType,float radius,float coneAngle=25f)
    {
        // v2.4 perf: particle budget by quality tier (phone stutter)
        float qf=game!=null?(game.qualityTier==0?0.30f:game.qualityTier==1?0.55f:0.85f):1f;
        count=Mathf.Clamp(Mathf.RoundToInt(count*qf),2,60);
        var go=FxPool.ParticleFx(); // pooled since 2026-12-28: same numbers, no new object
        go.transform.position=pos;
        var ps=go.GetComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Clear();
        var main=ps.main;
        main.duration=0.4f; main.loop=false;
        main.startLifetime=new ParticleSystem.MinMaxCurve(life*0.6f,life);
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*0.45f,speed);
        main.startSize=new ParticleSystem.MinMaxCurve(size*0.6f,size*1.5f);
        main.startColor=new ParticleSystem.MinMaxGradient(color,
            new Color(color.r,color.g,color.b,0f));
        main.gravityModifier=gravity;
        main.maxParticles=Mathf.Max(count,1);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=ps.emission; em.rateOverTime=0;
        em.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)Mathf.Max(count,1))});
        var shape=ps.shape; shape.shapeType=shapeType; shape.radius=radius; shape.angle=coneAngle;
        var col=ps.colorOverLifetime; col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(color,0f),new GradientColorKey(color,1f)},
                     new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(0.85f,0.55f),new GradientAlphaKey(0f,1f)});
        col.color=grad;
        var sol=ps.sizeOverLifetime; sol.enabled=true;
        sol.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,1f,1f,0.25f));
        var rend=ps.GetComponent<ParticleSystemRenderer>();
        // the pooled object already carries the shared soft-dot material: no clone per layer
        rend.sharedMaterial=FxMat(); rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        go.GetComponent<PooledFx>().Arm(life+0.6f); // was Destroy(go,life+0.6f)
        return ps;
    }
    // Instinct 188601: brief=true caps every layer at 0.5 s - used for
    // the golden completion flash, which Adam read as fire. Measured
    // from code before: core sphere 0.22 s, sparks life 0.65 s, rising
    // gold embers 0.8 s (the fire read), ring 0.42 s / light 0.3 s /
    // smoke 1.5 s only at count>=18 (completion is 14, so none of those).
    // Octopus ink (Kesho, 2026-12-29): the same pooled particle layer Burst uses, in ink
    // colour, small and heavy so it falls instead of flashing. Twelve particles, no new
    // texture, no new object lifetime to manage.
    public void InkBurst(Vector3 pos)
    {
        FxLayer(pos+Vector3.up*0.9f,new Color(0.10f,0.06f,0.18f,0.92f),12,2.0f,0.30f,0.95f,0.9f,
                ParticleSystemShapeType.Sphere,0.35f);
        FxLayer(pos+Vector3.up*0.6f,new Color(0.06f,0.04f,0.12f,0.75f),6,1.1f,0.45f,1.2f,1.1f,
                ParticleSystemShapeType.Sphere,0.25f);
    }

    public void Burst(Vector3 pos,Color color,int count,bool brief=false)
    {
        float scale=Mathf.Clamp(count/28f,0.45f,2.6f);
        // core flash: expanding glowing sphere, fades fast (pooled since 2026-12-28)
        var flash=FxPool.Flash();
        flash.transform.position=pos; flash.transform.localScale=Vector3.one*0.35f*scale;
        flash.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(1f,0.92f,0.72f,0.9f);
        var ff=flash.GetComponent<FxFlash>(); ff.Rewind(); ff.Init(1.5f*scale,0.22f);
        // sparks flying out with gravity + stretch feel via small size/high speed
        FxLayer(pos,color,count,5.2f*scale,0.15f,brief?0.45f:0.65f,0.55f,ParticleSystemShapeType.Sphere,0.22f);
        // bright core embers rising
        FxLayer(pos,new Color(1f,0.82f,0.45f),Mathf.Max(4,count/3),2.0f*scale,0.22f,brief?0.5f:0.8f,-0.25f,
                ParticleSystemShapeType.Sphere,0.3f);
        if(count>=18){
            // smoke rolling up + shockwave ring + light pop for big hits
            FxLayer(pos+Vector3.up*0.3f,new Color(0.32f,0.30f,0.32f,0.55f),count/2,1.5f*scale,0.55f,1.5f,-0.35f,
                    ParticleSystemShapeType.Sphere,0.45f);
            var ring=FxPool.Ring();
            ring.transform.position=new Vector3(pos.x,Mathf.Max(0.12f,pos.y-0.7f),pos.z);
            ring.transform.localScale=new Vector3(0.4f,0.05f,0.4f);
            ring.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(color.r,color.g,color.b,0.55f);
            var rf=ring.GetComponent<FxFlash>(); rf.Rewind(); rf.Init(4.2f*scale,0.42f,true);
            var lgo=FxPool.LightFx();
            lgo.transform.position=pos+Vector3.up*0.6f;
            var li=lgo.GetComponent<Light>();
            li.type=LightType.Point; li.color=color; li.intensity=2.6f*scale; li.range=7f*scale;
            var lf=lgo.GetComponent<FxFlash>(); lf.Rewind(); lf.Init(0f,0.3f,false,li);
        }
    }
    // 2026-12-28 (Kesho's VFX ask, via Muse): a catapult hit had a sound and a damage number
    // and no arrival of its own - the one weapon whose whole read is the impact. Its own
    // effect now, scaled by the damage that landed: stone dust going out sideways, dark debris
    // that falls, a ground shockwave ring. No bright core, no rising embers and no light pop,
    // because Adam read a Burst used as dust as fire, and a catapult hit is stone on stone.
    public void CatapultImpact(Vector3 pos,float dmg)
    {
        // catapult impact v2 (Echo, approved 191400): the approved landing effect, on the same
        // point as the procedural dust below, which stays - the machine's behaviour is unchanged.
        var ciCam=Camera.main;
        CatapultImpactFx.Spawn(pos,ciCam!=null?Vector3.Distance(ciCam.transform.position,pos):20f);
        float s=Mathf.Clamp(dmg/26f,0.6f,2.4f); // 26 = a plain catapult hit on a building
        Vector3 g=new Vector3(pos.x,Mathf.Max(0.10f,pos.y-0.85f),pos.z); // the effect belongs on the ground
        // dust: sandy, out and low, settles - the same family as construction dust, not smoke
        FxLayer(g,new Color(0.72f,0.66f,0.55f,0.85f),Mathf.RoundToInt(15f*s),2.6f*s,0.40f*s,0.9f,0.30f,
                ParticleSystemShapeType.Hemisphere,0.30f*s);
        // debris: darker, faster, and it comes back down
        FxLayer(g+Vector3.up*0.20f,new Color(0.34f,0.31f,0.29f),Mathf.RoundToInt(9f*s),3.4f*s,0.15f*s,0.8f,1.35f,
                ParticleSystemShapeType.Hemisphere,0.22f*s);
        // ground shockwave: a flat ring that runs out and fades
        var ring=FxPool.Ring();
        ring.transform.position=g;
        ring.transform.localScale=new Vector3(0.35f,0.05f,0.35f);
        ring.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(0.85f,0.80f,0.68f,0.45f);
        var rf=ring.GetComponent<FxFlash>(); rf.Rewind(); rf.Init(3.2f*s,0.34f,true);
    }
    // Instinct 188614: DustBurst is THE construction dust effect and is
    // used for nothing else. Sandy (0.72,0.66,0.55), particles go out
    // horizontally and low and settle - no rising embers, no flash, no
    // light, no shockwave ring, no smoke. Life 0.6 s, fades out at the
    // end. Burst is an explosion function; using it as dust is exactly
    // the fire Adam saw at placement. Manual EmitParams so every
    // particle's velocity is horizontal by construction, never upward.
    public void DustBurst(Vector3 pos,float diameter,int count)
    {
        float qf=game!=null?(game.qualityTier==0?0.30f:game.qualityTier==1?0.55f:0.85f):1f;
        count=Mathf.Clamp(Mathf.RoundToInt(count*qf),2,60);
        var go=new GameObject("DustBurst"); go.transform.position=pos;
        var ps=go.AddComponent<ParticleSystem>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.duration=0.6f; main.loop=false;
        main.startLifetime=0.6f;
        main.startSpeed=0f; // velocity is per-particle below, horizontal only
        main.startSize=new ParticleSystem.MinMaxCurve(0.35f,0.6f);
        main.startColor=new Color(0.72f,0.66f,0.55f,0.75f);
        main.gravityModifier=0.25f; // settles back down, never rises
        main.maxParticles=Mathf.Max(count,1);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=ps.emission; em.rateOverTime=0f;
        var shape=ps.shape; shape.enabled=false;
        var col=ps.colorOverLifetime; col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(new Color(0.72f,0.66f,0.55f),0f),
                           new GradientColorKey(new Color(0.72f,0.66f,0.55f),1f)},
                     new[]{new GradientAlphaKey(0.75f,0f),new GradientAlphaKey(0.6f,0.55f),
                           new GradientAlphaKey(0f,1f)}); // fades out at the end
        col.color=grad;
        var sol=ps.sizeOverLifetime; sol.enabled=true;
        sol.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,0.7f,1f,1.5f));
        var rend=ps.GetComponent<ParticleSystemRenderer>();
        rend.material=FxMat(); rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        float radius=diameter*0.5f;
        for(int i=0;i<count;i++){
            float ang=(i/(float)count)*Mathf.PI*2f+Random.Range(-0.25f,0.25f);
            var dir=new Vector3(Mathf.Cos(ang),0f,Mathf.Sin(ang));
            var ep=new ParticleSystem.EmitParams();
            ep.position=pos+dir*Random.Range(radius*0.25f,radius*0.7f)
                        +Vector3.up*Random.Range(0f,0.15f);
            ep.velocity=dir*Random.Range(0.9f,1.9f)+Vector3.up*Random.Range(0.05f,0.3f);
            ep.startLifetime=0.6f;
            ep.startSize=Random.Range(0.35f,0.6f);
            ep.startColor=new Color(0.72f,0.66f,0.55f,0.75f);
            ps.Emit(ep,1);
        }
        Destroy(go,1.2f);
    }
    // Instinct 188614: the completion reward flash - golden sphere only,
    // exactly 0.25 s. No sparks, no embers, no light: short, not an explosion.
    void GoldFlash(Vector3 pos)
    {
        var flash=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(flash.GetComponent<Collider>());
        flash.transform.position=pos; flash.transform.localScale=Vector3.one*0.35f;
        var fm=Models.SafeMaterial("Unlit/Color");
        fm.color=new Color(1f,0.85f,0.3f,0.9f);
        fm.SetFloat("_Mode",3f); fm.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        fm.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        fm.SetInt("_ZWrite",0); fm.EnableKeyword("_ALPHABLEND_ON"); fm.renderQueue=3000;
        flash.GetComponent<MeshRenderer>().material=fm;
        flash.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.AddComponent<FxFlash>().Init(1.5f,0.25f);
    }
    public void SplashFx(Vector3 pos,int count=16)
    {   // water splash: white-blue droplets up + foam ring
        FxLayer(pos,new Color(0.85f,0.96f,1f),count,3.4f,0.13f,0.6f,0.9f,
                ParticleSystemShapeType.Cone,0.25f,32f);
        FxLayer(pos,new Color(0.55f,0.85f,0.95f),count/2,1.6f,0.2f,0.5f,0.4f,
                ParticleSystemShapeType.Sphere,0.35f);
    }
    public void MagicSwirl(Vector3 pos,Color color,int count=26)
    {   // spiralling magic motes
        var ps=FxLayer(pos,color,count,1.1f,0.17f,1.1f,-0.55f,ParticleSystemShapeType.Cone,0.55f,18f);
        var rot=ps.rotationOverLifetime; rot.enabled=true; rot.z=new ParticleSystem.MinMaxCurve(2.4f);
        FxLayer(pos+Vector3.up*0.8f,new Color(1f,1f,1f),count/3,0.7f,0.12f,0.9f,-0.7f,
                ParticleSystemShapeType.Sphere,0.5f);
    }
    public void FireCone(Vector3 from,Vector3 to)
    {   // dragon breath: cone of flame from mouth toward target
        var dir=(to-from); if(dir.sqrMagnitude<0.01f) return;
        var go=new GameObject("FireCone"); go.transform.position=from;
        go.transform.rotation=Quaternion.LookRotation(dir.normalized);
        var ps=go.AddComponent<ParticleSystem>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main; main.duration=0.55f; main.loop=false;
        main.startLifetime=new ParticleSystem.MinMaxCurve(0.35f,0.7f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(6f,10f);
        main.startSize=new ParticleSystem.MinMaxCurve(0.35f,0.9f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,0.55f,0.12f),new Color(1f,0.25f,0.05f,0f));
        main.maxParticles=90; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=ps.emission; em.rateOverTime=160f;
        var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=17f; shape.radius=0.3f;
        var sol=ps.sizeOverLifetime; sol.enabled=true;
        sol.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,0.5f,1f,1.9f));
        var rend=ps.GetComponent<ParticleSystemRenderer>();
        rend.material=FxMat(); rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play(); Destroy(go,1.6f);
        var li=new GameObject("FireLight").AddComponent<Light>();
        li.transform.position=from+dir.normalized*1.6f;
        li.type=LightType.Point; li.color=new Color(1f,0.55f,0.18f); li.intensity=3.2f; li.range=9f;
        li.gameObject.AddComponent<FxFlash>().Init(0f,0.6f,false,li);
    }
    // the destroyed structure's real footprint across, in metres: the model's own renderer bounds
    // while it is still standing, else the measured rect this project already keeps per kind
    float StructureFootprint(Entity t)
    {
        if(t==null) return 6f;
        if(t.model!=null){
            var rs=t.model.GetComponentsInChildren<Renderer>(true);
            if(rs.Length>0){
                var b=rs[0].bounds;
                for(int i=1;i<rs.Length;i++) if(rs[i]!=null) b.Encapsulate(rs[i].bounds);
                float f=Mathf.Max(b.size.x,b.size.z);
                if(f>0.5f) return f;
            }
        }
        var he=GameBootstrap.BuildingHalfExtents(t.kind,CivOf(t.team));
        return Mathf.Max(2f,Mathf.Max(he.x,he.y)*2f);
    }

    // the dead body's real height, measured before anything is taken away: the death effect is
    // sized to the soldier in front of it, not to a table of nominal heights
    float UnitHeightOf(Entity t)
    {
        float h=0f;
        if(t!=null&&t.model!=null){
            var rs=t.model.GetComponentsInChildren<Renderer>(true);
            for(int i=0;i<rs.Length;i++) if(rs[i]!=null) h=Mathf.Max(h,rs[i].bounds.size.y);
        }
        return h>0.3f?h:1.7f;
    }

    public void CollapseFx(Vector3 pos){ CollapseFx(pos,6f); }
    public void CollapseFx(Vector3 pos,float footprintM)
    {   // building collapse: the approved demolition asset (Echo v1) - dust cloud, falling debris
        // and a rubble pile - sized to the footprint of the building that fell. The particle layers
        // that stood in for it stay as the fallback if the asset does not load.
        float dmDist=Vector3.Distance(Camera.main!=null?Camera.main.transform.position:pos,pos);
        var dm=BuildingDemolitionFx.Spawn(pos,dmDist,footprintM);
        if(dm!=null){
            Burst(pos+Vector3.up*1.2f,new Color(0.95f,0.62f,0.30f),36);
            return;
        }
        FxLayer(pos+Vector3.up*0.6f,new Color(0.62f,0.55f,0.45f,0.7f),60,3.4f,0.8f,1.9f,-0.12f,
                ParticleSystemShapeType.Sphere,1.4f);
        FxLayer(pos+Vector3.up*1f,new Color(0.45f,0.38f,0.30f),42,5.5f,0.22f,1.1f,0.85f,
                ParticleSystemShapeType.Sphere,1.0f);
        Burst(pos+Vector3.up*1.2f,new Color(0.95f,0.62f,0.30f),36);
    }
}


// ======================= construction stages (Adam, batch 2) =======================
// The finished mesh is hidden while a building is under construction and three stages are
// built procedurally from the building's own footprint: foundation + scaffolding, walls,
// roof. Stages cross-fade (alpha), never toggle, and rise from 15% to full height. When the
// timer ends the finished mesh is restored at exactly the scale it had, so nothing that
// depends on the building's size, position or collider moves.
public class BuildSite : MonoBehaviour
{
    Entity owner; BattleManager bm;
    Transform[] stageRoot = new Transform[3];
    Renderer[][] stageR = new Renderer[3][];
    Material[] mat = new Material[3];
    float[] alpha = new float[3];
    Vector3 size; Vector3 centre;
    SiteWorker worker;
    // Instinct 187927: dedicated construction progress bar + dark timber
    // trim material (stage-1 framing), alpha tied to stage 1.
    Material matTrim;
    Transform progRoot, progFgT; float progW;
    public float progFrac; // 187927 proof log: last SetProgress fraction

    public static BuildSite Begin(Entity e, BattleManager bm)
    {
        if (e == null || e.model == null) return null;
        var go = new GameObject("BuildSite_" + e.kind);
        go.transform.SetParent(e.transform, false);
        go.transform.localPosition = Vector3.zero;
        var bs = go.AddComponent<BuildSite>();
        bs.owner = e; bs.bm = bm;
        bs.Build();
        return bs;
    }

    void Build()
    {
        // footprint measured from the finished model while it is still visible
        bool has = false; Bounds b = new Bounds(owner.transform.position, Vector3.one);
        foreach (var r in owner.model.GetComponentsInChildren<Renderer>())
        {
            if (r == null) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        size = has ? b.size : Vector3.one * 2f;
        size.x = Mathf.Max(0.6f, size.x); size.z = Mathf.Max(0.6f, size.z); size.y = Mathf.Max(0.6f, size.y);
        Vector3 wc = owner.transform.InverseTransformPoint(b.center);
        centre = new Vector3(wc.x, 0f, wc.z);

        // trim material first: stage 1 framing boxes take it in BuildStage
        matTrim = StageMaterial(0);
        matTrim.color = new Color(0.30f, 0.18f, 0.09f, 0f);
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Stage" + i);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.zero;
            stageRoot[i] = g.transform;
            mat[i] = StageMaterial(i);
            var list = new System.Collections.Generic.List<Renderer>();
            BuildStage(i, list);
            stageR[i] = list.ToArray();
            SetStage(i, 0f);
        }

        BuildProgressBar();

        // the finished mesh waits until the timer ends
        owner.model.SetActive(false);
        // Adam 189088 + 188712: no fake per-site worker any more. The old
        // SiteWorker stood at a fixed (0.95,0.95) from the centre - inside
        // the footprint, buried in the stage walls - and hammered even on
        // queued sites whose timer had not started. The one real builder
        // per castle (BuilderTick/BuilderSpot) is the worker Adam sees,
        // and a queued site honestly shows nobody until he arrives.
        worker = null;
    }

    static Material StageMaterial(int i)
    {
        var m = Models.SafeMaterial("Standard");
        // Instinct 187365: stage 0 is the scaffold, so it is wood-brown,
        // clearly apart from the wall/roof tones it stands in front of.
        // 187927: scaffold much darker than the walls it stands against,
        // walls lighter stone - the site must not read as one tan box.
        Color c = i == 0 ? new Color(0.34f, 0.20f, 0.10f) : i == 1 ? new Color(0.74f, 0.67f, 0.55f) : new Color(0.42f, 0.28f, 0.20f);
        c.a = 1f;
        m.color = c;
        m.SetFloat("_Mode", 3f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_ALPHABLEND_ON");
        m.renderQueue = 3000;
        return m;
    }

    void BuildStage(int stage, System.Collections.Generic.List<Renderer> list)
    {
        float w = size.x, d = size.z, h = size.y;
        if (stage == 0)
        {
            // foundation slab + scaffolding standing OUTSIDE the walls
            // (Instinct 187365): poles/rails used to sit exactly on the
            // wall plane, so once stage 1 faded in the scaffold was
            // swallowed and the site read as a finished box from far.
            // Offset 0.28 m out, rails on all four sides, full height
            // for the whole build - "still building" at a glance.
            Box(list, stage, centre + new Vector3(0, 0.08f, 0), new Vector3(w * 1.06f, 0.16f, d * 1.06f));
            // Instinct 187927: scaffold readable at gameplay zoom - poles
            // 0.09 -> 0.24 thick, rails 0.07 -> 0.17, a mid pole on every
            // face, walk planks at both rail levels and diagonal braces
            // front/back, all in the dark stage-0 wood against light walls.
            float ox = w * 0.5f + 0.34f, oz = d * 0.5f + 0.34f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box(list, stage, centre + new Vector3(sx * ox, h * 0.48f, sz * oz),
                        new Vector3(0.24f, h * 0.96f, 0.24f));
            for (int s = -1; s <= 1; s += 2)
            {
                Box(list, stage, centre + new Vector3(0, h * 0.48f, s * oz), new Vector3(0.20f, h * 0.96f, 0.20f));
                Box(list, stage, centre + new Vector3(s * ox, h * 0.48f, 0), new Vector3(0.20f, h * 0.96f, 0.20f));
                Box(list, stage, centre + new Vector3(0, h * 0.35f, s * oz), new Vector3(w + 0.68f, 0.17f, 0.17f));
                Box(list, stage, centre + new Vector3(0, h * 0.75f, s * oz), new Vector3(w + 0.68f, 0.17f, 0.17f));
                Box(list, stage, centre + new Vector3(s * ox, h * 0.35f, 0), new Vector3(0.17f, 0.17f, d + 0.68f));
                Box(list, stage, centre + new Vector3(s * ox, h * 0.75f, 0), new Vector3(0.17f, 0.17f, d + 0.68f));
                // walk planks inside the rails, front/back
                Box(list, stage, centre + new Vector3(0, h * 0.35f - 0.10f, s * (oz - 0.30f)), new Vector3(w + 0.4f, 0.09f, 0.55f));
                Box(list, stage, centre + new Vector3(0, h * 0.75f - 0.10f, s * (oz - 0.30f)), new Vector3(w + 0.4f, 0.09f, 0.55f));
                // diagonal braces on front/back faces
                float diagLen = Mathf.Sqrt(w * w * 0.25f + h * h * 0.16f);
                float diagAng = Mathf.Atan2(h * 0.4f, w * 0.5f) * Mathf.Rad2Deg;
                BoxRot(list, stage, centre + new Vector3(-w * 0.25f, h * 0.55f, s * oz),
                    new Vector3(diagLen, 0.14f, 0.14f), Quaternion.Euler(0, 0, diagAng));
                BoxRot(list, stage, centre + new Vector3(w * 0.25f, h * 0.55f, s * oz),
                    new Vector3(diagLen, 0.14f, 0.14f), Quaternion.Euler(0, 0, -diagAng));
            }
        }
        else if (stage == 1)
        {
            // four walls rising to 82% of the final height.
            // Instinct 187927: not a plain tan box - front wall has a door
            // opening with a lintel, corner posts and dark timber bands
            // (matTrim) frame every face, top rim beam caps the walls.
            float wh = h * 0.82f;
            float doorW = Mathf.Min(1.4f, w * 0.28f), doorH = wh * 0.62f;
            float segW = (w - doorW) * 0.5f;
            Box(list, stage, centre + new Vector3(-(doorW + segW) * 0.5f, wh * 0.5f, d * 0.5f), new Vector3(segW, wh, 0.16f));
            Box(list, stage, centre + new Vector3((doorW + segW) * 0.5f, wh * 0.5f, d * 0.5f), new Vector3(segW, wh, 0.16f));
            Box(list, stage, centre + new Vector3(0, (wh + doorH) * 0.5f, d * 0.5f), new Vector3(doorW, wh - doorH, 0.16f));
            Box(list, stage, centre + new Vector3(0, wh * 0.5f, -d * 0.5f), new Vector3(w, wh, 0.16f));
            Box(list, stage, centre + new Vector3(w * 0.5f, wh * 0.5f, 0), new Vector3(0.16f, wh, d));
            Box(list, stage, centre + new Vector3(-w * 0.5f, wh * 0.5f, 0), new Vector3(0.16f, wh, d));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    BoxTrim(list, stage, centre + new Vector3(sx * w * 0.5f, wh * 0.5f, sz * d * 0.5f),
                        new Vector3(0.30f, wh, 0.30f));
            for (int s = -1; s <= 1; s += 2)
            {
                BoxTrim(list, stage, centre + new Vector3(0, wh * 0.45f, s * (d * 0.5f + 0.04f)), new Vector3(w + 0.1f, 0.20f, 0.20f));
                BoxTrim(list, stage, centre + new Vector3(0, wh - 0.08f, s * (d * 0.5f + 0.04f)), new Vector3(w + 0.24f, 0.24f, 0.24f));
                BoxTrim(list, stage, centre + new Vector3(s * (w * 0.5f + 0.04f), wh * 0.45f, 0), new Vector3(0.20f, 0.20f, d + 0.1f));
                BoxTrim(list, stage, centre + new Vector3(s * (w * 0.5f + 0.04f), wh - 0.08f, 0), new Vector3(0.24f, 0.24f, d + 0.24f));
            }
        }
        else
        {
            // roof closing: flat slab plus a low ridge
            Box(list, stage, centre + new Vector3(0, h * 0.92f, 0), new Vector3(w * 1.12f, 0.18f, d * 1.12f));
            Box(list, stage, centre + new Vector3(0, h * 1.0f, 0), new Vector3(w * 0.55f, 0.16f, d * 0.55f));
        }
    }

    void Box(System.Collections.Generic.List<Renderer> list, int stage, Vector3 localPos, Vector3 localSize)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
        go.transform.SetParent(stageRoot[stage], false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localSize;
        var r = go.GetComponent<MeshRenderer>();
        r.material = mat[stage];
        // Instinct 188599: cast shadows on the stage meshes, keep the fade.
        // The weight comes from the shadow, not opacity. SetStage turns
        // casting off while a stage is still invisible (alpha ~0), so a
        // not-yet-risen wall never throws a full shadow.
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        r.receiveShadows = false;
        list.Add(r);
    }

    void BoxRot(System.Collections.Generic.List<Renderer> list, int stage, Vector3 localPos, Vector3 localSize, Quaternion rot)
    {
        Box(list, stage, localPos, localSize);
        list[list.Count - 1].transform.localRotation = rot;
    }

    void BoxTrim(System.Collections.Generic.List<Renderer> list, int stage, Vector3 localPos, Vector3 localSize)
    {
        Box(list, stage, localPos, localSize);
        if (matTrim != null) list[list.Count - 1].material = matTrim;
    }

    // Instinct 187927: the construction progress bar the player actually
    // reads - wide dark track + gold fill above the front scaffold,
    // billboarded every frame, sized to the building footprint (never the
    // ~70x5 px health slot that hid behind the HUD). Gold fill width is
    // the build fraction, set in SetProgress.
    // 2026-12-27 residual fix (proof30-gaps audit, Adam «كملو شغل»): the
    // bar was anchored on the fixed +Z face above the roofline, but the
    // default camera sits south-west looking north-east, so +Z is the FAR
    // side and the bar projected under the top HUD / off-frame at proof
    // zoom 0.55. Audit options (a)+(b)+(d), smallest safe set: anchor on
    // the camera-facing side each LateUpdate, lower to scaffold-rail
    // height (0.75h+0.4) so it stays in frame at close zoom, and give the
    // two quads their own materials at renderQueue 3100 so the
    // transparent stage walls (queue 3000, ZWrite 0) can no longer blend
    // over the gold. Depth test stays on (no ZTest Always): the bar sits
    // in front of the near face, it must not show through other buildings.
    void BuildProgressBar()
    {
        progW = Mathf.Clamp(size.x * 0.78f, 2.6f, 14f);
        float ph = Mathf.Clamp(progW * 0.085f, 0.30f, 0.85f);
        var go = new GameObject("ConstructProgress");
        go.transform.SetParent(transform, false);
        progRoot = go.transform;
        var bg = Entity.Quad(progRoot, new Color(0.05f, 0.04f, 0.03f), progW + 0.14f, ph + 0.14f, Vector3.zero);
        var fg = Entity.Quad(progRoot, new Color(1f, 0.78f, 0.18f), progW, ph, new Vector3(0, 0, -0.02f));
        // own materials (not the shared QuadMaterial cache): raising the
        // shared cache entry to queue 3100 would move every bar/ring/flag
        // in the game. Two small materials per site, same lifetime
        // pattern as the stage materials above.
        foreach (var q in new[] { bg, fg })
        {
            var r = q.GetComponent<MeshRenderer>();
            var m = Models.SafeMaterial("Unlit/Color", r.sharedMaterial.color);
            m.renderQueue = 3100;
            r.sharedMaterial = m;
        }
        progFgT = fg.transform;
        progFgT.localScale = new Vector3(0.001f, ph, 1f);
        progFgT.localPosition = new Vector3(-progW * 0.5f, 0, -0.02f);
        PlaceProgressBar();
    }

    void PlaceProgressBar()
    {
        if (progRoot == null || owner == null) return;
        // camera-facing anchor: offset from the footprint centre toward
        // the camera azimuth, just outside the near scaffold face, at
        // rail height instead of above the roofline. Falls back to the
        // old +Z offset only when there is no camera yet.
        Vector3 c = owner.transform.position + new Vector3(centre.x, 0f, centre.z);
        Vector3 toCam = Camera.main != null ? Camera.main.transform.position - c : Vector3.forward;
        toCam.y = 0f;
        if (toCam.sqrMagnitude < 0.01f) toCam = Vector3.forward;
        toCam.Normalize();
        // distance to the footprint edge along the camera azimuth
        // (ellipse approx of the rect) + scaffold offset + clearance
        float ex = size.x * 0.5f, ez = size.z * 0.5f;
        float edge = 1f / Mathf.Sqrt((toCam.x * toCam.x) / (ex * ex) + (toCam.z * toCam.z) / (ez * ez));
        progRoot.position = c + toCam * (edge + 0.55f)
            + Vector3.up * (size.y * 0.75f + 0.4f);
        if (Camera.main != null) progRoot.rotation = Camera.main.transform.rotation;
    }

    void LateUpdate() { PlaceProgressBar(); }

    // Adam 189090: no progress bar over a site no worker has started.
    public void SetProgressBarVisible(bool v)
    {
        if (progRoot != null && progRoot.gameObject.activeSelf != v)
            progRoot.gameObject.SetActive(v);
    }

    void SetStage(int i, float a)
    {
        a = Mathf.Clamp01(a);
        alpha[i] = a;
        if (mat[i] != null)
        {
            var c = mat[i].color; c.a = a; mat[i].color = c;
        }
        if (i == 1 && matTrim != null)
        {
            var tc = matTrim.color; tc.a = a; matTrim.color = tc;
        }
        if (stageR[i] != null)
            foreach (var r in stageR[i]) if (r != null)
                r.shadowCastingMode = a > 0.03f
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off; // 188599
        if (stageRoot[i] != null)
        {
            // never toggled: the stage stays in the scene and only its alpha changes,
            // so the transition cannot pop. The Y rise is the only other motion.
            stageRoot[i].localScale = new Vector3(1f, 0.15f + 0.85f * a, 1f);
        }
    }

    public void SetProgress(float f)
    {
        if (progFgT != null)
        {
            float ff = Mathf.Clamp01(f); progFrac = ff;
            progFgT.localScale = new Vector3(Mathf.Max(0.001f, progW * ff), progFgT.localScale.y, 1f);
            progFgT.localPosition = new Vector3(-progW * (1f - ff) * 0.5f, 0, -0.02f);
        }
        SetStage(0, Mathf.Clamp01(f / 0.10f));
        SetStage(1, Mathf.Clamp01((f - 0.30f) / 0.10f));
        SetStage(2, Mathf.Clamp01((f - 0.62f) / 0.10f));
    }

    public Vector3 DustPoint()
    {
        return owner.transform.position + Vector3.up * (size.y * 0.35f) +
               new Vector3(Random.Range(-size.x * 0.4f, size.x * 0.4f), 0f, Random.Range(-size.z * 0.4f, size.z * 0.4f));
    }

    public void Close()
    {
        if (owner != null && owner.model != null)
        {
            owner.model.transform.localScale = Vector3.one * owner.baseScale;
            owner.model.SetActive(true);
        }
        if (worker != null) { Destroy(worker.gameObject); worker = null; }
        if (isActiveAndEnabled) StartCoroutine(FadeOut());
        else Destroy(gameObject);
    }

    System.Collections.IEnumerator FadeOut()
    {
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / 0.25f);
            for (int i = 0; i < 3; i++) SetStage(i, alpha[i] * k);
            yield return null;
        }
        Destroy(gameObject);
    }
}

// A worker standing at the site for the whole build. It is a visual only: no Entity, so it
// cannot take part in combat, targeting or supply. If the model has no right-arm pivot it
// leans the whole body instead of pretending to hammer with an arm it does not have.
public class SiteWorker : MonoBehaviour
{
    Transform arm, torso;
    Quaternion armQ = Quaternion.identity, torsoQ = Quaternion.identity;
    float t;

    public static SiteWorker Spawn(Transform parent, int civ)
    {
        var go = new GameObject("SiteWorker");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0.95f, 0f, 0.95f);
        var sw = go.AddComponent<SiteWorker>();
        var model = Models.Spawn(Models.UnitModel("worker", civ), go.transform, Vector3.zero, 180f, 0.95f);
        if (model != null)
            foreach (var tr in model.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.EndsWith("_ArmR") && sw.arm == null) { sw.arm = tr; sw.armQ = tr.localRotation; }
                else if (tr.name.EndsWith("_Torso") && sw.torso == null) { sw.torso = tr; sw.torsoQ = tr.localRotation; }
            }
        return sw;
    }

    void Update()
    {
        t += Time.deltaTime;
        float c = Mathf.Repeat(t / 1.1f, 1f);
        float a = c < 0.55f ? Mathf.Sin(c / 0.55f * Mathf.PI * 0.5f) : 1f - Mathf.Clamp01((c - 0.55f) / 0.45f);
        if (arm != null) arm.localRotation = armQ * Quaternion.Euler(-95f * a, 0f, 0f);
        if (torso != null) torso.localRotation = torsoQ * Quaternion.Euler(14f * a, 0f, 0f);
        else if (arm == null) transform.localRotation = Quaternion.Euler(9f * a, 0f, 0f); // no arm pivot: honest body tap
    }
}

// ---- procedural art for the gold mine and the gold store (no new models) ----
// Adam: both must grow with their level like the construction stages do, with
// no new art. Every size here is derived from the bounds of the building's own
// model, so nothing is guessed from a screenshot and nothing floats off a roof.
public static class BuildingArt
{
    static readonly Color WoodC  = new Color(0.42f,0.28f,0.16f);
    static readonly Color WoodD  = new Color(0.27f,0.17f,0.10f);
    static readonly Color StoneC = new Color(0.46f,0.46f,0.49f);
    static readonly Color ShaftC = new Color(0.03f,0.03f,0.05f);
    static readonly Color OreC   = new Color(1f,0.84f,0.25f);

    static Material Mat(Color c){ var m=Models.SafeMaterial("Standard"); m.color=c; return m; }

    static void Piece(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 size,Color c,Vector3 euler,bool rotated)
    {
        var go=GameObject.CreatePrimitive(type);
        var col=go.GetComponent<Collider>(); if(col!=null) UnityEngine.Object.Destroy(col);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=size;
        if(rotated) go.transform.localRotation=Quaternion.Euler(euler);
        var r=go.GetComponent<MeshRenderer>();
        if(r!=null) r.material=Mat(c);
    }
    static void Box(Transform p,string n,Vector3 pos,Vector3 size,Color c){ Piece(p,n,PrimitiveType.Cube,pos,size,c,Vector3.zero,false); }
    static void BoxRot(Transform p,string n,Vector3 pos,Vector3 size,Color c,Vector3 e){ Piece(p,n,PrimitiveType.Cube,pos,size,c,e,true); }
    static void Cyl(Transform p,string n,Vector3 pos,Vector3 size,Color c,Vector3 e){ Piece(p,n,PrimitiveType.Cylinder,pos,size,c,e,true); }
    static void Ball(Transform p,string n,Vector3 pos,float d,Color c){ Piece(p,n,PrimitiveType.Sphere,pos,Vector3.one*d,c,Vector3.zero,false); }

    public static void Build(Entity e)
    {
        if(e==null||e.model==null) return;
        if(e.econArt!=null){ UnityEngine.Object.Destroy(e.econArt); e.econArt=null; }
        var root=new GameObject("EconArt");
        root.transform.SetParent(e.model.transform,false);
        float ms=e.model.transform.localScale.x; if(ms<0.001f) ms=1f;
        root.transform.localScale=Vector3.one/ms;   // children are sized in metres
        root.transform.localPosition=Vector3.zero;
        root.transform.localRotation=Quaternion.identity;
        e.econArt=root;
        Vector3 size,centre;
        Measure(e,out size,out centre);
        int lvl=Mathf.Clamp(e.buildingLevel,1,3);
        // elixirmine v2 is a complete mine: cart, lantern and banner are in the model and
        // BuildingIdle drives them, so the procedural headframe/cart/tower is not built over it.
        // The old rock still gets it, which keeps the old path behind the new one for a bundle.
        if(e.kind=="elixirmine"&&Models.Building("elixirmine",e.team,0)=="rock_detailed_a")
            Mine(root.transform,size,centre,lvl);
        else if(e.kind=="elixirstore") Store(root.transform,size,centre,lvl);
        else if(e.kind=="waterworks") Water(root.transform,size,centre,lvl);
        // Instinct 1897xx (Kesho): every building and store gets the one name-driven idle system
        // here, at the same moment its art is built, so it also re-attaches after an upgrade.
        // Wall, gate and tower opt out inside Attach.
        BuildingIdle.Attach(e);
    }

    static void Measure(Entity e,out Vector3 size,out Vector3 centre)
    {
        size=new Vector3(2f,2f,2f); centre=new Vector3(0f,1f,0f);
        if(e.model==null) return;
        bool has=false; Bounds b=new Bounds(e.transform.position,Vector3.one);
        foreach(var r in e.model.GetComponentsInChildren<Renderer>()){
            if(r==null) continue;
            if(!has){ b=r.bounds; has=true; } else b.Encapsulate(r.bounds);
        }
        if(!has) return;
        Vector3 ls=e.transform.InverseTransformVector(b.size);
        size=new Vector3(Mathf.Abs(ls.x),Mathf.Abs(ls.y),Mathf.Abs(ls.z));
        centre=e.transform.InverseTransformPoint(b.center);
        size.x=Mathf.Max(0.8f,size.x); size.y=Mathf.Max(0.8f,size.y); size.z=Mathf.Max(0.8f,size.z);
    }

    static void Cart(Transform t,Vector3 at)
    {
        Box(t,"CartBody",at+new Vector3(0f,0.30f,0f),new Vector3(0.72f,0.44f,0.5f),WoodD);
        Box(t,"CartOre",at+new Vector3(0f,0.56f,0f),new Vector3(0.56f,0.14f,0.38f),OreC);
        for(int i=-1;i<=1;i+=2)
            Cyl(t,"CartWheel",at+new Vector3(i*0.26f,0.16f,0f),new Vector3(0.3f,0.04f,0.3f),WoodC,new Vector3(90f,0f,0f));
    }

    // L1 shaft with timber frame and one cart, L2 second cart and headframe,
    // L3 a full tower over the shaft.
    static void Mine(Transform t,Vector3 s,Vector3 c,int lvl)
    {
        float w=Mathf.Max(1.1f,s.x*0.55f);
        float h=Mathf.Max(1.0f,s.y);
        float front=c.z+s.z*0.5f; if(front<0.6f) front=0.6f;
        Box(t,"PostL",new Vector3(-w*0.5f,0.85f,front*0.92f),new Vector3(0.16f,1.7f,0.16f),WoodC);
        Box(t,"PostR",new Vector3( w*0.5f,0.85f,front*0.92f),new Vector3(0.16f,1.7f,0.16f),WoodC);
        Box(t,"Lintel",new Vector3(0f,1.78f,front*0.92f),new Vector3(w+0.34f,0.22f,0.26f),WoodD);
        Box(t,"Shaft",new Vector3(0f,0.82f,front*0.99f),new Vector3(w*0.9f,1.6f,0.14f),ShaftC);
        for(int i=-1;i<=1;i+=2)
            Box(t,"Rail",new Vector3(i*0.32f,0.05f,front+1.1f),new Vector3(0.07f,0.06f,2.2f),StoneC);
        Cart(t,new Vector3(0.78f,0f,front+1.15f));
        if(lvl>=2){
            Cart(t,new Vector3(-0.78f,0f,front+1.15f));
            BoxRot(t,"HeadL",new Vector3(-w*0.42f,2.25f,front*0.88f),new Vector3(0.13f,2.6f,0.13f),WoodC,new Vector3(0f,0f,12f));
            BoxRot(t,"HeadR",new Vector3( w*0.42f,2.25f,front*0.88f),new Vector3(0.13f,2.6f,0.13f),WoodC,new Vector3(0f,0f,-12f));
            Cyl(t,"HeadWheel",new Vector3(0f,3.45f,front*0.88f),new Vector3(0.8f,0.07f,0.8f),WoodD,new Vector3(0f,0f,90f));
        }
        if(lvl>=3){
            float tz=c.z-s.z*0.55f;
            Box(t,"Tower",new Vector3(0f,h*0.55f,tz),new Vector3(s.x*0.5f,h*1.1f,s.z*0.5f),StoneC);
            Box(t,"TowerRoof",new Vector3(0f,h*1.12f,tz),new Vector3(s.x*0.6f,0.24f,s.z*0.6f),WoodD);
            Box(t,"TowerTrim",new Vector3(0f,h*0.62f,tz),new Vector3(s.x*0.54f,0.1f,s.z*0.54f),OreC);
            Ball(t,"Finial",new Vector3(0f,h*1.24f,tz),0.26f,OreC);
        }
    }

    // water store: the tank widens and gains a second and third ring, and a
    // standpipe appears at level three. Sized from the building's own bounds, so
    // it sits on the model instead of floating off it.
    static void Water(Transform t,Vector3 s,Vector3 c,int lvl)
    {
        float top=c.y+s.y*0.5f;
        float r=Mathf.Max(0.9f,Mathf.Min(s.x,s.z)*0.55f);
        Color tank=new Color(0.32f,0.55f,0.72f);
        Color band=new Color(0.22f,0.26f,0.30f);
        // iron bands around the barrel at every level
        Cyl(t,"BandLow",new Vector3(c.x,top*0.35f,c.z),new Vector3(r*2.1f,0.06f,r*2.1f),band,Vector3.zero);
        if(lvl>=2){
            Cyl(t,"Tank2",new Vector3(c.x,top+0.45f,c.z),new Vector3(r*1.9f,0.45f,r*1.9f),tank,Vector3.zero);
            Cyl(t,"Band2",new Vector3(c.x,top+0.9f,c.z),new Vector3(r*2.0f,0.06f,r*2.0f),band,Vector3.zero);
        }
        if(lvl>=3){
            Cyl(t,"Tank3",new Vector3(c.x,top+1.15f,c.z),new Vector3(r*1.5f,0.35f,r*1.5f),tank,Vector3.zero);
            Cyl(t,"Band3",new Vector3(c.x,top+1.5f,c.z),new Vector3(r*1.6f,0.06f,r*1.6f),band,Vector3.zero);
            // standpipe and spout, so the extra capacity is readable from above
            Cyl(t,"Standpipe",new Vector3(c.x+r*1.25f,top*0.75f,c.z),new Vector3(0.16f,top*0.75f,0.16f),band,Vector3.zero);
            Box(t,"Spout",new Vector3(c.x+r*1.25f,top*1.35f,c.z),new Vector3(0.7f,0.12f,0.12f),tank);
        }
        // main, 2026-01-01 14:31 EET: the waterworks' Standard slot was the one bare slot that was
        // never a lookup failure. These parts are built here, by this code, after Models.Spawn has
        // already run its binder - so no binder ever walked them and the sheet sat unused while the
        // map key and the file both existed. It is bound where the part is made, which is the only
        // place that can see it. A new material per part, never a mutation of the shared colour
        // material Mat(c) hands out, so no other primitive in the game changes.
        BindStandardSheet(t);
    }
    static void BindStandardSheet(Transform t)
    {
        var tex=Resources.Load<Texture2D>("Models/shared_sheets/standard");
        if(tex==null){ Debug.Log("[TKTEX] waterworks: standard sheet not found at Models/shared_sheets/standard"); return; }
        int n=0;
        foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var m=r.sharedMaterial;
            if(m==null||m.mainTexture!=null||m.name!="Standard") continue;
            var nm=new Material(m);
            nm.mainTexture=tex;
            nm.mainTextureScale=new Vector2(2f,2f);
            nm.color=m.color;                    // the tank and band colours stay the tint
            r.sharedMaterial=nm; n++;
        }
        Debug.Log("[TKTEX] waterworks: standard sheet bound to "+n+" code-built part(s)");
    }
    // L2 a second floor with a gold band, L3 corner towers and gold trim.
    static void Store(Transform t,Vector3 s,Vector3 c,int lvl)
    {
        float top=c.y+s.y*0.5f;
        float bw=Mathf.Max(1.2f,s.x*0.9f), bd=Mathf.Max(1.2f,s.z*0.9f);
        if(lvl>=2){
            Box(t,"Band1",new Vector3(0f,top-0.06f,0f),new Vector3(bw*1.02f,0.10f,bd*1.02f),OreC);
            Box(t,"Floor2",new Vector3(0f,top+0.62f,0f),new Vector3(bw*0.94f,1.2f,bd*0.94f),StoneC);
            Box(t,"Floor2Trim",new Vector3(0f,top+1.24f,0f),new Vector3(bw*1.0f,0.10f,bd*1.0f),OreC);
            Box(t,"Floor2Roof",new Vector3(0f,top+1.34f,0f),new Vector3(bw*0.9f,0.16f,bd*0.9f),WoodD);
        }
        if(lvl>=3){
            float y2=top+1.42f;
            for(int sx=-1;sx<=1;sx+=2)
                for(int sz=-1;sz<=1;sz+=2){
                    Box(t,"CornerTower",new Vector3(sx*bw*0.46f,y2+0.85f,sz*bd*0.46f),new Vector3(0.34f,1.7f,0.34f),StoneC);
                    Box(t,"CornerCap",new Vector3(sx*bw*0.46f,y2+1.76f,sz*bd*0.46f),new Vector3(0.42f,0.14f,0.42f),OreC);
                }
            Box(t,"Crown",new Vector3(0f,y2+0.62f,0f),new Vector3(bw*0.52f,1.24f,bd*0.52f),WoodD);
            Ball(t,"CrownTop",new Vector3(0f,y2+1.34f,0f),0.3f,OreC);
        }
    }
}


// ================= category 3: hit feedback, pooled, no per-hit allocation =================
// Adam: sparks per weapon type at the impact point, a flash on the struck unit,
// floating damage numbers, a sound per weapon type. Nothing here allocates on a
// hit and nothing here freezes time. Every object is created once and reused.
//
// Caps, all fixed at startup:
//   5 weapon types x 6 particle systems = 30 systems, each maxParticles = 24
//     -> at most 720 live particles from hit feedback, in any situation
//   12 impact flashes
//   24 floating damage numbers
// Total: 66 pooled objects, all created once, none destroyed during a match.
public class HitFxDriver : MonoBehaviour
{
    public class Flash { public Transform t; public MeshRenderer r; public float k,dur; public Vector3 s0; }
    public class Label { public Transform t; public TextMesh tx; public float k,dur; public Vector3 p0; }
    public Flash[] flashes=new Flash[12];
    public Label[] labels=new Label[24];
    int flashIx, labelIx;

    public void PopFlash(Vector3 pos,Color c,float size,float dur)
    {
        var f=flashes[flashIx]; flashIx=(flashIx+1)%flashes.Length;
        if(f==null) return;
        f.t.position=pos; f.t.localScale=Vector3.one*size; f.s0=Vector3.one*size;
        f.k=0f; f.dur=Mathf.Max(0.05f,dur);
        if(f.r!=null) f.r.material.color=c;
        f.t.gameObject.SetActive(true);
    }
    public void PopLabel(Vector3 pos,string text,Color c)
    {
        var l=labels[labelIx]; labelIx=(labelIx+1)%labels.Length;
        if(l==null) return;
        l.p0=pos; l.t.position=pos; l.k=0f; l.dur=0.62f;
        if(l.tx!=null){ l.tx.text=text; l.tx.color=c; }
        l.t.gameObject.SetActive(true);
    }
    void Update()
    {
        float dt=Time.deltaTime;
        for(int i=0;i<flashes.Length;i++){
            var f=flashes[i]; if(f==null||!f.t.gameObject.activeSelf) continue;
            f.k+=dt/f.dur;
            if(f.k>=1f){ f.t.gameObject.SetActive(false); continue; }
            float e=1f-(1f-f.k)*(1f-f.k);
            f.t.localScale=f.s0*(1f+1.6f*e);
            if(f.r!=null){ var c=f.r.material.color; c.a=1f-f.k; f.r.material.color=c; }
        }
        for(int i=0;i<labels.Length;i++){
            var l=labels[i]; if(l==null||!l.t.gameObject.activeSelf) continue;
            l.k+=dt/l.dur;
            if(l.k>=1f){ l.t.gameObject.SetActive(false); continue; }
            l.t.position=l.p0+Vector3.up*(1.1f*l.k);
            if(l.tx!=null){ var c=l.tx.color; c.a=1f-l.k*l.k; l.tx.color=c; }
        }
    }
}

public static class HitFx
{
    public const int SystemsPerType=6, MaxParticlesPerSystem=24;
    static HitFxDriver drv;
    static ParticleSystem[][] sys=new ParticleSystem[6][];
    static int[] sysIx=new int[6];
    static string[] num=new string[1000];
    static readonly string[] typeName={"blade","arrow","siege","magic","claw","blood"};

    // weapon class from the source kind. Anything unrecognised reads as a blade.
    public static int TypeOf(string fromKind)
    {
        switch(fromKind){
            case "archer": case "magicarcher": case "archertower": return 1;
            case "catapult": case "darkcatapult": case "meteor": return 2;
            case "firemage": return 3;
            case "dragon": case "octo": return 4;
            default: return 0;
        }
    }

    public static void Init(GameObject host)
    {
        if(drv!=null) return;
        for(int i=0;i<num.Length;i++) num[i]=i.ToString(); // once, never on a hit
        drv=host.AddComponent<HitFxDriver>();
        for(int i=0;i<drv.flashes.Length;i++){
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col=go.GetComponent<Collider>(); if(col!=null) UnityEngine.Object.Destroy(col);
            go.name="HitFlash";
            go.transform.SetParent(host.transform,false);
            var m=Models.SafeMaterial("Unlit/Color");
            m.SetFloat("_Mode",3f); m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite",0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue=3001;
            var r=go.GetComponent<MeshRenderer>();
            r.material=m; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            drv.flashes[i]=new HitFxDriver.Flash{ t=go.transform, r=r, dur=0.12f };
            go.SetActive(false);
        }
        for(int i=0;i<drv.labels.Length;i++){
            var go=new GameObject("HitNum");
            go.transform.SetParent(host.transform,false);
            var tx=go.AddComponent<TextMesh>();
            UiFactory.ApplyWorldFont(tx); // 189510: TK on every surface
            tx.fontSize=72; tx.characterSize=0.055f;
            tx.anchor=TextAnchor.MiddleCenter; tx.alignment=TextAlignment.Center;
            tx.color=Color.white;
            drv.labels[i]=new HitFxDriver.Label{ t=go.transform, tx=tx, dur=0.62f };
            go.SetActive(false);
        }
        for(int t=0;t<6;t++){
            sys[t]=new ParticleSystem[SystemsPerType];
            for(int i=0;i<SystemsPerType;i++) sys[t][i]=MakeSystem(host.transform,t);
            sysIx[t]=0;
        }
    }

    static ParticleSystem MakeSystem(Transform parent,int type)
    {
        var go=new GameObject("HitFx_"+typeName[type]);
        go.transform.SetParent(parent,false);
        var ps=go.AddComponent<ParticleSystem>();
        var main=ps.main;
        main.playOnAwake=false; main.loop=false;
        main.duration=0.6f; main.startLifetime=0.3f; main.startSpeed=4f;
        main.startSize=0.09f; main.maxParticles=MaxParticlesPerSystem;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=0.8f;
        Color c=new Color(1f,0.9f,0.6f);
        switch(type){
            case 1: c=new Color(0.85f,0.88f,0.95f); main.startSize=0.05f; main.startSpeed=6.5f;
                    main.startLifetime=0.18f; main.gravityModifier=0.5f; break;   // arrow
            case 2: c=new Color(0.62f,0.52f,0.38f); main.startSize=0.24f; main.startSpeed=3.2f;
                    main.startLifetime=0.55f; main.gravityModifier=1.5f; break;   // siege
            case 3: c=new Color(0.72f,0.45f,1f);    main.startSize=0.12f; main.startSpeed=1.6f;
                    main.startLifetime=0.62f; main.gravityModifier=-0.18f; break; // magic rises
            case 4: c=new Color(1f,0.28f,0.22f);    main.startSize=0.11f; main.startSpeed=5.2f;
                    main.startLifetime=0.22f; main.gravityModifier=0.7f; break;   // claw
            case 5: c=new Color(0.62f,0.06f,0.06f); main.startSize=0.10f; main.startSpeed=3.4f;
                    main.startLifetime=0.38f; main.gravityModifier=1.2f; break;   // blood: dark, falls
            default: break;                                                        // blade
        }
        main.startColor=c;
        var em=ps.emission; em.enabled=true; em.rateOverTime=0f;
        em.SetBursts(new ParticleSystem.Burst[0]);
        var sh=ps.shape; sh.enabled=true; sh.shapeType=ParticleSystemShapeType.Sphere; sh.radius=0.12f;
        var col=ps.colorOverLifetime; col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(c,0f),new GradientColorKey(c,1f)},
                     new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(0f,1f)});
        col.color=grad;
        var sol=ps.sizeOverLifetime; sol.enabled=true;
        sol.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,1f,1f,0.3f));
        var rend=go.GetComponent<ParticleSystemRenderer>();
        rend.material=BattleManager.FxMat(); // gfx4: was Unlit/Color white = hard squares
        rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows=false;
        return ps;
    }

    // the whole per-hit cost: one struct, one array index, one string lookup
    public static void Impact(string fromKind,Vector3 pos,int dmg,bool playerSide,bool isUnit=false)
    {
        if(drv==null) return;
        int t=TypeOf(fromKind);
        // Instinct 188607/188610: blood on units ONLY - every hit on a
        // unit, not only the downed Burst. Buildings never bleed and never
        // spark: they throw dust and shards (the siege system) whatever
        // the weapon. Same pooled cost as a hit.
        if(isUnit){
            var bl=sys[5];
            if(bl!=null&&bl.Length>0){
                var bps=bl[sysIx[5]]; sysIx[5]=(sysIx[5]+1)%bl.Length;
                if(bps!=null){
                    var bep=new ParticleSystem.EmitParams();
                    bep.position=pos;
                    bep.applyShapeToPosition=true;
                    bps.Emit(bep,6);
                }
            }
        }
        int pt=isUnit?t:2;   // 188610: buildings = dust/shards, any weapon
        var list=sys[pt];
        if(list!=null&&list.Length>0){
            var ps=list[sysIx[pt]]; sysIx[pt]=(sysIx[pt]+1)%list.Length;
            if(ps!=null){
                var ep=new ParticleSystem.EmitParams();
                ep.position=pos;
                ep.applyShapeToPosition=true;
                int n=pt==2?10:pt==4?7:6;   // siege hits read heavier, claws lighter
                ps.Emit(ep,n);
            }
        }
        float fs=t==2?0.55f:t==3?0.34f:0.26f;
        Color fc=t==2?new Color(1f,0.7f,0.35f,0.9f):t==3?new Color(0.7f,0.45f,1f,0.9f):
                 t==4?new Color(1f,0.35f,0.3f,0.9f):new Color(1f,0.95f,0.8f,0.9f);
        drv.PopFlash(pos,fc,fs,0.12f);
        // Sword hit v5 (Echo, approved 191238): the first real VFX asset, on a blade landing on a
        // unit. Blade is TypeOf's default, so this fires for swordsmen, knights, heroes and shadow
        // knights - never for arrows, siege, magic or claws, and never on a building, which keeps
        // the dust and shard system above. The effect is placed at the same impact point as the
        // flash, so a hit reads as one event.
        if(isUnit && t==0){
            var shCam=Camera.main;
            float shD=shCam!=null?Vector3.Distance(shCam.transform.position,pos):8f;
            SwordHitFx.Spawn(pos,shD);
            HitFlashFx.Spawn(pos,shD);   // hit flash v3 (approved 191389) carries the flash now
        }
        // arrow hit v4 (Echo, approved 191422): the arrow impact, replacing the pooled arrow-type
        // particles for that class only. Type 1 is archer, magic archer and the archer tower, and
        // an arrow lands on units and buildings alike, so this is not gated on isUnit.
        if(t==1){
            var arCam=Camera.main;
            float arD=arCam!=null?Vector3.Distance(arCam.transform.position,pos):8f;
            ArrowHitFx.Spawn(pos,arD);
        }
        if(dmg>0) drv.PopLabel(pos+Vector3.up*0.35f, dmg>=1000?"999+":num[dmg],
                                playerSide?new Color(1f,0.45f,0.4f):new Color(1f,0.92f,0.55f));
        SoundFx.PlayHit(typeName[t]);
    }
}


// ==================== v2.7 navigation: grid + flow field + spatial hash ====================
// The audit found no pathfinding at all. This adds a real one without touching
// the reactive steering that already works at short range: a flow field, when a
// unit's order has one, replaces the straight line; when it does not, the unit
// behaves exactly as it did before this patch.
//
// Grid: same 1 m resolution and the same 97 x 121 extent as the build mask, but
// different rules - the bridge deck is walkable here because units must cross.
// Field: one breadth-first pass from the target cell, shared by every unit with
// that target. 11,737 cells, one pass per order, not per unit and not per frame.
public class NavGrid
{
    // v3.9: this grid used to hold its own copy of the map size (97x121 cells from -48/-60),
    // which is exactly the kind of literal that keeps the old island when the map grows: every
    // cell past the old edge would be unwalkable and the bases would sit outside the grid.
    // The cell counts and the origin now come from the map constants themselves.
    public const int W=(int)(BattleManager.MapHalfX*2f)+1, H=(int)(BattleManager.MapHalfZ*2f)+1;
    public const float MinX=-BattleManager.MapHalfX, MinZ=-BattleManager.MapHalfZ;
    public const int MaxFields=4;

    public byte[] blocked=new byte[W*H];
    int[] bfsQ=new int[W*H];
    public class Field { public int cell; public short[] dist=new short[W*H]; }
    System.Collections.Generic.Dictionary<int,Field> fields=new System.Collections.Generic.Dictionary<int,Field>();
    int lastBfsFrame=-1;
    BattleManager bm;

    public NavGrid(BattleManager owner){ bm=owner; }
    public void ClearFields(){ fields.Clear(); }

    public int Ix(float x){ int i=Mathf.RoundToInt(x-MinX); return i<0?0:(i>=W?W-1:i); }
    public int Iz(float z){ int i=Mathf.RoundToInt(z-MinZ); return i<0?0:(i>=H?H-1:i); }
    public bool Walkable(int ix,int iz){ return ix>=0&&iz>=0&&ix<W&&iz<H&&blocked[iz*W+ix]==0; }
    // Instinct 188306: gate corridor cells are walkable for the owning
    // team only. Gates are stamped solid in RefreshBuildings; this opens
    // the central corridor (clear half 1.62 m) per team. team -1 = nobody.
    System.Collections.Generic.List<Entity> gateEnts=new System.Collections.Generic.List<Entity>();
    public bool WalkableFor(int ix,int iz,int team){
        if(Walkable(ix,iz)) return true;
        if(team<0||ix<0||iz<0||ix>=W||iz>=H||gateEnts.Count==0) return false;
        float x=MinX+ix, z=MinZ+iz;
        foreach(var g in gateEnts){
            if(g==null||!g.Alive||g.team!=team) continue;
            Vector2 h=BattleManager.BuildingHalfExtents(g);
            float dx=Mathf.Abs(x-g.Pos.x), dz=Mathf.Abs(z-g.Pos.z);
            bool alongX=h.x>=h.y;
            float along=alongX?dx:dz, cross=alongX?dz:dx;
            float crossHalf=alongX?h.y:h.x;
            if(along<=BattleManager.GateClearHalf&&cross<=crossHalf) return true;
        }
        return false;
    }

    // static terrain: the river is blocked except on the bridge deck, the sea and
    // the map edge are blocked, everything else is open. Called once per match.
    public void BuildStatic()
    {
        for(int ix=0;ix<W;ix++){
            float x=MinX+ix;
            for(int iz=0;iz<H;iz++){
                float z=MinZ+iz;
                bool inside=Mathf.Abs(x)<BattleManager.MapHalfX-3.5f&&Mathf.Abs(z)<BattleManager.MapHalfZ-3.5f;
                bool tenBase=bm!=null&&bm.IsTenBase; // #3 no river band in 5v5
                bool onBridge=false;
                if(!tenBase&&Mathf.Abs(z)<BattleManager.RiverHalf+1.2f){
                    float bx=Mathf.Abs(x+BattleManager.BridgeX)<Mathf.Abs(x-BattleManager.BridgeX)?-BattleManager.BridgeX:BattleManager.BridgeX;
                    onBridge=Mathf.Abs(x-bx)<=2.1f;
                }
                bool water=!tenBase&&Mathf.Abs(z)<BattleManager.RiverHalf+0.6f&&!onBridge;
                // Instinct 186568 wall-route test: the bridge lane south/north
                // of the river is a raised structure (deck > 0.4 m) and the
                // rail guard in ClampToLand stops a ground unit stepping into
                // it sideways - but this grid believed the lane was open
                // ground, so a unit routing around a wall end was sent west
                // along z=-13 into the rail and pushed there forever at full
                // speed (measured: vel -1.45, position frozen 22 s). The grid
                // now believes the same blockers the collision does: lane
                // cells are blocked where the deck is raised, open at the
                // ramp feet where deck meets ground. Cross-river orders are
                // unaffected: RouteDest aims at the ramp foot first, and on
                // deck the field simply has no dist, so steering falls back
                // to the straight line down the lane.
                bool bridgeStruct=!tenBase&&Mathf.Abs(z)>BattleManager.RiverHalf
                    &&BattleManager.BridgeDeckY(x,z)>0.4f;
                blocked[iz*W+ix]=(byte)((inside&&!water&&!bridgeStruct)?0:1);
            }
        }
    }

    // buildings move, rocks and trees do not: rebuild the building cells before
    // each field so a new or destroyed building is picked up without any hooks
    public void RefreshBuildings()
    {
        for(int i=0;i<blocked.Length;i++){
            // restore the terrain value, then stamp the buildings on top
            blocked[i]=(byte)(blocked[i]==2?0:blocked[i]);
        }
        gateEnts.Clear();
        if(bm==null) return;
        foreach(var e in bm.entities) if(!e.isUnit&&e.Alive&&e.isGate) gateEnts.Add(e);
        foreach(var e in bm.entities){
            if(e.isUnit||!e.Alive) continue;
            Vector2 h=BattleManager.BuildingHalfExtents(e);
            int x0=Ix(e.Pos.x-h.x), x1=Ix(e.Pos.x+h.x), z0=Iz(e.Pos.z-h.y), z1=Iz(e.Pos.z+h.y);
            for(int ix=x0;ix<=x1;ix++)
                for(int iz=z0;iz<=z1;iz++){
                    if(!Walkable(ix,iz)) continue;
                    float dx=Mathf.Abs(MinX+ix-e.Pos.x), dz=Mathf.Abs(MinZ+iz-e.Pos.z);
                    if(dx<=h.x&&dz<=h.y) blocked[iz*W+ix]=2;
                }
        }
    }

    Field GetField(int tx,int tz,int team=-1)
    {
        int cell=tz*W+tx;
        int key=(team+1)*W*H+cell; // 188306: fields are per team (gate corridor); dist stays cell-indexed
        Field f;
        if(fields.TryGetValue(key,out f)) return f;
        if(Time.frameCount==lastBfsFrame) return null; // one pass per frame, the rest fall back
        lastBfsFrame=Time.frameCount;
        RefreshBuildings();
        if(!WalkableFor(tx,tz,team)){ // target inside a building: search outwards for open ground
            bool found=false; int bx=tx, bz=tz;
            for(int r=1;r<=20&&!found;r++) // castle centre is 15 m from its nearest wall
                for(int dx=-r;dx<=r&&!found;dx++)
                    for(int dz=-r;dz<=r&&!found;dz++)
                        if(WalkableFor(tx+dx,tz+dz,team)){ bx=tx+dx; bz=tz+dz; found=true; }
            if(!found) return null;
            tx=bx; tz=bz; cell=tz*W+tx; key=(team+1)*W*H+cell;
        }
        if(fields.Count>=MaxFields) fields.Clear();
        f=new Field(); f.cell=cell;
        for(int i=0;i<f.dist.Length;i++) f.dist[i]=-1;
        int qh=0,qt=0;
        f.dist[cell]=0; bfsQ[qt++]=cell;
        while(qh<qt){
            int c=bfsQ[qh++];
            int cx=c%W, cz=c/W;
            int d=f.dist[c];
            for(int k=0;k<8;k++){
                int nx=cx+DX[k], nz=cz+DZ[k];
                if(!WalkableFor(nx,nz,team)) continue;
                if(DX[k]!=0&&DZ[k]!=0&&(!WalkableFor(cx+DX[k],cz,team)||!WalkableFor(cx,cz+DZ[k],team))) continue; // no corner cutting
                int nc=nz*W+nx;
                if(f.dist[nc]>=0) continue;
                f.dist[nc]=(short)(d+1);
                bfsQ[qt++]=nc;
            }
        }
        fields[key]=f;
        return f;
    }

    static readonly int[] DX={1,-1,0,0,1,1,-1,-1};
    static readonly int[] DZ={0,0,1,-1,1,-1,1,-1};

    // the direction a unit should take, or zero when there is no field yet
    public Vector3 DirFor(Vector3 pos,Vector3 target,int team=-1)
    {
        int tx=Ix(target.x), tz=Iz(target.z);
        var f=GetField(tx,tz,team);
        if(f==null) return Vector3.zero;
        int cx=Ix(pos.x), cz=Iz(pos.z);
        int here=cz*W+cx;
        if(f.dist[here]<0) return Vector3.zero; // standing somewhere the field never reached
        int best=here, bestD=f.dist[here];
        for(int k=0;k<8;k++){
            int nx=cx+DX[k], nz=cz+DZ[k];
            if(!WalkableFor(nx,nz,team)) continue;
            int nc=nz*W+nx;
            if(f.dist[nc]<0||f.dist[nc]>=bestD) continue;
            best=nc; bestD=f.dist[nc];
        }
        if(best==here) return Vector3.zero;
        int bx=best%W, bz=best/W;
        Vector3 to=new Vector3(MinX+bx-pos.x,0f,MinZ+bz-pos.z);
        return to.sqrMagnitude>0.0001f?to.normalized:Vector3.zero;
    }
}
