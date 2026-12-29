using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown14(){
        // All dimensions are local metres on morok.dcm (unit root scale).
        const int void14=0x171323,stone14=0x302641,iris14=0x634980,edge14=0xa285ce;
        const int sun14=0xfebf5c,brass14=0xc98942,light14=0xffc15d,lilac14=0xca9aff;
        const float orbit14=2.28f;
        Vector3 centre14=V(0,3.015f,-2.36f);
        var wheel14=new Carve();
        var saddle14=new Carve();
        var diadem14=new Carve();
        Vector3 Dial14(float angle14,float radius14,float z14=0){
            return V(Sin(angle14)*radius14,Cos(angle14)*radius14,z14);
        }

        // Two pyramids with a real girdle. Rotate the long axis in the
        // plane of the setting so the jewel has depth from either eye.
        void Jewel14(Carve c14,Vector3 p14,Quaternion q14,float w14,float h14,float d14){
            Vector3 x14=q14*X(w14),y14=q14*Y(h14),z14=q14*Z(d14);
            Vector3 a14=p14+x14,b14=p14+y14,e14=p14-x14,f14=p14-y14;
            c14.Face(a14,b14,p14+z14);c14.Face(b14,e14,p14+z14);
            c14.Face(e14,f14,p14+z14);c14.Face(f14,a14,p14+z14);
            c14.Face(b14,a14,p14-z14);c14.Face(e14,b14,p14-z14);
            c14.Face(f14,e14,p14-z14);c14.Face(a14,f14,p14-z14);
        }

        // An eight-sided, swept lancet. One cutting edge carries a gold
        // bevel, and a narrow hot seam runs along the raised central arris.
        void Lancet14(Carve c14,Vector3 a14,Vector3 b14,Vector3 e14,
                     Vector3 face14,float width14,float depth14,int colour14){
            Vector3 Section14(float t14,float across14,float relief14){
                var tangent14=VL(b14-a14,e14-b14,t14).normalized;
                var side14=Vector3.Cross(tangent14,face14).normalized;
                var out14=Vector3.Cross(side14,tangent14);
                float taper14=Max(.006f,(.59f+.68f*Sin(t14*PI))*(1-t14*t14));
                return Bez(a14,b14,e14,t14)+taper14*
                       (side14*(across14*width14)+out14*(relief14*depth14));
            }
            c14.M(P.steel).Grid(8,14,(i14,j14)=>{
                float angle14=Tau*i14/8;
                c14.T(i14==0||i14==8?edge14:i14==1?iris14:i14==7?stone14:void14);
                return Section14(j14/14f,Sin(angle14),Cos(angle14));
            },4*width14,(e14-a14).magnitude,true);
            // The roots are visible from below, especially on a raised fist.
            Vector3 Heel14(int i14){
                float rimAngle14=Tau*i14/8;
                return Section14(0,Sin(rimAngle14),Cos(rimAngle14));
            }
            c14.T(stone14);
            for(int j14=0;j14<8;j14++)c14.Face(a14,Heel14(j14+1),Heel14(j14));
            c14.M(P.gold,sun14).Tube(14,5,t14=>Section14(t14,1,0),
                t14=>width14*.103f*(1-.98f*t14*t14),face14);
            c14.M(P.star,colour14).Tube(14,5,t14=>Section14(t14,0,1),
                t14=>width14*.065f*Max(.02f,Sin(PI*t14)),face14);
        }

        // Join two different circular arcs at the horns. The concave edge
        // is hollow all the way through, including from the back of the wing.
        void Moon14(Carve c14,Vector3 at14,Quaternion orientation14,float size14){
            c14.At(at14,orientation14,size14);
            const float arc14=2.17f,lift14=.19f;
            float x14=.51f*Sin(arc14),y14=-.51f*Cos(arc14)-lift14;
            float radius14=Sqrt(x14*x14+y14*y14),inside14=Atan2(x14,-y14);
            Vector3 Phase14(float u14,float thickness14,float z14){
                float k14=(2*u14-1)*.998f;
                Vector3 outer14=V(.51f*Sin(k14*arc14),-.51f*Cos(k14*arc14),0);
                Vector3 inner14=V(radius14*Sin(k14*inside14),lift14-radius14*Cos(k14*inside14),0);
                return VL(outer14,inner14,thickness14)+Z(z14*Pow(1-k14*k14,.72f));
            }
            c14.M(P.steel).Grid(34,12,(i14,j14)=>{
                int facet14=Min(j14,12-j14);
                float f14=facet14==0?0:facet14==1?.11f:facet14==2?.27f:
                          facet14==3?.47f:facet14==4?.79f:facet14==5?.94f:1;
                float z14=facet14==1?.046f:facet14==2?.072f:facet14==3?.113f:
                          facet14==4?.078f:facet14==5?.041f:0;
                c14.T(facet14==0||facet14==6?edge14:facet14==1?iris14:
                      facet14==3?stone14:facet14==5?0x8963bb:void14);
                return Phase14(i14/34f,f14,j14<6?z14:-z14);
            },1.94f*size14,.71f*size14,false,true);
            c14.M(P.gold,sun14).Tube(28,5,t14=>Phase14(t14,.11f,.046f),
                t14=>.013f*Max(.03f,Sin(t14*PI)),F);
            c14.T(brass14).Tube(28,5,t14=>Phase14(t14,.47f,.113f),
                t14=>.010f*Max(.03f,Sin(t14*PI)),F);
            c14.M(P.star,light14).Tube(28,5,t14=>Phase14(t14,.94f,.041f),
                t14=>.015f*Max(.02f,Sin(t14*PI)),F);
            Jewel14(c14.M(P.gold,brass14),V(0,-.377f,.112f),I,.061f,.097f,.039f);
            Jewel14(c14.M(P.star,lilac14),V(0,-.377f,.142f),I,.032f,.054f,.023f);
            c14.At();
        }

        // Eclipse wheel. A broad folded rim and a thin second orbit leave
        // a real opening, with no disc or billboard over the boss.
        var profile14=new (float r14,float z14,int tint14)[]{
            (-.14f,.065f,iris14),(-.109f,.117f,edge14),(-.081f,.120f,stone14),
            (-.055f,.084f,void14),(.018f,.161f,iris14),(.080f,.101f,void14),
            (.119f,.112f,stone14),(.149f,.067f,edge14),(.149f,-.066f,stone14),
            (.097f,-.116f,void14),(.005f,-.151f,iris14),(-.095f,-.100f,stone14),
            (-.14f,-.066f,void14)
        };
        wheel14.M(P.steel).Grid(144,13,(i14,j14)=>{
            var band14=profile14[j14%13];
            wheel14.T(band14.tint14);
            float a14=Tau*i14/144;
            return Dial14(a14,orbit14+band14.r14,band14.z14);
        },Tau*orbit14,.84f,true,true);
        wheel14.M(P.gold,brass14).Ring(Z(.109f),orbit14+.118f,.019f,Q(90),128,6);
        wheel14.T(sun14).Ring(Z(.116f),orbit14-.108f,.015f,Q(90),128,6);
        wheel14.T(brass14).Ring(O,orbit14-.25f,.025f,Q(90),112,6);
        wheel14.M(P.star,light14).Ring(Z(.066f),orbit14-.14f,.010f,Q(90),128,5);
        for(int i14=0;i14<24;i14++){
            float a14=Tau*i14/24;
            var q14=Q(0,0,-a14*Rad2Deg);
            var boss14=Dial14(a14,orbit14+.018f,.161f);
            wheel14.M(P.gold,brass14).Rod(Dial14(a14,orbit14-.25f),Dial14(a14,orbit14-.125f),.018f,.033f,6);
            Jewel14(wheel14.T(sun14),boss14,q14,.056f,.110f,.041f);
            Jewel14(wheel14.M(P.star,i14%3==0?light14:lilac14),boss14+Z(.030f),q14,.023f,.057f,.031f);
            for(int j14=1;j14<=2;j14++){
                float tick14=a14+Tau*j14/72;
                wheel14.M(P.gold,brass14).Box(Dial14(tick14,orbit14,.148f),V(.019f,.089f,.024f),Q(0,0,-tick14*Rad2Deg));
            }
        }
        for(int i14=-3;i14<=3;i14++){
            int index14=Abs(i14);
            float a14=i14*PI/4;
            float size14=index14==0?1.38f:index14==1?1.13f:index14==2?.97f:.71f;
            Moon14(wheel14,Dial14(a14,orbit14+.082f+.51f*size14,.014f),
                   Q(0,0,-45*i14),size14);
        }
        for(int i14=0;i14<8;i14++){
            float a14=Tau*(i14+.5f)/8;
            var q14=Q(0,0,-a14*Rad2Deg);
            float h14=i14==3||i14==4?.178f:.276f;
            Vector3 p14=Dial14(a14,orbit14+.105f+h14);
            Jewel14(wheel14.M(P.steel,iris14),p14,q14,.083f,h14,.085f);
            Jewel14(wheel14.M(P.star,light14),p14+Z(.067f),q14,.023f,h14*.54f,.040f);
        }
        wheel14.Finish(body,"Затмение • семь лун",centre14);

        // Two curved stays meet the wheel below its centre. At wing-root
        // height the stays run inside the paired scapular pivots.
        Lancet14(saddle14,V(0,.796f,-.322f),V(0,1.36f,-.599f),V(0,2.02f,-.396f),
                 -F,.146f,.076f,light14);
        for(int s14=-1;s14<=1;s14+=2){
            var foot14=V(.186f*s14,1.51f,-.4f);
            var elbow14=V(.311f*s14,1.92f,-1.51f);
            var clasp14=centre14+Dial14(s14*PI*.9f,orbit14);
            Vector3 Stay14(float t14)=>Bez(foot14,elbow14,clasp14,t14);
            saddle14.M(P.steel,stone14).Tube(24,10,Stay14,t14=>Lerp(.101f,.065f,t14),Rt,.91f,.075f);
            for(int j14=-1;j14<=1;j14+=2){
                saddle14.M(j14<0?P.gold:P.star,j14<0?sun14:light14);
                saddle14.Tube(24,5,t14=>Stay14(t14)+X(j14*Lerp(.091f,.059f,t14)),
                    t14=>.013f,U);
            }
            for(int j14=0;j14<3;j14++){
                float t14=.105f+.402f*j14;
                var angle14=Quaternion.FromToRotation(U,VL(elbow14-foot14,clasp14-elbow14,t14).normalized);
                saddle14.M(P.gold,sun14).Ring(Stay14(t14),Lerp(.101f,.065f,t14),.018f,angle14,14,5);
                float rise14=.238f*j14;
                Lancet14(saddle14,V(.047f*s14,.932f+rise14,-.393f),
                    V(.291f*s14,1.002f+rise14,-.512f),
                    V(.427f*s14,1.226f+rise14,-.551f),-F,.082f,.043f,
                    j14==2?lilac14:light14);
            }
        }
        saddle14.Finish(body,"Затмение • золотой хребет");

        // A coronet above the occiput. Even the lowest front point clears
        // the eye line. The narrow feet clasp the two original horn roots.
        Vector3 seat14=V(0,.642f,.193f);
        diadem14.M(P.steel).Grid(72,10,(i14,j14)=>{
            float a14=Tau*i14/72,b14=Tau*j14/10;
            diadem14.T(j14==1||j14==9?iris14:j14==0||j14==10?stone14:void14);
            return seat14+V(Sin(a14)*(.553f+.045f*Cos(b14)),.084f*Sin(b14),
                            Cos(a14)*(.253f+.045f*Cos(b14)));
        },2.63f,.41f,true,true);
        for(int s14=-1;s14<=1;s14+=2){
            diadem14.M(P.gold,sun14).Ring(seat14+Y(.067f*s14),.577f,.016f,I,64,6,.48f);
            var socket14=V(.247f*s14,.554f,.242f);
            var pin14=V(.284f*s14,.637f,.403f);
            diadem14.T(brass14).Rod(socket14,pin14,.044f,.058f,10);
            Jewel14(diadem14.T(sun14),pin14+Z(.057f),I,.065f,.091f,.054f);
            Jewel14(diadem14.M(P.star,lilac14),pin14+Z(.095f),I,.036f,.059f,.031f);
            Lancet14(diadem14,pin14,V(.594f*s14,.995f,.389f),
                     V(.361f*s14,1.469f,.257f),F,.124f,.064f,light14);
            Lancet14(diadem14,V(.483f*s14,.635f,.323f),V(.672f*s14,.96f,.275f),
                     V(.963f*s14,1.149f,.104f),F,.110f,.065f,lilac14);
            Lancet14(diadem14,V(.534f*s14,.646f,.128f),V(.598f*s14,.975f,-.018f),
                     V(.686f*s14,1.249f,-.166f),F,.094f,.072f,light14);
            Lancet14(diadem14,V(.246f*s14,.636f,-.031f),V(.38f*s14,.848f,-.146f),
                     V(.192f*s14,1.103f,-.277f),-F,.081f,.056f,lilac14);
        }
        Moon14(diadem14,V(0,1.008f,.456f),I,.619f);
        diadem14.M(P.gold,brass14).Rod(V(0,.831f,.456f),V(0,1.076f,.456f),.017f,.008f,8);
        Jewel14(diadem14.T(sun14),V(0,1.134f,.456f),I,.078f,.209f,.049f);
        Jewel14(diadem14.M(P.star,light14),V(0,1.134f,.495f),I,.037f,.138f,.025f);
        diadem14.Finish(face,"Затмение • венец новолуния");

        // Follow each actual claw bone. Keep the new points on the dorsal
        // knuckle plates, well above the morphing nails used by Strike.
        for(int i14=0;i14<2;i14++){
            int s14=2*i14-1;
            var cuff14=new Carve();
            Vector3 wrist14=V(-s14*.286f,.623f,-.775f).normalized;
            var band14=Quaternion.FromToRotation(U,wrist14);
            cuff14.M(P.steel,iris14).Ring(wrist14*.034f,.205f,.045f,band14,28,8);
            for(int j14=-1;j14<=1;j14+=2){
                cuff14.M(P.gold,sun14).Ring(wrist14*(.034f+.034f*j14),.222f,.012f,band14,24,5);
            }
            for(int j14=-2;j14<=2;j14++){
                float x14=.5f*j14;
                float span14=Abs(x14);
                var a14=V(x14*.159f,.002f,.234f-.045f*span14);
                var b14=V(x14*.251f,-.124f,.508f-.138f*span14);
                var e14=V(x14*.313f,-.433f+.078f*span14,.558f-.136f*span14);
                Lancet14(cuff14,a14,b14,e14,V(0,.643f,.766f),
                         .063f-.011f*span14,.043f,j14==0?lilac14:light14);
            }
            var crest14=V(0,-.116f,.438f);
            Jewel14(cuff14.M(P.gold,brass14),crest14,Q(-42),.074f,.118f,.048f);
            Jewel14(cuff14.M(P.star,light14),crest14+V(0,.023f,.026f),Q(-42),.038f,.075f,.027f);
            cuff14.Finish(arms[i14].tip,i14==0?"Затмение • левый коготь":"Затмение • правый коготь");
        }
    }
}
