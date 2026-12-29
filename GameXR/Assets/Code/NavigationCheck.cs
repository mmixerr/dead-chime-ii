using UnityEngine;
using System.Collections;
public sealed partial class Chime
{
    static int passes;
    IEnumerator TestNavigation(){
        noUI=false;
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        finalPass.output.targetTexture=rt;
        bool success=true;
        void Require(bool pred,string id){
            if(!pred){success=false;Debug.LogError($"CHECK failed ({id}) {mode}/{page} {selection}");}
        }
        void Signal(KeyCode k){
            uiSignal=k;ViewUI(.01667f);uiSignal=KeyCode.None;
        }
        void Hit(){Signal(KeyCode.Return);}
        void Down(){Signal(KeyCode.DownArrow);}
        void Escape(){Signal(KeyCode.Escape);}
        yield return null;
        Present();
        if(passes==0){
            Require(mode==Mode.Title,"title");
            Down();Hit();Require(page==Page.Guide,"guide");Present();
            Escape();Down();Down();Hit();Require(page==Page.Options,"settings");
            float old=master;Signal(KeyCode.LeftArrow);Require(master<old,"volume");Signal(KeyCode.RightArrow);
            for(int i=0;i<10;i++)Down();
            int initialScale=scaleIndex;
            Signal(KeyCode.RightArrow);Require(scaleIndex==(initialScale+1)%renderScales.Length,"supersampling");
            Signal(KeyCode.LeftArrow);Require(scaleIndex==initialScale,"reset");
            Escape();Hit();Require(mode==Mode.Play,"play");
            yield return null;
            Signal(KeyCode.M);Require(mode==Mode.Pause&&page==Page.Map,"map");Present();
            Signal(KeyCode.M);Require(mode==Mode.Play,"return");
            Signal(KeyCode.F1);Require(mode==Mode.Pause&&page==Page.Guide,"quick help");
            Escape();Signal(KeyCode.F2);Require(mode==Mode.Photo,"photo");
            Present();Signal(KeyCode.F2);Require(mode==Mode.Play,"photo return");
            Escape();Require(mode==Mode.Pause,"pause");
        }else{
            Require(mode==(passes<=2?Mode.Play:Mode.Title),"reload");
            if(mode==Mode.Play)Escape();
        }
        Debug.Log($"CHECK menus round={passes} success={success} meshes={Resources.FindObjectsOfTypeAll<Mesh>().Length} materials={Resources.FindObjectsOfTypeAll<Material>().Length} liveSounds={Resources.FindObjectsOfTypeAll<AudioSource>().Length}");
        Dump(rt,"-"+passes);
        finalPass.output.targetTexture=null;rt.Release();Destroy(rt);
        yield return null;
        if(!success||passes>=3){if(success)Debug.Log("PROBE OK");Application.Quit(success?0:1);yield break;}
        int n=passes==2?5:4;
        for(int i=0;i<n;i++)Down();
        passes++;Hit();
    }
}


