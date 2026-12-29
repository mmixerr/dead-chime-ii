using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The projection geometry stays immutable. Visible deformations belong to each actor.
// The two BVHs have different lifetimes: the CPU tree indexes source triangles once,
// the small GPU tree indexes a renderer's wounds and changes only at impact.
public static partial class WoundLedger
{
    static readonly Dictionary<Mesh,Geometry> shapes = new Dictionary<Mesh,Geometry>();
    static List<Vector2> kindScratch;
    static readonly Dictionary<AtelierRig,Body> actors = new Dictionary<AtelierRig,Body>();
    // Mob rigs are recycled by the arena. Only keep their storage, never the
    // registered life, projection count or camera bookmarks, across respawns.
    static readonly Dictionary<AtelierRig,Body> dormant = new Dictionary<AtelierRig,Body>();
    static readonly int Nodes = Shader.PropertyToID("_WoundNodes");
    static readonly int Data = Shader.PropertyToID("_WoundData");
    static readonly int Lower = Shader.PropertyToID("_WoundLo");
    static readonly int Upper = Shader.PropertyToID("_WoundHi");
    static readonly int Clock = Shader.PropertyToID("_WoundTime");
    static MaterialPropertyBlock block;
    static float time;
    // Zero denotes an unregistered/cleared rig. Never recycle an identity on
    // Reset: film records from a previous scene must not match the next life.
    static int nextGeneration;
    static bool pipelineReady,morphReady;

    public static void Tick(float dt) {
        time += Max(0,dt);
        Shader.SetGlobalFloat(Clock,time);
    }

    public static void Prepare(AtelierRig rig) {
        if(rig==null || rig.meshes==null || actors.ContainsKey(rig))return;
        switch(rig.id) {
            case "morok": case "lich": case "spine":
            case "monk": case "guard": case "cantor": break;
            default: return;
        }
        if(block==null)block=new MaterialPropertyBlock();
        if(dormant.TryGetValue(rig,out var body)){
            dormant.Remove(rig);
            body.BeginLife();
        }else body=new Body(rig);
        actors.Add(rig,body);
        // The first Mono call and first floating-point texture upload cost
        // a frame on a cold player. Exercise them once while loading. This
        // scratch ledger has no actor registration or renderer writes.
        if(!pipelineReady && (rig.id=="morok" || rig.id=="lich" || rig.id=="spine")){
            var scratch=new Body(rig,true);
            pipelineReady=scratch.Prime();
        }
    }

    // One successful projection is one mark, including when a cut crosses
    // multiple renderers. Missing pellets are not counted. Queries never
    // prepare a rig, allocate a texture, or walk the wound trees.
    public static int Count(AtelierRig rig) =>
        rig!=null && actors.TryGetValue(rig,out var body) ? body.Marks : 0;
    public static int Contacts(AtelierRig rig) =>
        rig!=null && actors.TryGetValue(rig,out var body) ? body.Contacts : 0;
    public static int Generation(AtelierRig rig) =>
        rig!=null && actors.TryGetValue(rig,out var body) ? body.Generation : 0;

    // hitIndex is Contacts(rig)-1 when the bookmark is created, never Count-1.
    // Check Generation before visiting a bookmark retained across respawns.
    public static bool Locate(AtelierRig rig,int hitIndex,out Vector3 world,out Vector3 outward) {
        world=outward=default;
        return rig!=null && actors.TryGetValue(rig,out var body) &&
               body.Resolve(hitIndex,out world,out outward);
    }

    // Snapshot in world coordinates at the instant of the most recent Paint.
    // Film can derive its own local anchor immediately, before the next pose.
    public static bool Latest(AtelierRig rig,out Transform anchor,out Vector3 contact,
                              out Vector3 outward,out int generation) {
        anchor=null;contact=outward=default;generation=0;
        if(rig==null || !actors.TryGetValue(rig,out var body))return false;
        var hit=body.Latest;
        if(hit.part==null || !hit.part.space || hit.normal.sqrMagnitude<.5f)return false;
        anchor=hit.part.space;
        contact=hit.point;
        outward=hit.normal.normalized;
        generation=body.Generation;
        return true;
    }

    public static void Clear(AtelierRig rig) {
        if(rig==null || !actors.TryGetValue(rig,out var body))return;
        body.Clear(body.Reusable);
        actors.Remove(rig);
        if(body.Reusable)dormant.Add(rig,body);
    }

    public static void Reset() {
        foreach(var body in actors.Values)body.Clear();
        actors.Clear();
        foreach(var body in dormant.Values)body.Clear();
        dormant.Clear();
        ResetTrauma();
        shapes.Clear();
        kindScratch=null;
        foreach(var motion in motionBanks.Values)motion?.Close();
        motionBanks.Clear();
        block=null;
        time=0;
        Shader.SetGlobalFloat(Clock,0);
    }

    public static void Paint(AtelierRig rig,Zone zone,Vector3 contact,Vector3 travel,float power,Damage cause) {
        if(rig==null)return;
        if(!actors.TryGetValue(rig,out var body)) {
            Prepare(rig);
            if(!actors.TryGetValue(rig,out body))return;
        }
        body.Strike(zone,contact,travel,Clamp(power,.35f,2),cause);
    }

    static Vector4 V4(Vector3 v,float w) => new Vector4(v.x,v.y,v.z,w);
    static Vector3 Abs3(Vector3 v) => new Vector3(Abs(v.x),Abs(v.y),Abs(v.z));
    static float Reciprocal(float x) => Abs(x)<1e-14f ? (x<0 ? -1e14f : 1e14f) : 1/x;
    static Vector3 Unit(Vector3 v,Vector3 fallback) => v.sqrMagnitude<1e-10f ? fallback : v.normalized;
    static bool Overlap(Vector3 lo,Vector3 hi,Vector3 a,Vector3 b) =>
        lo.x<=b.x && hi.x>=a.x && lo.y<=b.y && hi.y>=a.y && lo.z<=b.z && hi.z>=a.z;
    static bool Crosses(Vector3 lo,Vector3 hi,Vector3 p,Vector3 inv,float stop) {
        float a=(lo.x-p.x)*inv.x, b=(hi.x-p.x)*inv.x;
        float near=Max(0,Min(a,b)), far=Min(stop,Max(a,b));
        if(near>far)return false;
        a=(lo.y-p.y)*inv.y; b=(hi.y-p.y)*inv.y;
        near=Max(near,Min(a,b));far=Min(far,Max(a,b));
        if(near>far)return false;
        a=(lo.z-p.z)*inv.z; b=(hi.z-p.z)*inv.z;
        return Max(near,Min(a,b))<=Min(far,Max(a,b));
    }

    // The DCM4 pose bank is already local in StreamingAssets. Keep just an index
    // of its byte ranges. A contact fetches the two keys for the intersected
    // renderer, never the whole animation and never a GPU readback.
    sealed class Motion {
        readonly System.IO.FileStream stream;
        readonly long start;
        readonly int[] first;
        readonly byte[] left,right;
        readonly static int PoseA=Shader.PropertyToID("_PoseA");
        readonly static int PoseB=Shader.PropertyToID("_PoseB");
        readonly static int PoseT=Shader.PropertyToID("_PoseT");
        public static float[] half;

        static void SkipLabel(System.IO.BinaryReader reader) {
            int length=reader.ReadInt32();
            reader.BaseStream.Position+=length;
        }

        public Motion(AtelierRig rig) {
            string path=System.IO.Path.Combine(Application.streamingAssetsPath,"Atelier",rig.id+".dcm");
            stream=System.IO.File.Open(path,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.Read);
            try {
                int vertices,keys;
                using(var b=new System.IO.BinaryReader(stream,System.Text.Encoding.UTF8,true)){
                    if(b.ReadInt32()!=0x44434d34)throw new System.IO.InvalidDataException("DCM version");
                    SkipLabel(b);
                    int nodes=b.ReadInt32();
                    for(int i=0;i<nodes;i++){stream.Position+=4;SkipLabel(b);stream.Position+=40;}
                    int dimension=b.ReadInt32();
                    stream.Position+=12L*dimension*dimension;
                    int count=b.ReadInt32();
                    if(count!=rig.meshes.Length)throw new System.IO.InvalidDataException("DCM geometry layout");
                    first=new int[count];
                    int max=0;
                    for(int i=0;i<count;i++){
                        stream.Position+=4;
                        bool morph=b.ReadInt32()!=0;
                        SkipLabel(b);stream.Position+=24;
                        int nv=b.ReadInt32(),ni=b.ReadInt32();
                        long baseVertex=stream.Position;
                        first[i]=-1;
                        if(morph){
                            // TEXCOORD3 stores a contiguous index into six FP16s
                            // (position + normal) per vertex per animation key.
                            stream.Position+=48;
                            first[i]=(int)b.ReadSingle();
                            max=Max(max,nv);
                        }
                        stream.Position=baseVertex+52L*nv+ni*(nv>=65535?4L:2L);
                    }
                    int driven=b.ReadInt32();
                    stream.Position+=4L*driven;
                    int clips=b.ReadInt32();
                    for(int i=0;i<clips;i++){
                        SkipLabel(b);stream.Position+=4;
                        int frames=b.ReadInt32();
                        stream.Position+=8+40L*frames*driven;
                    }
                    vertices=b.ReadInt32();keys=b.ReadInt32();
                    start=stream.Position;
                    if(start+12L*vertices*keys+4!=stream.Length)
                        throw new System.IO.InvalidDataException("DCM key layout");
                    left=new byte[max*12];right=new byte[max*12];
                }
                if(half==null){
                    half=new float[65536];
                    for(int i=0;i<half.Length;i++)half[i]=HalfToFloat((ushort)i);
                }
                if(rig.id=="morok" && left.Length>0)Envelopes(vertices,keys);
            }catch{stream.Dispose();throw;}
        }

        // Bounds over *all* animation keys, including zero, also bound every
        // linear interpolation of those keys. Only Morok morphs while alive.
        // Consume this scratch array once while building the shared BVHs.
        public Vector3[] low,high;
        void Envelopes(int vertices,int frames) {
            low=new Vector3[vertices];high=new Vector3[vertices];
            for(int frame=1;frame<frames;frame++){
                for(int at=0;at<vertices;){
                    int count=Min(vertices-at,left.Length/12);
                    Fetch(left,frame*vertices*3,at,12*count);
                    for(int i=at,j=0;i<at+count;i++,j+=12){
                        float x=half[left[j]|(left[j+1]<<8)];
                        float y=half[left[j+2]|(left[j+3]<<8)];
                        float z=half[left[j+4]|(left[j+5]<<8)];
                        if(x<low[i].x)low[i].x=x; if(x>high[i].x)high[i].x=x;
                        if(y<low[i].y)low[i].y=y; if(y>high[i].y)high[i].y=y;
                        if(z<low[i].z)low[i].z=z; if(z>high[i].z)high[i].z=z;
                    }
                    at+=count;
                }
            }
        }
        public int First(int batch) => first[batch];
        public void Close(){stream.Dispose();}
        public void Fetch(byte[] dest,int offset,int baseVertex,int n) {
            long address=start+offset*4L+baseVertex*12L;
            stream.Position=address;
            int at=0;
            while(at<n) {
                int got=stream.Read(dest,at,n-at);
                if(got<1)throw new System.IO.EndOfStreamException();
                at+=got;
            }
        }
        public void Apply(Material mat,int baseVertex,Geometry geom) {
            int a=mat.GetInteger(PoseA),b=mat.GetInteger(PoseB);
            float t=mat.GetFloat(PoseT);
            if(a==geom.lastA && b==geom.lastB && t==geom.lastT)return;
            if(geom.enveloped){
                if(a!=0 || b!=0)geom.SetKey(a,b,t);
                else {
                    geom.vertices=geom.rest;geom.lastA=geom.lastB=0;
                    geom.lastT=t;
                }
                return;
            }
            if(a==0 && b==0) {
                if(geom.vertices!=geom.rest){
                    geom.vertices=geom.rest;
                    geom.Refit();
                }
            }else{
                int nv=geom.rest.Length;
                Fetch(left,a,baseVertex,12*nv);
                Fetch(right,b,baseVertex,12*nv);
                if(geom.posed==null)geom.posed=new Vector3[nv];
                for(int i=0,j=0;i<nv;i++,j+=12){
                    var v=geom.rest[i];
                    float x=half[left[j]|(left[j+1]<<8)];
                    float y=half[left[j+2]|(left[j+3]<<8)];
                    float z=half[left[j+4]|(left[j+5]<<8)];
                    v.x+=x+(half[right[j]|(right[j+1]<<8)]-x)*t;
                    v.y+=y+(half[right[j+2]|(right[j+3]<<8)]-y)*t;
                    v.z+=z+(half[right[j+4]|(right[j+5]<<8)]-z)*t;
                    geom.posed[i]=v;
                }
                geom.vertices=geom.posed;
                geom.Refit();
            }
            geom.lastA=a;geom.lastB=b;geom.lastT=t;
        }
    }

    static readonly Dictionary<string,Motion> motionBanks=new Dictionary<string,Motion>();
    static Motion GetMotion(AtelierRig rig) {
        if(rig.id!="morok" && rig.id!="guard" && rig.id!="monk" && rig.id!="cantor")return null;
        if(!motionBanks.TryGetValue(rig.id,out var motion)) {
            try {motion=new Motion(rig);}
            catch(System.IO.IOException e) {Debug.LogWarning("Wound pose fallback: "+e.Message);}
            catch(System.IO.InvalidDataException e) {Debug.LogWarning("Wound pose layout: "+e.Message);}
            motionBanks.Add(rig.id,motion);
        }
        return motion;
    }

    // Keep contiguous triangles together at leaves. Atelier's strips and grid rows
    // have very good local coherence. Split their boxes by centroid, not node order.
    struct Branch {
        public Vector3 lo,hi;
        public int first,end,escape;
    }
    sealed class Geometry {
        const int Packet=8*3;
        public readonly Vector3[] rest;
        public readonly Bounds sourceBounds;
        public Vector3[] vertices,posed;
        public int lastA,lastB;
        public float lastT;
        public readonly int[] indices;
        readonly uint[] cloth;
        public bool IsCloth(int triangle) {
            if(cloth==null)return false;
            int vertex=indices[triangle];
            return (cloth[vertex>>5]&(1u<<(vertex&31)))!=0;
        }
        readonly Branch[] tree;
        int cursor;

        readonly Motion motion;
        readonly int origin;
        public readonly bool enveloped;
        public Geometry(Mesh mesh,Motion bank,int batch) {
            motion=bank;
            origin=bank==null ? -1 : bank.First(batch);
            enveloped=origin>=0 && bank.low!=null;
            sourceBounds=mesh.bounds;
            rest=vertices=mesh.vertices;
            indices=mesh.triangles;
            // Merged rigs can contain both silver and fabric in one renderer.
            // DCM stores a constant kind per source face in TEXCOORD2.x.
            // Keep just one bit per vertex on meshes that have cloth.
            if(kindScratch==null)kindScratch=new List<Vector2>();
            mesh.GetUVs(2,kindScratch);
            for(int i=0;i<kindScratch.Count;i++){
                if(Abs(kindScratch[i].x-3f)>=.3f)continue;
                if(cloth==null)cloth=new uint[(rest.Length+31)>>5];
                cloth[i>>5]|=1u<<(i&31);
            }
            kindScratch.Clear();
            int n=(indices.Length+Packet-1)/Packet;
            var leaves=new Branch[n];
            tree=new Branch[Max(0,n*2-1)];
            for(int j=0;j<n;j++){
                int start=j*Packet, end=Min(start+Packet,indices.Length);
                Vector3 lo=vertices[indices[start]],hi=lo;
                for(int i=start+1;i<end;i++){
                    var v=vertices[indices[i]];
                    if(v.x<lo.x)lo.x=v.x; if(v.x>hi.x)hi.x=v.x;
                    if(v.y<lo.y)lo.y=v.y; if(v.y>hi.y)hi.y=v.y;
                    if(v.z<lo.z)lo.z=v.z; if(v.z>hi.z)hi.z=v.z;
                }
                if(enveloped) {
                    for(int i=start;i<end;i++) {
                        int k=indices[i];
                        lo=Vector3.Min(lo,vertices[k]+bank.low[origin+k]);
                        hi=Vector3.Max(hi,vertices[k]+bank.high[origin+k]);
                    }
                }
                leaves[j]=new Branch{lo=lo,hi=hi,first=start,end=end};
            }
            if(n!=0)Build(leaves,0,n);
            if(enveloped) {
                posed=new Vector3[rest.Length];
                stamps=new int[n];
                left=new byte[12*rest.Length];right=new byte[left.Length];
            }
        }

        void Build(Branch[] leaves,int from,int end) {
            int id=cursor++;
            if(end-from==1){
                tree[id]=leaves[from];tree[id].escape=cursor;
                return;
            }
            Vector3 lo=leaves[from].lo,hi=leaves[from].hi;
            for(int i=from+1;i<end;i++){
                var a=leaves[i].lo;var b=leaves[i].hi;
                if(a.x<lo.x)lo.x=a.x;if(a.y<lo.y)lo.y=a.y;if(a.z<lo.z)lo.z=a.z;
                if(b.x>hi.x)hi.x=b.x;if(b.y>hi.y)hi.y=b.y;if(b.z>hi.z)hi.z=b.z;
            }
            var extent=hi-lo;
            int axis=extent.x>extent.y ? (extent.x>extent.z ? 0:2) : (extent.y>extent.z ? 1:2);
            float mid=lo[axis]+hi[axis];
            int split=from;
            for(int i=from;i<end;i++){
                if(leaves[i].lo[axis]+leaves[i].hi[axis]>=mid)continue;
                if(split!=i){var b=leaves[split];leaves[split]=leaves[i];leaves[i]=b;}
                split++;
            }
            int minimum=Max(1,(end-from)/12);
            if(split<from+minimum || end-split<minimum)split=(from+end)/2;
            Build(leaves,from,split);Build(leaves,split,end);
            tree[id]=new Branch{lo=lo,hi=hi,escape=cursor};
        }

        int[] stamps;
        int revision;
        byte[] left,right;
        int cachedA=-1,cachedB=-1;
        public void SetKey(int a,int b,float t) {
            vertices=posed;
            revision++;
            lastA=a;lastB=b;lastT=t;
        }

        // Only called on newly built geometry, before registration. A static
        // volley at load time never enters the animated triangle code. Use
        // one real rest-key packet from the smallest deforming batch to JIT
        // the decoder and face transform without changing a material or rig.
        public void PrimeMorph() {
            SetKey(0,0,0);
            try{
                Triangle(0,out _,out _,out _);
                FaceFrame(0);
            }finally{vertices=rest;}
        }

        // Most rays through broad renderer bounds miss the animated surface.
        // Decode only the leaves actually reached, once for the entire volley.
        void Touch(int first,int end) {
            int leaf=first/Packet;
            if(stamps[leaf]==revision)return;
            stamps[leaf]=revision;
            // A new interpolation factor needs fresh positions but no I/O.
            // When advancing one key, reuse the old right key as the new left.
            if(lastA==cachedB && lastA!=cachedA) {
                var previous=left;left=right;right=previous;
                int key=cachedA;cachedA=cachedB;cachedB=key;
            }
            if(cachedA!=lastA){
                motion.Fetch(left,lastA,origin,left.Length);
                cachedA=lastA;
            }
            if(lastB!=lastA && cachedB!=lastB){
                motion.Fetch(right,lastB,origin,right.Length);
                cachedB=lastB;
            }
            var second=lastB==lastA ? left:right;
            var half=Motion.half;
            for(int k=first;k<end;k++){
                int i=indices[k],j=i*12;
                var v=rest[i];
                float x=half[left[j]|(left[j+1]<<8)];
                float y=half[left[j+2]|(left[j+3]<<8)];
                float z=half[left[j+4]|(left[j+5]<<8)];
                v.x+=x+(half[second[j]|(second[j+1]<<8)]-x)*lastT;
                v.y+=y+(half[second[j+2]|(second[j+3]<<8)]-y)*lastT;
                v.z+=z+(half[second[j+4]|(second[j+5]<<8)]-z)*lastT;
                posed[i]=v;
            }
        }

        public void Refit() {
            for(int j=tree.Length-1;j>=0;j--){
                ref Branch node=ref tree[j];
                if(node.end==0){
                    ref Branch a=ref tree[j+1];
                    ref Branch b=ref tree[a.escape];
                    node.lo=Vector3.Min(a.lo,b.lo);node.hi=Vector3.Max(a.hi,b.hi);
                }else{
                    Vector3 lo=vertices[indices[node.first]],hi=lo;
                    for(int i=node.first+1;i<node.end;i++){
                        var v=vertices[indices[i]];
                        if(v.x<lo.x)lo.x=v.x; if(v.x>hi.x)hi.x=v.x;
                        if(v.y<lo.y)lo.y=v.y; if(v.y>hi.y)hi.y=v.y;
                        if(v.z<lo.z)lo.z=v.z; if(v.z>hi.z)hi.z=v.z;
                    }
                    node.lo=lo;node.hi=hi;
                }
            }
        }

        // Inspection may happen many poses and many other impacts later. The
        // packet containing this face need not have been touched by a new ray.
        public void Triangle(int index,out Vector3 a,out Vector3 e,out Vector3 f) {
            if(enveloped && vertices!=rest) {
                int begin=index/Packet*Packet;
                Touch(begin,Min(begin+Packet,indices.Length));
            }
            a=vertices[indices[index]];
            e=vertices[indices[index+1]]-a;
            f=vertices[indices[index+2]]-a;
        }

        // The inverse of this affine map takes the struck point back to the
        // exact barycentric coordinates on the undeformed triangle. It also
        // rotates the cut and local gravity into that same material frame.
        public Matrix4x4 FaceFrame(int index) {
            int ia=indices[index],ib=indices[index+1],ic=indices[index+2];
            Vector3 a=rest[ia],e=rest[ib]-a,f=rest[ic]-a;
            Vector3 p=vertices[ia],u=vertices[ib]-p,v=vertices[ic]-p;
            Vector3 n=Vector3.Cross(e,f),m=Vector3.Cross(u,v);
            float area=n.magnitude,newArea=m.magnitude;
            if(area<1e-10f || newArea<area*.17f || newArea>area*6f)
                return Matrix4x4.Translate(p-a);
            var src=Matrix4x4.identity;
            var dst=Matrix4x4.identity;
            src.SetColumn(0,V4(e,0));src.SetColumn(1,V4(f,0));
            src.SetColumn(2,V4(n/area,0));src.SetColumn(3,V4(a,1));
            dst.SetColumn(0,V4(u,0));dst.SetColumn(1,V4(v,0));
            dst.SetColumn(2,V4(m/newArea,0));dst.SetColumn(3,V4(p,1));
            return dst*src.inverse;
        }

        // Transform directions without renormalising. t stays in world metres even
        // on mirrored claws, scaled limbs and nested non-uniform transforms.
        public bool Ray(Vector3 p,Vector3 dir,ref float stop,out Vector3 normal,out int triangle) {
            triangle=-1;
            var inv=new Vector3(Reciprocal(dir.x),Reciprocal(dir.y),Reciprocal(dir.z));
            normal=default;
            bool found=false;
            for(int j=0;j<tree.Length;){
                ref Branch node=ref tree[j];
                if(!Crosses(node.lo,node.hi,p,inv,stop)){j=node.escape;continue;}
                j++;
                if(enveloped && node.end!=0 && vertices!=rest)Touch(node.first,node.end);
                for(int i=node.first;i<node.end;i+=3){
                    Vector3 a=vertices[indices[i]],e=vertices[indices[i+1]]-a,f=vertices[indices[i+2]]-a;
                    var h=Vector3.Cross(dir,f);
                    float det=Vector3.Dot(e,h);
                    if(Abs(det)<1e-13f)continue;
                    float reciprocal=1/det;
                    var s=p-a;
                    float u=Vector3.Dot(s,h)*reciprocal;
                    if(u<-.00001f || u>1.00001f)continue;
                    var q=Vector3.Cross(s,e);
                    float v=Vector3.Dot(dir,q)*reciprocal;
                    if(v<-.00001f || u+v>1.00001f)continue;
                    float t=Vector3.Dot(f,q)*reciprocal;
                    if(t<0 || t>=stop)continue;
                    found=true;stop=t;normal=Vector3.Cross(e,f);triangle=i;
                }
            }
            return found;
        }

        // If a thin hitbox missed, visit the nearer BVH child first. The row
        // sum of |M M^T| bounds the squared scale of the world-to-local map.
        // This permits sphere rejection even with shear or an inverted limb.
        static float LocalScale(Matrix4x4 m) {
            var a=new Vector3(m.m00,m.m01,m.m02);
            var b=new Vector3(m.m10,m.m11,m.m12);
            var c=new Vector3(m.m20,m.m21,m.m22);
            float ab=Abs(Vector3.Dot(a,b)),ac=Abs(Vector3.Dot(a,c)),bc=Abs(Vector3.Dot(b,c));
            return 1.0001f*Max(a.sqrMagnitude+ab+ac,Max(b.sqrMagnitude+ab+bc,c.sqrMagnitude+ac+bc));
        }
        static float Distance2(Vector3 p,Vector3 lo,Vector3 hi) {
            float x=p.x<lo.x ? lo.x-p.x:p.x>hi.x ? p.x-hi.x:0;
            float y=p.y<lo.y ? lo.y-p.y:p.y>hi.y ? p.y-hi.y:0;
            float z=p.z<lo.z ? lo.z-p.z:p.z>hi.z ? p.z-hi.z:0;
            return x*x+y*y+z*z;
        }
        public float LowerBound(PartMesh part,Vector3 point) {
            if(tree.Length==0)return float.PositiveInfinity;
            return Distance2(part.toLocal.MultiplyPoint3x4(point),tree[0].lo,tree[0].hi)/LocalScale(part.toLocal);
        }
        public void Nearest(PartMesh part,Vector3 point,ref float best,ref Hit hit) {
            if(tree.Length==0)return;
            var p=part.toLocal.MultiplyPoint3x4(point);
            float scale=LocalScale(part.toLocal);
            if(Distance2(p,tree[0].lo,tree[0].hi)<scale*best)
                Search(0,part,point,p,scale,ref best,ref hit);
        }
        void Search(int j,PartMesh part,Vector3 point,Vector3 p,float scale,ref float best,ref Hit hit) {
            ref Branch node=ref tree[j];
            if(node.end==0){
                int leftId=j+1,rightId=tree[leftId].escape;
                float dl=Distance2(p,tree[leftId].lo,tree[leftId].hi);
                float dr=Distance2(p,tree[rightId].lo,tree[rightId].hi);
                if(dl>dr){
                    int id=leftId;leftId=rightId;rightId=id;
                    float d=dl;dl=dr;dr=d;
                }
                if(dl<scale*best)Search(leftId,part,point,p,scale,ref best,ref hit);
                if(dr<scale*best)Search(rightId,part,point,p,scale,ref best,ref hit);
                return;
            }
            if(enveloped && vertices!=rest)Touch(node.first,node.end);
            for(int i=node.first;i<node.end;i+=3){
                Vector3 a=vertices[indices[i]],b=vertices[indices[i+1]],c=vertices[indices[i+2]];
                if(Distance2(p,Vector3.Min(a,Vector3.Min(b,c)),Vector3.Max(a,Vector3.Max(b,c)))>=best*scale)continue;
                a=part.toWorld.MultiplyPoint3x4(a);b=part.toWorld.MultiplyPoint3x4(b);c=part.toWorld.MultiplyPoint3x4(c);
                var n=Vector3.Cross(b-a,c-a);
                if(n.sqrMagnitude<1e-21f)continue;
                Vector3 q=Closest(point,a,b,c,n);
                float d=(q-point).sqrMagnitude;
                if(d>=best)continue;
                best=d;
                hit=new Hit{part=part,point=q,normal=n/Sqrt(n.sqrMagnitude),triangle=i};
            }
        }
        static Vector3 Segment(Vector3 p,Vector3 a,Vector3 b) {
            var e=b-a;
            return a+e*Clamp01(Vector3.Dot(p-a,e)/Max(1e-20f,e.sqrMagnitude));
        }
        static Vector3 Closest(Vector3 p,Vector3 a,Vector3 b,Vector3 c,Vector3 n) {
            if(Vector3.Dot(Vector3.Cross(b-a,p-a),n)>=0 &&
               Vector3.Dot(Vector3.Cross(c-b,p-b),n)>=0 &&
               Vector3.Dot(Vector3.Cross(a-c,p-c),n)>=0)
                return p-n*(Vector3.Dot(p-a,n)/n.sqrMagnitude);
            var ab=Segment(p,a,b);var bc=Segment(p,b,c);var ca=Segment(p,c,a);
            var q=(ab-p).sqrMagnitude<(bc-p).sqrMagnitude ? ab:bc;
            return (ca-p).sqrMagnitude<(q-p).sqrMagnitude ? ca:q;
        }
    }

    struct Hit {
        public PartMesh part;
        public Vector3 point,normal;
        public int triangle;
    }

    // One attachment per contact, including placeholders for misses. Carry
    // the struck side of double-sided membranes across mirrored transforms.
    struct Attachment {
        public PartMesh part;
        public int triangle;
        public float b,c,side;
        public static Attachment Bind(Hit hit) {
            var p=hit.part;
            p.shape.Triangle(hit.triangle,out var a,out var e,out var f);
            Vector3 n=Vector3.Cross(e,f);
            float area2=n.sqrMagnitude;
            if(area2<1e-24f)return default;
            Vector3 q=p.toLocal.MultiplyPoint3x4(hit.point)-a;
            float b=Clamp01(Vector3.Dot(Vector3.Cross(q,f),n)/area2);
            float c=Clamp01(Vector3.Dot(Vector3.Cross(e,q),n)/area2);
            float k=1/Max(1,b+c);
            float side=Vector3.Dot(p.toLocal.transpose.MultiplyVector(n),hit.normal)<0 ? -1:1;
            return new Attachment{part=p,triangle=hit.triangle,b=b*k,c=c*k,side=side};
        }
        public bool Resolve(bool includeDormant,out Vector3 world,out Vector3 outward) {
            world=outward=default;
            if(part==null || !part.Snapshot(includeDormant))return false;
            part.Pose();
            part.shape.Triangle(triangle,out var a,out var e,out var f);
            var n=part.toLocal.transpose.MultiplyVector(Vector3.Cross(e,f));
            if(!(n.sqrMagnitude>1e-24f))return false;
            world=part.toWorld.MultiplyPoint3x4(a+e*b+f*c);
            outward=n*(side/Sqrt(n.sqrMagnitude));
            return true;
        }
    }

    // Each leaf occupies eight consecutive RGBAFloat texels. The first two
    // texels have the same layout on interior nodes for cheap stackless skips.
    // Conservative extents for WoundDistance at three thresholds. The two
    // limits also bound the maximum possible influence of a whole subtree.
    struct Limits {
        public Vector3 geoLo,geoHi,coreLo,coreHi,hotLo,hotHi;
        public float depth2,score;
        public void Include(in Limits other) {
            geoLo=Vector3.Min(geoLo,other.geoLo);geoHi=Vector3.Max(geoHi,other.geoHi);
            coreLo=Vector3.Min(coreLo,other.coreLo);coreHi=Vector3.Max(coreHi,other.coreHi);
            hotLo=Vector3.Min(hotLo,other.hotLo);hotHi=Vector3.Max(hotHi,other.hotHi);
            depth2=Max(depth2,other.depth2);score=Max(score,other.score);
        }
    }
    struct Stamp {
        public Vector3 lo,hi;
        public Vector4 anchor,tangent,bitangent,axis,offset,flow;
        public Limits limits;
    }

    sealed class PartMesh {
        public readonly Geometry shape;
        public readonly MeshFilter filter;
        public bool hasTrauma;
        public readonly MeshRenderer renderer;
        public readonly Transform space;
        public Vector3 min,max;
        public Matrix4x4 toWorld,toLocal;
        public int serial;
        readonly Motion motion;
        readonly int baseVertex;
        bool poseReady;
        readonly int material;
        // Append-only records. Partitioning permutes only indices, so a
        // previous blow keeps its original projector and exact material frame.
        // Fixed-size pages avoid copying every large Stamp on each growth.
        // Only the small index and page tables use geometric reallocation.
        Stamp[][] marks;
        ref Stamp Mark(int index) => ref marks[index>>4][index&15];
        int[] order;
        int count;
        Texture2D texture;
        int cursor;
        bool dirty;

        public PartMesh(MeshFilter filter, MeshRenderer r,Geometry geometry,string id,Motion bank,int batch) {
            this.filter=filter;
            renderer=r;
            motion=bank;
            baseVertex=bank==null ? -1 : bank.First(batch);
            space=filter.transform;
            shape=geometry;
            material=Style(id,filter.name+" "+filter.sharedMesh.name+" "+(r.sharedMaterial!=null?r.sharedMaterial.name:""));
        }

        // 1 flesh, 2 frost, 3 ichor, 4 metal. The shader also accepts an explicit
        // per-fragment metal flag so several finishes can share one merged mesh.
        static int Style(string id,string label) {
            if(id=="spine")return 3;
            var s=label.ToLowerInvariant();
            int kind=id=="lich"?2:1;
            if(s.Contains("iron")||s.Contains("steel")||s.Contains("rust")||s.Contains("bronze")||
               s.Contains("brass")||s.Contains("gilt")||s.Contains("bell")||s.Contains("shackle")||
               s.Contains("сталь")||s.Contains("золот")||s.Contains("серебр")||s.Contains("бронз"))return kind+4;
            return kind;
        }

        public bool Snapshot(bool includeDormant) {
            if(!renderer || !renderer.enabled)return false;
            bool dormant=!renderer.gameObject.activeInHierarchy;
            if(dormant && !includeDormant)return false;
            poseReady=baseVertex<0;
            toWorld=space.localToWorldMatrix;toLocal=space.worldToLocalMatrix;
            if(dormant) {
                // Review the actual pooled mesh without activating its hierarchy.
                // Renderer.bounds can still refer to the last active pose.
                var b=shape.sourceBounds;
                var center=toWorld.MultiplyPoint3x4(b.center);
                var e=b.extents;
                var extent=Abs3(toWorld.MultiplyVector(Vector3.right*e.x))+
                           Abs3(toWorld.MultiplyVector(Vector3.up*e.y))+
                           Abs3(toWorld.MultiplyVector(Vector3.forward*e.z));
                min=center-extent;max=center+extent;
            }else{
                var b=renderer.bounds;
                min=b.min;max=b.max;
            }
            return (max-min).sqrMagnitude>1e-10f && Abs(toWorld.determinant)>1e-15f;
        }

        public void Pose() {
            if(poseReady)return;
            motion.Apply(renderer.sharedMaterial,baseVertex,shape);
            poseReady=true;
        }

        public bool Intersect(Vector3 p,Vector3 dir,Vector3 inv,ref float stop,out Vector3 normal,out int triangle) {
            normal=default;
            triangle=-1;
            if(!Crosses(min,max,p,inv,stop))return false;
            Pose();
            if(!shape.Ray(toLocal.MultiplyPoint3x4(p),toLocal.MultiplyVector(dir),ref stop,out var n,out triangle))return false;
            normal=toLocal.transpose.MultiplyVector(n);
            float mag=normal.sqrMagnitude;
            normal=mag>1e-24f ? normal/Sqrt(mag) : -dir;
            if(Vector3.Dot(normal,dir)>0)normal=-normal;
            return true;
        }

        static Vector3 Aperture(Vector3 u,Vector3 v,Vector3 depth,bool round,float width,float radius) {
            // Maximum knot perturbation .070 and warp .0405 for a cut, .2245
            // for a pellet. Allow extra space for FP16 poses and FP32 rounding.
            if(round)return (u+v)*((radius+.226f)*width/.884f)+depth;
            return u*(radius+.071f)+v*(.041f+.19f*width*(radius+.071f))+depth;
        }

        public void Add(int number,int triangle,Vector3 center,Vector3 u,Vector3 v,Vector3 n,float size,
                        bool round,float force,float seed,float breadth) {
            if(serial==number)return;
            serial=number;
            if(order==null || count==order.Length) {
                int capacity=order==null ? 16:order.Length*2;
                System.Array.Resize(ref marks,capacity>>4);
                System.Array.Resize(ref order,capacity);
            }
            if(marks[count>>4]==null)marks[count>>4]=new Stamp[16];
            bool morph=shape.vertices!=shape.rest;
            var projection=morph ? toWorld*shape.FaceFrame(triangle) : toWorld;
            var inv=morph ? projection.inverse : toLocal;
            Vector3 local=inv.MultiplyPoint3x4(center);
            var transpose=projection.transpose;
            Vector3 x=transpose.MultiplyVector(u)/size;
            Vector3 y=transpose.MultiplyVector(v)/size;
            Vector3 z=transpose.MultiplyVector(n)/size;
            // Width and cavity depth on repeated blows depend on earlier contacts
            // in this material's coordinates. No old stamp is erased or replaced.
            float overlap=0;
            for(int i=0;i<count;i++){
                ref readonly var old=ref Mark(i);
                if(local.x<old.lo.x || local.x>old.hi.x || local.y<old.lo.y ||
                   local.y>old.hi.y || local.z<old.lo.z || local.z>old.hi.z)continue;
                Vector3 d=local-(Vector3)old.anchor;
                float dx=Vector3.Dot(d,old.tangent);
                float dy=Vector3.Dot(d,old.bitangent);
                float dz=Vector3.Dot(d,old.axis);
                float w=old.tangent.w>.5f ? 1f : .155f;
                overlap+=Max(0,1-dx*dx-dy*dy/(w*w)-dz*dz*3);
            }
            float reopen=1-1/(1+.85f*overlap);
            breadth*=1+.43f*reopen;
            force*=1+.58f*reopen;
            Vector3 normalStep=inv.MultiplyVector(n*size);
            var down=new Vector2(-u.y,-v.y);
            float runoff=down.magnitude;
            down=runoff>.01f ? down/runoff : Vector2.down;
            // Local AABB of the oriented projector, including its longest rivulet.
            float ex=round ? 2.45f:1.13f, ey=round ? 2.45f:.455f;
            float ez=round ? 1.65f:.58f;
            var du=inv.MultiplyVector(u*size);
            var dv=inv.MultiplyVector(v*size);
            Vector3 au=Abs3(du),av=Abs3(dv),depth=Abs3(normalStep)*ez;
            var pad=au*ex+av*ey+depth;
            var tail=(du*down.x+dv*down.y)*(round ? 3.2f:.82f)*runoff;
            var geo=Aperture(au,av,depth,round,breadth,1.46f);
            var core=Aperture(au,av,depth,round,breadth,1.24f);
            var hot=Aperture(au,av,depth,round,breadth,.63f);
            float peak=(round?.61f:.104f)*Min(1.73f,force);
            bool cloth=shape.IsCloth(triangle);
            // Keep the full projector and gravity frame on the fold, but
            // don't pull its thin front through the back by cavity depth.
            var offset=cloth ? normalStep*.34f:normalStep;
            order[count]=count;
            Mark(count++)=new Stamp{
                lo=local-pad+Vector3.Min(Vector3.zero,tail),
                hi=local+pad+Vector3.Max(Vector3.zero,tail),
                anchor=V4(local,seed),tangent=V4(x,round?1:0),bitangent=V4(y,time),
                axis=V4(z,force),offset=V4(offset,breadth),
                flow=new Vector4(down.x,down.y,runoff,material+(cloth?8:0)),
                limits=new Limits{
                    geoLo=local-geo,geoHi=local+geo,coreLo=local-core,coreHi=local+core,
                    hotLo=local-hot,hotHi=local+hot,
                    depth2=offset.sqrMagnitude*peak*peak*1.0001f,
                    score=1.0001f+1.24f*(1+.22f*force)
                }
            };
            dirty=true;
        }

        Limits Pack(int from,int end,ref Unity.Collections.NativeArray<Vector4> payload) {
            int id=cursor++;
            int start=id*8;
            ref readonly var mark=ref Mark(order[from]);
            Vector3 lo=mark.lo,hi=mark.hi;
            Limits range=mark.limits;
            bool leaf=end==from+1;
            if(leaf) {
                payload[start+2]=mark.anchor;
                payload[start+3]=mark.tangent;
                payload[start+4]=mark.bitangent;
                payload[start+5]=mark.axis;
                payload[start+6]=mark.offset;
                payload[start+7]=mark.flow;
            }else{
                Vector3 a=mark.anchor,b=a;
                for(int i=from+1;i<end;i++){
                    ref readonly var t=ref Mark(order[i]);
                    lo=Vector3.Min(lo,t.lo);hi=Vector3.Max(hi,t.hi);
                    a=Vector3.Min(a,t.anchor);b=Vector3.Max(b,t.anchor);
                }
                var ext=b-a;
                int axis=ext.x>ext.y ? (ext.x>ext.z ? 0:2) : (ext.y>ext.z ? 1:2);
                float mid=(a[axis]+b[axis])*.5f;
                int split=from;
                for(int i=from;i<end;i++){
                    int t=order[i];
                    if(Mark(t).anchor[axis]>=mid)continue;
                    if(i!=split){order[i]=order[split];order[split]=t;}
                    split++;
                }
                int minimum=Max(1,(end-from)/8);
                if(split<from+minimum || end-split<minimum)split=(from+end)/2;
                // Co-located marks split by age. Visit the deeper, newer half
                // first to establish a useful bound before entering the other.
                range=Pack(split,end,ref payload);
                var other=Pack(from,split,ref payload);
                range.Include(other);
                payload[start+2]=V4(range.geoLo,range.depth2);
                payload[start+3]=V4(range.geoHi,range.score);
                payload[start+4]=V4(range.coreLo,0);payload[start+5]=V4(range.coreHi,0);
                payload[start+6]=V4(range.hotLo,0);payload[start+7]=V4(range.hotHi,0);
            }
            payload[start]=V4(lo,cursor);
            // Negative score ceiling doubles as the internal-node tag. The
            // pixel stage reads it together with the coarse box, at no cost.
            payload[start+1]=V4(hi,leaf ? 1:-range.score);
            return range;
        }

        public void Upload(bool publish) {
            if(!dirty)return;
            dirty=false;
            int nodes=count*2-1;
            // 16 nodes per row. Texture growth is geometric and affects only this
            // renderer. Use Load at mip zero, including from the vertex stage.
            int rows=NextPowerOfTwo((nodes+15)/16);
            if(!texture || (texture.height<rows && !texture.Reinitialize(128,rows))) {
                if(texture)Object.Destroy(texture);
                texture=new Texture2D(128,rows,TextureFormat.RGBAFloat,false,true){
                    name="Incisions",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.DontSave
                };
            }
            cursor=0;
            // Write directly to Unity's CPU texture buffer. The view is only
            // valid until Apply, so cache the root bounds before submission.
            var payload=texture.GetPixelData<Vector4>(0);
            Pack(0,count,ref payload);
            var lower=payload[0];
            var upper=payload[1];
            texture.Apply(false,false);
            renderer.GetPropertyBlock(block);
            block.SetTexture(Data,texture);
            block.SetVector(Lower,lower);block.SetVector(Upper,upper);
            block.SetFloat(Nodes,cursor);
            if(!publish){
                block.Clear();
                Object.Destroy(texture);
                texture=null;
                return;
            }
            renderer.SetPropertyBlock(block);
        }

        public void Clear(bool reuse) {
            // Secondary layers can have a bore without a single projected mark.
            if(hasTrauma) {
                TraumaLining.Clear(filter);
                TraumaChannels.Clear(filter);
                TraumaMesh.Clear(filter);
                hasTrauma=false;
            }
            if(count>0 && renderer){
                renderer.GetPropertyBlock(block);
                block.SetFloat(Nodes,0);
                block.SetTexture(Data,Texture2D.blackTexture);
                renderer.SetPropertyBlock(block);
            }
            count=serial=cursor=0;
            dirty=poseReady=false;
            if(reuse)return;
            if(texture)Object.Destroy(texture);
            texture=null;
            marks=null;order=null;
        }
    }

    sealed partial class Body {
        readonly PartMesh[] parts,active;
        readonly bool large,includeDormant;
        int n;
        public int Marks {get;private set;}
        readonly List<Attachment> contacts=new List<Attachment>(16);
        public int Contacts=>contacts.Count;
        public int Generation {get;private set;}
        public bool Reusable=>!large && !includeDormant;
        public Hit Latest {get;private set;}
        public bool Resolve(int index,out Vector3 world,out Vector3 outward) {
            world=outward=default;
            return (uint)index<(uint)contacts.Count && contacts[index].Resolve(includeDormant,out world,out outward);
        }
        uint state=0x9E3779B9u;

        public void BeginLife() {
            nextGeneration=unchecked(nextGeneration+1);
            if(nextGeneration==0)nextGeneration=1;
            Generation=nextGeneration;
        }

        public Body(AtelierRig rig,bool includeDormant=false) {
            BeginLife();
            this.includeDormant=includeDormant;
            large=rig.id=="morok" || rig.id=="lich" || rig.id=="spine";
            var list=new List<PartMesh>(rig.meshes.Length);
            var motion=GetMotion(rig);
            Geometry smallest=null;
            for(int batch=0;batch<rig.meshes.Length;batch++) {
                var filter=rig.meshes[batch];
                if(!filter)continue;
                Mesh mesh=filter.sharedMesh;
                if(!mesh || !mesh.isReadable || mesh.vertexCount<3)continue;
                var r=filter.GetComponent<MeshRenderer>();
                if(!r)continue;
                // A temporary review can inspect an already wounded actor.
                // Keep its visible clone out of the shared source geometry cache.
                if(!shapes.TryGetValue(mesh,out var shape) && includeDormant &&
                   actors.TryGetValue(rig,out var live)){
                    foreach(var original in live.parts){
                        if(original.filter!=filter || !original.hasTrauma)continue;
                        shape=original.shape;
                        break;
                    }
                }
                if(shape==null){
                    shape=new Geometry(mesh,motion,batch);
                    if(!morphReady && shape.enveloped && shape.indices.Length>=3 &&
                       (smallest==null || shape.rest.Length<smallest.rest.Length))smallest=shape;
                    shapes.Add(mesh,shape);
                }
                list.Add(new PartMesh(filter,r,shape,rig.id,motion,batch));
            }
            if(motion!=null)motion.low=motion.high=null;
            if(smallest!=null){
                smallest.PrimeMorph();
                morphReady=true;
            }
            parts=list.ToArray();
            active=new PartMesh[parts.Length];
        }

        public void Clear(bool reuse=false) {
            foreach(var part in parts)part.Clear(reuse);
            contacts.Clear();
            Latest=default;
            Generation=Marks=n=0;
            state=0x9E3779B9u;
        }
        // Cosmetic randomness must never advance the combat random stream.
        float Random01() {
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (state&0xffffff)*(1f/16777216);
        }

        Hit Cast(Vector3 target,Vector3 outDir,float reach) {
            var p=target+outDir*reach;
            var dir=-outDir;
            var inv=new Vector3(Reciprocal(dir.x),Reciprocal(dir.y),Reciprocal(dir.z));
            float stop=reach*2;
            Hit hit=default;
            for(int i=0;i<n;i++) {
                var part=active[i];
                if(!part.Intersect(p,dir,inv,ref stop,out var normal,out var face))continue;
                hit=new Hit{point=p+stop*dir,normal=normal,part=part,triangle=face};
            }
            return hit;
        }

        Hit Locate(Vector3 contact,Vector3 center,Vector3 outDir,float reach,float radius) {
            var hit=Cast(contact,outDir,reach);
            if(hit.part!=null)return hit;
            // A grazing sphere test can touch a wing gap or pass through an elbow.
            hit=Cast(Vector3.Lerp(contact,center,.43f),outDir,reach+radius*.42f);
            if(hit.part==null)hit=Cast(center,outDir,reach+radius);
            if(hit.part!=null)return hit;
            float best=1e10f,nearest=float.PositiveInfinity;
            PartMesh lead=null;
            // Seed with the most promising surface, not the first draw batch.
            for(int i=0;i<n;i++){
                var part=active[i];
                part.Pose();
                float lower=part.shape.LowerBound(part,contact);
                if(lower<nearest){nearest=lower;lead=part;}
            }
            if(lead!=null)lead.shape.Nearest(lead,contact,ref best,ref hit);
            for(int i=0;i<n;i++){
                var part=active[i];
                if(part!=lead && part.shape.LowerBound(part,contact)<best)
                    part.shape.Nearest(part,contact,ref best,ref hit);
            }
            if(Vector3.Dot(hit.normal,outDir)<0)hit.normal=-hit.normal;
            return hit;
        }

        // Reuse a single world-space projector across seams. Only renderers met
        // by the blade's footprint receive a copy, each in its own local frame.
        void Deposit(Hit hit,Vector3 outward,Vector3 along,float size,bool round,float force,float width) {
            int number=++Marks;
            float seed=Random01()*47;
            Vector3 axis=Unit(Vector3.Lerp(outward,hit.normal,.58f),outward);
            Vector3 u=Vector3.ProjectOnPlane(along,axis);
            if(u.sqrMagnitude<.008f)u=Vector3.Cross(Abs(axis.y)<.96f?Vector3.up:Vector3.forward,axis);
            u.Normalize();
            Vector3 v=Vector3.Cross(axis,u);
            hit.part.Add(number,hit.triangle,hit.point,u,v,axis,size,round,force,seed,width);
            float reach=(round ? 1.5f:.54f)*size;
            Vector3 dir=-axis;
            var inv=new Vector3(Reciprocal(dir.x),Reciprocal(dir.y),Reciprocal(dir.z));
            Vector3 extent=Abs3(u)*(size*1.1f)+Abs3(v)*(size*(round?1.1f:.22f))+Abs3(axis)*reach;
            for(int j=0;j<n;j++){
                var other=active[j];
                if(other==hit.part || !Overlap(other.min,other.max,hit.point-extent,hit.point+extent))continue;
                int samples=round ? 5:13;
                for(int k=0;k<samples;k++){
                    float a=round ? (k==1 ? .78f : k==2 ? -.78f : 0) : .155f*(k-6);
                    float b=round ? (k==3 ? .78f : k==4 ? -.78f : 0) : (k==6 ? 0 : (k%2==0?.068f:-.068f));
                    Vector3 p=hit.point+axis*reach+size*(a*u+b*v);
                    float stop=reach*2;
                    if(!other.Intersect(p,dir,inv,ref stop,out _,out var face))continue;
                    other.Add(number,face,hit.point,u,v,axis,size,round,force,seed,width);
                    break;
                }
            }
        }

        public bool Prime() {
            foreach(var part in parts){
                var shape=part.shape;
                if(shape.enveloped || shape.rest.Length<512 || !part.Snapshot(true))continue;
                for(int i=0;i<shape.indices.Length;i+=3){
                    var a=shape.rest[shape.indices[i]];
                    var b=shape.rest[shape.indices[i+1]];
                    var c=shape.rest[shape.indices[i+2]];
                    var normal=part.toLocal.transpose.MultiplyVector(Vector3.Cross(b-a,c-a));
                    if(normal.sqrMagnitude<1e-10f)continue;
                    var target=part.toWorld.MultiplyPoint3x4((a+b+c)/3f);
                    // A clean ray hit otherwise skips the grazing-hit search.
                    float nearest=.000001f;
                    Hit close=default;
                    shape.Nearest(part,target,ref nearest,ref close);
                    // A volley also warms the non-leaf packing path.
                    Strike(null,target,-normal.normalized,1,Damage.Pellets,false);
                    return Marks>0;
                }
            }
            return false;
        }

        public void Strike(Zone zone,Vector3 contact,Vector3 travel,float power,Damage cause,bool publish=true) {
            contacts.Add(default);
            Latest=default;
            n=0;
            foreach(var part in parts)if(part.Snapshot(includeDormant))active[n++]=part;
            if(n==0)return;
            var center=zone==null ? contact : zone.point;
            float radius=zone==null ? (large?.42f:.21f) : zone.radius;
            var toHero=Unit(Fresco.player+Vector3.up*1.32f-center,Vector3.back);
            var toward=Unit(contact-center,toHero);
            var incoming=Unit(-travel,toward);
            bool gun=cause==Damage.Pellets;
            bool missile=gun||cause==Damage.Thrown||cause==Damage.Return;
            // The sword tip velocity is tangential. Using it as the projection ray
            // would put a frontal cut on the far side of the victim.
            var outward=missile ? incoming : Unit(toward+toHero*.42f,toward);
            if(cause==Damage.Execute || cause==Damage.Flare)outward=toHero;
            if(cause==Damage.Tear)outward=toward;
            float reach=Max(large?.56f:.29f,radius*1.24f);
            var first=Locate(contact,center,outward,reach,radius);
            if(first.part==null)return;
            Latest=first;
            contacts[contacts.Count-1]=Attachment.Bind(first);

            var right=Unit(Vector3.Cross(Abs(outward.y)<.965f ? Vector3.up:Vector3.forward,outward),Vector3.right);
            var up=Vector3.Cross(outward,right);
            Vector3 line=right;
            float len=0,width=1;
            if(gun) {
                // Eleven separate triangle intersections. Spiral jitter keeps the
                // centre pellet reliable without stamping a repeated constellation.
                float spread=(large?.285f:.145f)*Clamp(.83f+power*.22f,.86f,1.22f);
                float phase=Random01()*PI*2;
                int landed=0;
                for(int i=0;i<11;i++){
                    var pellet=first;
                    if(i!=0){
                        float angle=phase+i*2.399963f+(Random01()-.5f)*.38f;
                        float r=spread*Sqrt(i*.097f)*(.86f+.23f*Random01());
                        var shift=(right*Cos(angle)+up*Sin(angle))*r;
                        float depth=Max(spread*1.36f,.55f*reach);
                        pellet=Cast(first.point+shift,outward,depth);
                        if(pellet.part==null)pellet=Cast(first.point+shift*.55f,outward,depth);
                        if(pellet.part==null)pellet=Cast(first.point-shift*.46f,outward,depth);
                        // The first pellet can nick the suspended ice in front
                        // of a robe. Keep tracing the rest of the original cone
                        // through the gap to the body behind that small shard.
                        if(pellet.part==null && landed<4) {
                            float through=Max(1.45f*reach,spread*3.6f);
                            pellet=Cast(first.point+shift-outward*(through-depth),outward,through);
                        }
                        // Edge-on vanes and narrow fingers can hide the entire
                        // cone. Try a short fan in the struck face's own plane.
                        if(pellet.part==null && landed<4) {
                            var along=Unit(Vector3.ProjectOnPlane(shift,first.normal),right);
                            float offset=spread*(.17f+.041f*i);
                            pellet=Cast(first.point+along*offset,first.normal,spread*.62f);
                            if(pellet.part==null)pellet=Cast(first.point-along*offset,first.normal,spread*.62f);
                        }
                        if(pellet.part==null)continue;
                    }
                    float size=spread*(i==0?.181f:.116f+.058f*Random01());
                    Deposit(pellet,outward,right+up*(Random01()-.5f),size,true,.88f+.22f*power,.91f+Random01()*.18f);
                    landed++;
                }
                // A direct hit on a fine ridge or a dangling chain may leave
                // almost no area for parallel rays. Trace a few short grazes
                // along that object's real facets, outside the centre crater.
                if(landed<3) {
                    var side=Unit(Vector3.ProjectOnPlane(right,first.normal),up);
                    var lift=Vector3.Cross(first.normal,side);
                    Vector3 last=first.point;
                    for(int i=0;i<8 && landed<3;i++){
                        float angle=phase+2.399963f*i;
                        Vector3 target=first.point+(side*Cos(angle)+lift*Sin(angle))*spread*.29f;
                        float range=spread*spread*.0839f;
                        Hit graze=default;
                        first.part.shape.Nearest(first.part,target,ref range,ref graze);
                        if(graze.part==null)continue;
                        float gap=Min((graze.point-first.point).magnitude,(graze.point-last).magnitude);
                        if(gap<spread*.064f)continue;
                        if(Vector3.Dot(graze.normal,outward)<0)graze.normal=-graze.normal;
                        Deposit(graze,outward,side,Min(spread*.099f,gap*.46f),true,.89f,.93f);
                        last=graze.point;landed++;
                    }
                }
            }else if(cause==Damage.Fist){
                Deposit(first,outward,right,(large?.071f:.047f),true,.42f,1.15f);
            }else{
                len=large ? .397f:.226f;
                float penetration=.68f+.36f*power;
                line=Vector3.ProjectOnPlane(travel,outward);
                if(line.sqrMagnitude<.04f)line=right+up*(Random01()-.5f);
                switch(cause){
                    // Follow the swept edge closely. Give even a light stroke
                    // enough displacement to open a narrow, readable channel.
                    case Damage.Swing: len*=1.11f; width=1.025f; penetration=1.035f+.21f*power;break;
                    case Damage.Heavy: len*=1.28f; width=1.21f;break;
                    case Damage.Execute: len*=1.51f; width=1.34f;line=right+up*.33f;break;
                    case Damage.Thrown: len*=.63f; width=.92f;line=up+right*.29f;break;
                    case Damage.Tear: len*=1.13f; width=1.38f;line=up-right*.5f;break;
                    case Damage.Return: len*=.84f; line=right-up*.67f;break;
                    case Damage.Flare: len*=1.18f; width=1.15f;line=right+up*.63f;break;
                }
                len*=Clamp(.82f+.19f*power,.9f,1.18f);
                line=Unit(line,right)+up*(Random01()-.5f)*(cause==Damage.Swing ? .055f:.27f);
                Deposit(first,outward,line,len,false,penetration,width);
                if(cause==Damage.Flare || cause==Damage.Execute)
                    Deposit(first,outward,right*.36f-up,len*.74f,false,1.11f,.86f);
            }
            // Once per contact, after all eleven pellet projections. Both the
            // load-time primer and the temporary review ledger are read-only here.
            if(publish && !includeDormant && Application.isPlaying)
                StrikeTrauma(first,center,radius,outward,travel,power,cause,line,len,width);
            for(int i=0;i<n;i++)active[i].Upload(publish);
        }
    }
}

