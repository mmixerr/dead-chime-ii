using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder00(){
        const int copper00=0xcd7542, lip00=0xffbc70, oxide00=0x508078, soot00=0x573129;

        // Alternating oval links follow a shallow catenary. Their long axes
        // point along the tangent, including the two links on the pins.
        void Links00(Carve mesh00,Vector3 a00,Vector3 mid00,Vector3 b00,int spans00){
            for(int j00=0;j00<=spans00;j00++){
                float t00=(float)j00/spans00;
                Vector3 dir00=VL(mid00-a00,b00-mid00,t00).normalized;
                Quaternion frame00=Quaternion.FromToRotation(F,dir00)*Q(0,0,17+90*j00);
                mesh00.M(P.copper,j00%2==0?lip00:copper00)
                    .Ring(Bez(a00,mid00,b00,t00),.009f,.0026f,frame00,10,5,1.54f);
            }
        }

        // The hood sits 91 mm below the occipital joint. Fit its long
        // fore/aft section and leave the mouth and eyes below the rim.
        var crown00=new Carve();
        Vector3 axis00=Z(-.016f);
        Vector3 Band00(float a00,float y00)=>axis00+V(.122f*Sin(a00),y00,.157f*Cos(a00));
        crown00.M(P.copper,copper00).Loft(axis00,60,1,(v00,a00,j00)=>{
            float crest00=Pow(.5f+.5f*Cos(10*a00),2);
            v00.y+=.027f*crest00*S(.111f,.132f,v00.y);
            return v00;
        },(.086f,.111f,.144f),(.086f,.121f,.156f),(.093f,.124f,.159f),
          (.111f,.122f,.157f),(.132f,.121f,.154f),(.132f,.113f,.146f),
          (.093f,.109f,.141f),(.086f,.111f,.144f));
        crown00.T(lip00).Ring(axis00+Y(.089f),.123f,.004f,I,44,5,1.286f);
        crown00.T(oxide00).Ring(axis00+Y(.124f),.121f,.003f,I,44,5,1.286f);
        for(int i00=0;i00<10;i00++){
            float a00=Tau*i00/10;
            Vector3 boss00=Band00(a00,.111f)+Rad(a00,.0015f);
            crown00.M(P.copper,i00%2==0?lip00:oxide00).Ball(boss00,V(.009f,.013f,.006f),6,Q(0,a00*Rad2Deg));
            for(int s00=-1;s00<=1;s00+=2)
                crown00.T(lip00).Rod(Band00(a00+.21f*s00,.092f),Band00(a00,.128f),.0025f,.0032f,6,false);
            if(i00%2!=0)continue;

            // Uneven stubs, curled wax runs and a black wick inside a bent
            // teardrop. Each flame tapers independently of the copper socket.
            Vector3 base00=Band00(a00,.141f);
            float tall00=i00==0?.104f:.067f+.017f*Sin(2.31f*i00);
            crown00.M(P.copper,lip00).Lathe(base00,12,
                (-.012f,.012f),(.004f,.019f),(.008f,.026f),(.014f,.026f),(.016f,.012f));
            crown00.M(P.ivory,0xffd69a).Loft(base00,12,1,(v00,k00,j00)=>{
                if(j00>=3)v00.y+=.004f*Sin(3*k00+a00)+.002f*Cos(5*k00);
                return v00;
            },(.011f,.016f),(.022f,.018f),(tall00-.016f,.016f),
              (tall00,.017f),(tall00-.004f,.011f),(tall00-.008f,.0002f));
            for(int j00=0;j00<2;j00++){
                Vector3 wax00=Rad(a00+j00*1.72f);
                crown00.Curve(base00+Y(tall00-.007f)+wax00*.014f,
                    base00+Y(tall00-.019f)+wax00*.021f,
                    base00+Y(tall00-.029f-.01f*j00)+wax00*.017f,.004f,.0026f,4,5);
            }
            Vector3 wick00=base00+Y(tall00);
            crown00.M(P.copper,soot00).Rod(wick00-Y(.01f),wick00+Y(.012f),.002f,.0015f,5,false);
            crown00.M(P.lamp,0xff8929).Lathe(wick00,8,
                (.006f,.0002f),(.012f,.008f),(.02f,.007f),(.029f,.004f,.004f,-.003f),
                (.041f,.0002f,.0002f,-.011f,.003f*Sin(a00)));
        }
        // The two weights hang beside the cheeks rather than across the eyes.
        for(int s00=-1;s00<=1;s00+=2){
            Vector3 pin00=Band00(s00*1.29f,.094f);
            Vector3 end00=pin00+V(s00*.013f,-.128f,.021f);
            crown00.M(P.copper,lip00).Ring(pin00,.011f,.003f,Q(0,0,90),10,5);
            Links00(crown00,pin00,pin00+V(.021f*s00,-.062f,.005f),end00,6);
            crown00.T(copper00).Lathe(end00,8,(-.059f,.001f),(-.033f,.014f),
                (-.021f,.017f),(-.014f,.008f),(-.003f,.006f),(.001f,.001f));
            crown00.M(P.lamp,0xff6921).Orb(end00-Y(.024f)+Z(.013f),.005f,6);
        }
        crown00.Finish(skull,"Кадильщик · пять огней",layer:P.Actor);

        // The wrist's -Y axis follows the fingers. Run the cross-grip
        // underneath the knuckles, then take the load on three chains.
        var bowl00=new Carve();
        bowl00.M(P.copper,soot00).Rod(X(-.071f),X(.071f),.012f,.012f,12);
        for(int s00=-1;s00<=1;s00+=2){
            Vector3 knob00=X(.063f*s00);
            bowl00.T(lip00).Ball(knob00,V(.016f,.018f,.018f),8);
            bowl00.T(copper00).Curve(knob00,knob00-Y(.069f),Y(-.083f),.007f,.009f,8,6);
        }
        bowl00.T(lip00).Ring(Y(-.094f),.017f,.005f,Q(90),16,6);
        for(int k00=0;k00<3;k00++){
            Vector3 spoke00=Rad(k00*Tau/3);
            Vector3 lug00=Y(-.236f)+spoke00*.085f;
            Links00(bowl00,Y(-.108f)+spoke00*.009f,Y(-.175f)+spoke00*.043f,lug00,7);
            bowl00.T(lip00).Ring(lug00,.012f,.0035f,Q(0,k00*120)*Q(0,0,90),12,5);
        }

        // A pierced copper cage around a hot core. The dark spaces between
        // the pointed arches are physical openings, readable in stereo.
        bowl00.M(P.copper,copper00).Loft(O,40,1,(v00,a00,j00)=>{
            float flute00=1+.06f*Cos(10*a00)*Bump(-.399f,-.362f,-.333f,v00.y);
            v00.x*=flute00;v00.z*=flute00;return v00;
        },(-.438f,.001f),(-.421f,.022f),(-.408f,.024f),(-.401f,.018f),
          (-.394f,.043f),(-.384f,.062f),(-.353f,.095f),(-.341f,.102f),
          (-.336f,.108f),(-.327f,.107f),(-.325f,.076f));
        bowl00.T(oxide00).Lathe(O,40,(-.251f,.071f),(-.249f,.103f),(-.241f,.103f),
            (-.232f,.081f),(-.218f,.066f),(-.209f,.037f),(-.204f,.023f),(-.189f,.021f),(-.183f,.001f));
        bowl00.T(lip00).Ring(Y(-.332f),.106f,.005f,I,32,5);
        bowl00.T(lip00).Ring(Y(-.246f),.102f,.0045f,I,32,5);
        bowl00.T(lip00).Ring(Y(-.396f),.038f,.004f,I,20,5);
        bowl00.M(P.lamp,0x972d0c).Lathe(O,24,(-.34f,.07f),(-.318f,.081f),(-.279f,.077f),(-.24f,.069f));
        for(int n00=0;n00<10;n00++){
            float a00=n00*Tau/10;
            Vector3 ray00=Rad(a00);
            Vector3 toe00=ray00*.098f-Y(.332f);
            Vector3 shoulder00=ray00*.101f-Y(.286f);
            bowl00.M(P.copper,soot00).Curve(toe00,ray00*.115f-Y(.31f),shoulder00,.012f,.008f,5,6);
            for(int s00=-1;s00<=1;s00+=2){
                Vector3 peak00=Rad(a00+s00*PI/10,.093f)-Y(.246f);
                bowl00.T(lip00).Curve(shoulder00,shoulder00+Y(.022f),peak00,.006f,.004f,5,5);
            }
            bowl00.T(copper00).Curve(ray00*.095f-Y(.238f),ray00*.068f-Y(.204f),
                ray00*.019f-Y(.202f),.006f,.003f,5,5);
            bowl00.T(lip00).Orb(toe00+ray00*.011f,.008f,6);
            Vector3 vent00=Rad(a00+PI/10);
            float flare00=.038f+.017f*Sin(2.4f*n00);
            bowl00.M(P.lamp,0xff922c).Curve(vent00*.078f-Y(.326f),vent00*.099f-Y(.306f),
                Rad(a00+.21f,.084f)+Y(flare00-.326f),.009f,.0006f,5,6);
        }
        bowl00.Finish(arms[0].tip,"Кадильщик · кадило",V(0,-.106f,-.024f),Q(5,0,-6),P.Actor);
    }
}
