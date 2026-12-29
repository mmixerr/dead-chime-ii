using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Local +Y is the exposed side of both caps. With the upper cap rotated 180
// degrees about X the two sections share a perimeter and a spinal centre.
public static class CutFace
{
    static readonly Mesh[] cache = new Mesh[6];
    static Material surface;

    public static Transform Make(Transform parent,int style,bool upper)
    {
        style=Clamp(style,0,2);
        int key=2*style+(upper?1:0);
        if(!surface)surface=P.Make("CutFace");
        if(!cache[key])cache[key]=P.Keep(new Section(style,upper).Build());
        Transform cap=R.Node(upper?"Срез • грудная клетка":"Срез • пояс",parent,Vector3.zero,Quaternion.identity,P.Actor);
        cap.gameObject.AddComponent<MeshFilter>().sharedMesh=cache[key];
        var renderer=cap.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=surface;
        ActorFlow.Register(renderer,cap);
        return cap;
    }

    sealed class Section
    {
        const float Tau=2*PI;
        const int N=96;
        readonly bool upper;
        readonly int style;
        readonly float seed;
        readonly List<Vector3> pos=new List<Vector3>(4200);
        readonly List<Vector2> uv=new List<Vector2>(4200);
        readonly List<Color> tint=new List<Color>(4200);
        readonly List<int> indices=new List<int>(22000);

        // RGB is linear albedo. Alpha is the local amount of liquid.
        static readonly Color Pool=new Color(.097f,.0016f,.0047f,1);
        static readonly Color Clot=new Color(.032f,.0011f,.0033f,.62f);
        static readonly Color Red=new Color(.382f,.016f,.020f,.71f);
        static readonly Color Wine=new Color(.157f,.004f,.012f,.75f);
        static readonly Color Fascia=new Color(.69f,.214f,.122f,.51f);
        static readonly Color Bone=new Color(.78f,.563f,.334f,.23f);
        static readonly Color Marrow=new Color(.341f,.075f,.037f,.68f);

        public Section(int style,bool upper)
        {
            this.style=style;this.upper=upper;
            seed=1.19f+style*2.83f;
        }

        // Do not advance the combat random stream when a rig is constructed.
        float Rand(int id)
        {
            uint x=unchecked((uint)(id+971*style+81)*0x9e3779b9u);
            x^=x>>16;x=unchecked(x*0x7feb352du);x^=x>>15;
            return (x&65535u)*(1f/65536f);
        }
        static Vector3 Radial(float a)=>new Vector3(Cos(a),0,Sin(a));
        static Vector3 Y(float h)=>new Vector3(0,h,0);
        int Vertex(Vector3 p,Color c,float u,float v)
        {
            int k=pos.Count;
            pos.Add(p);tint.Add(c);uv.Add(new Vector2(u,v));
            return k;
        }
        void Tri(int a,int b,int c)
        {
            indices.Add(a);
            indices.Add(upper?c:b);
            indices.Add(upper?b:c);
        }
        // Increasing angle followed by increasing radius gives an upward face.
        void Band(int a,int b,int n,bool close=true)
        {
            for(int j=0;j<(close?n:n-1);j++){
                int k=(j+1)%n;
                Tri(a+j,a+k,b+j);
                Tri(a+k,b+k,b+j);
            }
        }
        void Fan(int center,int start,int n,bool top)
        {
            for(int j=0;j<n;j++){
                int a=start+j,b=start+(j+1)%n;
                if(top)Tri(center,b,a);else Tri(center,a,b);
            }
        }
        static Color Tone(Color c,float level)=>new Color(c.r*level,c.g*level,c.b*level,c.a);

        // The same slightly scalloped footprint is used on either side. The
        // narrow negative-Y skirt overlaps the source mesh at oblique angles.
        float Rim(float a)
        {
            return .97f+.016f*Sin(3*a+seed)+.012f*Sin(7*a-seed)+.008f*Sin(17*a+2*seed);
        }
        void Basin()
        {
            float[] r={.19f,.42f,.61f,.72f,.755f,.797f,.835f,.864f,.903f,.932f,.96f,.99f,1f,.995f,.962f,.88f};
            float[] h={.013f,.009f,.012f,.016f,.048f,.104f,.076f,.058f,.112f,.106f,.075f,.043f,.002f,-.044f,-.11f,-.194f};
            Color skin=Color.Lerp(Wine,Fascia,.26f+style*.073f);
            Color[] c={Pool,Pool,Pool,Clot,Wine,Red,Wine,Clot,Red,Fascia,skin,Wine,skin,Wine,Clot,Clot};
            int center=Vertex(Y(.012f),Pool,0,0);
            for(int row=0;row<r.Length;row++){
                int start=pos.Count;
                for(int j=0;j<N;j++){
                    float a=Tau*j/N;
                    float scar=Rand(j+48)-.5f, wave=Sin(9*a+seed)+.46f*Sin(21*a-seed);
                    float radius=r[row]*(Rim(a)+.014f*scar);
                    float fold=.022f*wave+.046f*scar+.012f*Sin(4*a+seed);
                    float fray=Rand(j+(upper?179:287))-.5f;
                    float height=h[row]+(row<4 ? .003f*wave+.003f*scar :
                        fold+fray*(row==8||row==9?.085f:.019f));
                    Color al=c[row];
                    if(row==9)al=Color.Lerp(Red,Fascia,Clamp01(.34f+.48f*wave+.57f*fray));
                    if(row==5)al=Color.Lerp(Red,Wine,.49f+.42f*Sin(a*5+seed));
                    al=Tone(al,.93f+.27f*scar+.18f*fray);
                    Vector3 p=Radial(a)*radius+Y(height);
                    Vertex(p,al,p.x+.23f*p.y,p.z-.6f*p.y);
                }
                if(row==0)Fan(center,start,N,true);
                else Band(start-N,start,N);
            }
            int baseRing=pos.Count-N;
            Fan(Vertex(Y(-.201f),Clot,0,0),baseRing,N,false);
        }

        // Each muscle is a separate arched bundle that sinks into the pool
        // along its whole perimeter. UVs run along, then across, the fibres.
        void Muscle(int id,float begin,float span,float inner,float outer,float rise)
        {
            const int segments=16,rows=9;
            float phase=Rand(id+144)*Tau;
            float bend=.08f*(Rand(id+141)-.5f);
            Color muscle=Color.Lerp(Wine,Red,.34f+.63f*Rand(id+23));
            for(int j=0;j<rows;j++){
                int start=pos.Count;
                float v=j/(rows-1f),k=2*v-1;
                for(int i=0;i<=segments;i++){
                    float t=(float)i/segments;
                    float arc=Sin(PI*t);
                    float a=begin+span*t+.088f*k*Sin(phase+2*t)+.026f*Sin(5*t+v+phase);
                    float rad=Lerp(inner,outer,.5f+k*(.25f+.25f*arc))+
                        bend*arc+.013f*Sin(t*8+phase)+.008f*Sin(t*19+2*phase);
                    float dome=Sqrt(Max(0,arc*(1-k*k)));
                    float slip=Sin(phase+t*6+v*2);
                    float fib=Rand(id*601+i+87*j)-.5f;
                    float y=-.015f+dome*(rise+.025f*slip+.015f*fib+
                        .012f*Sin(27*v+phase+1.6f*t)+(upper?.014f:-.014f)*Sin(4*t+phase));
                    Color al=Color.Lerp(Clot,muscle,Min(1,dome*1.41f));
                    float tendon=Clamp01((Abs(k)-.5f)*2)*Clamp01(.45f+.55f*slip+.41f*fib);
                    al=Color.Lerp(al,Fascia,tendon*.67f);
                    Vertex(Radial(a)*rad+Y(y),Tone(al,.95f+.24f*fib),phase+t*span*rad,v*(outer-inner));
                }
                if(j>0)Band(start-segments-1,start,segments+1,false);
            }
        }

        // A chipped lumbar body with a porous core, cortical shell and two
        // transverse processes. Its offset leaves room for anterior tissue.
        void Vertebra(Vector3 pivot,float sx,float sz,float top,int id)
        {
            int n=id==0?40:18;
            float[] rad={.29f,.58f,.72f,.82f,.925f,1,.97f,.84f};
            float[] y={-.035f,-.022f,-.009f,.009f,.003f,-.02f,-.071f,-.19f};
            Color[] colors={Marrow,Marrow,Fascia,Bone,Bone,Marrow,Wine,Clot};
            int center=Vertex(pivot+Y(top-.046f),id==0?Wine:Marrow,pivot.x,pivot.z);
            for(int row=0;row<rad.Length;row++){
                int start=pos.Count;
                for(int j=0;j<n;j++){
                    float a=Tau*j/n;
                    float chip=Rand(2600+id*63+j+(upper?187:0))-.5f;
                    float offset=Sin(3*a+seed)*.052f+Sin(5*a-seed)*.065f+.08f*chip;
                    float r=rad[row]*(1+offset);
                    float h=top+y[row]+chip*.044f+.014f*Cos(a+seed)*(upper?1:-1);
                    Vector3 p=pivot+new Vector3(sx*Cos(a)*r,h,sz*Sin(a)*r);
                    Color al=colors[row];
                    if(row<=2)al=Color.Lerp(Wine,al,.43f+Rand(j+771+row*41)*.57f);
                    if(row==3&&chip<-.29f)al=Marrow;
                    Vertex(p,Tone(al,.98f+.27f*chip),p.x,p.z+.36f*p.y);
                }
                if(row==0)Fan(center,start,n,true);
                else Band(start-n,start,n);
            }
            int bottom=pos.Count-n;
            Fan(Vertex(pivot+Y(top-.202f),Clot,0,0),bottom,n,false);
        }

        // Tapered torn strips have a rounded cross section, a buried root
        // and a free tip. Groups of short fibres share a common tear direction.
        void Strip(Vector3 root,Vector3 drift,float height,float width,Color color,int id)
        {
            const int sides=6;
            Vector3 axis=drift.normalized,side=new Vector3(-axis.z,0,axis.x);
            for(int j=0;j<5;j++){
                int start=pos.Count;
                float t=j*.222f;
                Vector3 p=root+drift*(t*t)+Y(height*t)+side*(Sin(t*PI)*width*.61f);
                float size=width*(1-.83f*t)*(.93f+.28f*Rand(id+j));
                Color al=Color.Lerp(Wine,color,t);
                for(int k=0;k<sides;k++){
                    float a=Tau*k/sides;
                    Vector3 q=p+side*(Sin(a)*size)+axis*(Cos(a)*size*.52f);
                    Vertex(q,al,t*height+id*.027f,Sin(a)*size);
                }
                if(j>0)Band(start,start-sides,sides);
            }
            int end=pos.Count-sides;
            Fan(Vertex(root+drift+Y(height),color,id*.027f+height,0),end,sides,true);
        }

        public Mesh Build()
        {
            Basin();
            float a=-.92f+style*.04f;
            float[] spans={.77f,.64f,.96f,.82f,.65f,.89f,.72f,Tau-5.45f};
            for(int i=0;i<spans.Length;i++){
                float s=spans[i];
                Muscle(i,a,s-.022f,.47f+.12f*Rand(88+i),.81f+.021f*Rand(72+i),.129f+.049f*Rand(6+i));
                a+=s;
            }
            Muscle(9,-.38f,1.51f,.125f,.489f,.143f);
            Muscle(10,1.24f,1.08f,.106f,.501f,.112f);
            Muscle(11,2.38f,1.16f,.165f,.451f,.151f);
            Vector3 spine=new Vector3(.024f*Sin(seed),0,-.335f);
            Vertebra(spine,.158f,.131f,upper?.172f:.151f,0);
            for(int s=-1;s<=1;s+=2)
                Vertebra(spine+new Vector3(.169f*s,0,-.058f),.087f,.049f,.112f+.011f*s,s+2);
            int key=upper?410:710;
            for(int i=0;i<11;i++){
                float angle=Rand(key+i)*Tau;
                float length=.128f+.121f*Rand(key+i+55);
                Vector3 pull=Radial(angle+PI+1.15f*(Rand(key+i+24)-.5f))*(.04f+.13f*Rand(44+i));
                for(int j=0;j<2+i%2;j++){
                    int k=key+100+i*4+j;
                    Vector3 root=Radial(angle+.029f*j)*(.863f+.04f*Rand(k)) + Y(-.012f);
                    Color end=Color.Lerp(Red,Fascia,.083f+.71f*Rand(k+39));
                    Strip(root,pull*(.74f+.54f*Rand(k+52)),length*(.78f+.37f*Rand(k+17)),j==0?.034f:.016f,end,k);
                }
            }
            // Normalise the footprint once, before normals are reconstructed.
            float x=0,z=0;
            foreach(var p in pos){x=Max(x,Abs(p.x));z=Max(z,Abs(p.z));}
            for(int i=0;i<pos.Count;i++){
                var p=pos[i];pos[i]=new Vector3(p.x/x,p.y,(upper?-p.z:p.z)/z);
            }
            var mesh=new Mesh{name="Поясной срез "+style+(upper?" • верх":" • низ")};
            mesh.SetVertices(pos);mesh.SetColors(tint);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
