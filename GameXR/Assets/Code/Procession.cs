using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    // One entry per trajectory. The flooded-floor response is an independent landing
    // phase, so it remains visible on every type of killing blow.
    public enum Ending {
        KneelingHeadless, ChinLift, FaceFirst, Whiplash,
        BrokenGuard, Cradle, Cartwheel,
        LowSweep, Kneecaps, Split, LastReach,
        Skewer, Backblast, Fold, Hook, Pyre, Hammer, Broadside
    }
    public Ending ending {get;private set;}
    public float landAt {get;private set;}
    public bool wet;
    public bool firstContact,secondContact;
    public float SettleAt=>landAt+Max(.59f,.42f*landAt)+(wet?.83f:0);
    public float SinkAt=>landAt+(wet?2.36f:3.85f);
    public float RetireAt=>SinkAt+(wet?1.26f:1.04f);
    Vector3 heading;
    float handed;

    static Ending Select(Part part,Damage cause,Vector3 d,bool down,bool missing){
        if(down)return Ending.LastReach;
        if(cause==Damage.Flare)return Ending.Pyre;
        if(part==Part.Head){
            if(cause==Damage.Heavy||cause==Damage.Tear)return Ending.KneelingHeadless;
            if(d.z>.47f)return Ending.FaceFirst;
            if(cause==Damage.Pellets||d.y>.39f)return Ending.ChinLift;
            return Ending.Whiplash;
        }
        if(part==Part.Arm){
            if(cause==Damage.Heavy||cause==Damage.Return||Abs(d.x)>.74f)return Ending.Cartwheel;
            return missing?Ending.Cradle:Ending.BrokenGuard;
        }
        if(part==Part.Leg){
            if(cause==Damage.Thrown||cause==Damage.Pellets&&Abs(d.z)>.66f)return Ending.Split;
            if(Abs(d.x)>.43f||cause==Damage.Swing||cause==Damage.Return)return Ending.LowSweep;
            return Ending.Kneecaps;
        }
        if(cause==Damage.Thrown)return Ending.Skewer;
        if(cause==Damage.Pellets)return Ending.Backblast;
        if(cause==Damage.Tear||cause==Damage.Return)return Ending.Hook;
        if(cause==Damage.Heavy||d.y<-.62f)return Ending.Hammer;
        if(cause==Damage.Fist||Abs(d.x)<.47f)return Ending.Fold;
        return Ending.Broadside;
    }
    public void Die(Part part,Damage cause,Vector3 direction,int sign,bool wasCrawling){
        if(!live)return;
        Transition(wasCrawling?.078f:.12f);
        live=false;attack=-1;fall=fade=0;damaged=firstContact=secondContact=false;
        impact=root.InverseTransformDirection(direction.normalized);
        localized&=weapon==cause&&cause!=Damage.Flare;
        weapon=cause;
        handed=sign!=0?sign:Abs(impact.x)>.04f?Sign(impact.x):side;
        ending=Select(part,cause,impact,wasCrawling,Abs(lost)==1);
        if(localized&&!wasCrawling){
            if(area==HitArea.Ankle)ending=cause==Damage.Pellets?Ending.Split:Ending.LowSweep;
            else if(area==HitArea.Knee)ending=Ending.Kneecaps;
            else if(part==Part.Torso&&rear&&(cause==Damage.Swing||cause==Damage.Fist))ending=Ending.FaceFirst;
        }
        for(int i=0;i<2;i++)planted[i]=legs[i].end;
        heading=XZ(impact);
        if(heading.sqrMagnitude<.028f)heading=V(.25f*handed,0,-1);
        heading.Normalize();
        if(localized&&part==Part.Torso){
            heading+=X(.31f*flank);
            if(rear)heading.z=Max(.31f,heading.z);
            heading.Normalize();
        }
        switch(ending){
            case Ending.KneelingHeadless: landAt=1.48f;heading=VL(heading,F,.72f);break;
            case Ending.ChinLift: landAt=.79f;heading=VL(heading,-F,.51f);break;
            case Ending.FaceFirst: landAt=.84f;heading=VL(heading,F,.57f);break;
            case Ending.Whiplash: landAt=.98f;heading+=X(.41f*handed);break;
            case Ending.BrokenGuard: landAt=1.17f;heading+=X(.84f*handed);break;
            case Ending.Cradle: landAt=1.33f;heading+=X(.73f*handed);break;
            case Ending.Cartwheel: landAt=.91f;heading+=X(.58f*handed);break;
            case Ending.LowSweep: landAt=1.53f;break;
            case Ending.Kneecaps: landAt=1.28f;heading=VL(heading,F,.75f);break;
            case Ending.Split: landAt=.94f;heading=VL(heading,-F,.74f);break;
            case Ending.LastReach: landAt=.54f;heading=V(handed*.35f,0,1);break;
            case Ending.Skewer: landAt=1.19f;break;
            case Ending.Backblast: landAt=.81f;break;
            case Ending.Fold: landAt=1.31f;heading=VL(heading,F,.79f);break;
            case Ending.Hook: landAt=.99f;break;
            case Ending.Pyre: landAt=1.57f;break;
            case Ending.Hammer: landAt=.71f;heading=VL(heading,F,.64f);break;
            default: landAt=1.03f;break;
        }
        if(heading.sqrMagnitude<.001f)heading=F;
        heading.Normalize();
        if(ground!=null){
            var landing=Nave.ClampArena(Pos+knock*.16f,.56f);
            var axis=WalkerFloor.Landing(landing,root.TransformDirection(heading),handed);
            heading=root.InverseTransformDirection(axis);
        }
        wet=Nave.Water(Pos);
    }

    struct Landing {
        public float drop,angle,twist,roll,shift,air,spread,trail,fold,kick,open,reach,tuck,rear,head;
        public float brace,hold,turn,high;
    }
    static float Accelerate(float from,float to,float t){
        float k=Clamp01((t-from)/(to-from));
        return k*k;
    }
    Landing Trajectory(float t){
        float rush=Bump(0,.19f,.58f,t),give=Bump(.14f,.52f,1,t);
        float end=S(.6f,1,t),falling=Accelerate(.19f,1,t);
        var p=new Landing{drop=falling,angle=88*falling,spread=.23f,trail=.87f,open=.39f,
            reach=.19f,turn=11,head=16*rush,twist=handed*18*rush};
        switch(ending){
            case Ending.KneelingHeadless:
                // Knees hit first. Hands close at the collar before the torso gives way.
                p.drop=.61f*S(.14f,.49f,t)+.39f*Accelerate(.66f,1,t);
                p.angle=12*rush+21*S(.23f,.58f,t)+67*Accelerate(.67f,1,t);
                p.hold=Bump(.04f,.36f,.91f,t);p.fold=.51f;p.trail=.51f;
                p.open=.23f;p.reach=.31f;p.shift=.27f;p.turn=-14;
                break;
            case Ending.ChinLift:
                p.air=.141f*Bump(0,.28f,.72f,t);
                p.angle=32*rush+89*S(.14f,1,t);
                p.high=1.04f*rush;p.head=-38*rush;
                p.kick=.32f*Bump(.32f,.74f,1.3f,t);p.open=.56f;p.rear=.19f;p.reach=-.21f;
                break;
            case Ending.FaceFirst:
                p.drop=Accelerate(.035f,1,t);p.angle=89*Accelerate(-.16f,1,t);
                p.brace=S(.19f,.61f,t);p.reach=.49f;p.open=.21f;
                p.kick=.17f*Bump(.61f,1,1.31f,t);p.shift=.17f;p.turn=-9;
                break;
            case Ending.Whiplash:
                p.twist=handed*(67*rush-34*give);p.head=43*handed*rush;
                p.roll=handed*23*give;p.angle=19*rush+88*falling;
                p.reach=.46f;p.rear=.36f;p.spread=.19f;
                break;
            case Ending.BrokenGuard:
                p.drop=.34f*S(.06f,.4f,t)+.66f*Accelerate(.38f,1,t);
                p.angle=24*rush+88*Accelerate(.05f,1,t);
                p.brace=Bump(.16f,.74f,1.19f,t);p.tuck=.86f;
                p.shift=.14f;p.fold=.37f;p.rear=.34f;p.turn=-26;
                break;
            case Ending.Cradle:
                p.hold=S(.01f,.26f,t);p.open=.13f;
                p.angle=47*give+85*Accelerate(.44f,1,t);
                p.drop=.49f*S(.21f,.54f,t)+.51f*Accelerate(.45f,1,t);
                p.roll=-handed*19*give;p.trail=.49f;p.fold=.47f;p.turn=27;
                break;
            case Ending.Cartwheel:
                // The cut side drops, the opposite boot and wrist arc over the body.
                p.twist=handed*(89*give+21*rush);p.roll=handed*29*rush;
                p.kick=.57f*Bump(.12f,.58f,1.08f,t);p.angle=88*S(.07f,1,t);
                p.open=.54f;p.high=.8f*give;p.reach=.33f;p.rear=.53f;p.spread=.37f;
                break;
            case Ending.Kneecaps:
                p.drop=.59f*S(.06f,.38f,t)+.41f*Accelerate(.56f,1,t);
                p.angle=-14*give+88*Accelerate(.44f,1,t);p.shift=.19f;
                p.trail=.43f;p.fold=.28f;p.open=.38f;p.reach=-.22f;p.brace=.54f*end;
                break;
            case Ending.Split:
                p.drop=.81f*Accelerate(.08f,.73f,t)+.19f*end;
                p.angle=89*Accelerate(.36f,1,t);p.spread=.58f;p.trail=.61f;
                p.kick=.18f*rush;p.brace=S(.21f,.67f,t);p.open=.27f;p.reach=-.36f;p.turn=5;
                break;
            case Ending.LastReach:
                p.drop=.91f+.09f*Accelerate(.23f,1,t);p.angle=64+25*falling-14*rush;
                p.reach=.54f;p.open=.16f;p.brace=1;p.rear=.33f;p.shift=.18f;
                p.trail=.81f;p.fold=.22f;p.kick=.07f*give;
                break;
            case Ending.Skewer:
                p.drop=.24f*S(.03f,.36f,t)+.76f*Accelerate(.44f,1,t);
                p.angle=17*rush+8*give+88*Accelerate(.35f,1,t);
                p.hold=Bump(0,.3f,1.26f,t);p.shift=.28f;
                p.open=.18f;p.reach=-.17f;p.trail=.71f;p.fold=.11f;
                break;
            case Ending.Backblast:
                p.air=.21f*Bump(.01f,.33f,.82f,t);
                p.drop=Accelerate(.17f,1,t);p.angle=88*S(.02f,1,t);
                p.open=.57f;p.reach=.025f;p.kick=.37f*Bump(.26f,.71f,1.16f,t);
                p.trail=.79f;p.spread=.41f;p.high=.64f*give;p.shift=.25f;
                break;
            case Ending.Fold:
                p.drop=.53f*S(.19f,.59f,t)+.47f*Accelerate(.64f,1,t);
                p.angle=41*Bump(.03f,.33f,1,t)+87*S(.32f,1,t);
                p.hold=S(.04f,.33f,t);p.head=21*give;p.tuck=1;
                p.trail=.43f;p.spread=.18f;p.fold=.32f;p.turn=29;
                break;
            case Ending.Hook:
                p.drop=Accelerate(.03f,1,t);p.angle=88*Accelerate(.16f,1,t);
                p.twist=handed*(-31*rush+78*give);p.roll=handed*17*rush;
                p.shift=.31f;p.reach=.57f;p.open=.11f;p.rear=.71f;p.fold=-.28f;
                break;
            case Ending.Pyre:
                p.air=.076f*Bump(.14f,.39f,.66f,t);
                p.drop=Accelerate(.47f,1,t);p.angle=19*rush+88*Accelerate(.46f,1,t);
                p.high=1.32f*Bump(.01f,.38f,.94f,t);p.roll=7*Sin(34*t)*give;
                p.head=-38*give;p.spread=.34f;p.open=.24f;p.reach=.53f;p.turn=-17;
                break;
            case Ending.Hammer:
                p.drop=.73f*Accelerate(.01f,.63f,t)+.27f*Accelerate(.63f,1,t);
                p.angle=87*Accelerate(.09f,1,t)+23*give;
                p.brace=.47f*give;p.open=.36f;p.reach=-.32f;
                p.head=29*rush;p.spread=.4f;p.trail=.57f;p.fold=.21f;
                break;
            case Ending.Broadside:
                p.drop=Accelerate(.1f,1,t);p.angle=88*Accelerate(.01f,1,t);
                p.twist=handed*(39*give+31*rush);p.roll=-handed*15*give;
                p.open=.43f;p.reach=.32f;p.rear=.51f;p.fold=.41f;p.turn=-22;
                break;
        }
        return p;
    }

    void DeathPose(){
        float t=fall/landAt;
        float after=Max(0,fall-landAt);
        float push=Bump(0,.15f,.46f,t);
        float tremor=Sin(26*after)*Exp(-9.2f*after);
        float rebound=Bump(0,.082f,.245f,after)*(wet?.021f:.044f);
        float wave=wet?Sin(9*after)*Exp(-3.9f*after):0;
        float sink=wet?.038f*S(.1f,.86f,after):0;
        float bob=.029f*wave-sink;
        var axis=Vector3.Cross(U,heading);
        if(ground!=null){
            var centre=Pos;
            var d=root.TransformDirection(heading);
            float support=Max(ground.Height(centre),ground.Height(centre+d*.32f));
            float raised=Max(ground.Height(centre+d*.69f),ground.Height(centre-d*.54f));
            float seat=Min(.245f,Max(support*.87f,raised*.68f))*S(.13f,.91f,t);
            supportRise=Lerp(supportRise,seat,Dmp(20,poseDt));
            bob+=supportRise;
        }
        if(ending==Ending.LowSweep){
            // Preserve the complete two-hand landing, palm contact and final roll.
            rig.Sample("fall",Min(2.4f,1.94f*t));
            float steer=DeltaAngle(90,Az(heading))*S(.07f,.73f,t);
            Put(rig.root,Y(bob),Q(0,steer));
            chest.localRotation*=Q(11*push*impact.z,14*handed*push,-14*push*impact.x);
            if(localized&&fall<.54f)chest.localRotation=ImpactTwist(fall)*chest.localRotation;
            skull.localRotation*=Q(9*tremor,handed*13*push,0);
            if(wet)arms[0].lower.localRotation*=Q(-12*wave);
            ornament.localRotation=Q(11*push,0,handed*8*wave);
            return;
        }

        Landing p=Trajectory(t);
        // Sample by height, not elapsed time. The hem morph and foot compression now
        // arrive at ground level with the actor even for a slow kneel or a fast slam.
        float sample=Lerp(.267f,1.94f,Lerp(Clamp01(t),p.drop,.48f));
        if(ending==Ending.LastReach)rig.Sample("fall",.267f);
        else rig.Sample("fall",Min(2.4f,sample+after*1.63f));
        clothPivot=hip.localPosition;clothLine=HemLine();
        var beltFrame=hip.localRotation;
        Put(rig.root,Y(bob),I);
        float low=S(.36f,.995f,p.drop);
        float enter=ending==Ending.LastReach?1:S(0,.29f,t);
        float pose=S(.07f,.88f,t);
        float down=S(.47f,1,t);
        float yaw=Az(heading);
        var lateral=axis.x<0?-axis:axis;
        // Settle on the nearer shoulder, chest or back instead of pushing one shoulder
        // through the floor. Remove the last few degrees of rotation on rebound.
        float roll=yaw;
        if(roll>90)roll-=180;
        if(roll< -90)roll+=180;
        float twist=Lerp(p.twist,roll+handed*p.turn,down);
        var target=heading*p.shift*pose+axis*(handed*.058f*Sin(PI*Clamp01(t)));
        float restHeight=Variant(.209f,.205f,.236f);
        target.y=Lerp(waist-.038f,restHeight,p.drop)+p.air+rebound;
        float pelvisAngle=Min(87,87*low+17*push);
        var pelvis=Quaternion.AngleAxis(pelvisAngle,axis)*Q(0,twist*.42f+roll*.58f*low);
        // The guard's scale skirt and chain have floor-compressed shape keys.
        // Keep their down axis aligned with the baked compression on touchdown.
        if(style==2){
            if(ending==Ending.LastReach)pelvis=Q(0,yaw)*Q(105);
            else pelvis=Quaternion.Slerp(pelvis,Q(0,DeltaAngle(90,yaw))*beltFrame,S(.56f,1,t));
        }
        Put(hip,target,pelvis);
        var spine=Quaternion.AngleAxis(p.angle-rebound*101,axis)*Q(0,twist,p.roll);
        chest.localPosition=target;
        chest.localRotation=Quaternion.Slerp(chest.localRotation,spine,enter);
        if(localized&&fall<.54f&&ending!=Ending.LastReach)
            chest.localRotation=Quaternion.Slerp(I,ImpactTwist(fall),1-low)*chest.localRotation;
        neck.localRotation=Quaternion.Slerp(neck.localRotation,Q(9+push*12+wave*6,handed*11,0),pose);
        skull.localRotation=Quaternion.Slerp(skull.localRotation,
            Q(-31+p.head+11*wave,handed*(21+9*push),handed*(p.head*.63f+11)),enter);
        float whip=localized&&area==HitArea.Head?1:.36f;
        skull.localRotation*=Q(whip*(impact.z*31*push-14*Bump(.11f,.24f,.46f,fall))+11*tremor,
            handed*whip*27*push,-impact.x*whip*21*push);
        if(low>.001f){
            var head=chest.localRotation*(neck.localPosition+neck.localRotation*skull.localPosition);
            var flatHead=head;
            flatHead.y=Clamp(.182f-target.y,-.062f,.06f);
            chest.localRotation=Quaternion.Slerp(I,Quaternion.FromToRotation(head,flatHead),low)*chest.localRotation;
        }
        if(low>.001f){
            // Correct roll about the long axis without changing the direction of fall.
            // Especially important with the guard's wide iron shoulder pieces.
            var up=chest.localRotation*U;
            var right=chest.localRotation*Rt;
            float space=target.y+.39f*up.y-(style==2?.172f:.155f);
            float drop=Abs(right.y)*Abs(arms[0].upper.localPosition.x);
            if(drop>Max(.001f,space)){
                var flat=Vector3.Cross(U,up).normalized;
                if(Vector3.Dot(flat,right)<0)flat=-flat;
                var reduce=Quaternion.FromToRotation(right,flat);
                chest.localRotation=Quaternion.Slerp(I,reduce,1-Sqr(Clamp01(space/drop)))*chest.localRotation;
            }
        }
        ornament.localRotation=Q(-22*push+low*9+7*tremor,handed*23*pose,handed*(14*push+6*wave));
        if(ending==Ending.LastReach){
            var flat=Q(0,yaw)*Q(style==0?114:103,0,0);
            ornament.localRotation=Quaternion.Inverse(pelvis)*flat;
        }else if(p.drop>.22f){
            var draped=Q(0,DeltaAngle(90,yaw))*beltFrame;
            ornament.localRotation=Quaternion.Slerp(ornament.localRotation,
                Quaternion.Inverse(pelvis)*draped,S(.22f,.54f,p.drop));
        }

        for(int i=0;i<2;i++){
            int s=i*2-1;
            bool struckSide=s==handed;
            float amount=ending==Ending.LastReach?1:S(.06f,.93f,t);
            float legSpread=p.spread*s;
            var legAt=target-heading*(p.trail-(struckSide?p.fold:0))+lateral*legSpread;
            legAt.y=.079f;
            float lift=p.kick*(struckSide?.28f:1)+rebound*(struckSide?.16f:.69f);
            var foot=VL(ankle[i],legAt,amount)+Y(lift);
            if(ending!=Ending.LastReach){
                // Preserve the actual last step through impact. Release the loaded
                // foot later, but never stretch a leg to keep an unreachable anchor.
                float release=ending==Ending.Backblast||ending==Ending.ChinLift?.125f:
                    struckSide?.17f:.28f;
                float pin=1-S(.015f,release,fall);
                var plant=model.InverseTransformPoint(planted[i]);
                foot=VL(foot,plant,pin);
            }
            float bootRoll=s*Lerp(4,86,down);
            var boot=Quaternion.Slerp(bootYaw[i],Q(0,roll)*Q(3,s*29,bootRoll),amount);
            var pole=VL(V(s*.22f,0,1),lateral*s+heading*.38f+Y(-.22f),amount);
            LegPose(i,foot,pole,boot);

            var arm=arms[i];
            var shoulder=target+chest.localRotation*arm.upper.localPosition;
            var goal=shoulder+lateral*(s*p.open)+heading*(p.reach-(struckSide?p.rear:0));
            float flail=Sin(PI*Clamp01(t))*(struckSide?.082f:.18f);
            float brace=p.brace*(struckSide?.53f:1);
            goal.y=Lerp(Max(.072f,shoulder.y-.39f)+flail+p.high,.058f,S(.43f,1,t));
            goal.y=Lerp(goal.y,.064f,brace)+rebound*(struckSide?.67f:1.67f);
            if(localized&&fall<.5f&&ending!=Ending.LastReach){
                float delay=struckSide?0:.056f;
                float lag=Bump(.033f+delay,.17f+delay,.45f+delay,fall);
                if(weapon==Damage.Pellets)goal+=(lateral*(s*.29f)+Y(.24f))*lag;
                else if(weapon==Damage.Return)goal+=heading*(lag*(struckSide?.31f:-.22f));
                else if(rear)goal+=V(.08f*s,.17f,.36f)*lag;
                else if(area==HitArea.Chest&&struckSide)goal+=V(-s*.27f,.15f,.16f)*lag;
            }
            if(p.tuck>0&&struckSide)goal=VL(goal,target+heading*.16f+Y(.043f),p.tuck);
            if(p.hold>0&&(!struckSide||ending!=Ending.Cradle)){
                float height=ending==Ending.KneelingHeadless?.487f:ending==Ending.Fold?.094f:.276f;
                var grab=target+chest.localRotation*V(s*.072f,height,.19f);
                grab.y=Max(.066f,grab.y);
                goal=VL(goal,grab,p.hold);
            }
            if(wet&&after>0){
                float paddle=Bump(.015f,.29f,.92f,after);
                goal+=lateral*(s*paddle*.133f)+Y(paddle*(struckSide?.043f:.108f));
            }
            var elbow=lateral*(s*.76f)-heading*.63f+Y(-.52f);
            var fingers=VL(heading,lateral*s,.34f);fingers.y=-.26f*(1-down);
            ArmPose(i,goal,elbow,fingers,ending==Ending.LastReach?1:S(.035f,.43f,t));
            arm.tip.localRotation*=Q(8*tremor,0,s*(6*tremor+11*wave));
        }
    }
}

public sealed partial class Chime
{
    const int CemeterySize=12;
    // Timers are in game seconds. Advance only the summoning clock at 4x.
    // Individual movement, pain reactions and the shared strike gate are unchanged.
    const float SummonRate=4f;
    float nextWave=4.9f,walkerBeat;
    int waveId,remainingWave,burialGate,raisedCount;
    readonly float[] poseDebt=new float[CemeterySize];

    void InitCemetery(){
        var support=new WalkerFloor(Chapter.Level);
        support.Bake(room);
        for(int i=0;i<CemeterySize;i++)walkers.Add(new Walker(i,zones){ground=support});
    }
    void Raise(Walker w,Vector3 from){
        poseDebt[w.id]=0;
        w.Spawn(from,Me);
        w.Passes(Vector3.Distance(from,Me));
        Cue(Sound.Drop,from,.69f);
        int tint=Chapter.Level==2?0x7394a9:Chapter.Level==3?0x756047:0x423e38;
        for(int n=0;n<9;n++)
            Emit(1,from+Random.insideUnitSphere*.56f,U*rnd(.51f,1.27f),rnd(.514f,.91f),1.25f,tint,.614f,0,0,.59f);
    }
    void CemeteryWave(float dt){
        if(!engaged||mode!=Mode.Play||bhp<=0||finishing||hp<=0)return;
        nextWave-=dt*SummonRate;
        if(nextWave>0)return;
        int alive=0;
        Walker free=null;
        for(int i=0;i<walkers.Count;i++){
            int n=(raisedCount+Chapter.Level-1+i)%walkers.Count;
            Walker w=walkers[n];
            if(w.live)alive++;
            else if(free==null&&!w.visible)free=w;
        }
        // Never recycle a falling actor. Spread activation across separate frames.
        int cap=CemeterySize;
        if(free==null||alive>=cap){nextWave=.81f;return;}
        if(remainingWave==0){
            remainingWave=Min(cap-alive,3);
            burialGate=(waveId*3+Chapter.Level-1)%4;
            if((Nave.vents[burialGate]-Me).sqrMagnitude<36)burialGate=(burialGate+2)%4;
            if(waveId==0)Say(Chapter.Level==1?"Из склепа поднимаются утопленники":
                Chapter.Level==2?"Утопленники вышли изо льда":"К гнезду стекаются мертвецы",2.4f);
            waveId++;
        }
        int gate=(burialGate+(3-remainingWave))%4;
        if((Nave.vents[gate]-Me).sqrMagnitude<32)gate=(gate+2)%4;
        var point=Nave.vents[gate]+Z(remainingWave==3?-.79f:remainingWave==2?.79f:0);
        foreach(var other in walkers)if(other.live)point=Nave.Avoid(point,other.Pos,.93f);
        Raise(free,limit(point,.32f));
        remainingWave--;raisedCount++;
        nextWave=remainingWave>0?.53f:alive>8?8.2f:second?4.6f:6.25f;
    }

    Vector3 ProcessionCourse(Walker w,Vector3 to,float distance){
        var at=w.Pos;
        var desired=to.normalized;
        // Approach the inner aisle through the gap between the column rows.
        if(Abs(at.x)>7.51f&&(Abs(Me.x)<7.46f||Abs(to.z)>4.91f)&&Abs(at.z)<4.5f){
            var gap=V(Sign(at.x)*5.31f,0,Clamp(at.z,-2.36f,2.36f));
            desired=XZ(gap-at).normalized;
        }
        if(distance>2.25f){
            foreach(var q in Nave.columns){
                var delta=XZ(at-q);
                if(delta.sqrMagnitude>4||Vector3.Dot(delta,desired)>0)continue;
                var tang=Vector3.Cross(U,delta.normalized);
                desired=(desired+tang*Sign(Vector3.Dot(tang,desired))*1.12f).normalized;
            }
            if(Boss.y<.99f){
                var diff=XZ(at-Boss);
                if(diff.sqrMagnitude<8.41f&&Vector3.Dot(diff,desired)<0){
                    var tang=Vector3.Cross(U,diff.normalized);
                    desired=(desired+tang*Sign(Vector3.Dot(tang,desired))*1.47f).normalized;
                }
            }
        }
        return desired;
    }

    void March(Walker w,float dt){
        if(w==condemned&&finishing){HoldExecutionTarget(w,dt);return;}
        w.life+=dt;w.delay-=dt;w.lastWet-=dt;
        w.stagger=Max(0,w.stagger-dt*2.83f);
        var prev=w.Pos;
        var toward=XZ(Me-prev);float d=toward.magnitude;
        w.Passes(d);
        var desired=OrderCourse(w,ProcessionCourse(w,toward,d),d);
        bool approach=d>(w.crawl?1.06f:1.23f)&&w.attack<0;
        float rate=w.attack<0?163:w.attack<w.Contact*.64f?112:19;
        float yaw=MoveTowardsAngle(Az(w.root.forward),Az(desired),dt*rate*(1-w.stagger));
        var forward=Dir(yaw);
        float align=Clamp01(Vector3.Dot(forward,desired));
        float pace=approach?w.Pace*OrderSpeed(w,d)*align*(1-w.stagger)*S(.21f,.87f,w.spawn):0;
        float lunge=w.attack<0?0:Bump(.53f,.84f,1.03f,w.attack/w.Contact)*(w.crawl?.64f:1.17f);
        var p=prev+dt*(w.knock+forward*(pace+lunge*OrderLunge(w,d)));
        w.knock*=Exp(-7*dt);
        foreach(var other in walkers)if(other.live&&other!=w)p=Nave.Avoid(p,other.Pos,.774f);
        if(Boss.y<.99f)p=Nave.Avoid(p,Boss,1.99f);
        p=Nave.Avoid(p,Me,w.crawl?.82f:.96f);
        p=limit(Benches(p,.259f,w.knock.sqrMagnitude>9,w.knock.normalized),.321f);
        w.root.SetPositionAndRotation(p,Q(0,yaw));
        float walked=Min(Max(Vector3.Dot(p-prev,forward),0),dt*pace);
        w.run=Lerp(w.run,Clamp01(walked/Max(.0001f,dt*w.Pace)),Dmp(11,dt));
        w.step=Repeat(w.step+walked/w.Stride,1);
        if(w.attack<0&&w.delay<=0&&walkerBeat<=0&&d<(w.crawl?1.28f:1.46f)
            &&Vector3.Dot(forward,toward.normalized)>.82f&&hp>0&&mode==Mode.Play&&!finishing){
            w.BeginStrike();OrderSignal(w);walkerBeat=.68f;
        }
        if(w.attack>=0){
            w.attack+=dt;
            if(w.attack>w.Recovery)w.EndStrike();
        }
        if(w.lastWet<=0&&walked>.0001f&&w.run>.58f){
            w.lastWet=.5f*w.Stride/w.Pace;
            var boot=w.legs[w.step<.5f?0:1].tip;
            var at=XZ(boot.position);
            if(!w.crawl){
                bool water=Nave.Water(at);
                if(water)Fresco.Wave(at,.36f);
                if(d<6)Cue(water?Sound.Wade:Sound.Step,at,w.rig.id=="guard"?.47f:.31f);
            }
        }
        // Keep full resolution geometry. Thin only pose work on distant steady walkers.
        poseDebt[w.id]+=dt;
        if(d>11&&w.attack<0&&!w.sever&&w.hurt<=0&&w.spawn>=1&&poseDebt[w.id]<1f/32){
            w.Shadow();return;
        }
        w.Pose(poseDebt[w.id]);poseDebt[w.id]=0;
        if(w.attack>=w.Contact&&!w.struck){
            w.struck=true;
            var hand=w.arms[w.side>0?1:0].tip;
            var knuckle=hand.TransformPoint(Y(-.118f));
            var target=Me+Y(Clamp(knuckle.y,.24f,1.67f));
            if((knuckle-target).sqrMagnitude<Sqr(w.crawl?.49f:.535f)
                &&Vector3.Dot(forward,XZ(Me-p).normalized)>.41f)
                Receive(OrderDamage(w),w.Pos);
        }
    }

    void Burial(Walker w,float dt){
        float before=w.fall;
        w.fall+=dt;
        if(w.fall>=w.RetireAt){
            w.root.gameObject.SetActive(false);
            if(6+w.id<Fresco.feet.Length)Fresco.feet[6+w.id]=Vector4.zero;
            return;
        }
        w.Passes(Vector3.Distance(w.Pos,Me));
        if(before<=w.SettleAt||w.InFlight&&w.fall<w.SinkAt){
            // Integrate only the ungrounded interval. With a locked contact the
            // residual kick must not push the corpse, even slowly, across the floor.
            if(before<w.landAt&&!w.firstContact){
                float drag=w.wet?6.4f:5.7f;
                float decay=Exp(-drag*Min(dt,w.landAt-before));
                var p=limit(w.Pos+w.knock*((1-decay)/drag),Lerp(.321f,.56f,S(0,.29f,w.fall)));
                w.knock*=decay;
                w.root.position=p;
                w.wet=Nave.Water(p);
            }
            if(w.fall>=w.landAt)w.knock=O;
            w.Pose(dt);
        }else if(w.fall>w.SinkAt){
            w.fade=S(w.SinkAt,w.RetireAt,w.fall);
            // Move the entire resting body, including both cut surfaces, exactly once.
            w.root.position=XZ(w.Pos)-Y(.94f*w.fade);
            w.Shadow();
        }
        if(w.Bisected)SplitDebris(w,before);
        if(!w.firstContact&&!w.damaged&&w.fall>=w.landAt*.29f){
            // Read actual contact height. A high wrist at the old fixed event time
            // must not suppress a later palm strike or create a splash in mid-air.
            var at=w.legs[0].bend;
            if(w.legs[1].bend.y<at.y)at=w.legs[1].bend;
            for(int i=0;i<2;i++){
                if(w.lost==2*i-1)continue;
                var palm=w.arms[i].tip.position;
                if(palm.y<at.y)at=palm;
            }
            if(at.y<.135f&&w.fall<w.landAt-.064f){
                w.firstContact=true;
                var point=XZ(at);
                bool wet=Nave.Water(point);
                if(wet)Fresco.Wave(point,.47f);
                SoundAt(wet?Sound.Wade:Sound.Step,point,.31f);
                Splash(point,.44f,w.knock.normalized,6);
                w.knock=O;
            }
        }
        if(!w.damaged&&w.fall>=w.landAt){
            w.damaged=true;
            var at=w.Bisected?XZ(w.hip.position):XZ(w.chest.TransformPoint(Y(.31f)));
            var slide=XZ(at-w.Pos).normalized;
            // The common Land VFX also creates a large wave. Use only its dry sound.
            SoundAt(w.wet?Sound.Drop:Sound.Land,at,w.wet?.63f:.53f);
            if(w.wet)Fresco.Wave(at,1.08f);
            Splash(at,w.wet?.97f:.72f,slide,w.wet?22:11);
            Decal(4,at,U,w.wet?.74f:.57f,1.14f,0x770d09,w.wet?.078f:.14f,w.wet?.58f:.84f,w.wet?7:21);
        }
        if(w.wet&&!w.secondContact&&w.fall>w.landAt+.32f){
            w.secondContact=true;
            var point=XZ(w.arms[w.side>0?1:0].tip.position);
            if(Abs(w.lost)==1)point=XZ(w.hip.position);
            Fresco.Wave(point,.56f);Splash(point,.51f,O,7);
        }
    }

    partial void Walkers(float dt){
        CemeteryWave(dt);walkerBeat-=dt;
        foreach(var w in walkers){
            if(!w.visible)continue;
            if(w.live)March(w,dt);else Burial(w,dt);
            if(w.partContact){
                w.partContact=false;
                var point=w.partPoint;
                bool wet=Nave.Water(point);
                if(wet)Fresco.Wave(point,.46f);
                Splash(point,.47f,O,6);
                SoundAt(wet?Sound.Drop:Sound.Step,point,.38f);
            }
        }
    }

    partial void DamageWalker(Walker w,Zone z,Vector3 p,Vector3 dir,float loss,Damage cause){
        if(!w.live)return;
        if(dir.sqrMagnitude<.0001f)dir=knight.Front;
        dir.Normalize();
        bool head=z.part==Part.Head;
        bool hard=cause==Damage.Heavy||cause==Damage.Tear||cause==Damage.Thrown;
        bool edge=hard||cause==Damage.Swing||cause==Damage.Return;
        bool blast=cause==Damage.Pellets;
        int sign=w.Locate(z,p,dir,Me,cause);
        bool wasDown=w.crawl&&w.wound>.2f;
        float force=hard?1.26f:cause==Damage.Flare?1.17f:blast?Lerp(.62f,1.18f,S(14,69,loss)):.88f;
        Mark(z,p,dir,force,cause);
        if(head)loss*=1.83f;
        bool severChest=loss>=w.health&&!wasDown&&!head&&
            (cause==Damage.Swing||cause==Damage.Heavy||cause==Damage.Return||cause==Damage.Tear)&&
            (z.part==Part.Torso||
             z.part==Part.Arm&&w.area==Walker.HitArea.UpperArm&&
                (cause==Damage.Heavy||Abs(Vector3.Dot(dir,w.root.right))>.55f)||
             z.part==Part.Leg&&cause==Damage.Heavy&&p.y>w.hip.position.y-.265f);
        if(!severChest&&!w.sever&&(edge||blast&&loss>33)){
            if(head&&loss>=w.health)w.Sever(Part.Head,sign,dir);
            else if(z.part==Part.Leg){
                w.Sever(Part.Leg,sign,dir);
                // A low draw cut can leave a moving torso. Follow-up damage is never capped.
                if(cause==Damage.Swing&&w.health>8&&loss<100)
                    loss=Min(w.health-6,loss*.36f);
            }else if(z.part==Part.Arm)w.Sever(Part.Arm,sign,dir);
        }
        w.health-=loss;
        Vector3 launch=XZ(dir);
        if(launch.sqrMagnitude<.06f)launch=XZ(w.Pos-Me);
        launch.Normalize();
        var residual=w.hurt>0?Vector3.ClampMagnitude(w.knock,3)*.29f:O;
        w.knock=launch*(hard?6.6f:blast?6.95f:cause==Damage.Fist?2.36f:4.18f)+residual;
        Indicate(RoundToInt(loss),p,head);
        Cue(Sound.Slice,p,.72f,dir);feedback=.1f;
        if(w.health>0){
            w.Recoil(z.part,sign,dir,force);
            return;
        }
        w.Die(z.part,cause,dir,sign,wasDown);
        if(severChest){
            w.SeverTrunk(p,dir,Me,cause);
            if(w.Bisected)SplitImpact(w,p,dir,cause);
        }
        kills++;heals(8);wrath=Min(100,wrath+9);
        Kick(.19f);
        if(!blast)hitStop=Max(hitStop,.032f);
    }
    partial void FadeMobs(){
        foreach(var w in walkers)if(w.live){
            var dir=XZ(w.Pos-Boss).normalized;
            w.knock=dir*3;
            w.Die(Part.Torso,Damage.Flare,dir,0,w.crawl);
        }
    }
}





