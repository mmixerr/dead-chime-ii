using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chime
{
    // One bounded envelope per physical event. Multiple targets swept in one
    // step share one impact; the two motors are mixed independently.
    enum TouchBand { Swing, Edge, SteelTail, Gun, Breech, Body, BodyTail, Count }
    struct TouchTap
    {
        public float left,right,age,span;
        public bool fresh;
    }
    readonly TouchTap[] touchTaps=new TouchTap[(int)TouchBand.Count];
    int touchShotStep=-1,touchFrame=-1;
    Vector3 touchMuzzle,touchAxis;
    bool touchPending;

    void TouchQueue(TouchBand band,float left,float right,float seconds,float delay=0){
        if(!vr.hasLeft)left=0;
        if(!vr.hasRight)right=0;
        if(left<=0&&right<=0)return;
        ref var tap=ref touchTaps[(int)band];
        if(tap.fresh){
            // Preserve the strongest simultaneous contact, regardless of victim order.
            tap.left=Max(left,tap.left);
            tap.right=Max(right,tap.right);
            tap.span=Max(seconds,tap.span);
            tap.age=Max(-delay,tap.age);
        }else{
            tap=new TouchTap{left=left,right=right,age=-delay,span=seconds,fresh=true};
        }
        touchPending=true;
    }

    void TouchSteel(TouchBand band,float amplitude,float seconds,float delay=0){
        if(!vr.hasRight)return;
        TouchQueue(band,vrSupport?amplitude*.76f:0,amplitude,seconds,delay);
    }

    void TouchSilence(){
        if(touchPending){
            System.Array.Clear(touchTaps,0,touchTaps.Length);
            vr.Stop();
            touchPending=false;
        }
        touchShotStep=-1;
    }

    bool TouchReady(){
        // Some loops skip simulation entirely during focus changes or inspection.
        // Never replay an interrupted tail when returning to the headset.
        int frame=Time.frameCount;
        if(touchFrame>=0&&frame-touchFrame>1)TouchSilence();
        if(frame!=touchFrame)touchShotStep=-1;
        touchFrame=frame;
        if(VrActive&&vr.tracked&&(vr.hasLeft||vr.hasRight)&&!crossing&&!inspecting&&
           (mode==Mode.Play||Outcome))return true;
        TouchSilence();
        return false;
    }

    bool TouchShotContact(Sound cue,Vector3 p,Vector3 direction){
        if(touchShotStep!=sim)return false;
        // VrShot can retract the pellet origin all the way to the breech
        // while leaving the flash at the muzzle. Deal forwards the actual
        // pellet point and direction, including for a point-blank hit.
        if(cue==Sound.Slice||cue==Sound.Crack){
            for(int i=0;i<volley.Count;i++){
                var hit=volley[i];
                if(hit.point==p&&hit.direction==direction)return true;
            }
            // VrMelee runs after Shoot, even during Blast. A separate sword
            // strike in the same cone still belongs to the right hand.
            if(act==Act.Blast||direction.sqrMagnitude<.001f)return false;
        }
        // Surface sounds have a normal instead of a pellet direction and
        // no victim in the volley. Include the barrel in the fallback cone.
        if(touchAxis.sqrMagnitude<.5f)return true;
        var delta=p-touchMuzzle;
        float depth=Vector3.Dot(delta,touchAxis);
        float barrel=Max(0,Vector3.Dot(touchMuzzle-vrLeft,touchAxis));
        float spread=.22f+.2f*Max(0,depth+barrel);
        return depth>=-barrel-.16f&&(delta-touchAxis*depth).sqrMagnitude<=spread*spread;
    }

    void VrCue(Sound cue,Vector3 p,float power,Vector3 direction){
        if(!TouchReady()||mode!=Mode.Play||!(power>0))return;
        float gain=Min(power,1.35f);
        switch(cue){
            case Sound.Fire:
                // Fire precedes every pellet's wall and damage cues in this step.
                touchShotStep=sim;
                touchMuzzle=p;
                touchAxis=direction.normalized;
                TouchQueue(TouchBand.Gun,.94f*gain,0,.076f);
                TouchQueue(TouchBand.Breech,.34f*gain,0,.044f,.054f);
                break;
            case Sound.Reload:
            case Sound.Draw:
                TouchQueue(TouchBand.Breech,(cue==Sound.Draw?.44f:.23f)*gain,0,.038f);
                break;
            case Sound.Bash:{
                // Receive supplies the knockback vector. The hand facing the
                // attacker gets a stronger jolt, even when the head is turned.
                float side=Clamp(Vector3.Dot(direction.normalized,vrHeadRot*Vector3.right),-1,1);
                float force=.79f*gain;
                TouchQueue(TouchBand.Body,force*(1+.18f*side),force*(1-.18f*side),.093f);
                TouchQueue(TouchBand.BodyTail,force*.37f,force*.37f,.051f,.071f);
                break;
            }
            case Sound.Throw:
            case Sound.Recall:
                TouchSteel(TouchBand.Swing,(cue==Sound.Throw?.42f:.23f)*gain,.043f);
                break;
            case Sound.Catch:
                TouchSteel(TouchBand.Edge,.78f*gain,.065f);
                // Leave a distinct second rise even at 72 and 80 Hz, where
                // the old 43 ms tap fell under the decaying grip impulse.
                TouchSteel(TouchBand.SteelTail,.30f*gain,.035f,.052f);
                break;
            case Sound.Cut:
            case Sound.Blade:
                TouchSteel(TouchBand.Swing,.16f*gain,.036f);
                break;
            case Sound.Steel:
            case Sound.Drop:
            case Sound.Slice:
            case Sound.Crack:{
                bool metal=cue==Sound.Steel;
                if(TouchShotContact(cue,p,direction))return;
                // Reject spawning enemies, debris, distant spell cues and free
                // blade impacts. A pull still transmits the release to the grip.
                if(cue==Sound.Drop&&direction.sqrMagnitude<.001f)return;
                if(metal&&beast!=null&&p==beast.Core)return;
                if(!hand&&act!=Act.Punch){
                    if(cue==Sound.Crack&&blade==Blade.Flesh)TouchSteel(TouchBand.Edge,.30f*gain,.043f);
                    return;
                }
                float range=Vector3.Distance(p,vrRight);
                if(range>Arsenal.Tip+.75f&&!finishing)return;
                float leverage=Lerp(.89f,1.08f,Clamp01(range/Arsenal.Tip));
                float amount=cue==Sound.Drop?.38f:metal?.75f:cue==Sound.Crack?.68f:.56f;
                TouchSteel(TouchBand.Edge,amount*gain*leverage,metal?.041f:.067f);
                if(metal)TouchSteel(TouchBand.SteelTail,.37f*gain,.039f,.034f);
                break;
            }
        }
    }

    void VrFeedbackTick(float real){
        // Finish a hit that switched Play to Won/Lost in the same step, but
        // never start a fresh effect in the results screen.
        if(!TouchReady()||!touchPending)return;
        if(!(real>0)||real>.12f){TouchSilence();return;}
        float left=0,right=0;
        bool lost=false,remaining=false;
        for(int i=0;i<touchTaps.Length;i++){
            ref var tap=ref touchTaps[i];
            if(tap.span<=0)continue;
            if(!vr.hasLeft&&tap.left>0){tap.left=0;lost=true;}
            if(!vr.hasRight&&tap.right>0){tap.right=0;lost=true;}
            if(!tap.fresh)tap.age+=real;
            tap.fresh=false;
            if(tap.age>=tap.span||(tap.left<=0&&tap.right<=0)){tap=default;continue;}
            remaining=true;
            if(tap.age<0)continue;
            float t=tap.age/tap.span;
            float envelope=(1-t)*(1-.52f*t);
            left=Max(left,tap.left*envelope);
            right=Max(right,tap.right*envelope);
        }
        if(!remaining){TouchSilence();return;}
        // Stop is bilateral. Resubmit only the still-tracked side afterwards.
        if(lost)vr.Stop();
        float duration=Clamp(1.45f*real,.012f,.032f);
        if(left>.015f)vr.Pulse(false,Min(.96f,left),duration);
        if(right>.015f)vr.Pulse(true,Min(.96f,right),duration);
    }
}
