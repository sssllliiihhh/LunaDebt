using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif
public static class Departure
{
    const string PathName = "Assets/Terminal.unity";
    [MenuItem("Luna/Prepare terminal")]
    public static void Prepare()
    {
        if (!File.Exists(PathName))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene, PathName);
            EditorSceneManager.CloseScene(scene, true);
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(PathName, true)
        };
        PlayerSettings.productName = "Luna Debt";
        PlayerSettings.companyName = "Orbital Seven";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "games.orbitalseven.lunadebt");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "games.orbitalseven.lunadebt");
        PlayerSettings.iOS.microphoneUsageDescription = "Голосовая связь с игроками в вашей комнате.";
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Luna/Build Android APK")]
    public static void Android()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Builds/LunaDebt.apk");
    }

    [MenuItem("Luna/Export iOS")]
    public static void IOS()
    {
        Build(BuildTarget.iOS, "Builds/iOS");
    }

    static void Build(BuildTarget platform, string destination)
    {
        Prepare();
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new[] { PathName }, destination, platform, BuildOptions.Development);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Build " + report.summary.result);
    }
#if UNITY_IOS
 [UnityEditor.Callbacks.PostProcessBuild]
 public static void Permissions(BuildTarget target,string directory){
 if(target!=BuildTarget.iOS)return;
 string file=Path.Combine(directory,"Info.plist");
 var doc=new PlistDocument();doc.ReadFromFile(file);
 doc.root.SetString("NSLocalNetworkUsageDescription","Подключение к комнате друзей в локальной сети.");
 doc.WriteToFile(file);
 }
#endif
}
