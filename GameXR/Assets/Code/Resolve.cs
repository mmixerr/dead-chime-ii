using UnityEngine;
using static UnityEngine.Mathf;

// A separate presentation pass retains one-to-one pixels for the HUD.
// The colour render is allowed to exceed the panel's native resolution.
public sealed partial class Resolve:MonoBehaviour
{
    public Camera output;
    public int renders;
    Camera scene;
    Material filter;
    RenderTexture supersampled;
    public System.Action<RenderTexture> drawUI;
    public void Prepare(Camera camera){
        scene=camera;
        scene.depth=-10;
        output=gameObject.AddComponent<Camera>();
        output.depth=0;output.cullingMask=0;
        output.clearFlags=CameraClearFlags.SolidColor;
        output.backgroundColor=Color.black;
        output.allowHDR=output.allowMSAA=false;
        output.depthTextureMode=DepthTextureMode.None;
        filter=P.Make("Resolve");
        if(Chime.test&&!Chime.liveWindow){scene.enabled=false;output.enabled=false;}
    }
    public void Resize(int scale){
        int w=Max(1,Screen.width),h=Max(1,Screen.height);
        float ratio=Max(1,Min(scale*.01f,Max(1,4096f/w)));
        int sw=RoundToInt(ratio*w),sh=RoundToInt(ratio*h);
        if(supersampled&&supersampled.width==sw&&supersampled.height==sh)return;
        DropPair();if(supersampled){scene.targetTexture=null;supersampled.Release();Destroy(supersampled);}
        supersampled=new RenderTexture(sw,sh,24,RenderTextureFormat.ARGB32){
            name="Свод • цвет",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
            antiAliasing=1,useMipMap=false
        };
        scene.targetTexture=supersampled;
        filter.SetVector("_Ratios",new Vector4(ratio,ratio-1f,1f/sw,1f/sh));
        Debug.Log($"CHIME Resolve {sw}x{sh} -> {w}x{h}");
    }
    void OnRenderImage(RenderTexture src,RenderTexture dest){
        renders++;
        OutputFrame(dest);
        drawUI?.Invoke(dest);
    }
    public void TestImage(){Chime.Dump(supersampled,"-scene");}
    public void Photograph(string path){
        // Re-render all scene and reflection geometry at a 4K sampling grid,
        // ignoring the HUD and restoring both camera targets even on IO errors.
        int w=3840,h=2160;
        float aspect=Screen.width/(float)Max(Screen.height,1);
        if(aspect>16/9f)h=RoundToInt(w/aspect);
        else w=RoundToInt(h*aspect);
        int sw=RoundToInt(w*1.125f),sh=RoundToInt(h*1.125f);
        var prev=scene.targetTexture;
        var active=RenderTexture.active;
        var ratios=filter.GetVector("_Ratios");
        var large=RenderTexture.GetTemporary(sw,sh,24,RenderTextureFormat.ARGB32);
        var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        var snap=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            large.filterMode=FilterMode.Bilinear;
            scene.targetTexture=large;
            scene.Render();
            filter.SetVector("_Ratios",new Vector4(1.125f,.125f,1f/sw,1f/sh));
            Graphics.Blit(large,target,filter,0);
            RenderTexture.active=target;
            snap.ReadPixels(new Rect(0,0,w,h),0,0,false);
            System.IO.File.WriteAllBytes(path,snap.EncodeToPNG());
            Debug.Log($"CHECK PHOTO {w}x{h} ({sw}x{sh})");
        }finally{
            filter.SetVector("_Ratios",ratios);
            scene.targetTexture=prev;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(large);
            Destroy(snap);
        }
    }
    void OnDestroy(){
        DropPair();if(scene)scene.targetTexture=null;
        if(supersampled){supersampled.Release();Destroy(supersampled);}
    }
}

