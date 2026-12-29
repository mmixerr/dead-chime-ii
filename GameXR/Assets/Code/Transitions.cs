using UnityEngine;
using static UnityEngine.Mathf;
using static R;

// Capture local pose only at state boundaries. Blend the goal poses, never a flattened image.
// Hands, wrists and feet stay attached because the limb solver is run after this stage.
struct Goal
{
    public Vector3 pos;
    public Quaternion rot;
    public void Read(Transform tr){pos=tr.localPosition;rot=tr.localRotation;}
    public void PutOn(Transform tr,Vector3 position,Quaternion rotation,float t){
        if(t>=1){Put(tr,position,rotation);return;}
        Put(tr,VL(pos,position,t),Quaternion.Slerp(rot,rotation,t));
    }
}
public sealed partial class Knight
{
    // All targets are in the moving body frame. Blend the common handle first,
    // then refit both wrists and both legs to the same interpolated skeleton.
    struct Joint
    {
        public Vector3 p;
        public Quaternion q;
        public Joint(Vector3 point,Quaternion turn){p=point;q=turn;}
        public Joint(Transform tr){p=tr.localPosition;q=tr.localRotation;}
        public void Toward(Vector3 point,Quaternion turn,float t){
            p=VL(p,point,t);q=Quaternion.Slerp(q,turn,t);
        }
        public void From(Joint prev,float t)=>Toward(prev.p,prev.q,1-t);
        public void Apply(Transform tr)=>Put(tr,p,q);
    }
    struct BodyPose
    {
        public Joint pivot,belt,spine,neck,blade,free,firearm,leftFoot,rightFoot;
        public Quaternion twistR,twistL;
        public float off,draw,assist,power,tuck,swirl,lag,dead;
        public void Shift(Vector3 delta){
            belt.p+=delta;spine.p+=delta;blade.p+=delta;free.p+=delta;
        }
        public void Turn(float x,float y,float z,float counter=.78f){
            spine.q=Q(x,y,z)*spine.q;
            neck.q=Q(-x*counter,-y*counter,-z*counter)*neck.q;
        }
        public void Cross(in BodyPose a,float t){
            pivot.From(a.pivot,t);belt.From(a.belt,t);spine.From(a.spine,t);neck.From(a.neck,t);
            blade.From(a.blade,t);free.From(a.free,t);firearm.From(a.firearm,t);
            leftFoot.From(a.leftFoot,t);rightFoot.From(a.rightFoot,t);
            twistR=Quaternion.Slerp(a.twistR,twistR,t);twistL=Quaternion.Slerp(a.twistL,twistL,t);
            off=Lerp(a.off,off,t);draw=Lerp(a.draw,draw,t);power=Lerp(a.power,power,t);
            assist=Lerp(a.assist,assist,t);
            tuck=Lerp(a.tuck,tuck,t);swirl=Lerp(a.swirl,swirl,t);lag=Lerp(a.lag,lag,t);
            dead=Lerp(a.dead,dead,t);
        }
    }

    BodyPose current,previous;
    Act linkFrom;
    float linkTime;
    float crossClock,crossSpan;
    bool posed,guardImpact;
    public void ChangePose(Act from,Act to,float oldU){
        guardImpact=from==Act.Guard&&to==Act.Hurt;
        // A button press may enter Wind for a handful of frames between
        // chained cuts. Preserve the side already reached by the live blade.
        if(from==Act.Cut||from==Act.Back){
            linkFrom=oldU>=.66f&&oldU<.875f?from:Act.Rest;
            linkTime=sampleSeconds;
        }else if(from!=Act.Wind)linkFrom=Act.Rest;
        else if(to==Act.Crush)linkTime=sampleSeconds;
        if(to!=Act.Wind&&to!=Act.Back&&to!=Act.Reap&&to!=Act.Crush)linkFrom=Act.Rest;
        previous=current;
        crossClock=0;
        crossSpan=!posed?0:to==Act.Hurt?(guardImpact?.112f:.086f):to==Act.Blast?.069f:
            to==Act.Roll||to==Act.Dash?.072f:to==Act.Death?.182f:
            to==Act.Finisher?.157f:to==Act.Catch?.061f:to==Act.Reach?.092f:
            to==Act.Crush&&from==Act.Wind?(linkFrom==Act.Rest?.057f:.173f):
            to==Act.Rest&&oldU>=.99f?.071f:to==Act.Wind?.102f:.127f;
        if(to==Act.Dash||to==Act.Roll||to==Act.Death)ReleaseFeet();
    }
}

