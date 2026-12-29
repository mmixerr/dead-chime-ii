using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    // The lich's arm is a whole shoulder batch. The other two rigs have independent
    // distal groups. Never reparent the original nodes or edit shared geometry.
    public Transform SeverGroup(int i)=>chapter==2?n[i==0?139:56]:arms[i].tip;
    public Vector3 CutPoint(int i)=>SeverGroup(i).position;
    public void Sever(int i){
        lost[i]=true;
        brokenTime[i]=0;
        SeverGroup(i).gameObject.SetActive(false);
    }
    public void ExtinguishOrb(int i){
        if(chapter==2)orb[i].gameObject.SetActive(false);
    }
}

public sealed partial class Chime
{
    // The blade's intersegmental ball encloses its pivot. The exposed face
    // follows the shoulder of that ball, in the mirrored blade's own frame.
    static readonly Vector3 SickleSeam=V(.62f,-.72f,-.163f).normalized;
    const float SickleInset=.252f;
    const float SickleRadius=.19f;

    sealed class Rupture
    {
        public float stress,spray,age,bleed;
        public Transform fallen,stump,fragmentFace;
        public Vector3 velocity,spin;
        public Quaternion rest;
        public bool settled;
        readonly Vector3[] hull=new Vector3[13];
        Vector3[] capHull;
        public void AddFace(Transform cap,Carve shape){
            // The procedural fracture is small. Its rods can be the lowest
            // points, so retain their exact positions in the tumbling frame.
            var frame=fallen.worldToLocalMatrix*cap.localToWorldMatrix;
            capHull=new Vector3[shape.pos.Count];
            for(int j=0;j<capHull.Length;j++)capHull[j]=frame.MultiplyPoint3x4(shape.pos[j]);
        }
        public void Hull(Transform source,Vector3 centre,int chapter,int s,Morok actor){
            // A small support hull around the sculpt, relative to its centre of mass.
            // Its long axis tumbles with the detached part instead of bouncing a sphere.
            void Point(int j,float x,float y,float z){
                var local=V(x,y,z);
                if(chapter==1)local=actor.GripPoint(s,local);
                hull[j]=source.TransformPoint(local)-centre;
            }
            if(chapter==1){
                Point(0,0,.19f,0);Point(1,0,0,-.197f);
                Point(2,.493f,-.351f,.31f);Point(3,-.493f,-.315f,.32f);
                Point(4,-s*.216f,-1.061f,.852f);Point(5,s*.51f,-.712f,.581f);
                Point(6,-.257f*s,-.794f,.448f);Point(7,0,-.635f,.766f);
                Point(8,-s*.456f,-.246f,.454f);Point(9,0,-.174f,.53f);
                Point(10,.034f*s,-.823f,.486f);Point(11,.265f*s,-.747f,.407f);
                Point(12,.032f*s,-.828f,.493f);
            }else if(chapter==2){
                Point(0,0,.165f,.03f);Point(1,0,0,-.189f);
                Point(2,s*.647f,-.371f,.23f);Point(3,s*.267f,-.477f,.318f);
                Point(4,s*.357f,-.628f,.025f);Point(5,s*.5f,-.452f,-.076f);
                Point(6,s*.153f,-.31f,-.218f);Point(7,s*.221f,.035f,.206f);
                Point(8,s*.938f,-.2f,.809f);Point(9,s*.797f,-.41f,.59f);
                Point(10,s*.114f,-.931f,-.021f);
            }else{
                Point(0,0,.345f,-.324f);Point(1,-.501f,.693f,-.347f);
                Point(2,-.81f,-.671f,.21f);Point(3,-.313f,-1.588f,.612f);
                Point(4,.899f,-1.828f,1.119f);Point(5,-.137f,-1.821f,.781f);
                Point(6,.024f,-.497f,.642f);Point(7,.286f,-.225f,.114f);
                Point(8,-.321f,-.117f,.114f);Point(9,-.73f,-.093f,-.30f);
            }
        }
        public float Ground(Quaternion rotation){
            float bottom=0;
            var up=Quaternion.Inverse(rotation)*U;
            for(int j=0;j<hull.Length;j++)bottom=Min(bottom,Vector3.Dot(up,hull[j]));
            for(int j=0;j<capHull.Length;j++)bottom=Min(bottom,Vector3.Dot(up,capHull[j]));
            return .014f-bottom;
        }
    }
    readonly Rupture[] wounds={new Rupture(),new Rupture()};
    static int SpillColor=>Chapter.Level==1?0x921315:Chapter.Level==2?0x6dcdf8:0xb8c656;

    // Only the two fresh fracture surfaces are generated. Both sides of the break
    // are capped, with the local Y axis pointing out of the severed joint.
    static float FractureRadius=>Chapter.Level==1?.207f:Chapter.Level==2?.155f:SickleRadius;
    static Carve FractureShape(){
        float radius=FractureRadius;
        int kind=Chapter.Level;
        int flesh=SpillColor;
        int pale=kind==1?0xe1906a:kind==2?0xc1f5ff:0xabc77b;
        var cut=new Carve();
        cut.M(kind==2?P.silver:P.blood,flesh);
        cut.Ball(O,V(radius,radius*.491f,radius),17);
        for(int j=0;j<13;j++){
            float a=Tau*j/13;
            var p=Rad(a,radius*.688f);
            var q=p*(.917f+.128f*Cos(a*4))+Y(radius*(.554f+.232f*Cos(a*5)));
            cut.M(kind==2?P.bright:P.scar,j%3==0?pale:flesh);
            cut.Curve(p,VL(p,q,.6f)+Rad(a+.91f,radius*.175f),q,radius*.214f,radius*.026f,5,5);
        }
        cut.M(kind==2?P.bright:P.ivory,pale);
        foreach(int sign in Both){
            var p=X(sign*radius*.26f);
            cut.Rod(p,p+Y(radius*(.951f+.186f*sign))+Z(radius*.14f),radius*.198f,radius*.053f,8);
        }
        return cut;
    }
    static Transform Fracture(Transform parent,Vector3 point,Vector3 normal,Rupture part=null){
        var shape=FractureShape();
        var tr=shape.Finish(parent,"Излом",parent.InverseTransformPoint(point),I,P.Actor);
        tr.localRotation=Quaternion.FromToRotation(U,parent.InverseTransformVector(normal).normalized);
        part?.AddFace(tr,shape);
        return tr;
    }

    static Transform Shed(Morok actor,Transform source,Rupture w,Vector3 centre,int sign,out Transform clone){
        var holder=Node("Отсечённый фрагмент",null,centre,I,P.Actor);
        clone=Object.Instantiate(source,holder,false);
        // Keep the handedness of the Hunter's mirrored gorget after detachment.
        var forward=source.TransformVector(F);
        var up=source.TransformVector(U);
        var orientation=Quaternion.LookRotation(forward,up);
        clone.SetPositionAndRotation(source.position,orientation);
        clone.localScale=V(Vector3.Dot(source.TransformVector(Rt),orientation*Rt),up.magnitude,forward.magnitude);
        clone.gameObject.SetActive(true);
        var before=source.GetComponentsInChildren<MeshRenderer>(true);
        var after=clone.GetComponentsInChildren<MeshRenderer>(true);
        var props=new MaterialPropertyBlock();
        // Keep cuts from the killing blow, but freeze the grip morph and never
        // let a later stealth pass make a severed sickle disappear.
        for(int j=0;j<after.Length;j++){
            before[j].GetPropertyBlock(props);
            var mat=before[j].sharedMaterial;
            if(mat.IsKeywordEnabled("ATELIER_MOTION")){
                props.SetInteger("_PoseA",mat.GetInteger("_PoseA"));
                props.SetInteger("_PoseB",mat.GetInteger("_PoseB"));
                props.SetFloat("_PoseT",mat.GetFloat("_PoseT"));
            }
            props.SetFloat("_BossFade",0);
            after[j].SetPropertyBlock(props);
        }
        // The mirrored arm has a nonuniformly scaled parent. The independent
        // clone loses that shear, so measure the supports on the actual clone.
        w.Hull(clone,centre,Chapter.Level,sign,actor);
        float angle=rnd(-180,180);
        var flat=Chapter.Level==1?Q(-49,angle):Chapter.Level==2?Q(-13,angle,24*sign):Q(-58,angle);
        w.rest=flat*Quaternion.Inverse(clone.rotation);
        return holder;
    }
    // The audit exercises this same stress threshold and the actual detached renderers
    // on a separate rig. Sound, particles and changes of AI state stay in Trauma.
    static bool BreakJoint(Morok target,Rupture[] tracks,Zone z,Vector3 p,Vector3 direction,Damage cause,float amount,
        out Vector3 cut,out Vector3 outwards){
        cut=outwards=O;
        target.React(z,amount,p,direction,cause);
        if(z.sign==0||(z.part!=Part.Claw&&z.part!=Part.Arm))return false;
        int i=z.sign>0?1:0;
        if(target.lost[i])return false;
        var limb=target.arms[i];
        var w=tracks[i];
        bool low=z.parent==limb.lower||z.part==Part.Claw;
        bool cleave=cause==Damage.Heavy||cause==Damage.Tear;
        bool bladeHit=cleave||cause==Damage.Swing||cause==Damage.Return;
        w.stress+=amount*(low?1:.51f)*(cleave?1.55f:1);
        if(!low||!bladeHit||w.stress<(cleave?131:181))return false;
        int chapter=Chapter.Level;
        var group=target.SeverGroup(i);
        cut=group.position;
        var centre=chapter==1?group.TransformPoint(V(0,-.357f,.342f)):
            chapter==2?VL(limb.lower.position,limb.tip.position,.27f):
            group.TransformPoint(V(-.235f,-.587f,.391f));
        var normal=chapter==2?(limb.lower.position-cut).normalized:(cut-limb.lower.position).normalized;
        target.ExtinguishOrb(i);
        w.fallen=Shed(target,group,w,centre,z.sign,out var clone);
        if(chapter==3){
            var joint=clone.TransformPoint(SickleSeam*SickleInset);
            w.fragmentFace=Fracture(clone,joint,clone.TransformVector(SickleSeam),w);
        }else w.fragmentFace=Fracture(w.fallen,cut,-normal,w);

        var socket=group.parent;
        if(chapter==2){
            // The pauldron stays with the torso. Anchor the fracture and its
            // particle origin to its underside, clear of the solid enamel.
            socket=target.rig.nodes[i==0?207:124];
            var rim=V(z.sign*.4f,-.49f,.07f).normalized;
            cut=socket.TransformPoint(V(.008f*z.sign,-.03f,.02f)+rim*.104f);
            normal=socket.TransformVector(rim).normalized;
        }
        w.stump=Fracture(socket,cut,normal);
        target.Sever(i);
        outwards=(direction.normalized+target.Right*(.59f*z.sign)+target.Front*.32f).normalized;
        w.velocity=Y(3.12f)+outwards*2.83f;
        w.velocity.y=Clamp(w.velocity.y,2.426f,5.31f);
        w.spin=V(243,182*z.sign,145)*(chapter==3?.69f:1);
        w.bleed=chapter==2?3.5f:6.6f;
        return true;
    }
    void Trauma(Zone z,Vector3 p,Vector3 direction,Damage cause,float amount){
        if(z.mob!=null||won)return;
        if(!BreakJoint(beast,wounds,z,p,direction,cause,amount,out var cut,out var outwards))return;
        int chapter=Chapter.Level;
        Cue(Sound.Crack,cut,1.321f);
        Cue(Sound.Roar,beast.Mask,1.15f);
        Blood(cut,outwards,1.38f,78);
        for(int j=0;j<14;j++)
            Fragment(j%5==1?2:j%2==1?1:4,cut,outwards+Random.insideUnitSphere,rnd(.049f,.169f),rnd(1.71f,3.54f),7);
        if(!executeReady&&m.act!=Hunt.Down&&m.act!=Hunt.Die){
            StaggerBoss(2.43f);
            Say(chapter==1?"Когти Морока отсечены":chapter==2?"Рука Измора отсечена":"Коса Хищника отсечена",2.01f);
        }
        Kick(.824f,1.74f);
        hitStop=Max(hitStop,.092f);slow=Max(slow,.463f);
    }

    void InjuryTick(float dt)=>AdvanceRuptures(wounds,dt,true);
    void AdvanceRuptures(Rupture[] tracks,float dt,bool feedback){
        for(int j=0;j<tracks.Length;j++){
            var w=tracks[j];
            if(!w.fallen)continue;
            w.bleed-=dt;w.spray-=dt;w.age+=dt;
            if(feedback&&w.bleed>0&&w.spray<=0){
                float power=Clamp01(w.bleed/(Chapter.Level==2?3.5f:6.6f));
                float pulse=.51f+.49f*Sin(w.age*11);
                w.spray=.041f+(1-power)*.214f;
                var dir=w.stump.TransformVector(U).normalized*(.83f+2.42f*power*pulse);
                for(int i=0;i<3;i++){
                    var d=Emit(2,w.stump.position,dir+Random.insideUnitSphere*.67f,.037f*(1.1f+i*.17f),1.46f,SpillColor,.24f,11.3f,.03f);
                    d.drop=i==0&&Chapter.Level==1;
                }
            }
            if(w.settled)continue;
            var tr=w.fallen;
            var speed=w.velocity-Y(13.71f*dt);
            Vector3 next=tr.position+speed*dt;
            var constrained=limit(next,Chapter.Level==3?1.07f:.62f);
            var sep=XZ(constrained-next);
            if(sep.sqrMagnitude>.000001f)speed=Vector3.Reflect(speed,sep.normalized)*.49f;
            next=constrained;
            Quaternion spin=Quaternion.Euler(w.spin*dt)*tr.rotation;
            float settle=S(.27f,.965f,w.age)*S(1.76f,.23f,next.y);
            spin=Quaternion.Slerp(spin,w.rest,Dmp(14*settle,dt));
            float floor=w.Ground(spin);
            if(next.y<floor){
                next.y=floor;
                if(feedback&&speed.y<-.93f){
                    Cue(Sound.Drop,next,.77f);
                    Splash(XZ(next),.89f,XZ(speed)*.34f,42);
                    Fresco.Wave(next,.98f);
                }
                speed=Vector3.Scale(speed,V(.74f,-.21f,.74f));
                w.spin*=.48f;
                if(speed.y<.34f&&w.age>.58f){
                    w.settled=true;
                    spin=w.rest;next.y=w.Ground(spin);
                    if(feedback)Decal(4,XZ(next),U,.811f,.88f,SpillColor,.117f,.91f,128);
                }
            }
            tr.SetPositionAndRotation(next,spin);
            w.velocity=speed;
        }
    }
}
