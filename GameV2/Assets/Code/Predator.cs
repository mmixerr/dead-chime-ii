using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One animation clock per hunt. Aiming ends before the strike and is never
    // resumed by the recovery, even when the player circles behind the boss.
    float huntTime,huntDuration,oldM,skyLoss,flyHeight,stall;
    Vector3 airBase,landing,attackStart;
    int pattern,sequence;
    bool struck,showLanding;
    float markRadius;
    Vector3 AimOnFloor;
    readonly Vector3[] castMarks=new Vector3[3];
    Vector3 castAxis,chainOrigin,chargeTo;
    bool chargeStopped,farBell,routing,crossingRow;
    Hunt lastOffense;
    int attacksAfterSky;
    float routeHold;
    Vector3 routeGoal;
    bool wingHint,answerStun,traceHunts,traceChecked;
    readonly Vector3[] hailFrom=new Vector3[3];
    const float CrownFlight=.19f;
    float frozen,frostLife,frostGrace;
    Vector3 frostCenter;
    float frostSize;
    const float LeapHit=.66f, DiveHit=.749f, BellHit=.658f;

    // Shared contact times for simulation and presentation.
    const float OrbRelease=.40f, OrbHit=.64f, FrostHit=.66f, ThornHit=.56f, NestNova=.72f, VolleyGap=.10f;
    float HailHit=>m.act==Hunt.Sky?.62f:.66f;
    float RushLock=>m.act==Hunt.Sky?.33f:.16f;
    float RushLaunch=>m.act==Hunt.Sky?.60f:.42f;
    float RushEnd=>m.act==Hunt.Sky?.76f:.63f;
    float SweepHit=>Chapter.Level==1?.488f:.49f;
    float SweepReach=>Chapter.Level==1?4.53f:4.32f;

    bool BossCross(float threshold)=>oldM<threshold&&m.u>=threshold;
    float BossArmor(Part part,Damage cause){
        if(Chapter.Level!=3||m.exposed||m.open||cause==Damage.Execute||
            cause==Damage.Flare||cause==Damage.Tear||part==Part.Bell)return 1;
        if(!ShellClosed || (part!=Part.Torso&&part!=Part.Wing&&part!=Part.Mask))return 1;
        // Splitting the plates with a heavy cut, or aiming for a limb, is viable.
        return cause==Damage.Heavy||cause==Damage.Thrown?.85f:.47f;
    }
    string bossPrompt;
    void PromptBoss(string text,float seconds){
        bossPrompt=text;
        Say(text,seconds);
    }
    void ClearBossPrompt(){
        // Do not erase rewards or a new message written by another system.
        if(bossPrompt!=null&&notice==bossPrompt)noticeTime=0;
        bossPrompt=null;
    }
    float OpenWindow(int level,float u){
        float from,end;
        if(m.act==Hunt.Toll){
            from=level==1?.125f:level==2?.12f:.30f;
            end=level==1?.559f:level==2?.56f:.64f;
        }else if(m.act==Hunt.Sky&&level!=1){
            from=level==2?.16f:.33f;
            end=level==2?.49f:.55f;
        }else return 0;
        return u>from&&u<end?(end-u)*huntDuration:0;
    }
    bool ShellClosed=>m.act==Hunt.Toll&&m.u<.30f||m.act==Hunt.Bound&&m.u<.42f;

    void SetHunt(Hunt next,float duration){
        if(won&&next!=Hunt.Die)return;
        if(test&&!traceChecked){traceChecked=true;traceHunts=Arg("foes")=="1";}
        if(traceHunts)Debug.Log($"FOES {elapsed:F2} {m.act}@{m.u:F2} -> {next} duration={duration:F2} arms={beast.Intact} player={hp:F1} god={god}");
        ClearBossPrompt();
        if(next==Hunt.Stun||next==Hunt.Down||next==Hunt.Die||mode==Mode.Lost){
            airBase=Boss;flyHeight=Boss.y;
            skyIntro=false;
            ClearFrost();
            HideBossSpells();
        }
        if(next==Hunt.Stun)answerStun=true;
        if(next==Hunt.Down||next==Hunt.Die||next==Hunt.Wrath)answerStun=false;
        beast.ChangePose(m.act,next,m.u);
        m.act=next;huntDuration=duration;huntTime=0;
        m.u=0;oldM=0;
        struck=chargeStopped=false;m.open=false;
        showLanding=false;
        m.high=0;
        attackStart=Boss;castAxis=beast.Front;AimOnFloor=XZ(Me);
        farBell=next==Hunt.Toll&&Chapter.Level==1&&(Range>5.65f||second&&lastOffense==Hunt.Bound);
        if(next==Hunt.Sky)attacksAfterSky=0;
        if(next==Hunt.Hook||next==Hunt.Hammer||next==Hunt.Toll||next==Hunt.Bound||next==Hunt.Sky){
            lastOffense=next;
            if(next!=Hunt.Sky)attacksAfterSky++;
        }
        switch(next){
            case Hunt.Walk:stall=routeHold=0;crossingRow=routing=false;break;
            case Hunt.Howl:case Hunt.Wrath:
                Cue(Sound.Roar,beast.Mask,1.3f);break;
            case Hunt.Hook:case Hunt.Toll:case Hunt.Hammer:
                m.side=sequence++%2==0?1:-1;
                if(beast.lost[m.side<0?0:1])m.side=-m.side;
                break;
            case Hunt.Bound:case Hunt.Sky:
                airBase=XZ(Boss);
                landing=limit(Me-1.742f*beast.Front,1.37f);
                skyLoss=0;
                if(Chapter.Level==2){
                    Vector3 drift=beast.Right*(m.side*(next==Hunt.Sky?2.1f:3.75f));
                    Vector3 back=-beast.Front*(Range<5?2.22f:0);
                    landing=limit(airBase+drift+back,1.38f);
                    if(XZ(landing-airBase).sqrMagnitude<4)
                        landing=limit(airBase-drift+back,1.38f);
                }
                if(Chapter.Level==3&&next==Hunt.Sky){
                    // Pick the clear flank before the fade. Once the lane is
                    // painted the charge must never bend to follow a dodge.
                    Vector3 back=airBase-beast.Front*1.6f;
                    Vector3 flank=beast.Right*(m.side*3.86f);
                    landing=limit(back+flank,1.5f);
                    if((landing-airBase).sqrMagnitude<5||HuntBlocked(airBase,landing,1.12f)||HuntBlocked(landing,Me,1.12f)){
                        var opposite=limit(back-flank,1.5f);
                        if(!HuntBlocked(airBase,opposite,1.12f)&&!HuntBlocked(opposite,Me,1.12f)){
                            landing=opposite;m.side=-m.side;
                        }else if(!HuntBlocked(airBase,Me,1.12f))landing=airBase;
                    }
                }
                break;
            case Hunt.Down:Cue(Sound.Stun,beast.Core);break;
            case Hunt.Stun:Cue(Sound.Stun,beast.Mask);break;
        }
    }

    void StaggerBoss(float span){
        if(won||m.act==Hunt.Down||finishing||m.act==Hunt.Wrath)return;
        // A second sever or a rage burst during collapse still deals full
        // damage. It cannot rewind the pose or refresh the stun timer.
        if(m.act==Hunt.Stun||answerStun&&m.act==Hunt.Walk)return;
        if(m.open||m.high>.48f)span=Min(span,2.78f);
        else if(act==Act.Rage)span=Min(span,2.08f);
        else span=Min(span,1.79f);
        m.crash=Boss.y>.67f?1:0;
        SetHunt(Hunt.Stun,span);
    }
    void Downed(){
        m.crash=Boss.y>.61f?1:0;
        SetHunt(Hunt.Down,7.63f);
        executeReady=true;
        Say(Chapter.Level==1?"Морок пал на колени":Chapter.Level==2?"Измор повержен":"Хищник обессилен",2);
    }
    // Account for the column colliders even when the camera is fading their
    // renderers. Only the floor spells can travel under an obstruction.
    static bool HuntBlocked(Vector3 from,Vector3 to,float radius){
        Vector3 span=XZ(to-from);
        float distance=span.magnitude;
        // Stop short by the difference in body radii. A player standing against
        // the near face of a column is still reachable from the aisle.
        float reach=distance-Max(0,radius-.38f);
        return reach>.05f&&Physics.SphereCast(XZ(from)+Y(1.26f),radius,span/distance,
            out _,reach,1<<P.Column,QueryTriggerInteraction.Ignore);
    }

    // The column rows have open passages at z=0, ±7.5 and ±12.5. Approach a
    // passage from its clear lane, then cross. Keep the chosen point between
    // probes rather than alternating sides on every frame at a pillar.
    bool HuntDetour(Vector3 p,float dt,out Vector3 step){
        routeHold-=dt;
        if(routeHold<=0||routing&&XZ(routeGoal-p).sqrMagnitude<.045f){
            routeHold=.32f;
            int lane=Abs(p.x)<Nave.aisle?0:p.x<0?-1:1;
            int dest=Abs(Me.x)<Nave.aisle?0:Me.x<0?-1:1;
            float side=lane!=0?lane:Sign(lane!=dest?dest:p.x);
            // A clear ray can graze a column before the shoulders can pass.
            // Keep the gap until we enter the next lane or the player returns.
            bool through=crossingRow&&lane!=dest&&side*routeGoal.x>0;
            routing=through||HuntBlocked(p,Me,1.08f);
            crossingRow=routing&&lane!=dest;
            if(routing){
                float entry=side*(lane==0?3.93f:10.46f);
                if(lane==dest){
                    routeGoal=V(entry,0,Abs(p.x-entry)>.52f?p.z:Me.z);
                }else{
                    float t=Clamp01((side*Nave.aisle-p.x)/(Me.x-p.x));
                    float crossing=Lerp(p.z,Me.z,t);
                    float gate=through?routeGoal.z:Abs(crossing)<3.75f?0:Sign(crossing)*(Abs(crossing)<10?7.5f:12.5f);
                    float exit=side*(lane==0?10.46f:3.93f);
                    routeGoal=Abs(p.z-gate)>.21f?V(entry,0,gate):V(exit,0,gate);
                }
            }
        }
        step=routing?XZ(routeGoal-p).normalized:O;
        return step.sqrMagnitude>.5f;
    }

    // The audit uses this dispatch as well. Preset durations passed directly
    // to SetHunt (including the first phase transition) remain authoritative.
    void StartOffense(Hunt attack){
        int level=Chapter.Level;
        float seconds;
        switch(attack){
            case Hunt.Hook:seconds=level==1?2.385f:level==2?3.60f:2.42f;break;
            case Hunt.Toll:seconds=level==1?3.257f:level==2?3.85f:3.68f;break;
            case Hunt.Hammer:seconds=level==1?2.86f:level==2?3.72f:3.18f;break;
            case Hunt.Bound:seconds=level==1?2.54f:level==2?2.55f:2.76f;break;
            case Hunt.Sky:seconds=level==1?4.61f:level==2?4.8f:3.95f;break;
            default:throw new System.ArgumentOutOfRangeException(nameof(attack));
        }
        SetHunt(attack,seconds*(second?.94f:1));
    }

    void PickAttack(){
        int level=Chapter.Level;
        if(!second&&(dusk||bhp<=Health*.52f)){
            second=true;dusk=false;
            SetHunt(Hunt.Wrath,2.61f);
            Say(level==1?"ВТОРАЯ ФАЗА  •  Затмение":level==2?"ВТОРАЯ ФАЗА  •  Вечная зима":"ВТОРАЯ ФАЗА  •  Линька",2.84f);
            return;
        }
        int choice=++pattern%6;
        float d=Range;
        // Phase entry already has a signature cast. Don't repeat it just because
        // the health threshold happened one step before the next cycle.
        bool signature=second&&attacksAfterSky>=(level==1?3:4);
        bool reply=answerStun;
        answerStun=false;
        if(HuntBlocked(Boss,Me,.63f)){
            if(level==1){
                StartOffense(Hunt.Toll);farBell=true;
            }else if(level==2&&lastOffense!=Hunt.Toll)StartOffense(Hunt.Toll);
            else StartOffense(Hunt.Hammer);
            return;
        }
        // A recovered boss gets a telegraphed answer rather than immediately
        // exposing another weak point. All three options work without arms.
        if(reply&&!signature){
            if(level==1&&d>6.35f)StartOffense(Hunt.Bound);
            else if(level==2&&lastOffense!=Hunt.Hook&&beast.Intact>0)StartOffense(Hunt.Hook);
            else if(level==3&&d>6.2f&&lastOffense!=Hunt.Bound)StartOffense(Hunt.Bound);
            else if(level!=2&&lastOffense==Hunt.Hammer&&beast.Intact>0&&d<=4.2f)
                StartOffense(Hunt.Hook);
            else StartOffense(Hunt.Hammer);
            return;
        }
        if(level==2){
            if(signature)StartOffense(Hunt.Sky);
            else if(choice==4&&d<5.4f)StartOffense(Hunt.Bound);
            else if(choice==2||choice==5||beast.Intact==0&&lastOffense==Hunt.Hammer)
                StartOffense(lastOffense==Hunt.Toll?Hunt.Hammer:Hunt.Toll);
            else if(choice==3||beast.Intact==0||lastOffense==Hunt.Hook)StartOffense(Hunt.Hammer);
            else StartOffense(Hunt.Hook);
        }else if(level==3){
            if(signature)StartOffense(Hunt.Sky);
            else if(d>6.2f||choice==4&&d>3.9f||d>=4.75f&&lastOffense==Hunt.Hammer){
                if(lastOffense==Hunt.Bound||lastOffense==Hunt.Sky)StartOffense(Hunt.Hammer);
                else StartOffense(Hunt.Bound);
            }
            else if((choice==2||choice==5||lastOffense==Hunt.Hammer)&&d<4.75f)
                StartOffense(lastOffense==Hunt.Toll?Hunt.Hammer:Hunt.Toll);
            else if(choice==1||beast.Intact==0||d>4.27f||lastOffense==Hunt.Hook)StartOffense(Hunt.Hammer);
            else StartOffense(Hunt.Hook);
        }else{
            if(signature)StartOffense(Hunt.Sky);
            else if(d>6.44f||beast.Intact==0){
                if(lastOffense==Hunt.Bound||lastOffense==Hunt.Sky)StartOffense(Hunt.Toll);
                else StartOffense(Hunt.Bound);
            }
            else if(pattern==1&&d<4.4f&&bhp<Health*.97f)StartOffense(Hunt.Hook);
            else if(lastOffense!=Hunt.Toll&&(choice==1||choice==4||lastOffense==Hunt.Hammer&&d>4.84f))
                StartOffense(Hunt.Toll);
            else if(lastOffense!=Hunt.Hammer&&(choice==0||choice==3||d>4.84f))StartOffense(Hunt.Hammer);
            else if(lastOffense==Hunt.Hook)StartOffense(Hunt.Hammer);
            else StartOffense(Hunt.Hook);
        }
    }

    // Walkers start strikes after BossMove. Reserve their shared initiation
    // timer, never cancel a committed swing. The longest wind-up is .73s and
    // light-hit invulnerability lasts .572s, plus one slow display frame.
    void SpaceStrikes(int level,float dt){
        if(!engaged||mode!=Mode.Play)return;
        float first,last;
        switch(m.act){
            case Hunt.Walk:
                float near=level==2?8.2f:4.2f;
                float end=!routing&&Range<near+.9f?Min(huntDuration,level==2?1.08f:.73f):huntDuration;
                if(end-huntTime>.46f&&stall<.16f)return;
                break;
            case Hunt.Down:
                if(huntTime>2.2f)return;
                break;
            case Hunt.Sky:case Hunt.Bound:case Hunt.Toll:case Hunt.Hammer:case Hunt.Hook:
                if(level==1)first=last=m.act==Hunt.Hook?SweepHit:m.act==Hunt.Sky?DiveHit:m.act==Hunt.Bound?LeapHit:BellHit;
                else if(level==2){
                    if(m.act==Hunt.Bound)return;
                    first=m.act==Hunt.Hook?OrbHit:m.act==Hunt.Toll?FrostHit:HailHit;
                    last=first+(m.act==Hunt.Hammer||m.act==Hunt.Sky?2*VolleyGap:0);
                }else if(m.act==Hunt.Bound||m.act==Hunt.Sky){
                    first=RushLaunch;last=RushEnd;
                }else{
                    first=m.act==Hunt.Hook?SweepHit:m.act==Hunt.Toll?NestNova:ThornHit;
                    last=first+(m.act==Hunt.Hammer?2*VolleyGap:0);
                }
                if((first-m.u)*huntDuration>1.46f||(m.u-last)*huntDuration>.28f)return;
                break;
            default:return;
        }
        walkerBeat=Max(walkerBeat,dt+.08f);
    }

    void BossMove(float dt){
        if(test&&enemyReview!=null)enemyReview.afterRecovery=hp;
        if(!engaged&&mode==Mode.Play&&(Range<8.76f||elapsed>5.85f||hp<Full||bhp<Health))engaged=true;
        if(mode==Mode.Lost){
            m.speed=0;m.open=false;showLanding=false;
            ClearFrost();HideBossSpells();
            m.u=Clamp01(huntTime/Max(.01f,huntDuration));
            huntTime+=dt;
            beast.root.position=Vector3.MoveTowards(Boss,XZ(Boss),dt*8f);
            if(m.u>=1&&m.act!=Hunt.Watch)SetHunt(Hunt.Watch,2);
            beast.Animate(m,dt);return;
        }
        int level=Chapter.Level;
        if(dusk&&!second&&!finishing&&hp>0&&bhp>0&&!m.exposed&&Boss.y<.15f&&
            (m.u>.378f||m.act==Hunt.Walk||m.act==Hunt.Watch))PickAttack();
        if(m.act==Hunt.Watch&&engaged)SetHunt(Hunt.Howl,1.95f);
        oldM=m.u;huntTime+=dt;
        float u=m.u=Clamp01(huntTime/Max(.001f,huntDuration));
        m.fury=Lerp(m.fury,second?1:0,Dmp(1.38f,dt));
        m.impact=Lerp(m.impact,0,Dmp(7.7f,dt));
        m.turnHit=Lerp(m.turnHit,0,Dmp(7.7f,dt));
        m.jawHit=Lerp(m.jawHit,0,Dmp(6.7f,dt));
        bool wasOpen=m.open;
        float opening=OpenWindow(level,u);
        m.open=opening>0;
        if(wasOpen&&!m.open)ClearBossPrompt();
        float darkness=second?(level==1?.63f:level==2?.20f:.36f):0;
        if(m.act==Hunt.Sky)darkness+=level==1?.33f:.15f;
        Fresco.dark=Lerp(Fresco.dark,darkness,Dmp(1.18f,dt));
        if(act==Act.Rage&&h.u>.22f&&h.u<.62f)Fresco.dark=Max(.91f,Fresco.dark);
        Vector3 p=Boss;
        Vector3 toward=XZ(Me-p).normalized;
        float rate=0;
        m.speed=0;
        float distance=Range;
        float pace=second?1.14f:1;
        showLanding=false;
        switch(m.act){
            case Hunt.Watch:rate=8;break;
            case Hunt.Walk:{
                rate=level==3?164:132;
                float adv=distance>(level==2?7.3f:4.21f)?1:distance<(level==2?4.8f:2.64f)?-.41f:0;
                var strafe=beast.Right*(distance>7?.092f:level==2?.84f:.63f)*m.side;
                bool detour=HuntDetour(p,dt,out var way);
                var dir=detour?way:toward*adv+strafe;
                var desired=p+dir*((level==3?2.82f:2.246f)*pace*dt);
                var pos=limit(desired,1.55f);
                if(Vector3.Dot(pos-p,desired-p)<.1f*(desired-p).sqrMagnitude&&adv>0){
                    stall+=dt;
                    pos=limit(p+beast.Right*m.side*dt*1.72f,1.55f);
                }else stall=0;
                p=pos;m.speed=(p-Boss).magnitude/Max(.001f,dt);
                if(stall>.32f)routeHold=0;
                if(detour){
                    float patience=crossingRow?4.2f:2.64f;
                    huntDuration=Max(huntDuration,Min(patience,huntTime+.54f));
                }
                if(!detour&&distance<(level==2?8.2f:4.2f)&&huntTime>(level==2?1.08f:.73f))huntTime=huntDuration;
                break;
            }
            case Hunt.Howl:
                rate=61;
                if(BossCross(.29f)){Cue(level==2?Sound.Charge:Sound.Land,XZ(p),.93f);Kick(.331f);}
                break;
            case Hunt.Wrath:
                p-=beast.Front*(S(.17f,.68f,u)-S(.17f,.68f,oldM))*2.41f;
                p=limit(p,1.31f);
                if(BossCross(.336f)){
                    Cue(level==1?Sound.Burst:Sound.Charge,beast.Core,1.32f);Kick(.67f,1.8f);Fresco.thunder=.76f;
                    Cue(Sound.Ring,beast.Heart,1.15f);
                    if(level!=1)SpellBurst(XZ(beast.Core),2.88f,level==2?IceLight:NestLight);
                }
                rate=56;break;
            case Hunt.Stun:case Hunt.Down:case Hunt.Die:{
                p.y=flyHeight*(1-Ease(u/.169f));
                if(m.act==Hunt.Down&&!finishing)rate=91;
                if(BossCross(.17f)){
                    Cue(Sound.Land,XZ(beast.Mask),m.act==Hunt.Die?1.89f:1.253f);
                    Kick(m.act==Hunt.Die?.78f:.481f);
                    Fresco.Wave(beast.Core,1.428f);
                }
                break;
            }
            default:
                if(level==1)rate=MorokAttack(ref p,u,distance);
                else if(level==2)rate=WinterAttack(ref p,u);
                else rate=NestAttack(ref p,u);
                break;
        }
        bool charge=level==3&&(m.act==Hunt.Sky||m.act==Hunt.Bound);
        bool committed=charge&&u>=RushLock&&u<.79f;
        if(committed||level==3&&m.act==Hunt.Hammer&&u>=.19f)toward=castAxis;
        if(!m.exposed&&p.y<.34f&&m.act!=Hunt.Die&&!committed&&XZ(p-Me).sqrMagnitude<Sqr(2.32f))
            p=limit(Nave.Avoid(p,Me,2.32f),1.32f);
        float pre=Az(beast.Front);
        float angle=MoveTowardsAngle(pre,Az(toward),rate*dt);
        m.turn=DeltaAngle(pre,angle)/Max(.001f,dt);
        p=Benches(p,1.36f,true,beast.Front);
        beast.root.SetPositionAndRotation(p,Q(0,angle));
        beast.Animate(m,dt);
        if(level!=1)m.high=0;
        // Allow for the muzzle event plus two capped ticks: HUD before
        // combat, and sampling the release on the next simulation boundary.
        const float shotLead=.551f*.182f+2*.048f;
        if(hints&&m.open&&!wasOpen&&opening>shotLead){
            string prompt=shots<=0?(level==1?"Колокол открыт":level==2?"Кристалл открыт":"Ядро открыто"):
                level==1?"Выстрели в колокол   [ Q ]":level==2?"Разбей кристалл   [ Q ]":"Открыто ядро   [ Q ]";
            PromptBoss(prompt,Min(1.34f,opening-shotLead));
        }

        // Resolve against the very same anchors and clock that drive the effects.
        // Receive may interrupt the hunt with a parry or the player's death.
        if(!won&&!finishing){
            if(level==2){
                TickFrost(dt);
                ResolveWinter(u);
            }else if(level==3)ResolveNest(u);
            else ResolveMorok(u);
        }
        SpaceStrikes(level,dt);
        DrawBossSpells(level);
        for(int i=0;i<2;i++)if((beast.footfalls&(1<<i))!=0)Step(XZ(beast.Foot(i)),7+i,1.34f);
        if(huntTime>=huntDuration&&!won&&engaged&&!finishing&&mode==Mode.Play){
            switch(m.act){
                case Hunt.Watch:case Hunt.Die:break;
                case Hunt.Walk:PickAttack();break;
                case Hunt.Wrath:
                    skyIntro=level==1;
                    SetHunt(Hunt.Sky,level==1?4.892f:level==2?4.8f:3.95f);break;
                case Hunt.Down:
                    executeReady=false;
                    SetHunt(Hunt.Walk,1.92f);break;
                case Hunt.Howl:SetHunt(Hunt.Walk,Range<4.6f?.48f:level==2?1.46f:2.95f);break;
                case Hunt.Stun:
                    if(!second&&bhp<=Health*.52f)PickAttack();
                    else SetHunt(Hunt.Walk,Range<6?.48f:.91f);
                    break;
                default:
                    if(!second&&bhp<=Health*.52f)PickAttack();
                    else SetHunt(Hunt.Walk,Range>6?1.68f:rnd(1.24f,1.86f)/pace);
                    break;
            }
        }
    }

    float MorokAttack(ref Vector3 p,float u,float distance){
        if(m.act==Hunt.Sky||m.act==Hunt.Bound){
            bool fly=m.act==Hunt.Sky;
            float launch=fly?.114f:.177f;
            float stop=fly?DiveHit:LeapHit;
            float travel=S(launch,stop,u);
            float track=fly?.372f:.185f;
            showLanding=u>=launch&&u<stop;
            if(u<track||BossCross(track)){
                // The old 1.67m landing was inside the player's 2.86m exclusion
                // radius, shoving the camera out of the marker before impact.
                castAxis=XZ(Me-airBase).normalized;
                if(castAxis.sqrMagnitude<.5f)castAxis=beast.Front;
                landing=XZ(limit(Me-castAxis*2.91f,1.54f));
                if(BossCross(track)){
                    var line=landing-airBase;
                    float length=line.magnitude;
                    if(length>.1f&&Physics.SphereCast(airBase+Y(1.47f),1.18f,line/length,
                        out var wall,length,1<<P.Column,QueryTriggerInteraction.Ignore))
                        landing=airBase+line*(Max(0,wall.distance-.06f)/length);
                }
                AimOnFloor=XZ(limit(landing+castAxis*2.91f,.16f));
            }
            float rise=fly?S(.122f,.359f,u)*S(.752f,.555f,u):Sin(travel*PI);
            p=VL(airBase,landing,travel)+Y((fly?5.281f:2.346f)*rise);
            if(BossCross(launch)){Cue(Sound.Fly,beast.Core,1.2f);Cue(Sound.Land,Boss,1.1f);}
            if(fly&&BossCross(.368f))Cue(Sound.Fly,beast.Core,1.36f);
            if(fly&&BossCross(.557f))Cue(Sound.Whoosh,beast.Core,1.54f);
            markRadius=fly?4.12f:2.8f;
            return u<track?126:0;
        }
        bool hook=m.act==Hunt.Hook;
        if(!hook&&BossCross(.108f))Cue(m.act==Hunt.Toll?Sound.Ring:Sound.Charge,beast.Heart,.64f);
        if(BossCross(hook?.364f:.517f))Cue(Sound.Whoosh,beast.Core,1.06f);
        float from=hook?.269f:.12f,end=hook?.593f:.365f;
        p+=beast.Front*(S(from,end,u)-S(from,end,oldM))*Min(1.07f,Max(0,distance-3));
        p=limit(p,1.56f);
        return u<(hook?.245f:.344f)?112:0;
    }
    void ResolveMorok(float u){
        if(m.act==Hunt.Hook){ResolveSweep(13.5f);return;}
        if(m.act==Hunt.Bound||m.act==Hunt.Sky){
            bool fly=m.act==Hunt.Sky;
            if(fly&&hints&&shots>0&&!wingHint&&m.high>.48f&&u<.52f&&(skyIntro||u>.19f)){
                wingHint=true;
                PromptBoss("Сбей Морока   •   Выстрел в крыло   [ Q ]",Min(1.58f,(.635f-u)*huntDuration));
            }
            if(BossCross(fly?DiveHit:LeapHit)){
                skyIntro=false;
                Quake(AimOnFloor,markRadius,fly?23:16);
            }
            return;
        }
        if(m.act!=Hunt.Toll&&m.act!=Hunt.Hammer)return;
        bool heavy=m.act==Hunt.Hammer;
        showLanding=u>.155f&&u<BellHit;
        if(farBell){
            if(u<.295f||BossCross(.295f))AimOnFloor=XZ(Me);
        }else if(u<.365f||BossCross(.365f))AimOnFloor=XZ(Boss+beast.Front*3.46f);
        markRadius=heavy?3.48f:2.31f;
        if(BossCross(BellHit)){
            if(beast.Intact==0){
                Cue(Sound.Ring,beast.Heart,1.08f);
                RingFX(AimOnFloor,3.12f,.488f,0xff842a,2.1f);
                Fresco.thunder=.251f;
            }
            Quake(AimOnFloor,markRadius,(heavy?21:17)*(beast.Intact==1?.764f:beast.Intact==0?.58f:1));
        }
    }
    void ResolveSweep(float damage){
        float lockAt=Chapter.Level==1?.245f:.226f;
        if(m.u<lockAt||BossCross(lockAt)){
            castAxis=beast.Front;
            AimOnFloor=XZ(Boss);
            if(Chapter.Level==1)
                AimOnFloor=limit(AimOnFloor+castAxis*Clamp(Range-3,0,1.07f)*.49f,1.56f);
        }
        if(!BossCross(SweepHit)||struck||beast.lost[m.side<0?0:1])return;
        struck=true;
        var delta=XZ(Me-AimOnFloor);
        if(delta.sqrMagnitude<=Sqr(SweepReach)&&Vector3.Dot(delta.normalized,castAxis)>=SweepCos
            &&!HuntBlocked(Boss,Me,.14f))
            BossContact(damage);
    }
    // Optional probe-only diagnostics report the contact itself, before
    // regeneration and weak-point healing can hide it on the final screen.
    void BossContact(float damage){
        if(!test||(!traceHunts&&enemyReview==null)){Receive(damage,Boss,true);return;}
        float prior=hp,safe=mercy;
        Hunt source=m.act;
        Receive(damage,Boss,true);
        enemyReview?.Contact(source,prior-hp,elapsed);
        if(traceHunts)Debug.Log($"FOES {elapsed:F2} contact={source} damage={prior-hp:F2} hp={hp:F2} guard={act==Act.Guard} mercy={safe:F2} god={god} arms={beast.Intact}");
    }
    void Quake(Vector3 point,float radius,float damage){
        if(struck)return;
        struck=true;
        float d=XZ(point-Me).magnitude;
        Kick(Clamp(1.061f-d*.081f,.183f,1),2.35f);
        Cue(Sound.Slam,point,radius/3);
        foreach(int s in Both)Fresco.Wave(point+beast.Right*s*.87f,1.68f);
        if(d<=radius)BossContact(damage);
        Debris(point,U,radius*.65f);
    }

    // IZMOR. The orb strikes only at its marked endpoint. Its returning chain
    // and the falling fragments are harmless. The frost field slows, never roots.
    float WinterAttack(ref Vector3 p,float u){
        bool sky=m.act==Hunt.Sky;
        if(sky||m.act==Hunt.Bound){
            float lift=sky?.13f:.20f, end=sky?.76f:.66f;
            float t=S(lift,end,u);
            p=limit(VL(airBase,landing,t),1.38f)+Y((sky?2.16f:.77f)*Sin(PI*t));
            if(BossCross(lift))Cue(Sound.Whoosh,beast.Core,1.11f);
            if(!sky)return 98;
        }
        if(BossCross(.10f))Cue(Sound.Charge,beast.Heart,.86f);
        if(m.act==Hunt.Hook){
            if(BossCross(.25f)){
                AimOnFloor=XZ(Me);
                Vector3 origin=WinterPalm(),ray=AimOnFloor+Y(.66f)-origin;
                float length=ray.magnitude;
                if(length>.1f&&Physics.SphereCast(origin,.46f,ray/length,out var wall,length,StageMask,QueryTriggerInteraction.Ignore))
                    AimOnFloor=XZ(origin+ray*(wall.distance/length));
            }
            if(BossCross(OrbRelease))SoundAt(Sound.Throw,beast.Core,.72f);
            markRadius=second?1.84f:1.64f;
            return u<.25f?130:0;
        }
        if(m.act==Hunt.Toll){
            if(u<.28f||BossCross(.28f))AimOnFloor=XZ(Me);
            markRadius=second?3.21f:2.86f;
            if(BossCross(.53f))Cue(Sound.Whoosh,AimOnFloor,.87f);
            return u<.30f?130:0;
        }
        // Three seals in a line, then a triangular spread during ascension.
        if(BossCross(.22f)){
            var axis=XZ(Me-p).normalized;
            var side=Vector3.Cross(U,axis)*m.side;
            var center=XZ(Me);
            castMarks[0]=center;
            for(int i=1;i<3;i++){
                var offset=(i==1?side:-side)*(sky?3.27f:3.19f)+(sky?axis*1.78f:O);
                // Fold blocked outer seals around the centre, never stack them
                // on the player's circle at the wall or on a previous seal.
                float best=-1;
                for(int j=0;j<8;j++){
                    var candidate=XZ(limit(center+Q(0,j*45)*offset,.37f));
                    float clearance=(candidate-center).sqrMagnitude;
                    if(i==2)clearance=Min(clearance,(candidate-castMarks[1]).sqrMagnitude);
                    if(clearance>best){castMarks[i]=candidate;best=clearance;}
                    if(clearance>=offset.sqrMagnitude*.96f)break;
                }
            }
        }
        markRadius=sky?1.83f:1.55f;
        return u<.34f?98:0;
    }
    Vector3 CrownPoint(int i){
        float wing=i==0?0:i==1?m.side:-m.side;
        return beast.Core+beast.Right*(wing*2.43f)+Y(i==0?1.86f:.64f)+beast.Front*.47f;
    }
    void ResolveWinter(float u){
        if(m.act==Hunt.Hook){
            if(BossCross(OrbRelease))chainOrigin=WinterPalm();
            if(BossCross(OrbHit))IceImpact(AimOnFloor,markRadius,16);
            return;
        }
        if(m.act==Hunt.Toll&&BossCross(FrostHit)){
            frostCenter=AimOnFloor;frostSize=markRadius;
            frostLife=second?3.1f:2.46f;
            IceImpact(frostCenter,frostSize,18);
            return;
        }
        if(m.act!=Hunt.Hammer&&m.act!=Hunt.Sky)return;
        float first=HailHit;
        for(int i=0;i<3;i++){
            float hit=first+VolleyGap*i;
            bool crown=m.act==Hunt.Sky;
            if(BossCross(hit-(crown?CrownFlight:.11f))){
                hailFrom[i]=crown?CrownPoint(i):castMarks[i]+Y(5.77f);
                Cue(Sound.Whoosh,hailFrom[i],.65f);
            }
            if(BossCross(hit)){IceImpact(castMarks[i],markRadius,19);return;}
        }
    }

    Vector3 WinterPalm()=>beast.Intact==0?beast.Heart:beast.Claw(m.side<0?0:1);
    void IceImpact(Vector3 point,float radius,float damage){
        SpellBurst(point,radius,IceLight);
        SoundAt(Sound.Crack,point,.92f);
        Fresco.Wave(point,.8f);
        float d=XZ(point-Me).magnitude;
        Kick(Clamp01(1-d/10)*.41f);
        if(struck||d>radius)return;
        struck=true;
        bool protectedHit=mercy>0;
        bool guarded=act==Act.Guard&&Facing(Boss)>-.15f;
        BossContact(damage);
        if(m.exposed||mode!=Mode.Play||hp<=0)return;
        if(!protectedHit&&!guarded&&!raging){
            frozen=1.68f;
            if(hints)Say(FrostPrompt,1.56f);
        }else frostGrace=.81f;
    }
    const string FrostPrompt="Приморозка   •   Уворот расколет лёд";
    void ClearFrost(){
        frostLife=frozen=frostGrace=0;
        if(notice==FrostPrompt)noticeTime=0;
    }
    void TickFrost(float dt){
        if(frozen<=0&&frostLife<=0){frostGrace=0;return;}
        frostLife=Max(0,frostLife-dt);
        frostGrace=Max(0,frostGrace-dt);
        frozen=Max(0,frozen-dt);
        if(rolling||raging){
            if(frozen>0)SpellBurst(Me,.62f,IceLight);
            frozen=0;frostGrace=.8f;
        }
        if(frostLife>0&&frostGrace<=0&&mercy<=0&&XZ(Me-frostCenter).sqrMagnitude<Sqr(frostSize))
            frozen=Max(frozen,.36f);
        if(frozen<=0&&notice==FrostPrompt)noticeTime=0;
        // Handle() will blend movement towards input after this. Never cancel a
        // dodge, recoil, parry or attack. The drag scales with simulation time.
        if(frozen>0)velocity*=Exp(-18*dt*Clamp01(frozen/.31f));
    }

    // THE NEST. Every dash uses a straight path, fixed while the beast crouches.
    // Constrain the endpoint once, so a charge cannot bend around a pillar.
    const float RushRadius=1.18f, RushLead=2.14f;
    float NestAttack(ref Vector3 p,float u){
        switch(m.act){
            case Hunt.Hook:
                // The old selection limit (4.27) left only 5 cm inside the
                // arc. Take up a little slack before, never after, the lock.
                if(oldM<.217f&&Range>3.56f){
                    float advance=(S(.028f,.217f,u)-S(.028f,.217f,oldM))*Min(.43f,Range-3.56f);
                    p=limit(p+beast.Front*advance,1.41f);
                }
                if(BossCross(.13f))Cue(Sound.Charge,beast.Mask,.61f);
                if(BossCross(.366f))Cue(Sound.Whoosh,beast.Core,.94f);
                return u<.226f?144:0;
            case Hunt.Toll:
                if(BossCross(.083f))Cue(Sound.Steel,beast.Core,.62f,beast.Front);
                if(BossCross(.302f))Cue(Sound.Charge,beast.Heart,.9f);
                if(u<.30f||BossCross(.30f))AimOnFloor=XZ(p);
                markRadius=second?5.0f:4.54f;
                return u<.36f?85:0;
            case Hunt.Hammer:
                if(BossCross(.19f)){
                    castAxis=XZ(Me-p).normalized;
                    float first=Max(Range-2.27f,2.77f);
                    for(int i=0;i<3;i++)castMarks[i]=XZ(p)+castAxis*(first+i*2.28f);
                    Cue(Sound.Charge,beast.Core,.82f);
                }
                if(BossCross(.54f))Cue(Sound.Land,XZ(beast.Mask),.77f);
                markRadius=second?1.77f:1.55f;
                return u<.19f?166:u<.37f?195:0;
        }
        bool veil=m.act==Hunt.Sky;
        float wind=RushLock, spring=RushLaunch, stop=RushEnd;
        if(veil&&u<=wind){
            p=limit(VL(airBase,landing,S(.16f,wind,u)),1.44f);
            if(BossCross(.12f))Cue(Sound.Fly,beast.Core,.61f);
        }
        if(BossCross(wind)){
            attackStart=p;
            castAxis=XZ(Me-p).normalized;
            if(castAxis.sqrMagnitude<.5f)castAxis=beast.Front;
            float length=Clamp(Range-2.37f,0,veil?13.5f:10.4f);
            // ClampArena also knows about scenery that has no physics collider.
            float free=length;
            for(float travel=.5f;travel<=length+.5f;travel+=.5f){
                var testPoint=p+castAxis*Min(travel,length);
                if((limit(testPoint,1.33f)-testPoint).sqrMagnitude>.015f){
                    free=Max(0,travel-.5f);break;
                }
            }
            chargeTo=p+castAxis*free;
            Cue(Sound.Charge,beast.Mask,.76f);
        }
        if(BossCross(spring))Cue(Sound.Whoosh,beast.Core,1.24f);
        if(u>=spring&&oldM<stop&&!chargeStopped){
            var next=VL(attackStart,chargeTo,S(spring,stop,u));
            // Solve entry into the swept jaw capsule before moving the root.
            // Even a long frame cannot push the player through the beast.
            float step=Max(0,Vector3.Dot(next-p,castAxis));
            var relative=XZ(Me-p)-castAxis*RushLead;
            float forward=Vector3.Dot(relative,castAxis);
            float across2=Max(0,relative.sqrMagnitude-forward*forward);
            if(across2<=Sqr(RushRadius)){
                float half=Sqrt(Sqr(RushRadius)-across2);
                if(forward+half>=0&&forward-half<=step){
                    chargeStopped=true;
                    next=p+castAxis*Max(0,forward-half);
                }
            }
            p=next;
        }
        if(BossCross(stop))Cue(Sound.Land,XZ(p),.82f);
        return u<wind?192:u<spring?260:u>stop+.11f?53:0;
    }
    void ResolveNest(float u){
        if(m.act==Hunt.Hook){ResolveSweep(15);return;}
        if(m.act==Hunt.Toll&&BossCross(NestNova)){
            SpikeImpact(AimOnFloor,markRadius,22);
            return;
        }
        if(m.act==Hunt.Hammer){
            for(int i=0;i<3;i++)if(BossCross(ThornHit+VolleyGap*i)){
                SpikeImpact(castMarks[i],markRadius,17);return;
            }
        }
        if(m.act!=Hunt.Bound&&m.act!=Hunt.Sky)return;
        bool veil=m.act==Hunt.Sky;
        if(chargeStopped&&!struck){
            struck=true;
            Cue(Sound.Land,XZ(beast.Mask),.79f);
            if(!HuntBlocked(Boss,Me,.14f))BossContact(veil?22:18);
        }
    }
    void SpikeImpact(Vector3 point,float radius,float damage){
        SpellBurst(point,radius,NestLight);
        SoundAt(Sound.Slam,point,.81f);
        Fresco.Wave(point,1.04f);
        Debris(point,U,radius*.35f);
        float d=XZ(point-Me).magnitude;
        Kick(Clamp01(1-d/11)*.47f);
        if(struck||d>radius)return;
        struck=true;
        BossContact(damage);
    }
}
