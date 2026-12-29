using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// One open, continuously welded surface per bore. All hits on a rigid part
// share one draw, including when a second draw follows the severed pelvis.
public static class TraumaLining
{
    const int Sides=32, Middle=6, Rows=2*Middle+1;
    const int Vertices=Sides*Rows, Indices=6*Sides*(Rows-1);
    static readonly Dictionary<MeshFilter,Shell> active=new Dictionary<MeshFilter,Shell>();
    static readonly Stack<Shell> spare=new Stack<Shell>(12);
    static readonly int Plane=Shader.PropertyToID("_HalfSpace");
    static readonly int Fade=Shader.PropertyToID("_BossFade");
    static readonly int Flow=Shader.PropertyToID("_FlowSlot");
    static readonly int Bores=Shader.PropertyToID("_LiningBores");
    static readonly int Map=Shader.PropertyToID("_LiningMap");
    static readonly List<MeshFilter> stale=new List<MeshFilter>();
    static Material material;
    static MaterialPropertyBlock block;
    static int synced=-1;

    static void Release(Object item){
        if(!item)return;
        if(Application.isPlaying)Object.Destroy(item);
        else Object.DestroyImmediate(item);
    }

    public static void Build(MeshFilter part,Vector3 hit,Vector3 axis,float radius,float depth){
        if(!part || !part.sharedMesh || !(radius>0 && depth>0 && radius+depth<float.PositiveInfinity)
            || !(hit.sqrMagnitude<float.PositiveInfinity && axis.sqrMagnitude>1e-12f
                && axis.sqrMagnitude<float.PositiveInfinity))return;
        axis/=Sqrt(axis.sqrMagnitude);
        var inv=part.transform.worldToLocalMatrix;
        var origin=inv.MultiplyPoint3x4(hit);
        var side=Vector3.Cross(axis,Abs(axis.y)<.9f?Vector3.up:Vector3.right).normalized;
        var x=inv.MultiplyVector(side*radius);
        var y=inv.MultiplyVector(Vector3.Cross(axis,side)*radius);
        var z=inv.MultiplyVector(axis*depth);
        if(!(x.sqrMagnitude>0 && y.sqrMagnitude>0 && z.sqrMagnitude>0 &&
             origin.sqrMagnitude+x.sqrMagnitude+y.sqrMagnitude+z.sqrMagnitude<float.PositiveInfinity))return;

        if(!active.TryGetValue(part,out var shell)){
            if(!part.TryGetComponent<MeshRenderer>(out var source))return;
            if(!material){
                var shader=Resources.Load<Shader>("Shaders/TraumaLining");
                if(!shader)return;
                material=new Material(shader){name="Trauma lining",hideFlags=HideFlags.DontSave};
                block=new MaterialPropertyBlock();
            }
            shell=spare.Count>0?spare.Pop():new Shell();
            shell.Attach(source);
            if(active.Count==0)Camera.onPreCull+=BeforeCull;
            active.Add(part,shell);
        }
        shell.Append(origin,x,y,z,depth/radius);
        shell.Sync();
        synced=-1;
    }

    // Bisection and the Hunter's veil update the host property block after
    // impact. Poll only struck parts, once per frame across all cameras/eyes.
    static void BeforeCull(Camera camera){
        if(synced==Time.frameCount)return;
        synced=Time.frameCount;
        foreach(var entry in active){
            if(!entry.Key)stale.Add(entry.Key);
            else entry.Value.Sync();
        }
        foreach(var part in stale)Clear(part);
        stale.Clear();
    }

    public static void Clear(MeshFilter part){
        if(ReferenceEquals(part,null) || !active.TryGetValue(part,out var shell))return;
        active.Remove(part);
        if(active.Count==0)Camera.onPreCull-=BeforeCull;
        if(spare.Count<12 && shell.Recycle())spare.Push(shell);
        else shell.Dispose();
    }

    public static void Reset(){
        Camera.onPreCull-=BeforeCull;
        foreach(var shell in active.Values)shell.Dispose();
        active.Clear();
        stale.Clear();
        while(spare.Count>0)spare.Pop().Dispose();
        Release(material);
        material=null;
        block=null;
        synced=-1;
    }

    sealed class Shell
    {
        readonly Mesh mesh=new Mesh{name="Open trauma channels",hideFlags=HideFlags.DontSave};
        readonly List<Vector3> points=new List<Vector3>(Vertices);
        readonly List<Vector4> surface=new List<Vector4>(Vertices);
        readonly List<int> triangles=new List<int>(Indices);
        MeshRenderer source,wall,twin,lower;
        Vector4 plane;
        float fade,flow;
        readonly List<Matrix4x4> cuts=new List<Matrix4x4>(2);
        Texture2D map;

        public Shell(){mesh.MarkDynamic();}

        MeshRenderer Create(Transform parent){
            var tr=R.Node("Trauma lining",parent,Vector3.zero,Quaternion.identity);
            tr.gameObject.hideFlags=HideFlags.DontSave;
            return R.Show(tr,mesh,material);
        }

        public void Attach(MeshRenderer host){
            source=host;
            if(!wall)wall=Create(host.transform);
            else{
                wall.transform.SetParent(host.transform,false);
                wall.gameObject.SetActive(true);
            }
            fade=-1;
        }

        // Lateral coordinates are periodic in angle. Fibre noise can cross
        // vertex zero without a UV seam. Each end has its own torn outline.
        public void Append(Vector3 origin,Vector3 x,Vector3 y,Vector3 z,float aspect){
            // The body shader clips in bind pose. These walls were measured
            // in the actual impact pose, so intersect them in their own frame.
            // Coincident bores would stack two differently rippled surfaces
            // inside the same aperture. Compare in the original impact frame
            // so a changed pose, reversed shot or rotated basis still matches.
            foreach(var prior in cuts){
                var a=prior.MultiplyPoint3x4(origin);
                var b=prior.MultiplyPoint3x4(origin+z);
                if(a.z>.5f)a.z-=1;else b.z-=1;
                a.z*=aspect;b.z*=aspect;
                const float tolerance=.005f;
                if(a.sqrMagnitude>tolerance*tolerance || b.sqrMagnitude>tolerance*tolerance)continue;
                var u=prior.MultiplyVector(x);
                var v=prior.MultiplyVector(y);
                if(Abs(u.sqrMagnitude-1)<tolerance && Abs(v.sqrMagnitude-1)<tolerance &&
                   Abs(Vector3.Dot(u,v))<tolerance && Max(Abs(u.z),Abs(v.z))*aspect<tolerance)return;
            }
            cuts.Add(new Matrix4x4(x,y,z,new Vector4(origin.x,origin.y,origin.z,1)).inverse);
            if(cuts.Count>1){
                int rows=Mathf.NextPowerOfTwo(cuts.Count);
                if(!map || map.height<rows){
                    Release(map);
                    map=new Texture2D(3,rows,TextureFormat.RGBAFloat,false,true){
                        name="Lining intersections",hideFlags=HideFlags.DontSave,
                        filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                    };
                }
                var pixels=map.GetPixelData<Vector4>(0);
                for(int i=0;i<cuts.Count;i++)
                    for(int row=0;row<3;row++)pixels[3*i+row]=cuts[i].GetRow(row);
                map.Apply(false,false);
            }
            fade=-1;
            int start=points.Count;
            float seed=Vector3.Dot(origin,new Vector3(19.2f,43.7f,27.1f))+start*.0173f;
            float reach=Min(.32f,1f/aspect);
            for(int j=0;j<Rows;j++){
                int k=Min(j,Rows-1-j);
                float phase=seed+(j>Middle?2.73f:0);
                for(int i=0;i<Sides;i++){
                    float a=2*PI*i/Sides;
                    float fold=.55f*Sin(3*a+phase)+.29f*Sin(7*a-2*phase)+.16f*Cos(13*a+phase);
                    float tear=Clamp01(.47f+.82f*fold+.24f*Sin(11*a+phase));
                    // Uneven tension pulls short sections of the rolled lip
                    // down and apart. Each end has a different weak side.
                    float nick=0;
                    if(k<=3){
                        nick=Clamp01(.34f+.33f*Sin(a-phase)+.22f*Sin(5*a+2*phase)+.32f*Cos(13*a-phase));
                        nick*=nick;
                        tear*=1-.88f*nick;
                    }
                    float r,t;
                    switch(k){
                        case 0: r=1.026f+.158f*tear+.015f*fold;
                                t=reach*(.082f-.058f*tear+.137f*nick);break;
                        case 1: r=1.002f+.042f*fold+.012f*tear-.033f*nick;
                                t=reach*(.004f-.122f*tear*tear+.154f*nick);break;
                        case 2: r=.948f+.042f*fold-.021f*tear+.009f*nick;
                                t=reach*(.051f-.083f*tear*tear+.154f*nick);break;
                        case 3: r=.927f+.044f*fold+.024f*nick;
                                t=reach*(.22f+.055f*fold+.101f*nick);break;
                        case 4: r=.945f+.035f*fold; t=reach*(.56f+.085f*fold);break;
                        case 5: r=.938f+.031f*fold; t=.31f+.026f*fold;break;
                        default:r=.94f+.029f*Sin(5*a+seed); t=.5f;break;
                    }
                    if(j>Middle)t=1-t;
                    float angle=a+.034f*Sin(4*a+seed+j*.71f);
                    float u=Cos(angle),v=Sin(angle);
                    points.Add(origin+z*t+(x*u+y*v)*r);
                    float cavity=Min(t,1-t)*Max(4f,aspect);
                    if(k<3)cavity+=nick*(.20f-.06f*k);
                    surface.Add(new Vector4(u,v,t*aspect,cavity));
                    if(j==0)continue;
                    int c=start+j*Sides+i,d=start+j*Sides+(i+1)%Sides;
                    triangles.Add(c-Sides);triangles.Add(c);triangles.Add(d);
                    triangles.Add(c-Sides);triangles.Add(d);triangles.Add(d-Sides);
                }
            }
            if(points.Count>=65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetUVs(0,surface);
            mesh.SetTriangles(triangles,0,true);
            mesh.RecalculateNormals();
        }

        // The two anchors are siblings in all three Drowned rigs. The DCM
        // batch names contain literal slashes, so Find cannot match the leaf.
        MeshRenderer FindTwin(){
            var chest=source.transform.parent;
            if(!chest || !chest.parent)return null;
            var rim=chest.parent.Find("Pelvic girdle/Пояс • нижний фрагмент");
            if(!rim)return null;
            string label="Пояс • "+source.name;
            for(int i=0;i<rim.childCount;i++){
                var child=rim.GetChild(i);
                if(child.name==label)return child.GetComponent<MeshRenderer>();
            }
            return null;
        }

        static void Visibility(MeshRenderer target,MeshRenderer host){
            bool visible=host.enabled && !host.forceRenderingOff;
            if(target.enabled!=visible)target.enabled=visible;
            if(target.gameObject.layer!=host.gameObject.layer)target.gameObject.layer=host.gameObject.layer;
        }

        void Apply(MeshRenderer target,Vector4 section,float slot){
            block.Clear();
            block.SetVector(Plane,section);
            block.SetFloat(Flow,slot);
            block.SetFloat(Fade,fade);
            block.SetFloat(Bores,cuts.Count);
            if(map)block.SetTexture(Map,map);
            target.SetPropertyBlock(block);
            block.Clear();
        }

        public void Sync(){
            if(!source || !wall){
                if(lower)lower.enabled=false;
                if(wall)wall.enabled=false;
                return;
            }
            Visibility(wall,source);
            source.GetPropertyBlock(block);
            var section=block.GetVector(Plane);
            float veil=block.GetFloat(Fade),slot=block.GetFloat(Flow);
            block.Clear();
            bool changed=section!=plane || veil!=fade || slot!=flow;
            if(changed){
                plane=section;fade=veil;flow=slot;
                Apply(wall,plane,flow);
            }
            if(plane.sqrMagnitude<.001f){
                if(lower)lower.enabled=false;
                return;
            }
            if(!twin)twin=FindTwin();
            if(!twin)return;
            if(!lower){lower=Create(twin.transform);changed=true;}
            Visibility(lower,twin);
            if(changed){
                twin.GetPropertyBlock(block);
                Apply(lower,-plane,block.GetFloat(Flow));
            }
        }

        static void Drop(MeshRenderer renderer){
            if(!renderer)return;
            // Destroy is deferred. Respawn audits and limb clones can still
            // walk this hierarchy in the same frame.
            renderer.gameObject.SetActive(false);
            renderer.transform.SetParent(null,false);
            Release(renderer.gameObject);
        }
        public bool Recycle(){
            if(!wall || !mesh || points.Count>Vertices*8)return false;
            Drop(lower);
            lower=twin=source=null;
            cuts.Clear();
            Release(map);
            map=null;
            wall.SetPropertyBlock(null);
            wall.gameObject.SetActive(false);
            wall.transform.SetParent(null,false);
            mesh.Clear();
            points.Clear();surface.Clear();triangles.Clear();
            return true;
        }
        public void Dispose(){
            Drop(lower);
            Drop(wall);
            Release(map);
            Release(mesh);
        }
    }
}
