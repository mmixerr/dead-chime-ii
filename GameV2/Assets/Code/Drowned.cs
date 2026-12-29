using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    public readonly AtelierRig rig;
    public readonly Transform root,skull,chest,hip,stump;
    public readonly Limb[] arms=new Limb[2],legs=new Limb[2];
    public int id;
    public float health,spawn,step,attack,delay,run,wound,fade,fall,hurt,side,lastWet,life;
    public Vector3 Pos=>root.position;
    public Vector3 knock,partSpeed;
    public bool damaged,crawl,sever,struck;
    public Transform flying;
    public int lost;
    public float stagger;
    public List<Zone> flesh=new List<Zone>(16);
    public bool visible=>root.gameObject.activeSelf;

    readonly int style;
    readonly Transform model,neck,cloth,ornament,cutEnd;
    readonly Transform[] armHit=new Transform[2],legHit=new Transform[2],footHit=new Transform[2],kneeHit=new Transform[2];
    readonly Vector3[] socket=new Vector3[2],knee=new Vector3[2],ankle=new Vector3[2];
    readonly Quaternion[] bootYaw=new Quaternion[2];
    readonly float waist,scale,idleLength;
    readonly Transform[] joints;
    readonly Vector3[] savedP;
    readonly Quaternion[] savedQ;
    float blendTime,blendLength;
    // Hip, torso, neck, head, ornaments and arms retain their incoming motion.
    // Legs are constrained separately by their planted feet.
    readonly Quaternion[] previousPose=new Quaternion[11],carry=new Quaternion[11];
    float previousDt,carryRatio;
    Vector3 previousHip,follow;
    internal WalkerFloor ground;
    readonly float[] footRise=new float[2];
    float poseDt;
    internal float supportRise;
    Vector3 clothPivot,clothLine;
    Vector3 impact,cutPosition,cutCentre,bootOffset,spin;
    Quaternion cutRotation,bootRotation,handRotation;
    float cutHalf,cutRadius;
    bool resting,distant;
    public bool InFlight=>sever&&!resting;
    public bool partContact;
    public Vector3 partPoint;
    bool touched;
    int hitSide;
    Part hitPart;
    public enum HitArea { Head,Chest,Belly,UpperArm,Forearm,Thigh,Knee,Ankle }
    public HitArea area {get;private set;}
    public bool rear {get;private set;}
    Damage weapon;
    bool localized;
    float flank;
    readonly Vector3[] planted=new Vector3[2];
    float power;
    float Variant(float monk,float cantor,float guard)=>style==0?monk:style==1?cantor:guard;

    public Walker(int index,List<Zone> all){
        id=index;style=index%3;
        root=Node("Утопленник",null,O,I,P.Actor);
        rig=new AtelierRig(style==0?"monk":style==1?"cantor":"guard",root);
        rig.Sample("rest",0);
        model=rig.nodes[0];scale=model.localScale.y;
        hip=rig.Find("Pelvic girdle");chest=rig.Find("Belt • lumbar joint");
        neck=rig.Find("Neck");skull=rig.Find("Occipital joint");
        cloth=rig.Find("Skirts");ornament=rig.Find("Suspended ornaments");
        waist=hip.localPosition.y;idleLength=Max(.1f,rig.Duration("idle"));

        void ZoneAt(Transform bone,Part part,Vector3 centre,float radius,int sign=0){
            var zone=new Zone(bone,part,radius*scale,centre,sign,this);
            flesh.Add(zone);all.Add(zone);
        }
        ZoneAt(skull,Part.Head,V(0,.026f,.018f),.149f);
        ZoneAt(chest,Part.Torso,V(0,.326f,.014f),.223f);
        ZoneAt(hip,Part.Torso,Y(.052f),.208f);
        // Group names refer to the unreflected Three model. In Unity index 0 is -X.
        for(int i=0;i<2;i++){
            int s=2*i-1,order=1-i;
            var arm=arms[i]=new Limb{
                upper=rig.Find(i==0?"Right shoulder":"Left shoulder"),
                lower=rig.Find("Elbow",order),tip=rig.Find("Wrist",order),a=.323f,b=.272f
            };
            var leg=legs[i]=new Limb{
                upper=rig.Find("Femur",order),lower=rig.Find("Tibia",order),
                tip=rig.Find(i==0?"Right boot":"Left boot")
            };
            // Both leg meshes are authored about the model origin, not their anatomical pivots.
            socket[i]=V(s*.096f,waist-.106f,-.003f);
            knee[i]=V(s*Variant(.146f,.125f,.176f),.535f,i==0?.034f:Variant(.16f,.11f,.14f));
            ankle[i]=leg.tip.localPosition+Y(.131f);
            bootYaw[i]=leg.tip.localRotation;
            leg.a=Vector3.Distance(socket[i],knee[i]);leg.b=Vector3.Distance(knee[i],ankle[i]);
            // Deactivate only the hit volumes when the real meshes continue in free flight.
            armHit[i]=Node("Локоть",arm.lower);legHit[i]=Node("Голень",leg.lower);footHit[i]=Node("След",leg.tip);
            kneeHit[i]=Node("Колено",leg.upper);
            ZoneAt(arm.upper,Part.Arm,Y(-.158f),.133f,s);
            ZoneAt(armHit[i],Part.Arm,Y(-.145f),.121f,s);
            ZoneAt(leg.upper,Part.Leg,(socket[i]+knee[i])*.5f,.172f,s);
            ZoneAt(kneeHit[i],Part.Leg,knee[i],.119f,s);
            ZoneAt(legHit[i],Part.Leg,(knee[i]+ankle[i])*.5f,.158f,s);
            ZoneAt(footHit[i],Part.Leg,V(0,.093f,.052f),.12f,s);
        }

        stump=CutSurface(root,true);cutEnd=CutSurface(root,false);
        CreateSeam();
        joints=new[]{hip,chest,neck,skull,ornament,arms[0].upper,arms[0].lower,arms[0].tip,
            arms[1].upper,arms[1].lower,arms[1].tip,legs[0].upper,legs[0].lower,legs[0].tip,
            legs[1].upper,legs[1].lower,legs[1].tip};
        savedP=new Vector3[joints.Length];savedQ=new Quaternion[joints.Length];
        root.gameObject.SetActive(false);
    }

    static Transform CutSurface(Transform parent,bool joint){
        var b=new Carve();
        b.M(P.blood,0x781715).Ball(O,V(.062f,.025f,.061f),12);
        b.M(P.scar,0xb0402b).Ring(O,.047f,.012f,I,14,6,.86f);
        b.M(P.ivory,0xc0ad8e).Rod(V(-.009f,-.012f,0),V(-.013f,joint?.056f:.032f,.004f),.016f,.011f,7);
        for(int j=0;j<7;j++){
            float a=Tau*j/7;
            var at=Rad(a,.043f);
            b.M(j%2==0?P.rag:P.scar,j%2==0?0x594232:0x992d21);
            b.Curve(at,at*1.25f+Y(.022f),at*1.37f+Y(.036f+.024f*Sin(j*2.7f)),.009f,.001f,4,4);
        }
        var result=b.Finish(parent,"Обрыв");result.gameObject.SetActive(false);return result;
    }

    public void Spawn(Vector3 p,Vector3 target){
        ResetSeam();
        WoundLedger.Clear(rig);
        for(int i=0;i<2;i++){
            armHit[i].gameObject.SetActive(true);legHit[i].gameObject.SetActive(true);footHit[i].gameObject.SetActive(true);
        }
        live=true;lost=0;flying=null;partSpeed=knock=O;
        rear=localized=touched=partContact=false;area=HitArea.Chest;flank=0;
        previousDt=carryRatio=footRise[0]=footRise[1]=supportRise=0;
        stump.gameObject.SetActive(false);cutEnd.gameObject.SetActive(false);
        Put(root,p,Q(0,Az(target-p)));Put(rig.root,O,I);
        rig.Sample("rest",0);
        health=Variant(30,26,38);
        step=Repeat(.317f*id,.99f);run=spawn=wound=0;delay=1;attack=-1;
        fade=fall=hurt=life=lastWet=blendTime=stagger=power=0;
        damaged=crawl=sever=struck=resting=wet=false;
        side=id%2==0?1:-1;
        root.gameObject.SetActive(true);
        Pose(0);
        foreach(var z in flesh)z.Refresh();
    }

    void Transition(float duration){
        blendTime=blendLength=duration;
        carryRatio=previousDt>.0005f&&(hurt>0||attack>=0)?Min(duration/previousDt,13):0;
        follow=Vector3.ClampMagnitude((hip.localPosition-previousHip)*carryRatio,.24f);
        for(int i=0;i<joints.Length;i++){
            savedP[i]=joints[i].localPosition;savedQ[i]=joints[i].localRotation;
            if(carryRatio>0&&i<carry.Length){
                var delta=savedQ[i]*Quaternion.Inverse(previousPose[i]);
                float angle=Quaternion.Angle(I,delta);
                carry[i]=Quaternion.Slerp(I,delta,Min(1,11f/Max(angle,.01f)));
            }
        }
    }
    void Blend(float dt){
        if(blendTime<=0)return;
        blendTime=Max(0,blendTime-dt);
        float u=1-blendTime/blendLength,k=Ease(u);
        float coast=u*Sqr(1-u);
        for(int i=0;i<joints.Length;i++){
            var bone=joints[i];
            if(bone==flying||lost==-2&&bone==legs[0].tip||lost==2&&bone==legs[1].tip)continue;
            var p=VL(savedP[i],bone.localPosition,k);
            var q=Quaternion.Slerp(savedQ[i],bone.localRotation,k);
            if(carryRatio>0&&i<carry.Length){
                q=Quaternion.SlerpUnclamped(I,carry[i],coast*carryRatio)*q;
                if(i<2)p+=follow*coast;
            }
            Put(bone,p,q);
        }
        // The leg pivots are at (0,0,0). Independent translation lerps would separate
        // the two surfaces around the knee during a large change of posture.
        for(int i=0;i<2;i++){
            var leg=legs[i];
            var a=hip.localPosition+hip.localRotation*(socket[i]-Y(waist));
            leg.upper.localPosition=a-leg.upper.localRotation*socket[i];
            var b=leg.upper.localPosition+leg.upper.localRotation*knee[i];
            if(leg.lower==flying)continue;
            leg.lower.localPosition=b-leg.lower.localRotation*knee[i];
            var c=leg.lower.localPosition+leg.lower.localRotation*ankle[i];
            leg.tip.localPosition=c-leg.tip.localRotation*Y(.131f);
        }
    }

    public void Sever(Part part,int sign,Vector3 delta){
        if(sever||!(part==Part.Head||part==Part.Leg||part==Part.Arm))return;
        sign=sign>0?1:-1;int i=sign>0?1:0;
        sever=true;wound=0;resting=false;
        lost=part==Part.Head?3:part==Part.Leg?2*sign:sign;
        crawl=part==Part.Leg;
        flying=part==Part.Head?skull:crawl?legs[i].lower:arms[i].lower;
        cutCentre=part==Part.Head?Y(.024f):crawl?(knee[i]+ankle[i])*.5f:Y(-.174f);
        cutPosition=flying.TransformPoint(cutCentre);cutRotation=flying.rotation;
        cutHalf=(part==Part.Head?0:crawl?.205f:.164f)*scale;
        cutRadius=(part==Part.Head?(style==0?.14f:.124f):crawl?.074f:.094f)*scale;
        if(crawl){
            var boot=legs[i].tip;
            bootOffset=Quaternion.Inverse(cutRotation)*(boot.position-cutPosition);
            bootRotation=Quaternion.Inverse(cutRotation)*boot.rotation;
            legHit[i].gameObject.SetActive(false);footHit[i].gameObject.SetActive(false);
        }else if(part==Part.Arm){
            handRotation=arms[i].tip.localRotation;
            armHit[i].gameObject.SetActive(false);
        }
        partSpeed=Vector3.ClampMagnitude(delta,1)*2.65f+root.right*(sign*.62f)+Y(crawl?1.64f:2.33f);
        spin=root.TransformDirection(V(264+36*style,sign*139,sign*(crawl?307:219)));
        stump.gameObject.SetActive(true);cutEnd.gameObject.SetActive(true);
        stump.localScale=cutEnd.localScale=Vector3.one*(part==Part.Head?1.16f:crawl?1.1f:.94f);
        FreePart(0);
    }
    void FreePart(float dt){
        // Sample wrote the animated pose, including the cut joint. Read the attached side
        // before restoring the independent trajectory of the original distal nodes.
        int i=lost>0?1:0;
        bool head=lost==3,leg=Abs(lost)==2;
        Vector3 joint=head?neck.TransformPoint(V(0,.098f,.046f)):
            leg?legs[i].upper.TransformPoint(knee[i]):arms[i].upper.TransformPoint(Y(-.323f));
        Quaternion face=head?neck.rotation:leg?legs[i].upper.rotation:arms[i].upper.rotation;
        stump.SetPositionAndRotation(joint,head?face:face*Q(180));
        wound+=dt;
        if(!resting&&dt>0){
            float remaining=Min(.12f,dt);
            while(remaining>0){
                float h=Min(remaining,1f/90);remaining-=h;
                partSpeed.y-=12.5f*h;
                cutPosition+=partSpeed*h;
                if(ground!=null){
                    var inside=Nave.ClampArena(cutPosition,head?.17f:.22f);
                    var push=XZ(inside-cutPosition);
                    if(push.sqrMagnitude>.000001f){
                        var n=push.normalized;
                        partSpeed-=n*(1.25f*Min(0,Vector3.Dot(partSpeed,n)));
                        cutPosition+=push;
                    }
                }
                cutRotation=Quaternion.AngleAxis(spin.magnitude*h,spin.normalized)*cutRotation;
                float floor=cutRadius+cutHalf*Abs((cutRotation*U).y);
                if(head){
                    // Distinct supports for the nose, chin and the longer hood tail.
                    var up=Quaternion.Inverse(cutRotation)*U;
                    floor=Max(floor,scale*(.115f+.027f*Abs(up.y)+.014f*Max(up.z,0)));
                    if(style==0){
                        floor=Max(floor,scale*(.079f+.188f*up.y-.054f*up.z));
                        floor=Max(floor,scale*(.068f+.061f*up.y+.124f*up.z));
                    }
                }else if(leg){
                    var bootQ=cutRotation*bootRotation;
                    var ankleAt=cutRotation*bootOffset+bootQ*Y(.131f);
                    floor=Max(floor,SoleHeight(bootQ)-ankleAt.y);
                }else{
                    var fingers=Y(-.272f)+handRotation*Y(-.145f)-cutCentre;
                    floor=Max(floor,scale*(.04f-(cutRotation*fingers).y));
                    if(style==1||style==0&&i==1){
                        var cuff=V(0,.121f,style==1?-.401f:-.295f);
                        floor=Max(floor,scale*(.049f-(cutRotation*cuff).y));
                    }
                }
                if(ground!=null)floor+=ground.Height(cutPosition);
                if(cutPosition.y<floor){
                    bool water=Nave.Water(cutPosition);
                    if(!touched&&partSpeed.y< -1.68f){
                        touched=partContact=true;partPoint=XZ(cutPosition);
                    }
                    cutPosition.y=floor;
                    if(partSpeed.y<0)partSpeed.y*=(water?-.12f:-.28f);
                    float drag=Exp(-h*(water?24:12));
                    partSpeed.x*=drag;partSpeed.z*=drag;spin*=drag;
                    if(!head){
                        var oldAxis=cutRotation*U;
                        var flat=XZ(oldAxis);
                        if(flat.sqrMagnitude<.0001f)flat=Rt;
                        var q=Quaternion.FromToRotation(oldAxis,flat)*cutRotation;
                        if(!leg){
                            // Roll the projecting cuff out from under the forearm.
                            var across=Vector3.Cross(U,flat.normalized);
                            if(Vector3.Dot(q*F,across)<0)across=-across;
                            q=Limb.Down(-flat,across-Y(.063f));
                        }
                        cutRotation=Quaternion.Slerp(cutRotation,q,Dmp(17,h));
                    }
                    resting=partSpeed.sqrMagnitude<.011f&&spin.sqrMagnitude<36&&
                        (head||Abs((cutRotation*U).y)<.027f);
                }
            }
        }
        flying.SetPositionAndRotation(cutPosition-cutRotation*(cutCentre*scale),cutRotation);
        if(leg)legs[i].tip.SetPositionAndRotation(cutPosition+cutRotation*bootOffset,cutRotation*bootRotation);
        else if(!head)arms[i].tip.localRotation=handRotation;
        var plane=head?Y(-.037f):leg?knee[i]:O;
        cutEnd.SetPositionAndRotation(flying.TransformPoint(plane),head?cutRotation*Q(180):cutRotation);
    }

    // Solve in unscaled model space. Roll the pole around the reach line for ground
    // contact instead of changing the bone lengths when a knee or elbow lands.
    static Vector3 Bend(Vector3 a,ref Vector3 end,Vector3 pole,float l,float r,float floor){
        var line=end-a;
        float len=line.magnitude;
        var axis=len<.0001f?-U:line/len;
        len=Clamp(len,Abs(l-r)+.0005f,l+r-.0001f);
        end=a+axis*len;
        float along=(l*l-r*r+len*len)/(2*len);
        float radius=Sqrt(Max(0,l*l-along*along));
        var centre=a+axis*along;
        var normal=Vector3.ProjectOnPlane(pole,axis);
        if(normal.sqrMagnitude<.0001f)normal=Vector3.ProjectOnPlane(Abs(axis.x)<.8f?Rt:F,axis);
        normal.Normalize();
        if(centre.y+normal.y*radius<floor){
            var up=Vector3.ProjectOnPlane(U,axis);
            float h=up.magnitude;
            if(h*radius>.00001f){
                up/=h;
                var sideAxis=Vector3.Cross(axis,up);
                float y=Clamp((floor-centre.y)/(h*radius),-1,1);
                normal=up*y+sideAxis*(Sign(Vector3.Dot(normal,sideAxis))*Sqrt(Max(0,1-y*y)));
            }
        }
        return centre+normal*radius;
    }
    // Support height of the boot under an arbitrary pitch and roll. The ankle is
    // 131 mm above the sole. The toe extends much farther than the heel.
    static float SoleHeight(Quaternion boot){
        var up=Quaternion.Inverse(boot)*U;
        return Max(.131f*up.y,-.052f*up.y)+Abs(up.x)*.055f+Max(-.21f*up.z,.064f*up.z);
    }
    void LegPose(int i,Vector3 target,Vector3 pole,Quaternion boot){
        var limb=legs[i];
        if(ground!=null){
            var point=model.TransformPoint(target);
            if(!live){
                point=Nave.ClampArena(point,.18f);
                target=model.InverseTransformPoint(point);
            }
            var front=model.TransformDirection(boot*F);
            float toe=ground.Height(point+front*(.185f*scale));
            if(live&&!crawl&&run>.12f){
                float approaching=ground.Height(point+front*((.185f+.09f*run)*scale));
                toe=Max(toe,approaching*.81f);
            }
            float heel=ground.Height(point-front*(.045f*scale));
            float midHeight=ground.Height(point+front*(.066f*scale));
            if(live&&!crawl&&Abs(toe-heel)>.008f){
                float pitch=Clamp(Atan2(heel-toe,.23f*scale)*Rad2Deg,-21,21);
                boot*=Q(pitch);
            }
            // Account for the sloping sole. Never lift an entire leg by the
            // tread height if only the edge of its toe needs clearance.
            float rise=Max(midHeight,Max(toe>0?toe-.185f*scale*(boot*F).y:0,heel>0?heel+.045f*scale*(boot*F).y:0));
            if(!live||crawl)rise=Max(midHeight,Max(toe,heel));
            rise=Clamp((rise-supportRise)/scale,0,.29f);
            footRise[i]=poseDt<=0?rise:MoveTowards(footRise[i],rise,poseDt*(rise>footRise[i]?3.8f:1.75f));
            if(live&&!crawl&&(rise>0||footRise[i]>0||run>.12f)){
                // Reproject from the ankle after pitching. On a sharp crest the
                // actual toe can be several centimetres behind its initial probe.
                var basePoint=point-model.TransformDirection(boot*U)*(.131f*scale);
                var axis=model.TransformDirection(boot*F)*scale;
                float Gap(float extent){
                    var sole=basePoint+axis*extent;
                    float h=ground.Height(sole);
                    return h>0?(h-sole.y)/scale:0;
                }
                float minimum=Max(Gap(.185f),Max(Gap(.066f),Gap(-.045f)));
                footRise[i]=Max(footRise[i],Min(.29f,minimum));
            }
            target.y+=footRise[i];
        }
        target.y=Max(target.y,SoleHeight(boot));
        var start=hip.localPosition+hip.localRotation*(socket[i]-Y(waist));
        var mid=Bend(start,ref target,pole,limb.a,limb.b,.076f);
        var thighQ=Quaternion.FromToRotation(knee[i]-socket[i],mid-start);
        var calfQ=Quaternion.FromToRotation(ankle[i]-knee[i],target-mid);
        Put(limb.upper,start-thighQ*socket[i],thighQ);
        Put(limb.lower,mid-calfQ*knee[i],calfQ);
        Put(limb.tip,target-boot*Y(.131f),boot);
    }
    void ArmPose(int i,Vector3 target,Vector3 pole,Vector3 fingers,float k){
        if(k<=0)return;
        var arm=arms[i];
        var body=chest.localRotation;
        var from=chest.localPosition+body*arm.upper.localPosition;
        if(ground!=null&&(!live||crawl)){
            var point=Nave.ClampArena(model.TransformPoint(target),.19f);
            target=model.InverseTransformPoint(point);
            target.y=Max(target.y,.088f+Max(0,ground.Height(point)-supportRise)/scale);
        }
        target.y=Max(.088f,target.y);
        var mid=Bend(from,ref target,pole,arm.a,arm.b,.133f);
        var upperQ=Limb.Down(mid-from,body*F);
        var lowerQ=Limb.Down(target-mid,U+F*.2f);
        // Long, asymmetric cuffs hang along local -Z. Roll the forearm onto its
        // outside edge when it braces. Counter-rotate the wrist to keep the palm flat.
        if(style==1||style==0&&i==1)
            lowerQ*=Q(0,(i==0?-1:1)*116*S(.49f,.16f,mid.y));
        var handQ=Limb.Down(fingers,U+X((i*2-1)*.19f));
        arm.upper.localRotation=Quaternion.Slerp(arm.upper.localRotation,Quaternion.Inverse(body)*upperQ,k);
        arm.lower.localRotation=Quaternion.Slerp(arm.lower.localRotation,Quaternion.Inverse(upperQ)*lowerQ,k);
        arm.tip.localRotation=Quaternion.Slerp(arm.tip.localRotation,Quaternion.Inverse(lowerQ)*handQ,k);
    }
    void Dress(){
        for(int i=0;i<2;i++){
            var leg=legs[i];
            leg.bend=leg.upper.TransformPoint(knee[i]);leg.end=leg.tip.TransformPoint(Y(.131f));
            var arm=arms[i];arm.bend=arm.lower.position;arm.end=arm.tip.position;
        }
        if(live||ending==Ending.LastReach){
            float gait=step*Tau;
            float amount=live?run:run*S(.47f,0,fall);
            float lag=amount*Sin(gait-.85f),hem=amount*Cos(gait-.52f);
            float low=crawl?S(.035f,.46f,wound):0;
            float prone=live?0:S(0,landAt,fall);
            Quaternion tilt=Q(3.8f*lag+2*stagger,7.2f*hem+3*lag,2.1f*hem);
            var size=V(1+.033f*Abs(hem),Min(1,hip.localPosition.y/waist),1+.142f*Abs(hem));
            // Fold the wide lower hem beneath a prone pelvis.
            size=VL(size,V(1.02f,.81f,.49f-.16f*prone),low);
            tilt=Quaternion.Slerp(tilt,Q(87+3*prone,lag*6+19*handed*prone,hem*4),low);
            cloth.localScale=size;
            Put(cloth,hip.localPosition-tilt*Y(waist*size.y),tilt);
        }else if(ending!=Ending.LowSweep){
            // GPU keys already flatten the fabric at the floor. Turn in the ground
            // plane and scale about the sampled belt, preserving that contact plane.
            float t=fall/landAt;
            float roll=S(.09f,.95f,t);
            float turn=DeltaAngle(90,Az(heading))*roll;
            float width=Clamp(HemLine().magnitude/Max(.15f,clothLine.magnitude),.68f,1.1f);
            float length=Lerp(1,width,S(.54f,1,t));
            var size=V(length,hip.localPosition.y/Max(.1f,clothPivot.y),1);
            var tilt=Q(0,turn);
            cloth.localScale=size;
            Put(cloth,hip.localPosition-tilt*Vector3.Scale(clothPivot,size),tilt);
        }
    }
    Vector3 HemLine(){
        var a=legs[0].lower;var b=legs[1].lower;
        var left=a.localPosition+a.localRotation*VL(ankle[0],knee[0],.37f);
        var right=b.localPosition+b.localRotation*VL(ankle[1],knee[1],.37f);
        return (left+right)*.5f-hip.localPosition;
    }

    public float Pace=>crawl?.54f:Variant(1.59f,1.81f,1.43f);
    public float Stride=>crawl?.75f:Variant(1.19f,1.28f,1.14f);
    public float Contact=>crawl?.71f:Variant(.61f,.54f,.73f);
    public float Recovery=>Contact+(crawl?.86f:Variant(.73f,.68f,.82f));
    public void BeginStrike(){
        attack=0;struck=false;
        side=Abs(lost)==1?-lost:-side;
        Transition(.11f);
    }
    public void EndStrike(){
        attack=-1;delay=rnd(1.27f,2.52f);
        Transition(.16f);
    }
    // Keep Part and sign compatible with weapons and FX. Classify in the moving
    // limb frame, including an oblique ray that grazes a neighbouring sphere.
    public int Locate(Zone z,Vector3 point,Vector3 travel,Vector3 source,Damage cause){
        int i=z.sign>0?1:0;
        var face=root.InverseTransformDirection(travel);
        float offset=Vector3.Dot(point-z.point,root.right);
        int sign=z.sign!=0?z.sign:Abs(offset)>.02f?(offset>0?1:-1):face.x>0?1:-1;
        flank=z.sign!=0?z.sign:Clamp(offset/Max(.01f,z.radius),-1,1);
        // A returning edge can enter the back even when the owner stands in front.
        rear=cause==Damage.Return||cause==Damage.Tear||cause==Damage.Thrown?
            face.z>.43f:Vector3.Dot(root.InverseTransformDirection(XZ(source-Pos).normalized),F)<-.37f;
        switch(z.part){
            case Part.Head:area=HitArea.Head;break;
            case Part.Arm:area=z.parent==armHit[i]?HitArea.Forearm:HitArea.UpperArm;break;
            case Part.Leg:
                if(z.parent==footHit[i]||(z.parent==legHit[i]&&(point-legs[i].end).sqrMagnitude<.034f))
                    area=HitArea.Ankle;
                else if(z.parent==kneeHit[i]||z.parent==legHit[i]||(point-legs[i].bend).sqrMagnitude<.028f)
                    area=HitArea.Knee;
                else area=HitArea.Thigh;
                break;
            default:area=z.parent==hip?HitArea.Belly:HitArea.Chest;break;
        }
        weapon=cause;localized=true;hitSide=sign;
        return sign;
    }
    Quaternion ImpactTwist(float seconds){
        float strike=Bump(0,.098f,.32f,seconds);
        float recoil=Bump(.105f,.245f,.54f,seconds);
        float pitch=0,yaw=0,tilt=0;
        if(area==HitArea.Chest||area==HitArea.Belly){
            yaw=flank*(38*strike-17*recoil);
            tilt=flank*(18*strike-8*recoil);
            if(area==HitArea.Belly)pitch=22*strike;
        }else if(area==HitArea.Knee)tilt=hitSide*(13*recoil-6*strike);
        else if(area==HitArea.Ankle)yaw=-hitSide*22*strike;
        else if(area==HitArea.Head)pitch=-13*strike;
        if(rear)pitch+=19*strike-7*recoil;
        if(weapon==Damage.Pellets){
            pitch+=Sign(impact.z)*(19*strike-10*recoil);
            tilt-=impact.x*17*strike;
        }
        if(weapon==Damage.Return||weapon==Damage.Tear)yaw+=hitSide*(27*strike-31*recoil);
        return Q(pitch,yaw,tilt);
    }
    public void Recoil(Part part,int sign,Vector3 travel,float intensity){
        Transition(hurt>0?.127f:.087f);
        impact=root.InverseTransformDirection(travel.normalized);
        hitSide=sign!=0?sign:impact.x<0?-1:1;
        hitPart=part;power=intensity;
        hurt=.78f;stagger=.93f;
        attack=-1;delay=Max(delay,.83f);
    }
    void LivePose(float dt){
        float age=life+id*1.751f;
        float reaction=.78f-hurt;
        if(hurt>0){
            rig.Sample("action",3.8f*S(-.08f,.81f,reaction));
            hurt=Max(0,hurt-dt);
        }else rig.Sample("idle",PingPong(age,idleLength));
        float a=step*Tau,sway=Sin(a),lean=Cos(a);
        float start=1-Ease(spawn),lower=crawl?S(.035f,.46f,wound):0;
        float t=attack<0?0:attack/Contact;
        float wind=Bump(0,.54f,.94f,t),strike=Bump(.49f,1,1.74f,t);
        float hit=Bump(-.035f,.106f,.49f,reaction)*power;
        float drag=Bump(.11f,.28f,.68f,reaction)*power;
        float tread=run*(1-lower);
        float dip=Variant(.038f,.032f,.053f)*tread*(.64f+.5f*Cos(2*a))+.063f*wind+.043f*strike;
        float limp=hitPart==Part.Leg?drag:0;
        float lead=side*(wind*16-strike*25);
        float loaded=Min(footRise[0],footRise[1])+.17f*Abs(footRise[0]-footRise[1]);
        float h=hip.localPosition.y-.037f-dip-.39f*start-.107f*drag-.114f*limp+loaded;
        float hipSway=tread*(.032f*sway+.009f*Sin(2*a))-.061f*hitSide*limp;
        Vector3 hips=V(hipSway,h,.087f*strike-.044f*wind);
        hips=VL(hips,V(.059f*sway,Variant(.251f,.247f,.295f)+.019f*Sin(2*a),-.123f),lower);
        Put(hip,hips,Q(lower*87,8*tread*lean+lead*.32f,-3*tread*sway+hitSide*limp*10));
        chest.localPosition=hips;
        float lift=Variant(10,6,12)*tread+start*29+strike*24-wind*14;
        float pitch=lift+(impact.z*31-impact.y*16)*hit+drag*10;
        float turn=-tread*lean*11+lead+hitSide*(hitPart==Part.Arm?36:14)*hit;
        float roll=tread*4*sway-side*wind*8+strike*side*6-impact.x*hit*32;
        var spine=Q(pitch,turn,roll)*chest.localRotation;
        if(localized&&hurt>0)spine=ImpactTwist(reaction)*spine;
        chest.localRotation=Quaternion.Slerp(spine,Q(64-13*strike,sway*13,lean*9+lost*3),lower);
        neck.localRotation*=Q(-lift*.41f-lower*24,-turn*.55f,roll*-.45f);
        float snap=(hitPart==Part.Head?1.38f:.66f)*(hit-.53f*drag);
        skull.localRotation*=Q(snap*(impact.z*24-impact.y*28)+Sin(3*a)*tread*3,
            hitSide*snap*26+Sin(age*2.7f)*3,-impact.x*39*snap+side*wind*8);
        ornament.localRotation=Q(-7*tread*Sin(a-.7f)-hit*impact.z*16+lower*(style==0?27:16),-lead*.4f,-8*tread*lean+impact.x*18*drag);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            // Phase is distance driven. During stance the boot compensates the
            // controller displacement, accounting for the imported model scale.
            float phase=Repeat(step+.5f*i,1);
            const float contact=.54f;
            float swing=Clamp01((phase-contact)/(1-contact));
            float arch=Sin(PI*swing);
            float travel=phase<=contact?contact*.5f-phase:contact*(Ease(swing)-.5f);
            float liftFoot=arch*arch*Variant(.106f,.132f,.085f)*(s<0?.77f:1);
            var foot=VL(ankle[i],V(s*(.139f+.023f*arch),.131f+liftFoot,travel*Stride/scale),tread);
            foot.z+=strike*(side==s?.186f:-.07f);
            foot.y+=wind*(s==side?.062f:0)+limp*(hitSide==s?.11f:0);
            var footQ=Quaternion.Slerp(bootYaw[i],Q(arch*14-9*Sin(PI*swing*2),s*10),tread);
            if(s==hitSide&&hitPart==Part.Leg){
                if(area==HitArea.Ankle){
                    foot+=V(s*.115f,.128f,-.176f)*hit;
                    footQ*=Q(34*hit,s*23*hit,s*26*hit);
                }else if(area==HitArea.Knee)foot+=V(-s*.044f,.033f,-.21f)*drag;
            }
            foot=VL(foot,V(s*.224f,.083f,-.872f+s*.114f*lean),lower);
            LegPose(i,foot,VL(V(s*.22f,0,1),V(s*1.4f,-1,.21f),lower),
                Quaternion.Slerp(footQ,Q(7,s*21,s*84),lower));

            var arm=arms[i];
            float cringe=hitPart==Part.Arm&&s==hitSide?hit:hit*.23f;
            arm.upper.localRotation=Q(-s*lean*tread*Variant(20,12,27)+cringe*33,
                -s*wind*14,s*(cringe*38+5*tread))*arm.upper.localRotation;
            float scatter=weapon==Damage.Pellets&&localized?hit:0;
            arm.upper.localRotation*=Q(19*scatter,0,27*s*scatter);
            arm.lower.localRotation*=Q(-9*tread*Sin(a+s*.7f)-22*drag*s*hitSide,0,s*7*cringe);
            arm.tip.localRotation*=Q(11*tread*Sin(a-.81f)+drag*22,4*tread*sway,s*strike*11);
            bool leadHand=s==side;
            if(attack>=0){
                var back=V(s*Variant(.56f,.48f,.38f),Variant(1.67f,1.36f,1.88f),-.094f);
                var reach=V(s*Variant(.04f,.116f,.065f)-s*.32f*S(1,1.4f,t),
                    Variant(1.27f,1.41f,1.17f)-.31f*S(1,1.51f,t),1.16f);
                float strength=leadHand?1:style==1?.86f:.21f;
                ArmPose(i,VL(back,reach,S(.51f,.98f,t)),V(.65f*s,-.62f,-.65f),
                    V(-.24f*s,-.15f,1),strength*S(.05f,.43f,t)*S(1.94f,1.25f,t));
            }
            if(lower>0){
                var hand=V(.31f*s,.071f+Max(0,s*sway)*.128f,.514f+s*lean*.221f);
                if(leadHand)hand=VL(hand,V(s*.1f,.42f,1.04f),strike);
                ArmPose(i,hand,V(s,.32f,-.47f),V(-s*.34f,0,1),lower);
            }
        }
    }

    public void Pose(float dt){
        if(!visible)return;
        poseDt=dt;
        bool recovering=live&&hurt>0;
        if(live&&(recovering||attack>=0)){
            previousDt=dt;previousHip=hip.localPosition;
            for(int i=0;i<previousPose.Length;i++)previousPose[i]=joints[i].localRotation;
        }else previousDt=0;
        spawn=Min(1,spawn+dt*1.52f);
        if(live){
            Put(rig.root,O,I);LivePose(dt);
        }else DeathPose();
        Blend(dt);Dress();
        if(Bisected)SplitPose(dt);
        if(sever)FreePart(dt);
        // Capture the final layered reaction, not the unmodified action sample.
        if(recovering&&hurt==0)Transition(.15f);
        Shadow();
    }
    public void Shadow(){
        if(6+id>=Fresco.feet.Length)return;
        var centre=live?Pos:XZ(hip.position+chest.TransformVector(Y(.164f)));
        Fresco.Foot(6+id,centre,(live?.64f:.81f)*(1-fade));
    }
    public void Passes(float distance){
        // Only omit the extra reflected and shadow renders well beyond melee range.
        // Hysteresis prevents flicker. The main view and the floor contact remain.
        bool far=distance>(distant?13f:15.5f);
        if(far==distant)return;
        distant=far;
        int layer=far?P.HiddenMirror:P.Actor;
        foreach(var mesh in rig.meshes)mesh.gameObject.layer=layer;
        foreach(var b in bands)b.twin.gameObject.layer=layer;
    }
}


// The dressing mesh is GPU-only and has no walkable collider. Build one shared
// 5 cm support grid at scene setup. No raycasts or mesh reads in the gait loop.
internal sealed class WalkerFloor
{
    const int Width=681,Depth=841;
    const float Density=20;
    readonly byte[] heights=new byte[Width*Depth];
    readonly int chapter;
    internal bool matched;
    internal Vector3 highPoint;
    internal float high;
    internal WalkerFloor(int level){chapter=level;}
    internal void Bake(Nave room){
        var state=Random.state;
        try{
            Random.InitState(113);
            // Same stream as Nave: 36 altar candles, 12 grate rods, 16 benches.
            for(int j=0;j<120;j++)rnd();
            int bench=0;
            foreach(int s in Both)for(int j=-14;j<=14;j+=2){
                if(Abs(j)<8)continue;
                var p=V(s*rnd(9.4f,10.6f),0,j+rnd(-.18f,.21f));
                float yaw=rnd(-18,18);
                if(bench>=room.pews.Count||(p-room.pews[bench].position).sqrMagnitude>.00001f||
                    Quaternion.Angle(Q(0,yaw),room.pews[bench].rotation)>.1f)return;
                bench++;
            }
            matched=bench==16;
            if(!matched)return;
            for(int i=0;i<660;i++){
                float s=ri(0,2)*2-1;
                var p=V(s*rnd(5.5f,12.74f),0,rnd(-18.91f,17.1f));
                if(i<195)p=V(s*rnd(3.53f,6.47f),0,rnd(-17,15));
                if(i<130)p=Nave.columns[ri(0,Nave.columns.Length)]+Rad(rnd(0,Tau),rnd(.65f,2));
                float scale=Sqr(rnd(.033f,1))*(i<195?.192f:.43f)+.02f;
                var size=V(rnd(.69f,1.2f),rnd(.25f,.8f),rnd(.6f,1.1f))*scale;
                var tilt=Q(.19f*rnd(-20,21),rnd(0,360),.13f*rnd(-32,33));
                if(size.y>.022f)Stone(i,p,size,tilt);
            }
        }finally{Random.state=state;}
    }
    internal void Stone(int index,Vector3 centre,Vector3 size,Quaternion tilt){
        bool shell=chapter==3&&index%3!=0;
        bool ice=chapter==2;
        int n=ice?5:6;
        // Exact top fan on flat masonry. Broken shells use a lower hexagonal
        // footprint, so boots step over their crest instead of balancing on a rib.
        Vector3 peak=centre+tilt*(shell?Y(size.y*.56f):V(size.x*(ice?.43f:.22f),size.y*(ice?.69f:.52f),-.15f*size.z));
        var last=centre;
        for(int j=0;j<=n;j++){
            int k=j%n;
            float a=Tau*k/n;
            float r=shell?.82f:(.79f+.188f*Sin(index+13.87f*k))*.866f;
            float h=shell?.036f:.46f+.22f*Cos(k*9.31f+index);
            var point=centre+tilt*V(size.x*r*Sin(a),size.y*h,size.z*r*Cos(a));
            if(j>0)Triangle(peak,last,point);
            last=point;
        }
    }
    void Triangle(Vector3 a,Vector3 b,Vector3 c){
        float x0=Min(a.x,Min(b.x,c.x)),x1=Max(a.x,Max(b.x,c.x));
        float z0=Min(a.z,Min(b.z,c.z)),z1=Max(a.z,Max(b.z,c.z));
        b-=a;c-=a;
        float cross=b.x*c.z-b.z*c.x;
        if(Abs(cross)<.000001f)return;
        int startX=Max(0,CeilToInt((x0+17)*Density)),endX=Min(Width-1,FloorToInt((x1+17)*Density));
        int startZ=Max(0,CeilToInt((z0+21)*Density)),endZ=Min(Depth-1,FloorToInt((z1+21)*Density));
        for(int z=startZ;z<=endZ;z++)for(int x=startX;x<=endX;x++){
            float dx=x/Density-17-a.x,dz=z/Density-21-a.z;
            float f=(dx*c.z-dz*c.x)/cross,g=(dz*b.x-dx*b.z)/cross;
            if(f<0||g<0||f+g>1)continue;
            float y=Clamp(a.y+b.y*f+c.y*g,0,.305f);
            int at=z*Width+x;
            heights[at]=(byte)Max(heights[at],RoundToInt(y*500));
            if(y>high){high=y;highPoint=V(x/Density-17,0,z/Density-21);}
        }
    }
    internal float Height(Vector3 p){
        // The actor origin stops before the altar. A toe, trailing knee or hand
        // can still cross the first tread. The nest has no corresponding stair.
        if(chapter==1&&Abs(p.x)<=7.5f&&p.z>=19.81f)
            return .171f+.172f*Min(6,FloorToInt((p.z-19.81f)/.48f));
        if(chapter==2&&Abs(p.x)<=7.43f&&p.z>=20.06f)
            return .184f*(1+Min(7,FloorToInt((p.z-20.06f)/.422f)));
        if(Abs(p.x)<3||Abs(p.x)>14||Abs(p.z)>20)return 0;
        float u=(p.x+17)*Density,v=(p.z+21)*Density;
        int ix=(int)u,iz=(int)v,k=iz*Width+ix;
        float a=Lerp(heights[k],heights[k+1],u-ix);
        float b=Lerp(heights[k+Width],heights[k+Width+1],u-ix);
        return Lerp(a,b,v-iz)*.002f;
    }
    internal static Vector3 Landing(Vector3 p,Vector3 heading,float hand){
        // Project both ends of a body, not just its root. Choose the closest
        // available tangent and keep the original impact when the aisle is clear.
        float best=float.PositiveInfinity;
        Vector3 choice=heading;
        for(int k=0;k<=12;k++){
            float angle=((k+1)/2)*15*(k%2==1?hand:-hand);
            Vector3 axis=Q(0,angle)*heading;
            var head=p+axis*.93f;var heel=p-axis*1.04f;
            float score=(Nave.ClampArena(head,.32f)-head).sqrMagnitude+
                (Nave.ClampArena(heel,.19f)-heel).sqrMagnitude+Abs(angle)*.000013f;
            if(score<best){best=score;choice=axis;}
            if(score<=.00001f)break;
        }
        return choice;
    }
}


