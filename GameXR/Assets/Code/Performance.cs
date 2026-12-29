using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public enum Act
{
    Rest,Wind,Cut,Back,Reap,Crush,Throw,Reach,Catch,Dash,Roll,Blast,Reload,Guard,Punch,Rush,Rage,Hurt,Finisher,Death
}
public sealed class Performance
{
    public Act act;
    public float u,aim,pitch,gun,turn,blood,guard,stagger,weight,phase,summon;
    public Vector3 move,forward,evade=F;
    public Vector3 executionTarget; // Live world-space mask. Zero in an isolated rig test.
    public bool held=true;
    // Sampled after input processing, before the flight step can deliver the sword.
    public bool receiving;
    public bool mir;
    public int shots=8;
}

public sealed partial class Knight
{
    // A non-uniform Hermite clock preserves the small hesitation at the top
    // and the resistance immediately after contact in the Atelier master.
    readonly struct Beat
    {
        public readonly float u,time,slope;
        public Beat(float u,float time,float slope){this.u=u;this.time=time;this.slope=slope;}
    }
    static readonly Beat[] downstroke={
        new Beat(0,0,0),new Beat(.14f,.91f,7),new Beat(.288f,1.69f,2.4f),
        new Beat(.35f,1.89f,2.8f),new Beat(.494f,2.20f,2.12f),
        new Beat(.544f,2.29f,1.42f),new Beat(.675f,2.84f,4.6f),
        new Beat(.787f,3.32f,5.1f),new Beat(1,4.8f,0)
    };
    static readonly Beat[] returnStroke={
        new Beat(0,3.58f,0),new Beat(.24f,2.888f,-1.15f),new Beat(.35f,2.53f,-4.1f),
        new Beat(.451f,2.28f,-1.65f),new Beat(.499f,2.20f,-2.14f),
        new Beat(.646f,1.89f,-2.52f),new Beat(.731f,1.67f,-3.74f),
        new Beat(.864f,.92f,-7),new Beat(1,0,0)
    };
    static float Remap(Beat[] track,float u){
        int i=1;
        while(i<track.Length-1&&u>track[i].u)i++;
        Beat a=track[i-1],b=track[i];
        float span=b.u-a.u,x=Clamp01((u-a.u)/span);
        return Lerp(a.time,b.time,Ease(x))+span*x*(1-x)*((1-x)*a.slope-x*b.slope);
    }

    // Let the action and the cape bank share the new execution clock.
    static readonly Beat[] executionStroke={
        new Beat(0,0,0),new Beat(.175f,.68f,5.1f),new Beat(.363f,1.58f,1.8f),
        new Beat(.475f,1.69f,.38f),new Beat(.558f,1.81f,3.8f),
        new Beat(.638f,2.24f,.56f),new Beat(.66f,2.249f,.43f),
        new Beat(.73f,2.586f,4.7f),new Beat(.821f,3.234f,6.1f),
        new Beat(.933f,4.36f,8.4f),new Beat(1,4.8f,0)
    };
    float walk,swift,stride;
    Vector3 pace;
    float shotCycle=-1;
    int shotIndex;
    BodyPose SamplePose(Performance h,float u,float clock){
        float seconds;
        bool playing=true;
        switch(h.act){
            case Act.Cut:seconds=Remap(downstroke,u);break;
            case Act.Reap:
                seconds=Remap(downstroke,u);
                if(linkFrom==Act.Back)seconds=Lerp(Clamp(linkTime,.83f,1.82f),seconds,S(0,.274f,u));
                break;
            case Act.Back:
                seconds=Remap(returnStroke,u);
                if(linkFrom==Act.Cut)seconds=Lerp(Clamp(linkTime,2.818f,3.58f),seconds,S(0,.24f,u));
                break;
            case Act.Wind:
                seconds=1.69f*u;
                if(linkFrom!=Act.Rest){
                    float coil=Lerp(linkTime,linkFrom==Act.Cut?2.871f:1.689f,S(0,.20f,u));
                    seconds=Lerp(coil,1.69f,S(.208f,.725f,u));
                }
                break;
            case Act.Crush:
                seconds=u<.288f?Lerp(linkFrom==Act.Rest?1.69f*h.weight:linkTime,1.69f,S(0,.288f,u)):
                    Remap(downstroke,u);
                break;
            case Act.Finisher:seconds=Remap(executionStroke,u);break;
            case Act.Rage:seconds=Remap(downstroke,u);break;
            default:playing=false;seconds=Repeat(clock,4.8f);break;
        }
        samplePlaying=playing;
        sampleSeconds=Clamp(seconds,0,4.8f);
        rig.Sample(playing?"action":"idle",sampleSeconds);
        var inv=Quaternion.Inverse(motion.rotation);
        var blade=new Joint(motion.InverseTransformPoint(hiltSocket.position),inv*hiltSocket.rotation);
        var invHilt=Quaternion.Inverse(hiltSocket.rotation);
        var f=new BodyPose{
            pivot=new Joint(O,I),belt=new Joint(pelvis),spine=new Joint(waist),neck=new Joint(head),
            blade=blade,twistR=invHilt*arms[1].tip.rotation,twistL=invHilt*arms[0].tip.rotation,
            free=new Joint(V(-.37f,1.08f,.32f),Q(-32,-13,-23)),
            firearm=new Joint(V(-.265f,1.445f,.479f),I),
            power=playing?S(0,1.49f,seconds)*S(4.8f,3.28f,seconds):0,
            lag=playing?(Bump(.45f,2.18f,2.54f,seconds)*.55f-Bump(2.54f,2.9f,4.08f,seconds)*.43f):0
        };
        return f;
    }

    public void Animate(Performance h,float dt){
        // Capture the previous elbow in torso space before Sample resets it.
        // A final wall refit must use the same reference as the initial IK.
        if(knownGrip&&!heldLast&&h.held&&h.act!=Act.Catch&&crossClock>=crossSpan){
            // A recall may arrive during a dodge or the end of a punch.
            previous=current;crossClock=0;crossSpan=.112f;
        }
        knownGrip=true;heldLast=h.held;
        for(int i=0;i<2;i++){
            Vector3 axis=chest.InverseTransformDirection(arms[i].tip.position-arms[i].upper.position).normalized;
            lastReach[i]=axis;
            elbowRef[i]=Vector3.ProjectOnPlane(arms[i].upper.localRotation*Vector3.down,axis).normalized;
        }
        bool controlled=h.act==Act.Roll||h.act==Act.Rest||h.act==Act.Blast||h.act==Act.Guard;
        bendTravel=posed?Clamp((controlled?995:1430)*dt,0,180):180;
        float u=Clamp01(h.u),t=Fresco.time;
        bool evade=h.act==Act.Roll||h.act==Act.Dash;
        float speed=h.move.magnitude;
        float sprint=S(3.35f,6.45f,speed);
        if(h.act==Act.Rush)sprint=1;
        walk=Lerp(walk,evade||h.act==Act.Death?0:S(.08f,2.12f,speed),Dmp(15,dt));
        swift=Lerp(swift,sprint,Dmp(9,dt));
        if(speed>.08f)pace=VL(pace,XZ(root.InverseTransformDirection(h.move/speed)),Dmp(21,dt));
        // A longer stride changes the cadence, never the controller velocity.
        // Keep the original attack, gun and evasion foot clocks.
        march=(h.act==Act.Rest||h.act==Act.Rush)?1-Clamp01(Max(h.guard,Max(h.gun,h.aim))):0;
        tread=h.act==Act.Rest?march*(1-S(.12f,.85f,swift)):0;
        float travelCycle=Lerp(1.86f,2.29f,S(1.92f,3.8f,speed))+.89f*swift;
        travelCycle+=tread*Lerp(.125f,.298f,S(1.92f,3.8f,speed));
        strideLength=Lerp(Lerp(1.86f,2.94f,swift),travelCycle*(1-.13f*Abs(pace.x)),march);
        if(!evade&&h.act!=Act.Death)stride=Repeat(stride+dt*Min(speed,8)/strideLength,1);
        float phase=stride*Tau,bob=-Cos(phase*2-1.6f)*walk,sway=Sin(phase)*walk;
        float turn=Clamp(h.turn/540,-1,1);
        BodyPose f=SamplePose(h,u,t);
        LoadStride(ref f,phase,bob,sway,turn);
        Carry(ref f,h,dt,t,phase,turn);
        if(!h.held)BareHands(ref f,h,u,t,phase);
        Choreograph(ref f,h,u,t);
        GunPose(ref f,h,u,t,dt);
        BraceAgainstSteel(ref f,h,dt);
        if(h.act!=Act.Death){
            float impact=h.stagger,exhaust=h.blood*(.66f+.34f*Sin(t*4.25f));
            f.Shift(V(-.035f*impact,-.043f*impact-.024f*exhaust,-.062f*impact));
            f.Turn(-12*impact+4*exhaust,5*impact+2*exhaust,7*impact);
            f.neck.q=Q(-7*impact+3*exhaust,0,2*exhaust)*f.neck.q;
            f.blade.q=Q(-8*impact,7*impact,0)*f.blade.q;
        }
        footfalls=0;
        Footwork(ref f,h,u,dt);
        crossClock+=dt;
        if(crossClock<crossSpan){
            float w=S(0,crossSpan,crossClock),last=S(0,crossSpan,crossClock-dt);
            Quaternion target=f.blade.q;
            float gunDraw=f.draw;
            f.Cross(previous,w);
            if(h.act==Act.Blast)f.draw=Max(f.draw,gunDraw);
            // Advance from the last orientation, not a fixed origin whose
            // shortest path can reverse as the target moves through 180°.
            f.blade.q=Quaternion.Slerp(current.blade.q,target,(w-last)/Max(.000001f,1-last));
        }
        current=f;posed=true;
        Plant();
        PlaceArms(h);
        Drape(h,dt,t,turn);
    }
}
