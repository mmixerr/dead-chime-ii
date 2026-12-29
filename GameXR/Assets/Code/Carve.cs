using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static R;

public static class R
{
    public static Vector3 V(float x=0,float y=0,float z=0)=>new Vector3(x,y,z);
    public static Vector3 Y(float v)=>V(0,v,0);
    public static Vector3 X(float v)=>V(v,0,0);
    public static Vector3 Z(float v)=>V(0,0,v);
    public static Vector3 XZ(Vector3 a)=>V(a.x,0,a.z);
    public static Quaternion Q(float x=0,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
    public static readonly Vector3 O=Vector3.zero, F=Vector3.forward,U=Vector3.up,Rt=Vector3.right;
    public static readonly Quaternion I=Quaternion.identity;
    public const float Tau=2*PI;
    public static Vector3 Rad(float a,float r=1)=>V(Sin(a)*r,0,Cos(a)*r);
    public static Vector3 Dir(float degrees)=>Rad(degrees*Deg2Rad);
    public static float Az(Vector3 v)=>Atan2(v.x,v.z)*Rad2Deg;
    public static Color32 C(int hex,int alpha=255)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)alpha);
    public static Transform Node(string name,Transform p=null,Vector3 pos=default,Quaternion rot=default,int layer=-1){
        var g=new GameObject(name);
        g.layer=layer<0?(p?p.gameObject.layer:0):layer;
        var t=g.transform;
        t.SetParent(p,false);
        t.localPosition=pos;
        if(rot!=default)t.localRotation=rot;
        return t;
    }
    public static MeshRenderer Show(Transform t,Mesh mesh,params Material[] mat){
        var mf=t.gameObject.AddComponent<MeshFilter>();
        var mr=t.gameObject.AddComponent<MeshRenderer>();
        mf.sharedMesh=mesh;
        mr.sharedMaterials=mat;
        mr.receiveShadows=false;mr.shadowCastingMode=ShadowCastingMode.On;
        mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        return mr;
    }
    public static void Put(Transform n,Vector3 p,Quaternion q){n.SetLocalPositionAndRotation(p,q);}
    public static Vector3 VL(Vector3 a,Vector3 b,float t)=>Vector3.LerpUnclamped(a,b,t);
    public static float Dmp(float gain,float dt)=>1-Exp(-gain*dt);
    public static float Ease(float t){t=Clamp01(t);return t*t*(3-2*t);}
    public static float S(float a,float b,float v)=>Ease((v-a)/(b-a));
    public static float Bump(float a,float b,float c,float v)=>S(a,b,v)*S(c,b,v);
    public static float Sqr(float f)=>f*f;
    public static float Sp(float x,float k)=>Sign(x)*Pow(Abs(x),k);
    public static Vector3 Bez(Vector3 a,Vector3 h,Vector3 b,float t)=>VL(VL(a,h,t),VL(h,b,t),t);
    public static float rnd(float a=0,float b=1)=>UnityEngine.Random.Range(a,b);
    public static int ri(int a,int b)=>UnityEngine.Random.Range(a,b);
    public static readonly int[] Both={-1,1};
}
// A local-space lathe and loft toolkit. Geometric details sharing a material are batched per part.
public sealed class Carve
{
    public struct Row {
        public float y,w,d,z,x;
        public Row(float y,float w,float d=0,float z=0,float x=0){this.y=y;this.w=w;this.d=d==0?w:d;this.z=z;this.x=x;}
        public static implicit operator Row((float h,float r) a)=>new Row(a.h,a.r);
        public static implicit operator Row((float h,float r,float d) a)=>new Row(a.h,a.r,a.d);
        public static implicit operator Row((float h,float r,float d,float z) a)=>new Row(a.h,a.r,a.d,a.z);
        public static implicit operator Row((float h,float r,float d,float z,float x) a)=>new Row(a.h,a.r,a.d,a.z,a.x);
    }
    public readonly List<Vector3> pos=new List<Vector3>(), norm=new List<Vector3>();
    public readonly List<Vector2> uv=new List<Vector2>();
    public readonly List<Color32> colors=new List<Color32>();
    readonly List<Material> mats=new List<Material>();
    readonly List<List<int>> faces=new List<List<int>>();
    List<int> tri;
    Color32 tint;
    public Quaternion rot=I;
    public Vector3 off;
    public float size=1;
    public Carve At(Vector3 start=default,Quaternion q=default,float scale=1){off=start;rot=q==default?I:q;size=scale;return this;}
    public Carve M(Material m,int c=0xffffff){
        int n=mats.IndexOf(m);
        if(n<0){n=mats.Count;mats.Add(m);faces.Add(new List<int>());}
        tri=faces[n];tint=C(c);return this;
    }
    public Carve T(int c){tint=C(c);return this;}
    public int Pt(Vector3 p,Vector3 n,float u,float v){
        int i=pos.Count;pos.Add(off+rot*(p*size));norm.Add(rot*n);colors.Add(tint);uv.Add(new Vector2(u,v));return i;
    }
    public void Tri(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
    public void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(c,d,a);}
    public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float k=1){
        var e=b-a;var g=d-a;var n=Vector3.Cross(e,g).normalized;
        float w=e.magnitude*k*size,h=g.magnitude*k*size;
        Quad(Pt(a,n,0,0),Pt(b,n,w,0),Pt(c,n,w,h),Pt(d,n,0,h));
    }
    public void Face(Vector3 a,Vector3 b,Vector3 c){
        var n=Vector3.Cross(b-a,c-a).normalized;
        Tri(Pt(a,n,0,0),Pt(b,n,(b-a).magnitude,0),Pt(c,n,0,(c-a).magnitude));
    }
    public void Box(Vector3 p,Vector3 dims,Quaternion q=default){
        if(q==default)q=I;
        var dx=q*X(.5f*dims.x);var dy=q*Y(.5f*dims.y);var dz=q*Z(.5f*dims.z);
        Rect(p+dz,dx,dy);Rect(p-dz,-dx,dy);Rect(p+dx,-dz,dy);
        Rect(p-dx,dz,dy);Rect(p+dy,dx,-dz);Rect(p-dy,dx,dz);
    }
    public void Rect(Vector3 p,Vector3 u,Vector3 v){Face(p-u-v,p+u-v,p+u+v,p-u+v);}
    public void Beam(Vector3 a,Vector3 b,float thick,float depth=0,Vector3 normal=default){
        var v=b-a;
        if(v.sqrMagnitude<1e-10f)return;
        if(normal==default)normal=F;
        var r=Vector3.Cross(v.normalized,normal);
        if(r.sqrMagnitude<1e-5f)r=Rt;
        Box((a+b)*.5f,V(thick,v.magnitude,depth==0?thick:depth),Quaternion.LookRotation(Vector3.Cross(r,v),v));
    }
    // Surface coordinates: u = around, v = along. Seam normals share the same tangent.
    public void Grid(int nx,int ny,Func<int,int,Vector3> fn,float wu,float wv,bool closed=false,bool closedV=false){
        int start=pos.Count,k=nx+1;
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
            int p=Pt(fn(i,j),O,wu*i/nx,wv*j/ny);
            if(i*j!=0)Quad(p-k-1,p-k,p,p-1);
        }
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
            int p=start+j*k+i;
            Vector3 du=pos[i<nx?p+1:closed?p-nx+1:p]-pos[i>0?p-1:closed?p+nx-1:p];
            Vector3 dv=pos[j<ny?p+k:closedV?p-(ny-1)*k:p]-pos[j>0?p-k:closedV?p+(ny-1)*k:p];
            Vector3 n=Vector3.Cross(du,dv);
            norm[p]=n.sqrMagnitude>1e-20f?n*(1/Sqrt(n.sqrMagnitude)):U;
        }
    }
    public void Patch(int nx,int ny,Func<float,float,Vector3> fn,float wu=1,float wv=1,bool closed=false){
        Grid(nx,ny,(i,j)=>fn((float)i/nx,(float)j/ny),wu,wv,closed);
    }
    public void Loft(Vector3 p,int sides,float power,Func<Vector3,float,int,Vector3> sculpt,params Row[] rows){
        float r=.0001f;
        foreach(var t in rows)r=Max(r,t.w);
        Grid(sides,rows.Length-1,(i,j)=>{
            var l=rows[j];float a=Tau*i/sides;
            Vector3 v=V(l.x+Sp(Sin(a),power)*Max(l.w,.0001f),l.y,l.z+Sp(Cos(a),power)*Max(l.d,.0001f));
            return p+(sculpt==null?v:sculpt(v,a,j));
        },Tau*r*size,Abs(rows[rows.Length-1].y-rows[0].y)*size+.0001f,true);
    }
    public void Lathe(Vector3 p,int sides,params Row[] rs)=>Loft(p,sides,1,null,rs);
    public void Ball(Vector3 p,Vector3 r,int sides=14,Quaternion q=default,float power=1){
        if(q==default)q=I;
        Patch(sides,Max(5,sides/2),(u,v)=>{
            float a=u*Tau,b=(v-.5f)*(PI-.002f),h=Sp(Cos(b),power);
            return p+q*V(r.x*h*Sp(Sin(a),power),r.y*Sp(Sin(b),power),r.z*h*Sp(Cos(a),power));
        },r.x*Tau*size,r.y*PI*size,true);
    }
    public void Orb(Vector3 p,float r,int sides=9){Ball(p,V(r,r,r),sides);}
    public void Ring(Vector3 center,float radius,float wire,Quaternion q=default,int n=32,int sides=7,float ratio=1){
        if(q==default)q=I;
        Grid(n,sides,(i,j)=>{
            float a=Tau*i/n,b=Tau*j/sides;
            return center+q*V(Sin(a)*(radius+wire*Cos(b)),wire*Sin(b),Cos(a)*(radius*ratio+wire*Cos(b)));
        },Tau*radius*size,Tau*wire*size,true,true);
    }
    public void Rod(Vector3 from,Vector3 to,float a,float b=-1,int sides=10,bool cap=true){
        if(b<0)b=a;
        var d=to-from;
        float len=d.magnitude;
        if(len<.00001f)return;
        var q=Quaternion.FromToRotation(U,d/len);
        var step=cap?3:1;
        Grid(sides,step,(i,j)=>from+q*Rad(Tau*i/sides,cap&&(j==0||j==3)?.00005f:j<=step/2?Max(a,.00005f):Max(b,.00005f))+(j>step/2?d:O),Tau*a*size,len*size,true);
    }
    public void Tube(int n,int m,Func<float,Vector3> path,Func<float,float> radius,Vector3 axis=default,float ratio=1,float ribs=0){
        var points=new Vector3[n+1];var across=new Vector3[n+1];var normal=new Vector3[n+1];
        float length=0;
        for(int i=0;i<=n;i++){points[i]=path((float)i/n);if(i>0)length+=(points[i]-points[i-1]).magnitude;}
        for(int i=0;i<=n;i++){
            var vec=(points[Min(i+1,n)]-points[Max(0,i-1)]).normalized;
            if(axis==default||Abs(Vector3.Dot(axis,vec))>.995f)axis=Abs(vec.z)<.94f?F:Rt;
            across[i]=Vector3.Cross(vec,axis).normalized;
            normal[i]=axis=Vector3.Cross(across[i],vec).normalized;
        }
        Grid(m,n,(i,j)=>{
            float a=Tau*i/m,w=Max(.0001f,radius((float)j/n))*(1+ribs*Cos(a*5));
            return points[j]+w*(across[j]*Sin(a)+ratio*normal[j]*Cos(a));
        },Tau*size*radius(.5f),length*size,true);
    }
    public void Curve(Vector3 a,Vector3 h,Vector3 b,float r,float end=-1,int n=10,int m=8){
        if(end<0)end=r;
        Tube(n,m,t=>Bez(a,h,b,t),t=>Lerp(r,end,t));
    }
    public void Chain(Vector3 a,Vector3 h,Vector3 b,int count,float rad,float gauge){
        for(int i=0;i<=count;i++){
            float u=(float)i/count;
            var dir=VL(h-a,b-h,u).normalized;
            Ring(Bez(a,h,b,u),rad,gauge,Quaternion.FromToRotation(F,dir)*Q(0,0,20+i*90),14,6,1.52f);
        }
    }
    public Mesh Bake(string name){
        var m=P.Keep(new Mesh{name=name});if(pos.Count>65534)m.indexFormat=IndexFormat.UInt32;
        m.SetVertices(pos);m.SetNormals(norm);m.SetColors(colors);m.SetUVs(0,uv);
        m.subMeshCount=faces.Count;for(int i=0;i<faces.Count;i++)m.SetTriangles(faces[i],i,false);
        m.RecalculateBounds();m.UploadMeshData(true);return m;
    }
    public Transform Finish(Transform parent,string name,Vector3 loc=default,Quaternion q=default,int layer=-1){
        var t=Node(name,parent,loc,q,layer);
        Show(t,Bake(name),mats.ToArray());return t;
    }
}
