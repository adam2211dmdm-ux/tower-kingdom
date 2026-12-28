using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System;
using System.IO;

// CI proof entry point (GitHub Actions / GameCI). Overlaid into Assets/Editor by
// the proof workflow; not part of the live game tree.
// Args (customParameters): -tkOutput build/Linux/TowerKingdom.x86_64
//
// What the proof needs from the player, and why each setting is here:
//  - Mono, not IL2CPP: the proof is a test run, and Mono keeps the build to a
//    couple of minutes instead of a C++ toolchain pass.
//  - OpenGL core, not Vulkan: the run happens under Xvfb with Mesa's software
//    rasteriser (llvmpipe). llvmpipe has GL 4.5 and no Vulkan, so a Vulkan
//    player would fail to create a device and exit before the first assert.
//  - Windowed 2048x932, run in background: 2048x932 is the aspect every proof
//    capture renders at (TestDriver.Capture), and runInBackground keeps the
//    coroutine walk ticking while the window has no focus under Xvfb.
public static class CiProof
{
    static string Arg(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return fallback;
    }

    public static void BuildLinux()
    {
        string outputRel = Arg("-tkOutput", "build/Linux/TowerKingdom.x86_64");
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outPath = Path.GetFullPath(Path.Combine(projectRoot, outputRel));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        Debug.Log("[TKCI] Linux proof player -> " + outPath +
                  " editor=" + Application.unityVersion);

        // Same preparation local builds use (importers, animators, scene, player).
        BuildScript.Prepare();

        var grp = BuildTargetGroup.Standalone;
        PlayerSettings.SetScriptingBackend(grp, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(grp, ManagedStrippingLevel.Minimal);
        PlayerSettings.SetApplicationIdentifier(grp, "com.adam.towerkingdom");

        // Software GL only: see the header. Both calls are needed - the second
        // is ignored unless the default-API flag is off.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,
            new[] { GraphicsDeviceType.OpenGLCore });

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.runInBackground = true;
        PlayerSettings.usePlayerLog = true;
        PlayerSettings.defaultScreenWidth = 2048;
        PlayerSettings.defaultScreenHeight = 932;

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[TKCI] Build result: " + report.summary.result +
                  " size=" + report.summary.totalSize +
                  " errors=" + report.summary.totalErrors +
                  " output=" + outPath);
        // Explicit exit both ways, same as CiBuild.BuildAndroid: GameCI treats the
        // run as successful only when Unity exits 0.
        EditorApplication.Exit(
            report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
