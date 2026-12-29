using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Dedicated play-mode audit. Keep the player stationary and run the actual
    // procession, including its shared attack gate and hand-to-player hit test.
    bool VrCrowdCheck()
    {
        const int size=12, firstFoot=6, hz=60;
        const float dt=1f/hz;
        if(mode!=Mode.Play || won || finishing || hp<=0 || bhp<=0 || walkers.Count!=size ||
           poseDebt.Length<size || Fresco.feet.Length<firstFoot+size) {
            Debug.Log($"AUDIT VR CROWD ok=False stage=setup mode={mode} pool={walkers.Count} debt={poseDebt.Length} feet={Fresco.feet.Length}");
            return false;
        }
        var members=new Walker[size];
        var torsos=new Zone[size];
        var sources=new Mesh[size][];
        var properties=new MaterialPropertyBlock();
        int bores=Shader.PropertyToID("_TraumaCount");
        int marks=Shader.PropertyToID("_WoundNodes");
        int plane=Shader.PropertyToID("_HalfSpace");
        var prepared=new bool[size];
        foreach(var w in walkers) {
            if(w.id<0 || w.id>=size || members[w.id]!=null || w.live || w.visible ||
               w.flesh.Count!=15 || WoundLedger.Contacts(w.rig)!=0) {
                Debug.Log($"AUDIT VR CROWD ok=False stage=roster id={w.id} visible={w.visible} zones={w.flesh.Count}");
                return false;
            }
            members[w.id]=w;
            torsos[w.id]=w.flesh.Find(z=>z.part==Part.Torso && z.parent==w.chest);
            prepared[w.id]=WoundLedger.Generation(w.rig)!=0;
            sources[w.id]=Array.ConvertAll(w.rig.meshes,f=>f.sharedMesh);
        }

        var player=(hp,wrath,mercy,god,recoil,healCD,h.stagger,shake,camKick,feedback,hitStop);
        var stats=(kills,bladeWounds,pelletWounds,numbers);
        var schedule=(engaged,nextWave,walkerBeat,waveId,remainingWave,burialGate,raisedCount);
        var visual=(Fresco.impact,Fresco.injury,Fresco.waveIndex);
        var wounds=(WoundLedger.ThroughCount,WoundLedger.DentCount,WoundLedger.LastThroughLayers,
                    WoundLedger.LastThroughDepth,TraumaMesh.Moved,TraumaMesh.Removed);
        var feet=(Vector4[])Fresco.feet.Clone();
        var waves=(Vector4[])Fresco.waves.Clone();
        var debt=(float[])poseDebt.Clone();
        var random=UnityEngine.Random.state;
        var origin=new Vector3[size];
        var prev=new Vector3[size];
        var previousAttack=new bool[size];
        var previousStrike=new bool[size];
        var pressure=new int[size,size];
        var settled=new bool[size];
        var sinking=new bool[size];
        var retired=new bool[size];
        var risen=new bool[size];
        var health=new float[size];
        string stage="spawn";
        int frame=0,steps=0,swings=0,contacts=0,hits=0,closePairs=0,longest=0;
        int buried=0,reused=0,split=0,through=0;
        bool mapped=true;
        float nearest=100,playerGap=100,maxStep=0,latePath=0,damage=0,minAdvance=100;

        void Require(bool good,string what,int id=-1) {
            if(!good)throw new InvalidOperationException($"{what} id={id} frame={frame}");
        }
        bool Finite(float v)=>!float.IsNaN(v) && !float.IsInfinity(v);
        void Inspect(Walker w) {
            int id=w.id;
            Vector4 foot=Fresco.feet[firstFoot+id];
            Require(Finite(foot.sqrMagnitude) && Finite(poseDebt[id]),"invalid shadow or debt",id);
            if(!w.visible) {
                Require(!w.live && foot.sqrMagnitude==0,"hidden actor still active",id);
                return;
            }
            Require(Finite(w.Pos.sqrMagnitude) && Finite(w.root.forward.sqrMagnitude) &&
                    Finite(w.skull.position.sqrMagnitude) && Finite(w.chest.position.sqrMagnitude) &&
                    Finite(w.knock.sqrMagnitude) && Finite(w.run+w.step+w.attack+w.life+w.health) &&
                    Finite(w.spawn+w.delay+w.fall+w.fade+w.stagger+w.hurt),"non-finite pose",id);
            for(int side=0;side<2;side++)
                Require(Finite(w.arms[side].tip.position.sqrMagnitude) &&
                        Finite(w.legs[side].tip.position.sqrMagnitude),"invalid wrist or ankle",id);
            foreach(var zone in w.flesh)
                Require(zone.mob==w && zone.alive==w.live && Finite(zone.point.sqrMagnitude),"invalid zone",id);
            if(w.live) {
                Require(w.health>0 && Abs(foot.w-.64f)<.001f && ((Vector3)foot-w.Pos).sqrMagnitude<1e-6f,
                        "missing or misassigned floor contact",id);
            } else Require(Finite(w.landAt+w.RetireAt) && foot.w>=0,"invalid burial",id);
        }
        void CheckReuse(Walker w) {
            var id=w.id;
            Require(w.visible && torsos[id].alive && w.health==health[id] && !w.Bisected &&
                    !w.damaged && !w.sever && !w.crawl && w.lost==0 && w.fade==0 && w.fall==0 &&
                    WoundLedger.Contacts(w.rig)==0 && WoundLedger.Count(w.rig)==0,"dirty respawn",id);
            for(int k=0;k<sources[id].Length;k++) {
                Require(w.rig.meshes[k].sharedMesh==sources[id][k],"lost shared mesh",id);
                w.rig.renderers[k].GetPropertyBlock(properties);
                Require(properties.GetFloat(bores)==0 && properties.GetFloat(marks)==0 &&
                        properties.GetVector(plane).sqrMagnitude==0,"stale damage properties",id);
            }
        }
        void Tick() {
            // Advance the receiving cooldown without running unrelated boss or input logic.
            mercy=Max(0,mercy-dt);
            float before=hp;
            Walkers(dt);
            RefreshZones();
            steps++;
            Require(Finite(hp+mercy+walkerBeat) && Finite(recoil.sqrMagnitude) && hp>0,"invalid player");
            if(before>hp){hits++;damage+=before-hp;}
            foreach(var w in members)Inspect(w);
            for(int i=0;i<firstFoot;i++)
                Require(Fresco.feet[i].Equals(feet[i]),"overwritten player or boss contact",i);
        }

        try {
            UnityEngine.Random.InitState(12073);
            numbers=false;
            hp=Full;god=false;mercy=0;
            engaged=true;walkerBeat=0;waveId=1;remainingWave=raisedCount=0;
            for(int id=0;id<size;id++) {
                var w=members[id];
                origin[id]=prev[id]=Me+Dir(30*id-120)*(2.95f+.12f*(id%3));
                Raise(w,origin[id]);
                Require(w.live && w.visible && torsos[id]!=null && torsos[id].alive,"missing actor",id);
                health[id]=w.health;
                Inspect(w);
            }
            nextWave=0;
            CemeteryWave(0);
            Require(raisedCount==0,"replaced a live actor");
            nextWave=1000;

            stage="approach";
            // Flankers may withdraw again. Measure that every actor arrived,
            // independently from both frame-to-frame pressure and final motion.
            float[] advances=new float[size];
            for(frame=0;frame<8*hz;frame++) {
                Tick();
                for(int id=0;id<size;id++) {
                    var w=members[id];
                    Require(w.live && w.visible,"lost actor",id);
                    float step=XZ(w.Pos-prev[id]).magnitude;
                    maxStep=Max(maxStep,step);
                    if(frame>=6*hz)latePath+=step;
                    prev[id]=w.Pos;
                    advances[id]=Max(advances[id],XZ(origin[id]-Me).magnitude-XZ(w.Pos-Me).magnitude);
                      playerGap=Min(playerGap,XZ(w.Pos-Me).magnitude);
                    if(w.attack>=0 && !previousAttack[id])swings++;
                    if(w.struck && !previousStrike[id]) {
                        Require(w.attack>=w.Contact,"early strike",id);
                        contacts++;
                    }
                    previousAttack[id]=w.attack>=0;
                    previousStrike[id]=w.struck;
                    for(int j=0;j<id;j++) {
                        float gap=XZ(w.Pos-members[j].Pos).magnitude;
                        nearest=Min(nearest,gap);
                        if(gap<.78f)closePairs++;
                        // March separates to .774 m. Allow a transient squeeze
                        // when a later neighbour displaces an earlier pair.
                        pressure[id,j]=gap<.62f ? pressure[id,j]+1 : 0;
                        longest=Max(longest,pressure[id,j]);
                    }
                }
            }
            for(int id=0;id<size;id++)
                minAdvance=Min(minAdvance,advances[id]);
            float lateSpeed=latePath/(2*size);
            Debug.Log($"AUDIT VR CROWD stage=approach alive={size} zones={15*size} feet=6..17 advanceMin={minAdvance:F3} gapMin={nearest:F3} playerMin={playerGap:F3} nearPairFrames={closePairs} squeezeS={longest*dt:F3} stepMax={maxStep:F3} tailMps={lateSpeed:F3} swings={swings} contacts={contacts} hits={hits} damage={damage:F2}");
            Require(minAdvance>.45f && closePairs>0 && playerGap>.87f && nearest>.32f &&
                    longest<hz/2 && maxStep<.16f && lateSpeed<.55f,"blocked approach or persistent pushing");
            Require(swings>=3 && contacts>=3 && hits>0 && damage>0 && hits<=contacts,"no verified melee exchange");

            stage="defeat";
            int beforeKills=kills;
            for(int id=0;id<size;id++) {
                var w=members[id];
                var z=torsos[id];
                var dir=XZ(w.Pos-Me).normalized;
                bool cut=id%3==0 || id==8;
                if(cut) {
                    int before=WoundLedger.ThroughCount;
                    // Aim below the lead wrist, inside the real chest sphere.
                    var entry=z.point-(dir*.957f+U*.29f)*z.radius;
                    DamageWalker(w,z,entry,dir,5,Damage.Pellets);
                    Require(w.live,"premature death",id);
                    int delta=WoundLedger.ThroughCount-before;
                    int channels=0;
                    foreach(var renderer in w.rig.renderers) {
                        renderer.GetPropertyBlock(properties);
                        float count=properties.GetFloat(bores);
                        Require(Finite(count) && count>=0 && count==(int)count,"invalid bore count",id);
                        channels+=(int)count;
                    }
                    if(delta!=1 || channels==0 || channels!=WoundLedger.LastThroughLayers) {
                        mapped=false;
                        Debug.Log($"AUDIT VR CROWD stage=bores ok=False id={id} through={delta} channels={channels} layers={WoundLedger.LastThroughLayers}");
                    }
                    through+=delta;
                }
                DamageWalker(w,z,z.point-dir*z.radius,dir,w.health+1,cut?Damage.Heavy:Damage.Fist);
                Require(!w.live && w.visible && !z.alive && w.Bisected==cut &&
                        WoundLedger.Contacts(w.rig)>0,"invalid death",id);
                if(w.Bisected)split++;
            }
            Require(kills==beforeKills+size && split==5,"missing kills or splits");
            nextWave=0;
            CemeteryWave(0);
            Require(raisedCount==0,"recycled a falling body");
            nextWave=1000;

            stage="burial";
            for(frame=0;frame<9*hz && buried<size;frame++) {
                Tick();
                foreach(var w in members) {
                    int id=w.id;
                    Require(!w.live,"unplanned revival",id);
                    if(retired[id])continue;
                    settled[id]|=w.visible && w.damaged && w.fall>=w.landAt;
                    sinking[id]|=w.visible && w.fade>0;
                    if(w.visible)continue;
                    Require(settled[id] && sinking[id] && w.fall>=w.RetireAt &&
                            w.fall<w.RetireAt+dt+.001f,"incomplete burial",id);
                    retired[id]=true;
                    buried++;
                }
            }
            Require(buried==size,"retirement timeout");
            Debug.Log($"AUDIT VR CROWD stage=burial dead={kills-beforeKills} split={split} through={through} retired={buried} clearedFeet={buried} steps={frame}");

            // Only compress gaps between waves. Let CemeteryWave select each
            // free actor, its gate and its within-wave delay, including ID 11.
            stage="reuse";
            for(frame=0;frame<7*hz && reused<size;frame++) {
                if(remainingWave==0)nextWave=0;
                Tick();
                foreach(var w in members) {
                    int id=w.id;
                    if(!w.live || risen[id])continue;
                    CheckReuse(w);
                    risen[id]=true;
                    reused++;
                }
            }
            Require(reused==size && raisedCount==size,"repopulation failed");
            foreach(var w in members)Require(w.live && w.visible,"incomplete final crowd",w.id);
            bool passed=mapped && through==5;
            Debug.Log($"AUDIT VR CROWD ok={passed} alive={size} hits={hits} through={through} retired={buried} reused={reused} waves={waveId-1} steps={steps} simS={steps*dt:F2}");
            return passed;
        } catch(Exception ex) {
            Debug.Log($"AUDIT VR CROWD ok=False stage={stage} frame={frame} retired={buried} reused={reused} error={ex}");
            return false;
        } finally {
            foreach(var w in members) {
                if(w.Bisected)w.Spawn(w.Pos,Me);
                WoundLedger.Clear(w.rig);
                if(prepared[w.id])WoundLedger.Prepare(w.rig);
                w.live=false;
                w.root.gameObject.SetActive(false);
                w.Passes(0);
            }
            (hp,wrath,mercy,god,recoil,healCD,h.stagger,shake,camKick,feedback,hitStop)=player;
            (kills,bladeWounds,pelletWounds,numbers)=stats;
            (engaged,nextWave,walkerBeat,waveId,remainingWave,burialGate,raisedCount)=schedule;
            (Fresco.impact,Fresco.injury,Fresco.waveIndex)=visual;
            (WoundLedger.ThroughCount,WoundLedger.DentCount,WoundLedger.LastThroughLayers,
             WoundLedger.LastThroughDepth,TraumaMesh.Moved,TraumaMesh.Removed)=wounds;
            Array.Copy(feet,Fresco.feet,feet.Length);
            Array.Copy(waves,Fresco.waves,waves.Length);
            Array.Copy(debt,poseDebt,debt.Length);
            UnityEngine.Random.state=random;
            RefreshZones();
        }
    }
}
