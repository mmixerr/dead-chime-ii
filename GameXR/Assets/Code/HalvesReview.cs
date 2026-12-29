using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Called only by JourneyReview.SoloCheck in a fresh -audit Halves process.
    // No scene changes, combat ticks, progression, settings or save operations.
    [UnityEngine.Scripting.Preserve]
    public void VerifyHalves(){
        if(!test||Arg("audit")!="Halves"||mode!=Mode.Play||knight==null||room==null)
            throw new System.InvalidOperationException("Halves needs a fresh -audit Halves scene");
        var saved=(hp,wrath,kills,hitStop,feedback,camKick,shake,bladeWounds,pelletWounds,numbers);
        var lighting=(Fresco.impact,Fresco.waveIndex);
        var feet=(Vector4[])Fresco.feet.Clone();
        var waves=(Vector4[])Fresco.waves.Clone();
        var random=Random.state;
        var audit=new HalvesAudit(this);
        bool complete=false;
        try{
            numbers=false;
            audit.Run();
            complete=true;
        }finally{
            (hp,wrath,kills,hitStop,feedback,camKick,shake,bladeWounds,pelletWounds,numbers)=saved;
            (Fresco.impact,Fresco.waveIndex)=lighting;
            System.Array.Copy(feet,Fresco.feet,feet.Length);
            System.Array.Copy(waves,Fresco.waves,waves.Length);
            Random.state=random;
            audit.Report(complete);
        }
        if(audit.Errors!=0)throw new System.InvalidOperationException("See AUDIT HALVES failures");
    }

    sealed class HalvesAudit
    {
        readonly Chime game;
        readonly Damage[] weapons={Damage.Swing,Damage.Heavy,Damage.Return};
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly int clipPlane=Shader.PropertyToID("_HalfSpace");
        static readonly Vector3 site=V(-10.6f,0,.8f); // WalkerReview dry lane
        int cases,frames,rewards,resets,checks;
        public int Errors {get;private set;}
        string context="setup";
        public HalvesAudit(Chime owner){game=owner;}

        public void Report(bool complete){
            Debug.Log($"AUDIT HALVES ok={complete&&Errors==0} level={Chapter.Level} cases={cases} frames={frames} rewards={rewards} resets={resets} checks={checks} errors={Errors}");
        }
        bool Check(bool ok,string reason){
            checks++;
            if(!ok&&++Errors<=8)Debug.Log($"AUDIT HALVES fail={reason} {context}");
            return ok;
        }
        static bool Valid(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        static bool Visible(Transform t)=>t&&t.gameObject.activeInHierarchy;
        static bool Finite(Transform t){
            var q=t.rotation;
            return Valid(t.position.sqrMagnitude)&&Valid(Quaternion.Dot(q,q));
        }

        // Measurements are in world space. Relative pose rejects two markers
        // rigidly translated/rotated by the same falling parent.
        readonly struct Pair
        {
            public readonly Vector3 a,b,relative;
            public readonly Quaternion qa,qb,relativeQ;
            public Pair(Transform top,Transform bottom){
                a=top.position;b=bottom.position;
                qa=top.rotation;qb=bottom.rotation;
                var inv=Quaternion.Inverse(qb);
                relative=inv*(a-b);relativeQ=inv*qa;
            }
            public float Gap=>Vector3.Distance(a,b);
            public float Drift(Pair other)=>Max(Vector3.Distance(a,other.a),Vector3.Distance(b,other.b));
            public float Turn(Pair other)=>Max(Quaternion.Angle(qa,other.qa),Quaternion.Angle(qb,other.qb));
            public bool Same(Pair other)=>a==other.a&&b==other.b&&qa==other.qa&&qb==other.qb;
        }

        sealed class Summary
        {
            public int samples;
            public float minPeak=float.PositiveInfinity,maxPeak,minRest=float.PositiveInfinity,maxRest;
            public float minTop=float.PositiveInfinity,minBottom=float.PositiveInfinity;
            public Quaternion horizontal;
            public float minPlaneChange=float.PositiveInfinity;
            public float maxY=float.NegativeInfinity,minY=float.PositiveInfinity,drift,turn;
            public void Record(float peak,float top,float bottom,Pair end,float floorA,float floorB){
                samples++;
                minPeak=Min(minPeak,peak);maxPeak=Max(maxPeak,peak);
                minRest=Min(minRest,end.Gap);maxRest=Max(maxRest,end.Gap);
                minTop=Min(minTop,top);minBottom=Min(minBottom,bottom);
                maxY=Max(maxY,Max(end.a.y-floorA,end.b.y-floorB));
                minY=Min(minY,Min(end.a.y-floorA,end.b.y-floorB));
            }
        }

        public void Run(){
            foreach(string id in new[]{"monk","cantor","guard"}){
                Walker actor=null;
                foreach(var candidate in game.walkers)if(candidate.rig.id==id){actor=candidate;break;}
                context="rig="+id;
                if(!Check(actor!=null&&!actor.live&&!actor.visible&&WoundLedger.Contacts(actor.rig)==0,"fresh-rig"))continue;
                try{
                    foreach(int hz in new[]{60,24}){
                        var stats=new Summary();
                        int before=Errors;
                        foreach(var weapon in weapons)
                            for(int i=0;i<2;i++){
                                context=$"rig={id} hz={hz} weapon={weapon} path={(i==0?"horizontal":"diagonal")}";
                                Case(actor,weapon,i!=0,1f/hz,stats);
                            }
                        Check(stats.samples==weapons.Length*2,"incomplete-trajectories");
                        Debug.Log($"AUDIT HALVES rig={id} hz={hz} n={stats.samples} peakGap={stats.minPeak:F4}..{stats.maxPeak:F4} restGap={stats.minRest:F4}..{stats.maxRest:F4} minPeakDeg={stats.minTop:F2}/{stats.minBottom:F2} minPlaneChangeDeg={stats.minPlaneChange:F2} restY={stats.minY:F4}..{stats.maxY:F4} drift={stats.drift:F6} driftDeg={stats.turn:F4} errors={Errors-before}");
                    }
                }finally{
                    if(actor.Bisected||WoundLedger.Contacts(actor.rig)!=0)actor.Spawn(site,game.Me);
                    actor.Passes(0);
                    actor.live=false;
                    actor.root.gameObject.SetActive(false);
                }
            }
            context="coverage";
            Check(cases==3*2*weapons.Length*2&&rewards==cases&&resets==cases,"coverage");
        }

        void Case(Walker w,Damage cause,bool diagonal,float dt,Summary stats){
            cases++;
            w.Spawn(site,game.Me);
            // Advance the actual rise, then use a refreshed standing torso.
            for(int i=0;i<CeilToInt(.8f/dt);i++){w.life+=dt;w.Pose(dt);}
            Zone target=null;
            foreach(var z in w.flesh){
                z.Refresh();
                if(z.part==Part.Torso&&z.parent==w.chest)target=z;
            }
            if(!Check(target!=null&&target.alive&&!w.Bisected&&w.spawn>=1&&w.health>0,"standing-torso"))return;
            var hipParent=w.hip.parent;
            var chestParent=w.chest.parent;
            float fullHealth=w.health;
            float knee=Max(w.legs[0].bend.y,w.legs[1].bend.y);
            var dir=w.root.TransformDirection(diagonal?(-Rt-U).normalized:Rt);
            var p=target.point-dir*target.radius;
            // Keep the award below both caps. Use the actual untuned enemy HP.
            game.hp=Full*.5f;game.wrath=0;
            int killsBefore=game.kills;
            bool Paid()=>game.kills==killsBefore+1&&game.hp==Full*.5f+8&&game.wrath==9;
            float damage=cause==Damage.Heavy?113:cause==Damage.Swing?78:58;
            void Hit()=>game.DamageWalker(w,target,p,dir,damage,cause);
            Hit();
            bool paid=Check(Paid(),"first-reward");
            Check(!w.live&&w.health<=0&&!target.alive,"lethal-torso");
            Check(WoundLedger.Contacts(w.rig)==1&&WoundLedger.Count(w.rig)>0,"missing-cut-wound");
            int marks=WoundLedger.Count(w.rig);
            var top=w.TopCut;
            var bottom=w.BottomCut;
            Hit(); // Stale overlap on a dead actor must not award or wound twice.
            paid&=Check(Paid()&&WoundLedger.Contacts(w.rig)==1&&WoundLedger.Count(w.rig)==marks,"duplicate-hit");
            if(Check(w.Bisected&&Visible(top)&&Visible(bottom)&&top!=bottom,"two-cuts")){
                Check(top.IsChildOf(w.chest)&&bottom.IsChildOf(w.hip)&&!bottom.IsChildOf(w.chest),"cut-hierarchy");
                Check(top.up==-bottom.up,"opposed-cut-faces");
                Check(ChestClipping(w,true),"missing-chest-clip");
                // Compare in chest space so actor yaw and idle posture do not
                // masquerade as a change of the actual cut plane.
                if(!diagonal)stats.horizontal=top.localRotation;
                else{
                    stats.minPlaneChange=Min(stats.minPlaneChange,Quaternion.Angle(stats.horizontal,top.localRotation));
                    Check(stats.horizontal!=top.localRotation,"unchanged-cut-plane");
                }
                Fall(w,top,bottom,knee,dt,stats);
            }
            paid&=Check(Paid(),"reward-after-fall");
            Check(WoundLedger.Contacts(w.rig)==1&&WoundLedger.Count(w.rig)==marks,"wound-before-spawn");

            w.Spawn(site,game.Me);
            bool clean=Check(w.live&&w.visible&&!w.Bisected&&!w.sever&&!w.crawl&&w.lost==0&&w.health==fullHealth,"spawn-state");
            clean&=Check(!Visible(top)&&!Visible(bottom)&&!Visible(w.TopCut)&&!Visible(w.BottomCut),"spawn-cut-visible");
            clean&=Check(!w.topLanded&&!w.lowerLanded&&ChestClipping(w,false),"spawn-left-cut-state");
            clean&=Check(w.hip.parent==hipParent&&w.chest.parent==chestParent&&w.knock==O,"spawn-rig");
            clean&=Check(WoundLedger.Contacts(w.rig)==0&&WoundLedger.Count(w.rig)==0,"spawn-wounds");
            foreach(var z in w.flesh)clean&=Check(z.alive&&z.mob==w,"spawn-zone");
            if(clean)resets++;
            if(paid&&Check(Paid(),"reward-at-spawn"))rewards++;
        }

        bool ChestClipping(Walker w,bool cut){
            int count=0;
            for(int i=0;i<w.rig.meshes.Length;i++){
                if(w.rig.meshes[i].transform.parent!=w.chest)continue;
                count++;
                block.Clear();
                w.rig.renderers[i].GetPropertyBlock(block);
                if((block.GetVector(clipPlane)!=Vector4.zero)!=cut)return false;
            }
            return count!=0;
        }

        static bool Rendered(Transform piece){
            var renderer=piece.GetComponent<MeshRenderer>();
            var filter=piece.GetComponent<MeshFilter>();
            return renderer&&renderer.enabled&&renderer.sharedMaterial&&filter&&filter.sharedMesh&&filter.sharedMesh.vertexCount>0;
        }
        static bool Lying(Vector3 axis)=>XZ(axis).sqrMagnitude>axis.y*axis.y;

        void Fall(Walker w,Transform top,Transform bottom,float knee,float dt,Summary stats){
            if(!Check(Finite(top)&&Finite(bottom)&&Valid(w.SinkAt)&&w.SinkAt>w.SettleAt,"initial-pose"))return;
            Check(Rendered(top)&&Rendered(bottom),"missing-cut-geometry");
            var origin=new Pair(top,bottom);
            var last=origin;
            var rest=origin;
            float peak=origin.Gap,angleA=0,angleB=0;
            bool independent=false,atRest=false,still=true,aboveFloor=true;
            int restFrames=0;
            // Stop before the intentional sink. Observe the entire quiet interval
            // after the last authored settle step, not just its final sample.
            while(w.fall+dt<w.SinkAt){
                float before=w.fall;
                game.Burial(w,dt);
                frames++;
                if(!Check(w.fall>before&&w.visible&&!w.live&&w.Bisected,"interrupted-fall"))return;
                if(!Check(w.TopCut==top&&w.BottomCut==bottom&&Visible(top)&&Visible(bottom)&&Finite(top)&&Finite(bottom),"invalid-cut"))return;
                last=new Pair(top,bottom);
                // Same dry-plane clearance as WalkerReview.Floor.
                aboveFloor&=last.a.y>=-.015f&&last.b.y>=-.015f;
                peak=Max(peak,last.Gap);
                angleA=Max(angleA,Quaternion.Angle(last.qa,origin.qa));
                angleB=Max(angleB,Quaternion.Angle(last.qb,origin.qb));
                independent|=last.relative!=origin.relative||last.relativeQ!=origin.relativeQ;
                if(w.fall<=w.SettleAt)continue;
                if(!atRest){atRest=true;rest=last;}
                else{
                    stats.drift=Max(stats.drift,last.Drift(rest));
                    stats.turn=Max(stats.turn,last.Turn(rest));
                    still&=last.Same(rest);
                }
                restFrames++;
            }
            float floorA=w.ground.Height(last.a),floorB=w.ground.Height(last.b);
            stats.Record(peak,angleA,angleB,last,floorA,floorB);
            Check(w.damaged&&w.topLanded&&w.lowerLanded&&restFrames>1,"no-rest-window");
            Check(Rendered(top)&&Rendered(bottom),"hidden-at-rest");
            Check(independent&&last.a!=last.b,"rigid-or-coincident");
            Check(angleA>0&&angleB>0&&last.a!=origin.a&&last.b!=origin.b,"unmoved-half");
            Check(Lying(w.chest.up)&&Lying(w.legs[0].end-w.hip.position)&&Lying(w.legs[1].end-w.hip.position),"upright-at-rest");
            // Compare against this model's own standing knee rather than forcing
            // a single centre height or a particular local cap normal on all rigs.
            Check(last.a.y-floorA<knee&&last.b.y-floorB<knee,"not-grounded");
            Check(aboveFloor,"below-floor");
            Check(still,"rest-drift");
        }
    }
}
