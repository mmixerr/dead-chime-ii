using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    // Each second-side parent has negative X scale. These points and the joint
    // rotations below are in the common, pre-mirror frame of the authored mesh.
    static readonly Vector3 Sickle=V(.899f,-1.828f,1.119f);
    static readonly int FadeId=Shader.PropertyToID("_BossFade");
    MaterialPropertyBlock veil;
    float lastFade;
    void InitVeil(){veil=new MaterialPropertyBlock();}
    void Veil(float value){
        if(Abs(value-lastFade)<.001f&&!(value==0&&lastFade!=0))return;
        lastFade=value;
        foreach(var mr in rig.renderers){
            mr.GetPropertyBlock(veil);
            veil.SetFloat(FadeId,value);
            mr.SetPropertyBlock(veil);
        }
    }
    void FollowVault(){
        var local=V(-.196f,.81f,.583f);
        bell.position=VL(n[88].TransformPoint(local),n[102].TransformPoint(local),.5f);
    }
    struct Tarsus
    {
        public Limb bones;
        public Vector3 hip,knee,ankle,rest,pin;
        public float upper,lower;
        public bool planted;
    }
    readonly Tarsus[] tarsi=new Tarsus[4];
    void InitTarsi(){
        for(int i=0;i<4;i++){
            var leg=i<2?legs[i]:hind[i-2];
            Vector3 a=leg.lower.localPosition-leg.upper.localPosition;
            Vector3 b=leg.tip.localPosition-leg.lower.localPosition;
            tarsi[i]=new Tarsus{bones=leg,hip=body.InverseTransformPoint(leg.upper.position),
                knee=a,ankle=b,rest=leg.tip.localPosition,upper=a.magnitude,lower=b.magnitude};
            leg.a=a.magnitude;leg.b=b.magnitude;
        }
    }
    // Ease into the two physical stops of the raptorial arm. A hard reach
    // clamp makes the elbow open abruptly as the wrist passes the outer limit.
    static Vector3 HunterReach(Vector3 end,Vector3 rest,float a,float b){
        float min=Abs(a-b)+.313f,max=a+b-.038f;
        float span=end.magnitude;
        if(span<.0001f)return rest.normalized*min;
        float reach=min+SoftStop(span-min,.137f)-SoftStop(span-max,.32f);
        return end*(reach/span);
    }
    // Three claws and a rear spur per tarsus. During the backward kick of a
    // pounce the innermost claw becomes the contact, not the lateral one.
    static float TarsusHeight(Quaternion rotation,bool rear){
        var up=Quaternion.Inverse(rotation)*U;
        float Depth(float x,float y,float z)=>-(x*up.x+y*up.y+z*up.z);
        if(rear)return Max(Max(Depth(-.452f,-.305f,-.079f),Depth(-.408f,-.305f,-.330f)),
            Max(Depth(-.173f,-.305f,-.425f),Depth(.152f,-.288f,.123f)));
        return Max(Max(Depth(-.429f,-.314f,.161f),Depth(-.341f,-.314f,.399f)),
            Max(Depth(-.092f,-.314f,.449f),Depth(.127f,-.297f,-.148f)));
    }
    void PlaceTarsi(Motion m){
        // The middle and hind pairs are true sibling chains in the source. Re-solve
        // their knees after the crossfade so the trochanters cannot leave the sockets.
        float run=m.bound?Window(.325f,.43f,.632f,.797f,m.u):
            m.sky?Max(Window(.106f,.183f,.331f,.404f,m.u),Window(.54f,.617f,.76f,.847f,m.u)):0;
        for(int j=0;j<tarsi.Length;j++){
            ref var k=ref tarsi[j];
            int i=j&1;
            var leg=k.bones;
            var space=leg.upper.parent;
            var h=space.InverseTransformPoint(body.TransformPoint(k.hip));
            float stagger=(j>=2?.5f:0)+.5f*i;
            float phase=Repeat(gait+stagger,1);
            float swing=S(.546f,1,phase);
            float step=(.5f-Min(phase/.546f,1)+swing)*1.273f;
            float lift=.423f*Sin(PI*swing);
            var p=k.rest;
            var stride=space.InverseTransformVector(root.TransformVector(travel));
            p+=(stride*step+Y(lift))*m.walk;
            // Keep the loaded foot still in world space even during a sidestep or yaw.
            if(m.walk>.1f&&phase<.546f&&run<=0){
                if(!k.planted){k.pin=space.TransformPoint(p);k.planted=true;}
                var pinned=space.InverseTransformPoint(k.pin);
                p+=Vector3.ClampMagnitude(pinned-p,.363f)*m.walk*S(.546f,.476f,phase);
            }else k.planted=false;
            float scuttle=Sin(Tau*((m.sky?8:6)*m.u+i*.5f+(j>=2?.5f:0)));
            p+=V(-.192f*run,.305f*Max(0,scuttle)*run,.53f*scuttle*run);
            if(m.rage){
                // Diagonal pairs catch the backwards lurch at the phase change.
                float pull=Window(.135f,.234f,.604f,.72f,m.u);
                float pace=Repeat(S(.17f,.68f,m.u)*1.69f+stagger,1);
                float pick=S(.537f,1,pace);
                p+=V(-.102f,.316f*Sin(PI*pick),.772f*(Min(pace/.537f,1)-pick-.5f))*pull;
            }
            float pain=kneeSnap[j].Value;
            float twitch=m.tail*Sin(m.u*38+j*1.52f);
            p+=V(-.215f*m.drop-.24f*m.death+.092f*pain+.153f*twitch,
                .154f*Max(0,pain)+.094f*Max(0,twitch),(j>=2?-.22f:.24f)*m.drop);
            var rotation=Q(24*lift*m.walk+12*run*scuttle+7*twitch,0,6*m.death+5*pain);
            p.y=Max(p.y,TarsusHeight(rotation,j>=2)+.0005f);
            var target=h+Vector3.ClampMagnitude(p-h,k.upper+k.lower-.008f);
            var knee=Limb.Knee(h,target,k.knee+Y(.182f),k.upper,k.lower);
            leg.upper.SetLocalPositionAndRotation(h,Quaternion.FromToRotation(k.knee,knee-h));
            leg.lower.SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(k.ankle,target-knee));
            leg.tip.SetLocalPositionAndRotation(target,rotation);
            leg.end=leg.tip.position;leg.bend=leg.lower.position;
        }
    }
    // A long curved blade can touch down at its belly before the point. Solve in the
    // femur's frame so reflected arms use exactly the same mechanical stop.
    void SupportSickle(int i){
        if(lost[i])return;
        Transform tip=arms[i].tip;
        Matrix4x4 frame=tip.parent.localToWorldMatrix;
        Vector3 up=V(frame.m10,frame.m11,frame.m12);
        Quaternion q=tip.localRotation;
        var point=q*Sickle;
        var belly=q*V(.096f,-1.902f,.883f);
        var heel=q*V(-.406f,-1.503f,.618f);
        var midTooth=q*V(.393f,-1.895f,1.004f);
        var outerTooth=q*V(.569f,-1.903f,1.053f);
        if(Vector3.Dot(midTooth,up)<Vector3.Dot(point,up))point=midTooth;
        if(Vector3.Dot(outerTooth,up)<Vector3.Dot(point,up))point=outerTooth;
        if(Vector3.Dot(belly,up)<Vector3.Dot(point,up))point=belly;
        if(Vector3.Dot(heel,up)<Vector3.Dot(point,up))point=heel;
        float offset=Vector3.Dot(up,point),target=.027f-tip.position.y;
        if(offset>=target)return;
        float lever=point.magnitude*up.magnitude;
        float angle=Asin(Clamp(target/lever,-1,1))-Asin(Clamp(offset/lever,-1,1));
        Vector3 axis=Vector3.Cross(point,up);
        if(axis.sqrMagnitude>.00001f)tip.localRotation=Quaternion.AngleAxis(angle*Rad2Deg,axis)*q;
    }
    void AnimateHunter(Motion m,float dt){
        float u=m.u,t=m.t,down=m.drop,dead=m.death;
        float fade=m.sky?.67f*Window(.12f,.189f,.379f,.46f,u):0;
        Veil(m.sky?fade:MoveTowards(lastFade,0,dt*6.4f));
        float hold=m.toll?Window(.014f,.118f,.223f,.314f,u):0;
        float reveal=m.toll?Window(.226f,.309f,.631f,.742f,u):m.sky?Window(.251f,.34f,.55f,.608f,u):0;
        float pounce=m.bound?Window(.364f,.468f,.625f,.801f,u):
            m.sky?Window(.538f,.628f,.733f,.896f,u):0;
        float stalk=m.bound?Window(.03f,.177f,.318f,.456f,u):m.sky?Window(.067f,.165f,.284f,.381f,u):0;
        float sweep=m.hook?Window(.083f,.332f,.631f,.84f,u):0;
        float slash=S(.345f,.635f,u);
        float smash=m.hammer?Window(.104f,.359f,.632f,.881f,u):0;
        float drive=S(.401f,.54f,u);
        float pulse=m.hammer?Bump(.508f,.55f,.692f,u):m.toll?Bump(.634f,.72f,.868f,u):0;
        float walk=m.walk,life=1-dead;
        float sway=Sin(m.beat)*walk,side=m.side;
        float watch=m.phase*(1-Max(reveal,Max(hold,pounce)));
        float stalkBeat=watch*(.5f+.5f*Sin(23*m.pulse));
        float rattle=m.rage?Sin(66*Max(0,u-.336f))*Window(.31f,.369f,.651f,.845f,u):0;
        // The shell compresses first, then the abdomen tips up behind the bowed
        // prothorax. The moving luminous vault clears the head on a frontal shot.
        body.localPosition+=V(.091f*sway+.126f*m.turn,
            -.079f*walk-.061f*Cos(2*m.beat)*walk-.203f*hold-.244f*stalk-.145f*pounce-.15f*pulse
            +.181f*m.call-.085f*m.shock+.133f*m.jolt-.482f*down-.117f*dead
            -.2f*m.gather+.169f*m.burst-.049f*stalkBeat+.082f*Max(0,m.bounce),
            .187f*pounce-.162f*m.hurt-.266f*m.jolt-.192f*hold+.135f*down);
        float yaw=side*sweep*(21-44*slash)+m.turn*9+4*sway;
        float pitch=6*hold+6*pulse+4*stalk-8*m.hurt-12*m.jolt-7*m.call+3*dead-5*m.torso+7*m.gather-6*m.burst+2*m.bounce;
        AddRot(body,pitch,yaw,-m.veer+4*sway+7*m.turn+side*(dead*4+5*m.tail));
        float bow=(30.5f-9*S(.37f,.267f,u))*reveal;
        AddRot(n[2],bow-6*m.call-5*smash*(1-drive)-4*down,-.21f*yaw,side*3*sweep);
        AddRot(n[82],32*reveal+6*m.call-5*hold-4*down+8*m.burst-8*m.weak-5*m.tail,-.37f*yaw,-4*m.turn);
        AddRot(face,-pitch*.44f-9*m.head-15*reveal-8*down+9*dead-4*m.bounce,-.55f*yaw,6*m.turn+3*rattle);
        if(m.collapse)YieldToBlade(m,body,body);
        if(down>0)GroundHunter();
        for(int i=0;i<2;i++){
            int s=2*i-1,k=i*23,l=i*14;
            float flutter=Sin(4.29f*t+s)*life;
            float breakAway=wingPain[i];
            var cover=n[84+l];var ridge=n[88+l];
            if(m.toll||m.sky){
                // During Toll the authored anticipation would already start opening
                // the elytra. Retime both their hinges and the underside as a pair.
                float open=reveal;
                cover.localRotation=Q(32*open,42*open,-40*open+flutter);
                var p=ridge.localPosition;
                p.y=1.362f+.73f*open;
                p.z=-1.41f+.205f*open;
                ridge.localPosition=p;
            }
            if(m.rage){
                // First the near plate rises, then its partner snaps back past it.
                float delay=.039f*s*side;
                float lift=Window(.179f+delay,.306f+delay,.51f+delay,.762f+delay,u);
                cover.localRotation=Q(38*lift,49*lift,-43*lift+7*rattle*s);
                var level=ridge.localPosition;level.y=1.362f+.362f*lift;
                ridge.localPosition=level;
            }
            float plateLag=m.tail*(1+.32f*s)+.67f*m.bounce;
            AddRot(cover,6*m.call+9*breakAway+8*down+8*plateLag+4*stalkBeat,
                6*breakAway+8*down+4*watch-8*m.weak,-9*breakAway-13*down+3*dead-9*plateLag);
            AddRot(ridge,2*breakAway+8*m.weak,0,-2*breakAway+4*m.weak);
            float gap=13*m.call+5*reveal+6*pounce+7*m.head+7*dead+12*m.burst+8*rattle+8*stalkBeat;
            AddRot(n[5+k],-gap*.26f,-gap+2*flutter,0);
            AddRot(n[9+k],4*flutter,-gap*.71f);
            AddRot(n[11+k],-5*pounce,-gap*.53f,5*flutter);
            AddRot(n[12+k],6*flutter-5*dead,9*down);
            AddRot(n[15+k],14*stalk+26*down,-3*flutter,5*down);
            AddRot(n[16+k],-8*flutter+16*dead+11*m.tail+8*headSnap.Value,9*stalk+10*stalkBeat,4*flutter+12*rattle);

            var arm=arms[i];
            float pain=armPain[i],loss=lost[i]?S(0,.381f,brokenTime[i]):0;
            float flinch=lost[i]?Bump(.015f,.132f,.44f,brokenTime[i]):0;
            AddRot(arm.upper,-11*pain-21*flinch+8*loss+7*hold,12*loss-6*hold,6*pain);
            AddRot(arm.lower,-13*loss-9*flinch,8*loss,-12*loss);
            AddRot(arm.tip,-19*reveal-11*stalk+4*flutter-13*pain,4*hold,5*hold);
            AddRot(arm.upper,-14*m.burst+8*m.gather,12*m.gather-8*m.burst,-7*m.echo);
            AddRot(arm.lower,9*gripSnap[i].Value+8*m.burst,0,-5*m.gather);
            AddRot(arm.tip,-10*watch-8*stalkBeat-4*m.gather-23*m.burst-9*rattle,
                5*gripSnap[i].Value,12*gripSnap[i].Value);
            if(m.hook){
                if(s==side){
                    // Rake across the front, then draw the sickle clear past the opposite flank.
                    Vector3 goal=Bez(V(s*2.88f,2.88f,1.967f),V(-s*.532f,1.135f,5.973f),V(-s*1.816f,.41f,2.387f),slash);
                    Strike(i,goal,V(s*(.19f-1.66f*slash),-.955f-.46f*slash,1.11f+.655f*Sin(PI*slash)),
                        V(.77f*s,-.69f,.06f),-10+15*slash,sweep);
                }else{
                    // Keep the second blade outside the striking arc.
                    arm.upper.localRotation=Quaternion.Slerp(arm.upper.localRotation,Q(-12,-9,-9),sweep);
                    arm.lower.localRotation=Quaternion.Slerp(arm.lower.localRotation,Q(7,3,7),sweep);
                    arm.tip.localRotation=Quaternion.Slerp(arm.tip.localRotation,Q(-17,5,0),sweep);
                }
            }
            if(smash>0){
                var goal=Bez(V(s*2.07f,3.56f,2.512f),V(s*1.35f,2.81f,5.166f),V(s*.83f,.104f,3.558f),drive);
                Strike(i,goal,V(-s*.77f,.963f-2.74f*drive,1.37f),V(.29f*s,-1,-.38f),9-9*drive,smash);
            }
            if(pounce>0){
                Strike(i,V(s*.734f,.843f,4.114f),V(-s*.819f,-.869f,1.873f),V(.316f*s,-.8f,-.4f),4,pounce);
            }
            if(down>0){
                // Without a sickle, plant the cut end of the forearm. The normal
                // strike solver skips these arms, leaving the elbow below the floor.
                if(lost[i])Strike(i,V(s*(1.68f+.54f*dead),.191f,1.94f-.24f*dead),
                    -U,V(s,.26f,-.46f),0,down*loss,true);
                else Strike(i,V(s*(1.847f+1.414f*dead),.126f,3.04f-.526f*dead),
                    V(s*(-.26f+1.29f*dead),-1.2f+.49f*dead,1.41f),V(.16f*s,-.65f+.71f*dead,-.328f-.22f*dead),4*dead,down);
            }
        }
    }
}
