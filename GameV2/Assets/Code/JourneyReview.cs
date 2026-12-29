using UnityEngine;
using System.Collections;
using System.Reflection;

// End-to-end test. Uses menu input, real boss health and the same scene
// management as the player. A test never writes to the player's save.
public sealed partial class Chime
{
    static int journeyLevel,journeyStart;
    static float journeyTime;
    IEnumerator SoloCheck(){
        string target=Arg("audit");
        BeginPlay();
        god=false;
        Physics.SyncTransforms();
        yield return null;
        MethodInfo f=typeof(Chime).GetMethod("Verify"+target,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        if(f==null){Debug.LogError($"CHECK missing Audit {target}");Application.Quit(2);yield break;}
        bool good=true;
        try{
            f.Invoke(this,null);
        }catch(System.Exception ex){
            Debug.LogException(ex.InnerException??ex);
            good=false;
        }
        if(good)Debug.Log("PROBE OK");
        Application.Quit(good?0:1);
    }
    IEnumerator JourneyCheck(){
        bool success=true;
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        finalPass.output.targetTexture=rt;
        void Require(bool expected,string reason){
            if(!expected){success=false;Debug.LogError($"CHECK JOURNEY ERROR {reason} chapter={Chapter.Level}/{Chapter.MaxLevel} mode={mode}");}
        }
        void Signal(KeyCode k){
            uiSignal=k;ViewUI(.01667f);uiSignal=KeyCode.None;
        }
        void ScreenShot(string suffix){
            Present();Dump(rt,"-"+Chapter.Level+"-"+suffix);
        }
        void Release(){finalPass.output.targetTexture=null;rt.Release();Destroy(rt);}
        noUI=false;
        if(journeyLevel==0){
            Require(mode==Mode.Title,"title");
            Require(Chapter.Level==1&&Chapter.MaxLevel==1,"locked start");
            ScreenShot("intro");
            Signal(KeyCode.Return);
            journeyLevel=1;journeyStart=1;
        }
        Require(Chapter.Level==journeyLevel,"next id");
        Require(mode==Mode.Play,"autoplay");
        if(!success){Release();Application.Quit(2);yield break;}
        Physics.SyncTransforms();
        trial="bot";locked=true;god=false;
        float startHP=hp,low=hp;
        float start=Time.realtimeSinceStartup;
        for(int i=0;i<8900&&!Outcome;i++){
            if(i%360==0)yield return null;else Update();
            low=Mathf.Min(low,hp);
            if(i==63)ScreenShot("approach");
            if(i==699)ScreenShot("duel");
        }
        float length=elapsed;
        journeyTime+=length;
        Report();
        Debug.Log($"AUDIT JOURNEY {Chapter.Level} startHp={startHP} low={low} hp={hp} duration={length:F2} open={Chapter.MaxLevel} firstSim={journeyStart} wall={Time.realtimeSinceStartup-start:F2}");
        Require(won&&mode==Mode.Won,"victory");
        Require(Chapter.MaxLevel==Mathf.Min(3,journeyLevel+1),"unlock");
        for(int i=0;i<207;i++)Update();
        yield return null;
        ScreenShot("trophy");
        if(success&&Chapter.Level<3){
            Signal(KeyCode.Return);
            Require(crossing,"passage");
            if(success){
                int c=0;
                for(;c<212&&crossing;c++){
                    Update();
                    if(c==57||c==119)ScreenShot("gate"+c);
                    if(c%35==0)yield return null;
                }
                Require(!crossing&&Chapter.Level==journeyLevel+1,"leaving");
                if(success){journeyLevel++;Release();yield break;}
            }
        }else if(success){
            Signal(KeyCode.Return);
            Require(page==Page.Chapters,"chapter choice");
            ScreenShot("select");
        }
        Release();
        Debug.Log($"AUDIT STORY chapters={journeyLevel} seconds={journeyTime:F1} success={success}");
        if(success)Debug.Log("PROBE OK");
        Application.Quit(success?0:2);
    }
}
