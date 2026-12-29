using System.Runtime.InteropServices;
using UnityEngine.Rendering;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    const int IceLight=0x5edaff,NestLight=0xff4c20,BellLight=0xff8a25;
    const float SweepCos=.372f;
    const float SealY=.065f;
    SpellSolids spellMesh;

    static ushort[] SpellIndices(int capacity){
        var indices=new ushort[capacity*6];
        for(int i=0,v=0;i<indices.Length;i+=6,v+=4){
            indices[i]=indices[i+5]=(ushort)v;indices[i+1]=(ushort)(v+1);
            indices[i+2]=indices[i+3]=(ushort)(v+2);indices[i+4]=(ushort)(v+3);
        }
        return indices;
    }

    // Player fire, Judgement and sword flight can all interrupt the enemy
    // after BossMove in the same tick. Keep cancellable signs in one small
    // independent batch above the ground marks, below particle trails.
    sealed class SpellSigns
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 pos;
            public Color32 color;
            public Vector2 uv;
            public Vector4 attr;
        }
        const int Capacity=192;
        readonly FXBatch<Vertex> batch;
        int count;
        public bool visible {get;private set;}
        public SpellSigns(){
            var material=P.Make("Matter");
            material.renderQueue=3015;
            batch=new FXBatch<Vertex>("Знаки заклинаний",P.HiddenMirror,Capacity*4,SpellIndices(Capacity),material,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
        }
        public void Rect(Vector3 p,Vector3 x,Vector3 y,int kind,int tint,float alpha,float gain,float age=0,float seed=0){
            if(alpha<.003f||count>=batch.vertices.Length)return;
            var v=new Vertex{pos=p-x-y,color=C(tint,RoundToInt(Clamp01(alpha)*255)),
                uv=new Vector2(-1,-1),attr=new Vector4(kind,gain,age,seed)};
            var buf=batch.vertices;
            buf[count++]=v;v.pos=p+x-y;v.uv.x=1;buf[count++]=v;
            v.pos=p+x+y;v.uv.y=1;buf[count++]=v;
            v.pos=p-x+y;v.uv.x=-1;buf[count++]=v;
        }
        public void Clear(){count=0;if(visible){batch.Upload(0,0);visible=false;}}
        public void Submit(){
            if(count==0){Clear();return;}
            batch.Upload(count,count/4*6);
            visible=true;count=0;
        }
    }
    SpellSigns signs;
    bool HasBossVisuals=>(signs!=null&&signs.visible)||(spellMesh!=null&&spellMesh.visible);
    void HideBossSpells(){signs?.Clear();spellMesh?.Clear();}

    // One retained opaque mesh for all moving, faceted solids.
    sealed class SpellSolids
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 pos,normal;
            public Color32 color;
            public Vector2 uv;
        }
        // Worst case 44 x 16 link faces + 9 x 18 boot shards + 12 x 18
        // field crystals + 8 x 18 orbit faces + 96 globe faces = 1322 quads including triangle pads.
        const int Capacity=1536;
        readonly FXBatch<Vertex> batch;
        int count;
        public SpellSolids(bool ice){
            var material=ice?P.Paint("",1,.83f,.22f,.33f,0,0,.48f,0,0,.72f):
                P.Paint("bone",1.3f,1.14f,.38f,.16f,.45f,.71f,.24f,0,0,.18f);
            batch=new FXBatch<Vertex>(ice?"Вечная зима":"Шипы гнезда",P.Effects,Capacity*4,SpellIndices(Capacity),material,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
        }
        public bool visible {get;private set;}
        public void Clear(){count=0;if(visible){batch.Upload(0,0);visible=false;}}
        public void Submit(){
            if(count==0){Clear();return;}
            batch.Upload(count,count/4*6);
            visible=true;count=0;
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int baseTint,int topTint,bool tri=false){
            var n=Vector3.Cross(b-a,c-a);
            float length=n.sqrMagnitude;
            if(length<1e-14f||count>=batch.vertices.Length)return;
            var v=new Vertex{pos=a,normal=n/Sqrt(length),uv=Vector2.zero,color=C(baseTint)};
            var buf=batch.vertices;
            buf[count++]=v;v.pos=b;v.uv.x=1;buf[count++]=v;
            v.pos=c;v.uv.y=1;v.color=C(topTint);buf[count++]=v;
            if(!tri){v.pos=d;v.uv.x=0;}
            buf[count++]=v;
        }

        // Oblique cleavage planes, a shallow bevel and a bright fracture line.
        public void Crystal(Vector3 heel,Vector3 tip,float width,float phase){
            var length=tip-heel;
            if(width<.004f||length.sqrMagnitude<.0004f)return;
            var basis=Quaternion.FromToRotation(U,length.normalized);
            Vector3 foot=heel+length*.22f;
            Vector3 cap=heel+length*.69f;
            for(int i=0;i<6;i++){
                float a=phase+i*Tau/6,b=a+Tau/6;
                Vector3 x=basis*Rad(a,width),y=basis*Rad(b,width);
                var p0=foot+x*.79f;var p1=foot+y*.79f;
                var q0=cap+x+length*(.077f*Sin(a*2));
                var q1=cap+y+length*(.077f*Sin(b*2));
                int mid=i%2==0?0x489fd2:0x296393;
                Face(p1,p0,heel,O,0x296799,0xaddfff,true);
                Face(p0,p1,q1,q0,0x173966,mid);
                Face(q0,q1,tip,O,i%3==1?0x83dcff:mid,0xeaffff,true);
            }
        }
        // A rotating cut-glass sphere. Three visible bands change from the
        // dark lower hemisphere through the luminous equator to the frost cap.
        public void Globe(Vector3 p,float radius,float phase){
            if(radius<.008f)return;
            for(int j=0;j<8;j++){
                float h0=(j-4)*PI/8,h1=(j-3)*PI/8;
                var bottom=p+Y(Sin(h0)*radius);
                var top=p+Y(Sin(h1)*radius);
                float r0=Cos(h0)*radius,r1=Cos(h1)*radius;
                for(int i=0;i<12;i++){
                    var a=Rad(phase+i*PI/6);var b=Rad(phase+(i+1)*PI/6);
                    int tint=(i+j)%3==0?0x3f98c1:0x245683;
                    int bright=(i+j)%3==0?0xc0f9ff:0x69caff;
                    if(j==0)Face(top+b*r1,top+a*r1,bottom,O,tint,0x2975b6,true);
                    else if(j==7)Face(bottom+a*r0,bottom+b*r0,top,O,bright,0xedffff,true);
                    else Face(bottom+a*r0,bottom+b*r0,top+b*r1,top+a*r1,j==4?bright:tint,j==3||j>4?bright:0x346d92);
                }
            }
        }

        // Curved insect spine: dark shell, blood-red seam and a bone point.
        public void Thorn(Vector3 heel,Vector3 bend,float height,float radius,float phase){
            if(height<.025f)return;
            var joint=heel+Y(height*.49f)+bend*.17f;
            var neck=heel+Y(height*.81f)+bend*.52f;
            var tip=heel+Y(height)+bend;
            for(int i=0;i<5;i++){
                var a=Rad(phase+i*Tau/5,radius);
                var b=Rad(phase+(i+1)*Tau/5,radius);
                int coat=i==0?0xab331e:i%2==0?0x724239:0x422532;
                Face(heel+a,heel+b,joint+b*.72f,joint+a*.72f,0x200f19,coat);
                Face(joint+a*.72f,joint+b*.72f,neck+b*.32f,neck+a*.32f,coat,0xd19361);
                Face(neck+a*.32f,neck+b*.32f,tip,O,0xcf905e,0xffedc4,true);
            }
        }
        // Oval links alternate between perpendicular planes along a catenary.
        public void Link(Vector3 p,Vector3 along,Vector3 across,float width,int tint){
            for(int i=0;i<8;i++){
                float a=i*Tau/8,b=a+Tau/8;
                var r=along*Cos(a)+across*Sin(a);
                var s=along*Cos(b)+across*Sin(b);
                var n=r.normalized*width;var m=s.normalized*width;
                Face(p+r+n,p+s+m,p+s-m,p+r-n,tint,0x39719b);
                var ridge=Vector3.Cross(along,across).normalized*width;
                Face(p+r+n,p+s+m,p+s+ridge,p+r+ridge,0x284465,0xbdeaff);
            }
        }
    }

    void SpellBurst(Vector3 point,float radius,int tint){
        RingFX(point,radius*1.22f,.35f,tint,2.52f);
        int count=radius<1?8:18;
        for(int i=0;i<count;i++){
            float phase=i*2.39996f;
            var dir=Rad(phase);
            var v=dir*(1.15f+radius*(.63f+.24f*Sin(i*13)))+Y(1.7f+1.6f*Cos(i*7.7f));
            Emit(i%3==0?3:0,point+dir*radius*.24f+Y(.11f),v,.046f+.02f*(i%3),
                .36f+.045f*(i%4),tint,3.8f,6,.067f);
        }
    }
    void SpellGlow(Vector3 p,float r,int tint,float gain){
        signs.Rect(p,eye.transform.right*r,eye.transform.up*r,0,tint,.81f,gain);
    }
    void FloorStroke(Vector3 from,Vector3 to,float width,int tint,float gain){
        var half=(to-from)*.5f;
        if(half.sqrMagnitude<.000001f)return;
        signs.Rect((from+to)*.5f,half,Vector3.Cross(U,half).normalized*width,5,tint,.79f,gain);
    }

    // The outer rim stays still. Short, inward-moving pointers count down to
    // contact without moving the boundary or obscuring the character's feet.
    void Seal(Vector3 p,float radius,float progress,int tint,int spokes=6){
        float t=Clamp01(progress);
        var center=XZ(p)+Y(SealY);
        float extent=radius*1.097f;
        float gain=1.38f+.5f*t+.93f*S(.76f,1,t);
        signs.Rect(center,X(extent),Z(extent),6,tint,.87f,gain);
        float d=radius*(.86f-.64f*t);
        for(int i=0;i<spokes;i++){
            Vector3 axis=Rad(i*Tau/spokes);
            var side=Vector3.Cross(U,axis)*Min(.13f,radius*.047f);
            var pt=center+axis*d;
            var back=pt+axis*Min(.23f,radius*.112f);
            FloorStroke(back-side,pt,.017f,tint,gain);
            FloorStroke(back+side,pt,.017f,tint,gain);
        }
    }
    void DrawSweep(float hit,float reach,int tint){
        if(m.u<.085f||m.u>=hit||beast.lost[m.side<0?0:1])return;
        float angle=Acos(SweepCos);
        var center=AimOnFloor+Y(SealY);
        float t=InverseLerp(.085f,hit,m.u);
        var front=castAxis;
        var across=Vector3.Cross(U,front);
        Vector3 Point(float a)=>center+(front*Cos(a)+across*Sin(a))*reach;
        var a=Point(-angle);
        FloorStroke(center,a,.022f,tint,1.22f);
        for(int i=1;i<=24;i++){
            var b=Point(angle*(i/12f-1));
            FloorStroke(a,b,.037f,tint,1.2f+t);
            a=b;
        }
        FloorStroke(center,a,.022f,tint,1.22f);
        SpellGlow(beast.Claw(m.side<0?0:1),.29f+.31f*t,tint,1.7f);
    }

    void DrawBossSpells(int level){
        if(won||mode==Mode.Lost||finishing||m.exposed){HideBossSpells();return;}
        if(signs==null)signs=new SpellSigns();
        DrawCastSigns(level);
        signs.Submit();
    }
    void DrawCastSigns(int level){
        float u=m.u;
        if(level==1){
            if(m.act==Hunt.Hook){DrawSweep(SweepHit,SweepReach,BellLight);return;}
            if(m.act==Hunt.Hammer||m.act==Hunt.Toll){
                if(showLanding)Seal(AimOnFloor,markRadius,InverseLerp(.155f,BellHit,u),BellLight,8);
                if(m.act==Hunt.Toll&&u>.105f&&u<BellHit){
                    var origin=beast.Heart;
                    float progress=InverseLerp(.105f,BellHit,u);
                    // Three brass overtones converge on the cast site.
                    for(int i=0;i<3;i++){
                        float s=Clamp01((progress-.106f*i)*1.24f);
                        if(s<=0||s>=1)continue;
                        float size=.26f+1.12f*s;
                        var axis=Vector3.Slerp(U,beast.Front,s);
                        signs.Rect(VL(origin,AimOnFloor+Y(.12f),s),beast.Right*size,axis*size,10,
                            BellLight,.46f*Sin(s*PI),1.96f);
                    }
                }
            }else if(m.act==Hunt.Sky||m.act==Hunt.Bound){
                bool sky=m.act==Hunt.Sky;
                if(sky&&m.high>.48f)DrawWingTargets();
                float from=sky?.114f:.177f,hit=sky?DiveHit:LeapHit;
                if(showLanding)Seal(AimOnFloor,markRadius,InverseLerp(from,hit,u),BellLight,8);
            }
            return;
        }
        if(spellMesh==null)spellMesh=new SpellSolids(level==2);
        if(level==2)DrawWinter(u);
        else DrawNest(u);
        spellMesh.Submit();
    }

    // Use the animation's actual hit sockets, before the next RefreshZones.
    void DrawWingTargets(){
        int left=0,right=0;
        var view=eye.transform;
        foreach(var zone in zones){
            if(zone.mob!=null||zone.part!=Part.Wing)continue;
            int rib=zone.sign<0?left++:right++;
            if(rib==3&&zone.alive){
                var p=zone.parent.TransformPoint(zone.local)-view.forward*.21f;
                float r=.63f+.05f*Sin(13*Fresco.time);
                signs.Rect(p,view.right*r,view.up*r,10,0xffcf72,.69f,1.85f);
                signs.Rect(p,view.right*.93f,view.up*.93f,0,BellLight,.46f,1.71f);
            }
            if(right>3&&left>3)break;
        }
    }

    void DrawWinter(float u){
        if(frostLife>0){
            float fade=S(0,.42f,frostLife);
            var p=frostCenter+Y(SealY);
            float r=frostSize;
            signs.Rect(p,X(r*1.09f),Z(r*1.09f),6,IceLight,.42f*fade,1.08f);
            signs.Rect(p,X(r),Z(r),0,IceLight,.29f*fade,1.05f);
            // Branching sixfold ice veins stay dimmer than the next telegraph.
            for(int i=0;i<6;i++){
                var dir=Rad(i*Tau/6);
                var edge=Vector3.Cross(U,dir);
                FloorStroke(p,p+dir*r*.95f,.032f,IceLight,.81f*fade);
                foreach(int s in Both){
                    var fork=p+dir*r*.51f;
                    FloorStroke(fork,fork+r*(dir*.26f+edge*.21f*s),.024f,IceLight,.73f*fade);
                    var root=p+dir*r*.85f+edge*r*.19f*s;
                    spellMesh.Crystal(root-Y(.1f),root+(Y(.36f)+dir*.13f)*fade,.096f*fade,i);
                }
            }
        }
        if(frozen>0){
            float f=S(0,.23f,frozen);
            for(int i=0;i<9;i++){
                var dir=Rad(i*Tau/9);
                var root=Me+dir*.42f;
                spellMesh.Crystal(root,root+(dir*.13f+Y(i%2==0?.58f:.34f))*f,.097f*f,i);
            }
            SpellGlow(Me+Y(.23f),.84f,IceLight,1.73f*f);
        }

        if(m.act==Hunt.Hook){
            if(u>=.25f&&u<OrbHit)Seal(AimOnFloor,markRadius,InverseLerp(.25f,OrbHit,u),IceLight);
            if(u>.08f&&u<.91f)IceFlail(u);
        }else if(m.act==Hunt.Toll){
            if(u>.12f&&u<FrostHit){
                float progress=InverseLerp(.12f,FrostHit,u);
                Seal(AimOnFloor,markRadius,progress,IceLight);
                for(int i=0;i<6;i++){
                    var dir=Rad(i*Tau/6);
                    var p=AimOnFloor+dir*markRadius*.92f+Y(.08f);
                    var tip=p+(Y(.5f)+dir*.21f)*progress;
                    spellMesh.Crystal(p,tip,.085f*progress,i);
                }
            }
        }else if((m.act==Hunt.Hammer||m.act==Hunt.Sky)&&u>=.22f){
            float first=HailHit;
            for(int i=0;i<3;i++)DrawHail(i,first+VolleyGap*i,.22f+i*.055f,u);
        }else if(m.act==Hunt.Bound&&u>.17f&&u<.72f){
            float fade=Bump(.17f,.42f,.72f,u);
            signs.Rect(XZ(Boss)+Y(SealY),X(1.46f),Z(1.46f),10,IceLight,.57f*fade,1.66f);
        }
    }

    void DrawHail(int index,float hit,float warning,float u){
        if(u<warning||u>hit+.115f)return;
        Vector3 p=castMarks[index];
        float age=InverseLerp(warning,hit,u);
        if(u<hit)Seal(p,markRadius,age,IceLight,4);
        float grow=S(0,.37f,age);
        bool crown=m.act==Hunt.Sky;
        float fall=Clamp01(1-(hit-u)/(crown?CrownFlight:.11f));
        float after=Clamp01((u-hit)/.115f);
        // Acceleration is quadratic. At impact the long point touches the floor,
        // then the block fractures into short shards moving radially outward.
        if(u<hit){
            // In phase two three hovering points of a crown take flight in
            // sequence. Freeze the origin as each one leaves the moving rig.
            var tip=p+Y(5.77f*(1-fall*fall));
            if(crown){
                var start=u<hit-CrownFlight?CrownPoint(index):hailFrom[index];
                tip=VL(start,p,fall)+Y((start.y+1.12f)*fall*(1-fall));
            }
            var body=tip+V(.17f,1.96f,-.12f)*grow;
            spellMesh.Crystal(body,tip,.61f*grow,1.47f*age);
            for(int i=0;i<4;i++){
                var dir=Rad(i*Tau/4+age*1.47f);
                spellMesh.Crystal(body+dir*(.26f*grow),tip+(.47f*dir+Y(.64f))*grow,.225f*grow,i);
            }
            SpellGlow(tip+Y(.5f),1.18f*grow,IceLight,1.42f);
            var baseMark=p+Y(.09f);
            signs.Rect(baseMark+Y(.81f),eye.transform.right*.108f,Y(.81f),0,IceLight,.5f+age*.3f,1.7f);
        }else{
            for(int i=0;i<8;i++){
                var dir=Rad(i*Tau/8);
                var heel=p+dir*(.17f+markRadius*after*.7f)+Y(Sin(PI*after)*(.35f+.16f*Sin(i)));
                spellMesh.Crystal(heel,heel+(dir*.41f+Y(.46f))*(1-after),.16f*(1-after),i*.87f);
            }
        }
    }

    void IceFlail(float u){
        var palm=WinterPalm();
        var end=AimOnFloor+Y(.66f);
        float t=InverseLerp(OrbRelease,OrbHit,u);
        float back=S(.65f,.87f,u);
        Vector3 p;
        if(u<OrbRelease)p=palm;
        else if(u<OrbHit)p=VL(chainOrigin,end,t)+Y(3.84f*t*(1-t));
        else p=VL(end,palm,back)+Y(3.12f*back*(1-back));
        float r=.57f*S(.08f,.38f,u)*S(.91f,.8f,u);
        float spin=Fresco.time*3;
        // The authored orb stays in the palm through wind-up. The moving
        // globe takes its place as the rig shrinks it during release.
        float detached=S(OrbRelease,.445f,u)*S(.876f,.797f,u);
        spellMesh.Globe(p,r*detached,spin);
        // A crown of orbiting needles gives the sphere a readable silhouette.
        for(int i=0;i<8;i++){
            Vector3 n=Rad(spin+i*Tau/8,.92f)+Y((i%2==0?.33f:-.33f));
            var center=p+n*r;
            var tangent=Vector3.Cross(U,n).normalized;
            spellMesh.Crystal(center-tangent*.34f*r,center+tangent*.34f*r,r*.18f,i);
        }
        SpellGlow(p,r*2.7f,IceLight,2.1f);
        var length=(p-palm).magnitude;
        if(length<.16f)return;
        float sag=Min(.89f,.106f*length);
        var side=Vector3.Cross(U,p-palm).normalized;
        if(side.sqrMagnitude<.1f)side=beast.Right;
        int count=Clamp(CeilToInt(length/.23f),2,44);
        var prev=palm;
        for(int j=1;j<=count;j++){
            float s=j/(float)count;
            var next=VL(palm,p,s)-Y(4*s*(1-s)*sag);
            var arm=(next-prev)*.67f;
            var plane=j%2==0?side:Vector3.Cross(arm,side).normalized;
            spellMesh.Link((prev+next)*.5f,arm,plane*.082f,.018f,j%2==0?0xc0e8ff:0x5ca6d4);
            prev=next;
        }
    }

    void DrawNest(float u){
        if(ShellClosed){
            // Short paired glints travel from the back plates towards the head.
            float shell=Clamp01(u/(m.act==Hunt.Toll?.30f:.42f));
            foreach(int s in Both){
                var edge=beast.Core+beast.Right*(s*.78f)+beast.Front*(shell*1.9f-.96f);
                var pos=edge+Y(.71f-.31f*shell);
                signs.Rect(pos,beast.Front*.76f,Y(.047f),0,0xffcb74,Sin(shell*PI),2.61f);
            }
        }
        if(m.act==Hunt.Hook){DrawSweep(SweepHit,SweepReach,NestLight);return;}
        if(m.act==Hunt.Hammer&&u>=.19f){
            for(int i=0;i<3;i++)DrawThorns(castMarks[i],ThornHit+VolleyGap*i,.19f+.042f*i,u,false);
            return;
        }
        if(m.act==Hunt.Toll){DrawThorns(AimOnFloor,NestNova,.30f,u,true);return;}
        if(m.act!=Hunt.Sky&&m.act!=Hunt.Bound)return;
        bool veil=m.act==Hunt.Sky;
        if(veil&&u>.12f&&u<.46f){
            float f=Bump(.12f,.26f,.46f,u);
            for(int i=0;i<7;i++){
                var p=Boss+Rad(i*2.4f,1.15f)+Y(.15f+Repeat(u*4+i*.44f,1)*1.62f);
                signs.Rect(p,eye.transform.right*.28f,U*.47f,1,0x542639,.53f*f,.41f,u,i);
            }
        }
        float lockAt=RushLock,spring=RushLaunch,stop=RushEnd;
        if(u<lockAt||u>=stop||chargeStopped)return;
        float t=InverseLerp(lockAt,spring,u);
        var from=XZ(u<spring?attackStart:Boss)+castAxis*RushLead+Y(SealY);
        var to=XZ(chargeTo)+castAxis*RushLead+Y(SealY);
        var side=Vector3.Cross(U,castAxis);
        foreach(int s in Both){
            var dx=s*side*RushRadius;
            FloorStroke(from+dx,to+dx,.041f,NestLight,1.48f+t);
            var cap=s>0?to:from;
            var last=cap+side*RushRadius;
            for(int i=1;i<=12;i++){
                float angle=i*PI/12;
                var next=cap+(side*Cos(angle)+castAxis*(s*Sin(angle)))*RushRadius;
                FloorStroke(last,next,.028f,NestLight,1.57f+t);
                last=next;
            }
        }
        float length=(to-from).magnitude;
        for(float d=.56f;d<length;d+=1.38f){
            var tip=from+castAxis*d;
            foreach(int s in Both)FloorStroke(tip+side*s*.3f-castAxis*.32f,tip,.032f,0xffb454,1.28f+t);
        }
    }

    void DrawThorns(Vector3 p,float hit,float warning,float u,bool nova){
        if(u<warning||u>=hit+.207f)return;
        float age=InverseLerp(warning,hit,u);
        if(u<hit)Seal(p,markRadius,age,NestLight,nova?10:4);
        int count=nova?18:7;
        for(int i=0;i<count;i++){
            float a=Tau*i/count;
            var axis=Rad(a);
            float reach=(nova?(i%2==0?.85f:.58f):i==0?0:.65f)*markRadius;
            var root=p+axis*reach;
            if(u<hit){
                var crack=root+Y(SealY);
                var elbow=crack+Rad(a+.89f,.17f);
                FloorStroke(elbow+Rad(a-.64f,.22f),elbow,.029f,NestLight,age*1.72f);
                FloorStroke(elbow,crack,.036f,NestLight,age*2.35f);
            }
            float delay=i%3*.008f;
            float k=S(-.033f+delay,.038f+delay,u-hit)*S(.205f,.087f+delay,u-hit);
            if(k<=0)continue;
            float height=(nova?2.16f:1.75f)*(.82f+.18f*Cos(13.71f*i));
            // A retracted camera can sit right inside the near row.
            float near=S(.33f,1.36f,XZ(root-eye.transform.position).magnitude);
            spellMesh.Thorn(root-Y(.063f),axis*(-.37f*k),height*k*near,(nova?.31f:.23f)*k*near,a);
            SpellGlow(root+Y(.13f),.54f*k,NestLight,1.52f*k);
        }
    }
}
