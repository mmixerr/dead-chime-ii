using UnityEngine;
using static UnityEngine.Mathf;
using static R;
using Timer=System.Diagnostics.Stopwatch;

// A CPU sink for the same production vertices. No extra Unity objects, GPU
// uploads or changes to the enabled state of the scene's renderers.
sealed partial class FXBatch<T> where T:struct
{
    internal int ReviewCount {get;private set;}
    internal int ReviewUploads {get;private set;}
    readonly int reviewStride,reviewIndices;
    internal FXBatch(FXBatch<T> source,int stride,int indices){
        if(!source.mesh||!source.renderer||!source.renderer.sharedMaterial||
           !source.renderer.sharedMaterial.shader||!source.renderer.sharedMaterial.shader.isSupported||
           source.mesh.vertexCount!=source.vertices.Length)
            throw new System.InvalidOperationException("FX batch resources");
        vertices=new T[source.vertices.Length];
        reviewStride=stride;reviewIndices=indices;
    }
    void ReviewUpload(int count,int indices){
        if(count<0||count>vertices.Length||reviewStride<=0||count%reviewStride!=0||
           indices!=count/reviewStride*reviewIndices)
            throw new System.InvalidOperationException("FX upload bounds");
        ReviewCount=count;ReviewUploads++;
    }
}
public sealed partial class Cards
{
    internal Cards(Cards source){
        batch=new FXBatch<Vertex>(source.batch,4,6);
        if(source.overlay!=null)overlay=new Vertex[batch.vertices.Length];
    }
    internal int ReviewQuads=>batch.ReviewCount/4;
    internal bool ReviewKind(int k){
        for(int i=0;i<batch.ReviewCount;i+=4)if(batch.vertices[i].attr.x==k)return true;
        return false;
    }
    internal bool ReviewLast(int k)=>batch.ReviewCount>=4&&batch.vertices[batch.ReviewCount-1].attr.x==k;
    internal bool ReviewTip(Vector3 target){
        for(int i=batch.ReviewCount-4;i>=0;i-=4)
            if(batch.vertices[i].attr.x==22)return (batch.vertices[i+1].pos-target).sqrMagnitude<1e-8f;
        return false;
    }
    internal bool ReviewValid(){
        for(int i=0;i<batch.ReviewCount;i++){
            var v=batch.vertices[i];
            if(!(v.pos.sqrMagnitude<100000f)||!(v.attr.sqrMagnitude<1e8f))return false;
        }
        return count==0&&reserved==0;
    }
}

// SoloCheck invokes VerifyMatter after BeginPlay and Physics.SyncTransforms.
// No Mark/Cue/MatterTick: these would change wounds, audio and the real encounter.
// Instead drive their actual visual producers, physics and vertex streams.
public sealed partial class Chime
{
    // Measure real CPU work only during -trial squad. No logging or formatting
    // in the measured loop. Upload timing includes the two card meshes only.
    struct MatterTiming
    {
        long start,before,first,peak,bytes,frameTicks;
        int calls,lastFrame,peakFrame,frameCalls,peakCalls;
        public void Begin(){
            before=System.GC.GetAllocatedBytesForCurrentThread();
            start=Timer.GetTimestamp();
        }
        public void End(int frame){
            long elapsed=Timer.GetTimestamp()-start;
            bytes+=System.GC.GetAllocatedBytesForCurrentThread()-before;
            if(calls++==0)first=elapsed;
            if(lastFrame!=frame){lastFrame=frame;frameTicks=0;frameCalls=0;}
            frameTicks+=elapsed;frameCalls++;
            if(frameTicks>peak){peak=frameTicks;peakFrame=frame;peakCalls=frameCalls;}
        }
        public string Summary(string name){
            double us=1000000.0/Timer.Frequency;
            return System.FormattableString.Invariant($"{name}[calls={calls} firstUs={first*us:F1} peakFrameUs={peak*us:F1} frame={peakFrame} callsAtPeak={peakCalls} bytes={bytes}]");
        }
    }
    bool trackMatter;
    MatterTiming strikeSurface,strikeMatter,frameMatter,cardUpload;
    int peakFxCards,peakFxChips,peakFxSpan,peakFxRays;
    int fxEmitted,peakFxEmitted,peakFxEmitFrame,fxOverwrites;
    void BeginMatterFrame()=>frameMatter.Begin();
    void TimeCardUpload(){
        if(fxEmitted>peakFxEmitted){peakFxEmitted=fxEmitted;peakFxEmitFrame=sim;}
        fxEmitted=0;
        peakFxCards=Max(peakFxCards,cloud.PendingQuads+groundCards.PendingQuads);
        peakFxChips=Max(peakFxChips,solidCount/FxPoints);
        peakFxSpan=Max(peakFxSpan,speckSpan);
        peakFxRays=Max(peakFxRays,56-probeBudget);
        cardUpload.Begin();
    }
    void EndMatterFrame(){cardUpload.End(sim);frameMatter.End(sim);}
    void OnDisable(){
        if(!trackMatter)return;
        trackMatter=false;
        Debug.Log($"AUDIT MATTER squad {strikeSurface.Summary("paintFilm")} {strikeMatter.Summary("emit")} {frameMatter.Summary("tick")} {cardUpload.Summary("cardsInTick")} peakSpawn={peakFxEmitted} spawnFrame={peakFxEmitFrame} overwrites={fxOverwrites} peakCards={peakFxCards} peakChips={peakFxChips} peakSpan={peakFxSpan} maxRays={peakFxRays} gpuMeasured=0");
    }
    static void CheckMatter(bool pass,string reason){
        if(!pass)throw new System.InvalidOperationException(reason);
    }
    void ResetMatterProbe(uint seed){
        foreach(var s in effects)s.life=0;
        System.Array.Clear(marks,0,marks.Length);
        System.Array.Clear(jets,0,jets.Length);
        System.Array.Clear(chips,0,chips.Length);
        System.Array.Clear(arc,0,arc.Length);
        speckSlot=speckSpan=markSlot=stainSlot=wallSlot=chipSlot=solidCount=0;
        jetSlot=arcStart=arcCount=arcRun=probeBudget=0;
        swordEmbers=trailLast=bleedTime=0;
        sweepingLast=false;
        waveDelay=float.PositiveInfinity; // suppress only the shared Fresco.Wave write
        fxState=seed;
        solids.Upload(0,0);
    }
    void StepMatterProbe(float dt,float now,float angle=-1){
        probeBudget=56;
        groundCards.HoldOverlay();
        PulseTick(dt);
        ChipTick(dt);
        if(angle>=0||arcCount>0||sweepingLast){
            var heel=V(0,1.3f,-3);
            TraceBlade(heel,heel+Rad(angle,2.38f),now,dt,angle>=0,false);
        }
        StreamMatter(dt,Rt,U,F);
        cloud.Done();groundCards.Done();
    }
    void ValidateMatterGeometry(){
        CheckMatter(cloud.ReviewValid()&&groundCards.ReviewValid(),"nonfinite card");
        CheckMatter(solids.ReviewCount==solidCount,"stale fragment span");
        for(int i=0;i<solidCount;i++){
            var v=solids.vertices[i];
            CheckMatter(v.pos.sqrMagnitude<100000&&v.normal.sqrMagnitude<128,"nonfinite fragment");
        }
    }
    void RequireMatterEmpty(){
        CheckMatter(speckSpan==0,"retained particle span");
        foreach(var s in effects)CheckMatter(s.life<=0,"particles alive");
        foreach(var g in marks)CheckMatter(g.life<=0,"marks alive");
        foreach(var j in jets)CheckMatter(j.left==0&&j.part==null&&j.walker==null,"retained wound owner");
        foreach(var c in chips)CheckMatter(c.life<=0,"chips alive");
        CheckMatter(arcCount==0&&cloud.ReviewQuads==0&&groundCards.ReviewQuads==0&&solids.ReviewCount==0,
                    "geometry after expiry");
    }
    static uint MixMatter(uint h,float f){
        unchecked{return (h^(uint)RoundToInt(f*100000f))*16777619u;}
    }
    uint MatterPrint(uint seed){
        ResetMatterProbe(seed);
        const float dt=1f/60;
        // Wet centre, dry back aisle, and the actual east transept collider.
        Emit(2,V(0,.4f,0),V(1.35f,-4,0),.023f,1.2f,0x990502,.22f,9.81f).drop=true;
        Emit(2,V(0,.4f,-16.73f),Y(-4),.023f,1.2f,0x990502,.22f,9.81f).drop=true;
        Emit(2,V(14.55f,1.35f,.2f),X(9.7f),.023f,1.2f,0x990502,.22f,9.81f).drop=true;
        Bead(V(.1f,1,-1),V(2,1,.5f),.021f,1,true,false);
        Tracer(V(-1,1,-3),V(1,1,1),.8f);
        groundCards.Rect(O,X(1),Z(1),6,0xff8822,1);
        bool liquid=false,dry=false,wall=false,ring=false;
        for(int frame=0;frame<14;frame++){
            StepMatterProbe(dt,frame*dt);
            ValidateMatterGeometry();
            if(frame==0){
                CheckMatter(cloud.ReviewKind(12)&&cloud.ReviewKind(20),"jet / tracer missing");
                CheckMatter(groundCards.ReviewLast(6),"missing overlay");
            }
            if(frame==6)CheckMatter(groundCards.ReviewKind(14)&&cloud.ReviewKind(3),"wet crown missing");
        }
        uint h=2166136261u;
        int n=0;
        foreach(var g in marks){
            if(g.life<=0)continue;
            n++;
            CheckMatter(Abs(Vector3.Dot(g.normal,g.axis))<.001f&&Abs(g.axis.sqrMagnitude-1)<.001f,
                        "decal basis");
            if(g.kind==4){
                float contact=(Sqrt(16+2*9.81f*(.4f-.012f))-4)/9.81f;
                liquid=Abs(g.loc.x-(1.35f*contact+g.scale*.18f))<.001f&&g.axis.z>.99f;
            }
            if(g.kind==13)dry=Abs(g.loc.z+16.73f)<.01f;
            if(g.kind==19)wall=g.normal.x<-.97f&&Abs(g.loc.x-15.94f)<.035f;
            if(g.kind==14)ring=g.kick>0;
            h=MixMatter(h,g.kind);h=MixMatter(h,g.loc.x);h=MixMatter(h,g.loc.y);h=MixMatter(h,g.loc.z);
            h=MixMatter(h,g.scale);h=MixMatter(h,g.axis.x);h=MixMatter(h,g.len);h=MixMatter(h,g.life);
        }
        CheckMatter(liquid&&dry&&wall&&ring&&n==4,"wet / dry / side wall contacts");
        StepMatterProbe(1.5f,1.8f);
        CheckMatter(!groundCards.ReviewKind(14)&&groundCards.ReviewKind(4)&&groundCards.ReviewKind(13),"ripple lifetime");
        StepMatterProbe(14,15.8f);
        CheckMatter(!groundCards.ReviewKind(4)&&groundCards.ReviewKind(13),"stain lifetime");
        StepMatterProbe(65,80.8f);
        RequireMatterEmpty();
        return h;
    }
    void MatterLimitProbe(){
        ResetMatterProbe(0xa83f21u);
        var first=Emit(2,U,U,.01f,.21f,0xad0304);
        first.bounce=first.jet=first.drop=first.settled=true;
        for(int j=1;j<=effects.Length;j++)Emit(0,U,U,.01f,.22f,0xff9324);
        CheckMatter(speckSlot==1&&first.kind==0&&!first.jet&&!first.drop&&!first.bounce&&!first.settled,
                    "stale flags on particle reuse");
        // Fill each pool independently. A sprint cannot evict blood or wall stains.
        for(int j=0;j<=FxWallSlots;j++)
            Decal(19,V(15.94f,1,0),-Rt,.12f,1,j,.14f,1,2);
        for(int j=0;j<=FxStains-FxWallSlots;j++)
            Decal(13,V(0,0,-17),U,.12f,1,j,.14f,1,2);
        for(int j=0;j<=marks.Length-FxStains;j++)
            Decal(8,O,U,.12f,1,j,.14f,1,2);
        CheckMatter(marks[0].tint==FxWallSlots&&marks[FxWallSlots].tint==FxStains-FxWallSlots&&
                    marks[FxStains].tint==marks.Length-FxStains,"mark pool rollover");
        for(int j=0;j<=chips.Length;j++)
            Fragment(j%FxShapes,U,F,.077f,1,.42f,0);
        groundCards.Rect(O,X(1),Z(1),6,0xff8822,1);
        StepMatterProbe(1f/60,0);
        ValidateMatterGeometry();
        CheckMatter(cloud.ReviewQuads==effects.Length&&solidCount==chips.Length*FxPoints,"pool saturation");
        CheckMatter(groundCards.ReviewQuads>=marks.Length-FxWallSlots+1&&groundCards.ReviewLast(6),
                    "warnings covered by stains");
        StepMatterProbe(2.1f,2.12f);
        RequireMatterEmpty();
    }
    void MatterStrokeProbe(){
        ResetMatterProbe(0xbacd12u);
        const float dt=1f/60;
        var origin=V(0,1.3f,-3);
        StartJet(chestZone,chestZone.point,F,1.14f,Chapter.Level,true);
        Splash(O,.79f,F,16);
        Splash(X(9),.77f,Rt,14);
        MuzzleFX(origin,F);
        for(int breed=0;breed<=3;breed++){
            Blood(origin,Rt,.93f,16,breed);
            Fragment(2,origin,F,.08f,1.26f,3,breed);
        }
        CheckMatter(chips[0].kind==2&&chips[2].kind==6&&chips[3].kind==7,"wrong material classes");
        int pulses=0;
        for(int i=0;i<180;i++){
            int before=jets[0].left;
            StepMatterProbe(dt,i*dt,i<12?i*.14f:-1);
            if(jets[0].left<before)pulses++;
            if(i==0)CheckMatter(cloud.ReviewKind(16)&&cloud.ReviewKind(18)&&cloud.ReviewKind(21),
                                "muzzle / mud / spray");
            if(i==3)CheckMatter(cloud.ReviewKind(5)&&cloud.ReviewKind(22),"blade trail");
            if(i==29)CheckMatter(arcCount==0&&!cloud.ReviewKind(22),"stale trail");
            if(i==119){
                for(int j=0;j<4;j++){
                    float bottom=float.PositiveInfinity;
                    for(int v=0;v<FxPoints;v++)bottom=Min(bottom,solids.vertices[chips[j].bufferAt+v].pos.y);
                    CheckMatter(chips[j].landed&&Abs(bottom)<.002f,"floating fragment");
                }
            }
            if(i%20==0)ValidateMatterGeometry();
        }
        CheckMatter(pulses==4&&jets[0].part==null,"pressure release / ownership");
        StepMatterProbe(70,73);
        RequireMatterEmpty();
        ResetMatterProbe(0x731a3u);
        Impact(Sound.Throw,origin,1,F);
        CheckMatter(speckSpan==14,"missing blade glints");
        for(int i=0;i<speckSpan;i++)
            CheckMatter(effects[i].kind==0&&effects[i].scale<.05f&&effects[i].loc.z>origin.z+.2f,"impact on release");
        StepMatterProbe(.2f,.2f);
        RequireMatterEmpty();
    }
    void MatterShoreProbe(int hz){
        ResetMatterProbe(0x443211u);
        Emit(3,V(0,.4f,0),V(6,-4,0),.023f,1,0xc0e5ff,1,9.81f).drop=true;
        Emit(3,V(0,.4f,-16.73f),Y(-4),.023f,1,0xc0e5ff,1,9.81f).drop=true;
        Emit(3,V(14.55f,1.35f,.2f),X(9.7f),.023f,1,0xc0e5ff,1,9.81f).drop=true;
        float dt=1f/hz;
        for(int i=0;i<hz/5;i++)StepMatterProbe(dt,i*dt);
        float x=6*(Sqrt(16+2*9.81f*(.4f-.012f))-4)/9.81f;
        int rings=0,flecks=0;
        foreach(var g in marks){
            if(g.life<=0)continue;
            if(g.kind==14&&Abs(g.loc.x-x)<.0001f&&Abs(g.age-(.2f-x/6))<.0001f)rings++;
            if(g.kind==3&&(g.normal.x<-.97f||g.loc.z<-16))flecks++;
        }
        CheckMatter(rings==1&&flecks==2&&markSlot==3,"ripple outside water / ballistic contact");
        StepMatterProbe(2,2.2f);
        RequireMatterEmpty();
    }
    void MatterSquadProbe(){
        ResetMatterProbe(0x72160u);
        const float stop=.055f/60,step=1f/60;
        var stats=new MatterCost();
        StepMatterProbe(step,0,0);
        long bytes=System.GC.GetAllocatedBytesForCurrentThread(),start=Timer.GetTimestamp();
        // Stress seven simultaneous fans, without touching live combatants.
        for(int j=0;j<7;j++){
            var axis=Rad(j*Tau/7);
            var p=axis*1.67f+Y(1.33f);
            int breed=j==6?Chapter.Level:0;
            Blood(p,axis,1.17f,55,breed);
            Spark(p,axis,.81f,15);
            Splash(XZ(p),.97f,axis,18);
            for(int i=0;i<8;i++)Fragment(i%2==0?1:4,p,axis,.093f,1.67f,5.41f,breed);
        }
        long burst=Timer.GetTimestamp()-start,peak=0;
        CheckMatter(speckSpan==speckSlot&&speckSpan>600,"lost simultaneous burst");
        float now=0;
        for(int i=1;i<=180;i++){
            float dt=i<=12?stop:step,angle=i<=12?.006f*i:-1;
            now+=dt;
            long tick=Timer.GetTimestamp();
            StepMatterProbe(dt,now,angle);
            long cost=Timer.GetTimestamp()-tick;
            if(cost>peak)peak=cost;
            stats.Add(cost,cloud.ReviewQuads+groundCards.ReviewQuads,solidCount/FxPoints,56-probeBudget);
            if(i<=12)CheckMatter(cloud.ReviewTip(V(0,1.3f,-3)+Rad(angle,2.38f)),"detached edge in hit stop");
            if(i==12)CheckMatter(arcCount==3,"hit stop history spacing");
            if(i%30==1)ValidateMatterGeometry();
        }
        bytes=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
        CheckMatter(stats.peakChips==56&&stats.peakProbes<=56&&stats.peakCards>600,"squad geometry");
        StepMatterProbe(70,now+70);
        RequireMatterEmpty();
        double us=1000000.0/Timer.Frequency;
        Debug.Log(System.FormattableString.Invariant($"AUDIT MATTER burst=7 emitUs={burst*us:F2} peakStepUs={peak*us:F2} peakCards={stats.peakCards} peakChips={stats.peakChips} maxRays={stats.peakProbes} allocatedBytes={bytes} tipFrames=12 shoreHz=30,60,120 gpu=off"));
    }
    void MatterBurstProbe(){
        // Identical four-second cycles. Sustained loads can be compared after
        // both measurement windows have passed the maximum 64 s stain lifetime.
        fxState=0x465822A1u;
        var p=V(0,1.2f,-1);
        Blood(p,Rt,1.13f,39,0);
        Spark(p,U,.89f,18);
        Splash(O,.95f,F,16);
        MuzzleFX(p,F);
        Tracer(p,p+Z(8),.7f);
        RingFX(O,2.1f,.42f);
        for(int j=0;j<7;j++)Fragment(j,p,Rt,.093f,1.42f,5.3f,j%4);
        Emit(2,V(14.55f,1.35f,.2f),X(9.7f),.023f,1.2f,0x990502,.22f,9.81f).drop=true;
        Decal(13,Z(-17),U,.21f,1.12f,0x991107,.14f,.91f,59);
    }
    struct MatterCost
    {
        public long ticks;
        public int frames,quads,solids,peakCards,peakChips,peakProbes;
        public void Add(long time,int q,int chips,int probes){
            frames++;ticks+=time;quads+=q;solids+=chips;
            peakCards=Max(peakCards,q);peakChips=Max(peakChips,chips);peakProbes=Max(peakProbes,probes);
        }
        public double Microseconds=>ticks*1000000.0/Timer.Frequency/Max(1,frames);
        public float MeanCards=>(float)quads/Max(1,frames);
    }
    static void CheckMatterBudget(Timer timer){
        if(timer.ElapsedMilliseconds>3950)throw new System.TimeoutException("matter probe CPU guard");
    }
    void MatterSoak(Timer timer){
        ResetMatterProbe(0xb1234u);
        // Keep the 60 Hz short-impact tests above. Use 30 Hz for the long run.
        const int hz=30,seconds=200,cycle=4*hz;
        const float dt=1f/hz;
        var early=new MatterCost();var late=new MatterCost();var total=new MatterCost();
        int collections=System.GC.CollectionCount(0);
        long bytes=System.GC.GetAllocatedBytesForCurrentThread();
        int uploads=solids.ReviewUploads;
        for(int i=0;i<hz*seconds;i++){
            if((i&15)==0)CheckMatterBudget(timer);
            int frame=i%cycle;
            long start=Timer.GetTimestamp();
            if(frame==0)MatterBurstProbe();
            StepMatterProbe(dt,i*dt,frame<6?frame*.28f:-1);
            long time=Timer.GetTimestamp()-start;
            int q=cloud.ReviewQuads+groundCards.ReviewQuads,parts=solidCount/FxPoints,probes=56-probeBudget;
            total.Add(time,q,parts,probes);
            if(i>=80*hz&&i<100*hz)early.Add(time,q,parts,probes);
            if(i>=180*hz)late.Add(time,q,parts,probes);
            if(frame==3)ValidateMatterGeometry();
        }
        bytes=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
        collections=System.GC.CollectionCount(0)-collections;
        uploads=solids.ReviewUploads-uploads;
        CheckMatterBudget(timer);
        Debug.Log(FormattableMatterCost(early,late,total,bytes,collections,uploads));
        CheckMatter(early.frames==late.frames&&early.quads>0&&early.solids>0,"empty steady windows");
        CheckMatter(late.quads<=early.quads*1.08+early.frames*2&&late.solids<=early.solids*1.02+late.frames,
                    "growing geometry at steady load");
        CheckMatter(total.peakProbes<=56&&total.peakChips<=chips.Length,"budget exceeded");
        // No new events: finish all ballistic motion at the ordinary step,
        // then advance only long-lived surface marks to expiry.
        for(int i=0;i<6*hz;i++)StepMatterProbe(dt,seconds+i*dt);
        StepMatterProbe(65,seconds+71);
        RequireMatterEmpty();
    }
    static string FormattableMatterCost(MatterCost a,MatterCost b,MatterCost total,long bytes,int collections,int uploads){
        return System.FormattableString.Invariant($"AUDIT MATTER soak=200s hz=30 frames={total.frames} cpuUs80_100={a.Microseconds:F2} cpuUs180_200={b.Microseconds:F2} cards80_100={a.MeanCards:F2} cards180_200={b.MeanCards:F2} peakCards={total.peakCards} peakChips={total.peakChips} maxRays={total.peakProbes} solidWrites={uploads} allocatedBytes={bytes} gc0={collections} gpu=off");
    }
    public void VerifyMatter(){
        var timer=Timer.StartNew();
        var live=(effects,marks,jets,chips,arc,cloud,groundCards,solids);
        var cursors=(speckSlot,speckSpan,markSlot,stainSlot,wallSlot,chipSlot,jetSlot,solidCount,probeBudget);
        var trail=(arcStart,arcCount,arcRun,swordEmbers,trailLast,bleedTime,sweepingLast);
        var state=fxState;
        bool wasTracking=trackMatter;
        float waves=waveDelay;
        int waveIndex=Fresco.waveIndex;
        uint print=0;
        try{
            CheckMatter(mode==Mode.Play&&starts&&cloud!=null&&groundCards!=null&&solids!=null,"before BeginPlay");
            trackMatter=false;
            cloud=new Cards(live.cloud);
            groundCards=new Cards(live.groundCards);
            solids=new FXBatch<ChipVertex>(live.solids,FxPoints,FxFaces);
            effects=new Speck[live.effects.Length];
            marks=new SurfaceMark[live.marks.Length];
            jets=new JetSource[live.jets.Length];
            chips=new Chip[live.chips.Length];
            arc=new BladeSample[live.arc.Length];
            for(int i=0;i<effects.Length;i++)effects[i]=new Speck();
            print=MatterPrint(0x144b001u);
            CheckMatter(print==MatterPrint(0x144b001u)&&print!=MatterPrint(0x144b002u),"seed replay");
            MatterLimitProbe();
            MatterStrokeProbe();
            MatterShoreProbe(30);
            MatterShoreProbe(60);
            MatterShoreProbe(120);
            MatterSquadProbe();
            CheckMatterBudget(timer);
            MatterSoak(timer);
            CheckMatter(Fresco.waveIndex==waveIndex,"shared wave state");
            CheckMatterBudget(timer);
        }catch(System.Exception ex){
            Debug.Log($"AUDIT MATTER ok=False reason={ex.Message} ms={timer.ElapsedMilliseconds}");
            throw;
        }finally{
            (effects,marks,jets,chips,arc,cloud,groundCards,solids)=live;
            (speckSlot,speckSpan,markSlot,stainSlot,wallSlot,chipSlot,jetSlot,solidCount,probeBudget)=cursors;
            (arcStart,arcCount,arcRun,swordEmbers,trailLast,bleedTime,sweepingLast)=trail;
            fxState=state;waveDelay=waves;trackMatter=wasTracking;
        }
        Debug.Log($"AUDIT MATTER ok=True level={Chapter.Level} wet=1 dry=1 wall=1 pulses=4 rollover=1 empty=1 stamp={print:X8} ms={timer.ElapsedMilliseconds}");
    }
}
