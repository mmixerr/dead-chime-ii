using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // Cards share an additive pass. Normal.x is a mode, normal.yz carry size
    // and seed. Source vertices are coincident until the vertex pass.
    static void AirCard(Carve c,Vector3 p,int kind,float size,float seed){
        var n=V(kind,size,seed);
        if((kind&15)==1||(kind&15)==3){
            // The halo is practically black near its square's corners.
            // Retain the intact radial UVs and rasterize only a soft octagon.
            int first=c.pos.Count;
            for(int i=0;i<8;i++){
                float a=i*PI/4;
                int v=c.Pt(p,n,.91f*Cos(a),.91f*Sin(a));
                if(i>1)c.Tri(first,v-1,v);
            }
            return;
        }
        c.Quad(c.Pt(p,n,-1,-1),c.Pt(p,n,1,-1),c.Pt(p,n,1,1),c.Pt(p,n,-1,1));
    }
    void Weather(){
        var m=P.Make("WorldAir");
        m.SetFloat("_Realm",hall);
        var c=new Carve().M(m,hall==2?0x55baff:0xff9f37);
        foreach(var p in sconces){
            AirCard(c,p,0,1.14f,p.z+p.x);
            AirCard(c,p,1,2.1f,p.z+p.x);
        }
        foreach(int s in Both){
            for(int j=0;j<7;j++){
                float z=j*5-17.5f;
                AirCard(c,V(s*(Abs(z)<5?14.23f:11.66f),hall==2?6.6f:5.74f,z),1,1.92f,3.54f*j);
            }
        }
        if(hall==2)AirCard(c,V(0,10.48f,21.5f),1,3.44f,6);
        else AirCard(c,V(0,8.52f,19.86f),1,4.14f,3);
        c.Finish(root,"Вотивные огни",O,I,P.Effects);
        c=new Carve().M(m);
        int count=hall==2?2100:1250;
        for(int i=0;i<count;i++){
            int variant=i%4;
            c.T(hall==2?(variant==0?0xc1e8ff:0x84b6ed):(variant==0?0xffbe61:0xff7235));
            AirCard(c,V(rnd(-13.1f,13.1f),rnd(.1f,11.91f),rnd(-19.84f,20)),2,
                rnd(.009f,hall==2?.032f:.024f),rnd(0,97));
        }
        // No reflected snow. One weather draw, zero per-frame CPU updates.
        c.Finish(root,hall==2?"Позёмка":"Тлеющая пыльца",O,I,P.HiddenMirror);
    }

    void VotiveLights(){
        var b=new Block(kinetic);
        var c=b.c;
        var air=P.Make("WorldAir");
        if(motion!=null)air.EnableKeyword(MotionKeyword);
        var haze=new Carve().M(air,0xffac54);
        void Candle(Vector3 p,float h,float r){
            b.Paint(0xffdfac,Bone).Rod(p,p+Y(h),r,r*.83f,7,false);
            var q=p+Y(h);
            b.Paint(0xffb051,Light);
            c.Ball(q+Y(r*1.6f),V(.85f,2.26f,.85f)*r,6,Q(0,0,rnd(-12,12)));
        }
        foreach(int s in Both){
            foreach(float z in new[]{-12.5f,0,12.5f}){
                var hub=V(4.49f*s,z==0?10.26f:8.47f,z);
                float r=z==0?1.26f:1.04f;
                int group=Hang(V(hub.x,19.74f,z));
                b.Group(group);
                c.At(hub);
                b.Paint(0xb78d5a,Alloy);
                c.Ring(O,r,.063f,I,40,6);
                c.Ring(Y(.26f),r,.036f,I,40,5);
                c.Ring(Y(.92f),r*.63f,.048f,I,32,5);
                c.Lathe(O,12,(-.76f,0),(-.56f,.114f),(-.46f,.079f),(-.28f,.258f),(-.11f,.316f),
                    (.14f,.22f),(.28f,.307f),(.35f,.239f),(.42f,.089f),(2.42f,.047f),(2.54f,.183f),(2.7f,.056f));
                c.Rod(Y(2.6f),Y(19.74f-hub.y),.034f,-1,6,false);
                for(int j=0;j<20;j++){
                    float a=Tau*j/20;
                    var n=Rad(a,r);
                    var p=n+Y(.24f);
                    b.Paint(0xe0b065,Alloy);
                    c.Rod(n-Y(.165f),p,.029f,.048f,5,false);
                    c.Ball(n-Y(.18f),V(.061f,.13f,.061f),6);
                    c.Ring(Rad(a+PI/20,r)+Y(.13f),.121f,.022f,Q(0,(j+.5f)*18)*Q(90),12,4);
                    c.Rod(p,p+Y(.082f),.048f,.088f,6,false);
                    if(j%4==0){
                        c.Curve(n,Y(2.12f)+n*.73f,Y(2.49f),.039f,.023f,10,5);
                        c.Curve(n,Y(-.46f)+n*.41f,Y(-.21f),.04f,.072f,8,6);
                        c.Curve(n+Y(.22f),n*.66f+Y(.34f),n*.63f+Y(.95f),.041f,.029f,8,5);
                    }
                    Candle(p+Y(.063f),rnd(.21f,.54f),.049f);
                    if(j%2==0)Candle(n*.63f+Y(.91f),rnd(.17f,.36f),.043f);
                    if(j%4==0)AirCard(haze,hub+p+Y(.51f),3+16*group,1.04f,j);
                }
                b.Paint(0xffb34d,Light).Ball(Y(-.052f),V(.23f,.27f,.23f),10);
                AirCard(haze,hub+Y(.51f),3+16*group,2.44f,hub.x+hub.z);
                b.Group(0);
            }
            c.At();
            foreach(float z in new[]{-17.5f,-12.5f,-7.5f,7.5f,12.5f}){
                // Low blind arcade between the window plinth and the sill.
                // Keep the entire relief behind the player's lateral limit.
                c.At(V(13.334f*s,.7f,z),Q(0,90*s));
                for(int j=-2;j<=2;j++){
                    var mid=X(j*.786f);
                    b.Paint(0x7d695b,Alloy);
                    Arch(c,mid+Y(.24f),.336f,.44f,.039f,.32f,7,5);
                    b.Paint(0x835635,Alloy);
                    c.Ring(mid+Y(.297f)-Z(.044f),.139f,.023f,Q(90),12,4);
                    c.Rod(mid+Y(.14f)-Z(.041f),mid+Y(.45f)-Z(.041f),.016f,-1,5,false);
                }
                c.At();
                var p=V(13.388f*s,3.17f,z);
                b.Paint(0xab8255,Alloy);
                c.Curve(p+V(.464f*s,-.79f,0),p-Y(.74f),p,.052f,.036f,8,6);
                c.Ring(p,.227f,.029f,I,12,5);
                c.Rod(p-Y(.25f),p,.062f,.225f,8);
                for(int i=0;i<6;i++)Candle(p+Rad(i*PI/3,.17f),rnd(.17f,.52f),.041f);
                AirCard(haze,p+Y(.43f),3,1.47f,z);
            }
            for(int j=0;j<5;j++){
                float x=(3.01f+j*.828f)*s;
                for(int k=0;k<8;k++){
                    var p=V(x+rnd(-.33f,.33f),.173f+.172f*k,19.95f+.24f*k);
                    Candle(p,rnd(.128f,.61f),rnd(.035f,.061f));
                    if(k%3==0)AirCard(haze,p+Y(.37f),3,.928f,j*3+k);
                }
            }
        }
        // An openwork brass aureole sits in front of the existing stained glass.
        var rose=V(0,11.65f,22.69f);
        b.Paint(0xcc9356,Alloy).Ring(rose,4.71f,.039f,Q(90),80,5);
        for(int j=0;j<32;j++){
            float a=j*PI/16;
            var n=V(Sin(a),Cos(a));
            var p=rose+n*4.74f;
            b.Paint(0xd7ac69,Alloy);
            c.Rod(p,p+n*(j%2==0?1.05f:.46f),.092f,.003f,6,false);
            b.Paint(0xffc15d,Light).Orb(p-Z(.054f),.066f,7);
            if(j%2==0)AirCard(haze,p-Z(.15f),3,.834f,j);
        }
        b.PutOn(root,"Паникадила и свечи");
        haze.Finish(root,"Тёплый воздух",O,I,P.Effects);
    }
}
