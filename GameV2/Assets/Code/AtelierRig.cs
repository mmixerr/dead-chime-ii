using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Mesh data is written by forge.cjs from the original Atelier generators. All meshes stay at
// their sculpt resolution. A pose is sampled once per moving group; the vertex stage applies
// the two neighbouring cloth / wing shape keys to all vertices in a single draw.
public sealed class AtelierRig
{
    internal const int Version=0x44434d34;
    public readonly string id;
    public readonly Transform root;
    public readonly Transform[] nodes;
    public readonly MeshFilter[] meshes;
    public readonly MeshRenderer[] renderers;
    public readonly int triangles;
    readonly Asset asset;
    readonly Material deform;
    readonly Dictionary<string,Transform> first=new Dictionary<string,Transform>(StringComparer.Ordinal);
    static readonly int PoseBank=Shader.PropertyToID("_PoseBank");
    static readonly int PoseA=Shader.PropertyToID("_PoseA");
    static readonly int PoseB=Shader.PropertyToID("_PoseB");
    static readonly int PoseT=Shader.PropertyToID("_PoseT");
    static readonly int ActorType=Shader.PropertyToID("_ActorType");
    static readonly Dictionary<string,Asset> cache=new Dictionary<string,Asset>(StringComparer.Ordinal);
    static readonly VertexAttributeDescriptor[] layout={
        new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
        new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.Float16,4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float16,4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float16,2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord3,VertexAttributeFormat.Float32,1)
    };
    const MeshUpdateFlags FastMesh=MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontNotifyMeshUsers|MeshUpdateFlags.DontResetBoneBounds;
    struct Key
    {
        public Vector3 p,s;
        public Quaternion r;
        public Key(BinaryReader br){
            p=ReadV(br);r=new Quaternion(br.ReadSingle(),br.ReadSingle(),br.ReadSingle(),br.ReadSingle());s=ReadV(br);
        }
        public void Set(Transform t){
            t.SetLocalPositionAndRotation(p,r);
            t.localScale=s;
        }
    }
    sealed class Track{
        public float seconds;
        public int frames,offset,shapes;
        public Key[] keys;
    }
    sealed class Chunk {
        public int anchor;
        public bool morph;
        public Mesh mesh;
    }
    sealed class Asset{
        public int[] parents;
        public string[] names;
        public Key[] rest;
        public int[] driven,extra;
        public Chunk[] batches;
        public int morphCount,triangles;
        public ComputeBuffer data;
        public Dictionary<string,Track> tracks=new Dictionary<string,Track>(StringComparer.Ordinal);
        public Material basis;
    }
    static Vector3 ReadV(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
    static string ReadName(BinaryReader b){
        int n=b.ReadInt32();
        if(n<0||n>65536)throw new InvalidDataException("Invalid rig string");
        return Encoding.UTF8.GetString(b.ReadBytes(n));
    }
    static Texture2D ReadTexture(BinaryReader br,int dim,string name){
        var tex=P.Keep(new Texture2D(dim,dim,TextureFormat.RGBA32,true,true));
        tex.name=name;tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=6;
        tex.SetPixelData(br.ReadBytes(dim*dim*4),0);
        tex.Apply(true,true);return tex;
    }
    static void CopyBytes(BinaryReader r,byte[] block,int count){
        int got=0;
        while(got<count){
            int n=r.Read(block,got,count-got);
            if(n<=0)throw new EndOfStreamException();
            got+=n;
        }
    }
    const int Packet=65536;
    static Asset ReadAsset(string name){
        string path=Path.Combine(Application.streamingAssetsPath,"Atelier",name+".dcm");
        float start=Time.realtimeSinceStartup;
        Asset a=new Asset();
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1024*128,FileOptions.SequentialScan))
        using(var br=new BinaryReader(file)){
            if(br.ReadInt32()!=Version||ReadName(br)!=name)throw new InvalidDataException("Unknown model "+name);
            int count=br.ReadInt32();
            a.parents=new int[count];a.names=new string[count];a.rest=new Key[count];
            var isJoint=new bool[count];isJoint[0]=true;
            for(int i=0;i<count;i++){
                int parent=a.parents[i]=br.ReadInt32();
                if(parent>=0)isJoint[parent]=true;
                a.names[i]=ReadName(br);a.rest[i]=new Key(br);
            }
            int size=br.ReadInt32();
            var mat=a.basis=P.Make("Atelier");mat.name="Atelier • "+name;
            int k=name=="knight"?1:name=="sword"?2:name=="gun"?3:name=="morok"?4:name=="lich"?5:name=="spine"?6:7;
            mat.SetFloat(ActorType,k);
            if(size>0){
                mat.SetTexture("_Carapace",ReadTexture(br,size,"Chitin albedo"));
                mat.SetTexture("_CarapaceN",ReadTexture(br,size,"Chitin relief"));
                mat.SetTexture("_CarapaceR",ReadTexture(br,size,"Chitin roughness"));
                mat.EnableKeyword("CHITIN");
            }
            mat.SetTexture("_Pores",P.Tex("fleshD"));
            mat.SetTexture("_Bark",P.Tex("armorN"));
            a.batches=new Chunk[br.ReadInt32()];
            byte[] staging=new byte[52*Packet];
            for(int b=0;b<a.batches.Length;b++){
                var ch=a.batches[b]=new Chunk();
                ch.anchor=br.ReadInt32();ch.morph=br.ReadInt32()!=0;
                var mesh=ch.mesh=P.Keep(new Mesh{name=ReadName(br)});
                var lo=ReadV(br);var hi=ReadV(br);
                int nv=br.ReadInt32(),ni=br.ReadInt32();
                if(nv<1||nv>2000000||ni%3!=0||ni<3)throw new InvalidDataException("Bad batch "+mesh.name);
                a.triangles+=ni/3;
                mesh.SetVertexBufferParams(nv,layout);
                int stride=mesh.GetVertexBufferStride(0);
                if(stride!=52)throw new InvalidDataException("Atelier layout "+stride);
                int vb=nv*stride;
                for(int offset=0;offset<vb;offset+=staging.Length){
                    int len=Min(staging.Length,vb-offset);
                    CopyBytes(br,staging,len);
                    mesh.SetVertexBufferData(staging,0,offset,len,0,FastMesh);
                }
                bool use32=nv>=65535;
                mesh.SetIndexBufferParams(ni,use32?IndexFormat.UInt32:IndexFormat.UInt16);
                int ib=ni*(use32?4:2);
                for(int offset=0;offset<ib;offset+=staging.Length){
                    int len=Min(staging.Length,ib-offset);
                    CopyBytes(br,staging,len);
                    mesh.SetIndexBufferData(staging,0,offset,len,FastMesh);
                }
                var bounds=new Bounds((lo+hi)*.5f,hi-lo);
                if(ch.morph)bounds.Expand(k==7?3.7f:k==4?2.45f:1.55f);
                else bounds.Expand(.018f);
                mesh.subMeshCount=1;
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,ni,MeshTopology.Triangles){firstVertex=0,vertexCount=nv,bounds=bounds},FastMesh);
                mesh.bounds=bounds;
                mesh.UploadMeshData(false);
            }
            a.driven=new int[br.ReadInt32()];
            for(int i=0;i<a.driven.Length;i++){a.driven[i]=br.ReadInt32();isJoint[a.driven[i]]=false;}
            var rigid=new List<int>();
            for(int i=0;i<isJoint.Length;i++)if(isJoint[i])rigid.Add(i);
            a.extra=rigid.ToArray();
            int clips=br.ReadInt32();
            for(int i=0;i<clips;i++){
                string mode=ReadName(br);
                Track tr=new Track{seconds=br.ReadSingle(),frames=br.ReadInt32(),offset=br.ReadInt32(),shapes=br.ReadInt32()};
                tr.keys=new Key[a.driven.Length*tr.frames];
                for(int j=0;j<tr.keys.Length;j++)tr.keys[j]=new Key(br);
                a.tracks.Add(mode,tr);
            }
            a.morphCount=br.ReadInt32();
            int frameCount=br.ReadInt32();
            int words=checked(frameCount*a.morphCount*3);
            if(words>0){
                var data=a.data=new ComputeBuffer(words,4,ComputeBufferType.Structured);
                data.name="Atelier shape keys • "+name;
                uint[] packed=new uint[staging.Length/4];
                for(int i=0;i<words;i+=packed.Length){
                    int n=Min(packed.Length,words-i);
                    CopyBytes(br,staging,n*4);Buffer.BlockCopy(staging,0,packed,0,n*4);
                    data.SetData(packed,0,i,n);
                }
            }
            if(br.ReadInt32()!=0x454e4421||file.Position!=file.Length)throw new InvalidDataException("Truncated rig "+name);
        }
        Debug.Log($"RIG {name} tris={a.triangles} draws={a.batches.Length} nodes={a.rest.Length} morph={a.morphCount} load={(Time.realtimeSinceStartup-start)*1000:F1}ms");
        return a;
    }
    public static void Preload(string name){
        if(!cache.ContainsKey(name))cache.Add(name,ReadAsset(name));
    }
    public AtelierRig(string name,Transform parent){
        id=name;
        if(!cache.TryGetValue(name,out var src)){src=ReadAsset(name);cache.Add(name,src);}
        asset=src;triangles=asset.triangles;
        root=R.Node("Риг • "+name,parent,default,Quaternion.identity,P.Actor);
        nodes=new Transform[asset.rest.Length];
        for(int i=0;i<nodes.Length;i++){
            int parentId=asset.parents[i];
            string label=asset.names[i];
            Transform t=nodes[i]=R.Node(label,parentId<0?root:nodes[parentId],default,Quaternion.identity,P.Actor);
            asset.rest[i].Set(t);
            if(!first.ContainsKey(label))first.Add(label,t);
        }
        if(asset.data!=null){
            deform=P.Keep(new Material(asset.basis));deform.name=asset.basis.name+" • motion";
            deform.EnableKeyword("ATELIER_MOTION");deform.SetBuffer(PoseBank,asset.data);
            deform.SetInteger(PoseA,0);deform.SetInteger(PoseB,0);deform.SetFloat(PoseT,0);
        }
        meshes=new MeshFilter[asset.batches.Length];renderers=new MeshRenderer[meshes.Length];
        for(int i=0;i<meshes.Length;i++){
            var chunk=asset.batches[i];
            var host=R.Node(chunk.mesh.name,nodes[chunk.anchor],default,Quaternion.identity,P.Actor);
            var mr=R.Show(host,chunk.mesh,chunk.morph?deform:asset.basis);
            meshes[i]=host.GetComponent<MeshFilter>();renderers[i]=mr;
            ActorFlow.Register(mr,host);
        }
        if(id!="knight"&&id!="sword"&&id!="gun")WoundLedger.Prepare(this);
    }
    public Transform Find(string exactName,int occurrence=0){
        if(occurrence==0)return first.TryGetValue(exactName,out var r)?r:null;
        for(int i=0;i<nodes.Length;i++)if(asset.names[i]==exactName&&occurrence--==0)return nodes[i];
        return null;
    }
    public float Duration(string mode)=>asset.tracks.TryGetValue(mode,out var t)?t.seconds:0;
    public void Sample(string mode,float seconds){
        bool exists=asset.tracks.TryGetValue(mode,out var tr);
        float at=exists?Clamp01(seconds/Max(.0001f,tr.seconds)):0;
        if(deform!=null){
            int offset=exists?tr.offset:0,steps=exists?Max(0,tr.shapes-1):0;
            float m=at*steps;int main=(int)m;
            deform.SetInteger(PoseA,(offset+main)*asset.morphCount*3);
            deform.SetInteger(PoseB,(offset+Min(steps,main+1))*asset.morphCount*3);
            deform.SetFloat(PoseT,m-main);
        }
        var rest=asset.rest;
        foreach(int j in asset.extra)rest[j].Set(nodes[j]);
        var ids=asset.driven;
        if(!exists){foreach(int j in ids)rest[j].Set(nodes[j]);return;}
        float k=at*(tr.frames-1);int f=(int)k;
        float phase=k-f;
        int a=f*ids.Length,b=Min(f+1,tr.frames-1)*ids.Length;
        var keys=tr.keys;
        for(int i=0;i<ids.Length;i++){
            ref Key left=ref keys[a+i];ref Key right=ref keys[b+i];
            Transform n=nodes[ids[i]];
            n.SetLocalPositionAndRotation(Vector3.LerpUnclamped(left.p,right.p,phase),Quaternion.LerpUnclamped(left.r,right.r,phase));
            n.localScale=Vector3.LerpUnclamped(left.s,right.s,phase);
        }
    }
    public static void Release(){
        foreach(Asset d in cache.Values)if(d.data!=null){d.data.Release();d.data=null;}
        ActorFlow.Release();cache.Clear();
    }
}



