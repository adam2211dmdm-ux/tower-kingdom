// UpdateCheck.cs — "there is a newer version, update the game" (Kesho, 2026-12-29).
//
// The shape is a public gist with one small JSON file, fetched at boot. No server, no native
// plugin, and no token anywhere in the APK: the gist is public on purpose and the file holds
// nothing but a version number and two sentences.
//
// The rules, exactly as they were set:
//   * offline: the game opens normally, EXCEPT when the last successful check said the update is
//     forced. That flag lives in PlayerPrefs, so a player who was told once keeps being told.
//   * forced (force:true, or the installed code is below minVersionCode): a screen with no close
//     button and one action, which opens the store page. Nothing reaches the game behind it.
//   * optional: a popup with "update" and "later".
//   * the message is Arabic and English side by side in the file; the screen shows the language
//     the build is running in.
//
// The version code is a constant here, not read at runtime: Unity exposes Application.version
// (the "3.0" string) but not the Android versionCode, and the JNI route needs an Android-only
// path that cannot be exercised by the Linux proof. BuildScript.Prepare logs an error when this
// constant and PlayerSettings.Android.bundleVersionCode disagree, so it cannot drift silently.
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class UpdateCheck
{
    // bump with every build; BuildScript.Prepare compares it to the player settings
    public const int VersionCode = 23;

    // the public gist raw link (replace the placeholder once the gist exists)
    public const string Url = "https://gist.githubusercontent.com/adam2211dmdm-ux/f5e03f92b2e59eed1636f9635f3f12e9/raw/version.json";

    public const string StoreUrl = "market://details?id=com.adam.towerkingdom";

    const string PrefForced = "upd_forced";

    [System.Serializable]
    public class Payload
    {
        public int versionCode;      // the newest published build
        public int minVersionCode;   // anything below this must update
        public bool force;
        public string ar;
        public string en;
    }

    public static bool UpdatePending { get; private set; }   // a newer build exists
    public static bool ForcePending { get; private set; }    // and it cannot be skipped
    public static string MessageAr { get; private set; }
    public static string MessageEn { get; private set; }
    public static int RemoteCode { get; private set; }
    public static string LastResult = "not run";             // proof surface: one line in the log

    public static bool CachedForce() { return PlayerPrefs.GetInt(PrefForced, 0) == 1; }

    public static IEnumerator Fetch()
    {
        ForcePending = CachedForce();      // offline: the last verdict stands
        UpdatePending = ForcePending;
        MessageAr = null; MessageEn = null;
        using (var req = UnityWebRequest.Get(Url))
        {
            req.timeout = 5;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                LastResult = "offline (" + req.result + ") - cachedForce=" + ForcePending;
                Debug.Log("[TKUPDATE] " + LastResult);
                yield break;
            }
            Payload p = null;
            try { p = JsonUtility.FromJson<Payload>(req.downloadHandler.text); }
            catch (System.Exception e) { LastResult = "bad json: " + e.Message; }
            if (p == null)
            {
                Debug.Log("[TKUPDATE] " + LastResult);
                yield break;
            }
            RemoteCode = p.versionCode;
            MessageAr = p.ar; MessageEn = p.en;
            bool newer = p.versionCode > VersionCode;
            bool belowMin = p.minVersionCode > VersionCode;
            UpdatePending = newer;
            ForcePending = newer && (p.force || belowMin);
            PlayerPrefs.SetInt(PrefForced, ForcePending ? 1 : 0);
            PlayerPrefs.Save();
            LastResult = "remote=" + p.versionCode + " min=" + p.minVersionCode + " local=" + VersionCode +
                         " force=" + p.force + " -> pending=" + UpdatePending + " forced=" + ForcePending;
            Debug.Log("[TKUPDATE] " + LastResult);
        }
    }
}
