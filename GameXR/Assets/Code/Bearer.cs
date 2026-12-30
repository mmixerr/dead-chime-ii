using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    Blade blade;
    Act act=>h.act;
    bool hand=>blade==Blade.Hand;
    bool sweep=>act==Act.Cut||act==Act.Back||act==Act.Reap;
    bool rolling=>act==Act.Dash||act==Act.Roll;
    const int MagazineSize=8;
    float reloadBuffer;
    bool recallOnRelease;
    bool Actionable=>act==Act.Rest||act==Act.Guard||act==Act.Wind||
        (act==Act.Reload&&h.u>=.691f)||(act==Act.Throw&&h.u>.604f)||
        (act==Act.Reach&&actTime>.142f)||(sweep&&h.u>(act==Act.Reap?.81f:.695f))||
        (act==Act.Punch&&h.u>.623f)||(act==Act.Blast&&h.u>.53f)||(act==Act.Catch&&h.u>.55f)||
        (act==Act.Crush&&h.u>.73f)||(rolling&&h.u>.803f);
    float rushTime,stepFuel,actualTurn,slipCooldown;
    float lockDamage,finishPending;
    Vector3 throwAt,walkDir;
    void Begin(Act a,float seconds){
        if(act==Act.Throw&&hand&&a!=Act.Throw)recallOnRelease=false;
        knight.ChangePose(h.act,a,h.u);
        actTime=0;duration=seconds;h.u=0;h.act=a;
        biteSpan=0;
        actionHit=tagged=false;hitMob.Clear();
        lastU=0;
        if(a==Act.Roll||a==Act.Dash){
            h.evade=rollDir;
            dodgeBuffer=0;
            mercy=Max(mercy,a==Act.Dash?.372f:.558f);
            slipCooldown=.37f;
            Cue(Sound.Dodge,Me+Y(.64f),a==Act.Roll?1:.73f,h.evade);
        }
        if(a==Act.Wind){h.weight=0;attackBuffer=0;}
        if(a==Act.Cut||a==Act.Back||a==Act.Reap||a==Act.Crush||a==Act.Punch){
            combo=a==Act.Cut?1:a==Act.Back?2:0;
            h.mir=switchStep;switchStep=!switchStep;
            attackBuffer=0;comboTime=seconds+.64f;
            slashes++;
        }
        if(a==Act.Throw){
            throwAt=aimSpot;throwBuffer=0;
            attackBuffer=0;
        }
        if(a==Act.Blast){
            shotBuffer=0;
            fireWait=.49f;
        }
        if(a==Act.Rage){
            wrath=0;boost=RageSpan;mercy=2.2f;
            Cue(Sound.Charge,Me,1);
        }
        if(a==Act.Reload){reloadBuffer=0;Cue(Sound.Reload,Me,1);}
    }
    void LightAttack(float rate){
        Act kind=comboTime>0&&combo==2?Act.Reap:comboTime>0&&combo==1?Act.Back:Act.Cut;
        Begin(kind,(kind==Act.Reap?1.012f:kind==Act.Back?.772f:.807f)/rate);
    }
    void UpdateRecall(Command k,float dt){
        if(hand){
            // Carry exactly one press through a queued throw and its wind-up.
            // If that throw is cancelled, do not recall a future one instead.
            recallOnRelease=(act==Act.Throw||throwBuffer>0)&&(recallOnRelease||k.call);
            return;
        }
        bool request=recallOnRelease||k.call;
        recallOnRelease=false;
        if(blade==Blade.Coming||(!request&&!armedCall))return;

        // Only a wound supports a charged tear. The blade on the floor, in
        // masonry or still in flight starts home on button-down, even mid-roll.
        if(blade!=Blade.Flesh||stuck==null||!lodged||!stuck.alive){
            Recall(false);
            return;
        }
        if(!armedCall){armedCall=true;callCharge=0;}
        callCharge+=dt;
        if(!k.pull||callCharge>=.39f)Recall(callCharge>=.32f);
    }
    void TickInputBuffers(float dt){
        reloadBuffer-=dt;shotBuffer-=dt;dodgeBuffer-=dt;
        // Do not count down a sword action while waiting for the returning grip.
        // A queued throw also has to survive the uncancellable part of a roll,
        // even if the frame duration changes on the exact recovery tick.
        if(blade!=Blade.Coming){
            attackBuffer-=dt;
            if(!rolling||!hand)throwBuffer-=dt;
        }
    }
    void Handle(Command k,float dt){
        if(hp<=0||finishing||won)return;
        float attackSpeed=boost>0?1.19f:1;
        if(h.u>=1&&act!=Act.Rest&&act!=Act.Guard&&act!=Act.Wind){
            Begin(Act.Rest,1);
        }
        Vector3 input=Q(0,locked?Az(Boss-Me):azimuth)*V(k.move.x,0,k.move.y);
        float speed=VrActive?(k.rush?4.65f:2.55f):(k.rush&&!k.aim?6.48f:k.aim?2.45f:3.96f);
        if(k.attack){
            if(k.aim&&(hand||blade==Blade.Coming)){
                throwBuffer=.414f;
                attackBuffer=0;
            }
            else {attackBuffer=.411f;throwBuffer=0;}
        }
        if(k.shot)shotBuffer=.354f;
        if(k.reload&&shots<MagazineSize&&act!=Act.Reload)reloadBuffer=.419f;
        if(k.aim&&act==Act.Throw&&hand)throwAt=aimSpot;
        if(k.dodge)dodgeBuffer=.224f;
        UpdateRecall(k,dt);
        if(k.perform&&executeReady&&Range<5.3f&&(!VrActive||VrMayFinishBoss())){
            finishPending=2.2f;
            if(!hand&&blade!=Blade.Coming)Recall(false);
        }
        if(finishPending>0){
            finishPending-=dt;
            if(!executeReady||Range>=5.87f||k.dodge||VrActive&&!VrMayFinishBoss())finishPending=0;
            else if(hand&&(act!=Act.Catch||h.u>.57f)){
                // Let a downed boss turn toward a rear approach or finish its
                // descent rather than pulling the knight through its body.
                bool settling=m.act==Hunt.Down&&(Boss.y>.18f||
                    Vector3.Dot(XZ(Me-Boss).normalized,beast.Front)<.18f);
                if(!settling||finishPending<.18f){
                    finishPending=0;
                    StartExecution();return;
                }
            }
        }
        bool canSkip=(Actionable||act==Act.Reach||act==Act.Catch||act==Act.Throw&&h.u>.573f||act==Act.Hurt&&h.u>.46f||act==Act.Reload);
        bool midDash=act==Act.Dash&&actTime>.027f;
        if(dodgeBuffer>0&&midDash&&evadeGap<.34f){
            rollDir=input.sqrMagnitude>.06f?input.normalized:h.evade;
            Begin(Act.Roll,.626f);evadeGap=2;
        }
        else if(dodgeBuffer>0&&canSkip&&slipCooldown<=0){
            rollDir=input.sqrMagnitude>.06f?input.normalized:-knight.Front;
            bool doubled=evadeGap<.365f;
            Begin(doubled?Act.Roll:Act.Dash,doubled?.626f:.309f);
            evadeGap=doubled?2:0;
        }
        // An empty reload commits exactly once at .691. Repeated Q must never
        // restart it. A partly loaded magazine can still fire on request.
        bool interruptLoad=act==Act.Reload&&shots>0&&
            (attackBuffer>0&&blade!=Blade.Coming||throwBuffer>0&&hand||shotBuffer>0&&fireWait<=0);
        if(Actionable||interruptLoad){
            if(k.fury&&wrath>=99&&hand)Begin(Act.Rage,1.67f);
            else if(throwBuffer>0&&hand)Begin(Act.Throw,VrActive?.326f:.609f);
            else if(shotBuffer>0&&fireWait<=0){
                if(shots>0){reloadBuffer=0;Begin(Act.Blast,.551f);}
                else if(act!=Act.Reload){shotBuffer=0;Begin(Act.Reload,1.26f);}
            }
            else if(act==Act.Wind){
                if(k.hold){
                    h.weight=.185f*S(0,.177f,actTime)+.815f*S(.175f,.714f,actTime);
                    if(actTime>=.681f){h.weight=1;Begin(Act.Crush,.952f/attackSpeed);}
                }
                else {
                    if(actTime>=.247f){
                        h.weight=.185f+.815f*S(.175f,.714f,actTime);
                        Begin(Act.Crush,1.117f/attackSpeed);
                    }
                    else LightAttack(attackSpeed);
                }
            }
            else if(attackBuffer>0&&blade!=Blade.Coming){
                if(!hand)Begin(Act.Punch,.483f);
                else if(k.hold)Begin(Act.Wind,.72f);
                else LightAttack(attackSpeed);
            }
            else if(reloadBuffer>0&&shots<MagazineSize&&act!=Act.Reload)Begin(Act.Reload,1.26f);
            else if(k.block&&!k.aim) {if(act!=Act.Guard)Begin(Act.Guard,1);}
            else if(act==Act.Guard)Begin(Act.Rest,1);
            else if(shots==0&&act==Act.Rest&&autoLoad<=0)Begin(Act.Reload,1.26f);
        }
        float weight=1;
        if(sweep||act==Act.Crush)weight=.216f;
        if(act==Act.Throw||act==Act.Blast)weight=.51f;
        if(act==Act.Reload||act==Act.Wind||act==Act.Guard)weight=.46f;
        if(act==Act.Hurt||rolling||act==Act.Rage||act==Act.Finisher)weight=0;
        h.guard=Lerp(h.guard,act==Act.Guard?1:0,Dmp(19,dt));
        h.summon=Lerp(h.summon,armedCall&&!hand&&!rolling&&Actionable?1:0,Dmp(14,dt));
        h.gun=Lerp(h.gun,act==Act.Blast||act==Act.Reload||k.aim&&(act==Act.Rest||act==Act.Guard)?1:0,Dmp(20,dt));
        h.turn=0;
        bool steer=(!rolling||act==Act.Dash)&&act!=Act.Hurt&&act!=Act.Rage;
        if(steer&&VrActive)Face(Q(0,azimuth)*F,740,Max(dt,.008f));
        else if(steer){
            var dir=locked?XZ(Boss-Me):aimForward;
            // Free-look aims the cut, even while backpedalling. Limit redirection
            // once the heavy blade has entered its damaging arc.
            bool strike=sweep||act==Act.Crush;
            if(strike||act==Act.Wind){
                float turn=strike?Lerp(758,102,S(.19f,.43f,h.u)):758;
                if(locked){
                    // The lock supplies a centre. Respect deliberate mouse offsets
                    // so the player can still choose a wrist, knee or jaw.
                    dir=Q(0,Clamp(yawOffset,-32,32))*dir;
                    h.pitch=Clamp(h.pitch+pitchOffset,-43,37);
                }else if(Vector3.Dot(h.forward,aimForward)>.58f)dir=h.forward;
                Face(XZ(dir),turn,dt);
            }else if(locked||k.aim||act==Act.Throw||act==Act.Blast)Face(XZ(dir),locked?378:728,dt);
            else if(input.sqrMagnitude>.03f)Face(input,576,dt);
        }
        velocity=VL(velocity,input*speed*weight,Dmp(k.move.sqrMagnitude<.02f?22:14,dt));
        if(rolling)velocity=O;
    }
    // Keep input, root motion and combo gates on the authored clock. Under
    // load the two hands, shoulders and weapon sample one slower pose clock.
    // The displaced time is paid back before this pass can rearm or end.
    float biteStart,biteSpan,biteHold,biteDrag,biteLag;
    float LoadedPhase(float nominal){
        if(biteSpan<=0)return nominal;
        float age=Max(0,actTime-biteStart);
        if(age>=biteSpan){biteSpan=0;return nominal;}
        // Ease the resisting torque away before accelerating through the exit.
        float release=Clamp01((age-.7f*biteHold)/(.3f*biteHold));
        float resisted=Min(age,biteHold)-.15f*biteHold*release*release;
        float delay=(biteLag+biteDrag*resisted)*(1-S(biteHold,biteSpan,age));
        return Max(0,nominal-delay/duration);
    }
    void PoseWeapon(float nominal,float dt){
        if(sweep||act==Act.Crush)h.u=LoadedPhase(nominal);
        // The descending cut enters the near side of a body before its centre.
        // On a deliberate low aim, start the dip earlier through the existing
        // two-hand pose. Sweep the resulting real edge; keep the sight ray and
        // the order of arm/leg contacts intact.
        float sightPitch=h.pitch;
        if(act==Act.Cut&&!locked&&sightPitch>8&&sightPitch<30){
            float low=S(8,19,sightPitch)*S(1.16f,.72f,aimSpot.y-Me.y);
            h.pitch=Min(30,sightPitch+9*low);
        }
        knight.Animate(h,dt);
        h.pitch=sightPitch;
        h.u=nominal;
        // AimExecution solves the diagonal cut and both wrists together.
        // Leave that pose intact through withdrawal: the older vertical
        // guide in BladeContact tracks the live head even after impact.
        if(VrActive&&act!=Act.Finisher){VrPosition(false);VrArms(dt);}
        else if(act!=Act.Finisher||nominal<=.50f||nominal>=.821f)BladeContact(dt);
    }
    void ResistEdge(float reached,float load){
        float end=act==Act.Reap?(h.u<.505f?.505f:.787f):.667f;
        float remaining=end*duration-actTime;
        if(remaining<.018f)return;
        bool heavy=act==Act.Crush;
        float weight=S(.60f,1.12f,load);
        biteStart=actTime;
        biteSpan=Min(remaining,heavy?.148f:act==Act.Reap?.112f:.122f);
        biteDrag=Lerp(.73f,heavy?.94f:.89f,weight);
        biteHold=Min(biteSpan*.34f,(heavy?.052f:act==Act.Reap?.035f:.041f)*Lerp(.78f,1,weight));
        // A fast edge may already be past the body in the proposed pose.
        // Settle just inside the last struck surface on this very frame.
        // Zero elapsed time avoids a second advance of stride and cloth.
        float overshoot=Max(0,(h.u-lastU)*duration*(1-reached));
        biteLag=Min(overshoot*.97f,biteSpan*.31f);
        if(biteLag>.0001f)PoseWeapon(h.u,0);
    }
    void TickActions(float dt){
        lastU=h.u;
        actTime+=dt;
        h.u=Clamp01(actTime/Max(.01f,duration));
        float a=h.u;
        if(act==Act.Finisher&&finishing)ApproachExecution(dt);
        else if(executionLanded&&!won)executionLanded=false;
        Vector3 delta=velocity*dt;
        Vector3 old=Me;
        if(rolling){
            float d=act==Act.Roll?3.5f:2.86f;
            float f(float u)=>act==Act.Roll?.32f*u+.68f*Ease(u):1-Pow(1-u,2.1f);
            delta=h.evade*(f(a)-f(lastU))*d;
        }
        if((sweep||act==Act.Crush||act==Act.Finisher||act==Act.Punch)&&!finishing){
            float span=act==Act.Punch?.462f:act==Act.Crush?1.285f:act==Act.Reap?1.33f:.887f;
            delta+=knight.Front*(S(.157f,.623f,a)-S(.157f,.623f,lastU))*span;
        }
        if(!VrActive&&act==Act.Throw)delta+=knight.Front*(S(.211f,.612f,a)-S(.211f,.612f,lastU))*.464f;
        if(!VrActive&&act==Act.Blast)delta-=knight.Front*(S(.174f,.42f,a)-S(.174f,.42f,lastU))*.193f;
        delta+=recoil*dt;recoil=VL(recoil,O,Dmp(11.6f,dt));
        var target=limit(Me+delta,.423f);
        if(Boss.y<1.6f&&!finishing){
            float inFront=Clamp01(Vector3.Dot(beast.Front,XZ(target-Boss).normalized));
            target=Nave.Avoid(target,Boss,Lerp(2.07f,m.exposed?3.744f:2.86f,inFront));
        }
        // The first idle frame after a kill must not eject the knight from
        // the dead boss's now irrelevant navigation radius.
        if(!finishing&&hp>0&&!(won&&executionLanded)){
            target=Benches(target,.364f,rolling||velocity.sqrMagnitude>31.42f||recoil.sqrMagnitude>47,delta.normalized);
            knight.root.position=limit(target,.397f);
        }
        h.move=rolling?O:Vector3.ClampMagnitude((Me-old)/Max(.001f,dt),velocity.magnitude);
        h.move.y=0;
        h.held=hand;
        h.stagger=Lerp(h.stagger,0,Dmp(9,dt));
        h.blood=S(68,18,hp);
        float save=h.u;
        if(act==Act.Wind)h.u=h.weight;
        if(act==Act.Reload&&lastU<.691f&&a>=.691f&&hp>0&&!won){
            shots=MagazineSize;reloadBuffer=0;
            Cue(Sound.Draw,knight.LH,.62f);
        }
        h.shots=shots;
        PoseWeapon(h.u,dt);
        h.u=save;
        Fresco.player=Me;
        for(int i=0;i<2;i++)if((knight.footfalls&(1<<i))!=0){
            Vector3 f=knight.legs[i].tip.position;
            Step(f,i+1,velocity.magnitude>4?1.1f:.79f);
        }
        if(rolling){
            if(dustTick<=0){Footprint(Me,4,1f);dustTick=.054f;}
        }
        // Game stops its normal Flight call on victory/death. Detached steel
        // still needs to fall when the creature supporting it is killed.
        if(hp<=0||won){
            if(!hand)Flight(dt);
            return;
        }
        bool cross(float value)=>lastU<value&&a>=value;
        if(act==Act.Throw&&cross(VrActive?.045f:.49f)&&hand)Cast();
        if(act==Act.Blast&&cross(VrActive?VrShotRelease:.182f))Shoot();
        if((sweep||act==Act.Crush||act==Act.Finisher)&&cross(.277f))Cue(Sound.Cut,knight.RH,act==Act.Crush?1.23f:1f);
        if(act==Act.Reap&&cross(.467f))Cue(Sound.Whoosh,knight.Tip,.76f);
        if(act==Act.Wind&&cross(.64f))Cue(Sound.Charge,knight.Tip,.37f);
        if(hand&&(sweep||act==Act.Crush||act==Act.Finisher)&&a>=(act==Act.Reap?.224f:.349f)&&lastU<=(act==Act.Reap?.787f:.667f)){
            if(act!=Act.Finisher)Slash(act==Act.Crush?Damage.Heavy:Damage.Swing);
            else if(cross(ExecutionBeat))ExecuteHit();
        }
        if(act==Act.Crush&&cross(.651f)){
            Vector3 p=knight.Tip;
            if(p.y<.441f){
                Cue(Sound.Land,XZ(p),.86f);
                Kick(.34f);
            }
        }
        if(act==Act.Punch&&cross(.423f))Punch();
        if(act==Act.Rage&&cross(.479f))Judgement();
        if(hand){prevTip=knight.Tip;prevHilt=knight.sword.position;}
    }
    void Step(Vector3 p,int who,float f){
        bool wet=Nave.Water(p)||Nave.Mud(p);
        // The footprint already emits the radial wave.
        Footprint(p,who,f);
        Cue(wet?Sound.Wade:Sound.Step,p,f);
    }
    void Countdown(float dt){
        RememberZones();
        elapsed+=dt;gameTime+=dt;
        TickInputBuffers(dt);
        impactDelay-=dt;
        comboTime-=dt;slipCooldown-=dt;evadeGap+=dt;mercy-=dt;fireWait-=dt;dustTick-=dt;
        noticeTime-=dt;boost-=dt;autoLoad-=dt;healCD-=dt;feedback-=dt;flash-=dt;lockDamage-=dt;
        if(healCD<0&&hp>0&&hp<Full&&mode==Mode.Play)hp=Min(Full,hp+dt*1.76f);
        raging=boost>0;
        P.rage.SetFloat("_Light",raging?11.2f:hand?(act==Act.Wind?1+4*h.weight:.067f):4.94f);
    }
}

