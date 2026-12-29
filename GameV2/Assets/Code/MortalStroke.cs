using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Optional tracking lens for the build's animation review. Does not
    // change input, movement, speed, combat or the default gameplay camera.
    bool studyStride;
    void ShowStride(){
        float phase=S(3,141,sim);
        float angle=Lerp(43,97,phase)*Deg2Rad;
        Vector3 p=Me+V(.02f,1.052f,.31f);
        var at=p+V(-Sin(angle)*3.94f,-.41f+.51f*phase,Cos(angle)*3.94f);
        at=ViewSafe(p,at);
        eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(p-at,U));
        eye.fieldOfView=38;
    }
    // E gives priority to the downed boss. With the sword in both hands it
    // can also execute a standing, visible opponent directly in front of us.
    Walker condemned,followVictim;
    float returnFromMortal;
    bool CanCleave(){
        if(!hints||!hand||!Actionable||rolling||mode!=Mode.Play||finishing||hp<=0||won)return false;
        foreach(var w in walkers)if(MortalReady(w))return true;
        return false;
    }
    Zone waistTarget;
    float mortalSide,windupRoom;
    Vector3 mortalFocus,openingLook,mortalLine;
    Quaternion openingRot;
    float startingFov;
    bool MortalReady(Walker w){
        if(!w.live||!w.visible||w.crawl||w.spawn<.76f)return false;
        Vector3 diff=XZ(w.Pos-Me);
        if(diff.sqrMagnitude>3.64f*3.64f||diff.sqrMagnitude<.0121f)return false;
        if(Vector3.Dot(diff.normalized,knight.Front)<.19f)return false;
        if(Physics.Linecast(Me+Y(1.19f),w.chest.position+Y(.182f),StageMask,QueryTriggerInteraction.Ignore))return false;
        return true;
    }
    void InitiateMortal(){
        if(!hand||executeReady||finishing||!Actionable||rolling||mode!=Mode.Play||hp<=0||won)return;
        float best=999;
        Walker target=null;
        foreach(var w in walkers){
            if(!MortalReady(w))continue;
            Vector3 diff=XZ(w.Pos-Me);
            float a=Vector3.Dot(diff.normalized,knight.Front);
            float cost=diff.magnitude+(1-a)*1.47f;
            if(cost>=best)continue;
            target=w;best=cost;
        }
        if(target==null)return;
        Zone z=null;
        foreach(var q in target.flesh)if(q.parent==target.chest&&q.part==Part.Torso&&q.alive){z=q;break;}
        if(z==null)return;
        condemned=followVictim=target;waistTarget=z;returnFromMortal=0;
        finishing=true;executionLanded=false;armedCall=false;
        executionAxis=XZ(Me-target.Pos).normalized;
        h.executionTarget=target.chest.TransformPoint(V(0,.202f,.046f));
        executionFrom=XZ(Me);
        executionStride=.41f;
        velocity=recoil=O;finishTime=0;
        windupRoom=0;
        openingLook=eye.transform.position;openingRot=eye.transform.rotation;startingFov=eye.fieldOfView;
        mortalLine=-executionAxis;
        var right=Vector3.Cross(U,mortalLine);
        Vector3 centre=Me+Y(1.17f)+mortalLine*.88f;
        float dist=FreePath(centre,right*3.8f,.21f);
        float other=FreePath(centre,-right*3.8f,.21f);
        mortalSide=other+.21f>=dist?-1:1;
        mortalFocus=h.executionTarget;
        attackBuffer=throwBuffer=shotBuffer=dodgeBuffer=0;
        Begin(Act.Finisher,1.58f);h.weight=0;
        // Don't freeze in an existing attack. The target pulls away from
        // the raised blade, before the edge catches up with the retreat.
        target.run=0;target.attack=-1;target.knock=O;target.struck=true;
        target.delay=1.6f;
        Cue(Sound.Charge,Me,.57f);
    }

    void HoldExecutionTarget(Walker w,float dt){
        w.life+=dt;w.run=0;
        w.root.rotation=Quaternion.RotateTowards(w.root.rotation,Quaternion.LookRotation(executionAxis,U),dt*360);
        w.Pose(dt);
        float brace=Bump(.025f,.48f,.78f,h.u);
        w.chest.localRotation*=Q(-12*brace,9*brace,4*brace);
        w.skull.localRotation*=Q(8*brace,10*brace,-9*brace);
        for(int i=0;i<2;i++){
            var arm=w.arms[i];
            float s=i>0?1:-1;
            arm.upper.localRotation=Quaternion.Slerp(arm.upper.localRotation,Q(-94,26*s,21*s),brace*(i==0?.58f:.79f));
            arm.lower.localRotation*=Q(-32*brace,8*s*brace,0);
        }
    }

    void EndMortal(){
        returnFromMortal=executionLanded?.57f:0;
        condemned=null;waistTarget=null;finishTime=0;
        finishing=false;executionLanded=false;
        mercy=Max(mercy,.36f);
        Begin(Act.Rest,1);h.executionTarget=O;
        attackBuffer=throwBuffer=shotBuffer=0;
        combo=0;comboTime=0;
    }
    void MortalImpact(){
        if(executionLanded)return;
        executionLanded=true;
        if(!condemned.live||!waistTarget.alive){EndMortal();return;}
        Vector3 p=h.executionTarget;
        var direction=(-U*.8660254f-knight.Right*.5f).normalized;
        if(test&&traceCuts){
            var near=Nearest(knight.sword.position,knight.Tip,p);
            Debug.Log($"EXECUTE model={condemned.rig.id} sim={sim} dist={(near-p).magnitude:F4} u={h.u:F3}");
        }
        Deal(waistTarget,p,direction,185,Damage.Heavy);
        SoundAt(Sound.Cut,p,.67f);
        Kick(.49f,1.33f);slow=.39f;hitStop=.091f;
    }

    void FrameMortal(ref Vector3 pos,ref Quaternion view,ref float fov){
        // Keep the side opposite the throw open so the split remains visible.
        float u=condemned==null?1:h.u;
        if(condemned!=null&&!executionLanded)mortalFocus=h.executionTarget;
        var cut=mortalFocus;
        float lower=S(.65f,.91f,u);
        var right=Vector3.Cross(U,mortalLine);
        float lead=S(.36f,.647f,u);
        float arc=48+25*lead-12*lower;
        float angle=arc*Deg2Rad;
        var aim=VL(Me+Y(1.29f),cut,.547f+.102f*lead)+Y(.31f*Bump(.12f,.4f,.63f,u)-.36f*lower);
        if(followVictim!=null&&followVictim.Bisected)aim+=Vector3.ClampMagnitude(followVictim.TopCut.position-cut,1.52f)*(.332f*lower);
        float distance=4.18f-.876f*lead+1.043f*lower;
        float aspect=Max(.5f,eye.aspect);
        distance*=Max(1,1.35f/aspect);
        Vector3 offset=(right*(mortalSide*Sin(angle))-mortalLine*Cos(angle))*distance+
                      Y(.45f-.615f*lead+1.254f*lower);
        // Give the tip room over the knight's head, then recover the
        // close profile as the edge descends. Rate-limited to avoid zoom pops.
        var inverse=Quaternion.Inverse(Quaternion.LookRotation(-offset,U));
        float ty=Tan((49-6*lead+5*lower)*.5f*Deg2Rad)*.836f,tx=ty*aspect;
        float reach=Max(ExecutionFit(knight.Tip,aim,inverse,tx,ty,.083f),
                         ExecutionFit(knight.Eye,aim,inverse,tx,ty,.148f));
        float room=Clamp(reach-offset.magnitude,0,1.42f)*S(.68f,.535f,u);
        windupRoom=Lerp(windupRoom,room,Dmp(14,Min(.045f,Time.unscaledDeltaTime)));
        offset+=offset.normalized*windupRoom;
        var wanted=ViewSafe(aim,aim+offset);
        Quaternion rot=Quaternion.LookRotation(aim-wanted,U);
        float t=S(0,.456f,u);
        float exit=condemned==null?S(.015f,.57f,.57f-returnFromMortal):0;
        var from=VL(openingLook,wanted,t);
        Vector3 safe=ViewSafe(aim,VL(from,pos,exit));
        pos=safe;
        view=Quaternion.Slerp(Quaternion.Slerp(openingRot,rot,t),view,exit);
        fov=Lerp(Lerp(startingFov,49-6*lead+5*lower,t),fov,exit);
    }
}



