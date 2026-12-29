using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    struct Support
    {
        public bool planted;
        public float phase;
        public Vector3 point;
        public Quaternion turn;
    }
    readonly Support[] support=new Support[2];
    float strideLength,shuffle,march,tread,stepLoad,stepSway;

    // Both boots use the same distance clock. The pelvis takes the weight
    // just after heel contact, then the breastplate, helmet and long blade
    // settle in sequence. These curves wrap with zero slope at each strike.
    void LoadStride(ref BodyPose f,float phase,float bob,float sway,float turn){
        float beat=Repeat(2*stride,1);
        float mass=walk*march;
        float heavy=tread*walk;
        // A short heel impact followed by a much longer loaded knee.
        // The two envelopes have zero speed at the contact boundary.
        float heel=Bump(0,.134f,.414f,beat);
        float hold=Bump(.038f,.239f,.823f,beat);
        stepLoad=mass*Lerp(Bump(0,.19f,.69f,beat),.45f*heel+.72f*hold,tread);
        stepSway=mass*Sin(phase+.19f);
        float chestLoad=mass*Bump(.034f,.285f+.052f*tread,.815f,beat);
        float helmLoad=mass*Bump(.115f,.37f,.89f,beat);
        float steelLoad=mass*Bump(.14f,.415f+.068f*tread,.965f,beat);
        float rise=-Cos(Tau*(beat-.105f))*mass;
        float baseBob=(1-march)*bob;
        float settle=walk*(.053f+.027f*swift)+.018f*mass+.061f*heavy;
        float transfer=(.054f-.015f*swift+.014f*tread)*stepSway;
        f.Shift(V(-.029f*sway*(1-march)-transfer,
            -settle+.027f*baseBob+(.019f-.009f*tread)*rise-(.035f+.018f*tread)*stepLoad,
            .015f*walk+.015f*mass-(.017f+.013f*tread)*stepLoad*pace.z));
        // Absorb part of the vertical shock between the belt and gorget.
        f.spine.p.y+=.019f*tread*stepLoad;
        // The source Pelvis pivot is at floor height. Rotate about the
        // midpoint of the two sockets to keep the belt under the cuirass.
        Vector3 centre=(hipOffset[0]+hipOffset[1])*.5f;
        Vector3 before=f.belt.q*centre;
        f.belt.q=Q(1.8f*baseBob+2.7f*stepLoad,
            (10+3*march+2.5f*tread)*walk*Cos(phase)*pace.z,3*sway+1.6f*stepSway)*f.belt.q;
        f.belt.p+=(before-f.belt.q*centre)*march;

        // Delay the opposite shoulder and keep the visor on the opponent.
        Quaternion gaze=f.spine.q*f.neck.q;
        float brace=mass*Sin(phase-.22f-.29f*tread);
        f.Turn((6+8*swift)*walk+2*baseBob+2.6f*mass+4.4f*heavy+3.45f*chestLoad-(1.6f-1.22f*tread)*rise,
            -(9+3.5f*march+4.1f*tread)*walk*Cos(phase-.31f-.26f*tread),
            -6*pace.x*walk-5*turn-2*sway*(1-march)+(3.1f-5.3f*tread)*brace);
        f.neck.q=Q(-1.6f*baseBob+2.25f*helmLoad-1.1f*chestLoad,
            turn*12+1.7f*brace,-1.15f*brace)*f.neck.q;
        if(heavy>0){
            var steady=Quaternion.Inverse(f.spine.q)*Q(3+.73f*helmLoad,turn*12,-.55f*brace)*gaze;
            f.neck.q=Quaternion.Slerp(f.neck.q,steady,heavy);
        }

        // Move only the common grip. The two wrist constraints and the wall
        // refit still solve against a single rigid weapon after this pass.
        float loose=1-.78f*f.power;
        float lag=stepLoad-steelLoad;
        f.blade.p+=V(.044f*sway+.021f*brace,.057f*walk+.035f*baseBob+(.031f+.016f*tread)*lag,
            -.035f*swift*walk+.026f*chestLoad+.043f*heavy)*loose;
        f.blade.q=Q(((5-2.6f*tread)*sway-11*swift*walk+7.8f*heavy-(3.1f+.96f*tread)*lag)*loose,
            (6+1.8f*march+1.45f*tread)*walk*Cos(phase-.53f-.41f*tread)*loose,6*sway-2*brace)*f.blade.q;
        // The hem spring receives the boot impulse after the hands do.
        stepLoad+=heavy*(.74f*heel+.48f*hold);
        stepSway+=.83f*heavy*Sin(phase-.44f);
    }

    void ReleaseFeet(){
        support[0].planted=support[1].planted=false;
    }

    // Height of the origin when the heel or toe of the actual shoe meets the floor.
    static float SoleHeight(Quaternion q){
        float dz=(q*F).y;
        return Max(-.223f*dz,.083f*dz)+Abs((q*Rt).y)*.063f;
    }

    void Footwork(ref BodyPose f,Performance h,float u,float dt){
        float turning=Clamp01(Abs(h.turn)/270f)*(1-walk);
        shuffle=Repeat(shuffle+dt*Min(Abs(h.turn),550)/156f,1);
        bool dodge=h.act==Act.Roll||h.act==Act.Dash,spin=h.act==Act.Reap;
        bool step=h.act==Act.Cut||h.act==Act.Back||h.act==Act.Crush||h.act==Act.Punch||h.act==Act.Throw;
        float strideShare=step?walk*.38f:spin||dodge||h.act==Act.Death||h.act==Act.Finisher?0:walk;

        // A cross-step has less room between the hip and the opposite
        // boot. Shorten the planted arc, leaving the world lock untouched.
        float across=Abs(pace.x);
        float supportSpan=.947f+.038f*swift-.253f*across*across-.115f*across-.126f*Max(-pace.z,0);
        supportSpan+=tread*(.086f-.056f*across);
        float stance=Lerp(.535f-.158f*swift,Min(.546f,supportSpan/strideLength),march);
        float width=.145f+march*(.048f-.022f*swift-.047f*across*across)+.033f*tread*(1-across);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            float time=Repeat(stride+i*.5f,1);
            float planted=Clamp01(time/stance),swing=Clamp01((time-stance)/(1-stance));
            float air=Sin(PI*swing);
            float back=(.5f-planted+Ease(swing))*strideLength*stance;
            // Match ground speed at both ends of flight, then swing through
            // beneath the knee. The toe and heel pivot about the floor below.
            float rollOff=swing*(1-swing);
            back+=march*strideLength*(1-stance)*rollOff*(2*swing-1)*S(.18f,0,rollOff);
            float stagger=-side*.103f*march*across;
            Vector3 foot=VL(soleHome[i],V(width*side,0,stagger)+pace*back,strideShare);
            foot.x+=(.057f-.018f*march)*side*air*strideShare;
            foot.z-=.114f*swift*strideShare*air*Lerp(1,pace.z,march);
            float arc=Lerp(air,Bump(0,.55f+.063f*tread,1,swing),march);
            float lift=arc*(.119f+.132f*swift+.019f*march)*strideShare;
            float toe=(-9*(1-S(0,.27f,planted))+19*S(.69f,1,planted)*(1-S(0,.65f,swing))+
                (16+27*swift)*air*(1-S(.44f,.98f,swing))-9*S(.69f,1,swing))*strideShare;
            float heelAngle=12-4*swift+5*tread;
            float strike=-heelAngle*(1-S(0,.174f+.054f*tread,planted));
            float push=23*S(.76f,1,planted)*(1-S(0,.62f,swing));
            float recovery=(17+20*swift)*arc*(1-S(.36f,.81f,swing));
            toe=Lerp(toe,(strike+push+recovery-heelAngle*S(.625f,.94f,swing))*strideShare*pace.z,march);
            float bank=side*arc*6*strideShare;
            float yaw=pace.x*13*strideShare+side*2*f.power;
            float pivot=0;
            float turnAir=Bump(.06f,.46f,.92f,Repeat(shuffle+i*.5f,1))*turning;
            lift+=.084f*turnAir;
            yaw+=Clamp(h.turn*.069f,-21,21)*turnAir;
            bool plant=time<stance&&strideShare>.33f&&!step&&turnAir<.02f;
            bool stamp=support[i].phase>time&&strideShare>.421f&&!step;
            if(step){
                bool punch=h.act==Act.Punch,cast=h.act==Act.Throw;
                float distance=cast?.464f:punch?.462f:h.act==Act.Crush?1.285f:.887f;
                bool lead=(h.act==Act.Back||punch&&h.mir||cast)?i==0:i==1;
                float drive=cast?S(.211f,.612f,u):S(.157f,.623f,u);
                float advance=lead?S(.132f,.467f,u):S(.341f,.762f,u);
                float reach=Bump(.12f,.495f,.934f,u);
                foot.z+=distance*(advance-drive)+(lead?.137f:-.086f)*reach;
                foot.x+=side*.055f*reach;
                lift+=Sin(PI*advance)*(lead?.143f:.098f);
                toe+=(lead?-12:26)*Sin(PI*advance);
                yaw+=side*11*reach;
                stamp=lead&&u>=.467f&&lastActionU<.467f;
            }else if(spin){
                float spinTime=S(.121f,.878f,u);
                float beat=Repeat(2*spinTime+.5f*i,1);
                float rise=Sin(PI*beat)*-f.swirl;
                foot.x*=1+.34f*f.swirl;
                foot.z+=.103f*Cos(Tau*beat)*-f.swirl;
                pivot=49*Sin(beat*Tau)*-f.swirl;
                lift+=.188f*rise;
                toe+=26*rise;
                yaw+=pivot;
                stamp=u>=.754f&&lastActionU<.754f&&i==0;
            }else if(dodge){
                var dir=DodgeLocal(h);
                bool lead=(dir.x-.49f*dir.z)*side>0;
                float drive=Bump(0,lead?.332f:.529f,.967f,u);
                foot+=dir*((lead?.366f:-.392f)*drive);
                foot.x+=.061f*side*drive;
                lift+=Bump(.046f,lead?.322f:.552f,lead?.635f:.826f,u)*.124f;
                toe+=drive*(lead?-17:32);
                if(h.act==Act.Roll){
                    // The running step and the roll must not lift the boot
                    // twice. Leave space for the greave behind the cuisse,
                    // even when the pelvis shifts toward the leading foot.
                    lift*=1-f.tuck;
                    foot=VL(foot,V(side*.185f,.199f+side*.026f,-.194f-side*.069f),f.tuck);
                    toe=Lerp(toe,52+side*11,f.tuck);
                    bank+=side*13*f.tuck;
                }
                stamp=lead&&u>=.817f&&lastActionU<.817f;
            }else if(h.act==Act.Finisher){
                // Set the rear spur during the approach, then strike the
                // floor with the forward heel before accelerating the sword.
                // Neither ankle follows the pelvis through the impact.
                bool front=i==1;
                float put=front?.453f:.319f,take=front?.258f:.074f;
                float withdraw=front?.943f:.994f,release=front?.779f:.887f;
                float advance=S(take,put,u),returnStep=S(release,withdraw,u);
                float stanceWeight=advance-returnStep;
                float stepping=Sin(PI*advance),recover=Sin(PI*returnStep);
                foot=VL(soleHome[i],front?V(.214f,0,.373f):V(-.257f,0,-.262f),stanceWeight);
                lift=(front?.177f:.103f)*stepping+.114f*recover;
                toe=(front?-14:17)*stepping+15*recover;
                if(front)toe-=9*Bump(.407f,put,.494f,u);
                yaw=(front?-6:-15)*stanceWeight;
                stamp=u>=put&&lastActionU<put||u>=withdraw&&lastActionU<withdraw;
            }else if(h.act==Act.Death){
                float fold=S(.036f,.449f,u),slide=S(.369f,.824f,u);
                foot=VL(foot,V(.231f*side,0,side*.226f-.12f),fold);
                foot=VL(foot,V(.251f*side,0,.62f+.058f*side),slide);
                toe=fold*24-85*slide;
                yaw+=side*17*slide;
                lift=0;stamp=false;
            }else{
                float brace=Max(h.guard,h.act==Act.Guard?S(0,.159f,u):0);
                if(h.act==Act.Rage){
                    float lunge=Bump(.116f,.46f,.998f,u);
                    foot.z+=side*.342f*lunge;
                    lift+=.16f*Bump(.102f,.335f,.563f,u);
                    toe+=side*14*Bump(.235f,.405f,.562f,u);
                    stamp=i==1&&u>=.602f&&lastActionU<.602f;
                    brace=lunge;
                }
                foot.x+=side*(.064f*brace+.03f*h.stagger);
                foot.z-=.077f*side*brace;
            }
            Quaternion facing=Quaternion.Slerp(soleTurn[i],Q(0,side*(7+4*march)),strideShare);
            if(plant){
                // During support keep the contact in world space, including camera yaw.
                // Replant if a sudden direction change would cross the two shins.
                Vector3 world=root.TransformPoint(foot);
                Quaternion worldTurn=root.rotation*facing;
                if(!support[i].planted||(support[i].point-world).sqrMagnitude>.0625f||
                    Quaternion.Angle(support[i].turn,worldTurn)>41){
                    support[i].point=world;support[i].turn=worldTurn;
                }
                float stay=1-S(.76f,1,planted);
                foot=VL(foot,root.InverseTransformPoint(support[i].point),stay);
                facing=Quaternion.Slerp(facing,Quaternion.Inverse(root.rotation)*support[i].turn,stay);
            }
            support[i].planted=plant;support[i].phase=time;
            Quaternion shoe=facing*Q(toe,yaw,bank);
            // Rock around the front or rear contact instead of translating a pitched shoe.
            Vector3 contact=Z(toe>0?.214f:-.077f);
            foot+=XZ(facing*contact-shoe*contact);
            foot.y+=SoleHeight(shoe)+lift;
            if(stamp)footfalls|=1<<i;
            var target=new Joint(foot,shoe);
            if(i==0)f.leftFoot=target;else f.rightFoot=target;
        }
        lastActionU=u;
    }

    float lastActionU;
    void Plant(){
        ref BodyPose f=ref current;
        // Solve the shared pelvic drop before clamping a long step. The two
        // origins are separate groups in the source but share a waistline.
        float drop=0;
        for(int i=0;i<2;i++){
            Joint foot=i==0?f.leftFoot:f.rightFoot;
            Vector3 hip=f.belt.p+f.belt.q*hipOffset[i];
            Vector3 ankle=foot.p+foot.q*Y(Ankle);
            float max=legs[i].a+legs[i].b-.001f;
            float available=Sqrt(Max(0,max*max-XZ(ankle-hip).sqrMagnitude));
            drop=Max(drop,hip.y-ankle.y-available);
        }
        f.Shift(-Y(Min(.117f,drop)*(1-f.tuck)*(1-f.dead)));
        if(f.tuck>0){
            // Roll on a shoulder, with the head tucked. The ground envelope is
            // measured along the rotated skeleton for forward and lateral rolls.
            Joint a=f.pivot;
            Vector3 cranium=f.spine.p+f.spine.q*(chest.localPosition+f.neck.p);
            float floor=(a.q*cranium).y-.159f;
            floor=Min(floor,(a.q*f.spine.p).y-.196f);
            for(int i=0;i<2;i++){
                Joint foot=i==0?f.leftFoot:f.rightFoot;
                Vector3 shoulder=f.spine.p+f.spine.q*(chest.localPosition+pauldronHome[i]);
                floor=Min(floor,(a.q*shoulder).y-.174f);
                floor=Min(floor,(a.q*foot.p).y-SoleHeight(a.q*foot.q));
            }
            f.pivot.p.y=Lerp(a.p.y,-floor+.017f,S(0,.68f,f.tuck));
        }
        f.pivot.Apply(motion);f.belt.Apply(pelvis);f.spine.Apply(waist);f.neck.Apply(head);
        for(int i=0;i<2;i++)SetLeg(i,i==0?f.leftFoot:f.rightFoot);
    }

    void SetLeg(int i,Joint foot){
        Limb leg=legs[i];
        float side=i*2-1;
        Vector3 top=Hip((int)side);
        Quaternion shoe=motion.rotation*foot.q;
        Vector3 toAnkle=shoe*Y(Ankle);
        Vector3 ankle=motion.TransformPoint(foot.p)+toAnkle;
        Vector3 delta=ankle-top;
        float reach=leg.a+leg.b-.0003f;
        if(delta.sqrMagnitude>reach*reach){
            // Retain the sole height. Shorten only the horizontal component.
            delta.y=Clamp(delta.y,-reach,reach);
            float radius=Sqrt(Max(0,reach*reach-delta.y*delta.y));
            ankle=top+Y(delta.y)+Vector3.ClampMagnitude(XZ(delta),radius);
        }
        Vector3 pole=motion.TransformDirection(current.belt.q*V(side*.255f,0,1));
        Vector3 knee=Hinge(top,ankle,pole,leg.a,leg.b);
        float floor=Pos.y+.104f;
        if(knee.y<floor){
            // Slide around the two-link circle instead of shortening a shin
            // when the knight buckles or rolls onto the side of a knee.
            Vector3 axis=(ankle-top).normalized;
            Vector3 middle=top+Vector3.Dot(knee-top,axis)*axis;
            Vector3 high=Vector3.ProjectOnPlane(U,axis).normalized;
            if(high.y>.001f){
                float radius=(knee-middle).magnitude;
                float rise=Clamp((floor-middle.y)/high.y,-radius,radius);
                Vector3 sideAxis=Vector3.Cross(axis,high);
                float lateral=Sign(Vector3.Dot(knee-middle,sideAxis))*Sqrt(Max(0,radius*radius-rise*rise));
                knee=middle+rise*high+lateral*sideAxis;
            }
        }
        float hipTurn=DeltaAngle(0,current.belt.q.eulerAngles.y);
        Quaternion thigh=motion.rotation*Quaternion.FromToRotation(Vector3.down,
            motion.InverseTransformDirection(knee-top))*Q(0,side*10.31f+.38f*hipTurn);
        Quaternion tibia=motion.rotation*Quaternion.FromToRotation(Vector3.down,
            motion.InverseTransformDirection(ankle-knee))*Q(0,side*14.32f+.11f*hipTurn);
        leg.upper.SetPositionAndRotation(top,thigh);
        leg.lower.SetPositionAndRotation(knee,tibia);
        knees[i].SetPositionAndRotation(knee,Quaternion.Slerp(thigh,tibia,.52f));
        leg.bend=knee;leg.end=ankle-toAnkle;
        leg.tip.SetPositionAndRotation(leg.end,shoe);
        Fresco.Foot(i,leg.tip.TransformPoint(Z(.072f)),.421f);
    }

}
