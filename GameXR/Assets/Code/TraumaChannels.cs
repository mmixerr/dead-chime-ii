using System.Collections.Generic;
using UnityEngine;

// A separate history per struck renderer. The same world ray is projected
// independently onto every layer, even under shear or a reflected parent.
public static class TraumaChannels
{
    static readonly int Data=Shader.PropertyToID("_TraumaData");
    static readonly int Count=Shader.PropertyToID("_TraumaCount");
    static readonly int Lower=Shader.PropertyToID("_TraumaLo");
    static readonly int Upper=Shader.PropertyToID("_TraumaHi");
    static Dictionary<MeshFilter,History> histories;
    static MaterialPropertyBlock block;

    struct Cylinder {
        public Vector4 start,x,y,z;
        public Vector3 lo,hi;
    }

    static Vector4 Pack4(Vector3 v,float w)=>new Vector4(v.x,v.y,v.z,w);
    static bool Finite(Vector3 v)=>v.sqrMagnitude<float.PositiveInfinity;

    public static void Bore(MeshFilter part,Vector3 hit,Vector3 axis,float radius,float depth) {
        if(!part || !part.sharedMesh || !(radius>0 && depth>0 && radius+depth<float.PositiveInfinity)
            || !Finite(hit) || !Finite(axis) || axis.sqrMagnitude<1e-12f)return;

        var space=part.transform;
        var local=space.worldToLocalMatrix;
        var transpose=space.localToWorldMatrix.transpose;
        axis/=Mathf.Sqrt(axis.sqrMagnitude);
        var u=Vector3.Cross(axis,Mathf.Abs(axis.y)<.9f ? Vector3.up : Vector3.right).normalized;
        var v=Vector3.Cross(axis,u);

        // Dotting a local displacement with M^T u measures it along world u
        // at impact. XY are in radii, Z in metres. Never normalize these rows.
        var start=local.MultiplyPoint3x4(hit);
        var x=transpose.MultiplyVector(u)/radius;
        var y=transpose.MultiplyVector(v)/radius;
        var z=transpose.MultiplyVector(axis);
        var step=local.MultiplyVector(axis);
        if(!Finite(start) || !Finite(x) || !Finite(y) || !Finite(z) || !(step.sqrMagnitude>0))return;

        // Support of the transformed disc on each local axis, including
        // the coloured fringe. The actual aperture has unit radius in XY.
        var du=local.MultiplyVector(u);
        var dv=local.MultiplyVector(v);
        var r2=Vector3.Scale(du,du)+Vector3.Scale(dv,dv);
        var pad=new Vector3(Mathf.Sqrt(r2.x),Mathf.Sqrt(r2.y),Mathf.Sqrt(r2.z))*(1.46f*radius);
        var a=start-step*.02f;
        var b=start+step*depth;
        var lo=Vector3.Min(a,b)-pad;
        var hi=Vector3.Max(a,b)+pad;
        if(!Finite(lo) || !Finite(hi))return;

        if(histories==null)histories=new Dictionary<MeshFilter,History>();
        if(!histories.TryGetValue(part,out var history)) {
            if(!part.TryGetComponent<MeshRenderer>(out var renderer))return;
            if(block==null)block=new MaterialPropertyBlock();
            history=new History(renderer);
            histories.Add(part,history);
        }
        history.Add(new Cylinder {
            start=Pack4(start,depth),x=Pack4(x,0),y=Pack4(y,0),z=Pack4(z,1f/radius),
            lo=lo,hi=hi
        });
    }

    public static void Clear(MeshFilter part) {
        if(histories==null || ReferenceEquals(part,null) || !histories.TryGetValue(part,out var h))return;
        histories.Remove(part);
        h.Release();
    }

    public static void Reset() {
        if(histories!=null)foreach(var h in histories.Values)h.Release();
        histories=null;
        block=null;
    }

    sealed class History {
        readonly MeshRenderer renderer;
        Texture2D texture;
        Cylinder[] holes=new Cylinder[4];
        int count,cursor;

        public History(MeshRenderer renderer) { this.renderer=renderer; }

        // Stackless spatial tree. A negative W skips an entire missed subtree,
        // positive W is the end distance of a leaf. Rebuild only on impact.
        void Write(int first,int end,Unity.Collections.NativeArray<Vector4> pixels) {
            int at=4*cursor++;
            if(end-first==1) {
                ref readonly var h=ref holes[first];
                pixels[at]=h.start;
                pixels[at+1]=h.x;
                pixels[at+2]=h.y;
                pixels[at+3]=h.z;
                return;
            }

            var lo=holes[first].lo;
            var hi=holes[first].hi;
            for(int i=first+1;i<end;i++) {
                lo=Vector3.Min(lo,holes[i].lo);
                hi=Vector3.Max(hi,holes[i].hi);
            }
            var span=hi-lo;
            int k=span.x>span.y ? (span.x>span.z ? 0:2) : (span.y>span.z ? 1:2);
            float mid=lo[k]+hi[k];
            int split=first;
            for(int i=first;i<end;i++) {
                if(holes[i].lo[k]+holes[i].hi[k]>=mid)continue;
                if(i!=split) {
                    var t=holes[split];
                    holes[split]=holes[i];
                    holes[i]=t;
                }
                split++;
            }
            // Repeated shots at the same spot must still bound recursion.
            int min=Mathf.Max(1,(end-first)/8);
            if(split<first+min || split>end-min)split=(first+end)/2;
            Write(first,split,pixels);
            Write(split,end,pixels);
            pixels[at]=Pack4(lo,-cursor);
            pixels[at+1]=Pack4(hi,0);
        }

        public void Add(Cylinder hole) {
            if(count==holes.Length)System.Array.Resize(ref holes,2*count);
            holes[count++]=hole;
            // Eight four-texel nodes per row. No sampler, mips or per-frame updates.
            int rows=Mathf.NextPowerOfTwo((2*count-1+7)/8);
            if(!texture || (texture.height<rows && !texture.Reinitialize(32,rows))) {
                if(texture)Object.Destroy(texture);
                texture=new Texture2D(32,rows,TextureFormat.RGBAFloat,false,true) {
                    name="Trauma channels",hideFlags=HideFlags.DontSave,
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
            }
            cursor=0;
            var pixels=texture.GetPixelData<Vector4>(0);
            Write(0,count,pixels);
            Vector3 lo=count==1 ? hole.lo : (Vector3)pixels[0];
            Vector3 hi=count==1 ? hole.hi : (Vector3)pixels[1];
            texture.Apply(false,false);

            renderer.GetPropertyBlock(block);
            block.SetTexture(Data,texture);
            block.SetFloat(Count,count);
            block.SetVector(Lower,lo);
            block.SetVector(Upper,hi);
            renderer.SetPropertyBlock(block);
            block.Clear();
        }

        public void Release() {
            if(renderer) {
                renderer.GetPropertyBlock(block);
                block.SetFloat(Count,0);
                block.SetTexture(Data,Texture2D.blackTexture);
                block.SetVector(Lower,Vector4.zero);
                block.SetVector(Upper,Vector4.zero);
                renderer.SetPropertyBlock(block);
                block.Clear();
            }
            if(texture)Object.Destroy(texture);
        }
    }
}
