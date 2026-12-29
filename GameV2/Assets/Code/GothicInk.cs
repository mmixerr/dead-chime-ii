using UnityEngine;
using static UnityEngine.Mathf;
using static R;

// All emblems and lettering use the same dynamic mesh and the same atlas.
public sealed partial class Gild
{
    public const int Iron=0x26282a, Brass=0x956339, Edge=0xffe6b1, Ruby=0xcf2b29, Ember=0xff9139;
    public void Halo(float x,float y,float rx,float ry,int hex,float a){
        if(a*fade<.003f)return;
        RectCoords(x-rx,y-ry,rx*2,ry*2);
        var c=ColorOf(hex,a);
        colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
        uv.Add(new Vector2(-6,-1));uv.Add(new Vector2(-4,-1));uv.Add(new Vector2(-4,1));uv.Add(new Vector2(-6,1));
    }
    public void Metal(float x,float y,float w,float h,int hex=Iron,float a=1){
        RectCoords(x,y,w,h);
        var c=ColorOf(hex,a);
        colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
        uv.Add(new Vector2(-3,0));uv.Add(new Vector2(-2,0));uv.Add(new Vector2(-2,1));uv.Add(new Vector2(-3,1));
    }
    public void Tri(float x,float y,float bx,float by,float cx,float cy,int hex,float a=1){
        var p=new Vector2(x,y);
        Points(p,new Vector2(bx,by),new Vector2(cx,cy),p);Flat(ColorOf(hex,a));
    }
    public void Gem(float x,float y,float rx,float ry,int tint=Ruby,int light=Ember){
        Jewel(x,y,rx+3,ry+4,0x0b0809);
        Jewel(x,y,rx+1.6f,ry+2,Gold);
        Jewel(x,y,rx,ry,tint);
        Tri(x-rx,y,x,y-ry,x,y,light,.87f);
        Tri(x,y,x+rx,y,x,y+ry,Soot,.53f);
        Tri(x-rx,y,x,y+ry,x,y,Soot,.25f);
        Jewel(x-rx*.2f,y-ry*.31f,rx*.26f,ry*.27f,White,.86f);
    }
    // A fluted lancet pointing outwards. Negative length mirrors the relief.
    public void Finial(float x,float y,float length,float r,int edge=Gold,float a=1){
        float p=x+.29f*length,t=x+length;
        Tri(x,y,p,y-r,t,y,edge,a);
        Tri(x,y,p,y+r,t,y,Brass,a);
        Tri(p,y,p,y-.56f*r,t,y,Iron,a);
        Tri(x,y,p,y+r,p,y,Soot,.67f*a);
        Line(p,y,t,y,1.3f,Edge,.83f*a);
    }
    public void Filigree(float x,float y,float width,int tint=Gold,float a=1){
        foreach(int s in Both){
            Tint(x+s*9,y,(width*.5f-9)*s,1.5f,tint,tint,.88f*a,0,true);
            Finial(x+s*14,y,s*47,4,tint,a);
            Jewel(x+s*65,y,3,3,tint,.8f*a);
        }
        Gem(x,y,4.5f,6);
    }
    public void Corners(float x,float y,float w,float h,int tint=Gold,float a=.86f){
        foreach(int s in Both)foreach(int t in Both){
            float l=s==1?x:x+w,b=t==1?y:y+h;
            Line(l,b+20*t,l+20*s,b,1.7f,tint,a);
            Line(l+5*s,b+35*t,l+35*s,b+5*t,1.3f,tint,.46f*a);
            Tint(l,b+20*t,1.6f,t*92,tint,tint,a,0);
            Tint(l+20*s,b,s*92,1.6f,tint,tint,a,0,true);
            Jewel(l+10*s,b+10*t,3,5,tint,a);
        }
    }
    public void SwordMark(float x,float y,float k,int tint=Edge){
        float w=4.2f*k;
        Tri(x-1.11f*w,y-2*w,x,y-5.7f*w,x,y+2*w,tint);
        Tri(x+1.11f*w,y-2*w,x,y-5.7f*w,x,y+2*w,tint,.51f);
        Line(x,y+w,x,y+4.5f*w,2.7f*k,Gold);
        foreach(int s in Both)Finial(x,y+1.5f*w,3.2f*w*s,w*.61f,tint);
        Jewel(x,y+4.3f*w,.75f*w,w,tint);
        Gem(x,y+1.5f*w,2.1f*k,2.7f*k);
    }
    public void Sigil(float x,float y,float r,int chapter,int tint,int light){
        // Three related silhouettes. Bell with clapper, hanging ice crystal, split carapace.
        if(chapter==1){
            Circle(x,y-r*.73f,r*.14f,r*.082f,light,1,16);
            Circle(x,y-r*.18f,r*.49f,r*.091f,tint,1,18,PI,PI);
            foreach(int s in Both){
                float k=s*r;
                Line(x+.49f*k,y-.2f*r,x+.55f*k,y+.32f*r,.088f*r,tint);
                Line(x+.55f*k,y+.32f*r,x+.75f*k,y+.53f*r,.088f*r,light);
                Tri(x+.47f*k,y+.39f*r,x+.35f*k,y-.34f*r,x+.29f*k,y+.25f*r,tint,.75f);
                Line(x+.28f*k,y-.42f*r,x,y-.53f*r,.052f*r,light);
            }
            Line(x-.77f*r,y+.55f*r,x+.77f*r,y+.55f*r,.11f*r,light);
            Jewel(x,y+.76f*r,.148f*r,.164f*r,tint);
            Jewel(x,y+.02f*r,.163f*r,.341f*r,light);
        }else if(chapter==2){
            foreach(int s in Both){
                float k=r*s;
                Tri(x,y-r,x+.39f*k,y-.12f*r,x,y+.94f*r,s<0?light:tint,s<0?.93f:.62f);
                Tri(x,y+.11f*r,x+.39f*k,y-.12f*r,x,y+.94f*r,s<0?tint:Soot,.67f);
                Tri(x+.36f*k,y+.57f*r,x+.89f*k,y-.58f*r,x+.56f*k,y-.18f*r,tint);
                Line(x,y-.8f*r,x+.29f*k,y-.12f*r,.04f*r,White);
                Jewel(x+.72f*k,y+.28f*r,.06f*r,.14f*r,light);
            }
        }else{
            foreach(int s in Both){
                float k=r*s;
                Tri(x+.94f*k,y-.76f*r,x+.39f*k,y-.24f*r,x+.62f*k,y+.57f*r,tint);
                Tri(x+.94f*k,y-.76f*r,x+.39f*k,y-.24f*r,x+.81f*k,y-.16f*r,light);
                Tri(x+.39f*k,y-.24f*r,x+.34f*k,y+.49f*r,x+.13f*k,y+.86f*r,light);
                Line(x+.47f*k,y-.93f*r,x+.11f*k,y-.46f*r,r*.09f,tint);
            }
            Jewel(x,y-.05f*r,.22f*r,.42f*r,light);
            Jewel(x,y-.05f*r,.08f*r,.25f*r,Soot);
        }
    }
    public void Medallion(float x,float y,float r,int chapter,int tint,int light,float shine){
        Circle(x,y,r*.54f,r*1.08f,0x07070b,.91f,48);
        Halo(x,y,2*r,2*r,tint,.09f+shine*.31f);
        Circle(x,y,r,r*.084f,0x543d2b,1,48);
        Circle(x,y,r*1.04f,1.6f,Gold,.91f,48);
        Circle(x,y,r*.85f,1.3f,Gold,.54f,48);
        for(int i=0;i<16;i++){
            float angle=Tau*i/16,rad=r*.96f;
            float size=r*(i%4==0?.106f:.047f);
            Jewel(x+Cos(angle)*rad,y+Sin(angle)*rad,size,size*1.4f,Gold);
        }
        Sigil(x,y,r*.75f,chapter,tint,light);
    }
}