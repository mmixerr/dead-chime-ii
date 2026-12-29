using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    int vrEyeL,vrEyeR,vrEyeMono;
    Vector3 vrLastEyeL,vrLastEyeR;
    int vrCaptureBits;
    bool vrCatch;
    public bool VrReadbackRequested=>vrProbe&&vrNativeProbe&&vrCatch&&vrCaptureBits!=3;
    public void VrCaptureEye(RenderTexture texture,Camera.MonoOrStereoscopicEye which,Vector3 position,bool readback){
        bool left=which==Camera.MonoOrStereoscopicEye.Left,right=which==Camera.MonoOrStereoscopicEye.Right;
        if(!readback){
            if(left){vrEyeL++;vrLastEyeL=position;}else if(right){vrEyeR++;vrLastEyeR=position;}else vrEyeMono++;
            return;
        }
        int bit=left?1:right?2:4;
        if((vrCaptureBits&bit)==0){
            vrCaptureBits|=bit;
            Dump(texture,left?"-L":right?"-R":"-mono");
            Debug.Log($"XR SUBMIT eye={which} size={texture.width}x{texture.height} format={texture.format}");
        }
    }
    void VrReviewPose(){
        VrStandIn();
        vrResetPanel=true;vrCentered=false;
        VrSetOrigin();VrPosition(false);
        vr.a=vr.b=vr.menu=vr.x=vr.y=vr.lClick=vr.rClick=false;
        vr.move=vr.turn=Vector2.zero;
        vrRearm=0;vrFadeIn=0;
        vrMuteGun=vrMuteThrow=false;
    }
    void VrReviewFrame(int w,int h,string suffix,float ipd=0){
        var old=eye.transform.position;var rot=eye.transform.rotation;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var prev=eye.targetTexture;
        try{
            eye.targetTexture=rt;
            eye.transform.position=old+rot*Rt*ipd;
            eye.Render();Dump(rt,suffix);
        }finally{
            eye.targetTexture=prev;eye.transform.SetPositionAndRotation(old,rot);RenderTexture.ReleaseTemporary(rt);
        }
    }
    void VrStill(){
        int w=Screen.width,h=Screen.height;
        VrReviewFrame(w,h,"");
        if(Arg("pair")=="1"){
            VrReviewFrame(w,h,"-L",-.032f);
            VrReviewFrame(w,h,"-R",.032f);
            if(vrPanel)Dump(vrPanel,"-ui");
        }
    }
    // Optional calibration for Unity's test runtime only. Quest uses the
    // manufacturer's own views and field of view, without a software override.
    [System.Runtime.InteropServices.DllImport("mock_runtime",EntryPoint="MockRuntime_SetView")]
    static extern void VrTestSetEye(int type,int eyeIndex,Vector3 position,Quaternion orientation,Vector4 fov);
    void VrCalibrateMock(){
        if(!vrNative||UnityEngine.XR.OpenXR.OpenXRRuntime.name!="Unity Mock Runtime"||Arg("calibrate")!="1")return;
        try{
            for(int i=0;i<2;++i)VrTestSetEye(2,i,V((i*2-1)*.032f,0,0),I,new Vector4(-.82f,.82f,.83f,-.83f));
            Debug.Log("XR TEST mock IPD 64 mm");
        }catch(System.Exception ex){Debug.LogWarning("XR mock calibration skipped "+ex.Message);}
    }
    IEnumerator VrReview(){
        bool ok=true;
        const float delta=1/72f;
        yield return null;
        if(vrNativeProbe){
            int ticks=Clamp(int.Parse(Arg("frames","100")),32,7200);
            bool standin=Arg("input","")=="standin";
            bool enter=Arg("entry")=="play";
            vrHud=Arg("hud","1")!="0";
            int warmup=Min(ticks/2,80);
            var intervals=new float[ticks-warmup-10];
            VrCalibrateMock();
            for(int j=0;j<ticks;j++){
                if(vrNative&&!vrSimulated)vr.Poll();
                if(j==6)Debug.Log($"XR DEVICES head={vr.tracked} right={vr.hasRight} left={vr.hasLeft} headset={vr.head:F3} grip={vr.right:F3}");
                if(standin){
                    vrSimulated=true;VrStandIn();vrSuspended=false;
                    if(j==3)VrRecenter();
                }
                if(j==18&&enter&&mode==Mode.Title)BeginPlay();
                if(j>=warmup&&j<ticks-10)intervals[j-warmup]=Time.unscaledDeltaTime*1000;
                VrAdvance(delta);
                vrCatch=j>=ticks-9;
                yield return null;
            }
            float sep=Vector3.Distance(vrLastEyeL,vrLastEyeR);
            float total=0;foreach(float interval in intervals)total+=interval;
            System.Array.Sort(intervals);int cnt=intervals.Length;
            Debug.Log($"XR FRAME sample={cnt} medianMS={intervals[cnt/2]:F2} p95MS={intervals[(int)(cnt*.95f)]:F2} avgHz={1000*cnt/Max(.001f,total):F1} device={SystemInfo.graphicsDeviceName}");
            ok=vrNative&&vrEyeL>3&&vrEyeR>3&&(vrCaptureBits&3)==3&&sep>.005f&&sep<.12f;
            Debug.Log($"XR NATIVE ok={ok} left={vrEyeL} right={vrEyeR} mono={vrEyeMono} sep={sep:F5} bits={vrCaptureBits}");
        }else{
            VrReviewPose();
            for(int i=0;i<38;i++)VrAdvance(delta);
            bool title=vrCase=="title"||vrCase=="menucheck"||vrCase=="connect";
            if(vrCase=="connect")vrAccepted=false;
            if(!title&&mode==Mode.Title)BeginPlay();
            if(!title){
                VrReviewPose();
                if(!string.IsNullOrEmpty(Arg("preset")))Preset(Arg("preset"));
                vrRearm=vrFadeIn=0;
                for(int i=0;i<4;i++)VrAdvance(delta);
            }
            switch(vrCase){
                case "menucheck":ok=VrMenuChecks();break;
                case "ballistic":ok=VrBallisticChecks();break;
                case "haptics":ok=VrPulseChecks();break;
                case "walls":ok=VrWallChecks();break;
                case "order":ok=VrOrderCheck();break;
                case "chapter":ok=VrChapterCheck();break;
                case "crown":uiVisible=false;CrownShot();break;
                case "roster":Pause(true);VrMenuTick(delta);VrOpen(VrLeaf.Chapters,Chapter.Level-1);vrLeafAge=vrReveal=vrMenuAge=1;break;
                case "crowd":ok=VrCrowdCheck();break;
                case "rank":uiVisible=false;VrOrderShot(int.Parse(Arg("kind","0")));break;
                case "hands":ok=VrHandChecks();break;
                case "weapon":ok=VrWeaponChecks();break;
                case "trauma":ok=VrTraumaChecks();break;
                case "scene":uiVisible=false;VrTraumaScene(int.Parse(Arg("kind","0")));break;
                case "pause":Pause(true);for(int i=0;i<32;i++)VrAdvance(delta);break;
                case "input":ok=VrInputReview();break;
                case "support":vr.left=vr.right-vr.rightRot*Q(-55)*Z(Arsenal.SecondGrip);vr.lGrip=1;VrAdvance(delta);ok=vrSupport;break;
                case "point":vr.rTrigger=1;VrAdvance(delta);break;
                case "blast":vr.lTrigger=1;for(int i=0;i<5;i++)VrAdvance(delta);break;
                case "play":case "title":case "connect":break;
                default:Debug.LogError("Unknown VR review "+vrCase);ok=false;break;
            }
            VrUpdatePanel(delta);VrStill();
        }
        Debug.Log($"XR REVIEW case={vrCase} ok={ok} sim={sim} mode={mode} grip={Vector3.Distance(knight.RH,vrRight):F5} shots={shots} throws={throws} back={recalls} blade={blade} kills={kills} lr={vrEyeL}/{vrEyeR} mono={vrEyeMono}");
        if(ok)Debug.Log("PROBE OK");
        Application.Quit(ok?0:4);
    }
    bool VrInputReview(){
        bool ok=true;
        void Require(string part,bool condition){Debug.Log($"XR INPUT {part} {condition}");ok&=condition;}
        const float dt=1/72f;
        void Go(int n=1){for(int i=0;i<n;++i)VrAdvance(dt);}
        Go(15);
        float startYaw=VrHeading(vrHeadRot);
        vr.turn=Vector2.right;Go(4);
        Require("snap",Abs(DeltaAngle(startYaw,VrHeading(vrHeadRot))-vrTurnStep)<3);
        vr.turn=Vector2.zero;Go();
        vr.turn=Vector2.left;Go();vr.turn=Vector2.zero;Go();
        float y=vrHead.y;vr.head+=Y(-.31f);Go();
        Require("crouch",Abs(vrHead.y-y+.31f)<.002f);
        vr.head+=Y(.31f);Go();
        vr.move=Vector2.up;var old=Me;Go(24);vr.move=Vector2.zero;Go(12);
        Require("move",Vector3.Distance(old,Me)>.25f);
        vr.lTrigger=.92f;Go(15);vr.lTrigger=0;Go(38);
        Require("shot",shots==7);
        vr.x=true;Go();vr.x=false;Go(105);
        Require("load",shots==8);
        vr.rTrigger=.94f;Go(16);vr.rTrigger=0;Go(20);
        Require("throw",throws==1&&!hand);
        vr.a=vr.holdA=true;Go();vr.a=false;Go(39);vr.holdA=false;Go(110);
        Require("return",hand&&recalls>0);
        vr.y=true;Go();vr.y=false;Go(7);Require("time",timeFocus);
        vr.y=true;Go();vr.y=false;Require("time-back",!timeFocus);
        vr.menu=true;Go();vr.menu=false;Go(12);
        Require("pause",mode==Mode.Pause);
        vr.b=true;Go();vr.b=false;Go(12);Require("resume",mode==Mode.Play);
        return ok;
    }
}




