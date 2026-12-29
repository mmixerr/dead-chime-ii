using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder08()
    {
        // Dimensions in millimetres, relative to the guard's occipital and lumbar joints.
        const float mm08 = .001f;
        const int hide08 = 0x432e23, brass08 = 0xb18a50, patina08 = 0x537267;
        var mask08 = new Carve().At(O, I, mm08);
        mask08.M(P.leather, hide08).Ball(V(0,-12,71), V(90,94,58), 24, I, .84f);
        mask08.T(0x30231c).Lathe(O, 32, (18f,96f,112f,-4f), (20f,107f,119f,-4f),
            (35f,108f,120f,-4f), (50f,106f,118f,-4f), (52f,95f,112f,-4f));

        // One continuous swept beak with a brass tip and a raised central seam.
        Vector3 Beak08(float t08, float a08)
        {
            float taper08 = Pow(1-t08, 1.16f);
            float keel08 = Cos(a08);
            return V(-Sin(a08)*(79*taper08+1),
                -42+14*Sin(PI*t08)-69*t08*t08+(71*taper08+1)*Sp(keel08,.82f),
                74+225*t08);
        }
        mask08.M(P.leather, 0xb19a71).Patch(24,18,
            (u08,t08)=>Beak08(.81f*t08,Tau*u08), 435,187,true);
        mask08.M(P.trim, brass08).Patch(24,5,
            (u08,t08)=>Beak08(.81f+.19f*t08,Tau*u08), 72,51,true);
        mask08.Orb(Beak08(1,0)-U, 1.6f, 7);
        mask08.T(0x896839).Tube(18,7,t08=>Beak08(.12f+.71f*t08,0),t08=>4.8f-2*t08,U);
        mask08.Curve(V(-17,41,134), V(0,51,139), V(17,41,134), 4,4,8,7);

        for(int side08=-1;side08<=1;side08+=2)
        {
            mask08.At(O,I,mm08).M(P.leather,hide08).Tube(17,6,
                t08=>Beak08(.07f+.76f*t08,-side08*1.89f),t08=>3.2f-1.6f*t08,U);
            // Three progressively smaller, inset breathing ports above the seam.
            for(int j08=0;j08<3;j08++)
            {
                float t08=.29f+.103f*j08, radius08=7.1f-j08;
                Vector3 vent08=Beak08(t08,-side08*1.35f);
                Vector3 axis08=V(side08,.18f,.37f).normalized;
                mask08.M(P.trim, brass08).Rod(vent08-axis08*3,vent08+axis08*2,radius08+1,radius08,12);
                mask08.M(P.leather,0x170f0b).Rod(vent08+axis08,vent08+axis08*2.7f,radius08*.7f,radius08*.7f,10);
            }

            // Hinged temples, recessed green-black glass and flared, riveted bezels.
            mask08.M(P.trim,patina08).Curve(V(101*side08,35,20),V(110*side08,35,81),
                V(74*side08,35,105),9,7,9,8);
            mask08.T(brass08).Rod(V(99*side08,35,39),V(113*side08,35,39),12,10,12);
            mask08.At(V(43*side08,37,113)*mm08,Q(-5,side08*13)*Q(90),mm08);
            mask08.M(P.leather,0x261d17).Lathe(O,22,(-43f,36f),(-26f,43f),(-18f,43f),
                (-8f,39f),(-5f,33f));
            mask08.M(P.trim,brass08).Lathe(O,24,(-24f,35f),(-18f,42f),(-14f,42f),(-12f,39f),
                (10f,39f),(12f,40f),(16f,39f),(17f,32f),(11f,31f));
            mask08.T(patina08).Ring(Y(7),39,2.1f,I,24,5);
            mask08.M(P.steel,0x102326).Ball(Y(10),V(34,12,34),24);
            mask08.T(0x8db8aa).Curve(V(-23,18,-8),V(-19,19,-19),V(-9,18.5f,-22),1.8f,.55f,7,5);
            mask08.M(P.trim,0xe3c184);
            for(int k08=0;k08<4;k08++)
            {
                Vector3 pin08=Rad(PI*(.25f+.5f*k08),35.5f);
                mask08.Rod(pin08+Y(15),pin08+Y(19),2.6f,2,6);
            }
        }
        mask08.Finish(skull,"Чумной рыцарь · клюв и окуляры",O,I,P.Actor);

        var belt08=new Carve().At(O,I,mm08);
        // Keep the sternum free. Run the strap from under the belt over the left shoulder.
        Vector3 Strap08(float t08)
        {
            if(t08<.7f)
            {
                float u08=t08/.7f;
                return V(-100-81*u08,44+350*u08,134+13*S(0,.15f,u08)-11*S(.56f,.76f,u08)+10*S(.8f,1,u08));
            }
            float a08=(t08-.7f)*PI/.3f;
            return V(-181+17*Sin(a08),394+88*Sin(a08),33+113*Cos(a08));
        }
        belt08.M(P.leather,hide08).Tube(40,12,Strap08,t08=>32,V(-.4f,0,1),.26f);
        for(int s08=-1;s08<=1;s08+=2)
            belt08.T(0x916b43).Tube(28,5,t08=>Strap08(.7f*t08)+s08*V(26,6,10),t08=>3.3f,F);

        for(int i08=0;i08<3;i08++)
        {
            Vector3 mount08=Strap08(.172f+.189f*i08);
            Quaternion tilt08=Q(3,-22,13);
            belt08.At(mount08*mm08,tilt08,mm08).M(P.trim,patina08);
            belt08.Box(Z(9),V(34,54,13));
            belt08.Rod(Z(11),Z(24),16,14,12);
            belt08.At((mount08+tilt08*Z(30))*mm08,tilt08,mm08);
            // Graduated flasks: dark glass shoulders above a luminous meniscus.
            float fill08=13-6*i08;
            int tincture08=i08==0 ? 0x579e50 : i08==1 ? 0x93b643 : 0x44a273;
            belt08.M(P.coal,tincture08).Lathe(O,18,(-37f,0f),(-36f,12f),(-32f,17f),
                (-26f,19f),(fill08-2,19f),(fill08,19.5f),(fill08+1,18.5f));
            belt08.M(P.trim,0x38594a).Lathe(O,18,(fill08+1,18.5f),(17f,19f),
                (21f,17f),(25f,11f),(29f,10f),(30f,13f),(34f,13f),(35f,9f));
            belt08.T(brass08).Ring(Y(28),11,2,I,16,5);
            belt08.M(P.leather,0x97633d).Rod(Y(32),Y(42),9,10,10);
            belt08.M(P.trim,brass08).Ring(Y(-26),19,2.7f,I,18,6);
            belt08.Ring(Y(17),19,2.4f,I,18,6);
            for(int edge08=-1;edge08<=1;edge08+=2)
            {
                belt08.Rod(V(19*edge08,-26,0),V(19*edge08,17,0),2,2,6,false);
                belt08.Rod(V(19*edge08,17,0),V(13*edge08,17,-23),2,2,6,false);
            }
            belt08.M(P.coal,0xbde1a2).Curve(V(-9,-20,17),V(-10,1,16),V(-9,14,17),1.4f,.6f,6,5);
            belt08.Orb(V(6,fill08-6,18),2.2f,7);
        }
        belt08.Finish(chest,"Чумной рыцарь · перевязь с эликсирами",O,I,P.Actor);
    }
}
