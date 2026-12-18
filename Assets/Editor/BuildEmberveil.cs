using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emberveil.Editor
{
    public static class BuildEmberveil
    {
        [MenuItem("Emberveil/Build Android APK")]
        public static void BuildAndroid()
        {
            const string scene = "Assets/Scenes/EmberveilArena.unity";
            if (!File.Exists(scene)) throw new BuildFailedException("The Emberveil arena scene is missing.");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Android Build Support must be installed for this Editor.");

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ayalpha.emberveillastlight");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.runInBackground = true;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene, true) };
            string output = Path.Combine("Builds", "Emberveil-Last-Light.apk");
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
                if (arguments[i] == "-buildOutput") output = arguments[i + 1];
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene }, locationPathName = output,
                target = BuildTarget.Android, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Emberveil APK build failed. Read the Unity build log.");
            Debug.Log("Emberveil APK: " + output);
        }
    }
}
