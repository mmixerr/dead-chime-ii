using System;
using System.Collections.Generic;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

// A synchronous -audit Wounds probe. All renderer property blocks and any
// pre-existing wound histories are restored before the next rendered frame.
public static partial class WoundLedger
{
    internal sealed class ReviewScope : IDisposable
    {
        readonly Body original;
        readonly MaterialPropertyBlock[] saved;
        readonly MaterialPropertyBlock read=new MaterialPropertyBlock();
        readonly Dictionary<(int,float),Projection> history=new Dictionary<(int,float),Projection>();
        readonly HashSet<float> unique=new HashSet<float>();
        public readonly AtelierRig Rig;
        public int Projections=>history.Count;
        // Audits start with fresh storage. Count resident payload independent
        // of a platform-specific GC counter (some Mono players return zero).
        static readonly int stampSize=System.Runtime.InteropServices.Marshal.SizeOf(typeof(Stamp));
        public long StampBytes {get;private set;}
        public long MapBytes {get;private set;}

        // A growing tree may move a leaf or change its escape link, but the
        // wound's original shape, anchor and time must remain bit-identical.
        struct Projection {
            public Vector4 anchor,tangent,bitangent,axis,offset,flow;
            public bool Same(in Projection other) =>
                anchor.Equals(other.anchor) && tangent.Equals(other.tangent) &&
                bitangent.Equals(other.bitangent) && axis.Equals(other.axis) &&
                offset.Equals(other.offset) && flow.Equals(other.flow);
        }

        public ReviewScope(AtelierRig rig) {
            Rig=rig;
            actors.TryGetValue(rig,out original);
            saved=new MaterialPropertyBlock[rig.renderers.Length];
            for(int i=0;i<saved.Length;i++){
                var r=rig.renderers[i];
                if(!r.HasPropertyBlock())continue;
                saved[i]=new MaterialPropertyBlock();
                r.GetPropertyBlock(saved[i]);
            }
            if(block==null)block=new MaterialPropertyBlock();
            actors[rig]=new Body(rig,true);
            try {
                for(int i=0;i<saved.Length;i++) {
                    if(saved[i]==null || saved[i].GetFloat(Nodes)<.5f)continue;
                    var r=rig.renderers[i];
                    r.GetPropertyBlock(read);
                    read.SetFloat(Nodes,0);
                    r.SetPropertyBlock(read);
                }
            }catch{Dispose();throw;}
        }

        public void Dispose() {
            try {Clear(Rig);}
            finally {
                if(original!=null)actors[Rig]=original;
                for(int i=0;i<saved.Length;i++){
                    var r=Rig.renderers[i];
                    if(r)r.SetPropertyBlock(saved[i]);
                }
            }
        }

        public void Check(int expectedCalls,int expectedMarks,bool cleared=false) {
            if(Contacts(Rig)!=expectedCalls || Count(Rig)!=expectedMarks)
                throw new InvalidOperationException($"{Rig.id} counters expected={expectedCalls}/{expectedMarks} actual={Contacts(Rig)}/{Count(Rig)}");
            unique.Clear();
            StampBytes=MapBytes=0;
            int found=0;
            for(int i=0;i<Rig.renderers.Length;i++){
                var renderer=Rig.renderers[i];
                renderer.GetPropertyBlock(read);
                int nodes=Mathf.RoundToInt(read.GetFloat(Nodes));
                if(nodes==0)continue;
                var tex=read.GetTexture(Data) as Texture2D;
                if(cleared || !tex || !tex.isReadable || tex.format!=TextureFormat.RGBAFloat ||
                   nodes<1 || nodes*8>tex.width*tex.height || (nodes&1)==0)
                    throw new InvalidOperationException($"{Rig.id} invalid map renderer={i} nodes={nodes}");
                // Read the CPU pixels of the texture actually bound to the renderer.
                // Never stall for a GPU readback.
                var pixels=tex.GetPixelData<Vector4>(0);
                MapBytes+=pixels.Length*16L;
                int leaves=0;
                for(int j=0;j<nodes;j++){
                    int k=8*j;
                    int stop=(int)pixels[k].w;
                    if(stop<=j || stop>nodes || (j==0 && stop!=nodes))
                        throw new InvalidOperationException($"{Rig.id} invalid BVH escape renderer={i} node={j}");
                    if(pixels[k+1].w<.5f)continue;
                    var mark=new Projection{
                        anchor=pixels[k+2],tangent=pixels[k+3],bitangent=pixels[k+4],
                        axis=pixels[k+5],offset=pixels[k+6],flow=pixels[k+7]
                    };
                    var key=(i,mark.anchor.w);
                    if(history.TryGetValue(key,out var old)){
                        if(!old.Same(mark))throw new InvalidOperationException($"{Rig.id} old projector changed renderer={i} node={j}");
                    }else history.Add(key,mark);
                    unique.Add(mark.anchor.w);
                    leaves++;found++;
                }
                if(2*leaves-1!=nodes)throw new InvalidOperationException($"{Rig.id} truncated tree renderer={i}");
                StampBytes+=((leaves+15)&~15)*(long)stampSize;
            }
            if(unique.Count!=expectedMarks || (!cleared && found!=history.Count))
                throw new InvalidOperationException($"{Rig.id} lost marks seen={unique.Count}/{expectedMarks} projections={found}/{history.Count}");
        }
    }
}

public sealed partial class Chime
{
    // Use real damage zones, including the inactive pool's authored transforms.
    // No spawn, health change, AI step, clock advance or synthetic FX.
    public void VerifyWounds() {
        var wall=Stopwatch.StartNew();
        long baseline=GC.GetAllocatedBytesForCurrentThread();
        var audits=new WoundLedger.ReviewScope[4];
        var calls=new int[4];
        var marks=new int[4];
        bool gcCounter=false;
        long stampBytes=0,mapBytes=0;
        long paint=0,peak=0,cold=0;
        long allocated=0,peakAllocated=0;
        int allocatingCalls=0;
        int contacts=0,total=0;
        bool isolated=false,restored=false;
        double Ms(long ticks)=>ticks*(1000.0/Stopwatch.Frequency);
        string phase="setup";
        try {
            if(beast==null || beast.rig==null || walkers.Count<3)
                throw new InvalidOperationException("Run the wound audit after BeginPlay");
            var actors=new AtelierRig[4]{beast.rig,null,null,null};
            var mobs=new Walker[4];
            foreach(var w in walkers){
                int slot=w.rig.id=="monk"?1:w.rig.id=="cantor"?2:w.rig.id=="guard"?3:0;
                if(slot==0 || actors[slot]!=null)continue;
                actors[slot]=w.rig;mobs[slot]=w;
            }
            var beforeCalls=new int[4];var beforeMarks=new int[4];
            var beforeGeneration=new int[4];
            var attacks=new[]{Damage.Swing,Damage.Pellets,Damage.Return,Damage.Heavy,Damage.Pellets,Damage.Return};
            var targets=new[]{Part.Torso,Part.Torso,Part.Torso,Part.Mask,Part.Arm,Part.Claw,
                              Part.Bell,Part.Mask,Part.Bell,Part.Arm,Part.Wing,Part.Leg};
            var human=new[]{Part.Torso,Part.Head,Part.Torso,Part.Arm,Part.Torso,Part.Leg};
            try {
                for(int a=0;a<4;a++){
                    if(actors[a]==null)throw new InvalidOperationException("Missing actor slot "+a);
                    beforeCalls[a]=WoundLedger.Contacts(actors[a]);beforeMarks[a]=WoundLedger.Count(actors[a]);
                    beforeGeneration[a]=WoundLedger.Generation(actors[a]);
                    audits[a]=new WoundLedger.ReviewScope(actors[a]);
                }
                // ReviewScope always registers fresh class instances in the
                // global dictionary, so these allocations cannot be elided.
                gcCounter=GC.GetAllocatedBytesForCurrentThread()>baseline;
                for(int a=0;a<4;a++){
                    var rig=actors[a];
                    var parts=a==0?targets:human;
                    long elapsed=0,first=0,longest=0;
                    long rigBytes=0;
                    string slowest="";
                    int life=WoundLedger.Generation(rig);
                    int pellets=0,minimum=11;
                    for(int i=0;i<parts.Length;i++){
                        Part want=parts[i];
                        if(want==Part.Wing && rig.id=="lich")want=Part.Leg;
                        Damage cause=attacks[i%attacks.Length];
                        phase=$"{rig.id}/{i}/{cause}/{want}";
                        Zone z=null;
                        foreach(var candidate in zones){
                            if(candidate.mob!=mobs[a] || candidate.part!=want || !candidate.parent)continue;
                            z=candidate;
                            if(i<6 || candidate.sign>=0)break;
                        }
                        if(z==null)throw new InvalidOperationException("Missing zone "+phase);
                        Vector3 oldPoint=z.point;
                        long dt;
                        try {
                            z.Refresh();
                            Vector3 ray=(z.point-(Me+Vector3.up*1.35f)).normalized;
                            if(ray.sqrMagnitude<.5f)ray=-rig.root.forward;
                            if(cause==Damage.Return)ray=-ray;
                            Vector3 contact=z.point-ray*z.radius;
                            Vector3 travel=ray;
                            if(cause==Damage.Swing || cause==Damage.Heavy) {
                                Vector3 sweep=Vector3.Cross(Vector3.up,ray);
                                travel=(sweep+Vector3.up*(cause==Damage.Heavy?-.72f:.29f)).normalized;
                            }
                            float power=cause==Damage.Heavy?1.27f:cause==Damage.Pellets?.77f:.91f;
                            long startBytes=GC.GetAllocatedBytesForCurrentThread();
                            long start=Stopwatch.GetTimestamp();
                            WoundLedger.Paint(rig,z,contact,travel,power,cause);
                            dt=Stopwatch.GetTimestamp()-start;
                            long bytes=GC.GetAllocatedBytesForCurrentThread()-startBytes;
                            allocated+=bytes;rigBytes+=bytes;
                            peakAllocated=Math.Max(peakAllocated,bytes);
                            if(bytes>0)allocatingCalls++;
                        }finally{z.point=oldPoint;}
                        if(contacts==0)cold=dt;
                        if(i==0)first=dt;
                        paint+=dt;elapsed+=dt;peak=Math.Max(peak,dt);
                        if(dt>longest){slowest=phase;longest=dt;}
                        calls[a]++;contacts++;
                        if(!WoundLedger.Latest(rig,out var anchor,out var contactPoint,out var normal,out int generation)
                           || generation==0 || generation!=life || Mathf.Abs(normal.sqrMagnitude-1f)>.001f ||
                           float.IsNaN(contactPoint.sqrMagnitude) || float.IsInfinity(contactPoint.sqrMagnitude))
                            throw new InvalidOperationException("Invalid inspection anchor "+phase);
                        bool owner=false;
                        foreach(var mesh in rig.meshes)if(mesh.transform==anchor){owner=true;break;}
                        if(!owner)throw new InvalidOperationException("Wrong inspection mesh "+phase);
                        if(!WoundLedger.Locate(rig,calls[a]-1,out var recovered,out var facing) ||
                           (recovered-contactPoint).sqrMagnitude>.000004f || Vector3.Dot(normal,facing)<.999f)
                            throw new InvalidOperationException("Triangle attachment did not reproduce contact "+phase);
                        int added=WoundLedger.Count(rig)-marks[a];
                        if(cause==Damage.Pellets) {
                            if(added<2 || added>11)throw new InvalidOperationException("Invalid pellet count "+added);
                            minimum=Math.Min(minimum,added);pellets+=added;
                        }else if(added!=1)throw new InvalidOperationException("Invalid blade count "+added);
                        marks[a]+=added;total+=added;
                        audits[a].Check(calls[a],marks[a]);
                    }
                    stampBytes+=audits[a].StampBytes;
                    mapBytes+=audits[a].MapBytes;
                    Debug.Log(FormattableString.Invariant($"AUDIT WOUNDS rig={rig.id} contacts={calls[a]} marks={marks[a]} pellets={pellets} minSalvo={minimum} projections={audits[a].Projections} generation={life} paintMs={Ms(elapsed):F3} firstMs={Ms(first):F3} maxMs={Ms(longest):F3} slowest={slowest} paintBytes={(gcCounter?rigBytes:-1)} stampBytes={audits[a].StampBytes} mapBytes={audits[a].MapBytes}"));
                }
                phase="isolation";
                WoundLedger.Clear(actors[2]);
                if(WoundLedger.Generation(actors[2])!=0 || WoundLedger.Latest(actors[2],out _,out _,out _,out _) ||
                   WoundLedger.Locate(actors[2],0,out _,out _))
                    throw new InvalidOperationException("Stale inspection anchor after Clear");
                for(int a=0;a<4;a++)audits[a].Check(a==2?0:calls[a],a==2?0:marks[a],a==2);
                isolated=true;
            }finally{
                for(int a=3;a>=0;a--)audits[a]?.Dispose();
            }
            phase="restore";
            for(int a=0;a<4;a++){
                if(WoundLedger.Count(actors[a])!=beforeMarks[a] || WoundLedger.Contacts(actors[a])!=beforeCalls[a] ||
                   WoundLedger.Generation(actors[a])!=beforeGeneration[a])
                    throw new InvalidOperationException("Original ledger not restored for "+actors[a].id);
            }
            restored=true;
        }catch(Exception e){
            Debug.Log($"AUDIT WOUNDS ok=False level={Chapter.Level} phase={phase} contacts={contacts} marks={total} reason={e.Message}");
            throw;
        }
        Debug.Log(FormattableString.Invariant($"AUDIT WOUNDS ok=True level={Chapter.Level} rigs=4 contacts={contacts} marks={total} lost=0 cleared=cantor isolated={isolated} restored={restored} paintMs={Ms(paint):F3} meanMs={Ms(paint)/contacts:F3} warmMeanMs={Ms(paint-cold)/(contacts-1):F3} maxMs={Ms(peak):F3} wallMs={wall.Elapsed.TotalMilliseconds:F3} gcCounter={gcCounter} paintBytes={(gcCounter?allocated:-1)} peakBytes={(gcCounter?peakAllocated:-1)} allocatingCalls={(gcCounter?allocatingCalls:-1)} stampBytes={stampBytes} mapBytes={mapBytes}"));
    }
}
