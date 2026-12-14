using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Makes the standalone builds. Works from the menu or the command line:
//   Unity -batchmode -projectPath <project> -executeMethod BuildScript.BuildWindows -quit
//   Unity -batchmode -projectPath <project> -executeMethod BuildScript.BuildMac -quit
// Output goes to Builds/Windows/Flailstorm.exe and Builds/macOS/Flailstorm.app
public static class BuildScript
{
    static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Gameplay.unity",
        "Assets/Scenes/GameOver.unity",
    };

    [MenuItem("Flailstorm/Build/Windows (64-bit)")]
    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, Path.Combine("Builds", "Windows", "Flailstorm.exe"));
    }

    [MenuItem("Flailstorm/Build/macOS (Universal)")]
    public static void BuildMac()
    {
        // Universal = runs natively on both Intel and Apple Silicon Macs
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
        Build(BuildTarget.StandaloneOSX, Path.Combine("Builds", "macOS", "Flailstorm.app"));
    }

    [MenuItem("Flailstorm/Build/Both")]
    public static void BuildAll()
    {
        BuildWindows();
        BuildMac();
    }

    static void Build(BuildTarget target, string path)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
        {
            Debug.LogError("[Build] The build support module for " + target + " is not installed. " +
                           "Add it in Unity Hub > Installs > (this version) > Add modules.");
            if (Application.isBatchMode) EditorApplication.Exit(2);
            return;
        }

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = path,
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log("[Build] " + target + ": " + summary.result + ", " + (summary.totalSize / (1024 * 1024)) + " MB, " +
                  summary.totalErrors + " errors, " + summary.totalWarnings + " warnings -> " + path);

        if (summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }
}
