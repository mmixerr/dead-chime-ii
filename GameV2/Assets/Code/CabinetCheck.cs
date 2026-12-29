using UnityEngine;
using System.Collections;

// A fresh scene on every chapter. Exercise the same transition used by Q/E.
public sealed partial class Chime
{
    static int trip;
    IEnumerator CycleCabinet(){
        yield return null;
        if(trip==0) CabinetOpen(7);
        int expected=trip==0?1:trip==1?3:trip==2?1:2;
        bool pass=mode==Mode.Title&&cabinet&&Chapter.Level==expected&&sampleId==7&&sampleMob==null&&beast.root.gameObject.activeSelf;
        Debug.Log($"AUDIT CABINET trip={trip} level={Chapter.Level} model={sampleName} ok={pass}");
        if(!pass){Application.Quit(3);yield break;}
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        finalPass.output.targetTexture=rt;noUI=false;
        for(int j=0;j<4;j++)Present();
        Dump(rt,"-"+trip);
        finalPass.output.targetTexture=null;rt.Release();Destroy(rt);
        trip++;
        if(trip<4){
            VisitChapter(trip==1?-1:1);
            yield break;
        }
        CabinetClose();BeginPlay();
        for(int i=0;i<123;i++)DoTick(new Command{move=Vector2.up},1f/60f);
        bool ready=!cabinet&&mode==Mode.Play&&knight.motion.gameObject.activeSelf&&knight.sword.gameObject.activeSelf&&Range<10;
        Debug.Log($"AUDIT CABINET afterCycle ok={ready} at={Chapter.Level} range={Range:F2}");
        if(ready)Debug.Log("PROBE OK");
        Application.Quit(ready?0:4);
    }
}
