using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown13()
    {
        if(chapter!=1) return;
        const int pearl13=0xfff9f0, gild13=0xffc15c, bronze13=0xbd5221, light13=0xffe8a4;
        var stone13=new Carve();

        // Two separate raised lids. The iris slopes up and recedes at the temple.
        // Leave the native eye, the muzzle below it and the hinged jaw exposed.
        foreach(int side13 in Both)
        {
            Vector3 Lid13(float u13,float v13,int sign13)
            {
                float arch13=Sin(PI*u13);
                float eyeX13=.058f+.332f*u13;
                float eyeY13=.026f+.178f*u13+sign13*(.004f+.081f*arch13);
                float eyeZ13=.833f-.226f*u13+.012f*arch13;
                // Lower the sill for the upward view from the player's eye height.
                if(sign13<0)
                {
                    eyeY13-=.034f*arch13;
                    eyeZ13+=.024f*Sqr(Sin(PI*Min(1f,u13/.56f)));
                }
                float outerX13,outerY13,outerZ13;
                if(sign13>0)
                {
                    outerX13=.045f+.514f*u13;
                    outerY13=.39f+.076f*Cos(2*PI*u13)+.061f*u13;
                    outerZ13=.616f-.19f*u13+.132f*arch13;
                }
                else
                {
                    outerX13=.092f+.467f*u13;
                    outerY13=-.035f-.128f*arch13+.114f*u13*u13;
                    outerZ13=.868f-.449f*u13+.096f*arch13;
                }
                float crown13=Sin(PI*v13)*(.042f+.009f*Cos(Tau*5*u13));
                return V(side13*Lerp(eyeX13,outerX13,v13),Lerp(eyeY13,outerY13,v13),
                         Lerp(eyeZ13,outerZ13,v13)+crown13);
            }

            foreach(int sign13 in Both)
            {
                stone13.M(P.ivory,pearl13).Patch(32,10,(u13,v13)=>Lid13(u13,v13,sign13),.55f,.29f);
                stone13.M(P.gold,gild13).Tube(24,7,u13=>Lid13(u13,1,sign13),u13=>.014f);
                stone13.T(bronze13).Tube(24,7,u13=>Lid13(u13,0,sign13),u13=>.017f);
                stone13.M(P.eye,0xff0a15).Tube(24,7,u13=>Lid13(u13,0,sign13)+Z(.014f),
                    u13=>.003f+.01f*Sin(PI*u13));
                for(int j13=1;j13<=4;j13++)
                {
                    float f13=.2f*j13;
                    stone13.M(P.gold,light13).Tube(9,5,v13=>Lid13(f13,1-.8f*v13,sign13)+Z(.002f),
                        v13=>Lerp(.01f,.001f,v13));
                    stone13.T(gild13).Orb(Lid13(f13,.95f,sign13)+Z(.008f),.016f,6);
                }
            }

            // Join the outer edges of the lids with a carved temple and a swept horn clasp.
            Vector3 Temple13(float u13,float v13)
            {
                return VL(Lid13(1,u13,-1),Lid13(1,u13,1),v13)+
                       V(side13*.045f,0,.012f)*Sin(PI*v13)*u13;
            }
            stone13.M(P.ivory,pearl13).Patch(10,9,Temple13,.26f,.37f);
            stone13.M(P.gold,gild13).Tube(14,6,v13=>Temple13(1,v13),v13=>.012f);
            Vector3 pin13=Temple13(.81f,.46f);
            stone13.Ball(pin13,V(.037f,.086f,.032f),10,Q(0,side13*51,side13*-9),1.6f);
            stone13.M(P.eye,0xff2610).Orb(pin13+V(side13*.02f,0,.019f),.017f,8);
            stone13.M(P.gold,gild13).Curve(pin13,V(side13*.677f,.34f,.387f),
                V(side13*.589f,.444f,.155f),.022f,.014f,16,7);
            stone13.T(light13).Curve(Lid13(0,1,1),V(side13*.055f,.558f,.455f),
                V(side13*.09f,.447f,.277f),.017f,.015f,14,6);
            stone13.M(P.ivory,pearl13).Patch(6,12,(u13,v13)=>
                VL(V(0,.026f+.44f*v13,.871f-.255f*v13+.067f*Sin(PI*v13)),
                   Lid13(0,v13,1),u13),.06f,.46f);
            stone13.M(P.gold,gild13).Tube(14,6,v13=>Lid13(0,v13,1),v13=>.01f);
            stone13.T(light13).Tube(8,5,v13=>Lid13(0,v13,-1),v13=>.009f);
        }
        stone13.M(P.gold,light13).Tube(16,6,v13=>V(0,.026f+.44f*v13,.871f-.255f*v13+.067f*Sin(PI*v13)),
            v13=>.011f+.009f*v13);
        stone13.T(gild13).Ball(V(0,.344f,.746f),V(.065f,.116f,.032f),12,Q(-32),1.65f);
        stone13.M(P.eye,0xff230b).Ball(V(0,.36f,.776f),V(.029f,.075f,.02f),10,Q(-32),1.65f);
        stone13.Finish(face,"Пепельный епископ • Каменная личина");

        var shrine13=new Carve();
        // Units in this helper are relative to the socket, including the wax runs and curled flame.
        void Candle13(Vector3 foot13,float scale13,float bend13)
        {
            shrine13.At(foot13,default,scale13);
            shrine13.M(P.gold,gild13).Lathe(O,10,(0f,.001f),(.015f,.056f),(.032f,.037f),
                (.058f,.067f),(.071f,.066f),(.063f,.032f));
            shrine13.M(P.ivory,0xffdfa1).Lathe(O,10,(.058f,.036f),(.213f,.036f),
                (.222f,.037f),(.229f,.029f),(.216f,.001f));
            for(int j13=0;j13<3;j13++)
            {
                Vector3 drop13=Rad(2.4f*j13+.31f,.034f)+Y(.15f+.019f*j13);
                shrine13.Rod(drop13,Y(.223f)+XZ(drop13),.007f,.011f,5,false);
                shrine13.Orb(drop13,.007f,5);
            }
            shrine13.M(P.gold,0x55201a).Rod(Y(.216f),Y(.25f),.005f,.004f,5,false);
            shrine13.M(P.eye,0xff7910).Lathe(Y(.235f),9,(0f,.001f),(.018f,.024f),
                (.048f,.029f),(.082f,.016f,.016f,0f,.011f*bend13),
                (.122f,.001f,.001f,.004f,.041f*bend13));
            shrine13.T(0xffdf68).Ball(V(0,.27f,.018f),V(.015f,.027f,.015f),7);
            shrine13.At();
        }

        // Hexagonal lanterns. The two nearest columns frame a lit candle in the front opening.
        void Steeple13(Vector3 foot13,float scale13,float bend13)
        {
            shrine13.At(foot13,default,scale13);
            shrine13.M(P.gold,bronze13).Lathe(O,12,(-.082f,.001f),(-.048f,.104f),
                (-.019f,.161f),(.008f,.173f),(.018f,.143f),(.038f,.143f),
                (.052f,.178f),(.072f,.178f),(.076f,.001f));
            shrine13.T(gild13).Ring(Y(.056f),.174f,.011f,default,18,5);
            shrine13.T(gild13).Lathe(O,12,(.485f,.001f),(.498f,.145f),(.52f,.183f),
                (.542f,.183f),(.548f,.147f),(.569f,.173f),(.583f,.171f),(.583f,.001f));
            shrine13.T(0xd56720).Lathe(O,12,(.582f,.17f),(.647f,.133f),(.742f,.096f),
                (.94f,.038f),(1.059f,.018f));
            for(int j13=0;j13<6;j13++)
            {
                float a13=(j13+.5f)*Tau/6;
                Vector3 ray13=Rad(a13);
                Vector3 column13=.139f*ray13;
                shrine13.M(P.gold,light13).Lathe(column13,7,(.07f,.033f),(.095f,.033f),(.119f,.022f),
                    (.142f,.018f),(.34f,.015f),(.362f,.029f),(.376f,.03f),(.39f,.014f));
                foreach(int dir13 in Both)
                {
                    Vector3 point13=Rad(a13+dir13*PI/6,.128f)+Y(.506f);
                    shrine13.T(gild13).Curve(column13+Y(.372f),column13+Y(.454f),point13,.014f,.009f,6,5);
                }
                shrine13.T(light13).Curve(ray13*.17f+Y(.581f),ray13*.07f+Y(.691f),
                    ray13*.016f+Y(1.054f),.013f,.004f,10,5);
                shrine13.T(gild13).Lathe(ray13*.169f,6,(.536f,.012f),(.569f,.022f),
                    (.589f,.016f),(.632f,.009f),(.699f,.001f));
                shrine13.M(P.eye,0xff7612).Orb(ray13*.178f+Y(.532f),.012f,6);
            }
            shrine13.M(P.gold,light13).Lathe(O,9,(1.02f,.017f),(1.045f,.039f),
                (1.078f,.044f),(1.111f,.016f),(1.241f,.012f),(1.274f,.001f));
            shrine13.Rod(V(-.082f,1.173f,0),V(.082f,1.173f,0),.014f,.014f,7);
            foreach(int dir13 in Both)
                shrine13.Ball(V(dir13*.079f,1.173f,0),V(.02f,.026f,.02f),7,default,1.6f);
            shrine13.M(P.eye,0xff9a18).Orb(V(0,1.173f,.012f),.02f,8);
            Candle13(foot13+Y(.076f*scale13),scale13,bend13);
        }

        // A narrow saddle between the wing roots flares into a pierced rose window.
        Vector3 rose13=V(0,2.638f,-.322f);
        Vector3 crownFoot13=V(0,2.952f,-.322f);
        shrine13.M(P.gold,bronze13).Ring(rose13,.319f,.036f,Q(90),48,8);
        shrine13.T(light13).Ring(rose13+Z(.024f),.332f,.012f,Q(90),48,6);
        shrine13.T(gild13).Ring(rose13+Z(.021f),.294f,.012f,Q(90),48,6);
        shrine13.T(gild13).Ring(rose13,.083f,.019f,Q(90),20,6);
        shrine13.M(P.eye,0xff6812).Ball(rose13,V(.066f,.066f,.042f),12,default,1.45f);
        for(int j13=0;j13<10;j13++)
        {
            float a13=j13*Tau/10;
            Vector3 outward13=V(Sin(a13),Cos(a13),0);
            Vector3 across13=V(Cos(a13),-Sin(a13),0);
            Vector3 tip13=rose13+.299f*outward13;
            foreach(int dir13 in Both)
                shrine13.M(P.gold,light13).Curve(rose13+.083f*outward13,
                    rose13+.164f*outward13+dir13*.114f*across13+Z(.033f),
                    tip13,.013f,.009f,8,6);
            shrine13.T(gild13).Ball(tip13+Z(.028f),V(.021f,.034f,.019f),7,Q(0,0,-a13*Rad2Deg),1.7f);
            shrine13.M(P.eye,0xff7c14).Orb(tip13+Z(.044f),.01f,6);
        }
        Steeple13(crownFoot13,1.02f,.75f);
        foreach(int side13 in Both)
        {
            Vector3 foot13=V(side13*.177f,1.257f,-.405f);
            Vector3 joint13=V(side13*.234f,2.13f,-.506f);
            Vector3 seat13=V(side13*.656f,2.581f,-.306f);
            Vector3 edge13=V(side13*1.03f,2.603f,-.062f);
            shrine13.M(P.gold,bronze13).Curve(foot13,V(side13*.21f,1.559f,-.718f),joint13,.068f,.047f,14,8);
            shrine13.T(gild13).Curve(foot13,V(side13*.21f,1.559f,-.799f),joint13-Z(.032f),.024f,.02f,14,6);
            shrine13.T(bronze13).Rod(V(side13*.18f,1.69f,-.403f),joint13,.046f,.042f,8);
            shrine13.T(light13).Ball(joint13,V(.067f,.103f,.061f),10,default,1.7f);
            shrine13.T(gild13).Curve(joint13,V(0,2.197f,-.401f),rose13-Y(.313f),.038f,.039f,10,7);
            shrine13.T(bronze13).Curve(joint13,V(side13*.417f,2.472f,-.404f),seat13,.051f,.048f,12,8);
            shrine13.T(light13).Curve(joint13,V(side13*.613f,2.29f,-.352f),seat13,.023f,.027f,12,6);
            shrine13.T(gild13).Curve(seat13,V(side13*.484f,2.72f,-.268f),crownFoot13,.031f,.036f,14,7);
            shrine13.T(light13).Curve(seat13+Y(.43f),V(side13*.43f,2.933f,-.304f),
                crownFoot13+Y(.533f),.023f,.016f,16,6);
            shrine13.T(gild13).Curve(seat13,V(side13*.944f,2.307f,-.165f),edge13,.033f,.027f,12,7);
            shrine13.T(light13).Curve(seat13+Y(.422f),V(side13*.857f,2.82f,-.119f),
                edge13,.022f,.017f,12,6);
            Steeple13(seat13,.808f,-side13);
            Steeple13(edge13,.475f,side13);

            // The six outboard lights sit forward of the arches, on individual curling arms.
            for(int j13=0;j13<3;j13++)
            {
                Vector3 start13=j13==0?rose13+X(.298f*side13):j13==1?seat13:edge13;
                Vector3 cup13=V(side13*(.433f+.398f*j13),2.72f-.108f*j13,-.057f+.083f*j13);
                shrine13.M(P.gold,gild13).Curve(start13,VL(start13,cup13,.63f)-Y(.184f),
                    cup13,.026f,.017f,12,6);
                shrine13.T(light13).Curve(start13+Y(.012f),VL(start13,cup13,.47f)-Y(.061f),
                    cup13,.012f,.008f,10,5);
                Candle13(cup13,1.04f-.103f*j13,-side13);
            }
        }
        shrine13.Finish(body,"Пепельный епископ • Собор одиннадцати огней");
    }
}
