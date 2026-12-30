using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class RiftForge
{
    const BuildTargetGroup Desktop=BuildTargetGroup.Standalone;
    const BuildTarget Win=BuildTarget.StandaloneWindows64;

    [MenuItem("Chime VR/Configure PC OpenXR")]
    public static void Configure()
    {
        PlayerSettings.companyName="Vesper";
        PlayerSettings.productName="Dead Chime II VR";
        PlayerSettings.bundleVersion="2.3.0";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.runInBackground=true;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.forceSingleInstance=true;
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(Win,false);
        PlayerSettings.SetGraphicsAPIs(Win,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.vesper.deadchimevr");
        if(!AssetDatabase.IsValidFolder("Assets/XR"))AssetDatabase.CreateFolder("Assets","XR");
        if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,out XRGeneralSettingsPerBuildTarget per)||!per){
            const string asset="Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            per=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(asset);
            if(!per){per=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(per,asset);}
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,per,true);
        }
        if(!per.HasManagerSettingsForBuildTarget(Desktop))per.CreateDefaultManagerSettingsForBuildTarget(Desktop);
        var settings=per.SettingsForBuildTarget(Desktop);
        if(!settings||!settings.Manager)throw new InvalidOperationException("No XR manager");
        var manager=settings.Manager;
        if(!manager.activeLoaders.Any(x=>x is OpenXRLoader)){
            if(!XRPackageMetadataStore.AssignLoader(manager,typeof(OpenXRLoader).FullName,Desktop))
                throw new InvalidOperationException("OpenXR loader unavailable");
        }
        settings.InitManagerOnStart=false;
        manager.automaticLoading=false;manager.automaticRunning=false;
        FeatureHelpers.RefreshFeatures(Desktop);
        var ox=OpenXRSettings.GetSettingsForBuildTargetGroup(Desktop);
        if(!ox)throw new InvalidOperationException("No OpenXR settings");
        ox.renderMode=OpenXRSettings.RenderMode.MultiPass;
        ox.depthSubmissionMode=OpenXRSettings.DepthSubmissionMode.None;
        int profiles=0;
        foreach(var f in ox.GetFeatures()){
            if(!f)continue;
            bool touch=f is OculusTouchControllerProfile||f is MetaQuestTouchPlusControllerProfile||f is MetaQuestTouchProControllerProfile;
            if(touch){profiles++;f.enabled=true;}
            if(f.GetType().Name=="MockRuntime")f.enabled=false;
            if(f.enabled)Debug.Log("RIFT: enabled "+f.GetType().Name);
            EditorUtility.SetDirty(f);
        }
        if(profiles<2)throw new InvalidOperationException("Expected Touch and Touch Plus bindings");
        foreach(UnityEngine.Object ob in new UnityEngine.Object[]{per,settings,manager,ox})EditorUtility.SetDirty(ob);
        AssetDatabase.SaveAssets();
        Debug.Log("RIFT: "+manager.activeLoaders[0].GetType().FullName+" render="+ox.renderMode+" profiles="+profiles);
    }
    [MenuItem("Chime VR/Build Windows x64")]
    public static void Build()=>BuildAt("../XRPlayer/DeadChimeVR.exe");
    [MenuItem("Chime PC/Build third person")]
    public static void BuildPC()=>BuildAt("../PCPlayer/DeadChimePC.exe");
    static void BuildAt(string output)
    {
        Configure();
        Emblem.Install();
        const string main="Assets/Nave.unity";
        if(!File.Exists(main)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Dead Chime II • OpenXR").AddComponent<Chime>();
            EditorSceneManager.SaveScene(scene,main);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(main,true)};
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{main},target=Win,
            locationPathName=output, options=BuildOptions.None});
        Debug.Log("RIFT: "+report.summary.result+" errors: "+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("XR player build failed");
    }
}
