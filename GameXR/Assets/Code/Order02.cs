using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder02()
    {
        if(id!=2)return;
        const int blue02=0x415462, dark02=0x202c37, bright02=0x839196;
        const int gilt02=0xb08a52, edge02=0xd2ae73;

        // Both faces and the four cut edges are visible at hand distance.
        void Plate02(Carve dst02,int nx02,int ny02,System.Func<float,float,Vector3> surface02,Vector3 depth02)
        {
            dst02.Patch(nx02,ny02,surface02,.29f,.42f);
            dst02.Patch(nx02,ny02,(u02,v02)=>surface02(1-u02,v02)+depth02,.29f,.42f);
            dst02.Patch(nx02,1,(u02,v02)=>surface02(u02,0)+depth02*(1-v02),.29f,.01f);
            dst02.Patch(nx02,1,(u02,v02)=>surface02(u02,1)+depth02*v02,.29f,.01f);
            dst02.Patch(ny02,1,(u02,v02)=>surface02(0,u02)+depth02*v02,.42f,.01f);
            dst02.Patch(ny02,1,(u02,v02)=>surface02(1,u02)+depth02*(1-v02),.42f,.01f);
        }

        // Portcullis helm. The sight line passes between the two independent cheek
        // plates and the brow. Keep the zig-zag fracture open all the way through.
        var helm02=new Carve().M(P.steel,blue02);
        helm02.Lathe(O,32,(.053f,.115f,.132f),(.063f,.118f,.133f),(.093f,.111f,.123f),
            (.124f,.094f,.107f),(.148f,.064f,.078f),(.161f,.033f,.047f),(.166f,0f));
        helm02.M(P.trim,gilt02).Lathe(O,32,(.051f,.114f,.13f),(.054f,.12f,.136f),
            (.061f,.12f,.136f),(.064f,.115f,.132f));

        float[] split02={.009f,.003f,.011f,.006f,.015f,.005f,.008f,.003f,.006f};
        for(int s02=-1;s02<=1;s02+=2)
        {
            Vector3 Cheek02(float w02,float h02)
            {
                float a02=w02*1.52f;
                int k02=Min(7,(int)(8*h02));
                float cut02=Lerp(split02[k02],split02[k02+1],8*h02-k02);
                float y02=Lerp(-.087f+.078f*w02*w02,.012f+.01f*w02,h02);
                float x02=(.108f+.009f*h02)*Sin(a02)+cut02*(1-w02);
                float z02=(.141f+.018f*h02)*Cos(a02)+.022f*Pow(1-w02,5);
                return V(s02*x02,y02,z02);
            }
            helm02.M(P.steel,blue02);
            Plate02(helm02,16,8,(u02,v02)=>Cheek02(s02>0?u02:1-u02,v02),-Z(.008f));
            helm02.T(bright02).Tube(8,5,t02=>Cheek02(0,t02),t02=>.0019f);
            helm02.M(P.trim,gilt02).Tube(16,6,t02=>Cheek02(t02,1),t02=>.0035f);
            helm02.T(edge02).Tube(16,5,t02=>Cheek02(t02,0),t02=>.0028f);
            for(int j02=0;j02<4;j02++)
            {
                float p02=.17f+.108f*j02;
                helm02.M(P.steel,0x10151c).Tube(5,6,t02=>Cheek02(p02+.035f*t02,.24f+.53f*t02)+Z(.001f),
                    t02=>.0043f*Sin(PI*t02)+.0003f);
                helm02.M(P.trim,edge02).Orb(Cheek02(p02,.115f),.0038f,6);
            }
            Vector3 pin02=V(.119f*s02,.033f,.008f);
            helm02.M(P.steel,dark02).Ball(pin02,V(.013f,.047f,.035f),12);
            helm02.M(P.trim,gilt02).Ring(pin02+X(.009f*s02),.022f,.004f,Q(0,0,90),16,6);
            helm02.T(edge02).Rod(pin02,pin02+X(.019f*s02),.014f,.009f,8);
        }

        // Swept blade crest, with a notched trailing tip.
        Vector3 Crest02(float u02,float v02)
        {
            float a02=Lerp(-1.06f,1.25f,u02);
            float rise02=.018f+.071f*Sin(PI*u02*.78f)-.025f*Max(0,1-Abs(u02*16-14));
            return V(.006f,.057f+.102f*Cos(a02)+rise02*v02,-.122f*Sin(a02)-.055f*u02*v02);
        }
        helm02.M(P.steel,dark02);
        Plate02(helm02,16,3,Crest02,-X(.012f));
        helm02.M(P.trim,gilt02).Tube(16,7,t02=>Crest02(t02,1)-X(.006f),t02=>.007f);
        for(int i02=1;i02<8;i02++)
        {
            float t02=i02/8f;
            for(int side02=-1;side02<=1;side02+=2)
            {
                Vector3 off02=X(.006f*(side02-1));
                helm02.Beam(Crest02(t02,0)+off02,Crest02(t02,1)+off02,.004f,.005f);
            }
        }
        helm02.Finish(skull,"Привратник · треснувшее забрало");

        // Stepped tower over the negative-X shoulder. The lowest lames flare
        // outwards, leaving the central breast and the neck free.
        var tower02=new Carve();
        Vector3 base02=V(-.289f,.389f,-.009f);
        for(int row02=0;row02<3;row02++)
        {
            float w02=.157f-.009f*row02, d02=.185f-.008f*row02;
            Vector3 seat02=base02+V(.007f*row02,-.077f+.055f*row02,0);
            tower02.M(P.steel,row02==1?dark02:blue02);
            tower02.Loft(seat02,24,.82f,(v02,a02,k02)=>v02-Y(k02<3?.014f*(1+Cos(6*a02)):0),
                (0f,w02-.009f,d02-.009f),(.002f,w02,d02),(.014f,w02,d02),
                (.064f,w02-.015f,d02-.019f),(.092f,w02-.043f,d02-.045f),(.094f,0f));
            tower02.M(P.trim,gilt02).Tube(36,5,t02=>{
                float a02=Tau*t02;
                return seat02+V(w02*Sp(Sin(a02),.82f),.009f-.014f*(1+Cos(6*a02)),d02*Sp(Cos(a02),.82f));
            },t02=>.0038f);
            for(int j02=-2;j02<=2;j02++)
            {
                float a02=PI*j02/6;
                tower02.T(edge02).Orb(seat02+V((w02-.004f)*Sp(Sin(a02),.82f),.025f,(d02-.005f)*Sp(Cos(a02),.82f)),.006f,7);
            }
        }
        Vector3 drum02=base02+V(-.012f,.094f,0);
        tower02.M(P.steel,blue02).Lathe(drum02,32,(-.025f,.116f),(.012f,.116f),(.091f,.1f),
            (.097f,.11f),(.108f,.11f),(.113f,.102f),(.113f,0f));
        tower02.M(P.trim,gilt02).Ring(drum02+Y(.099f),.11f,.004f,I,32,6);
        for(int i02=0;i02<8;i02++)
        {
            Quaternion turn02=Q(0,i02*45);
            tower02.At(drum02,turn02).M(P.steel,blue02);
            tower02.Box(V(0,.122f,.092f),V(.047f,.036f,.027f));
            tower02.M(P.trim,gilt02).Box(V(0,.141f,.092f),V(.051f,.006f,.031f));
            tower02.M(P.steel,0x101921).Ball(V(0,.056f,.107f),V(.012f,.03f,.004f),8,Q(-11),.68f);
            for(int m02=-1;m02<=1;m02+=2)
            {
                Vector3 spring02=V(.014f*m02,.067f,.106f);
                tower02.M(P.trim,gilt02).Beam(V(.014f*m02,.029f,.114f),spring02,.004f);
                tower02.Curve(spring02,V(.014f*m02,.079f,.104f),V(0,.09f,.102f),.0025f,.002f,4,5);
            }
        }
        tower02.At().Finish(chest,"Привратник · дозорная башня");

        // A short broken door on the opposite forearm, held off the sleeve by two
        // cuffs. Its keyhole and lancet echo the slits in the tower.
        var door02=new Carve();
        for(int cuff02=-1;cuff02<=1;cuff02+=2)
        {
            float height02=-.135f+cuff02*.076f;
            float radius02=cuff02>0?.098f:.079f;
            door02.M(P.steel,dark02).Lathe(Y(height02),20,(-.019f,radius02-.009f),
                (-.014f,radius02+.005f),(.014f,radius02+.005f),(.019f,radius02-.009f));
            door02.M(P.trim,gilt02).Ring(Y(height02),radius02+.005f,.003f,I,20,5);
            door02.M(P.steel,dark02).Beam(V(.028f,height02,.062f),V(.059f,height02,.175f),.058f,.024f,U);
        }
        door02.At(V(.059f,-.135f,.148f),Q(0,20));
        float[] fracture02={-.111f,-.127f,-.118f,-.182f,-.165f,-.194f,-.206f,-.173f,-.239f,
            -.213f,-.223f,-.151f,-.156f,-.122f,-.143f,-.091f,-.084f};
        Vector3 Door02(float u02,float v02)
        {
            int idx02=Min(15,(int)(16*u02));
            float low02=Lerp(fracture02[idx02],fracture02[idx02+1],16*u02-idx02);
            float across02=2*u02-1;
            float top02=.241f-.07f*Abs(across02)-.051f*Max(0,1-Abs(16*u02-13));
            float y02=Lerp(low02,top02,v02);
            float x02=across02*(.126f+Min(0,y02+.06f)*.24f);
            return V(x02,y02,.032f-.043f*Pow(Abs(across02),1.45f));
        }
        door02.M(P.steel,blue02);
        Plate02(door02,16,12,Door02,-Z(.014f));
        door02.T(bright02).Tube(16,6,t02=>Door02(t02,0)-Z(.002f),t02=>.0035f);
        door02.M(P.trim,edge02).Tube(16,7,t02=>Door02(t02,1),t02=>.005f);

        for(int j02=-1;j02<=1;j02+=2)
        {
            float rail02=j02<0?0:1;
            door02.M(P.trim,gilt02).Tube(12,7,t02=>Door02(rail02,t02),t02=>.005f);
            for(int stud02=1;stud02<=5;stud02++)
                door02.T(edge02).Orb(Door02(rail02-.048f*j02,stud02/6f),.0055f,7);

            Vector3 foot02=V(.085f*j02,-.102f,.007f);
            Vector3 apex02=V(0,.192f,.035f);
            Vector3 pivot02=V(.085f*j02,.068f,.008f);
            door02.M(P.steel,bright02).Rod(foot02,pivot02,.006f,.009f,8);
            door02.M(P.trim,gilt02).Curve(pivot02,V(.082f*j02,.143f,.012f),apex02,.009f,.006f,12,7);
            door02.T(edge02).Box(pivot02,V(.026f,.011f,.023f),Q(0,18*j02));
            door02.T(gilt02).Curve(pivot02,V(.049f*j02,.072f,.025f),V(0,.144f,.035f),.0045f,.004f,10,6);
        }

        door02.M(P.steel,dark02).Ball(V(0,.025f,.032f),V(.061f,.063f,.026f),16);
        door02.M(P.trim,gilt02).Ring(V(0,.025f,.039f),.056f,.006f,Q(90),24,7);
        door02.T(edge02).Ring(V(0,.031f,.056f),.017f,.0045f,Q(90),16,6);
        door02.M(P.steel,0x10151c).Rod(V(0,.031f,.054f),V(0,.031f,.059f),.014f,.014f,16);
        door02.M(P.trim,gilt02).Beam(V(0,.012f,.056f),V(0,-.029f,.042f),.015f,.009f);
        door02.T(edge02).Rod(V(0,-.039f,.033f),V(0,-.153f,.032f),.011f,.002f,7);
        door02.Finish(arms[1].lower,"Привратник · обломок врат");
    }
}

