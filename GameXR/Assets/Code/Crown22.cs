using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown22()
    {
        const int pearl22=0xc6eee3, silver22=0x8db6bc, oxide22=0x416369;
        const int thread22=0x29c38c, jade22=0x138b68, mint22=0x7cf3c1;
        // The existing additive guide pass reads vertex alpha. One instance for
        // both sides, owned by P. Keep it separate from the shadow-casting metal.
        var veil22=P.Make("VrGuide");
        var cowl22=new Carve();

        // The front stays open. Individual flutes follow the flared neckline
        // from the breastplate to the back of the hood, under the crown.
        for(int side22=-1;side22<=1;side22+=2)
        {
            Vector3 Fold22(float u22,float t22)
            {
                float a22=.81f+1.81f*u22;
                float high22=Sin(PI*u22);
                float rise22=.18f+.27f*high22+.22f*u22;
                float r22=.404f+.036f*high22+t22*(.096f+.024f*high22)-.053f*Sin(PI*t22);
                return V(side22*r22*Sin(a22),.887f+.287f*u22+rise22*t22,
                    .407f*Cos(a22)+.032f-.063f*t22);
            }
            for(int j22=0;j22<10;j22++)
            {
                float u22=j22/9f;
                Vector3 normal22=Rad(side22*(.81f+1.81f*u22));
                float Width22(float t22)=>.006f+.043f*Pow(Max(0,Sin(PI*t22)),.65f);
                cowl22.M(P.silver,j22%2==0?pearl22:silver22).Tube(12,10,
                    t22=>Fold22(u22,t22),Width22,normal22,.34f);
                cowl22.M(P.coal,jade22).Tube(12,5,
                    t22=>Fold22(u22,t22)+normal22*Width22(t22)*.33f,t22=>.0045f);
                cowl22.M(P.silver,pearl22).Ball(Fold22(u22,1),V(.016f,.028f,.016f),8);
            }
            cowl22.M(P.silver,oxide22).Tube(27,8,u22=>Fold22(u22,.12f),u22=>.022f);
            cowl22.T(pearl22).Tube(27,6,u22=>Fold22(u22,.89f),u22=>.009f);
        }
        cowl22.Finish(body,"Ткач душ · серебряный клобук",O,I,P.Actor);

        for(int s22=-1;s22<=1;s22+=2)
        {
            Transform pad22=n[s22<0?207:124];
            var loom22=new Carve();
            var silk22=new Carve().M(veil22);
            Vector3 Side22(float x22,float y22,float z22)=>V(s22*x22,y22,z22);

            // Two opposed spirals grow from the outer spikes of the pauldrons.
            // A pair of separate threads winds around each load-bearing arch.
            Vector3 Arch22(float t22)
            {
                float a22=-2.18f+5.68f*t22, root22=Pow(1-t22,8);
                return Side22(.887f+(.56f-.175f*t22)*Cos(a22)-.245f*root22,
                    .82f+(.478f-.13f*t22)*Sin(a22)-.196f*root22,
                    .135f*Cos(a22+.95f)-.07f*t22+.06f*root22);
            }
            Vector3 Winding22(float t22,float phase22)
            {
                float a22=Tau*7*t22+phase22;
                Vector3 dir22=(Arch22(Min(1,t22+.002f))-Arch22(Max(0,t22-.002f))).normalized;
                Vector3 across22=Vector3.Cross(dir22,F).normalized;
                return Arch22(t22)+(.037f-.017f*t22)*(across22*Cos(a22)+Vector3.Cross(across22,dir22)*Sin(a22));
            }
            loom22.M(P.silver,silver22).Tube(64,10,Arch22,t22=>.032f-.020f*t22,F,.72f,.08f);
            loom22.T(oxide22).Ball(Arch22(0),V(.083f,.076f,.069f),14);
            loom22.T(pearl22).Orb(Arch22(1),.039f,10);
            loom22.M(P.coal,thread22).Tube(84,5,t22=>Winding22(t22,0),t22=>.009f);
            loom22.T(mint22).Tube(84,5,t22=>Winding22(t22,PI),t22=>.0065f);

            // A caged wisp has its own hollow ribwork, silver crown and ferrule,
            // a translucent body of light and a small solid mask inside it.
            void Cage22(float at22,float scale22,float swing22)
            {
                Quaternion q22=Q(0,9*s22,swing22*s22);
                Vector3 centre22=Arch22(at22)-q22*Y(.388f*scale22);
                loom22.At(centre22,q22,scale22).M(P.silver,pearl22);
                silk22.At(centre22,q22,scale22);
                loom22.Rod(Y(.285f),Y(.388f),.006f,.009f,7);
                loom22.Ring(Y(.266f),.026f,.006f,Q(90),14,5);
                for(int end22=-1;end22<=1;end22+=2)
                {
                    loom22.Ring(Y(end22*.142f),.108f,.008f,I,20,6);
                    loom22.Lathe(Y(end22*.216f),14,(-.031f,.009f),(-.019f,.035f),
                        (-.008f,.052f),(.004f,.055f),(.013f,.04f),(.03f,.006f));
                }
                loom22.T(oxide22);
                for(int bar22=0;bar22<7;bar22++)
                    loom22.Tube(14,6,t22=>Y(.432f*t22-.216f)+
                        Rad(Tau*(bar22+.5f)/7+s22*(t22-.5f)*1.24f,.036f+.115f*Pow(Max(0,Sin(PI*t22)),.67f)),
                        t22=>.006f+.004f*Cos(PI*t22)*Cos(PI*t22));
                loom22.M(P.coal,thread22).Ball(Y(-.262f),V(.024f,.043f,.024f),10);
                loom22.T(jade22).Loft(O,14,1,null,(-.179f,.001f,.001f,0f,-.044f),
                    (-.128f,.024f,.019f,0f,.011f),(-.089f,.031f,.026f,0f,.028f),
                    (-.045f,.043f,.031f,0f,.009f),(.006f,.056f,.036f),(.031f,.064f,.041f),
                    (.048f,.029f,.024f),(.061f,.017f,.017f));
                loom22.T(mint22).Ball(V(0,.086f,.008f),V(.045f,.056f,.041f),14);
                for(int arm22=-1;arm22<=1;arm22+=2)
                {
                    loom22.M(P.coal,thread22).Curve(V(arm22*.042f,.027f,0),V(arm22*.111f,-.018f,.018f),
                        V(arm22*.089f,.084f,.041f),.017f,.003f,9,6);
                    loom22.M(P.silver,0x102e32).Ball(V(arm22*.016f,.088f,.046f),V(.008f,.014f,.005f),7);
                }
                silk22.T(0x10ac78).Lathe(O,14,(-.19f,0f),(-.11f,.06f),(-.022f,.099f),
                    (.052f,.10f),(.126f,.071f),(.177f,0f));
                loom22.At();
                silk22.At();
            }
            Cage22(.66f,1,3);
            Cage22(.26f,.61f,10);

            // The lighter return thread sweeps in front of the low cage, then
            // trails back over the arch. Its pendants follow the local curl.
            Vector3 Spool22(float a22)=>Side22(1.03f+.637f*Cos(a22),.735f+.625f*Sin(a22),
                .21f*Cos(1.24f*a22+1.57f)-.044f);
            Vector3 join22=Arch22(1)-Spool22(-PI);
            Vector3 Swirl22(float t22)=>Spool22(-PI+4.49f*t22)+join22*Pow(1-t22,8);
            Vector3 Lace22(float t22)
            {
                float a22=-PI+4.49f*t22;
                float gap22=.058f*Sin(PI*t22);
                return Swirl22(t22)+gap22*(Side22(Cos(a22),Sin(a22),0)*Sin(5*Tau*t22)+F*Cos(5*Tau*t22));
            }
            loom22.M(P.silver,silver22).Tube(54,7,Swirl22,t22=>.014f-.008f*t22);
            loom22.M(P.coal,thread22).Tube(64,5,Lace22,t22=>.006f);
            for(int j22=0;j22<9;j22++)
            {
                float t22=.125f+.109375f*j22, a22=-PI+4.49f*t22;
                float size22=.56f+.38f*(.5f+.5f*Cos(2.4f*j22+s22));
                Vector3 hook22=Swirl22(t22);
                // Sweep the hanging diamonds out of the open centre of the spindle.
                Quaternion hang22=Q(-7,15*s22*Sin(a22),s22*Lerp(-16,99,t22));
                loom22.At(hook22,hang22,size22).M(P.silver,pearl22);
                loom22.Ring(O,.025f,.005f,Q(90),12,5);
                loom22.Rod(Y(-.019f),Y(-.076f),.005f,.008f,6);
                loom22.M(P.coal,mint22).Ball(Y(-.086f),V(.019f,.031f,.019f),8);
                for(int rim22=-1;rim22<=1;rim22+=2)
                {
                    Vector3 wide22=V(rim22*.054f,-.163f,0);
                    loom22.M(P.silver,silver22).Rod(Y(-.088f),wide22,.007f,.005f,5,false);
                    loom22.Rod(wide22,Y(-.343f),.005f,.002f,5,false);
                }
                loom22.M(P.coal,jade22).Curve(Y(-.104f),V(.017f*s22,-.16f,.019f),
                    Y(-.316f),.012f,.002f,8,5);
                silk22.At(hook22,hang22,size22).T(j22%2==0?0x29dd98:0x42cfae);
                silk22.Lathe(O,6,(-.343f,.001f,.001f),(-.163f,.062f,.033f),
                    (-.13f,.043f,.024f),(-.088f,.001f,.001f));
            }
            // Both sides of the crystal contribute in the additive pass.
            for(int k22=0;k22<silk22.colors.Count;k22++)
            {
                Color32 shade22=silk22.colors[k22];
                shade22.a=(byte)(shade22.r<25?23:39);
                silk22.colors[k22]=shade22;
            }
            loom22.Finish(pad22,"Ткач душ · серебряные веретёна",O,I,P.Actor);
            var gauze22=silk22.Finish(pad22,"Ткач душ · изумрудные грани",O,I,P.Actor);
            gauze22.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Reuse the native eclipse rotation for the interlacing back threads.
        var halo22=new Carve();
        for(int i22=0;i22<2;i22++)
        {
            float phase22=i22*PI;
            halo22.M(P.coal,i22==0?jade22:thread22).Tube(144,5,t22=>{
                float a22=t22*Tau,b22=12*a22+phase22;
                float r22=1.008f+.054f*Sin(b22);
                return V(r22*Sin(a22),r22*Cos(a22),-.065f+.024f*Cos(b22));
            },t22=>.008f,F);
        }
        for(int pin22=0;pin22<12;pin22++)
        {
            float a22=pin22*Tau/12;
            Vector3 radial22=V(Sin(a22),Cos(a22),0);
            // Only four tips reach .95 m. All twelve spokes seat on the inner ring.
            Vector3 foot22=radial22*.675f;
            halo22.M(P.silver,silver22).Rod(foot22-Z(.064f),radial22*1.039f-Z(.064f),.021f,.008f,8);
            halo22.T(pearl22).Rod(foot22-Z(.064f),foot22+Z(.018f),.013f,.023f,7);
            halo22.M(P.coal,mint22).Orb(radial22*1.008f-Z(.064f),.026f,8);
        }
        halo22.Finish(n[222],"Ткач душ · круг пряжи",O,I,P.Actor);
    }
}
