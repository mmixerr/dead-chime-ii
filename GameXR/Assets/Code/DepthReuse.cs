using UnityEngine;
using UnityEngine.Rendering;

// D3D11 can read the original depth immediately after the opaque batch. The
// scene has no MSAA, so no additional coverage resolve is needed. A separate
// floating copy is sampled by soft decals and the lens stack.
public sealed partial class Fresco
{
    RenderTexture resolvedZ;
    CommandBuffer copyDepth;
    Material extract;
    bool sharedDepth;
    const CameraEvent CopyEvent=CameraEvent.BeforeForwardAlpha;
    static readonly int zInput=Shader.PropertyToID("_ZInput");
    static readonly int zOut=Shader.PropertyToID("_CameraDepthTexture");
    void ConfigureDepth(){
        sharedDepth=Chime.Arg("directZ","1")=="1"&&SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11&&
          SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat);
        if(sharedDepth)extract=P.Make("DepthCopy");
        eye.depthTextureMode=sharedDepth?DepthTextureMode.None:DepthTextureMode.Depth;
    }
    void FreeDepth(){
        if(copyDepth!=null){
            if(eye)eye.RemoveCommandBuffer(CopyEvent,copyDepth);
            copyDepth.Release();copyDepth=null;
        }
        if(resolvedZ){resolvedZ.Release();Destroy(resolvedZ);resolvedZ=null;}
    }
    void TargetDepth(){
        if(!sharedDepth)return;
        int w=eye.pixelWidth,h=eye.pixelHeight;
        if(Chime.VrActive&&eye.stereoEnabled){w=Mathf.Max(1,UnityEngine.XR.XRSettings.eyeTextureWidth);h=Mathf.Max(1,UnityEngine.XR.XRSettings.eyeTextureHeight);}
        if(resolvedZ&&resolvedZ.width==w&&resolvedZ.height==h)return;
        FreeDepth();
        resolvedZ=new RenderTexture(w,h,0,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear){
            filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Срез нефов",antiAliasing=1,useMipMap=false
        };
        resolvedZ.Create();
        copyDepth=new CommandBuffer{name="Прочитать глубину основного прохода"};
        copyDepth.SetGlobalTexture(zInput,BuiltinRenderTextureType.CameraTarget,RenderTextureSubElement.Depth);
        copyDepth.Blit(Texture2D.blackTexture,resolvedZ,extract,0);
        copyDepth.SetGlobalTexture(zOut,resolvedZ);
        copyDepth.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        eye.AddCommandBuffer(CopyEvent,copyDepth);
        grade.SetTexture(zOut,resolvedZ);
    }
    void ExportDepth(){
        if(!resolvedZ)return;
        var rt=RenderTexture.GetTemporary(resolvedZ.width,resolvedZ.height,0,RenderTextureFormat.ARGB32);
        Graphics.Blit(resolvedZ,rt,extract,1);
        Chime.Dump(rt,"-depth");RenderTexture.ReleaseTemporary(rt);
    }
}


