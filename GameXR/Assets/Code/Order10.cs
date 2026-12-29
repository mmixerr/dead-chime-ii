using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder10()
    {
        const int jet10=0x332d40, edge10=0x736182, brass10=0xc8995e;
        var dial10=new Carve();
        var collar10=new Carve();

        // A table-cut stone with an offset crown and a dark pavilion.
        // Both faces have geometry so the glints survive a view from behind.
        void Jewel10(Carve mesh10,Vector3 centre10,Quaternion pose10,float w10,float h10,float d10) {
            Vector3 Cut10(int index10,float fraction10,float depth10) {
                float a10=index10*Tau/8;
                return centre10+pose10*V(w10*fraction10*Sin(a10),h10*fraction10*Cos(a10),d10*depth10);
            }
            var crown10=centre10+pose10*V(-.12f*w10,.12f*h10,d10);
            var base10=centre10-pose10*Z(.79f*d10);
            mesh10.M(P.rune);
            for(int k10=0;k10<8;k10++) {
                var a10=Cut10(k10,1,0);
                var b10=Cut10(k10+1,1,0);
                var c10=Cut10(k10,.54f,.72f);
                var dFace10=Cut10(k10+1,.54f,.72f);
                mesh10.T(k10%2==0?0x561391:0x30105c).Face(a10,c10,b10);
                mesh10.T(k10%3==0?0xa64bf4:0x6d25ae).Face(c10,dFace10,b10);
                mesh10.T(k10==6?0xd4a4ff:k10%2==0?0x9135ed:0x6620be).Face(c10,crown10,dFace10);
                mesh10.T(k10%2==0?0x7422bc:0x49177d).Face(a10,b10,base10);
            }
        }

        // Two chamfered scales and an independently inclined sight ring.
        // The small pivots lie on the axes shared by adjacent rings.
        var bevel10=new Vector2[]{
            new Vector2(1,-.55f),new Vector2(1,.55f),new Vector2(.76f,1),new Vector2(-.76f,1),
            new Vector2(-1,.55f),new Vector2(-1,-.55f),new Vector2(-.76f,-1),new Vector2(.76f,-1)
        };
        Vector3 Radial10(float a10,float r10)=>V(Sin(a10)*r10,Cos(a10)*r10,0);
        void Scale10(Quaternion plane10,int steps10,float radius10,float width10,float depth10) {
            dial10.M(P.steel,jet10).Grid(steps10,8,(i10,j10)=>{
                Vector2 v10=bevel10[j10%8];
                return plane10*(Radial10(-Tau*i10/steps10,radius10+width10*v10.x)+Z(depth10*v10.y));
            },Tau*radius10,4*(width10+depth10),true,true);
        }
        var slope10=Q(0,21);
        var sight10=slope10*Q(-29);
        Scale10(I,96,.194f,.0095f,.005f);
        Scale10(slope10,72,.166f,.006f,.004f);
        dial10.M(P.gold,brass10);
        foreach(int side10 in Both)
            dial10.Ring(Z(.0038f),.194f+side10*.008f,.00165f,Q(-90),80,5);
        dial10.M(P.steel,edge10).Ring(O,.141f,.0058f,sight10*Q(-90),72,7);
        dial10.M(P.gold,brass10).Ring(sight10*Z(.0046f),.141f,.0018f,sight10*Q(-90),64,5);

        for(int tick10=0;tick10<60;tick10++) {
            float angle10=Tau*tick10/60;
            bool major10=tick10%5==0;
            var spin10=Q(0,0,-6*tick10);
            dial10.M(P.gold,major10?0xf9d591:0xad804d).Box(Radial10(angle10,.194f)+Z(.0053f),
                V(major10?.0043f:.0021f,major10?.013f:.0063f,.0018f),spin10);
            if(!major10)continue;

            // Raised hour markers alternate between cut amethysts and studs.
            var mount10=slope10*Radial10(angle10,.166f);
            var axis10=slope10*F;
            dial10.M(P.gold,brass10).Rod(mount10-axis10*.005f,mount10+axis10*.006f,.006f,.005f,8);
            if(tick10%10==0)
                Jewel10(dial10,mount10+axis10*.006f,slope10*spin10,.0044f,.0062f,.0033f);
            if(tick10==0)continue;
            float spike10=tick10%15==0?.023f:.009f;
            var root10=Radial10(angle10,.201f);
            dial10.M(P.steel,edge10).Rod(root10,root10+Radial10(angle10,spike10),.006f,.0006f,6);
        }

        var pivot10=V(0,.134f,-.179f);
        var lean10=Q(11,-15,-17);
        foreach(int sign10 in Both) {
            dial10.M(P.gold,brass10).Rod(Y(sign10*.166f),Y(sign10*.194f),.004f,.006f,8);
            dial10.Rod(slope10*X(sign10*.141f),slope10*X(sign10*.166f),.005f,.007f,8);
            // Swept brackets terminate just inside the occipital bone.
            var anchor10=Quaternion.Inverse(lean10)*(V(.057f*sign10,.038f,-.061f)-pivot10);
            var hinge10=slope10*X(sign10*.15f);
            dial10.M(P.steel,jet10).Curve(anchor10,V(.123f*sign10,-.071f,.043f),hinge10,.012f,.007f,10,7);
            dial10.M(P.gold,brass10).Rod(hinge10-slope10*Z(.01f),hinge10+slope10*Z(.01f),.009f,.009f,10);
            Jewel10(dial10,hinge10+slope10*Z(.01f),slope10,.006f,.006f,.0038f);

            // A pointed double arch holds the north stone clear of the hair.
            dial10.M(P.steel,jet10).Curve(V(0,.157f,.008f),V(sign10*.079f,.21f,.016f),
                V(0,.269f,.01f),.006f,.0035f,14,7);
            dial10.M(P.gold,brass10).Curve(V(0,.165f,.014f),V(sign10*.068f,.211f,.019f),
                V(0,.262f,.015f),.0025f,.0018f,12,6);
            dial10.Rod(V(sign10*.037f,.211f,.014f),V(sign10*.022f,.211f,.02f),.004f,.003f,7);
        }
        dial10.M(P.gold,brass10).Rod(V(0,.25f,.017f),V(0,.275f,.01f),.005f,.0006f,8);
        Jewel10(dial10,V(0,.211f,.02f),I,.026f,.047f,.016f);
        dial10.Finish(skull,"Оракул бездны • Чёрная астролябия",pivot10,lean10);

        // A split gorget follows the neckline. The central stole and chest
        // stay exposed, even when the head turns away from the torso.
        foreach(int side10 in Both) {
            Vector3 Band10(float t10) {
                float a10=side10*(.39f+2.76f*t10);
                return V(.164f*Sin(a10),.449f+.022f*t10,.151f*Cos(a10));
            }
            collar10.M(P.steel,jet10).Tube(28,8,Band10,t10=>.012f,U,1.18f);
            collar10.M(P.gold,brass10).Tube(28,5,t10=>Band10(t10)+Y(.011f),t10=>.0026f,U);
            var clasp10=Band10(0)+Z(.003f);
            collar10.M(P.gold,brass10).Ball(clasp10,V(.016f,.018f,.017f),10);
            Jewel10(collar10,clasp10+Z(.016f),I,.008f,.012f,.006f);
            for(int plate10=0;plate10<7;plate10++) {
                float t10=(plate10+.5f)/7;
                float angle10=side10*(.39f+2.76f*t10);
                var seat10=Band10(t10);
                var tilt10=Q(0,angle10*Rad2Deg)*Q(21,0,-side10*9);
                float height10=.037f+.058f*Sin(PI*t10)+(plate10%2==0?.011f:0);
                Vector3 Petal10(float u10,float v10) {
                    float width10=.001f+.031f*(1-v10)*(.88f+1.6f*v10);
                    float ridge10=.001f+.009f*(1-v10*v10);
                    return seat10+tilt10*V(width10*Sin(u10),height10*v10,
                        ridge10*Cos(u10)+.014f*v10*v10);
                }
                collar10.M(P.steel,plate10%2==0?0x41384e:jet10).Grid(8,6,
                    (i10,j10)=>Petal10(Tau*i10/8,j10/6f),.134f,height10,true);
                collar10.M(P.gold,brass10).Tube(6,5,along10=>Petal10(0,along10),along10=>.0025f-.0013f*along10,Rt);
                var socket10=Petal10(0,.27f);
                collar10.Rod(socket10-tilt10*Z(.004f),socket10+tilt10*Z(.003f),.009f,.007f,8);
                Jewel10(collar10,socket10+tilt10*Z(.003f),tilt10,.0055f,.007f,.004f);
            }
        }
        collar10.Finish(chest,"Оракул бездны • Воротник затмения");
    }
}
