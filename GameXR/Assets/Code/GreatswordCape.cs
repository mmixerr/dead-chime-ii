using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    // One cloth renderer, using the original 100895 morph vertices and normals.
    // Read the two ranges back from Sample once. No asset offsets or buffer
    // sizes are assumed, and the original sampler remains the fallback.
    static readonly int ClothA=Shader.PropertyToID("_PoseA");
    static readonly int ClothB=Shader.PropertyToID("_PoseB");
    static readonly int ClothMix=Shader.PropertyToID("_PoseT");
    struct ClothTrack
    {
        public int first,step,intervals;
        public float duration;
        public bool Valid=>first>0&&step>0&&duration>0&&intervals>0;
        public int Frame(int i)=>first+step*Clamp(i,0,intervals);
    }
    MeshRenderer cloth;
    MaterialPropertyBlock fabric;
    ClothTrack flutter,strike;
    bool samplePlaying,wasPlaying,fabricStarted;
    float sampleSeconds,clothTime,clothCross;
    int lastShape,fromShape;
    Vector3 clothPoint,clothSpeed,clothAngles,clothVelocity;
    float clothHeading,clothYawRate,flutterTime,hemPitch;
    static readonly Vector3 Hem=V(.274f,-1.35f,-.457f);

    ClothTrack ReadTrack(Material m,string mode){
        float duration=rig.Duration(mode);
        rig.Sample(mode,0);
        int start=m.GetInteger(ClothA),step=m.GetInteger(ClothB)-start;
        rig.Sample(mode,duration);
        int end=m.GetInteger(ClothA);
        int intervals=step>0&&end>start&&(end-start)%step==0?(end-start)/step:0;
        return new ClothTrack{first=start,step=step,intervals=intervals,duration=duration};
    }

    void BindCloth(){
        foreach(var mr in rig.renderers){
            if(!mr.transform.IsChildOf(cape))continue;
            var material=mr.sharedMaterial;
            if(!material.IsKeywordEnabled("ATELIER_MOTION"))continue;
            flutter=ReadTrack(material,"idle");
            strike=ReadTrack(material,"action");
            rig.Sample("rest",0);
            if(flutter.Valid&&strike.Valid){
                cloth=mr;
                fabric=new MaterialPropertyBlock();
            }
            break;
        }
    }

    void ClothKeys(float dt,float agitation){
        if(!cloth)return;
        var track=samplePlaying?strike:flutter;
        if(!fabricStarted)flutterTime=sampleSeconds;
        flutterTime=Repeat(flutterTime+dt*(1+.87f*agitation),flutter.duration);
        float target=samplePlaying?sampleSeconds:flutterTime;
        bool switchTrack=samplePlaying!=wasPlaying||
            (samplePlaying&&Abs(target-clothTime)>1.24f&&dt<.067f);
        if(!fabricStarted||switchTrack){
            fromShape=lastShape;
            clothCross=fabricStarted?0:1;
            clothTime=target;
        }else if(samplePlaying){
            // Delayed motion of pleats after the wrists have changed direction.
            clothTime=Lerp(clothTime,target,Dmp(24+8*agitation,dt));
        }else clothTime=target;
        wasPlaying=samplePlaying;
        float key=Clamp01(clothTime/track.duration)*track.intervals;
        int i=(int)key,near=track.Frame(RoundToInt(key));
        float mix=key-i;
        int a=track.Frame(i),b=track.Frame(i+1);
        if(clothCross<1){
            clothCross=Min(1,clothCross+dt/.088f);
            a=fromShape;b=near;mix=Ease(clothCross);
        }
        lastShape=mix<.5f?a:b;
        cloth.GetPropertyBlock(fabric);
        fabric.SetInteger(ClothA,a);
        fabric.SetInteger(ClothB,b);
        fabric.SetFloat(ClothMix,mix);
        cloth.SetPropertyBlock(fabric);
    }

    // Constrain the trailing edge by rotating around the shoulder seam. This
    // changes no lengths, including on a sideways roll with an almost vertical seam.
    static float ClearHem(float pitch,Vector3 up,float clearance,float old,float step){
        float wanted=MoveTowardsAngle(old,pitch,step);
        float a=up.y*Hem.y+up.z*Hem.z,b=up.z*Hem.y-up.y*Hem.z;
        float amplitude=Sqrt(a*a+b*b);
        if(amplitude<.01f)return wanted;
        float limit=(clearance-Hem.x*up.x)/amplitude;
        if(limit<=-1)return wanted;
        float high=Atan2(b,a)*Rad2Deg;
        float arc=Acos(Min(limit,1))*Rad2Deg;
        float diff=DeltaAngle(high,pitch);
        float last=Clamp(DeltaAngle(high,old),-arc,arc);
        // Both limits can be valid. Stay on the same side of the forbidden
        // sector when the projected gravity vector reverses on a diagonal roll.
        if(Abs(diff)>arc&&last*diff<0&&Abs(last)>.1f*arc)diff=Sign(last)*arc;
        return high+Clamp(MoveTowards(last,diff,step),-arc,arc);
    }

    void Drape(Performance h,float dt,float t,float turn){
        float step=Clamp(dt,0,.0667f);
        Vector3 point=Pos;
        float heading=Az(chest.forward);
        if(!fabricStarted){
            clothPoint=point;clothHeading=heading;
        }
        Vector3 travel=XZ(point-clothPoint);
        bool jump=travel.sqrMagnitude>Sqr(.23f+step*23);
        Vector3 speed=step>.0001f&&!jump?Vector3.ClampMagnitude(travel/step,17):O;
        float rate=step>.0001f&&!jump?Clamp(DeltaAngle(clothHeading,heading)/step,-640,640):0;
        clothHeading=heading;clothPoint=point;
        Vector3 previousSpeed=clothSpeed;
        clothSpeed=VL(clothSpeed,speed,Dmp(16,step));
        clothYawRate=Lerp(clothYawRate,rate,Dmp(13,step));
        Vector3 acceleration=root.InverseTransformDirection(clothSpeed-previousSpeed)/Max(step,.001f);
        Vector3 air=root.InverseTransformDirection(clothSpeed);
        float inertia=Clamp(acceleration.z/32,-1,1);
        float spin=Clamp(clothYawRate/510,-1,1)*(1-current.tuck);
        float rush=Clamp01(air.magnitude/7);
        float agitation=Clamp01(.72f*rush+.49f*Abs(spin)+.4f*Abs(inertia)+current.tuck);
        ClothKeys(step,agitation);
        fabricStarted=true;

        float flutterRoll=Sin(t*2.35f+.79f*Sin(t*1.14f));
        Vector3 desired=V(18*rush+5*swift*walk+8*inertia+5*current.power+6*current.tuck-26*current.dead,
            -6*spin-2*turn-3*current.lag-1.6f*current.swirl,
            -1.5f*air.x-3*Clamp(acceleration.x/31,-1,1)-5*spin+1.6f*flutterRoll);
        // The hem carries on as the planted boot arrests the torso. Feed
        // the existing spring upstream of both seam and floor constraints.
        desired+=V(5.8f*stepLoad,-2.1f*stepSway,-1.7f*stepSway);
        // Closed-form damped oscillator, with enough overshoot to carry the
        // lower edge forward on braking. No integration error at low frame rates.
        const float decay=11,frequency=13;
        float fade=Exp(-decay*step),c=Cos(frequency*step),s=Sin(frequency*step)/frequency;
        Vector3 x=clothAngles-desired,v=clothVelocity;
        clothAngles=desired+fade*(x*c+(v+decay*x)*s);
        clothVelocity=fade*(v*c-(decay*v+(decay*decay+frequency*frequency)*x)*s);
        Vector3 bank=Vector3.ClampMagnitude(V(0,clothAngles.y,clothAngles.z),8.2f)*(1-.8f*current.tuck);
        Quaternion seamTurn=Q(0,bank.y,bank.z);
        var seam=V(0,1.554f,-.145f);
        Quaternion frame=chest.rotation*seamTurn;
        float pitch=Clamp(clothAngles.x,-34,41);
        if(current.tuck>.001f){
            // Only compensate about the transverse seam. Full inverse body
            // rotation on a side roll would pull one corner off the shoulder.
            Vector3 trail=Quaternion.Inverse(frame)*(-U*.72f-Front*.86f-h.evade*.43f);
            float weight=S(.025f,.79f,current.tuck)*S(.055f,.31f,trail.y*trail.y+trail.z*trail.z);
            pitch=LerpAngle(pitch,Atan2(-trail.z,-trail.y)*Rad2Deg-18.7f,weight);
        }
        float height=point.y-chest.TransformPoint(seam).y;
        Vector3 up=Quaternion.Inverse(frame)*U;
        pitch=ClearHem(pitch,up,height+.076f+.112f*current.tuck,hemPitch,1480*step);
        pitch=MoveTowardsAngle(hemPitch,pitch,2250*step);
        pitch=ClearHem(pitch,up,height+.055f-.139f*current.tuck,hemPitch,360);
        hemPitch=pitch;
        Quaternion q=seamTurn*Q(pitch);
        if(current.tuck>.001f){
            // Spend only the unused part of the seam's tilt range to clear
            // the ground when the hinge axis is nearly vertical.
            Vector3 edge=chest.rotation*q*Hem;
            if(edge.y<height+.055f){
                Vector3 axle=Vector3.Cross(edge,U);
                float inv=1/Hem.magnitude;
                float arc=Asin(Clamp((height+.055f)*inv,-1,1))-Asin(Clamp(edge.y*inv,-1,1));
                if(axle.sqrMagnitude>.00001f)
                    q=Quaternion.AngleAxis(Min(6.5f*current.tuck,arc*Rad2Deg),
                        chest.InverseTransformDirection(axle))*q;
            }
        }
        Put(cape,seam-q*seam,q);
    }
}
