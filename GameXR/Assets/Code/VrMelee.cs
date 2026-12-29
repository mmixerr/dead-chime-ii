using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Independent of the desktop combo's hitMob/actionHit and of a flying
    // sword's return ledger. null is the boss, each walker is a separate body.
    readonly List<Walker> vrCutBodies=new List<Walker>(14);
    readonly List<EdgeHit> vrCutHits=new List<EdgeHit>(14);
    PreviousZone[] vrCutZones=new PreviousZone[240];
    Vector3 vrCutHilt,vrCutTip,vrLocalHilt,vrLocalTip,vrCutHead;
    Vector3 vrCutLead,vrCutDirection,vrCutAdvance;
    bool vrCutReady,vrCutMoving,vrCutSupport;
    float vrCutRest;

    // A continuous controller sample can coincide with a discontinuous
    // change of tracking origin. Bound the latter separately: a real fast
    // hand contributes equally in both spaces and cancels in frameStep.
    static bool VrCutLinked(bool sameGrip,float dt,Vector3 handStep,Vector3 headStep,
                            Vector3 frameStep,float frameChord2){
        return sameGrip&&handStep.sqrMagnitude<Sqr(Min(.72f,.105f+13f*dt))&&
            headStep.sqrMagnitude<Sqr(Min(.42f,.09f+7f*dt))&&
            frameStep.sqrMagnitude<Sqr(Min(.49f,.048f+11f*dt))&&
            frameChord2<Sqr(Min(.29f,.07f+5.25f*dt));
    }
    static Vector3 VrCutRelative(Vector3 handStep,Vector3 headStep){
        float step2=headStep.sqrMagnitude;
        if(step2<=1e-8f)return handStep;
        return handStep-headStep*Clamp01(Vector3.Dot(handStep,headStep)/step2);
    }
    static bool VrCutAngles(float tracked,float world,float dt){
        // A tracking flip has no reliable arc, even after a long frame.
        return tracked<Min(1.59f,.155f+34f*dt)&&world<Min(1.82f,.23f+42f*dt);
    }

    static bool VrCutEntering(float t,Vector3 swing,Vector3 normal){
        return swing.sqrMagnitude>=.0000001f&&
            (t>.0001f||Vector3.Dot(swing,normal)<=.001f);
    }

    // Optional isolated geometry check. Does not advance the game, change
    // hands or hit lists, play sounds or require a connected headset.
    bool VrDegenerateSwingChecks(){
        int checks=0,errors=0;
        void Check(bool ok,string reason){
            checks++;
            if(ok)return;
            errors++;
            Debug.Log($"AUDIT VR SWING fail={reason}");
        }
        foreach(int hz in new[]{24,60,72,90,120}){
            float dt=1f/hz;
            Vector3 step=Z(2.4f*dt),cut=X(3.1f*dt);
            Check(VrCutRelative(step,step).sqrMagnitude<1e-10f,"walking");
            Check(VrCutRelative(O,step)==O,"head-only");
            Check((VrCutRelative(step+cut,step)-cut).sqrMagnitude<1e-10f,"cut-while-walking");
            Check(VrCutLinked(true,dt,cut,step,step,0),"continuous");
            Check(!VrCutLinked(false,dt,cut,O,O,0),"support-switch");
            Check(!VrCutLinked(true,dt,cut,O,X(.62f),0),"teleport-during-cut");
            Check(!VrCutLinked(true,dt,cut,O,O,(Q(0,30)*F-F).sqrMagnitude),"snap-turn");
            Check(!VrCutLinked(true,dt,X(1),O,O,0),"controller-jump");
        }
        Check(!VrCutAngles(PI,PI,.105f),"flip");
        Check(!VrCutAngles(float.NaN,0,.01f),"invalid-angle");
        Check(!VrCutEntering(0,O,F),"stationary");
        Check(!VrCutEntering(0,F,F),"separating");
        Check(VrCutEntering(0,-F,F)&&VrCutEntering(0,Rt,F),"thrust-and-slice");

        // A single vertical arc crosses three thin targets. Neither end
        // pose touches them. A tip-only or end-frame test misses the cuts.
        float length=Arsenal.Tip;
        var arc=new EdgeArc(O,Q(25)*Z(length),O,Q(-25)*Z(length));
        float last=0;
        for(int i=0;i<3;i++){
            float distance=length*(.20f+i*.38f);
            Vector3 origin=-(Q(14-i*14)*Z(distance));
            bool contact=arc.Touch(origin,O,arc.radians*length,.035f,0,1,0,out float t);
            if(!contact){Check(false,"edge-miss-"+i);continue;}
            arc.Offset(origin,O,t,out float reach);
            Check(t>last&&t<1&&Abs(reach-distance)<.012f,"edge-"+i);
            last=t;
        }
        Debug.Log($"AUDIT VR SWING ok={errors==0} checks={checks} errors={errors}");
        return errors==0;
    }

    void VrMelee(float dt,bool active)
    {
        // Authored strikes, executions and throws already resolve in TickActions.
        // Never join disjoint tracking samples across a pause, catch or snap turn.
        if(!active||!hand||!vr.tracked||!vr.hasRight||vr.justTurned||
           !(dt>.0001f&&dt<=.105f)||mode!=Mode.Play||hp<=0||won||finishing||
           (act!=Act.Rest&&act!=Act.Rush&&act!=Act.Blast&&act!=Act.Reload)){
            vrCutReady=vrCutMoving=false;
            vrCutLead=O;
            if(!hand||won||hp<=0||mode==Mode.Title)vrCutBodies.Clear();
            return;
        }

        Vector3 grip=knight.sword.position,tip=knight.Tip;
        // Express the displayed blade in the same tracking space as the
        // physical hand. Stick locomotion and smooth turning move the world
        // sweep but cannot generate attack speed. This also follows two hands.
        Quaternion toTracking=vr.rightRot*Quaternion.Inverse(vrRightRot);
        Vector3 localGrip=vr.right+toTracking*(grip-vrRight);
        Vector3 localTip=localGrip+toTracking*(tip-grip);
        float length=(tip-grip).magnitude;
        if(!(length>.12f&&length<5f&&vr.head.sqrMagnitude<10000f&&
             Abs((localTip-localGrip).sqrMagnitude-length*length)<.005f&&
             localGrip.sqrMagnitude<10000f&&Abs(Quaternion.Dot(toTracking,toTracking)-1)<.01f)){
            vrCutReady=vrCutMoving=false;
            vrCutLead=O;
            return;
        }
        Vector3 handStep=localGrip-vrLocalHilt,bodyStep=vr.head-vrCutHead;
        Vector3 frameStep=toTracking*(grip-vrCutHilt)-handStep;
        Vector3 priorBlade=vrCutTip-vrCutHilt;
        Vector3 frameChord=toTracking*priorBlade-(vrLocalTip-vrLocalHilt);
        bool continuous=vrCutReady&&Abs(length-priorBlade.magnitude)<.02f&&
            VrCutLinked(vrCutSupport==vrSupport,dt,handStep,bodyStep,frameStep,
                        frameChord.sqrMagnitude/(length*length));

        if(vrCutZones.Length<zones.Count)System.Array.Resize(ref vrCutZones,zones.Count*2);
        if(continuous){
            var arc=new EdgeArc(vrCutHilt,vrCutTip,grip,tip);
            var tracked=new EdgeArc(vrLocalHilt,vrLocalTip,localGrip,localTip);
            // A room-scale step moves the headset and grip together. Discount
            // only shared translation for the stroke and damage tests. A nod
            // cannot move a still hand, and the world sweep stays unchanged.
            tracked.delta=VrCutRelative(tracked.delta,bodyStep);
            continuous=VrCutAngles(tracked.radians,arc.radians,dt);
            if(continuous&&VrCutStroke(tracked,length,dt,arc.Motion(.5f,length*.77f)))
                VrCutSweep(arc,tracked,length,dt);
        }
        if(!continuous){
            vrCutLead=O;
            vrCutMoving=false;
        }
        // RememberZones in the original combat loop samples only animation
        // attacks. Here an idle hand can start a physical strike at any frame.
        for(int i=0;i<zones.Count;i++){
            Zone z=zones[i];
            vrCutZones[i]=new PreviousZone{zone=z.alive?z:null,point=z.point};
        }
        vrCutHilt=grip;vrCutTip=tip;
        vrLocalHilt=localGrip;vrLocalTip=localTip;vrCutHead=vr.head;
        vrCutSupport=vrSupport;
        vrCutReady=true;
    }

    bool VrCutStroke(EdgeArc tracked,float length,float dt,Vector3 worldMotion)
    {
        Vector3 move=tracked.Motion(.5f,length*.77f);
        if(move.sqrMagnitude<tracked.delta.sqrMagnitude)move=tracked.delta;
        float step=move.magnitude, speed=step/dt;
        if(!(speed>=.95f)){
            vrCutRest+=dt;
            vrCutLead=O;
            if(vrCutRest>=.074f)vrCutMoving=false;
            return false;
        }
        vrCutRest=0;
        Vector3 heading=move/step;
        // A fast backhand need not pass through a sampled frame at rest.
        // Compare successive tangents, not a wide arc's first and last tips.
        // Net travel cancels rapid back-and-forth jitter inside a victim.
        if(vrCutMoving&&vrCutAdvance.sqrMagnitude>Sqr(.225f)&&Vector3.Dot(heading,vrCutDirection)<-.28f){
            vrCutMoving=false;
            vrCutLead=O;
        }
        if(!vrCutMoving){
            if(speed<1.72f){vrCutLead=O;return false;}
            vrCutLead+=move;
            if(vrCutLead.sqrMagnitude<Sqr(.036f))return false;
            vrCutAdvance=vrCutLead-move;
            vrCutLead=O;
            vrCutMoving=true;
            // Do not rearm an embedded sword when the wrist shakes or pauses.
            Vector3 start=Vector3.Lerp(vrCutHilt,vrCutTip,.175f/Arsenal.Tip);
            for(int i=vrCutBodies.Count-1;i>=0;i--){
                Walker body=vrCutBodies[i];
                if((body!=null&&!body.live)||EdgeClear(body,start,vrCutTip))
                    vrCutBodies.RemoveAt(i);
            }
            slashes++;
            Cue(Sound.Cut,vrCutHilt,Lerp(.52f,1.14f,S(2,12,speed)),worldMotion.normalized);
        }
        vrCutDirection=heading;
        vrCutAdvance+=move;
        return true;
    }

    // Test the hand path as well as the edge. A controller can itself be
    // beyond a wall, and a rotating tip can sweep sideways through a column.
    bool VrCutBlocked(EdgeArc arc,float t,float reach,Vector3 centre,Vector3 surface)
    {
        Vector3 grip=arc.start+arc.delta*t,edge=grip+arc.Axis(t)*reach;
        if(Physics.Linecast(Me+Y(1.34f),grip,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.CheckSphere(grip,.024f,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.Linecast(grip,edge,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.Linecast(grip,surface,StageMask,QueryTriggerInteraction.Ignore)||
           Physics.Linecast(edge,centre,StageMask,QueryTriggerInteraction.Ignore))return true;
        int steps=Max(1,CeilToInt(t*arc.radians/.13f));
        Vector3 a=arc.start+arc.axis*reach;
        for(int i=1;i<=steps;i++){
            float u=t*i/steps;
            Vector3 b=arc.start+arc.delta*u+arc.Axis(u)*reach;
            if(Physics.Linecast(a,b,StageMask,QueryTriggerInteraction.Ignore))return true;
            a=b;
        }
        return false;
    }

    void VrCutSweep(EdgeArc arc,EdgeArc tracked,float length,float dt)
    {
        vrCutHits.Clear();
        // EdgeArc's closest-point bounds are in authored sword metres.
        // Normalising also covers a uniformly resized tracked weapon.
        float scale=length/Arsenal.Tip;
        float width=Clamp(.059f*scale,.029f,.078f);
        float path=arc.delta.magnitude+arc.radians*length;
        for(int i=0;i<zones.Count;i++){
            Zone z=zones[i];
            if(vrCutBodies.Contains(z.mob)||!z.alive)continue;
            var saved=vrCutZones[i];
            Vector3 old=saved.zone==z&&(saved.point-z.point).sqrMagnitude<4?saved.point:z.point;
            Vector3 shift=z.point-old;
            Vector3 origin=arc.start-old,relative=arc.delta-shift;
            float radius=z.radius+width;
            if(Nearest(origin,origin+relative,O).sqrMagnitude>Sqr(length+radius))continue;
            // Earliest continuous contact on the whole blade, with recursive
            // intermediate samples bounded by translation plus angular travel.
            float bound=(relative.magnitude+arc.radians*length)/scale;
            if(!arc.Touch(origin/scale,relative/scale,bound,radius/scale,0,1,0,out float t))continue;
            Vector3 offset=arc.Offset(origin/scale,relative/scale,t,out float along)*scale;
            float reach=along*scale;
            float speed=tracked.Motion(t,reach).magnitude/dt;
            if(!(speed>=1.08f))continue;
            Vector3 swing=arc.Motion(t,reach)-shift;
            Vector3 direction=swing.normalized;
            Vector3 normal=offset.sqrMagnitude>.000001f?offset.normalized:-direction;
            // Leaving an old overlap (e.g. after changing grips) is not
            // an entry wound. Keep tangential slices and inward thrusts.
            if(!VrCutEntering(t,swing,normal))continue;
            Vector3 surface=z.point+normal*z.radius;
            float score=t*path+Min(0,offset.magnitude-radius);
            if(z.part==Part.Bell&&m.open)score-=.037f;
            int k=0;
            while(k<vrCutHits.Count&&vrCutHits[k].zone.mob!=z.mob)k++;
            if(k<vrCutHits.Count&&score>=vrCutHits[k].score)continue;
            // Test cover at the impact instant. Only the wound follows
            // the struck body to its final position in this frame.
            Vector3 centre=old+shift*t;
            if(VrCutBlocked(arc,t,reach,centre,centre+normal*z.radius))continue;
            float force=S(1.08f,12f,speed);
            float leverage=Lerp(.86f,1.04f,S(.14f,.85f,reach/length));
            float damage=Lerp(29f,155f,force)*leverage*(vrSupport?1.12f:1f);
            var hit=new EdgeHit{zone=z,surface=surface,direction=direction,score=score,
                power=damage,load=Lerp(.68f,1.26f,force),entry=t};
            if(k==vrCutHits.Count)vrCutHits.Add(hit);
            else vrCutHits[k]=hit;
        }
        // Resolve distinct victims in contact order. Deal owns the wound,
        // spray, death, bisection and feedback. Never paint a second mark.
        for(int i=0;i<vrCutHits.Count&&!won&&hp>0;i++){
            int next=i;
            for(int j=i+1;j<vrCutHits.Count;j++)
                if(vrCutHits[j].entry<vrCutHits[next].entry)next=j;
            EdgeHit hit=vrCutHits[next];
            vrCutHits[next]=vrCutHits[i];
            Zone z=hit.zone;
            if(!z.alive)continue;
            vrCutBodies.Add(z.mob);
            Deal(z,hit.surface,hit.direction,hit.power,hit.power>=107f?Damage.Heavy:Damage.Swing);
            if(z.mob!=null)z.mob.knock*=hit.load;
        }
    }
}
