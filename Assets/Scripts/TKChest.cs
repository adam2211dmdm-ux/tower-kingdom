// TKChest — the chest a finished match earns (Kesho, 2026-12-29; the rule is Adam's).
// The contents are decided ONCE, when the match ends, and stored. The result screen shows the
// stored number, and opening the chest on the home screen adds exactly that number. Two numbers
// that can disagree is the bug this class exists to prevent.
using UnityEngine;

public static class TKChest
{
    const string KPending="chest.pending", KCoins="chest.coins", KGems="chest.gems",
                 KPieces="chest.pieces", KWin="chest.win", KAt="chest.at", KLen="chest.len",
                 KTier="chest.tier", KCups="chest.cups";

    public static bool Pending { get { return PlayerPrefs.GetInt(KPending,0)==1; } }
    public static int Coins { get { return PlayerPrefs.GetInt(KCoins,0); } }
    public static int Gems { get { return PlayerPrefs.GetInt(KGems,0); } }
    public static int Pieces { get { return PlayerPrefs.GetInt(KPieces,0); } }
    public static bool FromWin { get { return PlayerPrefs.GetInt(KWin,0)==1; } }
    public static float Length { get { return PlayerPrefs.GetFloat(KLen,0f); } }
    public static string GrantedAt { get { return PlayerPrefs.GetString(KAt,""); } }

    public static string Tier { get { return PlayerPrefs.GetString(KTier,"wood"); } }
    public static int Cups { get { return PlayerPrefs.GetInt(KCups,0); } }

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
    public static void ContentsFor(string tier,out int cups,out int coins,out int gems,out int pieces)
    {
        switch(tier){
            case "legendary": cups=30; coins=400; gems=2; pieces=3; return;
            case "gold":      cups=18; coins=260; gems=1; pieces=2; return;
            case "silver":    cups=12; coins=180; gems=1; pieces=1; return;
            default:          cups=8;  coins=120; gems=0; pieces=1; return;   // wood
        }
    }
    public static void Grant(bool win,float matchSeconds)
    {
        string tier=TierFor(matchSeconds);
        int cups,coins,gems,pieces;
        ContentsFor(tier,out cups,out coins,out gems,out pieces);
        PlayerPrefs.SetString(KTier,tier);
        PlayerPrefs.SetInt(KCups,cups);
        PlayerPrefs.SetInt(KCoins,coins);
        PlayerPrefs.SetInt(KGems,gems);
        PlayerPrefs.SetInt(KPieces,pieces);
        PlayerPrefs.SetInt(KWin,win?1:0);
        PlayerPrefs.SetFloat(KLen,matchSeconds);
        PlayerPrefs.SetString(KAt,System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.SetInt(KPending,1);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] granted tier="+tier+" match="+matchSeconds.ToString("F1")+
                  "s win="+win+" cups="+cups+" coins="+coins+" gems="+gems+" pieces="+pieces+" pending=1");
    }

    // Adds nothing itself: the caller owns the purse. It clears the flag and hands back the stored
    // amounts, so what the reveal shows and what the purse gains are the same three numbers.
    public static void Take(out int cups,out int coins,out int gems,out int pieces)
    {
        cups=Cups; coins=Coins; gems=Gems; pieces=Pieces;
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] opened tier="+Tier+" cups="+cups+" coins="+coins+" gems="+gems+
                  " pieces="+pieces+" pending=0");
    }

    // a pending chest must not survive into a proof run that then measures the home screen
    public static void ClearForTest(){ PlayerPrefs.SetInt(KPending,0); PlayerPrefs.Save(); }
}
