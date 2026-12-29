using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    // Cantor 04. Coordinates below are in bone space; the 1.038 root
    // scale is already inherited by both ornaments.
    void DressOrder04(){
        if(id!=4)return;
        const int sun04=0xffd185, old04=0xb36a30, rim04=0xffe6a8;
        var fan04=new Carve();

        // The large flight feathers radiate from a comb on the back.
        // Coverts overlap their roots from the front. Each vane has its
        // own scallops, raised spine and swept, split outer edge.
        void Feather04(int side04,int index04,bool short04){
            float rank04=index04/(short04?4f:7f);
            float phase04=index04*2.39f+side04*.63f;
            float a04=Lerp(short04?.28f:.119f,short04?1.52f:1.715f,rank04);
            var ray04=V(side04*Sin(a04),Cos(a04),0);
            var cross04=V(Cos(a04),-side04*Sin(a04),0);
            float reach04=(short04?.317f:.494f)-rank04*.066f+.016f*Sin(phase04);
            float breadth04=short04?.052f:.059f;
            var base04=V(side04*(.089f+.044f*rank04),.362f-.026f*rank04,-.174f);
            Vector3 Stem04(float along04){
                float arc04=along04*(1-along04);
                float bend04=side04*(.104f*arc04-.018f*along04*along04);
                float bow04=(short04?.012f:-.033f)*along04-.133f*arc04;
                return base04+ray04*(reach04*along04)+cross04*bend04+Z(bow04-.018f*rank04*along04);
            }
            Vector3 Vane04(float along04,float across04){
                float edge04=Abs(across04);
                float spread04=Pow(Max(.001f,Sin(PI*along04)),.69f)*(.71f+.43f*along04);
                float width04=breadth04*spread04*(1+.11f*side04*across04);
                float sweep04=.054f*edge04*spread04;
                float z04=width04*(.23f*across04*Sin(phase04+along04*3)-.32f*edge04*edge04);
                return Stem04(along04)+cross04*(width04*across04)+ray04*sweep04+Z(z04);
            }
            foreach(int vane04 in Both){
                int nick04=6+(index04+vane04+2)%5;
                int blue04=vane04==side04?0x384051:0x252635;
                int violet04=short04?0x50495e:0x41485a;
                fan04.M(P.black,blue04);
                fan04.Grid(4,16,(i04,j04)=>{
                    float v04=j04/16f;
                    float u04=(vane04<0?i04-4:i04)*.25f;
                    bool cut04=j04==nick04||j04==nick04+4;
                    if(cut04&&Abs(u04)>.74f)
                        u04*=Abs(u04)>.99f?.53f:.7f;
                    fan04.T(j04==16?0x777387:i04==2&&j04%2==0?0x596378:
                        (j04+index04)%3==0?violet04:blue04);
                    return Vane04(v04,u04);
                },breadth04,reach04);
            }
            fan04.M(P.black,0x897e74).Tube(12,5,t04=>Stem04(t04)+Z(.001f),
                t04=>Lerp(.0053f,.00055f,t04),F,.76f);
            fan04.M(P.gold,old04).Rod(Stem04(.031f),Stem04(.17f),.006f,.0038f,6,false);

            // Pointed inlays repeat the mask's brow arches on six pinions.
            if(!short04&&(index04==1||index04==4||index04==6)){
                foreach(int dir04 in Both){
                    fan04.T(sun04).Tube(7,4,t04=>Vane04(.63f+.20f*t04,
                        dir04*.52f*Sin(PI*t04))+Z(.0032f),t04=>.00165f,F);
                }
            }
        }

        foreach(int s04 in Both){
            for(int n04=0;n04<8;n04++)Feather04(s04,n04,false);
            for(int k04=0;k04<5;k04++)Feather04(s04,k04,true);
            var mount04=V(s04*.11f,.344f,-.176f);
            var end04=V(s04*.206f,.411f,-.097f);
            fan04.M(P.gold,old04).Curve(V(0,.307f,-.168f),V(s04*.125f,.291f,-.231f),end04,.013f,.009f,12,7);
            fan04.T(sun04).Curve(mount04,V(s04*.155f,.488f,-.195f),V(s04*.18f,.467f,-.045f),.011f,.006f,12,6);
            fan04.T(rim04).Ring(mount04,.036f,.004f,Q(90),16,5,1.34f);
            fan04.T(sun04).Ball(mount04,V(.029f,.038f,.013f),10);
            fan04.M(P.black,0x493545).Ball(mount04-Z(.012f),V(.014f,.025f,.008f),8);
        }
        fan04.Finish(chest,"Солистка праха • Опахало чёрных перьев");

        // The skull pivot lies 91 mm above the Cranium mesh origin.
        // Wrap the nose and cheekbones while leaving the mouth and eyes open.
        var mask04=new Carve();
        foreach(int sign04 in Both){
            Vector3 Leaf04(float u04,float v04){
                float edge04=-.011f+.008f*Sin(PI*u04)-.021f*Bump(.35f,.68f,.82f,u04)+.018f*S(.7f,1,u04);
                float brow04=.047f-.036f*S(.03f,.25f,u04)+.022f*S(.45f,.87f,u04)+.017f*Bump(.82f,.935f,1,u04);
                float depth04=.124f-.029f*S(.01f,.36f,u04)-.009f*S(.4f,.78f,u04)-.026f*S(.825f,1,u04)-.002f*S(.46f,.22f,u04);
                depth04+=.003f*Sin(PI*v04)-.009f*S(.012f,.046f,Lerp(edge04,brow04,v04))*(1-S(.1f,.29f,u04));
                return V(sign04*.083f*u04,Lerp(edge04,brow04,v04),depth04);
            }
            mask04.M(P.gold,sun04).Patch(18,6,(u04,v04)=>Leaf04(sign04>0?u04:1-u04,v04),.085f,.046f);
            mask04.T(rim04).Tube(18,5,t04=>Leaf04(t04,1),t04=>.0022f);
            mask04.T(old04).Tube(18,5,t04=>Leaf04(t04,0),t04=>.002f);

            // Hollow arches make the eyes readable through the gold.
            Vector3 Arch04(float t04){
                var p04=Leaf04(.08f+.80f*t04,1);
                var a04=Leaf04(.08f,1);var b04=Leaf04(.88f,1);
                float rise04=Sin(t04*PI);
                p04.y=Lerp(a04.y,b04.y,t04)+.024f*rise04;
                p04.z+=rise04*(-.002f+.005f*Cos(t04*PI)-.005f*S(.35f,.68f,t04));
                return p04;
            }
            mask04.T(sun04).Tube(16,6,Arch04,t04=>.0036f+.0013f*Sin(PI*t04),F,.58f);
            mask04.T(rim04).Tube(12,4,t04=>Arch04(t04)+Z(.0026f),t04=>.00094f);
            for(int j04=0;j04<3;j04++){
                float start04=.33f+j04*.141f;
                mask04.T(old04).Tube(6,4,t04=>Leaf04(start04+.157f*t04,.14f+.73f*t04)+Z(.0008f),
                    t04=>Lerp(.0015f,.00056f,t04));
            }
            var stud04=Leaf04(.906f,.59f);
            mask04.T(sun04).Curve(stud04,V(sign04*.103f,.032f,.024f),V(sign04*.077f,.014f,-.023f),.0037f,.0022f,11,6);
            mask04.T(rim04).Orb(stud04+Z(.002f),.0056f,8);
        }
        mask04.T(rim04).Curve(V(0,-.011f,.124f),V(0,.011f,.132f),V(0,.047f,.115f),.0014f,.0024f,10,5);
        mask04.T(old04).Ball(V(0,.039f,.12f),V(.008f,.013f,.004f),8,Q(0,0,45));
        mask04.T(0x812d27).Ball(V(0,.039f,.123f),V(.0047f,.008f,.003f),8);
        mask04.Finish(skull,"Солистка праха • Золотая полумаска");
    }
}
