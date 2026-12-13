using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Release
{
    const string Scene="Assets/Brassfall.unity";
    [MenuItem("Brassfall/Prepare")]
    public static void Prepare()
    {
        PlayerSettings.companyName="Nearbycoder";
        PlayerSettings.productName="Brassfall";
        PlayerSettings.bundleVersion="1.8.0";
        // The scene is built at runtime. Keep the engine types needed by the default IMGUI skin
        // even though there is no serialized skin reference in the empty scene.
        PlayerSettings.stripEngineCode=false;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SplashScreen.showUnityLogo=false;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=false;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true;
        PlayerSettings.allowedAutorotateToLandscapeRight=true;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        foreach(var target in new[]{NamedBuildTarget.Android,NamedBuildTarget.iOS,NamedBuildTarget.Standalone})
            PlayerSettings.SetApplicationIdentifier(target,"com.nearbycoder.brassfall");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Icon.png")},IconKind.Any);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.bundleVersionCode=9;
        PlayerSettings.iOS.buildNumber="9";
        PlayerSettings.iOS.targetOSVersionString="15.0";
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.dataCaching=true;
        if(!File.Exists(Scene))EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single),Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
    }
    public static void Proof()=>Make(BuildTarget.StandaloneOSX,"Proof/Brassfall.app",true);
    [MenuItem("Brassfall/Build/Mac")] public static void Mac()=>Make(BuildTarget.StandaloneOSX,"Mac/Brassfall.app");
    [MenuItem("Brassfall/Build/Windows")] public static void Windows()=>Make(BuildTarget.StandaloneWindows64,"Windows/Brassfall.exe");
    [MenuItem("Brassfall/Build/Linux")] public static void Linux()=>Make(BuildTarget.StandaloneLinux64,"Linux/Brassfall.x86_64");
    [MenuItem("Brassfall/Build/Android")] public static void Android()=>Make(BuildTarget.Android,"Android/Brassfall.apk");
    [MenuItem("Brassfall/Build/iOS")] public static void IOS()=>Make(BuildTarget.iOS,"iOS");
    [MenuItem("Brassfall/Build/iOS Simulator")] public static void Sim()=>Make(BuildTarget.iOS,"Sim");
    [MenuItem("Brassfall/Build/Web")] public static void Web()=>Make(BuildTarget.WebGL,"Web");
    static void Make(BuildTarget target,string file,bool proof=false)
    {
        Prepare();
        string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds",file));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        if(target==BuildTarget.iOS)PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
        if(target==BuildTarget.iOS)PlayerSettings.iOS.sdkVersion=file=="Sim"?iOSSdkVersion.SimulatorSDK:iOSSdkVersion.DeviceSDK;
        var key=Environment.GetEnvironmentVariable("BRASS_KEYSTORE");
        if(target==BuildTarget.Android && !string.IsNullOrEmpty(key))
        {
            PlayerSettings.Android.useCustomKeystore=true;
            PlayerSettings.Android.keystoreName=key;
            PlayerSettings.Android.keyaliasName="brassfall";
            PlayerSettings.Android.keystorePass=PlayerSettings.Android.keyaliasPass=Environment.GetEnvironmentVariable("BRASS_KEY_PASS");
        }
        try
        {
            var options=new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=output,target=target,options=BuildOptions.None};
            if(proof)options.extraScriptingDefines=new[]{"BRASS_CAPTURE"};
            var report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(file+" failed");
            Debug.Log("BRASSFALL BUILT "+file+" "+report.summary.totalSize);
        }
        finally
        {
            if(target==BuildTarget.Android)
            {
                PlayerSettings.Android.useCustomKeystore=false;
                PlayerSettings.Android.keystoreName=PlayerSettings.Android.keyaliasName="";
                PlayerSettings.Android.keystorePass=PlayerSettings.Android.keyaliasPass="";
            }
        }
    }
}
