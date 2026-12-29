using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.NVIDIA;
using Device=UnityEngine.NVIDIA.GraphicsDevice;

public sealed partial class Fresco
{
    Vector2 neuralShift;
    CommandBuffer neuralCommands;
    Material velocity;
    RenderTexture prediction,motion,actorSurface;
    DLSSContext feature;
    Device graphics;
    GraphicsDeviceDebugView check;
    Matrix4x4 lastUnshifted;
    bool neuralOff;
    public int Selection{get;private set;}=1;
    public string RenderingLabel=>
        neuralOff||Selection==0||!sharedDepth?"TAA":Selection==2?"DLSS Quality":"DLAA";
    public void SelectNeural(int n){
        n=Mathf.Clamp(n,0,2);
        if(n==Selection)return;
        FreeNeural();
        Selection=n;neuralOff=n==0;
    }
    int submitted;
    void FreeNeural(){
        if(neuralCommands!=null){
            neuralCommands.Clear();
            if(feature!=null){graphics.DestroyFeature(neuralCommands,feature);Graphics.ExecuteCommandBuffer(neuralCommands);feature=null;}
            neuralCommands.Release();neuralCommands=null;
        }
        if(check!=null){graphics.DeleteDebugView(check);check=null;}
        if(prediction){prediction.Release();Destroy(prediction);prediction=null;}
        if(motion){motion.Release();Destroy(motion);motion=null;}
        submitted=0;historyValid=false;
    }
    bool DisableNeural(string why){
        neuralOff=true;Debug.Log("NV fallback TAA | "+why);FreeNeural();return false;
    }
    bool Neural(RenderTexture core,RenderTexture dest){
        if(neuralOff || !sharedDepth || !resolvedZ)return false;
        int w=core.width,h=core.height;
        try{
            if(feature!=null&&(motion.width!=w||motion.height!=h)) FreeNeural();
            if(feature==null){
                int option=Selection;
                if(option==0||SystemInfo.graphicsDeviceVendorID!=0x10de)return DisableNeural("off or unsupported adapter");
                if(!NVUnityPlugin.IsLoaded()&&!NVUnityPlugin.Load())return DisableNeural("plugin unavailable");
                graphics=Device.device??Device.CreateGraphicsDevice();
                if(graphics==null||!graphics.IsFeatureAvailable(GraphicsDeviceFeature.DLSS))return DisableNeural("NGX unavailable on "+SystemInfo.graphicsDeviceType);
                var shader=Resources.Load<Shader>("Shaders/NvMotion");
                if(shader&&!velocity)velocity=P.Make("NvMotion");
                bool super=option==2;
                int ow=super?w*3/2:w,oh=super?h*3/2:h;
                if(!velocity)return DisableNeural("motion shader missing");
                motion=new RenderTexture(w,h,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear){
                    name="NV Motion",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,useMipMap=false,autoGenerateMips=false,antiAliasing=1};
                motion.Create();
                prediction=new RenderTexture(ow,oh,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
                    name="DLSS Resolve",enableRandomWrite=true,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
                    useMipMap=false,autoGenerateMips=false,antiAliasing=1};
                prediction.Create();
                check=graphics.CreateDebugView();
                neuralCommands=new CommandBuffer{name="DLSS / Dead Chime"};
                var config=new DLSSCommandInitializationData{inputRTWidth=(uint)w,inputRTHeight=(uint)h,
                    outputRTWidth=(uint)ow,outputRTHeight=(uint)oh,quality=super?DLSSQuality.MaximumQuality:DLSSQuality.DLAA};
                if(Chime.Arg("cnn",SystemInfo.graphicsDeviceName.Contains("4060")?"1":"0")=="1")
                    config.presetDlaaMode=DLSSPreset.Preset_F;
                config.SetFlag(DLSSFeatureFlags.IsHDR,true);
                config.SetFlag(DLSSFeatureFlags.DepthInverted,SystemInfo.usesReversedZBuffer);
                config.SetFlag(DLSSFeatureFlags.MVLowRes,true);
                config.SetFlag(DLSSFeatureFlags.AutoExposure,true);
                feature=graphics.CreateFeature(neuralCommands,in config);
                if(feature==null)return DisableNeural("no context");
                Debug.Log($"NV submit {config.quality} {config.presetDlaaMode} {w}x{h} -> {ow}x{oh}, velocity={velocity!=null}");
            }
            if(submitted==5||submitted==16){
                graphics.UpdateDebugView(check);
                bool valid=false;
                foreach(var info in check.dlssFeatureInfos){
                    if(info.validFeature&&info.initData.inputRTWidth==w&&info.initData.inputRTHeight==h)valid=true;
                }
                Debug.Log($"NV DLSS valid={valid} mode={feature.initData.quality} ngx={check.ngxVersion} frame={submitted}");
                if(!valid&&submitted==16)return DisableNeural("invalid NGX feature");
            }
            var unshifted=GL.GetGPUProjectionMatrix(eye.nonJitteredProjectionMatrix,false)*eye.worldToCameraMatrix;
            bool reuse=historyValid&&submitted>0;
            {
                ActorFlow.Bind(velocity,reuse);
                velocity.SetTexture("_ActorImage",actorSurface);
                velocity.SetMatrix("_InverseCurrent",unshifted.inverse);
                velocity.SetMatrix("_LastCamera",reuse?lastUnshifted:unshifted);
                velocity.SetMatrix(oldFrame,(reuse?lastUnshifted:unshifted)*unshifted.inverse);
                velocity.SetVector(sampleShift,new Vector4(neuralShift.x/w,neuralShift.y/h,0,0));
                Graphics.Blit(resolvedZ,motion,velocity,0);
            }
            ref var data=ref feature.executeData;
            data.reset=reuse?0:1;data.mvScaleX=w;data.mvScaleY=h;data.preExposure=1;
            data.jitterOffsetX=neuralShift.x;data.jitterOffsetY=-neuralShift.y;
            data.subrectWidth=(uint)w;data.subrectHeight=(uint)h;
            var textures=new DLSSTextureTable{colorInput=core,colorOutput=prediction,depth=resolvedZ,motionVectors=motion};
            graphics.ExecuteDLSS(neuralCommands,feature,in textures);
            Graphics.ExecuteCommandBuffer(neuralCommands);neuralCommands.Clear();
            Graphics.Blit(prediction,dest);
            lastUnshifted=unshifted;lastProjection=nowProjection;renderedAt=time;historyValid=true;
            submitted++;return true;
        }catch(System.Exception ex){return DisableNeural(ex.ToString());}
    }
}







