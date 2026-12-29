using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public class Sheet
{
    public readonly int width,height;
    public readonly Vector3[] p;
    public readonly Vector2[] uv;
    public readonly Color32[] color;
    public Mesh mesh;
    public readonly Transform tr;
    public Sheet(string name,Transform parent,Material m,int w,int h,Func<float,float,bool> hole=null,bool invert=false)
    {
        width=w;height=h;
        int n=(w+1)*(h+1);
        p=new Vector3[n];uv=new Vector2[n];color=new Color32[n];
        tr=Node(name,parent);
        mesh=P.Keep(new Mesh{name=name});mesh.MarkDynamic();
        for(int i=0;i<n;i++){
            uv[i]=new Vector2((i%(w+1))/(float)w,(i/(w+1))/(float)h);
            color[i]=C(0xffffff);
        }
        mesh.vertices=p;mesh.uv=uv;mesh.colors32=color;
        Retriangulate(hole,invert);
        Show(tr,mesh,m);
    }
    public void Retriangulate(Func<float,float,bool> hole,bool invert=false){
        var idx=new List<int>();
        for(int j=0;j<height;j++)for(int i=0;i<width;i++){
            if(hole!=null&&hole((i+.5f)/width,(j+.5f)/height))continue;
            int k=j*(width+1)+i;
            idx.Add(k);idx.Add(k+1);idx.Add(k+1+width);idx.Add(k+1+width);idx.Add(k+1);idx.Add(k+width+2);
        }
        if(invert)idx.Reverse();
        mesh.SetTriangles(idx,0);
    }
    public void Paint(){mesh.colors32=color;mesh.uv=uv;}
    public void Refresh(){mesh.vertices=p;mesh.RecalculateNormals();mesh.RecalculateBounds();}
}
public sealed class Mantle
{
    readonly Transform tr;
    readonly Sheet cloth;
    const int W=94,H=49;
    readonly float[] rag=new float[W+1];
    readonly Vector3[] nodes=new Vector3[H+1];
    readonly float[] folds=new float[W+1];
    Vector3 last,flow;
    float angle,fling;
    public Mantle(Transform chest){
        tr=chest;
        cloth=new Sheet("Обгоревшая мантия",chest,P.mantle,W,H,(u,v)=>{
            return (v>.47f&&v<.83f&&Abs(u-.23f-.016f*Sin(v*10))<.021f*S(.4f,.79f,v))||
              (v>.67f&&v<.91f&&Abs(u-.79f-.024f*Sin(v*17))<.014f)||
              (v>.78f&&Abs(u-.35f-.018f*Sin(v*21))<.016f)||
              (v>.54f&&v<.68f&&Abs(u-.127f-.009f*Sin(v*14))<.014f)||
              (v>.371f&&v<.45f&&Abs(u-.62f-.029f*Sin(v*26))<.0085f)||
              (v>.62f&&v<.72f&&Abs(u-.51f-.022f*Sin(v*18))<.012f);
        });
        for(int x=0;x<=W;x++){
            float u=(float)x/W;
            rag[x]=.115f*rnd()+.059f*Sin(7*PI*u)+.255f*Pow(Abs(Cos(19.2f*u+.3f)),13)+.29f*Pow(Abs(Sin(40.9f*u)),13);
            folds[x]=.055f*Sin(9*PI*u)+.014f*Cos(25*PI*u)+.026f*Sin(6*PI*u)+.008f*Sin(31*PI*u);
            for(int y=0;y<=H;y++){
                int k=y*(W+1)+x;float v=(float)y/H;
                float light=.933f-.39f*S(.73f,1,v)-.21f*S(.23f,0,v)+.137f*Sin(u*31.4f)+.058f*Sin(u*61.4f+v*5);
                if(x==2||x==W-2)light*=.65f;
                if(v>.82f)light*=rnd(.7f,1.08f);
                cloth.color[k]=new Color(light,light*.87f,light*.74f);
                cloth.uv[k]=new Vector2(u,v);
            }
        }
        cloth.Paint();
    }
    public void Set(float dt,float speed,float spin,float tuck,float force=0){
        float t=Fresco.time;
        Vector3 p=tr.TransformPoint(V(0,.477f,-.196f));
        var vel=last==O||dt<=0?O:Vector3.ClampMagnitude((last-p)/dt,8.5f);last=p;
        flow=VL(flow,vel,Dmp(6,dt));var v=tr.InverseTransformDirection(flow);
        angle=Lerp(angle,Clamp(spin,-360,360)/360,Dmp(5,dt));
        fling=Lerp(fling,Clamp01(.11f*speed+force+.035f*v.magnitude),Dmp(6,dt));
        float a=t*3.42f;
        nodes[0]=V(-.012f,.51f,-.193f);
        for(int y=1;y<=H;y++){
            float f=(float)y/H;
            float echo=a-4.9f*f;
            float sway=-.513f-.413f*S(.17f,.91f,f)-.227f*Sin(echo*.6f)+.856f*angle-.111f*v.x;
            float air=.5f*fling+.114f*Sin(echo*1.52f)*(.66f+fling);
            Vector3 tangent=V(sway*(.19f+f*1.63f),-1f+air+.2f*f+.36f*force,-.196f-.65f*Exp(-f*10)-.87f*fling-.277f*Cos(echo)+.048f*v.z);
            tangent=VL(tangent,V(-.3f,-.23f+.58f*f,-.9f),tuck);
            nodes[y]=nodes[y-1]+tangent.normalized*(1.688f/H);
        }
        Vector3 up=tr.InverseTransformDirection(U);
        for(int y=0;y<=H;y++){
            float f=(float)y/H;
            float fl=Sin(a-5.7f*f);
            float width=.47f+.82f*Pow(f,.79f);
            Vector3 tangent=y==0?Vector3.down:(nodes[y]-nodes[y-1]).normalized;
            for(int x=0;x<=W;x++){
                float u=(float)x/W,d=u-.5f;
                float flutter=Sin(9*u+a-5*f);
                float billow=.116f*Sin(8.7f*u-a*.79f+7*f)*S(.18f,.89f,f);
                float ripple=.036f*Sin(u*37+f*10-a)*Sin(u*9+f*7-a*.61f)+.011f*Sin(f*17+u*71-a);
                Vector3 o=nodes[y]+V(d*width+.034f*f*Cos(8*u-5*f+a*.4f),d*(-.022f-.81f*f+.25f*fl*f)+.099f*d*fl*f+billow,
                    d*d*(.22f+.16f*f)-folds[x]*(.8f+.64f*f)+.063f*flutter+.087f*f*Sin(u*20-1.42f*a+7*f)+ripple+billow*.61f);
                o-=tangent*(rag[x]*(.72f+f*.08f)*Pow(f,6));
                float hide=-.227f-.112f*S(0,.32f,f)+.039f*S(.39f,0,f)*Abs(d)*2+.38f*folds[x];
                o.z=Min(o.z,hide);
                o.z=Lerp(-.201f+.047f*Abs(d),o.z,S(0,.112f,f));
                float h=Vector3.Dot(o,up)+tr.position.y;
                o+=up*Max(0,.047f-h);
                cloth.p[y*(W+1)+x]=o;
            }
        }
        cloth.Refresh();
    }
}
public sealed class Limb
{
    public Transform upper,lower,tip,open;
    public float a,b;
    public Vector3 bend,end;
    public static Vector3 Knee(Vector3 anchor,Vector3 target,Vector3 pole,float a,float b){
        var line=target-anchor;
        float len=Max(.001f,line.magnitude);
        var axis=line/len;var n=Vector3.ProjectOnPlane(pole,axis).normalized;
        if(n.sqrMagnitude<.1f)n=Vector3.ProjectOnPlane(F,axis).normalized;
        float x=Clamp((len*len+a*a-b*b)/(2*len),-a,a);
        return anchor+axis*x+n*Sqrt(Max(0,a*a-x*x));
    }
    public static Quaternion Down(Vector3 to,Vector3 forward){
        var up=-to.normalized;
        var front=Vector3.ProjectOnPlane(forward,up);
        if(front.sqrMagnitude<1e-5f)front=Vector3.ProjectOnPlane(U,up);
        if(front.sqrMagnitude<1e-5f)front=F;
        return Quaternion.LookRotation(front,up);
    }
    public void Fit(Vector3 from,Vector3 to,Vector3 pole,Vector3 front,Quaternion rot){
        Vector3 e=from+Vector3.ClampMagnitude(to-from,a+b-.0001f);
        bend=Knee(from,e,pole,a,b);end=e;
        upper.SetPositionAndRotation(from,Down(bend-from,front));
        lower.SetPositionAndRotation(bend,Down(e-bend,front));
        tip.SetPositionAndRotation(end,rot);
        if(open)open.SetPositionAndRotation(end,rot);
    }
}
