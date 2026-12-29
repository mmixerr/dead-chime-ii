using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Gild;
using static R;

// This camera owns the screen only while the data for the next physical arena is
// prepared. Each notch corresponds to a real completed load, even on a slow disk.
public sealed class Prelude:MonoBehaviour
{
    Gild g;
    public int stage;
    int accent,shine,chapter;
    string nameplate,number;
    void Awake(){
        g=new Gild();
        chapter=Chapter.Level;
        nameplate=Chapter.Place.ToUpperInvariant();
        number=chapter==1?"I":chapter==2?"II":"III";
        accent=chapter==1?0xd85232:chapter==2?0x55caff:0xe7912f;
        shine=chapter==1?0xffbe6e:chapter==2?0xdaf4ff:0xf9df88;
    }
    void OnDestroy(){g?.Dispose();}
    void OnRenderImage(RenderTexture src,RenderTexture dest){
        Graphics.Blit(src,dest);
        g.Begin(dest?dest.width:Screen.width,dest?dest.height:Screen.height);
        float x=g.W*.5f,y=g.H*.47f,t=Time.realtimeSinceStartup;
        g.Box(0,0,g.W,g.H,0x040608);
        g.Halo(x,y,g.W*.43f,g.H*.68f,0x162333,.6f);
        g.Halo(x,y-38,494,476,accent,.077f);
        g.Halo(x,y-38,246,227,accent,.135f);
        g.Corners(64,62,g.W-128,g.H-124,0xb47c44,.63f);
        for(int s=-1;s<=1;s+=2){
            g.Tint(x+s*289-1,y-293,2,190,Gold,Gold,.005f,.25f);
            g.Tint(x+s*289-1,y-104,2,198,Gold,Gold,.25f,.005f);
            g.Jewel(x+s*289,y-102,5,11,Gold,.67f);
            g.Line(x+s*160,y-102,x+s*279,y-102,1,Gold,.51f);
        }
        g.Label("М Ё Р Т В Ы Й     З В О Н",x,y-355,29,Gold,.94f,1,.5f,3.8f);
        g.Medallion(x,y-102,92,chapter,accent,shine,.69f+.14f*Sin(t*2));
        g.Circle(x,y-102,137,1.35f,Gold,.42f,112);
        g.Circle(x,y-102,121,1,Gold,.32f,104);
        for(int k=0;k<36;k++){
            float a=k*Tau/36,tx=Sin(a),ty=Cos(a);
            float len=k%3==0?13:4;
            g.Line(x+tx*129,y-102+ty*129,x+tx*(129+len),y-102+ty*(129+len),1.6f,Gold,k%3==0?.79f:.34f);
        }
        g.Label("Г Л А В А    "+number,x,y+92,17,shine,1,0,.5f,1.7f);
        g.Label(nameplate,x,y+139,61,White,1,1,.5f,3.1f,true,true);
        float h=y+301;
        g.Tint(x-326,h,326,1,Gold,Gold,.02f,.72f,true);
        g.Tint(x,h,326,1,Gold,Gold,.72f,.02f,true);
        for(int j=0;j<=8;j++){
            float px=x+(j-4)*43;
            g.Jewel(px,h,7,9,0x291e1a);
            if(j<=stage){g.Halo(px,h,23,27,accent,.29f);g.Jewel(px,h,4,7,shine,.98f);}
            else g.Jewel(px,h,3,6,Gold,.36f);
        }
        g.Label("З А Г Р У З К А",x,h+42,15,Sub,.79f,0,.5f,1.4f);
        g.Flush(dest);
    }
}
public sealed partial class Chime
{
    IEnumerator Preparation(){
        var holder=new GameObject("Печать главы");
        var card=holder.AddComponent<Camera>();
        card.stereoTargetEye=StereoTargetEyeMask.None;
        card.cullingMask=0;card.clearFlags=CameraClearFlags.SolidColor;
        card.backgroundColor=Color.black;card.allowHDR=false;
        var prelude=holder.AddComponent<Prelude>();
        if(test)card.enabled=false;
        yield return null;
        P.Init();
        prelude.stage=1;
        yield return null;
        var ids=new[]{"knight","sword","gun",Chapter.Level==1?"morok":Chapter.Level==2?"lich":"spine","monk","cantor","guard"};
        for(int j=0;j<ids.Length;j++){
            AtelierRig.Preload(ids[j]);
            prelude.stage=j+2;
            if(test&&j==3){
                var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                card.targetTexture=rt;card.Render();Dump(rt,"-loading");card.targetTexture=null;
                rt.Release();Destroy(rt);
            }
            yield return null;
        }
        card.enabled=false;Destroy(holder);
        Launch(true);
    }
}


