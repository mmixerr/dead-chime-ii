using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

// Screen typography in logical pixels. Both glyph faces and flat ornaments share one draw call.
public sealed partial class Gild
{
    struct Letter { public float em,x,y,w,h,dx,dy,advance; }
    readonly Letter[,] glyphs=new Letter[2,10000];
    readonly List<Vector3> pos=new List<Vector3>(12288);
    readonly List<Vector2> uv=new List<Vector2>(12288);
    readonly List<Color> colors=new List<Color>(12288);
    readonly List<int> faces=new List<int>(18432);
    readonly Material ink;
    readonly Texture2D pages;
    readonly Mesh mesh;
    readonly Vector2 no=new Vector2(-1,-1);
    public float W,H,scale,fade=1;
    public const int White=0xfff1d8,Gold=0xe3b475,Warm=0xffdb93,Sub=0xc0c4c6,Soot=0x06080c;
    public Gild(){
        var data=Resources.Load<TextAsset>("Type/Glyphs").bytes;
        ink=P.Make("Gild");
        pages=new Texture2D(2048,2048,TextureFormat.R8,true,true){name="Golos • Cormorant",filterMode=FilterMode.Trilinear,mipMapBias=-.42f,wrapMode=TextureWrapMode.Clamp};
        using(var reader=new BinaryReader(new MemoryStream(data))){
            int n=reader.ReadInt32();
            for(int i=0;i<n;i++){
                int k=reader.ReadInt32();int em=reader.ReadInt32();
                Letter a=new Letter{em=em,x=reader.ReadSingle(),y=reader.ReadSingle(),w=reader.ReadSingle(),h=reader.ReadSingle(),dx=reader.ReadSingle(),dy=reader.ReadSingle(),advance=reader.ReadSingle()};
                glyphs[em>100?1:0,k]=a;
            }
            pages.SetPixelData(reader.ReadBytes(2048*2048),0);
            pages.Apply(true,true);
        }
        ink.SetTexture("_Atlas",pages);
        mesh=new Mesh{name="Гравюра"};mesh.MarkDynamic();
    }
    public void Begin(int width,int height){
        pos.Clear();uv.Clear();colors.Clear();faces.Clear();
        fade=1;
        scale=Min(width/1536f,height/1080f);
        W=width/scale;H=height/scale;
    }
    public void Flush(RenderTexture dest){
        if(pos.Count==0)return;
        mesh.Clear();
        mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);
        mesh.SetTriangles(faces,0,false);mesh.bounds=new Bounds(O,V(20000,20000,20000));
        ink.SetVector("_Dims",new Vector4(W,H,0,0));
        ink.SetFloat("_Flip",dest!=null&&SystemInfo.graphicsUVStartsAtTop?-1:1);
        RenderTexture old=RenderTexture.active;
        Graphics.SetRenderTarget(dest);ink.SetPass(0);
        Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
        RenderTexture.active=old;
    }
    public void Dispose(){
        Object.Destroy(pages);Object.Destroy(mesh);
    }
    Color ColorOf(int k,float a){Color f=C(k);f.a=Clamp01(a*fade);return f;}
    void Points(Vector2 a,Vector2 b,Vector2 c,Vector2 d){
        int n=pos.Count;
        pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
        faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n+2);faces.Add(n+3);faces.Add(n);
    }
    void Flat(Color t){
        colors.Add(t);colors.Add(t);colors.Add(t);colors.Add(t);
        uv.Add(no);uv.Add(no);uv.Add(no);uv.Add(no);
    }
    void RectCoords(float x,float y,float w,float h){
        Points(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h));
    }
    public void Box(float x,float y,float w,float h,int hex,float opacity=1){
        if(opacity<=0||w==0||h==0)return;
        RectCoords(x,y,w,h);Flat(ColorOf(hex,opacity));
    }
    public void Tint(float x,float y,float w,float h,int tint1,int tint2,float a1,float a2,bool horizontal=false){
        var a=ColorOf(tint1,a1);var b=ColorOf(tint2,a2);
        RectCoords(x,y,w,h);
        colors.Add(a);colors.Add(horizontal?b:a);colors.Add(b);colors.Add(horizontal?a:b);
        uv.Add(no);uv.Add(no);uv.Add(no);uv.Add(no);
    }
    public void Corner(float x,float width,float height,int color,float a){
        RectCoords(x,0,width,height);
        colors.Add(ColorOf(color,a));colors.Add(ColorOf(color,0));colors.Add(ColorOf(color,0));colors.Add(ColorOf(color,0));
        uv.Add(no);uv.Add(no);uv.Add(no);uv.Add(no);
    }
    // Resolve is a single-sample presentation surface. Pad line strips by
    // one screen pixel and evaluate their coverage analytically in the ink pass.
    void StrokeInk(Color c,float halfWidth,float outer,float inner){
        colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
        float code=-8-halfWidth*scale;
        var a=new Vector2(code,outer*scale);var b=new Vector2(code,inner*scale);
        uv.Add(a);uv.Add(a);uv.Add(b);uv.Add(b);
    }
    public void Line(float x,float y,float x2,float y2,float stroke,int color,float opacity=1){
        if(opacity<=0||stroke<=0)return;
        Vector2 a=new Vector2(x,y),b=new Vector2(x2,y2),delta=(b-a).normalized;
        float halfWidth=stroke*.5f,expanded=halfWidth+.78f/scale;
        Vector2 r=new Vector2(-delta.y,delta.x)*expanded;
        Points(a-r,b-r,b+r,a+r);StrokeInk(ColorOf(color,opacity),halfWidth,-expanded,expanded);
    }
    public void Jewel(float x,float y,float w,float h,int tint=Gold,float a=1){
        Points(new Vector2(x-w,y),new Vector2(x,y-h),new Vector2(x+w,y),new Vector2(x,y+h));Flat(ColorOf(tint,a));
    }
    public void Circle(float x,float y,float radius,float stroke,int color=Gold,float a=1,int segments=36,float start=0,float arc=Tau){
        if(a*fade<.003f||segments<=0||stroke<=0||arc==0)return;
        float halfWidth=stroke*.5f,extent=halfWidth+.78f/scale;
        float outer=radius+extent,inner=Max(0,radius-extent);
        float step=arc/segments,c=Cos(step),s=Sin(step),a1=Cos(start),a2=Sin(start);
        var dye=ColorOf(color,a);
        float innerDistance=inner<=0?-Max(0,halfWidth-1/scale):-extent;
        for(int i=0;i<segments;i++){
            float b1=a1*c-a2*s,b2=a1*s+a2*c;
            Points(new Vector2(x+a1*outer,y+a2*outer),new Vector2(x+b1*outer,y+b2*outer),
                new Vector2(x+b1*inner,y+b2*inner),new Vector2(x+a1*inner,y+a2*inner));
            StrokeInk(dye,halfWidth,extent,innerDistance);
            a1=b1;a2=b2;
        }
    }
    public void Seal(float x,float y,float r,int color=Gold,float a=1){
        Circle(x,y,r*.747f,1.3f,color,a*.86f,32);
        Circle(x,y,r*.543f,1.14f,color,a*.53f,28);
        for(int i=0;i<16;i++){
            float rad=Tau*i/16,sa=Sin(rad),ca=Cos(rad);
            float extent=i%4==0?1.13f:i%2==0?.827f:.591f;
            float w=i%4==0?.111f:.064f;
            Points(new Vector2(x+.09f*r*ca,y+.09f*r*sa),new Vector2(x+r*(ca*.34f-sa*w),y+r*(sa*.34f+ca*w)),
              new Vector2(x+r*extent*ca,y+r*extent*sa),new Vector2(x+r*(ca*.34f+sa*w),y+r*(sa*.34f-ca*w)));
            Flat(ColorOf(color,i%2==0?a:a*.66f));
        }
        Jewel(x,y,r*.143f,r*.143f,color,a);
    }
    public void Rule(float x,float y,float w,int color=Gold,float opacity=1){
        foreach(int s in Both){
            Tint(x+s*13,y,w*.5f*s,1.5f,color,color,opacity,0,true);
            Jewel(x+s*13f,y,5,2,color,opacity);
        }
        Jewel(x,y,5,5,color,opacity);
    }
    public float Width(string str,float size,int face=0,float track=0){
        float width=0;
        foreach(char ch in str){
            if(ch>=10000)continue;
            var g=glyphs[face,ch];if(g.em<1)continue;
            width+=g.advance*size/g.em+track;
        }
        return Max(0,width-track);
    }
    public void Label(string str,float x,float y,float size,int hex=White,float opacity=1,int face=0,float align=0,float track=0,bool shade=true,bool foil=false){
        if(string.IsNullOrEmpty(str)||opacity*fade<=.013f)return;
        float start=align==0?x:x-Width(str,size,face,track)*align;
        for(int pass=shade?0:1;pass<=1;pass++){
            float pen=start;
            Color col=ColorOf(pass==0?0:hex,opacity*(pass==0?.85f:1));
            foreach(char ch in str){
                if(ch>=10000)continue;
                var g=glyphs[face,ch];if(g.em<1)continue;
                float k=size/g.em;
                float dx=pen+(g.dx-2)*k;
                float dy=y+(g.dy-2)*k+(pass==0?Max(1.42f,.04f*size):0);
                if(g.h>0){
                    RectCoords(dx,dy,(g.w+4)*k,(g.h+4)*k);
                    float u=(g.x-2)/2048,v=(g.y-2)/2048,u1=(g.x+g.w+2)/2048,v1=(g.y+g.h+2)/2048;
                    if(foil&&pass==1){u+=2;u1+=2;}
                    uv.Add(new Vector2(u,v));uv.Add(new Vector2(u1,v));uv.Add(new Vector2(u1,v1));uv.Add(new Vector2(u,v1));
                    colors.Add(col);colors.Add(col);colors.Add(col);colors.Add(col);
                }
                pen+=g.advance*k+track;
            }
        }
    }
    public void Frame(float x,float y,float w,float h,int tint=Gold,float opacity=1,float width=1.6f){
        Box(x,y,w,width,tint,opacity);Box(x,y+h-width,w,width,tint,opacity);
        Box(x,y,width,h,tint,opacity);Box(x+w-width,y,width,h,tint,opacity);
    }
}