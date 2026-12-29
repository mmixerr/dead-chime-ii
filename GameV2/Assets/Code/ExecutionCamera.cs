using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Keep an unshaken pose. CameraFollow applies the player's vibration
    // setting once, after Cinema, even during impact slow motion.
    struct ExecutionShot {
        public bool ready;
        public Vector3 start,position,focus,contact;
        public Quaternion startView;
        public float startFov,lastTime,heading,side,bias,lift,range,clearance;
    }
    ExecutionShot executionShot;

    void OpenExecutionShot(Vector3 mask){
        var origin=eye.transform.position;
        var front=-executionAxis;
        if(front.sqrMagnitude<.5f)front=knight.Front;
        var right=Vector3.Cross(U,front);
        var stand=limit(XZ(mask)-front*ExecutionReach,.42f);
        var centre=VL(stand,XZ(mask),.51f)+Y(1.34f);
        executionShot=new ExecutionShot{
            ready=true,start=origin,position=origin,focus=VL(Me,XZ(mask),.46f)+Y(1.43f),contact=mask,
            startView=eye.transform.rotation,startFov=eye.fieldOfView,
            heading=Az(front),range=4.5f
        };
        // Select a single flank for the whole action. Check both the wide
        // wind-up and the close profile, including the route from the shoulder.
        float best=float.NegativeInfinity;
        float preferred=Vector3.Dot(origin-centre,right)>=0?1:-1;
        for(int i=0;i<8;i++){
            float side=(i&1)==0?preferred:-preferred;
            float bias=(i&2)==0?0:-16;
            float lift=i>=4?1.55f:0;
            Vector3 Arm(float angle,float distance,float height){
                float a=(angle+bias)*Deg2Rad;
                return (right*(side*Sin(a))-front*Cos(a))*distance+Y(height+lift);
            }
            var wide=Arm(63,5.25f,-.79f);
            var close=Arm(83,3.54f,.56f);
            var high=centre+Y(.86f);
            float score=Min(FreePath(high,wide,CameraRadius)/wide.magnitude,
                            FreePath(centre,close,CameraRadius)/close.magnitude)*8;
            var approach=high+wide-origin;
            if(FreePath(origin,approach,CameraRadius)<approach.magnitude-.02f)score-=1.5f;
            score-=.014f*Vector3.Angle(origin-centre,wide)+.32f*lift+Abs(bias)*.024f;
            var camera=centre+close;
            if(Physics.Linecast(camera,mask,StageMask,QueryTriggerInteraction.Ignore))score-=3;
            if(Physics.Linecast(camera,stand+Y(1.55f),StageMask,QueryTriggerInteraction.Ignore))score-=2;
            // An arm or claw across the mask is a poor angle even in open space.
            var towards=mask-camera;
            float reach=towards.magnitude;
            var first=FirstZone(camera,towards.normalized,0,ref reach,out _);
            if(first!=null&&first!=skull&&first.part!=Part.Mask)score-=1.4f;
            if(score<=best)continue;
            best=score;
            executionShot.side=side;executionShot.bias=bias;executionShot.lift=lift;
        }
    }

    // Distance needed to frame a world-space point with padding, allowing for
    // the letterbox bars. A point closer to the lens needs more camera travel.
    static float ExecutionFit(Vector3 point,Vector3 focus,Quaternion inverse,float tx,float ty,float pad){
        var p=inverse*(point-focus);
        return Max((Abs(p.x)+pad)/tx,(Abs(p.y)+pad)/ty)-p.z;
    }

    Vector3 SlideExecutionEye(Vector3 from,Vector3 step){
        float distance=step.magnitude;
        if(distance<.0001f)return from;
        var dir=step/distance;
        if(!Physics.SphereCast(from,CameraRadius,dir,out var hit,distance,StageMask,QueryTriggerInteraction.Ignore))
            return from+step;
        float travel=Max(0,hit.distance-.045f);
        var corner=from+dir*travel;
        var along=Vector3.ProjectOnPlane(dir*(distance-travel),hit.normal);
        return corner+along.normalized*FreePath(corner,along,CameraRadius);
    }

    void FrameExecution(ref Vector3 pos,ref Quaternion view,ref float fov,float dt){
        var mask=finishing&&act==Act.Finisher?h.executionTarget:beast.Mask;
        if(!executionShot.ready||finishTime<executionShot.lastTime||finishTime==0)
            OpenExecutionShot(mask);
        ref var shot=ref executionShot;
        shot.lastTime=finishTime;
        if(finishing&&act==Act.Finisher)shot.contact=mask;
        // Only the handoff from the gameplay camera runs on the real clock.
        // The sword arc, contact and sustained pressure follow the actual pose.
        float u=finishing&&act==Act.Finisher?h.u:1;
        float enter=S(0,.64f,finishTime);
        float raise=S(.045f,.32f,u)*S(ExecutionBeat,.509f,u);
        float strike=S(.441f,ExecutionBeat,u);
        float press=S(ExecutionBeat,.73f,u);
        float exit=won?S(.52f,2.14f,pauseTime):0;
        mask=VL(shot.contact,beast.Mask,.42f*exit);
        var rightHand=knight.RH;
        var leftHand=knight.LH;
        var hands=(rightHand+leftHand)*.5f;
        var tip=knight.Tip;

        // Use the animated mask and hands, without chasing the tip through
        // its fast downward arc. The hands pull focus down into the contact.
        var focus=VL(Me,mask,.46f+.12f*strike);
        focus=VL(focus,hands,.13f*S(.17f,.42f,u)*(1-exit));
        float impactHeight=Clamp(Lerp(hands.y,mask.y,.60f)+.09f,.78f,2.18f);
        focus.y=Lerp(1.43f+.91f*raise,impactHeight,S(.519f,ExecutionBeat,u));
        focus.y=Lerp(focus.y,Max(.97f,mask.y*.58f+.48f),exit);
        shot.focus=VL(shot.focus,focus,Dmp(13,dt));
        var pivot=shot.focus;

        // Follow changes to the execution alignment during the approach.
        // Freeze that axis before impact so the falling boss cannot flip it.
        if(u>.3f&&u<.57f&&XZ(mask-Me).sqrMagnitude>.36f)
            shot.heading=MoveTowardsAngle(shot.heading,Az(mask-Me),dt*55);
        float profile=57+12*S(.05f,.39f,u)+14*strike+4*press+8*exit+shot.bias;
        float bearing=shot.heading+180-shot.side*profile;
        float length=4.48f+1.00f*raise-.84f*strike-.16f*press+.99f*exit;
        float elevation=-.16f-.71f*raise+.69f*strike+.18f*press+.65f*exit+shot.lift;
        var outward=(Dir(bearing)*length+Y(elevation)).normalized;
        float lens=52+4*raise-4*strike+6*exit;
        var inverse=Quaternion.Inverse(Quaternion.LookRotation(-outward,U));
        float ty=Tan(.5f*Min(lens,eye.fieldOfView)*Deg2Rad)*.82f;
        float tx=ty*eye.aspect*1.07f;
        float Fit(Vector3 point,float pad)=>ExecutionFit(point,pivot,inverse,tx,ty,pad);
        float need=Max(Fit(mask,.32f),Fit(knight.Eye,.22f));
        need=Max(need,Max(Fit(rightHand,.14f),Fit(leftHand,.14f)));
        // Ease out of blade framing once the sword is withdrawn. Otherwise
        // the idle animation could pull the camera back during the report.
        float swordFit=Max(Fit(tip,.13f),Fit(knight.sword.TransformPoint(Z(-Arsenal.Pommel)),.10f));
        need=Max(need,Lerp(swordFit,0,S(.76f,.99f,u)));
        shot.range=Max(need,Lerp(shot.range,Max(need,length),Dmp(8.7f,dt)));

        // Swing around the subjects instead of cutting through the knight.
        var initial=shot.start-pivot;
        float yaw=LerpAngle(Az(initial),bearing,enter);
        float pitch=Lerp(Atan2(initial.y,XZ(initial).magnitude),Asin(Clamp(outward.y,-1,1)),enter);
        var direction=Dir(yaw)*Cos(pitch)+Y(Sin(pitch));
        float radius=Lerp(initial.magnitude,shot.range,enter);
        var arm=direction*radius;
        arm.y=Max(arm.y,CameraFloor-pivot.y);
        float room=FreePath(pivot,arm,CameraRadius);
        // A low bench may cut the arc between the two preflight poses.
        // Prefer looking over it to pulling the lens into the hero's back.
        float lift=0;
        if(room<radius*.92f){
            var over=arm+Y(1.72f);
            if(FreePath(pivot,over,CameraRadius)>room+.69f)lift=1.72f;
        }
        shot.clearance=Lerp(shot.clearance,lift,Dmp(lift>0?14:5,dt));
        if(shot.clearance>.005f){
            arm+=Y(shot.clearance);
            room=FreePath(pivot,arm,CameraRadius);
        }
        var next=pivot+arm.normalized*room;
        // Bound both the opening orbit and the return from a compressed boom.
        // Sweep from the last eye too: a pillar can lie between two clear rays.
        var delta=Vector3.ClampMagnitude(next-shot.position,Lerp(16,8,enter)*dt);
        shot.position=SlideExecutionEye(shot.position,delta);
        pos=shot.position;
        var sight=pivot-pos;
        if(sight.sqrMagnitude<.0001f)sight=-direction;
        view=Quaternion.Slerp(shot.startView,Quaternion.LookRotation(sight,U),enter);
        float compensate=Atan(Tan(lens*.5f*Deg2Rad)*need/Max(.35f,sight.magnitude))*2*Rad2Deg;
        fov=Lerp(shot.startFov,Max(lens,Min(74,compensate)),enter);
    }
}
