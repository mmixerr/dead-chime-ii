using UnityEngine;
using UnityEditor;
using System.IO;
using static UnityEngine.Mathf;

// Vector-designed seal for the Windows executable. Rendering at four samples
// per pixel keeps the contours of the clapper and suspension ring crisp.
public static class Emblem
{
    static Color gold(float x,float y,float a){
        float band=Clamp01(.53f+.214f*Sin(7*x+y*1.3f)+.118f*Sin(24*y+3*x)+.15f*Cos(a*4));
        return Color.Lerp(new Color(.65f,.282f,.063f),new Color(1.28f,1.083f,.72f),band);
    }
    static Color Shade(float x,float y){
        float d=Sqrt(x*x+y*y),a=Atan2(x,y),u=Abs(x);
        float spoke=Pow(Abs(Cos(a*4f)),17);
        float border=.791f+.195f*spoke;
        if(d>Max(.872f,border))return Color.clear;
        var edge=gold(x,y,a);
        var c=Color.Lerp(new Color(.048f,.061f,.081f),new Color(.144f,.224f,.317f),Clamp01(.62f+.37f*y-.75f*d));
        if(d>.821f||Abs(d-.752f)<.009f||d>.735f&&spoke>.56f)c=edge;
        else if(d>.696f&&Cos(48*a)>.8f)c=edge*.83f;
        else if(d>.421f&&d<.688f&&Pow(Abs(Cos(12*a)),14f)>(.84f-d)*2.1f)c=Color.Lerp(c,edge,.57f);
        // The clapper and crown.
        float crown=Sqrt(x*x+(y-.424f)*(y-.424f));
        if(Abs(crown-.108f)<.038f)c=edge;
        float bead=Sqrt(x*x+(y+.404f)*(y+.404f));
        if(bead<.139f)c=Color.Lerp(new Color(.84f,.175f,.021f),new Color(1,.83f,.332f),Clamp01(.92f-bead*8f-x*3));
        if(y<.372f&&y>-.367f){
            float p=InverseLerp(.383f,-.351f,y);
            float width=.265f*Pow(Sin(Min(.5f,p*1.8f)*PI),.45f)+.162f*Pow(p,3);
            width+=.046f*SmoothStep(0,1,InverseLerp(.78f,.89f,p));
            if(u<width+.028f){
                c=new Color(.074f,.041f,.043f);
                if(u<width){
                    c=edge;
                    if(y<-.307f||y>.23f||y>-.212f&&y<-.194f)c=Color.Lerp(edge,new Color(1,.91f,.69f),.76f);
                    if(Abs(y+.255f)<.019f||Abs(y-.19f)<.014f)c=new Color(.245f,.074f,.022f);
                    if(y<.16f&&y>-.162f){
                        float ray=Max(.001f,Abs(y+.009f));
                        float stroke=.011f+.076f*Exp(-ray*20);
                        if(Abs(x)<stroke||Abs(x)<.161f&&ray<.016f)c=new Color(.12f,.064f,.067f);
                    }
                }
            }
        }
        c.a=1;return c;
    }
    public static void Install(){
        const int n=512;
        const string path="Assets/Seal.png";
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        var pixels=new Color32[n*n];
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            Color acc=Color.clear;
            for(int q=0;q<4;q++)acc+=Shade((i+.25f+.5f*(q%2))*2/n-1,(j+.25f+.5f*(q/2))*2/n-1);
            pixels[j*n+i]=acc*.25f;
        }
        tex.SetPixels32(pixels);tex.Apply();
        File.WriteAllBytes(path,tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;
        importer.SaveAndReimport();
        var img=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var target=UnityEditor.Build.NamedBuildTarget.Standalone;
        int nIcons=PlayerSettings.GetIconSizes(target,IconKind.Application).Length;
        var icons=new Texture2D[nIcons];
        for(int k=0;k<nIcons;k++)icons[k]=img;
        PlayerSettings.SetIcons(target,icons,IconKind.Application);
        Debug.Log("FORGE: Icons "+nIcons);
    }
}
