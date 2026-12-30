using UnityEngine;

// Voice alerts (Kesho approved 2026-12-30 07:10 EET via main). The twenty recorded lines live in
// Resources/Audio as vo_<what>_ar / vo_<what>_en and are already catalogue rows, so the language
// switch and the throttling (3 s between acknowledgements, 8 s between warnings) belong to those
// rows and are not repeated here. An acknowledgement never queues and a warning interrupts: both
// fall out of the row's bus and minInterval, so this file only decides WHICH line a game event
// asks for and never touches volume, pitch or timing.
//
// Nothing here runs for the CPU's own actions: the acknowledgements are asked for from the
// player's input handlers only, so the enemy cannot speak in the player's ear.
public static class VoiceAlerts
{
    static string Lang { get { return Loc.Lang == Loc.En ? "en" : "ar"; } }

    // the three acknowledgements (vo_ack_move / vo_ack_attack / vo_ack_select)
    public static void Ack(string what)
    {
        AudioManager.PlayId("vo_ack_" + what + "_" + Lang);
    }

    // the four warnings (vo_warn_king / vo_warn_wave / vo_warn_tower)
    public static void Warn(string what)
    {
        AudioManager.PlayId("vo_warn_" + what + "_" + Lang);
    }

    // the single lines (vo_spy / vo_dragon / vo_win / vo_lose)
    public static void Say(string what)
    {
        AudioManager.PlayId("vo_" + what + "_" + Lang);
    }
}
