using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    Vector3 vrCenter,vrBodyOffset;
    Quaternion vrBasis=I;
    float vrStand,vrYaw,vrTurnEase,vrSlowTurn,vrRearm;
    bool vrTurnLatch,vrSprint,vrThrowHeld,vrGunDown,vrMuteThrow,vrMuteGun;
    bool vrDidFinish;
    int vrClearTicks;
    static float VrHeading(Quaternion q){
        var d=XZ(q*F);
        if(d.sqrMagnitude<.0001f)d=XZ(q*Rt);
        return Az(d);
    }
    void VrSetOrigin(){
        if(!vr.tracked)return;
        float look=knight==null?0:Az(Boss-Me);
        vrCenter=vr.head;
        // A seated LOCAL origin can be at zero, a STAGE origin starts at
        // physical eye height. Align once, then preserve every change in height.
        vrStand=vr.head.y>=1.42f&&vr.head.y<=2.12f?vr.head.y:1.695f;
        vrYaw=look-VrHeading(vr.headRot);
        vrBasis=Q(0,vrYaw);
        vrBodyOffset=O;
        vrCentered=true;
        vrCutReady=false;vrTurnLatch=false;
        vrRearm=.12f;
        vrResetPanel=true;
    }
    void VrRecenter(){
        if(vrNative&&!vrSimulated)vr.Recenter();
        vrCentered=false;VrSetOrigin();
        vrFadeIn=.18f;
        VrCancelArmed();
    }
    void VrPosition(bool follow){
        if(!vrCentered&&vr.tracked)VrSetOrigin();
        Vector3 relative=vr.head-vrCenter;
        var extra=vrBasis*XZ(relative);
        if(follow&&mode==Mode.Play&&vr.tracked&&!finishing&&!rolling){
            Vector3 leftOver=extra-vrBodyOffset;
            // Small head movements are leaning, not footsteps. Transfer larger
            // room-scale motion to the actor without translating the eyes twice.
            if(leftOver.sqrMagnitude>.16f*.16f){
                Vector3 shift=leftOver-Vector3.ClampMagnitude(leftOver,.16f);
                Vector3 old=Me;
                Vector3 next=limit(old+shift,.423f);
                if(Boss.y<1.6f)next=Nave.Avoid(next,Boss,1.14f);
                if((next-old).sqrMagnitude<=(shift.sqrMagnitude+.001f)&&!SeatBlocked(next)){
                    knight.root.position=next;
                    vrBodyOffset+=next-old;
                }
            }
        }
        vrHead=Me+extra-vrBodyOffset+Y(Clamp(vrStand+relative.y,.24f,2.52f));
        vrHeadRot=vrBasis*vr.headRot;
        if(mode==Mode.Title)vrHead+=Q(0,Az(Boss-Me))*V(1.37f,0,-3.18f);
        vrRight=vrHead+vrBasis*(vr.right-vr.head);
        vrLeft=vrHead+vrBasis*(vr.left-vr.head);
        vrRightRot=vrBasis*vr.rightRot;
        vrLeftRot=vrBasis*vr.leftRot;
        vrRightAim=vrBasis*vr.rightAim;
        vrLeftAim=vrBasis*vr.leftAim;
        if(!vr.hasRight){vrRight=Me+Q(0,VrHeading(vrHeadRot))*V(.38f,.97f,.15f);vrRightRot=Q(58,VrHeading(vrHeadRot)+18,24);vrRightAim=vrRightRot;}
        if(!vr.hasLeft){vrLeft=Me+Q(0,VrHeading(vrHeadRot))*V(-.355f,.96f,.15f);vrLeftRot=vrLeftAim=Q(51,VrHeading(vrHeadRot)-9,-17);}
        eye.transform.SetPositionAndRotation(vrHead,vrHeadRot);
    }
    void VrTurn(float dt){
        vr.justTurned=false;
        if(!vr.hasRight||mode!=Mode.Play||finishing)return;
        float x=vr.turn.x;
        float angle=0;
        if(vrSmoothTurn){
            float target=Sign(x)*InverseLerp(.16f,1,Abs(x))*101;
            vrTurnEase=Lerp(vrTurnEase,target,1-Exp(-23*dt));
            angle=vrTurnEase*dt;
        }else{
            if(Abs(x)<.31f)vrTurnLatch=false;
            if(Abs(x)>.69f&&!vrTurnLatch){
                vrTurnLatch=true;vr.justTurned=true;angle=Sign(x)*vrTurnStep;
            }
        }
        if(Abs(angle)<.00001f)return;
        var previous=vrBasis;
        vrYaw=Repeat(vrYaw+angle+180,360)-180;vrBasis=Q(0,vrYaw);
        var headDelta=XZ(vr.head-vrCenter);
        vrBodyOffset+=vrBasis*headDelta-previous*headDelta;
    }
    void VrFacing(Command k){
        azimuth=VrHeading(vrHeadRot);locked=false;
        screenRot=vrHeadRot;
        aimForward=(vr.hasRight?vrRightAim:vrHeadRot)*F;
        aimSpot=vrRight+aimForward*22;
        h.forward=aimForward;
        h.aim=k.aim?1:0;
        h.pitch=-Asin(Clamp(aimForward.y,-1,1))*Rad2Deg;
        tiltCam=-Asin(Clamp((vrHeadRot*F).y,-1,1))*Rad2Deg;
    }
    void VrArms(float dt){
        if(mode==Mode.Title||act==Act.Finisher)return;
        h.held=hand;
        knight.VrPose(h,vrHead,vrHeadRot,vrRight,vrRightRot,vrLeft,vrLeftRot,vrLeftAim,vrSupport,dt);
    }
    void VrCancelArmed(){
        vrThrowHeld=vrGunDown=vrSupport=vrSprint=false;
        vrMuteGun=vrMuteThrow=true;vrCutReady=vrCutMoving=false;
        vrTurnEase=0;vrRearm=.13f;
        shotBuffer=throwBuffer=attackBuffer=dodgeBuffer=0;
    }
    Command VrCommand(float real){
        Command k=default;
        if(mode!=Mode.Play||!vr.tracked||vrSuspended||finishing||hp<=0||won){
            VrCancelArmed();return k;
        }
        if(vr.lClick)vrSprint=!vrSprint;
        if(vr.move.sqrMagnitude<.025f)vrSprint=false;
        if(vr.y)SetTimeFocus(!timeFocus);
        if(vr.hasLeft&&vr.lTrigger<.28f)vrMuteGun=false;
        if(vr.hasRight&&vr.rTrigger<.28f)vrMuteThrow=false;
        if(!vr.hasLeft)vrMuteGun=true;
        if(!vr.hasRight)vrMuteThrow=true;
        if(vrHeadBlocked||vr.justTurned||vrRearm>0){
            vrThrowHeld=false;vrGunDown=false;
            if(vr.rTrigger>.28f)vrMuteThrow=true;
            if(vr.lTrigger>.28f)vrMuteGun=true;
        }
        var supportPoint=vrRight-vrRightRot*Q(-55)*Z(Arsenal.SecondGrip);
        vrSupport=hand&&vr.hasLeft&&vr.hasRight&&vr.lGrip>(vrSupport?.34f:.57f)&&
            Vector3.Distance(vrLeft,supportPoint)<(vrSupport?.37f:.224f);
        if(vrSupport&&vr.lTrigger>.3f)vrMuteGun=true;
        bool playFire=!vrHeadBlocked&&vrRearm<=0&&!vr.justTurned;
        if(!hand||!vr.hasRight||!playFire||vrMuteThrow)vrThrowHeld=false;
        if(hand&&vr.hasRight&&playFire&&!vrMuteThrow){
            if(vr.rTrigger>.62f)vrThrowHeld=true;
            if(vrThrowHeld&&vr.rTrigger<.28f){
                vrThrowHeld=false;k.attack=true;
            }
        }
        k.aim=vrThrowHeld||k.attack;
        bool gun=playFire&&vr.hasLeft&&!vrSupport&&!vrMuteGun&&vr.lTrigger>(vrGunDown?.29f:.56f);
        k.shot=gun&&!vrGunDown;vrGunDown=gun;
        if(vr.hasRight&&vr.a){
            if(hand)k.perform=true;
            else k.call=true;
        }
        k.pull=vr.hasRight&&vr.holdA;
        k.move=vr.hasLeft?Vector2.ClampMagnitude(vr.move,1):Vector2.zero;
        k.block=vr.hasRight&&vr.rGrip>.53f&&hand&&!k.aim;
        k.dodge=vr.hasRight&&vr.b;k.rush=vrSprint;
        k.reload=vr.hasLeft&&vr.x&&!vrSupport;
        k.fury=vr.hasRight&&vr.rClick;
        return k;
    }
    void VrAfterAction(float real){
        VrPosition(false);
        if(act==Act.Finisher||vrDidFinish)VrExecutionPose(real);
        vrDidFinish=act==Act.Finisher;
        VrMelee(real,!vrHeadBlocked&&!vrThrowHeld&&!vrSuspended&&!vrLost&&vrRearm<=0);
    }
    void VrAdvance(float dt){
        vrReal=dt;vrSeconds+=dt;clock+=dt;
        vrFadeIn=Max(0,vrFadeIn-dt);vrRearm=Max(0,vrRearm-dt);
        if(!vrCentered&&vr.tracked)VrSetOrigin();
        if(vrSuspended||vrLost){VrCancelArmed();VrPosition(false);VrUpdatePanel(dt);return;}
        if(vr.menu&&mode==Mode.Play&&!finishing){
            VrSuspend();vr.menu=false;
        }
        if(vrNative&&mode==Mode.Play&&!vr.hasRight&&!vr.hasLeft){
            vrMenuHold+=dt;
            if(vrMenuHold>.45f)VrSuspend();
        }else vrMenuHold=0;
        bool playing=mode==Mode.Play;
        if(!playing&&vrAccepted)VrMenuTick(dt);
        if(changing)return;
        if(!playing&&mode==Mode.Play)VrCancelArmed();
        if(mode==Mode.Play&&!vrCanMove){
            knight.VrConceal();
            vrCanMove=true;
        }
        VrTurn(dt);
        VrPosition(playing);
        VrComfortTick(dt);
        SoundTick(dt);
        if(mode==Mode.Title){
            Fresco.Tick(dt);room.Lights();knight.Animate(h,dt);
            beast.Animate(m,dt);ActorLight();RefreshZones();
            MatterTick(dt);SpecialTick(dt);
            VrPosition(false);
        }else if(mode==Mode.Play||Outcome){
            var k=playing?VrCommand(dt):default;
            DoTick(k,dt);
            VrPosition(false);
            if(act!=Act.Finisher&&mode!=Mode.Lost)VrArms(0);
        }else if(mode==Mode.Pause&&act!=Act.Finisher)VrArms(dt);
        VrFeedbackTick(dt);
        VrUpdateAim();VrUpdatePanel(dt);
    }
}

