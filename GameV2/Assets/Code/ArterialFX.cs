using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One world-space mesh for all cuts, on the same inspection layer as the spray.
    // The three joined lobes pinch off in sequence. No persistent emitter follows
    // a severed joint after the two pieces of the body have separated.
    const int ArteryLimit=24,ArteryLobes=3,ArterySides=8,ArterySteps=8;
    const int ArteryVertices=(ArterySteps+1)*ArterySides;
    const int ArteryIndices=ArterySteps*ArterySides*6;
    [StructLayout(LayoutKind.Sequential)]
    struct ArteryVertex
    {
        public Vector3 pos,normal;
        public Color32 pigment;
    }
    struct Artery
    {
        public Vector3 origin,launch,veer,side,front;
        public float age,span,pinch,radius;
        public int breed,part;
        public Color32 tint;
    }
    Artery[] arteries;
    FXBatch<ArteryVertex> arteryMesh;
    Vector2[] arteryRing;
    int arteryCount;

    void PrepareArteries(){
        arteries=new Artery[ArteryLimit];
        arteryRing=new Vector2[ArterySides];
        for(int k=0;k<ArterySides;k++){
            float angle=k*(Tau/ArterySides);
            arteryRing[k]=new Vector2(Cos(angle),Sin(angle));
        }
        const int pieces=ArteryLimit*ArteryLobes;
        var ix=new ushort[pieces*ArteryIndices];
        int n=0;
        for(int i=0;i<pieces;i++)
            for(int j=0;j<ArterySteps;j++)
                for(int k=0;k<ArterySides;k++){
                    int start=i*ArteryVertices+j*ArterySides;
                    int a=start+k,b=start+(k+1)%ArterySides;
                    ix[n++]=(ushort)a;ix[n++]=(ushort)b;ix[n++]=(ushort)(b+ArterySides);
                    ix[n++]=(ushort)(b+ArterySides);ix[n++]=(ushort)(a+ArterySides);ix[n++]=(ushort)a;
                }
        arteryMesh=new FXBatch<ArteryVertex>("Кровь · дуги рассечения",P.Effects,pieces*ArteryVertices,
            ix,P.Make("Arterial"),
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4));
    }

    void BleedCut(Vector3 p,Vector3 direction,Vector3 outward,float strength,int breed){
        if(strength<=0)return;
        if(arteries==null)PrepareArteries();
        float force=Clamp(strength,.44f,1.6f);
        var normal=FxUnit(outward,U);
        var travel=FxUnit(direction,normal);
        // Keep the stroke's tangential momentum even on the opposite cut face.
        var tangent=Vector3.ProjectOnPlane(travel,normal);
        var across=FxUnit(Vector3.Cross(normal,travel),
            FxUnit(Vector3.Cross(normal,Abs(normal.y)>.85f?F:U),Rt));
        var origin=p+normal*.037f;
        origin.y=Max(.036f,origin.y);
        int count=force>1.3f?3:force>.85f?2:1;
        for(int i=0;i<count;i++){
            float s=i==0?1:i==1?.72f:.54f;
            float fan=i==0?FxRand(-.11f,.11f):i==1?.46f:-.49f;
            float pressure=FxRand(.93f,1.07f)*Sqrt(force);
            var axis=FxUnit(tangent*.91f+normal*(.74f+.22f*i)+across*fan,normal);
            var velocity=axis*((2.77f+1.53f*s)*pressure)+Y((i==1?1.69f:.91f)*pressure);
            var root=origin+across*(fan*.048f);
            root.y=Max(.031f,root.y);
            // At saturation the additional cut still gets physical droplets.
            if(arteryCount==arteries.Length){
                Bead(root,velocity,.018f,breed,false,true);
                continue;
            }
            var lateral=FxUnit(Vector3.ProjectOnPlane(across,velocity),Rt);
            arteries[arteryCount++]=new Artery{
                origin=root,front=root,launch=velocity,breed=breed,
                veer=velocity*(-FxRand(.24f,.37f))+lateral*FxRand(-.87f,.87f)-Y(.45f),
                side=lateral,radius=.0204f*pressure*s,
                span=FxRand(.104f,.137f)*(.57f+.43f*s),
                pinch=FxRand(.156f,.196f)*(.79f+.21f*s),
                age=-i*.014f,tint=C(FluidTint(breed,false))
            };
            // Several small fast beads fly ahead, never a camera-facing haze.
            for(int k=0;k<(i==0?6:3);k++){
                var v=velocity*FxRand(.74f,1.31f)+FxScatter()*1.23f+across*FxRand(-.81f,.81f);
                Bead(root,v,FxRand(.005f,.014f)*pressure,breed,false,k==0);
            }
        }
    }

    // u is emission time as a fraction of the finite pressure pulse.
    // Each material coordinate follows a separate parabola, including after
    // detachment. The derivative gives a stable moving frame without camera axes.
    static Vector3 ArteryPoint(in Artery a,float age,float u,out Vector3 velocity){
        float t=Max(0,age-u*a.span);
        var v=a.launch+a.veer*u;
        velocity=v-Y(9.81f*t);
        return a.origin+(v-Y(4.905f*t))*t;
    }
    void ShedArtery(in Artery a,int lobe,float age){
        float u=(lobe+.5f)/ArteryLobes;
        var p=ArteryPoint(in a,age,u,out var v);
        if(p.y<.012f)p.y=.012f;
        float size=a.radius*(1.3f-.36f*u);
        Bead(p,v,size,a.breed,false,true);
        for(int j=0;j<2;j++){
            float edge=u+(j==0?.104f:-.104f);
            var q=ArteryPoint(in a,age,edge,out var w);
            Bead(q,w+FxScatter()*.64f,size*FxRand(.37f,.64f),a.breed,false,false);
        }
    }

    // A continuous surface first, then three round-ended strands. Neighbouring
    // rings share the exact same centre and radius until the neck collapses.
    void DrawArteryLobe(in Artery a,int lobe,float emitted,int first){
        float start=lobe/(float)ArteryLobes,end=Min(emitted,(lobe+1f)/ArteryLobes);
        float age=a.age;
        float separate=S(a.pinch-.049f,a.pinch,age);
        float shrink=S(a.pinch+.008f+lobe*.026f,a.pinch+.048f+lobe*.026f,age);
        // Close both ends before pulling the neighbouring surfaces apart.
        float pinch=S(0,.70f,separate);
        float contraction=.075f*S(.70f,1,separate)+.334f*shrink;
        float lo=Lerp(start,end,contraction),hi=Lerp(end,start,contraction);
        float size=a.radius*S(0,.026f,age)*(1-.18f*shrink);
        for(int j=0;j<=ArterySteps;j++){
            float f=j/(float)ArterySteps,u=Lerp(lo,hi,f);
            var centre=ArteryPoint(in a,age,u,out var velocity);
            var along=FxUnit(a.veer*Max(0,age-u*a.span)-velocity*a.span,-U);
            var side=FxUnit(Vector3.ProjectOnPlane(a.side,along),Rt);
            var top=Vector3.Cross(along,side);
            float bulb=Sqrt(4*f*(1-f));
            float cap=Min(S(0,.077f,u),S(0,.084f,emitted-u));
            float neck=.48f*(1-pinch);
            float width=size*(1.22f-.43f*u)*Lerp(neck,1,bulb)*Sqrt(cap);
            // Tilt the normals over the bulb ends to keep an axial wet glint.
            float tilt=(2*f-1)*(1-bulb)*Max(pinch,1-cap);
            for(int k=0;k<ArterySides;k++){
                var radial=side*arteryRing[k].x+top*arteryRing[k].y;
                var norm=radial*(1-Abs(tilt)*.92f)+along*tilt;
                arteryMesh.vertices[first++]=new ArteryVertex{
                    pos=centre+radial*width,normal=norm,pigment=a.tint
                };
            }
        }
    }

    bool ArteryContact(ref Artery a,float emitted,float previous){
        var head=ArteryPoint(in a,a.age,a.part/(float)ArteryLobes,out var v);
        bool floor=head.y<=.012f;
        var hit=head;
        var normal=U;
        if(floor){
            hit=VL(a.front,head,Clamp01((a.front.y-.012f)/Max(.000001f,a.front.y-head.y)));
            hit.y=.012f;
        }
        // Only the leading surface needs a sweep. After impact the rest breaks
        // into Beads and uses the existing floor, wall and water contact code.
        bool wall=false;
        if((Abs(hit.x)>5.2f||Abs(hit.z)>15.6f||Abs(a.origin.x)>5.2f||Abs(a.origin.z)>15.6f)&&
           Physics.Linecast(a.front,hit,out var touch,StageMask,QueryTriggerInteraction.Ignore)){
            wall=true;hit=touch.point;normal=touch.normal;
        }
        a.front=head;
        if(!floor&&!wall)return false;
        if(!wall)hit=XZ(hit);
        Stain(hit,normal,v,a.tint,Max(.052f,a.radius*7.9f));
        var drift=Vector3.ProjectOnPlane(v,normal)*.26f;
        for(int i=0;i<3;i++)
            Bead(hit+normal*.019f,drift+normal*FxRand(.43f,1.31f)+FxScatter()*.41f,
                a.radius*FxRand(.42f,.81f),a.breed,false,i==0);
        for(int j=a.part+1;j<ArteryLobes;j++)
            if(emitted>(j+.5f)/ArteryLobes)ShedArtery(in a,j,previous);
        return true;
    }

    void ArterialTick(float dt){
        if(arteryCount==0||dt<=0)return;
        int drawn=0,live=0;
        for(int i=0;i<arteryCount;i++){
            var a=arteries[i];
            float previous=a.age;
            a.age+=dt;
            if(a.age>0){
                float emitted=Min(1,a.age/a.span);
                if(ArteryContact(ref a,emitted,previous))continue;
                while(a.part<ArteryLobes&&a.age>=a.pinch+.048f+a.part*.026f){
                    // MatterTick advances the hand-off by dt immediately after us.
                    ShedArtery(in a,a.part,previous);
                    a.part++;
                    a.front=ArteryPoint(in a,a.age,a.part/(float)ArteryLobes,out _);
                }
                if(a.part==ArteryLobes)continue;
                for(int j=a.part;j<ArteryLobes&&emitted>j/(float)ArteryLobes;j++)
                    DrawArteryLobe(in a,j,emitted,drawn++*ArteryVertices);
            }
            arteries[live++]=a;
        }
        arteryCount=live;
        arteryMesh.Upload(drawn*ArteryVertices,drawn*ArteryIndices);
    }
}

