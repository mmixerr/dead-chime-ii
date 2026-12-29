using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Explicit, synchronous probe for an isolated scene immediately after BeginPlay.
    // Run the actual input, weapon, zone and damage paths, without advancing AI,
    // rendering, the chapter clock, or the regular wave scheduler.
    public void VerifyBlade(){
        if(mode!=Mode.Play||knight==null||beast==null||room==null||!hand||hp<=0||won||finishing){
            Debug.Log("AUDIT BLADE ok=False reason=requires-fresh-play");
            return;
        }

        int checks=0,errors=0,samples=0,hz=60;
        float dt=1f/hz;
        string phase="initial";
        bool complete=false;
        var original=Me;
        var orientation=knight.root.rotation;
        var originalZones=zones;
        var originalPose=h;
        var randomState=Random.state;
        var feet=(Vector4[])Fresco.feet.Clone();
        var lighting=(Fresco.player,Fresco.edgelight,Fresco.impact);
        var counters=(throws,recalls,kills,hits,hp,wrath);
        var effects=(hitStop,slow,feedback,camKick,shake);
        var timing=(duration,actTime,lastU,actionHit,tagged);
        var block=(shots,rollDir,mercy,slipCooldown,evadeGap,dustTick,chargedReturn);
        var inputs=(attackBuffer,shotBuffer,dodgeBuffer,throwBuffer,reloadBuffer,recallOnRelease);
        var drive=(velocity,recoil,aimForward,aimSpot,throwAt,locked);
        var charging=(armedCall,callCharge,finishPending,raging);
        var props=(drag,dragPoint,waterDelay,scrapeDelay,impactDelay,resistanceAge,bladeResistance);
        var actors=new List<Walker>(3);
        foreach(var w in walkers)if(!w.live&&!w.visible&&actors.Count<3)actors.Add(w);

        void Expect(bool ok,string reason){
            checks++;
            if(ok)return;
            if(++errors<=14)
                Debug.Log($"AUDIT BLADE fail={reason} phase={phase} hz={hz} frame={samples} state={blade} t={flightTime:F3} pos={bladePosition:F3} vel={bladeVelocity:F3} omega={bladeOmega:F3}");
        }
        void ResetAt(Vector3 start,Vector3 forward){
            zones.Clear();zoneSampleFrame=-1;
            blade=Blade.Hand;falling=false;stuck=null;lodged=null;
            anchorRequired=armedCall=returnTagged=false;
            hitMob.Clear();swordMob.Clear();
            attackBuffer=shotBuffer=dodgeBuffer=throwBuffer=reloadBuffer=0;
            recallOnRelease=chargedReturn=false;
            flightTime=spinTime=looseTime=quietTime=impactDelay=callCharge=finishPending=0;
            velocity=recoil=bladeVelocity=bladeOmega=bladeResistance=O;
            locked=raging=false;
            knight.root.SetPositionAndRotation(start,Q(0,Az(forward)));
            h=new Performance{act=Act.Rest,held=true,forward=forward,shots=shots};
            duration=1;actTime=lastU=0;aimForward=forward;
            knight.Animate(h,.2f);
            prevTip=knight.Tip;prevHilt=knight.RH;
        }
        void Advance(){
            impactDelay-=dt;
            Flight(dt);
            samples++;
            var p=bladePosition;
            Expect(p.sqrMagnitude<10000&&bladeVelocity.sqrMagnitude<10000&&bladeOmega.sqrMagnitude<40000,"finite-motion");
        }
        void InputStep(Command command){
            RememberZones();
            TickInputBuffers(dt);
            Handle(command,dt);
            TickActions(dt);
            Advance();
        }
        void Launch(Vector3 target){
            aimSpot=target;
            h.forward=aimForward=(target-(Me+Y(1.42f))).normalized;
            h.pitch=-Asin(Clamp(h.forward.y,-.99f,.99f))*Rad2Deg;
            h.aim=1;
            int before=throws;
            for(int i=0;i<hz&&hand;i++)
                InputStep(new Command{aim=true,attack=i==0});
            Expect(throws==before+1&&!hand&&!h.held,"throw-release");
            for(int i=0;i<2*hz&&blade==Blade.Cast&&!falling;i++)Advance();
        }
        float Lowest(){
            float low=float.MaxValue;
            foreach(var v in bladeHull)low=Min(low,(bladePosition+bladePose*v).y);
            return low;
        }

        void Wall(bool oblique){
            phase=oblique?"side-wall":"end-wall";
            int before=errors;
            var start=oblique?V(9.3f,0,-3.38f):V(0,0,-10.65f);
            var target=oblique?V(15.94f,1.66f,3.54f):V(0,1.63f,-20.775f);
            ResetAt(start,XZ(target-start).normalized);
            Vector3 from=start+Y(1.45f);
            bool found=Physics.Raycast(from,(target-from).normalized,out var wall,14,StageMask,QueryTriggerInteraction.Ignore);
            Expect(found&&Vector3.Dot(wall.normal,oblique?-Rt:F)>.98f,"wall-fixture");
            if(!found)return;
            Launch(target);
            Vector3 arm=bladePose*Z(Nose);
            float clearance=Vector3.Dot(bladePosition+arm-wall.point,wall.normal);
            float separating=Vector3.Dot(bladeVelocity+Vector3.Cross(bladeOmega,arm),wall.normal);
            Expect(blade==Blade.Cast&&falling&&stuck==null,"hard-wall-must-bounce");
            Expect(clearance>.012f&&clearance<.09f,"tip-contact-plane");
            // On an oblique impact the centre can still be moving inward.
            // Restitution applies to point velocity, including angular motion.
            Expect(separating>.25f,"negative-rebound");
            if(oblique)Expect(bladeOmega.magnitude>3,"glance-no-spin");
            Debug.Log($"AUDIT BLADE {phase} hz={hz} ok={errors==before} gap={clearance:F3} rebound={separating:F3} spin={bladeOmega.magnitude:F3}");
        }

        void Broadside(){
            // The hilt can arrive before the tip on a tumbling sword. Exercise
            // the free-body hull against a real wall independently of the cast.
            phase="broadside";int before=errors;
            ResetAt(V(11,0,0),Rt);h.held=false;
            bladePose=Q(0,0,90);bladePosition=V(14.25f,2.4f,0);
            bool found=Physics.Raycast(bladePosition,Rt,out var wall,3,StageMask,QueryTriggerInteraction.Ignore);
            Expect(found&&Vector3.Dot(wall.normal,-Rt)>.98f,"broadside-fixture");
            if(!found)return;
            DropBlade(V(12,-.75f,.4f),O);
            float minGap=10,peak=0;
            for(int i=0;i<.36f*hz;i++){
                Advance();
                peak=Max(peak,bladeOmega.magnitude);
                foreach(var v in bladeHull)
                    minGap=Min(minGap,Vector3.Dot(bladePosition+bladePose*v-wall.point,wall.normal));
            }
            Expect(minGap>=-.002f&&minGap<.14f,"broadside-wall-clearance");
            Expect(peak>2&&bladeVelocity.x<-.2f,"broadside-impulse");
            Debug.Log($"AUDIT BLADE broadside hz={hz} ok={errors==before} gap={minGap:F3} vx={bladeVelocity.x:F3} peakSpin={peak:F3}");
        }

        void Wood(){
            phase="wood";int before=errors;
            Transform bench=null;Vector3 start=O,goal=O;
            foreach(var b in room.pews){
                if(!b||!b.gameObject.activeInHierarchy||Abs(b.position.z)>8.45f)continue;
                var origin=b.position-b.forward*(Sign(b.position.z)*5.42f);
                var point=b.position+Y(.51f);
                var eyePoint=origin+Y(1.42f);
                if(!Intersect(eyePoint,(point-eyePoint).normalized,6,.16f,out var ray)||ray.transform!=b)continue;
                bench=b;start=origin;goal=point;break;
            }
            Expect(bench!=null,"wood-fixture");
            if(!bench)return;
            ResetAt(start,XZ(goal-start).normalized);
            Launch(goal);
            bool pinned=blade==Blade.Stone&&lodged==bench&&!falling;
            Expect(pinned,"no-wood-bite");
            if(!pinned)return;
            for(int i=0;i<hz;i++)Advance();
            float depth=Vector3.Dot(knight.Tip-bench.TransformPoint(embeddedPoint),knight.sword.forward);
            Expect(blade==Blade.Stone&&depth>.15f&&depth<=.38f&&Abs(depth-pinDepth)<.004f,"lost-wood-pin");
            try{
                bench.gameObject.SetActive(false);
                Advance();
                Expect(blade==Blade.Cast&&falling&&!lodged,"removed-support-hover");
            }finally{
                bench.gameObject.SetActive(true);
                Physics.SyncTransforms();
            }
            Debug.Log($"AUDIT BLADE wood hz={hz} ok={errors==before} depth={depth:F3} released={falling}");
        }

        void Ground(){
            phase="floor";int before=errors;
            ResetAt(V(0,0,-12),F);
            h.held=false;
            bladePose=Q(32,27,42);bladePosition=V(.4f,3.25f,-17.95f);
            DropBlade(V(1.78f,-.38f,.2f),V(4.72f,-2.05f,3.8f));
            var initial=bladePose;
            float rotation=0,minY=10;
            for(int i=0;i<6*hz&&blade==Blade.Cast;i++){
                Advance();
                rotation=Max(rotation,Quaternion.Angle(initial,bladePose));
                minY=Min(minY,Lowest());
            }
            Expect(rotation>45,"drop-did-not-rotate");
            Expect(minY>=-.002f,"floor-penetration");
            Expect(blade==Blade.Stone&&!falling&&Lowest()<.032f,"not-grounded");
            var rest=bladePosition;var pose=knight.sword.rotation;
            float settled=flightTime,drift=0,tilt=0;
            for(int i=0;i<hz;i++){
                Advance();drift=Max(drift,(bladePosition-rest).magnitude);
                tilt=Max(tilt,Quaternion.Angle(pose,knight.sword.rotation));
            }
            Expect(blade==Blade.Stone&&drift<.001f&&tilt<.12f&&bladeVelocity.sqrMagnitude<.0001f,"sleep-drift");
            // Quick tap must pick the sword up without waiting for the charged tear.
            InputStep(new Command{call=true});
            Expect(blade==Blade.Coming,"floor-tap-ignored");
            for(int i=0;i<2*hz&&!hand;i++)InputStep(default);
            Expect(hand&&h.held&&act==Act.Catch,"floor-catch");
            Debug.Log($"AUDIT BLADE floor hz={hz} ok={errors==before} angle={rotation:F2} minY={minY:F4} rest={settled:F3} drift={drift:F6} tilt={tilt:F4}");

            // Reuse the measured resting pose, but leave the blade unattended
            // through the real timeout. An early sleep/recall loop must fail.
            phase="auto-return";before=errors;
            ResetAt(V(0,0,-12),F);h.held=false;
            Pin(null,rest+pose*Z(Nose),pose,0,1,0);
            int idle=0,prior=recalls;
            while(blade==Blade.Stone&&idle<13*hz){Advance();idle++;}
            Expect(Abs(idle*dt-12.3f)<dt+.005f&&blade==Blade.Coming&&recalls==prior+1,"auto-recall-threshold");
            for(int i=0;i<2*hz&&!hand;i++)InputStep(default);
            Expect(hand&&act==Act.Catch&&recalls==prior+1,"auto-catch");
            Debug.Log($"AUDIT BLADE auto-return hz={hz} ok={before==errors} idle={idle*dt:F3} caught={hand}");
        }

        Zone Stand(Walker actor,Vector3 position,bool torsoOnly){
            actor.Spawn(position,Me);
            actor.health=350;actor.spawn=1;actor.Pose(0);
            Zone chest=null;
            foreach(var z in actor.flesh){
                z.Refresh();
                if(chest==null&&z.part==Part.Torso)chest=z;
                if(!torsoOnly)zones.Add(z);
            }
            if(torsoOnly&&chest!=null)zones.Add(chest);
            return chest;
        }

        void Through(){
            phase="held-return";int before=errors;
            ResetAt(V(0,0,-12.1f),F);
            Walker pinned=actors[0],far=actors[1],near=actors[2];
            // Isolate one real torso for the outbound throw so a severed hand
            // cannot mask the pin. The two intervening actors use all their zones.
            Zone chest=Stand(pinned,V(0,0,11.4f),true);
            Expect(chest!=null,"missing-torso");
            if(chest==null)return;
            Launch(chest.point);
            Expect(blade==Blade.Flesh&&stuck==chest&&pinned.live&&pinned.health<350,"missed-flesh");
            if(stuck!=chest)return;
            for(int i=0;i<hz/3;i++)Advance();
            pinned.root.position+=X(.125f);
            pinned.root.rotation=Q(0,4)*pinned.root.rotation;
            chest.Refresh();Advance();
            float pinError=(knight.Tip-knight.sword.forward*pinDepth-chest.parent.TransformPoint(embeddedPoint)).magnitude;
            Expect(blade==Blade.Flesh&&pinError<.003f,"joint-drift");
            float distance=Vector3.Distance(bladePosition,knight.RH);
            Expect(distance>20,"short-fixture");
            Stand(far,V(0,0,4.2f),false);
            Stand(near,V(.08f,0,-3.9f),false);
            float health=pinned.health;
            int calls=recalls,heldFrames=0;
            while(heldFrames<hz&&blade==Blade.Flesh){
                InputStep(new Command{call=heldFrames==0,pull=true});
                heldFrames++;
            }
            float held=heldFrames*dt;
            Expect(held>=.32f&&held<=.45f&&recalls==calls+1&&blade==Blade.Coming,"charged-release");
            Expect(Abs(health-pinned.health-117)<.05f,"tear-damage");
            Expect(chargedReturn&&pinned.knock.magnitude>7,"weak-tear-impulse");
            Expect(Vector3.Dot(pinned.knock,XZ(Me-pinned.Pos).normalized)>7,"wrong-tear-direction");
            int farFrame=-1,nearFrame=-1,farCount=0,nearCount=0;
            float farHp=350,nearHp=350,low=10;
            for(int i=0;i<2*hz&&!hand;i++){
                InputStep(default);
                if(farHp!=far.health){farCount++;farHp=far.health;farFrame=i;}
                if(nearHp!=near.health){nearCount++;nearHp=near.health;nearFrame=i;}
                if(!hand)low=Min(low,Lowest());
            }
            Expect(farCount==1&&nearCount==1&&farFrame<nearFrame,"return-hit-order");
            Expect(farHp<300&&nearHp<300&&swordMob.Count==3&&swordMob.Contains(pinned)&&
                   swordMob.Contains(far)&&swordMob.Contains(near),"return-skipped-target");
            Expect(Abs(health-pinned.health-117)<.05f,"duplicate-anchor-damage");
            Expect(low>=-.001f,"return-clipped-floor");
            Expect(hand&&h.held&&act==Act.Catch&&!armedCall&&recalls==calls+1&&
                   flightTime>.43f&&flightTime<1.45f,"return-timeout");
            Expect((knight.sword.position-knight.RH).magnitude<.002f&&
                   Quaternion.Angle(knight.sword.rotation,knight.bladeAngle)<.12f,"catch-pose");
            Debug.Log($"AUDIT BLADE return hz={hz} ok={errors==before} distance={distance:F2} hold={held:F3} flight={flightTime:F3} anchorError={pinError:F5} rip={health-pinned.health:F1} frames={farFrame}/{nearFrame} damage={350-farHp:F1}/{350-nearHp:F1} hits={farCount}/{nearCount} caught={hand}");
        }

        void Park(Vector3 center){
            var rot=Q(0,90,90);
            h.held=false;
            Pin(null,center+rot*Z(Nose),rot,0,1,0);
        }
        void AccessChecks(){
            int before=errors;
            phase="queued-throw";
            ResetAt(V(-2,0,-10),F);
            rollDir=Rt;Begin(Act.Roll,.626f);
            aimSpot=V(2,1.4f,11);
            int casts=throws,calls=recalls;
            // A tap on the same tick as a buffered throw used to expire before
            // the throw animation released the blade.
            InputStep(new Command{aim=true,attack=true,call=true,pull=true});
            for(int i=0;i<2*hz&&throws==casts;i++)InputStep(default);
            Expect(throws==casts+1&&!hand&&recallOnRelease,"lost-pre-release-press");
            InputStep(default);
            Expect(recalls==calls+1&&!recallOnRelease&&(hand||blade==Blade.Coming),"queued-recall");
            for(int i=0;i<hz&&!hand;i++)InputStep(default);
            Expect(hand&&recalls==calls+1,"queued-catch");

            phase="instant-throw";
            ResetAt(V(0,0,-10),F);
            aimSpot=V(0,1.42f,12);
            calls=recalls;
            InputStep(new Command{aim=true,attack=true});
            for(int i=0;i<hz&&hand;i++)InputStep(default);
            Expect(blade==Blade.Cast&&!falling,"no-outbound-blade");
            InputStep(new Command{call=true,pull=true});
            Expect(recalls==calls+1&&(hand||blade==Blade.Coming)&&!armedCall,"waited-for-key-up");
            for(int i=0;i<hz&&!hand;i++)InputStep(new Command{pull=true});
            Expect(hand&&recalls==calls+1,"early-catch");

            phase="roll-return";
            ResetAt(V(0,0,-10),F);Park(V(4,.067f,-7));
            rollDir=Rt;Begin(Act.Roll,.626f);
            for(int i=0;i<hz/10;i++)InputStep(default);
            calls=recalls;
            InputStep(new Command{call=true,pull=true});
            Expect(recalls==calls+1&&act==Act.Roll,"roll-cancelled");
            for(int i=0;i<hz&&!hand;i++)InputStep(default);
            Expect(hand&&h.held&&act==Act.Roll&&recalls==calls+1,"roll-catch");

            phase="reload-return";
            shots=3;
            ResetAt(V(0,0,-10),F);Park(V(1,.067f,-5));
            InputStep(new Command{reload=true});
            calls=recalls;
            InputStep(new Command{call=true,pull=true});
            Expect(recalls==calls+1&&act==Act.Reload,"reload-cancelled");
            for(int i=0;i<hz&&!hand;i++)InputStep(default);
            Expect(hand&&act==Act.Reload&&shots==3,"reload-catch");
            for(int i=0;i<2*hz&&act==Act.Reload;i++)InputStep(default);
            Expect(shots==MagazineSize&&h.shots==MagazineSize&&act==Act.Rest&&hand,"reload-deadlock");

            phase="wall-return";
            ResetAt(V(0,0,-19.2f),-F);
            Park(V(4,.067f,-20.4f));
            bool found=Physics.Raycast(Me+U,-F,out var wall,3,StageMask,QueryTriggerInteraction.Ignore);
            Expect(found,"missing-catch-wall");
            calls=recalls;
            InputStep(new Command{call=true,pull=true});
            Expect(recalls==calls+1&&!armedCall,"ground-delay");
            for(int i=0;i<hz&&!hand;i++)InputStep(default);
            float clearance=found?Vector3.Dot(knight.Tip-wall.point,wall.normal):-1;
            Expect(hand&&act==Act.Catch&&clearance>=-.02f,"caught-through-wall");
            Expect((knight.sword.position-knight.RH).magnitude<.002f,"wall-lost-grip");
            Debug.Log($"AUDIT BLADE access hz={hz} ok={before==errors} wallGap={clearance:F3} magazine={shots} state={blade}");
        }

        void Death(){
            phase="death";int before=errors;
            ResetAt(V(0,0,-11),F);
            var victim=actors[0];
            var chest=Stand(victim,V(0,0,-4),true);
            Expect(chest!=null,"missing-torso");
            if(chest==null)return;
            Launch(chest.point);
            Expect(blade==Blade.Flesh&&victim.live,"no-live-pin");
            if(stuck!=chest)return;
            for(int i=0;i<hz/4;i++)Advance();
            Deal(chest,chest.point-F*chest.radius,F,victim.health+10,Damage.Pellets);
            Advance();
            Expect(!victim.live&&falling&&blade==Blade.Cast&&stuck==null&&!lodged,"held-by-corpse");
            float y=bladePosition.y;
            for(int i=0;i<hz/3;i++)Advance();
            Expect(bladePosition.y<y-.09f&&Lowest()>=-.002f,"release-no-fall");
            // Also cover a death caused by the incoming blade itself.
            ResetAt(V(0,0,-11),F);
            chest=Stand(victim,V(0,0,-4),true);
            victim.health=1;
            Launch(chest.point);
            Expect(!victim.live&&falling&&blade==Blade.Cast&&stuck==null&&!lodged&&
                   Vector3.Dot(bladeVelocity,F)>1,"lethal-throw-no-follow-through");
            Debug.Log($"AUDIT BLADE death hz={hz} ok={errors==before} released={falling} exitSpeed={bladeVelocity.magnitude:F3}");
        }

        try{
            Physics.SyncTransforms();
            zones=new List<Zone>(64);
            zoneSampleFrame=-1;
            Expect(actors.Count==3,"need-three-unused-walkers");
            for(int pass=0;pass<2;pass++){
                hz=pass==0?60:30;dt=1f/hz;
                Wall(false);Wall(true);Broadside();Wood();Ground();
                AccessChecks();
                if(actors.Count==3){Through();Death();}
            }
            complete=true;
        }finally{
            foreach(var w in actors){
                w.live=false;
                w.root.gameObject.SetActive(false);
                WoundLedger.Clear(w.rig);
            }
            zones=originalZones;
            zoneSampleFrame=-1;
            h=originalPose;
            knight.root.SetPositionAndRotation(original,orientation);
            knight.Animate(h,.2f);
            blade=Blade.Hand;falling=returnTagged=anchorRequired=false;
            lodged=null;stuck=null;bladeVelocity=bladeOmega=O;
            bladePose=knight.sword.rotation;
            bladePosition=knight.sword.position+bladePose*Z(bladeCG);
            flightTime=spinTime=looseTime=pinAge=pinDepth=quietTime=0;
            hitMob.Clear();swordMob.Clear();edgeHits.Clear();
            prevTip=knight.Tip;prevHilt=knight.RH;
            (duration,actTime,lastU,actionHit,tagged)=timing;
            (shots,rollDir,mercy,slipCooldown,evadeGap,dustTick,chargedReturn)=block;
            (attackBuffer,shotBuffer,dodgeBuffer,throwBuffer,reloadBuffer,recallOnRelease)=inputs;
            (velocity,recoil,aimForward,aimSpot,throwAt,locked)=drive;
            (armedCall,callCharge,finishPending,raging)=charging;
            (drag,dragPoint,waterDelay,scrapeDelay,impactDelay,resistanceAge,bladeResistance)=props;
            (throws,recalls,kills,hits,hp,wrath)=counters;
            (hitStop,slow,feedback,camKick,shake)=effects;
            (Fresco.player,Fresco.edgelight,Fresco.impact)=lighting;
            System.Array.Copy(feet,Fresco.feet,feet.Length);
            Random.state=randomState;
            RefreshZones();
            Physics.SyncTransforms();
            Debug.Log($"AUDIT BLADE ok={complete&&errors==0} level={Chapter.Level} checks={checks} errors={errors} samples={samples} phase={phase}");
        }
    }

    // Like VerifyBlade, call once in an isolated scene after BeginPlay. Freeze AI
    // and chapter time. Use real camera rays, action transitions, poses and damage.
    public void VerifyStrikes(){
        if(mode!=Mode.Play||knight==null||beast==null||!eye||room==null||!hand||
           hp<=0||won||finishing||bhp!=Health||WoundLedger.Contacts(beast.rig)!=0){
            Debug.Log("AUDIT STRIKES ok=False reason=requires-fresh-play");return;
        }
        var actors=new List<Walker>(3);
        foreach(var w in walkers){
            if(w.live||w.visible||actors.Exists(other=>other.rig.id==w.rig.id))continue;
            actors.Add(w);
            if(actors.Count==3)break;
        }
        if(actors.Count!=3){Debug.Log("AUDIT STRIKES ok=False reason=requires-three-models");return;}

        int checks=0,errors=0,contacts=0,kept=0,frames=0,rounds=0,refills=0;
        bool complete=false;
        string phase="initial";
        var original=Me;
        var orientation=knight.root.rotation;
        var originalPose=h;
        var originalZones=zones;
        var randomState=Random.state;
        var oldScars=strikes.ToArray();
        var film=(Vector4[])bladeFilm.Clone();
        var stains=(plateFilm,damp,clay,filmWet,changedFilm);
        var feet=(Vector4[])Fresco.feet.Clone();
        var lighting=(Fresco.player,Fresco.edgelight,Fresco.impact,Fresco.fireball,Fresco.fireColor);
        var counters=(slashes,hits,hp,bhp,wrath,mostDamage,engaged,m.impact,m.turnHit,m.jawHit);
        var effects=(hitStop,slow,feedback,camKick,shake);
        var timing=(duration,actTime,lastU,actionHit,tagged,comboTime,combo,switchStep);
        var ammo=(shots,fireWait,autoLoad,boost,armedCall,finishPending,raging);
        var inputs=(attackBuffer,shotBuffer,dodgeBuffer,throwBuffer,reloadBuffer,recallOnRelease);
        var drive=(velocity,recoil,aimForward,aimSpot,locked);
        var props=(drag,dragPoint,waterDelay,scrapeDelay,impactDelay,resistanceAge,bladeResistance);
        var view=(azimuth,tiltCam,screenRot,plannedView,plannedFrom,lensAim,entry,camVibration);
        var tracking=(yawOffset,pitchOffset,manualTime,trackYawRate,trackPitchRate);
        var framing=(camSide,camHeight,camBack,camFov,camSprint,camNear,camAir,camNarrow);
        var shoulder=(zoomGoal,zoomIn,shoulderSign,shoulderBlend);
        var block=new MaterialPropertyBlock();
        int nodes=Shader.PropertyToID("_WoundNodes"),data=Shader.PropertyToID("_WoundData");
        const float tick=1f/60;
        void Expect(bool ok,string reason){
            checks++;
            if(!ok&&++errors<=24)Debug.Log($"AUDIT STRIKES fail={reason} phase={phase} frame={frames} act={act} u={h.u:F3} pitch={h.pitch:F2} ammo={shots}");
        }
        void Reset(){
            zones.Clear();zoneSampleFrame=-1;hitMob.Clear();edgeHits.Clear();volley.Clear();
            velocity=recoil=bladeResistance=O;
            locked=raging=armedCall=recallOnRelease=switchStep=false;
            entry=camVibration=azimuth=tiltCam=lensAim=0;
            shoulderSign=shoulderBlend=zoomIn=zoomGoal=1;
            attackBuffer=shotBuffer=dodgeBuffer=throwBuffer=reloadBuffer=0;
            combo=0;comboTime=fireWait=autoLoad=boost=finishPending=impactDelay=hitStop=0;
            shots=MagazineSize;
            knight.root.SetPositionAndRotation(V(0,0,-12),I);
            h=new Performance{act=Act.Rest,held=true,forward=F,shots=shots};
            duration=1;actTime=lastU=0;aimForward=F;
            knight.Animate(h,.2f);prevTip=knight.Tip;prevHilt=knight.sword.position;
        }
        Zone Place(Walker actor,float range,Part target,bool centreAisle=false,float legHeight=.45f){
            zones.Clear();zoneSampleFrame=-1;
            // Only the intended model is live in this isolated lane. A close
            // shoulder shot can turn the hero sharply, so keep the next line of
            // fire in the centre aisle instead of pointing it through pews.
            foreach(var other in actors)if(other!=actor){
                other.live=false;other.root.gameObject.SetActive(false);
            }
            actor.Spawn(Me+(centreAisle?F:knight.Front)*range,Me);
            actor.health=2500; // keep the same life through a second pass or a volley
            actor.spawn=1;actor.Pose(0);
            Zone aim=null;
            foreach(var z in actor.flesh){
                z.Refresh();zones.Add(z);
                if(z.part==target&&(aim==null||target==Part.Leg&&
                   Abs(z.point.y-legHeight)<Abs(aim.point.y-legHeight)))aim=z;
            }
            return aim;
        }
        // Steer the crosshair with the same mouse deltas as Look. Recompute the
        // bearing as the shoulder moves, without replacing SightPoint or h.pitch.
        void Track(Zone target,Command command,float dt){
            var v=(target.point-plannedView.position).normalized;
            float gain=sensitivity*(command.aim?.72f:1);
            command.mouse=new Vector2(DeltaAngle(azimuth,Az(v))/(2.15f*gain),
                (tiltCam+Asin(Clamp(v.y,-1,1))*Rad2Deg)/(1.89f*gain));
            Look(command,dt);
        }
        void Sight(Zone target,bool aiming){
            var k=new Command{aim=aiming};
            Look(k,tick);
            for(int i=0;i<28;i++)Track(target,k,tick);
            float miss=Vector3.Cross(target.point-plannedView.position,aimForward).magnitude;
            Expect(!locked&&miss<target.radius&&Vector3.Dot(target.point-plannedView.position,aimForward)>0,"free-reticle");
        }
        void Advance(Command k,Zone target,float dt){
            // Ignore the delay itself, but require a new impulse per contact.
            hitStop=0;
            RememberZones();TickInputBuffers(dt);
            comboTime-=dt;fireWait-=dt;autoLoad-=dt;impactDelay-=dt;
            if(target!=null)Track(target,k,dt);
            Handle(k,dt);TickActions(dt);Flight(dt);frames++;
        }
        int Uploaded(AtelierRig rig){
            int total=0;
            foreach(var renderer in rig.renderers){
                block.Clear();renderer.GetPropertyBlock(block);
                int n=RoundToInt(block.GetFloat(nodes));
                if(n<=0)continue;
                var map=block.GetTexture(data);
                if(map&&map!=Texture2D.blackTexture)total+=n;
            }
            return total;
        }
        // Observe the actual recipient immediately, before any Spawn can clear
        // per-life contact indices. One pellet group can paint several marks.
        float Contact(Zone z,Damage cause,int index,int beforeMarks,float damage,int pellets=0){
            if(z==null){Expect(false,"missing-hit-volume");return -1;}
            var w=z.mob;
            var rig=w==null?beast.rig:w.rig;
            int count=WoundLedger.Contacts(rig),marks=WoundLedger.Count(rig);
            int generation=WoundLedger.Generation(rig);
            var last=strikes.Count==0?default(Bookmark):strikes[strikes.Count-1];
            bool recorded=last.rig==rig&&last.generation==generation&&last.contactIndex==index&&
                          last.zone==z.part&&last.sign==z.sign&&last.cause==cause;
            Expect(recorded,"wrong-bookmark");
            Expect(damage>0&&count==index+1,"single-damage-contact");
            Expect(marks>beforeMarks,"no-new-mark");
            Expect(hitStop>0&&(w==null||w.knock.magnitude>1),"no-impact");
            if(count==index+1)contacts++;
            int uploaded=Uploaded(rig);
            bool located=WoundLedger.Locate(rig,index,out var p,out var normal);
            // Verify that the actual material-space anchor follows its model,
            // not a cached world position. Do this before releasing the rig.
            var root=w==null?beast.root:w.root;
            var old=root.position;
            var shift=V(.17f,.025f,-.08f);
            bool follows;
            try{
                root.position=old+shift;
                follows=WoundLedger.Locate(rig,index,out var moved,out _)&&
                        (moved-p-shift).sqrMagnitude<.000025f;
            }finally{root.position=old;}
            bool retained=located&&normal.sqrMagnitude>.8f&&follows&&uploaded>0&&
                Uploaded(rig)==uploaded&&WoundLedger.Generation(rig)==generation&&
                WoundLedger.Count(rig)==marks&&WoundLedger.Contacts(rig)==count;
            Expect(retained,"wound-did-not-follow");
            if(retained)kept++;
            string area=w==null?z.part.ToString():w.area.ToString();
            Debug.Log($"AUDIT STRIKES hit phase={phase} model={rig.id} act={act} u={h.u:F3} pitch={h.pitch:F1} zone={z.part} side={z.sign} area={area} y={p.y:F3} damage={damage:F1} pellets={pellets} life={generation} index={index} marks={marks-beforeMarks} nodes={uploaded} bookmark={recorded} retained={retained}");
            return p.y;
        }
        float Swing(Walker w,Act expected,Part aim,float range,float dt,float legHeight=.45f){
            var target=Place(w,range,aim,legHeight:legHeight);
            Sight(target,false);
            int landed=0;
            float height=-1;
            bool heavy=expected==Act.Crush;
            bool started=false;
            for(int i=0;i<130;i++){
                int before=WoundLedger.Contacts(w.rig),marks=WoundLedger.Count(w.rig);
                float life=w.health;
                Advance(new Command{attack=i==0,hold=heavy},target,dt);
                if(act==expected)started=true;
                else if(!heavy||act!=Act.Wind)break;
                if(life>w.health){
                    Expect(edgeHits.Count==1&&edgeHits[0].zone.mob==w,"edge-recipient");
                    var z=edgeHits.Count==1?edgeHits[0].zone:null;
                    float y=Contact(z,heavy?Damage.Heavy:Damage.Swing,before,marks,life-w.health);
                    if(landed++==0)height=y;
                    if(aim==Part.Head)Expect(h.pitch<0&&z!=null&&z.part!=Part.Leg,"high-cut");
                    if(aim==Part.Leg)Expect(h.pitch>10&&z!=null&&z.part==Part.Leg,"low-cut");
                }
                if(started&&h.u>=(expected==Act.Reap?.84f:.75f))break;
            }
            Expect(started&&act==expected,"unexpected-action-"+expected);
            Expect(landed>0&&landed<=(expected==Act.Reap?2:1),"swing-hit-count-"+expected);
            // Let the struck joints enter recoil before the next Spawn.
            int marksAfter=WoundLedger.Count(w.rig);
            for(int j=0;j<4;j++)w.Pose(tick);
            bool stays=WoundLedger.Contacts(w.rig)==landed&&WoundLedger.Count(w.rig)==marksAfter&&Uploaded(w.rig)>0;
            for(int i=0;i<landed;i++)stays&=WoundLedger.Locate(w.rig,i,out _,out _);
            Expect(stays,"lost-swing-contact");
            Debug.Log($"AUDIT STRIKES swing phase={phase} act={act} model={w.rig.id} target={target.part} aimY={target.point.y:F3} contacts={landed} afterRecoil={stays}");
            return height;
        }
        void ArcProbe(Walker w,bool moving){
            Reset();
            phase=moving?"moving-crossing":"angular-crossing";
            var chest=Place(w,3.2f,Part.Torso);
            zones.Clear();zones.Add(chest);
            Advance(new Command{attack=true},null,tick);
            Expect(act==Act.Cut,"arc-action");
            lastU=.39f;h.u=.56f;
            var mid=chest.point;
            var grip=mid-F*2.35f;
            float radius=chest.radius+.156f;
            Vector3 a=grip+(Q(0,-55)*F)*Arsenal.Tip,b=grip+(Q(0,55)*F)*Arsenal.Tip;
            if(moving){
                // Relative sweep with both endpoint volumes outside a still edge.
                a=b=grip+F*Arsenal.Tip;
                w.root.position-=X(.82f);RefreshZones();RememberZones();
                Expect((Nearest(grip,a,chest.point)-chest.point).magnitude>radius,"initial-outside");
                w.root.position+=X(1.64f);RefreshZones();
                Expect((Nearest(grip,b,chest.point)-chest.point).magnitude>radius,"final-outside");
            }else{
                Expect((Nearest(grip,a,mid)-mid).magnitude>radius&&
                       (Nearest(grip,b,mid)-mid).magnitude>radius&&
                       (Nearest(a,b,mid)-mid).magnitude>radius,"outside-endpoints-and-chord");
            }
            float life=w.health;
            hitStop=0;
            SweepEdge(new EdgeArc(grip+U,a+U,grip+U,b+U),Damage.Swing,0,1);
            Expect(life==w.health&&WoundLedger.Contacts(w.rig)==0,"parallel-miss");
            SweepEdge(new EdgeArc(grip,a,grip,b),Damage.Swing,0,1);
            Expect(edgeHits.Count==1&&edgeHits[0].zone==chest,"tunnelled");
            if(life>w.health)Contact(chest,Damage.Swing,0,0,life-w.health);
            float after=w.health;
            SweepEdge(new EdgeArc(grip,b,grip,a),Damage.Swing,0,1);
            Expect(life>after&&after==w.health&&WoundLedger.Contacts(w.rig)==1,"repeat-or-missing-edge");
        }
        void Fire(Zone target,bool blocked=false){
            Sight(target,true);
            var w=target.mob;
            var rig=w==null?beast.rig:w.rig;
            int ammoBefore=shots,first=WoundLedger.Contacts(rig),marks=WoundLedger.Count(rig);
            float life=w==null?bhp:w.health;
            for(int i=0;i<50;i++){
                int previous=shots;
                Advance(new Command{aim=true,shot=i==0},target,tick);
                if(shots!=previous){
                    rounds++;
                    Expect(act==Act.Blast&&lastU<.182f&&h.u>=.182f&&shots==previous-1,"fire-timing");
                    if(blocked){
                        Expect(volley.Count==0&&w.health==life,"pellets-crossed-wall");
                        continue;
                    }
                    if(volley.Count!=1||volley[0].zone.mob!=w)
                        Debug.Log($"AUDIT STRIKES shot-miss phase={phase} shoulder={shoulderSign} player={Me:F3} muzzle={knight.Muzzle:F3} camera={plannedView.position:F3} aim={aimSpot:F3} target={target.point:F3}");
                    Expect(volley.Count==1&&volley[0].zone.mob==w,"pellet-recipient");
                    if(volley.Count==1){
                        var group=volley[0];
                        Expect(group.count>=1&&group.count<=13,"pellet-count");
                        Contact(group.zone,Damage.Pellets,first,marks,life-(w==null?bhp:w.health),group.count);
                    }
                }
                if(act==Act.Rest)break;
            }
            Expect(act==Act.Rest&&shots==ammoBefore-1&&h.shots==shots,"magazine-decrement");
            Expect(WoundLedger.Contacts(rig)==first+(blocked?0:1),"pellet-contact-count");
            if(blocked)Expect(WoundLedger.Count(rig)==marks,"wall-left-a-wound");
        }
        void Proximity(){
            int start=rounds,before=errors;
            foreach(var w in actors){
                foreach(int side in new[]{-1,1}){
                    // The initial monk/right shot is already the first round
                    // in Magazine. Leave its exact original fixture in place.
                    if(side==1&&w==actors[0])continue;
                    Reset();phase="near-"+w.rig.id+"-"+(side==1?"right":"left");
                    shoulderSign=shoulderBlend=side;
                    Fire(Place(w,1.15f,Part.Torso));
                }
            }
            // Negative control behind the same solid end wall as VerifyBlade.
            // Both the reticle and the muzzle have hard cover on this line.
            Reset();phase="near-cover";
            var startPos=V(0,0,-19.24f);
            knight.root.SetPositionAndRotation(startPos,Q(0,180));
            h.forward=aimForward=-F;azimuth=180;
            knight.Animate(h,.2f);
            bool wall=Physics.Raycast(Me+Y(1.4f),-F,out var hit,4,StageMask,QueryTriggerInteraction.Ignore);
            Expect(wall&&hit.normal.z>.98f,"near-wall-fixture");
            if(wall){
                var chest=Place(actors[0],hit.distance+.87f,Part.Torso);
                Expect(Physics.Linecast(Me+Y(1.4f),chest.point,StageMask,QueryTriggerInteraction.Ignore),"near-cover-line");
                Fire(chest,true);
            }
            Expect(rounds==start+6,"near-shot-count");
            Debug.Log($"AUDIT STRIKES proximity ok={before==errors} extra={rounds-start} cover={wall} depth={hit.distance:F3}");
        }
        void Magazine(){
            Reset();
            phase="point-blank";
            Fire(Place(actors[0],1.15f,Part.Torso));
            var w=actors[2];
            var chest=Place(w,4.2f,Part.Torso,true);
            for(int i=2;i<=8;i++){
                phase="shot-"+i;
                Fire(chest);
                Expect(shots==8-i,"ammo-sequence");
            }
            Expect(rounds==8&&shots==0,"eight-rounds");
            phase="reload";
            float fill=0;
            for(int i=0;i<96;i++){
                int previous=shots;
                Advance(new Command{reload=i%7==0},null,tick);
                if(i==0)Expect(act==Act.Reload,"manual-reload");
                if(previous!=shots){
                    refills++;fill=actTime;
                    Expect(act==Act.Reload&&lastU<.691f&&h.u>=.691f&&previous==0&&shots==8,"refill-timing");
                }
                Expect(h.shots==shots&&(shots==0||shots==8),"partial-magazine");
                if(act==Act.Rest)break;
            }
            Expect(act==Act.Rest&&refills==1&&shots==8,"reload-complete");
            bool retained=WoundLedger.Contacts(w.rig)==7&&Uploaded(w.rig)>0;
            for(int i=0;i<7;i++)retained&=WoundLedger.Locate(w.rig,i,out _,out _);
            Expect(retained,"lost-earlier-pellet-marks");
            Debug.Log($"AUDIT STRIKES magazine rounds={rounds} refills={refills} fill={fill:F3} ammo={shots} retained={retained}");
            phase="boss-after-reload";
            w.live=false;w.root.gameObject.SetActive(false);
            zones.Clear();zoneSampleFrame=-1;
            foreach(var z in originalZones)if(z.mob==null)zones.Add(z);
            RefreshZones();
            Fire(skull);
            Expect(rounds==9&&shots==7&&bhp<Health,"post-reload");
        }

        try{
            Random.InitState(15317);
            Physics.SyncTransforms();
            zones=new List<Zone>(64);
            strikes.Clear();
            foreach(var w in actors){
                Reset();phase="high-"+w.rig.id;
                float high=Swing(w,Act.Cut,Part.Head,3.33f,tick);
                Reset();phase="low-"+w.rig.id;
                float low=Swing(w,Act.Cut,Part.Leg,3.33f,tick);
                Expect(high-low>.40f,"height-selection");
                // Keep the original .45 m shin/knee fixture and its strict Leg
                // assertion. Test the lowest selectable volume separately.
                Reset();phase="ankle-"+w.rig.id;
                float ankle=Swing(w,Act.Cut,Part.Leg,3.33f,tick,0);
                Expect(high-ankle>.40f,"ankle-height-selection");
            }
            Reset();phase="close";
            Swing(actors[0],Act.Cut,Part.Torso,1.96f,tick);
            Reset();phase="charged";
            Swing(actors[1],Act.Crush,Part.Torso,3.18f,tick);
            Expect(h.weight>.99f,"charge-not-held");
            foreach(int hz in new[]{60,21}){
                Reset();
                phase="combo-"+hz;
                int start=slashes;
                Swing(actors[0],Act.Cut,Part.Torso,3.18f,1f/hz);
                Swing(actors[1],Act.Back,Part.Torso,3.18f,1f/hz);
                Swing(actors[2],Act.Reap,Part.Torso,3.18f,1f/hz);
                Expect(slashes-start==3&&combo==0,"combo-order");
            }
            ArcProbe(actors[0],false);
            ArcProbe(actors[1],true);
            Magazine();
            Proximity();
            Expect(contacts==kept,"lost-contact");
            complete=true;
        }finally{
            foreach(var w in actors){
                w.live=false;w.root.gameObject.SetActive(false);WoundLedger.Clear(w.rig);
            }
            WoundLedger.Clear(beast.rig);WoundLedger.Prepare(beast.rig);
            strikes.Clear();strikes.AddRange(oldScars);
            zones=originalZones;zoneSampleFrame=-1;h=originalPose;
            knight.root.SetPositionAndRotation(original,orientation);
            knight.Animate(h,.2f);prevTip=knight.Tip;prevHilt=knight.sword.position;
            hitMob.Clear();edgeHits.Clear();volley.Clear();
            (slashes,hits,hp,bhp,wrath,mostDamage,engaged,m.impact,m.turnHit,m.jawHit)=counters;
            (duration,actTime,lastU,actionHit,tagged,comboTime,combo,switchStep)=timing;
            (shots,fireWait,autoLoad,boost,armedCall,finishPending,raging)=ammo;
            (attackBuffer,shotBuffer,dodgeBuffer,throwBuffer,reloadBuffer,recallOnRelease)=inputs;
            (velocity,recoil,aimForward,aimSpot,locked)=drive;
            (drag,dragPoint,waterDelay,scrapeDelay,impactDelay,resistanceAge,bladeResistance)=props;
            (hitStop,slow,feedback,camKick,shake)=effects;
            (azimuth,tiltCam,screenRot,plannedView,plannedFrom,lensAim,entry,camVibration)=view;
            (yawOffset,pitchOffset,manualTime,trackYawRate,trackPitchRate)=tracking;
            (camSide,camHeight,camBack,camFov,camSprint,camNear,camAir,camNarrow)=framing;
            (zoomGoal,zoomIn,shoulderSign,shoulderBlend)=shoulder;
            (plateFilm,damp,clay,filmWet,changedFilm)=stains;
            System.Array.Copy(film,bladeFilm,film.Length);
            (Fresco.player,Fresco.edgelight,Fresco.impact,Fresco.fireball,Fresco.fireColor)=lighting;
            System.Array.Copy(feet,Fresco.feet,feet.Length);
            Random.state=randomState;
            RefreshZones();Physics.SyncTransforms();
            Debug.Log($"AUDIT STRIKES ok={complete&&errors==0} level={Chapter.Level} checks={checks} errors={errors} frames={frames} contacts={contacts} kept={kept} rounds={rounds} refills={refills} phase={phase}");
        }
    }
}

