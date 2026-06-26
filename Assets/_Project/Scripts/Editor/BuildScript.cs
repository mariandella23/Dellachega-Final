using UnityEditor;
using System.IO;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Build/Build Game")]
    public static void PerformBuild()
    {
        string buildPath = @"D:\catacumbasfinal";
        if (!Directory.Exists(buildPath))
        {
            Directory.CreateDirectory(buildPath);
        }

        string[] scenes = new string[]
        {
            "Assets/Scenes/Menu.unity",
            "Assets/Scenes/juego.unity",
            "Assets/Scenes/Final.unity"
        };

        // Check if scenes exist
        foreach (var scene in scenes)
        {
            if (!File.Exists(scene))
            {
                Debug.LogError("Scene not found: " + scene);
                return;
            }
        }

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = Path.Combine(buildPath, "CatacumbasWhitemore.exe");
        buildPlayerOptions.target = BuildTarget.StandaloneWindows64;
        buildPlayerOptions.options = BuildOptions.None;

        Debug.Log("Starting build to " + buildPlayerOptions.locationPathName);
        var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        var summary = report.summary;

        if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("Build succeeded: " + summary.totalSize + " bytes");
        }
        else if (summary.result == UnityEditor.Build.Reporting.BuildResult.Failed)
        {
            Debug.LogError("Build failed");
        }
    }
}
