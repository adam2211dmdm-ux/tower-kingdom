// TKChest — the chest a finished match earns (Kesho, 2026-12-29; the rule is Adam's).
// The contents are decided ONCE, when the match ends, and stored. The result screen shows the
// stored number, and opening the chest on the home screen adds exactly that number. Two numbers
// that can disagree is the bug this class exists to prevent.
using UnityEngine;

public static class TKChest
{
    const string KPending="chest.pending", KCoins="chest.coins", KGems="chest.gems",
                 KPieces="chest.pieces", KWin="chest.win", KAt="chest.at", KLen="chest.len";

    public static bool Pending { get { return PlayerPrefs.GetInt(KPending,0)==1; } }
    public static int Coins { get { return PlayerPrefs.GetInt(KCoins,0); } }
    public static int Gems { get { return PlayerPrefs.GetInt(KGems,0); } }
    public static int Pieces { get { return PlayerPrefs.GetInt(KPieces,0); } }
    public static bool FromWin { get { return PlayerPrefs.GetInt(KWin,0)==1; } }
    public static float Length { get { return PlayerPrefs.GetFloat(KLen,0f); } }
    public static string GrantedAt { get { return PlayerPrefs.GetString(KAt,""); } }

    // Adam's rule: coins 40 + 10 per full minute of match, gems 1 from five minutes, one unit piece
    // on a win only; a loss pays half the coins, the same gems and no pieces.
    public static void Grant(bool win,float matchSeconds)
    {
        int mins=Mathf.FloorToInt(matchSeconds/60f);
        int coins=40+10*mins;
        int gems=matchSeconds>=300f?1:0;
        int pieces=win?1:0;
        if(!win) coins=Mathf.RoundToInt(coins*0.5f);
        PlayerPrefs.SetInt(KCoins,coins);
        PlayerPrefs.SetInt(KGems,gems);
        PlayerPrefs.SetInt(KPieces,pieces);
        PlayerPrefs.SetInt(KWin,win?1:0);
        PlayerPrefs.SetFloat(KLen,matchSeconds);
        PlayerPrefs.SetString(KAt,System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.SetInt(KPending,1);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] granted win="+win+" match="+matchSeconds.ToString("F1")+"s coins="+coins+
                  " gems="+gems+" pieces="+pieces+" pending=1");
    }

    // Adds nothing itself: the caller owns the purse. It clears the flag and hands back the stored
    // amounts, so what the reveal shows and what the purse gains are the same three numbers.
    public static void Take(out int coins,out int gems,out int pieces)
    {
        coins=Coins; gems=Gems; pieces=Pieces;
        PlayerPrefs.SetInt(KPending,0);
        PlayerPrefs.Save();
        Debug.Log("[TKCHEST] opened coins="+coins+" gems="+gems+" pieces="+pieces+" pending=0");
    }

    // a pending chest must not survive into a proof run that then measures the home screen
    public static void ClearForTest(){ PlayerPrefs.SetInt(KPending,0); PlayerPrefs.Save(); }
}
