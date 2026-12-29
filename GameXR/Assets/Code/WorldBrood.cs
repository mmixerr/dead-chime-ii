using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // Alternating ridges around a curved core. The radius runs all the way
    // down to the point, including on the hooks that guard the clutch.
    static void Barb(Block b,Vector3 foot,Vector3 elbow,Vector3 tip,float r,bool ivory=true,int slices=10){
        var c=b.Paint(ivory?0xe1b88a:0x694348,ivory?Bone:Rock);
        int start=c.pos.Count;
        c.Tube(slices,7,t=>Bez(foot,elbow,tip,t),
            t=>r*Pow(1-t,.81f)*(1+.11f*Cos(t*24f)),F,.76f,.084f);
        if(ivory)WeatherBone(c,start,slices);
    }

    static void Sac(Block b,Vector3 p,float w,float h,bool close){
        // Uneven bulb, tight neck and a dark, split carapace. Use the same profile
        // for its ribs and veins so the filaments lie against the membrane.
        float spin=rnd(0,Tau);
        float radius(float t)=>w*Pow(Max(.0001f,Sin(t*PI)),.57f)*(1.23f-.51f*t);
        Vector3 skin(float a,float t,float extra=0){
            float phi=a+.6f*t+.14f*Sin(t*5+spin);
            float pleat=Sin(7*phi+spin+t*7);
            float ridge=Sin(4*phi-3*t+spin)*.069f+.022f*Sin(11*phi+spin-t*8);
            float neck=1-.23f*S(.67f,.99f,t);
            return p+Y(t*h)+Rad(phi,radius(t)*(1+.058f*pleat+ridge)*neck+w*extra);
        }
        // Normalized UVs keep the folds and dark polar caps at the same
        // anatomical landmarks on both small clutches and the central pod.
        bool ancient=w>2;
        var c=b.Paint(ancient?0xb86737:spin<2?0xe2924b:spin<4?0xf49941:0xe37834,Membrane);
        c.Patch(close?26:18,close?16:11,(u,v)=>skin(Tau*u,v),1,1,true);
        int n=close?6:4;
        for(int i=0;i<n;i++){
            float a=spin+Tau*i/n;
            float top=.22f+.26f*Sqr(Sin(a*7));
            if(ancient)top+=.19f*Sqr(Cos(2.7f*a));
            b.Paint(i%2==0?0x613732:0x42343a);
            c.Patch(close?6:3,close?7:4,(u,v)=>{
                float phi=a+(u-.5f)*(Tau/n)*(1-v*v*.97f);
                return skin(phi,.006f+v*top,.046f+.082f*Sin(u*PI)*v);
            },w,h*top);
            c.Tube(close?14:10,5,t=>skin(a+.041f*Sin(14*t+spin),t,.025f),
                t=>w*(.025f+.087f*Pow(Abs(2*t-1),3)));
            // A second, split hood grips the upper pole. Add descending
            // capillaries to the smaller suspended pods as well.
            float hood=.14f+.18f*Sqr(Cos(a*3+spin));
            if(ancient){
                hood+=.113f*Sqr(Sin(a*2.13f));
                b.Paint(0x492c24);
                c.Tube(16,5,t=>skin(a+.25f*Sin(t*7+spin),.12f+.76f*t,.035f),
                    t=>w*(.017f+.018f*Sqr(Cos(t*9+a))));
            }
            b.Paint(i%2==0?0x573b2c:0x44332f);
            c.Patch(4,5,(u,v)=>{
                float phi=a+.22f+(u-.5f)*(Tau/n)*(1-v*.93f)-.15f*v;
                return skin(phi,.975f-v*hood,.046f+.069f*Sin(u*PI)*v);
            },.73f*w,.28f*h);
            b.Paint(0x743c26);
            c.Tube(8,4,t=>skin(a+.62f*t,.68f-.22f*t+.024f*Sin(7*t+spin),.027f),
                t=>w*(.034f-.032f*t));
            if(!close)continue;
            b.Paint(0xd4a37c,Bone);
            c.Tube(8,5,t=>skin(a,t*top,.10f),t=>w*(.066f-.061f*t));
            b.Paint(0x9c4937);
            for(int j=0;j<2;j++){
                float seed=.35f+.32f*j;
                c.Tube(6,4,t=>skin(a+t*.53f,seed+t*.18f+.036f*Sin(t*6),.016f),
                    t=>w*(.024f-.021f*t));
            }
        }
        b.Paint(0x472934).Ball(p+Y(h*.97f),V(.34f*w,.083f*h,.34f*w),8);
        if(close){
            for(int i=0;i<5;i++){
                var a=spin+i*Tau/5;
                var q=skin(a,.86f);
                Barb(b,q,q+Y(.157f*h)+Rad(a,w*.23f),p+Y(h*1.083f)+Rad(a+.52f,w*.33f),w*.12f,false,6);
            }
        }
    }

    void Brood(){
        Shell();
        var support=new Block(relief);
        var c=support.Paint(0x4d2530);
        c.Loft(O,18,1,(v,a,k)=>v+Rad(a,.066f*Sin(6*a+v.y)),
            (0,.743f),(.37f,.698f),(1.42f,.53f),(2.14f,.57f),(2.46f,.48f),
            (3.77f,.56f),(4.5f,.479f),(5.16f,.6f),(6.1f,.66f),(7.7f,.77f),(9,.49f),(10,0));
        for(int i=0;i<7;i++){
            float a=i*Tau/7;
            support.Paint(0xa48670,Bone);
            c.Tube(24,7,t=>Rad(a+t+.26f*Sin(t*12),.533f+.07f*Cos(t*17))+Y(6.76f*t),
                t=>.084f+.039f*Sqr(Sin(t*22)),F,.91f,.08f);
            for(int j=0;j<3;j++){
                var p=Rad(a+.27f*j,.46f)+Y(.54f+j*1.7f);
                var n=Rad(a+.27f*j);
                support.Paint(0x5e3a40);
                c.Ball(p+Y(.57f),V(.22f,.742f,.193f),10,Q(-6,a*Rad2Deg,7));
                c.Curve(p+n*.068f,p+Y(.72f)+n*.359f,p+Y(1.46f)+n*.052f,.14f,.021f,9,6);
                if((j+i)%2==0){
                    support.Paint(0xff9a32,Resin).Ball(p+Y(.39f)+n*.192f,V(.091f,.213f,.091f),8);
                    support.Paint(0xffc05c,Light).Orb(p+Y(.39f)+n*.267f,.034f,6);
                }
            }
            var h=Rad(a,.53f)+Y(5.24f);
            Barb(support,h,h+Rad(a,1.31f)+Y(1.28f),h+Rad(a,1.24f)+Y(3.69f),.31f,i%2==0);
            Barb(support,h+Y(1.44f),h+Rad(a,1.02f)+Y(.72f),h+Rad(a,.77f)-Y(.34f),.249f,false);
        }
        var lamp=new Block(relief);
        c=lamp.Paint(0x583039);
        c.Lathe(O,9,(0,.57f),(.18f,.61f),(.4f,.42f),(.95f,.33f),(1.28f,.42f),(1.67f,.55f),(1.71f,0));
        for(int i=0;i<9;i++){
            var n=Rad(i*Tau/9);
            Barb(lamp,n*.54f,n*.12f+Y(1.36f),n*.52f+Y(1.82f),.158f,i%2==0);
            Barb(lamp,n*.42f+Y(1.42f),n*.78f+Y(1.79f),n*.43f+Y(2.42f+.18f*Sin(i*3)),.12f);
        }
        Sac(lamp,Y(1.33f),.536f,1.08f,true);
        Obstacles(support,lamp);
        Thorax();
        foreach(int s in Both)Nursery(s);
        Maw();
    }

    void Thorax(){
        var b=new Block(kinetic);
        var c=b.Paint(0x39232c);
        c.Tube(48,15,t=>V(.26f*Sin(t*13),12.71f+.77f*Sin(12*t),-21+45*t),t=>.78f+.074f*Sin(180*t),U,1.24f,.22f);
        for(int i=-8;i<=9;i++){
            float z=i*2.5f;
            float y=12.71f+.77f*Sin((z+21)*12/45);
            var p=V(.25f*Sin((z+21)*13/45),y,z);
            b.Paint(0x9c766a,Bone).Ball(p,V(1.21f,1.28f,1.15f),12,Q(8,0,i*17),.77f);
            b.Paint(0x53333a).Ball(p-Y(.68f),V(.86f,.86f,.97f),10);
            Barb(b,p-Y(.79f),p+V(.34f,-1.7f,-.35f),p+V(0,-2.36f,-1.1f),.44f);
            foreach(int s in Both){
                float shift=(i%2==0?.02f:.61f);
                Vector3 curve(float t)=>Bez(p+V(s*.49f,-.11f,0),V(s*6.92f,14.4f,z+.14f),
                    V(s*aisle,6.41f+shift,z-.24f),t);
                b.Paint(i%2==0?0xd4ac86:0xb38776,Bone);
                c.Tube(22,9,curve,t=>.276f+.16f*Sqr(Cos(t*PI))+.023f*Sin(44*t),F,1.21f,.077f);
                var socket=curve(1);
                b.Paint(0x8b6551,Bone).Ball(socket,V(.53f,.54f,.56f),10);
                b.Paint(0x543032).Ring(socket,.51f,.079f,Q(-13,0,21*s),12,5);
                Barb(b,socket,socket+V(-.22f*s,-.69f,.18f),socket+V(-.87f*s,-1.23f,.33f),.39f,true,9);
                b.Paint(0x60404a);
                c.Tube(17,7,t=>curve(t)+Z(.44f)+Y(.19f),t=>.141f+.04f*Cos(25*t));
                c.Tube(18,6,t=>curve(t)-Z(.38f)-Y(.05f),t=>.13f-.056f*t);
                b.Paint(0xf39446,Vein);
                c.Tube(16,4,t=>curve(t)-Z(.387f)-Y(.145f),t=>.023f);
                for(int j=0;j<4;j++){
                    var a=curve(.24f+j*.173f);
                    float age=Sin(i*13.53f+j*7.7f+s);
                    float length=age<-.8f?.46f:1+.16f*age;
                    Barb(b,a,a+V(-.07f*s,-.87f,-.34f)*length,
                        a+V(-.68f*s,-1.46f,-.55f+age*.25f)*length,.218f,j%2==1,8);
                }
                if(i==9)continue;
                b.Paint(0x512632);
                c.Patch(13,5,(u,v)=>curve(u)+V(.24f*s,.24f+1.5f*Sin(PI*v),2.52f*v),10,2.52f);
                if((i+8)%3==1){
                    var q=V(s*(5.2f+.86f*Cos(i*2)),7.84f+rnd(0,1.13f),z+.85f);
                    float h=rnd(1.6f,2.4f);
                    if(q.z<16)b.Group(Hang(q+Y(.92f*h)));
                    Sac(b,q,h*.27f,h,false);
                    b.Group(0);
                    for(int j=0;j<5;j++){
                        var a=curve(.38f+.09f*j);
                        b.Paint(0xb59074,Bone).Curve(q+Y(.92f*h),q+Y(3.34f),a,.047f,.013f,7,4);
                    }
                }
            }
        }
        b.PutOn(root,"Грудная клетка");
    }

    void Nursery(int s){
        var b=new Block(relief);
        var c=b.c;
        for(int i=0;i<8;i++){
            float z=-17.5f+i*5;
            bool tunnel=Abs(z)<5;
            c.At(V((tunnel?16.61f:13.98f)*s,0,z),Q(0,90*s));
            for(int j=0;j<5;j++){
                float x=(j-2)*1.02f;
                b.Paint(j%2==0?0x492532:0x56303a);
                c.Tube(18,8,t=>V(x+.24f*Sin(t*17+j),t*13,.29f-.62f*t),
                    t=>.54f+.14f*Cos(t*21+j),F,.73f,.16f);
            }
            foreach(int edge in Both){
                float x=edge*2.17f;
                var foot=V(x,.02f,-.07f);
                var top=V(edge*.14f,8.86f,-1.63f);
                b.Paint(0xac8c78,Bone);
                c.Tube(18,8,t=>Bez(foot,V(edge*2.69f,8.12f,-.14f),top,t),
                    t=>.218f+.058f*Sin(23*t),F,.84f,.13f);
                for(int j=0;j<5;j++){
                    var p=V(x,3.98f+j, -.39f);
                    Barb(b,p,p+V(edge*.17f,.52f,-.94f),p+V(-edge*.66f,1.49f,-1.53f),.25f,j%2==1,7);
                }
                b.Paint(0x8e6959,Bone);
                c.Curve(V(x,6.4f,-.22f),V(x,10.8f,-4.58f),V(.43f*edge,7.67f,-5.47f),.45f,.34f,17,7);
                if(i!=7){
                    b.Paint(0x53333a);
                    c.Patch(12,5,(u,v)=>V(x+v*.78f,8.16f+2.14f*Sin(u*PI),-u*5.74f),7,.8f);
                }
            }
            if(tunnel){
                b.Paint(0x140e1b).Ball(V(0,1.53f,-.14f),V(1.81f,2.39f,.21f),12);
                // The old straight teeth ended in thin air. Seat each root in
                // the dark upper gum and stagger the gaps over the spawn vent.
                b.Paint(0x613337);
                c.Tube(14,7,t=>V((t-.5f)*3.86f,3.18f+.38f*Sin(t*PI),-.46f),
                    t=>.18f+.035f*Sin(t*23));
                foreach(int edge in Both){
                    var gum=V(edge*1.91f,.05f,-.27f);
                    c.Curve(gum,gum+V(.13f*edge,2.1f,-.23f),V(edge*1.74f,3.32f,-.46f),.23f,.27f,10,7);
                }
                for(int j=-4;j<=4;j++){
                    float x=j*.375f;
                    float rootY=3.18f+.38f*Cos(x*.81f);
                    float gap=.29f+.84f*Sqr(Sin(j*2.35f+z));
                    Barb(b,V(x,rootY,-.46f),V(x+.12f*Sin(j),1.41f,-.66f),
                        V(x*.88f,gap,-.54f),.13f,j%3!=0);
                }
            }else{
                for(int j=0;j<3;j++){
                    var p=V((j-1)*1.18f,rnd(.48f,1.73f),.11f);
                    float h=rnd(1.33f,2.33f);
                    Sac(b,p,.53f,h,j==1);
                    b.Paint(0x915e4c);
                    c.Curve(p+Y(h),p+Y(h+.82f),p+V(.27f,4.2f,-.47f),.084f,.032f,8,5);
                }
            }
            var a=V(rnd(-.62f,.62f),4.13f,-.74f);
            Sac(b,a,1.03f,3.34f,true);
            for(int j=0;j<8;j++){
                var q=V(2.28f*Cos(j*2.4f),9.33f,-rnd(.43f,2.94f));
                b.Paint(0xb39472,Bone);
                c.Curve(a+Y(3.21f),a+Y(4.53f),q,.041f,.016f,8,4);
            }
            b.Paint(0x673136);
            c.Tube(13,7,t=>V(.38f*Sin(13*t),6.93f+2.42f*Sin(PI*t),-5.67f*t),t=>.33f+.09f*Sin(22*t));
        }
        c.At();
        foreach(int k in Both){
            for(int i=0;i<3;i++){
                var p=V((13.74f+i*1.01f)*s,.3f,k*5.44f);
                b.Paint(0x86453a).Ball(p+Y(2.26f),V(.57f,3.2f,.47f),11);
                Sac(b,p+Y(4),.553f,rnd(1.62f,3.3f),false);
            }
        }
        b.PutOn(root,"Кладка и сухожилия",gallery:hall);
    }

    void Maw(){
        var b=new Block(relief);
        var c=b.c;
        // A great egg suspended in a pair of articulated jaws. Negative space
        // below the fangs leaves the entire approach to the portal readable.
        var heart=V(0,8.52f,22.64f);
        b.Paint(0x29121d).Ball(heart,V(7.43f,8.77f,1.42f),24);
        Sac(b,heart-Y(3.79f),2.33f,7.86f,true);
        for(int i=0;i<36;i++){
            float a=Tau*i/36;
            var n=V(Sin(a),Cos(a));
            var h=V(Cos(a),-Sin(a));
            var p=heart+V(n.x*5.36f,n.y*5.46f,-.55f);
            var q=heart+V(n.x*3.93f,n.y*4.77f,-1.13f);
            var t=q-n*rnd(.59f,1.74f)-Z(.71f);
            b.Paint(0x713538);
            c.Ball(p,V(.74f,1.62f,.72f),10,Q(0,0,-a*Rad2Deg));
            b.Paint(0xae8065,Bone);
            c.Ball(q,V(.44f,.646f,.532f),9,Q(0,0,-a*Rad2Deg));
            Barb(b,q,q-n*.35f-Z(1.33f)+h*.47f,t,.34f);
            Barb(b,p,p+n*1.41f-Z(1.92f),p+n*2.52f+h*.83f-Z(.38f),.36f,false);
            var socket=p-Z(.73f);
            b.Paint(0xf89749,Resin).Ball(socket,V(.153f,.371f,.13f),8,Q(0,0,-a*Rad2Deg));
            b.Paint(0x933e32).Curve(socket,q-Z(.85f),t+n*.49f,.107f,.025f,8,5);
            b.Paint(0x643343).Curve(p,heart+n*7.71f-Z(1.81f),heart+n*10+Z(.41f),.25f,.53f);
        }
        foreach(int s in Both){
            for(int j=0;j<3;j++){
                var foot=V(s*(5.58f+.62f*j),2.7f,21.22f);
                var elbow=V(s*6.86f,6.19f+j*.56f,19.01f);
                var tip=V(s*(.55f+j*1.34f),4.6f+j*2.14f,20.33f);
                Barb(b,foot,elbow,tip,.72f,j==0,22);
                for(int k=0;k<8;k++){
                    var t=Bez(foot,elbow,tip,k*.093f+.13f);
                    Barb(b,t,t+V(-s*.41f,.59f,-.73f),t+V(-s*1.31f,.31f,-.48f),.212f,j!=0,8);
                }
            }
            for(int i=0;i<8;i++){
                var a=V(s*(8.17f+i*.78f),0,18.51f);
                b.Paint(0x622930).Ball(a+Y(4.61f),V(.63f,5.1f,.72f),10);
                Sac(b,a,rnd(.34f,.48f),rnd(.83f,1.93f),i%2==0);
                if(i%2==0)Sac(b,a+Y(rnd(2.6f,3.8f)),.8f,2.77f,true);
                Barb(b,a+Y(6.76f),a+V(-.31f*s,8.66f,-3.22f),a+V(-2.41f*s,11.67f,-4.76f),.827f);
            }
            for(int j=0;j<4;j++){
                var p=V(s*8.15f,0,18.42f+j*1.54f);
                b.Paint(0x4c2631);
                c.Tube(15,9,t=>p+V(.34f*s*Sin(t*12),t*12,-.57f*t),t=>.658f-.21f*t);
                Barb(b,p+Y(3.52f),p+V(-1.19f*s,5.41f,-.34f),p+V(-1.53f*s,9.71f,0),.43f);
            }
        }
        for(int j=0;j<38;j++){
            float h=rnd(.51f,1.82f);
            var p=V(rnd(-6.9f,6.9f),-.14f,rnd(20.7f,22.49f));
            Sac(b,p,h*.384f,h,j%5==0);
        }
        b.PutOn(root,"Зев матки");
        b=new Block(relief);
        c=b.c;
        c.At(Z(-1.19f));
        for(int j=-13;j<=13;j++){
            var p=V(j*1.02f,0,-20.82f);
            b.Paint(0x53242b);
            c.Tube(19,8,t=>p+V(.54f*Sin(t*11+j),t*14,t*.3f),t=>.57f+.111f*Sin(t*31+j),F,.86f,.1f);
            if(Abs(j)>3){
                Sac(b,p+Y(rnd(.24f,1.82f)),.57f,rnd(1.92f,3.14f),j%3==0);
                Barb(b,p+Y(4.31f),p+Y(5.77f)+Z(1.74f),p+V(-Sign(j)*1.41f,9.72f,2.61f),.384f);
            }
        }
        b.Paint(0x1e1621).Ball(V(0,3.24f,-20.47f),V(3.47f,5.11f,.29f),20);
        foreach(int s in Both){
            for(int j=0;j<8;j++){
                var a=V(s*(3.52f+.28f*j),.27f,-20.46f);
                var t=V(s*(.071f+.18f*j),7.89f+.49f*j,-19.94f);
                var q=V(s*(4.39f+.32f*j),6.2f+.25f*j,-19.28f);
                Barb(b,a,q,t,.346f,j%3==0,20);
                if(j!=0)continue;
                for(int k=0;k<10;k++){
                    var h=Bez(a,q,t,.089f*k+.047f);
                    Barb(b,h,h+V(-s*.68f,-.49f,.52f),h+V(-s*1.11f,-1.31f,.09f),.194f);
                }
            }
            for(int j=0;j<4;j++){
                var eye=V(s*(1.12f+.843f*j),9.62f+.84f*j,-19.77f);
                b.Paint(0x341e24).Ball(eye,V(.77f,.91f,.93f),12);
                b.Paint(0xe98e36,Resin).Ball(eye+Z(.68f),V(.52f,.643f,.51f),13);
                b.Paint(0x231821).Ball(eye+Z(1.11f),V(.099f,.41f,.114f),9);
            }
        }
        b.PutOn(root,"Слепые врата");
    }
}
