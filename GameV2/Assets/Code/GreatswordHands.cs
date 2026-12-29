using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    Quaternion AimLocal(Performance h){
        var direction=h.forward.sqrMagnitude>.001f?root.InverseTransformDirection(h.forward):Q(h.pitch)*F;
        return Quaternion.LookRotation(direction,U);
    }

    bool wasShooting,knownGrip,heldLast;
    float lastShotU,receiveClock,freeRange,inwardTime;

    // ReturnStep targets the right palm. Clear the fore-end before that
    // palm becomes the sword socket, including recalls during a reload.
    float ReserveSwordHand(Performance h,float dt){
        if(h.held){
            receiveClock=freeRange=inwardTime=0;
            return 1;
        }
        // The guiding point in BladeFlight is the centre of mass, 904 mm
        // from the grip. Allow a short recall to beat the normal hand-off.
        Vector3 centre=sword.TransformPoint(Z(.904f));
        // A pose stream may contain just the free transform. Use closing
        // speed about the body, not the spinning tip or the recoiling wrist.
        float range=Vector3.Distance(centre,Pos+Y(1.37f));
        inwardTime=range<6.2f&&freeRange-range>Max(.001f,dt*11)? .16f:Max(0,inwardTime-dt);
        freeRange=range;
        if(!h.receiving&&inwardTime<=0){
            receiveClock=0;
            return 0;
        }
        float gap=Vector3.Distance(centre,RH+bladeAngle*Z(.904f));
        float near=Clamp01((4.5f-gap)/3.35f);
        receiveClock=Max(near,Min(1,receiveClock+dt/.146f));
        return Ease(receiveClock);
    }

    void GunPose(ref BodyPose f,Performance h,float u,float clock,float dt){
        float armed=ReserveSwordHand(h,dt);
        bool blast=h.act==Act.Blast,reload=h.act==Act.Reload;
        float draw=(h.act==Act.Rest||h.act==Act.Rush||h.act==Act.Guard)?Clamp01(h.gun)*(1-h.summon):0;
        if(blast||reload)draw=Max(h.gun,S(0,blast?.143f:.178f,u));
        // A quick shot must settle before the firing event at .182. The
        // slower aim and holster paths can use the full shoulder excursion.
        drawClock=MoveTowards(drawClock,draw,dt*(blast?10.2f:draw<drawClock?7.8f:6.4f));
        if(blast||reload||h.act==Act.Rest||h.act==Act.Guard||h.act==Act.Rush)
            draw=Max(drawClock,blast?Clamp01(u/.179f):0);
        float drumTime=.56f*Clamp(8-h.shots,0,8);
        float kick=0;
        if(blast){
            if(!wasShooting||u<lastShotU)shotIndex=Clamp(8-h.shots,0,7);
            // The first impulse of each 560 ms cycle is at phase .26.
            float phase=u<.182f?.26f*u/.182f:.26f+.74f*(u-.182f)/.818f;
            drumTime=(shotIndex+phase)*.56f;
            kick=Bump(.182f,.261f,.656f,u);
            lastShotU=u;
        }
        if(reload){
            // Open, extract, insert in sequence, close over the fresh magazine.
            float phase=u<.691f?1.54f*S(.078f,.691f,u):1.54f+.38f*S(.691f,.926f,u);
            drumTime=4.48f+phase;
        }
        wasShooting=blast;
        if(Abs(shotCycle-drumTime)>.00001f){
            mechanism.Sample("action",Min(6.399f,drumTime));
            shotCycle=drumTime;
        }
        if(draw<=.0001f)return;
        float steady=Clamp01(h.aim);
        f.draw=draw;
        float raise=S(.09f,.89f,draw);
        float load=reload?S(.062f,.212f,u)*S(.969f,.734f,u):0;
        float press=reload?Bump(.538f,.679f,.787f,u):0;
        float close=reload?Bump(.78f,.863f,.957f,u):0;
        Quaternion aim=AimLocal(h);
        Vector3 hand=V(Lerp(-.116f,-.247f,armed),1.411f+.039f*steady,.032f)+aim*Z(Lerp(.373f,.511f,armed));
        hand+=V(-.023f,.081f,-.161f)*kick+Y(.004f*Sin(clock*3.47f)*(1-steady));
        f.firearm=new Joint(hand,aim*Q(-14*kick,-2*kick,-8*kick));
        f.firearm.Toward(V(-.305f+.082f*press,1.257f-.031f*press+.075f*close,.413f-.043f*press),
            Q(-16+14*press-22*close,44-17*press,57-19*press),load);
        f.Shift(V(-.063f*raise,-.054f*raise,-.082f*kick));
        f.Turn((7+.31f*h.pitch)*raise-12*kick-5*load,Lerp(-44,13,armed)*raise+7*kick+12*load,-6*raise-6*kick-5*press);
        f.neck.q=Q((.67f*h.pitch+3)*raise+21*load,7*load,3*load)*f.neck.q;
        var target=new Joint(V(.453f-.024f*steady,1.167f+.127f*steady-.16f*load,.235f),
            Q(-67-16*steady+45*load,119+19*steady+4*load,22));
        if(armed<1){
            // With the blade away, the right hand steadies the barrel and helps seat the rounds.
            f.assist=raise*(1-load)*S(.32f,0,armed);
            var assist=f.firearm.p+f.firearm.q*VL(V(.014f,.038f,.257f),V(.055f,.056f,.008f),load);
            target.Toward(assist,f.firearm.q*Q(-9,-5,-109+47*load),1-armed);
        }
        f.blade.Toward(target.p,target.q,raise);
        f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,44*armed),raise);
    }

    // Orthogonal projection onto the intersection of the two wrist reach balls.
    // In the edge case the nearest point lies on their common circle. Moving the
    // entire binding once avoids separating the hands even near full extension.
    static Vector3 ReachBalls(Vector3 point,Vector3 r,Vector3 l,float radius){
        float rr=radius*radius;
        if((point-r).sqrMagnitude<=rr&&(point-l).sqrMagnitude<=rr)return point;
        Vector3 a=r+Vector3.ClampMagnitude(point-r,radius);
        if((a-l).sqrMagnitude<=rr)return a;
        Vector3 b=l+Vector3.ClampMagnitude(point-l,radius);
        if((b-r).sqrMagnitude<=rr)return b;
        Vector3 mid=(r+l)*.5f,axis=l-r;
        float circle=Sqrt(Max(0,rr-.25f*axis.sqrMagnitude));
        return mid+Vector3.ProjectOnPlane(point-mid,axis).normalized*circle;
    }

    // At full flexion the wrist cannot pass through its own shoulder. When
    // close to both centres move perpendicular to the shared centreline.
    const float Inner=.052f;
    static Vector3 DoubleGrip(Vector3 point,Vector3 r,Vector3 l,float radius){
        Vector3 p=ReachBalls(point,r,l,radius);
        bool nearR=(p-r).sqrMagnitude<Inner*Inner;
        if(!nearR&&(p-l).sqrMagnitude>=Inner*Inner)return p;
        Vector3 origin=nearR?r:l,axis=(nearR?l:r)-origin;
        if(axis.sqrMagnitude>Sqr(radius-Inner))return origin+axis.normalized*Inner;
        Vector3 dir=Vector3.ProjectOnPlane(p-origin,axis);
        if(dir.sqrMagnitude<.0000001f)dir=Vector3.ProjectOnPlane(Abs(axis.normalized.z)<.88f?F:Rt,axis);
        return origin+dir.normalized*Inner;
    }

    static Vector3 SingleGrip(Vector3 p,Vector3 center,float radius,Vector3 fallback){
        Vector3 d=p-center;
        if(d.sqrMagnitude<Inner*Inner)return center+Inner*(d.sqrMagnitude<.0000001f?fallback:d.normalized);
        return center+Vector3.ClampMagnitude(d,radius);
    }

    static Vector3 Hinge(Vector3 origin,Vector3 end,Vector3 pole,float a,float b){
        Vector3 axis=end-origin;
        float distance=Clamp(axis.magnitude,Abs(a-b)+.0001f,a+b-.0001f);
        axis=axis.sqrMagnitude<.0000001f?Vector3.down:axis.normalized;
        Vector3 side=Vector3.ProjectOnPlane(pole,axis);
        if(side.sqrMagnitude<.00001f)side=Vector3.ProjectOnPlane(Abs(axis.z)<.88f?F:Rt,axis);
        float d=(a*a+distance*distance-b*b)/(2*distance);
        return origin+axis*d+side.normalized*Sqrt(Max(0,a*a-d*d));
    }

    readonly Vector3[] elbowRef=new Vector3[2],lastReach=new Vector3[2];
    float bendTravel;
    void SetArm(int i,Vector3 grip,Quaternion rotation){
        var limb=arms[i];
        Vector3 start=limb.upper.position;
        Vector3 wrist=grip-rotation*gripInset;
        float sign=i==0?-1:1;
        Vector3 pole=waist.TransformDirection(V(.91f*sign,-.69f-.16f*current.power,-.61f));
        Vector3 elbow=Hinge(start,wrist,pole,limb.a,limb.b);
        // As the wrist passes the pole, the legal elbow circle is unchanged
        // but the pole projection can reverse in a frame. Limit only the
        // swivel on that circle; neither segment nor the grip is displaced.
        if(bendTravel<180){
            Vector3 axis=(wrist-start).normalized;
            // Transport the old swivel to the new shoulder-to-wrist axis.
            // Projecting the entire humerus would reverse its bend on a draw.
            Vector3 old=chest.TransformDirection(lastReach[i]);
            Vector3 reference=Quaternion.FromToRotation(old,axis)*chest.TransformDirection(elbowRef[i]);
            reference=Vector3.ProjectOnPlane(reference,axis);
            Vector3 basePoint=start+axis*Vector3.Dot(elbow-start,axis);
            Vector3 wanted=elbow-basePoint;
            if(reference.sqrMagnitude>.00001f&&wanted.sqrMagnitude>.00001f){
                float delta=Vector3.SignedAngle(reference,wanted,axis);
                if(Abs(delta)>bendTravel)
                    elbow=basePoint+Quaternion.AngleAxis(Sign(delta)*bendTravel,axis)*reference.normalized*wanted.magnitude;
            }
        }
        Vector3 humerus=chest.InverseTransformDirection(elbow-start).normalized;
        Quaternion upper=Quaternion.FromToRotation(Vector3.down,humerus);
        limb.upper.localRotation=upper;
        Vector3 forearm=limb.upper.InverseTransformDirection(wrist-elbow).normalized;
        Quaternion bend=Quaternion.FromToRotation(Vector3.down,forearm);
        Quaternion half=Quaternion.Slerp(I,bend,.49f);
        elbows[i].localRotation=half;
        Quaternion lower=Quaternion.Inverse(half)*bend;
        // Transport part of the wrist's pronation into the forearm. The elbow
        // cup remains midway between the two plates, as in the master clip.
        Quaternion hand=Quaternion.Inverse(elbows[i].rotation*lower)*rotation;
        float swivel=.74f*Sin(2*Atan2(hand.y,hand.w));
        limb.lower.localRotation=lower*Q(0,swivel*Rad2Deg);
        limb.tip.rotation=rotation;
        Vector3 cap=pauldronHome[i]+V(0,.004f+.046f*Max(0,1+humerus.y),.016f*humerus.z);
        Put(pauldrons[i],cap,Quaternion.Slerp(I,upper,.51f+.13f*Max(0,-humerus.z)));
        limb.bend=elbows[i].position;
        limb.end=limb.tip.TransformPoint(gripInset);
    }

    Quaternion AboveGround(Vector3 handle,Quaternion orientation){
        float limit=Clamp((Pos.y+.041f-handle.y)/Arsenal.Tip,-.999f,.999f);
        Vector3 axis=orientation*F;
        if(axis.y>=limit)return orientation;
        Vector3 side=XZ(axis);
        if(side.sqrMagnitude<.00001f)side=Front;
        Vector3 corrected=side.normalized*Sqrt(1-limit*limit)+Y(limit);
        return Quaternion.FromToRotation(axis,corrected)*orientation;
    }

    void AimExecution(float u,ref Vector3 handle,ref Quaternion orientation){
        // This runs after Plant: any correction of the shared waist has
        // already moved both sockets. Register the cutting plane against
        // that final skeleton, without rotating a planted hand afterwards.
        float lockOn=S(.534f,.632f,u)*S(.821f,.748f,u);
        if(lockOn<=0)return;
        float approach=Clamp01((.638f-u)/.089f);
        float press=S(.657f,.73f,u),follow=S(.73f,.802f,u);
        Vector3 up=U*.8660254f+Right*.5f;
        Vector3 target=executionMark+up*(.978f*approach-.60f*press-.185f*follow);
        Vector3 original=handle;
        Quaternion freeTurn=orientation;
        // The sword has a common grip. Each iteration reprojects that grip
        // into both reach balls and clears the pommel, then realigns the
        // long axis through the mask. Only the final pose reaches SetArm.
        for(int it=0;it<6;it++){
            Vector3 line=target-handle;
            if(Vector3.Dot(line,Front)<.18f)return;
            Quaternion aim=Quaternion.LookRotation(line,up);
            orientation=AboveGround(handle,Quaternion.Slerp(freeTurn,aim,lockOn));
            Vector3 r=Shoulder(1)+orientation*(current.twistR*gripInset);
            Vector3 l=Shoulder(-1)+orientation*(current.twistL*gripInset+Z(Arsenal.SecondGrip));
            Vector3 candidate=DoubleGrip(original,r,l,.588f);
            Vector3 solved=ClearArmour(candidate,orientation,r,l,0,.588f);
            if((solved-handle).sqrMagnitude<.000000001f){handle=solved;break;}
            handle=solved;
        }
    }

    void PlaceArms(Performance h){
        Vector3 handle=motion.TransformPoint(current.blade.p);
        Quaternion orientation=motion.rotation*current.blade.q;
        if(h.act==Act.Finisher&&h.held)AimExecution(h.u,ref handle,ref orientation);
        bool planted=h.held&&h.act!=Act.Throw;
        if(planted)orientation=AboveGround(handle,orientation);
        ResolveGrip(handle,orientation,h.held);
        // The reach projection can lower the hilt by several centimetres.
        // Correct at the solved wrist, never move the blade off the hands.
        if(planted&&RH.y+Arsenal.Tip*(orientation*F).y<Pos.y+.004f)
            ResolveGrip(RH,AboveGround(RH,orientation),true);
    }

    Vector3 resistance,pendingResistance;
    float contactJolt,priorDeflection;
    void BraceAgainstSteel(ref BodyPose f,Performance h,float dt){
        // A constrained weapon puts the load into the shoulders. Feed back
        // only translation and body reaction, never the solver's blade turn
        // a second time. Release the posture as pressure on the wall eases.
        // The finisher refits to a moving mask. That adjustment is aim, not recoil.
        if(!h.held||h.act==Act.Roll||h.act==Act.Dash||h.act==Act.Throw||h.act==Act.Finisher||
            h.act==Act.Death||h.act==Act.Rage||f.draw>.26f){
            pendingResistance=resistance=O;
            contactJolt=priorDeflection=0;
            return;
        }
        float pressure=pendingResistance.magnitude;
        contactJolt=Max(contactJolt*Exp(-14*dt),Clamp01(1.48f*(pressure-priorDeflection)));
        priorDeflection=pressure;
        resistance=VL(resistance,pendingResistance,Dmp(pressure>0?24:13,dt));
        pendingResistance=O;
        float weight=resistance.magnitude;
        if(weight+contactJolt<.001f)return;
        float recoil=.056f*weight+.039f*contactJolt;
        f.Shift(V(.034f*resistance.x,-.032f*weight,-.55f*recoil));
        f.Turn(-5*weight-6*contactJolt,10*resistance.x,5*resistance.y-4*resistance.x);
        f.blade.p+=.024f*resistance-Z(recoil);
        f.lag+=.17f*resistance.x;
    }

    // Called after the environmental contact solver turns the live sword.
    public void ConformBlade(){
        if(!posed||Quaternion.Angle(bladeAngle,sword.rotation)<.001f)return;
        Vector3 change=root.InverseTransformDirection(sword.forward-bladeAngle*F);
        pendingResistance=Vector3.ClampMagnitude(change*1.14f,1)*S(.012f,.081f,change.magnitude);
        ResolveGrip(sword.position,sword.rotation,true,false);
    }

    void ResolveGrip(Vector3 handle,Quaternion orientation,bool held,bool clearBody=true){
        Quaternion right=orientation*current.twistR,left=orientation*current.twistL;
        float draw=current.draw;
        float reachGun=S(.034f,.444f,draw),raiseGun=S(.41f,.997f,draw);
        float away=Max(current.off,reachGun);
        Quaternion gunTurn=Quaternion.Slerp(holster.rotation,motion.rotation*current.firearm.q,raiseGun);
        Vector3 gunHand=VL(holster.position,motion.TransformPoint(current.firearm.p),raiseGun);
        gunHand+=motion.TransformDirection(V(-.083f,.102f,.058f))*Sin(PI*raiseGun);
        Quaternion off=Quaternion.Slerp(motion.rotation*current.free.q,gunTurn*Q(-43,0,-18),reachGun);
        Vector3 free=VL(motion.TransformPoint(current.free.p),gunHand,reachGun);
        Vector3 gap=orientation*Z(Arsenal.SecondGrip);
        Vector3 r=Shoulder(1)+right*gripInset,l=Shoulder(-1)+left*gripInset+gap;
        const float reach=.590f;
        Vector3 center=DoubleGrip(handle,r,l,reach);
        handle=SingleGrip(VL(center,r+Vector3.ClampMagnitude(handle-r,reach),away),r,reach,Front);
        if(held&&clearBody)
            handle=ClearArmour(handle,orientation,r,l,away,reach);
        Vector3 support=VL(handle-gap,free,away);
        left=Quaternion.Slerp(left,off,away);
        Vector3 anchor=Shoulder(-1)+left*gripInset;
        if(away>0)support=SingleGrip(support,anchor,reach,Front);
        float brace=held?0:current.assist*S(.68f,.987f,draw);
        if(brace>.0001f){
            // The fore-end moves with the barrel, including its shot impulse.
            // Fit the left grip and the right fore-end to one rigid gun pose.
            Quaternion barrelTurn=gunTurn*Quaternion.Inverse(gun.rotation)*barrel.rotation;
            Quaternion palm=barrelTurn*Q(0,0,-118);
            Vector3 fore=gunTurn*gun.InverseTransformPoint(barrel.TransformPoint(V(0,-.051f,.262f)));
            Vector3 both=DoubleGrip(gunHand,Shoulder(1)+palm*gripInset-fore,anchor,reach);
            support=VL(support,both,brace);
            right=Quaternion.Slerp(right,palm,brace);
            handle=SingleGrip(VL(handle,both+fore,brace),Shoulder(1)+right*gripInset,reach,Front);
        }
        SetArm(1,handle,right);
        SetArm(0,support,left);
        bladeAngle=orientation;
        rightGrip=RH;leftGrip=LH;
        hiltSocket.rotation=orientation;
        if(held)sword.SetPositionAndRotation(RH,orientation);
        gunAngle=gunTurn;
        gun.SetPositionAndRotation(VL(holster.position,LH,S(.41f,.445f,draw)),gunAngle);
    }
}
