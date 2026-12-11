using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DeliveryBuild
{
    private const string ScenePath = "Assets/Scenes/DesktopPetDemo.unity";

    public static void BuildWindows64()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        PlayerSettings.companyName = "Student Project";
        PlayerSettings.productName = "桌宠沙盒Demo";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputDirectory = Path.Combine(projectRoot, "BuildOutput", "Windows");
        Directory.CreateDirectory(outputDirectory);
        string executable = Path.Combine(outputDirectory, "桌宠沙盒Demo.exe");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = executable,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log(
            $"DELIVERY_BUILD result={summary.result} errors={summary.totalErrors} " +
            $"warnings={summary.totalWarnings} size={summary.totalSize} path={executable}"
        );

        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Windows delivery build failed: {summary.result}, errors={summary.totalErrors}"
            );
        }
    }
}
