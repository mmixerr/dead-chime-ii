using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown33()
    {
        // The two elytra and the two gorgets in spine.dcm have identical
        // local vertices. Their parent transforms already mirror the X axis.
        Vector3 Sweep33(Vector3 a33,Vector3 b33,Vector3 c33,Vector3 d33,float t33){
            return VL(Bez(a33,b33,c33,t33),Bez(b33,c33,d33,t33),t33);
        }

        // Off-centre hexagonal prisms with a mineral seam and a chipped point.
        void Crystal33(Carve mesh33,Vector3 foot33,Vector3 growth33,float radius33,float phase33){
            var axis33=growth33.normalized;
            var side33=Vector3.Cross(axis33,F).normalized;
            var front33=Vector3.Cross(side33,axis33);
            var point33=foot33+growth33+radius33*(.21f*side33+.14f*front33);
            Vector3 Corner33(int i33,int row33){
                float a33=phase33+Tau*i33/6;
                var radial33=side33*Sin(a33)+front33*Cos(a33);
                float h33=row33==0?0:row33==1?.24f:.73f+.07f*Sin(2*a33+.5f);
                return foot33+growth33*h33+radial33*(radius33*(row33==0?.72f:row33==1?1:.86f));
            }
            mesh33.M(P.silver);
            for(int j33=0;j33<6;j33++){
                var a33=Corner33(j33,0);var b33=Corner33(j33+1,0);
                var c33=Corner33(j33,1);var d33=Corner33(j33+1,1);
                var e33=Corner33(j33,2);var f33=Corner33(j33+1,2);
                mesh33.T(0x235969).Face(foot33,b33,a33);
                mesh33.T(0x358c98).Face(a33,b33,d33,c33);
                mesh33.T(j33%2==0?0x96eddf:0x5ca8be).Face(c33,d33,f33,e33);
                mesh33.T(j33%3==0?0xa4cee0:0xe6fff6).Face(e33,f33,point33);
            }
        }
        void Reef33(Carve mesh33,Vector3 at33,float size33,int seed33){
            for(int j33=0;j33<5;j33++){
                float a33=j33*2.39996f+seed33;
                var radial33=Rad(a33);
                float length33=size33*(j33==0?1:.50f+.24f*Cos(a33)*Cos(a33));
                var start33=at33+radial33*(j33==0?0:.26f*size33);
                var ray33=(U+radial33*(j33==0?.17f:.79f)-Rt*.19f).normalized;
                Crystal33(mesh33,start33,ray33*length33,.207f*length33,a33);
            }
        }

        // Each separate fin has two convex vanes. The slit between them
        // widens at mid-span and closes again at the recurved point.
        void Fin33(Carve mesh33,Vector3 socket33,Vector3 end33,float breadth33,int index33){
            var elbow33=VL(socket33,end33,.45f)+V(.22f*(end33.x+1.4f),.27f,-.21f);
            float span33=Vector3.Distance(socket33,end33);
            Vector3 Axis33(float t33)=>VL(elbow33-socket33,end33-elbow33,t33).normalized;
            Vector3 Rail33(float t33)=>Vector3.Cross(Axis33(t33),V(-.22f,0,1)).normalized;
            float Width33(float t33)=>.001f+.046f*(1-t33)+
                breadth33*Pow(Max(0,Sin(PI*t33)),.72f)*(1-.18f*t33);
            Vector3 Rim33(float t33,float sign33)=>Bez(socket33,elbow33,end33,t33)+
                Rail33(t33)*(sign33*Width33(t33));

            mesh33.M(P.tooth,0x19555e).Ball(socket33,V(.136f,.104f,.147f),12);
            foreach(int s33 in Both){
                mesh33.Grid(12,26,(i33,j33)=>{
                    float t33=j33/26f,a33=Tau*i33/12;
                    var rail33=Rail33(t33);
                    var normal33=Vector3.Cross(rail33,Axis33(t33));
                    float w33=Width33(t33);
                    float gap33=.38f*S(.09f,.39f,t33)*S(.94f,.65f,t33);
                    float lateral33=.5f*w33*(s33*(1+gap33)+(1-gap33)*Sin(a33));
                    float relief33=w33*(.24f+.055f*Cos(4*a33))+.022f*(1-t33);
                    int color33=j33<4?0x184653:j33>=24?0xceeadd:
                        j33==9||j33==18?0x49d1bb:i33%6==0?0x67cbbf:
                        i33%3==0?0x144458:index33%2==0?0x267d85:0x247181;
                    mesh33.T(color33);
                    return Bez(socket33,elbow33,end33,t33)+rail33*lateral33+
                        normal33*(Cos(a33)*relief33);
                },breadth33*2.9f,span33,true);
            }
            mesh33.T(0x86cbbd).Tube(21,8,t33=>Rim33(t33,-1),
                t33=>.002f+.035f*Pow(1-t33,.8f),F,.84f,.063f);
            mesh33.M(P.coal,0x28d9c2).Tube(18,6,t33=>Rim33(.07f+.86f*t33,1),
                t33=>.006f+.011f*Sin(PI*t33),F,.88f);
            Reef33(mesh33,socket33+Y(.05f),.166f+.028f*(index33%3),index33);
        }

        // Three crescent thorns over each shoulder. The fluted edge and
        // turquoise vein turn with the local tangent all the way to the tip.
        void Horn33(Carve mesh33,Vector3 start33,Vector3 a33,Vector3 b33,Vector3 tip33,
                    float girth33,int index33){
            Vector3 Path33(float t33)=>Sweep33(start33,a33,b33,tip33,t33);
            Vector3 Tangent33(float t33)=>Bez(a33-start33,b33-a33,tip33-b33,t33).normalized;
            Vector3 Edge33(float t33)=>Vector3.Cross(Tangent33(t33),F).normalized;
            Vector3 Face33(float t33)=>Vector3.Cross(Edge33(t33),Tangent33(t33));
            float Radius33(float t33)=>.001f+girth33*Pow(1-t33,.74f)*(1+.051f*Sin(41*t33));
            mesh33.M(P.tooth,0x194350).Ball(start33,V(.236f,.162f,.193f),14);
            mesh33.Grid(16,28,(i33,j33)=>{
                float t33=j33/28f,aAngle33=Tau*i33/16;
                float r33=Radius33(t33)*(1+.08f*Cos(4*aAngle33));
                mesh33.T(j33>=25?0xe2f8e9:j33<5?0x225264:
                    i33==4||i33==12?0xbee9d6:i33%4==0?0x54aeb3:
                    j33%6==0?0x357f86:0x77c8bc);
                return Path33(t33)+r33*(Edge33(t33)*Sin(aAngle33)+Face33(t33)*(.67f*Cos(aAngle33)));
            },Tau*girth33,2,true);
            Vector3 Vein33(float t33)=>Path33(t33)+Face33(t33)*(.71f*Radius33(t33));
            mesh33.M(P.coal,0x36dcc4).Tube(21,7,t33=>Vein33(.035f+.89f*t33),
                t33=>.021f*(1-t33)+.003f,U);
            // A shorter barb branches off the outside of each long hook.
            var spur33=Path33(.24f)-Edge33(.24f)*(.64f*girth33);
            mesh33.M(P.tooth,0x9ed6c8).Curve(spur33,spur33+V(-.19f,-.23f,.04f),
                spur33+V(-.41f,-.12f,.09f),.072f,.001f,13,8);
            Reef33(mesh33,start33+V(.035f,.09f,.065f),.315f,index33+3);
            Reef33(mesh33,Path33(.192f)+Edge33(.192f)*(.74f*girth33),.176f,index33);
        }

        // The three feelers curve forward outside the mandibles. Luminous
        // sensory bulbs continue along the shorter branch of each filament.
        void Feelers33(Carve mesh33,int index33,Vector3 start33,Vector3 tip33){
            float phase33=index33*1.6f;
            var first33=start33+V(-.22f,.13f,.61f);
            var second33=tip33+V(.57f,-.29f,.19f);
            Vector3 Whip33(float t33){
                float wave33=Sin(PI*t33);
                return Sweep33(start33,first33,second33,tip33,t33)+
                    V(0,.153f*Sin(7*t33+phase33),.085f*Cos(7*t33+phase33))*wave33;
            }
            mesh33.M(P.tooth,0x2a8589).Ball(start33,V(.116f,.098f,.13f),12);
            mesh33.T(index33==0?0x44b7a5:0x398697).Tube(34,8,Whip33,
                t33=>.009f+.044f*Sqr(1-t33)+.0025f*Cos(45*t33),U,.91f,.06f);
            var fork33=Whip33(.64f);
            var forkEnd33=fork33+V(-.29f,.096f+.05f*index33,.17f);
            mesh33.T(0x7dc7bd).Curve(fork33,fork33+V(-.19f,.01f,.22f),forkEnd33,
                .018f,.003f,12,6);
            mesh33.M(P.coal,0x4fe0be).Orb(forkEnd33,.023f,8);
            for(int j33=0;j33<5;j33++){
                float t33=.31f+.13f*j33;
                mesh33.T(j33%2==0?0x20baa9:0x589fbd).Orb(Whip33(t33),.017f+.044f*Sqr(1-t33),8);
            }
            var tilt33=Quaternion.FromToRotation(U,(tip33-Whip33(.97f)).normalized);
            mesh33.T(0x80f6d6).Ball(tip33,V(.027f,.067f,.027f),12,tilt33);
        }

        // Launch points sampled from the actual upper cuticle. Keep the
        // midline between vaults 88 and 102 and the entire mask unobstructed.
        for(int i33=0;i33<2;i33++){
            var dorsal33=new Carve();
            Fin33(dorsal33,V(-.77f,-.10f,-.60f),V(-1.98f,.30f,-1.47f),.117f,0);
            Fin33(dorsal33,V(-.80f,-.14f,-.92f),V(-2.39f,.83f,-1.91f),.168f,1);
            Fin33(dorsal33,V(-.89f,-.22f,-1.24f),V(-2.26f,1.21f,-2.48f),.188f,2);
            Fin33(dorsal33,V(-.86f,-.30f,-1.51f),V(-1.90f,1.60f,-3.02f),.196f,3);
            Fin33(dorsal33,V(-.80f,-.42f,-1.78f),V(-1.32f,1.74f,-3.48f),.181f,4);
            Fin33(dorsal33,V(-.66f,-.53f,-2.05f),V(-.88f,1.41f,-3.63f),.140f,5);
            Fin33(dorsal33,V(-.54f,-.63f,-2.22f),V(-.66f,.86f,-3.75f),.123f,6);
            dorsal33.Finish(n[84+14*i33],"Ловец прилива • Двойной парус");

            var guard33=n[48+18*i33];
            var hooks33=new Carve();
            Horn33(hooks33,V(-1.05f,2.275f,1.10f),V(-1.88f,2.32f,1.46f),
                V(-2.32f,3.12f,1.23f),V(-1.61f,3.47f,1.10f),.158f,0);
            Horn33(hooks33,V(-1.29f,2.42f,.63f),V(-2.02f,2.55f,.63f),
                V(-2.78f,3.25f,.38f),V(-2.21f,3.95f,.16f),.182f,1);
            Horn33(hooks33,V(-1.43f,2.44f,-.13f),V(-2.40f,2.51f,-.18f),
                V(-2.88f,2.82f,-.57f),V(-2.93f,3.42f,-1.02f),.165f,2);
            hooks33.Finish(guard33,"Ловец прилива • Лунные серпы");

            var threads33=new Carve();
            Feelers33(threads33,0,V(-.96f,2.225f,1.25f),V(-2.72f,2.56f,1.86f));
            Feelers33(threads33,1,V(-1.05f,2.115f,1.18f),V(-2.34f,2.21f,2.04f));
            Feelers33(threads33,2,V(-1.19f,2.35f,.88f),V(-1.92f,1.99f,1.79f));
            threads33.Finish(guard33,"Ловец прилива • Жемчужные усы");
        }
    }
}
