using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public static partial class Beast
{
    const int Blue=0x5b6d84, Skin=0x758398, Deep=0x313d52, Bone=0xd6c6b1, Pale=0xf6e8cd, Shadow=0x968679, Brass=0xcd8a42;
    static void Spike(Carve b,Vector3 start,Vector3 ctrl,Vector3 tip,float width,int n=14){
        b.Tube(n,12,t=>Bez(start,ctrl,tip,t),
            t=>width*Pow(1-t,.87f)*(1+.058f*Sin(t*44)),F,.89f,.093f);
    }
    static void Muscle(Carve b,Vector3 from,Vector3 ctrl,Vector3 to,float w,float h,int n=16,Vector3 along=default){
        b.Tube(n,16,t=>Bez(from,ctrl,to,t),
            t=>w*Pow(Abs(Sin(PI*t)),.54f)*(1+.043f*Sin(t*8)),along==default?F:along,h/w,.022f);
    }
    // A convex owl-like cranium, tapering to the cutting edge of the beak.
    static float Beak(float x,float y){
        float keel=Exp(-x*x*15);
        return .522f-.57f*x*x-.29f*y*y+.128f*keel+Clamp(-y,0,.96f)*(.23f+.178f*keel);
    }
    static Vector3 Face(Vector2 v,float relief=0)=>V(v.x,v.y,Beak(v.x,v.y)+relief);
    static Vector3 Face(float x,float y,float relief=0)=>V(x,y,Beak(x,y)+relief);
    public static Transform Mask(Transform anchor){
        var b=new Carve();
        b.M(P.skin,Deep);
        b.Ball(V(0,.026f,-.076f),V(.651f,.577f,.586f),36);
        b.M(P.skin,0x242932);
        b.Ball(V(0,-.256f,.068f),V(.427f,.351f,.412f),28);
        foreach(int s in Both){
            b.M(P.skin,0x596275);
            Muscle(b,V(s*.3f,.26f,-.09f),V(s*.62f,.32f,-.245f),V(s*.82f,.83f,-.54f),.135f,.16f);
            b.M(P.iron,0x91806b);
            Spike(b,V(s*.55f,.49f,-.31f),V(s*.84f,.72f,-.54f),V(s*.91f,.926f,-.75f),.086f);
            for(int i=0;i<5;i++){
                float h=.13f-i*.099f;
                b.M(P.skin,i%2==0?Blue:Deep);
                Spike(b,V(s*.39f,h,-.14f),V(s*.707f,h-.044f,-.095f),V(s*(.718f+.046f*i),h-.178f,-.347f),.129f);
                b.M(P.tooth,0xa58460);
                Spike(b,V(s*.272f,-.353f,.237f-.068f*i),V(s*.368f,-.488f,.197f-.062f*i),V(s*.311f,-.628f+.023f*i,.26f-.065f*i),.071f);
            }
        }
        // Facial planes. A separate orbital rim sweeps into the temples, leaving two inset sockets.
        b.M(P.ivory,Bone);
        b.Patch(46,27,(u,v)=>{
           float y=Lerp(-.856f,.625f,v);
           float x=(u-.5f)*2*(.032f+.206f*Ease(v*1.55f)+.077f*Ease((v-.67f)*6));
           return Face(x,y,.012f*Sin(29*u+v*1.65f)*v-.023f*Pow(Abs(2*u-1),3));
        },.66f,1.66f);
        foreach(int s in Both){
            b.M(P.ink);
            b.Ball(V(.374f*s,.008f,.351f),V(.213f,.232f,.104f),22,Q(0,23*s,-21*s),.93f);
            Vector3 socket(float a,float f){
                float x=.404f+.151f*Cos(a),y=.005f+.204f*Sin(a)+.082f*Cos(a);
                float yend=.041f+.462f*Sin(a)+.14f*Cos(a);
                float xend=.411f+.286f*Cos(a);
                return Face(s*Lerp(x,xend,f),Lerp(y,yend,f),Lerp(-.055f,.012f,f)+.046f*Sin(f*PI));
            }
            b.M(P.ivory,0xc0ad96);
            b.Patch(40,8,(u,v)=>socket(u*Tau,v),1.23f,.27f,true);
            b.M(P.ivory,0x998874);
            b.Tube(35,6,t=>socket(t*Tau,.07f),t=>.019f);
            b.M(P.ink);
            b.Ball(V(s*.399f,.006f,.437f),V(.055f,.101f,.017f),13,Q(0,s*21,-s*16));
            b.M(P.coal,0xcf420d);
            b.Ball(V(s*.399f,.006f,.448f),V(.013f,.064f,.015f),12,Q(0,23*s,-s*19));
            b.M(P.ivory,Pale);
            b.Patch(26,11,(u,v)=>{
                float x=.035f+.785f*u;
                float y=.282f+.218f*u+.093f*Sin(PI*u)+(.264f-.103f*u)*v-.043f*Cos(15*u)*v;
                return Face(x*s,y,.121f*Sin(v*PI)-u*u*.14f);
            },.96f,.32f);
            b.M(P.ivory,0xe4cdb0);
            b.Tube(24,12,t=>Face(s*(.155f+t*.559f),.143f+.26f*t+.075f*Sin(PI*t),.048f-.064f*t*t),t=>.084f-.035f*t);
            b.M(P.tooth,0xf2e5d7);
            Spike(b,Face(s*.501f,.464f,-.087f),V(s*.816f,.5f,-.03f),V(s*.91f,.756f,-.328f),.136f);
            Spike(b,Face(s*.443f,.546f,-.056f),V(s*.568f,.623f,.213f),V(s*.62f,.84f,.016f),.103f);
            for(int k=0;k<4;k++){
                float x=.64f-.033f*k,y=.164f-.108f*k;
                b.M(P.ivory,k%2==1?0x97857b:0xc9b9a2);
                Spike(b,Face(x*s,y,-.066f),V(s*(x+.138f),y-.07f,.146f),V((.74f-.04f*k)*s,y-.236f,-.096f),.097f-.005f*k);
            }
            b.M(P.ivory,Bone);
            // Long cheek blades flanking the central beak.
            b.Tube(23,13,t=>Face(s*(.564f-.44f*t),-.065f-.61f*t,.012f),
                t=>.098f*(1-S(.57f,1.04f,t)),F,.715f,.103f);
            b.M(P.tooth,Pale);
            b.Tube(21,8,t=>Face(s*(.27f-.211f*t),-.051f-.798f*t,.014f),
                t=>.046f*(1-t),F,.82f,.057f);
            for(int k=0;k<22;k++){
                int part=k%3;
                float x=part==0?rnd(.1f,.57f):part==1?rnd(.18f,.31f):rnd(.36f,.56f);
                float y=part==0?rnd(.434f,.56f):part==1?rnd(-.445f,.22f):rnd(-.31f,-.21f);
                float len=rnd(.064f,.178f),turn=rnd(-.3f,.72f);
                b.M(P.ink);
                b.Tube(6,5,t=>Face(s*(x-len*turn*t+.012f*Cos(13*t)),y-t*len,.024f),t=>(1-t)*.0065f);
            }
        }
        // The life behind the mask leaks out through three vertical cuts.
        for(int i=-1;i<=1;i++){
            float mid=.01f-.04f*Abs(i);
            float len=i==0?.93f:.774f;
            Vector3 slit(float t,float d){
                float y=mid+(t-.5f)*len;
                float x=i*(.105f+.057f*(t-.35f));
                return Face(x,y,d);
            }
            b.M(P.ink);
            b.Tube(19,12,t=>slit(t,.022f),t=>.052f*Pow(Abs(Sin(PI*t)),.81f),F,.59f);
            b.M(P.eye,0xff6008);
            b.Tube(15,9,t=>slit(.095f+.825f*t,.055f),t=>.024f*Abs(Sin(PI*t)),F,1.16f);
            b.M(P.eye,0xffbe47);
            b.Tube(11,7,t=>slit(.26f+.436f*t,.084f),t=>.009f*Abs(Sin(PI*t)));
        }
        b.M(P.ivory,0xffe7c2);
        b.Tube(13,9,t=>Face(0,-.356f-.52f*t,.011f),t=>.046f*(1-t));
        b.M(P.ivory,0xc6bbaa);
        Spike(b,V(0,.45f,.34f),V(0,.773f,.553f),V(0,.733f,.331f),.121f);
        return b.Finish(anchor,"Лик Морока");
    }
    public static Transform ChimeBell(Transform tr){
        var b=new Carve();
        b.M(P.copper,0xb67430);
        b.Lathe(O,42,(-.41f,.447f),(-.388f,.438f),(-.343f,.4f),(-.298f,.361f),(-.24f,.337f),(-.08f,.289f),(.026f,.253f),(.104f,.204f),(.124f,.139f),(.16f,.067f),(.16f,0));
        b.M(P.gold,0xe9a455);
        foreach(var p in new[]{(-.406f,.445f),(-.377f,.428f),(-.256f,.349f),(-.223f,.339f),(-.062f,.293f),(.087f,.225f),(.135f,.14f)})
            b.Ring(Y(p.Item1),p.Item2,.014f,I,37,8);
        b.M(P.bell,0xff8505);
        b.Rod(Y(-.407f),Y(-.383f),.391f,.388f,32);
        b.Ring(Y(-.346f),.406f,.008f,I,36,6);
        b.Ring(Y(-.047f),.288f,.009f,I,36,6);
        b.M(P.trim,0xefaf4b);
        b.Ring(Y(.216f),.092f,.032f,Q(90),22,8);
        b.Rod(Y(-.303f),Y(-.492f),.045f,.058f,12);
        b.Orb(Y(-.508f),.087f,14);
        for(int j=0;j<20;j++){
            float a=j*PI*.1f;
            b.Orb(Rad(a,.313f)-Y(.131f),.026f,7);
            b.Rod(Rad(a,.337f)-Y(.214f),Rad(a-.098f,.299f)-Y(.056f),.008f,.007f,5,false);
            b.Rod(Rad(a,.337f)-Y(.214f),Rad(a+.098f,.299f)-Y(.056f),.008f,.007f,5,false);
        }
        b.M(P.iron,0xbb7c36);
        b.Ring(V(0,-.093f,-.031f),.568f,.06f,Q(90),48,8);
        b.M(P.gold,0xfec473);
        b.Ring(V(0,-.093f,.028f),.588f,.012f,Q(90),48,6);
        b.Ring(V(0,-.093f,.021f),.516f,.011f,Q(90),48,6);
        for(int i=0;i<12;i++)
            b.Orb(V(.555f*Sin(i*PI/6),.555f*Cos(i*PI/6)-.093f,.031f),.024f,7);
        return b.Finish(tr,"Медный набат");
    }
    public static Transform Torso(Transform parent){
        var b=new Carve();
        b.M(P.skin,Blue);
        b.Loft(O,58,1,(v,a,k)=>{
           v.z+=.058f*Cos(a*14)*Sin(v.y*3);
           return v;
        },(-1.725f,.0002f,.0003f,-1.029f),(-1.67f,.42f,.39f,-1.02f),(-1.41f,.84f,.67f,-.89f),(-1.16f,.915f,.72f,-.645f),(-.86f,.872f,.827f,-.317f),(-.56f,.995f,.921f,-.24f),(-.12f,1.31f,.897f,.017f),(.21f,1.433f,.882f,.09f),(.53f,1.332f,.789f,.04f),(.75f,.91f,.64f,.02f),(.866f,.49f,.527f,.246f),(.975f,.12f,.25f,.41f));
        b.M(P.skin,Skin);
        b.Ball(V(0,.39f,.761f),V(.718f,.672f,.92f),26,Q(-21));
        // Pectorals, ribs, trapezius, spinal keels and chains.
        for(int i=0;i<8;i++){
            float v=i/7f;
            Vector3 p=V(0,.681f+.25f*Sin(v*PI)-1.9f*v,-.47f-1.024f*v);
            b.M(P.skin,Deep);
            b.Ball(p,V(.238f,.199f,.217f),16,Q(-41));
            foreach(int s in Both){
                Vector3 basePoint=p+V(s*.041f,.021f,-.161f);
                Vector3 tip=basePoint+V(s*(.299f+.22f*Sin(v*PI)),.193f,.177f+.012f*i);
                b.M(P.iron,0x697280);
                b.Tube(10,9,t=>Bez(basePoint,basePoint+V(s*.273f,-.138f,-.064f),tip,t),t=>.084f*(1-.745f*t),U,.67f);
                b.M(P.skin,Skin);
                b.Tube(10,8,t=>Bez(p+V(.117f*s,-.043f,-.088f),p+V(s*.361f,-.116f,-.093f),tip,t),t=>.062f*(1-.65f*t),U,.79f);
            }
            b.M(P.iron,Shadow);
            Spike(b,p,p+V(0,.17f,-.26f),p+V(0,.28f,-.47f),.117f,9);
        }
        foreach(int s in Both){
            b.M(P.skin,Skin);
            b.Ball(V(s*.655f,.16f,.747f),V(.761f,.474f,.44f),26,Q(-12,18*s,10*s),.93f);
            Muscle(b,V(s*.26f,.386f,.706f),V(s*1.14f,.857f,.785f),V(s*1.654f,.307f,.118f),.31f,.303f,22);
            Muscle(b,V(s*.126f,.55f,-.068f),V(s*.704f,1.083f,-.18f),V(s*1.587f,.361f,.041f),.371f,.46f,23);
            Muscle(b,V(s*.816f,.476f,-.389f),V(s*1.38f,-.02f,-.735f),V(s*.48f,-1.19f,-.853f),.46f,.394f);
            for(int j=0;j<4;j++){
                float y=-.114f-.173f*j+.035f*Sin(j+.62f*s),z=.475f-.132f*j,x=1.255f-.059f*j;
                b.M(P.skin,j%2==0?0x687388:Blue);
                Muscle(b,V(s*x,y+.151f,z-.673f),V(s*(x-.046f),y-.134f+.036f*Sin(j*1.6f),z+.454f),V((.141f+.084f*j)*s,y-.404f-j*.051f,z+.396f-j*.04f),.136f+j*.013f,.181f-j*.007f);
                Muscle(b,V(s*.021f,y,z+.276f),V(s*.28f,y-.147f,z+.39f),V(s*.43f,y-.19f,z+.317f),.148f,.137f);
            }
            b.M(P.skin,Deep);
            for(int j=0;j<9;j++){
                Vector3 a=V(.25f*s,.48f-j*.066f,1.076f),p=V(s*1.23f,.31f-.043f*j,.733f);
                b.Curve(a,V(.796f*s,.69f-.087f*j,1.292f-j*.013f),p,.015f,.007f,16,5);
            }
            b.M(P.gold,0xc17b35);
            b.Chain(V(1.34f*s,.72f,.484f),V(.96f*s,.061f,1.35f),V(.07f*s,-.135f,1.277f),15,.071f,.021f);
            b.M(P.copper,0xb47c49);
            b.Chain(V(1.34f*s,.691f,.397f),V(1.26f*s,.48f,-1.08f),V(0,.458f,-.785f),18,.066f,.02f);
            b.M(P.skin,Blue);
            for(int j=0;j<4;j++){
                Vector3 p=V(s*(.732f+j*.212f),.658f-.028f*j,-.29f);
                b.M(P.skin,j%2==0?Skin:Blue);
                Spike(b,p,p+V(s*.32f,.433f,-.07f),p+V(.31f*s,.53f-.033f*j,-.41f),.184f);
                b.M(P.iron,0xae9b81);
                Spike(b,p+V(s*.154f,.258f,-.1f),p+V(s*.337f,.49f,-.136f),p+V(.36f*s,.59f-.034f*j,-.48f),.071f);
            }
        }
        b.M(P.copper,0xbb7d43);
        b.Ring(V(0,-.139f,1.26f),.111f,.032f,Q(0,0,90));
        // The chains once pinned the guardian below the transept. A broken
        // shackle is still on each forearm and the cord survives at the waist.
        b.M(P.black,0x948a87);
        b.Loft(O,45,1,(v,a,k)=>v+Y(.042f*Sin(a*3)),(-1.305f,.924f,.846f,-.667f),(-1.241f,.942f,.841f,-.534f),(-1.101f,.959f,.914f,-.47f),(-.964f,.968f,.924f,-.374f),(-.944f,.916f,.824f,-.369f));
        for(int i=0;i<2;i++){
            b.M(P.copper,0xb08f65);
            b.Tube(43,7,t=>{
                float a=Tau*t;
                return V((.94f+.034f*i)*Sin(a),-1.255f+.284f*i+.042f*Sin(a*3),(-.561f+.178f*i)+(.86f+.077f*i)*Cos(a));
            },t=>.022f);
        }
        for(int i=0;i<19;i++){
            float a=(i-.27f)*Tau/19;
            var stud=V(.96f*Sin(a),-1.105f+.042f*Sin(a*3),-.436f+.919f*Cos(a));
            b.M(P.copper,i%2==0?0xc99b61:0xa78a71);
            b.Orb(stud,.043f,7);
        }
        for(int i=-3;i<=3;i++){
            float k=i*.137f;
            float len=(.638f+.41f*Abs(Cos(i*2.081f)))*(1-.68f*Abs(k));
            b.M(P.rag,i%3==0?0x725359:i%2==0?0x373c4d:0x7d4237);
            b.Patch(13,11,(u,v)=>{
                float phi=u*Tau;
                float torn=v*v*v*(.167f*Pow(Abs(Sin(1.7f*phi+4.1f*i)),4)+.038f*Cos(15*u*PI));
                float lateral=(u-.5f)*(.18f-.062f*v);
                return V(k*(1-.116f*v)+lateral+.039f*v*Sin(i+v*5),-1.14f-v*len+torn,
                      .296f+.061f*Cos(i*2.771f)-k*k*.55f+.041f*Cos(phi+v)+.073f*Sin(v*7+i)*v-.268f*v);
            },.31f,len);
        }
        foreach(int s in Both){
            b.M(P.iron,0xddb675);
            b.Chain(V(0,-1.103f,.538f),V(.65f*s,-1.913f,.49f),V(.87f*s,-1.07f,-.167f),14,.057f,.018f);
            b.M(P.copper,0x9c7755);
            b.Chain(V(.056f*s,-1.157f,.514f),V(.541f*s,-1.588f,.552f),V(.748f*s,-.965f,.204f),11,.046f,.013f);
            b.M(P.iron,0x8e8477);
            Spike(b,V(s*.464f,-1.006f,.382f),V(s*.536f,-1.276f,.677f),V(s*.482f,-1.549f,.604f),.081f);
        }
        b.M(P.iron,0x9b8064).Rod(V(0,-1.15f,-1.36f),V(0,-1.15f,-1.79f),.334f,.208f,8);
        b.M(P.copper,0xb3935d).Ring(V(0,-1.15f,-1.798f),.191f,.02f,Q(90),16);
        b.M(P.gold,0xc17f40).Ring(V(0,-1.306f,-1.848f),.126f,.029f,Q(90),18);
        for(int i=-4;i<=4;i++){
            // Ragged remnants of a processional train at the base of the spine.
            float k=i*.186f;
            float length=(.855f+.274f*Abs(Sin(10.31f*i+.917f)))*(1-.428f*Abs(k));
            b.M(P.rag,i%3==0?0x644652:0x49393d);
            b.Patch(18,9,(u,v)=>{
                float phi=u*Tau;
                float rag=v*v*v*(.219f*Pow(Abs(Sin(2.07f*phi+4.4f*i)),4)+.047f*Cos(25*u)+.033f*Sin(16*phi));
                return V(k*(1-.114f*v)+(u-.5f)*(.272f-.122f*v)+.067f*Sin(1.7f*i+4.3f*v)*v,
                    -1.178f-v*length+rag,-1.449f+.491f*k*k+.043f*Cos(phi-v)-.39f*v-.155f*Sin(v*PI)+.121f*Sin(v*5.2f+i*1.41f)*v);
            },.31f,length);
        }
        foreach(int s in Both){
            b.M(P.copper,0xbf8749);
            b.Chain(V(0,-1.25f,-1.699f),V(.751f*s,-1.86f,-1.746f),V(s*1.01f,-1.076f,-.638f),16,.066f,.019f);
            b.M(P.iron,0x987c62);
            b.Chain(V(.19f*s,-1.16f,-1.694f),V(.736f*s,-1.277f,-1.625f),V(.973f*s,-1.113f,-.642f),14,.049f,.016f);
        }
        b.M(P.iron,0x8d7852).Rod(V(0,-1.121f,.3f),V(0,-1.121f,.562f),.223f,.176f,12);
        b.M(P.trim,0xb58952).Ring(V(0,-1.121f,.557f),.172f,.019f,Q(90),18);
        for(int j=0;j<8;j++){
            float a=j*PI*.25f;
            var p=V(0,-1.121f,.577f);
            b.Rod(p,p+V(.126f*Cos(a),.126f*Sin(a),.008f),.024f,.005f,5);
        }
        b.M(P.copper,0xb98d4e).Ring(V(0,-1.329f,.56f),.094f,.026f,Q(90),20);
        return b.Finish(parent,"Грудная клетка");
    }
    public static Transform Arm(Transform tr,int side){
        var b=new Carve();
        int s=side;
        b.M(P.skin,Blue);
        b.Loft(O,28,1,(v,a,j)=>v+Rad(a,.011f*Sin(a*11+v.y*1.3f)),(-1.761f,.21f,.31f),(-1.61f,.338f,.346f,-.03f),(-1.31f,.329f,.31f),(-.92f,.438f,.432f),(-.59f,.457f,.481f),(-.28f,.49f,.51f),(-.08f,.5f,.554f),(.24f,.341f,.315f),(.43f,.014f));
        b.M(P.skin,0x697b95);
        b.Ball(V(.08f*s,-.094f,.022f),V(.552f,.6f,.584f),26,Q(31,8*s,8*s));
        b.M(P.skin,Skin);
        Muscle(b,V(.023f*s,-.12f,.29f),V(s*.247f,-.839f,.575f),V(0,-1.52f,.196f),.33f,.284f,22);
        Muscle(b,V(s*.319f,-.094f,-.214f),V(s*.381f,-.71f,-.243f),V(.174f*s,-1.37f,-.094f),.276f,.259f,22);
        Muscle(b,V(-s*.141f,-.243f,-.241f),V(-s*.124f,-.991f,-.468f),V(.014f*s,-1.556f,-.2f),.332f,.236f,22);
        Muscle(b,V(-s*.185f,-.276f,.095f),V(-s*.484f,-.796f,.187f),V(-s*.13f,-1.44f,.054f),.199f,.236f);
        for(int i=0;i<5;i++){
            float t=i/4f;
            b.M(P.skin,i%2==0?0x8293ab:Deep);
            b.Curve(V(s*(.097f+t*.3f),-.38f,.34f-.11f*t),V(s*(.23f+t*.5f),-.819f,.734f-.4f*t),V(s*.108f,-1.45f,.229f-.13f*t),.013f,.004f,17,5);
            Vector3 d=V(s*(.407f+.038f*i),.218f-i*.108f,-.07f);
            b.M(P.skin,0x535e75);
            Spike(b,d,d+V(s*.27f,.364f,-.16f),d+V(s*(.178f+i*.049f),.458f-i*.074f,-.446f),.129f);
        }
        return b.Finish(tr,"Дельтовидная мышца");
    }
    public static Transform Radius(Transform tr,int s){
        var b=new Carve();
        b.M(P.skin,Blue);
        b.Loft(O,36,.94f,(v,a,j)=>v+Rad(a,.02f*Sin(a*11+v.y*2)),(-1.89f,.211f,.22f),(-1.677f,.282f,.281f),(-1.46f,.272f,.26f),(-1.243f,.304f,.301f),(-.826f,.41f,.399f),(-.446f,.445f,.471f),(-.276f,.434f,.464f),(-.058f,.341f,.36f),(.178f,.296f,.31f),(.32f,.052f));
        b.M(P.skin,0x707e93);
        Muscle(b,V(0,-.068f,.239f),V(.251f*s,-.543f,.538f),V(.102f*s,-1.81f,.162f),.213f,.219f,21);
        Muscle(b,V(.21f*s,.022f,.082f),V(s*.48f,-.457f,.041f),V(s*.2f,-1.708f,.106f),.223f,.29f,20);
        Muscle(b,V(-s*.117f,.146f,-.038f),V(-s*.493f,-.59f,-.194f),V(-s*.16f,-1.593f,-.116f),.203f,.28f);
        b.M(P.skin,Deep);
        Spike(b,V(0,-.05f,-.17f),V(.082f*s,.201f,-.596f),V(.03f*s,.6f,-.82f),.278f);
        for(int i=0;i<6;i++){
            float t=i/5f;
            b.M(P.skin,i%2==0?0x78849e:Deep);
            b.Curve(V(s*(-.26f+.52f*t),-.45f,.38f),V(s*(-.46f+.889f*t),-.896f,.55f),V(s*(-.159f+.322f*t),-1.792f,.203f),.036f,.013f,15,7);
            Vector3 d=V(s*(.34f-t*.11f),-.248f-1.162f*t,-.192f);
            b.M(P.skin,0x424B5E);
            Spike(b,d,d+V(s*.34f,.038f,-.279f),d+V(s*(.46f-.2f*t),.566f-.163f*t,-.649f+t*.17f),.179f-.061f*t);
            b.M(P.iron,Bone);
            Spike(b,d+V(s*.238f,.083f,-.217f),d+V(.418f*s,.267f,-.489f),d+V(s*(.51f-.2f*t),.616f-.16f*t,-.722f+.17f*t),.088f-.042f*t);
        }
        // Thick broken manacles above the wrist.
        b.M(P.iron,0x877666);
        b.Loft(O,36,.976f,(v,a,k)=>v+Y(.038f*Cos(a)+.03f*s*Sin(a)),
            (-1.677f,.282f,.299f),(-1.635f,.339f,.348f),(-1.397f,.365f,.4f),(-1.331f,.377f,.393f),(-1.322f,.321f,.33f));
        foreach(float g in new[]{0f,1f}){
            b.M(P.copper,0xb07c45);
            b.Tube(32,7,t=>V((.349f+g*.029f)*Sin(Tau*t),-1.616f+g*.259f+.038f*Cos(Tau*t)+.03f*s*Sin(Tau*t),(.354f+.051f*g)*Cos(Tau*t)),t=>.018f);
        }
        for(int j=0;j<12;j++){
            float a=j*PI/6;
            b.M(P.trim,0xb98955).Orb(V(.365f*Sin(a),-1.48f+.038f*Cos(a)+.03f*s*Sin(a),.381f*Cos(a)),.03f,7);
        }
        b.M(P.iron,0xac9f87).Ring(V(s*.361f,-1.502f,.162f),.147f,.034f,Q(60,64,15*s),22);
        b.M(P.copper,0x80552f);
        for(int i=0;i<2;i++)b.Ring(Y(-1.46f+i*.103f),.299f+.007f*i,.036f,Q(-12,0,5*s),24,7);
        b.M(P.iron,0x988369).Chain(V(-.206f*s,-1.4f,.21f),V(-.49f*s,-1.83f,.27f),V(-.27f*s,-1.675f,-.092f),6,.044f,.017f);
        return b.Finish(tr,"Костяные шпоры");
    }
    public static Transform Palm(Transform tr,int s,bool hind=false){
        var b=new Carve();
        b.M(P.skin,Blue);
        b.Ball(V(0,-.062f,.146f),V(.484f,.227f,.478f),24,Q(15));
        b.Ball(V(0,.053f,-.042f),V(.294f,.281f,.33f),19);
        int start=hind?-1:-2;
        for(int i=start;i<=2;i++){
            float x=i*.213f*s,dx=i*.135f*s;
            bool thumb=i==-2;
            Vector3 a=V(x*.564f,-.122f,.224f),m=V(x+dx*.38f,-.102f,.585f-.068f*i*i);
            Vector3 e=V(x+dx,-.245f,.846f-.076f*i*i);
            Vector3 o=V(x+dx*1.53f,-.483f,1.113f-.093f*i*i);
            if(thumb){m.z=.113f;e.z=.245f;e.x-=.056f*s;o.z=.311f;o.x-=.046f*s;}
            b.M(P.skin,Skin);
            b.Tube(15,10,t=>Bez(V(x*.195f,.184f,-.16f),V(x*.84f,.182f,.249f),m,t),t=>.019f+.046f*t);
            b.M(P.skin,Blue);
            b.Tube(19,11,t=>Bez(a,2*m-(a+e)*.5f,e,t),t=>.136f-.035f*t+.009f*Sin(t*12));
            b.Ball(m,V(.135f,.14f,.144f),14);
            b.Ball(e,V(.116f,.13f,.13f),12);
            b.M(P.iron,Bone);
            Spike(b,e+Y(.028f),e+V(dx*.44f,.003f,.18f),o,.117f);
            b.M(P.tooth,0xdebc86);
            Spike(b,Bez(e+Y(.028f),e+V(dx*.44f,.003f,.18f),o,.33f),o+V(0,.15f,.025f),o,.072f);
        }
        var palm=b.Finish(tr,hind?"Лапа":"Когти");
        if(hind)palm.localScale=Vector3.one*.81f;
        return palm;
    }
    public static Transform Haunch(Transform tr,int s,bool low){
        var b=new Carve();
        b.M(P.skin,Blue);
        if(!low){
            b.Ball(Y(-.437f),V(.538f,.836f,.617f),23,Q(0,0,7*s));
            b.M(P.skin,Skin);
            Muscle(b,V(.24f*s,.041f,.131f),V(.62f*s,-.578f,.23f),V(.189f*s,-1.21f,.133f),.29f,.331f);
            Muscle(b,V(0,-.011f,.35f),V(-.15f*s,-.55f,.542f),V(-.058f*s,-1.174f,.145f),.33f,.24f);
            b.M(P.skin,Deep);
            b.Ball(V(0,-1.16f,0),V(.334f,.38f,.33f),18);
        }else{
            b.Lathe(O,24,(-1.24f,.241f),(-1.06f,.251f),(-.74f,.289f),(-.42f,.349f),(-.127f,.31f),(.066f,.19f));
            b.M(P.skin,Skin);
            Muscle(b,V(.12f*s,-.088f,-.103f),V(.12f*s,-.553f,-.357f),V(0,-1.096f,-.183f),.218f,.29f);
            b.M(P.iron,Shadow);
            Spike(b,V(.19f*s,-.185f,.028f),V(.52f*s,.013f,.217f),V(.488f*s,.401f,.28f),.14f);
        }
        return b.Finish(tr,low?"Голень":"Бедро");
    }
}
