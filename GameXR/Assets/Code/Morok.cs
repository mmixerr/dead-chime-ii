using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

// Gameplay owns root. The sampled skeleton, combat anchors and wounds all live below it.
public sealed partial class Morok
{
    public readonly Transform root,body,face,bell;
    public readonly AtelierRig rig;
    public readonly Limb[] arms=new Limb[2],legs=new Limb[2];
    readonly Limb[] hind=new Limb[2];
    readonly Transform[] n,edge=new Transform[2],orb=new Transform[2];
    readonly int chapter;
    readonly Vector3 maskOffset,heartOffset,coreOffset;
    public float size=1;
    public Vector3 Pos=>root.position;
    public Vector3 Front=>root.forward;
    public Vector3 Right=>root.right;
    public Vector3 Mask=>face.TransformPoint(maskOffset);
    public Vector3 Heart=>bell.TransformPoint(heartOffset);
    public Vector3 Core=>body.TransformPoint(coreOffset);
    public Vector3 Lunge=>VL(Mask,Heart,.52f);
    public Vector3 Shoulder(int s)=>arms[s>0?1:0].upper.position;
    public Vector3 Hip(int s)=>legs[s>0?1:0].upper.position;
    public Vector3 Claw(int i)=>lost[i]?CutPoint(i):edge[i].position;
    public Vector3 Foot(int i)=>legs[i].tip.position;
    public readonly bool[] lost=new bool[2];
    public int Intact=>2-(lost[0]?1:0)-(lost[1]?1:0);
    public sealed class WingDamage
    {
        public int ruin{get;private set;}
        public void Tear(int count){ruin=Max(ruin,Clamp(count,0,2));}
    }
    public readonly WingDamage[] wings={new WingDamage(),new WingDamage()};
    const int WingSamples=14;
    readonly Transform[,] rib=new Transform[2,WingSamples];
    static Limb Chain(Transform u,Transform l,Transform t){
        return new Limb{upper=u,lower=l,tip=t,a=Vector3.Distance(u.position,l.position),b=Vector3.Distance(l.position,t.position)};
    }
    public Morok(){
        chapter=Chapter.Level;
        root=Node(Chapter.BossName,null,V(1.88f,0,2.64f),Q(0,190),P.Actor);
        rig=new AtelierRig(chapter==1?"morok":chapter==2?"lich":"spine",root);
        n=rig.nodes;
        rig.Sample("rest",0);
        if(chapter==1){
            body=n[1];face=n[24];bell=n[64];
            maskOffset=V(0,-.045f,.395f);heartOffset=V(0,-.453f,.05f);coreOffset=V(0,.852f,.264f);
            for(int i=0;i<2;i++){
                int s=i*2-1,k=i*11+2;
                arms[i]=Chain(n[k],n[k+1],n[k+2]);
                edge[i]=Node("Острие когтя",n[k+2],Nail(s));
                for(int j=0;j<WingSamples;j++)rib[i,j]=Node("Ребро крыла",n[i==0?54:47],WingPoint(s,j));
                // Both feet belong to the same grounded pelvic mesh. These are sockets,
                // never a second visible skeleton.
                legs[i]=Chain(Node("Бедро",n[0],V(s*.4f,1.87f,-.1f)),
                    Node("Колено",n[0],i==0?V(-1.066f,1.31f,0):V(1.156f,1.435f,.58f)),
                    Node("Стопа",n[0],i==0?V(-1.62f,.165f,-.05f):V(1.8f,.165f,.53f)));
            }
        }else if(chapter==2){
            body=n[2];face=n[19];bell=n[42];
            maskOffset=V(0,-.01f,.097f);heartOffset=Z(.69f);coreOffset=V(0,.436f,.044f);
            for(int i=0;i<2;i++){
                int k=i==0?139:56,s=2*i-1;
                // The five fingers and the vambrace are siblings. The palm is baked into
                // the same group, so rotate their common shoulder and keep all seams closed.
                var hand=Node("Запястье",n[k+1],V(-.786f,-.311f,.584f));
                arms[i]=Chain(n[k+2],n[k+10],hand);
                edge[i]=orb[i]=n[k+58];
                legs[i]=Chain(Node("Бедро под мантией",n[228],X(s*.205f)),
                    Node("Складка",n[228],V(s*.29f,-.74f,.03f)),
                    Node("Подол",n[228],V(s*.466f,-1.628f,.134f)));
            }
        }else{
            body=n[1];face=n[3];
            // The paired ridges share the exposed organ. Its centre follows both halves.
            bell=Node("Ядро под надкрыльями",n[82]);
            maskOffset=V(0,.065f,.564f);heartOffset=O;coreOffset=V(0,.115f,.1f);
            for(int i=0;i<2;i++){
                int k=49+i*18,l=118+i*25;
                arms[i]=Chain(n[k],n[k+1],n[k+2]);
                edge[i]=Node("Режущая кромка",n[k+2],Sickle);
                legs[i]=Chain(n[l],n[l+4],n[l+8]);
                hind[i]=Chain(n[l+12],n[l+16],n[l+20]);
            }
            InitTarsi();
            FollowVault();
            InitVeil();
        }
        InitMotion();EquipCrown();
    }
    public void BuildZones(List<Zone> zones,out Zone skull,out Zone heart,out Zone chestZone){
        Zone Add(Transform tr,Part p,float r,Vector3 l,int s=0){
            var v=new Zone(tr,p,r,l,s);zones.Add(v);return v;
        }
        void Segment(Transform bone,Transform next,Part part,int s,float a,float b){
            var delta=bone.InverseTransformPoint(next.position);
            Add(bone,part,a,delta*.22f,s);
            Add(bone,part,b,delta*.7f,s);
        }
        void LimbZones(Limb leg,int s){
            Segment(leg.upper,leg.lower,Part.Leg,s,.285f,.242f);
            Segment(leg.lower,leg.tip,Part.Leg,s,.238f,.209f);
            Add(leg.tip,Part.Leg,.248f,V(-.067f,-.116f,.048f),s);
        }
        skull=Add(face,Part.Mask,chapter==1?.596f:chapter==2?.314f:.778f,maskOffset);
        heart=Add(bell,Part.Bell,chapter==1?.353f:chapter==2?.273f:.475f,heartOffset);
        chestZone=Add(body,Part.Torso,chapter==1?.797f:chapter==2?.473f:.827f,coreOffset);
        if(chapter==1){
            Add(n[25],Part.Mask,.372f,V(0,-.045f,.27f));
            Add(n[0],Part.Torso,.637f,V(0,1.842f,-.055f));
        }else if(chapter==2){
            Add(n[26],Part.Mask,.257f,Y(.344f));
            Add(n[228],Part.Torso,.486f,V(0,-.195f,0));
            Add(n[228],Part.Torso,.528f,V(0,-.88f,.055f));
        }else{
            Add(n[2],Part.Torso,.707f,Z(.48f));
            Add(n[82],Part.Torso,.931f,V(0,-.093f,-1.048f));
            Add(n[82],Part.Torso,.62f,V(0,-.188f,-1.982f));
        }
        for(int i=0;i<2;i++){
            int s=2*i-1;
            var arm=arms[i];var leg=legs[i];
            if(chapter==1){
                Add(body,Part.Torso,.452f,V(s*.526f,1.263f,.348f),s);
                Segment(arm.upper,arm.lower,Part.Arm,s,.388f,.343f);
                Segment(arm.lower,arm.tip,Part.Arm,s,.364f,.287f);
                Add(arm.tip,Part.Claw,.462f,V(0,-.276f,.226f),s);
                Add(edge[i],Part.Claw,.388f,V(0,.101f,-.075f),s);
                Segment(leg.upper,leg.lower,Part.Leg,s,.371f,.313f);
                Segment(leg.lower,leg.tip,Part.Leg,s,.277f,.23f);
                Add(leg.tip,Part.Leg,.367f,Z(.114f),s);
                for(int j=0;j<WingSamples;j++)Add(rib[i,j],Part.Wing,j==7?.291f:j==6?.493f:.638f,O,s);
            }else if(chapter==2){
                Add(n[i==0?207:124],Part.Torso,.319f,V(s*.13f,0,0),s);
                Segment(arm.upper,arm.lower,Part.Arm,s,.259f,.225f);
                Segment(arm.lower,arm.tip,Part.Arm,s,.185f,.204f);
                Add(arm.tip,Part.Claw,.26f,O,s);
                Add(orb[i],Part.Claw,.209f,O,s);
                Add(leg.tip,Part.Leg,.375f,Y(.148f),s);
            }else{
                Add(n[5+23*i],Part.Mask,.313f,V(-.074f,-.292f,.575f),s);
                Add(n[48+18*i],Part.Torso,.49f,V(-.755f,2.054f,.348f),s);
                Segment(arm.upper,arm.lower,Part.Arm,s,.289f,.234f);
                Segment(arm.lower,arm.tip,Part.Arm,s,.339f,.348f);
                Add(arm.tip,Part.Claw,.425f,V(-.215f,.02f,.087f),s);
                Add(arm.tip,Part.Claw,.427f,V(-.389f,-.592f,.43f),s);
                Add(arm.tip,Part.Claw,.373f,V(-.23f,-1.198f,.661f),s);
                Add(arm.tip,Part.Claw,.312f,V(.105f,-1.641f,.91f),s);
                Add(arm.tip,Part.Claw,.23f,V(.626f,-1.826f,1.055f),s);
                Add(n[84+14*i],Part.Wing,.613f,V(-.651f,-.368f,-.579f),s);
                Add(n[84+14*i],Part.Wing,.677f,V(-.721f,-.581f,-1.672f),s);
                LimbZones(leg,s);LimbZones(hind[i],s);
            }
        }
    }
}
