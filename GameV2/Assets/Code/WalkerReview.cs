using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;
using End=Walker.Ending;
using Area=Walker.HitArea;

public sealed partial class Chime
{
    // Called by reflection from JourneyReview.SoloCheck in a dedicated fresh scene.
    // No DoTick, new actors, renders, transitions, or edits to shared meshes.
    [UnityEngine.Scripting.Preserve]
    public void VerifyWalkers(){
        var audit=new WalkerAudit(this);
        bool complete=false;
        var counters=(hp,wrath,kills,hitStop,feedback,camKick,shake,bladeWounds,pelletWounds,numbers);
        var lighting=(Fresco.impact,Fresco.waveIndex);
        var feet=(Vector4[])Fresco.feet.Clone();
        var waves=(Vector4[])Fresco.waves.Clone();
        var random=Random.state;
        try{
            if(mode!=Mode.Play||knight==null||room==null||walkers.Count<6)
                throw new System.InvalidOperationException("VerifyWalkers requires a fresh BeginPlay with the six pooled actors");
            numbers=false;
            audit.Run();
            complete=true;
        }finally{
            bool restored=false;
            try{
                audit.Release();
                (hp,wrath,kills,hitStop,feedback,camKick,shake,bladeWounds,pelletWounds,numbers)=counters;
                (Fresco.impact,Fresco.waveIndex)=lighting;
                System.Array.Copy(feet,Fresco.feet,feet.Length);
                System.Array.Copy(waves,Fresco.waves,waves.Length);
                Random.state=random;
                RefreshZones();
                restored=true;
            }finally{
                audit.Report(complete&&restored);
            }
        }
        // SoloCheck uses an exception to signal a failed process, not the log text.
        if(audit.Errors!=0)throw new System.InvalidOperationException("Walker audit failed. See AUDIT WALKERS.");
    }

    sealed class WalkerAudit
    {
        readonly Chime game;
        readonly List<Walker> used=new List<Walker>(6);
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly int nodeId=Shader.PropertyToID("_WoundNodes");
        readonly int textureId=Shader.PropertyToID("_WoundData");
        readonly HashSet<End> all=new HashSet<End>();
        readonly Vector3[,] samples=new Vector3[18,8];
        int checks,errors,models,deaths,water,dry,frames,clears,kept,isolated,events;
        float minY=float.PositiveInfinity,maxDrift;
        string phase="setup",model="none";
        End expected;
        public int Errors=>errors;
        public WalkerAudit(Chime chime){game=chime;}

        void Expect(bool ok,string reason){
            checks++;
            if(ok)return;
            if(++errors<=14)
                Debug.Log($"AUDIT WALKERS fail={reason} rig={model} expected={expected} phase={phase} frame={frames}");
        }
        public void Report(bool complete){
            Debug.Log($"AUDIT WALKERS ok={complete&&errors==0} level={Chapter.Level} models={models} endings={all.Count} deaths={deaths} dry={dry} water={water} samples={frames} hits={events} kept={kept} clears={clears} isolated={isolated} minJointY={minY:F4} maxDrift={maxDrift:F6} checks={checks} errors={errors} phase={phase}");
        }
        public void Release(){
            foreach(var w in used){
                // Exercise the same per-instance cleanup as the pool, even after a failure.
                if(WoundLedger.Contacts(w.rig)!=0||WoundLedger.Count(w.rig)!=0)w.Spawn(O,F);
                w.Passes(0);
                w.live=false;
                w.root.gameObject.SetActive(false);
            }
        }

        // A projected wound can span multiple batches. Read back the renderer's
        // property block in addition to the ledger. Do not equate nodes with hits.
        int Uploaded(Walker w){
            int total=0;
            foreach(var renderer in w.rig.renderers){
                block.Clear();
                renderer.GetPropertyBlock(block);
                int n=RoundToInt(block.GetFloat(nodeId));
                if(n<=0)continue;
                var texture=block.GetTexture(textureId);
                Expect(texture&&texture!=Texture2D.blackTexture,"missing-wound-map");
                total+=n;
            }
            return total;
        }
        readonly struct History
        {
            public readonly int contacts,marks,nodes;
            public History(Walker actor,int uploaded){
                contacts=WoundLedger.Contacts(actor.rig);
                marks=WoundLedger.Count(actor.rig);
                nodes=uploaded;
            }
        }
        bool Unchanged(Walker w,History before){
            return WoundLedger.Contacts(w.rig)==before.contacts&&WoundLedger.Count(w.rig)==before.marks&&Uploaded(w)==before.nodes;
        }
        void ClearCheck(Walker w,bool afterDeath=false){
            bool reset=WoundLedger.Count(w.rig)==0&&WoundLedger.Contacts(w.rig)==0&&Uploaded(w)==0;
            Expect(reset,"respawn-left-wounds");
            Expect(w.live&&w.visible&&!w.sever&&w.lost==0&&!w.crawl&&!w.stump.gameObject.activeSelf&&!w.flying,"respawn-state");
            foreach(var z in w.flesh)Expect(z.alive&&z.mob==w,"disabled-zone-on-respawn");
            if(reset&&afterDeath)clears++;
        }
        void Ready(Walker w,Vector3 position,bool back=false){
            var facing=XZ(game.Me-position);
            if(facing.sqrMagnitude<.01f)facing=F;
            w.Spawn(position,position+(back?-facing:facing));
            ClearCheck(w);
            for(int i=0;i<8;i++){w.life+=.1f;w.Pose(.1f);}
            foreach(var z in w.flesh)z.Refresh();
            Expect(w.hip.position.y>.8f&&w.skull.position.y>1.3f,"not-standing");
        }

        static Zone FindZone(Walker w,Area area,int sign){
            int side=sign<0?0:1;
            var arm=w.arms[side];var leg=w.legs[side];
            foreach(var z in w.flesh){
                if(z.sign!=0&&z.sign!=sign)continue;
                var bone=z.parent;
                switch(area){
                    case Area.Head:if(z.part==Part.Head&&bone==w.skull)return z;break;
                    case Area.Chest:if(z.part==Part.Torso&&bone==w.chest)return z;break;
                    case Area.Belly:if(z.part==Part.Torso&&bone==w.hip)return z;break;
                    case Area.UpperArm:if(z.part==Part.Arm&&bone==arm.upper)return z;break;
                    case Area.Forearm:if(z.part==Part.Arm&&bone.parent==arm.lower)return z;break;
                    case Area.Thigh:if(z.part==Part.Leg&&bone==leg.upper)return z;break;
                    case Area.Knee:if(z.part==Part.Leg&&bone.parent==leg.upper)return z;break;
                    case Area.Ankle:if(z.part==Part.Leg&&bone.parent==leg.tip)return z;break;
                }
            }
            throw new System.InvalidOperationException($"Missing {w.rig.id} {area} zone, sign {sign}");
        }

        History Strike(Walker w,Area area,Damage weapon,Vector3 direction,int sign,float loss=200){
            var z=FindZone(w,area,sign);
            z.Refresh();
            Expect(z.alive,"target-disabled");
            int old=WoundLedger.Count(w.rig),contacts=WoundLedger.Contacts(w.rig);
            Vector3 travel=w.root.TransformDirection(direction.normalized);
            game.DamageWalker(w,z,z.point-travel*z.radius,travel,loss,weapon);
            events++;
            var result=new History(w,Uploaded(w));
            Expect(w.area==area,"wrong-hit-area");
            Expect(result.contacts==contacts+1,"missing-or-duplicate-contact");
            Expect(result.marks>old&&result.nodes>0,"missing-projection");
            // The cone can graze an ankle. Require several hits on the central
            // chest case below, but allow a single successful peripheral pellet.
            if(weapon==Damage.Pellets)Expect(result.marks-old<=11,"pellet-projection");
            return result;
        }

        void Joint(Vector3 p,float floor,string name){
            float height=p.y-floor;
            if(float.IsNaN(p.sqrMagnitude)||float.IsInfinity(p.sqrMagnitude)||height<-.015f||height>4.5f){
                Expect(false,$"joint-{name}-at-{p:F3}-floor-{floor:F3}");
                return;
            }
            minY=Min(minY,height);
        }
        void Floor(Walker w){
            // During immersion the rig (not the actor) bobs in a shallow band.
            // Test the offset itself before using that plane for joint clearance.
            float floor=w.rig.root.position.y-w.supportRise;
            Expect(w.supportRise>=0&&w.supportRise<=.246f,"invalid-ground-height");
            Expect(Abs(w.Pos.y)<.001f&&Abs(floor)<(w.wet?.052f:.001f),"root-below-floor");
            Expect(w.hip.position.y-floor>.095f,"pelvis-below-floor");
            Joint(w.hip.position,floor,"pelvis");
            Joint(w.chest.TransformPoint(Y(.32f)),floor,"sternum");
            Joint(w.skull.position,floor,"head");
            for(int i=0;i<2;i++){
                var a=w.arms[i];var l=w.legs[i];
                int sign=i*2-1;
                Joint(a.upper.position,floor,"shoulder");
                Joint(l.bend,floor,"knee");
                // Femur and tibia pivots are at the model origin in this rig.
                // Use the physical ankle instead of lower.position.
                Joint(l.tip.TransformPoint(Y(.131f)),floor,"ankle");
                if(w.lost==sign){
                    Joint(a.lower.TransformPoint(Y(-.174f)),floor,"loose-arm");
                }else{
                    Joint(a.lower.position,floor,"elbow");Joint(a.tip.position,floor,"wrist");
                }
            }
            if(w.sever){
                Expect(w.flying&&w.stump.gameObject.activeInHierarchy,"missing-cut");
                if(w.flying)Joint(w.stump.position,floor,"cut");
            }
        }

        void Capture(Walker w,int index,int slot){
            var root=w.root;
            samples[index,slot]=root.InverseTransformPoint(w.hip.position);
            samples[index,slot+1]=root.InverseTransformPoint(w.chest.TransformPoint(Y(.39f)));
            samples[index,slot+2]=root.InverseTransformPoint(w.legs[0].bend);
            samples[index,slot+3]=root.InverseTransformPoint(w.arms[1].upper.position);
        }
        bool Different(int index,int other){
            for(int j=0;j<8;j++)
                if((samples[index,j]-samples[other,j]).sqrMagnitude>.03f*.03f)return true;
            return false;
        }

        void Fall(Walker w,int index,History history,bool waterExpected){
            const float dt=1f/60;
            bool mid=false,late=false,locked=false,landed=false,rest=false;
            Vector3 fixedRoot=O;
            phase="fall";
            for(int i=0;i<500&&w.visible;i++){
                game.Burial(w,dt);
                frames++;
                if(!w.visible)break;
                if(w.fall<=w.SinkAt){
                    Floor(w);
                    if(w.firstContact||w.damaged){
                        if(!locked){fixedRoot=w.Pos;locked=true;}
                        maxDrift=Max(maxDrift,(fixedRoot-w.Pos).magnitude);
                        Expect((fixedRoot-w.Pos).sqrMagnitude<.000001f,"sliding-after-contact");
                    }
                    if(!mid&&w.fall>=.43f*w.landAt){Capture(w,index,0);mid=true;}
                    if(!late&&w.fall>=.87f*w.landAt){Capture(w,index,4);late=true;}
                    if(!landed&&w.damaged){
                        landed=true;
                        Expect(Abs(w.fall-w.landAt)<=dt+.0001f,"impact-time");
                        Expect(w.wet==waterExpected,"wrong-surface");
                        Expect(Unchanged(w,history),"wounds-at-impact");
                    }
                    if(!rest&&w.fall>w.SettleAt+.08f){
                        rest=true;
                        Expect(w.hip.position.y<.34f+w.supportRise&&w.chest.TransformPoint(Y(.31f)).y<.38f+w.supportRise,"floating-body");
                        Expect(Unchanged(w,history),"wounds-at-rest");
                    }
                }else{
                    phase="retiring";
                    Expect(Abs(w.Pos.y+.94f*w.fade)<.001f&&w.fade>=0&&w.fade<=1,"sink-offset");
                }
                Expect(WoundLedger.Count(w.rig)==history.marks,"lost-marks-before-respawn");
            }
            phase="inactive";
            Expect(mid&&late&&landed&&rest,"incomplete-trajectory");
            Expect(!w.visible&&!w.live&&w.fall>=w.RetireAt&&w.fall<w.RetireAt+dt+.001f,"wrong-retirement");
            Expect(!waterExpected||w.secondContact,"missing-second-splash");
            Expect(Fresco.feet[6+w.id].sqrMagnitude<.000001f,"stale-contact-shadow");
            bool retained=Unchanged(w,history);
            Expect(retained,"wounds-lost-on-disable");
            if(retained)kept++;
            if(w.wet)water++;else dry++;
        }

        void Model(Walker w,Walker control){
            model=w.rig.id;
            int startErrors=errors,observed=0;
            var reached=new HashSet<End>();
            phase="control";
            Expect(control.rig.id==model&&control.rig!=w.rig,"control-rig");
            Expect(w.flesh.Count==15&&w.rig.Duration("fall")>2&&w.rig.Duration("action")>3,"rig-contract");
            var mapped=new HashSet<Zone>{FindZone(w,Area.Head,1),FindZone(w,Area.Chest,1),FindZone(w,Area.Belly,1)};
            for(int s=-1;s<=1;s+=2){
                mapped.Add(FindZone(w,Area.UpperArm,s));
                mapped.Add(FindZone(w,Area.Forearm,s));
                mapped.Add(FindZone(w,Area.Thigh,s));
                mapped.Add(FindZone(w,Area.Knee,s));
                mapped.Add(FindZone(w,Area.Ankle,s));
                // The lower-leg sphere covers the shaft between knee and boot.
                var shin=w.legs[s>0?1:0].lower;
                foreach(var z in w.flesh)
                    if(z.part==Part.Leg&&z.sign==s&&z.parent.parent==shin)mapped.Add(z);
            }
            Expect(mapped.Count==15,"zone-layout");
            Ready(control,V(11,0,1.9f));
            var proof=Strike(control,Area.Chest,Damage.Fist,-F,1,2);
            Expect(control.live,"control-killed");

            void Case(End kind,Area area,Damage weapon,Vector3 direction,int sign=1,bool back=false){
                int index=observed++;
                expected=kind;
                bool wet=(index+w.id)%2==0;
                // Both points are clear of columns and remain on the same surface
                // over the entire range of the production knockback impulse.
                var at=wet?V(0,0,-1.7f):V(-10.6f,0,.8f);
                phase="ready";
                Ready(w,at,back);
                if(kind==End.LastReach){
                    phase="amputation";
                    var first=Strike(w,Area.Ankle,Damage.Swing,Rt,-1,78);
                    Expect(w.live&&w.crawl&&w.lost==-2,"crawler-unavailable");
                    Expect(!FindZone(w,Area.Ankle,-1).alive,"detached-zone-active");
                    for(int i=0;i<34;i++){
                        w.life+=1f/60;
                        w.Pose(1f/60);
                    }
                    Expect(Unchanged(w,first),"wounds-during-crawl");
                }
                phase="strike";
                var history=Strike(w,area,weapon,direction,sign);
                Expect(!w.live&&w.visible&&w.health<=0,"missing-kill");
                if(w.live)return;
                Expect(w.ending==kind,"selected-"+w.ending);
                if(back)Expect(w.rear,"rear-not-recognized");
                if(area==Area.Head)Expect(w.lost==3,"head-not-detached");
                if(kind==End.Cradle)Expect(w.lost==sign,"arm-not-detached");
                if(kind==End.Backblast)Expect(history.marks>1,"single-pellet");
                foreach(var z in w.flesh)Expect(!z.alive,"dead-zone-active");
                reached.Add(w.ending);all.Add(w.ending);
                deaths++;
                Fall(w,index,history,wet);
                for(int j=0;j<index;j++)Expect(Different(index,j),"duplicate-motion-"+j);
                phase="respawn";
                // Intentionally do not invoke Clear here. Only the production Spawn
                // must remove the victim's marks. A second rig shares the same meshes.
                w.Spawn(at,at+F);
                ClearCheck(w,true);
                bool isolatedOK=Unchanged(control,proof);
                Expect(isolatedOK,"other-instance-wounds-changed");
                if(isolatedOK)isolated++;
            }
            Case(End.KneelingHeadless,Area.Head,Damage.Heavy,-F);
            Case(End.ChinLift,Area.Head,Damage.Pellets,-F);
            Case(End.FaceFirst,Area.Chest,Damage.Swing,F,1,true);
            Case(End.Whiplash,Area.Head,Damage.Swing,Rt);
            Case(End.BrokenGuard,Area.UpperArm,Damage.Fist,-F,-1);
            Case(End.Cradle,Area.Forearm,Damage.Swing,-F,1);
            Case(End.Cartwheel,Area.UpperArm,Damage.Heavy,-Rt,-1);
            Case(End.LowSweep,Area.Ankle,Damage.Heavy,Rt,1);
            Case(End.Kneecaps,Area.Knee,Damage.Pellets,-F,-1);
            Case(End.Split,Area.Ankle,Damage.Pellets,-F,-1);
            Case(End.LastReach,Area.Chest,Damage.Swing,-Rt);
            Case(End.Skewer,Area.Chest,Damage.Thrown,-F);
            Case(End.Backblast,Area.Chest,Damage.Pellets,-F);
            Case(End.Fold,Area.Belly,Damage.Fist,-F);
            Case(End.Hook,Area.Chest,Damage.Return,F);
            Case(End.Pyre,Area.Chest,Damage.Flare,-F);
            Case(End.Hammer,Area.Belly,Damage.Heavy,-U);
            Case(End.Broadside,Area.Chest,Damage.Swing,-Rt);
            phase="coverage";
            Expect(reached.Count==18&&observed==18,"not-all-endings");
            models++;
            Debug.Log($"AUDIT WALKERS rig={model} ok={startErrors==errors} endings={reached.Count}/18 errors={errors-startErrors}");
        }
        // Independent of the 54 death profiles. Follow the real Deal -> Mark path
        // three times on the same living rig without waiting for stagger to end.
        void FollowUp(Walker w){
            model=w.rig.id;
            phase="chain";
            Ready(w,V(0,0,-2));
            w.health=145;
            const float dt=1f/60;
            var chest=FindZone(w,Area.Chest,1);
            float largest=0,loss=0;
            for(int j=0;j<3;j++){
                chest.Refresh();
                var previous=w.chest.localRotation;
                var d=j==0?Rt:j==1?-Rt:F;
                var before=w.health;
                int wounds=WoundLedger.Count(w.rig);
                var dir=w.root.TransformDirection(d);
                game.Deal(chest,chest.point-dir*chest.radius,dir,j<2?9:58,j<2?Damage.Fist:Damage.Return);
                float damage=before-w.health;
                if(j==2)loss=damage;
                Expect(damage>0&&w.live&&w.hurt>0,"ignored-followup");
                Expect(WoundLedger.Count(w.rig)>wounds&&WoundLedger.Contacts(w.rig)==j+1,"missing-followup-mark");
                for(int n=0;n<7;n++){
                    w.life+=dt;w.Pose(dt);
                    if(n==0&&j!=0)largest=Max(largest,Quaternion.Angle(previous,w.chest.localRotation));
                }
            }
            Expect(loss>=57.99f&&largest<23,"return-or-reaction-jump");
            phase="terrain";
            var floor=w.ground;
            Expect(floor!=null&&floor.matched&&floor.high>.05f,"dressing-layout");
            if(floor==null)return;
            Ready(w,O);
            var boot=w.legs[0].tip;
            var pad=XZ(boot.TransformPoint(Z(.066f)));
            w.root.position=floor.highPoint-pad;
            for(int j=0;j<12;j++)w.Pose(dt);
            float lift=boot.TransformPoint(Z(.066f)).y;
            Expect(lift>floor.high*.52f,"rubble-support");
            float step=0;
            if(Chapter.Level!=3){
                float lip=Chapter.Level==1?19.81f:20.06f;
                float height=Chapter.Level==1?.171f:.184f;
                Ready(w,O);
                w.root.rotation=I;
                w.run=1;w.step=0;
                w.Pose(dt);
                w.root.position=Z(lip+.018f-boot.TransformPoint(Z(.185f)).z);
                for(int j=0;j<12;j++)w.Pose(dt);
                step=boot.TransformPoint(Z(.185f)).y;
                Expect(step>=height-.024f,"stair-toe");
            }
            float wall=float.PositiveInfinity,column=float.PositiveInfinity;
            for(int scenario=0;scenario<2;scenario++){
                phase=scenario==0?"wall":"column";
                var pier=V(7.8f,0,10);
                var origin=scenario==0?X(15.32f):pier-X(1.21f);
                w.Spawn(origin,origin+F);
                w.spawn=1;w.Pose(dt);chest.Refresh();
                game.Deal(chest,chest.point-Rt*chest.radius,Rt,120,Damage.Pellets);
                Expect(!w.live,"obstacle-hit");
                for(int j=0;j<144&&!w.live;j++){
                    game.Burial(w,dt);
                    if(w.fall<w.landAt*.76f)continue;
                    Floor(w);
                    void Measure(Vector3 marker){
                        if(scenario==0)wall=Min(wall,15.73f-marker.x);
                        else column=Min(column,XZ(marker-pier).magnitude-.88f);
                    }
                    Measure(w.skull.position);
                    Measure(w.chest.TransformPoint(Y(.31f)));
                    for(int i=0;i<2;i++){
                        Measure(w.arms[i].tip.position);
                        Measure(w.legs[i].end);
                    }
                }
            }
            Expect(wall>.025f&&column>.025f,"wall-or-pier");
            Debug.Log($"AUDIT WALKERS terrain rig={model} return={loss:F2} handoffDeg={largest:F2} rubble={lift:F3} step={step:F3} wall={wall:F3} column={column:F3} layout={floor.matched}");
        }

        public void Run(){
            if(Fresco.feet.Length<12)throw new System.InvalidOperationException("Walker pool needs 12 floor contacts");
            for(int i=0;i<6;i++){
                var w=game.walkers[i];
                if(w.visible||w.live||WoundLedger.Contacts(w.rig)!=0||WoundLedger.Count(w.rig)!=0)
                    throw new System.InvalidOperationException("Walker verification requires unused actors");
            }
            var types=new HashSet<string>();
            for(int i=0;i<3;i++){
                var w=game.walkers[i];var control=game.walkers[i+3];
                used.Add(w);used.Add(control);
                types.Add(w.rig.id);
                Model(w,control);
                FollowUp(w);
            }
            phase="done";
            Expect(types.SetEquals(new[]{"monk","cantor","guard"}),"missing-model");
            Expect(deaths==54&&kept==54&&clears==54&&isolated==54&&all.Count==18,"coverage");
            Expect(water==27&&dry==27,"surface-coverage");
        }
    }
}
