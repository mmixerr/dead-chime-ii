using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static R;
public sealed partial class Chime
{
    bool freezeSimulation;
    IEnumerator FrameCosts(){
        int frames=Clamp(int.Parse(Arg("frames","1")),0,5000);
        int n=Clamp(int.Parse(Arg("costs","96")),12,1000);
        Physics.SyncTransforms();
        yield return null;
        for(int i=1;i<frames;i++)Update();
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(1,1,TextureFormat.RGB24,false);
        finalPass.output.targetTexture=rt;
        var scenario=eye.GetComponent<Fresco>();
        freezeSimulation=true;
        var original=eye.cullingMask;
        void Sync(){
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1,1),0,0,false);
            RenderTexture.active=previous;
        }
        var times=new float[n];
        int iPass=0;
        string[] labels={"all","unchanged","no-mirror","no-umbra","no-lens","no-prepass","only-world","only-actors","only-world-no-refl","actors-no-refl","repeat"};
        foreach(string label in labels){
            bool world=label.StartsWith("only-world");
            bool actors=label=="only-actors"||label=="actors-no-refl";
            scenario.skipMirror=label=="no-mirror"||label.EndsWith("no-refl");
            scenario.skipUmbra=label=="no-umbra"||world;
            scenario.skipLens=label=="no-lens";
            eye.cullingMask=world?original&~(1<<P.Actor):actors?1<<P.Actor:original;
            eye.depthTextureMode=label=="no-prepass"?DepthTextureMode.None:DepthTextureMode.Depth;
            for(int i=0;i<17;i++){Present();yield return null;}
            Sync();
            var start=Time.realtimeSinceStartupAsDouble;
            var t=start;
            for(int i=0;i<n;i++){
                Present();yield return null;
                if(i==n-1)Sync();
                var end=Time.realtimeSinceStartupAsDouble;
                times[i]=(float)((end-t)*1000);t=end;
            }
            System.Array.Sort(times);
            float avg=(float)((t-start)*1000/n);
            Debug.Log($"SURVEY {iPass++} {label} {avg:F2}ms median={times[n/2]:F2} p95={times[95*n/100]:F2} hz={1000/avg:F1}");
            if(label=="all")Dump(rt,"");
        }
        finalPass.output.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);
        Debug.Log("PROBE OK");
        Application.Quit();
    }
}
public sealed partial class Fresco
{
    internal bool skipUmbra,skipLens,skipMirror;
}
