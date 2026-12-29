using System;
using UnityEngine;
using static UnityEngine.KeyCode;

public sealed partial class Chime
{
    // Inject physical pixels only in test mode. The normal hit tests, drag
    // handling, shortcuts, page transitions and back actions all run in ViewUI.
    (bool active,Vector2 pixel,bool down,bool held,bool back,float wheel) reviewPointer;

    public void VerifyMenus(){
        const string tag="AUDIT INTERFACE";
        if(!test||mode!=Mode.Play||changing||won||god||ui==null||!eye)
            throw new InvalidOperationException(tag+" requires a fresh test fight without god mode");

        int checks=0,steps=0,tabs=guideTabs.Length,chapter=Chapter.Level,open=Chapter.MaxLevel;
        string route="setup";
        void Check(bool ok,string detail){
            checks++;
            if(!ok)throw new InvalidOperationException(
                $"{tag} FAIL {route} step={steps} {detail} mode={mode}/{page} row={selection} tab={guideTab} quick={mapPause}");
        }
        void Expect(Mode state,Page screen=Page.Home,int row=0,bool quick=false){
            Check(mode==state&&page==screen&&selection==row&&mapPause==quick,
                $"expected {state}/{screen} row={row} quick={quick}");
        }
        void Press(KeyCode signal){
            steps++;
            uiSignal=signal;
            try{ViewUI(1f/60f);}
            finally{uiSignal=KeyCode.None;reviewPointer=default;}
        }
        void Pointer(Vector2 at,bool click=false,bool held=false,bool back=false,float wheel=0,KeyCode signal=KeyCode.None){
            reviewPointer=(true,at*ui.scale,click,held||click,back,wheel);
            Press(signal);
        }
        Vector2 Row(int index,float fromRight=0){
            MenuBounds(out float x,out float y,out float width,out float step,out int count);
            Check(index>=0&&index<count,"row outside menu");
            return new Vector2(x+width-(fromRight==0?width*.5f:fromRight),y+index*step);
        }
        Vector2 Centre(float dx,float dy)=>new Vector2(ui.W*.5f+dx,ui.H*.5f+dy);
        void Click(int index)=>Pointer(Row(index),true);

        // Compare both presence and typed values, including missing keys.
        // Never manufacture or restore a save in order to test isolation.
        string[] sliders={"master","music","mix","look","shake","light","guides","scores","rate","cap","supersample"};
        string[] progress={"launchFormat","DeadChime.Archway.2",timeKeys[0],timeKeys[1],timeKeys[2]};
        var floats=Array.ConvertAll(sliders,k=>(PlayerPrefs.HasKey(k),PlayerPrefs.GetFloat(k)));
        var ints=Array.ConvertAll(progress,k=>(PlayerPrefs.HasKey(k),PlayerPrefs.GetInt(k)));
        void CheckSaves(){
            for(int i=0;i<sliders.Length;i++){
                string k=sliders[i];
                Check(floats[i].Equals((PlayerPrefs.HasKey(k),PlayerPrefs.GetFloat(k))),"changed "+k);
            }
            for(int i=0;i<progress.Length;i++){
                string k=progress[i];
                Check(ints[i].Equals((PlayerPrefs.HasKey(k),PlayerPrefs.GetInt(k))),"changed "+k);
            }
            Check(Chapter.Level==chapter&&Chapter.MaxLevel==open,"changed progression");
        }

        var nav=(mode,page,selection,mapPause,guideTab,dragSlider,uiSignal);
        var cursor=(mouseX,mouseY,lastCursor,lockedNote,hoverGlow,frameTime,azimuth,tiltCam);
        var gauges=(damageFlash,enemyFlash,shotFlash,refillFlash,hurtHold,enemyHold,seenShots,lastLife,lastBossLife,trailHp,shadowLife);
        var preferences=(master,music,mix,sensitivity,camVibration,Fresco.exposure,hints,numbers,showFps,scaleIndex);
        var labels=(string[])optionText.Clone();
        var photo=(photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,focusMode,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture);
        var pos=eye.transform.position;
        var turn=eye.transform.rotation;
        float lens=eye.fieldOfView;
        var report=(won,pauseTime,elapsed,reportValues,betterTime,recordTime,fightTime,woundTotal);
        var times=(int[])bestTimes.Clone();
        var records=(string[])chapterRecords.Clone();
        try{
            // The chapter/return dispatchers reject transitions while changing,
            // even if a future regression sends a click to a different button.
            changing=true;
            Cover(Page.Home);mapPause=false;
            ui.Begin(Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height));
            Check(tabs>=5,"missing guide sections");
            route="combat shortcuts";
            Press(M);Expect(Mode.Pause,Page.Map,quick:true);
            Press(F1);Expect(Mode.Pause,Page.Guide,quick:true);
            Check(guideTab==chapter+1,"wrong encounter help");
            Press(M);Expect(Mode.Pause,Page.Map,quick:true);
            Pointer(Centre(253,275),true);Expect(Mode.Pause,Page.Guide,quick:true);
            Check(guideTab==chapter+1,"wrong encounter help on click");
            Press(F1);Expect(Mode.Play);
            Press(F1);Expect(Mode.Pause,Page.Guide,quick:true);
            Check(guideTab==0,"guide did not reset");
            Press(M);Click(0);Expect(Mode.Play);

            route="pause and map";
            Press(Escape);Expect(Mode.Pause);
            Press(UpArrow);Expect(Mode.Pause,row:escape.Length-1);
            Press(DownArrow);Expect(Mode.Pause);
            Pointer(Row(1));Expect(Mode.Pause,row:1);
            Pointer(Row(2),signal:Return);Expect(Mode.Pause,Page.Map);
            Pointer(Centre(253,248),true);Expect(Mode.Pause,Page.Map);
            Pointer(Centre(253,275),true);Expect(Mode.Pause,Page.Guide);
            Check(guideTab==chapter+1,"pause map opened wrong tab");
            Pointer(Centre(0,0),back:true);Expect(Mode.Pause);
            Press(M);Expect(Mode.Pause,Page.Map);
            Press(KeypadEnter);Expect(Mode.Pause);

            route="guide tabs";
            Click(2);Expect(Mode.Pause,Page.Guide);
            for(int i=1;i<=tabs;i++){
                Press(Tab);Check(guideTab==i%tabs,"Tab "+i);
            }
            Press(LeftArrow);Check(guideTab==tabs-1,"left wrap");
            Press(RightArrow);Check(guideTab==0,"right wrap");
            Press(UpArrow);Check(guideTab==tabs-1,"up wrap");
            Press(DownArrow);Check(guideTab==0,"down wrap");
            Pointer(Centre(0,0),wheel:1);Check(guideTab==tabs-1,"wheel up");
            Pointer(Centre(0,0),wheel:-1);Check(guideTab==0,"wheel down");
            for(int i=tabs-1;i>=0;i--){
                Pointer(Centre(-590+(i+.5f)*1180/tabs,-282),true);
                Check(guideTab==i&&page==Page.Guide,"click "+guideTabs[i]);
            }
            Pointer(Centre(600,-282),true);Check(guideTab==0,"outside tab strip");
            Click(0);Expect(Mode.Pause);

            route="options and preferences";
            Click(3);Expect(Mode.Pause,Page.Options);
            for(int i=0;i<6;i++){
                Pointer(Row(i,335),true);
                Check(dragSlider==i&&Mathf.Abs(Option(i)-.5f)<.001f,"grab slider "+i);
                Pointer(Row(i,200),held:true);
                Check(Mathf.Abs(Option(i)-1)<.001f,"upper clamp "+i);
                Pointer(Row(i,500),held:true);
                Check(Mathf.Abs(Option(i))<.001f,"lower clamp "+i);
                Pointer(Row(i,335));
                Check(dragSlider==-1&&Mathf.Abs(Option(i))<.001f,"release "+i);
            }
            Press(DownArrow);Press(KeyCode.Space);
            Check(hints!=preferences.hints,"Space toggle");
            Click(7);Check(numbers!=preferences.numbers,"mouse toggle");
            Click(9);Check(showFps!=preferences.showFps,"FPS toggle");
            Click(11);Expect(Mode.Pause,Page.Options,11);
            Press(DownArrow);Expect(Mode.Pause,Page.Options,12);
            int originalMode=fresco.Selection;
            Press(RightArrow);Check(fresco.Selection==(originalMode+1)%3,"neural next");
            Press(LeftArrow);Check(fresco.Selection==originalMode,"neural restore");
            Press(DownArrow);Expect(Mode.Pause,Page.Options,BackOption);
            Press(DownArrow);Expect(Mode.Pause,Page.Options);
            Pointer(Row(0,335),true);Pointer(Row(0,335));
            Preferences(false);
            Check(Mathf.Abs(master-.5f)<.001f&&hints!=preferences.hints,"test loaded live settings");
            Click(BackOption);Expect(Mode.Pause);
            CheckSaves();

            route="photo from pause";
            Press(DownArrow);Press(DownArrow);
            foreach(var exit in new[]{Escape,F2}){
                Press(F2);Expect(Mode.Photo,row:2);
                Check(photoFromPause&&Fresco.still&&PhotoHelpOpacity==1,"photo entry");
                Press(H);Check(PhotoHelpOpacity==0,"hide photo help");
                Press(H);Check(photoHelp==PhotoHelp.Pinned&&PhotoHelpOpacity==1,"pin photo help");
                focusMode=0;
                Press(KeyCode.R);Check(Fresco.aperture==1,"lens preset");
                eye.transform.SetPositionAndRotation(pos+Vector3.up,Quaternion.Euler(12,40,0));
                eye.fieldOfView=31;
                Press(exit);Expect(Mode.Pause,row:2);
                Check(!Fresco.still&&Fresco.aperture==0&&eye.transform.position==pos&&
                    Quaternion.Angle(eye.transform.rotation,turn)<.1f&&Mathf.Abs(eye.fieldOfView-lens)<.001f,
                    "camera restore "+exit);
            }
            Pointer(Row(0),back:true);Expect(Mode.Play);

            // Stage only menu state. No BeginPlay, Chapter.Win, chapter load
            // or game-over routine runs during the audit.
            route="title and chapter cards";
            mode=Mode.Title;
            Press(UpArrow);Expect(Mode.Title,row:home.Length-1);
            Press(UpArrow);Press(KeypadEnter);Expect(Mode.Title,Page.Chapters,open-1);
            for(int i=0;i<3;i++){
                Pointer(Centre(404*(i-1),0));Expect(Mode.Title,Page.Chapters,i);
            }
            Pointer(Centre(202,0),true);Expect(Mode.Title,Page.Chapters,2);
            Press(RightArrow);Expect(Mode.Title,Page.Chapters);
            Press(LeftArrow);Expect(Mode.Title,Page.Chapters,2);
            if(open<3){
                Pointer(Centre(404,0),true);
                Check(lockedNote>0&&page==Page.Chapters,"locked card accepted");
                Press(LeftArrow);Check(lockedNote==0,"locked card hint");
                Press(RightArrow);
            }
            Press(DownArrow);Expect(Mode.Title,Page.Chapters,3);
            Press(Return);Expect(Mode.Title);
            Click(3);Expect(Mode.Title,Page.Chapters,open-1);
            Pointer(Centre(0,427),true);Expect(Mode.Title);
            Press(M);Expect(Mode.Title,Page.Map);
            Press(F1);Expect(Mode.Title,Page.Guide);
            Press(Escape);Expect(Mode.Title);
            Click(2);Expect(Mode.Title,Page.Options);
            Pointer(Centre(0,0),back:true);Expect(Mode.Title);

            route="defeat";
            mode=Mode.Lost;pauseTime=0;
            Press(DownArrow);Expect(Mode.Lost);
            pauseTime=2.2f;
            Press(DownArrow);Press(Return);Expect(Mode.Lost,Page.Chapters,open-1);
            Press(Escape);Expect(Mode.Lost);

            route="victory and record isolation";
            ReadRecords();
            for(int i=0;i<times.Length;i++)
                Check(bestTimes[i]==0&&chapterRecords[i]==null,"test imported live record");
            mode=Mode.Won;won=true;elapsed=61.25f;pauseTime=0;reportValues=null;
            Press(DownArrow);Expect(Mode.Won);
            Check(reportValues!=null&&fightTime=="01:01,25"&&recordTime=="—"&&!betterTime,"test victory report");
            for(int i=0;i<times.Length;i++)
                Check(bestTimes[i]==times[i]&&chapterRecords[i]==records[i],"test recorded best time");
            pauseTime=2.2f;
            Press(UpArrow);Expect(Mode.Won,row:2);
            Press(DownArrow);Expect(Mode.Won);
            if(chapter==3||chapter>=open){
                Press(Return);Expect(Mode.Won,Page.Chapters,open-1);
                Pointer(Centre(0,427),true);Expect(Mode.Won);
            }
            CheckSaves();
        }finally{
            changing=false;
            reviewPointer=default;
            (mode,page,selection,mapPause,guideTab,dragSlider,uiSignal)=nav;
            (mouseX,mouseY,lastCursor,lockedNote,hoverGlow,frameTime,azimuth,tiltCam)=cursor;
            (damageFlash,enemyFlash,shotFlash,refillFlash,hurtHold,enemyHold,seenShots,lastLife,lastBossLife,trailHp,shadowLife)=gauges;
            (master,music,mix,sensitivity,camVibration,Fresco.exposure,hints,numbers,showFps,scaleIndex)=preferences;
            labels.CopyTo(optionText,0);
            (photoFromPause,photoYaw,photoPitch,photoNote,photoHelp,focusMode,oldView,oldTurn,oldFov,Fresco.still,Fresco.aperture)=photo;
            eye.transform.SetPositionAndRotation(pos,turn);eye.fieldOfView=lens;
            (won,pauseTime,elapsed,reportValues,betterTime,recordTime,fightTime,woundTotal)=report;
            times.CopyTo(bestTimes,0);
            records.CopyTo(chapterRecords,0);
        }
        Debug.Log($"{tag} ok=True checks={checks} inputs={steps} tabs={tabs} chapter={chapter}/{open} locked={open<3} photo=Esc+F2 prefs={floats.Length+ints.Length} unchanged");
    }
}
