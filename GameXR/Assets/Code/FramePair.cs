using UnityEngine;
public sealed partial class Fresco {
    public bool captureFlow;
    bool neuralPair;
    public RenderTexture PairFlow=>neuralPair?motion:presentationFlow;
    public RenderTexture presentationFlow;
    Material flowPass;
    Matrix4x4 lastView;
    bool flowValid;
    void CaptureFrameMotion(){
        if(!captureFlow||!resolvedZ||!actorSurface){flowValid=false;return;}
        int w=resolvedZ.width,h=resolvedZ.height;
        if(!presentationFlow||presentationFlow.width!=w||presentationFlow.height!=h){
            ReleaseFlow();
            presentationFlow=new RenderTexture(w,h,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            if(!flowPass)flowPass=P.Make("NvMotion");
        }
        var view=GL.GetGPUProjectionMatrix(eye.nonJitteredProjectionMatrix,false)*eye.worldToCameraMatrix;
        bool reuse=flowValid&&historyValid;
        ActorFlow.Bind(flowPass,reuse);
        flowPass.SetTexture("_ActorImage",actorSurface);
        flowPass.SetMatrix("_InverseCurrent",view.inverse);
        flowPass.SetMatrix("_LastCamera",reuse?lastView:view);
        flowPass.SetMatrix(oldFrame,(reuse?lastView:view)*view.inverse);
        flowPass.SetVector(sampleShift,new Vector4(neuralShift.x/w,neuralShift.y/h,0,0));
        Graphics.Blit(resolvedZ,presentationFlow,flowPass,0);
        lastView=view;flowValid=true;
    }
    void ReleaseFlow(){
        if(presentationFlow){presentationFlow.Release();Destroy(presentationFlow);presentationFlow=null;}
        flowValid=false;
    }
}
public sealed partial class Resolve {
    RenderTexture last,latest;
    Fresco lighting;
    bool active,pending,valid;
    public int generated,originals;
    public bool RenderScene=>!active||!pending;
    public void Schedule(bool on){
        if(!lighting)lighting=scene.GetComponent<Fresco>();
        if(active!=on){valid=pending=false;active=on;}
        lighting.captureFlow=on;
        if(!Chime.test||Chime.liveWindow)scene.enabled=RenderScene;
    }
    void DropPair(){
        if(last){last.Release();Destroy(last);}
        if(latest){latest.Release();Destroy(latest);}
        last=latest=null;pending=valid=false;
    }
    void OutputFrame(RenderTexture dest){
        if(!active){Graphics.Blit(supersampled,dest,filter,0);return;}
        int w=dest?dest.width:Screen.width,h=dest?dest.height:Screen.height;
        if(!last||last.width!=w||last.height!=h){
            DropPair();
            last=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){wrapMode=TextureWrapMode.Clamp};
            latest=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){wrapMode=TextureWrapMode.Clamp};
        }
        if(pending){Graphics.Blit(latest,dest);pending=false;return;}
        var swap=last;last=latest;latest=swap;
        Graphics.Blit(supersampled,latest,filter,0);originals++;
        if(valid&&lighting.PairFlow){
            filter.SetTexture("_Prior",last);
            filter.SetTexture("_Velocity",lighting.PairFlow);
            Graphics.Blit(latest,dest,filter,1);generated++;pending=true;
        }else Graphics.Blit(latest,dest);
        valid=true;
    }
}
