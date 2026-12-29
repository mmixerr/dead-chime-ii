using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown12()
    {
        // Cold blued silver, pale worn edges and arc light. All parts use
        // the same two opaque materials, including the luminous filaments.
        const int Deep12=0x143044, Blue12=0x226685, Ice12=0xa7dce4;
        const int Brass12=0xb99d69, Arc12=0x33d8ed, Sea12=0x0b819a;

        // A stepped lightning conductor with a quartz lens and six dogs.
        void Jewel12(Carve c12,Vector3 center12,float radius12)
        {
            float r12=radius12;
            var z12=Z(r12);
            c12.M(P.silver,Deep12).Rod(center12-.83f*z12,center12,r12*.71f,r12,18);
            c12.T(Blue12).Rod(center12,center12+.19f*z12,r12,r12*.87f,18);
            c12.T(Brass12).Ring(center12+z12*.13f,.91f*r12,.064f*r12,Q(90),24,6);
            c12.T(Ice12).Ring(center12+z12*.225f,.60f*r12,.085f*r12,Q(90),24,5);
            c12.M(P.rune,Arc12).Ball(center12+z12*.17f,V(.55f*r12,.28f*r12,.55f*r12),12,Q(90),.76f);
            for(int j12=0;j12<6;j12++){
                float a12=Tau*j12/6;
                Vector3 p12=center12+r12*V(Cos(a12),Sin(a12));
                c12.M(P.silver,j12%2==0?Ice12:Brass12).Rod(
                    VL(center12,p12,.77f)+z12*.17f,VL(center12,p12,.73f)+z12*.30f,.083f*r12,.055f*r12,6);
            }
        }

        // Full convex/concave section of one forged feather. Individual grids
        // keep the bevels sharp. Each has a raised central line and two barbs.
        float[] across12={0,.19f,.32f,.89f,1,.76f,0,-.76f,-1,-.89f,-.32f,-.19f};
        float[] depth12={1,.61f,.48f,.27f,0,-.38f,-.73f,-.38f,0,.27f,.48f,.61f};
        void Vane12(Carve c12,Vector3 start12,Vector3 bend12,Vector3 end12,float width12,float thick12,
                    int enamel12,Vector3 front12)
        {
            Vector3 Path12(float t12)=>Bez(start12,bend12,end12,t12);
            Vector3 Vertex12(int k12,float t12)
            {
                k12%=12;
                Vector3 axis12=VL(bend12-start12,end12-bend12,t12).normalized;
                Vector3 side12=Vector3.Cross(axis12,front12).normalized;
                Vector3 out12=Vector3.Cross(side12,axis12);
                float taper12=(.56f+.64f*Sin(PI*Pow(t12,.72f)))*(1-.76f*t12);
                return Path12(t12)+taper12*(side12*(width12*across12[k12])+out12*(thick12*depth12[k12]));
            }
            float span12=(end12-start12).magnitude;
            for(int edge12=0;edge12<12;edge12++){
                int color12=edge12==3||edge12==8?Ice12:edge12==0||edge12==11?Blue12:
                            edge12==2||edge12==9?enamel12:Deep12;
                c12.M(P.silver,color12).Grid(1,14,(u12,v12)=>Vertex12(edge12+u12,v12*.93f/14),
                    width12*.4f,span12);
                c12.T(Deep12).Face(start12,Vertex12(edge12+1,0),Vertex12(edge12,0));
                c12.T(Ice12).Face(Vertex12(edge12,.93f),Vertex12(edge12+1,.93f),end12);
            }
            c12.M(P.rune,Sea12).Tube(14,6,t12=>Vertex12(0,t12*.928f),
                t12=>width12*(.061f-.041f*t12),front12);
            for(int s12=-1;s12<=1;s12+=2){
                for(int j12=0;j12<2;j12++){
                    float t12=.18f+j12*.155f;
                    c12.M(P.silver,j12==0?Brass12:Ice12).Rod(Vertex12(s12>0?3:9,t12),
                        Vertex12(0,t12+.108f),width12*.034f,width12*.022f,6);
                }
            }
            c12.M(P.rune,Arc12).Orb(Vertex12(0,.37f),width12*.071f,6);
        }

        // Fractured octagonal crystal segments. Oblique seams stay visible
        // from the back as well. A narrow bright filament joins the segments.
        void Bolt12(Carve c12,Vector3 a12,Vector3 b12,float r12,float tip12)
        {
            Vector3 dir12=(b12-a12).normalized;
            Vector3 cross12=Vector3.Cross(dir12,F).normalized;
            Vector3 glow12=Vector3.Cross(cross12,dir12);
            Vector3 Point12(int k12,int row12)
            {
                float angle12=Tau*(k12%8)/8;
                float t12=row12==0?0:row12==3?1:(row12==1?.24f:.31f)+.115f*Sin(angle12+.4f);
                float w12=Lerp(r12,tip12,t12)*(row12==1||row12==2?1.09f:1);
                return VL(a12,b12,t12)+(Sin(angle12)*cross12+.72f*Cos(angle12)*glow12)*w12;
            }
            for(int k12=0;k12<8;k12++){
                var a012=Point12(k12,0);var b012=Point12(k12+1,0);
                var a112=Point12(k12,1);var b112=Point12(k12+1,1);
                var a212=Point12(k12,2);var b212=Point12(k12+1,2);
                var a312=Point12(k12,3);var b312=Point12(k12+1,3);
                c12.M(P.silver,Deep12).Face(a12,b012,a012);
                c12.T(k12%2==0?Blue12:Ice12).Face(a012,b012,b112,a112);
                c12.M(P.rune,Arc12).Face(a112,b112,b212,a212);
                if(k12==0||k12==4||k12==6)c12.T(Sea12);
                else c12.M(P.silver,k12%2==0?0x467c9c:0x74bec9);
                c12.Face(a212,b212,b312,a312);
                c12.M(P.rune,Sea12).Face(b12,a312,b312);
            }
            foreach(int sign12 in Both){
                Vector3 delta12=sign12*glow12*.73f;
                c12.M(P.rune,Arc12).Rod(a12+delta12*r12,b12+delta12*tip12,.15f*r12,.15f*tip12,6);
            }
        }

        // Anchor to the breastplate rather than the swinging humerus. This
        // keeps the storm trees upright when a hammer blow turns a fist down.
        var storm12=new Carve();
        for(int i12=0;i12<2;i12++){
            int s12=2*i12-1;
            Vector3 Shoulder12(float x12,float y12,float z12)=>V(s12*x12,y12,z12);
            var boss12=Shoulder12(.865f,1.951f,.54f);
            var shoe12=Shoulder12(.553f,1.684f,.26f);
            storm12.M(P.silver,Deep12).Curve(shoe12,Shoulder12(.72f,2.025f,.14f),
                boss12,.163f,.128f,16,10);
            storm12.T(Brass12).Curve(Shoulder12(.573f,1.646f,.53f),Shoulder12(.65f,1.949f,.60f),
                boss12,.038f,.025f,14,7);
            for(int j12=0;j12<5;j12++){
                float f12=j12*.25f;
                Vector3 p12=Shoulder12(.635f+.044f*j12,1.76f+.028f*j12,.36f+.045f*j12);
                Vane12(storm12,p12,Shoulder12(.88f+.31f*f12,2.33f-.18f*f12,.355f+.26f*f12),
                    Shoulder12(.80f+.91f*f12,2.43f-.39f*f12,-.15f+.61f*f12),
                    .128f,.082f,j12%2==0?0x397989:0x285267,F);
            }
            Jewel12(storm12,boss12,.171f);
            float asym12=i12==0?-.125f:.105f;
            Vector3 root12=boss12-Z(.117f);
            Vector3 first12=Shoulder12(1.37f,2.523f,.463f);
            Vector3 notch12=Shoulder12(1.069f,2.627f,.507f);
            Vector3 fork12=Shoulder12(1.726f,3.349f+asym12,.297f);
            Vector3 heel12=Shoulder12(1.414f,3.363f+asym12,.191f);
            Vector3 peak12=Shoulder12(1.981f-asym12,4.282f+asym12,.022f);
            Bolt12(storm12,root12,first12,.139f,.096f);
            Bolt12(storm12,first12,notch12,.108f,.084f);
            Bolt12(storm12,notch12,fork12,.109f,.068f);
            Bolt12(storm12,fork12,heel12,.080f,.059f);
            Bolt12(storm12,heel12,peak12,.093f,.006f);

            void Branch12(Vector3 from12,Vector3 elbow12,Vector3 back12,Vector3 tip12,float w12)
            {
                Bolt12(storm12,from12,elbow12,w12,.67f*w12);
                Bolt12(storm12,elbow12,back12,.68f*w12,.46f*w12);
                Bolt12(storm12,back12,tip12,.59f*w12,.005f);
            }
            Branch12(notch12,Shoulder12(.735f,3.034f,.487f),
                Shoulder12(.969f,3.075f,.44f),Shoulder12(.74f+asym12,3.722f,.373f),.065f);
            Branch12(first12,Shoulder12(1.95f,2.757f,.365f),
                Shoulder12(1.834f,2.919f,.31f),Shoulder12(2.478f,3.167f-asym12,.161f),.067f);
            Branch12(fork12,Shoulder12(2.236f,3.626f,.195f),
                Shoulder12(2.135f,3.411f,.214f),Shoulder12(2.77f,3.96f-asym12,.055f),.069f);
            Branch12(VL(heel12,peak12,.55f),Shoulder12(1.573f,4.103f+asym12,-.11f),
                Shoulder12(1.46f,4.01f+asym12,-.12f),Shoulder12(1.282f,4.346f+asym12,-.16f),.041f);
            Bolt12(storm12,VL(notch12,fork12,.68f),Shoulder12(1.80f,2.995f,.514f),.044f,.006f);
            Bolt12(storm12,Shoulder12(1.95f,2.757f,.365f),Shoulder12(2.423f,2.653f,.56f),.039f,.005f);
            for(int link12=0;link12<3;link12++){
                Vector3 start12=link12==0?root12:link12==1?notch12:heel12;
                Vector3 end12=link12==0?first12:link12==1?fork12:peak12;
                Vector3 axis12=(end12-start12).normalized;
                Quaternion around12=Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(axis12,F),axis12),axis12);
                float r12=link12==0?.14f:link12==1?.11f:.093f;
                storm12.M(P.silver,Brass12).Ring(VL(start12,end12,.115f),r12,r12*.112f,around12,20,6,.79f);
                storm12.T(Ice12).Ring(VL(start12,end12,.17f),r12*.98f,r12*.065f,around12,20,5,.79f);
            }
        }
        storm12.Finish(body,"Громокрыл · венцы разряда");

        // FlexSockets moves these four anchors with the wing shape keys.
        // Each separate fan follows its own section of the leading spar.
        for(int wing12=0;wing12<2;wing12++){
            int side12=wing12*2-1;
            for(int tier12=1;tier12<=2;tier12++){
                var plates12=new Carve();
                float scale12=tier12==1?1f:.86f;
                Vector3 Spar12(float x12,float y12,float z12)=>V(x12*side12,y12,z12);
                var hub12=Spar12(0,.095f,.345f);
                plates12.M(P.silver,Deep12).Rod(Spar12(0,.013f,-.04f),hub12,.116f,.099f,14);
                for(int j12=0;j12<4;j12++){
                    float f12=j12/3f;
                    Vector3 pin12=Spar12(-.15f+.31f*f12,.118f-.041f*f12,.236f+.037f*f12);
                    Vector3 bend12=Spar12(-.29f+.68f*f12,.64f-.38f*f12,.415f);
                    Vector3 point12=Spar12(-.187f+.97f*f12,(.949f-.61f*f12)*scale12,.264f+.04f*f12);
                    Vane12(plates12,pin12,bend12,point12,.169f*scale12,.066f,
                        j12%2==1?0x245574:0x4498a3,F);
                }
                // A suspended lightning barb and curved locking jaws frame the hub.
                for(int jaw12=-1;jaw12<=1;jaw12+=2){
                    Vector3 foot12=Spar12(.211f*jaw12,.15f,.218f);
                    Vector3 elbow12=Spar12(.245f*jaw12,-.039f,.365f);
                    plates12.M(P.silver,Ice12).Curve(foot12,elbow12,hub12-Y(.085f),.031f,.019f,14,7);
                }
                Vector3 crook12=Spar12(.135f,-.154f,.319f);
                Bolt12(plates12,hub12-Z(.065f),crook12,.055f,.036f);
                Bolt12(plates12,crook12,Spar12(.031f,-.14f,.341f),.041f,.029f);
                Bolt12(plates12,Spar12(.031f,-.14f,.341f),Spar12(.148f,-.411f,.327f),.039f,.005f);
                Jewel12(plates12,hub12,.142f);
                plates12.Finish(rib[wing12,tier12],tier12==1?"Громокрыл · гребень крыла":"Громокрыл · маховые пластины");
            }
        }

        // Head armour begins above the orbit line. Leave the mask, mandible
        // and hanging bell open. The central keel is flanked by two cut-outs.
        var helm12=new Carve();
        Vector3 brow12=V(0,.505f,.572f);
        helm12.M(P.silver,Deep12).Curve(V(0,.351f,.386f),V(0,.588f,.37f),brow12,.144f,.089f,14,10);
        Vane12(helm12,V(0,.471f,.455f),V(0,1.176f,.70f),V(0,1.895f,.019f),.163f,.13f,
            0x4c9aa8,F);
        for(int i12=0;i12<2;i12++){
            int sign12=2*i12-1;
            Vector3 Temple12(float x12,float y12,float z12)=>V(x12*sign12,y12,z12);
            var boss12=Temple12(.425f,.415f,.384f);
            var horn12=Temple12(.578f,.43f,.045f);
            helm12.M(P.silver,Deep12).Curve(horn12,Temple12(.549f,.373f,.352f),boss12,.083f,.067f,14,9);
            helm12.T(Brass12).Curve(boss12,Temple12(.255f,.353f,.619f),brow12,.049f,.035f,16,8);
            helm12.M(P.rune,Sea12).Curve(boss12,Temple12(.255f,.377f,.672f),brow12,.011f,.014f,16,6);
            Vane12(helm12,boss12,Temple12(.527f,.569f,.327f),Temple12(.712f,.794f,-.103f),
                .104f,.069f,0x337b92,F);
            Vane12(helm12,boss12,Temple12(.323f,.635f,.396f),Temple12(.365f,1.131f,.181f),
                .115f,.063f,0x294e69,F);
            Vane12(helm12,brow12-Z(.094f),Temple12(.344f,.667f,.569f),Temple12(.072f,1.28f,.487f),
                .091f,.058f,0x468fa3,F);
            Jewel12(helm12,boss12,.084f);
        }
        Jewel12(helm12,brow12,.118f);
        helm12.Finish(face,"Громокрыл · клинок бури");
    }
}
