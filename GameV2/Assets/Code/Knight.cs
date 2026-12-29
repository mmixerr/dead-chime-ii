using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    public readonly AtelierRig rig;
    public readonly Transform root,motion,pelvis,chest,head,sword,gun,cape;
    public readonly Limb[] arms=new Limb[2],legs=new Limb[2];
    public int footfalls;
    public Vector3 leftGrip,rightGrip;
    public Quaternion bladeAngle,gunAngle;
    public Vector3 Pos=>root.position;
    public Vector3 Front=>root.forward;
    public Vector3 Right=>root.right;
    public Vector3 Eye=>head.position;
    public Vector3 Tip=>sword.TransformPoint(Z(Arsenal.Tip));
    public Vector3 Muzzle=>barrel.TransformPoint(Z(.694f));
    public Vector3 RH=>arms[1].end;
    public Vector3 LH=>arms[0].end;
    public Vector3 ThrowOrigin=>RH+Front*.14f;

    readonly AtelierRig mechanism;
    readonly Transform waist,hiltSocket,holster,barrel;
    readonly Transform[] elbows=new Transform[2],pauldrons=new Transform[2],knees=new Transform[2];
    readonly Vector3[] hipOffset=new Vector3[2],soleHome=new Vector3[2],pauldronHome=new Vector3[2];
    readonly Quaternion[] soleTurn=new Quaternion[2];
    readonly Vector3 gripInset;
    readonly Performance standing=new Performance();
    const float Ankle=.106f;

    public Knight(){
        root=Node("Рыцарь",null,V(-.32f,0,-8.28f),Q(0,8),P.Actor);
        motion=Node("Равновесие",root);
        rig=new AtelierRig("knight",motion);
        rig.Sample("rest",0);
        waist=rig.Find("Waist");
        pelvis=rig.Find("Pelvis");
        chest=rig.Find("Cuirass");
        head=rig.Find("Armet");
        cape=rig.Find("Tattered cloak");
        BindCloth();
        hiltSocket=rig.Find("swordGrip");
        gripInset=hiltSocket.localPosition;
        holster=rig.Find("gunGrip");
        sword=Arsenal.Sword(root);
        gun=Arsenal.Shotgun(root,out mechanism);
        barrel=mechanism.Find("Ствол с перфорированным кожухом");

        for(int i=0;i<2;i++){
            string side=i==0?".L":".R";
            Transform upper=rig.Find("Rerebrace"+side),lower=rig.Find("Vambrace"+side),hand=rig.Find("Gauntlet"+side);
            elbows[i]=rig.Find("Couter"+side);
            pauldrons[i]=rig.Find("Pauldron"+side);
            pauldronHome[i]=upper.localPosition;
            arms[i]=new Limb{upper=upper,lower=lower,tip=hand,open=hand,
                a=elbows[i].localPosition.magnitude,b=hand.localPosition.magnitude};
            upper=rig.Find("Cuisses"+side);
            lower=rig.Find("Greaves"+side);
            Transform shoe=rig.Find("Sabatons"+side);
            knees[i]=rig.Find("Poleyn"+side);
            hipOffset[i]=pelvis.InverseTransformPoint(upper.position);
            soleHome[i]=motion.InverseTransformPoint(shoe.position);
            soleTurn[i]=Quaternion.Inverse(motion.rotation)*shoe.rotation;
            legs[i]=new Limb{upper=upper,lower=lower,tip=shoe,
                a=Vector3.Distance(upper.position,lower.position),
                b=Vector3.Distance(lower.position,shoe.TransformPoint(Y(Ankle)))};
        }
        // Establish valid sockets before the first simulation or scene preview.
        bladeAngle=hiltSocket.rotation;
        sword.SetPositionAndRotation(hiltSocket.position,bladeAngle);
        gunAngle=holster.rotation;
        gun.SetPositionAndRotation(holster.position,gunAngle);
        for(int i=0;i<2;i++){
            arms[i].end=arms[i].tip.TransformPoint(gripInset);
            arms[i].bend=elbows[i].position;
            legs[i].end=legs[i].tip.position;
            legs[i].bend=knees[i].position;
        }
        rightGrip=RH;leftGrip=LH;
    }

    public Vector3 Shoulder(int s)=>arms[s>0?1:0].upper.position;
    public Vector3 Hip(int s)=>pelvis.TransformPoint(hipOffset[s>0?1:0]);
    public void Stand(float dt)=>Animate(standing,dt);
}
