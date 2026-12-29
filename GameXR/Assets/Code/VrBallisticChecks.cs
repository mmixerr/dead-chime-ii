using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Synchronous probe in an isolated Play scene. No AI, input polling or
    // scene changes: only the two actual weapon paths advance.
    bool VrBallisticChecks(){
        if(mode!=Mode.Play||knight==null||!hand||finishing||hp<=0||won){
            Debug.Log("AUDIT VR BALLISTICS ok=False reason=requires-play-with-sword");
            return false;
        }
        var actor=walkers.Find(w=>!w.live&&!w.visible&&WoundLedger.Contacts(w.rig)==0);
        if(actor==null){
            Debug.Log("AUDIT VR BALLISTICS ok=False reason=no-unused-walker");
            return false;
        }
        var oldTracking=(VrActive,vr.tracked,vr.hasLeft,vr.hasRight,vrSupport);
        var oldHands=(vrHead,vrHeadRot,vrLeft,vrLeftRot,vrLeftAim,vrRight,vrRightRot,vrRightAim);
        var oldHero=(knight.Pos,knight.root.rotation);
        var oldSword=(knight.sword.position,knight.sword.rotation);
        var oldGun=(knight.gun.position,knight.gun.rotation);
        var oldActor=(actor.root.position,actor.root.rotation,actor.root.gameObject.activeSelf,actor.health,actor.spawn);
        var oldInput=(h,zones,zoneSampleFrame,velocity,recoil,aimSpot,throwAt,locked,raging);
        var oldCounters=(shots,autoLoad,throws,recalls,hitStop,feedback,camKick,shake);
        var oldSteel=(blade,bladePosition,bladeVelocity,bladeOmega,bladePose,prevTip,prevHilt);
        var oldPin=(lodged,stuck,embeddedPoint,embeddedRotation,pinDepth,pinAge,entryTime,slipAt,anchorRequired);
        var oldTime=(flightTime,spinTime,looseTime,quietTime,impactDelay,falling);
        var oldCall=(armedCall,callCharge,recallOnRelease,chargedReturn,returnTagged,recallPose,returnHeading);
        var oldPath=(returnBase,returnLift,returnProgress,catchBlend,catchSource);
        var oldLight=(Fresco.fireball,Fresco.fireColor,Fresco.edgelight,Fresco.impact);
        var oldTouch=(touchPending,touchShotStep,touchFrame,touchMuzzle,touchAxis);
        var taps=(TouchTap[])touchTaps.Clone();
        var volleyBefore=volley.ToArray();
        var tags=new List<Walker>(swordMob);
        var contacts=edgeHits.ToArray();
        var rng=Random.state;
        int errors=0,checks=0,outbound=0,inbound=0;
        float gripError=-1,angleError=-1;
        const float dt=1f/90;
        void Check(bool ok,string name){
            checks++;
            if(ok)return;
            errors++;
            Debug.Log($"AUDIT VR BALLISTICS fail={name} state={blade} ammo={shots} out={outbound} back={inbound}");
        }
        try{
            VrActive=vr.tracked=vr.hasLeft=vr.hasRight=true;
            vrSupport=locked=raging=false;
            velocity=recoil=O;
            knight.root.SetPositionAndRotation(V(0,0,-10),I);
            zones=new List<Zone>(1);zoneSampleFrame=-1;
            actor.Spawn(V(-1.85f,0,-2.5f),Me);
            actor.health=1000;actor.spawn=1;actor.Pose(0);
            Zone target=null;
            foreach(var z in actor.flesh)if(z.part==Part.Torso){target=z;break;}
            Check(target!=null&&target.alive,"live-torso");
            if(target==null||!target.alive)return false;
            target.Refresh();zones.Add(target);
            shots=MagazineSize;
            h=new Performance{act=Act.Blast,held=true,shots=shots,aim=1,forward=F};
            // Neither the HMD, grip rotations, body forward nor desktop sight
            // points at the target. Fit the left aim ray to the real bore.
            vrHead=Me+Y(1.64f);vrHeadRot=Q(0,58);
            vrLeft=Me+V(-.32f,1.31f,.42f);vrLeftRot=Q(0,-60);
            vrRight=Me+V(.34f,1.44f,.39f);vrRightRot=Q(8,28);vrRightAim=Q(-31,84);
            aimSpot=throwAt=Me+X(9);
            vrLeftAim=PointBlade((target.point-vrLeft).normalized);
            for(int i=0;i<5;i++){
                knight.gun.SetPositionAndRotation(vrLeft,vrLeftAim);
                vrLeftAim=PointBlade((target.point-knight.Muzzle).normalized);
            }
            knight.gun.SetPositionAndRotation(vrLeft,vrLeftAim);
            var muzzle=knight.Muzzle;
            // Deliberately leave the rendered gun one sample behind.
            knight.gun.SetPositionAndRotation(vrLeft+X(.43f),Q(0,36));
            volley.Clear();
            float health=actor.health;
            vr.hasLeft=false;Shoot();
            Check(shots==8&&h.shots==8&&volley.Count==0&&actor.health==health,"left-untracked");
            vr.hasLeft=true;vr.tracked=false;Shoot();
            Check(shots==8&&h.shots==8&&volley.Count==0&&actor.health==health,"head-untracked");
            vr.tracked=true;Shoot();
            Check(shots==7&&h.shots==7&&autoLoad>0,"one-shell");
            Check(Vector3.Distance((Vector3)Fresco.fireball,muzzle)<.002f,"left-muzzle");
            Check(volley.Count==1&&volley[0].zone==target&&actor.health<health,"pellet-impact");
            Check(volley.Count==1&&Vector3.Dot(volley[0].direction,vrLeftAim*F)>.99999f,"left-ray");

            h.act=Act.Throw;
            vrLeftAim=Q(0,79);target.Refresh();
            var ray=(target.point-vrRight).normalized;
            vrRightAim=PointBlade(ray);
            int before=throws;
            vr.hasRight=false;Cast();
            Check(hand&&h.held&&throws==before,"right-untracked");
            vr.hasRight=true;health=actor.health;Cast();
            Check(blade==Blade.Cast&&!h.held&&throws==before+1&&!falling,"release");
            Check(Vector3.Distance(BladeGrip,vrRight)<.002f&&
                  Vector3.Dot(XZ(bladeVelocity).normalized,XZ(ray).normalized)>.99999f,"right-origin-bearing");
            while(blade==Blade.Cast&&!falling&&outbound<90){Flight(dt);outbound++;}
            Check(outbound>0&&blade==Blade.Flesh&&stuck==target&&actor.health<health,"throw-pin");
            if(blade!=Blade.Flesh||stuck!=target)return false;

            // Exercise a live reload without replacing the held animation.
            h.act=Act.Reload;
            var start=vrRight;
            int calls=recalls;
            Recall(false);
            Check(blade==Blade.Coming&&recalls==calls+1,"release-pin");
            while(blade==Blade.Coming&&inbound<135){
                float t=++inbound*dt;
                vrRight=start+V(.86f*t,.68f*t,-.52f*t);
                vrRightRot=Q(8+47*t,28-112*t,77*t);
                Flight(dt);
            }
            gripError=Vector3.Distance(knight.sword.position,vrRight);
            angleError=Quaternion.Angle(knight.sword.rotation,vrRightRot*Q(-55));
            Check(hand&&h.held&&inbound>0&&inbound<135&&act==Act.Reload,"catch-during-reload");
            Check(Vector3.Distance(start,vrRight)>.1f&&gripError<.002f&&angleError<.15f,"moving-grip");
        }catch(System.Exception ex){
            errors++;
            Debug.Log($"AUDIT VR BALLISTICS exception={ex}");
        }finally{
            actor.live=false;
            actor.root.gameObject.SetActive(oldActor.activeSelf);
            actor.root.SetPositionAndRotation(oldActor.position,oldActor.rotation);
            actor.health=oldActor.health;actor.spawn=oldActor.spawn;
            WoundLedger.Clear(actor.rig);
            knight.root.SetPositionAndRotation(oldHero.Pos,oldHero.rotation);
            knight.sword.SetPositionAndRotation(oldSword.position,oldSword.rotation);
            knight.gun.SetPositionAndRotation(oldGun.position,oldGun.rotation);
            (VrActive,vr.tracked,vr.hasLeft,vr.hasRight,vrSupport)=oldTracking;
            (vrHead,vrHeadRot,vrLeft,vrLeftRot,vrLeftAim,vrRight,vrRightRot,vrRightAim)=oldHands;
            (h,zones,zoneSampleFrame,velocity,recoil,aimSpot,throwAt,locked,raging)=oldInput;
            (shots,autoLoad,throws,recalls,hitStop,feedback,camKick,shake)=oldCounters;
            (blade,bladePosition,bladeVelocity,bladeOmega,bladePose,prevTip,prevHilt)=oldSteel;
            (lodged,stuck,embeddedPoint,embeddedRotation,pinDepth,pinAge,entryTime,slipAt,anchorRequired)=oldPin;
            (flightTime,spinTime,looseTime,quietTime,impactDelay,falling)=oldTime;
            (armedCall,callCharge,recallOnRelease,chargedReturn,returnTagged,recallPose,returnHeading)=oldCall;
            (returnBase,returnLift,returnProgress,catchBlend,catchSource)=oldPath;
            (Fresco.fireball,Fresco.fireColor,Fresco.edgelight,Fresco.impact)=oldLight;
            (touchPending,touchShotStep,touchFrame,touchMuzzle,touchAxis)=oldTouch;
            taps.CopyTo(touchTaps,0);
            volley.Clear();volley.AddRange(volleyBefore);
            swordMob.Clear();swordMob.UnionWith(tags);
            edgeHits.Clear();edgeHits.AddRange(contacts);
            Random.state=rng;
            Debug.Log($"AUDIT VR BALLISTICS ok={errors==0} checks={checks} errors={errors} out={outbound} back={inbound} grip={gripError:F5} angle={angleError:F3}");
        }
        return errors==0;
    }
}

