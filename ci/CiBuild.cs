using UnityEngine;
using UnityEditor;
using System;
using System.IO;

// CI entry point (GitHub Actions / GameCI). Overlaid into Assets/Editor by the
// workflow; not part of the live game tree.
// Args (customParameters): -tkVersion 3.1 -tkVersionCode 22 -tkOutput build/Android/TowerKingdom.apk
// Signing: workflow decodes secrets to <project>/tower_kingdom.keystore and
// <project>/.ci-keystore-pass on the ephemeral runner. Without them the build
// falls back to debug signing with a loud warning (will not install over v3.0).
public static class CiBuild
{
    static string Arg(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return fallback;
    }

    public static void BuildAndroid()
    {
        string version = Arg("-tkVersion", "3.1");
        int versionCode;
        if (!int.TryParse(Arg("-tkVersionCode", "22"), out versionCode))
        {
            Debug.LogError("[TKCI] -tkVersionCode is not a number: " + Arg("-tkVersionCode", "22"));
            EditorApplication.Exit(1);
            return;
        }
        string outputRel = Arg("-tkOutput", "build/Android/TowerKingdom.apk");
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outPath = Path.GetFullPath(Path.Combine(projectRoot, outputRel));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));

        // Point Unity at the Android tools bundled with the editor, exactly
        // like local BuildScript.BuildAndroid; a fresh CI container has no
        // EditorPrefs, so SDK/NDK/JDK detection must not be left to chance.
        string ap = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer");
        if (Directory.Exists(ap))
        {
            EditorPrefs.SetString("JdkPath", Path.Combine(ap, "OpenJDK"));
            EditorPrefs.SetString("AndroidSdkRoot", Path.Combine(ap, "SDK"));
            EditorPrefs.SetString("AndroidNdkRoot", Path.Combine(ap, "NDK"));
            EditorPrefs.SetString("GradlePath", Path.Combine(ap, "Tools/gradle"));
            UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = Path.Combine(ap, "OpenJDK");
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = Path.Combine(ap, "SDK");
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = Path.Combine(ap, "NDK");
            UnityEditor.Android.AndroidExternalToolsSettings.gradlePath = Path.Combine(ap, "Tools/gradle");
            Debug.Log("[TKCI] Android tools root: " + ap);
        }
        else
        {
            Debug.LogWarning("[TKCI] Bundled AndroidPlayer folder not found at " + ap +
                             " - relying on image-provided SDK/NDK/JDK detection.");
        }

        // Same preparation local builds use (importers, animators, scene, player).
        BuildScript.Prepare();

        // Override what ConfigurePlayer hardcodes for local builds.
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = versionCode;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // GLES3 as the only graphics API, set explicitly rather than inherited: the build log said
        // the target was gles3 already, and an explicit list removes a variable from the black
        // screen investigation (main, 2027-01-02 12:23 EET).
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        Debug.Log("[TKCI] Android graphics API: OpenGLES3 only");
        // Landscape from the project, not from a runtime call: the app used to start in autorotation
        // and switch itself in Awake, which recreates the Android surface before the first frame is
        // presented (Kesho via main, 2027-01-02 12:24 EET).
        // Same lines Assets/Editor/BuildScript.cs already sets (BuildScript.cs:514-521), so the two
        // Android build paths cannot disagree about them. This is belt and braces, not the fix: the
        // checked-in ProjectSettings already says defaultScreenOrientation 3 (LandscapeLeft) and the
        // 3.2.1 APK's own manifest reads android:screenOrientation=0x0 (LANDSCAPE), verified with
        // aapt on the artifact at 12:31 EET. It is here because two build paths that share no code
        // will drift, and one of them ships.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.Android.renderOutsideSafeArea = true;
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        Debug.Log("[TKCI] Android orientation: LandscapeLeft, landscape-only autorotate, start in fullscreen");
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        EditorUserBuildSettings.buildAppBundle = false;

        string ks = Path.Combine(projectRoot, "tower_kingdom.keystore");
        string pwFile = Path.Combine(projectRoot, ".ci-keystore-pass");
        if (File.Exists(ks) && File.Exists(pwFile))
        {
            string pw = File.ReadAllText(pwFile).Trim();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keyaliasName = "tower_kingdom";
            PlayerSettings.Android.keystorePass = pw;
            PlayerSettings.Android.keyaliasPass = pw;
            Debug.Log("[TKCI] Release signing with decoded keystore secret.");
        }
        else
        {
            PlayerSettings.Android.useCustomKeystore = false;
            Debug.LogWarning("[TKCI] No keystore secret decoded - DEBUG signing. " +
                             "This APK will not install over the signed v3.0.");
        }

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[TKCI] Build result: " + report.summary.result +
                  " size=" + report.summary.totalSize +
                  " errors=" + report.summary.totalErrors +
                  " version=" + version + " code=" + versionCode +
                  " output=" + outPath);
        // Explicit exit both ways: GameCI treats the run as successful only
        // when Unity exits 0, and -quit alone would mask a failed build.
        EditorApplication.Exit(
            report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
