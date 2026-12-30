// TKChest — the chest a finished match earns (Kesho, 2026-12-29; the rule is Adam's).
// The contents are decided ONCE, when the match ends, and stored. The result screen shows the
// stored number, and opening the chest on the home screen adds exactly that number. Two numbers
// that can disagree is the bug this class exists to prevent.
//
// The chest is a QUEUE, not a single slot (main, 2026-12-30 12:02 EET: batch order item 2).
// It was a slot: a second finished match overwrote the first chest's stored numbers, so a player
// who won twice before opening the first one lost a chest they had earned. Grant now appends and
// Take pops the head, so what was earned is what gets paid, in the order it was earned.
using UnityEngine;

public static class TKChest
{
    const string KQ="chest.qCount";
    const int MaxQueued=20;   // a queue that can grow without a limit is its own bug

    // The single-slot keys this class used until 2026-12-30. Nothing writes them any more; they
    // are read once by Migrate() so a player who updates with a chest still waiting keeps it.
    const string KPending="chest.pending", KCoins="chest.coins", KGems="chest.gems",
                 KPieces="chest.pieces", KWin="chest.win", KAt="chest.at", KLen="chest.len",
                 KTier="chest.tier", KCups="chest.cups";

    static string F(int i,string f){ return "chest.q"+i+"."+f; }

    static bool migrated;
    static void Migrate()
    {
        if(migrated) return;
        migrated=true;
        if(PlayerPrefs.GetInt(KQ,0)>0) return;
        if(PlayerPrefs.GetInt(KPending,0)!=1) return;
        Set(0,PlayerPrefs.GetString(KTier,"wood"),PlayerPrefs.GetInt(KCups,0),PlayerPrefs.GetInt(KCoins,0),
               PlayerPrefs.GetInt(KGems,0),PlayerPrefs.GetInt(KPieces,0),PlayerPrefs.GetInt(KWin,0)==1,
               PlayerPrefs.GetFloat(KLen,0f),PlayerPrefs.GetString(KAt,""));
        PlayerPrefs.SetInt(KQ,1);
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] migrated the old single chest into the queue: queued=1 tier="+
                  PlayerPrefs.GetString(KTier,"wood"));
    }

    static void Set(int i,string tier,int cups,int coins,int gems,int pieces,bool win,float len,string at)
    {
        PlayerPrefs.SetString(F(i,"tier"),tier);
        PlayerPrefs.SetInt(F(i,"cups"),cups);
        PlayerPrefs.SetInt(F(i,"coins"),coins);
        PlayerPrefs.SetInt(F(i,"gems"),gems);
        PlayerPrefs.SetInt(F(i,"pieces"),pieces);
        PlayerPrefs.SetInt(F(i,"win"),win?1:0);
        PlayerPrefs.SetFloat(F(i,"len"),len);
        PlayerPrefs.SetString(F(i,"at"),at);
    }
    static void Clear(int i)
    {
        PlayerPrefs.DeleteKey(F(i,"tier")); PlayerPrefs.DeleteKey(F(i,"cups"));
        PlayerPrefs.DeleteKey(F(i,"coins")); PlayerPrefs.DeleteKey(F(i,"gems"));
        PlayerPrefs.DeleteKey(F(i,"pieces")); PlayerPrefs.DeleteKey(F(i,"win"));
        PlayerPrefs.DeleteKey(F(i,"len")); PlayerPrefs.DeleteKey(F(i,"at"));
    }
    static void Copy(int from,int to)
    {
        Set(to,PlayerPrefs.GetString(F(from,"tier"),"wood"),PlayerPrefs.GetInt(F(from,"cups"),0),
               PlayerPrefs.GetInt(F(from,"coins"),0),PlayerPrefs.GetInt(F(from,"gems"),0),
               PlayerPrefs.GetInt(F(from,"pieces"),0),PlayerPrefs.GetInt(F(from,"win"),0)==1,
               PlayerPrefs.GetFloat(F(from,"len"),0f),PlayerPrefs.GetString(F(from,"at"),""));
    }

    // ---- the head of the queue: what the result screen shows and what the reveal is about to pay
    public static int Count { get { Migrate(); return PlayerPrefs.GetInt(KQ,0); } }
    public static bool Pending { get { return Count>0; } }
    public static int Coins { get { return PlayerPrefs.GetInt(F(0,"coins"),0); } }
    public static int Gems { get { return PlayerPrefs.GetInt(F(0,"gems"),0); } }
    public static int Pieces { get { return PlayerPrefs.GetInt(F(0,"pieces"),0); } }
    public static bool FromWin { get { return PlayerPrefs.GetInt(F(0,"win"),0)==1; } }
    public static float Length { get { return PlayerPrefs.GetFloat(F(0,"len"),0f); } }
    public static string GrantedAt { get { return PlayerPrefs.GetString(F(0,"at"),""); } }
    public static string Tier { get { return PlayerPrefs.GetString(F(0,"tier"),"wood"); } }
    public static int Cups { get { return PlayerPrefs.GetInt(F(0,"cups"),0); } }

    // The result screen must show the chest THIS match earned, not the head of the queue: with a
    // queue the head can be a chest from an earlier match still waiting to be opened (main,
    // 2026-12-30 12:02 EET). Grant() returns the index it appended, and the screen reads that index.
    public static int LastIndex { get; private set; }
    public static string TierAt(int i){ return PlayerPrefs.GetString(F(i,"tier"),"wood"); }
    public static int CupsAt(int i){ return PlayerPrefs.GetInt(F(i,"cups"),0); }
    public static int CoinsAt(int i){ return PlayerPrefs.GetInt(F(i,"coins"),0); }
    public static int GemsAt(int i){ return PlayerPrefs.GetInt(F(i,"gems"),0); }
    public static int PiecesAt(int i){ return PlayerPrefs.GetInt(F(i,"pieces"),0); }

    // Kesho's rule (2026-12-29, final bands), four tiers decided by how long the match lasted and by
    // nothing else - not the result, not towers, not kills:
    //   under 15 min wood, 15 to 30 silver, 30 to 60 gold, over 60 legendary
    // The duration is measured internally and never shown as a timer.
    public static string TierFor(float matchSeconds)
    {
        if(matchSeconds<900f) return "wood";
        if(matchSeconds<1800f) return "silver";
        if(matchSeconds<=3600f) return "gold";
        return "legendary";
    }
    // Kesho's final numbers (2026-12-29). Cups are their own currency and smaller than coins.
    // Gems are ZERO in every tier (Kesho via main, 2026-12-30 20:38 EET): a chest pays cups, coins
    // and pieces only. Gems are a paid currency whose sink is new kings, a system that does not
    // exist yet, so a currency nobody can earn cannot pile up. The field stays on the chest so a
    // chest already queued before this change still pays what it promised.
    public static void ContentsFor(string tier,out int cups,out int coins,out int gems,out int pieces)
    {
        gems=0;
        switch(tier){
            case "legendary": cups=30; coins=400; pieces=3; return;
            case "gold":      cups=18; coins=260; pieces=2; return;
            case "silver":    cups=12; coins=180; pieces=1; return;
            default:          cups=8;  coins=120; pieces=1; return;   // wood
        }
    }
    public static int Grant(bool win,float matchSeconds)
    {
        Migrate();
        string tier=TierFor(matchSeconds);
        int cups,coins,gems,pieces;
        ContentsFor(tier,out cups,out coins,out gems,out pieces);
        int n=PlayerPrefs.GetInt(KQ,0);
        bool dropped=false;
        if(n>=MaxQueued){
            // The oldest goes, and the log says so: a chest that disappears without a line is the
            // same bug this queue was written to fix.
            for(int i=1;i<n;i++) Copy(i,i-1);
            n=MaxQueued-1;
            dropped=true;
        }
        Set(n,tier,cups,coins,gems,pieces,win,matchSeconds,System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.SetInt(KQ,n+1);
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
        LastIndex=n;
        Debug.Log("[TKCHEST] granted tier="+tier+" match="+matchSeconds.ToString("F1")+
                  "s win="+win+" cups="+cups+" coins="+coins+" gems="+gems+" pieces="+pieces+
                  " queued="+(n+1)+(dropped?" (queue was full, the oldest was dropped)":""));
        return n;
    }

    // Adds nothing itself: the caller owns the purse. It clears the head of the queue and hands back
    // the stored amounts, so what the reveal shows and what the purse gains are the same numbers.
    public static void Take(out int cups,out int coins,out int gems,out int pieces)
    {
        Migrate();
        cups=Cups; coins=Coins; gems=Gems; pieces=Pieces;
        string tier=Tier; int n=PlayerPrefs.GetInt(KQ,0);
        if(n>0){
            for(int i=1;i<n;i++) Copy(i,i-1);
            Clear(n-1);
            PlayerPrefs.SetInt(KQ,n-1);
        }
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] opened tier="+tier+" cups="+cups+" coins="+coins+" gems="+gems+
                  " pieces="+pieces+" remaining="+Mathf.Max(0,n-1));
    }

    // A pending chest must not survive into a proof run that then measures the home screen, and the
    // chest passes need a known empty queue to start from.
    public static void ClearForTest()
    {
        int n=PlayerPrefs.GetInt(KQ,0);
        for(int i=0;i<n;i++) Clear(i);
        PlayerPrefs.SetInt(KQ,0);
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
    }
}
