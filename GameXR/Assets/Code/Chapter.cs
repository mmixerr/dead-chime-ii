using UnityEngine;
using static UnityEngine.Mathf;

// Only progression is saved. Death and restarting a chapter reset the whole encounter.
// A command-line review must not alter unlocked chapters in the player's save.
public static class Chapter
{
    static string SaveKey=>Chime.VrActive?"DeadChime.XR.Archway":"DeadChime.Archway.2";
    static bool ready;
    static int open=1;
    public static bool AutoPlay;
    public static int Level {get;private set;}=1;
    public static int MaxLevel=>open;
    public static int Variant {get;private set;}
    public const int Cycles=5;
    public static int Number=>Variant*3+Level;
    public static int Crowns {get;private set;}
    public static bool Last=>Number==15;
    static readonly string[] Names={"Морок","Измор","Хищник гнезда","Кровавый регент","Снегобор","Шипоцвет","Громокрыл","Ткач душ","Янтарная матка","Пепельный епископ","Князь погребений","Ловец прилива","Властелин затмения","Слепое солнце","Пожиратель звёзд"};
    public static string Enemy(int stage,int cycle)=>Names[Clamp(cycle,0,4)*3+Clamp(stage,1,3)-1];
    public static string BossName=>Enemy(Level,Variant);
    public static string NextEnemy=>Names[Number%15];
    public static bool Cleared(int stage,int cycle)=>(Crowns&(1<<(cycle*3+stage-1)))!=0;
    public static void Choose(int cycle){Variant=Clamp(cycle,0,Cycles-1);}
    static string CrownKey=>Chime.VrActive?"DeadChime.XR.Crowns.1":"DeadChime.PC.Crowns.1";
    public static string Place=>Level==1?"Затопленный собор":Level==2?"Ледяной склеп":"Гнездо";
    public static string WeakPoint=>Level==1?"колокол":Level==2?"кристалл":"ядро";
    public static void Initialize(){
        if(ready)return;
        ready=true;
        open=Chime.test?Clamp(int.TryParse(Chime.Arg("unlocked"),out var m)?m:3,1,3):Clamp(PlayerPrefs.GetInt(SaveKey,1),1,3);
        Crowns=Chime.test?0:PlayerPrefs.GetInt(CrownKey,0);
        if(!Chime.test||Chime.Arg("unlocked")=="")open=3;
        Level=1;
        if(Chime.test&&int.TryParse(Chime.Arg("variant"),out int chosen))Choose(chosen);
        if(Chime.test&&int.TryParse(Chime.Arg("level"),out int n))Level=Clamp(n,1,3);
    }
    public static void Set(int n,bool play){
        Level=Clamp(n,1,3);
        AutoPlay=play;
    }
    public static void Win(){
        {
            Crowns|=1<<(Number-1);
            if(!Chime.test)PlayerPrefs.SetInt(CrownKey,Crowns);
        }
        open=Max(open,Min(3,Level+1));
        if(!Chime.test){PlayerPrefs.SetInt(SaveKey,open);PlayerPrefs.Save();}
    }
}
public sealed partial class Chime
{
    bool changing;
    void EnterChapter(int n){
        if(changing||n<1||n>Chapter.MaxLevel)return;
        changing=true;
        if(mode==Mode.Won&&n==Chapter.Level+1&&n<=3){BeginCrossing(n);return;}
        Chapter.Set(n,true);
        Restart();
    }
    void BackToTitle(){
        if(changing)return;
        changing=true;
        Chapter.Choose(0);Chapter.Set(1,false);
        Restart();
    }
}

