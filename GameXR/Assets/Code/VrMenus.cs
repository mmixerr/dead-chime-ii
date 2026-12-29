using static R;
using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;

// The XR host owns the 1536 x 1080 Gild surface and polls the controllers once.
public sealed partial class Chime
{
    enum VrLeaf { Root, Chapters, Guide, Map, Options, Confirm, Passage }
    enum VrDecision { Restart, Title, Quit }
    VrLeaf vrLeaf;
    VrDecision vrDecision;
    Mode vrLastMenu;
    bool vrMenuReady,vrMenuFresh,vrMenuEdited,vrStickRest;
    int vrRow,vrHomeRow,vrAxis,vrTargetChapter,vrCycle,vrTravelCycle;
    float vrRepeat,vrMenuAge,vrLeafAge,vrNoteTime,vrGlow,vrReveal;
    string vrNote;
    static bool vrStartOnArrival;
    const string VrPref="DeadChime.XR.Menu.";
    static readonly string[] vrWelcome={
        "Начать бой","Выбор босса","Управление","Настройки","Центрировать вид","Выйти из игры"
    };
    static readonly string[] vrBreak={
        "Продолжить","Карта","Управление","Настройки","Центрировать вид","Начать заново","В главное меню"
    };
    static readonly string[] vrOptions={
        "Комфорт при движении","Поворот","Шаг поворота","Разрешение","Общая громкость","Музыка","Звуки боя","Назад"
    };
    static readonly string[] vrHelpNames={"Движение","Меч","Дробовик и приёмы"};
    static readonly string[] vrWeakTips={
        "Стреляйте в колокол, когда противник поднимет руки.",
        "Цельтесь в сияющий кристалл.",
        "Попадание в открытое ядро прервёт выброс шипов."
    };
    static readonly string[] vrUnlock={"","Победите Морока","Победите Измора"};
    static readonly string[] vrNext={"Далее   —   Ледяной склеп","Далее   —   Гнездо","Выбор главы"};
    readonly string[] vrValues=new string[7];
    string vrTimeText,vrHitText,vrKillText;

    // Separate preferences avoid applying desktop render scale or frame cap to XR.
    void VrReadMenu(){
        if(vrMenuReady)return;
        vrMenuReady=true;
        if(!test){
            vrComfort=PlayerPrefs.GetInt(VrPref+"comfort",vrComfort?1:0)!=0;
            vrSmoothTurn=PlayerPrefs.GetInt(VrPref+"smooth",vrSmoothTurn?1:0)!=0;
            vrTurnStep=Clamp(PlayerPrefs.GetFloat(VrPref+"step",vrTurnStep),15,60);
            master=Clamp01(PlayerPrefs.GetFloat(VrPref+"master",master));
            AudioListener.volume=master;
            music=Clamp01(PlayerPrefs.GetFloat(VrPref+"music",music));
            mix=Clamp01(PlayerPrefs.GetFloat(VrPref+"mix",mix));
            float factor=Clamp(PlayerPrefs.GetFloat(VrPref+"scale",vrResolution),.7f,1.3f);
            if(Abs(factor-vrResolution)>.001f)VrChangeResolution(factor);
        }
        VrRefreshValues();
    }
    void VrSaveMenu(){
        if(!vrMenuEdited||test)return;
        vrMenuEdited=false;
        PlayerPrefs.SetInt(VrPref+"comfort",vrComfort?1:0);
        PlayerPrefs.SetInt(VrPref+"smooth",vrSmoothTurn?1:0);
        PlayerPrefs.SetFloat(VrPref+"step",vrTurnStep);
        PlayerPrefs.SetFloat(VrPref+"scale",vrResolution);
        PlayerPrefs.SetFloat(VrPref+"master",master);
        PlayerPrefs.SetFloat(VrPref+"music",music);
        PlayerPrefs.SetFloat(VrPref+"mix",mix);
        PlayerPrefs.Save();
    }
    void VrRefreshValues(){
        vrValues[0]=vrComfort?"Вкл.":"Выкл.";
        vrValues[1]=vrSmoothTurn?"Плавный":"Ступенчатый";
        vrValues[2]=vrSmoothTurn?"—":RoundToInt(vrTurnStep)+"°";
        vrValues[3]=RoundToInt(vrResolution*100)+"%";
        vrValues[4]=RoundToInt(master*100)+"%";
        vrValues[5]=RoundToInt(music*100)+"%";
        vrValues[6]=RoundToInt(mix*100)+"%";
    }
    void VrAdjust(int dir){
        float Volume(float v)=>Clamp(RoundToInt(v*100)+dir*5,0,100)*.01f;
        switch(vrRow){
            case 0:vrComfort=!vrComfort;break;
            case 1:vrSmoothTurn=!vrSmoothTurn;break;
            case 2:
                if(vrSmoothTurn){VrNotify("Сначала выберите ступенчатый поворот");return;}
                vrTurnStep=Clamp(vrTurnStep+15*dir,15,60);break;
            case 3:{
                float scale=Clamp(RoundToInt(vrResolution*10)+dir,7,13)*.1f;
                if(Abs(scale-vrResolution)>.001f)VrChangeResolution(scale);
                break;
            }
            case 4:master=Volume(master);if(!test)AudioListener.volume=master;break;
            case 5:music=Volume(music);break;
            case 6:mix=Volume(mix);break;
            default:return;
        }
        vrMenuEdited=true;
        VrRefreshValues();
    }

    int VrRows(){
        switch(vrLeaf){
            case VrLeaf.Chapters:return 3;
            case VrLeaf.Guide:return vrHelpNames.Length;
            case VrLeaf.Map:case VrLeaf.Passage:return 1;
            case VrLeaf.Options:return vrOptions.Length;
            case VrLeaf.Confirm:return 2;
            default:return Outcome?3:mode==Mode.Title?vrWelcome.Length:vrBreak.Length;
        }
    }
    void VrOpen(VrLeaf leaf,int row=0){
        if(vrLeaf==VrLeaf.Options)VrSaveMenu();
        if(vrLeaf==VrLeaf.Root)vrHomeRow=vrRow;
        if(leaf==VrLeaf.Chapters)vrCycle=Chapter.Variant;
        vrLeaf=leaf;vrRow=Clamp(row,0,VrRows()-1);
        vrLeafAge=vrNoteTime=vrGlow=0;
        vrAxis=0;vrStickRest=vr.move.sqrMagnitude>.16f;
    }
    void VrNotify(string text){vrNote=text;vrNoteTime=2.25f;}
    void VrAsk(VrDecision decision){
        vrDecision=decision;VrOpen(VrLeaf.Confirm);
    }
    void VrTravel(int chapter,int cycle=-1){
        if(chapter<1||chapter>Chapter.MaxLevel){VrNotify("Эта глава пока закрыта");return;}
        vrTargetChapter=chapter;vrTravelCycle=cycle<0?Chapter.Variant:cycle;
        VrOpen(VrLeaf.Passage);
    }
    void VrStartMenuFight(){
        // Consume Passage now. No menu ticks run in Play, and the next input
        // may be a pause before the first gameplay frame has even rendered.
        VrOpen(VrLeaf.Root);
        vrHomeRow=vrTargetChapter=0;
        vrStartOnArrival=vrMenuFresh=false;
        BeginPlay();
    }
    void VrGo(){
        if(changing)return;
        if(mode==Mode.Title&&vrTargetChapter==Chapter.Level&&vrTravelCycle==Chapter.Variant){
            VrStartMenuFight();
            return;
        }
        // The desktop EnterChapter rail moves the camera through the arch.
        // Settle in the destination first, then start with the live headset pose.
        changing=true;vrMenuFresh=false;
        vrStartOnArrival=true;
        Chapter.Choose(vrTravelCycle);Chapter.Set(vrTargetChapter,false);
        Restart();
    }
    void VrUnpause(){
        VrSaveMenu();vrMenuFresh=false;
        Pause(false);
    }
    void VrBack(){
        if(vrLeaf!=VrLeaf.Root){VrOpen(VrLeaf.Root,vrHomeRow);return;}
        if(mode==Mode.Pause)VrUnpause();
        else if(Outcome)VrAsk(VrDecision.Title);
        else VrAsk(VrDecision.Quit);
    }
    void VrAccept(){
        switch(vrLeaf){
            case VrLeaf.Confirm:
                if(vrRow==0){VrBack();return;}
                if(vrDecision==VrDecision.Restart)VrTravel(Chapter.Level);
                else if(vrDecision==VrDecision.Title)BackToTitle();
                else if(!test)Application.Quit();
                else VrBack();
                return;
            case VrLeaf.Chapters:
                if(vrRow>=Chapter.MaxLevel){VrNotify(vrUnlock[vrRow]);return;}
                VrTravel(vrRow+1,vrCycle);return;
            case VrLeaf.Options:
                if(vrRow==vrOptions.Length-1)VrBack();else VrAdjust(1);
                return;
            case VrLeaf.Guide:
                if(vrRow+1==vrHelpNames.Length)VrBack();else vrRow++;
                return;
            case VrLeaf.Map:VrBack();return;
            case VrLeaf.Passage:return;
        }
        if(Outcome){
            if(vrRow==2)BackToTitle();
            else if(mode==Mode.Won&&vrRow==0&&!Chapter.Last)VrTravel(Chapter.Level%3+1,Chapter.Number/3);
            else if(vrRow==(mode==Mode.Won?1:0))VrTravel(Chapter.Level);
            else VrOpen(VrLeaf.Chapters,levelIndex);
            return;
        }
        bool title=mode==Mode.Title;
        switch(vrRow){
            case 0:if(title)VrTravel(Chapter.Level);else VrUnpause();break;
            case 1:if(title)VrOpen(VrLeaf.Chapters,levelIndex);else VrOpen(VrLeaf.Map);break;
            case 2:VrOpen(VrLeaf.Guide);break;
            case 3:VrOpen(VrLeaf.Options);break;
            case 4:VrRecenter();VrNotify("Вид отцентрирован");break;
            case 5:VrAsk(title?VrDecision.Quit:VrDecision.Restart);break;
            case 6:VrAsk(VrDecision.Title);break;
        }
    }
    // A held stick must not run through two pages or toggle a switch repeatedly.
    int VrStick(float dt){
        Vector2 v=vr.move;
        if(v.sqrMagnitude<.13f){vrStickRest=false;vrAxis=0;return 0;}
        if(vrStickRest)return 0;
        float ax=Abs(v.x),ay=Abs(v.y);
        if(Max(ax,ay)<.57f)return 0;
        int direction=ax>ay?(v.x>0?2:-2):(v.y>0?-1:1);
        if(direction==vrAxis){
            if((vrRepeat-=dt)>0)return 0;
            if(Abs(direction)==2&&vrLeaf==VrLeaf.Options&&vrRow<=3)return 0;
            vrRepeat=.175f;
        }else{
            if(vrAxis!=0&&Abs(direction)!=Abs(vrAxis))return 0;
            vrAxis=direction;vrRepeat=.42f;
        }
        return direction;
    }
    void VrMenuTick(float dt){
        if(mode==Mode.Play||changing)return;
        VrReadMenu();
        if(vrStartOnArrival&&mode==Mode.Title){
            VrStartMenuFight();return;
        }
        bool first=!vrMenuFresh||vrLastMenu!=mode;
        if(first){
            vrMenuFresh=true;vrLastMenu=mode;vrMenuAge=vrReveal=0;
            VrOpen(VrLeaf.Root);
            if(Outcome){
                vrTimeText=BattleTime(Max(0,RoundToInt(elapsed*100)));
                vrHitText=hits.ToString();vrKillText=kills.ToString();
            }
        }
        vrMenuAge+=dt;vrLeafAge+=dt;
        vrNoteTime=Max(0,vrNoteTime-dt);vrGlow=Max(0,vrGlow-4*dt);
        if(vrLeaf==VrLeaf.Passage){
            if(vrLeafAge>=.68f)VrGo();
            return;
        }
        // Leave the blade withdrawal unobstructed, also at 0.4 combat speed.
        // Fall back to the real clock if an outcome has frozen the last pose.
        if(Outcome&&vrReveal<1){
            if(vrMenuAge>=(mode==Mode.Won?1.28f:.86f)&&(!finishing||vrMenuAge>=2.36f))
                vrReveal=Clamp01(vrReveal+dt/.32f);
            vrStickRest=vr.move.sqrMagnitude>.16f;
            return;
        }
        if(vr.b||(!first&&mode==Mode.Pause&&vr.menu)){
            Cue(Sound.UI,Me,.43f);VrBack();return;
        }
        if(vr.a){
            Cue(Sound.UI,Me,.57f);VrAccept();return;
        }
        int d=VrStick(dt);
        if(d==0)return;
        int dir=d>0?1:-1;
        if(Abs(d)==2&&vrLeaf==VrLeaf.Chapters){
            vrCycle=(vrCycle+5+dir)%5;vrNoteTime=0;
        }else if(Abs(d)==2&&vrLeaf==VrLeaf.Options){
            if(vrRow==vrOptions.Length-1)return;
            VrAdjust(dir);
        }else{
            if(Abs(d)==2&&vrLeaf!=VrLeaf.Guide&&vrLeaf!=VrLeaf.Chapters)return;
            int n=VrRows();
            if(n<=1)return;
            vrRow=(vrRow+n+dir)%n;vrNoteTime=0;
        }
        vrGlow=1;Cue(Sound.UI,Me,.28f);
    }


    // Labels are aligned by baseline, as in Gild. Width limits include tracking.
    const float VrMid=768;
    const int VrBlue=0x8fe6ff,VrRed=0xff7863;
    void VrText(string text,float x,float y,float size,float width,int tint=White,
                float alignment=.5f,int face=0,float track=0){
        if(string.IsNullOrEmpty(text))return;
        float actual=ui.Width(text,size,face,track);
        if(actual>width){
            float ratio=width/actual;
            size*=ratio;track*=ratio;
        }
        ui.Label(text,x,y,size,tint,1,face,alignment,track,true,face==1);
    }
    void VrFrame(string heading,int chapter){
        int i=chapter-1,hot=accents[i],light=lights[i];
        ui.Metal(48,38,1440,1004,0x10141b,.98f);
        ui.Tint(48,38,1440,335,0x49221c,Soot,.77f,0);
        ui.Tint(48,721,1440,321,Soot,0x060609,.04f,.93f);
        ui.Halo(VrMid,136,536,261,hot,.13f);
        ui.Frame(49,39,1438,1002,Brass,.81f,3);
        ui.Frame(65,55,1406,970,Gold,.36f);
        ui.Corners(64,54,1408,972,Edge,.98f);
        ui.Medallion(VrMid,128,49,chapter,hot,light,.72f);
        foreach(int s in Both){
            ui.Finial(VrMid+65*s,128,s*95,7,Gold);
            ui.Jewel(VrMid+169*s,128,4,6,light);
            ui.Tint(VrMid+177*s,127,461*s,2,Gold,Gold,.7f,0,true);
        }
        VrText(chapterNos[i],328,110,27,403,Gold,.5f,0,3);
        VrText(places[i],1208,110,29,438,Gold);
        VrText(heading,VrMid,246,79,1280,Edge,.5f,1,2.6f);
        ui.Filigree(VrMid,280,1038);
        ui.Rule(VrMid,938,1248,Brass,.88f);
    }
    void VrHint(string fallback){
        VrText(vrNoteTime>0?vrNote:fallback,VrMid,907,31,1276,vrNoteTime>0?Warm:Sub);
    }
    void VrButtonKey(float x,float y,string key,string title,int tint){
        ui.Circle(x,y,24,3,tint,1,32);
        VrText(key,x,y+11,31,36,tint);
        VrText(title,x+44,y+10,29,310,White,0);
    }
    void VrLegend(){
        bool map=vrLeaf==VrLeaf.Map,opts=vrLeaf==VrLeaf.Options,guide=vrLeaf==VrLeaf.Guide;
        string stem=opts?"Стик влево и вправо   •   Изменить":guide?"Левый стик   •   Раздел":"Левый стик   •   Выбор";
        if(map)stem="Карта текущего зала";
        VrText(stem,152,994,29,546,Gold,0);
        string accept=map||guide&&vrRow==2?"Закрыть":guide?"Далее":opts&&vrRow<7?"Изменить":"Выбрать";
        string back=vrLeaf!=VrLeaf.Root?"Назад":mode==Mode.Pause?"К бою":Outcome?"В меню":"Выход";
        VrButtonKey(800,983,"A",accept,VrBlue);
        VrButtonKey(1170,983,"B",back,VrRed);
    }
    void VrRail(float y,float width,float height,bool selected){
        float x=VrMid-width*.5f;
        if(!selected){
            ui.Tint(x,y+height*.5f,width*.5f,1.4f,Gold,Gold,0,.24f,true);
            ui.Tint(VrMid,y+height*.5f,width*.5f,1.4f,Gold,Gold,.24f,0,true);
            return;
        }
        float top=y-height*.5f;
        ui.Halo(VrMid,y,width*.68f,height*1.6f,0x9f281b,.34f+.12f*vrGlow);
        ui.Metal(x,top,width,height,0x711f19,.98f);
        ui.Frame(x,top,width,height,Gold,1,2.2f);
        ui.Frame(x+6,top+6,width-12,height-12,Gold,.36f);
        foreach(int s in Both){
            float edge=VrMid+s*width*.5f;
            ui.Finial(edge,y,s*47,7,Warm);
            ui.Halo(edge,y,71,66,Ember,.32f);
            ui.Gem(edge,y,9,13);
        }
    }
    void VrItem(int index,float y,string title,float width=880){
        bool active=index==vrRow;
        VrRail(y,width,70,active);
        VrText(title,VrMid,y+13,38,width-92,active?Edge:White);
    }
    void VrRootDraw(){
        bool title=mode==Mode.Title;
        VrFrame(title?"МЁРТВЫЙ ЗВОН  II":"ПАУЗА",Chapter.Level);
        var rows=title?vrWelcome:vrBreak;
        for(int i=0;i<rows.Length;i++)VrItem(i,title?361+84*i:337+80*i,rows[i]);
        string text=title?"Освободите место для взмаха. Закрепите ремешки на запястьях.":"Кнопка Menu на левом контроллере открывает паузу.";
        if(vrRow==4)text="Смотрите прямо перед собой и нажмите A.";
        else if(vrRow==3)text="Настройте поворот, комфорт при движении и звук.";
        else if(vrRow==2)text="Движение, оружие и приёмы в бою.";
        VrHint(text);
    }
    void VrChapterDraw(){
        VrFrame("БОССЫ     /     КРУГ  "+(vrCycle+1)+"  ИЗ  5",vrRow+1);
        for(int i=0;i<3;i++){
            float y=392+i*180;
            bool available=i<Chapter.MaxLevel,active=vrRow==i;
            VrRail(y,1160,148,active);
            ui.Medallion(305,y,44,i+1,available?accents[i]:Brass,available?lights[i]:Sub,active?.68f:.2f);
            VrText(Chapter.Enemy(i+1,vrCycle),400,y-4,48,650,available?Edge:Sub,0,1);
            VrText(available?places[i]:vrUnlock[i],400,y+42,30,670,available?White:Sub,0);
            VrText(available?(Chapter.Cleared(i+1,vrCycle)?"Побеждён":active?"Начать бой":"Доступен"):"Закрыто",1300,y+11,31,238,available?Warm:Sub,1);
        }
        VrHint(vrRow<Chapter.MaxLevel?"Стик влево и вправо   •   Сменить круг       Вверх и вниз   •   Выбрать босса":vrUnlock[vrRow]);
    }
    void VrOptionsDraw(){
        VrFrame("НАСТРОЙКИ",Chapter.Level);
        for(int i=0;i<vrOptions.Length;i++){
            float y=336+72*i;
            bool active=i==vrRow;
            VrRail(y,1140,65,active);
            int tint=i==2&&vrSmoothTurn?Sub:active?Edge:White;
            if(i==7){VrText(vrOptions[i],VrMid,y+12,34,710,tint);continue;}
            VrText(vrOptions[i],246,y+12,34,576,tint,0);
            if(i>=3){
                float value=i==3?(vrResolution-.7f)/.6f:i==4?master:i==5?music:mix;
                ui.Box(812,y-5,236,10,Soot,.9f);
                ui.Box(812,y-5,236*Clamp01(value),10,Gold);
                ui.Gem(812+236*Clamp01(value),y,6,9);
            }
            VrText(vrValues[i],i>=3?1180:1092,y+12,34,i>=3?166:352,tint);
            if(active&&!(i==2&&vrSmoothTurn)){
                ui.Finial(i>=3?1107:929,y,-28,7,Warm);
                ui.Finial(1250,y,28,7,Warm);
            }
        }
        string note=vrRow==0?"При движении края поля зрения плавно затемняются.":
                    vrRow==1?"Правый стик поворачивает вас плавно или на заданный угол.":
                    vrRow==2?"Шаг действует только при ступенчатом повороте.":
                    vrRow==3?"Уменьшите масштаб, если изображение движется рывками.":
                    "Изменения вступают в силу сразу.";
        VrHint(note);
    }
    void VrGuideDraw(){
        VrFrame("УПРАВЛЕНИЕ",Chapter.Level);
        for(int i=0;i<3;i++){
            float x=347+i*421;
            if(i==vrRow){
                ui.Metal(x-201,313,402,70,0x70221d);
                ui.Frame(x-201,313,402,70,Gold,.94f,2);
                ui.Gem(x,384,5,7);
            }
            VrText(vrHelpNames[i],x,359,32,368,i==vrRow?Warm:Sub);
        }
        void Bind(int row,string key,string action){
            float y=464+87*row;
            VrText(key,164,y,33,435,Gold,0);
            VrText(action,630,y,33,744,White,0);
            ui.Tint(164,y+29,1200,1.5f,Gold,Gold,.35f,.04f,true);
        }
        if(vrRow==0){
            Bind(0,"Левый стик","Движение относительно взгляда");
            Bind(1,"Нажать левый стик","Бег");
            Bind(2,"Правый стик","Поворот");
            Bind(3,"B","Рывок в сторону движения");
            Bind(4,"Menu слева","Пауза, карта и настройки");
            VrHint("Чтобы вернуть центр обзора, откройте паузу и выберите «Центрировать вид».");
        }else if(vrRow==1){
            Bind(0,"Взмах правой рукой","Удар мечом");
            Bind(1,"Правый курок","Зажмите, прицельтесь и отпустите для броска");
            Bind(2,"A","Верните меч. Удерживайте, чтобы вырвать его");
            Bind(3,"Левый захват","У рукояти возьмите меч второй рукой");
            Bind(4,"Правый захват","Блок");
            VrHint("После броска отойдите вбок, чтобы вернуть клинок сквозь врагов.");
        }else{
            Bind(0,"Левый курок","Выстрел из дробовика");
            Bind(1,"X","Перезарядка");
            Bind(2,"Y","Замедление или обычная скорость");
            Bind(3,"Нажать правый стик","Ярость при полной шкале");
            Bind(4,"A с мечом в руке","Рассечь врага вблизи или добить босса");
            VrHint(vrWeakTips[levelIndex]);
        }
    }

    void VrMapDraw(){
        VrFrame("КАРТА",Chapter.Level);
        const float cx=452,cy=590,unit=14;
        const int pew=0xd2a675,stone=0xc6bda8,ash=0xd8ddae;
        float XMap(float x)=>cx+x*unit;
        float ZMap(float z)=>cy-z*unit;
        void Wall(float x,float z,float x2,float z2){
            ui.Line(XMap(x),ZMap(z),XMap(x2),ZMap(z2),3,Gold);
        }
        int water=levelIndex==0?0x194257:levelIndex==1?0x244562:0x492c3c;
        ui.Metal(cx-292,298,584,584,0x0b1019);
        ui.Corners(cx-292,298,584,584);
        ui.Box(XMap(-13),ZMap(17.42f),26*unit,37.22f*unit,0x202431);
        ui.Box(XMap(-15.73f),ZMap(4.87f),31.46f*unit,9.74f*unit,0x41332d);
        ui.Box(XMap(-6.8f),ZMap(16),13.6f*unit,32*unit,water);
        for(int z=-15;z<=15;z+=3)ui.Line(XMap(-6.8f),ZMap(z),XMap(6.8f),ZMap(z),1.5f,shine,.2f);
        foreach(int s in Both){
            Wall(s*7.43f,19.86f,s*7.43f,17.42f);Wall(s*7.43f,17.42f,s*13,17.42f);
            Wall(s*13,17.42f,s*13,4.87f);Wall(s*13,4.87f,s*15.73f,4.87f);
            Wall(s*15.73f,4.87f,s*15.73f,-4.87f);Wall(s*15.73f,-4.87f,s*13,-4.87f);
            Wall(s*13,-4.87f,s*13,-19.8f);Wall(s*13,-19.8f,s*2.7f,-19.8f);
        }
        Wall(-7.43f,19.86f,7.43f,19.86f);
        VrText("СЕВЕР",cx,337,24,176,Gold,.5f,0,3);
        foreach(var seat in room.pews)if(seat&&seat.gameObject.activeSelf){
            var p=seat.position;
            var arm=seat.right*1.115f;
            ui.Line(XMap(p.x-arm.x),ZMap(p.z-arm.z),XMap(p.x+arm.x),ZMap(p.z+arm.z),6,pew);
        }
        foreach(var p in Nave.columns)ui.Circle(XMap(p.x),ZMap(p.z),10,3,stone,1,8);
        foreach(var p in Nave.sconces)ui.Jewel(XMap(p.x),ZMap(p.z),6,8,accent);
        foreach(var p in Nave.vents)ui.Frame(XMap(p.x)-7,ZMap(p.z)-12,14,24,ash,1,3);
        foreach(var mob in walkers)if(mob.live)ui.Circle(XMap(mob.Pos.x),ZMap(mob.Pos.z),4,8,ash,1,14);
        float bx=XMap(Boss.x),by=ZMap(Boss.z),hx=XMap(Me.x),hy=ZMap(Me.z);
        ui.Halo(bx,by,42,42,Ruby,.72f);
        ui.Circle(bx,by,18,3,VrRed);ui.Jewel(bx,by,10,14,VrRed);
        var facing=vr.tracked?vrHeadRot*Vector3.forward:knight.Front;
        var aim=new Vector2(facing.x,-facing.z).normalized;
        ui.Circle(hx,hy,12,6,Soot);ui.Circle(hx,hy,12,3,VrBlue);
        ui.Jewel(hx,hy,5,6,White);
        ui.Tri(hx+aim.x*34,hy+aim.y*34,hx+aim.x*17-aim.y*8,hy+aim.y*17+aim.x*8,
               hx+aim.x*17+aim.y*8,hy+aim.y*17-aim.x*8,VrBlue);

        const float sx=830;
        void Key(int row,string name){VrText(name,sx+45,360+60*row,32,478,White,0);}
        ui.Circle(sx,350,13,4,VrBlue);Key(0,"Вы и направление взгляда");
        ui.Circle(sx,410,17,3,VrRed);ui.Jewel(sx,410,9,12,VrRed);Key(1,Chapter.BossName);
        ui.Circle(sx,470,5,10,ash);Key(2,"Утопленники");
        ui.Frame(sx-8,518,16,24,ash,1,3);Key(3,"Боковые проходы");
        ui.Jewel(sx,590,7,10,accent);Key(4,"Жаровни");
        ui.Box(sx-13,637,26,26,water);ui.Frame(sx-13,637,26,26,shine);Key(5,"Мелководье");
        ui.Circle(sx,710,12,3,stone,1,8);Key(6,"Колонны");
        ui.Line(sx-15,773,sx+15,767,6,pew);Key(7,"Скамьи");
        ui.Filigree(1074,807,529);
        VrText("Уязвимое место",809,859,30,289,Sub,0);
        VrText(weaknesses[levelIndex],1345,859,34,220,shine,1);
        VrHint(vrWeakTips[levelIndex]);
    }
    void VrResultDraw(){
        bool win=mode==Mode.Won;
        string heading=win?"ПОБЕДА":"ВЫ ПАЛИ";
        VrFrame(heading,Chapter.Level);
        VrText(win?(Chapter.BossName+"     /     "+Chapter.Number+" из 15"):"Бой окончен",VrMid,364,42,1170,Gold);
        void Number(float x,string caption,string value){
            VrText(caption,x,452,30,355,Sub);
            VrText(value,x,529,57,351,Edge);
        }
        Number(365,"Время боя",vrTimeText);
        Number(VrMid,"Попадания по боссу",vrHitText);
        Number(1171,"Убито утопленников",vrKillText);
        ui.Rule(VrMid,574,1152);
        for(int i=0;i<3;i++){
            string label=win?(i==0?(Chapter.Last?"Выбор босса":"Далее   —   "+Chapter.NextEnemy):i==1?"Повторить бой":"В главное меню"):outcome[i];
            VrItem(i,646+i*85,label,1036);
        }
        VrHint(win?(Chapter.Last?"Пятый круг пройден.":"Открыт путь в следующий зал."):vrWeakTips[levelIndex]);
    }
    void VrConfirmDraw(){
        bool restart=vrDecision==VrDecision.Restart,title=vrDecision==VrDecision.Title;
        VrFrame(restart?"НАЧАТЬ ЗАНОВО?":title?"В ГЛАВНОЕ МЕНЮ?":"ВЫЙТИ ИЗ ИГРЫ?",Chapter.Level);
        ui.SwordMark(VrMid,433,3.8f);
        VrText(mode==Mode.Pause?"Текущий бой придётся начать сначала.":"Открытые главы сохранятся.",
               VrMid,590,37,1220,White);
        VrItem(0,707,"Отмена");
        VrItem(1,796,restart?"Начать заново":title?"В главное меню":"Выйти из игры");
    }
    void VrMenuDraw(){
        if(ui==null||mode==Mode.Play||!vrMenuFresh||vrLastMenu!=mode)return;
        float before=ui.fade;
        if(Outcome)ui.fade*=S(0,1,vrReveal);
        if(ui.fade<.002f){ui.fade=before;return;}
        if(vrLeaf==VrLeaf.Passage){
            int i=vrTargetChapter-1;
            VrFrame(places[i],vrTargetChapter);
            ui.Medallion(VrMid,515,130,vrTargetChapter,accents[i],lights[i],.8f);
            VrText(Chapter.Enemy(i+1,vrTravelCycle),VrMid,780,62,1130,Edge,.5f,1);
            VrText(weaknesses[i],VrMid,862,38,1220,lights[i]);
            ui.Box(477,976,582,5,Brass,.5f);
            ui.Box(477,976,582*Clamp01(vrLeafAge/.68f),5,Gold);
        }else{
            switch(vrLeaf){
                case VrLeaf.Map:VrMapDraw();break;
                case VrLeaf.Guide:VrGuideDraw();break;
                case VrLeaf.Options:VrOptionsDraw();break;
                case VrLeaf.Chapters:VrChapterDraw();break;
                case VrLeaf.Confirm:VrConfirmDraw();break;
                default:if(Outcome)VrResultDraw();else VrRootDraw();break;
            }
            VrLegend();
        }
        ui.fade=before;
    }
}

