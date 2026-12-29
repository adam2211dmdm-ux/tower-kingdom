// TKChest — the chest a finished match earns (Kesho, 2026-12-29; the rule is Adam's).
// The contents are decided ONCE, when the match ends, and stored. The result screen shows the
// stored number, and opening the chest on the home screen adds exactly that number. Two numbers
// that can disagree is the bug this class exists to prevent.
using UnityEngine;

public static class TKChest
{
    const string KPending="chest.pending", KCoins="chest.coins", KGems="chest.gems",
                 KPieces="chest.pieces", KWin="chest.win", KAt="chest.at", KLen="chest.len",
                 KTier="chest.tier";

    public static bool Pending { get { return PlayerPrefs.GetInt(KPending,0)==1; } }
    public static int Coins { get { return PlayerPrefs.GetInt(KCoins,0); } }
    public static int Gems { get { return PlayerPrefs.GetInt(KGems,0); } }
    public static int Pieces { get { return PlayerPrefs.GetInt(KPieces,0); } }
    public static bool FromWin { get { return PlayerPrefs.GetInt(KWin,0)==1; } }
    public static float Length { get { return PlayerPrefs.GetFloat(KLen,0f); } }
    public static string GrantedAt { get { return PlayerPrefs.GetString(KAt,""); } }

    public static string Tier { get { return PlayerPrefs.GetString(KTier,"wood"); } }

    // Adam's rule (2026-12-29), four tiers decided at the end of the match:
    //   wood      any finished match not won
    //   silver    a win
    //   gold      a win that lasted five minutes or more
    //   legendary a win with no princess tower of the player's own lost
    // The match length is measured internally and never shown as a timer.
    public static string TierFor(bool win,float matchSeconds,int playerTowersLost)
    {
        if(!win) return "wood";
        if(playerTowersLost<=0) return "legendary";
        if(matchSeconds>=300f) return "gold";
        return "silver";
    }
    public static void ContentsFor(string tier,out int coins,out int gems,out int pieces)
    {
        switch(tier){
            case "legendary": coins=180; gems=2; pieces=3; return;
            case "gold":      coins=100; gems=1; pieces=2; return;
            case "silver":    coins=60;  gems=1; pieces=1; return;
            default:          coins=30;  gems=0; pieces=1; return;   // wood
        }
    }
    public static void Grant(bool win,float matchSeconds,int playerTowersLost)
    {
        string tier=TierFor(win,matchSeconds,playerTowersLost);
        int coins,gems,pieces;
        ContentsFor(tier,out coins,out gems,out pieces);
        PlayerPrefs.SetString(KTier,tier);
        PlayerPrefs.SetInt(KCoins,coins);
        PlayerPrefs.SetInt(KGems,gems);
        PlayerPrefs.SetInt(KPieces,pieces);
        PlayerPrefs.SetInt(KWin,win?1:0);
        PlayerPrefs.SetFloat(KLen,matchSeconds);
        PlayerPrefs.SetString(KAt,System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.SetInt(KPending,1);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] granted tier="+tier+" win="+win+" match="+matchSeconds.ToString("F1")+
                  "s towersLost="+playerTowersLost+" coins="+coins+" gems="+gems+" pieces="+pieces+
                  " pending=1");
    }

    // Adds nothing itself: the caller owns the purse. It clears the flag and hands back the stored
    // amounts, so what the reveal shows and what the purse gains are the same three numbers.
    public static void Take(out int coins,out int gems,out int pieces)
    {
        coins=Coins; gems=Gems; pieces=Pieces;
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] opened tier="+Tier+" coins="+coins+" gems="+gems+" pieces="+pieces+" pending=0");
    }

    // a pending chest must not survive into a proof run that then measures the home screen
    public static void ClearForTest(){ PlayerPrefs.SetInt(KPending,0); PlayerPrefs.Save(); }
}
