using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder11()
    {
        // The guard's Cranium sits 91 mm below the occipital joint.
        // Leave the brow and temples clear below the rolled iron band.
        var crown11=new Carve();
        float[] rimY11={.066f,.066f,.070f,.091f,.096f,.096f,.092f,.070f,.066f};
        float[] rimR11={.082f,.091f,.096f,.095f,.092f,.081f,.080f,.080f,.082f};
        crown11.M(P.iron,0x827a70).Grid(66,8,(i11,j11)=>{
            float a11=Tau*i11/66;
            float r11=rimR11[j11]+.0007f*Sin(11*a11);
            return V(r11*Sin(a11),rimY11[j11],(r11+.017f)*Cos(a11)-.009f);
        },.66f,.078f,true,true);
        crown11.T(0xb4946f).Ring(V(0,.069f,-.009f),.094f,.0032f,I,66,6,1.181f);
        crown11.T(0x9e8774).Ring(V(0,.093f,-.009f),.094f,.0026f,I,66,6,1.181f);

        // A folded ridge down each plate catches light from either eye.
        // The shoulders are cut twice, with unequal broken teeth at the back.
        float[] peaks11={.227f,.166f,.204f,.181f,.157f,.187f,.173f,.160f,.196f,.212f,.164f};
        float[] levels11={0,.18f,.34f,.45f,.48f,.53f,.68f,.71f,.76f,1};
        float[] widths11={.93f,1,.91f,.82f,.54f,.75f,.53f,.33f,.46f,.035f};
        float[] across11={-1,-.87f,-.19f,0,.19f,.87f,1,1,.83f,0,-.83f,-1,-1};
        float[] fold11={0,.003f,.005f,.009f,.005f,.003f,0,-.004f,-.006f,-.008f,-.006f,-.004f,0};
        for(int p11=0;p11<11;p11++){
            float angle11=Tau*p11/11;
            float rake11=.053f*Sin(2.4f*p11);
            float rise11=peaks11[p11]-.078f;
            Vector3 Plate11(float h11,float lateral11,float relief11){
                float a11=angle11+lateral11*.27f+rake11*h11*h11;
                float r11=.092f+.019f*h11*h11+relief11*(1-.63f*h11);
                return V(r11*Sin(a11),.078f+rise11*h11,(r11+.017f)*Cos(a11)-.009f);
            }
            int first11=crown11.pos.Count;
            crown11.M(P.iron).Grid(12,9,(i11,j11)=>
                Plate11(levels11[j11],widths11[j11]*across11[i11],fold11[i11]),
                .116f,rise11,true);
            for(int j11=0;j11<=9;j11++)for(int i11=0;i11<=12;i11++){
                int tint11=i11>6 ? 0x645954 : i11==0 || i11==6 ? 0xb7b8ad :
                    i11==3 ? 0xc3b89e : (p11+j11)%5==0 ? 0x975e44 : 0x818588;
                crown11.colors[first11+j11*13+i11]=C(tint11);
            }
            int point11=crown11.Pt(Plate11(1,0,0)+Y(.0015f),U,.5f,1);
            for(int i11=0;i11<12;i11++)
                crown11.Tri(point11,first11+117+i11,first11+118+i11);

            // Raised seam and a square-set, peened fastening through the hoop.
            var out11=Rad(angle11);
            var boss11=Plate11(0,0,.010f)+Y(.003f);
            crown11.M(P.steel,0x948f82).Tube(7,5,t11=>{
                float h11=.13f+.74f*t11;
                return Plate11(h11,0,.009f);
            },t11=>Lerp(.0022f,.00065f,t11),out11);
            crown11.T(0x6a4839).Rod(boss11-out11*.004f,boss11+out11*.0012f,.008f,.0064f,8);
            crown11.T(0xc8a67d).Ball(boss11+out11*.0016f,V(.0047f,.0047f,.0026f),8,
                Quaternion.LookRotation(out11,U),.72f);
            crown11.T(0x97806b).Orb(Plate11(.23f,0,.010f),.0033f,7);
        }

        // Recessed split lozenge on the central tooth.
        var brow11=V(0,.085f,.108f);
        var inset11=brow11+Z(.003f);
        for(int s11=-1;s11<=1;s11+=2){
            var wing11=brow11+X(s11*.019f);
            var below11=brow11-Y(.031f);
            var above11=brow11+Y(.036f);
            var lip11=brow11+X(s11*.009f)+Z(.008f);
            crown11.M(P.steel,0x93755b);
            if(s11>0){
                crown11.Face(below11,wing11,lip11);
                crown11.Face(lip11,wing11,above11);
                crown11.T(0x544640).Face(below11,lip11,above11,inset11);
            }else{
                crown11.Face(below11,lip11,wing11);
                crown11.Face(wing11,lip11,above11);
                crown11.T(0x544640).Face(below11,inset11,above11,lip11);
            }
            crown11.T(0xc39c70).Rod(below11,lip11,.0015f,.002f,6);
            crown11.Rod(lip11,above11,.002f,.001f,6);
        }
        crown11.Finish(skull,"Палач • одиннадцать зубцов");

        // Axe coordinates: Y runs along the haft, X towards the cutting edge.
        var axe11=new Carve();
        axe11.M(P.leather,0x805038).Lathe(O,16,
            (-.125f,.001f),(-.124f,.018f),(-.109f,.020f),(-.088f,.0156f),
            (.068f,.0155f),(.112f,.0164f),(.146f,.0176f),(.212f,.0159f),
            (.249f,.019f),(.298f,.020f),(.335f,.018f),(.336f,.001f));
        axe11.T(0x492f28).Tube(120,5,t11=>
            Y(Lerp(-.093f,.117f,t11))+Rad(Tau*12*t11,.0162f),
            t11=>.0026f,U,1.34f);
        axe11.M(P.steel,0x6d625a).Lathe(O,16,
            (-.133f,.001f),(-.132f,.016f),(-.125f,.022f),(-.109f,.022f),
            (-.104f,.018f),(-.103f,.014f));
        axe11.T(0xb69570).Ring(Y(-.118f),.022f,.0022f,I,20,6);
        axe11.Ring(Y(.12f),.0172f,.0023f,I,20,6);
        axe11.T(0x957761).Ring(Y(-.145f),.017f,.0034f,Q(90),20,6,1.13f);

        // Strapped socket and a short, square hammer poll behind the eye.
        axe11.T(0x797774).Loft(O,16,.72f,null,
            (.207f,.015f,.014f),(.210f,.020f,.017f),(.237f,.021f,.020f),
            (.251f,.031f,.024f),(.259f,.035f,.025f),(.320f,.035f,.025f),
            (.328f,.033f,.024f),(.336f,.023f,.019f),(.338f,.001f));
        axe11.T(0xb49571).Ring(Y(.218f),.0207f,.0023f,I,18,6,.872f);
        axe11.At(Y(.29f),Q(0,0,90)).T(0x838280).Loft(O,12,.46f,null,
            (.021f,.029f,.019f),(.039f,.022f,.016f),(.058f,.024f,.018f),
            (.060f,.026f,.019f),(.066f,.026f,.019f),(.069f,.022f,.016f),
            (.0695f,.001f));
        axe11.At();

        // A closed section swept from heel to toe. The projecting edge has
        // real chips, a narrow polished land and a dark fuller on both faces.
        float[] section11={0,.012f,.070f,.146f,.175f,.228f,.260f,.58f,.78f,.89f,.979f,1};
        float[] gauge11={0,.69f,1,.96f,.71f,.69f,.92f,.72f,.55f,.34f,.08f,0};
        int[] patina11={0xb39576,0x8b7563,0x91857a,0xb09d80,0x483a35,0x473b37,
            0x837976,0x979595,0x72787c,0xaab4b1,0xd1d4c8,0xf5ebd7};
        int blade11=axe11.pos.Count;
        axe11.M(P.steel).Grid(22,80,(i11,j11)=>{
            int k11=Min(i11,22-i11);
            float a11=PI*(j11/80f-.5f);
            float arc11=Cos(a11),t11=Sin(a11);
            float back11=.042f+.068f*arc11*arc11-.097f*S(.49f,.12f,Abs(t11));
            float chip11=j11==19 || j11==34 || j11==58 ? .0075f :
                j11==11 || j11==32 || j11==43 || j11==54 || j11==69 ? .0038f : 0;
            float edge11=.046f+.146f*arc11-chip11;
            float half11=(.19f+.81f*arc11)*(.012f+.006f*S(.49f,.12f,Abs(t11)));
            float z11=(i11<11 ? 1f:-1f)*gauge11[k11]*half11;
            return V(Lerp(back11,edge11,section11[k11]),.286f+.139f*t11+.012f*t11*t11,z11);
        },.32f,.39f,true);
        for(int j11=0;j11<=80;j11++)for(int i11=0;i11<=22;i11++){
            int k11=Min(i11,22-i11);
            int tint11=patina11[k11];
            if(k11>=8 && (j11==19 || j11==34 || j11==58))tint11=0x59423a;
            axe11.colors[blade11+j11*23+i11]=C(tint11);
        }
        for(int s11=-1;s11<=1;s11+=2){
            int end11=blade11+(s11<0 ? 0:80*23);
            int cap11=axe11.Pt((axe11.pos[end11]+axe11.pos[end11+11])*.5f,U*s11,.5f,.5f);
            for(int i11=0;i11<22;i11++){
                int a11=end11+i11;
                axe11.Tri(cap11,s11<0 ? a11+1:a11,s11<0 ? a11:a11+1);
            }
            // Twin cheek pins and the same split diamond as the brow clasp.
            var seat11=V(0,.290f,.025f*s11);
            axe11.T(0xb59a78).Rod(seat11-Y(.025f),seat11+X(.016f),.0025f,.003f,6);
            axe11.Rod(seat11+X(.016f),seat11+Y(.025f),.003f,.0025f,6);
            axe11.Rod(seat11+Y(.025f),seat11-X(.016f),.0025f,.003f,6);
            axe11.Rod(seat11-X(.016f),seat11-Y(.025f),.003f,.0025f,6);
            axe11.T(0xb8a081).Ball(seat11,V(.007f,.009f,.004f),9,I,.74f);
            axe11.T(0x988369).Orb(V(.009f,.245f,.021f*s11),.004f,7);
        }

        // The first wind-up of guard 11 leads with the positive-X wrist.
        // Cross the palm under the thumb and secure the open fingers with a bail.
        var grip11=V(0,-.089f,-.033f);
        var shaft11=V(1,-.34f,.04f).normalized;
        var edgeDir11=Vector3.ProjectOnPlane(V(0,-1,-.4f),shaft11).normalized;
        var pose11=Quaternion.LookRotation(Vector3.Cross(edgeDir11,shaft11),shaft11);
        axe11.At(Quaternion.Inverse(pose11)*-grip11,Quaternion.Inverse(pose11));
        axe11.M(P.leather,0x62382b).Tube(24,7,t11=>{
            float a11=PI*(t11-.5f);
            float x11=.051f*Sin(a11);
            return grip11+V(x11,-.34f*x11,.04f*x11+.052f*Cos(a11));
        },t11=>.0036f,U,2.1f);
        axe11.Finish(arms[1].tip,"Палач • щербатый полумесяц",grip11,pose11);
    }
}
