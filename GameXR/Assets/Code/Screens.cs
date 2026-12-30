using UnityEngine;
using System.IO;
using System;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    enum Page { Home,Guide,Options,Map,Chapters }
    Gild ui;
    Page page;
    int selection;
    float mouseX,mouseY,hoverGlow,shadowLife=Health,trailHp=Full,frameTime;
    bool hints=true,numbers,showFps;
    int frameCap=60;
    static readonly int[] renderScales={100,115,125,133,150,175,200};
    int scaleIndex=2;
    const int BackOption=13;
    bool mapPause,photoFromPause;
    int guideTab,dragSlider=-1;
    float lockedNote;
    readonly string[] optionText=new string[BackOption];
    static readonly int[] caps={60,90,120,-1};
    Vector2 lastCursor;
    readonly string[] home={"Начать бой","Как играть","Настройки","Выбор босса","Выйти из игры"};
    readonly string[] escape={"Продолжить","Карта","Как играть","Настройки","Начать заново","В главное меню"};
    readonly string[] outcome={"Повторить бой","Выбор босса","В главное меню"};
    readonly string[] victory={"Далее","Повторить бой","В главное меню"};
    static readonly string[] places={"Затопленный собор","Ледяной склеп","Гнездо"};
    static readonly string[] bosses={"Морок","Измор","Хищник гнезда"};
    static readonly string[] weaknesses={"Колокол","Кристалл","Ядро"};
    static readonly string[] chapterNos={"ГЛАВА  I","ГЛАВА  II","ГЛАВА  III"};
    static readonly int[] accents={0xf79a47,0x68c8fa,0xf55639};
    static readonly int[] lights={0xffe6a3,0xdbf8ff,0xffc472};
    static readonly string[] guideTabs={"Управление","Первые шаги","Морок","Измор","Хищник","Приёмы"};
    float GuideTabWidth=>1180f/guideTabs.Length;
    int pcCycle;
    int levelIndex=>Clamp(Chapter.Level,1,3)-1;
    int accent=>accents[levelIndex];
    int shine=>lights[levelIndex];
    string bossCaps,winTitle,firstLine,secondLine,coveredText,openText;
    int lastRate=-1;
    string rateText;
    float rateTime;
    readonly string[] settings={"Общая громкость","Музыка","Звуки боя","Чувствительность мыши","Тряска камеры","Экспозиция","Подсказки","Урон в цифрах","Частота кадров","Показывать FPS","Разрешение рендера","Режим экрана","Сглаживание  /  NVIDIA DLSS","Назад"};
    static bool again;
    float photoYaw,photoPitch,photoNote;
    Vector3 oldView;
    Quaternion oldTurn;
    float oldFov;
    KeyCode uiSignal;
    bool key(KeyCode input)=>test?uiSignal==input:Input.GetKeyDown(input);
    float Option(int n){
        switch(n){
            case 0:return master;
            case 1:return music;
            case 2:return mix;
            case 3:return (sensitivity-.25f)/2.5f;
            case 4:return camVibration;
            case 5:return (Fresco.exposure-.53f);
            case 6:return hints?1:0;
            case 7:return numbers?1:0;
            case 8:return frameCap==60?0:frameCap==90?.33f:frameCap==120?.66f:1;
            case 9:return showFps?1:0;
            case 10:return scaleIndex/6f;
            case 11:return Screen.fullScreen?1:0;
            default:return 0;
        }
    }
    void SetSlider(int n,float value){
        float v=Clamp01(value);
        switch(n){
            case 0:master=v;break;
            case 1:music=v;break;
            case 2:mix=v;break;
            case 3:sensitivity=.25f+v*2.5f;break;
            case 4:camVibration=v;break;
            case 5:Fresco.exposure=.53f+v;break;
        }
        optionText[n]=Value(n);
    }
    void Change(int n,int dir){
        if(n<6){SetSlider(n,Option(n)+.05f*dir);return;}
        switch(n){
            case 6:hints=!hints;break;
            case 7:numbers=!numbers;break;
            case 8:
                frameCap=caps[(Array.IndexOf(caps,frameCap)+dir+4)%4];
                Application.targetFrameRate=frameCap;break;
            case 9:showFps=!showFps;break;
            case 12:if(fresco)fresco.SelectNeural((fresco.Selection+dir+3)%3);break;
            case 10:
                scaleIndex=(scaleIndex+dir+renderScales.Length)%renderScales.Length;
                break;
            case 11:
                if(!test){
                    if(Screen.fullScreen){
                        var screen=Screen.currentResolution;
                        float ratio=Min(.9f,900f/Max(1,screen.height));
                        Screen.SetResolution(RoundToInt(screen.width*ratio),RoundToInt(screen.height*ratio),FullScreenMode.Windowed);
                    }
                    else Screen.SetResolution(Screen.currentResolution.width,Screen.currentResolution.height,FullScreenMode.FullScreenWindow);
                }
                break;
        }
        if(n>=0&&n<BackOption)optionText[n]=Value(n);
    }
    string Value(int i){
        switch(i){
            case 3:return sensitivity.ToString("0.00");
            case 5:return Fresco.exposure.ToString("0.00");
            case 6:case 7:case 9:return Option(i)>.5f?"Вкл.":"Выкл.";
            case 10:return renderScales[scaleIndex]+"%";
            case 12:return fresco?fresco.RenderingLabel:"TAA";
            case 11:return Screen.fullScreen?"Полный":"В окне";
            case 8:return frameCap<0?"Без лимита":frameCap+" FPS";
            default:return RoundToInt(Option(i)*100)+"%";
        }
    }
    void Preferences(bool save){
        if(test)return;
        float Pref(string k,float v){
            if(save){PlayerPrefs.SetFloat(k,v);return v;}
            return PlayerPrefs.GetFloat(k,v);
        }
        master=Pref("master",master);music=Pref("music",music);mix=Pref("mix",mix);
        sensitivity=Pref("look",sensitivity);camVibration=Pref("shake",camVibration);
        Fresco.exposure=Pref("light",Fresco.exposure);
        hints=Pref("guides",hints?1:0)>.5f;numbers=Pref("scores",numbers?1:0)>.5f;
        showFps=Pref("rate",showFps?1:0)>.5f;frameCap=(int)Pref("cap",frameCap);
        Application.targetFrameRate=frameCap;
        scaleIndex=Clamp((int)Pref("supersample",scaleIndex),0,renderScales.Length-1);
        if(fresco){
            int strategy=Clamp((int)Pref("nvidia",fresco.Selection),0,2);
            if(!save&&Arg("dlss","")=="")fresco.SelectNeural(strategy);
        }
        if(save)PlayerPrefs.Save();
    }
    void InitScreen(){
        ui=new Gild();
        ui.Begin(Max(1,Screen.width),Max(1,Screen.height));
        bossCaps=Chapter.BossName.ToUpperInvariant();
        winTitle=bossCaps+" ПОВЕРЖЕН";
        string weak=Chapter.WeakPoint.ToUpperInvariant();
        coveredText=weak+(levelIndex==2?" ЗАЩИЩЕНО":" ЗАЩИЩЁН");
        openText=weak+(levelIndex==2?" ОТКРЫТО":" ОТКРЫТ");
        if(!Chapter.Last)victory[0]="Далее   —   "+Chapter.NextEnemy;
        else victory[0]="Выбор босса";
        if(!VrActive)Preferences(false);
        ReadRecords();
        if(VrActive){VrReadMenu();return;}
        if(test){
            int.TryParse(Arg("scale","125"),out int desired);
            int id=Array.IndexOf(renderScales,desired);
            scaleIndex=id<0?2:id;
        }
        finalPass=new GameObject("Кадр").AddComponent<Resolve>();
        finalPass.Prepare(eye);
        framePair=test?Arg("fg")=="2":PlayerPrefs.GetInt("PC.FramePair",1)!=0;
        finalPass.drawUI=Display;
        finalPass.Resize(renderScales[scaleIndex]);
        // Chapter.Set carries the request across SceneManager.LoadScene.
        // Consume once here, including NavigationCheck's restart rounds.
        if(again||Chapter.AutoPlay){
            again=Chapter.AutoPlay=false;
            if(mode==Mode.Title&&(!test||string.IsNullOrEmpty(trial))){
                TitleTick(0);
                BeginPlay();
            }
        }else if(mode==Mode.Title&&(!test||view=="menu"||Arg("menus")=="1"||Arg("flow")=="1")){
            // A capture or an Enter press may arrive before the first Update.
            TitleTick(0);
        }
        if(test){
            noUI=Arg("clean")=="1"||trial==""&&view!="menu"&&view!="map"&&view!="options"&&view!="guide"&&view!="chapters"&&view!="hud";
            if(view=="hud"&&trial==""&&mode==Mode.Title)BeginPlay();
            if(view=="options")Cover(Page.Options);
            if(view=="map")Cover(Page.Map);
            if(view=="guide"){
                Cover(Page.Guide);
                if(int.TryParse(Arg("tab"),out int tab))guideTab=Clamp(tab-1,0,guideTabs.Length-1);
            }
            if(view=="chapters")Cover(Page.Chapters);
        }
    }
    void OnDestroy(){
        if(VrActive)VrUnbind();
        if(ui!=null)ui.Dispose();
        P.Reclaim();
    }
    void Cover(Page next){
        if(page==Page.Options)Preferences(true);
        page=next;selection=0;
        dragSlider=-1;lockedNote=0;hoverGlow=0;
        if(next==Page.Chapters){selection=levelIndex;pcCycle=Chapter.Variant;}
        if(next==Page.Guide)guideTab=0;
        if(next==Page.Options)for(int i=0;i<BackOption;i++)optionText[i]=Value(i);
    }
    void Resume(){
        Cover(Page.Home);Pause(false);mapPause=false;
    }
    void BackPage(){
        if(mapPause)Resume();
        else if(page!=Page.Home)Cover(Page.Home);
        else if(mode==Mode.Pause)Resume();
        else if(Outcome)BackToTitle();
    }
    void MenuSelect(){
        Cue(Sound.UI,Me);
        if(page==Page.Chapters&&selection<3){
            if(selection>=Chapter.MaxLevel){lockedNote=2;return;}
            if(mode==Mode.Title&&selection==levelIndex&&pcCycle==Chapter.Variant){Cover(Page.Home);BeginPlay();}
            else {Chapter.Choose(pcCycle);EnterChapter(selection+1);}
            return;
        }
        if(page!=Page.Home){
            if(page==Page.Options&&selection<BackOption)Change(selection,1);
            else BackPage();
            return;
        }
        if(mode==Mode.Title){
            switch(selection){
                case 0:BeginPlay();break;
                case 1:Cover(Page.Guide);break;
                case 2:Cover(Page.Options);break;
                case 3:Cover(Page.Chapters);break;
                case 4:if(!test)Application.Quit();break;
            }
        }else if(mode==Mode.Pause){
            switch(selection){
                case 0:Resume();break;
                case 1:Cover(Page.Map);break;
                case 2:Cover(Page.Guide);break;
                case 3:Cover(Page.Options);break;
                case 4:EnterChapter(Chapter.Level);break;
                case 5:BackToTitle();break;
            }
        }else if(Outcome){
            if(selection==2)BackToTitle();
            else if(selection==(won?1:0))EnterChapter(Chapter.Level);
            else if(won&&!Chapter.Last){int next=Chapter.Number;Chapter.Choose(next/3);EnterChapter(next%3+1);}
            else Cover(Page.Chapters);
        }
    }
    partial void TitleTick(float dt){
        // Keep the knight and the distant boss apart. More of the nave is visible
        // on ultrawide displays without moving either actor for the menu.
        float t=clock*.163f;
        float aspect=Clamp(Screen.width/(float)Max(Screen.height,1),1.42f,2.4f);
        float wide=aspect-1.6f;
        Vector3 pos=Me+V(.69f+.5f*wide+.094f*Sin(t),1.048f+.036f*Sin(2*t),-3.85f+.097f*Cos(t*.71f));
        eye.fieldOfView=43.7f;
        float heading=Az(Boss-pos)-Atan((.529f-.092f*wide)*aspect*Tan(eye.fieldOfView*.5f*Deg2Rad))*Rad2Deg;
        eye.transform.SetPositionAndRotation(pos,Q(-3.1f+.45f*Sin(t),heading+.49f*Cos(t)));
        Fresco.player=Me;
    }
    enum PhotoHelp { Timed,Hidden,Pinned }
    PhotoHelp photoHelp;
    int photoCaptureFrame=-1;
    float focusMode;
    float PhotoHelpOpacity=>photoHelp==PhotoHelp.Hidden?0:photoHelp==PhotoHelp.Pinned?1:Clamp01(photoNote);
    void Photo(bool enable){
        Fresco.still=enable;
        Fresco.aperture=enable?focusMode:0;
        if(enable){
            photoFromPause=mode==Mode.Pause;
            if(photoFromPause)CursorMode(true);
            mode=Mode.Photo;
            oldView=eye.transform.position;oldTurn=eye.transform.rotation;oldFov=eye.fieldOfView;
            photoYaw=oldTurn.eulerAngles.y;photoPitch=DeltaAngle(0,oldTurn.eulerAngles.x);
            photoHelp=PhotoHelp.Timed;
            photoNote=4.2f;
        }else{
            if(photoFromPause)Pause(true);else mode=Mode.Play;
            eye.transform.SetPositionAndRotation(oldView,oldTurn);eye.fieldOfView=oldFov;
        }
    }
    const string photoText="WASD  Полёт     Shift  Быстрее     Q / E  Высота     Колесо  Зум     R  Фокус     H  Подсказки     F11  Снимок 4К     F12  Снимок     F2  Выход";
    void PhotoTick(float dt){
        if(key(KeyCode.H))photoHelp=PhotoHelpOpacity>.05f?PhotoHelp.Hidden:PhotoHelp.Pinned;
        bool adjust=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        bool preset=key(KeyCode.R);
        float dy=Input.GetAxisRaw("Mouse Y");
        if(preset)focusMode=focusMode<1?1:focusMode<2?2:0;
        if(adjust){
            // Keep the optical axis fixed. The lens samples focus depth at
            // screen centre, so a pitch change would also change the subject.
            if(!preset)focusMode=Clamp(focusMode+dy*.052f,0,2);
        }else{
            photoYaw+=Input.GetAxisRaw("Mouse X")*sensitivity*1.52f;
            photoPitch=Clamp(photoPitch-dy*sensitivity*1.52f,-83,85);
        }
        Fresco.aperture=focusMode;
        var q=Q(photoPitch,photoYaw);
        eye.fieldOfView=Clamp(eye.fieldOfView-Input.mouseScrollDelta.y*3,19,94);
        float Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
        Vector3 input=V(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
        Vector3 step=(q*input+Y(Axis(KeyCode.E,KeyCode.Q)))*dt*(Input.GetKey(KeyCode.LeftShift)?9f:3.26f);
        Vector3 p=eye.transform.position+step;
        p=V(Clamp(p.x,-12.59f,12.59f),Clamp(p.y,.139f,15.92f),Clamp(p.z,-19.3f,19.5f));
        eye.transform.SetPositionAndRotation(p,q);
        photoNote=Max(0,photoNote-dt);
        if(adjust||preset)photoNote=Max(photoNote,2.41f);
        else if(input.sqrMagnitude>0||step.sqrMagnitude>0||Input.mouseScrollDelta.y!=0)photoNote=0;
    }
    void Screenshot(bool large=false){
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Screenshots"));
        try{
            Directory.CreateDirectory(dir);
            // F12 captures the presentation surface at end of frame. Hide
            // even pinned photo help for that frame, leaving the H choice intact.
            if(mode==Mode.Photo)photoCaptureFrame=Time.frameCount;
            string path=Path.Combine(dir,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+(large?"-4K":"")+".png");
            if(large)finalPass.Photograph(path);
            else ScreenCapture.CaptureScreenshot(path);
        }catch(Exception err){Debug.LogWarning(err.Message);}
    }
    partial void ViewUI(float dt){
        frameTime=Lerp(frameTime,dt,Dmp(2.5f,dt));
        if(mode==Mode.Play)TickGauges(dt);
        if(won&&reportValues==null)FinishReport();
        if(test&&uiSignal==KeyCode.None&&!reviewPointer.active)return;
        if(key(KeyCode.F12))Screenshot();
        if(key(KeyCode.F11)&&(mode==Mode.Photo||mode==Mode.Play))Screenshot(true);
        if(mode==Mode.Play){
            if(key(KeyCode.Escape)){Cover(Page.Home);Pause(true);}
            else if(key(KeyCode.M)){mapPause=true;Cover(Page.Map);Pause(true);}
            else if(key(KeyCode.F1)){mapPause=true;Cover(Page.Guide);Pause(true);}
            else if(key(KeyCode.F2)){Photo(true);}
            return;
        }
        if(mode==Mode.Photo){
            if(key(KeyCode.F2)||key(KeyCode.Escape))Photo(false);
            else PhotoTick(dt);
            return;
        }
        if(Outcome&&ResultAge<1.73f){selection=0;return;}
        if(key(KeyCode.Escape)||key(KeyCode.M)&&page==Page.Map||key(KeyCode.F1)&&page==Page.Guide||(test?reviewPointer.back:Input.GetMouseButtonDown(1))){
            BackPage();return;
        }
        if(page==Page.Map&&key(KeyCode.F1)){MapTactics();return;}
        if(page==Page.Guide&&key(KeyCode.M)){Cover(Page.Map);return;}
        if(page==Page.Home&&(mode==Mode.Pause||mode==Mode.Title)){
            if(key(KeyCode.F1)){Cover(Page.Guide);return;}
            if(key(KeyCode.M)){Cover(Page.Map);return;}
            if(key(KeyCode.F2)&&mode==Mode.Pause){Photo(true);return;}
        }
        ui.Begin(Max(1,Screen.width),Max(1,Screen.height));
        MenuBounds(out float x,out float y,out float width,out float step,out int n);
        var mouse=test?(reviewPointer.active?reviewPointer.pixel/ui.scale:lastCursor)
                      :new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/ui.scale;
        bool moved=(mouse-lastCursor).sqrMagnitude>.0001f;
        bool click=test?reviewPointer.down:Input.GetMouseButtonDown(0);
        lastCursor=mouse;mouseX=mouse.x;mouseY=mouse.y;
        hoverGlow=Max(0,hoverGlow-dt*3);
        lockedNote=Max(0,lockedNote-dt);
        if(dragSlider>=0){
            if(test?!reviewPointer.held:!Input.GetMouseButton(0))dragSlider=-1;
            else{SlideOption(dragSlider,mouse.x-x-width);return;}
        }
        int idx=FloorToInt((mouse.y-y+step*.5f)/step);
        if(idx<0||idx>=n||mouse.x<x||mouse.x>x+width)idx=-1;
        int dir=key(KeyCode.LeftArrow)||key(KeyCode.A)?-1:key(KeyCode.RightArrow)||key(KeyCode.D)?1:0;
        int vertical=key(KeyCode.UpArrow)||key(KeyCode.W)?-1:key(KeyCode.DownArrow)||key(KeyCode.S)?1:0;
        float wheel=test?reviewPointer.wheel:Input.mouseScrollDelta.y;
        if(vertical==0&&Abs(wheel)>.05f)vertical=wheel>0?-1:1;
        if(page==Page.Map&&click&&MapHelpAt(mouse.x,mouse.y)){MapTactics();return;}
        if(page==Page.Guide){
            int tab=GuideTabAt(mouse.x,mouse.y);
            int next=guideTab;
            if(click&&tab>=0)next=tab;
            else if(key(KeyCode.Tab))next++;
            else next+=dir!=0?dir:vertical;
            if(next!=guideTab){
                guideTab=(next+guideTabs.Length)%guideTabs.Length;
                Cue(Sound.UI,Me,.57f);hoverGlow=1;
            }
        }
        int old=selection;
        if(page==Page.Chapters){
            idx=ChapterAt(mouse.x,mouse.y);
            if(vertical!=0){
                pcCycle=(pcCycle+vertical+5)%5;
                vertical=0;Cue(Sound.UI,Me,.65f);
            }
            if(dir!=0)selection=(Min(2,selection)+dir+3)%3;
        }
        // Never let tiny pointer movement redirect an explicit key press.
        bool confirm=key(KeyCode.Return)||key(KeyCode.KeypadEnter)||key(KeyCode.Space);
        if(idx>=0&&(click||moved&&dir==0&&vertical==0&&!confirm))selection=idx;
        selection=(selection+n+vertical)%n;
        if(old!=selection){Cue(Sound.UI,Me,.416f);hoverGlow=1;lockedNote=0;}
        if(page==Page.Options&&selection<BackOption&&dir!=0)Change(selection,dir);
        if(click&&idx>=0){
            selection=idx;
            float offset=mouse.x-x-width;
            if(page==Page.Options&&idx<6&&offset>=-454&&offset<=-216){
                dragSlider=idx;SlideOption(idx,offset);
            }else if(page==Page.Options&&idx<BackOption){
                Change(idx,offset< -101?-1:1);
                Cue(Sound.UI,Me,.49f);
            }else MenuSelect();
        }else if(confirm)MenuSelect();
    }
    void SlideOption(int idx,float offset){
        float target=Round(100*Clamp01((offset+444)/218f))*.01f;
        if(Abs(Option(idx)-target)>.0001f)SetSlider(idx,target);
    }
    void MenuBounds(out float x,out float y,out float width,out float step,out int n){
        float w=ui.W,h=ui.H;
        x=LeftRail+30;y=h*.5f+14;step=70;width=498;
        if(page==Page.Options){x=w/2-464;y=h/2-284;step=47;width=928;n=BackOption+1;}
        else if(page!=Page.Home){x=w/2-216;y=h/2+427;width=432;n=page==Page.Chapters?4:1;}
        else if(Outcome){x=w*.5f-302;y=h*.5f+(won?251:127);width=604;n=3;}
        else if(mode==Mode.Pause){y=h*.5f-150;n=escape.Length;}
        else n=home.Length;
    }
    int ChapterAt(float x,float y){
        float dx=x-ui.W*.5f,dy=y-ui.H*.5f;
        if(Abs(dx)<=216&&Abs(dy-427)<35)return 3;
        if(dy< -268||dy>251)return -1;
        for(int i=0;i<3;i++)if(Abs(dx-404*(i-1))<190)return i;
        return -1;
    }
    int GuideTabAt(float x,float y){
        float start=ui.W*.5f-590;
        if(Abs(y-ui.H*.5f+282)>31||x<start||x>=start+1180)return -1;
        return Min(guideTabs.Length-1,FloorToInt((x-start)/GuideTabWidth));
    }
    bool noUI;
    void Display(RenderTexture dest){
        if(ui==null||noUI||!uiVisible&&mode==Mode.Play)return;
        int width=dest?dest.width:Screen.width,height=dest?dest.height:Screen.height;
        if(width<1||height<1)return;
        ui.Begin(width,height);
        if(mode==Mode.Photo){
            if(photoCaptureFrame!=Time.frameCount&&PhotoHelpOpacity>.01f){
                float c=ui.W*.5f,y=ui.H-104;
                ui.fade=PhotoHelpOpacity;
                ui.Tint(0,ui.H-184,ui.W,184,Soot,Soot,0,.92f);
                ui.Halo(c,ui.H-84,918,78,Soot,.59f);
                float slider=c-166;
                ui.Label(focusMode<=.001f?"Весь кадр в фокусе":"Фокус по центру",slider-29,y+8,26,Warm,1,1,1);
                ui.Box(slider,y-2,182,4,0x645443);
                ui.Box(slider,y-2,91*focusMode,4,Gold);
                ui.Jewel(slider+91,y,2,4,Gold,.88f);
                ui.Gem(slider+91*focusMode,y,4,6);
                ui.Label("Ctrl + мышь по вертикали    Размытие",slider+211,y+7,19,White,.96f);
                float size=Min(21,21*(ui.W-128)/Max(1,ui.Width(photoText,21)));
                ui.Label(photoText,c,ui.H-56,size,White,1,0,.5f);
                ui.fade=1;
            }
        }
        else if(page==Page.Options)Options();
        else if(page==Page.Chapters)Chapters();
        else if(page==Page.Guide)Guide();
        else if(page==Page.Map)MapPanel();
        else if(mode==Mode.Title||mode==Mode.Pause)Home();
        else{
            ui.fade=S(.88f,.11f,entry);
            HUD();ui.fade=1;
        }
        if(showFps&&mode!=Mode.Photo&&page==Page.Home){
            if(clock>=rateTime){
                rateTime=clock+.38f;
                int value=RoundToInt(1/Max(.001f,frameTime));
                if(value!=lastRate){lastRate=value;rateText=value+" FPS"+(framePair&&mode==Mode.Play?"  x2":"");}
            }
            ui.Label(rateText,ui.W-27,31,16,White,.87f,0,1);
        }
        ui.Flush(dest);
    }
    partial void Cinema(ref Vector3 pos,ref Quaternion view,ref float fov,float dt){
        if(mode==Mode.Lost){
            var pivot=Me+Y(.865f);
            var target=pivot+Q(0,Az(knight.Front)+48)*V(0,.89f,-3.96f);
            float a=S(.0f,1.49f,pauseTime);
            pos=VL(pos,ViewSafe(pivot,target),a);
            view=Quaternion.Slerp(view,Quaternion.LookRotation(pivot-pos),a);
            fov=Lerp(fov,50,a);
            return;
        }
        if(condemned!=null){FrameMortal(ref pos,ref view,ref fov);return;}
        if(finishing||finishTime>0){
            FrameExecution(ref pos,ref view,ref fov,dt);
        }else if(won){
            float a=S(0,2.4f,pauseTime);
            fov=Lerp(fov,56,a);
        }
    }
    Vector3 ViewSafe(Vector3 p,Vector3 v){
        var dir=(v-p).normalized;
        if(Physics.SphereCast(p,.18f,dir,out var hit,Vector3.Distance(p,v),StageMask,QueryTriggerInteraction.Ignore))
            v=p+dir*Max(.25f,hit.distance-.11f);
        return v;
    }
}



