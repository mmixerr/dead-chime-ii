using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder09(){
        if(id!=9)return;

        // Shoulder saddles in the monk's lumbar frame. The forward ends
        // stop at the deltoids, leaving the sternum free for wounds.
        var cage09=new Carve();
        for(int side09=-1;side09<=1;side09+=2){
            Vector3 Rib09(float lane09,float t09){
                float arc09=PI*t09;
                float rise09=.150f+.021f*Sin(lane09*1.41f)+side09*.009f;
                float spread09=.153f+.050f*lane09+(.018f+.008f*lane09)*Sin(arc09)
                               +.009f*Sin(2*arc09);
                return V(side09*spread09,.417f-.018f*lane09+rise09*Sin(arc09)-.031f*t09,
                         -.013f-(.154f-.011f*lane09)*Cos(arc09)-.015f*Sin(2*arc09));
            }

            // Two oxblood leather rails, each pegged into the habit.
            for(int rail09=0;rail09<2;rail09++){
                float end09=rail09;
                var root09=Rib09(0,end09);
                cage09.M(P.leather,0x52241a).Tube(10,8,u09=>Rib09(3*u09,end09),
                    u09=>.015f-.004f*u09,U,.74f);
                cage09.M(P.steel,0x94734c).Rod(root09,root09+V(-side09*.012f,0,rail09==0?.069f:-.067f),
                    .014f,.021f,9);
            }

            for(int slot09=0;slot09<4;slot09++){
                float lane09=slot09;
                var rear09=Rib09(lane09,0);
                var front09=Rib09(lane09,1);
                int bone09=slot09%2==0?0xe7d2a4:0xd9bd91;
                // The cross section rolls along each bone. A raised keel
                // catches the light along the crown, above the flatter sides.
                cage09.M(P.ivory,bone09);
                int first09=cage09.pos.Count;
                cage09.Grid(12,20,(i09,j09)=>{
                    float t09=j09/20f,angle09=Tau*i09/12;
                    var tangent09=(Rib09(lane09,t09+.002f)-Rib09(lane09,t09-.002f)).normalized;
                    var out09=Vector3.Cross(tangent09,Rt).normalized;
                    var across09=Vector3.Cross(tangent09,out09);
                    float swell09=1+.22f*Cos(Tau*t09)+.055f*Sin(17*t09+lane09);
                    float keel09=Pow(Max(0,Cos(angle09)),8);
                    return Rib09(lane09,t09)+swell09*(
                        across09*(.0145f*Sin(angle09))+
                        out09*(.0098f*Cos(angle09)+.0036f*keel09));
                },.081f,.49f,true);
                for(int row09=0;row09<=20;row09++){
                    int offset09=first09+13*row09;
                    cage09.colors[offset09]=cage09.colors[offset09+12]=R.C(0xf6e6c1);
                    cage09.colors[offset09+6]=R.C(0x99724e);
                }
                cage09.T(0xb69769).Ball(rear09,V(.021f,.020f,.017f),8);
                cage09.T(bone09).Ball(front09,V(.019f,.022f,.015f),8);
                float fang09=.037f+.008f*Cos(2.2f*lane09+side09);
                cage09.Curve(front09,front09+V(side09*.004f,-.025f,.012f),
                    front09+V(-side09*.013f,-fang09,-.006f),.012f,.0002f,7,7);

                // Individual collars, inset heads and crossed sutures.
                cage09.M(P.leather,0x713421);
                cage09.Rod(Rib09(lane09,.024f),Rib09(lane09,.057f),.020f,.019f,8);
                cage09.Rod(Rib09(lane09,.934f),Rib09(lane09,.969f),.019f,.020f,8);
                cage09.M(P.steel,0xce9956).Rod(front09+Z(.010f),front09+Z(.018f),.011f,.009f,8);
                cage09.T(0x514138).Rod(front09+Z(.017f),front09+Z(.021f),.005f,.004f,6);
                if(slot09==3)continue;
                for(int cross09=0;cross09<2;cross09++){
                    var a09=Rib09(lane09,.930f+.054f*cross09)+Z(.012f);
                    var b09=Rib09(lane09+1,.984f-.054f*cross09)+Z(.012f);
                    cage09.M(P.leather,0xa45530).Curve(a09,(a09+b09)*.5f+Z(.007f+.012f*cross09),
                        b09,.0037f,.0032f,6,6);
                }
            }
        }
        cage09.Finish(chest,"Костоправ • рёберные наплечники",O,I,P.Actor);

        // The first strike of walker 9 leads with wrist 1. Local -Y follows
        // the fingers. Route the shank over the exposed +Z side of the hand.
        var tool09=new Carve();
        tool09.M(P.leather,0x71311f).Lathe(O,24,
            (-.030f,.020f,.013f),(-.033f,.037f,.024f),(-.030f,.041f,.029f),(-.022f,.040f,.028f),
            (-.012f,.037f,.026f),(.003f,.036f,.026f),(.011f,.037f,.027f),(.014f,.033f,.022f),(.012f,.020f,.013f));
        tool09.M(P.steel,0xb98950);
        tool09.Ring(Y(-.028f),.041f,.0034f,I,22,6,.71f);
        tool09.Ring(Y(.008f),.037f,.0032f,I,22,6,.73f);
        for(int stud09=0;stud09<6;stud09++){
            float a09=Tau*(stud09+.5f)/6;
            tool09.Orb(V(.037f*Sin(a09),-.010f,.026f*Cos(a09)),.0047f,6);
        }
        var rivet09=V(.019f,-.013f,.024f);
        var heel09=V(.073f,-.193f,.018f);
        Vector3 Shaft09(float t09)=>Bez(rivet09,V(.073f,-.080f,.028f),heel09,t09);
        tool09.T(0x685748).Ball(rivet09,V(.021f,.030f,.010f),12,Q(0,0,24),.73f);
        tool09.T(0xc9a468).Rod(rivet09+Z(.007f),rivet09+Z(.014f),.010f,.007f,9);
        tool09.T(0x879293).Tube(16,10,Shaft09,t09=>.014f-.004f*t09,F,.70f);
        tool09.M(P.ivory,0xd1b47e).Tube(10,10,t09=>Shaft09(.18f+.49f*t09),
            t09=>.0135f+.002f*Sin(PI*t09),F,.86f,.055f);
        tool09.M(P.steel,0xb18853);
        for(int band09=0;band09<4;band09++){
            float t09=band09<2?.166f+band09*.070f:.602f+(band09-2)*.070f;
            tool09.Rod(Shaft09(t09),Shaft09(t09+.040f),.0165f,.016f,10);
        }

        // Hollow-ground hook. The return is swept out of the plane of the
        // palm so its negative space remains visible head-on during a lunge.
        var radial09=V(-.82f,0,-.572f).normalized;
        var cheek09=Vector3.Cross(radial09,-U);
        int start09=tool09.pos.Count;
        tool09.T(0x99a6a9).Grid(12,32,(i09,j09)=>{
            float t09=j09/32f,arc09=t09*3.79f,angle09=Tau*i09/12;
            var outward09=radial09*Cos(arc09)-U*Sin(arc09);
            var centre09=heel09+.054f*(outward09-radial09);
            float taper09=.018f+.982f*(1-Pow(t09,2.7f));
            float bevel09=Sin(angle09);
            return centre09+taper09*(outward09*(.0115f*bevel09)+
                cheek09*(.0063f*Cos(angle09)*(1+.60f*bevel09)));
        },.064f,.205f,true);
        for(int step09=0;step09<=32;step09++){
            int base09=start09+13*step09;
            tool09.colors[base09+8]=tool09.colors[base09+10]=R.C(0xc1ccca);
            tool09.colors[base09+9]=R.C(0xf5f2df);
            tool09.colors[base09+3]=R.C(0x536064);
        }
        int lip09=start09+13*32;
        var endDir09=-radial09*Sin(3.79f)-U*Cos(3.79f);
        var tip09=(tool09.pos[lip09]+tool09.pos[lip09+6])*.5f+endDir09*.0008f;
        int point09=tool09.T(0xe4ddca).Pt(tip09,endDir09,.032f,.206f);
        for(int edge09=0;edge09<12;edge09++)tool09.Tri(lip09+edge09,lip09+edge09+1,point09);
        tool09.T(0xb8945d).Rod(heel09+Y(.010f),heel09-Y(.005f),.0125f,.013f,10);
        tool09.Finish(arms[1].tip,"Костоправ • хирургический крюк",O,I,P.Actor);
    }
}
