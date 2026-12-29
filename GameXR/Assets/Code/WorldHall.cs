using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    readonly int hall=Chapter.Level;
    Material relief;
    void InitHall(){
        Shader.SetGlobalVector("_WorldTorch",hall==2?new Vector4(.048f,.328f,.94f,2):
            hall==3?new Vector4(1,.35f,.055f,3):new Vector4(1,.26f,.043f,1));
        relief=P.Make("WorldRelief");
        relief.SetFloat("_Realm",hall);
        var key=hall==2?"cut":hall==3?"hide":"rust";
        relief.SetTexture("_Stone",P.Tex(key+"D"));
        relief.SetTexture("_NormalMap",P.Tex(key+"N"));
        relief.SetTexture("_Grain",P.Tex("boneD"));
        InitMotion();
    }

    // One vertex stream per culling region. Finish codes are carried in alpha, so
    // adjacent bone, lacquer, luminous inclusions and metal use a single draw.
    const byte Rock=0, Ice=1, Alloy=2, Bone=3, Vein=4, Light=5, Resin=6, Sky=7, Membrane=8;
    sealed class Block
    {
        public readonly Carve c=new Carve();
        int cursor;
        byte finish;
        int group;
        public void Group(int slot){Seal();group=slot;}
        public Block(Material m){c.M(m);}
        void Seal(){
            var colors=c.colors;
            for(;cursor<colors.Count;cursor++){
                var v=colors[cursor];v.a=(byte)(finish+group*16);colors[cursor]=v;
            }
        }
        public Carve Paint(int color,byte code=Rock){
            if(code!=finish){Seal();finish=code;}
            return c.T(color);
        }
        public Transform PutOn(Transform root,string name,Vector3 at=default,int layer=-1,int gallery=0){
            Seal();
            if(gallery!=0)ShadeRecesses(c,gallery);
            return c.Finish(root,name,at,I,layer);
        }
    }

    void Obstacles(Block pillar,Block lamp){
        var a=pillar.PutOn(root,"Опоры",columns[0]);
        for(int i=1;i<columns.Length;i++)
            Copy(a,root,columns[i],Q(0,(i%3)*120));
        var b=lamp.PutOn(root,"Жаровни",XZ(sconces[0]));
        for(int i=1;i<sconces.Length;i++)Copy(b,root,XZ(sconces[i]),Q(0,i*45));
    }

    void Encrust(Block b){
        var c=b.c;
        // Keep the entire ornament on the breakable pew mesh and inside its hull.
        if(hall==2){
            b.Paint(0xd4f2ff,Ice);
            c.Box(V(0,.93f,.25f),V(2.22f,.054f,.13f),Q(7));
            for(int i=-7;i<=7;i++){
                float h=.09f+.23f*Sqr(Sin(i*27+.5f));
                var p=V(i*.143f,.938f,.186f);
                c.Rod(p,p-Y(h)-Z(.03f),h*.146f,.001f,5,false);
            }
        }else{
            b.Paint(0xad8069,Bone);
            for(int i=-5;i<=5;i++){
                var p=V(i*.19f,.94f,.217f);
                c.Curve(p,p+V(.066f,-.21f,-.19f),p-Y(.37f)-Z(.087f),.048f,.005f,5,5);
            }
            b.Paint(0x793933);
            c.Tube(23,6,t=>V(t*2.15f-1.08f,.81f+Sin(t*12)*.064f,.122f),t=>.034f);
        }
    }

    // Shared hard shell sits just behind the V1 collision planes. Outside the
    // playable end of the nave there is another 4 m of depth for the backdrop.
    void Shell(){
        var b=new Block(relief);
        var c=b.Paint(hall==2?0x406281:0x552d36);
        foreach(int s in Both){
            foreach(int k in Both){
                c.Box(V(14.36f*s,9,13.78f*k),V(.7f,19,17.69f));
                c.Box(V(15.09f*s,9,5.25f*k),V(3.58f,19,.65f));
                ReturnEdge(c,s,k);
            }
            c.Box(V(17.01f*s,9,0),V(.8f,19,10.5f));
            c.Box(V(10.82f*s,9,18.61f),V(6.72f,19,.82f));
            c.Box(V(8.06f*s,9,21.28f),V(.8f,19,7.4f));
        }
        c.Box(V(0,9,-22.64f),V(29.3f,19,.93f));
        c.Box(V(0,9,24.54f),V(16.4f,19,.83f));
        c.Box(V(0,18.5f,1),V(34.1f,.62f,47.8f));
        b.Paint(hall==2?0x425377:0x492e31);
        RearSill(c);
        b.PutOn(root,hall==2?"Подлёдная толща":"Стены маточника",gallery:hall);
    }

    // Small stretches of inlay are coplanar only at their endpoints. Keep them
    // above the flooded slab but below the soles, and out of the reflection.
    static void Stroke(Carve c,Vector3 a,Vector3 b,float w,float end=-1){
        var d=Vector3.Cross(U,b-a).normalized;
        if(end<0)end=w;
        c.Face(a-d*w,a+d*w,b+d*end,b-d*end);
    }

    void FloorRelief(){
        var b=new Block(relief);
        var c=b.c;
        if(hall==2){
            // A six-fold seal with smaller feathered crystals frozen into the borders.
            SnowSeal(b,Y(.002f),5.08f,0,false);
            foreach(int side in Both){
                for(int j=-4;j<=4;j++){
                    var p=V(5.52f*side,.003f,j*4);
                    SnowSeal(b,p,.53f,j*1.6f,true);
                    if(j==4)continue;
                    b.Paint(0x9ac4d5,Alloy);
                    foreach(int edge in Both){
                        var t=p+X(edge*.094f);
                        Stroke(c,t+Z(.56f),t+Z(3.44f),.016f);
                    }
                }
            }
            for(int i=0;i<38;i++){
                var p=Rad(i*2.39f,5.31f)+Y(.001f);
                for(int k=0;k<8;k++){
                    var n=Rad(2.39f*i+.61f*Sin(k*49+i*9));
                    var t=p+n*(.37f+.5f*Sqr(Cos(k*2+i)));
                    b.Paint(0x679cb5,Ice);
                    Stroke(c,p,t,.014f,.004f);
                    if((k+i)%3==0)Stroke(c,p,p+Q(0,52)*n*.46f,.008f,.0005f);
                    p=t;
                }
            }
        }else{
            for(int i=0;i<24;i++){
                float a=i*Tau/24;
                Vector3 p=Rad(a,.76f)+Y(.003f),q=Rad(a+.137f,3.8f)+Y(.003f);
                var bend=Rad(a+.37f,2.4f)+Y(.003f);
                b.Paint(i%2==0?0xc18960:0x805553,Bone);
                for(int j=0;j<14;j++){
                    float t=j/14f;
                    var r=Bez(p,bend,q,t);
                    Stroke(c,r,Bez(p,bend,q,t+1/14f),.092f*(1-t),.092f*(1-t-1/14f));
                    if(j%3==0)Stroke(c,r,r+Rad(a-.6f,.37f),.023f,.001f);
                }
                b.Paint(0xf2943d,Vein);
                var start=Rad(a,4.38f)+Y(.002f);
                Stroke(c,start,Rad(a+.07f,4.68f)+Y(.002f),.046f,.002f);
                Stroke(c,start,Rad(a-.07f,4.68f)+Y(.002f),.046f,.002f);
                b.Paint(0x774039,Rock);
                for(int j=0;j<15;j++){
                    float f=a+.05f*Sin(j*.8f+i*3);
                    Vector3 at=Rad(f,4.8f+j*.52f)+Y(.001f);
                    var next=Rad(a+.05f*Sin((j+1)*.8f+i*3),5.32f+j*.52f)+Y(.001f);
                    Stroke(c,at,next,.046f-j*.0028f,.043f-j*.0028f);
                    if(j%2==0)Stroke(c,at,at+Rad(f+1,.78f),.026f,.001f);
                }
            }
            foreach(float r in new[]{.62f,.72f,4.08f,4.21f,4.8f}){
                b.Paint(0xbe8560,Alloy);
                c.Patch(112,1,(u,v)=>Rad(u*Tau,r+v*.046f)+Y(.002f),r*Tau,.046f,true);
            }
        }
        Spillways(c,b);
        b.PutOn(root,hall==2?"Печать вечной зимы":"Кость и смола",O,P.Floor);
    }

    static void SnowSeal(Block b,Vector3 p,float r,float a,bool small){
        for(int j=0;j<6;j++){
            float f=a+j*PI/3;
            var n=Rad(f,r);
            var c=b.Paint(0xc5efff,Ice);
            Stroke(c,p+n*.067f,p+n,r*.012f,.002f);
            var baseRing=p+Y(.0006f);
            Stroke(c,baseRing+n*.79f,baseRing+Rad(f+PI/3,r*.79f),.007f*r);
            if(!small){
                b.Paint(0x638dad,Alloy);
                var inset=p-Y(.0006f);
                Stroke(c,inset+n*.55f,inset+Rad(f+PI*2/3,r*.55f),.004f*r);
                var q=baseRing+Rad(f+PI/6,r*.92f);
                Stroke(c,baseRing+Rad(f+PI/6,r*.21f),q,.006f*r,.003f);
            }
            foreach(int s in Both){
                for(int i=0;i<(small?2:5);i++){
                    var q=p+n*(.24f+i*(small?.32f:.128f))+Y(.0012f);
                    b.Paint(i%2==0?0x94dafe:0xbce7ff,i%2==0?Vein:Ice);
                    var d=Rad(f+s*PI/3,r*(.28f-.035f*i));
                    Stroke(c,q,q+d,.009f*r,.001f);
                    if(!small)Stroke(c,q+d*.58f,q+d*.58f+n*.094f,.004f*r,.001f);
                }
            }
        }
    }
}
