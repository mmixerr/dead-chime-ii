using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    bool vrConcealed;
    readonly Vector3[] vrArmPlane=new Vector3[2];
    readonly Vector3[] vrReachAxis=new Vector3[2];
    struct VrHandSample {
        public Vector3 local;
        public Quaternion turn,aim;
        public float time;
        public bool valid;
    }
    readonly VrHandSample[] vrHands=new VrHandSample[2];
    readonly MeshRenderer[] vrUpperPlate=new MeshRenderer[2];
    readonly MeshRenderer[] vrElbowCup=new MeshRenderer[2];
    readonly MeshRenderer[] vrForearm=new MeshRenderer[2];
    Transform vrCylinder;
    bool vrKickActive;

    // Hide only the first-person actor's renderers. The rig, morphs, sockets,
    // leg chains and holster remain live for Animate and the execution camera.
    public void VrConceal(){
        if(vrConcealed)return;
        vrCylinder=mechanism.Find("Барабан на восемь патронов");
        foreach(var mr in rig.renderers){
            var anchor=mr.transform.parent;
            if(anchor!=chest&&!anchor.IsChildOf(chest))continue;
            int i=anchor.IsChildOf(arms[0].upper)?0:anchor.IsChildOf(arms[1].upper)?1:-1;
            if(i<0){
                mr.forceRenderingOff=true;
                continue;
            }
            if(anchor==arms[i].upper)vrUpperPlate[i]=mr;
            else if(anchor==elbows[i])vrElbowCup[i]=mr;
            else if(anchor==arms[i].lower)vrForearm[i]=mr;
        }
        vrConcealed=true;
    }

    static bool VrUnitRotation(Quaternion q){
        float norm=Quaternion.Dot(q,q);
        return norm>.5f&&norm<1.5f;
    }

    // The tracker already handles ordinary loss and reacquisition. Reject
    // malformed samples here before they can pull an entire IK chain across
    // the arena. Never filter the motion of a valid sword swing.
    bool VrHandInput(int i,Vector3 eye,Quaternion torso,ref Vector3 hand,
        ref Quaternion turn,ref Quaternion aim){
        ref VrHandSample last=ref vrHands[i];
        float now=Time.unscaledTime;
        Vector3 offset=hand-eye;
        if(offset.sqrMagnitude<=1.35f*1.35f&&VrUnitRotation(turn)){
            turn=turn.normalized;
            aim=VrUnitRotation(aim)?aim.normalized:turn;
            Quaternion inverse=Quaternion.Inverse(torso);
            last.local=inverse*offset;
            last.turn=inverse*turn;
            last.aim=inverse*aim;
            last.time=now;
            last.valid=true;
            return true;
        }
        // A brief bad sample follows the body, even through a snap turn.
        // No absolute coordinates or static state survive an actor change.
        if(last.valid&&now>=last.time&&now-last.time<.07f){
            hand=eye+torso*last.local;
            turn=torso*last.turn;
            aim=torso*last.aim;
            return true;
        }
        last.valid=false;
        vrArmPlane[i]=vrReachAxis[i]=O;
        float drop=Clamp(eye.y-Pos.y-.19f,.065f,.61f);
        hand=eye+torso*V(i==1?.38f:-.355f,-drop,.15f);
        turn=aim=torso*(i==1?Q(58,18,24):Q(51,-9,-17));
        return false;
    }

    static void VrEyeClearance(MeshRenderer plate,Vector3 eye,Vector3 start,Vector3 end,float radius){
        if(!plate)return;
        Vector3 segment=end-start;
        float u=Clamp01(Vector3.Dot(eye-start,segment)/Max(.000001f,segment.sqrMagnitude));
        // A little hysteresis prevents blinking between simulation and late
        // tracking when an elbow rests against the headset.
        bool hidden=plate.forceRenderingOff;
        if(hidden)radius+=.019f;
        bool close=(eye-start-u*segment).sqrMagnitude<radius*radius;
        if(close!=hidden)plate.forceRenderingOff=close;
    }

    void VrArm(int i,Vector3 eye,Quaternion torso,Vector3 grip,Quaternion palm,float dt){
        var arm=arms[i];
        float side=i==0?-1:1;
        Vector3 shoulder=eye+torso*V(.206f*side,-.206f,-.097f);
        Vector3 wrist=grip-palm*gripInset;
        Vector3 span=wrist-shoulder;
        float distance=span.magnitude;
        Vector3 axis=distance>.0001f?span/distance:torso*F;

        // A room-scale reach can exceed the authored 610 mm arm. Advance
        // the hidden shoulder instead of stretching a link or lagging the hand.
        float length=Clamp(distance,Abs(arm.a-arm.b)+.014f,arm.a+arm.b-.003f);
        shoulder=wrist-axis*length;
        Vector3 pole=torso*V(side*.69f,-.94f,-.52f);
        Vector3 normal=Vector3.Cross(axis,pole);
        // Carry the bend plane to the new wrist direction. Direct projection
        // can collapse it when the supporting hand snaps to the rear grip.
        Vector3 previous=torso*vrArmPlane[i],priorAxis=torso*vrReachAxis[i];
        if(priorAxis.sqrMagnitude>.5f&&Vector3.Dot(priorAxis,axis)>-.998f)
            previous=Quaternion.FromToRotation(priorAxis,axis)*previous;
        previous=Vector3.ProjectOnPlane(previous,axis);
        if(normal.sqrMagnitude<.0004f){
            normal=previous;
            if(normal.sqrMagnitude<.0001f)normal=Vector3.Cross(axis,U);
            if(normal.sqrMagnitude<.0001f)normal=Vector3.Cross(axis,torso*F);
        }
        normal.Normalize();
        if(previous.sqrMagnitude>.0001f){
            // Limit swivel only. Late tracking updates must still put the
            // centre of each palm at its new position immediately.
            previous.Normalize();
            float angle=Vector3.SignedAngle(previous,normal,axis);
            float budget=Clamp(dt*830,0,180);
            normal=Quaternion.AngleAxis(Clamp(angle,-budget,budget),axis)*previous;
        }
        Quaternion inverse=Quaternion.Inverse(torso);
        vrArmPlane[i]=inverse*normal;
        vrReachAxis[i]=inverse*axis;
        Vector3 elbow=Hinge(shoulder,wrist,Vector3.Cross(normal,axis),arm.a,arm.b);

        // Both Atelier arm segments run along local -Y. Transport the plane
        // across the elbow and share wrist pronation with the vambrace.
        Vector3 upperUp=(shoulder-elbow).normalized,lowerUp=(elbow-wrist).normalized;
        Quaternion upper=Quaternion.LookRotation(Vector3.Cross(normal,upperUp),upperUp);
        Quaternion lower=Quaternion.LookRotation(Vector3.Cross(normal,lowerUp),lowerUp);
        arm.upper.SetPositionAndRotation(shoulder,upper);
        elbows[i].rotation=Quaternion.Slerp(upper,lower,.49f);
        Quaternion twist=Quaternion.Inverse(lower)*palm;
        float swivel=.74f*Sin(2*Atan2(twist.y,twist.w));
        arm.lower.rotation=lower*Q(0,swivel*Rad2Deg);
        arm.tip.rotation=palm;
        arm.bend=elbows[i].position;
        arm.end=arm.tip.TransformPoint(gripInset);

        // Suppress a plate only while it would cut across the stereo eyes.
        // Do not cull the gauntlet or deactivate any tracked transform.
        VrEyeClearance(vrUpperPlate[i],eye,shoulder,elbow,.154f);
        VrEyeClearance(vrElbowCup[i],eye,elbow,elbow,.15f);
        VrEyeClearance(vrForearm[i],eye,elbow,wrist,.117f);
    }

    void VrGunAction(Performance h,bool holstered){
        float u=Clamp01(h.u),kick=0;
        if(!holstered&&h.act==Act.Blast){
            // Bearer fires at .028 in VR. Sample the hammer at its authored
            // .26 release, then index the drum once for this shot.
            const float fire=.028f;
            float phase=u<fire?.26f*u/fire:.26f+.74f*(u-fire)/(1-fire);
            float sample=.56f*(shotIndex+phase);
            if(Abs(shotCycle-sample)>.00001f){
                mechanism.Sample("action",sample);
                shotCycle=sample;
            }
            kick=3.35f*Bump(fire,.115f,.391f,u)-.43f*Bump(.32f,.423f,.569f,u);
        }else if(!holstered&&h.act==Act.Reload&&vrCylinder){
            // The authored hinge and all eight extractors still run in
            // GunPose. Index the exposed chambers before the .691 latch.
            float open=S(.078f,.327f,u),close=S(.642f,.886f,u);
            vrCylinder.localRotation=Q(0,0,360*S(.253f,.645f,u));
            kick=2.1f*(open-close)-.71f*Bump(.809f,.887f,.972f,u);
        }
        // VrShot reads Muzzle even before the next tracking update. Keep
        // the grip, bore socket and gameplay ray free of cosmetic recoil.
        mechanism.nodes[0].SetLocalPositionAndRotation(O,I);
        bool active=Abs(kick)>.0001f;
        if(!active&&!vrKickActive)return;
        vrKickActive=active;
        Quaternion tilt=Quaternion.AngleAxis(-kick,gun.right);
        Vector3 pivot=gun.position;
        foreach(var mr in mechanism.renderers){
            // AtelierRig hosts each mesh at identity below its moving joint.
            // Recompute from that joint on every late sample, never accumulate.
            Transform host=mr.transform,anchor=host.parent;
            if(!active)host.SetLocalPositionAndRotation(O,I);
            else host.SetPositionAndRotation(pivot+tilt*(anchor.position-pivot),tilt*anchor.rotation);
        }
    }

    public void VrPose(Performance h,Vector3 headPos,Quaternion headRot,
        Vector3 right,Quaternion rightRot,Vector3 left,Quaternion leftRot,
        Quaternion leftAim,bool support,float dt){
        if(h.act==Act.Finisher)return;
        VrConceal();
        if(!((headPos-Pos).sqrMagnitude<float.PositiveInfinity))headPos=Pos+Y(1.695f);
        headRot=VrUnitRotation(headRot)?headRot.normalized:root.rotation;
        // Extract yaw from both horizontal axes. Looking straight down
        // while picking up the grip must not swap the two shoulders.
        Vector3 gaze=XZ(headRot*F)+Vector3.Cross(headRot*Rt,U);
        Quaternion torso=Quaternion.LookRotation(gaze.sqrMagnitude>.001f?gaze:Front,U);
        head.SetPositionAndRotation(headPos,headRot);
        Quaternion rightAim=rightRot;
        bool rightReady=VrHandInput(1,headPos,torso,ref right,ref rightRot,ref rightAim);
        bool leftReady=VrHandInput(0,headPos,torso,ref left,ref leftRot,ref leftAim);

        // Use the physical grip frame, not the pointing ray. The same
        // orientation remains the catch target while the sword is in flight.
        bladeAngle=rightRot*Q(-55);
        bool paired=support&&h.held&&leftReady&&rightReady;
        Quaternion primary=bladeAngle*Q(0,0,-23);
        VrArm(1,headPos,torso,right,primary,dt);
        hiltSocket.rotation=bladeAngle;
        rightGrip=RH;
        if(h.held)sword.SetPositionAndRotation(rightGrip,bladeAngle);

        if(paired){
            Vector3 rear=rightGrip-bladeAngle*Z(Arsenal.SecondGrip);
            // Only roll is free on the shared binding. Never pivot the sword
            // around the noisy separation of two real controllers.
            // The unnormalised sine fades out when the controller aligns
            // with the blade and has no +/-180 degree branch cut.
            float sine=Vector3.Dot(bladeAngle*U,leftRot*Rt);
            float roll=Clamp(Asin(Clamp(sine,-1,1))*Rad2Deg,-32,32);
            VrArm(0,headPos,torso,rear,bladeAngle*Q(0,0,25+roll),dt);
            gunAngle=holster.rotation;
            gun.SetPositionAndRotation(holster.position,gunAngle);
        }else{
            gunAngle=leftAim;
            VrArm(0,headPos,torso,left,gunAngle*Q(-43,0,-18),dt);
            gun.SetPositionAndRotation(LH,gunAngle);
        }
        VrGunAction(h,paired);
        leftGrip=LH;
    }
}
