using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown21()
    {
        if(chapter!=2)return;
        const int midnight21=0x102e5c, enamel21=0x22588e, azure21=0x308fde;
        const int pale21=0x90d5ff, snow21=0xe6fcff, line21=0x368eff;

        // Separate normals on each prism facet. A short bevel, a long stem and
        // a second cleavage near the tip catch the light as the wearer moves.
        void Shard21(Carve dst21,Vector3 start21,Vector3 end21,float radius21,
            float depth21=.68f,int sides21=6,float spin21=0)
        {
            Vector3 axis21=(end21-start21).normalized;
            Vector3 right21=Vector3.Cross(axis21,Abs(axis21.z)<.94f?F:U).normalized;
            Vector3 front21=Vector3.Cross(right21,axis21);
            Vector3 At21(int i21,float t21,float width21)
            {
                float a21=i21*Tau/sides21+spin21+.105f*t21;
                return VL(start21,end21,t21)+radius21*width21*
                    (right21*Sin(a21)+front21*(depth21*Cos(a21)));
            }
            dst21.M(P.steel);
            for(int j21=0;j21<sides21;j21++)
            {
                int k21=j21+1;
                Vector3 a21=At21(j21,.081f,.84f),b21=At21(k21,.081f,.84f);
                Vector3 c21=At21(j21,.155f,1),d21=At21(k21,.155f,1);
                Vector3 e21=At21(j21,.52f,.75f),f21=At21(k21,.52f,.75f);
                Vector3 g21=At21(j21,.765f,.47f),h21=At21(k21,.765f,.47f);
                dst21.T(midnight21).Face(start21,b21,a21);
                dst21.T((j21&1)==0?pale21:azure21).Face(a21,b21,d21,c21);
                dst21.T(j21%3==0?azure21:j21%3==1?enamel21:pale21).Face(c21,d21,f21,e21);
                dst21.T(j21%3==0?pale21:j21%3==1?azure21:snow21).Face(e21,f21,h21,g21);
                dst21.T((j21&1)==0?snow21:pale21).Face(g21,h21,end21);
            }
        }

        // Curved, solid armour with a rolled edge on all four sides.
        void Shell21(Carve dst21,int nx21,int ny21,System.Func<float,float,Vector3> skin21,Vector3 back21)
        {
            dst21.M(P.steel,enamel21).Patch(nx21,ny21,skin21,.53f,.17f);
            dst21.T(midnight21).Patch(nx21,ny21,(u21,v21)=>skin21(1-u21,v21)+back21,.53f,.17f);
            dst21.M(P.silver,pale21).Patch(nx21,1,(u21,v21)=>skin21(u21,0)+back21*(1-v21),.53f,.012f);
            dst21.Patch(nx21,1,(u21,v21)=>skin21(u21,1)+back21*v21,.53f,.012f);
            dst21.Patch(ny21,1,(u21,v21)=>skin21(0,u21)+back21*v21,.17f,.012f);
            dst21.Patch(ny21,1,(u21,v21)=>skin21(1,u21)+back21*(1-v21),.17f,.012f);
        }

        // Six split branches grown from a single setting. Local normal points
        // out of the enamel so the same relief can wrap both shoulder fans.
        void Flake21(Carve dst21,Vector3 hub21,Vector3 normal21,float scale21)
        {
            var rot21=Quaternion.LookRotation(normal21,U);
            var out21=rot21*F;
            dst21.M(P.silver,snow21).Ring(hub21,scale21*.43f,scale21*.045f,rot21*Q(90),18,6);
            for(int r21=0;r21<6;r21++)
            {
                float a21=r21*Tau/6;
                Vector3 ray21=rot21*V(Sin(a21),Cos(a21),0)*scale21;
                Vector3 fork21=Vector3.Cross(ray21,out21);
                dst21.M(P.silver,pale21).Rod(hub21,hub21+ray21,.073f*scale21,.019f*scale21,6);
                for(int s21=-1;s21<=1;s21+=2)
                    dst21.T(snow21).Rod(hub21+ray21*.51f,hub21+ray21*.77f+fork21*(s21*.22f),
                        .049f*scale21,.013f*scale21,5);
            }
            dst21.M(P.steel,midnight21).Ball(hub21,scale21*V(.34f,.34f,.15f),10,rot21);
            Shard21(dst21,hub21,hub21+out21*scale21*.45f,.251f*scale21,1,8);
            dst21.M(P.rune,line21).Ring(hub21+out21*(.099f*scale21),scale21*.299f,.029f*scale21,rot21*Q(90),16,5);
        }

        // Two separate half-masks. Leave the nose, mouth and the luminous
        // centres of the original eyes visible through actual openings.
        var mask21=new Carve();
        for(int s21=-1;s21<=1;s21+=2)
        {
            Vector3 Skin21(float x21,float y21,float lift21)
            {
                return V(x21*s21,y21,.241f-2.04f*x21*x21-.038f*Pow(x21/.224f,6)+lift21);
            }
            Vector3 Brow21(float u21,float v21)
            {
                float w21=s21>0?u21:1-u21;
                float x21=.024f+.193f*w21+.009f*v21;
                float low21=.035f+.036f*w21-.024f*Pow(w21,5);
                return Skin21(x21,low21+v21*(.041f+.069f*w21),.012f+.009f*Sin(v21*PI));
            }
            Vector3 Cheek21(float u21,float v21)
            {
                float w21=s21>0?u21:1-u21;
                float x21=.058f+.158f*w21+.015f*(1-v21);
                float y21=Lerp(-.087f-.059f*Sin(PI*w21),-.027f+.026f*w21,v21);
                return Skin21(x21,y21,.012f+.012f*Sin(PI*v21));
            }
            Shell21(mask21,16,6,Brow21,-Z(.013f));
            Shell21(mask21,16,8,Cheek21,-Z(.014f));
            mask21.M(P.silver,snow21).Tube(18,7,t21=>Brow21(t21,0),t21=>.006f);
            mask21.T(pale21).Tube(18,6,t21=>Cheek21(t21,0),t21=>.005f);
            mask21.T(snow21).Tube(18,6,t21=>Cheek21(t21,1),t21=>.004f);
            // The original eye rises towards the temple. Two slender blue
            // rims follow its contour, with the old luminous core in between.
            Vector3 inner21=V(.074f*s21,-.008f,.182f),outer21=V(.145f*s21,.022f,.14f);
            mask21.M(P.rune,0x2965ff).Curve(inner21,V(.108f*s21,.009f,.196f),outer21,.0026f,.0018f,10,5);
            mask21.T(line21).Curve(inner21,V(.116f*s21,-.021f,.196f),outer21,.0028f,.002f,10,5);
            mask21.T(line21).Tube(20,6,t21=>{
                float w21=.025f+.61f*t21;
                return Cheek21(s21>0?w21:1-w21,.89f)+Z(.002f);
            },t21=>.002f+.0026f*Sin(PI*t21));
            mask21.M(P.silver,pale21).Curve(Skin21(.183f,-.044f,.017f),Skin21(.238f,.013f,.058f),
                Skin21(.192f,.092f,.021f),.021f,.017f,12,8);

            for(int j21=0;j21<5;j21++)
            {
                float w21=.13f+.175f*j21;
                float at21=s21>0?w21:1-w21;
                float inset21=s21>0?-.064f:.064f;
                Vector3 base21=Cheek21(at21,.84f);
                Vector3 point21=Cheek21(at21+inset21,.04f);
                mask21.M(P.silver,pale21).Curve(base21,Cheek21(at21,.45f)+Z(.012f),point21,.0049f,.002f,7,5);
                Shard21(mask21,Brow21(at21,.17f),Brow21(at21-inset21,.97f)+Z(.005f),.011f,.52f,6);
                mask21.M(P.silver,snow21).Orb(base21,.006f,7);
            }
            Vector3 temple21=V(s21*.217f,.042f,.096f);
            mask21.M(P.steel,midnight21).Ball(temple21,V(.046f,.078f,.057f),16);
            Flake21(mask21,temple21+V(.034f*s21,0,.033f),V(.76f*s21,0,.66f),.052f);
            for(int j21=0;j21<3;j21++)
            {
                float z21=.131f-.037f*j21;
                Shard21(mask21,V(.212f*s21,.023f,z21),
                    V((.233f+.021f*j21)*s21,-.119f-.054f*j21,z21-.015f),.022f,.78f,8);
            }
        }
        mask21.Finish(face,"Снегобор · ледяные надбровья");

        // The middle tine clears the existing solar disc. The lateral forks
        // spread beyond the old circlet, leaving sky between the three blades.
        var crown21=new Carve();
        Vector3 seat21=V(0,.122f,-.021f);
        crown21.M(P.steel,midnight21).Lathe(seat21,40,(-.03f,.232f,.25f),(-.019f,.257f,.279f),
            (.022f,.257f,.279f),(.032f,.25f,.272f),(.028f,.229f,.249f),(-.03f,.232f,.25f));
        for(int rim21=-1;rim21<=1;rim21+=2)
            crown21.M(P.silver,snow21).Ring(seat21+Y(.021f*rim21),.257f,.006f,I,40,7,1.086f);
        for(int j21=0;j21<24;j21++)
        {
            float a21=j21*Tau/24;
            Vector3 setting21=seat21+V(.257f*Sin(a21),0,.279f*Cos(a21));
            crown21.M(P.silver,pale21).Ball(setting21,V(.016f,.021f,.01f),8,Q(0,a21*Rad2Deg),.66f);
            crown21.M(P.rune,line21).Orb(setting21+Rad(a21,.009f),.006f,6);
        }

        for(int tine21=-1;tine21<=1;tine21++)
        {
            bool main21=tine21==0;
            Vector3 base21=main21?V(0,.113f,.212f):V(.157f*tine21,.109f,.163f);
            Vector3 tip21=main21?V(0,1.186f,.158f):V(.501f*tine21,.936f,.054f);
            float width21=main21?.113f:.093f;
            Vector3 axis21=(tip21-base21).normalized;
            Vector3 side21=Vector3.Cross(axis21,F).normalized;
            Vector3 out21=Vector3.Cross(side21,axis21);
            Shard21(crown21,base21,tip21,width21,.67f,10);
            Vector3 Front21(float t21)
            {
                float w21=t21<.155f?Lerp(.84f,1,InverseLerp(.081f,.155f,t21)):
                    t21<.52f?Lerp(1,.75f,InverseLerp(.155f,.52f,t21)):
                    t21<.765f?Lerp(.75f,.47f,InverseLerp(.52f,.765f,t21)):
                    Lerp(.47f,0,InverseLerp(.765f,1,t21));
                return VL(base21,tip21,t21)+out21*(w21*width21*.67f);
            }
            crown21.M(P.rune,line21).Tube(24,6,t21=>Front21(.14f+.796f*t21),t21=>.005f-.003f*t21);
            for(int s21=-1;s21<=1;s21+=2)
            {
                // Skirts and open lateral flutes, then fine barbs in the ice.
                Vector3 shoulder21=VL(base21,tip21,.17f)+side21*(s21*width21*.71f);
                Vector3 knee21=VL(base21,tip21,.32f)+side21*(s21*width21*1.56f);
                Vector3 end21=VL(base21,tip21,.66f)+side21*(s21*width21*.54f);
                crown21.M(P.silver,snow21).Curve(shoulder21,knee21+out21*.038f,knee21,.019f,.012f,9,7);
                crown21.T(pale21).Curve(knee21,knee21+axis21*.133f,end21,.012f,.004f,14,7);
                Shard21(crown21,knee21-axis21*.034f,knee21+axis21*.218f+side21*(s21*.018f),.024f,.67f,8);
                for(int j21=0;j21<5;j21++)
                {
                    float t21=.256f+.094f*j21;
                    Vector3 heel21=Front21(t21);
                    Vector3 barb21=Front21(t21+.074f)+side21*(s21*width21*(.68f-.088f*j21))-out21*.013f;
                    crown21.M(P.silver,snow21).Curve(heel21,VL(heel21,barb21,.66f)-axis21*.014f,barb21,.0045f,.002f,6,5);
                }
            }
            Flake21(crown21,Front21(.158f),out21,main21?.093f:.068f);
        }
        crown21.Finish(n[26],"Снегобор · трезубец стужи");

        // The pad nodes are animated independently of the mirrored arms.
        // Work in their own frames, keeping the star on each old pauldron free.
        for(int s21=-1;s21<=1;s21+=2)
        {
            var pad21=new Carve();
            Vector3 Eave21(int row21,float w21,float v21)
            {
                float a21=Lerp(-1.39f,1.12f,w21);
                float rise21=.169f*v21;
                float bevel21=1-Cos(v21*1.27f);
                float radius21=.567f-.047f*row21-.234f*bevel21;
                float depth21=.392f-.031f*row21-.177f*bevel21;
                float flute21=.5f+.5f*Cos(14*PI*w21);
                float y21=-.072f+.088f*row21+rise21-.037f*(1-v21)*flute21;
                return V(s21*(.049f+radius21*Cos(a21)),y21,-.064f+depth21*Sin(a21));
            }
            for(int row21=0;row21<3;row21++)
            {
                Shell21(pad21,42,6,(u21,v21)=>Eave21(row21,s21>0?1-u21:u21,v21),-Y(.015f));
                pad21.M(P.silver,snow21).Tube(56,7,t21=>Eave21(row21,t21,0),t21=>.009f);
                pad21.T(pale21).Tube(42,5,t21=>Eave21(row21,t21,.177f),t21=>.0045f);
                for(int j21=0;j21<=7;j21++)
                {
                    float t21=j21/7f;
                    Vector3 pin21=Eave21(row21,t21,.086f);
                    pad21.M(P.silver,snow21).Orb(pin21,.012f,7);
                    pad21.T(pale21).Tube(7,5,u21=>Eave21(row21,t21,.19f+.47f*u21),u21=>.005f-.002f*u21);
                    if(row21==0)
                        Shard21(pad21,pin21,pin21+V(.039f*s21,-.091f-.049f*(j21%3),0),.018f,.74f,6);
                }
            }

            // Seven swept spines cast a jagged skyline. Each branches twice
            // and has a cuff on the broadest part of the ice.
            for(int j21=0;j21<7;j21++)
            {
                float t21=(j21+.53f)/7.08f;
                float fan21=Sin(PI*t21);
                Vector3 root21=Eave21(2,t21,.40f);
                Vector3 tip21=root21+V(s21*(.231f+.325f*fan21),
                    .19f+.496f*fan21-.101f*(j21%2),-.106f+.182f*(t21-.5f));
                Vector3 axis21=(tip21-root21).normalized;
                Vector3 cross21=Vector3.Cross(axis21,F).normalized;
                Vector3 normal21=Vector3.Cross(cross21,axis21);
                Vector3 base21=root21-axis21*.061f;
                float width21=.037f+.036f*fan21;
                Shard21(pad21,base21,tip21,width21,.73f,8);
                var turn21=Quaternion.LookRotation(normal21,axis21);
                Vector3 band21=VL(base21,tip21,.155f);
                pad21.M(P.silver,snow21).Ring(band21,width21,.008f,turn21,16,6,.73f);
                pad21.M(P.rune,line21).Ring(band21+axis21*.015f,width21*.982f,.003f,turn21,16,5,.73f);
                for(int side21=-1;side21<=1;side21+=2)
                {
                    Vector3 branch21=cross21*(side21*s21);
                    Vector3 wall21=VL(base21,tip21,.57f)+branch21*(.67f*width21);
                    pad21.M(P.silver,pale21).Curve(band21+branch21*width21,
                        VL(base21,tip21,.37f)+branch21*(.87f*width21),wall21,.0065f,.003f,9,5);
                    for(int i21=0;i21<2;i21++)
                    {
                        float start21=.23f+.205f*i21;
                        Vector3 sprout21=VL(base21,tip21,start21)+branch21*(width21*.53f);
                        Vector3 finger21=sprout21+axis21*(.118f+.129f*fan21-.06f*i21)
                            +branch21*(width21*(1.71f-.39f*i21))+normal21*(.027f*(1-i21));
                        Shard21(pad21,sprout21,finger21,width21*(.401f-.081f*i21),.82f,6);
                    }
                }
            }
            Vector3 clasp21=Eave21(1,.943f,.22f);
            Vector3 outward21=V(.53f*s21,.15f,.84f).normalized;
            pad21.M(P.steel,midnight21).Ball(clasp21,V(.132f,.132f,.045f),16,Quaternion.LookRotation(outward21,U));
            pad21.M(P.silver,snow21).Ring(clasp21+outward21*.02f,.121f,.008f,
                Quaternion.LookRotation(outward21,U)*Q(90),28,6);
            Flake21(pad21,clasp21+outward21*.045f,outward21,.112f);
            pad21.Finish(n[s21>0?124:207],s21>0?"Снегобор · восточный скат":"Снегобор · западный скат");
        }
    }
}
