using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    static Vector3 Nearest(Vector3 a,Vector3 b,Vector3 p){
        Vector3 u=b-a;
        return a+u*Clamp01(Vector3.Dot(p-a,u)/Max(.0001f,u.sqrMagnitude));
    }
    // Countdown precedes actor animation. Remember the old world centres so a fast
    // limb moving across an almost stationary blade is swept in relative space too.
    struct PreviousZone { public Zone zone; public Vector3 point; }
    PreviousZone[] lastZones=new PreviousZone[256];
    int zoneSampleFrame;
    void RememberZones(){
        if(!sweep&&act!=Act.Crush&&blade!=Blade.Coming&&blade!=Blade.Cast)return;
        zoneSampleFrame=sim;
        if(lastZones.Length<zones.Count)System.Array.Resize(ref lastZones,zones.Count*2);
        for(int i=0;i<zones.Count;i++){
            Zone z=zones[i];
            lastZones[i]=new PreviousZone{zone=z.alive?z:null,point=z.point};
        }
    }
    Vector3 ZoneStart(Zone z,int index){
        if(zoneSampleFrame!=sim||index>=lastZones.Length||lastZones[index].zone!=z)return z.point;
        var old=lastZones[index].point;
        return (old-z.point).sqrMagnitude<4?old:z.point; // spawn or teleport
    }

    // Rigid edge arc. The grip translates, the axis follows the shortest rotation.
    // In a time interval of half-width dt no point can move farther than
    // dt * (relative grip speed + angular speed * blade length).
    struct EdgeArc {
        public Vector3 start,delta,axis,side;
        public float radians,pivot;
        public EdgeArc(Vector3 a,Vector3 tipA,Vector3 b,Vector3 tipB,float offset=0){
            axis=(tipA-a).normalized;
            var end=(tipB-b).normalized;
            // A held sword turns about the leading hand. A returning one spins
            // about its centre of mass, especially important on longer frames.
            pivot=offset;
            start=a+axis*offset;delta=b+end*offset-start;
            Vector3 cross=Vector3.Cross(axis,end);
            radians=Atan2(cross.magnitude,Vector3.Dot(axis,end));
            side=Vector3.Cross(cross,axis).normalized;
            if(side.sqrMagnitude<.5f&&radians>1)
                side=Vector3.Cross(axis,Abs(axis.y)<.8f?U:Rt).normalized;
        }
        public Vector3 Axis(float t)=>axis*Cos(t*radians)+side*Sin(t*radians);
        public Vector3 Motion(float t,float reach)=>delta+
            (side*Cos(t*radians)-axis*Sin(t*radians))*(radians*(reach-pivot));
        public Vector3 Offset(Vector3 origin,Vector3 speed,float t,out float reach){
            Vector3 dir=Axis(t),grip=origin+speed*t;
            reach=Clamp(pivot-Vector3.Dot(dir,grip),.175f,Arsenal.Tip);
            return grip+dir*(reach-pivot);
        }
        // Earliest interval first. Bound the unsampled movement instead of testing
        // four interpolated swords, which cuts corners and loses thin targets.
        public bool Touch(Vector3 origin,Vector3 speed,float bound,float radius,
                          float lo,float hi,int depth,out float time){
            float mid=(lo+hi)*.5f,slop=bound*(hi-lo)*.5f;
            time=mid;
            float sq=Offset(origin,speed,mid,out _).sqrMagnitude;
            if(sq>Sqr(radius+slop))return false;
            if(slop<.0015f||depth==12)return true;
            if(sq<Sqr(Max(0,radius-slop))){time=lo;return true;}
            return Touch(origin,speed,bound,radius,lo,mid,depth+1,out time)||
                   Touch(origin,speed,bound,radius,mid,hi,depth+1,out time);
        }
    }
    struct EdgeHit {
        public Zone zone;
        public Vector3 surface,direction,axis,edgePoint;
        public float score,power,load,entry,travel;
    }
    readonly System.Collections.Generic.List<EdgeHit> edgeHits=new System.Collections.Generic.List<EdgeHit>(12);
    void Slash(Damage cause){
        float low=act==Act.Reap?.224f:.349f,high=act==Act.Reap?.787f:.667f;
        float step=Max(.00001f,h.u-lastU);
        SweepEdge(new EdgeArc(prevHilt,prevTip,knight.sword.position,knight.Tip),
                  cause,Clamp01((low-lastU)/step),Clamp01((high-lastU)/step),true);
        // Reap crosses the front twice (~.36 and ~.65). At the rear of the
        // revolution rearm only bodies that the entire blade has actually left.
        if(act==Act.Reap&&lastU<.505f&&h.u>=.505f){
            var start=knight.sword.position+knight.sword.forward*.175f;
            var tip=knight.Tip;
            if(actionHit&&EdgeClear(null,start,tip))actionHit=false;
            foreach(var w in walkers)
                if(hitMob.Contains(w)&&(!w.live||EdgeClear(w,start,tip)))hitMob.Remove(w);
        }
    }
    bool EdgeClear(Walker actor,Vector3 start,Vector3 end){
        foreach(var z in zones){
            if(z.mob!=actor||!z.alive)continue;
            if((Nearest(start,end,z.point)-z.point).sqrMagnitude<Sqr(z.radius+.22f))return false;
        }
        return true;
    }
    void SweepEdge(EdgeArc arc,Damage cause,float lo,float hi,bool heldPose=false){
        bool returning=cause==Damage.Return,heavy=cause==Damage.Heavy;
        float skin=returning?.166f:heavy?.185f:.156f;
        var struck=returning?swordMob:hitMob;
        edgeHits.Clear();
        for(int i=0;i<zones.Count;i++){
            Zone z=zones[i];
            if(z.mob!=null?struck.Contains(z.mob):won||(returning?returnTagged:actionHit))continue;
            var old=ZoneStart(z,i);
            var origin=arc.start-old;
            var speed=arc.delta-(z.point-old);
            float radius=z.radius+skin;
            if(Nearest(origin,origin+speed,O).sqrMagnitude>Sqr(Arsenal.Tip+radius)||!z.alive)continue;
            float bound=speed.magnitude+arc.radians*Arsenal.Tip;
            if(!arc.Touch(origin,speed,bound,radius,lo,hi,0,out float t))continue;
            Vector3 offset=arc.Offset(origin,speed,t,out float reach);
            var motion=arc.Motion(t,reach)-(z.point-old);
            var travel=motion.sqrMagnitude>.000001f?motion.normalized:arc.Axis(t);
            var normal=offset.sqrMagnitude>.000001f?offset.normalized:-travel;
            var p=z.point+normal*z.radius;
            var from=arc.start+arc.delta*t;
            if(Physics.Linecast(from,from+arc.Axis(t)*(reach-arc.pivot),StageMask,QueryTriggerInteraction.Ignore))continue;
            // Rank in metres. Only resolve almost simultaneous overlaps in favour
            // of the deliberately aimed height, never an arbitrary zone-list index.
            float aimY=arc.start.y-Sin(h.pitch*Deg2Rad)*reach;
            float score=t*(arc.delta.magnitude+arc.radians*Arsenal.Tip)+Min(0,offset.magnitude-radius);
            if(!returning)score+=.045f*Min(1.5f,Abs(z.point.y-aimY));
            if(z.part==Part.Bell&&m.open)score-=.09f;
            int k=0;
            while(k<edgeHits.Count&&edgeHits[k].zone.mob!=z.mob)k++;
            if(k<edgeHits.Count&&score>=edgeHits[k].score)continue;
            // Relative contact speed uses simulation time. A hit stop must not
            // turn the next edge contact into a featherweight blow.
            float seconds=Max(.0001f,(h.u-lastU)*duration);
            float edgeSpeed=returning?0:motion.magnitude/seconds;
            float leverage=S(.24f,2.38f,reach);
            var contact=new EdgeHit{zone=z,surface=p,direction=travel,axis=arc.Axis(t),score=score,
                entry=t,edgePoint=z.point+offset,travel=motion.magnitude,
                load=Lerp(.72f,1.12f,S(3,24,edgeSpeed))*Lerp(.84f,1,leverage),
                power=Lerp(.89f,1.10f,leverage)};
            if(k==edgeHits.Count)edgeHits.Add(contact);else edgeHits[k]=contact;
        }
        bool first=returning?!returnTagged&&struck.Count==0:!actionHit&&struck.Count==0;
        bool bind=heldPose&&first&&!returning;
        float reached=0,load=0;
        if(bind&&edgeHits.Count>1){
            // The first resistance comes from the nearest contact in time.
            int earliest=0;
            for(int i=1;i<edgeHits.Count;i++)
                if(edgeHits[i].entry<edgeHits[earliest].entry)earliest=i;
            var impact=edgeHits[earliest];
            edgeHits[earliest]=edgeHits[0];edgeHits[0]=impact;
        }
        for(int i=0;i<edgeHits.Count&&!won;i++){
            var hit=edgeHits[i];var z=hit.zone;
            if(!z.alive)continue;
            if(z.mob!=null)struck.Add(z.mob);
            else if(returning)returnTagged=true;
            else actionHit=true;
            float baseDamage=returning?58:heavy?Lerp(113,169,h.weight):act==Act.Reap?(h.u<.505f?91:98):act==Act.Back?87:78;
            Deal(z,hit.surface,hit.direction,baseDamage*hit.power,cause);
            if(bind){
                // Deal has already projected the wound onto a real triangle.
                // Use that contact, not the outside of the padded hit volume.
                // Do not paint twice or rewind behind another cut in this tick.
                var rig=z.mob==null?beast.rig:z.mob.rig;
                if(!WoundLedger.Latest(rig,out _,out var mark,out _,out _))mark=hit.surface;
                float inset=Vector3.Dot(mark-hit.edgePoint,hit.direction)+(heavy?.068f:.042f);
                float seat=hit.entry+Clamp(inset,0,.39f)/Max(.001f,hit.travel);
                reached=Max(reached,Min(hi,seat));
                load=Max(load,hit.load);
            }
            if(!returning&&z.mob!=null){
                // Retain DamageWalker’s authored reaction and scale its horizontal
                // impulse by the local speed, including the heavier second pass.
                z.mob.knock*=Clamp(hit.load*(act==Act.Reap?1.26f:heavy?1.12f:1),.73f,1.36f);
            }
            if(first&&!returning){
                // The resisting moment acts around the common grip. A thrust along
                // the sword has almost no torque. A lateral tip contact has the most.
                bladeResistance=Vector3.Cross(hit.axis,-hit.direction)*
                    (hit.load*(heavy?6.6f:act==Act.Reap?5.3f:4.2f));
                resistanceAge=0;
                recoil-=knight.Front*(heavy?1.86f:act==Act.Reap?1.34f:.86f)*hit.load;
                recoil-=XZ(hit.direction)*(heavy?.86f:.56f)*hit.load;
                hitStop=Max(hitStop,(heavy?.084f:act==Act.Reap?.061f:.044f)*hit.load);
                Kick((heavy?.67f:act==Act.Reap?.55f:.41f)*hit.load,(heavy?1.83f:1.04f)*hit.load);
                first=false;
            }
        }
        if(load>0&&!won&&hand&&(sweep||act==Act.Crush))ResistEdge(reached,load);
    }
    void Punch(){
        Vector3 fist=h.mir?knight.LH:knight.RH;
        Zone nearest=null;float d=.45f;
        foreach(var v in zones){
            if(!v.alive)continue;
            float dst=(v.point-fist).magnitude-v.radius;
            if(dst<d){nearest=v;d=dst;}
        }
        if(nearest!=null)Deal(nearest,nearest.point+(fist-nearest.point).normalized*nearest.radius,knight.Front,22,Damage.Fist);
        else Cue(Sound.Cut,fist,.39f);
    }
    void Judgement(){
        Cue(Sound.Burst,Me,1);
        Fresco.thunder=.82f;
        Kick(1.11f,3.54f);slow=.47f;
        foreach(var z in zones){
            if(z.mob!=null&&z.alive&&z.part==Part.Torso&&(z.point-Me).sqrMagnitude<179f)
                Deal(z,z.point,(z.point-Me).normalized,156,Damage.Flare);
        }
        if(Range<14&&Boss.y<4){
            Deal(chestZone,beast.Core,knight.Front,169,Damage.Flare);
            if(!won&&m.act!=Hunt.Down)StaggerBoss(2.94f);
        }
    }
    void Deal(Zone z,Vector3 p,Vector3 dir,float damage,Damage cause){
        if(!z.alive||hp<=0||won)return;
        if(raging&&cause!=Damage.Flare)damage*=1.424f;
        if(z.mob!=null){
            DamageWalker(z.mob,z,p,dir,damage,cause);
            return;
        }
        damage*=BossArmor(z.part,cause);
        if(!engaged)engaged=true;
        bool vulnerable=m.exposed;
        bool bell=z.part==Part.Bell,mask=z.part==Part.Mask;
        bool stun=bell&&m.open&&(cause==Damage.Pellets||cause==Damage.Thrown||cause==Damage.Return||cause==Damage.Tear);
        float intensity=damage>84?1.27f:cause==Damage.Pellets?.77f:.89f;
        if(stun){
            damage+=78;
            StaggerBoss(3.41f);bells++;slow=.315f;
            heals(8);
            Cue(Sound.Ring,p,1.4f);
            Say(Chapter.WeakPoint.ToUpperInvariant()+"  •  "+Chapter.BossName+" оглушён",2.43f);
        }else if(mask)damage*=1.38f;
        if(vulnerable)damage*=1.273f;
        if(m.act==Hunt.Wrath)damage*=.767f;
        if(Chapter.Level==1&&z.part==Part.Wing&&(cause==Damage.Thrown||cause==Damage.Tear||damage>53)){
            var wing=beast.wings[z.sign>0?1:0];
            wing.Tear(Min(2,wing.ruin+1));
        }
        if(m.act==Hunt.Sky&&m.high>.48f){
            skyLoss+=damage;
            if(skyLoss>92||z.part==Part.Wing||cause==Damage.Thrown){
                StaggerBoss(3.47f);
                Say("ПАДЕНИЕ  •  Крылья подбиты",2.42f);
            }
        }
        if(cause==Damage.Execute)damage=bhp+1;
        float amount=Max(1,RoundToInt(damage));
        float old=bhp;
        bhp=Max(0,bhp-amount);
        // A brief opening for execution. Ordinary damage is always sufficient to finish.
        if(old>Health*.52f&&bhp<=Health*.52f&&!second)dusk=true;
        if(old>Health*.084f&&bhp<=Health*.084f&&!won){
            if(bhp<=0&&cause!=Damage.Execute)bhp=1;
            Downed();
        }
        mostDamage=Max(mostDamage,amount);
        wrath=Min(100,wrath+(raging?0:2.86f+.037f*amount));
        // Signed angular impulse about the torso, fed to each rig's own pose
        // controls. Leave locomotion and committed enemy attack paths to BossMove.
        float lateral=Vector3.Dot(dir,beast.Right);
        float moment=Vector3.Dot(Vector3.Cross(p-beast.Core,dir),U);
        float push=Clamp01(.29f*intensity+.43f*S(18,172,amount)+(stun?.66f:0));
        m.impact=Clamp01(push+.24f*m.impact);
        m.turnHit=Clamp(.18f*m.turnHit+push*Clamp(.68f*lateral+.44f*moment,-1,1),-1,1);
        if(mask)m.jawHit=Clamp01(.39f+.85f*push);
        Cue(mask||bell?Sound.Crack:Sound.Slice,p,intensity,dir);
        Mark(z,p,dir,intensity,cause);
        if(bhp>0)Trauma(z,p,dir,cause,amount);
        hits++;
        Indicate((int)amount,p,mask||stun||vulnerable);
        feedback=.139f;
        bool melee=cause==Damage.Swing||cause==Damage.Heavy||cause==Damage.Fist||cause==Damage.Execute;
        if(melee){
            hitStop=Max(hitStop,.037f*intensity+(cause==Damage.Heavy?.032f:0));
            if(cause==Damage.Fist||cause==Damage.Execute)Kick(.491f*intensity,1.08f*intensity);
        }else Kick(.194f*intensity);
        if(bhp<=0)Victory();
    }
    void heals(float val){
        if(hp>0)hp=Min(hp+val,Full);
    }
    void Receive(float damage,Vector3 src,bool big=false){
        if(hp<=0||won||finishing||mode!=Mode.Play)return;
        if(mercy>0){
            if(rolling){
                escapes++;
                if(big&&actTime<.255f){
                    slow=Max(slow,.376f);wrath=Min(100,wrath+16);heals(4);
                    Cue(Sound.Charge,Me,.769f);
                    RingFX(Me,2.52f,.451f,0x68baff,2.18f);
                    for(int i=0;i<32;i++){
                        var pt=Me+Y(rnd(.21f,1.42f))+Random.insideUnitSphere*.38f;
                        Emit(0,pt,-h.evade*rnd(.51f,3.8f)+U*rnd(.3f,1.3f),rnd(.031f,.058f),.52f,0x79cbff,5,0,.043f);
                    }
                    if(hints)Say("ТОЧНОЕ УКЛОНЕНИЕ",1.3f);
                }
            }
            return;
        }
        bool guard=act==Act.Guard&&Facing(src)>-.15f;
        var away=XZ(Me-src).normalized;
        if(guard){
            bool perfect=actTime<.296f;
            Cue(Sound.Steel,knight.RH,1.07f,-away);
            Kick(.39f);
            if(perfect){
                wrath=Min(100,wrath+17);
                parries++;
                mercy=.69f;
                if(big){
                    slow=.19f;StaggerBoss(1.94f);
                    Say("ОТРАЖЕНИЕ",1.24f);
                }
                return;
            }
            damage*=.147f;
        }
        damage*=raging?.445f:.83f;
        if(!god)hp=Max(0,hp-damage);
        recoil+=away*(big?11:3.88f)*(guard?.62f:1);
        healCD=6.76f;
        mercy=big?1.176f:.572f;
        h.stagger=guard?.29f:1;
        Fresco.injury=guard?.161f:big?.834f:.349f;
        wrath=Min(100,wrath+damage*.67f);
        Kick(big?.82f:.36f,2.1f);
        if(!guard){
            Cue(Sound.Bash,Me+Y(1.136f),big?1:.49f,away);
            if(!raging&&big&&act!=Act.Crush)Begin(Act.Hurt,.421f);
        }
        if(hp<=0){
            Begin(Act.Death,1.911f);
            mode=Mode.Lost;pauseTime=0;showLanding=false;
            SetHunt(Hunt.Howl,3.349f);
            FadeMobs();
            CursorMode(false);
            Cue(Sound.Loss,Me);
            slow=1.18f;
        }
    }
    const float ExecutionBeat=.638f,ExecutionReach=1.72f;
    Vector3 executionFrom,executionAxis;
    float executionStride;
    bool executionLanded;

    Zone ExecutionZone(){
        if(skull!=null&&skull.alive)return skull;
        if(chestZone!=null&&chestZone.alive)return chestZone;
        foreach(var z in zones)if(z.mob==null&&z.alive)return z;
        return null;
    }
    Vector3 ExecutionPoint(Zone z){
        return z==skull&&z!=null?beast.Mask:z!=null?z.point:beast.Core;
    }
    Vector3 ExecutionSide(Vector3 mask){
        // Pick a shoulder once. Recomputing the side while walking past a
        // swaying mask can flip the whole approach across the creature.
        var front=XZ(beast.Front).normalized;
        var relative=XZ(Me-mask);
        if(relative.sqrMagnitude<.04f)relative=front;
        float angle=Vector3.SignedAngle(front,relative,U);
        float preferred=Clamp(angle,-78,78);
        Vector3 best=Q(0,preferred)*front;
        float bestScore=float.PositiveInfinity;
        for(int i=0;i<15;i++){
            int side=(i&1)==0?-1:1;
            float yaw=i==0?preferred:side*((i+1)/2)*13;
            var axis=Q(0,yaw)*front;
            var stand=XZ(mask)+axis*ExecutionReach;
            var allowed=limit(stand,.42f);
            float score=(allowed-stand).sqrMagnitude*18+.003f*Abs(yaw-preferred);
            if(SeatBlocked(allowed))score+=6;
            if(Physics.Linecast(allowed+Y(1.3f),mask,StageMask,QueryTriggerInteraction.Ignore))score+=9;
            if(score<bestScore){bestScore=score;best=axis;}
            if(score<.00001f)break;
        }
        return best;
    }
    void StartExecution(){
        if(!executeReady||finishing||won||!hand)return;
        finishing=true;executionLanded=false;
        executeReady=false;armedCall=false;
        h.executionTarget=ExecutionPoint(ExecutionZone());
        executionFrom=XZ(Me);
        executionAxis=ExecutionSide(h.executionTarget);
        var arrival=XZ(h.executionTarget)+executionAxis*ExecutionReach;
        executionStride=Lerp(.32f,.51f,S(.35f,3.8f,(arrival-executionFrom).magnitude));
        velocity=recoil=O;slow=.72f;finishTime=0;
        Begin(Act.Finisher,1.88f);h.weight=0;
        Cue(Sound.Charge,Me,.87f);
    }
    void ApproachExecution(float dt){
        if(executionLanded)return;
        // BossMove has just posed the head. Never use its vertical coordinate
        // as a root offset: the planted feet and the blade have separate goals.
        Vector3 contact=condemned!=null?condemned.chest.TransformPoint(V(0,.202f,.046f)):ExecutionPoint(ExecutionZone());
        h.executionTarget=contact;
        Vector3 mask=XZ(contact);
        Vector3 stand=limit(mask+executionAxis*ExecutionReach,.42f);
        float step=S(0,executionStride,h.u);
        var candidate=VL(executionFrom,stand,step);
        // Keep the approach outside the torso even on a side entry.
        candidate=Nave.Avoid(candidate,Boss,Min(1.64f,XZ(executionFrom-Boss).magnitude));
        var ground=XZ(Me);
        candidate=Vector3.MoveTowards(ground,candidate,dt*7.4f);
        candidate=Benches(candidate,.364f,false,knight.Front);
        candidate=limit(candidate,.397f);
        var next=Vector3.MoveTowards(ground,candidate,dt*7.4f);
        var facing=knight.root.rotation;
        var toMask=mask-next;
        if(toMask.sqrMagnitude>.0001f)
            facing=Quaternion.RotateTowards(facing,Q(0,Az(toMask)),dt*405);
        knight.root.SetPositionAndRotation(next,facing);
    }
    void ExecuteHit(){
        if(!finishing||executionLanded)return;
        if(condemned!=null){MortalImpact();return;}
        Zone target=ExecutionZone();
        if(target!=null){
            // Freeze the exact world-space point sampled by both hands on the
            // contact frame. Do not follow the dying head through the recovery.
            executionLanded=true;
            Vector3 p=h.executionTarget;
            // Same cutting plane as AimExecution in GreatswordHands.
            Vector3 direction=-U*.8660254f-knight.Right*.5f;
            Cue(Sound.Burst,p,.737f);
            BeginFinalCut(p,direction);
            Deal(target,p,direction,9999,Damage.Execute);
        }
        if(!won){
            executionLanded=finishing=false;executeReady=m.act==Hunt.Down;
            Begin(Act.Rest,1);
            return;
        }
        Kick(1,3.6f);slow=.53f;hitStop=.118f;
    }
    void Victory(){
        bhp=0;won=true;mode=Mode.Won;
        pauseTime=0;CursorMode(false);
        SetHunt(Hunt.Die,3.176f);
        m.open=false;
        executeReady=false;
        slow=.9f;
        Cue(Sound.Win,beast.Mask);Cue(Sound.Roar,beast.Core,.867f);
        FadeMobs();
        Chapter.Win();
    }
    partial void FadeMobs();
}

