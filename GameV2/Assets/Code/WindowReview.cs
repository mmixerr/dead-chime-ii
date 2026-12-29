using UnityEngine;
using System.Collections;
using System;
using System.IO;
public sealed partial class Chime
{
    // Tests the normal Windows player with its automatic camera stack, frame
    // limiter, keyboard command stream from a rehearsal and live audio mixer.
    IEnumerator WindowReview(){
        int n=Mathf.Clamp(int.Parse(Arg("liveframes","1800")),120,18000);
        int limit=int.Parse(Arg("rate","60"));
        Application.targetFrameRate=limit;
        var times=new float[n];
        int slowFrames=0,stutters=0;
        var end=new WaitForEndOfFrame();
        int collections=GC.CollectionCount(0);
        for(int i=0;i<8;i++)yield return end;
        // A minimized Unity player suppresses automatic rendering. Explicitly
        // issue the same two camera passes while this check runs in the background.
        bool manual=finalPass.renders==0;
        if(manual){eye.enabled=finalPass.output.enabled=false;}
        for(int i=8;i<69;i++){
            if(manual)Present();
            yield return end;
        }
        int firstRender=finalPass.renders;
        double start=Time.realtimeSinceStartupAsDouble,stamp=start;
        float latest=0;
        for(int i=0;i<n;i++){
            if(manual)Present();
            yield return end;
            var t=Time.realtimeSinceStartupAsDouble;
            float ms=(float)((t-stamp)*1000);
            stamp=t;
            times[i]=ms;
            if(ms>18.3333f)slowFrames++;
            if(ms>25f)stutters++;
            latest=Math.Max(latest,ms);
        }
        double hz=n/(stamp-start);
        Array.Sort(times);
        Debug.Log($"CHECK WINDOW {Screen.width}x{Screen.height} n={n} cap={limit} fps={hz:F2} medMs={times[n/2]:F2} p95={times[n*95/100]:F2} p99={times[n*99/100]:F2} max={latest:F2} over18ms={slowFrames} over25ms={stutters} gc={GC.CollectionCount(0)-collections}");
        Debug.Log($"CHECK PASS manual={manual} count={finalPass.renders-firstRender} scene={eye.GetComponent<Fresco>().renders} output={finalPass.renders} enabled={eye.enabled},{finalPass.output.enabled} frames={Time.renderedFrameCount} ");
        Texture2D printed=ScreenCapture.CaptureScreenshotAsTexture();
        int count=0;
        for(int j=12;j<printed.height;j+=48)for(int k=11;k<printed.width;k+=44){
            Color c=printed.GetPixel(k,j);
            if(c.maxColorComponent>.078f)count++;
        }
        Debug.Log($"CHECK LIT {count} points");
        File.WriteAllBytes(probe+".jpg",printed.EncodeToJPG(95));
        Destroy(printed);
        finalPass.TestImage();
        if(levels!=null)Debug.Log(levels.Result());
        Report();
        bool valid=finalPass.renders-firstRender>=n&&count>32;
        if(valid)Debug.Log("PROBE OK");
        Application.Quit(valid?0:1);
    }
}
