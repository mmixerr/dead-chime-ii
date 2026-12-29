using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static R;

// Shared upload path. Static indices, one interleaved buffer and one draw per batch.
// Nothing grows during a fight, including at the particle limit.
sealed partial class FXBatch<T> where T:struct
{
    readonly Mesh mesh;
    readonly MeshRenderer renderer;
    int lastCount,lastIndices;
    bool visible;
    internal Shader DrawShader=>renderer.sharedMaterial.shader;
    public readonly T[] vertices;
    readonly Bounds bounds=new Bounds(O,V(100,90,100));
    const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
    public FXBatch(string name,int layer,int capacity,ushort[] indices,Material mat,params VertexAttributeDescriptor[] layout){
        vertices=new T[capacity];
        mesh=P.Keep(new Mesh{name=name});
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(capacity,layout);
        mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
        mesh.SetIndexBufferData(indices,0,0,indices.Length,flags);
        mesh.subMeshCount=1;
        mesh.bounds=bounds;
        // Exercise the same generic upload and submesh binding as the first
        // hit while loading. This never exposes placeholder geometry.
        mesh.SetVertexBufferData(vertices,0,0,Min(4,capacity),0,flags);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,0){bounds=bounds,vertexCount=0},flags);
        renderer=Show(Node(name,null,O,I,layer),mesh,mat);
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.enabled=false;
    }
    public void Upload(int count,int indexCount){
        if(ReferenceEquals(renderer,null)){ReviewUpload(count,indexCount);return;}
        bool show=count>0;
        if(visible!=show){renderer.enabled=show;visible=show;}
        if(!show)return;
        mesh.SetVertexBufferData(vertices,0,0,count,0,flags);
        if(lastCount==count&&lastIndices==indexCount)return;
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,indexCount){bounds=bounds,vertexCount=count},flags);
        lastCount=count;lastIndices=indexCount;
    }
}

public sealed partial class Cards
{
    [StructLayout(LayoutKind.Sequential)]
    struct Vertex
    {
        public Vector3 pos;
        public Color32 col;
        public Vector2 uv;
        public Vector4 attr;
    }
    readonly FXBatch<Vertex> batch;
    internal Shader DrawShader=>batch.DrawShader;
    readonly Vertex[] overlay;
    int count,reserved;
    internal int PendingQuads=>(count+reserved)/4;
    bool drawingMarks;
    public Cards(string name,int layer):this(name,layer,8192){}
    public Cards(string name,int layer,int quads){
        quads=Clamp(quads,1,16383);
        ushort[] ix=new ushort[quads*6];
        for(int i=0,v=0;i<ix.Length;i+=6,v+=4){
            ix[i]=ix[i+5]=(ushort)v;ix[i+1]=(ushort)(v+1);
            ix[i+2]=ix[i+3]=(ushort)(v+2);ix[i+4]=(ushort)(v+3);
        }
        var mat=P.Make("Matter");
        if(layer==P.HiddenMirror){
            mat.renderQueue=3013;
            overlay=new Vertex[quads*4];
        }
        batch=new FXBatch<Vertex>(name,layer,quads*4,ix,mat,
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
    }
    public void Add(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int kind,int tint,float alpha,float gain,float age,float seed,float tip=1){
        if(count+reserved>=batch.vertices.Length||alpha<.003f)return;
        var v=new Vertex{pos=a,col=C(tint,RoundToInt(Clamp01(alpha)*255)),uv=new Vector2(-1,-1),attr=new Vector4(kind,gain,age,seed)};
        var buf=overlay!=null&&!drawingMarks?overlay:batch.vertices;
        buf[count++]=v;v.pos=b;v.uv.x=1;buf[count++]=v;
        v.pos=c;v.uv.y=1;v.col.a=(byte)RoundToInt(Clamp01(alpha*tip)*255);buf[count++]=v;
        v.pos=d;v.uv.x=-1;buf[count++]=v;
    }
    public void Rect(Vector3 p,Vector3 x,Vector3 y,int kind,int tint,float a,float gain=1,float age=0,float seed=0){
        Add(p-x-y,p+x-y,p+x+y,p-x+y,kind,tint,a,gain,age,seed);
    }
    // BossSpells draws before the particle update. Preserve these cards and
    // put them above opaque blood marks in this same premultiplied batch.
    public void HoldOverlay(){
        if(overlay==null||drawingMarks)return;
        drawingMarks=true;
        reserved=count;count=0;
    }
    public void Done(){
        // Overlay vertices are staged directly by Add. Copy exactly once.
        if(overlay!=null&&!drawingMarks)HoldOverlay();
        if(reserved>0){
            System.Array.Copy(overlay,0,batch.vertices,count,reserved);
            count+=reserved;reserved=0;
        }
        batch.Upload(count,count/4*6);
        count=0;drawingMarks=false;
    }
}
