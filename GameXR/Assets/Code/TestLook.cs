using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    System.Action SaveLook(){
        var original=Me;
        var cam=eye.transform;
        var eyePose=(cam.position,cam.rotation,eye.fieldOfView);
        var turn=(locked,azimuth,tiltCam,yawOffset,pitchOffset,manualTime,screenRot);
        var tracking=(trackYawRate,trackPitchRate);
        var lens=(lensAim,zoomGoal,zoomIn,shoulderSign,shoulderBlend,sensitivity);
        var boom=(camSide,camHeight,camBack,camFov,camRange,camSprint);
        var frame=(camNear,camAir,camNarrow,entry,camKick,shake);
        var wall=(boomRatio,avoidHeight,slidingCamera,lastArm,plannedFrom,plannedView);
        var aim=(aimSpot,aimForward,h.aim,h.pitch,h.forward,m.open);
        void Restore(){
            knight.root.position=original;
            (locked,azimuth,tiltCam,yawOffset,pitchOffset,manualTime,screenRot)=turn;
            (trackYawRate,trackPitchRate)=tracking;
            (lensAim,zoomGoal,zoomIn,shoulderSign,shoulderBlend,sensitivity)=lens;
            (camSide,camHeight,camBack,camFov,camRange,camSprint)=boom;
            (camNear,camAir,camNarrow,entry,camKick,shake)=frame;
            (boomRatio,avoidHeight,slidingCamera,lastArm,plannedFrom,plannedView)=wall;
            (aimSpot,aimForward,h.aim,h.pitch,h.forward,m.open)=aim;
            cam.SetPositionAndRotation(eyePose.position,eyePose.rotation);
            eye.fieldOfView=eyePose.fieldOfView;
        }
        return Restore;
    }

    // Called explicitly by the probe driver after BeginPlay. Do not advance
    // combat, audio, particles, the frame counter or the game's random stream.
    public void VerifyLook(){
        if(mode!=Mode.Play||knight==null||beast==null||eye==null){
            Debug.Log("AUDIT LOOK ok=False reason=before-play");
            return;
        }
        var cam=eye.transform;
        var Restore=SaveLook();

        int errors=0,checks=0,hz=0,samples=0;
        string phase="start";
        void Expect(bool pass,string reason){
            checks++;
            if(pass)return;
            if(++errors<=6)
                Debug.Log($"AUDIT LOOK fail={reason} hz={hz} phase={phase} sample={samples} hero={Me:F3} eye={cam.position:F3}");
        }
        float dt=0;
        void Step(Command k,int count=1){
            for(int i=0;i<count;i++){
                Look(k,dt);
                CameraFollow(dt);
            }
        }
        float Bearing()=>Az(cam.forward);
        float Elevation()=>-Asin(Clamp(cam.forward.y,-1,1))*Rad2Deg;
        float Side()=>Vector3.Dot(cam.position-Me,cam.right);
        float OffCentre(Vector3 target){
            var v=eye.WorldToViewportPoint(target);
            return v.z<=0?10:Max(Abs(v.x-.5f),Abs(v.y-.5f));
        }

        float maxRateError=0,maxLockError=0;
        Vector3 reference=O;
        void Controls(int rate){
            Restore();
            hz=rate;dt=1f/rate;
            int before=errors;
            phase="first";
            Expect(!locked&&lensAim<.01f,"initial-state");
            // Include the menu fly-in even though -trial generally skips it.
            entry=1;
            shake=camKick=0;
            float yaw=azimuth,pitch=tiltCam;
            Step(new Command{mouse=new Vector2(2,-1)});
            float first=DeltaAngle(yaw,Bearing());
            Expect(Abs(first-4.3f*sensitivity)<.02f&&Abs(Elevation()-pitch-1.89f*sensitivity)<.02f,"first-rotation");
            Expect(entry==0&&!locked&&lensAim<.01f,"first-input");
            Expect(Vector3.Dot(cam.forward,aimForward)>.9999f,"camera-axis");
            var ray=eye.ViewportPointToRay(V(.5f,.5f,0));
            Expect(Vector3.Cross(aimSpot-ray.origin,ray.direction).magnitude<.10f,"stale-ray");

            phase="rate";
            sensitivity=1;
            yaw=Bearing();pitch=Elevation();
            var drag=new Command{mouse=new Vector2(30*dt,-8*dt)};
            Step(drag,hz/2);
            drag.aim=true;
            Step(drag,hz/2);
            float pan=DeltaAngle(yaw,Bearing()),rise=Elevation()-pitch;
            Expect(Abs(pan-30*2.15f*.86f)<.03f&&Abs(rise-8*1.89f*.86f)<.03f,"mouse-gain");
            Expect(lensAim>.99f&&eye.fieldOfView<49,"ads");
            Step(default,hz);
            float baseline=camRange;
            Step(new Command{zoom=2});
            Step(default,hz/2);
            Expect(camRange<baseline*.92f,"zoom-in");
            Step(new Command{zoom=-2});
            Step(default,hz/2);
            Expect(Abs(camRange-baseline)<.04f,"zoom-out");

            phase="lock";
            m.open=false;
            Step(new Command{lockTarget=true,aim=true});
            var ads=new Command{aim=true};
            Step(ads,2*hz);
            float centre=OffCentre(beast.Mask);
            Expect(locked&&(aimSpot-beast.Mask).sqrMagnitude<.0001f&&centre<.025f,"mask");
            m.open=true;
            Step(ads,hz);
            centre=Max(centre,OffCentre(beast.Heart));
            Expect(locked&&(aimSpot-beast.Heart).sqrMagnitude<.0001f&&centre<.025f,"weak-point");
            maxLockError=Max(maxLockError,centre);

            phase="deviation";
            yaw=Bearing();pitch=Elevation();
            Step(new Command{aim=true,mouse=new Vector2(12,-5)});
            float manual=DeltaAngle(yaw,Bearing());
            Expect(locked&&manual>17&&Elevation()-pitch>6,"manual-lock");
            Step(ads,hz/2);
            Expect(Abs(DeltaAngle(yaw,Bearing())-manual)<.08f,"early-return");
            Step(ads,hz/2);
            float residual=DeltaAngle(yaw,Bearing());
            Expect(residual>0&&residual<manual*.2f,"return-spring");
            Step(ads,hz);
            Expect(locked&&Abs(DeltaAngle(yaw,Bearing()))<.08f&&Abs(Elevation()-pitch)<.08f,"recentre");
            var result=V(pan,rise,residual);
            if(rate==60)reference=result;
            else maxRateError=Max(maxRateError,(result-reference).magnitude);
            Expect(maxRateError<.06f,"rate-dependence");

            phase="unlock";
            Step(new Command{aim=true,mouse=new Vector2(-7,4)});
            var previous=cam.rotation;
            Step(new Command{aim=true,lockTarget=true});
            Expect(!locked&&Quaternion.Angle(previous,cam.rotation)<.1f,"unlock-snap");
            Step(default,hz);
            Expect(Quaternion.Angle(previous,cam.rotation)<.1f,"unlock-drift");

            phase="shoulder";
            float right=Side();
            Step(new Command{swapShoulder=true});
            Step(default,hz/2);
            float left=Side();
            Step(new Command{swapShoulder=true});
            Step(default,hz/2);
            Expect(right>.6f&&left<-.6f&&Abs(Side()-right)<.035f,"swap-and-return");
            Debug.Log($"AUDIT LOOK controls hz={hz} ok={before==errors} first={first:F3} pan={pan:F4} pitch={rise:F4} lockErr={centre:F5} manual={manual:F2} residual1s={residual:F4} shoulders={right:F2}/{left:F2}/{Side():F2}");
        }

        int contacts=0,collisions=0,hidden=0;
        float minY=float.PositiveInfinity,minHelmet=float.PositiveInfinity,maxStep=0;
        float maxHero=0,maxCorrection=0;
        string worst="";
        Vector3 lastCorrection=O;
        Vector3 Reachable(Vector3 p){
            // Same two arena constraints and passive bench contact as walking.
            // Never use the destructive charge path in a diagnostic.
            return limit(Benches(limit(p,.423f),.364f,false,O),.397f);
        }
        void BeginRoute(string name,Vector3 start){
            Restore();
            phase=name;
            entry=shake=camKick=0;
            sensitivity=1;
            knight.root.position=Reachable(start);
        }
        void Drive(Vector3 next,float yaw,float pitch,bool aiming,bool swap,int index){
            float gain=aiming?.72f:1;
            var input=new Vector2(DeltaAngle(azimuth,yaw)/(2.15f*gain),(tiltCam-pitch)/(1.89f*gain));
            var prior=cam.position;
            var start=Me;
            // Match the real order: sample the mouse, move the knight, then
            // resolve the boom again from the new pivot on this same tick.
            Look(new Command{mouse=input,aim=aiming,swapShoulder=swap},dt);
            knight.root.position=Reachable(Vector3.MoveTowards(start,next,6.48f*dt));
            CameraFollow(dt);
            samples++;
            var pos=cam.position;
            var offset=pos-(Me+Y(camHeight));
            var nominal=screenRot*V(camSide,0,-camBack);
            nominal.y=Max(CameraFloor-Me.y-camHeight,nominal.y);
            var correction=offset-nominal;
            if(index>0){
                maxStep=Max(maxStep,Vector3.Distance(prior,pos));
                maxHero=Max(maxHero,Vector3.Distance(start,Me));
                float change=Vector3.Distance(lastCorrection,correction);
                if(change>maxCorrection){maxCorrection=change;worst=phase+"@"+index;}
            }
            lastCorrection=correction;
            if(Physics.CheckCapsule(Me+Y(.4f),Me+Y(1.54f),.325f,StageMask,QueryTriggerInteraction.Ignore)){
                var hits=Physics.OverlapCapsule(Me+Y(.4f),Me+Y(1.54f),.325f,StageMask,QueryTriggerInteraction.Ignore);
                Expect(false,"invalid-hero-"+(hits.Length>0?hits[0].name:"unknown"));
            }
            if(boomRatio<.98f)contacts++;
            float helmet=Vector3.Distance(pos,knight.Eye);
            minHelmet=Min(minHelmet,helmet);
            minY=Min(minY,pos.y);
            Expect(pos.sqrMagnitude<10000&&pos.y>=CameraFloor-.005f&&helmet>.23f,"camera-clearance");
            Expect(Abs(DeltaAngle(Bearing(),yaw))<.04f&&Abs(Elevation()-Clamp(pitch,-52,65))<.04f,"steering");
            // Independent PhysX queries at the actual transform. Check the
            // near plane envelope as well as the segment back to the knight.
            if(Physics.CheckSphere(pos,.18f,StageMask,QueryTriggerInteraction.Ignore)){
                collisions++;
                Expect(false,"overlap");
            }
            if(offset.sqrMagnitude>.0001f&&Physics.SphereCast(Me+Y(camHeight),.14f,offset.normalized,
                out var hit,offset.magnitude,StageMask,QueryTriggerInteraction.Ignore)){
                hidden++;
                Expect(false,"blocked-"+hit.collider.name);
            }
        }
        void Routes(int rate){
            hz=rate;dt=1f/hz;
            maxStep=maxHero=maxCorrection=0;
            minY=minHelmet=float.PositiveInfinity;
            int start=samples,before=errors;
            int steps=2*hz;
            phase="bench-regression";
            foreach(var at in new[]{V(-8.830f,0,14.459f),V(-8.798f,0,14.403f),V(-8.767f,0,14.353f),
                                    V(8.963f,0,-10.006f),V(8.961f,0,-9.931f),V(8.915f,0,10.330f)}){
                var reachable=Reachable(at);
                Expect(!Physics.CheckCapsule(reachable+Y(.4f),reachable+Y(1.54f),.325f,StageMask,QueryTriggerInteraction.Ignore),
                       "bench-reprojection");
            }
            for(int j=0;j<Nave.columns.Length;j++){
                var pillar=Nave.columns[j];
                // There is no human-width gap between the brazier and pillar.
                // Sweep one continuous path around the combined footprint.
                Vector3 half=O;
                foreach(var bowl in Nave.sconces)
                    if(XZ(bowl-pillar).sqrMagnitude<4)half=XZ(bowl-pillar)*.5f;
                var middle=pillar+half;
                BeginRoute("pillar-"+j,middle+Z(1.43f));
                if(half.sqrMagnitude>0){
                    // Reproduce the exact blocked approach seen in lookA.log.
                    foreach(int s in Both){
                        var pinned=limit(pillar+half.normalized*1.43f+Z(.001f*s),.423f);
                        Expect(XZ(pinned-pillar).magnitude>=1.188f&&
                               XZ(pinned-(pillar+2*half)).magnitude>=1.068f,"paired-obstacles");
                    }
                }
                int prior=contacts;
                for(int i=0;i<=steps;i++){
                    float t=(float)i/steps;
                    float angle=(j%2==0?360:-360)*t;
                    var radial=Dir(angle);
                    var point=middle+radial*(1.43f+.095f*Sin(t*Tau*2))+X(half.magnitude*Clamp(radial.x*3,-1,1));
                    Drive(point,angle+17+51*Sin(t*Tau),24*Sin(2*t*Tau),i>=hz,i==hz,i);
                }
                Expect(contacts>prior,"column-untested");
            }
            int pillars=contacts;
            void Edge(string name,Vector3 from,Vector3 to,float inward){
                BeginRoute(name,from);
                int prior=contacts;
                for(int i=0;i<=steps;i++){
                    float t=(float)i/steps;
                    Drive(VL(from,to,t),inward+74*Sin(t*Tau),68*Sin(2*t*Tau),i<hz,i==hz,i);
                }
                Expect(contacts>prior,"wall-untested");
            }
            foreach(int s in Both){
                Edge("aisle-"+s,V(12.56f*s,0,-16),V(12.56f*s,0,-5.5f),-90*s);
                Edge("side-"+s,V(15.27f*s,0,-4),V(15.27f*s,0,4),-90*s);
                Edge("end-"+s,V(-6,0,19.32f*s),V(6,0,19.32f*s),s<0?0:180);
            }
            BeginRoute("floor",O);
            Drive(O,0,-80,false,false,0);
            Expect(Abs(cam.position.y-CameraFloor)<.015f,"floor-limit");
            // This deliberate single-step reversal is not part of the travel metric.
            Drive(O,0,80,false,false,0);
            Expect(cam.position.y>3,"down-angle");
            Debug.Log($"AUDIT LOOK geometry hz={hz} ok={before==errors} samples={samples-start} columns={Nave.columns.Length} walls=6 wallFrames={contacts-pillars} minY={minY:F3} helmet={minHelmet:F3} maxStep={maxStep:F3} heroStep={maxHero:F3} correction={maxCorrection:F3} worst={worst}");
        }

        bool complete=false;
        try{
            Physics.SyncTransforms();
            Controls(60);
            Controls(30);
            Controls(24);
            Routes(60);
            Routes(30);
            complete=true;
        }finally{
            Restore();
            Physics.SyncTransforms();
            Debug.Log($"AUDIT LOOK ok={complete&&errors==0} level={Chapter.Level} checks={checks} errors={errors} samples={samples} contacts={contacts} overlaps={collisions} blocked={hidden} rateError={maxRateError:F5} lockError={maxLockError:F5}");
        }
    }

    // The two production launch routines supply their final direction to Cue
    // immediately before playing audio, applying recoil and evaluating damage.
    // Stop only this explicit probe there, before any of those side effects.
    sealed class LaunchReading:System.Exception {
        public readonly Vector3 origin,direction;
        public LaunchReading(Vector3 p,Vector3 d){origin=p;direction=d;}
    }
    bool readingLaunch;
    partial void ObserveLaunch(Sound cue,Vector3 origin,Vector3 direction){
        if(readingLaunch&&(cue==Sound.Fire||cue==Sound.Throw))throw new LaunchReading(origin,direction);
    }

    public void VerifyAim(){
        if(!test||mode!=Mode.Play||knight==null||beast==null||eye==null||!hand||swordMob.Count!=0){
            Debug.Log("AUDIT AIM ok=False reason=requires-fresh-probe");
            return;
        }
        var restoreView=SaveLook();
        var hero=knight;
        var pose=h;
        var settings=(clock,camVibration,velocity,raging,shots,autoLoad,throwAt);
        var flight=(blade,flightTime,spinTime,looseTime,impactDelay,falling);
        var steel=(bladePosition,bladeVelocity,bladeOmega,bladePose,stuck,lodged);
        Knight sample=null;
        const float dt=1f/60;
        int cases=0,errors=0;
        float maxBullet=0,maxThrow=0,maxSight=0,minShoulder=10,minProjection=10;
        float farNoise=0,nearNoise=0;
        var cam=eye.transform;
        bool complete=false;

        void Frame(Command k,int count=1){
            for(int i=0;i<count;i++){Look(k,dt);CameraFollow(dt);}
        }
        LaunchReading ReadLaunch(bool toss){
            h.act=toss?Act.Throw:Act.Blast;
            h.u=toss?.49f:.182f;
            h.gun=toss?0:1;
            h.held=true;
            h.shots=shots=8;
            blade=Blade.Hand;
            throwAt=aimSpot;
            knight.Animate(h,dt);
            readingLaunch=true;
            try{
                if(toss)Cast();else Shoot();
                throw new System.InvalidOperationException("Missing launch cue");
            }catch(LaunchReading reading){
                return reading;
            }finally{
                readingLaunch=false;
                blade=Blade.Hand;
                h.held=true;
            }
        }
        // Independent closest approach of the tip, not a straight-line test
        // against the compensated launch vector.
        float ThrowMiss(Vector3 target){
            float Separation(float t){
                var tip=bladePosition+bladeVelocity*t-Y(.5f*gravityBlade*t*t)
                       +(bladeVelocity-Y(gravityBlade*t)).normalized*Nose;
                return (tip-target).sqrMagnitude;
            }
            float lo=0,hi=1.35f;
            for(int i=0;i<22;i++){
                float a=Lerp(lo,hi,1f/3),b=Lerp(lo,hi,2f/3);
                if(Separation(a)<Separation(b))hi=b;else lo=a;
            }
            return Sqrt(Separation((lo+hi)*.5f));
        }

        void ReadPair(int side){
            // Real shoulder position and on-screen head, independent of the
            // shoulder setting. This also catches a sign reversal on a swap.
            var target=locked?AimCenter:aimSpot;
            float lateral=side*Vector3.Dot(cam.position-Me,cam.right);
            float sight=Vector3.Cross(target-cam.position,cam.forward).magnitude;
            var shot=ReadLaunch(false);
            float projection=side*(.5f-eye.WorldToViewportPoint(knight.Eye).x);
            var shotLine=target-shot.origin;
            float bullet=Vector3.Cross(shotLine,shot.direction).magnitude;
            var cast=ReadLaunch(true);
            float tip=ThrowMiss(target);
            maxBullet=Max(maxBullet,bullet);
            maxThrow=Max(maxThrow,tip);
            maxSight=Max(maxSight,sight);
            minShoulder=Min(minShoulder,lateral);
            minProjection=Min(minProjection,projection);
            bool ok=lateral>.6f&&projection>.05f&&sight<.09f&&bullet<.015f&&tip<.055f
                    &&Vector3.Dot(shotLine,shot.direction)>0&&Vector3.Dot(target-cast.origin,cast.direction)>0
                    &&Vector3.Dot(bladeVelocity.normalized,cast.direction)>.9999f;
            if(!ok)errors++;
            cases++;
            Debug.Log($"AUDIT AIM mode={(locked?(m.open?"heart":"mask"):"free")} side={side} ok={ok} gun={shot.direction:F4} throw={cast.direction:F4} gunMiss={bullet:F4} tipMiss={tip:F4} sight={sight:F4} shoulder={lateral:F3} head={projection:F3}");
        }
        float Noise(float distance){
            knight.root.position=XZ(Boss)-Z(distance);
            float sum=0;
            for(int i=0;i<48;i++){
                clock=i*dt;
                var position=O;
                var view=I;
                CameraImpulse(ref position,ref view);
                sum+=(view*F-F).sqrMagnitude+position.sqrMagnitude;
            }
            return Sqrt(sum/48);
        }

        try{
            // A temporary copy uses the same authored sockets and release poses
            // without advancing the live knight's cloth or animation history.
            sample=new Knight();
            knight=sample;
            h=new Performance{gun=1,aim=1};
            knight.root.SetPositionAndRotation(XZ(Boss)-Z(9),I);
            Physics.SyncTransforms();
            entry=shake=camKick=0;
            velocity=O;raging=false;locked=false;m.open=false;
            shoulderBlend=shoulderSign=zoomGoal=zoomIn=boomRatio=1;
            azimuth=tiltCam=0;
            var ads=new Command{aim=true};
            var swap=new Command{aim=true,swapShoulder=true};
            for(int modeIndex=0;modeIndex<3;modeIndex++){
                m.open=modeIndex==2;
                if(modeIndex==1)Frame(new Command{aim=true,lockTarget=true});
                for(int s=1;s>=-1;s-=2){
                    h.act=Act.Rest;
                    if(s!=shoulderSign)Frame(swap);
                    Frame(ads,78);
                    if(!locked){
                        // Place the free reticle on the torso, distinct from
                        // both automatic targets, via actual mouse deltas.
                        for(int j=0;j<5;j++){
                            var to=chestZone.point-cam.position;
                            float dx=DeltaAngle(azimuth,Az(to));
                            float dy=-Atan2(to.y,XZ(to).magnitude)*Rad2Deg-tiltCam;
                            Frame(new Command{aim=true,mouse=new Vector2(dx/2.15f,-dy/1.89f)/(.72f*sensitivity)});
                        }
                    }
                    if(locked!=(modeIndex>0))errors++;
                    knight.root.rotation=Q(0,locked?Az(Boss-Me):azimuth);
                    ReadPair(s);
                }
            }
            camVibration=lensAim=shake=1;camKick=0;
            farNoise=Noise(9);
            nearNoise=Noise(2.8f);
            if(!(farNoise>0&&nearNoise>0&&nearNoise<farNoise*.4f))errors++;
            complete=true;
        }finally{
            readingLaunch=false;
            knight=hero;h=pose;
            (clock,camVibration,velocity,raging,shots,autoLoad,throwAt)=settings;
            (blade,flightTime,spinTime,looseTime,impactDelay,falling)=flight;
            (bladePosition,bladeVelocity,bladeOmega,bladePose,stuck,lodged)=steel;
            if(sample!=null){
                sample.root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(sample.root.gameObject);
            }
            restoreView();
            Physics.SyncTransforms();
            Debug.Log($"AUDIT AIM ok={complete&&errors==0&&cases==6} level={Chapter.Level} cases={cases} errors={errors} gunMax={maxBullet:F4} tipMax={maxThrow:F4} sightMax={maxSight:F4} shoulderMin={minShoulder:F3} headMin={minProjection:F3} noiseNearFar={nearNoise/Max(.00001f,farNoise):F3}");
        }
    }

    // Uses a disabled camera with explicit pixel dimensions. Neither the
    // presentation camera, the desktop resolution nor HUD settings change.
    public void VerifyTracking(){
        if(!test||mode!=Mode.Play||knight==null||beast==null||eye==null){
            Debug.Log("AUDIT TRACK ok=False reason=requires-probe");
            return;
        }
        var restore=SaveLook();
        var liveEye=eye;
        var livePose=h;
        var bossPose=(beast.root.position,beast.root.rotation);
        var rig=new GameObject("Tracking probe");
        var probe=rig.AddComponent<Camera>();
        probe.CopyFrom(liveEye);
        probe.enabled=false;
        var cam=probe.transform;
        var ads=new Command{aim=true};
        int errors=0,projections=0,frames=0;
        float worstPixel=0,worstRay=0,worstTurn=0;
        bool complete=false;

        void Settle(int count,float dt){
            for(int i=0;i<count;i++){Look(ads,dt);CameraFollow(dt);}
        }
        void Place(Vector3 hero,Vector3 boss,bool follow){
            knight.root.position=hero;
            beast.root.SetPositionAndRotation(boss,Q(0,180));
            RefreshZones();
            h.act=Act.Rest;h.u=0;m.open=false;
            entry=camKick=shake=azimuth=tiltCam=0;
            locked=follow;
            trackYawRate=trackPitchRate=yawOffset=pitchOffset=manualTime=0;
            camNear=camAir=camNarrow=camSprint=avoidHeight=0;
            shoulderBlend=shoulderSign=boomRatio=zoomGoal=zoomIn=lensAim=sensitivity=1;
            slidingCamera=false;lastArm=O;
            Settle(120,1f/60);
        }
        void ScreenTest(int width,int height){
            var surface=new RenderTexture(width,height,0);
            float pixel=0,miss=0;
            int hitsOnMask=0,before=errors;
            try{
                probe.targetTexture=surface;
                probe.rect=new Rect(0,0,1,1);
                probe.aspect=width/(float)height;
                probe.ResetProjectionMatrix();
                var centre=V(width*.5f,height*.5f,0);
                if(probe.pixelWidth!=width||probe.pixelHeight!=height)errors++;
                foreach(float wheel in new[]{0f,4f,-6f}){
                    Place(O,Z(9),false);
                    var k=ads;k.zoom=wheel;
                    Look(k,1f/60);CameraFollow(1f/60);
                    Settle(60,1f/60);
                    if(Abs(zoomIn-Clamp(1-.075f*wheel,.81f,1.35f))>.001f)errors++;
                    // Deliberately graze the side of the mask. Centred samples
                    // alone miss the surface-normal bias of an expanded hitbox.
                    for(int i=0;i<8;i++){
                        var to=skull.point+X(.68f*skull.radius)-cam.position;
                        float dx=DeltaAngle(azimuth,Az(to));
                        float dy=-Atan2(to.y,XZ(to).magnitude)*Rad2Deg-tiltCam;
                        k=ads;k.mouse=new Vector2(dx/2.15f,-dy/1.89f)/.72f;
                        Look(k,1f/60);CameraFollow(1f/60);
                    }
                    var centreRay=probe.ScreenPointToRay(centre);
                    float reach=40;
                    if(skull.Ray(centreRay.origin,centreRay.direction,0,ref reach,out _))hitsOnMask++;
                    for(int pass=0;pass<3;pass++){
                        if(pass>0){
                            m.open=pass==2;
                            k=ads;k.lockTarget=pass==1;
                            Look(k,1f/60);CameraFollow(1f/60);
                            Settle(72,1f/60);
                        }
                        var point=pass==0?aimSpot:pass==1?beast.Mask:beast.Heart;
                        var vp=probe.WorldToViewportPoint(point);
                        // GothicHUD uses normalized coordinates, with Y inverted
                        // for the UI. ScreenPointToRay takes bottom-left pixels.
                        var cursor=pass==0?centre:V(width*vp.x,height-height*(1-vp.y),0);
                        var screen=probe.WorldToScreenPoint(aimSpot);
                        var ray=probe.ScreenPointToRay(cursor);
                        pixel=Max(pixel,new Vector2(screen.x-cursor.x,screen.y-cursor.y).magnitude);
                        miss=Max(miss,Vector3.Cross(point-ray.origin,ray.direction).magnitude);
                        if(screen.z<=0||vp.x<0||vp.x>1||vp.y<0||vp.y>1||locked!=(pass>0))errors++;
                        projections++;
                    }
                }
                if(!(hitsOnMask==3&&pixel<=.75f&&miss<=.0015f))errors++;
                worstPixel=Max(worstPixel,pixel);worstRay=Max(worstRay,miss);
                Debug.Log($"AUDIT TRACK size={width}x{height} ok={before==errors} zoomHits={hitsOnMask}/3 pixels={pixel:F4} rayMM={miss*1000:F3}");
            }finally{
                probe.targetTexture=null;
                if(surface.IsCreated())surface.Release();
                UnityEngine.Object.Destroy(surface);
            }
        }

        void Motion(int hz,string path,float duration,float allowed){
            float dt=1f/hz;
            int count=RoundToInt(hz*duration);
            bool roll=path=="roll",dive=path=="dive",cross=path=="cross";
            Place(roll?X(-1.75f):O,Z(roll?4.7f:9),true);
            Vector3 offset=AimCenter-Boss;
            float peak=0,sum=0,step=0,translation=0,closest=100;
            int behind=0;
            bool valid=true;
            void Tick(Vector3 hero,Vector3 boss,bool sample){
                var previous=cam.rotation;
                var origin=cam.position;
                Look(ads,dt);
                // Match Game.DoTick. The boss and player move after the input
                // sample, before the final view for this frame is presented.
                beast.root.position=boss;
                knight.root.position=hero;
                CameraFollow(dt);
                frames++;
                float turn=Quaternion.Angle(previous,cam.rotation);
                float travel=Vector3.Distance(origin,cam.position);
                step=Max(step,turn);
                translation=Max(translation,travel);
                var line=AimCenter-cam.position;
                closest=Min(closest,line.magnitude);
                if(Vector3.Dot(line,cam.forward)<=0)behind++;
                if(!(turn<=270*dt+.02f&&travel<1.6f&&cam.position.y>=CameraFloor-.005f))valid=false;
                if(!sample)return;
                float angle=Vector3.Angle(line,cam.forward);
                peak=Max(peak,angle);
                sum+=angle*angle;
            }
            for(int i=1;i<=count;i++){
                float u=i/(float)count;
                Vector3 player=O,target;
                if(roll){
                    h.act=Act.Roll;h.u=u;
                    player=X(-1.75f+3.5f*(.32f*u+.68f*Ease(u)));
                    target=Z(4.7f);
                }else if(dive){
                    float flight=S(.114f,.749f,u);
                    float height=5.281f*S(.122f,.359f,u)*S(.752f,.555f,u);
                    target=Z(Lerp(9,2.91f,flight))+Y(height);
                }else if(cross){
                    // Pass through the lens itself, then put the target behind
                    // the hero. Facing error is undefined at zero separation.
                    float gap=(.5f-u)*12;
                    var mark=cam.position+cam.forward*gap;
                    target=mark-offset;
                }else target=V(3.1f*Sin(Tau*u),0,8.5f+.5f*Cos(Tau*u));
                Tick(player,target,!cross);
            }
            h.act=Act.Rest;h.u=0;
            var settle=cross?Z(-7):Boss;
            for(int i=0;i<2*hz;i++)Tick(Me,settle,false);
            float recovery=Vector3.Angle(AimCenter-cam.position,cam.forward);
            float rms=Sqrt(sum/count);
            valid&=recovery<.5f&&(cross?(behind>0&&closest<.6f):(peak<=allowed&&behind==0));
            if(!valid)errors++;
            worstTurn=Max(worstTurn,step*hz);
            string accuracy=cross?"through-lens":$"rms={rms:F2} peak={peak:F2}";
            Debug.Log($"AUDIT TRACK path={path} hz={hz} ok={valid} {accuracy} step={step:F2} rate={step*hz:F1} move={translation:F3} closest={closest:F3} behind={behind} recovered={recovery:F3}");
        }

        try{
            eye=probe;
            h=new Performance();
            Physics.SyncTransforms();
            ScreenTest(1280,720);
            ScreenTest(1920,1080);
            ScreenTest(2520,1080);
            ScreenTest(2560,1080);
            ScreenTest(1440,1080);
            probe.aspect=16f/9;
            foreach(int rate in new[]{60,30,24}){
                Motion(rate,"strafe",3,7);
                Motion(rate,"roll",.626f,15);
                Motion(rate,"dive",4.61f,21);
                Motion(rate,"cross",1,0);
            }
            complete=true;
        }finally{
            eye=liveEye;h=livePose;
            beast.root.SetPositionAndRotation(bossPose.position,bossPose.rotation);
            restore();
            RefreshZones();
            Physics.SyncTransforms();
            UnityEngine.Object.Destroy(rig);
            Debug.Log($"AUDIT TRACK ok={complete&&errors==0} level={Chapter.Level} errors={errors} projections={projections} samples={frames} maxPixels={worstPixel:F4} rayMM={worstRay*1000:F3} maxRate={worstTurn:F2}");
        }
    }

    // One chapter, no display-mode changes. Exercise Handle, the camera and
    // Cast with a temporary knight, stopping at the weapon's launch cue.
    public void VerifyViewports(){
        if(!test||mode!=Mode.Play||!hand||shots<=0||hp<=0||finishing||won||hitMob.Count!=0||swordMob.Count!=0){
            Debug.Log("AUDIT VIEWPORT ok=False reason=requires-fresh-probe");
            return;
        }
        var restore=SaveLook();
        var live=(eye,knight,h);
        var bossPose=(beast.root.position,beast.root.rotation);
        var controls=(attackBuffer,throwBuffer,shotBuffer,dodgeBuffer,reloadBuffer,finishPending);
        var action=(actTime,duration,lastU,actionHit,tagged,recallOnRelease);
        var launch=(throwAt,velocity,raging,blade,flightTime,spinTime,looseTime);
        var steel=(bladePosition,bladeVelocity,bladeOmega,bladePose,impactDelay,falling);
        var attachment=(stuck,lodged);
        var rig=new GameObject("Viewport probe");
        var probe=rig.AddComponent<Camera>();
        probe.CopyFrom(eye);
        probe.enabled=false;
        var cam=probe.transform;
        Knight sample=null;
        const float dt=1f/60;
        int errors=0,frames=0,panels=0,launches=0,releaseChecks=0;
        int extraThrows=Chapter.Level==3?8:0;
        float maxJump=0,maxAngle=0,maxShot=0,maxPair=0,maxInputMiss=0;
        bool complete=false;
        string phase="setup";
        void Check(bool valid,string reason){
            if(!valid&&++errors<=6)
                Debug.Log($"AUDIT VIEWPORT fail={reason} phase={phase} size={probe.pixelWidth}x{probe.pixelHeight} frame={frames} hero={Me:F3} eye={cam.position:F3}");
        }

        // Movement uses the game's velocity, facing and collision constraints.
        // Leave damage, animated AI, footsteps and particles outside the probe.
        void Step(Command k,int count=1,bool measure=true){
            for(int i=0;i<count;i++){
                var from=Me;
                var prev=cam.position;
                var turn=cam.rotation;
                Look(k,dt);
                Handle(k,dt);
                Vector3 move=velocity*dt;
                if(act==Act.Throw){
                    float u=h.u;
                    h.u=Min(1,u+dt/duration);
                    move+=knight.Front*((S(.211f,.612f,h.u)-S(.211f,.612f,u))*.464f);
                }
                var next=limit(from+move,.423f);
                knight.root.position=limit(Benches(next,.364f,false,move.normalized),.397f);
                h.move=Vector3.ClampMagnitude((Me-from)/dt,velocity.magnitude);
                if(act==Act.Throw)knight.Animate(h,dt);
                CameraFollow(dt);
                frames++;
                if(!measure)continue;
                float jump=((cam.position-prev)-(Me-from)).magnitude;
                float angle=Quaternion.Angle(turn,cam.rotation);
                maxJump=Max(maxJump,jump);maxAngle=Max(maxAngle,angle);
                Check(jump<CameraRadius+.27f*camBack&&angle<270*dt+.03f,"discontinuity");
                Check(cam.position.y>=CameraFloor-.005f&&
                      !Physics.CheckSphere(cam.position,CameraRadius*.70f,StageMask,QueryTriggerInteraction.Ignore)&&
                      !Physics.Linecast(Me+Y(camHeight),cam.position,StageMask,QueryTriggerInteraction.Ignore),"clipping");
            }
        }

        void StartRoute(Vector3 position,float yaw){
            knight.root.SetPositionAndRotation(position,Q(0,yaw));
            h=new Performance();
            locked=false;m.open=false;blade=Blade.Hand;velocity=O;
            entry=shake=camKick=tiltCam=lensAim=yawOffset=pitchOffset=manualTime=0;
            camNear=camAir=camSprint=camNarrow=avoidHeight=trackYawRate=trackPitchRate=0;
            shoulderBlend=shoulderSign=boomRatio=zoomGoal=zoomIn=sensitivity=1;
            slidingCamera=false;lastArm=O;azimuth=yaw;
            Step(default,30,false);
        }

        // Positive only when the whole sphere fits between the four frustum
        // planes, independent of resolution, field of view and shoulder.
        float Margin(Vector3 p,float radius){
            var v=cam.InverseTransformPoint(p);
            float sy=Tan(probe.fieldOfView*Deg2Rad*.5f),sx=sy*probe.aspect;
            return Min((v.z*sx-Abs(v.x))/Sqrt(1+sx*sx),(v.z*sy-Abs(v.y))/Sqrt(1+sy*sy))-radius;
        }

        float ThrowThroughCentre(bool follow,bool close=false){
            phase=follow?"throw-lock":close?"throw-release":"throw-free";
            var ads=new Command{aim=true};
            Step(ads,68);
            // After a swap, steer onto the mask with mouse input, without
            // asking the lock to do any of the free camera's work.
            if(!follow){
                for(int i=0;i<18;i++){
                    var to=skull.point-cam.position;
                    float dx=DeltaAngle(azimuth,Az(to));
                    float dy=-Atan2(to.y,XZ(to).magnitude)*Rad2Deg-tiltCam;
                    var mouse=Vector2.ClampMagnitude(new Vector2(dx/2.15f,-dy/1.89f)/.72f,1.8f);
                    Step(new Command{aim=true,mouse=mouse});
                }
            }
            var centre=V(probe.pixelWidth*.5f,probe.pixelHeight*.5f,0);
            var ray=probe.ScreenPointToRay(centre);
            float distance=40;
            Check(locked==follow&&skull.Ray(ray.origin,ray.direction,0,ref distance,out _),"centre-zone");
            Check(Margin(Me+Y(1.55f),.14f)>0,"shoulder-outside");
            knight.Animate(h,dt);
            var inputRay=ray;
            Step(new Command{aim=true,attack=true,hold=true});
            for(int i=0;i<24&&act==Act.Throw&&h.u<.49f;i++){
                inputRay=probe.ScreenPointToRay(centre);
                Step(ads);
            }
            Check(act==Act.Throw&&h.u>=.49f,"throw-input");
            var point=follow?AimCenter:throwAt;
            // Handle samples the free cursor before the release lunge moves
            // the actor. Check that ray separately from the rendered follow-up.
            if(!follow){
                float inputMiss=Vector3.Cross(point-inputRay.origin,inputRay.direction).magnitude;
                maxInputMiss=Max(maxInputMiss,inputMiss);
                Check(inputMiss<.002f,"free-input-ray");
                // SightPoint uses the first expanded zone, not necessarily
                // the one whose centre the camera was steered towards.
                float depth=47;
                var first=FirstZone(inputRay.origin,inputRay.direction,.02f,ref depth,out _);
                Check(first==skull&&Abs(depth-Vector3.Dot(point-inputRay.origin,inputRay.direction))<.002f,
                      $"first-zone-{first?.part} depth={depth:F4} target={Vector3.Distance(point,inputRay.origin):F4}");
            }
            ray=probe.ScreenPointToRay(centre);
            float lineMiss=Vector3.Cross(point-ray.origin,ray.direction).magnitude;
            Check(Vector3.Dot(point-ray.origin,ray.direction)>0&&lineMiss<skull.radius*.30f,"centre-drift");
            readingLaunch=true;
            try{
                Cast();
                throw new System.InvalidOperationException("Missing throw cue");
            }catch(LaunchReading reading){
                launches++;
                Check(Vector3.Dot(reading.direction,ray.direction)>.90f,"reversed-blade");
            }finally{
                readingLaunch=false;blade=Blade.Hand;h.held=true;
            }
            // Intersect the actual gravity-corrected tip trajectory with the
            // plane normal to the central ray at the selected target's depth.
            Vector3 TipAt(float t)=>bladePosition+bladeVelocity*t-Y(.5f*gravityBlade*t*t)
                                  +(bladeVelocity-Y(gravityBlade*t)).normalized*Nose;
            // Cast tests the entire grip-to-tip segment before the first
            // flight tick. A forward-only root search cannot reach a plane
            // already behind the tip at t=0 (the predator's projecting mask).
            var startTip=TipAt(0);
            float ahead=Vector3.Dot(point-startTip,ray.direction);
            Vector3 tip;
            if(close){
                var grip=knight.RH;
                var span=startTip-grip;
                float length=span.magnitude;
                float along=Vector3.Dot(point-grip,ray.direction)/Vector3.Dot(span,ray.direction);
                var contact=FirstZone(grip,span.normalized,.107f,ref length,out _);
                Check(ahead<0&&along>0&&along<1&&contact==skull&&
                      !Physics.Linecast(Me+Y(1.42f),grip,StageMask,QueryTriggerInteraction.Ignore)&&
                      !Intersect(grip,span.normalized,length,.033f,out _),
                      $"release-contact-{contact?.part} ahead={ahead:F4} fraction={along:F4}");
                tip=grip+span*along;
                releaseChecks++;
                Debug.Log($"AUDIT VIEWPORT release size={probe.pixelWidth}x{probe.pixelHeight} zone={contact?.part} aheadMM={ahead*1000:F2} fraction={along:F5}");
            }else{
                float low=0,high=1.35f;
                Check(ahead>0&&Vector3.Dot(TipAt(high)-point,ray.direction)>0,$"flight-bracket ahead={ahead:F4}");
                for(int i=0;i<20;i++){
                    float mid=(low+high)*.5f;
                    if(Vector3.Dot(TipAt(mid)-point,ray.direction)<0)low=mid;else high=mid;
                }
                tip=TipAt((low+high)*.5f);
            }
            float error=Vector3.Distance(tip,point);
            maxShot=Max(maxShot,error);
            Check(error<Min(.035f,skull.radius*.075f)&&
                  Vector3.Cross(tip-ray.origin,ray.direction).magnitude<skull.radius*.35f,"tip-plane");
            h.act=Act.Rest;h.u=0;
            return lineMiss;
        }

        Vector3 Panel(int w,int height){
            int before=errors;
            var surface=new RenderTexture(w,height,0);
            try{
                probe.targetTexture=surface;
                probe.rect=new Rect(0,0,1,1);
                probe.aspect=w/(float)height;
                probe.ResetProjectionMatrix();
                probe.fieldOfView=55.5f;
                phase="free";
                Check(probe.pixelWidth==w&&probe.pixelHeight==height,"dimensions");
                StartRoute(Z(-6),0);
                var start=Me;
                Step(new Command{move=Vector2.up,rush=true,mouse=new Vector2(1.5f,0)});
                var forward=Dir(1.5f*2.15f);
                Step(new Command{move=Vector2.up,rush=true},35);
                var path=Me-start;
                float advance=Vector3.Dot(path,forward);
                Check(advance>3.1f&&advance<3.90f&&Vector3.Cross(path,forward).magnitude<.01f,"forward");
                var corner=Me;
                Step(new Command{move=Vector2.right},25);
                Check(!locked&&lensAim<.001f&&Vector3.Dot(cam.forward,forward)>.9999f&&
                      Vector3.Dot(Me-corner,cam.right)>1.1f&&Vector3.Dot(knight.Front,cam.right)>.97f,"independent-turn");

                phase="lock-strafe";
                Step(new Command{move=Vector2.left,lockTarget=true});
                Step(new Command{move=Vector2.left},35);
                Step(default,42);
                float gap=Margin(skull.point,skull.radius);
                Check(locked&&lensAim<.001f&&gap>0&&Margin(Me+Y(1.55f),.21f)>0&&
                      Vector3.Dot(knight.Front,XZ(Boss-Me).normalized)>.995f,"lock-without-ads");
                var projected=probe.WorldToViewportPoint(skull.point);
                float lockMiss=ThrowThroughCentre(true);
                phase="release";
                var old=cam.rotation;
                Step(new Command{aim=true,lockTarget=true,swapShoulder=true,zoom=2});
                Check(!locked&&Quaternion.Angle(old,cam.rotation)<.1f,"release-turn");
                if(Chapter.Level==3){
                    ThrowThroughCentre(false,true);
                    // Retain the same shoulder, zoom and mouse aiming. Allow
                    // for the previous release lunge and a full airborne arc.
                    beast.root.position=Z(6);
                    RefreshZones();
                    Physics.SyncTransforms();
                }
                float freeMiss=ThrowThroughCentre(false);
                if(Chapter.Level==3){
                    beast.root.position=Z(4);
                    RefreshZones();
                    Physics.SyncTransforms();
                }

                phase="wall";
                StartRoute(X(10.1f),-90);
                Step(new Command{move=Vector2.down},84);
                float compressed=boomRatio;
                Step(new Command{swapShoulder=true});
                Step(new Command{move=Vector2.up},120);
                Check(!locked&&lensAim<.001f&&compressed<.5f&&boomRatio>.97f&&camSide<-.6f,"wall-return");
                panels++;
                Debug.Log($"AUDIT VIEWPORT size={w}x{height} ok={before==errors} walk={advance:F3} margin={gap:F3} lockMM={lockMiss*1000:F2} freeMM={freeMiss*1000:F2} wall={compressed:F3}");
                return V(projected.x,projected.y,advance);
            }finally{
                probe.targetTexture=null;
                if(surface.IsCreated())surface.Release();
                UnityEngine.Object.Destroy(surface);
            }
        }

        void Pair(int w,int height,int wide,int tall){
            var a=Panel(w,height);
            var b=Panel(wide,tall);
            float difference=new Vector2((a.x-b.x)*wide,(a.y-b.y)*tall).magnitude;
            maxPair=Max(maxPair,difference);
            phase="same-aspect";
            Check(difference<.5f&&Abs(a.z-b.z)<.001f,"size-dependence");
        }
        try{
            sample=new Knight();
            knight=sample;eye=probe;
            beast.root.SetPositionAndRotation(Z(4),Q(0,180));
            RefreshZones();
            Physics.SyncTransforms();
            attackBuffer=throwBuffer=shotBuffer=dodgeBuffer=reloadBuffer=finishPending=0;
            raging=recallOnRelease=false;
            Pair(800,600,1600,1200);
            Pair(1280,800,1920,1200);
            Pair(1280,720,1920,1080);
            Pair(1680,720,2520,1080);
            complete=true;
        }finally{
            readingLaunch=false;
            (eye,knight,h)=live;
            (attackBuffer,throwBuffer,shotBuffer,dodgeBuffer,reloadBuffer,finishPending)=controls;
            (actTime,duration,lastU,actionHit,tagged,recallOnRelease)=action;
            (throwAt,velocity,raging,blade,flightTime,spinTime,looseTime)=launch;
            (bladePosition,bladeVelocity,bladeOmega,bladePose,impactDelay,falling)=steel;
            (stuck,lodged)=attachment;
            if(sample!=null){
                sample.root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(sample.root.gameObject);
            }
            UnityEngine.Object.Destroy(rig);
            beast.root.SetPositionAndRotation(bossPose.position,bossPose.rotation);
            restore();
            RefreshZones();
            Physics.SyncTransforms();
            Debug.Log($"AUDIT VIEWPORT ok={complete&&errors==0&&panels==8&&launches==16+extraThrows&&releaseChecks==extraThrows} level={Chapter.Level} errors={errors} sizes={panels} throws={launches} frames={frames} pairPX={maxPair:F4} inputMM={maxInputMiss*1000:F3} tipMM={maxShot*1000:F3} jump={maxJump:F3} turn={maxAngle:F2} releases={releaseChecks}");
        }
    }

    // -audit Resume. The gallery ignores hardware input under -probe. Seed
    // two temporary anatomical bookmarks and exercise its real navigation,
    // rendering and restoration paths without inflicting wounds or damage.
    public void VerifyResume(){
        if(!test||mode!=Mode.Play||crossing||inspecting||strikes.Count!=0||hidden.Count!=0)
            throw new System.InvalidOperationException("AUDIT RESUME requires a fresh fight");
        const float dt=1f/60;
        var restore=SaveLook();
        var nav=(mode,page,selection,mapPause,guideTab,dragSlider,uiSignal);
        var pointer=(reviewPointer,mouseX,mouseY,lastCursor,lockedNote,hoverGlow,frameTime);
        var gauges=(damageFlash,enemyFlash,shotFlash,refillFlash,hurtHold,enemyHold,seenShots,lastLife,lastBossLife,trailHp,shadowLife);
        var photo=(photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture);
        var gallery=(beforeInspection,readIndex,previousMask,priorNear,notes,cutAway,readFocus);
        var labels=(readTitle,readSubject,readCounter,notice,noticeTime,scarHintAge);
        var orbit=(lensYaw,lensTilt,orbitDist,lensDistance);
        var mask=eye.cullingMask;
        var near=eye.nearClipPlane;
        var draw=finalPass.drawUI;
        int checks=0,resumes=0;
        float maxError=0;
        void Require(bool good,string reason){
            checks++;
            if(!good)throw new System.InvalidOperationException($"AUDIT RESUME fail={reason} mode={mode} lock={locked}");
        }
        void Signal(KeyCode key){
            uiSignal=key;
            try{ViewUI(dt);}
            finally{uiSignal=KeyCode.None;}
        }
        void Frame(Command k){Look(k,dt);CameraFollow(dt);}
        void Turn(string route,bool expected){
            Require(mode==Mode.Play&&!inspecting&&locked==expected,route+"-state");
            float yaw=azimuth,pitch=tiltCam;
            Frame(new Command{mouse=new Vector2(1,-.5f),mouseSampled=true});
            var direction=eye.transform.forward;
            float dx=DeltaAngle(yaw,Az(direction));
            float dy=-Asin(Clamp(direction.y,-1,1))*Rad2Deg-pitch;
            var error=Max(Abs(dx-2.15f),Abs(dy-.945f));
            maxError=Max(maxError,error);
            Require(error<.035f&&lensAim<.001f&&locked==expected,route+"-first-delta");
            resumes++;
        }
        void AddMark(Zone z){
            strikes.Add(new Bookmark{rig=beast.rig,part=z.parent,point=z.local,zone=z.part,
                normal=z.parent.InverseTransformDirection(beast.Front),cause=Damage.Swing,
                generation=WoundLedger.Generation(beast.rig),contactIndex=-1});
        }
        void Gallery(Mode source){
            var position=eye.transform.position;
            var rotation=eye.transform.rotation;
            float fov=eye.fieldOfView;
            bool priorLock=locked;
            mode=source;
            Require(StartInspection()&&inspecting&&mode==Mode.Photo&&Fresco.still,"enter-V");
            Require(ScarInputs(dt)&&readIndex==1&&hidden.Count>0&&eye.cullingMask==(mask&~(1<<P.Effects)),"gallery-input");
            // Same index transition as Tab in ScarInputs; actual key polling
            // is intentionally disabled during the audit.
            readIndex=(readIndex+1)%strikes.Count;
            FrameSubject();
            lensYaw+=33;lensTilt-=8;lensDistance*=.6f;cutAway=!cutAway;
            FocusScar();
            Require(readIndex==0&&locked==priorLock&&Vector3.Distance(position,eye.transform.position)>.1f,"gallery-tab");
            var concealed=hidden.ToArray();
            EndInspection();
            Require(!inspecting&&!ScarInputs(dt)&&mode==source&&locked==priorLock,"exit-V");
            Require(hidden.Count==0&&System.Array.TrueForAll(concealed,r=>!r||!r.forceRenderingOff),"renderers");
            Require(!Fresco.still&&eye.cullingMask==mask&&Abs(eye.nearClipPlane-near)<.0001f&&finalPass.drawUI==draw,"render-state");
            Require(eye.transform.position==position&&Quaternion.Angle(eye.transform.rotation,rotation)<.1f&&
                    Abs(eye.fieldOfView-fov)<.001f,"orbit-restore");
        }
        try{
            sensitivity=1;shake=camKick=0;
            locked=false;entry=1;lensAim=0;
            reviewPointer=default;mapPause=false;
            Turn("start",false);
            Require(!StartInspection()&&!inspecting&&mode==Mode.Play,"empty-history");
            Turn("empty-V",false);
            AddMark(skull);AddMark(heart);
            Gallery(Mode.Play);
            Turn("free-V",false);
            Frame(new Command{lockTarget=true});
            for(int i=0;i<120;i++)Frame(default);
            Gallery(Mode.Play);
            Turn("locked-V",true);
            Signal(KeyCode.Escape);
            Require(mode==Mode.Pause&&!StartInspection(),"pause");
            Signal(KeyCode.Escape);
            Turn("pause",true);
            Signal(KeyCode.F1);
            Require(mode==Mode.Pause&&page==Page.Guide,"guide");
            int tab=guideTab;
            Signal(KeyCode.Tab);
            Require(guideTab!=tab&&locked,"guide-tab");
            Signal(KeyCode.F1);
            Turn("guide",true);
            Signal(KeyCode.M);
            Require(mode==Mode.Pause&&page==Page.Map,"map");
            Signal(KeyCode.M);
            Turn("map",true);
            Frame(new Command{lockTarget=true});
            Turn("unlock",false);
            Signal(KeyCode.F2);
            Require(mode==Mode.Photo&&!StartInspection(),"photo");
            Signal(KeyCode.Escape);
            Turn("photo",false);
            Signal(KeyCode.Escape);Signal(KeyCode.F2);Signal(KeyCode.F2);
            Require(mode==Mode.Pause,"photo-from-pause");
            Signal(KeyCode.Escape);
            Turn("pause-photo",false);
            Gallery(Mode.Won);
            Gallery(Mode.Lost);
        }finally{
            if(inspecting)EndInspection();
            RevealBodies();
            strikes.Clear();
            (mode,page,selection,mapPause,guideTab,dragSlider,uiSignal)=nav;
            (reviewPointer,mouseX,mouseY,lastCursor,lockedNote,hoverGlow,frameTime)=pointer;
            (damageFlash,enemyFlash,shotFlash,refillFlash,hurtHold,enemyHold,seenShots,lastLife,lastBossLife,trailHp,shadowLife)=gauges;
            (photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture)=photo;
            (beforeInspection,readIndex,previousMask,priorNear,notes,cutAway,readFocus)=gallery;
            (readTitle,readSubject,readCounter,notice,noticeTime,scarHintAge)=labels;
            (lensYaw,lensTilt,orbitDist,lensDistance)=orbit;
            eye.cullingMask=mask;eye.nearClipPlane=near;finalPass.drawUI=draw;
            restore();
        }
        Debug.Log($"AUDIT RESUME ok=True checks={checks} turns={resumes} maxDegrees={maxError:F5}");
    }

    // -audit TimeFocus. Feed the V edges directly: -probe bypasses hardware
    // input. Keep the arena stationary so both camera passes see the same target.
    public void VerifyTimeFocus(){
        if(!test||mode!=Mode.Play||crossing||inspecting||strikes.Count!=0||hidden.Count!=0||
            WoundLedger.Contacts(beast.rig)!=0||WoundLedger.Count(beast.rig)!=0)
            throw new System.InvalidOperationException("AUDIT TIMEFOCUS requires a fresh fight");
        var restore=SaveLook();
        var oldPoint=skull.point;
        bool painted=false;
        var timing=(timeFocus,watchFocus,focusHold,slow,hitStop);
        var photo=(photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture);
        var gallery=(beforeInspection,readIndex,previousMask,priorNear,notes,cutAway,readFocus,previewSpin);
        var labels=(readTitle,readSubject,readCounter);
        var orbit=(lensYaw,lensTilt,orbitDist,lensDistance);
        var mask=eye.cullingMask;
        var near=eye.nearClipPlane;
        var draw=finalPass.drawUI;
        int checks=0,hz=0,frames=0,taps=0,visits=0;
        float real=0,maxLens=0,maxPos=0,maxFov=0,maxClock=0;
        void Require(bool good,string reason){
            checks++;
            if(!good)throw new System.InvalidOperationException(
                $"AUDIT TIMEFOCUS fail={reason} hz={hz} mode={mode} active={timeFocus} held={focusHold:F5}");
        }
        void Tap(int samples){
            bool prior=timeFocus;
            for(int i=0;i<samples;i++)
                Require(!FocusKey(i==0,true,false,real)&&timeFocus==prior&&!inspecting,"tap-before-up");
            Require(!FocusKey(false,false,true,real)&&timeFocus!=prior&&!inspecting,"tap-on-up");
            Require(!FocusKey(false,false,false,real)&&timeFocus!=prior,"tap-repeat");
            taps++;
        }
        float Visit(Mode source){
            bool prior=timeFocus,priorLock=locked;
            var pos=eye.transform.position;
            var view=eye.transform.forward;
            float fov=eye.fieldOfView;
            mode=source;
            int n=0;
            bool open=false;
            while(!open&&n<hz){
                open=FocusKey(n==0,true,false,real);
                n++;
                Require(open==inspecting&&timeFocus==prior,"inspect-edge");
                if(source!=Mode.Play)break;
            }
            Require(open&&mode==Mode.Photo&&Fresco.still&&readIndex==0,"inspect-open");
            float duration=n*real;
            if(source==Mode.Play)
                Require(duration>=.35f-.00002f&&duration<=.35f+real+.00002f,"hold-real-seconds");
            else Require(n==1,"outcome-immediate");
            EndInspection();
            Require(!FocusKey(false,false,true,real)&&timeFocus==prior&&mode==source&&!inspecting,"inspect-release");
            Require(locked==priorLock&&!Fresco.still&&hidden.Count==0&&eye.cullingMask==mask&&
                Abs(eye.nearClipPlane-near)<.00001f&&finalPass.drawUI==draw,"inspect-restore");
            Require((eye.transform.position-pos).sqrMagnitude<1e-8f&&
                (eye.transform.forward-view).sqrMagnitude<1e-8f&&Abs(eye.fieldOfView-fov)<.001f,"inspect-camera");
            mode=Mode.Play;
            visits++;
            return duration;
        }
        // One second per pass. Check both special rates separately and the
        // priority of hit stop when both effects overlap.
        var reference=new (Vector3 pos,Vector3 forward,float fov)[120];
        float Pass(bool active){
            restore();
            Require(mode==Mode.Play&&timeFocus==active,"speed");
            locked=false;entry=1;lensAim=shake=camKick=0;sensitivity=1;
            float game=0,cinema=0,stop=0,both=0,lens=0;
            for(int i=0;i<hz;i++){
                slow=hitStop=0;game+=FocusStep(real);
                slow=1;cinema+=FocusStep(real);
                hitStop=1;both+=FocusStep(real);
                slow=0;stop+=FocusStep(real);
                hitStop=0;
                bool aim=(i*12/hz)%2==0;
                int acquire=hz/4;
                var k=new Command{aim=aim,lockTarget=i==acquire,mouseSampled=true,
                    mouse=i<=acquire?new Vector2(18*real,-3*real):Vector2.zero};
                Look(k,real);CameraFollow(real);
                frames++;
                lens=(aim?1:0)+(lens-(aim?1:0))*Exp(-16.6f*real);
                maxLens=Max(maxLens,Abs(lensAim-lens));
                Require(maxLens<.0001f&&entry==0&&locked==(i>=acquire),"aim-clock");
                if(i>=acquire)Require(Abs(manualTime-Max(0,.58f-(i-acquire)*real))<.0001f,"lock-clock");
                var cam=eye.transform;
                if(!active)reference[i]=(cam.position,cam.forward,eye.fieldOfView);
                else {
                    var baseline=reference[i];
                    maxPos=Max(maxPos,Vector3.Distance(cam.position,baseline.pos));
                    maxFov=Max(maxFov,Abs(eye.fieldOfView-baseline.fov));
                    Require(maxPos<.0002f&&maxFov<.001f&&(cam.forward-baseline.forward).sqrMagnitude<1e-8f,"camera-speed");
                }
            }
            float scale=active?.4f:1;
            maxClock=Max(maxClock,Abs(game-scale),Abs(cinema-scale*.37f),Abs(stop-scale*.055f),Abs(both-stop));
            Require(maxClock<.00001f,"clock-factors");
            return game;
        }
        try{
            Require(!timeFocus&&!watchFocus,"initial-speed");
            // Use one real contact on the existing boss rig. Skip damage,
            // hit stop, particles and replay recording for this isolated audit.
            skull.Refresh();
            var ray=(skull.point-(Me+Y(1.35f))).normalized;
            var sweep=(Vector3.Cross(U,ray)+Y(.29f)).normalized;
            painted=true;
            WoundLedger.Paint(beast.rig,skull,skull.point-ray*skull.radius,sweep,.91f,Damage.Swing);
            RememberScar(skull,Damage.Swing);
            Require(strikes.Count==1&&strikes[0].Active&&strikes[0].contactIndex>=0&&
                WoundLedger.Locate(beast.rig,strikes[0].contactIndex,out _,out _),"wound");
            foreach(int rate in new[]{24,30,60,120}){
                hz=rate;real=1f/hz;
                Tap(1);Tap(1);
                Require(!FocusKey(true,true,false,real),"pause-down");
                Pause(true);Pause(false);
                Require(!FocusKey(false,false,true,real)&&!timeFocus&&!inspecting,"pause-cancel");
                float normal=Pass(false),hold=Visit(Mode.Play);
                Tap(hz/4);
                float focused=Pass(true),held=Visit(Mode.Play);
                Require(Abs(held-hold)<.00001f&&Abs(focused/normal-.4f)<.00001f,"hold-or-speed");
                Visit(Mode.Won);Visit(Mode.Lost);
                Tap(1);
                Require(!timeFocus,"back-to-normal");
                Debug.Log($"AUDIT TIMEFOCUS hz={hz} normal={normal:F6} focus={focused:F6} hold={held:F5}");
            }
        }finally{
            if(inspecting)EndInspection();
            RevealBodies();
            strikes.Clear();
            skull.point=oldPoint;
            if(painted){WoundLedger.Clear(beast.rig);WoundLedger.Prepare(beast.rig);}
            mode=Mode.Play;
            (timeFocus,watchFocus,focusHold,slow,hitStop)=timing;
            (photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture)=photo;
            (beforeInspection,readIndex,previousMask,priorNear,notes,cutAway,readFocus,previewSpin)=gallery;
            (readTitle,readSubject,readCounter)=labels;
            (lensYaw,lensTilt,orbitDist,lensDistance)=orbit;
            eye.cullingMask=mask;eye.nearClipPlane=near;finalPass.drawUI=draw;
            restore();
        }
        Debug.Log($"AUDIT TIMEFOCUS ok=True level={Chapter.Level} checks={checks} frames={frames} taps={taps} visits={visits} maxSeconds={maxClock:F7} lens={maxLens:F7} posMM={maxPos*1000:F4} fov={maxFov:F6}");
    }
}
