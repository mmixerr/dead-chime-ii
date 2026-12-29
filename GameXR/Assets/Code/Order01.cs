using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    // Cantor, first rank. Both meshes inherit the 1.038 scale of the model.
    void DressOrder01(){
        const int recess01=0x493733, bronze01=0xbd7541, rim01=0xffcf85;
        const int oxide01=0x467c72, dark01=0x674439, brass01=0xeaa75c;
        var yoke01=new Carve();
        var club01=new Carve();

        // A turned casting. Walking down the inner wall and back up the
        // outside gives the flared mouth a real underside and a solid lip.
        void Cast01(Carve mesh01,int sides01,int flutes01,float depth01,
                    params (float height01,float radius01,int tint01)[] rows01){
            mesh01.M(P.copper);
            float length01=0,width01=0;
            for(int j01=0;j01<rows01.Length;j01++){
                width01=Max(width01,rows01[j01].radius01);
                if(j01>0)length01+=Abs(rows01[j01].height01-rows01[j01-1].height01);
            }
            mesh01.Grid(sides01,rows01.Length-1,(i01,j01)=>{
                var row01=rows01[j01];
                float az01=Tau*i01/sides01;
                float r01=row01.radius01*(1+depth01*Cos(az01*flutes01));
                mesh01.T(row01.tint01);
                return Rad(az01,r01)+Y(row01.height01);
            },Tau*width01*mesh01.size,length01*mesh01.size,true);
        }

        // Chamfered ash beam. The long arm carries the two treble bells
        // clear of the ear, opposite the first striking hand.
        Vector3 Rail01(float x01){
            float d01=Abs(x01);
            float y01=.464f+(x01<0?.232f:.141f)*S(.107f,.409f,d01);
            return V(x01,y01+.025f*S(.461f,.511f,d01),-.158f+.139f*S(.075f,.385f,d01));
        }
        var bevel01=new[]{
            V(0,.030f,-.015f),V(0,.030f,.015f),V(0,.019f,.025f),V(0,-.019f,.025f),
            V(0,-.030f,.015f),V(0,-.030f,-.015f),V(0,-.019f,-.025f),V(0,.019f,-.025f)
        };
        Vector3 Edge01(float x01,int i01,float inflate01=1){
            return Rail01(x01)+bevel01[i01%8]*inflate01;
        }
        const float left01=-.511f,right01=.454f;
        yoke01.M(P.grip,0x6a3723).Grid(8,44,(i01,j01)=>
            Edge01(Lerp(left01,right01,j01/44f),i01),.191f,1.14f,true);
        for(int i01=0;i01<8;i01++){
            yoke01.Face(Rail01(left01),Edge01(left01,i01+1),Edge01(left01,i01));
            yoke01.Face(Rail01(right01),Edge01(right01,i01),Edge01(right01,i01+1));
        }
        yoke01.M(P.copper);
        for(int sign01=-1;sign01<=1;sign01+=2){
            yoke01.T(bronze01).Tube(44,5,t01=>Rail01(Lerp(left01,right01,t01))
                +V(0,sign01*.015f,.025f),t01=>.0028f);
            // Saddle straps loop over the mantle, ending at two low
            // profile bosses on the clavicles. The sternum remains exposed.
            Vector3 back01=Rail01(sign01*.185f),over01=V(sign01*.183f,.583f,.038f);
            Vector3 front01=V(sign01*.168f,.424f,.155f);
            yoke01.M(P.grip,0x522922).Curve(back01,V(sign01*.155f,.459f,-.161f),
                V(sign01*.138f,.414f,-.123f),.020f,.026f,6,6);
            yoke01.M(P.grip,0x591e17).Tube(14,8,t01=>Bez(back01,over01,front01,t01),
                t01=>.009f,Rt,3.05f);
            yoke01.M(P.copper,bronze01);
            for(int j01=-1;j01<=1;j01+=2){
                var trim01=X(.021f*j01);
                yoke01.Curve(back01+trim01,over01+trim01+Y(.010f),front01+trim01+Z(.006f),.0025f,.0025f,10,5);
            }
            yoke01.T(recess01).Rod(front01-Z(.034f),front01+Z(.012f),.024f,.029f,10);
            yoke01.T(brass01).Ring(front01+Z(.012f),.024f,.004f,Q(90),16,5);
            yoke01.T(oxide01).Ball(front01+Z(.013f),V(.015f,.019f,.008f),8);
            yoke01.T(rim01).Box(front01+Z(.021f),V(.011f,.011f,.004f),Q(0,0,45));
        }
        void Band01(float x01){
            // Swaged edges sit just proud of the two brass inlays.
            yoke01.M(P.copper).Grid(8,3,(i01,j01)=>{
                bool edge01=j01==0||j01==3;
                float at01=x01+(j01<2?-1:1)*(edge01?.015f:.012f);
                yoke01.T(edge01?rim01:bronze01);
                return Edge01(at01,i01,edge01?.97f:1.19f);
            },.225f,.037f,true);
            var boss01=Rail01(x01)+Z(.029f);
            yoke01.T(recess01).Rod(boss01,boss01+Z(.004f),.010f,.009f,7);
            yoke01.T(brass01).Orb(boss01+Z(.004f),.006f,6);
        }
        Band01(-.49f);Band01(-.185f);Band01(.185f);Band01(.433f);
        void Bell01(float x01,float scale01,float tilt01,float roll01){
            Band01(x01);
            var at01=Rail01(x01);
            var q01=Q(tilt01,0,roll01);
            yoke01.T(dark01).Ring(at01-Y(.038f),.013f,.004f,Q(90),14,6,1.34f);
            // Pivot about the centre of the moving eye, keeping the links
            // threaded even on the smallest and most tilted castings.
            yoke01.At(at01-Y(.052f)-q01*Y(.014f*scale01),q01,scale01);
            yoke01.T(brass01).Ring(Y(.014f),.012f,.004f,Q(90,90),14,6,1.26f);
            Cast01(yoke01,20,5,.018f,
                (-.014f,.004f,recess01),(-.019f,.023f,dark01),(-.039f,.028f,recess01),
                (-.076f,.035f,dark01),(-.095f,.048f,bronze01),(-.101f,.052f,dark01),
                (-.102f,.058f,rim01),(-.098f,.059f,brass01),(-.093f,.054f,bronze01),
                (-.089f,.050f,oxide01),(-.085f,.047f,brass01),(-.074f,.041f,bronze01),
                (-.049f,.035f,bronze01),(-.029f,.034f,brass01),(-.025f,.034f,recess01),
                (-.022f,.036f,rim01),(-.017f,.034f,bronze01),(-.008f,.026f,brass01),
                (-.004f,.014f,oxide01),(.003f,.010f,bronze01),(.003f,.004f,brass01));
            yoke01.T(rim01).Ring(Y(-.078f),.043f,.0025f,I,20,5);
            yoke01.T(brass01).Ring(Y(-.030f),.034f,.002f,I,20,5);
            // Pointed blind arcades repeat the shape of the nave.
            for(int i01=0;i01<5;i01++){
                float az01=Tau*i01/5;
                var crown01=Rad(az01,.034f)-Y(.035f);
                for(int s01=-1;s01<=1;s01+=2){
                    float base01=az01+s01*PI/5;
                    yoke01.Curve(crown01,Rad(base01,.040f)-Y(.048f),
                        Rad(base01,.040f)-Y(.077f),.0021f,.0025f,5,4);
                }
                yoke01.T(oxide01).Box(Rad(az01,.0375f)-Y(.058f),V(.009f,.009f,.003f),Q(0,az01*Rad2Deg,45));
                yoke01.T(brass01);
            }
            yoke01.T(recess01).Rod(Y(.005f),Y(-.128f),.005f,.004f,8);
            yoke01.T(brass01).Ball(Y(-.111f),V(.014f,.016f,.014f),10);
            yoke01.At();
        }
        Bell01(-.449f,1.05f,-14,-8);
        Bell01(-.316f,.81f,-9,4);
        Bell01(.392f,.94f,-17,7);
        yoke01.Finish(chest,"Звонарь • коромысло трёх голосов");

        // Wrist 28 closes across local X. The long half hangs down at idle,
        // then turns out with the leading fist when the cantor lunges.
        var axis01=V(1,-.12f,.10f).normalized;
        var hold01=V(-.004f,-.083f,-.036f);
        club01.At(hold01,Quaternion.FromToRotation(U,axis01));
        club01.M(P.grip,0x52241a).Rod(Y(-.118f),Y(.217f),.015f,.014f,12);
        club01.T(0x9e4632).Tube(80,5,t01=>Rad(8*Tau*t01,.015f)+Y(Lerp(-.096f,.105f,t01)),
            t01=>.0026f,U);
        // Link and ferrules echo the suspension fittings on the shoulders.
        club01.M(P.copper,bronze01).Ring(Y(-.142f),.014f,.0045f,Q(90),16,6,1.39f);
        Cast01(club01,16,4,.034f,
            (-.128f,.004f,recess01),(-.128f,.014f,bronze01),(-.122f,.023f,rim01),
            (-.117f,.024f,brass01),(-.114f,.021f,oxide01),(-.106f,.021f,bronze01),
            (-.102f,.024f,rim01),(-.098f,.022f,brass01),(-.095f,.014f,recess01));
        Cast01(club01,16,4,.03f,
            (.102f,.014f,recess01),(.102f,.023f,rim01),(.108f,.024f,bronze01),
            (.115f,.019f,oxide01),(.130f,.017f,brass01),(.174f,.015f,dark01),
            (.185f,.021f,brass01),(.190f,.021f,rim01),(.193f,.015f,recess01));
        // A pear-shaped fluted striker, with a bright continuous impact belt
        // and a short tail beyond the weight, like the three smaller tongues.
        Cast01(club01,32,8,.036f,
            (.187f,.013f,recess01),(.194f,.022f,brass01),(.205f,.025f,bronze01),
            (.218f,.027f,oxide01),(.237f,.035f,bronze01),(.260f,.048f,bronze01),
            (.280f,.057f,brass01),(.284f,.057f,oxide01),(.288f,.062f,rim01),
            (.296f,.064f,brass01),(.304f,.063f,brass01),(.308f,.060f,rim01),
            (.312f,.054f,dark01),(.323f,.043f,bronze01),(.330f,.028f,brass01),
            (.332f,.014f,oxide01),(.337f,.013f,dark01),(.362f,.011f,bronze01),
            (.366f,.013f,rim01),(.371f,.011f,brass01),(.372f,.0002f,bronze01));
        club01.T(brass01).Ring(Y(.201f),.024f,.003f,I,16,5);
        club01.T(rim01).Ring(Y(.214f),.026f,.003f,I,16,5);
        for(int i01=0;i01<8;i01++){
            float az01=Tau*i01/8;
            var spoke01=Rad(az01);
            club01.T(brass01).Curve(Y(.215f)+spoke01*.026f,Y(.249f)+spoke01*.043f,
                Y(.281f)+spoke01*.060f,.0028f,.0048f,7,5);
            club01.T(rim01).Curve(Y(.312f)+spoke01*.056f,Y(.330f)+spoke01*.041f,
                Y(.333f)+spoke01*.016f,.0038f,.002f,5,5);
            club01.T(oxide01).Box(Y(.265f)+Rad(az01+PI/8,.049f),
                V(.012f,.012f,.004f),Q(24,(az01+PI/8)*Rad2Deg,45));
        }
        club01.Finish(arms[1].tip,"Звонарь • бронзовый язык");
    }
}

