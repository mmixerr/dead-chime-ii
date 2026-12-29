using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Null outside this one synchronous solo audit. Measuring immediately after
    // Receive keeps a bite, a block and passive healing out of the boss total.
    EnemySample enemyReview;
    sealed class EnemySample
    {
        const int Count=(int)Hunt.Die+1;
        public readonly int[] entries=new int[Count],hits=new int[Count];
        public readonly float[] seconds=new float[Count],loss=new float[Count];
        public float afterRecovery,start,time,bossLoss,otherLoss,recovered,open,low=Full,first=-1;
        public float walked,stall,maxStall,highest;
        public int contacts,landed,completed,entryContacts;
        public float entryDistance,commitDistance;
        public Vector3 entryPlayer;
        public Hunt previous=(Hunt)(-1);

        public void Contact(Hunt source,float damage,float now){
            contacts++;
            if(damage<=0)return;
            if(first<0)first=now-start;
            landed++;bossLoss+=damage;
            hits[(int)source]++;loss[(int)source]+=damage;
        }

        public string States(){
            var s=new StringBuilder();
            for(int i=0;i<Count;i++){
                if(entries[i]==0)continue;
                if(s.Length>0)s.Append(',');
                s.Append((Hunt)i).Append('/').Append(entries[i]).Append('/')
                    .Append(seconds[i].ToString("F2",System.Globalization.CultureInfo.InvariantCulture))
                    .Append('/').Append(hits[i]).Append('/')
                    .Append(loss[i].ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            }
            return s.ToString();
        }
    }

    static void EnemyLog(System.FormattableString line){
        Debug.Log("AUDIT ENEMY "+System.FormattableString.Invariant(line));
    }

    // One ordinary gameplay tick. No Unity Update recursion, input polling,
    // rendering or changes to the driver's time step, scene or mode.
    void EnemyFrame(Command input,float dt){
        var s=enemyReview;
        Hunt state=m.act;
        var origin=Boss;
        float startHP=hp,startDamage=s.bossLoss,age=elapsed;
        if(s.previous!=state){
            s.entries[(int)state]++;
            s.previous=state;
            s.entryPlayer=Me;s.entryDistance=Range;s.commitDistance=-1;
            s.entryContacts=s.contacts;
        }
        if(s.time==0)s.start=age;
        DoTick(input,dt);
        float span=elapsed-age;
        s.time=elapsed-s.start;
        s.seconds[(int)state]+=span;
        // BossMove samples immediately after Countdown so that healing on
        // the very frame of a walker contact cannot hide part of that bite.
        s.otherLoss+=Max(0,s.afterRecovery-hp-(s.bossLoss-startDamage));
        s.recovered+=Max(0,s.afterRecovery-startHP);
        s.low=Min(s.low,hp);
        s.highest=Max(s.highest,Boss.y);
        if(m.open)s.open+=span;
        float move=XZ(Boss-origin).magnitude;
        s.walked+=move;
        s.stall=state==Hunt.Walk&&move<span*.08f?s.stall+span:0;
        s.maxStall=Max(s.maxStall,s.stall);
        if(state==Hunt.Hook&&Chapter.Level!=2&&m.act==state&&BossCross(SweepHit))s.commitDistance=Range;
        if(m.act==Hunt.Walk&&state>=Hunt.Hook&&state<=Hunt.Sky){
            s.completed++;
            if(s.contacts==s.entryContacts&&input.move==Vector2.zero&&
                !(state==Hunt.Bound&&Chapter.Level==2)&&XZ(Me-s.entryPlayer).sqrMagnitude<4){
                bool blocked=HuntBlocked(Boss,Me,.14f);
                EnemyLog($"level={Chapter.Level} miss={state} startRange={s.entryDistance:F2} sweepRange={s.commitDistance:F2} endRange={Range:F2} targetShift={XZ(Me-s.entryPlayer).magnitude:F2} column={blocked}");
            }
        }
        float numbers=Boss.sqrMagnitude+Me.sqrMagnitude+hp;
        if(mode!=Mode.Play||span<=0||float.IsNaN(numbers)||float.IsInfinity(numbers))
            throw new System.InvalidOperationException("Enemy audit lost the active combat step");
    }

    // Independent fixtures, each starting on level ground with no movement,
    // temporary immunity or residual frost from the last cast.
    void EnemyFixture(Vector3 from,Vector3 player,bool phaseTwo){
        second=phaseTwo;engaged=true;
        answerStun=skyIntro=dusk=false;
        frozen=frostLife=frostGrace=slow=hitStop=mercy=boost=0;
        velocity=recoil=O;
        hp=Full;bhp=second?.45f*Health:Health;
        healCD=0;entry=0;
        lastOffense=Hunt.Watch;sequence=pattern=attacksAfterSky=0;
        m.side=1;
        var heading=Az(player-from);
        azimuth=Az(from-player);
        beast.root.SetPositionAndRotation(from,Q(0,heading));
        knight.root.SetPositionAndRotation(player,Q(0,heading+180));
        Begin(Act.Rest,1);
        RefreshZones();
        enemyReview=new EnemySample();
    }

    [UnityEngine.Scripting.Preserve]
    public void VerifyPredator(){
        if(!test||mode!=Mode.Play||god||finishing||enemyReview!=null)
            throw new System.InvalidOperationException("Enemy audit requires a fresh solo probe after BeginPlay");
        int level=Chapter.Level;
        int errors=0,checks=0;
        void Require(bool expected,string reason){
            checks++;
            if(expected)return;
            errors++;
            EnemyLog($"level={level} fail={reason} state={m.act} u={m.u:F3} range={Range:F2} hp={hp:F2}");
        }
        var original=Boss;var playerStart=Me;
        var random=Random.state;
        float firstWave=nextWave,beat=walkerBeat;

        // Measure the real clip, hit test and Receive result. Only the choice
        // of action is prescribed. A separate set of runs lets the AI choose.
        void Cast(Hunt attack,bool late,bool escape=false){
            bool travel=attack==Hunt.Bound||attack==Hunt.Sky;
            bool retreat=level==2&&attack==Hunt.Bound;
            float distance=travel&&!retreat?9.25f:3.38f;
            EnemyFixture(Z(-2),Z(-2-distance),late);
            StartOffense(attack);
            var s=enemyReview;
            float durationHere=huntDuration;
            bool move=false;
            for(int i=0;i<330&&m.act==attack;i++){
                // Run across the centre aisle only after the actual aim lock.
                if(escape&&m.u>=(level==1?.365f:level==2?.28f:.19f))move=true;
                var k=move&&Abs(Me.x)<4.4f?new Command{move=Vector2.right,rush=true}:default;
                EnemyFrame(k,1f/60);
            }
            bool hit=!(escape||retreat);
            EnemyLog($"level={level} cast={attack} phase={(late?2:1)} run={escape} duration={durationHere:F3} contacts={s.contacts} hits={s.landed} damage={s.bossLoss:F2} first={s.first:F3} open={s.open:F2} path={s.walked:F2} height={s.highest:F2}");
            Require(s.completed==1&&Abs(durationHere-s.time)<.034f,"cast-duration");
            Require(s.landed==(hit?1:0)&&s.contacts==(hit?1:0),"cast-contact");
            Require(Abs(Full-hp-s.bossLoss)<.01f,"cast-health");
            if(hit)Require(s.first>=.5f&&s.time-s.first>.34f,"cast-recovery");
            if(retreat)Require(s.walked>1.5f,"lich-retreat");
            if(attack==Hunt.Toll||attack==Hunt.Sky&&level!=1)Require(s.open>.65f,"weak-point");
            if(attack==Hunt.Sky&&level!=3)Require(s.highest>1.5f,"ascent");
        }

        void Obstacle(Vector3 origin,Vector3 target){
            EnemyFixture(origin,target,false);
            var s=enemyReview;
            float initial=Range,minGap=99,sideTravel=0,clearAt=-1;
            bool blocked=HuntBlocked(Boss,Me,.63f);
            // Give the normal steering code time to get through the passage
            // without a ranged cast terminating the movement sample.
            SetHunt(Hunt.Walk,5.5f);
            for(int i=0;i<180&&m.act==Hunt.Walk;i++){
                EnemyFrame(default,1f/30);
                sideTravel=Max(sideTravel,Abs(Boss.z-origin.z));
                foreach(var post in Nave.columns)minGap=Min(minGap,XZ(Boss-post).magnitude-.766f);
                foreach(var bowl in Nave.sconces)minGap=Min(minGap,XZ(Boss-bowl).magnitude-.646f);
                if(clearAt<0&&!HuntBlocked(Boss,Me,.63f))clearAt=s.time;
            }
            EnemyLog($"level={level} routeFromX={origin.x:F2} routeFromZ={origin.z:F2} blocked={blocked} clearAt={clearAt:F2} startRange={initial:F2} endRange={Range:F2} lateral={sideTravel:F2} path={s.walked:F2} gap={minGap:F2} stalled={s.maxStall:F2}");
            Require(blocked&&clearAt>=0&&!HuntBlocked(Boss,Me,.63f),"column-sight");
            Require(minGap>1.25f&&sideTravel>1&&initial-Range>1,"column-detour");
            Require(s.maxStall<.85f,"column-stall");
        }

        // Two independent player-health windows. Do not prescribe boss moves,
        // alter health mid-window, suppress walkers, or stand in for Receive.
        void Cycle(bool late){
            if(late){
                hp=Full;
                bhp=Health*.51f;dusk=true;
                enemyReview=new EnemySample();
            }
            var s=enemyReview;
            int attacks=0;
            while(s.time<48&&s.completed<6&&hp>28)EnemyFrame(default,1f/30);
            for(int j=(int)Hunt.Hook;j<=(int)Hunt.Sky;j++)if(s.entries[j]>0)attacks++;
            EnemyLog($"level={level} idle phase={(late?2:1)} seconds={s.time:F2} completed={s.completed} unique={attacks} contacts={s.contacts} hits={s.landed} bossDamage={s.bossLoss:F2} otherLoss={s.otherLoss:F2} healing={s.recovered:F2} minHP={s.low:F2} endHP={hp:F2} first={s.first:F2} vulnerableSeconds={s.open:F2} path={s.walked:F2} stalled={s.maxStall:F2} states={s.States()}");
            Require(s.completed>=2&&attacks>=2,"attack-variety");
            Require(s.landed>0&&s.bossLoss>0,"idle-damage");
            Require(s.entries[(int)Hunt.Walk]>0&&second==late,"phase-walk");
            Require(Abs(Full-s.bossLoss-s.otherLoss+s.recovered-hp)<.05f,"idle-health");
            if(late)Require(s.entries[(int)Hunt.Wrath]==1&&s.entries[(int)Hunt.Sky]>0,"phase-transition");
            else Require(s.entries[(int)Hunt.Howl]==1&&s.entries[(int)Hunt.Sky]==0,"first-phase");
        }

        EnemyLog($"level={level} begin hp={hp:F2} god={god} stateFields=state/entries/seconds/hits/damage");
        try{
            // The very first wave must remain untouched until the natural run.
            nextWave=float.PositiveInfinity;
            for(int phase=1;phase<=2;phase++){
                Cast(Hunt.Hook,phase==2);
                Cast(Hunt.Toll,phase==2);
                Cast(Hunt.Hammer,phase==2);
                Cast(Hunt.Bound,phase==2);
                if(phase==2)Cast(Hunt.Sky,true);
            }
            Cast(level==2?Hunt.Toll:Hunt.Hammer,false,true);
            Obstacle(V(3.2f,0,-5),V(11.25f,0,-5));
            Obstacle(V(-11.25f,0,5),V(-3.2f,0,5));
            // Oblique sight line used to send the boss back to the same post.
            Obstacle(V(-10.5f,0,11),V(-2.4f,0,11));

            EnemyFixture(original,playerStart,false);
            nextWave=firstWave;walkerBeat=beat;
            Random.state=random;
            SetHunt(Hunt.Watch,1);
            Cycle(false);
            Cycle(true);
        }finally{
            enemyReview=null;
            if(float.IsPositiveInfinity(nextWave)){nextWave=firstWave;walkerBeat=beat;}
        }
        EnemyLog($"level={level} ok={errors==0} checks={checks} errors={errors}");
        if(errors>0)throw new System.InvalidOperationException("Enemy audit failed. See AUDIT ENEMY in the log.");
    }

    enum CounterInput { Shot, LastStand, WingRay, Judgement, AfterFrost, High, Far, Transition }

    // -audit Counters exercises the live gun and Rage actions. A separate
    // aligned wing ray tests the real pellet resolver without depending on
    // where the moving wing falls in the camera's field of view.
    [UnityEngine.Scripting.Preserve]
    public void VerifyCounters(){
        if(!test||mode!=Mode.Play||god||finishing||enemyReview!=null||!hand)
            throw new System.InvalidOperationException("Counter audit requires a fresh solo probe");
        int level=Chapter.Level,errors=0,cases=0;
        float firstWave=nextWave,beat=walkerBeat;
        bool oldLock=locked;
        const float dt=1f/60;

        void Run(Hunt attack,CounterInput input,float at){
            bool down=input==CounterInput.LastStand;
            bool shot=input==CounterInput.Shot||down,wing=input==CounterInput.WingRay;
            bool phaseShot=input==CounterInput.Shot&&attack==Hunt.Toll;
            bool high=input==CounterInput.High,far=input==CounterInput.Far;
            bool transition=input==CounterInput.Transition;
            bool lingering=input==CounterInput.AfterFrost;
            bool shouldStop=!(far||high||transition);
            float distance=far?16.1f:attack==Hunt.Sky||attack==Hunt.Bound?9.25f:5.1f;
            EnemyFixture(Z(-1),Z(-1-distance),attack==Hunt.Sky||transition||down);
            locked=true;shots=8;wrath=100;fireWait=shotBuffer=0;
            if(transition)SetHunt(Hunt.Wrath,2.61f);else StartOffense(attack);
            var s=enemyReview;
            var hold=new Command{aim=shot||wing};
            float durationHere=huntDuration;
            for(int i=0;i<300&&m.act==attack&&m.u<at;i++)EnemyFrame(hold,dt);
            int beforeBells=bells,priorContacts=s.contacts;
            bool ready=m.act==attack&&(!shot||m.open)&&(!wing||m.high>.48f)&&
                (!lingering||frostLife>0&&frozen>0);
            // Exercise the real crossing in Deal, not a direct change to
            // dusk/executeReady. The blast always clears more than one HP.
            if(phaseShot)bhp=Health*.52f+1;
            if(down)bhp=Health*.084f+1;
            float start=s.time,health=bhp;
            if(wing){
                int n=0;
                foreach(var z in zones){
                    if(z.mob!=null||z.part!=Part.Wing||!z.alive||z.sign<0||++n!=4)continue;
                    locked=false;aimSpot=z.point;
                    Shoot();break;
                }
            }else{
                var command=hold;
                command.shot=shot;command.fury=!shot;
                EnemyFrame(command,dt);
                while(s.time-start<(shot?.23f:.89f)&&!m.exposed)EnemyFrame(hold,dt);
            }
            bool stopped=m.exposed;
            float delay=s.time-start;
            bool fired=shot||wing?shots==7:boost>0;
            bool clean=!HasBossVisuals&&!showLanding&&!m.open&&m.high==0&&
                frostLife<=0&&frozen<=0&&bossPrompt==null&&(notice!=FrostPrompt||noticeTime<=0);
            bool ok=ready&&fired&&stopped==shouldStop;
            if(shot)ok&=bells==beforeBells+1;
            if(shouldStop){
                ok&=clean&&bhp<health&&m.act==(down?Hunt.Down:Hunt.Stun);
                if(phaseShot)ok&=dusk&&!second;
                if(down)ok&=executeReady;
                // Check contact attempts as well as HP: Rage itself gives a
                // short immunity and could otherwise mask an uncancelled cast.
                float until=Max(s.time+.48f,durationHere);
                if(phaseShot)until=Max(until,s.time+3);
                while(m.exposed&&s.time<until){
                    EnemyFrame(default,dt);
                    ok&=!HasBossVisuals&&!showLanding&&!m.open&&frozen<=0&&frostLife<=0;
                }
                ok&=s.contacts==priorContacts;
                if(phaseShot)ok&=second&&!dusk&&m.act==Hunt.Wrath;
                if(down)ok&=m.act==Hunt.Down&&executeReady;
            }else{
                ok&=m.act==attack;
                if(high)ok&=Boss.y>=4&&bhp==health;
                if(far)ok&=Range>=14&&bhp==health;
                if(transition){
                    ok&=bhp<health;
                    while(m.act==Hunt.Wrath&&s.time<3)EnemyFrame(default,dt);
                    ok&=m.act==Hunt.Sky;
                }
            }
            cases++;
            if(!ok)errors++;
            EnemyLog($"level={level} counter={input} cast={attack} ready={ready} fired={fired} stopped={stopped} cleared={clean} finalState={m.act} lateContacts={s.contacts-priorContacts} damage={health-bhp:F1} delay={delay:F3} ok={ok}");
        }

        try{
            nextWave=float.PositiveInfinity;
            Run(Hunt.Toll,CounterInput.Shot,level==3?.39f:.26f);
            Run(Hunt.Sky,level==1?CounterInput.WingRay:CounterInput.Shot,level==1?.35f:level==3?.4f:.27f);
            Run(Hunt.Hook,CounterInput.Judgement,level==2?.27f:.045f);
            Run(Hunt.Hammer,CounterInput.Judgement,.22f);
            Run(Hunt.Toll,CounterInput.Judgement,.23f);
            Run(Hunt.Bound,CounterInput.Judgement,.055f);
            Run(Hunt.Sky,CounterInput.Judgement,level==1?.04f:.2f);
            if(level==1)Run(Hunt.Sky,CounterInput.High,.25f);
            if(level==2)Run(Hunt.Toll,CounterInput.AfterFrost,.81f);
            Run(Hunt.Toll,CounterInput.Far,.21f);
            Run(Hunt.Wrath,CounterInput.Transition,.21f);
            Run(Hunt.Toll,CounterInput.LastStand,level==3?.39f:.26f);
        }finally{
            enemyReview=null;
            nextWave=firstWave;walkerBeat=beat;locked=oldLock;
        }
        EnemyLog($"level={level} counters={cases} errors={errors} ok={errors==0}");
        if(errors>0)throw new System.InvalidOperationException("Counter audit failed. See AUDIT ENEMY in the log.");
    }

    // Invoked only by JourneyReview.SoloCheck (-audit Foes). Run both
    // controls with real combat clocks and no player input or god mode.
    [UnityEngine.Scripting.Preserve]
    public void VerifyFoes(){
        if(!test||mode!=Mode.Play||god)throw new System.InvalidOperationException("Foes audit requires a live test without god mode");
        beast.root.SetPositionAndRotation(V(0,0,-4.9f),Q(0,180));
        knight.root.SetPositionAndRotation(V(0,0,-8.28f),I);
        engaged=true;
        float startHP=hp;
        SetHunt(Hunt.Hammer,2.86f);
        int first=0;
        for(int i=1;i<=138;i++){
            DoTick(default,1f/60);
            if(first==0&&hp<startHP)first=i;
        }
        if(first==0)throw new System.InvalidOperationException("No damage from stationary control");
        float after=hp;
        for(int i=0;i<2;i++){beast.ExtinguishOrb(i);beast.Sever(i);}
        StaggerBoss(2.43f);
        for(int i=0;i<24;i++)DoTick(default,1f/60);
        float recovery=huntTime;
        StaggerBoss(2.94f);
        if(huntTime<recovery||huntDuration>1.8f)throw new System.InvalidOperationException("Stun refreshed");
        for(int i=0;i<300&&hp>=after;i++)DoTick(default,1f/60);
        Debug.Log($"AUDIT ENEMY control level={Chapter.Level} firstFrame={first} hp={startHP:F2}/{after:F2}/{hp:F2} reply={m.act} arms={beast.Intact}");
        if(beast.Intact!=0||hp>=after||m.act!=Hunt.Hammer)
            throw new System.InvalidOperationException("Missing armless response");
    }
}
