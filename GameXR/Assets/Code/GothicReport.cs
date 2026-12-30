using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    // Each run gets a new Chime when the scene loads. Store times as integer
    // centiseconds so ties are decided at the same precision as the display.
    static readonly string[] timeKeys={
        "DeadChime.BestTimeCs.1","DeadChime.BestTimeCs.2","DeadChime.BestTimeCs.3"
    };
    static readonly string[] weakResults={"Звон колокола","Оглушения • кристалл","Оглушения • ядро"};
    readonly int[] bestTimes=new int[3];
    readonly string[] chapterRecords=new string[3];
    int bladeWounds,pelletWounds;
    bool betterTime;
    string fightTime,recordTime,woundTotal;
    string[] reportValues;

    static string BattleTime(int time){
        int hours=time/360000;
        string stem=hours>0?hours.ToString()+":":"";
        return stem+(time/6000%60).ToString("00")+":"+(time/100%60).ToString("00")+","+(time%100).ToString("00");
    }
    void ReadRecords(){
        if(test||god)return;
        for(int i=0;i<timeKeys.Length;i++){
            int value=PlayerPrefs.GetInt(timeKeys[i],0);
            if(value<=0)continue;
            bestTimes[i]=value;
            chapterRecords[i]="Рекорд    "+BattleTime(value);
        }
    }

    // Indicate is called once per damage event on both boss and walkers, even
    // if numbers are off. Match the grouped pellet contact, not every pellet.
    // Flying steel can still hit while the hero fires or punches.
    void CountWeaponWound(Vector3 contact){
        if(act==Act.Rage)return;
        if(act==Act.Blast&&shots<seenShots){
            for(int i=0;i<volley.Count;i++){
                if(volley[i].point.Equals(contact)){pelletWounds++;return;}
            }
        }
        if(act==Act.Punch){
            if(blade==Blade.Coming){
                for(int i=0;i<edgeHits.Count;i++){
                    if(edgeHits[i].surface.Equals(contact)){bladeWounds++;return;}
                }
            }else if(blade==Blade.Flesh&&lodged&&
                     (lodged.TransformPoint(embeddedPoint)-contact).sqrMagnitude<.000001f)bladeWounds++;
            return;
        }
        bladeWounds++;
    }

    void FinishReport(){
        // ViewUI runs before Countdown: on the first frame after Victory,
        // elapsed still holds the exact game time of the lethal hit.
        int time=Max(0,RoundToInt(elapsed*100f)),index=levelIndex;
        int previous=bestTimes[index];
        if(!test&&!god&&time>0&&(previous<=0||time<previous)){
            betterTime=previous>0;
            bestTimes[index]=time;
            chapterRecords[index]="Рекорд    "+BattleTime(time);
            PlayerPrefs.SetInt(timeKeys[index],time);
            PlayerPrefs.Save();
        }
        fightTime=BattleTime(time);
        recordTime=bestTimes[index]>0?BattleTime(bestTimes[index]):"—";
        woundTotal=(bladeWounds+pelletWounds).ToString();
        reportValues=new[]{
            bladeWounds.ToString(),pelletWounds.ToString(),throws.ToString(),recalls.ToString(),
            hits.ToString(),bells.ToString(),RoundToInt(mostDamage).ToString(),kills.ToString(),
            slashes.ToString(),parries.ToString(),escapes.ToString(),CeilToInt(Clamp01(hp/Full)*100)+"%"
        };
    }

    void VictoryReport(float c,float mid,float show){
        float rise=18*(1-show),y=mid+rise;
        ui.Halo(c,y-282,836,262,0x1c0c08,.51f);
        ui.Medallion(c,y-404,42,Chapter.Level,accent,shine,.83f);
        ui.Label(Chapter.Last?"ПОСЛЕДНИЙ ЗВОН":"ПОБЕДА   /   "+Chapter.Number+" ИЗ 15",c,y-316,20,Gold,1,0,.5f,4);
        float size=Min(75,75*(ui.W*.82f)/Max(1,ui.Width(winTitle,75,1,3.8f)));
        ui.Label(winTitle,c,y-237,size,Edge,1,1,.5f,3.8f,true,true);
        ui.Filigree(c,y-198,932);
        ui.Metal(c-611,y-164,1222,353,0x0d1015,.91f);
        ui.Frame(c-611,y-164,1222,353,Brass,.67f,1.4f);
        ui.Corners(c-601,y-154,1202,333,Gold,.77f);
        ui.Halo(c,y-90,428,128,0x96381b,.18f);
        foreach(int sign in Both){
            float x=c+sign*196;
            ui.Tint(x,y-131,1.45f,123,Brass,Gold,0,.65f);
            ui.Tint(x,y-8,1.45f,165,Gold,Brass,.65f,0);
            ui.Jewel(x,y-31,3,5,Gold);
        }
        void Heading(int col,string title,string value,int tint){
            float x=c+col*392;
            ui.Label(title,x,y-109,19,tint,.97f,0,.5f,1.5f);
            ui.Label(value,x,y-57,37,White,1,0,.5f,.64f);
            foreach(int s in Both)ui.Tint(x,y-31,173*s,1.45f,Gold,Gold,.71f,.051f,true);
        }
        Heading(-1,"ВРЕМЯ БОЯ",fightTime,Gold);
        Heading(0,"РАНЕНИЯ ОРУЖИЕМ",woundTotal,Warm);
        if(betterTime)ui.Halo(c+392,y-91,221,86,Ember,.2f);
        Heading(1,betterTime?"НОВЫЙ РЕКОРД":"РЕКОРД ГЛАВЫ",recordTime,betterTime?Warm:Gold);
        void Row(int index,string title){
            float x=c+(index/4-1)*392,b=y+15+(index%4)*44;
            ui.Label(title,x-162,b,21,White,.92f);
            ui.Label(reportValues[index],x+162,b,23,Warm,1,0,1);
        }
        Row(0,"Раны от меча");Row(1,"Раны от дроби");
        Row(2,"Броски меча");Row(3,"Возвраты меча");
        Row(4,"Попадания по боссу");Row(5,weakResults[levelIndex]);
        Row(6,"Сильнейший удар");Row(7,"Убито утопленников");
        Row(8,"Атаки вблизи");Row(9,"Парирования");
        Row(10,"Уклонения");Row(11,"Осталось здоровья");
        MenuButtons(victory,true);
    }
}