using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    void Crown34()
    {
        // Abdomen space. The elytra swing out from the two pleurae; neither
        // their hinges nor the revealing vault is a parent of the orrery.
        var sky=new Carve();
        // Keep the low satellites aft of the torn wing's lifting arc.
        Vector3 centre=V(0,3.55f,-1.87f);
        const int midnight=0x342c51,amethyst=0x8335fc,silver=0xb39bd6;
        const float major=2.57f,minor=.975f;
        Quaternion ecliptic=Q(-79);
        Vector3 towards=ecliptic*(-U);

        // A bent diamond-section blade with a bevel on the cutting side.
        // Also used for the splinters torn from the meteor crust.
        void Shard(Carve g,Vector3 start,Vector3 tip,Vector3 span,Vector3 ridge,
                   Vector3 bend,int enamel,int bevel)
        {
            Vector3 shoulder=VL(start,tip,.32f)+bend;
            Vector3 point=VL(start,tip,.78f)+bend*.63f;
            Vector3 Axis(int k)=>k==0?span:k==1?ridge:k==2?-span:-ridge;
            for(int j=0;j<4;j++){
                Vector3 a=Axis(j),b=Axis((j+1)%4);
                g.M(P.gun,enamel);
                g.Face(start+a*.58f,start+b*.58f,shoulder+b,shoulder+a);
                g.Face(start,start+b*.58f,start+a*.58f);
                if(j==0||j==3)g.M(P.trim,bevel);
                g.Face(shoulder+a,shoulder+b,point+b*.36f,point+a*.36f);
                g.Face(point+a*.36f,point+b*.36f,tip);
            }
        }

        // A continuous luminous core lies under individual broken plates.
        // Inset each triangle along its own face so the narrow fissures
        // carry real parallax. Use a fixed integer sequence, not gameplay RNG.
        void Meteor(Vector3 origin,float radius,int seed,int sides)
        {
            uint state=unchecked((uint)(seed+23)*0x9e3779b9u);
            float Noise(){
                state^=state<<13;state^=state>>17;state^=state<<5;
                return (state&65535u)*(1f/65536f);
            }
            Quaternion pose=Q(21+36*Noise(),360*Noise(),-34+68*Noise());
            Vector3 Rock(float y,float a){
                float r=Sqrt(Max(0,1-y*y))*(.87f+.22f*Noise());
                return origin+pose*V(r*Sin(a),y*1.14f+Sin(3*a)*.047f,r*.89f*Cos(a))*radius;
            }
            void Plate(Vector3 a,Vector3 b,Vector3 c){
                Vector3 mid=(a+b+c)/3f;
                Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                if(Vector3.Dot(normal,mid-origin)<0){
                    var swap=b;b=c;c=swap;normal=-normal;
                }
                float vein=Noise(),stone=Noise();
                sky.M(P.star,vein>.81f?0xd090ff:vein>.47f?0xa64fff:amethyst);
                sky.Face(a,b,c);
                float gap=.068f+.092f*vein;
                Vector3 height=normal*(radius*(.052f+.095f*stone));
                Vector3 p=VL(a,mid,gap),q=VL(b,mid,gap),r=VL(c,mid,gap);
                Vector3 u=VL(p,mid,.078f)+height,v=VL(q,mid,.078f)+height,w=VL(r,mid,.078f)+height;
                sky.M(P.coal,vein>.61f?0x893ae2:0x5523a4);
                sky.Face(p,q,v,u);sky.Face(q,r,w,v);sky.Face(r,p,u,w);
                if(stone<.32f)sky.M(P.gun,stone<.12f?0x34205a:0x704797);
                else sky.M(P.coal,stone<.63f?0x512484:stone<.88f?0x682ba9:0x8c45cf);
                Vector3 peak=mid+height*(1.12f+.45f*vein);
                sky.Face(u,v,peak);sky.Face(v,w,peak);sky.Face(w,u,peak);
            }

            var band=new Vector3[sides*4];
            for(int row=0;row<4;row++){
                for(int j=0;j<sides;j++){
                    float a=Tau*(j+.45f*(row&1)+.16f*(Noise()-.5f))/sides;
                    band[row*sides+j]=Rock(-.777f+.518f*row+.112f*(Noise()-.5f),a);
                }
            }
            Vector3 bottom=origin+pose*V(.065f,-1.107f,-.074f)*radius;
            Vector3 top=origin+pose*V(-.093f,1.235f,.082f)*radius;
            for(int j=0;j<sides;j++){
                int next=(j+1)%sides;
                Plate(bottom,band[j],band[next]);
                for(int row=0;row<3;row++){
                    int k=row*sides;
                    Vector3 a=band[k+j],b=band[k+next],c=band[k+sides+next],d=band[k+sides+j];
                    if((row&1)==0){Plate(a,b,d);Plate(b,c,d);}
                    else{Plate(a,b,c);Plate(a,c,d);}
                }
                Plate(top,band[sides*3+next],band[sides*3+j]);
            }
            for(int j=0;j<7;j++){
                float a=Tau*(j+.28f*Noise())/7;
                Vector3 radial=pose*Rad(a),tangent=pose*Rad(a+PI*.5f);
                Vector3 pivot=origin+(radial*(1.17f+.29f*Noise())+pose*Y(Noise()-.5f))*radius;
                float length=radius*(.17f+.36f*Noise());
                Shard(sky,pivot-tangent*length*.4f,pivot+tangent*length,radial*length*.28f,
                      pose*Y(length*.23f),radial*length*.1f,0x483163,0x956acd);
                if((j&1)==0)sky.M(P.star,0xbe83ff).Orb(pivot+radial*length*.28f,radius*.051f,6);
            }
        }

        // A black saw-toothed eclipse, with a bright line on its near edge
        // and a bevel on the inner lip. Parameter zero is the highest point.
        sky.M(P.gun,midnight).Ring(centre,major,.087f,ecliptic,152,12,minor/major);
        sky.M(P.trim,silver).Ring(centre+towards*.042f,major-.066f,.023f,
                                  ecliptic,152,6,(minor-.066f)/(major-.066f));
        sky.M(P.star,0x6922dc).Ring(centre+towards*.084f,major,.012f,ecliptic,152,6,minor/major);
        Vector3 Rim(float a)=>centre+ecliptic*V(major*Sin(a),0,minor*Cos(a));
        Vector3 Out(float a)=>ecliptic*V(Sin(a)/major,0,Cos(a)/minor).normalized;
        Vector3 Edge(float a)=>ecliptic*V(major*Cos(a),0,-minor*Sin(a));
        for(int i=0;i<48;i++){
            float a=Tau*(i+.48f)/48;
            Vector3 radial=Out(a),edge=Edge(a),side=edge.normalized;
            float upper=S(-.75f,.63f,Cos(a));
            float height=(i%4==0?.424f:i%2==0?.273f:.177f)*(.57f+.53f*upper);
            float width=edge.magnitude*.056f;
            Vector3 rootPoint=Rim(a)+radial*.036f;
            Vector3 peak=rootPoint+radial*height+side*(height*.49f);
            Shard(sky,rootPoint,peak,side*width,towards*.063f,-side*.024f,
                  midnight,i%4==0?0xaf8dcf:0x715789);
            if(i%2==0){
                Vector3 socket=Rim(a)+towards*.079f;
                sky.M(P.trim,0x847098).Rod(socket-towards*.021f,socket+towards*.027f,.051f,.042f,8);
                sky.M(P.star,0x9940ff).Ball(socket+towards*.03f,V(.028f,.018f,.028f),8,ecliptic);
            }
        }

        // Nine meteorites graduate towards the zenith. Their orbit is open
        // underneath so the luminous target stays exposed between the plates.
        for(int j=-4;j<=4;j++){
            int k=Abs(j);
            float a=j*.382f;
            float r=k==0?.355f:k==1?.205f:k==2?.222f:k==3?.155f:.129f;
            Vector3 outward=Out(a),edge=Edge(a).normalized;
            Vector3 meteor=Rim(a)+towards*(.112f+r*.17f)+outward*(.078f+r*.47f);
            Meteor(meteor,r,j+5,k<=2?10:8);
            for(int side=-1;side<=1;side+=2){
                Vector3 rootPoint=Rim(a)+edge*(side*r*.35f)-towards*.018f;
                Vector3 claw=meteor+edge*(side*r*.86f)+outward*(r*.54f);
                Shard(sky,rootPoint,claw,edge*(.25f*r),towards*(.23f*r),
                    edge*(side*r*.38f),0x241d37,0x997bbd);
            }
        }

        // Two oblique orbital tracks cross in projection, at distinct depths.
        // Each bears clock-like markers, a pair of satellites and a forked tip.
        foreach(int s in Both){
            Quaternion track=Q(0,12*s,29*s)*Q(-58);
            Vector3 near=track*(-U);
            Vector3 centre2=centre+Z(s*.158f);
            float a=s<0?2.36f:2.27f,b=s<0?.686f:.749f;
            sky.M(P.gun,0x5e497f).Ring(centre2,a,.038f,track,124,9,b/a);
            sky.M(P.star,s<0?0x9942ff:0x6040ef).Ring(centre2+near*.036f,a,.011f,track,124,6,b/a);
            for(int j=0;j<24;j++){
                float angle=Tau*j/24;
                Vector3 at=centre2+track*V(a*Sin(angle),0,b*Cos(angle));
                Vector3 outward=track*V(Sin(angle)/a,0,Cos(angle)/b).normalized;
                Vector3 tangent=track*V(a*Cos(angle),0,-b*Sin(angle)).normalized;
                float size=j%3==0?.056f:.031f;
                sky.M(P.trim,0xaf99c6).Rod(at-tangent*size,at+tangent*size,.047f,.047f,8);
                sky.M(P.star,0x914bff).Orb(at+near*.044f,size*.61f,6);
                if(j==6||j==18){
                    Meteor(at+near*.087f,j==6?.157f:.133f,20+j+s,8);
                    for(int k=-1;k<=1;k+=2){
                        Vector3 dir=outward+tangent*(k*.22f);
                        Shard(sky,at+tangent*(k*.082f),at+dir*.36f,tangent*.051f,
                            near*.035f,tangent*(k*.046f),midnight,silver);
                    }
                }else if(j%3==0){
                    Shard(sky,at,at+outward*.137f,tangent*.034f,near*.032f,
                        tangent*(s*.018f),midnight,0xc7a3da);
                }
            }
        }
        sky.Finish(n[82],"Пожиратель звёзд • Чёрная эклиптика",O,I,P.Actor);

        // The extra ocelli sit on the sloping brow above the original
        // compound eyes. Their sockets and lenses follow the head, not the jaw.
        var brow=new Carve();
        foreach(int s in Both){
            for(int j=0;j<3;j++){
                Vector3 basePoint=j==0?V(s*.128f,.531f,.792f):
                                  j==1?V(s*.356f,.551f,.757f):V(s*.533f,.614f,.763f);
                Quaternion eye=Quaternion.LookRotation(V(s*(.19f+j*.094f),j==1?.92f:.72f,.91f),U)*Q(0,0,s*13);
                Vector3 forward=eye*F,up=eye*U,side=eye*X(s);
                float r=j==0?.081f:j==1?.088f:.071f;
                Vector3 pivot=basePoint+forward*.012f;
                brow.M(P.gun,0x382548).Ball(pivot,V(r*1.22f,r*.88f,r*.59f),18,eye,.79f);
                brow.M(P.trim,0xc5a9e3).Ring(pivot+forward*(r*.39f),r,.009f,eye*Q(-90),24,7,.64f);
                Vector3 lens=pivot+forward*(r*.44f);
                brow.M(P.eye,j==1?0xa94bff:0x782de4).Ball(lens,V(r*.94f,r*.594f,r*.468f),16,eye);
                brow.M(P.gun,0x160d24).Ball(lens+forward*(r*.407f),V(r*.157f,r*.496f,r*.113f),12,eye);
                brow.M(P.eye,0xf2daff).Orb(lens+(forward*.448f+up*.22f-side*.29f)*r,r*.104f,8);
                Shard(brow,pivot+up*(r*.53f),pivot+side*(r*1.46f)+up*(r*.89f),
                      up*(r*.244f),forward*(r*.284f),up*(r*.23f),midnight,silver);
            }
        }
        brow.Finish(face,"Пожиратель звёзд • Шесть глаз затмения",O,I,P.Actor);
    }
}
