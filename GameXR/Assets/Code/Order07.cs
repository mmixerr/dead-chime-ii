using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    // Cantor 07. All distances are bone-local metres, before the rig's 1.038 scale.
    void DressOrder07()
    {
        const int hide07=0x5c3025, wine07=0x401823, pitch07=0x24171d;
        const int brass07=0xc38d49, aged07=0x735037, lip07=0xe3b974, coal07=0x403338;

        // Open cowl. The cranium is translated -0.091 on Y below the occipital
        // joint. Keep a wide exposed face up to the eyebrows, then close the arch.
        var hood07=new Carve();
        Vector3 Fold07(float u07,float v07,float lift07=0)
        {
            float gap07=1.09f*(1-S(.427f,.656f,v07));
            float a07=gap07+(Tau-2*gap07)*u07;
            float peak07=S(.43f,1.08f,v07);
            float r07=(.139f+.032f*S(.33f,0,v07))*(1-peak07);
            float flute07=.009f*Sin(9*a07+v07*3)+.004f*Sin(17*a07-5*v07);
            r07+=flute07*(1-S(.21f,.9f,v07))+lift07;
            float y07=-.124f+.422f*v07-.024f*Cos(3*a07)*S(.29f,0,v07);
            float z07=-.016f-.054f*peak07+.024f*S(.17f,.6f,v07);
            return V(.025f*peak07+r07*Sin(a07),y07,z07+1.16f*r07*Cos(a07));
        }
        hood07.M(P.leather,wine07).Grid(40,20,(i07,j07)=>Fold07(i07/40f,j07/20f),.78f,.48f);
        hood07.T(pitch07).Grid(40,20,(i07,j07)=>Fold07(1-i07/40f,j07/20f,-.004f),.78f,.48f);
        hood07.T(hide07).Grid(40,1,(i07,j07)=>Fold07(i07/40f,0,(j07-1)*.004f),.81f,.005f);
        hood07.M(P.trim,aged07).Tube(40,5,t07=>Fold07(t07,0),t07=>.0045f);
        for(int k07=1;k07<=5;k07++){
            float u07=k07/6f;
            hood07.M(P.leather,hide07).Tube(17,5,t07=>Fold07(u07,.012f+.98f*t07,.001f),
                t07=>.0047f-.0028f*t07);
        }
        foreach(int sign07 in Both){
            Vector3 Edge07(float u07,float v07,float d07)=>Fold07(sign07>0?u07:1-u07,v07,d07);
            hood07.M(P.leather,0x71412b).Grid(3,18,(i07,j07)=>
                Edge07(.054f*(sign07>0?i07:3-i07)/3,.65f*j07/18,.003f),.042f,.32f);
            hood07.M(P.trim,brass07).Tube(18,6,t07=>Edge07(0,.655f*t07,.001f),t07=>.005f);
            hood07.T(aged07).Tube(18,4,t07=>Edge07(.054f,.65f*t07,.004f),t07=>.0023f);
            // Six engraved fork signs, each bent over the hem and keyed to the
            // split flame repeated in the lantern. Alternate the direction.
            for(int j07=0;j07<6;j07++){
                float h07=.068f+j07*.096f;
                Vector3 Mark07(float x07,float y07)=>Edge07(.027f+.017f*x07,
                    h07+(j07%2==0?1:-1)*.027f*y07,.007f);
                hood07.T(lip07).Beam(Mark07(0,-1),Mark07(0,1),.0032f);
                foreach(int dir07 in Both)
                    hood07.Beam(Mark07(0,-.17f),Mark07(dir07,.55f),.003f);
                hood07.T(brass07).Beam(Mark07(-.56f,-.48f),Mark07(.56f,-.48f),.0025f);
            }
        }
        var forehead07=Fold07(0,.693f,.006f);
        hood07.M(P.trim,aged07).Ball(forehead07,V(.024f,.027f,.009f),10,Q(-31));
        hood07.T(lip07).Ring(forehead07+Z(.007f),.019f,.003f,Q(59),16,5,1.1f);
        hood07.M(P.lamp,0xff8424).Ball(forehead07+Z(.011f),V(.006f,.012f,.004f),6,Q(-31),.65f);
        hood07.M(P.trim,brass07).Lathe(V(.025f,.295f,-.046f),10,
            (-.009f,.014f),(.003f,.012f),(.011f,.006f),(.025f,.002f),(.028f,.0002f));
        hood07.Finish(skull,"Смотритель фонаря • Шесть обетов");

        // Overlapping saddle-leather leaves on the clavicles only. The centre
        // of the breast, throat and sternum stay open to the wound surface.
        var mantle07=new Carve();
        foreach(int s07 in Both){
            for(int row07=0;row07<3;row07++){
                Vector3 Leaf07(float u07,float v07,float depth07=0){
                    float a07=Lerp(-1.37f,1.33f,u07);
                    float x07=.118f+.07f*row07+.096f*v07+
                              .014f*v07*Cos(4*a07)+.006f*Sin(a07);
                    float out07=S(.115f,.37f,x07);
                    float h07=.536f-.12f*out07+.014f*v07-.008f*row07;
                    float z07=(.196f-.079f*out07)*Sin(a07);
                    return V(x07*s07,h07-.178f*(1-Cos(a07)),z07)+
                           V(0,Cos(a07),Sin(a07))*depth07;
                }
                int dye07=row07==1?0x713b29:hide07;
                mantle07.M(P.leather,dye07).Grid(14,5,(i07,j07)=>
                    Leaf07(s07>0?i07/14f:1-i07/14f,j07/5f),.48f,.114f);
                mantle07.T(pitch07).Grid(14,5,(i07,j07)=>
                    Leaf07(s07<0?i07/14f:1-i07/14f,j07/5f,-.013f),.48f,.114f);
                mantle07.T(wine07).Grid(14,1,(i07,j07)=>
                    Leaf07(i07/14f,1,-.013f*j07),.48f,.013f);
                mantle07.M(P.trim,aged07).Tube(14,5,t07=>Leaf07(t07,1),t07=>.005f);
                for(int p07=0;p07<5;p07++){
                    float u07=.09f+.205f*p07;
                    mantle07.T(p07==2?lip07:brass07).Rod(Leaf07(u07,.84f,-.002f),
                        Leaf07(u07,.84f,.008f),.007f,.004f,5);
                }
                for(int m07=0;m07<9;m07++){
                    float u07=.03f+m07*.11f;
                    mantle07.T(0xb28755).Beam(Leaf07(u07,.66f,.003f),
                        Leaf07(u07+.048f,.69f,.003f),.0027f);
                }
            }
        }
        mantle07.Finish(chest,"Смотритель фонаря • Чешуя из дублёной кожи");

        // Right shoulder / Elbow / Wrist are nodes 44 / 45 / 46. The bind wrist
        // is at y=-.272, with a long sleeve train on -Z. Mount the lamp on the
        // outside (-X) of the forearm, so hand roll never swings it through the fist.
        var watch07=new Carve();
        watch07.M(P.leather,hide07).Lathe(Z(.006f),16,
            (-.278f,.047f),(-.274f,.067f,.061f),(-.252f,.073f,.078f),
            (-.221f,.081f,.087f),(-.19f,.088f,.095f),(-.181f,.09f,.096f),
            (-.176f,.071f,.077f));
        watch07.M(P.trim,brass07).Ring(V(0,-.262f,.006f),.071f,.005f,I,16,5,1.04f);
        watch07.T(aged07).Ring(V(0,-.19f,.006f),.088f,.006f,I,16,5,1.08f);
        for(int p07=0;p07<9;p07++){
            var radial07=Rad(p07*Tau/9);
            watch07.T(lip07).Rod(V(0,-.221f,.006f)+radial07*.073f,
                V(0,-.221f,.006f)+radial07*.094f,.007f,.004f,6);
        }
        // A forked iron cradle tied to both ends of the cuff.
        foreach(int s07 in Both){
            var root07=V(-.059f,-.227f+.035f*s07,-.009f);
            var heel07=V(-.152f,-.263f+.041f*s07,-.064f);
            watch07.T(coal07).Beam(root07,heel07,.016f,.018f);
            watch07.T(brass07).Beam(root07+Z(.009f),heel07+Z(.009f),.005f);
            watch07.T(aged07).Curve(root07,V(-.11f,-.242f+.046f*s07,.044f),
                V(-.139f,-.257f+.046f*s07,.075f),.006f,.004f,5,5);
        }

        // +Z of Limb.Down is the upper surface during the extended counter.
        // Set the lantern's local Y along that surface normal. Hexagonal eaves,
        // six lancet windows and a suspended drop echo the cowl's fork signs.
        watch07.At(V(-.159f,-.263f,.015f),Q(90));
        watch07.M(P.trim,coal07).Lathe(O,12,
            (-.111f,.001f),(-.101f,.014f),(-.096f,.01f),(-.091f,.028f),
            (-.084f,.032f),(-.076f,.063f),(-.069f,.065f),(-.062f,.055f),
            (-.058f,.044f),(-.058f,.001f));
        watch07.T(brass07).Ring(Y(-.069f),.063f,.0038f,I,18,5);
        watch07.T(aged07).Lathe(O,6,
            (.068f,.0002f),(.068f,.063f),(.074f,.071f),(.081f,.069f),
            (.087f,.053f),(.104f,.034f),(.119f,.024f),(.132f,.009f),(.138f,.003f));
        watch07.T(lip07).Ring(Y(.143f),.013f,.0038f,Q(90),14,5);
        for(int k07=0;k07<6;k07++){
            float a07=k07*Tau/6;
            var corner07=Rad(a07);
            var face07=Rad(a07+PI/6);
            var axis07=Vector3.Cross(U,face07);
            Vector3 Window07(float x07,float y07)=>axis07*x07+face07*.047f+Y(y07);
            watch07.T(coal07).Rod(corner07*.054f-Y(.066f),corner07*.054f+Y(.075f),
                .0055f,.0042f,6);
            watch07.T(brass07).Rod(corner07*.054f+Y(.018f),corner07*.054f+Y(.029f),
                .008f,.006f,6);
            watch07.T(lip07).Rod(corner07*.062f+Y(.073f),corner07*.062f+Y(.108f),
                .0065f,.0004f,5);
            watch07.T(brass07).Curve(corner07*.068f+Y(.08f),corner07*.026f+Y(.101f),
                corner07*.007f+Y(.134f),.0038f,.002f,5,5);
            foreach(int s07 in Both){
                watch07.T(lip07).Curve(Window07(.027f*s07,.021f),
                    Window07(.026f*s07,.039f),Window07(0,.055f),.003f,.0023f,6,5);
                watch07.T(aged07).Beam(Window07(.027f*s07,-.038f),
                    Window07(0,-.062f),.004f);
            }
            watch07.T(brass07).Ring(Window07(0,.062f),.007f,.002f,
                Quaternion.LookRotation(face07,U)*Q(90),10,4);
        }
        watch07.T(aged07).Lathe(O,10,
            (-.061f,.029f),(-.053f,.031f),(-.048f,.017f),(-.041f,.017f),
            (-.037f,.024f),(-.033f,.022f),(-.033f,.001f));
        // Lit, crooked tongues of different heights. No per-enemy light or tick.
        watch07.M(P.lamp,0xff8423).Lathe(O,11,
            (-.037f,.005f),(-.026f,.017f),(-.005f,.023f,.019f,0,-.002f),
            (.012f,.016f,.013f,.002f,.004f),(.028f,.01f,.009f,0,.005f),
            (.043f,.006f,.005f,.001f,-.002f),(.059f,.0003f,.0003f,0,-.009f));
        foreach(int s07 in Both){
            watch07.T(0xff5110).Lathe(O,7,
                (-.031f,.005f,.005f,.009f*s07,.009f*s07),
                (-.012f,.011f,.01f,.013f*s07,.014f*s07),
                (.002f,.009f,.007f,.015f*s07,.018f*s07),
                (.015f,.005f,.004f,.013f*s07,.021f*s07),
                (.026f,.0004f,.0004f,.01f*s07,.017f*s07));
            watch07.T(0xffce65).Ball(V(.002f,-.014f,.016f*s07),V(.009f,.018f,.007f),7,Q(0,0,-14));
        }
        watch07.Finish(arms[0].lower,"Смотритель фонаря • Неугасимая лампада");
    }
}
