using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown31()
    {
        const int wine31=0x5b0d27, ruby31=0xb51436, ember31=0xc31b35;
        int Dye31(int dark31,int light31,float amount31) {
            var c31=Color32.Lerp(C(dark31),C(light31),amount31);
            return (c31.r<<16)|(c31.g<<8)|c31.b;
        }

        // Two belts and a sharp apex. Separate normals make the narrow facets
        // flash independently as the claw or the abdomen turns.
        void Thorn31(Carve mesh31,Vector3 start31,Vector3 tip31,float width31,bool ice31=false) {
            var span31=tip31-start31;
            var frame31=Quaternion.FromToRotation(U,span31.normalized);
            int sides31=ice31?8:6;
            Vector3 Cut31(int index31,bool high31) {
                float a31=Tau*index31/sides31;
                float r31=width31*(high31?1f:.59f);
                return start31+span31*(high31?.29f:.038f)+frame31*V(r31*Sin(a31),0,.76f*r31*Cos(a31));
            }
            mesh31.M(ice31?P.silver:P.steel);
            for(int j31=0;j31<sides31;j31++) {
                var a31=Cut31(j31,false);
                var b31=Cut31(j31+1,false);
                var c31=Cut31(j31,true);
                var d31=Cut31(j31+1,true);
                bool even31=(j31&1)==0;
                mesh31.T(ice31?0x5b477c:wine31).Face(start31,b31,a31);
                mesh31.T(ice31?0x996c98:0x961331).Face(a31,b31,c31);
                mesh31.T(ice31?(even31?0xd4eaff:0x735b91):(even31?0xed5665:0x7d1831)).Face(c31,b31,d31);
                mesh31.T(ice31?(even31?0xe8faff:0x86a1cc):(even31?0xffaf92:0xc42940)).Face(c31,d31,tip31);
            }
        }

        var rose31=new Carve();
        // The two elytra swing apart in front of this open horseshoe. Only
        // the roots meet the tail. The vault between the ridges stays clear.
        var centre31=V(0,1.02f,-2.86f);
        Vector3 Bloom31(float angle31,float radius31,float depth31) =>
            centre31+V(radius31*Sin(angle31),.82f*radius31*Cos(angle31),depth31);
        Vector3 Arch31(float t31)=>Bloom31((-133+266*t31)*Deg2Rad,.876f,0);
        rose31.M(P.scar,wine31).Tube(88,10,Arch31,t31=>.125f+.012f*Cos(26*PI*t31),F,1.05f,.046f);
        foreach(int sign31 in Both) {
            // Interwoven strands are visible between the bases of the petals.
            Vector3 Braid31(float t31) {
                float wave31=8*Tau*t31;
                return Bloom31((-133+266*t31)*Deg2Rad,.876f+sign31*.133f*Cos(wave31),
                               sign31*.12f*Sin(wave31));
            }
            rose31.M(P.steel,0xa43042).Tube(112,6,Braid31,t31=>.028f,F);
            var heel31=V(sign31*.238f,-.044f,-2.073f);
            var bend31=V(sign31*.386f,.136f,-2.79f);
            var lip31=Arch31(sign31<0?0:1);
            rose31.M(P.scar,0x78112d).Curve(heel31,bend31,lip31,.175f,.122f,14,10);
            rose31.M(P.steel,0x9d3549).Curve(heel31+X(sign31*.095f),bend31+X(sign31*.19f),
                lip31+X(sign31*.068f),.067f,.051f,12,7);
            rose31.M(P.scar,ruby31).Ball(lip31,V(.148f,.14f,.155f),12);
        }

        void Petal31(int tier31,int index31,float degrees31) {
            float a31=degrees31*Deg2Rad;
            float phase31=index31*2.39f+tier31*.87f;
            float lean31=.052f*Sin(phase31);
            float reach31=(tier31==0?3.02f:tier31==1?2.425f:1.812f)+.106f*Cos(phase31);
            float breadth31=tier31==0?.287f:tier31==1?.242f:.217f;
            float offset31=(tier31-1)*.083f;
            float flare31=tier31==0?-.423f:tier31==1?.112f:.297f;
            float curl31=tier31==0?.185f:tier31==1?.104f:.073f;
            int base31=tier31==0?0x570b26:tier31==1?0x7d102a:0x97102b;
            int blush31=tier31==0?0xe12840:tier31==1?0xff3941:0xff6552;

            // Sweep a closed, folded section. Cross-section twist, the hollow
            // under the keel and the recurved point give depth from either eye.
            Vector3 Surface31(float u31,float t31) {
                float v31=Max(0,Sin(PI*t31));
                float aStem31=a31+lean31*t31*t31;
                float run31=Lerp(.864f,reach31,t31);
                float stand31=offset31+flare31*t31-curl31*v31+.075f*t31*t31*t31;
                var mid31=Bloom31(aStem31,run31,stand31);
                float w31=.004f+.062f*(1-t31)+breadth31*Pow(v31,.79f)*(.71f+.38f*t31);
                float h31=.004f+.048f*(1-t31)+.046f*v31;
                float edge31=Sin(u31);
                float p31=edge31*w31*(1+.048f*Sin(9*PI*t31+phase31));
                float z31=Cos(u31)*h31+v31*(.118f*edge31*edge31+.062f*edge31*Sin(phase31+3*t31));
                return mid31+V(Cos(aStem31)*p31,-.82f*Sin(aStem31)*p31,z31);
            }
            rose31.M(P.scar).Grid(20,18,(i31,j31)=>{
                float u31=Tau*i31/20,t31=j31/18f;
                float crest31=Abs(Sin(u31));
                float streak31=.49f+.29f*Sin(PI*t31)+.22f*Cos(6*u31+2*t31+phase31);
                int tone31=Dye31(base31,blush31,streak31*(.72f+.28f*Cos(u31)));
                rose31.T(Dye31(tone31,0xff846a,.6f*S(.83f,1,crest31)*t31));
                return Surface31(u31,t31);
            },4*breadth31,reach31-.864f,true);

            // Raised branching veins track the actual curved surface.
            rose31.M(P.rune,ember31).Tube(17,5,t31=>Surface31(0,.035f+.919f*t31),
                t31=>.016f-.012f*t31,F);
            foreach(int s31 in Both) {
                for(int b31=0;b31<3;b31++) {
                    float t31=.36f+.203f*b31;
                    float rim31=s31*PI*.5f;
                    var basePoint31=Surface31(rim31,t31);
                    var blade31=Surface31(rim31,t31+.078f)-basePoint31;
                    var side31=V(Cos(a31),-Sin(a31),0)*s31;
                    float length31=(.176f-.017f*b31)*(1-.14f*tier31);
                    Thorn31(rose31,basePoint31-side31*.019f,
                        basePoint31+(blade31.normalized+.72f*side31+Z(.29f)).normalized*length31,
                        .039f-.004f*b31);
                    if(b31==2)continue;
                    rose31.M(P.scar,0xff775c).Tube(5,4,
                        f31=>Surface31(rim31*.94f*f31,t31-.164f*(1-f31)),
                        f31=>.013f-.007f*f31,F);
                }
            }
            var tip31=Surface31(0,1);
            var axis31=(tip31-Surface31(0,.88f)).normalized;
            Thorn31(rose31,Surface31(0,.92f)-Z(.017f),tip31+axis31*(.223f-.043f*tier31),.052f);
            var bud31=Surface31(0,.175f);
            Thorn31(rose31,bud31-Z(.029f),bud31+Z(.108f)+V(Sin(a31),Cos(a31),0)*.087f,.046f);
        }

        for(int i31=0;i31<11;i31++)Petal31(0,i31,-100+20*i31);
        for(int i31=0;i31<12;i31++)Petal31(1,i31,-110+20*i31);
        for(int i31=0;i31<9;i31++)Petal31(2,i31,-120+30*i31);
        rose31.Finish(n[82],"Шипоцвет • Венчик багряной бездны");

        // Sickle 69 inherits the reflection of Gorget L. Both claws use the
        // same local ridge, above the heel, belly and lower cutting teeth.
        for(int claw31=0;claw31<2;claw31++) {
            var guard31=new Carve();
            Vector3 Ridge31(float t31)=>Bez(V(-.105f,.11f,.36f),V(-.405f,-.21f,.558f),
                                            V(-.438f,-.965f,.666f),t31);
            guard31.M(P.scar,wine31).Tube(18,9,Ridge31,t31=>.086f+.047f*Sin(PI*t31),F,.76f,.075f);
            foreach(int s31 in Both)
                guard31.M(P.steel,0xcd4560).Tube(16,5,
                    t31=>Ridge31(t31)+X(s31*(.061f+.044f*Sin(PI*t31)))+Z(.037f),
                    t31=>.019f,F);
            for(int j31=0;j31<5;j31++) {
                float t31=.082f+.213f*j31;
                float size31=.77f+.23f*Sin(PI*t31);
                var heel31=Ridge31(t31)+Z(.067f);
                var axis31=V(-.69f+.14f*j31,.72f-.151f*j31,1).normalized;
                var pose31=Quaternion.FromToRotation(U,axis31);
                guard31.M(P.steel,0x7d1b3d).Ball(heel31,V(.14f,.078f,.121f)*size31,10,pose31,.76f);
                guard31.M(P.rune,0xab1239).Ring(heel31+axis31*(.062f*size31),.094f*size31,
                    .012f,pose31,14,5,.88f);
                Thorn31(guard31,heel31+axis31*.018f,heel31+axis31*(.503f*size31),.104f*size31,true);
                foreach(int s31 in Both) {
                    var spur31=heel31+pose31*X(s31*.086f*size31);
                    Thorn31(guard31,spur31,spur31+pose31*V(s31*.088f,.148f,.032f)*size31,.046f*size31);
                }
            }
            guard31.Finish(arms[claw31].tip,claw31==0?"Шипоцвет • Алмазный серп I":"Шипоцвет • Алмазный серп II");
        }
    }
}
