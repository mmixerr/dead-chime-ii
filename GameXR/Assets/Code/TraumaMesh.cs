using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// The source sculpt stays immutable for other actors, the hit BVH and respawns.
// All scratch storage is shared by the sequential strikes on the main thread.
public static class TraumaMesh
{
    public static int Moved, Removed;

    struct Instance {
        public Mesh source, copy;
        public MeshFilter lower;
        public Cut last;
        public bool through;
    }
    // Reserve room for a torso, head and limb per walker in a full wave.
    // These are initial capacities, not limits on simultaneous wounds.
    const int Wave=12;
    static readonly Dictionary<MeshFilter,Instance> active=new Dictionary<MeshFilter,Instance>(Wave*3);
    static readonly Dictionary<MeshFilter,MeshFilter> lowerOwners=new Dictionary<MeshFilter,MeshFilter>(Wave);
    static readonly List<MeshFilter> stale=new List<MeshFilter>();
    static readonly Mesh[] readPair=new Mesh[2];
    static int sweptFrame=-1;
    const MeshUpdateFlags Fast=MeshUpdateFlags.DontRecalculateBounds |
        MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds;

    // DCM stores 13 words per vertex. Copy whole pages bit for bit, including
    // packed half attributes and the index into the GPU animation bank.
    const int Page=512, Batch=8;
    static readonly List<float[]> staging=new List<float[]>(32);
    static int[] dirty;
    static bool[] inside;
    static int[] indices32;
    static ushort[] indices16;

    static void Reserve<T>(ref T[] buffer,int count) {
        if(buffer==null || buffer.Length<count)buffer=new T[NextPowerOfTwo(count)];
    }

    struct Cut {
        public Vector3 center, u, v, w;
        public float radius, length, depth, reach;

        // The entire world-to-cut transform matters, including actor scale.
        public bool Same(Cut other) =>
            center.Equals(other.center) && u.Equals(other.u) && v.Equals(other.v) && w.Equals(other.w) &&
            radius==other.radius && length==other.length && depth==other.depth && reach==other.reach;

        // Rows of the world-space projector in mesh coordinates. Using the
        // transpose here keeps the cut circular under nonuniform actor scale.
        public void Project(Vector3 p,out float x,out float y,out float z) {
            var d=p-center;
            x=Vector3.Dot(u,d);
            y=Vector3.Dot(v,d);
            z=Vector3.Dot(w,d);
        }

        // If a thin edge runs between vertex rows, let the nearest row form
        // the trough. Search along the stroke, not just at its contact point.
        public void FitBlade(ReadOnlySpan<float> rest,int offset,int stride) {
            float nearest=float.MaxValue;
            for(int j=offset;j<rest.Length;j+=stride){
                Project(Position(rest,j),out float x,out float y,out float z);
                if(Abs(x)>.83f*length || Abs(z)>.8f*reach)continue;
                nearest=Min(nearest,Abs(y));
                if(nearest<.4f*radius)return;
            }
            if(nearest<Max(3f*radius,.42f*length))
                radius=Max(radius,Min(nearest*2.35f,Max(3.5f*radius,.64f*length)));
        }

        // WoundDisplace still sinks the fine central incision. Give it a
        // broader, V-shaped supporting fold without applying its full depth twice.
        public Vector3 Blade(float x,float y,float z) {
            float t=x/length;
            float wave=Sin(t*10.4f)+.36f*Sin(t*27.3f);
            float width=radius*(1f-.42f*t*t)*(1f+.085f*wave);
            float side=y/width+.065f*wave;
            float d=Abs(side);
            if(d>=1.55f)return default;
            float fade=(1f-Smooth(.64f,1f,Abs(t)))*(1f-Smooth(.28f,1f,Abs(z)/reach));
            float torn=.83f+.17f*Sin(t*39f+side*2.3f)+.11f*Sin(t*17f-side);
            float lip=Smooth(.58f,.99f,d)*(1f-Smooth(.99f,1.55f,d))*torn;
            float floor=Max(0f,1f-d);
            float sink=Min(.68f*depth,Min(.78f*radius,.13f*length));
            float spread=Clamp(side*3f,-1f,1f)*(1f-Smooth(.62f,1.47f,d));
            return new Vector3(.045f*lip*wave,.19f*spread*torn,floor-.24f*lip)*(sink*fade);
        }

        public Vector3 Bore(float x,float y,float z,float distance2) {
            float dist=Sqrt(distance2);
            float d=dist/radius;
            float fade=1f-Smooth(1f,1.62f,d);
            // Keep the remaining border triangles spanning the GPU clip edge.
            // Roll both the entry and exit surface slightly into the passage.
            float rim=radius*(.54f*Max(0f,1f-d)+.078f)*fade;
            float roll=Clamp((.5f*depth-z)/radius,-1f,1f);
            float sink=roll*Min(.33f*radius,.24f*depth)*(1f-Smooth(.54f,1.36f,d));
            if(dist<1e-7f)return new Vector3(rim,0,sink);
            return new Vector3(rim*x/dist,rim*y/dist,sink);
        }
    }

    static float Smooth(float a,float b,float value) {
        float t=Clamp01((value-a)/(b-a));
        return t*t*(3f-2f*t);
    }

    static Vector3 Position(ReadOnlySpan<float> data,int j) =>
        new Vector3(data[j],data[j+1],data[j+2]);

    static int Deform(ReadOnlySpan<float> rest,ReadOnlySpan<float> live,int stride,int offset,
                      Cut cut,bool through,Matrix4x4 toLocal,Matrix4x4 toWorld,
                      Vector3 tangent,Vector3 side,Vector3 axis,ref Bounds bounds,out int touched) {
        int count=rest.Length/stride;
        if(through){
            Reserve(ref inside,count);
            Array.Clear(inside,0,count);
        }else cut.FitBlade(rest,offset,stride);

        Reserve(ref dirty,(count+Page-1)/Page);
        touched=0;
        int previousPage=-1,shift=0;
        float[] words=null;
        float r2=cut.radius*cut.radius;
        int moved=0;
        for(int i=0,j=offset;i<count;i++,j+=stride){
            var p=Position(rest,j);
            cut.Project(p,out float x,out float y,out float z);
            Vector3 delta;
            if(through){
                if(z<-.02f || z>cut.depth+.00001f)continue;
                float d2=x*x+y*y;
                if(d2>=2.6244f*r2)continue;
                inside[i]=d2<r2;
                delta=cut.Bore(x,y,z,d2);
            }else{
                if(Abs(x)>=cut.length || Abs(y)>2f*cut.radius || Abs(z)>=cut.reach)continue;
                delta=cut.Blade(x,y,z);
            }
            // Compare against the actual persistent displacement from rest.
            // Crossing cuts retain the stronger deformation at each vertex.
            float strength=delta.sqrMagnitude;
            if(!(strength>1e-14f))continue;
            var previous=Position(live,j);
            var old=toWorld.MultiplyVector(previous-p);
            if(old.sqrMagnitude>=strength*.99999f)continue;
            var target=p+toLocal.MultiplyVector(tangent*delta.x+side*delta.y+axis*delta.z);
            if(!Finite(target.sqrMagnitude) || target.Equals(previous))continue;

            int page=i/Page;
            if(page!=previousPage){
                // Pack only touched pages, in vertex order. A small incision
                // on a large boss need not reserve a full sculpt-sized array.
                int batch=touched/Batch,slot=touched%Batch;
                int capacity=Batch*Page*stride;
                if(batch==staging.Count)staging.Add(new float[capacity]);
                else if(staging[batch].Length<capacity)staging[batch]=new float[capacity];
                words=staging[batch];
                int start=page*Page*stride;
                int size=Min(Page*stride,live.Length-start);
                int dest=slot*Page*stride;
                live.Slice(start,size).CopyTo(words.AsSpan(dest,size));
                shift=dest-start;
                dirty[touched++]=previousPage=page;
            }
            int k=j+shift;
            words[k]=target.x;words[k+1]=target.y;words[k+2]=target.z;
            bounds.Encapsulate(target);
            moved++;
        }
        return moved;
    }

    // Compact the currently drawn indices, never the source list. A cylinder
    // is convex, so all three vertices must be inside before dropping a face.
    static int Compact(Mesh.MeshData data,ref SubMeshDescriptor sub,bool wide) {
        ReadOnlySpan<int> a=wide ? data.GetIndexData<int>().AsReadOnlySpan() : default;
        ReadOnlySpan<ushort> b=wide ? default : data.GetIndexData<ushort>().AsReadOnlySpan();
        int start=sub.indexStart,end=start+sub.indexCount,write=start,baseIndex=sub.baseVertex;
        // A removed face ends a run of survivors. Flush the last run at end,
        // leaving the unchanged prefix in place and preserving the draw order.
        int first=end,run=start;
        for(int i=start;i<=end;i+=3){
            if(i<end && !(inside[baseIndex+(wide ? a[i]:b[i])] &&
                          inside[baseIndex+(wide ? a[i+1]:b[i+1])] &&
                          inside[baseIndex+(wide ? a[i+2]:b[i+2])]))continue;
            if(run!=write && i>run){
                if(wide){
                    if(write==first)Reserve(ref indices32,end-first);
                    a.Slice(run,i-run).CopyTo(indices32.AsSpan(write-first));
                }else{
                    if(write==first)Reserve(ref indices16,end-first);
                    b.Slice(run,i-run).CopyTo(indices16.AsSpan(write-first));
                }
            }
            write+=i-run;
            if(first==end)first=i;
            run=i+3;
        }
        sub.indexCount=write-start;
        return first;
    }

    static bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);

    static Mesh.MeshDataArray Read(Mesh source,Mesh copy) {
        if(!copy)return Mesh.AcquireReadOnlyMeshData(source);
        readPair[0]=source;
        readPair[1]=copy;
        try{return Mesh.AcquireReadOnlyMeshData(readPair);}
        finally{readPair[0]=readPair[1]=null;}
    }

    // Actors normally clear before recycling. A destroyed filter cannot
    // return its runtime Mesh, which is a separate native Unity object.
    static void CollectOrphans() {
        // A volley may touch many actors in one frame. Their normal Clear
        // path is immediate and does not depend on this fallback sweep.
        int frame=Time.frameCount;
        if(sweptFrame==frame)return;
        sweptFrame=frame;
        foreach(var pair in active)
            if(!pair.Key || !pair.Value.copy || pair.Key.sharedMesh!=pair.Value.copy)
                stale.Add(pair.Key);
        foreach(var key in stale)Clear(key);
        stale.Clear();
    }

    // Bisection prebuilds two complementary draws of this same lumbar batch.
    // Match the exact source inside this actor's lower half, even while pooled.
    static MeshFilter LowerHalf(Transform part,Mesh source) {
        var chest=part.parent;
        if(!chest || !chest.parent)return null;
        var rim=chest.parent.Find("Pelvic girdle/Пояс • нижний фрагмент");
        if(!rim)return null;
        for(int i=0;i<rim.childCount;i++){
            var twin=rim.GetChild(i).GetComponent<MeshFilter>();
            if(twin && twin.sharedMesh==source)return twin;
        }
        return null;
    }

    public static void Stamp(MeshFilter part,Vector3 hit,Vector3 axis,Vector3 tangent,
                             float radius,float length,float depth,bool through) {
        if(!part || !Finite(hit.sqrMagnitude) || !Finite(axis.sqrMagnitude) ||
           axis.sqrMagnitude<1e-10f || !Finite(radius+length+depth) ||
           radius<=0f || depth<=0f)return;

        // The lower draw has its own moving transform but the same sculpt.
        // Always resolve ownership before looking for a new clone.
        MeshFilter owner=part;
        if(lowerOwners.TryGetValue(part,out var upper)){
            if(upper && upper.sharedMesh==part.sharedMesh)owner=upper;
            else if(!upper)Clear(upper);
            else lowerOwners.Remove(part);
        }
        var mesh=part.sharedMesh;
        bool existing=active.TryGetValue(owner,out var state);
        if(existing && (mesh!=state.copy || !state.source)){
            Clear(owner);
            mesh=part.sharedMesh;
            existing=false;
        }
        if(!mesh || !mesh.isReadable || mesh.subMeshCount!=1 || mesh.vertexCount==0 ||
           mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32 ||
           mesh.GetVertexAttributeDimension(VertexAttribute.Position)!=3)return;
        var sub=mesh.GetSubMesh(0);
        if(sub.topology!=MeshTopology.Triangles || sub.indexCount<3)return;

        var transform=part.transform;
        var world=transform.localToWorldMatrix;
        if(!(Abs(world.determinant)>1e-15f))return;
        var local=transform.worldToLocalMatrix;
        axis.Normalize();
        tangent-=axis*Vector3.Dot(axis,tangent);
        if(!Finite(tangent.sqrMagnitude) || tangent.sqrMagnitude<1e-9f)
            tangent=Vector3.Cross(Abs(axis.y)<.9f ? Vector3.up:Vector3.forward,axis);
        tangent.Normalize();
        var side=Vector3.Cross(axis,tangent);
        var transpose=world.transpose;
        var cut=new Cut{
            center=local.MultiplyPoint3x4(hit),u=transpose.MultiplyVector(tangent),
            v=transpose.MultiplyVector(side),w=transpose.MultiplyVector(axis),
            radius=radius,length=Max(radius,length),depth=depth,
            reach=Max(1.7f*radius,Max(.24f*length,1.3f*depth))
        };

        if(existing && through==state.through && state.last.Same(cut))return;
        int stream=mesh.GetVertexAttributeStream(VertexAttribute.Position);
        int stride=mesh.GetVertexBufferStride(stream)/4;
        int offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position)/4;
        int count=mesh.vertexCount;
        int oldCount=sub.indexCount,first=0,moved,touched;
        bool wide=mesh.indexFormat==IndexFormat.UInt32;
        var bounds=mesh.bounds;
        // Release all read snapshots before writing. Otherwise Unity must make
        // a second full copy of the large sculpt to keep the reader alive.
        using(var data=Read(existing ? state.source:mesh,existing ? mesh:null)){
            var current=data[existing ? 1:0];
            var rest=data[0].GetVertexData<float>(stream).AsReadOnlySpan();
            var live=current.GetVertexData<float>(stream).AsReadOnlySpan();
            moved=Deform(rest,live,stride,offset,cut,through,local,world,tangent,side,axis,ref bounds,out touched);
            if(through)first=Compact(current,ref sub,wide);
        }
        int removed=(oldCount-sub.indexCount)/3;
        if(moved==0 && removed==0)return;
        if(!existing){
            CollectOrphans();
            state.source=mesh;
            state.lower=LowerHalf(transform,mesh);
            state.copy=mesh=UnityEngine.Object.Instantiate(mesh);
            active.Add(owner,state);
            mesh.MarkDynamic();
        }

        // Coalesce adjacent pages. The indices and all other streams stay
        // untouched on sword hits.
        for(int i=0;i<touched;){
            int batch=i/Batch,src=(i%Batch)*Page*stride,start=dirty[i]*Page*stride;
            do{i++;}while(i<touched && i%Batch!=0 && dirty[i]==dirty[i-1]+1);
            int size=Min(count,(dirty[i-1]+1)*Page)*stride-start;
            mesh.SetVertexBufferData(staging[batch],src,start,size,stream,Fast);
        }
        if(removed>0){
            int size=sub.indexStart+sub.indexCount-first;
            if(size>0){
                if(wide)mesh.SetIndexBufferData(indices32,0,first,size,Fast);
                else mesh.SetIndexBufferData(indices16,0,first,size,Fast);
            }
        }
        if(removed>0 || !sub.bounds.Equals(bounds)){
            sub.bounds=bounds;
            mesh.SetSubMesh(0,sub,Fast);
        }
        mesh.bounds=bounds;
        if(!existing){
            part.sharedMesh=mesh;
            if(state.lower){
                state.lower.sharedMesh=mesh;
                lowerOwners[state.lower]=owner;
            }
        }
        state.last=cut;
        state.through=through;
        active[owner]=state;
        Moved+=moved;
        Removed+=removed;
    }

    static void Release(MeshFilter part,Instance state) {
        if(!ReferenceEquals(state.lower,null))lowerOwners.Remove(state.lower);
        if(part && part.sharedMesh==state.copy)part.sharedMesh=state.source;
        if(state.lower && state.lower.sharedMesh==state.copy)state.lower.sharedMesh=state.source;
        if(!state.copy)return;
        if(Application.isPlaying)UnityEngine.Object.Destroy(state.copy);
        else UnityEngine.Object.DestroyImmediate(state.copy);
    }

    public static void Clear(MeshFilter part) {
        if(ReferenceEquals(part,null))return;
        if(lowerOwners.TryGetValue(part,out var owner))part=owner;
        if(!active.TryGetValue(part,out var state))return;
        active.Remove(part);
        Release(part,state);
    }

    public static void Reset() {
        foreach(var pair in active)Release(pair.Key,pair.Value);
        active.Clear();
        lowerOwners.Clear();
        stale.Clear();
        sweptFrame=-1;
        staging.Clear();
        dirty=null;inside=null;indices32=null;indices16=null;
        Moved=Removed=0;
    }
}
