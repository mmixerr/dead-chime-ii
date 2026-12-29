using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public enum Part { Torso,Mask,Bell,Arm,Claw,Leg,Wing,Head }
public enum Damage { Swing,Heavy,Pellets,Fist,Thrown,Return,Tear,Flare,Execute }
public enum Sound { Cut,Draw,Steel,Blade,Step,Wade,Land,Fire,Reload,Ring,Stun,Roar,Slam,Bash,Fly,Recall,Throw,Catch,Burst,Dodge,Slice,Crack,Drop,Bleed,Scream,Whoosh,Recover,Win,Loss,Chant,Charge,Open,UI }
public enum Mode { Title,Play,Pause,Lost,Won,Photo }
public enum Blade { Hand,Cast,Stone,Flesh,Coming }

public struct Command
{
    public Vector2 move,mouse;
    public bool aim,attack,hold,shot,reload,call,pull,dodge,block,rush,lockTarget,perform,fury,swapShoulder;
    internal bool mouseSampled;
    public float zoom;
    public static Vector2 ReadMouse()=>new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
    public static Command Read(){
        bool button(int x)=>Input.GetMouseButton(x);
        bool down(int x)=>Input.GetMouseButtonDown(x);
        bool key(KeyCode k)=>Input.GetKey(k);
        bool tap(KeyCode k)=>Input.GetKeyDown(k);
        int kx=(key(KeyCode.A)?-1:0)+(key(KeyCode.D)?1:0);
        int ky=(key(KeyCode.S)?-1:0)+(key(KeyCode.W)?1:0);
        return new Command{move=Vector2.ClampMagnitude(new Vector2(kx,ky),1),
            mouse=ReadMouse(),mouseSampled=true,zoom=Input.mouseScrollDelta.y,
            aim=button(1),attack=down(0),hold=button(0),
            shot=tap(KeyCode.Q)||down(3),call=tap(KeyCode.F)||down(4),pull=key(KeyCode.F)||button(4),
            reload=tap(KeyCode.R),dodge=tap(KeyCode.Space),block=key(KeyCode.LeftControl)||key(KeyCode.RightControl),
            rush=key(KeyCode.LeftShift)||key(KeyCode.RightShift),lockTarget=down(2)||tap(KeyCode.Tab),
            perform=tap(KeyCode.E),fury=tap(KeyCode.X),swapShoulder=tap(KeyCode.C)
        };
    }
}

public sealed class Zone
{
    public readonly Transform parent;
    public readonly Part part;
    public readonly float radius;
    public readonly Vector3 local;
    public Vector3 point;
    public readonly int sign;
    public Walker mob;
    public bool alive=>(mob==null||mob.live)&&parent.gameObject.activeInHierarchy;
    public Zone(Transform tr,Part p,float r,Vector3 l,int side=0,Walker m=null){
        parent=tr;part=p;radius=r;local=l;sign=side;mob=m;Refresh();
    }
    public void Refresh(){point=parent.TransformPoint(local);}
    public bool Ray(Vector3 start,Vector3 dir,float extra,ref float nearest,out Vector3 hit){
        var delta=point-start;
        float z=Vector3.Dot(dir,delta);
        float q=delta.sqrMagnitude-z*z;
        float r=radius+extra;
        hit=point;
        if(q>r*r||z<-.1f)return false;
        float t=Max(.001f,z-Sqrt(Max(0,r*r-q)));
        if(t>=nearest)return false;
        nearest=t;
        var normal=(start+dir*t-point).normalized;hit=point+normal*radius;
        return true;
    }
}
public sealed partial class Walker
{
    public bool live;
}
public sealed partial class Chime
{
    public const float Full=157f,Health=6650f;
    const int StageMask=(1<<P.World)|(1<<P.Floor)|(1<<P.Column);
    const int CameraWallMask=StageMask;
    Mode mode;
    Performance h=new Performance();
    BeastPose m=new BeastPose();
    const float RageSpan=9.7f;
    bool locked=false,engaged,won,god,raging,finishing,second;
    bool dusk,skyIntro;
    float hp=Full,bhp=Health,wrath=12,elapsed,gameTime,pauseTime,hitStop,slow,boost,mercy,cutTime;
    int shots=8;
    float actTime,duration=1,lastU,attackBuffer,shotBuffer,dodgeBuffer,throwBuffer,comboTime,callTime,dodgeTime,callCharge;
    float healCD,flash,fireWait,evadeGap=1.2f,dustTick,autoLoad,feedback,finishTime;
    int combo;
    bool tagged,armedCall,switchStep;
    Vector3 velocity,recoil,aimForward,aimSpot,rollDir,rotFrom,hitPoint,lightDir;
    List<Zone> zones=new List<Zone>();
    List<Walker> walkers=new List<Walker>();
    HashSet<Walker> hitMob=new HashSet<Walker>();
    Zone skull,heart,chestZone;
    float azimuth,tiltCam,camRange,shake,camKick,shove,lensAim,zoomIn=1;
    float sensitivity=1f,camVibration=.72f;
    Vector3 focus,prevTip,prevHilt;
    Quaternion screenRot=I;
    bool actionHit,executeReady;
    string notice="";
    float noticeTime;
    public Vector3 Me=>knight.Pos;
    public Vector3 Boss=>beast.Pos;
    public float Range=>XZ(Boss-Me).magnitude;
    public float Facing(Vector3 p)=>Vector3.Dot(knight.Front,XZ(p-Me).normalized);
    Vector3 AimCenter=>m.open?beast.Heart:beast.Mask;
    int kills,parries,bells,hits,slashes,throws,recalls,escapes;
    float mostDamage;
    bool Outcome=>mode==Mode.Won||mode==Mode.Lost;
    void DefineZones(){beast.BuildZones(zones,out skull,out heart,out chestZone);}
    void RefreshZones(){foreach(var z in zones)z.Refresh();}
    void Cue(Sound cue,Vector3 p,float power=1,Vector3 direction=default){
        if(VrActive)VrCue(cue,p,power,direction);
        if(test)ObserveLaunch(cue,p,direction);
        SoundAt(cue,p,power);
        Impact(cue,p,power,direction);
    }
    partial void ObserveLaunch(Sound cue,Vector3 origin,Vector3 direction);
    partial void SoundAt(Sound cue,Vector3 p,float power);
    partial void Impact(Sound cue,Vector3 p,float power,Vector3 direction);
    partial void SpecialTick(float dt);
    partial void Mark(Zone region,Vector3 p,Vector3 d,float k,Damage cause);
    partial void Debris(Vector3 p,Vector3 n,float radius);
    partial void Walkers(float dt);
    partial void DamageWalker(Walker actor,Zone region,Vector3 p,Vector3 dir,float loss,Damage cause);
    partial void Footprint(Vector3 p,int who,float f);
    partial void InitArt();
    partial void ViewUI(float dt);
    partial void Indicate(int score,Vector3 p,bool critical);
    void Kick(float energy,float bounce=0){
        shake=Max(shake,energy);camKick+=bounce;
        Fresco.impact=Max(Fresco.impact,energy*.64f);
    }
    void Say(string s,float duration=2.6f){
        notice=s;noticeTime=duration;
    }
    static Vector3 limit(Vector3 p,float r){
        var q=Nave.ClampArena(p,r);
        // The knight uses .397 to .423 m, including the execution approach.
        // Preserve the AI's different navigation envelopes.
        if(r<.39f||r>.45f||Abs(Abs(q.x)-Nave.aisle)>1.23f)return q;
        // The last .397 m pass follows Benches. Its radial push can undo the
        // bench correction. Follow the nearest open arc of the same column
        // instead of alternating between two incompatible projections.
        if(r==.397f&&Abs(q.x)>Nave.aisle&&Abs(q.z)>7&&(p-q).sqrMagnitude>1e-8f&&SeatBlocked(q)){
            foreach(var column in Nave.columns){
                var radius=XZ(q-column);
                if(radius.sqrMagnitude>Sqr(.767f+r))continue;
                var center=column+Y(q.y);
                for(int arc=10;arc<=90;arc+=10)foreach(int sign in Both){
                    if(SeatBlocked(center+Q(0,sign*arc)*radius))continue;
                    float lo=arc-10,hi=arc;
                    for(int i=0;i<5;i++){
                        float mid=(lo+hi)*.5f;
                        if(SeatBlocked(center+Q(0,sign*mid)*radius))lo=mid;
                        else hi=mid;
                    }
                    return center+Q(0,sign*hi)*radius;
                }
            }
        }
        // A brazier and its pillar have overlapping exclusion discs. Projecting
        // out of them in sequence can push the pivot back INSIDE the pillar,
        // where PhysX cannot start a camera sweep. Solve both constraints.
        float pillarRadius=.766f+r,bowlRadius=.646f+r;
        foreach(var bowl in Nave.sconces){
            if(q.x*bowl.x<=0||Abs(q.z-bowl.z)>pillarRadius)continue;
            Vector3 pillar=V(Sign(bowl.x)*Nave.aisle,0,bowl.z);
            if(XZ(q-pillar).sqrMagnitude>=Sqr(pillarRadius)-.0001f)continue;
            Vector3 between=XZ(bowl-pillar);
            float gap=between.magnitude;
            if(gap<.001f||gap>=pillarRadius+bowlRadius)continue;
            float along=(gap*gap+Sqr(pillarRadius)-Sqr(bowlRadius))/(2*gap);
            float away=Sqrt(Max(0,Sqr(pillarRadius)-Sqr(along)))+.002f;
            return pillar+between*(along/gap)+Y(q.y)+Z(Sign(p.z-pillar.z)*away);
        }
        return q;
    }
    static bool SeatBlocked(Vector3 p)=>Physics.CheckSphere(p+Y(.5f),.36f,StageMask,QueryTriggerInteraction.Ignore);
    void Face(Vector3 target,float rate,float dt){
        if(target.sqrMagnitude<.0001f)return;
        float az=Az(target);
        float old=Az(knight.Front);
        float yaw=MoveTowardsAngle(old,az,dt*rate);
        h.turn=DeltaAngle(old,yaw)/Max(.001f,dt);
        knight.root.rotation=Q(0,yaw);
    }
    void CursorMode(bool play){
        if(VrActive){VrCursor(play);return;}
        // BeginPlay precedes Preset. Set an opening bearing once, never on resume.
        if(play&&mode==Mode.Play&&sim==0){
            var to=Boss-Me;
            azimuth=Az(to)-Asin(Clamp(1.05f/Max(3f,XZ(to).magnitude),0,.4f))*Rad2Deg;
            tiltCam=Clamp(-Atan2((AimCenter.y-Me.y)*.66f-1.52f,Max(4f,Range))*Rad2Deg,-4,3);
        }
        if(test)return;
        // Inspection and combat share the locked cursor. Avoid resetting the
        // platform mouse when V switches between those two views.
        bool capture=play&&Application.isFocused;
        var target=capture?CursorLockMode.Locked:CursorLockMode.None;
        if(Cursor.lockState!=target)Cursor.lockState=target;
        Cursor.visible=!capture;
    }

    const float CameraFloor=.39f, CameraRadius=.252f;
    float zoomGoal=1,shoulderSign=1,shoulderBlend=1;
    float camSide,camHeight,camBack,camFov,camSprint,camNear,camAir,camNarrow;
    float yawOffset,pitchOffset,manualTime;
    float trackYawRate,trackPitchRate;
    float boomRatio=1,avoidHeight;
    bool slidingCamera;
    struct CameraPose {
        public Vector3 position;
        public float ratio,lift;
        public bool sliding;
    }
    CameraPose plannedView;
    Vector3 plannedFrom,lastArm;

    void FrameCamera(float dt){
        float a=lensAim;
        camNear=Lerp(camNear,locked?S(9,2.7f,Range):0,Dmp(10,dt));
        camAir=Lerp(camAir,locked?S(.58f,4.7f,Boss.y-Me.y):0,Dmp(9,dt));
        camSprint=Lerp(camSprint,S(3.55f,6.45f,h.move.magnitude),Dmp(8,dt));
        shoulderBlend=Lerp(shoulderBlend,shoulderSign,Dmp(12,dt));
        zoomIn=Lerp(zoomIn,zoomGoal,Dmp(13,dt));
        float near=camNear;
        float roll=h.act==Act.Roll?Sin(h.u*PI):0;
        float bow=-.16f*roll;
        // See over the helmet at melee range. Move the aimed shoulder out just
        // enough for the raised sword to clear the reticle, without pulling back.
        float rise=.105f*S(6.6f,2.75f,Range);
        camHeight=Lerp(Lerp(1.46f+rise,1.78f,near),1.58f+.14f*near,a)+bow;
        float side=Lerp(1.25f-.24f*near,.89f,a)*Sqrt(zoomIn);
        // Keep the near shoulder inside the narrower horizontal field of 4:3.
        side*=Lerp(.86f,1,S(1.33f,1.72f,eye.aspect));
        // The predator's face extends well past its root at point-blank range.
        // Narrow the shoulder slightly instead of orbiting around its head.
        float shortage=locked?Max(0,side-.5f*Max(1,XZ(AimCenter-Me).magnitude))*a:0;
        camNarrow=Lerp(camNarrow,shortage,Dmp(14,dt));
        camSide=shoulderBlend*(side-camNarrow);
        camBack=Lerp(4.05f+.79f*near+.44f*camSprint,2.16f+.96f*near,a)*zoomIn;
        camBack+=camAir*(2.08f-.29f*a);
        camBack+=.38f*roll*a;
        camFov=Lerp(55.5f+6.6f*near+3.1f*camSprint,42.5f+5.9f*near,a);
        camFov=Lerp(camFov,Lerp(72,54,a),camAir);
        camFov+=2.5f*roll*a;
        if(h.act==Act.Dash)camFov+=3.1f*Sin(PI*h.u);
    }

    // Limit automatic steering only. The stopping bound includes half a
    // frame of travel so a 30 Hz turn can brake before crossing the target.
    static float TrackStep(float error,float gain,float cap,float accel,float dt,ref float speed){
        if(dt<=0)return 0;
        float half=.5f*accel*dt;
        float limitRate=Min(cap,Sqrt(2*accel*Abs(error)+half*half)-half);
        float wanted=Clamp(error*Dmp(gain,dt)/dt,-limitRate,limitRate);
        speed=MoveTowards(speed,wanted,accel*dt);
        return speed*dt;
    }

    void TrackBoss(Vector2 input,float dt){
        // Track the body at melee range, where a swipe can take the head past
        // the player. Aim uses the actual mask / exposed weak point on this rig.
        Vector3 pivot=Me+Y(camHeight);
        Vector3 target=AimCenter-pivot;
        float a=lensAim;
        var flat=XZ(Vector3.Lerp(Boss-pivot,target,Lerp(.52f-.38f*camNear,1,a)));
        float span=flat.magnitude;
        float baseYaw=azimuth-yawOffset;
        float basePitch=tiltCam-pitchOffset;
        float lead=Asin(Clamp(camSide/Max(1,span),-.52f,.52f));
        float error=span>.05f?DeltaAngle(baseYaw,Az(flat)-lead*Rad2Deg):0;
        // A near-vertical line of sight has no reliable horizontal heading.
        // Hold the previous bearing through the apex, then reacquire gradually.
        float visible=Lerp(S(.32f,1.73f,span),S(1.15f,3.8f,span),camAir);
        if(Abs(error)>155&&error*trackYawRate<0&&Abs(trackYawRate)>55)
            error+=Sign(trackYawRate)*360;
        float gain=(10.5f+4*camNear+4*a)*visible;
        baseYaw+=TrackStep(error,gain,Lerp(220,128,camAir)*visible,1700,dt,ref trackYawRate);
        float depth=Max(.25f,XZ(target).magnitude*Cos(lead));
        float incline=-Atan2(target.y,depth);
        // Once the boom rests on the floor, solve elevation from the eye,
        // instead of continuing the orbit through the ground.
        if(camHeight+Sin(incline)*camBack<CameraFloor){
            float drop=camHeight-CameraFloor;
            float behind=Lerp(camBack*Cos(basePitch*Deg2Rad),FloorReach(),camAir);
            incline=-Atan2(target.y+drop,depth+behind);
        }
        float survey=3.2f+camNear*4.2f+.39f*incline*Rad2Deg;
        survey=Lerp(survey,.58f*incline*Rad2Deg-3.5f,camAir);
        float desired=Lerp(survey,incline*Rad2Deg,a);
        basePitch+=TrackStep(Clamp(desired,-45,37)-basePitch,10+5*a,145,1400,dt,ref trackPitchRate);

        // Mouse deltas are angles per sample. Only the return spring uses dt.
        if(input.sqrMagnitude>0)manualTime=.58f;
        else {
            float decayTime=Max(0,dt-manualTime);
            manualTime=Max(0,manualTime-dt);
            float release=Dmp(5.2f,decayTime);
            yawOffset=MoveTowards(yawOffset,0,Min(Abs(yawOffset)*release,190*decayTime));
            pitchOffset*=1-release;
        }
        yawOffset=DeltaAngle(0,yawOffset+input.x);
        pitchOffset=Clamp(basePitch+pitchOffset+input.y,-52,65)-basePitch;
        azimuth=DeltaAngle(0,baseYaw+yawOffset);
        tiltCam=basePitch+pitchOffset;
    }

    float FreePath(Vector3 origin,Vector3 offset,float radius){
        float span=offset.magnitude;
        if(span<=.001f)return 0;
        if(Physics.SphereCast(origin,radius,offset/span,out var hit,span,CameraWallMask,QueryTriggerInteraction.Ignore))
            return Max(0,hit.distance-.045f);
        return span;
    }

    float FloorReach(){
        float drop=camHeight-CameraFloor;
        return Sqrt(Max(0,camBack*camBack-drop*drop));
    }

    static Vector3 ClearHelmet(Vector3 arm,float height){
        float rise=S(1.34f,.48f,XZ(arm).magnitude);
        arm.y=Max(arm.y,Lerp(CameraFloor,2.34f,rise)-height);
        return arm;
    }

    Vector3 SlideCorner(Vector3 pivot,Vector3 desired,float dt){
        // Grazing a pillar can shorten the clear radius by several metres in
        // one sample. Keep turning instantly, but slide the eye along the clear
        // side of the corner. If blocked, retract on the previous bearing.
        var delta=desired-lastArm;
        float travel=Max(18*dt,delta.magnitude*Dmp(6,dt));
        if(lastArm.sqrMagnitude<.01f||delta.sqrMagnitude<=travel*travel)return desired;
        var next=ClearHelmet(lastArm+delta.normalized*travel,pivot.y);
        if(FreePath(pivot,next,CameraRadius)>=next.magnitude)return next;
        var shorter=ClearHelmet(lastArm.normalized*Max(0,lastArm.magnitude-travel),pivot.y);
        var clear=shorter.normalized*FreePath(pivot,shorter,CameraRadius);
        // A sideways roll can carry the pivot around a pillar faster than the
        // boom retracts. Try a short arc on either side while still retracting,
        // rather than collapsing from full extension to the helmet in one tick.
        if(clear.sqrMagnitude<shorter.sqrMagnitude*.85f&&XZ(shorter).sqrMagnitude>.16f){
            float arc=Min(18,290*dt);
            foreach(int s in Both){
                var tangent=Q(0,s*arc)*shorter;
                if(FreePath(pivot,tangent,CameraRadius)>=tangent.magnitude)return tangent;
            }
        }
        // A strafe can block the previous frame's bearing at the new pivot.
        var raised=ClearHelmet(clear,pivot.y);
        if(raised.y>clear.y+.001f)return raised.normalized*FreePath(pivot,raised,CameraRadius);
        return clear;
    }

    CameraPose PlanView(Vector3 feet,float dt){
        var pivot=feet+Y(camHeight);
        var arm=screenRot*V(camSide,0,-camBack);
        // Keep the full boom behind the player during a dive from overhead.
        if(camAir>.001f&&arm.y<CameraFloor-pivot.y)
            arm-=Dir(azimuth)*((FloorReach()-camBack*Cos(tiltCam*Deg2Rad))*camAir);
        arm.y=Max(CameraFloor-pivot.y,arm.y);
        float span=arm.magnitude;
        float available=FreePath(pivot,arm,CameraRadius);
        // Collapse immediately, recover smoothly. Filter the obstruction ratio,
        // never the requested aim distance, shoulder change or mouse angles.
        float ratio=Min(available/span,Lerp(boomRatio,1,Dmp(8.7f,dt)));
        if(ratio>.9999f&&available>=span)ratio=1;
        float roomLeft=span*ratio;
        float pinch=S(1.95f,.48f,roomLeft)*S(.02f,.72f,span-roomLeft);
        float lift=Max(.48f*pinch,Lerp(avoidHeight,.67f*pinch,Dmp(10,dt)));
        Vector3 off=arm*ratio;
        if(lift>.001f||pinch>0){
            // Preserve a sightline beside the helmet even with the back against
            // masonry. Recast the entire displaced arm, including at a corner.
            var slide=(screenRot*Rt)*(camSide*(1-ratio)*pinch);
            var candidate=off+slide+Y(lift);
            float length=FreePath(pivot,candidate,CameraRadius);
            var adjusted=candidate.normalized*length;
            if(length<.82f&&pinch>.3f){
                // If the shoulder itself is boxed in, rise in the free vertical
                // space without crossing the adjacent wall or entering the head.
                var up=off+Y(1.14f*pinch);
                float rise=FreePath(pivot,up,CameraRadius);
                if(rise>length)adjusted=up.normalized*rise;
            }
            off=adjusted;
        }
        var final=ratio<1||boomRatio<1||slidingCamera?SlideCorner(pivot,off,dt):off;
        return new CameraPose{position=pivot+final,ratio=ratio,lift=lift,sliding=final!=off};
    }

    void CameraImpulse(ref Vector3 pos,ref Quaternion view){
        if(shake<=0&&camKick==0)return;
        float w=clock*42;
        var bounce=V(Sin(w*1.25f),Cos(w*1.41f),Sin(w*1.83f));
        // Reduce high-frequency noise near a face. Keep the deliberate upward
        // recoil and the player's mouse movement independent of the vibration.
        float close=S(6.5f,2.8f,Range);
        float energy=shake*camVibration*(1-close*Lerp(.36f,.72f,lensAim));
        pos+=view*bounce*(Min(energy,1)*.045f);
        view*=Q(-camKick*camVibration+bounce.y*energy,bounce.x*energy,bounce.z*energy);
    }

    Vector3 SightPoint(Vector3 position,Quaternion view){
        // Use the new pose, before Handle consumes a throw or a shot. The Unity
        // camera still contains last frame's transform at this point in Update.
        CameraImpulse(ref position,ref view);
        var dir=view*F;
        float nearest=47;
        if(Physics.Raycast(position,dir,out var wall,nearest,StageMask,QueryTriggerInteraction.Ignore)){
            nearest=wall.distance;
        }
        // Zone.Ray also returns a surface contact for decals. At a grazing
        // angle that contact is off the cursor. Only use its depth here.
        foreach(var z in zones)if(z.alive)z.Ray(position,dir,.02f,ref nearest,out _);
        // A column between the shoulder and the avatar must not turn a throw
        // backwards. Weapon traces still resolve cover from their own origins.
        float minDepth=Vector3.Dot(Me+Y(1.49f)-position,dir)+1.08f;
        return position+dir*Max(nearest,minDepth);
    }

    void Look(Command k,float dt){
        // Game sends a blank command on every menu -> play transition,
        // including F2, map and resume. Recover only the unsampled mouse delta.
        // Do not turn the closing click, Space or Tab into a combat input.
        if(!test&&mode==Mode.Play){
            if(!k.mouseSampled&&k.mouse.sqrMagnitude==0)k.mouse=Command.ReadMouse();
            if(Cursor.lockState!=CursorLockMode.Locked&&Application.isFocused)CursorMode(true);
        }
        if(k.lockTarget&&!Outcome)locked=!locked;
        if(k.swapShoulder)shoulderSign=-shoulderSign;
        // Keep the held lens and mouse gain through a roll. FrameCamera adds
        // clearance without changing from the mask to the survey bearing.
        bool canAim=mode==Mode.Play&&h.act!=Act.Death&&h.act!=Act.Rage&&!finishing;
        bool aiming=canAim&&k.aim;
        if(entry>0&&(k.mouse.sqrMagnitude>0||k.zoom!=0||k.swapShoulder||k.lockTarget||
                     k.aim||k.attack||k.shot||k.dodge))entry=0;
        zoomGoal=Clamp(zoomGoal-k.zoom*.075f,.81f,1.35f);
        lensAim=Lerp(lensAim,aiming?1:0,Dmp(16.6f,dt));
        h.aim=lensAim;
        FrameCamera(dt);
        var input=new Vector2(k.mouse.x*2.15f,-k.mouse.y*1.89f)*(sensitivity*(aiming?.72f:1));
        if(locked)TrackBoss(input,dt);
        else {
            // The final on-screen bearing is the free camera's starting point.
            yawOffset=pitchOffset=manualTime=trackYawRate=trackPitchRate=0;
            azimuth=DeltaAngle(0,azimuth+input.x);
            tiltCam=Clamp(tiltCam+input.y,-52,65);
        }
        screenRot=Q(tiltCam,azimuth);
        aimForward=screenRot*F;
        plannedFrom=Me;
        plannedView=PlanView(plannedFrom,dt);
        aimSpot=locked?AimCenter:SightPoint(plannedView.position,screenRot);
        h.forward=(aimSpot-(Me+Y(1.51f))).normalized;
        h.pitch=-Asin(Clamp(h.forward.y,-.89f,.89f))*Rad2Deg;
    }

    void CameraFollow(float dt){
        // Handle / TickActions may have moved the knight after Look. Recheck
        // clearance there, advancing the spring only once per rendered frame.
        var pose=plannedFrom==Me?plannedView:PlanView(Me,dt);
        boomRatio=pose.ratio;
        slidingCamera=pose.sliding;
        avoidHeight=pose.lift;
        Vector3 cpos=pose.position;
        lastArm=cpos-(Me+Y(camHeight));
        camRange=lastArm.magnitude;
        var q=screenRot;
        float fov=camFov+S(0,.66f,avoidHeight)*9;
        if(finishing||Outcome){returnFromMortal=0;Cinema(ref cpos,ref q,ref fov,dt);}
        else if(returnFromMortal>0){
            float rate=rolling||sweep||lensAim>.3f||velocity.sqrMagnitude>4?2.36f:1;
            returnFromMortal=Max(0,returnFromMortal-dt*rate);
            FrameMortal(ref cpos,ref q,ref fov);
        }
        CameraImpulse(ref cpos,ref q);
        if(entry>0){
            float blendIn=S(0,1,entry);
            var arc=VL(cpos,entryPoint,blendIn)-Z(.765f*Sin(entry*PI))+Y(.136f*Sin(entry*PI));
            cpos=arc;
            q=Quaternion.Slerp(q,entryRot,blendIn);
            fov=Lerp(fov,entryFov,blendIn);
        }
        eye.fieldOfView=Lerp(eye.fieldOfView,fov,Dmp(17,dt));
        eye.transform.SetPositionAndRotation(cpos,q);
        shake=Max(0,shake-dt*3.1f);camKick=Lerp(camKick,0,Dmp(12,dt));
    }
    partial void Cinema(ref Vector3 pos,ref Quaternion view,ref float fov,float dt);
}


