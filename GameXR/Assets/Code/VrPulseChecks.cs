using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chime
{
    // Review only. Sample the live band state after the real mixer advances it.
    // VrControls does not provide hardware readback. Never run on a native session.
    bool VrPulseChecks(){
        if(!VrActive||!vrProbe||vrNative||vrNativeProbe||mode!=Mode.Play||crossing||inspecting){
            Debug.Log("XR PULSE ok=False reason=requires-synthetic-play");
            return false;
        }
        const float step=1f/90f;
        var savedTaps=(TouchTap[])touchTaps.Clone();
        var savedMixer=(touchShotStep,touchFrame,touchMuzzle,touchAxis,touchPending);
        var savedPlay=(mode,blade,vrSupport,vr.tracked,vr.hasLeft,vr.hasRight);
        bool ok=true;
        var contact=vrRight+Vector3.forward*Arsenal.Tip;
        void Require(bool good,string label){
            if(!good)Debug.Log("XR PULSE failed="+label);
            ok&=good;
        }
        Vector2 Sample(){
            VrFeedbackTick(step);
            var pair=Vector2.zero;
            foreach(var tap in touchTaps){
                if(tap.span<=0||tap.age<0)continue;
                float t=tap.age/tap.span;
                float level=(1-t)*(1-.52f*t);
                pair.x=Max(pair.x,tap.left*level);
                pair.y=Max(pair.y,tap.right*level);
                Require(!tap.fresh&&t>=0&&t<1,"tap-age");
            }
            return pair;
        }
        void Measure(string name,float left,float right,int expectedEnd,bool echo=false){
            var peak=Vector2.zero;
            float prior=0;
            int rising=0,end=-1;
            for(int i=0;i<16;i++){
                var pair=Sample();
                peak=Vector2.Max(peak,pair);
                float now=Max(pair.x,pair.y);
                if(i==0)Require(Abs(pair.x-left)<.001f&&Abs(pair.y-right)<.001f,name+"-route");
                if(i==1)Require(now>0&&now<prior,name+"-decay");
                if(i>0&&now>prior+.001f)rising++;
                if(!touchPending&&end<0)end=i;
                if(end>=0)Require(now==0&&!touchPending,name+"-residual");
                prior=now;
            }
            Require(end==expectedEnd&&rising==(echo?1:0),name+"-shape");
            Debug.Log(System.FormattableString.Invariant(
                $"XR PULSE sample={name} source=taps hz=90 peakL={peak.x:F4} peakR={peak.y:F4} clearTick={end} rebounds={rising}"));
        }
        try{
            System.Array.Clear(touchTaps,0,touchTaps.Length);
            touchPending=false;touchShotStep=-1;touchFrame=-1;
            vr.tracked=vr.hasLeft=vr.hasRight=true;
            blade=Blade.Hand;vrSupport=false;
            VrCue(Sound.Slice,contact,1,Vector3.forward);
            Measure("cut",0,.6048f,7);
            VrCue(Sound.Fire,vrRight,1,Vector3.forward);
            VrCue(Sound.Slice,contact,1,Vector3.forward);
            Measure("shot",.94f,0,9,true);
            vrSupport=true;
            VrCue(Sound.Slice,contact,1,Vector3.forward);
            Measure("support",.459648f,.6048f,7);
            vrSupport=false;
            VrCue(Sound.Bash,vrRight,1,vrHeadRot*Vector3.right);
            Measure("hurt",.9322f,.6478f,11,true);

            VrCue(Sound.Fire,vrRight,1,Vector3.forward);
            float before=Sample().x;
            mode=Mode.Pause;
            var paused=Sample();
            VrCue(Sound.Slice,contact,1,Vector3.forward);
            bool muted=!touchPending&&paused==Vector2.zero&&Sample()==Vector2.zero;
            mode=Mode.Play;
            float residual=0;
            for(int i=0;i<12;i++)residual=Max(residual,Sample().sqrMagnitude);
            Require(before>.9f&&muted&&residual==0&&!touchPending,"pause");
            VrCue(Sound.Catch,vrRight,1,Vector3.zero);
            float catchPeak=Sample().y;
            vr.tracked=false;
            bool lost=Sample()==Vector2.zero&&!touchPending;
            vr.tracked=true;
            Require(catchPeak>.7f&&lost&&Sample()==Vector2.zero,"tracking");
            Debug.Log(System.FormattableString.Invariant(
                $"XR PULSE ok={ok} synthetic=True hardwareMeasured=False pauseBefore={before:F3} pauseMuted={muted} resumeEnergy={residual:F5} trackingMuted={lost}"));
            return ok;
        }finally{
            savedTaps.CopyTo(touchTaps,0);
            (touchShotStep,touchFrame,touchMuzzle,touchAxis,touchPending)=savedMixer;
            (mode,blade,vrSupport,vr.tracked,vr.hasLeft,vr.hasRight)=savedPlay;
        }
    }
}
