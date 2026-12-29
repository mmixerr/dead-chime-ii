using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    public readonly Transform root;
    public const float aisle=7.8f;
    public static readonly float[] bays={-15,-10,-5,5,10,15};
    public static readonly float[] flames={-15,-5,5,15};
    public static readonly Vector3[] sconces=new Vector3[8];
    public static readonly Vector3[] columns=new Vector3[12];
    public static readonly Vector3[] vents=new Vector3[4];
    public List<Transform> pews=new List<Transform>();
    public List<Transform> flare=new List<Transform>();
    public Nave(){
        root=Node(Chapter.Place,null,O,I,P.World);
        InitHall();
        UnityEngine.Random.InitState(113);
        int a=0,b=0,c=0;
        foreach(int s in Both){
            foreach(float z in bays)columns[a++]=V(aisle*s,0,z);
            foreach(float z in flames)sconces[b++]=V(6.32f*s,2.25f,z);
            foreach(int k in Both)vents[c++]=V(s*15.3f,0,k*2.52f);
        }
        Floor();
        foreach(var p in columns){
            var capsule=Node("Камень",root,p+Y(5)).gameObject.AddComponent<CapsuleCollider>();
            capsule.radius=.78f;capsule.height=12;
        }
        foreach(var p in sconces){
            var col=Node("Чаша",root,XZ(p)+Y(.9f)).gameObject.AddComponent<CapsuleCollider>();
            col.height=1.86f;col.radius=.63f;
        }
        if(hall==1){
            Architecture();Brazier();Dressing();Heat();
            var state=Random.state;
            VotiveLights();
            Random.state=state;
        }else{
            // The original altar and coals consume 36 triples + 12 random samples.
            // Keep the same bench transforms, including their rotations, on every map.
            for(int j=0;j<36*3+12;j++)rnd();
            Dressing();
            if(hall==2)Glacier();else Brood();
            Heat();
        }
        foreach(Transform child in root){
            var name=child.name;
            bool pillar=name.StartsWith("Опоры");
            bool furnace=name.StartsWith("Жаровни");
            if(name=="Камень"||name=="Чаша")child.gameObject.layer=P.Column;
            if(!pillar&&!furnace)continue;
            var target=child.GetComponent<MeshRenderer>();
            if(target){
                var data=new MaterialPropertyBlock();
                var p=child.position;
                data.SetVector("_Obstacle",new Vector4(p.x,pillar?0:1,p.z,pillar?(hall==1?1.28f:1.09f):.773f));
                target.SetPropertyBlock(data);
            }
        }
    }
    public static bool Mud(Vector3 p)=>Abs(p.x)>8&&Abs(p.z)<5.35f;
    public static bool Water(Vector3 p)=>Abs(p.x)<6.8f&&Abs(p.z)<16;
    public static Vector3 ClampArena(Vector3 p,float rad=.45f){
        p.z=Clamp(p.z,-19.8f+rad,19.86f-rad);
        p.x=Clamp(p.x,-15.73f+rad,15.73f-rad);
        void CutCorner(float x,float z,int az){
            float dx=x-Abs(p.x),dz=z-p.z*az;
            if(dx>=rad||dz>=rad)return;
            int side=p.x>0?1:-1;
            if(dx>0&&dz>0){
                Vector3 edge=V(x*side,0,z*az);
                p=Avoid(p,edge,rad);
            }else if(dx>dz){
                p.x=(x-rad)*side;
            }else p.z=(z-rad)*az;
        }
        CutCorner(13.03f,4.87f,-1);CutCorner(13.03f,4.87f,1);
        CutCorner(7.43f,17.42f,1);
        for(int i=0;i<2;i++){
            foreach(var v in columns)p=Avoid(p,v,rad+.766f);
            foreach(var v in sconces)p=Avoid(p,v,rad+.646f);
        }
        return p;
    }
    public static Vector3 Avoid(Vector3 p,Vector3 c,float d){
        var v=XZ(p-c);
        if(v.sqrMagnitude<d*d){
            if(v.sqrMagnitude<.000001f)v=F;
            p=XZ(c)+Y(p.y)+v.normalized*d;
        }
        return p;
    }
    public static void Solid(Transform parent,Vector3 p,Vector3 sz,Quaternion q=default){
        var n=Node("Блок",parent,p,q);
        n.gameObject.AddComponent<BoxCollider>().size=sz;
    }
    public void Lights(){
        float t=Fresco.time;
        Swing(t);
        for(int i=0;i<8;i++){
            Vector3 p=sconces[i];float f=t+i*31.267f;
            float power=(1-.96f*Fresco.dark)*(hall==2?19+2*Sin(f*3)+1.4f*Sin(f*7):
                hall==3?24+3*Sin(t*2.7f+i*.67f)+1.7f*Sin(f*6):
                29+4*Sin(f*8)+2*Sin(f*14)+3*Sin(f*5));
            Fresco.fires[i]=new Vector4(p.x+.07f*Sin(f*3),p.y+.09f*Sin(f*5),p.z,power);
        }
    }
    void Floor(){
        var c=new Carve();
        AisleGround(c);
        c.Finish(root,"Вода и плиты",O,I,P.Floor);
        if(hall==1)BrassRose();else FloorRelief();
        ArenaWalls();
    }
    void BrassRose(){
        var c=new Carve();
        c.M(P.trim,0xefbb69);
        void Band(float r,float w,float y=0){
            c.Patch(144,1,(u,v)=>Rad(u*Tau,r+v*w)+Y(y),r*Tau,w,true);
        }
        foreach(float r in new[]{.38f,.46f,.9f,1.08f,1.98f,2.2f,3.98f,4.12f,4.65f,4.78f,5.25f})Band(r,.032f);
        Band(.57f,.155f);Band(4.27f,.11f);Band(5.04f,.096f);
        for(int j=0;j<16;j++){
            float a=j*PI/8;
            float reach=(j%4==0?4.7f:j%2==0?4.1f:2.9f);
            var p=Rad(a,reach)+Y(.005f);
            var b=Rad(a,.64f)+Y(.005f);
            var l=Rad(a-.195f,1.34f)+Y(.005f);
            var r=Rad(a+.195f,1.34f)+Y(.005f);
            c.T(0xffcd75).Face(b,l,p);
            c.T(0xba8641).Face(b,p,r);
            c.T(0xffca74).Face(r,p,VL(r,b,.16f));
            for(int i=0;i<6;i++){
                float angle=a+i*Tau/96;
                c.Face(Rad(angle,4.4f),Rad(angle+.008f,4.4f),Rad(angle+.008f,i%3==0?4.65f:4.54f),Rad(angle,i%3==0?4.65f:4.54f));
            }
            Vector3 x=Rad(a+PI/16,4.97f);
            var ax=Rad(a+PI/16+PI/2,.095f);
            var az=x*.042f;
            c.Face(x+ax,x-az,x-ax,x+az);
        }
        c.M(P.gold,0xffcb71).Ball(Y(-.008f),V(.31f,.038f,.31f),32);
        for(int i=0;i<32;i++){
            float x=i*Tau/32;
            c.Orb(Rad(x,1f),.034f,6);
        }
        foreach(int k in Both){
            for(int i=0;i<8;i++){
                float f=5.32f+k*.11f;
                c.T(0xc39550).Rect(V(k*f,.002f,-17.5f+i*5),X(.026f),Z(-2.44f));
            }
        }
        Spillways(c);
        c.Finish(root,"Латунная роза",O,I,P.Floor);
    }
    void ArenaWalls(){
        Solid(root,Y(-.505f),V(34,1,50));
        foreach(int k in Both){
            foreach(int s in Both){
                // The old southern ends stopped at -20.4, leaving a 37.5 cm
                // slit before the rear wall at -20.775. Keep the inner end
                // at |z|=5 and overlap the rear by 7.5 cm outside the arena.
                float endZ=s<0?20.85f:20.4f;
                Solid(root,V(k*13.85f,6,s*(5+endZ)*.5f),V(1,13,endZ-5));
                Solid(root,V(k*15,6,s*5.08f),V(3.3f,13,.4f));
            }
            Solid(root,V(k*16.36f,6,0),V(.84f,13,10));
            Solid(root,V(k*10.6f,6,17.92f),V(6.1f,13,.75f));
            Solid(root,V(k*7.85f,6,21f),V(.85f,13,6.6f));
            Solid(root,V(0,6,k*21.35f),V(29,13,1.15f));
        }
    }
    static void Copy(Transform prefab,Transform parent,Vector3 p,Quaternion q=default){
        var t=Object.Instantiate(prefab,parent,false);
        Put(t,p,q==default?I:q);
    }
    // Pointed arch composed of two tangent circular arcs. View along +Z.
    static Vector3 Arc(float w,float rise,float t){
        float d=(rise*rise-w*w)/(2*w),r=w+d;
        float a=Atan2(rise,d)*t;
        return V(r*Cos(a)-d,r*Sin(a),0);
    }
    static void Arch(Carve c,Vector3 p,float w,float rise,float rad,float shaft=0,int n=13,int m=7){
        foreach(int s in Both){
            c.Tube(n,m,t=>{var a=Arc(w,rise,t);a.x*=s;return p+a;},t=>rad);
            if(shaft>0)c.Rod(p+X(s*w)-Y(shaft),p+X(s*w),rad,-1,m,false);
        }
    }
    static void Hood(Carve c,Vector3 p,float w,float rise,float outer,float top,float dz){
        foreach(int s in Both){
            c.Patch(17,1,(u,v)=>{
                var a=Arc(w,rise,u);
                return p+V(s*Lerp(a.x,outer*(1-u),v),Lerp(a.y,top,v),dz);
            },w*2,top);
            c.Patch(17,1,(u,v)=>{
                var a=Arc(w,rise,u);a.x*=s;
                return p+a+Z(Lerp(-dz,dz,v));
            },w*2,2*dz);
            c.Patch(17,1,(u,v)=>{
                var a=Arc(w,rise,u);
                return p+V(s*Lerp(a.x,outer*(1-u),v),Lerp(a.y,top,v),-dz);
            },w*2,top);
            // Fill the top spandrel up to the horizontal cornice.
            c.Patch(9,1,(u,v)=>p+V(s*Lerp(outer,outer*(1-u),v),u*top,dz),outer,top);
            c.Patch(9,1,(u,v)=>p+V(s*Lerp(outer,outer*(1-u),v),u*top,-dz),outer,top);
        }
    }
    static void Rose(Carve c,Vector3 p,float r,int petals,int detail=1){
        c.M(P.glass,0xdcf5ff);
        c.Rod(p+Z(.23f),p+Z(.27f),r,-1,64);
        c.M(P.stone,0x88939b);
        var q=Q(90);
        void Hoop(float size,float width,float depth=0)=>c.Ring(p+Z(depth),size*r,width*r,q,64,7);
        Hoop(1.05f,.093f);Hoop(.97f,.032f,-r*.034f);
        c.M(P.cornice,0xaa9e89);Hoop(1.14f,.03f);Hoop(.92f,.02f);
        c.M(P.iron,0x72695e);Hoop(.245f,.025f);Hoop(.206f,.017f);Hoop(.648f,.015f);
        for(int j=0;j<petals;j++){
            float a=j*Tau/petals;Vector3 v=V(Sin(a),Cos(a)),h=V(Cos(a),-Sin(a));
            c.Rod(p+v*.235f*r,p+v*.96f*r,.018f*r,.022f*r,7,false);
            var m=V(Sin(a+PI/petals),Cos(a+PI/petals));
            c.Ring(p+m*.792f*r,.143f*r,.018f*r,q,21,5);
            c.Ring(p+m*.107f*r,.093f*r,.011f*r,q,13,4);
            foreach(int sign in Both){
                c.Curve(p+v*.24f*r,p+v*.54f*r+sign*.044f*r*h,p+v*.63f*r+sign*.123f*r*h,.014f*r,.011f*r,7,5);
                c.Curve(p+v*.87f*r,p+v*.77f*r+sign*.06f*r*h,p+v*.65f*r+sign*.114f*r*h,.012f*r,.024f*r,6,5);
            }
            if(detail>0){
                c.Ring(p+m*.514f*r,.095f*r,.012f*r,q,18,6);
                c.Rod(p+m*.23f*r,p+m*.425f*r,.014f*r,-1,5,false);
                c.M(P.trim,0xc1894e).Ball(p+v*r*1.058f-Z(.073f*r),V(.043f,.043f,.04f)*r,8);
                c.M(P.iron,0x72695e);
            }
        }
        c.M(P.gold,0xffdd97).Orb(p-Z(.02f),r*.072f,14);
    }
    static void Lancet(Carve c,Vector3 p,float w,float h,float rise,bool glow,bool tall){
        c.M(glow?P.glass2:P.soot,glow?0x99d5ff:0x302d28);
        c.Rect(p+Y(h*.5f)+Z(.21f),X(w),Y(h*.5f));
        foreach(int s in Both)c.Patch(12,1,(u,v)=>{
            var a=Arc(w,rise,u);
            return p+V(s*a.x*v,h+a.y,.21f);
        },rise,2*w);
        c.M(P.cornice,0x9c9484);
        Arch(c,p+Y(h),w,rise,.135f,h,13,8);
        c.M(P.stone,0xc4bda9);
        Arch(c,p+Y(h),w+.18f,rise+.25f,.095f,h,13,7);
        c.M(P.iron,0x7d7a75);
        Arch(c,p+Y(h),w-.13f,rise-.2f,.05f,h);
        if(!glow){
            for(int i=-4;i<=4;i++)c.Rod(p+X(i*w*.19f),p+X(i*w*.19f)+Y(h+rise*.55f),.044f,.054f,6,false);
            for(int i=0;i<4;i++)c.Box(p+Y(.24f+i*h*.25f)-Z(.029f),V(2*w,.083f,.06f));
            return;
        }
        for(int j=-1;j<=1;j++){
            float h1=h+(j==0?.21f:0);
            Arch(c,p+V(j*w*.61f,h1,.09f),w*.3f,.62f*w,.046f,h1,9,6);
            c.Rod(p+V(j*w*.61f,0,.13f),p+V(j*w*.61f,h1+.6f*w,.13f),.017f,-1,5,false);
        }
        for(int j=0;j<h;j++)c.Box(p+V(0,j+.16f,.12f),V(2*w,.036f,.06f));
        if(tall)Rose(c,p+Y(h+rise*.55f),w*.33f,9,0);
        c.M(P.cornice).Box(p,V(2*w+.42f,.18f,.6f));
    }
    static void Pier(Carve c){
        c.M(P.brick);
        c.Lathe(O,12,(0,.88f),(.23f,.88f),(.26f,.78f),(.35f,.775f),(.46f,.77f),(.52f,.767f),(.64f,.762f),(.89f,.75f),(1.05f,.58f),(1.72f,.576f),(6.4f,.55f),(6.8f,.78f),(7.2f,.81f),(7.3f,.63f),(12f,.62f),(12.3f,.81f),(12.6f,.87f),(12.6f,0));
        c.M(P.cornice,0xbfb8ab);
        foreach(float y in new[]{.12f,.85f,6.65f,7.23f,12.32f}){
            c.Lathe(Y(y),12,(-.13f,.74f),(-.097f,.76f),(-.09f,.84f),(-.01f,.84f),(.014f,.79f),(.045f,.84f),(.084f,.84f),(.12f,.71f));
        }
        for(int i=0;i<12;i++){
            Vector3 p=Rad(Tau*i/12,.562f);
            float r=i%3==0?.158f:.104f;
            c.M(P.stone,i%3==0?0xf0f0ee:0xbabbbe);
            c.Lathe(p,10,(.64f,r*1.35f),(.96f,r*1.54f),(1.07f,r*1.2f),(1.11f,r),(1.47f,r),(2.28f,r),(6.21f,r),(6.38f,r*1.26f),(6.55f,r*1.52f),(7.43f,r*1.5f),(7.54f,r),(11.86f,r),(12.16f,r*1.46f));
            c.M(P.cornice);
            foreach(float y in new[]{1.14f,6.16f,7.56f,11.86f})
                c.Ring(p+Y(y),r*1.05f,.036f,I,10,5);
            c.M(P.trim,0xb28c60);
            foreach(float y in new[]{1.19f,6.11f})c.Ring(p+Y(y),r,.019f,I,10,5);
            c.M(P.marble,0x948f88);
            c.Ball(p*1.33f+Y(6.96f),V(.106f,.24f,.1f),8,Q(-24,i*30,0));
            c.Ball(p*1.33f+Y(12.05f),V(.106f,.25f,.1f),8,Q(-21,i*30,0));
        }
    }
    static void Statue(Carve c){
        // Hooded votive figure carved into a niche in front of the pier.
        c.M(P.cornice,0xbab9ad);
        c.Lathe(O,9,(0,.23f),(.21f,.54f),(.28f,.47f),(.36f,.51f),(.43f,.48f),(.45f,0));
        c.M(P.marble,0xc0bdaa);
        c.Loft(Y(.43f),40,1,(v,a,k)=>{
            float folds=.041f*Cos(a*10+v.y*2)+.014f*Cos(15*a-3*v.y);
            return v+Rad(a,folds*(1-S(.65f,2.4f,v.y)));
        },(0,.39f,.32f),(.3f,.36f,.3f),(.93f,.285f,.23f),(1.2f,.29f,.22f),(1.38f,.26f,.21f),(1.55f,.29f,.22f),(1.8f,.37f,.19f),(1.9f,.32f,.21f),(1.96f,.16f,.16f));
        c.Ball(V(0,2.53f,-.084f),V(.206f,.277f,.23f),18);
        c.M(P.stone,0x2d2726).Ball(V(0,2.5f,-.237f),V(.154f,.206f,.117f),14);
        c.M(P.marble,0xaa9b85);
        c.Ball(V(0,2.48f,-.253f),V(.104f,.145f,.12f),13);
        c.Ball(V(0,2.47f,-.365f),V(.032f,.05f,.052f),9);
        c.Curve(V(-.2f,2.38f,-.21f),V(0,3,-.48f),V(.2f,2.38f,-.21f),.044f);
        c.M(P.marble,0xb4b3a5);
        foreach(int s in Both){
            Vector3 a=V(.30f*s,2.18f,-.038f),b=V(.363f*s,1.71f,-.265f),d=V(.063f*s,1.98f,-.41f);
            c.Tube(15,9,t=>Bez(a,b*2-(a+d)*.5f,d,t),t=>.128f+.022f*Sin(t*32),F,1.16f,.16f);
            c.Orb(a,.151f);
            c.Ball(d+Y(.05f),V(.07f,.127f,.078f),9,Q(14,0,s*21));
            c.Curve(V(.082f*s,2.72f,-.14f),V(.5f*s,2.09f,-.34f),V(.1f*s,1.57f,-.24f),.052f,.023f);
            c.Curve(V(.21f*s,2.22f,-.22f),V(.34f*s,1.9f,-.3f),V(.062f*s,.48f,-.32f),.057f,.031f);
            c.Curve(V(.34f*s,2.16f,.045f),V(.48f*s,1.58f,-.18f),V(.32f*s,.47f,-.13f),.076f,.04f);
        }
        c.M(P.trim,0xc99c62);
        c.Ring(V(0,2.51f,.18f),.37f,.023f,Q(90),24,6);
        c.Rod(V(0,.45f,-.38f),V(0,2.3f,-.38f),.038f,.032f,7);
        c.Rod(V(-.26f,1.86f,-.39f),V(.26f,1.86f,-.39f),.042f,.042f);
        c.Orb(V(0,2.34f,-.38f),.081f);
        c.M(P.stone);
        Arch(c,V(0,2.55f,.03f),.5f,.69f,.04f,2.15f);
        c.Lathe(Y(3.21f),8,(-.15f,.58f),(.01f,.61f),(.05f,.48f),(.62f,.074f),(.88f,0));
        for(int i=0;i<8;i++){
            var p=Y(3.03f)+Rad(i*PI*.25f,.54f);
            c.Lathe(p,7,(0,.094f),(.4f,.09f),(.72f,0));
        }
    }
    static void Pennon(Carve c,float w,float h,int seed,float phase){
        c.M(P.banner,seed==1?0xcc9697:0xffe6cd);
        float notch=.5f+.31f*Sin(phase);
        Vector3 drape(float u,float v){
            float phi=u*Tau;
            float split=.61f*(1-S(.013f,.16f,Abs(u-notch)));
            float torn=(split+.47f*Pow(Abs(Sin(10.65f*phi+phase)),9)+.20f*Sin(phi*3.1f+phase)+.17f*Cos(37*phi-phase))*Pow(1-v,6);
            return V((u-.5f)*w+.085f*Sin(v*7+seed),-(1-v)*h+torn,-.122f*Sin(3*phi+v*1.6f+seed)-.05f*Cos(6*phi-v*3.1f)-.15f*Sin(v*5.2f));
        }
        int start=c.pos.Count;
        c.Patch(96,24,drape,1,1);
        for(int i=start;i<c.pos.Count;i++){
            var uv=c.uv[i];
            float fray=(1-S(.03f,.42f,uv.y))*(.63f+.24f*Sin(uv.x*38+phase)+.13f*Sin(uv.x*134));
            Stain(c,i,1-.35f*fray,1-.48f*fray,1-.46f*fray);
        }
        c.M(P.trim,0xe2bc7c);
        c.Rod(X(-w*.68f),X(w*.68f),.049f);
        c.Orb(X(-w*.68f),.073f);c.Orb(X(w*.68f),.073f);
        foreach(int s in Both)c.Curve(X(s*w*.53f),V(s*w*.37f,.24f,.04f),Y(.77f),.017f);
    }
    void Architecture(){
        var c=new Carve();
        Pier(c);
        ErodePier(c);
        // Share the cast stone and gilt submeshes with the attached figure.
        // Fade both as a unit whenever the camera passes the column.
        c.At(V(.71f,2.07f),Q(0,-90));
        Statue(c);
        Transform main=c.Finish(root,"Опоры",columns[0]);
        for(int i=1;i<columns.Length;i++)
            Copy(main,root,columns[i],columns[i].x<0?I:Q(0,180));

        // One reusable three-bay gallery per quadrant. The local +Z axis points
        // outwards, so the high arcade and the outer windows can share a batch.
        c=new Carve();
        for(int j=-1;j<=1;j++){
            c.At(X(j*5));
            c.M(P.wall,0x867b73);
            Hood(c,Y(7.17f),2.43f,3.98f,2.5f,5.25f,.31f);
            c.M(P.stone,0xada298);
            foreach(float dz in new[]{-.33f,.33f}){
                Arch(c,V(0,7.17f,dz),2.39f,3.94f,.15f);
                Arch(c,V(0,7.17f,dz),2.22f,3.68f,.081f);
                Arch(c,V(0,7.17f,dz),2.09f,3.5f,.048f);
                foreach(float y in new[]{11.59f,12.22f})c.Box(V(0,y,dz),V(5,.16f,.26f));
            }
            c.M(P.wall);
            c.Box(V(0,16.9f,0),V(5,9,.5f));
            Lancet(c,V(0,12.59f,-.54f),1.84f,4.14f,2.89f,true,true);
            c.At(V(j*5,0,13.6f-aisle));
            c.M(P.brick,0x9a958d);
            c.Box(V(0,7,.54f),V(5.1f,14,.67f));
            Lancet(c,V(0,1.7f,-.12f),1.77f,5.65f,3.3f,true,true);
            c.M(P.stone);
            c.Box(V(0,1.23f,0),V(5,.46f,.46f));
            c.Box(V(0,.38f,0),V(5,.76f,.58f));
            foreach(int s in Both)c.Lathe(X(s*2.35f),9,(0,.32f),(.8f,.29f),(.86f,.19f),(10.7f,.17f),(11,.326f));
        }
        main=c.Finish(root,"Неф и витражи",V(aisle,0,12.5f),Q(0,90));
        foreach(int side in Both)foreach(int end in Both){
            if(side==1&&end==1)continue;
            Copy(main,root,V(aisle*side,0,12.5f*end),Q(0,90*side));
        }
        c=new Carve();
        foreach(int end in Both){
            c.At(X(end*2.5f));
            c.M(P.brick,0x92877f);
            c.Box(V(0,8.5f,.59f),V(5,17,.6f));
            Lancet(c,V(0,0,-.12f),1.92f,2.82f,3.3f,false,false);
            Lancet(c,V(0,7.1f,-.12f),1.53f,3.6f,2.9f,true,true);
            c.M(P.stone);c.Box(V(0,6.43f,0),V(5,.24f,.68f));
        }
        main=c.Finish(root,"Крипта",X(16),Q(0,90));
        Copy(main,root,X(-16),Q(0,-90));
        c=new Carve();
        foreach(int s in Both){
            foreach(int k in Both){
                c.M(P.brick,0x938e8e).Box(V(s*14.93f,9,k*5.15f),V(3.28f,18,.4f));
                ReturnEdge(c,s,k);
                if(k>0){
                    c.Box(V(s*10.67f,11,20.55f),V(6.48f,22,.86f));
                    c.Box(V(s*7.82f,11,22.05f),V(.48f,22,4.32f));
                    ChoirReturn(c,s);
                }else{
                    // Recess the portal-facing door into the masonry behind the
                    // backstop. The old handles projected into the camera path.
                    c.Box(V(s*13.94f,10,-21.24f),V(.64f,21,2.77f));
                    c.Box(V(s*10.65f,14,-21.25f),V(6.5f,.47f,2.83f));
                    c.Box(V(s*7.83f,17.1f,-21.25f),V(.61f,6.51f,2.83f));
                }
                c.M(P.brick,0x897e76).Box(V(s*10.69f,14.01f,k*12.69f),V(6.9f,.39f,15.88f));
                c.Box(V(s*10.32f,14.825f,k*5.12f),V(5.44f,7.19f,.43f));
                // Barrel vault over the aisles with stone ribs at every lancet.
                foreach(int dir in Both){
                    c.M(P.brick,0x827975);
                    c.Patch(18,9,(u,v)=>{
                        var a=Arc(2.84f,3.54f,u);
                        return V(s*(10.42f+dir*a.x),9.64f+a.y,k*(4.78f+v*15.54f));
                    },5.5f,15.54f);
                    c.M(P.stone,0x998e7c);
                    for(int j=1;j<=4;j++){
                        c.Tube(14,7,t=>{
                            var a=Arc(2.74f,3.4f,t);
                            return V(s*(10.42f+dir*a.x),9.58f+a.y,k*j*5);
                        },t=>.128f);
                    }
                }
                c.M(P.stone,0x857867);
                c.Box(V(s*12.89f,10.93f,k*12.5f),V(.42f,.14f,15.2f));
            }
            c.M(P.stone);
            foreach(float dz in new[]{-.25f,.27f}){
                foreach(int dir in Both){
                    float xp=aisle*s+dz;
                    c.Tube(21,8,t=>{var a=Arc(5,6.7f,t);return V(xp,7.17f+a.y,dir*a.x);},t=>.183f);
                }
            }
        }
        c.Finish(root,"Трансепт");
        Vault();
        Apse();
        foreach(int side in Both)foreach(int end in Both){
            c=new Carve();
            for(int j=1;j<=3;j++){
                float z=end*5*j;
                c.At(V(side*6.47f,10.48f,z),Q(0,side*(32+z*.85f)));
                Pennon(c,1.64f,6.12f,j==2?1:0,side*1.81f+z*.412f);
                c.M(P.iron,0x927c58).Rod(Y(.747f),V(0,2.31f,.01f),.055f);
                c.M(P.trim,0xb39c6f).Orb(Y(.74f),.115f,9);
            }
            c.Finish(root,"Штандарты");
        }
    }
    void Vault(){
        var c=new Carve();
        c.M(P.brick,0x6a7074);
        foreach(int s in Both){
            c.Patch(24,18,(u,v)=>{
                var a=Arc(7.84f,9,u);
                return V(a.x*s,a.y+12.48f,(v-.5f)*48);
            },13,48);
            c.M(P.brick,0x6a7074);
            c.Box(V(s*12,18.57f,0),V(9,.88f,11.44f));
            c.Box(V(s*7.8f,16.9f,0),V(.5f,6.8f,10.2f));
            c.Box(V(s*16.59f,16.8f,0),V(.67f,4.76f,10.26f));
            foreach(int k in Both){
                c.Box(V(s*12.32f,16.74f,k*5.27f),V(8.47f,3.31f,.52f));
                c.Box(V(s*16.16f,10.23f,k*5.05f),V(.877f,16.19f,.55f));
            }
            c.M(P.stone,0x908578);
            c.Tube(18,9,t=>V(s*(7.58f+t*8.74f),16.72f+1.23f*Sin(t*PI),.0f),t=>.191f);
        }
        c.M(P.stone,0x98969b);
        for(int i=-4;i<=4;i++){
            float z=i*5;
            foreach(int s in Both){
                c.Tube(20,9,t=>{var a=Arc(7.55f,8.7f,t);return V(s*a.x,12.41f+a.y,z);},t=>.21f);
                if(i==4)continue;
                foreach(int g in Both)
                    c.Tube(20,7,t=>{var a=Arc(7.68f,8.7f,t);return V(s*a.x,12.41f+a.y,z+2.5f+g*2.5f*(1-t));},t=>.133f);
            }
            c.M(P.trim,0x8e633b).Ball(V(0,20.86f,z),V(.34f,.23f,.34f),10);
            c.M(P.stone,0x98969b);
        }
        c.Finish(root,"Нервюрный свод");
    }
    void Apse(){
        var c=new Carve();
        c.M(P.brick,0x93877c).Box(V(0,11,24.15f),V(16.55f,23,.78f));
        c.M(P.stone,0xc0ad98);
        Arch(c,V(0,11.56f,23.13f),6.4f,8.66f,.29f,11.56f,26,10);
        Arch(c,V(0,11.56f,22.94f),6.03f,8.18f,.144f,11.56f,26,8);
        Rose(c,V(0,11.65f,23.31f),5.08f,16);
        for(int i=-2;i<=2;i++)
            Lancet(c,V(i*2.2f,.81f,23.1f),.88f,2.84f,1.56f,true,false);
        c.M(P.paving);
        for(int j=0;j<7;j++){
            c.Box(V(0,.086f+j*.172f,22.02f+j*.24f),V(15,.17f,4.42f-j*.48f));
        }
        c.M(P.stone).Box(V(0,1.68f,21.98f),V(3.92f,1,.97f));
        c.M(P.marble,0x968571).Box(V(0,2.18f,21.98f),V(4.28f,.22f,1.17f));
        c.M(P.gold,0xe5b25c);
        c.Box(V(0,1.98f,21.445f),V(3.98f,.078f,.09f));
        c.Box(V(0,1.37f,21.445f),V(3.98f,.078f,.09f));
        for(int i=-4;i<=4;i++)c.Ring(V(i*.42f,1.7f,21.441f),.188f,.024f,Q(90),18,5);
        for(int s=-1;s<2;s+=2){
            for(int j=0;j<8;j++){
                float h=4.3f+j*.37f;
                Vector3 p=V(s*(4.4f+.32f*j),0,21.91f);
                c.M(P.copper,0xb1906d).Rod(p,p+Y(h),.154f);
                c.M(P.gold,0xaf8963);
                c.Ring(p+Y(h-.08f),.159f,.016f,I,14,6);
                c.Ring(p+Y(h-.24f),.16f,.016f,I,14,6);
            }
        }
        for(int j=0;j<36;j++){
            float x=rnd(-2,2);
            float h=rnd(.16f,.47f);var p=V(x,2.28f,rnd(21.54f,22.24f));
            c.M(P.ivory,0xd1caac).Rod(p,p+Y(h),.038f,.04f,6);
            c.M(P.fire,0xffac33).Ball(p+Y(h+.05f),V(.027f,.072f,.027f),6);
        }
        c.M(P.stone,0x65594f);
        RearSill(c);
        c.M(P.brick,0x7d7a76).Box(V(0,11,-22.54f),V(28.6f,22,.86f));
        c.At(V(0,0,-21.4f),Q(0,180));
        c.M(P.oak,0x80634c);
        for(int i=0;i<24;i++){
            float dx=(i-11.5f)*.284f;
            float y=9.16f-3.85f*Pow(Abs(dx)/3.41f,2.47f);
            c.Box(V(dx,y/2,0),V(.277f,y,.36f));
        }
        c.M(P.iron);
        foreach(float y in new[]{.86f,2.24f,3.8f,5.08f}){
            foreach(int k in Both){
                c.Box(V(1.87f*k,y,-.211f),V(3.01f,.16f,.11f));
                for(int i=0;i<6;i++)c.Orb(V(k*(.61f+.49f*i),y,-.28f),.064f,7);
            }
        }
        c.M(P.gold,0xcd9853);
        foreach(int k in Both)c.Ring(V(.56f*k,1.68f,-.3f),.27f,.045f,Q(90));
        c.M(P.stone);
        for(int j=0;j<5;j++)Arch(c,V(0,5.21f,-.35f),3.49f+.24f*j,4.66f+.33f*j,.16f,5.21f,19,10);
        Rose(c,V(0,15.2f,0),3.16f,12);
        foreach(int k in Both){
            Lancet(c,V(k*5.96f,1.82f,-.24f),1.26f,8.13f,2.42f,true,true);
            Lancet(c,V(k*10.51f,1.82f,-.24f),1.68f,6.3f,3.1f,true,false);
        }
        c.Finish(root,"Алтарь и врата");
    }
    void Brazier(){
        var c=new Carve();
        c.M(P.soot);
        c.Lathe(O,13,(0,.6f),(.19f,.6f),(.21f,.54f),(.32f,.54f),(.37f,.37f),(.87f,.21f),(1.19f,.26f),(1.39f,.53f),(1.56f,.62f),(1.67f,.63f),(1.7f,.57f),(1.66f,0));
        c.M(P.gold,0xbf8846);
        foreach(float y in new[]{.18f,.318f,1.46f,1.57f,1.699f})
            c.Ring(Y(y),y<.36f?.544f:y<1.53f?.55f:.633f,.042f,I,28,6);
        for(int i=0;i<12;i++){
            Vector3 n=Rad(i*PI/6);
            c.M(P.copper,0xcbb293).Curve(n*.47f+Y(.24f),n*.088f+Y(1.08f),n*.52f+Y(1.38f),.066f,.055f);
            c.Rod(n*.58f+Y(1.54f),n*.73f+Y(1.99f),.068f,.002f,7);
            c.M(P.trim,0xb2885a).Orb(n*.626f+Y(1.54f),.066f,7);
            c.M(P.coal,0xf73703).Ball(n*.39f+Y(1.69f),V(.178f,.022f,.16f),7);
            c.M(P.soot,0x442d1c).Rod(n*.48f+Y(1.63f),-n*.32f+Y(rnd(1.77f,2.08f)),.086f,.061f,7);
        }
        Transform prefab=c.Finish(root,"Жаровни",XZ(sconces[0]));
        for(int i=0;i<8;i++){
            var p=XZ(sconces[i]);
            if(i!=0)Copy(prefab,root,p);

        }
    }
    public void Heat(){
        if(hall!=1){Weather();return;}
        var c=new Carve();
        var flame=P.Make("Furnace");
        var halo=P.Make("Furnace");halo.SetFloat("_Kind",1);
        var dust=P.Make("Motes");
        void Card(Vector3 p,float w,float y0,float y1){
            c.Quad(c.Pt(p,U,-w,y0),c.Pt(p,U,w,y0),c.Pt(p,U,w,y1),c.Pt(p,U,-w,y1));
        }
        foreach(var p in sconces){
            c.M(flame);
            Card(p-Y(.54f),1,-.28f,2.26f);
            c.M(halo);
            Card(p,2.5f,-2.5f,2.5f);
            c.M(dust);
            for(int j=0;j<93;j++){
                c.T(ri(0,256)*65536+65280+ri(0,255));
                Card(p+V(rnd(-.46f,.46f),-.33f,rnd(-.46f,.46f)),1,-1,1);
            }
        }
        c.M(dust);
        for(int j=0;j<1777;j++){
            c.T(ri(0,256)*65536+ri(0,255));
            Card(V(rnd(-9,9),rnd(.4f,11.4f),rnd(-19,19)),1,-1,1);
        }
        c.Finish(root,"Угли",O,I,P.Effects);
    }
    public void Dressing(){
        var b=hall==1?null:new Block(relief);
        var c=b==null?new Carve().M(P.oak,0xb38a5e):b.Paint(hall==2?0x6786ab:0x743c32);
        foreach(int s in Both){
            c.Box(V(.83f*s,.25f,0),V(.17f,.5f,.57f));
            c.Box(V(.83f*s,.64f,.21f),V(.13f,.61f,.13f),Q(9));
        }
        c.Box(V(0,.47f,0),V(2.23f,.11f,.58f));
        c.Box(V(0,.79f,.25f),V(2.21f,.26f,.09f),Q(9));
        if(b==null)c.M(P.trim,0xaf7e3d);else b.Paint(hall==2?0xbab9ad:0xbf784c,Alloy);
        c.Box(V(0,.93f,.27f),V(2.25f,.044f,.105f));
        if(b!=null)Encrust(b);
        Transform prefab=null;
        foreach(int k in Both)foreach(float j in new[]{-14,-12,-10,-8,8,10,12,14}){
            var p=V(rnd(9.4f,10.6f)*k,0,j+rnd(-.18f,.21f));
            var q=Q(0,rnd(-18,18));
            var t=prefab?Object.Instantiate(prefab,root,false):b==null?c.Finish(root,"Скамья"):b.PutOn(root,"Скамья");
            if(prefab==null){prefab=t;t.gameObject.AddComponent<BoxCollider>().size=V(2.23f,.91f,.6f);t.GetComponent<BoxCollider>().center=Y(.43f);}
            Put(t,p,q);pews.Add(t);
        }
        b=hall==1?null:new Block(relief);
        c=b==null?new Carve():b.c;
        for(int i=0;i<660;i++){
            float side=ri(0,2)*2-1;
            var p=V(side*rnd(5.5f,12.74f),0,rnd(-18.91f,17.1f));
            if(i<195)p=V(side*rnd(3.53f,6.47f),0,rnd(-17,15));
            if(i<130)p=columns[ri(0,columns.Length)]+Rad(rnd(0,Tau),rnd(.65f,2));
            float scale=rnd(.033f,1);scale=scale*scale*(i<195?.192f:.43f)+.02f;
            var size=V(rnd(.69f,1.2f),rnd(.25f,.8f),rnd(.6f,1.1f))*scale;
            var tilt=Q(.19f*rnd(-20,21),rnd(0,360),.13f*rnd(-32,33));
            Remnant(c,b,i,p,size,tilt);
        }
        // Do not reflect the buried undersides into the puddles.
        if(b==null)c.Finish(root,"Обломки",O,I,P.HiddenMirror);
        else b.PutOn(root,"Обломки",O,P.HiddenMirror);
    }
}
