using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder03()
    {
        // All dimensions below are millimetres in the monk's joint spaces.
        // Cranium sits 91 mm below Occipital joint. The hood covers the temples.
        var veil03=new Carve().At(O,I,.001f);
        Vector3 Fold03(float u03,float v03){
            float x03=85*u03;
            float bridge03=Exp(-x03*x03/275);
            float arch03=Sin(PI*Abs(u03));
            float bottom03=18-6*arch03+11*bridge03;
            float top03=54+4*arch03+6*bridge03;
            float ripple03=Sin(11*v03+2.6f*u03)+.45f*Sin(19*v03-4*u03);
            float z03=104+15*bridge03-10*u03*u03-44*Pow(Abs(u03),12);
            return V(x03,Lerp(bottom03,top03,v03)+1.4f*u03,z03+ripple03+2*Sin(PI*v03));
        }

        // The last four rows turn back under the brow and close the folded cloth.
        veil03.M(P.rag);
        veil03.Grid(48,16,(i03,j03)=>{
            float u03=i03/24f-1,v03=j03<=12?j03/12f:(16-j03)*.25f;
            veil03.T(j03>12?0x241624:j03%3==1?0x652535:0x451c30);
            return Fold03(u03,v03)-Z(j03>12&&j03<16?20:0);
        },.21f,.12f,false,true);
        foreach(int s03 in Both){
            float edge03=s03>0?1:0;
            veil03.M(P.silver,0xdbe2de).Tube(40,7,t03=>Fold03(2*t03-1,edge03),
                t03=>2.45f+.55f*Cos(Tau*t03),F,1.12f);
            veil03.T(0x89969f).Tube(40,5,t03=>Fold03(2*t03-1,edge03-s03*.105f)+Z(.65f),
                t03=>1.15f,F);

            // Each blind silver eyelid is sewn shut with three skew staples.
            Vector3 Lid03(float t03,float offset03=0){
                return Fold03(s03*(.185f+.52f*t03),.55f-.19f*Sin(PI*t03)+offset03)+Z(2.1f);
            }
            veil03.T(0xcfdad9).Tube(16,6,t03=>Lid03(t03),t03=>.85f+1.35f*Sin(PI*t03),F);
            for(int k03=1;k03<=3;k03++){
                float t03=k03*.25f;
                veil03.T(0xe4ded3).Curve(Lid03(t03-.054f,-.17f)-Z(2.8f),
                    Lid03(t03)+Z(6),Lid03(t03+.054f,.17f)-Z(2.8f),1.25f,.9f,6,5);
            }
            veil03.T(0xafbabb).Orb(Lid03(1),3.7f,8);
            // Open lancet over the nose. Its point is repeated on the cuffs.
            veil03.T(0xd0d5d3).Curve(V(0,60,120),V(s03*15,45,124),V(0,29,120),2.1f,1.3f,9,6);
        }
        veil03.T(0x687781).Ball(V(0,46,121),V(4.2f,8,3.8f),10,I,.73f);
        veil03.T(0xece6d5).Orb(V(0,30,120),3,8);
        veil03.Finish(skull,"Ловчий • Зашитый взор");

        for(int hand03=0;hand03<2;hand03++){
            var claw03=new Carve().At(O,I,.001f);
            // Wrist occurrence 1 is arms[0]. The two sets of curled fingers
            // have different lengths and spreads, even in their local frames.
            var nails03=hand03==0
                ?new[]{V(37,-162,-30),V(12,-174,-38),V(-14,-158,-42),V(-36,-133,-40),V(56,-92,-51)}
                :new[]{V(-53,-153,-40),V(-16,-142,-70),V(22,-145,-54),V(52,-133,-31),V(-73,-89,-37)};
            int sign03=hand03==0?1:-1;
            for(int digit03=0;digit03<5;digit03++){
                bool thumb03=digit03==4;
                float reach03=thumb03?56:digit03==3?77:digit03==1?111:98;
                float fan03=sign03*(thumb03?-15:(1.5f-digit03)*11);
                float bend03=thumb03?42:hand03==0?42:digit03==1?9:26;
                float width03=thumb03?8.6f:digit03==3?7.2f:9;
                var base03=nails03[digit03];
                var bow03=base03+V(.74f*fan03,-bend03,-.83f*reach03);
                var tip03=base03+V(fan03,thumb03?-26:reach03*.30f,-reach03);
                var dir03=(bow03-base03).normalized;
                var start03=base03-dir03*6;

                // Swept, fluted bone. Cross sections follow the hook tangent
                // through its return, with a darker groove on either flank.
                claw03.M(P.ivory);
                claw03.Grid(12,23,(i03,j03)=>{
                    float t03=Max(0,j03-1)/22f,a03=Tau*i03/12;
                    var tangent03=VL(bow03-start03,tip03-bow03,t03).normalized;
                    var side03=Vector3.ProjectOnPlane(Rt,tangent03).normalized;
                    var keel03=Vector3.Cross(side03,tangent03);
                    float w03=j03==0?.04f:.12f+width03*Pow(1-t03,.79f);
                    w03*=1+.105f*Cos(3*a03)+.042f*Sin(39*t03)*(1-t03);
                    claw03.T(j03<4?0x917455:j03>20?0xb7a385:
                        i03==2||i03==10?0xb8a37f:i03==0||i03==12?0xffefd1:0xe6d4ad);
                    return Bez(start03,bow03,tip03,t03)+w03*(Sin(a03)*side03+1.21f*Cos(a03)*keel03);
                },.059f,.0013f*reach03,true);
                claw03.M(P.silver,0x59646c).Rod(start03-dir03*3,start03+dir03*7,width03+1,width03+2.6f,10);
                claw03.T(0xbcc7c8).Rod(start03+dir03*5,start03+dir03*8,width03+3,width03+2,10);
            }

            // A narrow tapered bracer leaves the forearm and chest exposed.
            claw03.M(P.silver,0x53616b).Lathe(O,24,(-45f,34f,15f,-2f),(-44f,38f,20f,-2f),
                (-32f,34f,20f,-1f),(-17f,29f,20f,-1f),(-16f,25f,16f,-1f));
            claw03.T(0xb9c6c8).Ring(V(0,-43,-2),37.5f,2.1f,I,24,6,.535f);
            claw03.Ring(V(0,-18,-1),29,1.9f,I,24,6,.69f);
            foreach(int s03 in Both){
                claw03.T(0xd4dad8).Curve(V(0,-17,19),V(s03*20,-34,24),V(0,-59,15),2.6f,1,8,6);
                claw03.T(0x88969e).Curve(V(s03*14,-42,15),V(s03*20,-60,19),V(s03*29,-86,5),2.8f,.55f,8,5);
            }
            claw03.M(P.ivory,0xd9c699).Ball(V(0,-33,20),V(5,9,3.8f),10,I,.73f);
            claw03.Finish(arms[hand03].tip,"Ловчий • Когти из фаланг");
        }
    }
}
