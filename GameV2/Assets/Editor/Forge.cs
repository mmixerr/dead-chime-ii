using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public sealed class Surfaces : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Surface/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = assetPath.EndsWith("D.jpg");
        ti.alphaSource = TextureImporterAlphaSource.None;
        ti.textureCompression=TextureImporterCompression.Compressed;
        ti.maxTextureSize=4096;
        ti.filterMode=FilterMode.Trilinear;
        ti.anisoLevel=8;
        ti.mipmapEnabled=true;
        ti.mipMapBias=-.35f;
    }
    void OnPreprocessAudio()
    {
        if(!assetPath.Contains("/Audio/"))return;
        var ti=(AudioImporter)assetImporter;
        var settings=ti.defaultSampleSettings;
        settings.compressionFormat=AudioCompressionFormat.Vorbis;
        settings.quality=.82f;
        settings.loadType=assetPath.Contains("score")||assetPath.Contains("amb.")?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
        ti.defaultSampleSettings=settings;
    }
}
public static class Forge
{
    [MenuItem("Chime/Build")]
    public static void Build()
    {
        PlayerSettings.companyName="Vesper";
        PlayerSettings.productName="Dead Chime II";
        PlayerSettings.bundleVersion="2.2";
        PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth=1920;
        PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.runInBackground=false;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.forceSingleInstance=true;
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.SplashScreen.show=false;
        Emblem.Install();
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,UnityEditor.ScriptingImplementation.Mono2x);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("Dead Chime • Инициализация").AddComponent<Chime>();
        var main="Assets/Nave.unity";
        EditorSceneManager.SaveScene(scene,main);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(main,true)};
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{main},target=BuildTarget.StandaloneWindows64,
            locationPathName="../V2Player/DeadChime.exe", options=BuildOptions.None});
        Debug.Log("FORGE: "+report.summary.result+" errors: "+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failure");
    }
}




