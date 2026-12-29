using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public static class Armour
{
    const int Dark=0x9ca5af, Char=0x737880, Edge=0xc9bdac, Pewter=0xa3937a,
              Brass=0xc59553, Pale=0xf6d190, Hide=0x936b52;
    public static void Band(Carve b,Vector3 c,float w,float d,float thickness,float rake=0,int n=32,float dip=0){
        b.Grid(n,6,(i,j)=>{
            float a=Tau*i/n,t=Tau*j/6;
            return c+V((w+thickness*Cos(t))*Sin(a),rake*Cos(a)+dip*Cos(2*a)+thickness*Sin(t),(d+thickness*Cos(t))*Cos(a));
        },(w+d)*PI,Tau*thickness,true,true);
    }
    static void Stars(Carve b,Vector3 c,float w,float d,int amount=14,float r=.006f,float slope=0){
        b.M(P.gold,Brass);
        for(int i=0;i<amount;i++){
            float a=(i+.5f)*Tau/amount;
            b.Orb(c+V(Sin(a)*w,slope*Cos(a),Cos(a)*d),r,6);
        }
    }
    public static Transform Helmet(Transform tr){
        var b=new Carve();
        // Blackened sallet under a sweeping Kastenbrust brow.
        b.M(P.black,0x6a6867);
        b.Lathe(O,20,(-.17f,.119f,.113f),(-.035f,.124f,.113f),(.07f,.13f,.124f),(.18f,.084f,.064f));
        b.M(P.steel,0xafbac5);
        b.Loft(O,48,1,(v,a,k)=>{
           v.y+=.037f*Cos(a)*S(.12f,-.062f,v.y);
           v.z-=.051f*S(.015f,-.063f,v.y)*Pow(Max(0,-Cos(a)),2);
           return v;
        },(-.061f,.15f,.174f,-.003f),(-.053f,.154f,.171f,-.003f),(-.044f,.15f,.165f),(.023f,.143f,.149f),(.085f,.141f,.144f),(.143f,.126f,.139f),(.187f,.091f,.1f),(.211f,.051f,.059f),(.22f,.002f,.003f));
        b.M(P.silver,Pewter);
        Band(b,Y(.079f),.146f,.153f,.005f);
        Band(b,Y(.066f),.145f,.152f,.0031f);
        Band(b,V(0,-.059f,-.023f),.153f,.199f,.0056f,.035f);
        b.M(P.iron,0x89857e);
        b.Loft(O,36,.94f,(v,a,k)=>{
           v.y-=.036f*Cos(a);
           v.z+=Pow(Max(0,Cos(a)),8)*.04f;
           return v;
        },(-.096f,.121f,.137f),(-.069f,.146f,.145f),(-.028f,.155f,.152f),(.006f,.154f,.17f),(.012f,.136f,.15f));
        b.M(P.ink);
        b.Patch(32,3,(u,v)=>{
           var a=(u-.5f)*2.76f;
           return V(.15f*Sin(a),.017f+.034f*v-.024f*Cos(a),.173f*Cos(a)+.018f*Pow(Cos(a),4));
        },.45f,.04f);
        b.M(P.steel,0xbcc6cf);
        b.Patch(32,5,(u,v)=>{
           var a=(u-.5f)*3.42f;
           return V((.17f-.023f*v)*Sin(a),.059f+.047f*v-.026f*Cos(a),(.204f-.044f*v)*Cos(a));
        },.5f,.07f);
        b.M(P.silver,Pewter);
        b.Tube(26,6,u=>{var a=(u-.5f)*3.41f;return V(.17f*Sin(a),.059f-.026f*Cos(a),.204f*Cos(a));},u=>.006f);
        for(int k=-1;k<=1;k++){
            b.M(k==0?P.steel:P.silver,k==0?0xfffffd:0x9f907c);
            b.Tube(28,7,t=>{
                float a=Lerp(-.04f,3.83f,t);
                return V(k*.015f,.075f+.153f*Sin(a),.15f*Cos(a)-.047f*S(3,3.83f,a));
            },t=>k==0?.014f:.0038f,Rt,k==0?1.13f:1);
        }
        foreach(int s in Both){
            b.M(P.copper,Brass);
            b.Rod(V(s*.14f,.061f,.018f),V(s*.17f,.061f,.018f),.036f,.029f,16);
            b.M(P.gold,0xecc17e).Orb(V(s*.176f,.061f,.018f),.016f,12);
            b.M(P.silver,Pewter);
            for(int j=0;j<4;j++)b.Orb(V(s*(.139f-j*.009f),.07f,.061f+.022f*j),.006f,7);
            b.M(P.ink);
            for(int i=0;i<5;i++){
                float a=.27f+i*.133f;
                b.Ball(V(s*.153f*Sin(a),-.061f,.166f*Cos(a)+.047f*Pow(Cos(a),8)),V(.004f,.016f,.007f),8,Q(-21,a*Rad2Deg*s));
            }
        }
        Stars(b,Y(.045f),.147f,.157f,20,.0048f);
        // Narrow nasal rib and engraved brass laurel, with a coal-dark slit.
        b.M(P.steel,0xafbdca);
        b.Loft(O,12,.72f,null,(-.086f,.006f,.009f,.196f),(-.057f,.014f,.019f,.208f),(.029f,.013f,.02f,.201f),(.066f,.021f,.02f,.177f),(.106f,.009f,.013f,.145f));
        b.M(P.silver,0xe2c895).Curve(V(0,.075f,.188f),V(0,-.013f,.234f),V(0,-.066f,.222f),.0046f,.0018f,16,5);
        b.M(P.gold,Brass).Orb(V(0,.055f,.204f),.009f,10);
        foreach(int s in Both){
            b.M(P.coal,0x9a4016);
            b.Ball(V(s*.054f,.012f,.18f),V(.021f,.0027f,.003f),12,Q(0,27*s,6*s));
            for(int j=0;j<5;j++){
                float a=.123f+j*.212f;
                b.M(P.trim,0xb79866);
                b.Tube(10,5,t=>{
                    float r=a+t*.19f,f=.196f-.028f*t;
                    return V(s*(.168f-.014f*t)*Sin(r),.063f+.032f*t-.025f*Cos(r),f*Cos(r)+.006f);
                },t=>.0006f+.0026f*Sin(PI*t));
            }
        }
        return b.Finish(tr,"Салад");
    }
    public static Transform Torso(Transform parent){
        var b=new Carve();
        b.M(P.black);
        b.Lathe(O,24,(-.045f,.196f,.132f),(.22f,.22f,.155f),(.39f,.294f,.17f),(.475f,.237f,.139f),(.545f,.114f,.101f));
        for(int j=0;j<4;j++){
            float y=.008f+j*.059f,w=.22f+j*.008f,d=.157f+j*.007f;
            b.M(P.steel,j%2==0?0xa9aea9:0x989d9a);
            b.Loft(Y(y),30,1,(v,a,k)=>v-Y(.024f*Cos(2*a)),(-.02f,w,d),(0,w+.011f,d+.01f),(.02f,w+.006f,d),(.087f,w-.005f,d));
            b.M(P.silver,0xa18d71);Band(b,Y(y),w+.012f,d+.008f,.004f,0,30,-.024f);
        }
        b.M(P.steel,0xc0c1ba);
        b.Loft(O,72,.92f,(v,a,i)=>{
            v.y-=.073f*Cos(2*a)*S(.4f,.11f,v.y);
            v.z+=.021f*Cos(a)*Pow(Abs(Cos(a)),11);
            v+=Rad(a,Cos(a*24)*.0043f);
            return v;
        },(.158f,.24f,.183f),(.179f,.25f,.19f),(.277f,.275f,.195f,.009f),(.353f,.296f,.192f,.005f),(.431f,.297f,.153f),(.493f,.244f,.141f),(.527f,.148f,.111f));
        b.M(P.silver,0x887d70);
        Band(b,Y(.18f),.257f,.21f,.005f,0,48,-.073f);
        b.M(P.silver,Edge);
        b.Curve(V(0,.1f,.211f),V(0,.326f,.25f),V(0,.498f,.145f),.007f,.009f);
        foreach(int s in Both){
            for(int j=0;j<3;j++){
                float a=.042f+j*.046f;
                b.M(j==0?P.gold:P.iron,j==0?Brass:0x887b6a);
                b.Curve(V(s*a,.114f+j*.035f,.21f),V(s*(a+.11f),.274f,.245f),V(s*(.26f+j*.017f),.46f,.078f),.006f,.009f);
            }
            b.M(P.leather,0xc29d80);
            b.Curve(V(s*.211f,.466f,-.166f),V(s*.237f,.606f,0),V(s*.212f,.427f,.159f),.027f,.03f);
            b.M(P.trim,Brass).Box(V(s*.226f,.415f,.149f),V(.074f,.067f,.026f),Q(-18,37*s,-9*s));
        }
        b.M(P.steel,0xb1b1b1);
        b.Lathe(Y(.477f),38,(0,.24f,.195f),(.021f,.23f,.192f),(.054f,.192f,.16f),(.108f,.174f,.145f),(.142f,.17f,.14f));
        b.M(P.silver,Pewter);
        Band(b,Y(.582f),.179f,.15f,.006f);
        // Scarf folds and double fastening chain.
        for(int i=0;i<4;i++){
            b.M(P.cloth,i%2==0?0xba6a69:0xa87264);
            b.Tube(36,9,t=>{
                float a=t*Tau;
                return V((.242f+.016f*i)*Sin(a),.525f-.019f*i-.056f*Cos(a)+.031f*Sin(a+i*.41f),(.211f+i*.006f)*Cos(a)-.033f);
            },t=>.037f+.008f*Sin(6*Tau*t+i));
        }
        foreach(int s in Both){
            b.M(P.trim,Brass).Rod(V(s*.223f,.481f,.135f),V(s*.223f,.481f,.183f),.046f,.05f,18);
            b.M(P.gold,0xf5c679).Ring(V(s*.223f,.481f,.178f),.044f,.008f,Q(90),16);
            b.M(P.coal,0x641102).Orb(V(s*.223f,.481f,.184f),.019f,9);
        }
        b.M(P.trim,0xb18648);
        b.Chain(V(-.211f,.485f,.19f),V(0,.241f,.293f),V(.211f,.485f,.19f),21,.011f,.0031f);
        return b.Finish(parent,"Кираса");
    }
    public static Transform Belt(Transform parent){
        var b=new Carve();
        b.M(P.black,0x968e89);
        b.Lathe(O,28,(-.15f,.231f,.138f),(-.08f,.245f,.161f),(.14f,.208f,.151f));
        b.M(P.leather,0xf9dfc2);
        b.Lathe(O,30,(.017f,.243f,.183f),(.044f,.247f,.187f),(.138f,.235f,.168f));
        b.M(P.copper,Brass);
        Band(b,Y(.025f),.246f,.186f,.005f);
        Band(b,Y(.134f),.239f,.173f,.005f);
        Stars(b,Y(.078f),.245f,.184f,23,.007f);
        b.M(P.trim,0xb98c58).Box(V(0,.079f,.182f),V(.134f,.104f,.041f));
        b.M(P.iron).Box(V(0,.079f,.206f),V(.106f,.078f,.018f));
        b.M(P.gold,0xe3bb75).Ring(V(0,.079f,.223f),.032f,.005f,Q(90),12);
        foreach(int s in Both){
            for(int j=0;j<2;j++){
                float a=s*(1.9f+j*.69f);
                Vector3 p=Rad(a,.225f)*.96f;
                b.M(P.leather,0xd1ae8d);
                b.Ball(p,V(.069f,.083f,.043f),12,Q(0,a*Rad2Deg),.42f);
                b.M(P.trim,Brass);
                b.Orb(p+Rad(a,.046f),.011f,9);
            }
            b.M(P.leather).Box(V(s*.227f,.082f,-.06f),V(.045f,.161f,.063f),Q(0,14*s));
        }
        for(int i=0;i<7;i++){
            Vector3 p=V(.269f,.07f,.118f-i*.04f);
            b.M(P.scar,0xb74036).Rod(p-Y(.064f),p+Y(.043f),.018f,-1,8);
            b.M(P.gold,0xd9a457).Rod(p+Y(.027f),p+Y(.052f),.02f,-1,10);
            b.M(P.leather,0xba9265);
            b.Rod(p-Y(.034f),p-Y(.004f),.021f,-1,8);
        }
        // Cinch the shortened barrel into the angled leather frog on the hip.
        var grip=V(.275f,.044f,-.062f);
        var spin=Q(63,164,-19);
        var pivot=grip+spin*V(0,.068f,.152f);
        b.M(P.leather,0xac8468);
        b.Beam(V(.257f,.081f,-.112f),pivot+spin*X(.051f),.036f,.012f);
        b.Beam(V(.233f,.067f,-.037f),pivot-spin*X(.05f),.032f,.012f);
        b.At(pivot,spin*Q(90));
        b.Loft(O,24,.75f,null,(-.041f,.076f,.068f),(-.036f,.079f,.069f),(.043f,.078f,.072f),(.047f,.076f,.07f));
        b.M(P.trim,Brass);
        Band(b,Y(-.034f),.08f,.072f,.003f);
        Band(b,Y(.039f),.08f,.073f,.003f);
        b.M(P.copper,Pale);
        b.Box(V(-.078f,0,0),V(.009f,.056f,.062f));
        b.M(P.iron);
        b.Box(V(-.085f,0,0),V(.007f,.036f,.042f));
        b.At();
        return b.Finish(parent,"Пояс и патроны");
    }
    public static Transform Arm(Transform tr,int side){
        int s=side;
        var b=new Carve();
        b.M(P.black);
        b.Ball(V(0,-.17f,0),V(.099f,.23f,.096f),14);
        b.M(P.steel,0xafbdc6);
        b.Lathe(O,22,(-.369f,.084f),(-.301f,.092f),(-.28f,.106f),(-.16f,.127f),(-.051f,.115f));
        for(int i=0;i<4;i++){
            float r=.119f+.014f*i,y=-.21f+.055f*i;
            b.M(P.steel,i%2==0?0x949eac:0x9ca5b5);
            b.Loft(Y(y),24,1,(v,a,j)=>v+Y(.018f*Cos(a*2)),(-.012f,r,r*1.12f),(.002f,r+.004f,r*1.12f+.006f),(.069f,r-.008f,r*1.07f));
            b.M(P.silver,i%2==0?0xafa596:0x6e6258);
            Band(b,Y(y),r+.004f,r*1.12f,.0046f,0,24,.018f);
            b.M(P.gold,Brass);
            foreach(int k in Both)b.Orb(V(r*.72f*s,y+.025f,r*.78f*k),.007f,7);
        }
        var c=V(s*.033f,0,0);
        b.M(P.steel,0xb7bdca);
        b.Loft(c,65,.93f,(v,a,i)=>{
            v+=Rad(a,.005f*Cos(a*16));
            v.y-=.03f*Sin(a)*s+.018f*Cos(a*2);
            return v;
        },(-.082f,.167f,.20f),(-.056f,.172f,.204f),(.002f,.169f,.207f),(.069f,.15f,.186f),(.118f,.103f,.125f),(.143f,.053f,.066f),(.152f,.0005f));
        b.M(P.silver,Edge);
        b.Tube(43,7,t=>{
            float a=t*Tau;
            return c+V(.17f*Sin(a),-.075f-.03f*Sin(a)*s-.018f*Cos(2*a),.207f*Cos(a));
        },t=>.007f);
        b.M(P.trim,Brass);
        b.Tube(45,5,t=>{
            float a=t*Tau;
            return c+V(.175f*Sin(a),-.049f-.03f*Sin(a)*s-.018f*Cos(2*a),.212f*Cos(a));
        },t=>.0034f);
        for(int i=0;i<12;i++){
            float a=(i+.5f)*Tau/12;
            b.Orb(c+V(.171f*Sin(a),-.018f-.031f*Sin(a)*s-.018f*Cos(2*a),.205f*Cos(a)),.008f,7);
        }
        b.M(P.silver,Pewter);
        b.Tube(25,6,t=>c+V(0,.15f*Sin(t*PI),.211f*Cos(t*PI)),t=>.008f);
        // Inlaid pair of silver feathers following the flutes in the pauldron.
        Vector3 dome(float alpha,float f){
            float phi=f*1.436f,cs=Cos(phi);
            float ripple=.005f*Cos(16*alpha);
            return c+V(Sp(Sin(alpha),.93f)*(.178f*cs+ripple)*s,
                    .151f*Sin(phi)-.031f*Sin(alpha)-.018f*Cos(2*alpha)+.005f,
                    Sp(Cos(alpha),.93f)*(.215f*cs+ripple));
        }
        foreach(int k in Both){
            b.M(P.silver,0xbab5a4);
            b.Tube(20,6,t=>dome(PI*.5f+k*(.994f+.187f*t),t*.96f),t=>.0041f-.002f*t);
            b.M(P.trim,0xb88642);
            for(int j=0;j<4;j++){
                float l=.12f+j*.14f;
                b.Tube(15,5,t=>dome(PI*.5f+k*(1.02f+.19f*l-.51f*t),l+.214f*t),t=>.0049f*Sin(t*PI)+.0001f);
            }
        }
        var brooch=c+V(s*.179f,.022f,0);
        b.M(P.iron,0x89796b);
        b.Rod(brooch-X(s*.03f),brooch+X(s*.006f),.065f,.058f,16);
        b.M(P.trim,0xc9924f);
        b.Ring(brooch+X(s*.006f),.057f,.0042f,Q(0,0,90),22);
        for(int i=0;i<8;i++){
            float a=i*PI/4;
            b.Rod(brooch+X(s*.011f),brooch+X(s*.009f)+V(0,Cos(a),Sin(a))*(i%2==0?.052f:.033f),.009f,.001f,6);
        }
        b.M(P.gold,Pale).Orb(brooch+X(s*.013f),.012f);
        b.M(P.steel,Dark);
        b.Ball(V(0,-.354f,-.044f),V(.104f,.105f,.101f),16);
        b.M(P.iron);
        b.Curve(V(-.082f,-.36f,-.078f),V(0,-.294f,-.204f),V(.082f,-.36f,-.078f),.01f);
        b.M(P.gold,Brass);
        b.Orb(V(s*.095f,-.355f,-.074f),.011f,9);
        return b.Finish(tr,"Наплечник");
    }
    public static Transform Gauntlet(Transform tr,int side){
        var b=new Carve();int s=side;
        b.M(P.black);
        b.Ball(V(0,-.14f,0),V(.073f,.202f,.071f),12);
        b.M(P.steel,0xb5b8be);
        b.Loft(O,48,.94f,(v,a,i)=>v+Rad(a,.004f*Cos(a*12)),(-.293f,.064f,.067f),(-.26f,.061f,.063f),(-.119f,.083f,.091f),(-.052f,.094f,.107f),(-.034f,.091f,.1f));
        foreach(float y in new[]{-.23f,-.086f}){
            float r=y<-.17f?.076f:.097f;
            b.M(P.leather,0xd0a47d);
            b.Lathe(Y(y),20,(-.014f,r,r*1.16f),(.014f,r,r*1.16f));
            b.M(P.trim,Brass);
            b.Box(V(s*r,y,-.017f),V(.019f,.035f,.038f),Q(0,7*s));
        }
        b.M(P.silver,Edge);
        Band(b,Y(-.041f),.098f,.11f,.004f);
        Band(b,Y(-.284f),.066f,.07f,.005f);
        for(int i=0;i<3;i++){
            b.M(P.steel,Dark).Lathe(Y(-.29f+i*.022f),16,(-.011f,.069f),(.014f,.078f));
            b.M(P.silver,Pewter);Band(b,Y(-.303f+i*.022f),.071f,.072f,.003f);
        }
        return b.Finish(tr,"Наруч");
    }
    public static Transform Grip(Transform tr,int s,bool open=false){
        var b=new Carve();
        b.M(P.black);
        b.Ball(V(0,0,-.018f),V(.068f,.063f,.075f),12,I,.73f);
        b.M(P.steel,Dark);
        b.Ball(V(s*.038f,.006f,-.013f),V(.041f,.062f,.081f),14,I,.74f);
        for(int i=0;i<4;i++){
            float z=-.047f+i*.032f;
            b.M(P.steel,0x939eac);
            b.Ball(V(.045f*s,-.033f,z),V(.032f,.037f,.021f),10);
            b.M(P.silver,Pewter);
            b.Ball(V(.074f*s,-.03f,z),V(.009f,.025f,.012f),8);
            for(int j=0;j<3;j++){
                float a=j*.84f;
                Vector3 p=open?V(.012f*s+.018f*s*j,-.076f-.03f*j,z*1.5f):V(s*(.012f-.044f*Sin(a)),.006f-.056f*Cos(a),z);
                b.M(P.iron,0x989d9a);
                b.Ball(p,V(.025f,.019f,.017f),9,Q(0,0,open?64:a*Rad2Deg*-s),.67f);
            }
        }
        b.M(P.steel,Dark);
        b.Ball(V(-s*.044f,.017f,.02f),V(.026f,.036f,.056f),12,Q(-22,13*s));
        return b.Finish(tr,open?"Ладонь":"Кисть");
    }
    public static Transform Thigh(Transform parent,int s){
        var c=new Carve();
        c.M(P.black).Ball(Y(-.153f),V(.125f,.271f,.131f),18);
        c.M(P.steel,Dark);
        c.Loft(O,32,.91f,(v,a,j)=>v+Rad(a,.002f*Cos(a*9)),(-.424f,.092f,.106f),(-.385f,.1f,.112f),(-.276f,.109f,.117f),(-.145f,.129f,.131f),(-.039f,.121f,.12f));
        c.M(P.leather,0xb38d63).Lathe(Y(-.316f),24,(-.022f,.107f,.119f),(.014f,.115f,.12f));
        c.M(P.trim,Brass).Box(V(.11f*s,-.322f,0),V(.013f,.058f,.044f));
        for(int i=0;i<5;i++){
            float y=-.067f-i*.058f,r=.163f-i*.003f;
            Vector3 p=V(.029f*s,y,0);
            Vector3 Skirt(float t,float v){
                float a=Lerp(-.25f,3.54f,t)*s;
                float rr=r+v*.025f;
                return p+V(s*.012f*v+Sin(a)*rr*.91f,-.086f*v+.029f*Cos(a*2),Cos(a)*rr*1.12f);
            }
            c.M(P.steel,i%2==0?0x858995:0x949aa5);
            c.Patch(19,5,Skirt,.5f,.1f);
            c.M(P.silver,i%2==0?0x94836c:0x746e6a);
            c.Tube(21,5,t=>Skirt(t,1),t=>.005f);
            c.M(P.gold,Brass);
            foreach(float u in new[]{.08f,.48f,.91f})c.Orb(Skirt(u,.77f)+X(.002f*s),.007f,6);
        }
        c.M(P.steel,0xb9c0c6);
        c.Ball(V(s*.021f,-.461f,.072f),V(.12f,.124f,.097f),18,Q(0,13*s),.83f);
        c.M(P.silver,Pewter);
        c.Curve(V(-.096f,-.435f,.116f),V(0,-.479f,.218f),V(.125f,-.445f,.09f),.008f);
        c.M(P.trim,Brass).Orb(V(.125f*s,-.462f,.077f),.017f,10);
        return c.Finish(parent,"Набедренник");
    }
    public static Transform Shin(Transform parent,int s){
        var b=new Carve();
        b.M(P.black).Ball(Y(-.21f),V(.081f,.272f,.091f),14);
        b.M(P.steel,0xb2b9c3);
        b.Loft(O,48,.91f,(v,a,j)=>{
            v+=Rad(a,.003f*Cos(a*13));
            v.z+=Pow(Max(0,Cos(a)),13)*.018f;return v;
        },(-.436f,.088f,.101f),(-.399f,.072f,.086f),(-.29f,.081f,.091f),(-.172f,.102f,.114f,-.008f),(-.071f,.103f,.106f),(-.046f,.094f,.102f));
        foreach(float y in new[]{-.313f,-.146f}){
            float r=y<-.21f?.085f:.105f;
            b.M(P.leather,0xc3a17f).Lathe(Y(y),24,(-.018f,r,r+.018f),(.019f,r+.002f,r+.018f));
            b.M(P.trim,Brass).Box(V(r*s,y,0),V(.015f,.046f,.062f));
        }
        b.M(P.silver,Pewter);
        Band(b,Y(-.057f),.11f,.114f,.006f);
        Band(b,Y(-.43f),.091f,.112f,.006f);
        b.Curve(V(0,-.41f,.112f),V(0,-.21f,.134f),V(0,-.058f,.133f),.004f);
        return b.Finish(parent,"Поножа");
    }
    public static Transform Foot(Transform parent,int s){
        var b=new Carve();
        b.M(P.black);
        b.Ball(V(0,-.077f,.064f),V(.109f,.045f,.198f),18,I,.44f);
        b.Ball(V(0,-.033f,0),V(.104f,.094f,.139f),16,I,.73f);
        b.M(P.steel,Char);
        b.Ball(V(0,-.061f,.187f),V(.102f,.06f,.115f),16,I,.81f);
        for(int j=0;j<5;j++){
            float z=.018f+.04f*j;
            b.M(P.steel,Dark);
            b.Ball(V(0,-.016f-j*.009f,z),V(.111f,.072f-j*.006f,.071f),14,Q(19),.66f);
            b.M(P.gold,Brass);
            b.Orb(V(.111f*s,-.032f-.008f*j,z),.006f,7);
        }
        b.M(P.iron);
        b.Ball(V(0,-.043f,-.081f),V(.105f,.066f,.066f),12);
        b.M(P.silver,Pewter);Band(b,V(0,-.047f,-.038f),.107f,.11f,.005f);
        return b.Finish(parent,"Сабатон");
    }
}
