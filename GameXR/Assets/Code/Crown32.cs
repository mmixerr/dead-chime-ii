using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown32()
    {
        const int pitchBlack=0x29170f, bronze=0x85411a, resin=0xe78c22;
        const int honey=0xffbd47, straw=0xffe6a1, ember=0xff9b22;

        // Two open fans on the prothorax. The gap between their roots leaves
        // the raised vault visible when the head bows forward.
        var comb=new Carve();
        const float cell=.225f;
        float halfStep=cell*Sqrt(3f)*.5f;
        int[] col={0,2,1,3,5,2,4,3}, row={0,0,1,1,1,2,2,3};
        int[] dc={0,1,1,0,-1,-1}, dr={2,1,-1,-2,-1,1};
        var joints32=new System.Collections.Generic.HashSet<Vector2Int>();

        foreach(int sign in Both){
            // Project the tips forward of the leading cocoon's sweep when
            // the thorax bows and both wing covers roll toward the head.
            var origin=V(sign*.83f,1.30f,1.23f);
            var tilt=Q(1,sign*15);
            Vector3 Lattice(int i,int j)=>V(sign*halfStep*i,.5f*cell*j,0);
            Vector3 Mount(int i,int j)=>origin+tilt*Lattice(i,j);

            // Raised keels emerge from two distinct plates on the collar.
            var inner=V(sign*.52f,.825f,.59f);
            var outer=V(sign*.83f,.59f,.48f);
            comb.At().M(P.iron,pitchBlack).Ball(inner,V(.141f,.092f,.19f),12,Q(-9,0,-sign*26));
            comb.Ball(outer,V(.154f,.111f,.23f),12,Q(-8,0,-sign*40));
            comb.M(P.trim,bronze).Curve(inner,V(sign*.58f,1.063f,.93f),Mount(0,-2),.114f,.049f,12,10);
            comb.Curve(outer,V(sign*1.36f,.81f,.66f),Mount(2,-2),.128f,.063f,16,10);
            comb.T(resin).Curve(outer,V(sign*1.59f,.74f,.56f),Mount(6,2),.074f,.041f,21,9);
            comb.T(honey).Curve(inner+Z(.078f),V(sign*.67f,1.12f,1.04f),Mount(-1,-1),.039f,.019f,14,7);

            comb.At(origin,tilt);
            joints32.Clear();
            for(int i=0;i<col.Length;i++){
                int x=col[i],y=3*row[i];
                var center=Lattice(x,y);
                float lip=.088f+.021f*Sin(3.2f*x+1.79f*y);
                // Closed cross section around an empty hexagon. The back lip
                // and dark throat remain visible at grazing angles in stereo.
                Vector3 Edge(int corner,float r,float z){
                    float a=corner*PI/3;
                    return center+V(r*Sin(a),r*Cos(a),z);
                }
                void Band(float r0,float z0,float r1,float z1,int color){
                    comb.T(color);
                    for(int k=0;k<6;k++)
                        comb.Face(Edge(k,r0,z0),Edge(k+1,r0,z0),Edge(k+1,r1,z1),Edge(k,r1,z1));
                }
                comb.M(P.trim);
                Band(.219f,-.076f,.203f,-.11f,bronze);
                Band(.203f,-.11f,.167f,-.11f,resin);
                Band(.167f,-.11f,.150f,-.083f,honey);
                Band(.150f,-.083f,.147f,.017f,pitchBlack);
                Band(.147f,.017f,.158f,lip-.021f,bronze);
                Band(.158f,lip-.021f,.177f,lip,straw);
                Band(.177f,lip,.204f,lip-.005f,honey);
                Band(.204f,lip-.005f,.219f,lip-.032f,resin);
                Band(.219f,lip-.032f,.219f,-.076f,bronze);

                // One pin per shared corner, including the back of the comb.
                for(int k=0;k<6;k++){
                    var joint=new Vector2Int(x+dc[k],y+dr[k]);
                    if(!joints32.Add(joint))continue;
                    var at=Lattice(joint.x,joint.y);
                    comb.M(P.trim,honey).Ball(at,V(.034f,.034f,.133f),8,I,.78f);
                    if((joint.y+joint.x*2)%3==0)
                        comb.M(P.coal,ember).Orb(at+Z(.125f),.021f,6);
                }
                if(i==0 || i==4 || i==6){
                    var drop=center+V(0,.122f,.045f);
                    comb.M(P.coal,ember).Lathe(drop,12,(-.153f,.001f),(-.14f,.029f),
                        (-.103f,.042f),(-.063f,.025f),(-.021f,.011f),(.019f,.018f),(.04f,.035f));
                    comb.M(P.trim,straw).Ring(drop+Y(.016f),.026f,.009f,I,14,5);
                }
            }

            // Needle points continue the lattice into a stepped royal crest.
            void Thorn(int x,int y,float spread,float height){
                var root32=Lattice(x,y);
                var bend=root32+V(sign*spread*.22f,height*.73f,-.065f);
                var end=root32+V(sign*spread,height,-.17f);
                comb.M(P.trim,honey).Tube(15,10,t=>Bez(root32,bend,end,t),
                    t=>.063f*(1-t)*(.93f+.13f*Sin(t*12))+.0015f,F,.57f,.10f);
                comb.T(bronze).Ball(root32,V(.076f,.09f,.074f),10);
                comb.M(P.coal,ember).Ball(root32+Z(.075f),V(.034f,.055f,.018f),8);
            }
            Thorn(1,7,.046f,.285f);
            Thorn(3,11,.204f,.438f);
            Thorn(6,4,.359f,.227f);
        }
        comb.Finish(n[2],"Янтарная матка • сотовый венец",layer:P.Actor);

        // Both elytra use the same local sculpt. The rig reflects the right
        // parent already. Each clutch rides its own animated hinge.
        void Pod(Carve nest,Vector3 socket,Quaternion pose,float scale,float phase32){
            nest.At(socket,pose,scale);
            nest.M(P.iron,pitchBlack).Lathe(O,20,(-.058f,.06f),(-.01f,.174f),
                (.036f,.215f),(.088f,.211f),(.142f,.249f),(.195f,.225f),(.215f,.174f),(.18f,.04f));
            nest.M(P.trim,resin).Ring(Y(.143f),.242f,.023f,I,24,7);

            // Tapered amber with a marbled luminous yolk. Vertex colour keeps
            // the shell opaque to its far side without transparent sorting.
            Vector3 Egg(float angle,float lat,float lift){
                float k=Sin(lat);
                float r=.309f*Cos(lat)*(1-.158f*k)*(1+.024f*Cos(6*angle+lat*1.61f))+lift;
                return V(r*Sin(angle),.734f+.601f*k,.92f*r*Cos(angle));
            }
            nest.M(P.coal);
            nest.Patch(28,20,(u,v)=>{
                float angle=Tau*u,lat=(v-.5f)*(PI-.002f);
                float core=Cos(lat)*(.55f+.34f*Cos(2*angle+lat*2.9f+phase32));
                float veins=Sin(16*lat+phase32+2.35f*Sin(3*angle+lat));
                float gold=Clamp01(.11f+core+.096f*veins+.12f*Sin(lat));
                int red=RoundToInt(167+88*Min(1,gold*1.75f));
                int green=RoundToInt(51+151*gold);
                int blue=RoundToInt(8+62*gold*gold);
                nest.T((red<<16)|(green<<8)|blue);
                return Egg(angle,lat,0);
            },1.94f*scale,1.66f*scale,true);

            // Three winding seams immediately above the egg and four much
            // larger load-bearing ribs, with daylight between cage and resin.
            for(int k=0;k<3;k++){
                float clock32=Tau*k/3+phase32;
                nest.M(P.trim,bronze).Tube(21,6,t=>Egg(clock32+.84f*t,-1.11f+2.57f*t,.006f),
                    t=>.008f+.007f*Cos(PI*t)*Cos(PI*t),U);
            }
            for(int k=0;k<4;k++){
                float a=k*PI*.5f;
                Vector3 Arch(float t){
                    float theta=PI*t;
                    return V(.445f*Sin(a)*Sin(theta),.74f-.675f*Cos(theta),.352f*Cos(a)*Sin(theta));
                }
                nest.M(P.trim,k%2==0?resin:bronze).Tube(24,10,Arch,
                    t=>.023f+.031f*Pow(Abs(Cos(PI*t)),4),Rad(a),.83f,.08f);
                nest.T(honey).Ball(Arch(.63f),V(.044f,.054f,.044f),8);
            }
            nest.M(P.trim,honey).Lathe(Y(1.397f),14,(-.074f,.041f),(-.028f,.08f),
                (.007f,.085f),(.047f,.051f),(.094f,.027f),(.113f,.002f));
            nest.M(P.coal,straw).Orb(Y(1.476f),.032f,8);
        }
        for(int i=0;i<2;i++){
            var nest=new Carve();
            Pod(nest,V(-.94f,-.108f,-.63f),Q(-18,-12,65),.94f,.2f);
            Pod(nest,V(-.85f,-.211f,-1.34f),Q(-13,-12,56),1.08f,2.4f);
            Pod(nest,V(-.66f,-.47f,-2.05f),Q(-12,-19,44),.81f,4.2f);
            nest.Finish(n[84+14*i],i==0?"Янтарная матка • левый выводок":"Янтарная матка • правый выводок",layer:P.Actor);
        }

        // A single asymmetric, recurved sting grows out of the caudal plate.
        // Its striped segments rise behind the wings, away from the face.
        var sting=new Carve();
        Vector3 Tail(float t){
            var a=V(0,.018f,-2.215f);
            var b=V(.016f,.56f,-4.24f);
            var c=V(.85f,2.945f,-4.02f);
            var d=V(.98f,2.87f,-2.90f);
            return VL(Bez(a,b,c,t),Bez(b,c,d,t),t);
        }
        float Gauge(float t)=>.144f+.143f*Sin(PI*(.086f+.86f*t))-.051f*t;
        Vector3 ScalePoint(float t,float angle,float radius){
            var along=(Tail(t+.001f)-Tail(t-.001f)).normalized;
            var across=Vector3.Cross(along,Rt).normalized;
            var side32=Vector3.Cross(across,along);
            return Tail(t)+radius*(Sin(angle)*across+Cos(angle)*side32);
        }
        sting.M(P.iron,pitchBlack).Tube(58,18,Tail,Gauge,Rt);
        for(int j=0;j<8;j++){
            float a=.013f+j*.121f,b=a+.108f;
            void Strip(float u0,float u1,float r0,float r1,int tint){
                sting.T(tint).Patch(24,3,(u,v)=>{
                    float phase32=u*Tau;
                    float h32=Lerp(u0,u1,v);
                    float t=Lerp(a,b,h32)+.009f*Cos(3*phase32);
                    float scute=1+.037f*Cos(6*phase32);
                    return ScalePoint(t,phase32,Gauge(t)*scute*Lerp(r0,r1,v));
                },1.25f,.095f,true);
            }
            sting.M(P.trim);
            Strip(0,.15f,.93f,1.10f,bronze);
            Strip(.15f,.38f,1.10f,1.17f,j%2==0?resin:honey);
            Strip(.38f,.54f,1.17f,1.18f,honey);
            Strip(.54f,.62f,1.18f,1.16f,straw);
            Strip(.62f,.96f,1.16f,1.08f,pitchBlack);
            Strip(.96f,1,1.08f,.94f,bronze);
            foreach(int s in Both){
                var pore=ScalePoint(a+.081f,s<0?PI:0,Gauge(a+.081f)*1.16f);
                sting.M(P.coal,ember).Orb(pore,.038f,8);
            }
        }
        var joint32=Tail(1);
        var tip32=V(1.04f,2.11f,-1.75f);
        var h=V(1.06f,2.83f,-2.195f);
        sting.M(P.trim,bronze).Ball(joint32,V(.183f,.173f,.18f),14);
        sting.T(honey).Tube(28,16,t=>Bez(joint32,h,tip32,t),t=>.142f*Pow(1-t,1.18f)+.001f,Rt,.73f,.16f);
        foreach(int s in Both){
            var barb=Bez(joint32,h,tip32,.45f)+X(s*.053f);
            sting.T(resin).Curve(barb,barb+V(s*.165f,.049f,-.068f),
                barb+V(s*.194f,.13f,-.27f),.053f,.001f,15,8);
        }
        sting.Finish(n[82],"Янтарная матка • полосатое жало",layer:P.Actor);
    }
}
