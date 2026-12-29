using UnityEngine;
using static UnityEngine.Mathf;
using static R;
using System.Collections.Generic;

public sealed partial class Chime
{
    // Positions refer to the centre of mass, rotations are world-space.
    // The model's origin is the front grip, 0.904 m behind that centre.
    const float bladeCG=.904f,gravityBlade=9.81f,bladeInertia=.875f;
    static float Nose=>Arsenal.Tip-bladeCG;
    Vector3 bladePosition,bladeVelocity,embeddedPoint,bladeOmega;
    Quaternion embeddedRotation,bladePose=I,recallPose,returnHeading,catchSource;
    Vector3 returnBase,returnLift;
    float returnProgress,catchBlend;
    float flightTime,spinTime,looseTime,pinAge,pinDepth,entryTime,slipAt,quietTime,impactDelay;
    bool falling,returnTagged,anchorRequired,chargedReturn;
    Zone stuck;
    readonly HashSet<Walker> swordMob=new HashSet<Walker>();
    Transform lodged;
    Vector3 BladeGrip=>bladePosition-bladePose*Z(bladeCG);
    void ShowSword()=>knight.sword.SetPositionAndRotation(BladeGrip,bladePose);
    static Quaternion PointBlade(Vector3 forward){
        return Quaternion.LookRotation(forward,Abs(forward.y)>.995f?F:U);
    }
    // Controllers can physically cross a wall even when the player capsule
    // cannot. Check the tracked reach separately from the projectile path.
    bool VrHandBlocked(Vector3 grip,out RaycastHit wall){
        var chest=Me+Y(Clamp(vrHead.y-Me.y-.24f,.38f,1.52f));
        return Physics.Linecast(chest,vrHead,out wall,StageMask,QueryTriggerInteraction.Ignore)||
               Physics.Linecast(vrHead,grip,out wall,StageMask,QueryTriggerInteraction.Ignore);
    }
    Vector3 VrThrowOffset(Vector3 grip){
        var ray=(vrRightAim*F).normalized;
        // Correct drop only for a body actually under the controller ray.
        // A miss flies freely along the aim axis, including straight up.
        float range=33;
        if(Physics.Raycast(grip,ray,out var cover,range,StageMask,QueryTriggerInteraction.Ignore))
            range=cover.distance;
        if(FirstZone(grip,ray,0,ref range,out _)==null)range=Arsenal.Tip;
        return ray*Max(Arsenal.Tip,range);
    }
    Vector3 RecallGrip=>VrActive?vrRight:knight.RH;
    // VrPose seats the grip 55 degrees above the physical controller frame.
    // The pointing ray used at release is not the receiving wrist frame.
    Quaternion RecallAngle=>VrActive?vrRightRot*Q(-55):knight.bladeAngle;
    void Cast(){
        if(!hand)return;
        if(VrActive&&(!vr.tracked||!vr.hasRight||VrHandBlocked(vrRight,out _)))return;
        blade=Blade.Cast;h.held=false;
        flightTime=spinTime=looseTime=impactDelay=0;
        swordMob.Clear();stuck=null;lodged=null;falling=false;
        var p=VrActive?vrRight:knight.RH;
        var offset=VrActive?VrThrowOffset(p):(locked?AimCenter:throwAt)-p;
        if(!VrActive&&(offset.sqrMagnitude<.01f||Vector3.Dot(offset,knight.Front)<-.04f))
            offset=knight.Front*12;
        float speed=Clamp((raging?27.2f:23.6f)+Vector3.Dot(velocity,offset.normalized)*.72f,20,30);
        // Compensate for gravity only to the point under the reticle. The tip is
        // ahead of the centre and follows the instantaneous velocity on the arc.
        float t=Clamp((offset.magnitude-Arsenal.Tip)/speed,0,1.35f);
        Vector3 launch=offset;
        for(int i=0;i<3;i++){
            launch=offset+Y(gravityBlade*t*(.5f*t+Nose/speed));
            t=Clamp((launch.magnitude-Arsenal.Tip)/speed,0,1.35f);
        }
        var dir=launch.normalized;
        bladeVelocity=dir*speed;bladeOmega=O;
        bladePosition=p+dir*bladeCG;
        bladePose=VrActive?Quaternion.FromToRotation(vrRightAim*F,dir)*vrRightAim:
                           PointBlade(dir)*Q(0,0,13);
        Cue(Sound.Throw,p,1,dir);throws++;
        Kick(.21f,1.1f);
        // On release the entire steel is already in front of the hand. Check this
        // length as well, or nearby targets and walls will be skipped.
        if(!VrActive&&Physics.Linecast(Me+Y(1.42f),p,out var nearWall,StageMask,QueryTriggerInteraction.Ignore))
            HitThrowSurface(nearWall);
        else TraceThrow(p,p+dir*Arsenal.Tip,true);
        ShowSword();
    }
    bool Intersect(Vector3 p,Vector3 dir,float distance,float r,out RaycastHit hit){
        return Physics.SphereCast(p,r,dir,out hit,distance,StageMask,QueryTriggerInteraction.Ignore);
    }
    // The swept collision skin may reach a zone before its real surface.
    // Reject contacts where thin cover still separates the two.
    static bool VrProjectileCovered(Vector3 from,Vector3 surface,Vector3 centre){
        return Physics.Linecast(from,surface,StageMask,QueryTriggerInteraction.Ignore)||
               Physics.Linecast(surface,centre,StageMask,QueryTriggerInteraction.Ignore);
    }
    Zone FirstZone(Vector3 from,Vector3 dir,float radius,ref float d,out Vector3 p,bool allowMob=true){
        p=O;
        Zone nearest=null;
        foreach(var z in zones){
            if(!z.alive||(!allowMob&&z.mob!=null)||(z.mob==null&&won))continue;
            float near=d;
            if(!z.Ray(from,dir,radius,ref near,out var match))continue;
            if(VrActive&&VrProjectileCovered(from,match,z.point))continue;
            d=near;nearest=z;p=match;
        }
        return nearest;
    }
    void TraceThrow(Vector3 a,Vector3 b,bool release){
        var span=b-a;
        float length=span.magnitude;
        if(length<.00001f)return;
        var dir=span/length;
        bool blocked=Intersect(a,dir,length,.033f,out var wall);
        // SphereCast ignores initial overlap. At a grazing angle the centre
        // ray can meet that same surface much farther along the blade.
        if(VrActive&&release&&Physics.Raycast(a,dir,out var close,blocked?wall.distance:length,StageMask,QueryTriggerInteraction.Ignore)){
            blocked=true;wall=close;
        }
        float fraction=blocked?wall.distance/length:1;
        Zone victim=null;
        var point=O;
        if(!won&&hp>0){
            for(int i=0;i<zones.Count;i++){
                var z=zones[i];
                if(!z.alive)continue;
                // Move both endpoints to the zone's current frame of reference.
                var start=release?a:a+(z.point-ZoneStart(z,i));
                var step=b-start;
                float size=step.magnitude;
                if(size<.00001f)continue;
                float d=fraction*size;
                if(z.Ray(start,step/size,.107f,ref d,out var impact)){
                    if(VrActive&&VrProjectileCovered(a,impact,z.point))continue;
                    fraction=d/size;point=impact;victim=z;
                }
            }
            if(!VrActive&&locked&&m.open&&heart.alive&&(victim==null||victim.mob==null)){
                float d=blocked?wall.distance:length;
                if(heart.Ray(a,dir,.095f,ref d,out var critical)){
                    victim=heart;point=critical;
                }
            }
        }
        var axis=bladePose*F;
        if(victim!=null){
            float speed=bladeVelocity.magnitude;
            var incoming=bladeVelocity/speed;
            float bite=Clamp01(Vector3.Dot(incoming,(victim.point-point).normalized));
            stuck=victim;
            Embed(victim.parent,point,axis,true);
            Deal(victim,point,incoming,Clamp(speed*speed*.132f,42,103)*Lerp(.75f,1.08f,bite),Damage.Thrown);
            Kick(.38f);hitStop=Max(hitStop,.041f);
            if(!victim.alive||won){
                // Even a lethal throw has momentum left after passing through.
                bladePosition+=axis*Min(.55f,pinDepth);
                DropBlade(incoming*(speed*.24f)+Y(1.05f),bladePose*X(3.35f));
            }
            return;
        }
        if(blocked)HitThrowSurface(wall);
    }
    void HitThrowSurface(RaycastHit wall){
        var axis=bladePose*F;
        var n=wall.normal;
        var surface=BladeMaterial(wall);
        float speed=-Vector3.Dot(bladeVelocity,n);
        float angle=-Vector3.Dot(axis,n);
        if((surface==SteelSurface.Wood||surface==SteelSurface.Mud)&&speed>6.5f&&angle>.69f){
            bool mud=surface==SteelSurface.Mud;
            float depth=Clamp((mud?.00124f:.00086f)*speed*speed*S(.56f,1,angle),.039f,mud?.49f:.371f);
            Pin(wall.transform,wall.point,bladePose,depth,speed,depth<.154f?.59f:0);
            StrikeSurface(surface,wall.point,n,speed);
            return;
        }
        bladePosition=wall.point+n*.042f-axis*Nose;
        DropBlade(bladeVelocity,bladePose*V(.18f,.31f,1.4f));
        BladeImpulse(axis*Nose,n,surface,wall.point);
    }

    // The finalcall preset can also place a blade directly at an anchor.
    void Embed(Transform parent,Vector3 collision,Vector3 dir,bool flesh){
        if(!flesh)stuck=null;
        float speed=Max(7,bladeVelocity.magnitude);
        Quaternion rotation=flesh?bladePose:PointBlade(dir);
        float depth=flesh?Clamp(.00152f*speed*speed,.34f,1.02f):.29f;
        Pin(parent,collision,rotation,depth,speed,0);
    }
    void Pin(Transform parent,Vector3 anchor,Quaternion rotation,float depth,float speed,float release){
        blade=stuck!=null?Blade.Flesh:Blade.Stone;
        lodged=parent;anchorRequired=parent!=null;
        embeddedPoint=parent?parent.InverseTransformPoint(anchor):anchor;
        embeddedRotation=parent?Quaternion.Inverse(parent.rotation)*rotation:rotation;
        pinAge=0;pinDepth=depth;entryTime=Clamp(2*depth/speed,.012f,.106f);slipAt=release;
        bladePose=rotation;bladePosition=anchor-rotation*Z(Nose);
        bladeVelocity=bladeOmega=O;falling=false;
        ShowSword();
    }
    // Floor clearance for the entire rotating model, including both quillons.
    // The points nearest the tip may be buried when the blade is pinned.
    static float GroundLift(Vector3 center,Quaternion pose,int first){
        if(center.y>1.86f)return 0;
        float rise=0;
        for(int i=first;i<bladeHull.Length;i++)
            rise=Max(rise,.022f-center.y-(pose*bladeHull[i]).y);
        return rise;
    }
    void UnseatBlade(){
        Vector3 v=Vector3.ClampMagnitude(bladeVelocity,5)-bladePose*Z(.96f)-Y(.39f);
        var spin=Vector3.ClampMagnitude(bladeOmega,4)+bladePose*V(-.91f,.41f,1.2f);
        DropBlade(v,spin);
    }
    void FollowPin(float dt){
        if((anchorRequired&&(!lodged||!lodged.gameObject.activeInHierarchy))||
           (stuck!=null&&(!stuck.alive||won))||(slipAt>0&&pinAge>=slipAt)){
            if(slipAt>0)bladePosition-=bladePose*Z(.036f);
            UnseatBlade();
            return;
        }
        var anchor=lodged?lodged.TransformPoint(embeddedPoint):embeddedPoint;
        var rot=lodged?lodged.rotation*embeddedRotation:embeddedRotation;
        pinAge+=dt;
        float entry=Clamp01(pinAge/entryTime);
        float flex=pinDepth>0?1.95f*Sin(pinAge*42)*Exp(-6*pinAge):0;
        if(slipAt>0)flex-=6*S(.17f,slipAt,pinAge);
        if(armedCall)flex+=.72f*Sin(clock*92);
        var pose=rot*Q(flex);
        float depth=pinDepth*entry*(2-entry)-(armedCall?.12f*callCharge:0);
        if(slipAt>0)depth*=S(slipAt,slipAt-.18f,pinAge);
        var axis=pose*F;
        Vector3 next=anchor-axis*(Nose-depth);
        if(pinDepth>0){
            // Pivot about the wound, not the centre of mass. If a body drags the
            // grip hard into masonry or through the floor, lever the blade free.
            float rise=GroundLift(next,pose,3);
            if(rise>.5f){UnseatBlade();return;}
            if(rise>.0001f){
                Vector3 side=XZ(axis);
                if(side.sqrMagnitude<.00001f)side=knight.Front;
                float y=Clamp(axis.y-(rise+.003f)/(Nose+.61f-depth),-.9999f,.9999f);
                Vector3 corrected=side.normalized*Sqrt(1-y*y)+Y(y);
                pose=Quaternion.FromToRotation(axis,corrected)*pose;
                axis=corrected;
                next=anchor-axis*(Nose-depth);
                if(GroundLift(next,pose,3)>.022f){UnseatBlade();return;}
            }
            if(stuck!=null&&Intersect(anchor-axis*.08f,-axis,Arsenal.Tip+.35f-depth,.041f,out var wall)
               &&wall.normal.y<.85f){
                UnseatBlade();return;
            }
        }
        bladeOmega=Vector3.Cross(bladePose*F,axis)/Max(.0001f,dt);
        bladePose=pose;
        bladeVelocity=(next-bladePosition)/Max(.0001f,dt);
        bladePosition=next;
    }
    void DropBlade(Vector3 v,Vector3 angular){
        blade=Blade.Cast;falling=true;looseTime=quietTime=0;
        stuck=null;lodged=null;anchorRequired=false;
        bladeVelocity=v;bladeOmega=angular;
        bladePosition+=Y(GroundLift(bladePosition,bladePose,0));
    }
    void Recall(bool rip){
        if(hand||blade==Blade.Coming)return;
        callCharge=0;armedCall=recallOnRelease=chargedReturn=false;
        swordMob.Clear();returnTagged=false;
        if(blade==Blade.Flesh&&stuck!=null&&lodged&&stuck.alive){
            var p=lodged?lodged.TransformPoint(embeddedPoint):embeddedPoint;
            var d=((VrActive?vrRight:Me+U)-p).normalized;
            Deal(stuck,p,d,rip?117f:37f,rip?Damage.Tear:Damage.Return);
            returnTagged=stuck.mob==null;
            if(stuck.mob!=null)swordMob.Add(stuck.mob);
            if(rip){
                // Keep one wound and one damage event, with a stronger pull and
                // a short trail of light carried back from the point of release.
                chargedReturn=true;
                if(stuck.mob!=null){
                    // The initial throw can still be carrying an enemy away.
                    // Preserve sideways momentum while guaranteeing a decisive
                    // pull back along the taut blade, even against that motion.
                    Vector3 pullAxis=XZ(d).normalized;
                    Vector3 velocity=stuck.mob.knock*1.22f;
                    float along=Vector3.Dot(velocity,pullAxis);
                    const float minimumPull=7.45f;
                    if(along<minimumPull)velocity+=(minimumPull-along)*pullAxis;
                    stuck.mob.knock=velocity;
                    if(test)Debug.Log($"CHECK TUG carried={along:F4} drawn={Vector3.Dot(velocity,pullAxis):F4} transverse={Vector3.Cross(velocity,pullAxis).magnitude:F4}");
                }
                else m.impact=Max(m.impact,.93f);
                Kick(.63f,2);hitStop=Max(hitStop,.091f);slow=Max(slow,.187f);
                Cue(Sound.Crack,p,1,d);
            }
        }
        if(won)return;
        flightTime=spinTime=0;recallPose=bladePose;
        returnBase=bladePosition;returnProgress=0;
        var path=RecallGrip-bladePosition;
        catchBlend=0;
        var flat=XZ(path);
        returnHeading=PointBlade(flat.sqrMagnitude>.001f?-flat.normalized:knight.Front)*Q(0,0,18);
        // Lift a grounded blade, but bring a shoulder-height one through the
        // torso line. A fixed +.51 m arc sailed over both standing walkers.
        float lift=Clamp(.61f-.5f*(bladePosition.y-Me.y),-.76f,.51f);
        returnLift=(Y(lift)+Vector3.Cross(U,path.normalized)*.27f)*S(1.1f,6f,path.magnitude);
        blade=Blade.Coming;falling=false;
        lodged=null;stuck=null;
        if(act==Act.Rest||act==Act.Guard||act==Act.Throw)Begin(Act.Reach,1.26f);
        Cue(Sound.Recall,bladePosition,1);
        recalls++;
    }
    void ReturnStep(float dt){
        var oldGrip=BladeGrip;var oldTip=bladePosition+bladePose*Z(Nose);
        // Sample the hand on every simulation step, even while the player
        // turns, walks or moves their wrist during the return.
        var grip=RecallGrip;
        var angle=RecallAngle;
        var target=grip+angle*Z(bladeCG);
        var gap=target-returnBase;
        float dist=gap.magnitude;
        float travel=Min(dist,(19+flightTime*32)*dt);
        var dir=gap.normalized;
        returnBase+=dir*travel;
        returnProgress=Lerp(returnProgress,1,travel/Max(.001f,dist));
        bladePosition=returnBase+returnLift*Sin(PI*returnProgress);
        Spin(target,angle);
        // The guiding point stays independent of contact corrections: even in a
        // narrow corner the sword can finish the recall and reach the hand.
        if(dist>1){
            var axis=bladePose*F;
            ClearRecallEnd(axis,Nose);
            ClearRecallEnd(-axis,bladeCG+.43f);
        }
        bladePosition+=Y(GroundLift(bladePosition,bladePose,0));
        bool caught=dist<.24f||dist<=travel||flightTime>1.91f;
        if(caught){
            bladePose=angle;
            bladePosition=target;
        }
        if(travel>0&&flightTime<=1.91f)
            SweepEdge(new EdgeArc(oldGrip,oldTip,BladeGrip,bladePosition+bladePose*Z(Nose),bladeCG),Damage.Return,0,1);
        if(caught&&hp>0&&!won){
            blade=Blade.Hand;h.held=true;chargedReturn=false;
            if(act==Act.Rest||act==Act.Guard||act==Act.Reach||act==Act.Throw||act==Act.Punch&&h.u>.57f)
                Begin(Act.Catch,.363f);
            Cue(Sound.Catch,grip,1);Kick(.344f,1.97f);
        }
    }
    void ClearRecallEnd(Vector3 axis,float span){
        if(!Intersect(bladePosition,axis,span,.033f,out var hit)||hit.normal.y>.84f)return;
        float push=Vector3.Dot(hit.point-bladePosition-axis*span,hit.normal)+.037f;
        bladePosition+=hit.normal*Clamp(push,0,.62f)*(1-catchBlend);
    }
    void Spin(Vector3 target,Quaternion angle){
        // Never slerp toward a continuously spinning target. At the 180 degree
        // boundary shortest-path interpolation would flip and sweep a phantom hit.
        float distance=Vector3.Distance(target,returnBase);
        float blend=S(3.96f,.19f,distance);
        if(catchBlend<=0){
            catchSource=Q(0,spinTime*852)*Quaternion.Slerp(recallPose,returnHeading,S(0,.098f,spinTime));
        }
        catchBlend=Max(catchBlend,blend);
        bladePose=Quaternion.Slerp(catchSource,angle,catchBlend);
    }
    void Flight(float dt){
        if(hand){
            if(raging){var p=knight.sword.TransformPoint(Z(1.13f));Fresco.edgelight=new Vector4(p.x,p.y,p.z,2.88f);}
            else Fresco.edgelight=Vector4.zero;
            return;
        }
        flightTime+=dt;spinTime+=dt;
        if(won||hp<=0)armedCall=false;
        if((won||hp<=0)&&blade==Blade.Coming)
            DropBlade((RecallGrip-bladePosition).normalized*5,bladePose*V(.34f,3.8f,1));
        if(blade==Blade.Cast){
            if(falling)FreeBlade(dt);
            else{
                var a=bladePosition+bladePose*Z(Nose);
                bladePosition+=bladeVelocity*dt-Y(.5f*gravityBlade*dt*dt);
                bladeVelocity-=Y(dt*gravityBlade);
                // Transport the wrist roll through vertical aim without a
                // sudden change of the world-up reference at the pole.
                bladePose=VrActive?Quaternion.FromToRotation(bladePose*F,bladeVelocity.normalized)*bladePose*Q(0,0,dt*97):
                                   PointBlade(bladeVelocity.normalized)*Q(0,0,13+spinTime*97);
                var b=bladePosition+bladePose*Z(Nose);
                TraceThrow(a,b,false);
                if(blade==Blade.Cast&&!falling){
                    // Above the baked wall colliders use the vault as an upper stop.
                    if(b.y>12.3f){
                        bladePosition-=Y(b.y-12.3f);
                        DropBlade(bladeVelocity,bladePose*X(1.12f));
                        BladeImpulse(bladePose*Z(Nose),-U,SteelSurface.Stone,XZ(b)+Y(12.3f));
                    }
                    else if(b.y<0||flightTime>2.42f)DropBlade(bladeVelocity,bladePose*X(1.8f));
                }
            }
        }
        else if(blade==Blade.Flesh||blade==Blade.Stone)FollowPin(dt);
        else if(blade==Blade.Coming)ReturnStep(dt);
        ShowSword();
        if(hand){
            // A catch can happen while rolling or seating the magazine. Resolve
            // the hand pose against nearby walls before drawing this very frame.
            if(!VrActive)BladeContact(0);
            prevTip=knight.Tip;prevHilt=RecallGrip;
        }
        var c=bladePosition;
        float glow=armedCall?callCharge*13:chargedReturn&&blade==Blade.Coming?5f*S(.33f,0,flightTime):0;
        Fresco.edgelight=new Vector4(c.x,c.y,c.z,1.98f+glow);
        if(flightTime>12.3f&&!armedCall&&!won&&hp>0&&blade!=Blade.Coming)Recall(false);
    }

    struct PelletGroup {
        public Zone zone;
        public Vector3 point,direction;
        public float range,priority;
        public int count;
    }
    readonly List<PelletGroup> volley=new List<PelletGroup>(8);
    bool VrShot(out Vector3 origin,out Vector3 dir,out Vector3 flashPoint,out RaycastHit wall){
        dir=(vrLeftAim*F).normalized;
        // Rebase the model's real muzzle socket onto this sample. Shoot can
        // precede the visual IK update, including on the first frame after draw.
        Vector3 local=Quaternion.Inverse(knight.gun.rotation)*(knight.Muzzle-knight.gun.position);
        flashPoint=vrLeft+vrLeftAim*local;
        float length=Max(0,Vector3.Dot(flashPoint-vrLeft,dir));
        var breech=flashPoint-dir*length;
        if(VrHandBlocked(vrLeft,out wall)||
           Physics.Linecast(vrLeft,breech,out wall,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.Linecast(breech,flashPoint,out wall,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.Linecast(vrLeft,flashPoint,out wall,StageMask,QueryTriggerInteraction.Ignore)){
            // Resolve one close surface strike. A barrel through thin cover
            // must never start the pellet fan on the far side of the wall.
            origin=flashPoint=wall.point+wall.normal*.038f;
            return true;
        }
        // At contact range only back up along the bore, never toward the eye.
        // Leave the flash on the muzzle and let the usual pellets test cover.
        origin=flashPoint;
        if(length>.01f&&FirstZone(breech,dir,.028f,ref length,out _)!=null)
            origin=breech+dir*Max(0,length-.073f);
        return false;
    }
    void DesktopShot(out Vector3 origin,out Vector3 dir,out Vector3 flashPoint){
        origin=knight.Muzzle;
        var shoulder=Me+Y(1.4f);
        if(Physics.Linecast(shoulder,origin,out var obstruction,StageMask,QueryTriggerInteraction.Ignore))
            origin=obstruction.point+obstruction.normal*.036f;
        flashPoint=origin;
        dir=((locked?AimCenter:aimSpot)-origin).normalized;
        if(dir.sqrMagnitude<.1f||Vector3.Dot(dir,knight.Front)<-.19f)dir=knight.Front;
        // A lunging walker can be closer than the muzzle. Back the trace up to
        // the first obstruction along the barrel, without moving the muzzle flash.
        var barrel=origin-shoulder;
        float reach=barrel.magnitude;
        if(reach>.03f&&FirstZone(shoulder,barrel.normalized,.028f,ref reach,out _)!=null){
            dir=barrel.normalized;
            origin=shoulder+dir*Max(0,reach-.073f);
        }else if(!locked&&(aimSpot-shoulder).sqrMagnitude<4){
            // SightPoint enforces a minimum depth to prevent backwards throws.
            // At arm's length that depth can lie beyond the target and beside
            // the offset muzzle. Recover the actual visible contact, retract
            // the trace to the shoulder and let the normal pellet rays test
            // cover again. No extra cone, damage or guaranteed hit.
            var camera=plannedView.position;
            var view=screenRot;
            CameraImpulse(ref camera,ref view);
            var axis=view*F;
            float depth=(camera-shoulder).magnitude+2;
            if(Physics.Raycast(camera,axis,out var cover,depth,StageMask,QueryTriggerInteraction.Ignore))
                depth=cover.distance;
            var close=FirstZone(camera,axis,.02f,ref depth,out var point);
            if(close!=null&&(point-shoulder).sqrMagnitude<Sqr(Max(1.37f,reach+.18f))&&
               Vector3.Dot(close.point-shoulder,knight.Front)>.02f){
                origin=shoulder;
                dir=(point-shoulder).normalized;
                if(dir.sqrMagnitude<.1f)dir=knight.Front;
            }
        }
    }
    void Shoot(){
        if(shots<=0)return;
        if(VrActive&&(!vr.tracked||!vr.hasLeft||(vrSupport&&hand)))return;
        shots--;h.shots=shots;autoLoad=1.09f;
        Vector3 origin,dir,flashPoint;
        RaycastHit firstWall=default;
        bool occluded=false;
        if(VrActive)occluded=VrShot(out origin,out dir,out flashPoint,out firstWall);
        else DesktopShot(out origin,out dir,out flashPoint);
        Cue(Sound.Fire,flashPoint,1,dir);Kick(.762f,4.35f);
        recoil-=XZ(dir)*1.31f;
        Fresco.fireball=new Vector4(flashPoint.x,flashPoint.y,flashPoint.z,18);
        Fresco.fireColor=new Color(1,.51f,.124f);
        var basis=PointBlade(dir);
        volley.Clear();
        const int pellets=13;
        float spread=Lerp(.128f,.054f,h.aim),phase=rnd(0,Tau);
        int environmentHits=occluded?pellets:0;
        // A central pellet plus equal-area annuli, rotated for each shot. Resolve
        // every ray against the same scene before applying damage or breaking wood.
        for(int i=0;!occluded&&i<pellets;i++){
            float r=spread*Sqrt(i/(pellets-1f));
            float a=phase+i*2.39996323f;
            Vector3 aim=i==0?dir:(basis*V(Cos(a)*r,Sin(a)*r,1)).normalized;
            float d=33;
            bool block=Physics.Raycast(origin,aim,out var wall,d,StageMask,QueryTriggerInteraction.Ignore);
            if(block)d=wall.distance;
            float available=d;
            Zone z=FirstZone(origin,aim,.035f,ref d,out var p);
            if(!VrActive&&i==0&&locked&&m.open&&heart.alive&&(z==null||z.mob==null)&&
               heart.Ray(origin,aim,.085f,ref available,out var critical)){
                d=available;p=critical;z=heart;
            }
            if(z!=null){
                int k=0;
                while(k<volley.Count&&volley[k].zone.mob!=z.mob)k++;
                float score=r-((z.part==Part.Bell&&m.open)?.17f:0);
                PelletGroup group=k<volley.Count?volley[k]:default;
                if(group.count==0||group.priority>score){
                    group.zone=z;group.priority=score;group.point=p;group.range=d;group.direction=aim;
                }
                group.count++;
                if(k==volley.Count)volley.Add(group);else volley[k]=group;
            }else if(block){
                if(environmentHits++==0)firstWall=wall;
                else if(environmentHits<5&&wall.point.y>.1f&&BladeMaterial(wall)!=SteelSurface.Wood)
                    Spark(wall.point,wall.normal,.38f,3);
            }
            Tracer(origin,origin+aim*d,i==0?.93f:.56f);
        }
        if(environmentHits>0){
            var surface=BladeMaterial(firstWall);
            StrikeSurface(surface,firstWall.point,firstWall.normal,8.4f);
            if(surface==SteelSurface.Wood&&environmentHits>=3)
                Debris(firstWall.point,firstWall.normal,.17f);
        }
        for(int i=0;i<volley.Count&&!won;i++){
            var hit=volley[i];
            float damage=Lerp(81,33,S(3,21,hit.range))*(.32f+.68f*Sqrt(hit.count/(float)pellets));
            Deal(hit.zone,hit.point,hit.direction,damage,Damage.Pellets);
        }
        if(volley.Count>0)hitStop=Max(hitStop,.026f);
    }
    partial void Tracer(Vector3 start,Vector3 end,float size);
}

