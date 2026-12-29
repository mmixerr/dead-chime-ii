using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public enum Hunt { Watch,Walk,Howl,Hook,Toll,Hammer,Bound,Sky,Wrath,Stun,Down,Die }
public sealed class BeastPose
{
    public Hunt act;
    public float u,speed,turn,side=1,fury,stun,impact,turnHit,jawHit,crash,spread,flight,airTime;
    public float high;
    public bool open;
    public bool exposed=>act==Hunt.Stun||act==Hunt.Down;
}
public sealed partial class Morok
{
    public float gait,blend;
    public int footfalls;
    readonly BeastPose idle=new BeastPose();
    readonly float[] brokenTime=new float[2],armPain=new float[2],wingPain=new float[2],legPain=new float[2];
    float crossAt,span,deathClock,openAmount;
    bool collapsed;
    Vector3 oldPosition,travel=F;
    float idleSpan,actionSpan;
    // Only joint transforms are interpolated. The meshes, original morph data and
    // renderer property blocks remain under AtelierRig and WoundLedger control.
    struct Joint
    {
        public Transform t;
        Vector3 p,s;
        Quaternion q;
        public void Capture(){p=t.localPosition;s=t.localScale;q=t.localRotation;}
        public void Mix(float k){
            t.SetLocalPositionAndRotation(VL(p,t.localPosition,k),Quaternion.Slerp(q,t.localRotation,k));
            t.localScale=VL(s,t.localScale,k);
        }
    }
    Joint[] joints;
    void InitMotion(){
        int[] groups=chapter==1?new int[]{0,1,2,3,4,13,14,15,24,25,32,47,54,61,64,65,79,83,87}:
            chapter==2?new int[]{0,1,2,3,10,19,20,21,22,26,42,49,56,57,58,66,77,82,90,95,103,114,115,120,123,124,126,139,140,141,149,160,165,173,178,186,197,198,203,206,207,209,222,228,229,233,239,244,249,255,260,265,271,276,281,287,292,297,303,310,318,326,333,341,349,356,364,372,379,387,395,402,409,416,423,430,437,444,451,452,456,460}:
            new int[]{0,1,2,3,4,5,9,11,12,15,16,27,28,32,34,35,38,39,48,49,50,51,66,67,68,69,82,83,84,88,97,98,102,109,114,117,118,122,126,130,134,138,142,143,147,151,155,159,163};
        joints=new Joint[groups.Length];
        for(int i=0;i<groups.Length;i++)joints[i].t=n[groups[i]];
        oldPosition=Pos;
        idleSpan=Max(.01f,rig.Duration("idle"));
        actionSpan=Max(.01f,rig.Duration("action"));
    }
    public void Stand(float dt)=>Animate(idle,dt);
    public void ChangePose(Hunt from,Hunt to,float fromTime){
        crossAt=0;
        collapsed=(to==Hunt.Die||to==Hunt.Down)&&(from==Hunt.Down||from==Hunt.Stun&&fromTime>.2f&&fromTime<.87f);
        onBlade=to==Hunt.Die&&collapsed;
        if(onBlade)CaptureThrust();
        span=to==Hunt.Die?.209f:to==Hunt.Down||to==Hunt.Stun?.143f:
            from==Hunt.Down?.422f:from==Hunt.Sky?.286f:.177f;
        for(int i=0;i<joints.Length;i++)joints[i].Capture();
        deathClock=Fresco.time;
    }
    struct Motion
    {
        public float u,t,side,call,drop,death,jolt,shock,walk,beat,veer,hurt,turn,head,open;
        public bool howl,hook,toll,hammer,sky,bound,rage,collapse;
        public float phase,pulse,gather,burst,echo,torso,weak,bounce,tail;
    }
    static float SoftStop(float x,float width){
        if(x<=-width)return 0;
        if(x>=width)return x;
        float a=x+width;
        return a*a/(4*width);
    }
    static float Window(float a,float b,float c,float d,float u)=>S(a,b,u)*S(d,c,u);
    static void AddRot(Transform tr,float x,float y=0,float z=0)=>tr.localRotation=Q(x,y,z)*tr.localRotation;
    static float Phase(float u,float a,float b,float c,float d){
        // Clip retiming. Preserve velocity through the release, slow only at the two ends.
        return u<a?b*u/a:u<c?Lerp(b,d,(u-a)/(c-a)):Lerp(d,1,(u-c)/(1-c));
    }
    public void Animate(BeastPose a,float dt){
        float u=Clamp01(a.u),t=Fresco.time;
        bool die=a.act==Hunt.Die,stun=a.act==Hunt.Stun;
        if(!die||u<.21f)deathClock=t;
        if(die)t=deathClock+.27f*(1-Exp(-Max(0,t-deathClock)/.27f));
        float drop=collapsed&&(die||a.act==Hunt.Down)?1:
            stun||die||a.act==Hunt.Down?S(.024f,.19f,u)*(stun?S(1,.837f,u):1):0;
        float death=die?(chapter==1?S(.21f,.556f,u):chapter==2?S(.194f,.667f,u):S(.135f,.423f,u)):0;
        float shock=(stun||die||a.act==Hunt.Down)?Bump(.12f,.181f,.312f,u)*(1+a.crash*.54f):0;
        float jolt=(stun||die||a.act==Hunt.Down)?Bump(0,.068f,.184f,u)*(collapsed?.47f:1):0;
        bool call=a.act==Hunt.Howl||a.act==Hunt.Wrath;
        float roar=call?Window(.1f,.347f,.632f,.964f,u)*(a.act==Hunt.Wrath?1:.8f):0;
        float oldGait=gait;
        Vector3 delta=root.InverseTransformDirection(XZ(Pos-oldPosition));
        if(delta.sqrMagnitude>.000001f&&delta.sqrMagnitude<.75f)travel=Dir(LerpAngle(Az(travel),Az(delta),Dmp(12,dt)));
        oldPosition=Pos;
        gait+=a.speed*dt/(chapter==3?2.54f:chapter==1?2.22f:3.33f);
        blend=Lerp(blend,S(0,1.52f,a.speed),Dmp(11,dt));
        footfalls=0;
        for(int i=0;i<2;i++){
            float sidePhase=i*.5f;
            if(chapter!=2&&blend>.37f&&FloorToInt(oldGait+sidePhase)<FloorToInt(gait+sidePhase))footfalls|=1<<i;
            if(lost[i])brokenTime[i]+=dt;

        }
        openAmount=MoveTowards(openAmount,a.open?1:0,dt*8);
        var m=new Motion{u=u,t=t,side=a.side<0?-1:1,call=roar,drop=drop,death=death,jolt=jolt,shock=shock,
            walk=blend,beat=Tau*gait,veer=Clamp(a.turn*.04f,-6,6),hurt=a.impact,turn=a.turnHit,head=a.jawHit,
            open=openAmount,howl=call,hook=a.act==Hunt.Hook,toll=a.act==Hunt.Toll,hammer=a.act==Hunt.Hammer,
            sky=a.act==Hunt.Sky,bound=a.act==Hunt.Bound};
        Responses(ref m,a,dt);
        if(die&&onBlade&&collapsed){
            ExecutionTiming(ref m);
            death=m.death;
        }
        bool action=call||m.hook||m.toll||m.hammer||m.sky||m.bound;
        float phase=u;
        if(m.rage&&chapter==2)phase=Phase(u,.273f,.354f,.419f,.461f);
        else if(m.rage&&chapter==3)phase=Phase(u,.336f,.266f,.581f,.411f);
        else if(call)phase=Phase(u,.336f,.494f,.8f,.852f);
        else if(chapter==2){
            float release=m.hook?.4f:m.sky?.5f:m.hammer?.55f:.66f;
            phase=Phase(u,release-.127f,.359f,release,.46f);
        }else if(chapter==3){
            float cut=m.hook?.49f:m.hammer?.54f:m.sky?.688f:m.bound?.558f:.72f;
            phase=Phase(u,cut-.151f,.266f,cut,.393f);
        }
        float clip=action?phase*actionSpan:Repeat(t,idleSpan);
        rig.Sample(action?"action":"idle",clip);
        a.high=0;
        if(chapter==1){
            float degreesPerStride=a.speed>0?Clamp(a.turn*2.22f/Max(1.75f,a.speed),-55,55):0;
            stepTurn=Lerp(stepTurn,degreesPerStride,Dmp(11,dt));
            AnimateCantor(m,a,clip,action);
        }
        else if(chapter==2)AnimateWinter(m);
        else AnimateHunter(m,dt);
        crossAt+=dt;
        if(m.collapse?u*DieSeconds<.286f:crossAt<span){
            float k=m.collapse?S(.103f,.286f,u*DieSeconds):S(0,span,crossAt);
            for(int i=0;i<joints.Length;i++)joints[i].Mix(k);
        }
        if(m.collapse&&u>.09f)SettleJaw(S(.09f,.15f,u));
        if(chapter==2)GroundFrost();
        if(chapter==3){PlaceTarsi(m);SupportSickle(0);SupportSickle(1);FollowVault();}
        for(int i=0;i<2;i++){
            var leg=legs[i];var arm=arms[i];
            arm.bend=arm.lower.position;arm.end=arm.tip.position;
            leg.bend=leg.lower.position;leg.end=leg.tip.position;
            Fresco.Foot(2+i,chapter==3?hind[i].tip.position:Claw(i),chapter==3?.76f:lost[i]?.1f:.58f);
            Fresco.Foot(4+i,leg.end,chapter==1?.96f:.72f);
        }
        Vector3 glow=Heart+Front*.2f;
        float light=chapter==1?1.54f:chapter==2?.39f:.53f;
        float intensity=Lerp(light,chapter==1?7.4f:2.9f,openAmount)*(.96f+.115f*Sin(t*13));
        Fresco.torch=new Vector4(glow.x,glow.y,glow.z,intensity*(1-death));
        Fresco.boss=Pos;
    }

    // Work in the upper joint's parent space. This also handles the mirrored gorget,
    // a nonuniform thorax and the Hunter's authored Z scale without a world-space flip.
    void Strike(int i,Vector3 point,Vector3 direction,Vector3 elbow,float twist,float weight,bool brace=false){
        if(weight<=0||lost[i]&&!brace)return;
        var arm=arms[i];var u=arm.upper;var l=arm.lower;var hand=arm.tip;
        var space=u.parent;
        Vector3 origin=u.localPosition;
        Vector3 target=space.InverseTransformPoint(root.TransformPoint(point))-origin;
        Vector3 axis=space.InverseTransformVector(root.TransformVector(direction)).normalized;
        // A struck elbow can give way even while the edge is locked to the
        // contact arc. Roll about the edge axis instead of moving the hit point.
        float side=i==0?-1:1;
        elbow+=V(side*.23f,.16f,-.08f)*armPain[i];
        twist+=(chapter==3?1:side)*16*gripSnap[i].Value;
        Vector3 pole=space.InverseTransformVector(root.TransformVector(elbow));
        var blade=brace?O:edge[i].localPosition;
        var orientation=brace?I:Quaternion.AngleAxis(twist,axis)*Quaternion.FromToRotation(blade,axis);
        var first=l.localPosition;var second=hand.localPosition;
        float a=first.magnitude,b=second.magnitude;
        Vector3 end=target-orientation*blade;
        end=chapter==3&&!brace?HunterReach(end,first+second,a,b):Vector3.ClampMagnitude(end,a+b-.003f);
        Vector3 mid=Limb.Knee(O,end,pole,a,b);
        Quaternion upper=Quaternion.FromToRotation(first,mid);
        Quaternion lower=Quaternion.FromToRotation(second,end-mid);
        u.localRotation=Quaternion.Slerp(u.localRotation,upper,weight);
        l.localRotation=Quaternion.Slerp(l.localRotation,Quaternion.Inverse(upper)*lower,weight);
        if(!brace)hand.localRotation=Quaternion.Slerp(hand.localRotation,Quaternion.Inverse(lower)*orientation,weight);
    }

    internal void ReviewPose(BeastPose pose){
        float u=pose.u;
        bool toll=pose.act==Hunt.Toll,sky=pose.act==Hunt.Sky;
        pose.open=chapter==1?toll&&u>.125f&&u<.559f:
            chapter==2?(toll&&u>.12f&&u<.56f||sky&&u>.16f&&u<.49f):
            (toll&&u>.30f&&u<.64f||sky&&u>.33f&&u<.55f);
        if(chapter==3&&!sky)Veil(0);
        pose.fury=pose.act==Hunt.Wrath?S(.02f,.76f,u):0;
        openAmount=pose.open?1:0;
        crossAt=span;collapsed=false;
        blend=pose.act==Hunt.Walk?1:0;
        gait=u;
        pose.speed=blend*2.35f;
        Animate(pose,0);
    }
}

public sealed partial class Chime
{
    partial void BeastReview(string act,float time){
        var pose=new BeastPose{act=(Hunt)System.Enum.Parse(typeof(Hunt),act),u=time};
        beast.ReviewPose(pose);

        eye.transform.SetPositionAndRotation(V(1.74f,1.48f,-8.6f),Q(-6,-1.7f));
        if(Arg("angle")=="side")eye.transform.SetPositionAndRotation(V(11.9f,2.59f,1.09f),Q(-1,-82));
    }
}
