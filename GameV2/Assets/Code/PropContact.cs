using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    enum SteelSurface { Stone,Column,Wood,Floor,Water,Mud,Ice,Nest }
    SteelSurface GroundSurface(Vector3 p)=>Nave.Mud(p)?SteelSurface.Mud:Nave.Water(p)?SteelSurface.Water:SteelSurface.Floor;
    SteelSurface BladeMaterial(RaycastHit hit){
        if(hit.normal.y>.84f&&hit.point.y<.09f)return GroundSurface(hit.point);
        Transform t=hit.transform;
        if(t.gameObject.layer==P.Column)return SteelSurface.Column;
        if(hit.point.y<1.17f){
            foreach(var pew in room.pews)
                if(t==pew||t.IsChildOf(pew))return SteelSurface.Wood;
        }
        return Chapter.Level==2?SteelSurface.Ice:Chapter.Level==3?SteelSurface.Nest:SteelSurface.Stone;
    }
    void StrikeSurface(SteelSurface mat,Vector3 p,Vector3 n,float speed){
        if(speed<1.22f||impactDelay>0)return;
        impactDelay=.059f;
        float k=Lerp(.19f,1,S(1,21,speed));
        if(mat==SteelSurface.Wood){
            Cue(Sound.Drop,p,k,n);
            // Debris destroys the entire bench. Keep the support under an embedded
            // blade and shed only loose splinters at the point of entry.
            for(int i=0;i<6;i++)Fragment(3,p,n,rnd(.03f,.107f),rnd(.66f,2.52f)*k,2.46f);
        }else if(mat==SteelSurface.Mud){
            Cue(Sound.Land,p,k*.73f,n);
            for(int i=0;i<11;i++)
                Emit(2,p,(Random.insideUnitSphere+n)*rnd(.65f,3.54f)*k,rnd(.025f,.061f),.46f,0x513425,.62f,9.81f);
        }else if(mat==SteelSurface.Water){
            Fresco.Wave(p,k);Splash(p,k,n*.21f,15);
            Cue(Sound.Wade,p,k,n);
            if(speed>4)Cue(Sound.Steel,p,k*.39f,n);
        }else if(mat==SteelSurface.Nest){
            Cue(Sound.Drop,p,k,n);
            for(int i=0;i<5;i++)Fragment(0,p,n,rnd(.033f,.083f),rnd(.83f,1.91f)*k,2.1f);
        }else{
            Cue(Sound.Steel,p,k,n);
            if(mat==SteelSurface.Ice)Spark(p,n,k,10,0x93dfff);
            if(speed>6&&mat!=SteelSurface.Floor)Debris(p,n,.29f*k);
        }
        if(speed>8)Kick(k*.247f);
    }

    // Inverse inertia per unit mass. Rolling around the long axis takes much
    // less torque than turning the blade end over end.
    static Vector3 InverseBladeInertia(Vector3 axis,Vector3 moment){
        var roll=axis*Vector3.Dot(axis,moment);
        return (moment-roll)/bladeInertia+roll/.034f;
    }
    static float BladeMassTerm(Vector3 axis,Vector3 arm,Vector3 dir){
        var moment=Vector3.Cross(arm,dir);
        return 1+Vector3.Dot(moment,InverseBladeInertia(axis,moment));
    }
    void AddBladeImpulse(Vector3 axis,Vector3 arm,Vector3 impulse){
        bladeVelocity+=impulse;
        bladeOmega+=InverseBladeInertia(axis,Vector3.Cross(arm,impulse));
    }
    void BladeImpulse(Vector3 arm,Vector3 normal,SteelSurface mat,Vector3 point){
        var axis=bladePose*F;
        var contact=bladeVelocity+Vector3.Cross(bladeOmega,arm);
        float speed=-Vector3.Dot(contact,normal);
        if(speed<=.001f)return;
        float restitution=.295f,friction=.46f;
        switch(mat){
            case SteelSurface.Ice:restitution=.372f;friction=.16f;break;
            case SteelSurface.Nest:restitution=.145f;friction=.68f;break;
            case SteelSurface.Column:restitution=.354f;friction=.33f;break;
            case SteelSurface.Wood:restitution=.075f;friction=.63f;break;
            case SteelSurface.Floor:restitution=.225f;break;
            case SteelSurface.Water:restitution=.172f;friction=.26f;break;
            case SteelSurface.Mud:restitution=.022f;friction=.97f;break;
        }
        float normalMass=BladeMassTerm(axis,arm,normal);
        float impulse=(1+(speed<1?0:restitution))*speed/normalMass;
        AddBladeImpulse(axis,arm,normal*impulse);
        contact=bladeVelocity+Vector3.Cross(bladeOmega,arm);
        var tangent=Vector3.ProjectOnPlane(contact,normal);
        float slip=tangent.magnitude;
        if(slip>.00001f){
            tangent/=slip;
            // Normal and tangential point velocities are coupled by the lever
            // arm. A pure friction impulse can drive a glancing tip INTO a wall
            // again. Solve the normal correction and Coulomb bound together.
            var twist=Vector3.Cross(arm,tangent);
            var inverse=InverseBladeInertia(axis,twist);
            float coupling=Vector3.Dot(Vector3.Cross(arm,normal),inverse);
            float correction=coupling/normalMass;
            float effective=Max(1,1+Vector3.Dot(twist,inverse)-coupling*correction);
            float limit=friction*impulse/Max(.0001f,1-friction*correction);
            float dragForce=Min(limit,slip/effective);
            AddBladeImpulse(axis,arm,(normal*correction-tangent)*dragForce);
        }
        StrikeSurface(mat,point,normal,speed);
    }
    // Local contact set, measured from the centre of mass. Sharp tip, bevels,
    // spine, quillons, grip and pommel. The floor is a plane at y=0.
    static readonly Vector3[] bladeHull={
        Z(1.77f),V(0,.122f,1.33f),V(0,-.122f,1.33f),
        V(0,.14f,.412f),V(0,-.14f,.412f),
        V(0,.257f,-.656f),V(0,-.257f,-.656f),
        V(.045f,0,-.78f),V(-.045f,0,-.78f),Z(-1.312f)
    };
    void FreeBlade(float dt){
        // Bounded substeps keep rotation small during the sweep. Contact motion
        // includes angular velocity, both on impact and during sliding.
        int count=Clamp(CeilToInt(dt*120),1,7);
        float step=dt/count;
        for(int iter=0;iter<count&&falling;iter++){
            looseTime+=step;
            var old=bladePosition;var oldPose=bladePose;
            bladeVelocity-=Y(gravityBlade*step);
            bladePosition+=bladeVelocity*step;
            float spin=bladeOmega.magnitude;
            if(spin>.0001f)bladePose=Quaternion.AngleAxis(spin*Rad2Deg*step,bladeOmega/spin)*bladePose;
            bool supported=false;
            Transform support=null;
            for(int i=0;i<bladeHull.Length;i++){
                var vertex=bladeHull[i];
                Vector3 arm=bladePose*vertex,origin=old+oldPose*vertex;
                var motion=bladePosition+arm-origin;
                float length=motion.magnitude;
                if(length<.00001f)continue;
                if(!Intersect(origin,motion/length,length,.017f,out var wall))continue;
                if(wall.normal.y>.84f&&wall.point.y<.09f)continue;
                float push=.019f-Vector3.Dot(bladePosition+arm-wall.point,wall.normal);
                if(push<=0)continue;
                bladePosition+=wall.normal*push;
                BladeImpulse(arm,wall.normal,BladeMaterial(wall),wall.point);
                if(wall.normal.y>.86f){supported=true;support=wall.transform;}
            }
            // Resolve simultaneous floor contacts at both ends, including initial
            // penetration when a dying character released the sword near the floor.
            if(bladePosition.y<1.84f){
                for(int pass=0;pass<3;pass++){
                    for(int i=0;i<bladeHull.Length;i++){
                        var arm=bladePose*bladeHull[i];var p=bladePosition+arm;
                        if(p.y>.022f)continue;
                        supported=true;support=null;
                        if(p.y<.019f)bladePosition+=Y(.019f-p.y);
                        BladeImpulse(arm,U,GroundSurface(p),XZ(p));
                    }
                }
            }
            if(supported){
                float friction=Nave.Mud(bladePosition)?10.5f:Nave.Water(bladePosition)?2.4f:1.55f;
                bladeVelocity*=Exp(-step*friction);
                bladeOmega*=Exp(-step*(friction+1.9f));
            }
            quietTime=supported&&bladeVelocity.sqrMagnitude+.22f*bladeOmega.sqrMagnitude<.056f?quietTime+step:0;
            if(quietTime>.136f){
                Pin(support,bladePosition+bladePose*Z(Nose),bladePose,0,1,0);
            }
        }
    }


    Vector3 bladeResistance;
    float resistanceAge;
    Quaternion drag=I;
    float scrapeDelay,waterDelay;
    Vector3 dragPoint;
    void BladeContact(float dt){
        scrapeDelay-=dt;waterDelay-=dt;
        resistanceAge+=dt;
        if(!hand||!sweep&&act!=Act.Crush||resistanceAge>.19f)bladeResistance=O;
        if(!hand||act==Act.Throw||act==Act.Rage||act==Act.Death){
            drag=I;dragPoint=O;return;
        }
        var tr=knight.sword;
        var start=tr.position;var forward=tr.forward;
        bool refit=false;
        if(bladeResistance.sqrMagnitude>.0001f){
            float angle=bladeResistance.magnitude*Sin(42*resistanceAge)*Exp(-24*resistanceAge);
            tr.rotation=Quaternion.AngleAxis(angle,bladeResistance.normalized)*tr.rotation;
            forward=tr.forward;refit=true;
        }
        if(finishing&&act==Act.Finisher&&h.u>.50f&&h.u<.784f){
            // The three kneeling poses put their masks at different heights.
            // Keep the same contact beat, descending into the actual moving mask.
            float lockOn=S(.50f,.636f,h.u)*S(.784f,.658f,h.u);
            Vector3 line=beast.Mask+Y(.64f*S(.638f,.526f,h.u))-start;
            if(Vector3.Dot(line,knight.Front)>.15f){
                var aimed=Vector3.Slerp(forward,line.normalized,lockOn);
                tr.rotation=Quaternion.FromToRotation(forward,aimed)*tr.rotation;
                forward=tr.forward;refit=true;
            }
        }
        bool atPeak=(sweep||act==Act.Crush||act==Act.Finisher)&&h.u>.216f&&h.u<.768f;
        bool touching=Intersect(start,forward,Arsenal.Tip+.034f,.096f,out var hit);
        var dir=forward;
        if(touching){
            var material=BladeMaterial(hit);
            bool floor=hit.normal.y>.865f&&hit.point.y<.09f;
            Vector3 tangent=Vector3.ProjectOnPlane(forward,hit.normal);
            if(tangent.sqrMagnitude<.002f)tangent=Vector3.ProjectOnPlane(U+knight.Front,hit.normal);
            float inward=Min(0,Vector3.Dot(forward,hit.normal));
            float cap=inward*Clamp01((hit.distance-.05f)/(Arsenal.Tip+.043f));
            dir=tangent.normalized*Sqrt(1-cap*cap)+hit.normal*cap;
            if(atPeak&&(!floor||act==Act.Crush)&&!tagged&&hit.distance<Arsenal.Tip){
                tagged=true;
                if(material==SteelSurface.Wood){
                    var prop=hit.transform;
                    Debris(hit.point,hit.normal,.46f);
                    Cue(Sound.Drop,hit.point,.9f,hit.normal);
                    if(!prop||!prop.gameObject.activeInHierarchy)touching=false;
                }else StrikeSurface(material,hit.point,hit.normal,act==Act.Crush?19:14);
                if(!floor)hitStop=Max(hitStop,.022f);
            }
            if(floor&&material==SteelSurface.Water&&waterDelay<0&&impactDelay<=0){
                bool moving=dragPoint==O||XZ(hit.point-dragPoint).sqrMagnitude>.011f;
                if(moving){
                    Fresco.Wave(hit.point,atPeak?.79f:.332f);
                    Splash(hit.point,atPeak?.76f:.33f,-knight.Front*.18f,atPeak?18:6);
                    waterDelay=.079f;dragPoint=hit.point;
                }
            }
            if(!floor&&material!=SteelSurface.Wood&&!atPeak&&h.move.sqrMagnitude>.33f&&scrapeDelay<=0){
                Spark(hit.point,hit.normal,.343f,5);
                Cue(Sound.Steel,hit.point,.143f,hit.normal);
                scrapeDelay=.313f;
            }
        }
        var destination=Quaternion.FromToRotation(forward,dir);
        bool limitDrag=touching;
        if(limitDrag)drag=destination;
        else drag=Quaternion.Slerp(drag,I,Dmp(atPeak?34:14.2f,dt));
        if(Quaternion.Dot(drag,I)<.999999f){
            tr.rotation=drag*tr.rotation;
            refit=true;
        }
        if(refit)knight.ConformBlade();
    }
    Vector3 Benches(Vector3 candidate,float radius,bool charge,Vector3 velocity){
        if(Abs(candidate.x)<7.81f-radius||Abs(candidate.z)<6.81f-radius||candidate.y>1.1f)return candidate;
        foreach(var b in room.pews){
            if(!b.gameObject.activeSelf||XZ(b.position-candidate).sqrMagnitude>Sqr(1.59f+radius))continue;
            Vector3 local=b.InverseTransformPoint(candidate);
            float x=Abs(local.x),z=Abs(local.z);
            var border=V(Clamp(local.x,-1.132f,1.132f),0,Clamp(local.z,-.31f,.31f));
            var delta=XZ(local)-border;
            if(delta.sqrMagnitude>=radius*radius)continue;
            if(charge){
                var hit=b.TransformPoint(border+Y(.51f));
                Debris(hit,velocity,.42f);
                Cue(Sound.Drop,hit,.814f);
                if(radius<1)Kick(.13f);
                continue;
            }
            if(delta.sqrMagnitude>.0001f)candidate+=b.TransformDirection(delta.normalized*(radius-delta.magnitude));
            else{
                float edgeX=1.132f-x+radius,edgeZ=.31f-z+radius;
                candidate+=b.TransformDirection(edgeX<edgeZ?X(Sign(local.x)*edgeX):Z(Sign(local.z)*edgeZ));
            }
        }
        return candidate;
    }
}

