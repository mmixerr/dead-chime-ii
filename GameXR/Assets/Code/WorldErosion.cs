using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // Bake discoloration into existing vertices. Alpha is reserved for the
    // surface and motion indices. No extra passes or changes to shared textures.
    static void Stain(Carve c,int i,float r,float g,float b){
        var v=c.colors[i];
        v.r=(byte)Min(255,v.r*r);
        v.g=(byte)Min(255,v.g*g);
        v.b=(byte)Min(255,v.b*b);
        c.colors[i]=v;
    }

    static void ErodePier(Carve c){
        for(int i=0;i<c.pos.Count;i++){
            Vector3 p=c.pos[i];
            if(p.y>2.42f)continue;
            // Keep the seams joined. Displacement depends on position, never
            // on the index, so the two ends of a closed ring move together.
            float a=p.x*23.65f+p.z*8.01f;
            float b=p.x*6.37f-p.z*29.31f;
            float vein=.5f+.5f*Sin(a+.73f*Cos(b));
            float tide=.472f+.088f*Sin(a*.58f)+.041f*Cos(b);
            float wet=1-S(tide-.067f,tide+.071f,p.y);
            float salt=1-S(.013f,.147f,Abs(p.y-tide));
            float streak=Pow(vein,3)*S(2.28f,.42f,p.y);
            float chip=S(.72f,.98f,vein)*Sqr(Cos(b+p.y*27));
            float dent=(.005f*Sin(p.y*44f+a)-.029f*chip)*S(1.44f,.14f,p.y);
            c.pos[i]=p+XZ(p).normalized*dent+Y(.24f*dent*S(.05f,.24f,p.y));
            float shade=1-.29f*wet-.21f*streak-.17f*chip+.16f*salt;
            Stain(c,i,shade-.066f*wet,shade+.054f*wet,shade-.038f*salt);
        }
    }

    static void WeatherBone(Carve c,int start,int slices){
        // A darker root, mineral bands in the grooves and a polished tip.
        // Carve.Tube writes seven faces plus one closure vertex per row.
        for(int j=0;j<=slices;j++){
            float t=(float)j/slices;
            float ring=.5f+.5f*Cos(24*t);
            float shade=.56f+.47f*S(.02f,.56f,t)-.14f*(1-ring)+.065f*t;
            for(int col=0;col<=7;col++){
                int k=start+j*8+col;
                Stain(c,k,shade,shade*(.88f+.12f*t),shade*(.76f+.24f*t));
            }
        }
    }

    // Hairline fracture on a gallery sarcophagus. Split the bevel into
    // shadow and reflected ice. It sits between the stone and the rune.
    static void Fissure(Block b,float seed){
        void Split(Vector3 a,Vector3 d,float width){
            var n=Vector3.Cross(F,d-a).normalized*width;
            b.Paint(0x151d34).Face(a-n,a,d,d-n*.76f);
            b.Paint(0x608abe,Ice).Face(a,a+n*.45f,d+n*.21f,d);
        }
        float side=Sign(Cos(seed*5));
        var p=V(.811f*side,2.7f+.83f*Sin(seed*2.7f),-.382f);
        for(int i=0;i<9;i++){
            float r=Cos(seed*3.1f+i*7.33f);
            var q=p+V((-.124f+r*.126f)*side,-.192f+.136f*Sin(i*13.8f+seed));
            if(q.y<.046f||Abs(q.x)>.84f)break;
            Split(p,q,.021f-.0019f*i);
            if(i%3==1&&q.y>.24f&&Abs(q.x)<.65f){
                var tip=q+V(.15f*side,-.182f);
                Split(q,tip,.009f);
                if(tip.y>.18f)Split(tip,tip+V(-.029f*side,-.15f),.005f);
            }
            p=q;
        }
    }

    // Fractured cornice stone, split ice and shell fragments replace the same
    // 660 round pieces. Draws and placement are independent of actor RNG.
    void Remnant(Carve c,Block b,int i,Vector3 p,Vector3 size,Quaternion tilt){
        if(hall==3&&i%3!=0){
            c.At(p,tilt);
            float h=size.y*.62f;
            if(i%5==1){
                b.Paint(i%2==0?0xc7ab83:0xb69378,Bone);
                c.Curve(X(-.76f*size.x),V(-.22f*size.x,h*1.53f,size.z*.83f),
                    X(.81f*size.x)-Y(.025f),.37f*size.z,.003f,5,5);
            }else{
                // A hollow half-shell split across the ribs. The two broken
                // edges sit below the slab and the centre catches a wet glint.
                b.Paint(i%4==0?0x8c4c35:0x5d4141);
                c.Patch(6,3,(u,v)=>{
                    float width=.83f-.35f*Sqr(v*2-1);
                    float edge=1+.22f*Sin(u*14+i);
                    float ridge=h*(.73f+.22f*Cos(v*15));
                    return V((2*u-1)*width*size.x,Sin(u*PI)*ridge-Min(.017f,.16f*h),
                        (2*v-1)*size.z*edge);
                },size.x*1.7f,size.z*2);
            }
            c.At();
            return;
        }
        int count=hall==2?5:6;
        int stone=hall==2?(i%4==0?0x427692:0x78a9cc):hall==3?0x75463a:
            i%3==0?0x776b5d:i%3==1?0x989893:0xb2aaa0;
        int face=hall==2?(i%4==0?0x86bddc:0xc2e6ef):hall==3?0xcea979:
            i%4==0?0xd4c59f:0xb4afa6;
        if(b==null)c.M(i%2==0?P.stone:P.paving,stone);
        else b.Paint(stone,hall==2?Ice:Bone);
        float pitch=hall==2?.43f:.22f;
        Vector3 peak=p+tilt*V(size.x*pitch,size.y*(hall==2?.69f:.52f),-.15f*size.z);
        Vector3 Vert(int j,bool upper){
            int k=j%count;
            float a=Tau*k/count;
            float reach=(.79f+.188f*Sin(i+13.87f*k))*(upper?.866f:1);
            float y=upper?size.y*(.46f+.22f*Cos(k*9.31f+i)):-.076f;
            return p+tilt*V(size.x*reach*Sin(a),y,size.z*reach*Cos(a));
        }
        for(int j=0;j<count;j++){
            var a=Vert(j,true);var d=Vert(j+1,true);
            c.T(stone).Face(Vert(j,false),Vert(j+1,false),d,a);
            c.T((j+i)%4==0?stone:face).Face(a,d,peak);
        }
    }
}
