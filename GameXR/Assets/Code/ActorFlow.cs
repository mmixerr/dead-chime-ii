using UnityEngine;
using System.Collections.Generic;

// One ID per rigid group in the unused HDR alpha channel. Reconstruct the
// previous point using the exact object transform rather than another draw of
// the whole model. Wing/cape morphs inherit the motion of the parent joint.
internal static class ActorFlow
{
    const int Limit=1536;
    static readonly int Slot=Shader.PropertyToID("_FlowSlot");
    static readonly int TransformBuffer=Shader.PropertyToID("_FlowMatrices");
    static readonly int Count=Shader.PropertyToID("_FlowCount");
    static readonly List<MeshRenderer> parts=new List<MeshRenderer>(768);
    static readonly List<Transform> joints=new List<Transform>(768);
    static readonly Matrix4x4[] last=new Matrix4x4[Limit];
    static readonly Vector4[] rows=new Vector4[Limit*3];
    static readonly bool[] tracked=new bool[Limit];
    static ComputeBuffer bank;
    static MaterialPropertyBlock block;
    internal static void Register(MeshRenderer mesh,Transform joint){
        if(parts.Count>=Limit)return;
        if(block==null)block=new MaterialPropertyBlock();
        mesh.GetPropertyBlock(block);
        block.SetFloat(Slot,-(parts.Count+1));
        mesh.SetPropertyBlock(block);
        tracked[parts.Count]=false;
        parts.Add(mesh);joints.Add(joint);
    }
    internal static void Bind(Material material,bool reuse){
        if(bank==null)bank=new ComputeBuffer(Limit*3,16,ComputeBufferType.Structured);
        for(int i=0;i<parts.Count;i++){
            var mesh=parts[i];var node=joints[i];
            if(!mesh||!mesh.enabled||!node||!node.gameObject.activeInHierarchy){
                tracked[i]=false;continue;
            }
            var now=node.localToWorldMatrix;
            Matrix4x4 old=reuse&&tracked[i]?last[i]*node.worldToLocalMatrix:Matrix4x4.identity;
            rows[i*3]=old.GetRow(0);rows[i*3+1]=old.GetRow(1);rows[i*3+2]=old.GetRow(2);
            tracked[i]=true;last[i]=now;
        }
        if(parts.Count>0)bank.SetData(rows,0,0,parts.Count*3);
        material.SetBuffer(TransformBuffer,bank);
        material.SetInt(Count,parts.Count);
    }
    internal static void Release(){
        if(bank!=null)bank.Release();
        bank=null;parts.Clear();joints.Clear();
    }
}
