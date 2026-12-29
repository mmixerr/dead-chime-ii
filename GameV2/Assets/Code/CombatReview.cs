using UnityEngine;
using static UnityEngine.Mathf;
using static R;
public sealed partial class Chime
{
    // Review presets drive the live damage, targeting, rendering and animation paths.
    // None of these can be triggered in a normal play session.
    Zone demoArm,demoArmB;
    Vector3 demoNormal;
    int inspectionCount;
    string inspectionTarget;
    void PrepareReview(string key){
        beast.root.SetPositionAndRotation(V(0,0,1.3f),Q(0,180));
        knight.root.SetPositionAndRotation(V(0,0,-3.15f),I);
        if(key=="squad"){
            for(int j=0;j<Min(6,walkers.Count);j++){
                float s=j%2==0?1:-1;
                Raise(walkers[j],Me+V(s*(2.84f+.27f*j),0,1.25f+(j/2)*1.84f));
            }
            engaged=true;return;
        }
        if(key=="mortal"){bhp=145;Downed();return;}
        engaged=true;
        SetHunt(Hunt.Stun,80);
        if(key=="calibrated"||key=="burst"){
            knight.root.position=V(0,0,-1.62f);
        }
        RefreshZones();
        int n=0;
        foreach(var z in zones){
            if(z.mob!=null||z.part!=Part.Arm||z.sign!=1)continue;
            if(n==0)demoArm=z;
            if(n++==1)demoArmB=z;
        }
        if(demoArm==null)demoArm=chestZone;
        if(demoArmB==null)demoArmB=demoArm;
        inspectionCount=int.Parse(Arg("marks","4"));
        inspectionTarget=Arg("target","arm");
        demoNormal=beast.Front;
    }
    void CommandsForReview(string key,ref Command k){
        switch(key){
        case "burst":
            k.aim=true;k.shot=sim%38==11;k.reload=sim==349;break;
        case "calibrated":
            if(sim%54==16)k.attack=true;
            k.move=Range>2.91f?Vector2.up:Vector2.zero;break;
        case "lookfree":
            k.mouse=sim<31?new Vector2(1.7f,.06f):sim<60?new Vector2(-1.7f,-.06f):Vector2.zero;
            break;
        case "mortal": k.perform=sim==36;break;
        case "sprint": k.move=Vector2.up;k.rush=true;k.dodge=sim==52||sim==64||sim==107;break;
        case "scramble": k.move=Vector2.left;k.dodge=sim==18||sim==28;k.shot=sim==75;break;
        case "rescue":
            k.aim=sim<89;k.attack=sim==33;k.call=sim==115;k.pull=sim>=115&&sim<161;
            k.move=sim>53&&sim<116?Vector2.right:Vector2.zero;
            break;
        }
    }
    void ReviewFrame(){
        if(trial=="lookfree"&&(sim==2||sim==31||sim==63))Debug.Log($"AUDIT LOOK {sim} az={azimuth:F3} tilt={tiltCam:F3} target={locked}");
        if(trial!="wounds"&&trial!="marks"&&trial!="testarm"&&trial!="bleed"&&trial!="cuts")return;
        Zone z=inspectionTarget=="head"?skull:inspectionTarget=="chest"?chestZone:demoArm;
        var normal=beast.Front;
        var lateral=beast.Right;
        Vector3 p=z.point;
        if(z==demoArm){
            p=Vector3.Lerp(demoArm.point,demoArmB.point,.58f);
            normal=(normal+lateral*.09f).normalized;
        }
        bool distant=trial=="marks";
        if(sim>=12&&(sim-12)%24==0&&(sim-12)/24<inspectionCount){
            int index=(sim-12)/24;
            float dx=((index%4)-1.5f)*.139f;
            float dy=(index%3==0?.089f:index%3==1?-.118f:.013f);
            var point=p+normal*z.radius+lateral*dx+Y(dy);
            var damage=index%3==0?Damage.Heavy:index%3==1?Damage.Pellets:Damage.Swing;
            Vector3 travel=damage==Damage.Pellets?-normal:(lateral*(index%2==0?1:-1)-Y(.766f)-normal*.21f).normalized;
            if(trial=="bleed")damage=Damage.Pellets;
            if(trial=="cuts")damage=Damage.Heavy;
            if(trial=="testarm") Deal(z,point,travel,137,damage);
            else Mark(z,point,travel,damage==Damage.Pellets?.856f:1.28f,damage);
            Debug.Log($"TRACE WOUND {index+1} {damage} {z.part} p={point} dir={travel}");
        }
        Vector3 watch=p+normal*(z.radius*.55f);
        Vector3 loc=watch+normal*(distant?4.7f:1.68f)+lateral*(distant?.55f:.11f)+Y(.238f);
        eye.transform.SetPositionAndRotation(loc,Quaternion.LookRotation(watch-loc));
        eye.fieldOfView=distant?36:34;
    }
}

