using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown24()
    {
        const int amber24=0xf4a634, light24=0xffdb81, shade24=0x9b4917, ember24=0xffbc47;
        Vector3 Radius24(float a24)=>V(Sin(a24),Cos(a24),0);
        Vector3 Across24(float a24)=>V(Cos(a24),-Sin(a24),0);

        // A repousse lozenge with a high arris and a separately modelled back.
        void Point24(Carve c24,Vector3 root24,Vector3 length24,Vector3 half24,Vector3 depth24){
            var foot24=root24+length24*.31f;
            var right24=foot24+half24;
            var left24=foot24-half24;
            var end24=root24+length24;
            var high24=foot24+depth24;
            var low24=foot24-depth24*.48f;
            c24.T(amber24).Face(root24,right24,high24);
            c24.T(light24).Face(right24,end24,high24);
            c24.T(0xd88624).Face(end24,left24,high24);
            c24.T(shade24).Face(left24,root24,high24);
            c24.Face(right24,root24,low24);
            c24.T(0xc87824).Face(end24,right24,low24);
            c24.Face(left24,end24,low24);
            c24.T(shade24).Face(root24,left24,low24);
        }

        // Close a swept section in its current mesh space. Only the rim is
        // capped. The space between the two blades of each ray stays open.
        void Cap24(Carve c24,int start24,int step24,int count24,Vector3 normal24,bool reverse24){
            Vector3 center24=O;
            for(int j24=0;j24<count24;j24++)center24+=c24.pos[start24+j24*step24];
            int fan24=c24.Pt(center24/count24,normal24,.5f,.5f);
            for(int j24=0;j24<count24;j24++){
                int k24=start24+j24*step24;
                c24.Tri(fan24,reverse24?k24+step24:k24,reverse24?k24:k24+step24);
            }
        }

        // The shut eyelid appears above the real eyes and on both bracers.
        // Work in multiples of the medallion radius, then restore mesh space.
        void Seal24(Carve c24,Vector3 center24,Quaternion q24,float radius24){
            c24.At(center24,q24,radius24).M(P.gold);
            for(int j24=0;j24<12;j24++){
                float a24=Tau*j24/12;
                var dir24=Radius24(a24);
                Point24(c24,dir24*.73f,dir24*((j24%3==0)?.74f:.52f),
                    Across24(a24)*.163f,Z(.165f));
            }
            c24.T(0xad5819).Ball(O,V(.875f,.875f,.251f),16);
            c24.T(light24).Ring(Z(.04f),.866f,.081f,Q(90),32,7);
            c24.T(0xdf8628).Ring(Z(.183f),.639f,.039f,Q(90),32,6);
            c24.T(0x632907).Curve(V(-.60f,.10f,.21f),V(0,-.39f,.373f),
                V(.60f,.10f,.21f),.074f,.074f,12,6);
            c24.M(P.star,ember24).Curve(V(-.58f,.128f,.269f),V(0,-.33f,.459f),
                V(.58f,.128f,.269f),.037f,.037f,12,6);
            c24.Orb(V(0,-.397f,.25f),.089f,8);
            c24.At();
        }

        // The original rotating eclipse is centred behind the skull. Keep the
        // long outer rays on the torso so their short lower sector stays down.
        var pivot24=n[222];
        var hub24=body.InverseTransformPoint(pivot24.position);
        var sun24=new Carve();
        float[] rim24={0,0,.048f,.114f,.184f,.28f,.38f,.50f,.69f,.82f,.92f,1,1,.48f,0};
        float[] lip24={-.48f,.44f,.83f,1,.63f,.41f,.75f,1,.50f,.49f,.95f,.65f,-.46f,-1,-.48f};
        int[] gilt24={shade24,amber24,light24,0xffd973,0xb65a14,shade24,amber24,0xffe6a1,
            0xc9741e,0x964214,light24,amber24,shade24,0xc17a29,shade24};
        sun24.M(P.gold).Grid(168,14,(i24,j24)=>{
            float a24=Tau*i24/168;
            float radius24=.919f+.164f*rim24[j24];
            return Radius24(a24)*radius24+Z(.044f*lip24[j24]+.0028f*Cos(24*a24));
        },6.32f,.46f,true,true);
        for(int j24=0;j24<=14;j24++)for(int i24=0;i24<=168;i24++)
            sun24.colors[j24*169+i24]=C(gilt24[j24]);
        sun24.T(light24).Ring(Z(.041f),.936f,.014f,Q(90),144,7);
        sun24.T(amber24).Ring(Z(.04f),1.071f,.015f,Q(90),144,7);
        sun24.M(P.star,ember24).Ring(Z(.047f),1.001f,.0065f,Q(90),144,5);

        float[] span24={0,.07f,.23f,.38f,.53f,.72f,.91f,1,1,.62f,.16f,0,0};
        float[] relief24={.18f,.61f,.48f,.75f,1,.66f,.44f,.23f,-.29f,-.58f,-.48f,-.21f,.18f};
        int[] gold24={shade24,0xffc460,0xb7621f,amber24,0xffe69b,0xf5a639,
            0xc57427,light24,0xa75218,0xe79635,0xb45a1d,shade24,shade24};
        float[] station24={0,.10f,.19f,.32f,.48f,.60f,.72f,.84f,.935f,1};
        float[] breadth24={.79f,1,.94f,.82f,.69f,.54f,.385f,.238f,.108f,.026f};
        float[] opening24={0,0,.128f,.272f,.168f,.076f,0,0,0,0};
        for(int ray24=0;ray24<24;ray24++){
            float a24=Tau*ray24/24;
            var along24=Radius24(a24);
            var across24=Across24(a24);
            float peak24=ray24%6==0 ? 1.87f : ray24%2==0 ? 1.67f : 1.439f;
            peak24=Min(peak24,1.161f/Max(.01f,-along24.y));
            float height24=peak24-1.042f;
            float width24=ray24%2==0 ? .114f:.092f;
            float thick24=Min(.058f,.173f*height24);
            for(int sign24=-1;sign24<=1;sign24+=2){
                int first24=sun24.pos.Count;
                sun24.M(P.gold,amber24).Grid(12,9,(i24,j24)=>{
                    int k24=sign24>0 ? i24:12-i24;
                    float h24=station24[j24];
                    float w24=Lerp(opening24[j24],breadth24[j24],span24[k24]);
                    float z24=thick24*(relief24[k24]*(1-.80f*h24)+.32f*Sin(PI*h24));
                    return along24*(1.042f+height24*h24)+across24*(sign24*width24*w24)+Z(z24);
                },width24*2.7f,height24,true);
                for(int j24=0;j24<=9;j24++)for(int i24=0;i24<=12;i24++){
                    int k24=sign24>0 ? i24:12-i24;
                    int tint24=j24==1 && k24<6 ? 0xb76116:gold24[k24];
                    sun24.colors[first24+j24*13+i24]=C(tint24);
                }
                Cap24(sun24,first24,1,12,-along24,true);
                Cap24(sun24,first24+117,1,12,along24,false);

                // A narrow luminous wire traces the two lips of the piercing.
                var wire24=across24*(sign24*width24);
                sun24.M(P.star,0xff9a27).Curve(
                    along24*(1.042f+.115f*height24)+wire24*.058f+Z(.54f*thick24),
                    along24*(1.042f+.26f*height24)+wire24*.49f+Z(.69f*thick24),
                    along24*(1.042f+.68f*height24)+wire24*.038f+Z(.45f*thick24),
                    .0044f,.0016f,6,5);
            }
            var stud24=along24*1.001f+Z(.054f);
            sun24.M(P.gold,0xc7791c).Ball(stud24,V(.035f,.035f,.021f),8,I,.74f);
            sun24.M(P.star,0xffda73).Orb(stud24+Z(.016f),.014f,6);
            float b24=a24+PI/24;
            var mid24=Radius24(b24);
            float fork24=Min(.263f,1.151f/Max(.01f,-mid24.y)-1.049f);
            sun24.M(P.gold);
            Point24(sun24,mid24*1.049f-Z(.012f),mid24*fork24,Across24(b24)*.047f,Z(.049f));
        }
        sun24.Finish(body,"Слепое солнце • расколотая корона",hub24-Z(.395f));

        // This smaller pierced dial follows the original axial spell rotation.
        var dial24=new Carve();
        dial24.M(P.gold,light24).Ring(O,.808f,.016f,Q(90),144,6);
        for(int j24=0;j24<12;j24++){
            float a24=Tau*j24/12;
            var foot24=Radius24(a24)*.808f;
            for(int side24=-1;side24<=1;side24+=2){
                var tip24=Radius24(a24+side24*PI/12)*.989f;
                var bend24=Radius24(a24+side24*.026f)*1.012f;
                dial24.M(P.gold,amber24).Curve(foot24,bend24+Z(.041f),tip24,.014f,.009f,10,6);
            }
            dial24.T(0xb96019).Ball(foot24,V(.042f,.042f,.022f),8);
            dial24.M(P.star,0xffcb57).Orb(foot24+Z(.019f),.018f,6);
        }
        dial24.Finish(pivot24,"Слепое солнце • вращающийся венец",Z(-.220f));

        // On the original face the lit eyes occupy y = .008 to .037.
        // Span the brow above them, turning down only outside the sockets.
        var mask24=new Carve();
        Vector3 Brow24(int sign24,float t24,float h24,float d24){
            float turn24=S(.74f,1,t24);
            float arch24=Sin(PI*t24);
            float bottom24=.056f+.026f*arch24-.077f*turn24;
            float top24=.145f+.015f*arch24+.026f*S(.54f,.80f,t24)-.112f*turn24;
            float z24=.249f-.068f*t24*t24-.074f*turn24;
            return V(sign24*.224f*t24,Lerp(bottom24,top24,h24),z24+d24);
        }
        float[] browH24={0,.064f,.14f,.22f,.39f,.53f,.73f,.92f,1,1,.65f,.14f,0};
        float[] browD24={0,.009f,.012f,.004f,.007f,.016f,.007f,.011f,.006f,-.006f,-.012f,-.011f,0};
        for(int s24=-1;s24<=1;s24+=2){
            int start24=mask24.pos.Count;
            mask24.M(P.gold,amber24).Grid(40,12,(i24,j24)=>{
                float t24=s24<0 ? 1f-i24/40f : i24/40f;
                return Brow24(s24,t24,browH24[j24],browD24[j24]);
            },.29f,.22f,false,true);
            for(int j24=0;j24<=12;j24++)for(int i24=0;i24<=40;i24++)
                mask24.colors[start24+j24*41+i24]=C(gold24[j24]);
            Cap24(mask24,start24+(s24<0?0:40),41,12,X(s24),s24>0);
            mask24.T(0x9b4917).Rod(V(s24*.195f,.058f,.102f),
                Brow24(s24,.865f,.56f,-.007f),.021f,.017f,10);
            mask24.M(P.star,0xffbc47).Tube(24,6,
                t24=>Brow24(s24,t24,.121f,.013f),t24=>.0026f,U);
            for(int j24=0;j24<3;j24++){
                var foot24=Brow24(s24,.55f+j24*.098f,.53f,.012f);
                var sweep24=V(s24*(.052f+.016f*j24),.108f-.018f*j24,-.047f);
                var right24=Vector3.Cross(sweep24,F).normalized;
                mask24.M(P.gold);
                Point24(mask24,foot24,sweep24,right24*.016f,Z(.012f));
                mask24.T(light24).Orb(foot24+Z(.008f),.006f,7);
            }
        }
        Seal24(mask24,V(0,.137f,.267f),I,.047f);
        mask24.Finish(face,"Слепое солнце • золотые веки");

        // Both Royal vambrace meshes run along local +Z, with the opposite
        // arm reflected by the rig. The socket and the fingers stay untouched.
        float[] cuffZ24={0,0,.065f,.16f,.31f,.70f,.85f,.94f,1,1,0};
        float[] cuffR24={-.014f,0,.009f,.010f,.002f,.002f,.010f,.009f,0,-.013f,-.014f};
        for(int arm24=0;arm24<2;arm24++){
            var cuff24=new Carve();
            cuff24.M(P.gold,0xc6731f).Grid(48,10,(i24,j24)=>{
                float t24=cuffZ24[j24];
                float a24=Tau*i24/48;
                float r24=.127f-.016f*t24+cuffR24[j24];
                return V(Cos(a24)*r24,Sin(a24)*r24,.349f+.116f*t24);
            },.77f,.28f,true,true);
            cuff24.T(light24).Ring(Z(.364f),.135f,.006f,Q(90),48,6);
            cuff24.T(amber24).Ring(Z(.449f),.123f,.006f,Q(90),48,6);
            for(int j24=0;j24<12;j24++){
                var dir24=Radius24(Tau*j24/12);
                var cross24=Vector3.Cross(F,dir24);
                Point24(cuff24,dir24*.133f+Z(.365f),Z(.085f)-dir24*.012f,
                    cross24*.024f,dir24*.011f);
            }
            var side24=V(.968f,.251f,0).normalized;
            var front24=(side24+Z(.265f)).normalized;
            var seat24=Z(.407f)+side24*.148f;
            cuff24.T(shade24).Rod(seat24-front24*.035f,seat24,.059f,.068f,16);
            Seal24(cuff24,seat24,Quaternion.LookRotation(front24,F),.074f);
            cuff24.Finish(arms[arm24].lower,arm24==0 ?
                "Слепое солнце • левое светило":"Слепое солнце • правое светило");
        }
    }
}
