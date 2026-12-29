using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown23(){
        if(chapter!=2)return;
        const int rose23=0xef9550, gold23=0xffce83, bronze23=0x9e4625;
        const int wine23=0x85142e, garnet23=0xb12437, shadow23=0x4c0c20;

        // A domed fire opal in a raised collet. Keep the flashes in the
        // stone's own frame so the two eyes see the same inclusions.
        void Opal23(Carve c23,Vector3 p23,Quaternion q23,float w23,float h23,bool large23=false){
            int sides23=large23?20:12,rows23=large23?12:8;
            c23.M(P.gold,gold23).Ring(p23,1.04f*w23,.15f*w23,q23*Q(90),sides23+4,6,h23/w23);
            int start23=c23.pos.Count;
            c23.M(P.rune).Grid(sides23,rows23,(i23,j23)=>{
                float a23=Tau*i23/sides23,b23=(PI-.003f)*(j23/(float)rows23-.5f);
                return p23+q23*V(w23*Sin(a23)*Cos(b23),h23*Sin(b23),.62f*w23*Cos(a23)*Cos(b23));
            },Tau*w23,PI*h23,true);
            for(int j23=0;j23<=rows23;j23++)for(int i23=0;i23<=sides23;i23++){
                float a23=Tau*(i23%sides23)/sides23,b23=(j23/(float)rows23-.5f)*PI;
                float vein23=Sin(4*a23+7*b23)+.74f*Sin(7*a23-5*b23);
                float lamp23=Clamp01(.17f+.66f*Abs(Cos(a23))*Cos(b23)+.19f*vein23+.12f*Sin(2*b23));
                var tint23=Color32.Lerp(R.C(0x3f1224),R.C(0xae714e),lamp23);
                if(vein23>1.08f)tint23=Color32.Lerp(tint23,R.C(0x7ca5af),.87f*Cos(b23));
                if(i23==sides23-1 && j23==rows23*2/3)tint23=R.C(0xdac6a6);
                c23.colors[start23+j23*(sides23+1)+i23]=tint23;
            }
        }

        // The original ice spires stay visible through the gaps. The rim
        // seats above the brow on the existing animated crown socket.
        var crown23=new Carve();
        var axis23=Z(-.020f);
        crown23.M(P.steel,shadow23).Lathe(axis23,48,
            (.147f,.253f),(.152f,.266f),(.199f,.272f),(.244f,.269f),(.249f,.253f));
        crown23.M(P.gold,rose23).Ring(axis23+Y(.157f),.265f,.012f,I,64,8);
        crown23.T(gold23).Ring(axis23+Y(.238f),.270f,.011f,I,64,8);
        crown23.T(bronze23).Ring(axis23+Y(.196f),.272f,.008f,I,64,6);

        // A forked front clears the original central spire. The high tips
        // sweep back over the head as the face pitches towards the floor.
        float Azimuth23(int j23){
            float a23=(j23+.5f)*Tau/8;
            return a23+7.5f*Deg2Rad*Cos(a23);
        }
        float Height23(int j23){
            int i23=j23%8,k23=Min(i23,7-i23);
            return k23==0?1.205f:k23==1?.844f:k23==2?1.028f:.732f;
        }
        Vector3 Spire23(int j23,float t23){
            float a23=Azimuth23(j23),roll23=Sin(PI*t23),sweep23=t23*t23*t23;
            return axis23+V(Sin(a23)*(.269f+.201f*t23+.032f*roll23),
                Lerp(.223f,Height23(j23),t23),
                Cos(a23)*(.272f+.022f*roll23)-Max(0,Cos(a23))*.260f*sweep23);
        }
        float Width23(float t23){
            float leaf23=Max(0,1-Abs(t23-.69f)*3.25f);
            return .0015f+(.079f-.047f*Sin(PI*t23)+.055f*leaf23)*(1-S(.77f,1,t23));
        }
        for(int j23=0;j23<8;j23++){
            float a23=Azimuth23(j23);
            var q23=Q(0,a23*Rad2Deg);
            var radial23=Rad(a23);
            var tangent23=q23*Rt;
            // Fluted crimson leaves with separately modelled gilt edges.
            crown23.M(P.steel,j23%2==0?garnet23:wine23);
            int first23=crown23.pos.Count;
            crown23.Grid(12,20,(u23,v23)=>{
                float b23=u23*Tau/12,t23=v23/20f;
                float flute23=Cos(b23)*(.36f+.13f*Cos(4*b23));
                return Spire23(j23,t23)+Width23(t23)*(tangent23*Sin(b23)+radial23*flute23);
            },.31f,Height23(j23)-.223f,true);
            for(int row23=0;row23<=20;row23++){
                int k23=first23+row23*13;
                crown23.colors[k23]=crown23.colors[k23+12]=R.C(0xdf3640);
                crown23.colors[k23+2]=crown23.colors[k23+10]=R.C(shadow23);
            }
            for(int s23=-1;s23<=1;s23+=2){
                crown23.M(P.gold,s23<0?rose23:gold23).Tube(20,6,
                    t23=>Spire23(j23,t23)+tangent23*(s23*.93f*Width23(t23)),
                    t23=>.002f+.010f*(1-S(.74f,1,t23)),radial23);
            }
            var valley23=axis23+Rad((a23+Azimuth23(j23+1))*.5f,.322f)+Y(.190f);
            crown23.T(rose23).Curve(Spire23(j23,.305f),valley23,Spire23(j23+1,.305f),.014f,.014f,14,7);
            Opal23(crown23,axis23+radial23*.282f+Y(.197f),q23,.026f,.034f);
            Opal23(crown23,Spire23(j23,.686f)+radial23*.043f,q23,.035f,.055f);
        }
        crown23.Finish(n[26],"Князь погребений • багряный венец",O,I,P.Actor);

        // Gilt ribs wrap around the outer cuirass. Their roots stay to
        // either side of the expanding winter star, behind its open pose.
        var ribs23=new Carve();
        for(int sign23=-1;sign23<=1;sign23+=2){
            Vector3 Rib23(float lane23,float t23){
                float arc23=t23*PI;
                return V(sign23*(.227f+.051f*lane23+(.231f-.029f*lane23)*Sin(arc23)),
                    .164f+.137f*lane23+.157f*t23-.058f*Sin(2*arc23),
                    .018f+(.244f+.023f*lane23)*Cos(arc23));
            }
            ribs23.M(P.steel,wine23).Tube(12,8,t23=>Rib23(3*t23,0),t23=>.032f,F,.65f);
            ribs23.T(shadow23).Tube(12,8,t23=>Rib23(3*t23,1),t23=>.026f,F,.72f);
            for(int lane23=0;lane23<4;lane23++){
                var foot23=Rib23(lane23,0);
                ribs23.M(P.gold,bronze23).Rod(foot23-Z(.077f),foot23,.019f,.037f,10);
                ribs23.T(rose23).Tube(24,10,t23=>Rib23(lane23,t23),
                    t23=>.026f+.009f*Cos(Tau*t23),U,.68f,.075f);
                ribs23.T(gold23).Tube(20,6,t23=>Rib23(lane23,t23)+Y(.014f),
                    t23=>.006f+.002f*Sin(PI*t23),U);
                ribs23.M(P.steel,garnet23).Ball(foot23,V(.044f,.058f,.029f),10,Q(0,0,-sign23*19),.74f);
                Opal23(ribs23,foot23+Z(.030f),Q(0,0,-sign23*19),.022f,.032f);
            }
        }
        ribs23.Finish(body,"Князь погребений • рёбра из червонного золота",O,I,P.Actor);

        // Fix both staves to the torso, independently of the spinning halo.
        // The rear saddle bridges from below its rim; the shafts cross at
        // different depths, with a solid clasp around the intersection.
        var regalia23=new Carve();
        for(int s23=-1;s23<=1;s23+=2){
            var post23=V(s23*.142f,.228f,-.210f);
            var elbow23=V(s23*.150f,.224f,-.737f);
            regalia23.M(P.gold,bronze23).Rod(post23,elbow23,.049f,.035f,12);
            regalia23.T(rose23).Curve(elbow23,V(s23*.147f,.565f,-.746f),V(0,.70f,-.746f),
                .035f,.055f,12,8);
            regalia23.T(gold23).Orb(elbow23,.046f,10);
        }
        regalia23.M(P.steel,wine23).Rod(V(0,.70f,-.859f),V(0,.70f,-.626f),.134f,.112f,24);
        regalia23.M(P.gold,rose23).Ring(V(0,.70f,-.852f),.132f,.014f,Q(90),32,8);
        Opal23(regalia23,V(0,.70f,-.872f),Q(0,180),.083f,.102f,true);

        for(int s23=-1;s23<=1;s23+=2){
            regalia23.At(V(0,.70f,-.746f+s23*.061f),Q(0,0,-s23*44));
            regalia23.M(P.steel,wine23).Lathe(O,16,
                (-1.238f,.001f),(-1.165f,.049f),(-1.108f,.053f),(-1.069f,.035f),
                (-.938f,.036f),(-.887f,.045f),(-.853f,.036f),(.830f,.036f),
                (1.292f,.036f),(1.382f,.047f),(1.452f,.042f),(1.569f,.075f),(1.593f,.027f));
            // Twisted gold wire set into the red lacquer.
            for(int wire23=0;wire23<2;wire23++){
                regalia23.M(P.gold,wire23==0?gold23:rose23);
                regalia23.Tube(64,5,t23=>Y(-.875f+2.18f*t23)+
                    Rad(PI*wire23+s23*Tau*5*t23,.036f),t23=>.0058f);
            }
            for(int ring23=0;ring23<7;ring23++){
                float level23=-.884f+.366f*ring23;
                regalia23.T(rose23).Ring(Y(level23),.042f,.008f,I,16,6);
                regalia23.T(gold23).Ring(Y(level23+.024f),.039f,.004f,I,16,5);
            }
            regalia23.T(rose23).Lathe(O,16,(-1.253f,.001f),(-1.195f,.051f),
                (-1.15f,.066f),(-1.111f,.059f),(-1.080f,.037f));
            Opal23(regalia23,V(0,-1.152f,.059f),I,.029f,.038f);

            // Twin openwork lancets, a suspended stone and a long central
            // spear. The three peaks read above the native shoulder armour.
            regalia23.M(P.gold,rose23).Lathe(O,20,
                (1.338f,.044f),(1.377f,.065f),(1.407f,.065f),(1.423f,.049f),
                (1.478f,.060f),(1.556f,.096f),(1.580f,.092f),(1.599f,.051f),
                (1.664f,.021f),(1.731f,.044f),(1.758f,.008f));
            regalia23.T(gold23).Ring(Y(1.551f),.093f,.010f,I,24,7);
            regalia23.M(P.steel,garnet23).Lathe(O,12,(2.009f,.011f),(2.061f,.063f),
                (2.120f,.041f),(2.201f,.058f),(2.362f,.001f));
            regalia23.M(P.gold,gold23).Rod(Y(2.139f)+Z(.035f),Y(2.363f),.018f,.001f,8);
            regalia23.T(rose23).Ring(Y(2.068f),.061f,.012f,I,20,6);
            Opal23(regalia23,Y(1.885f),I,.096f,.163f,true);

            for(int hand23=-1;hand23<=1;hand23+=2){
                Vector3 Arch23(float t23)=>V(hand23*(.042f+.180f*Sin(PI*t23)+.049f*S(.59f,.93f,t23)),
                    1.56f+.666f*t23,.014f*Sin(Tau*t23));
                float Breadth23(float t23)=>(.038f+.012f*Cos(Tau*t23))*(1-S(.79f,1,t23))+.001f;
                regalia23.M(P.steel,garnet23).Tube(28,10,Arch23,Breadth23,F,.76f,.075f);
                for(int face23=-1;face23<=1;face23+=2){
                    regalia23.M(P.gold,gold23).Tube(24,6,
                        t23=>Arch23(t23)+Z(face23*.73f*Breadth23(t23)),
                        t23=>.001f+.009f*(1-S(.8f,1,t23)),F);
                }
                regalia23.T(rose23).Curve(Arch23(.19f),V(hand23*.121f,1.885f,0),
                    Arch23(.77f),.016f,.010f,16,7);
                regalia23.T(gold23).Curve(Arch23(.405f),V(hand23*.310f,1.899f,0),
                    V(hand23*.336f,2.067f,0),.033f,.001f,14,9);
                regalia23.T(rose23).Rod(Arch23(.49f),V(hand23*.095f,1.885f,0),.014f,.019f,9);
                Opal23(regalia23,Arch23(.48f)+Z(.025f),I,.027f,.041f);
            }
        }
        regalia23.Finish(body,"Князь погребений • скрещённые жезлы",O,I,P.Actor);
    }
}
