using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // Hard, individually tinted faces and a slanting shoulder below the point.
    // The local frame can be upright, leaning, or inverted for pendant ice.
    static void Shard(Block b,Vector3 foot,Vector3 tip,float r,int tint=0x9fdaff,int sides=6){
        Vector3 axis=tip-foot;
        var q=Quaternion.FromToRotation(U,axis.normalized);
        float start=rnd(0,Tau),cap=rnd(.54f,.84f);
        var center=foot+axis*cap;
        var point=tip+q*Rad(start,.39f*r);
        Vector3 ring(int j){
            float phi=Tau*(j%sides)/sides;
            return q*Rad(start+phi,r*(.927f+.071f*Sin(phi*3+start)));
        }
        Vector3 shoulder(int j){
            float phi=Tau*(j%sides)/sides;
            return center+ring(j)*.76f+axis*(.073f*Cos(phi)+.035f*Sin(2*phi+start));
        }
        for(int j=0;j<sides;j++){
            var a=foot+ring(j);
            var d=foot+ring(j+1);
            var v=shoulder(j);
            var w=shoulder(j+1);
            int first=b.c.pos.Count;
            b.Paint(j%3==0?0x6da6de:tint,Ice).Face(a,d,w,v);
            // Old ice is darker at the root and cloudy around a broken edge.
            Stain(b.c,first,.59f,.69f,.79f);
            Stain(b.c,first+1,.63f,.73f,.86f);
            b.Paint(j%3==1?0xe9fdff:tint,Ice).Face(v,w,point);
        }
    }

    static void Fringe(Block b,Vector3 a,Vector3 d,int count,float length,float width){
        for(int j=0;j<count;j++){
            var p=VL(a,d,(j+rnd(.08f,.92f))/count)+Z(rnd(-.073f,.073f));
            var h=length*(.19f+.81f*Sqr(rnd()));
            Shard(b,p,p-Y(h)+X(rnd(-.06f,.06f)),width*rnd(.48f,1.12f),0xb8e6ff,5);
        }
    }

    void Glacier(){
        Shell();
        var support=new Block(relief);
        var c=support.Paint(0x465b89);
        c.Lathe(O,8,(0,.81f),(.17f,.81f),(.34f,.69f),(.88f,.72f),(1.17f,.58f),
            (5.66f,.53f),(6.22f,.72f),(6.44f,.83f),(7.7f,.63f),(12f,.4f),(14f,0));
        foreach(float y in new[]{.29f,1.06f,5.75f,6.35f}){
            float r=y>6?.86f:y>1?.66f:.76f;
            support.Paint(0x91acc7,Alloy).Lathe(Y(y),8,(-.13f,r-.073f),(-.036f,r),(.028f,r),(.093f,r-.052f));
            support.Paint(0x6ed6ff,Vein).Ring(Y(y),r,.022f,I,8,4);
        }
        for(int j=0;j<8;j++){
            var n=Rad((j+.5f)*PI/4);
            var p=n*.547f;
            float h=j==5?2.54f:(j%2==0?5.8f:4.63f)+.41f*Sin(j*3.77f);
            Shard(support,p+Y(.24f),p+Y(h),.185f,0x86b9e8);
            Shard(support,n*.62f+Y(6.32f),n*1.72f+Y(8.3f+j%3),.38f);
            support.Paint(0xbce9ff,Ice).Rod(n*.565f+Y(5.68f),n*.66f+Y(3.21f),.142f,.008f,5,false);
            var t=n*.68f+Y(1.43f);
            support.Paint(0xb79e75,Alloy).Ball(t,V(.106f,.354f,.106f),6);
            bool damaged=j==2||j==5;
            support.Paint(damaged?0x32527c:0x369cee,damaged?Ice:Light)
                .Ball(t+n*.053f,V(.077f,damaged?.136f:.225f,.077f),6);
        }
        var lamp=new Block(relief);
        c=lamp.Paint(0x58789c);
        c.Lathe(O,8,(0,.626f),(.17f,.626f),(.34f,.46f),(.73f,.29f),(1.19f,.32f),(1.51f,.57f),(1.64f,.56f),(1.68f,0));
        for(int j=0;j<8;j++){
            var n=Rad(j*PI/4);
            Shard(lamp,n*.45f+Y(.17f),n*.37f+Y(1.37f),.124f);
            Shard(lamp,n*.41f+Y(1.36f),n*.62f+Y(j%2==0?2.36f:1.97f),.131f,0xb6f8ff);
        }
        foreach(float y in new[]{.16f,1.55f})lamp.Paint(0xe4c89e,Alloy).Ring(Y(y),.599f,.041f,I,16,6);
        lamp.Paint(0x429cf1,Light).Ball(Y(1.72f),V(.42f,.11f,.42f),12);
        Obstacles(support,lamp);
        IceVault();
        Astrolabes();
        for(int s=-1;s<=1;s+=2)IceGallery(s);
        Throne();
    }

    void IceVault(){
        var b=new Block(relief);
        var c=b.c;
        for(int i=-4;i<=4;i++){
            float z=i*5;
            foreach(int s in Both){
                // Crystal arch voussoirs share an inner bevel with a thin lit seam.
                Vector3 curve(float u,float r,float dz){
                    var a=Arc(7.7f+r,10.33f+r,u);
                    return V(a.x*s,6.52f+a.y,z+dz);
                }
                for(int j=0;j<14;j++){
                    float a=j/14f,d=(j+.992f)/14;
                    b.Paint((j+i)%3==0?0x8ab4dd:0x406097,Ice);
                    var p=curve(a,-.42f,0);var q=curve(d,-.42f,0);
                    foreach(int edge in Both){
                        var t=curve(a,0,edge*.49f);var v=curve(d,0,edge*.49f);
                        c.Face(p,q,v,t);
                        c.Face(t,v,curve(d,.62f,.35f*edge),curve(a,.62f,.35f*edge));
                    }
                    if(j%2==0){
                        Shard(b,p,p+V(-.22f*s,-rnd(.41f,1.98f),.12f),.16f);
                    }
                }
                b.Paint(0x84e8ff,Vein).Tube(24,5,t=>curve(t,-.441f,0),t=>.027f);
                if(i==4)continue;
                b.Paint(0x354771);
                c.Patch(18,6,(u,v)=>curve(u,.64f+.22f*Sin(v*PI),v*5),15,5);
                foreach(int dir in Both){
                    c.Tube(19,5,t=>curve(t,.36f,2.5f+dir*2.5f*(1-t)),t=>.17f);
                }
                b.Paint(0x698db1,Ice);
                c.Tube(12,6,t=>V(s*aisle,6.57f+4.19f*Sin(PI*t),z+5*t),t=>.31f);
                Fringe(b,V(aisle*s,10.4f,z+1.93f),V(aisle*s,10.4f,z+3.06f),9,2.24f,.117f);
            }
            Shard(b,V(0,17.4f,z),V(0,i%2==0?13.5f:14.42f,z),.64f,0xb4e3fd);
            b.Paint(0xb4d5e9,Alloy).Ring(V(0,16.52f,z),.58f,.072f,I,8,6);
        }
        b.PutOn(root,"Замковые кристаллы");
    }

    static void FrostRune(Block b,Vector3 at,float len,float halfWidth){
        // A two-pronged rune cut into each slab, with an inset diamond at the hilt.
        var c=b.Paint(0x80e6ff,Vein);
        var head=at+Y(len);
        c.Rod(at,head,.027f,.017f,5,false);
        foreach(int s in Both){
            var v=X(s*halfWidth);
            c.Rod(at+Y(len*.66f),head+v,.026f,.014f,5,false);
            c.Rod(at+Y(len*.35f),at+Y(len*.52f)+v*.62f,.018f,.012f,5,false);
            c.Rod(at+Y(len*.35f),at+Y(len*.18f)+v*.62f,.018f,.012f,5,false);
            c.Rod(at,at+Y(len*.18f)+v*.62f,.018f,.012f,5,false);
        }
    }

    void IceGallery(int s){
        var b=new Block(relief);
        var c=b.c;
        foreach(float z in new[]{-17.76f,-12.56f,-7.5f,-2.5f,2.5f,7.5f,12.5f}){
            bool tunnel=Abs(z)<5;
            c.At(V((tunnel?16.61f:13.98f)*s,0,z),Q(0,90*s));
            b.Paint(0x354664).Box(V(0,6,.25f),V(5.1f,12,.54f));
            b.Paint(0x4793e3,Sky);
            c.Rect(V(0,7.3f,-.044f),X(1.94f),Y(4.93f));
            for(int j=-3;j<=3;j++){
                float h=5.1f+Abs(j)*1.46f;
                float start=tunnel&&Abs(j)<3?3.56f:.07f;
                Shard(b,V(j*.613f,start,-.09f),V(j*.65f,h,-.14f),.304f,0x79afd1);
            }
            b.Paint(0x6284ac,Ice);
            foreach(int k in Both){
                var p=X(k*2.28f);
                c.Lathe(p,6,(0,.28f),(1.2f,.21f),(6.22f,.25f),(7.23f,.58f),(8.2f,.39f),(12,.09f));
                Shard(b,p+Y(5),p+V(-k*1.09f,12.48f,-.86f),.38f);
                Shard(b,p+Y(6.8f),p+V(-k*.67f,4.55f,-.69f),.165f);
            }
            b.Paint(0xb6ccde,Alloy);
            Arch(c,V(0,7.95f,-.47f),2.2f,4.62f,.14f,3.8f);
            b.Paint(0x80d6fc,Vein);
            Arch(c,V(0,7.95f,-.494f),2.0f,4.27f,.044f);
            b.Paint(0x3c5170);
            c.Box(V(0,13.94f,-.42f),V(5.2f,3.45f,1.23f));
            Fringe(b,V(-2.44f,12.38f,-.79f),V(2.44f,12.38f,-.79f),31,2.32f,.133f);
            if(tunnel){
                // The spawn grilles stay behind the vent outlets.
                b.Paint(0x182338).Box(V(0,1.72f,-.32f),V(3.6f,3.46f,.09f));
                for(int i=-4;i<=4;i++)b.Paint(0x84a8be,Alloy).Rod(V(.36f*i,0,-.418f),V(.36f*i,3.53f,-.418f),.046f,.06f,6,false);
                foreach(int edge in Both){
                    b.Paint(0x4c5c71,Alloy).Box(V(edge*1.737f,1.76f,-.466f),V(.159f,3.52f,.196f));
                    c.Box(V(0,edge>0?2.16f:.259f,-.497f),V(3.5f,.113f,.102f));
                }
                b.Paint(0x95b5d4,Ice).Box(V(0,3.61f,-.36f),V(4,.26f,.49f));
                Fringe(b,V(-1.9f,3.63f,-.58f),V(1.9f,3.63f,-.58f),17,1.13f,.106f);
            }else{
                // Vaulted sarcophagus with a recumbent sword and heraldic crest.
                b.Paint(0x314973).Box(V(0,1.95f,-.27f),V(1.89f,3.89f,.21f));
                foreach(int k in Both){
                    b.Paint(0xd0c3a9,Alloy).Beam(V(k*.85f,.1f,-.39f),V(k*.85f,3.75f,-.39f),.07f);
                    c.Beam(V(k*.85f,3.75f,-.39f),V(0,4.42f,-.39f),.078f);
                }
                if(Abs(z)>8f||s<0)Fissure(b,z*s);
                FrostRune(b,V(0,.37f,-.423f),2.8f,.55f);
                b.Paint(0x92d6ff,Ice).Ball(V(0,3.52f,-.39f),V(.242f,.35f,.131f),8);
            }
            b.Paint(0x4c7094).Box(V(0,11.91f,-.07f),V(5.12f,.3f,1.47f));
            for(int j=-2;j<=2;j++){
                Shard(b,V(j*1.02f,12.04f,-.59f),V(j*.96f,rnd(15,18),-1.11f),.49f);
            }
        }
        c.At();
        foreach(int k in Both){
            var p=V(s*14.75f,0,k*5.13f);
            b.Paint(0x5f8bb7,Ice);
            c.Box(p+Y(4.49f),V(3.32f,9,.36f));
            for(int j=-2;j<=2;j++){
                var a=p+V(j*.65f,6.3f,-.31f*k);
                Shard(b,a,a+V(j*.37f,6.1f,-k*1.09f),.394f);
                Shard(b,a,a-Y(rnd(1.3f,2.7f)),.34f);
            }
        }
        b.PutOn(root,"Галерея королей",gallery:hall);
    }

    void Throne(){
        var b=new Block(relief);
        var c=b.c;
        // A royal diadem around a luminous, suspended snow crystal. Deep blue
        // gaps separate the gold silhouette, prismatic points and the rear wall.
        foreach(int s in Both){
            c.At(V(10.79f*s,0,18.19f));
            b.Paint(0x465686);
            c.Box(V(0,4,.09f),V(6.64f,8,.27f));
            for(int j=-2;j<=2;j++){
                float h=6.9f+.65f*Cos(j*1.72f)+rnd(0,2);
                Shard(b,V(j*1.16f,0,.09f),V(j*1.21f,h,-.33f),.544f,0x679acf);
                Shard(b,V(j*1.16f,6,.09f),V(j*1.2f,14.7f+h*.28f,-1.1f),.62f);
                FrostRune(b,V(j*1.16f,.97f,-.5f),2.7f,.36f);
            }
            c.At(V(8.06f*s,0,21.03f),Q(0,90*s));
            for(int j=-2;j<=2;j++){
                var foot=V(j*1.3f,0,.206f);
                Shard(b,foot,foot+V(j*.37f,11.76f,-1.19f),.61f);
            }
        }
        c.At();
        b.Paint(0x607a99);
        for(int j=0;j<8;j++){
            c.Box(V(0,j*.184f+.09f,22.17f+j*.212f),V(14.86f,.188f,4.22f-j*.42f));
        }
        var center=V(0,10.48f,23.59f);
        b.Paint(0x598fec,Sky).Rod(center,center+Z(.23f),6.43f,6.43f,72);
        b.Paint(0x33416f);
        c.Ring(center,6.51f,.35f,Q(90),72,7);
        b.Paint(0xc9be93,Alloy);
        c.Ring(center-Z(.31f),6.28f,.069f,Q(90),72,6);
        for(int i=0;i<36;i++){
            float a=Tau*i/36;
            Vector3 n=V(Sin(a),Cos(a));
            var p=center+n*6.28f-Z(.32f);
            b.Paint(0xdac597,Alloy).Rod(p,p-n*(i%3==0?.47f:.23f),.058f,.003f,5,false);
        }
        var mid=center-Z(.91f);
        for(int j=0;j<6;j++){
            float a=j*PI/3;
            var n=V(Sin(a),Cos(a));
            var u=V(Cos(a),-Sin(a));
            var t=mid+n*4.74f;
            Shard(b,mid+n*.68f,t,.424f,0xc0eaff);
            b.Paint(0x273b63,Alloy).Rod(mid+n*.86f-Z(.45f),t-Z(.09f),.133f,.023f,6);
            b.Paint(0x83dfff,Light).Rod(mid+n*.86f-Z(.586f),t-Z(.123f),.038f,.008f,5,false);
            foreach(int s in Both){
                for(int i=0;i<3;i++){
                    var start=mid+n*(1.34f+.78f*i);
                    var end=start+n*(1.04f-i*.11f)+u*(s*(1.17f-i*.22f));
                    Shard(b,start,end,.194f,0xe3fbff);
                    b.Paint(0x485680,Alloy).Rod(start-Z(.224f),end-Z(.078f),.071f,.015f,6,false);
                }
            }
        }
        b.Paint(0xe1bb85,Alloy).Ring(mid-Z(.38f),.98f,.122f,Q(90),6,7);
        b.Paint(0x6deaff,Light).Ball(mid-Z(.36f),V(.7f,.94f,.65f),8);
        foreach(int s in Both){
            for(int j=0;j<7;j++){
                float x=(3.51f+.49f*j)*s;
                float h=7.6f+6.6f*Sqr(Sin(j*.64f+.37f))+j*.44f;
                var p=V(x,.41f,21.36f-j*.11f);
                var t=V(x*1.25f,h,21.96f);
                Shard(b,p,t,.74f,0x7db4d7);
                b.Paint(0xcdb37b,Alloy).Rod(p-Z(.68f),t-Z(.17f),.104f,.021f,6);
                if(j%2==0){
                    var a=p+Y(2.84f)-Z(.78f);
                    Shard(b,a,a+V(s*.53f,2.1f,.11f),.26f);
                }
            }
            b.Paint(0xd1b47e,Alloy);
            c.Curve(V(0,3.98f,20.78f),V(s*3.1f,3.98f,20.44f),V(s*5,10.8f,20.5f),.17f,.065f,21,7);
            c.Curve(V(0,3.59f,20.78f),V(s*3.1f,3.59f,20.44f),V(s*5,10.8f,20.5f),.077f,.011f,21,7);
        }
        for(int j=-4;j<=4;j++){
            float h=4.21f+2.84f*Pow(1-Abs(j)*.25f,3)+.36f*(j%2==0?1:0);
            Shard(b,V(j*.56f,1.21f,22.44f),V(j*.78f,h,22.79f),.42f,0xa7d7f0);
        }
        b.Paint(0x344263);
        c.Box(V(0,1.88f,21.85f),V(2.55f,.974f,1.63f));
        b.Paint(0xcaddf1,Ice).Box(V(0,2.38f,21.82f),V(2.88f,.232f,1.86f));
        foreach(int s in Both){
            Shard(b,V(s*1.19f,1.37f,21.17f),V(s*1.48f,3.86f,21.19f),.339f);
            b.Paint(0xd6b474,Alloy).Rod(V(s*1.27f,2.82f,21.13f),V(s*1.27f,2.82f,22.54f),.134f);
        }
        b.PutOn(root,"Диадема Измора");
        b=new Block(relief);
        c=b.c;
        c.At(V(0,0,-21.64f),Q(0,180));
        for(int j=-10;j<=10;j++){
            float x=j*1.23f;
            Shard(b,V(x,0,.1f),V(x*1.11f,14.2f+3.46f*Cos(j*1.42f),-.65f),.71f,0x6ea5d3);
            if(Abs(j)>=4)FrostRune(b,V(x,1.13f,-.61f),3.7f,.413f);
        }
        b.Paint(0x29354d);
        for(int j=-8;j<=8;j++){
            float x=j*.443f;
            float top=10.4f-4.3f*Sqr(x/3.6f);
            c.Box(V(x,top*.5f,-.63f),V(.42f,top,.123f));
        }
        for(int j=0;j<3;j++){
            b.Paint(j==1?0x7ed9fd:0xadccf2,j==1?Vein:Ice);
            Arch(c,V(0,6.2f,-.757f),3.84f+.27f*j,4.63f+.52f*j,j==1?.033f:.176f,6.2f);
        }
        foreach(int s in Both){
            FrostRune(b,V(s*1.39f,1,-.742f),6.36f,1.1f);
            Shard(b,V(s*4.7f,.02f,-.26f),V(s*5.2f,11.8f,-.98f),.543f);
        }
        b.PutOn(root,"Врата последней зимы");
    }
}
