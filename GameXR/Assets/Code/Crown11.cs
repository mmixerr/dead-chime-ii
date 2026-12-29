using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    // Chapter I, first regent. All four pieces follow native bones, including severed arms.
    void Crown11()
    {
        const int ox11=0x9b4838, bronze11=0xf8a667, glint11=0xffdb9c;
        const int garnet11=0xc43232, wine11=0x64182a, coal11=0x39212c, fire11=0xce1411;

        var crown11=new Carve();
        for(int side11=-1;side11<=1;side11+=2)
        {
            int s11=side11;
            // A swept ogee in front of the ivory tines. The cross section narrows at the turn.
            Vector3 Horn11(float t11)
            {
                float u11=1-t11;
                return V(s11*(.355f*u11*u11*u11+3*1.03f*u11*u11*t11+3*1.42f*u11*t11*t11+.703f*t11*t11*t11),
                    .335f+1.16f*t11-.092f*Sin(Tau*t11),.39f-.262f*Sin(PI*t11)+.052f*t11);
            }
            Quaternion Frame11(float t11)
            {
                Vector3 up11=(Horn11(t11+.001f)-Horn11(t11-.001f)).normalized;
                return Quaternion.LookRotation(Vector3.ProjectOnPlane(F,up11),up11);
            }
            float Width11(float t11)=>.001f+.165f*Pow(1-t11,.71f)*(1+.054f*Sin(Tau*12*t11));
            Vector3 Shell11(float t11,float a11)
            {
                float w11=Width11(t11)*(1+.076f*Cos(6*a11-4*t11));
                return Horn11(t11)+Frame11(t11)*V(w11*Sin(a11),0,w11*.83f*Cos(a11));
            }
            crown11.M(P.steel,garnet11).Patch(24,60,(a11,t11)=>Shell11(t11,Tau*a11),.66f,1.63f,true);
            crown11.M(P.copper,ox11).Ball(Horn11(0),V(.143f,.125f,.157f),16);
            for(int j11=0;j11<8;j11++)
            {
                float t11=.039f+.091f*j11;
                crown11.M(P.copper,j11%3==0?glint11:ox11).Ring(Horn11(t11),Width11(t11)*1.03f,
                    .017f-.0013f*j11,Frame11(t11),24,6,.83f);
            }
            for(int j11=-1;j11<=1;j11+=2)
            {
                int flank11=j11;
                crown11.M(P.copper,flank11<0?bronze11:ox11).Tube(40,6,
                    t11=>Shell11(t11*.95f,flank11*.55f+s11*t11*.6f),t11=>.011f-.009f*t11);
            }
            for(int j11=0;j11<5;j11++)
            {
                float t11=.16f+.096f*j11;
                Vector3 base11=Horn11(t11);
                Quaternion q11=Frame11(t11);
                Vector3 root11=base11+q11*X(s11*Width11(t11)*.72f);
                crown11.M(P.steel,j11%2==0?wine11:garnet11).Tube(10,10,
                    u11=>root11+q11*V(s11*(.263f-.024f*j11)*u11,.224f*u11*u11,.037f*u11),
                    u11=>(.086f-.009f*j11)*(1-u11)+.0006f,F,.65f,.083f);
            }

            // The arc begins above the native eyes (highest eye is y=.174 in face space).
            Vector3 Brow11(float t11)=>V(s11*.562f*t11,.295f+.135f*t11*t11,.621f-.27f*t11*t11);
            crown11.M(P.steel,wine11).Tube(18,12,Brow11,t11=>.055f+.028f*t11,U,1.12f);
            for(int j11=-1;j11<=1;j11+=2)
            {
                int rail11=j11;
                crown11.M(P.copper,bronze11).Tube(18,6,t11=>Brow11(t11)+V(0,rail11*(.047f+.025f*t11),.033f),t11=>.014f);
            }
            for(int j11=0;j11<3;j11++)
            {
                Vector3 foot11=Brow11(.21f+j11*.258f);
                float rise11=j11==1?.542f:.345f;
                Vector3 end11=foot11+V(s11*(.023f+.047f*j11),rise11,-.083f);
                crown11.M(P.copper,j11==1?bronze11:ox11).Tube(12,10,
                    u11=>Bez(foot11,foot11+V(-.01f*s11,.124f,.042f),end11,u11),
                    u11=>.0005f+.068f*(1-u11)*(.78f+.37f*Sin(PI*u11)),F,.65f,.12f);
                crown11.M(P.lamp,fire11).Ball(foot11+Z(.067f),V(.019f,.037f,.022f),8);
            }
            Vector3 join11=V(0,.847f,.553f);
            crown11.M(P.copper,glint11).Curve(Brow11(.31f),V(.187f*s11,.674f,.63f),join11,.026f,.015f,20,7);
            crown11.T(ox11).Curve(Brow11(.63f),V(.308f*s11,.548f,.598f),join11,.029f,.008f,20,7);
        }
        // Garnet suspended in the open arch.
        crown11.M(P.copper,bronze11).Lathe(V(0,.834f,.549f),10,
            (-.079f,.006f),(-.024f,.046f),(.04f,.05f),(.185f,.001f,.001f,-.044f));
        crown11.T(glint11).Ring(V(0,.537f,.62f),.103f,.017f,Q(90),28,7,2.1f);
        crown11.T(bronze11).Rod(V(0,.746f,.621f),V(0,.829f,.551f),.022f,.032f,10);
        crown11.M(P.lamp,fire11).Lathe(V(0,.532f,.628f),8,
            (-.209f,.001f),(-.011f,.069f,.057f),(.063f,.059f,.044f),(.214f,.001f));
        crown11.Finish(face,"Кровавый регент · венец рассечения",layer:P.Actor);

        // Equal-distance links: changing the curvature must not pull the end links apart.
        void Fetters11(Carve mesh11,Vector3 start11,Vector3 bend11,Vector3 last11,int gaps11)
        {
            Vector3 Path11(float t11)=>Bez(start11,bend11,last11,t11);
            float[] lengths11=new float[33];
            for(int j11=1;j11<=32;j11++)
                lengths11[j11]=lengths11[j11-1]+Vector3.Distance(Path11(j11/32f),Path11((j11-1)/32f));
            float step11=lengths11[32]/gaps11;
            float radius11=step11/2.34f;
            int k11=1;
            for(int j11=0;j11<=gaps11;j11++)
            {
                float distance11=step11*j11;
                while(k11<32 && lengths11[k11]<distance11)k11++;
                float t11=(k11-1+InverseLerp(lengths11[k11-1],lengths11[k11],distance11))/32f;
                Vector3 dir11=VL(bend11-start11,last11-bend11,t11).normalized;
                Quaternion twist11=Quaternion.LookRotation(dir11,U)*Q(0,0,33+90*j11+11*Sin(j11*1.65f));
                mesh11.M(P.copper,j11%4==0?glint11:bronze11).Ring(Path11(t11),radius11,.292f*radius11,twist11,16,7,1.56f);
            }

            // Chased, forked counterweight on the last eye.
            Vector3 axis11=(last11-bend11).normalized;
            mesh11.At(last11+axis11*(radius11*1.55f),Quaternion.FromToRotation(U,axis11));
            mesh11.M(P.copper,ox11).Lathe(O,12,(-.022f,.003f),(.004f,.041f),(.041f,.062f),
                (.069f,.057f),(.104f,.03f),(.115f,.001f));
            mesh11.T(glint11).Ring(Y(.05f),.059f,.009f,default,16,6);
            mesh11.M(P.lamp,fire11).Lathe(O,7,(.073f,.002f),(.15f,.033f),(.239f,.001f));
            for(int j11=0;j11<3;j11++)
            {
                Vector3 spur11=Rad(Tau*j11/3);
                mesh11.M(P.copper,bronze11).Curve(Y(.052f)+spur11*.039f,Y(.139f)+spur11*.123f,
                    Y(.252f)+spur11*.026f,.026f,.0006f,9,7);
            }
            mesh11.At();
        }
        for(int i11=0;i11<2;i11++)
        {
            int s11=i11*2-1;
            var pad11=new Carve();
            Vector3 pin11=V(.174f*s11,.09f,.379f);
            Vector3 hook11=V(.351f*s11,.303f,.158f);
            pad11.M(P.copper,ox11).Curve(pin11,V(.24f*s11,.416f,.385f),hook11,.073f,.052f,14,10);
            pad11.T(bronze11).Curve(hook11,V(.21f*s11,.39f,.014f),V(.116f*s11,.302f,-.156f),.071f,.04f,14,10);
            pad11.T(ox11).Ball(hook11,V(.087f,.079f,.084f),12);
            pad11.M(P.steel,wine11).Ball(pin11,V(.191f,.18f,.104f),18);
            pad11.M(P.copper,bronze11).Ring(pin11+Z(.057f),.157f,.024f,Q(90),28,7);
            pad11.T(glint11).Ring(pin11+Z(.1f),.086f,.013f,Q(90),22,6);
            pad11.M(P.lamp,fire11).Ball(pin11+Z(.1f),V(.041f,.079f,.037f),10,default,.63f);
            for(int j11=0;j11<8;j11++)
            {
                Vector3 spoke11=Q(90)*Rad(Tau*j11/8);
                pad11.M(P.copper,glint11).Orb(pin11+spoke11*.156f+Z(.077f),.022f,8);
                pad11.T(ox11).Rod(pin11+spoke11*.147f+Z(.057f),pin11+spoke11*.226f+Z(.085f),.036f,.001f,7);
            }
            Fetters11(pad11,pin11+V(.14f*s11,.007f,.092f),V(.72f*s11,-.288f,.628f),
                V(1.306f*s11,-.09f+.082f*s11,.566f),10);
            Fetters11(pad11,hook11,V(.886f*s11,.628f,.196f),V(1.641f*s11,.396f-.113f*s11,-.061f),12);
            pad11.Finish(arms[i11].upper,"Кровавый регент · сорванные оковы "+i11,layer:P.Actor);
        }

        // Forearm space: Z runs to the wrist, X away from the torso.
        Transform lower11=arms[1].lower;
        Vector3 along11=lower11.InverseTransformPoint(arms[1].tip.position).normalized;
        Quaternion brace11=Quaternion.LookRotation(along11,Vector3.Cross(along11,Rt));
        var blade11=new Carve();
        for(int i11=0;i11<2;i11++)
        {
            float radius11=i11==0?.322f:.216f;
            Vector3 hub11=V(.053f,0,i11==0?.283f:.815f);
            blade11.At(hub11,Q(90));
            blade11.M(P.steel,coal11).Lathe(O,32,
                (-.073f,radius11-.022f),(-.073f,radius11),(-.044f,radius11+.014f),
                (.041f,radius11+.014f),(.073f,radius11),(.073f,radius11-.022f),(-.073f,radius11-.022f));
            for(int j11=-1;j11<=1;j11+=2)
                blade11.M(P.copper,bronze11).Ring(Y(.064f*j11),radius11,.017f,default,32,7);
            for(int j11=0;j11<10;j11++)
                blade11.T(glint11).Orb(Rad(Tau*j11/10,radius11+.015f),.018f,7);
            blade11.At();
            Vector3 stop11=hub11+X(radius11+.121f);
            blade11.T(ox11).Rod(hub11+X(radius11-.044f),stop11,.092f,.068f,12);
            blade11.T(bronze11).Rod(stop11-Y(.077f),stop11+Y(.077f),.057f,.057f,12);
            for(int j11=-1;j11<=1;j11+=2)
            {
                blade11.T(glint11).Ring(stop11+Y(.074f*j11),.048f,.011f,default,16,6);
                blade11.M(P.lamp,fire11).Orb(stop11+Y(.078f*j11),.025f,9);
                blade11.M(P.copper,bronze11);
            }
        }

        // Real cuts through both bevels. Each station is (distance along the ulna, outer edge).
        Vector2[] edge11={
            new Vector2(-.106f,.582f),new Vector2(-.047f,.718f),new Vector2(.135f,.675f),
            new Vector2(.169f,.603f),new Vector2(.196f,.655f),new Vector2(.274f,.642f),
            new Vector2(.312f,.598f),new Vector2(.339f,.617f),new Vector2(.362f,.58f),
            new Vector2(.389f,.634f),new Vector2(.572f,.627f),new Vector2(.605f,.525f),
            new Vector2(.642f,.569f),new Vector2(.668f,.557f),new Vector2(.688f,.626f),
            new Vector2(.883f,.63f),new Vector2(.928f,.576f),new Vector2(.962f,.631f),
            new Vector2(1.087f,.644f),new Vector2(1.113f,.603f),new Vector2(1.138f,.636f),
            new Vector2(1.207f,.618f),new Vector2(1.352f,.575f),new Vector2(1.474f,.523f),
            new Vector2(1.597f,.438f)
        };
        float[] strip11={0,.09f,.242f,.315f,.395f,.713f,1};
        float[] relief11={.009f,.041f,.052f,.041f,.053f,.031f,.0015f};
        int[] color11={ox11,wine11,coal11,garnet11,0x985463,0xffcfb2};
        Vector3 Section11(int row11,int col11,int side11)
        {
            float z11=edge11[row11].x;
            float inner11=.316f+.161f*Sqr(z11-.935f)+.05f*S(1.22f,1.6f,z11);
            float bevel11=Lerp(inner11,edge11[row11].y,strip11[col11]);
            return V(bevel11,side11*relief11[col11]*(1-.96f*S(1.22f,1.6f,z11)),z11);
        }
        int tail11=edge11.Length-1;
        blade11.M(P.steel);
        for(int row11=0;row11<tail11;row11++)
        {
            int next11=row11+1;
            for(int j11=0;j11<6;j11++)
            {
                blade11.T(color11[j11]);
                blade11.Face(Section11(row11,j11,1),Section11(next11,j11,1),
                    Section11(next11,j11+1,1),Section11(row11,j11+1,1));
                blade11.Face(Section11(row11,j11,-1),Section11(row11,j11+1,-1),
                    Section11(next11,j11+1,-1),Section11(next11,j11,-1));
            }
            blade11.T(coal11).Face(Section11(row11,0,-1),Section11(next11,0,-1),
                Section11(next11,0,1),Section11(row11,0,1));
            blade11.T(glint11).Face(Section11(row11,6,1),Section11(next11,6,1),
                Section11(next11,6,-1),Section11(row11,6,-1));
            if(row11<tail11-1)
                for(int s11=-1;s11<=1;s11+=2)
                    blade11.M(P.lamp,fire11).Rod(Section11(row11,3,s11),Section11(next11,3,s11),
                        .0055f,.0055f,6,false);
            blade11.M(P.steel);
        }
        for(int j11=0;j11<6;j11++)
        {
            blade11.T(coal11).Face(Section11(0,j11,-1),Section11(0,j11,1),
                Section11(0,j11+1,1),Section11(0,j11+1,-1));
            blade11.T(glint11).Face(Section11(tail11,j11,1),Section11(tail11,j11,-1),
                Section11(tail11,j11+1,-1),Section11(tail11,j11+1,1));
        }
        blade11.Finish(lower11,"Кровавый регент · изрубленный тесак",q:brace11,layer:P.Actor);
    }
}
