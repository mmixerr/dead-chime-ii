using System;
using System.IO;
using System.Collections;
using UnityEngine;
public sealed partial class Chime:MonoBehaviour
{
    public static string Arg(string key,string def=""){
        string[] cmd=Environment.GetCommandLineArgs(); int id=Array.IndexOf(cmd,"-"+key);
        return (id>=0&&id<cmd.Length-1)?cmd[id+1]:def;
    }
    public static string probe;
    public static bool test,liveWindow;
    void Awake()
    {
        probe=Arg("probe");
        test=!string.IsNullOrEmpty(probe);
        VrActive=!Application.dataPath.EndsWith("/DeadChimePC_Data",System.StringComparison.OrdinalIgnoreCase)&&Arg("desktop")!="1"&&(!test||Arg("vrtest")!=""||Arg("vrnative")=="1");
        traceCuts=test&&Arg("tracecuts")=="1";
        liveWindow=test&&Arg("live")=="1";
        Application.runInBackground=test||VrActive;
        Chapter.Initialize();
        if(!VrActive&&!test&&!Application.isEditor&&PlayerPrefs.GetInt("launchFormat",0)==0&&Arg("screen-width")==""){
            Screen.SetResolution(1920,1080,FullScreenMode.FullScreenWindow);
            PlayerPrefs.SetInt("launchFormat",1);
            PlayerPrefs.Save();
        }
        QualitySettings.vSyncCount=0;
        QualitySettings.antiAliasing=0;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        QualitySettings.lodBias=2;
        Application.targetFrameRate=test||VrActive?-1:60;
        Debug.Log("CHIME GPU "+SystemInfo.graphicsDeviceName+" "+SystemInfo.graphicsDeviceType+" "+Screen.width+"x"+Screen.height+" "+QualitySettings.activeColorSpace);
    }
    Camera eye;
    Fresco fresco;
    Resolve finalPass;
    void Present(){
        if(finalPass.RenderScene)eye.Render();
        finalPass.output.Render();
        if(test&&framePair&&finalPass.renders%8==0)Debug.Log($"PAIR originals={finalPass.originals} generated={finalPass.generated}");
    }
    partial void Setup();
    bool booted;
    void Start()
    {
        if(VrActive)StartCoroutine(VrStart());
        else if(!test||Arg("preface")=="1")StartCoroutine(Preparation());
        else Launch(false);
    }
    void Launch(bool prepared)
    {
        eye=new GameObject("Eye").AddComponent<Camera>();
        eye.backgroundColor=new Color(.01f,.03f,.06f);
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.allowHDR=true;
        eye.nearClipPlane=VrActive?.033f:.065f;eye.farClipPlane=125f;
        eye.stereoTargetEye=VrActive&&vrNative?StereoTargetEyeMask.Both:StereoTargetEyeMask.None;
        eye.fieldOfView=54;
        eye.transform.position=new Vector3(0,1.8f,-15);
        if(!prepared)P.Init();
        fresco=eye.gameObject.AddComponent<Fresco>();
        Setup();
        booted=true;
        if(VrActive){VrBind();return;}
        if(test&&Arg("gallerycycle")=="1")StartCoroutine(CycleCabinet());
        else if(liveWindow)StartCoroutine(WindowReview());
        else if(test)StartCoroutine(Arg("costs")!=""?FrameCosts():Arg("menus")=="1"?TestNavigation():Arg("audit")!=""?SoloCheck():Arg("flow")=="1"?JourneyCheck():Check());
    }
    public static void Dump(RenderTexture rt,string name){
        var old=RenderTexture.active;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        File.WriteAllBytes(probe+name+".jpg",tex.EncodeToJPG(96));
        RenderTexture.active=old;Destroy(tex);
    }
    IEnumerator Check()
    {
        int frames=int.Parse(Arg("frames","8"));
        bool prime=Arg("slow")!="1"&&Arg("windowcheck")!="1";
        if(prime)Physics.SyncTransforms();
        for(int i=0;i<frames;i++){
            if(prime&&i>0&&i%620!=0)Update();else yield return null;
        }
        if(int.TryParse(Arg("inspect"),out int delta)){
            if(!StartInspection(delta)){
                Debug.LogError("CHECK cannot open inspection");Application.Quit(3);yield break;
            }
            Debug.Log($"AUDIT INSPECT count={strikes.Count} selected={readIndex+1} {readSubject} {readTitle}");
        }
        if(Arg("postcard")=="1"||Arg("aperture")!=""){
            Fresco.still=true;
            Fresco.aperture=Mathf.Clamp(int.Parse(Arg("aperture","0")),0,2);
            if(Arg("postcard")=="1")finalPass.Photograph(probe+"-4K.png");
        }
        if(Arg("windowcheck")=="1"){
            Present();
            yield return new WaitForEndOfFrame();
            Texture2D printed=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(probe+".jpg",printed.EncodeToJPG(95));
            Destroy(printed);
            if(levels!=null)Debug.Log(levels.Result());
            Report();Debug.Log("PROBE OK");
            Application.Quit();
            yield break;
        }
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        finalPass.output.targetTexture=rt;
        if(Arg("museum")=="1"){
            ReviewMuseum(rt);
            finalPass.output.targetTexture=null;rt.Release();Destroy(tex);Report();
            Debug.Log("PROBE OK");Application.Quit();yield break;
        }
        if(int.TryParse(Arg("settle"),out int nSettled)){
            for(int i=0;i<Mathf.Clamp(nSettled,0,24);i++)Present();
        }
        if(Arg("record")!=""){
            int count=int.Parse(Arg("record","60"));
            bool recordCompleteFight=Arg("untilwin")=="1";
            var view=new Rect(0,0,rt.width,rt.height);
            int start=sim;
            Debug.Log($"CHECK MOVIE from={start} frames={count}");
            for(int i=0;i<count;i++){
                Present();RenderTexture.active=rt;
                tex.ReadPixels(view,0,0,false);
                File.WriteAllBytes(probe+i.ToString("D05")+".jpg",tex.EncodeToJPG(96));
                RenderTexture.active=null;
                if(Outcome&&ResultAge>2.66f&&recordCompleteFight){
                    Debug.Log($"CHECK END frame={i} age={elapsed:F3}");break;
                }
                if(i+1<count)yield return null;
            }
            File.WriteAllLines(probe+"-voices.txt",voiceTrack);
            File.WriteAllText(probe+"-start.txt",start.ToString());
            finalPass.output.targetTexture=null;rt.Release();Destroy(tex);Report();
            Debug.Log("PROBE OK");
            Application.Quit();
            yield break;
        }
        if(Arg("sequence")!=""){
            var times=Array.ConvertAll(Arg("sequence").Split(','),int.Parse);
            int cols=int.Parse(Arg("cols","4"));
            int rows=(times.Length+cols-1)/cols;
            var board=new Texture2D(cols*rt.width,rows*rt.height,TextureFormat.RGB24,false);
            int ticks=0;
            for(int i=0;i<times.Length;i++){
                while(ticks<times[i]){if(prime&&ticks%620!=0)Update();else yield return null;ticks++;}
                Present();RenderTexture.active=rt;
                board.ReadPixels(new Rect(0,0,rt.width,rt.height),(i%cols)*rt.width,(rows-1-i/cols)*rt.height,false);
                RenderTexture.active=null;
            }
            board.Apply();File.WriteAllBytes(probe+".jpg",board.EncodeToJPG(94));Destroy(board);
            if(levels!=null)Debug.Log(levels.Result());
            Report();Debug.Log("PROBE OK");
            Application.Quit();
            yield break;
        }
        if(Arg("pose")!=""||Arg("beast")!=""){
            Poses(rt);
            Debug.Log("PROBE OK");
            Application.Quit();
            yield break;
        }
        int n=int.Parse(Arg("bench","0"));
        if(n>0){
            float[] times=new float[n];
            double t1=0,stamp=0;
            for(int j=-32;j<n;j++){
                if(j==0)t1=stamp=Time.realtimeSinceStartupAsDouble;
                Present();
                yield return null;
                if(j>=0){
                    double end=Time.realtimeSinceStartupAsDouble;
                    times[j]=(float)(1000*(end-stamp));stamp=end;
                }
            }
            Array.Sort(times);
            int under=0;
            while(under<n&&times[under]<=1000f/60)under++;
            Debug.Log($"PERF n={n} hz={n/(stamp-t1):F2} median={times[n/2]:F3} p95={times[n*95/100]:F3} p99={times[n*99/100]:F3} max={times[n-1]:F3} under16.67={100f*under/n:F2}%");
        }
        Present();RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        File.WriteAllBytes(probe+".jpg",tex.EncodeToJPG(94));
        RenderTexture.active=null;finalPass.output.targetTexture=null;rt.Release();Destroy(tex);
        if(Arg("debug")=="1")eye.GetComponent<Fresco>().Diagnostic();
        Report();
        Debug.Log("PROBE OK");
        Application.Quit();
    }
}












