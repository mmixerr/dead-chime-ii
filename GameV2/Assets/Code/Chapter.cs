using UnityEngine;
using static UnityEngine.Mathf;

// Only progression is saved. Death and restarting a chapter reset the whole encounter.
// A command-line review must not alter unlocked chapters in the player's save.
public static class Chapter
{
    const string SaveKey="DeadChime.Archway.2";
    static bool ready;
    static int open=1;
    public static bool AutoPlay;
    public static int Level {get;private set;}=1;
    public static int MaxLevel=>open;
    public static string BossName=>Level==1?"Морок":Level==2?"Измор":"Хищник гнезда";
    public static string Place=>Level==1?"Затопленный собор":Level==2?"Ледяной склеп":"Гнездо";
    public static string WeakPoint=>Level==1?"колокол":Level==2?"кристалл":"ядро";
    public static void Initialize(){
        if(ready)return;
        ready=true;
        open=Chime.test?Clamp(int.TryParse(Chime.Arg("unlocked"),out var m)?m:3,1,3):Clamp(PlayerPrefs.GetInt(SaveKey,1),1,3);
        Level=1;
        if(Chime.test&&int.TryParse(Chime.Arg("level"),out int n))Level=Clamp(n,1,3);
    }
    public static void Set(int n,bool play){
        Level=Clamp(n,1,3);
        AutoPlay=play;
    }
    public static void Win(){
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
        Chapter.Set(1,false);
        Restart();
    }
}

