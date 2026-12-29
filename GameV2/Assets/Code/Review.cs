using UnityEngine;
using System;
using System.IO;
using static R;
public sealed partial class Chime
{
    partial void BeastReview(string act,float time);
    void Poses(RenderTexture rt){
        string[] poses=Arg("pose",Arg("beast","Rest")).Split(',');
        int count=int.Parse(Arg("count","9"));
        int cols=int.Parse(Arg("cols","3"));
        int rows=(count+cols-1)/cols;
        var board=new Texture2D(cols*rt.width,rows*rt.height,TextureFormat.RGB24,false);
        var h=new Performance{weight=1};
        var camera=Arg("angle","back");
        for(int i=0;i<count;i++){
            int actId=i*poses.Length/count;
            float u=(float)i*poses.Length/count-actId;
            if(Arg("u")!="")u=float.Parse(Arg("u"),System.Globalization.CultureInfo.InvariantCulture);
            Fresco.time=u+.68f;
            if(Arg("beast")==""){
                for(int j=0;j<5;j++){
                    h.act=(Act)Enum.Parse(typeof(Act),poses[actId]);
                    h.u=u;h.move=h.act==Act.Rest?F*5.2f:O;
                    h.aim=h.act==Act.Blast||h.act==Act.Throw?1:0;
                    h.gun=h.aim;
                    h.held=h.act!=Act.Throw||u<.52f;
                    h.forward=knight.Front;
                    knight.Animate(h,.04f);
                }
                if(camera=="side")eye.transform.SetPositionAndRotation(knight.Pos+V(4.27f,1.52f,1.03f),Q(4,-100));
                if(camera=="front")eye.transform.SetPositionAndRotation(knight.Pos+V(.34f,1.41f,4.2f),Q(5,184));
                if(camera=="back")eye.transform.SetPositionAndRotation(knight.Pos+V(.82f,1.62f,-4.24f),Q(5,-3));
                if(camera=="high")eye.transform.SetPositionAndRotation(knight.Pos+V(1.43f,4.11f,-2.015f),Q(48,-23));
                if(camera=="hand")eye.transform.SetPositionAndRotation(knight.Pos+V(.13f,1.55f,-2.1f),Q(3,4));
            }else BeastReview(poses[actId],u);
            Present();RenderTexture.active=rt;
            board.ReadPixels(new Rect(0,0,rt.width,rt.height),(i%cols)*rt.width,(rows-1-i/cols)*rt.height,false);
            RenderTexture.active=null;
        }
        board.Apply();
        File.WriteAllBytes(probe+".jpg",board.EncodeToJPG(94));Destroy(board);
    }
}
