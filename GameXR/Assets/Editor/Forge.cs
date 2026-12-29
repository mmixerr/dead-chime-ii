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

