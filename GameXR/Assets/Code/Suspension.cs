using UnityEngine;
using static UnityEngine.Mathf;

// Subpixel resolve in display-referred linear colour. The HUD is drawn after this pass.
// Depth rejection, variance clipping and luma reactivity keep fast edges (especially
// the returning sword) from leaving bright ghost trails in the cathedral.
public sealed partial class Fresco
{
    static readonly Vector2[] pattern={
        new Vector2(0,-.1666667f),new Vector2(-.25f,.1666667f),new Vector2(.25f,-.3888889f),new Vector2(-.375f,-.0555556f),
        new Vector2(.125f,.2777778f),new Vector2(-.125f,-.2777778f),new Vector2(.375f,.0555556f),new Vector2(-.4375f,.3888889f)
    };
    RenderTexture current,previous;
    bool useHistory,historyValid,paintHistory,customProjection;
    int sampleIndex;
    float renderedAt;
    Matrix4x4 lastProjection,nowProjection;
    static readonly int historyImage=Shader.PropertyToID("_PreviousColor");
    static readonly int oldFrame=Shader.PropertyToID("_OldFrame");
    static readonly int firstFrame=Shader.PropertyToID("_FirstFrame");
    static readonly int sampleShift=Shader.PropertyToID("_SampleShift");
    RenderTexture HistoryImage(int w,int h,string label){
        var r=new RenderTexture(w,h,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
            name=label,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,useMipMap=false,autoGenerateMips=false,
            antiAliasing=1
        };
        r.Create();return r;
    }
    void DropHistory(){
        if(current){current.Release();Destroy(current);}
        if(previous){previous.Release();Destroy(previous);}
        current=previous=null;historyValid=false;
    }
    void SubpixelBegin(){
        if(customProjection){eye.ResetProjectionMatrix();customProjection=false;}
        paintHistory=useHistory&&!still;
        if(!paintHistory){historyValid=false;return;}
        int w=eye.pixelWidth,h=eye.pixelHeight;
        if(!current||current.width!=w||current.height!=h){
            DropHistory();sampleIndex=0;
            current=HistoryImage(w,h,"Память света • А");
            previous=HistoryImage(w,h,"Память света • Б");
        }
        // Large time steps in QA contact sheets and chapter cuts invalidate the prior colour.
        if(Abs(time-renderedAt)>.078f){historyValid=false;sampleIndex=0;}
        var p=eye.projectionMatrix;
        Vector2 j=pattern[sampleIndex++&7];
        j.x+=.0546875f;j.y+=.000001f;
        j*=.88f;
        if(!historyValid)j=Vector2.zero;
        neuralShift=j;
        eye.nonJitteredProjectionMatrix=p;
        p.m02-=2*j.x/w;p.m12-=2*j.y/h;
        eye.projectionMatrix=p;customProjection=true;
        nowProjection=GL.GetGPUProjectionMatrix(p,false)*eye.worldToCameraMatrix;
        grade.SetVector(sampleShift,new Vector4(j.x/w,j.y/h,0,0));
    }
    void OnPostRender(){
        if(customProjection){eye.ResetProjectionMatrix();customProjection=false;}
    }
    void SubpixelResolve(RenderTexture core,RenderTexture dest){
        neuralPair=false;
        if(!paintHistory||!current||current.width!=core.width||current.height!=core.height){
            historyValid=false;Graphics.Blit(core,dest,grade,4);return;
        }
        if(Neural(core,dest)){if(captureFlow)neuralPair=true;return;}
        CaptureFrameMotion();
        grade.SetTexture(historyImage,previous);
        grade.SetMatrix(oldFrame,(historyValid?lastProjection:nowProjection)*nowProjection.inverse);
        grade.SetFloat(firstFrame,historyValid?0:1);
        Graphics.Blit(core,current,grade,6);
        Graphics.Blit(current,dest,grade,historyValid?7:4);
        var swap=previous;previous=current;current=swap;
        lastProjection=nowProjection;renderedAt=time;historyValid=true;
    }
}

