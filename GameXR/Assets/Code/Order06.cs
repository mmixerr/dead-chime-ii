using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder06()
    {
        if(id!=6)return;
        // Coordinates in Occipital joint space. The hood is a child of Cranium,
        // whose pivot is 91 mm below this joint. Leave the eyes and jaw open.
        var crown06=new Carve();
        Vector3[] spine06={
            V(.071f,.073f,.012f), V(.132f,.146f,-.004f), V(.173f,.188f,-.066f),
            V(.222f,.147f,-.093f), V(.271f,.106f,-.120f), V(.281f,.012f,-.094f),
            V(.251f,-.037f,-.023f), V(.221f,-.086f,.048f), V(.155f,-.066f,.118f),
            V(.157f,-.012f,.147f), V(.159f,.042f,.176f), V(.189f,.059f,.184f),
            V(.207f,.074f,.207f)
        };
        const int rows06=88, sides06=20;
        for(int side06=-1;side06<=1;side06+=2)
        {
            Vector3 Path06(float t06)
            {
                float u06=Clamp01(t06)*4;
                int seg06=Min(3,(int)u06);
                int k06=seg06*3;
                u06-=seg06;
                float v06=1-u06;
                var p06=spine06[k06]*(v06*v06*v06)+spine06[k06+1]*(3*v06*v06*u06)
                    +spine06[k06+2]*(3*v06*u06*u06)+spine06[k06+3]*(u06*u06*u06);
                p06.x*=side06;
                if(side06<0)p06.y-=.016f*t06*t06;
                return p06;
            }

            // Transport the cross-section down the curl. A fixed world axis
            // flips at the back of the horn. The ridges follow a slight helix.
            var path06=new Vector3[rows06+1];
            var across06=new Vector3[rows06+1];
            var normal06=new Vector3[rows06+1];
            var guide06=F;
            for(int j06=0;j06<=rows06;j06++)
            {
                float u06=(float)j06/rows06;
                path06[j06]=Path06(u06);
                var dir06=(Path06(u06+.001f)-Path06(u06-.001f)).normalized;
                across06[j06]=Vector3.Cross(dir06,guide06).normalized;
                guide06=normal06[j06]=Vector3.Cross(across06[j06],dir06).normalized;
            }
            crown06.M(P.ivory);
            int start06=crown06.pos.Count;
            crown06.Grid(sides06,rows06,(i06,j06)=>{
                float t06=(float)j06/rows06;
                float a06=Tau*i06/sides06;
                float turn06=a06+side06*t06*1.76f;
                float growth06=Tau*(15*t06+2*t06*t06)+.61f*Sin(a06*2+3*t06);
                float ridge06=Cos(growth06)*(1-S(.72f,.96f,t06));
                float r06=.00025f+.058f*Pow(1-t06,.78f)*(1+.077f*ridge06+.047f*Cos(3*a06)+.018f*Sin(7*a06));
                return path06[j06]+r06*(across06[j06]*Sin(turn06)+normal06[j06]*(.88f*Cos(turn06)));
            },.24f,.75f,true);
            // Old dark keratin at the roots, polished tips and dark growth seams.
            for(int j06=0;j06<=rows06;j06++)
            for(int i06=0;i06<=sides06;i06++)
            {
                float t06=(float)j06/rows06;
                float phase06=Tau*(15*t06+2*t06*t06)+.61f*Sin(2*Tau*i06/sides06+3*t06);
                float seam06=S(-.38f,-1,Cos(phase06))*(1-S(.72f,.96f,t06));
                var bone06=Color32.Lerp(C(0x584033),C(0xffe6ae),S(.04f,.93f,t06));
                crown06.colors[start06+j06*(sides06+1)+i06]=Color32.Lerp(bone06,C(0x37221c),.46f*seam06);
            }
            // Two binding wires and a row of hammered studs at each root.
            var base06=path06[9];
            var axis06=(path06[10]-path06[8]).normalized;
            var mount06=Quaternion.LookRotation(normal06[9],axis06);
            crown06.M(P.iron,0xb38253);
            for(int rim06=-1;rim06<=1;rim06+=2)
                crown06.Ring(base06+axis06*(rim06*.008f),.054f,.0047f,mount06,20,6,.89f);
            for(int pin06=0;pin06<7;pin06++)
            {
                float angle06=Tau*pin06/7;
                var out06=mount06*V(.054f*Sin(angle06),0,.048f*Cos(angle06));
                crown06.T(0xd0a367).Orb(base06+out06,.0072f,7);
            }
        }
        crown06.Finish(skull,"Узник · Витые рога 06");

        // Wrist space. The long sleeve covers part of one cuff. Put each
        // shackle eye on the +Z side, beyond the cloth and opposite the fingers.
        for(int hand06=0;hand06<2;hand06++)
        {
            int sign06=hand06*2-1;
            var cuff06=new Carve();
            var center06=V(0,-.002f,-.004f);
            cuff06.M(P.iron,0x737880).Lathe(center06,24,
                (-.028f,.021f),(-.028f,.044f),(-.025f,.048f),(-.019f,.048f),
                (-.016f,.044f),(.015f,.044f),(.018f,.048f),(.024f,.048f),
                (.027f,.044f),(.027f,.021f),(-.028f,.021f));
            for(int rim06=-1;rim06<=1;rim06+=2)
                cuff06.T(0xb28152).Ring(center06+Y(rim06*.0215f),.047f,.0023f,I,24,5);
            for(int stud06=0;stud06<8;stud06++)
            {
                float a06=Tau*(stud06+.5f)/8;
                var d06=Rad(a06);
                cuff06.T(0x463c37).Rod(center06+d06*.042f,center06+d06*.046f,.008f,.008f,8);
                cuff06.T(0xc59765).Ball(center06+d06*.046f,V(.0058f,.0058f,.004f),7,Q(0,a06*Rad2Deg));
            }
            var hinge06=center06-X(sign06*.045f);
            cuff06.T(0x59575a).Rod(hinge06-Y(.026f),hinge06+Y(.026f),.008f,.008f,10);
            cuff06.T(0xb69468).Rod(hinge06-Y(.030f),hinge06+Y(.030f),.0045f,.0045f,8);

            var axle06=center06+Z(.078f);
            for(int lug06=-1;lug06<=1;lug06+=2)
                cuff06.T(0x757373).Box(center06+V(lug06*.012f,0,.060f),V(.009f,.024f,.046f));
            cuff06.T(0xb58758).Rod(axle06-X(.021f),axle06+X(.021f),.006f,.006f,9);

            // Alternating oval links threaded through the clevis pin. Leave
            // different lengths on the two wrists and split the terminal link.
            var pull06=V(sign06*.23f,-1,.34f).normalized;
            var swivel06=Quaternion.LookRotation(pull06,Rt);
            int links06=hand06==0?4:3;
            for(int n06=0;n06<links06;n06++)
            {
                var joint06=axle06+pull06*(.018f+n06*.037f);
                var rot06=swivel06*Q(0,0,n06*90);
                cuff06.T(n06%2==0?0x959494:0x9e734d);
                if(n06<links06-1)
                {
                    cuff06.Ring(joint06,.015f,.0053f,rot06,18,7,1.76f);
                    continue;
                }
                Vector3 Break06(float angle06,float b06,float w06)
                {
                    return joint06+rot06*V(Sin(angle06)*(.015f+w06*Cos(b06)),
                        w06*Sin(b06),Cos(angle06)*(.0264f+w06*Cos(b06)));
                }
                cuff06.Grid(16,7,(i06,j06)=>Break06(Lerp(.69f,Tau-.43f,i06/16f),Tau*j06/7,.0053f),
                    .113f,.033f,false,true);
                for(int end06=-1;end06<=1;end06+=2)
                {
                    var p06=Break06(end06<0?-.43f:.69f,0,0);
                    var chip06=rot06*V(-end06*.003f,end06*.002f,end06<0?.004f:.008f);
                    cuff06.T(0xe4c89e).Rod(p06,p06+chip06,.0053f,.002f,7);
                }
            }
            cuff06.Finish(arms[hand06].tip,"Узник · Обрывок цепи 06");
        }
    }
}
