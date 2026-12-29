using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

// Synchronous -audit Beast entry point, after BeginPlay. No render, simulation tick,
// scene reload or live damage. The probe shares read-only art with the actual boss.
public sealed partial class Chime
{
    static void BeastLog(FormattableString line)=>Debug.Log("AUDIT BEAST "+FormattableString.Invariant(line));

    public void VerifyBeast(){
        if(beast==null||beast.rig==null||mode!=Mode.Play)
            throw new InvalidOperationException("VerifyBeast requires BeginPlay.");
        var savedRandom=UnityEngine.Random.state;
        var savedFeet=(Vector4[])Fresco.feet.Clone();
        var savedTorch=Fresco.torch;
        var savedBoss=Fresco.boss;
        float savedClock=Fresco.time;
        int originalArms=beast.Intact,originalMarks=WoundLedger.Count(beast.rig);
        var probe=new BeastSurvey(this);
        try{
            UnityEngine.Random.InitState(5703+Chapter.Level);
            Fresco.time=0;
            probe.Run();
        }catch(Exception error){
            BeastLog($"FAIL level={Chapter.Level} stage={probe.stage} reason={error.Message}");
            throw;
        }finally{
            try{probe.Dispose();}
            finally{
                UnityEngine.Random.state=savedRandom;
                savedFeet.CopyTo(Fresco.feet,0);
                Fresco.torch=savedTorch;Fresco.boss=savedBoss;Fresco.time=savedClock;
            }
        }
        if(originalArms!=beast.Intact||originalMarks!=WoundLedger.Count(beast.rig))
            throw new InvalidOperationException("Live boss changed during audit.");
        BeastLog($"PASS level={Chapter.Level} rig={beast.rig.id} samples={probe.samples} geometry={probe.scans} zones={probe.checks} cuts=2 falls=2");
    }

    // Read only the morph batches of the selected DCM4 keys. The CPU mesh is the
    // bind pose, so inspecting its bounds alone would miss bent ribs and talons.
    sealed class BeastBank : IDisposable
    {
        FileStream input;
        long start;
        byte[] left,right;
        float[] half;
        public int[] first;
        static void SkipLabel(BinaryReader r){
            int count=r.ReadInt32();
            r.BaseStream.Seek(count,SeekOrigin.Current);
        }
        public BeastBank(AtelierRig rig){
            first=new int[rig.meshes.Length];
            for(int j=0;j<first.Length;j++)first[j]=-1;
            if(rig.id!="morok")return;
            input=File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Atelier",rig.id+".dcm"));
            try{
                using(var r=new BinaryReader(input,System.Text.Encoding.UTF8,true)){
                    if(r.ReadInt32()!=AtelierRig.Version)throw new InvalidDataException("Boss audit DCM version");
                    SkipLabel(r);
                    int n=r.ReadInt32();
                    for(int i=0;i<n;i++){input.Position+=4;SkipLabel(r);input.Position+=40;}
                    int dim=r.ReadInt32();
                    input.Position+=12L*dim*dim;
                    int batches=r.ReadInt32(),largest=0;
                    if(batches!=first.Length)throw new InvalidDataException("Boss audit batch count");
                    for(int i=0;i<batches;i++){
                        input.Position+=4;
                        bool morph=r.ReadInt32()!=0;
                        SkipLabel(r);input.Position+=24;
                        int count=r.ReadInt32(),indices=r.ReadInt32();
                        long vb=input.Position;
                        if(count!=rig.meshes[i].sharedMesh.vertexCount)throw new InvalidDataException("Boss audit mesh size");
                        if(morph){
                            input.Position+=48;
                            first[i]=(int)r.ReadSingle();
                            largest=Max(largest,count);
                        }
                        input.Position=vb+52L*count+(count>=65535?4L:2L)*indices;
                    }
                    int driven=r.ReadInt32();
                    input.Position+=4L*driven;
                    int clips=r.ReadInt32();
                    for(int i=0;i<clips;i++){
                        SkipLabel(r);input.Position+=4;
                        int keys=r.ReadInt32();
                        input.Position+=8+40L*keys*driven;
                    }
                    int morphCount=r.ReadInt32(),frames=r.ReadInt32();
                    start=input.Position;
                    if(start+12L*morphCount*frames+4!=input.Length||largest==0)
                        throw new InvalidDataException("Boss audit pose layout");
                    left=new byte[largest*12];right=new byte[largest*12];
                    half=new float[65536];
                    for(int i=0;i<half.Length;i++)half[i]=HalfToFloat((ushort)i);
                }
            }catch{Dispose();throw;}
        }
        public void Dispose(){input?.Dispose();}
        void Fetch(byte[] dst,int offset,int size){
            input.Position=start+4L*offset;
            int at=0;
            while(at<size){
                int got=input.Read(dst,at,size-at);
                if(got==0)throw new EndOfStreamException("Boss morph");
                at+=got;
            }
        }
        float Value(int i,float blend){
            float a=half[left[i]|(left[i+1]<<8)],b=half[right[i]|(right[i+1]<<8)];
            return a+(b-a)*blend;
        }
        public void Deform(int id,int a,int b,float blend,Vector3[] rest,Vector3[] posed){
            Fetch(left,a+first[id]*3,rest.Length*12);
            Fetch(right,b+first[id]*3,rest.Length*12);
            for(int i=0,j=0;i<rest.Length;i++,j+=12)
                posed[i]=rest[i]+V(Value(j,blend),Value(j+2,blend),Value(j+4,blend));
        }
    }

    sealed class BeastSurface
    {
        public readonly Mesh mesh;
        public readonly Transform space,bone;
        readonly MeshRenderer renderer;
        readonly Vector3[] rest,posed;
        readonly int index;
        readonly BeastBank bank;
        int a=-1,b=-1;
        float fraction=-1;
        Matrix4x4 matrix;
        public bool visible;
        public float low;
        public BeastSurface(AtelierRig rig,BeastBank bank,int index){
            this.bank=bank;this.index=index;
            var filter=rig.meshes[index];
            renderer=rig.renderers[index];space=filter.transform;bone=space.parent;
            mesh=filter.sharedMesh;rest=mesh.vertices;
            posed=bank.first[index]<0?rest:new Vector3[rest.Length];
        }
        void Pose(int x,int y,float t){
            if(x==a&&y==b&&fraction==t)return;
            bank.Deform(index,x,y,t,rest,posed);
            a=x;b=y;fraction=t;
        }
        float Lowest(Matrix4x4 m){
            float value=float.PositiveInfinity;
            for(int i=0;i<posed.Length;i++){
                var p=posed[i];
                float y=m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13;
                if(y<value)value=y;
            }
            return value;
        }
        public void Snapshot(){
            visible=renderer.enabled&&space.gameObject.activeInHierarchy;
            if(!visible)return;
            if(bank.first[index]>=0){
                var mat=renderer.sharedMaterial;
                Pose(mat.GetInteger("_PoseA"),mat.GetInteger("_PoseB"),mat.GetFloat("_PoseT"));
            }
            matrix=space.localToWorldMatrix;
            low=Lowest(matrix);
        }
        public float Detached(MeshFilter part){
            if(bank.first[index]>=0){
                var mp=new MaterialPropertyBlock();
                part.GetComponent<MeshRenderer>().GetPropertyBlock(mp);
                int x=mp.GetInteger("_PoseA"),y=mp.GetInteger("_PoseB");
                float t=mp.GetFloat("_PoseT");
                if(x!=a||y!=b||Abs(t-fraction)>.0001f)throw new InvalidOperationException("Detached morph changed");
            }
            return Lowest(part.transform.localToWorldMatrix);
        }
        // A vertex within the sphere is an actual witness of overlap. A miss is
        // reported as a conservative vertex gap, not an exact triangle distance.
        public float Gap(Vector3 center,float radius){
            float best=float.PositiveInfinity,r2=radius*radius;
            for(int i=0;i<posed.Length;i++){
                var p=matrix.MultiplyPoint3x4(posed[i]);
                float d=(p-center).sqrMagnitude;
                if(d<=r2)return 0;
                if(d<best)best=d;
            }
            return Sqrt(best)-radius;
        }
    }

    sealed class BeastSurvey : IDisposable
    {
        readonly Chime game;
        readonly int level=Chapter.Level;
        readonly Rupture[] cuts={new Rupture(),new Rupture()};
        readonly List<Zone> target=new List<Zone>();
        readonly BeastPose pose=new BeastPose();
        readonly Vector3[] oldEdge=new Vector3[2];
        readonly List<string> errors=new List<string>();
        Morok actor;
        Zone face,weak,chest;
        BeastBank bank;
        BeastSurface[] surfaces;
        BeastSurface[][] binding;
        Vector3[] fractureVertices;
        Vector3 home;
        float heading=31;
        public string stage="setup";
        public int samples,scans,checks;
        int misses,criticalMisses,steps,contacts,openChecks,clothChecks,clothBlows;
        float maxSeam,frostLow=100;
        float heelHeight,heelDrift,elbowStep,legStep,minBend=180,maxBend;
        int stance=-1;
        Vector3 plantedHeel;
        readonly Quaternion[] lastJoint=new Quaternion[10];
        float worstGap,rootError,largestJump,minimum=100,walkLow=100,walkHigh=-100;
        string missed="none",lowest="none";
        bool previous;
        public BeastSurvey(Chime host){game=host;}
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static void Require(bool good,string message){
            if(!good)throw new InvalidOperationException(message);
        }
        void Fault(string what){
            if(errors.Count<10&&!errors.Contains(what))errors.Add(what);
        }
        static void Remove(Transform tr){
            if(!tr)return;
            tr.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(tr.gameObject);
        }
        public void Dispose(){
            bank?.Dispose();
            for(int i=0;i<cuts.Length;i++)Remove(cuts[i].fallen);
            if(actor==null)return;
            WoundLedger.Clear(actor.rig);
            // The deforming material belongs to this rig, unlike the cached basis.
            var renderers=actor.rig.renderers;
            for(int i=0;i<renderers.Length;i++){
                var mat=renderers[i].sharedMaterial;
                if(mat&&mat!=game.beast.rig.renderers[i].sharedMaterial&&mat.IsKeywordEnabled("ATELIER_MOTION")){
                    UnityEngine.Object.Destroy(mat);break;
                }
            }
            Remove(actor.root);
        }
        BeastSurface[] Attach(Zone zone){
            var linked=new List<BeastSurface>();
            if(level==2&&zone.part==Part.Leg){
                foreach(var s in surfaces)if(s.bone.IsChildOf(actor.rig.nodes[228]))linked.Add(s);
            }else if(level==3&&zone==weak){
                foreach(var s in surfaces)if(s.bone==actor.rig.nodes[88]||s.bone==actor.rig.nodes[102])linked.Add(s);
            }else{
                // Mesh anchors can be a socket's parent (talon), descendants
                // (robe, skull, sphere), or a rigid batch one group higher.
                foreach(var s in surfaces)if(s.bone==zone.parent||s.bone.IsChildOf(zone.parent))linked.Add(s);
                for(var t=zone.parent.parent;t&&linked.Count==0;t=t.parent)
                    foreach(var s in surfaces)if(s.bone==t)linked.Add(s);
            }
            Require(linked.Count!=0,"No renderer for "+zone.parent.name);
            return linked.ToArray();
        }
        void Setup(){
            actor=new Morok();
            // The procedural mesh is uploaded without CPU access. Sample the
            // identical generator before upload, including both projecting rods.
            fractureVertices=FractureShape().pos.ToArray();
            actor.Animate(pose,.02f);
            actor.BuildZones(target,out face,out weak,out chest);
            string expected=level==1?"morok":level==2?"lich":"spine";
            int nodes=level==1?102:level==2?464:167;
            var rig=actor.rig;
            Require(rig.id==expected&&game.beast.rig.id==expected&&rig.nodes.Length==nodes,"Wrong chapter rig");
            Require(rig.triangles==game.beast.rig.triangles&&rig.root.parent==actor.root,"Unlinked model");
            int liveZones=0;
            foreach(var z in game.zones){
                if(z.mob!=null)continue;
                Require(z.parent.IsChildOf(game.beast.rig.root),"Live zone outside rig");
                liveZones++;
            }
            Require(liveZones==target.Count&&game.skull.parent==game.beast.face&&game.heart.parent==game.beast.bell&&
                game.chestZone.parent==game.beast.body,"Live zone contract");
            bank=new BeastBank(rig);
            surfaces=new BeastSurface[rig.meshes.Length];
            long tris=0;
            for(int i=0;i<surfaces.Length;i++){
                var filter=rig.meshes[i];
                Require(filter.sharedMesh==game.beast.rig.meshes[i].sharedMesh,"Different live mesh");
                for(int j=0;j<filter.sharedMesh.subMeshCount;j++)tris+=filter.sharedMesh.GetIndexCount(j)/3;
                surfaces[i]=new BeastSurface(rig,bank,i);
            }
            Require(tris==rig.triangles,"Mesh triangle count");
            binding=new BeastSurface[target.Count][];
            for(int j=0;j<target.Count;j++)binding[j]=Attach(target[j]);
            home=V(.65f,0,-1.7f);
            actor.root.SetPositionAndRotation(home,Q(0,heading));
            BeastLog($"setup level={level} rig={rig.id} nodes={nodes} tris={tris} meshes={surfaces.Length} liveZones={liveZones}");
        }
        // Only the two sleeve branches belong to the severable shoulders.
        // Every other batch, including both shoulder pads, must stay visible.
        void CheckWinter(){
            var n=actor.rig.nodes;
            foreach(var surface in surfaces){
                if(surface.bone.IsChildOf(n[56])||surface.bone.IsChildOf(n[139]))continue;
                clothChecks++;
                if(!surface.visible||surface.space.parent!=surface.bone)Fault("missing/"+surface.bone.name);
                if(surface.bone.IsChildOf(n[451]))frostLow=Min(frostLow,surface.low);
            }
            void Seam(int child,int parent,Vector3 socket,float depth=0){
                Vector3 p=n[child].localPosition-socket;
                if(depth>0)p.z-=Clamp(p.z,0,depth);
                maxSeam=Max(maxSeam,p.magnitude);
                if(n[child].parent!=n[parent]||p.sqrMagnitude>.000025f)Fault("seam/"+child);
            }
            Seam(42,2,V(0,.638f,.382f),.141f); // deliberate crystal lift
            Seam(49,2,V(0,.039f,.313f));
            Seam(126,124,V(.112f,.054f,.299f));
            Seam(209,207,V(-.112f,.054f,.299f));
            Seam(124,2,V(.482f,.84f,-.015f));
            Seam(207,2,V(-.482f,.84f,-.015f));
            Seam(228,1,O);
            foreach(var part in surfaces){
                if(!part.bone.IsChildOf(n[228]))continue;
                if(part.bone.parent!=n[228]||part.bone.localPosition.sqrMagnitude>.05f*.05f)
                    Fault("robe/"+part.bone.name);
            }
            if(frostLow<-.005f)Fault("frost floor");
        }
        void CheckStride(){
            if(level==1&&pose.act==Hunt.Walk&&actor.blend>.85f){
                int halfStep=FloorToInt(actor.gait*2);
                float mid=Repeat(actor.gait,.5f);
                if(mid<.105f||mid>.395f)return;
                Vector3 heel=actor.rig.nodes[0].TransformPoint((halfStep&1)==0?
                    V(-1.72f,.001f,-.139f):V(1.908f,.003f,.437f));
                if(stance!=halfStep){plantedHeel=heel;stance=halfStep;}
                heelHeight=Max(heelHeight,heel.y);
                heelDrift=Max(heelDrift,XZ(heel-plantedHeel).magnitude);
                if(heel.y<-.01f||heel.y>.085f)Fault("heel height");
            }
            if(level!=3)return;
            bool walking=pose.act==Hunt.Walk||pose.act==Hunt.Bound||pose.act==Hunt.Sky;
            bool striking=pose.act==Hunt.Hook||pose.act==Hunt.Hammer;
            for(int j=0;j<4;j++){
                int k=118+25*(j&1)+(j>=2?12:0);
                for(int part=0;part<2;part++){
                    int slot=j*2+part;
                    var q=actor.rig.nodes[k+4*part].localRotation;
                    if(walking&&previous)legStep=Max(legStep,Quaternion.Angle(lastJoint[slot],q));
                    lastJoint[slot]=q;
                }
            }
            for(int i=0;i<2;i++){
                var arm=actor.arms[i];
                var q=arm.lower.localRotation;
                if(striking&&!actor.lost[i]){
                    if(previous)elbowStep=Max(elbowStep,Quaternion.Angle(lastJoint[8+i],q));
                    float bend=Vector3.Angle(arm.upper.position-arm.lower.position,arm.tip.position-arm.lower.position);
                    minBend=Min(minBend,bend);maxBend=Max(maxBend,bend);
                }
                lastJoint[8+i]=q;
            }
        }
        void StrikeWinter(int frame){
            // During the two watch intervals, hit the star, chest, both pads
            // and hem. The second interval has the stronger second-phase pose.
            int slot=frame-1;
            if(slot%4!=0||slot>16)return;
            Zone z=slot==0?weak:slot==4?chest:null;
            if(z==null){
                int sign=slot==8?-1:1;
                Part which=slot==16?Part.Leg:Part.Torso;
                foreach(var candidate in target)
                    if(candidate.sign==sign&&candidate.part==which&&candidate.alive){z=candidate;break;}
            }
            Require(z!=null,"Missing winter target");
            z.Refresh();
            actor.React(z,123,z.point,(-actor.Front+.43f*actor.Right).normalized,Damage.Heavy);
            clothBlows++;
        }
        float FractureLow(Transform cap){
            Require(cap&&cap.gameObject.activeInHierarchy&&cap.GetComponent<MeshRenderer>().enabled&&
                cap.GetComponent<MeshFilter>().sharedMesh.vertexCount==fractureVertices.Length,"Missing fracture face");
            var frame=cap.localToWorldMatrix;
            float y=100;
            foreach(var p in fractureVertices)
                y=Min(y,frame.m10*p.x+frame.m11*p.y+frame.m12*p.z+frame.m13);
            Require(Finite(y)&&y<90,"Invalid fracture height");
            return y;
        }
        void Scan(){
            scans++;
            float low=100,highest=-100,feet=100;
            Transform bottom=null;
            foreach(var surface in surfaces){
                surface.Snapshot();
                if(!surface.visible)continue;
                if(surface.low<low){low=surface.low;bottom=surface.bone;}
                if(level==1&&surface.bone==actor.rig.nodes[0]||
                   level==2&&surface.bone.IsChildOf(actor.rig.nodes[228])||
                   level==3&&(surface.bone==actor.legs[0].tip||surface.bone==actor.legs[1].tip||
                              surface.bone==actor.rig.nodes[138]||surface.bone==actor.rig.nodes[163])){
                    feet=Min(feet,surface.low);highest=Max(highest,surface.low);
                }
            }
            if(level==2)CheckWinter();
            Require(FootValid(feet,highest)&&bottom&&Finite(low),"Missing support geometry");
            float local=low-actor.Pos.y;
            if(local<minimum){
                minimum=local;
                lowest=FormattableString.Invariant($"{pose.act}@{pose.u:F3}/node{Array.IndexOf(actor.rig.nodes,bottom)}");
            }
            if(pose.act==Hunt.Walk||pose.act==Hunt.Watch){
                walkLow=Min(walkLow,feet);walkHigh=Max(walkHigh,feet);
                if(feet<-.085f||feet>(level==2?.96f:.31f))Fault("support/"+pose.act);
            }
            for(int j=0;j<target.Count;j++){
                var z=target[j];if(!z.alive)continue;
                float gap=float.PositiveInfinity;
                foreach(var surface in binding[j]){
                    if(!surface.visible)continue;
                    gap=Min(gap,surface.Gap(z.point,z.radius));
                    if(gap==0)break;
                }
                checks++;
                if(!Finite(gap)){Fault("empty/"+z.parent.name);continue;}
                if(gap>.001f)misses++;
                if(gap>worstGap){worstGap=gap;missed=pose.act+"/"+z.part+"/"+z.parent.name;}
                if((z==weak||z==face||z==chest)&&gap>.03f){criticalMisses++;Fault("vital/"+z.part);}
                if(gap>.12f)Fault("mesh/"+z.parent.name);
                float stop=10;
                if(!z.Ray(z.point+actor.Front*(2+z.radius),-actor.Front,0,ref stop,out var hit)||
                    Abs(stop-2)>.002f||Abs((hit-z.point).magnitude-z.radius)>.002f)Fault("ray/"+z.part);
            }
            if(pose.act==Hunt.Die&&pose.u>=1){
                BeastLog($"fall level={level} arms={actor.Intact} meshLow={local:F4} mask={actor.Mask.y:F3} core={actor.Core.y:F3} supports={feet:F3}/{highest:F3} lowestNode={Array.IndexOf(actor.rig.nodes,bottom)}");
                if(local<-.09f||local>.14f||actor.Mask.y>1.64f)Fault("fall/"+actor.Intact);
                if(actor.Intact==0){
                    float left=FractureLow(cuts[0].stump),right=FractureLow(cuts[1].stump);
                    BeastLog($"stumps level={level} leftLow={left:F4} rightLow={right:F4}");
                    if(Min(left,right)<-.01f)Fault("stump floor");
                }
            }
        }
        static bool FootValid(float bottom,float top)=>Finite(bottom)&&bottom<90&&top>=bottom;
        float Height(Hunt act,float u){
            if(level==3||act!=Hunt.Sky&&act!=Hunt.Bound)return 0;
            bool sky=act==Hunt.Sky;
            if(level==2)return (sky?2.16f:.77f)*Sin(PI*S(sky?.13f:.20f,sky?.76f:.66f,u));
            return sky?5.281f*S(.122f,.359f,u)*S(.752f,.555f,u):2.346f*Sin(PI*S(.177f,LeapHit,u));
        }
        bool WeakWindow(Hunt act,float u){
            if(act==Hunt.Toll)return level==1?u>.125f&&u<.559f:level==2?u>.12f&&u<.56f:u>.30f&&u<.64f;
            return act==Hunt.Sky&&(level==2?u>.16f&&u<.49f:level==3&&u>.33f&&u<.55f);
        }
        void Contact(){
            int i=pose.side>0?1:0;
            var p=actor.root.InverseTransformPoint(actor.Claw(i));
            var other=actor.root.InverseTransformPoint(actor.Claw(1-i));
            bool ok=true;
            if(pose.act==Hunt.Hook){
                if(level==2)ok=p.z>.49f&&p.y>1.27f;
                else ok=Abs(p.x)<.38f&&p.y>.69f&&p.y<1.78f&&Abs(p.z-(level==1?3.542f:4.075f))<.32f;
            }else if(level==1&&(pose.act==Hunt.Hammer||pose.act==Hunt.Toll)){
                ok=Abs(p.y)<.16f&&Abs(p.z-3.46f)<.18f;
                if(pose.act==Hunt.Hammer)ok&=Abs(other.y)<.16f&&Abs(other.z-3.46f)<.18f;
            }else if(level==3&&pose.act==Hunt.Hammer){
                ok=Abs(p.y)<.23f&&Abs(other.y)<.23f&&Min(p.z,other.z)>3.23f;
            }else if(pose.act==Hunt.Sky||pose.act==Hunt.Bound){
                if(level==1)ok=actor.Pos.y<.03f&&Max(p.y,other.y)<.68f;
                if(level==3)ok=Min(p.z,other.z)>3.45f;
            }
            contacts++;
            BeastLog($"contact level={level} act={pose.act} side={pose.side} u={pose.u:F3} tip={p.x:F3},{p.y:F3},{p.z:F3} oppositeY={other.y:F3} ok={ok}");
            if(!ok)Fault("contact/"+pose.act+"/"+i);
        }

        void Sample(float u,float dt,bool scan,bool contact){
            var act=pose.act;
            pose.u=u;pose.open=WeakWindow(act,u);
            if(act==Hunt.Wrath)pose.fury=S(0,.82f,u);
            float rise=Height(act,u);
            float yaw=heading;
            Vector3 place=home;
            if(act==Hunt.Walk){
                yaw+=29*u;
                pose.turn=23.2f;
                place+=Q(0,heading)*V(.42f*u,0,2.77f*u);
            }
            place+=Y(rise);
            actor.root.SetPositionAndRotation(place,Q(0,yaw));
            Fresco.time+=dt;
            actor.Animate(pose,dt);
            samples++;
            var v=actor.root.position-place;
            rootError=Max(rootError,v.magnitude);
            if(v.sqrMagnitude>.000001f||Vector3.Dot(actor.Front,Dir(yaw))<.99999f)Fault("root motion");
            if(pose.high>.01f&&(level!=1||act!=Hunt.Sky))Fault("unintended high");
            if(level==1&&act==Hunt.Sky&&u>.34f&&u<.55f&&pose.high<.94f)Fault("missing high");
            if(actor.footfalls!=0)steps++;
            foreach(var z in target){
                z.Refresh();
                if(!z.alive)continue;
                Require(Finite(z.point.sqrMagnitude)&&z.radius>0,"Invalid zone");
                if((z.point-place).sqrMagnitude>144)Fault("runaway zone");
            }
            if((weak.point-actor.Heart).sqrMagnitude>1e-6f||(face.point-actor.Mask).sqrMagnitude>1e-6f||
                (chest.point-actor.Core).sqrMagnitude>1e-6f)Fault("critical sockets");
            if(pose.open){
                openChecks++;
                var origin=XZ(actor.Pos)+actor.Front*5+Y(1.54f);
                float best=32;
                if(!weak.Ray(origin,(actor.Heart-origin).normalized,0,ref best,out _))Fault("weak ray");
            }
            for(int i=0;i<2;i++){
                var arm=actor.arms[i];
                Vector3 edge=actor.root.InverseTransformPoint(actor.Claw(i));
                Require(Finite(edge.sqrMagnitude)&&Finite(arm.tip.rotation.w),"Nonfinite joint");
                if(!actor.lost[i]&&previous)largestJump=Max(largestJump,(edge-oldEdge[i]).magnitude);
                oldEdge[i]=edge;
                float scale=level==1?1.09f:1.04f;
                if((arm.upper.position-arm.lower.position).magnitude>arm.a*scale||
                   (arm.lower.position-arm.tip.position).magnitude>arm.b*scale)Fault("joint separation");
            }
            CheckStride();
            previous=true;
            if(contact)Contact();
            if(scan||contact)Scan();
        }
        void Play(Hunt act,float seconds,int side=1,float eventAt=-1){
            stage=act.ToString();
            actor.ChangePose(pose.act,act,pose.u);
            pose.act=act;pose.side=side;pose.turn=0;
            pose.speed=act==Hunt.Walk?2.25f:0;
            int n=CeilToInt(seconds*36);
            float last=0;
            for(int frame=1;frame<=n;frame++){
                if(level==2&&act==Hunt.Watch)StrikeWinter(frame);
                float u=(float)frame/n;
                if(eventAt>last&&eventAt<u-.000001f){
                    Sample(eventAt,(eventAt-last)*seconds,true,true);
                    last=eventAt;
                }
                bool critical=eventAt>last&&Abs(u-eventAt)<.000001f;
                bool scan=frame==n/2||frame==n||
                    (act==Hunt.Walk||act==Hunt.Die||act==Hunt.Wrath||act==Hunt.Sky)&&(frame==n/4||frame==3*n/4)||
                    act==Hunt.Toll&&frame==n/3;
                Sample(u,(u-last)*seconds,scan,critical);
                last=u;
            }
            home=XZ(actor.Pos);heading=Az(actor.Front);
        }
        int AliveClaws(int sign){
            int count=0;
            foreach(var z in target)if(z.sign==sign&&z.part==Part.Claw&&z.alive)count++;
            return count;
        }
        void Cut(int i,Damage cause){
            stage="cut "+i;
            int s=i==0?-1:1;
            Zone claw=null;
            foreach(var z in target)if(z.sign==s&&z.part==Part.Claw&&z.alive){claw=z;break;}
            Require(claw!=null,"Missing claw");
            int opposite=AliveClaws(-s),intact=actor.Intact;
            var point=claw.point;var dir=(actor.Right*s+actor.Front).normalized;
            if(BreakJoint(actor,cuts,claw,point,dir,Damage.Pellets,18,out _,out _))Fault("pellets severed");
            Require(BreakJoint(actor,cuts,claw,point,dir,cause,157,out var cut,out _),"No sever");
            var w=cuts[i];
            Require(w.fallen&&w.stump&&w.fallen.gameObject.activeInHierarchy&&w.stump.gameObject.activeInHierarchy,"No detached group");
            if(actor.Intact!=intact-1||!actor.lost[i]||actor.SeverGroup(i).gameObject.activeSelf||
               AliveClaws(s)!=0||AliveClaws(-s)!=opposite||!face.alive||!weak.alive)Fault("inactive zone mask");
            if((w.stump.position-cut).sqrMagnitude>.0001f||!w.stump.IsChildOf(actor.rig.root)||
               !w.fragmentFace||!w.fragmentFace.IsChildOf(w.fallen)||w.fallen.IsChildOf(actor.root))
                Fault("stump placement");
            previous=false;
            var launch=w.fallen.position;
            float peak=launch.y;
            int frame=0;
            while(!w.settled&&frame<300){
                game.AdvanceRuptures(cuts,1f/60,false);
                frame++;peak=Max(peak,w.fallen.position.y);
                if(!Finite(w.fallen.position.sqrMagnitude))throw new InvalidOperationException("Detached pose");
            }
            Require(w.settled,"Fragment failed to settle");
            var final=w.fallen.position;
            game.AdvanceRuptures(cuts,.1f,false);
            if((w.fallen.position-final).sqrMagnitude>1e-6f||peak-launch.y<.1f||XZ(final-launch).magnitude<.15f)
                Fault("detached travel");
            int pieces=0;
            float low=100;
            foreach(var f in w.fallen.GetComponentsInChildren<MeshFilter>()){
                foreach(var surface in surfaces){
                    if(surface.mesh!=f.sharedMesh)continue;
                    Require(surface.space.IsChildOf(actor.SeverGroup(i)),"Incorrect detached mesh");
                    low=Min(low,surface.Detached(f));pieces++;break;
                }
            }
            Require(pieces>0&&Finite(low),"Detached geometry absent");
            float faceLow=FractureLow(w.fragmentFace);
            if(low<-.085f||low>.12f||faceLow<-.01f)Fault("detached floor/"+s);
            BeastLog($"cut level={level} side={s} cause={cause} pieces={pieces} claws={AliveClaws(s)} rise={peak-launch.y:F3} travel={XZ(final-launch).magnitude:F3} ground={low:F4} faceLow={faceLow:F4} settleFrames={frame}");
        }
        public void Run(){
            Setup();
            Play(Hunt.Watch,.56f);Play(Hunt.Walk,1.25f);Play(Hunt.Howl,1.95f);
            float hook=level==1?2.385f:level==2?3.6f:2.42f;
            float release=level==2?OrbRelease:game.SweepHit;
            Play(Hunt.Hook,hook,-1,release);Play(Hunt.Hook,hook,1,release);
            Play(Hunt.Hammer,level==1?2.86f:level==2?3.72f:3.18f,1,level==1?BellHit:level==3?.54f:-1);
            Play(Hunt.Toll,level==1?3.257f:level==2?3.85f:3.68f,-1,level==1?BellHit:-1);
            Play(Hunt.Bound,level==1?2.54f:level==2?2.55f:2.76f,1,level==1?LeapHit:level==3?.558f:-1);
            Play(Hunt.Wrath,2.61f);
            Play(Hunt.Sky,level==1?4.892f:level==2?4.8f:3.95f,-1,level==1?DiveHit:level==3?.688f:-1);
            Play(Hunt.Stun,2.43f);Play(Hunt.Down,1.25f);Play(Hunt.Die,3.176f);
            Play(Hunt.Watch,.65f);
            Play(Hunt.Stun,1.55f);
            Cut(0,Damage.Heavy);
            Play(Hunt.Hook,hook,1,release);
            Cut(1,Damage.Tear);
            Play(Hunt.Wrath,2.61f);Play(Hunt.Down,1.45f);Play(Hunt.Die,3.176f);
            stage="summary";
            if(actor.Intact!=0||openChecks==0||contacts<3||level!=2&&steps==0)Fault("coverage");
            if(level==1)BeastLog($"gait heelHeight={heelHeight:F4} maxDrift={heelDrift:F4} stance={stance}");
            if(level==3){
                if(!Finite(elbowStep+legStep)||elbowStep>90||legStep>90)Fault("joint flip");
                BeastLog($"joints elbowRange={minBend:F2}..{maxBend:F2} elbowStep={elbowStep:F2} legStep={legStep:F2}");
            }
            if(level==2){
                if(clothChecks==0||clothBlows!=10||frostLow==100)Fault("winter coverage");
                BeastLog($"winter anchors={clothChecks} blows={clothBlows} seamError={maxSeam:F5} frostLow={frostLow:F4}");
            }
            BeastLog($"motion level={level} frames={samples} contacts={contacts} open={openChecks} steps={steps} rootError={rootError:F5} maxEdgeStep={largestJump:F3} supportLow={walkLow:F4} supportHigh={walkHigh:F4} meshLow={minimum:F4} at={lowest}");
            BeastLog($"geometry level={level} frames={scans} checks={checks} vertexMiss={misses} vitalMiss={criticalMisses} maxGap={worstGap:F4} at={missed} errors={errors.Count}");
            if(errors.Count>0)throw new InvalidOperationException(string.Join(", ",errors));
        }
    }
}
