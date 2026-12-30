using static UnityEngine.Mathf;
using static Gild;

public sealed partial class Chime
{
    // One world-space 1536 x 1080 sheet. Leave the line of sight clear.
    void VrVitalsDraw(){
        if(!uiVisible||ui==null||mode!=Mode.Play||finishing||won||hp<=0)return;
        float c=ui.W*.5f;
        VrBossStrip(c);
        VrWaveSignal(c);
        VrPlayerStrip(c,ui.H-106);
        VrActionSeal(c,ui.H-253);
    }

    // CemeteryWave raises the first three walkers on separate ticks. Start on
    // the first arrival only, independent of combat messages replacing Say.
    float vrFirstWaveAt=-1f;
    bool vrWaveBehind;
    void VrWaveSignal(float c){
        if(!hints)return;
        string warning=null;
        if(frozen>0)warning="B    Разбить лёд рывком";
        else if(Chapter.Level==1&&m.act==Hunt.Sky&&m.high>.48f)warning="Левый курок    Стреляйте по крылу";
        else if(m.act==Hunt.Wrath)warning=Chapter.Level==2?"Фаза II    Вечная зима":Chapter.Level==3?"Фаза II    Пробуждение гнезда":"Фаза II    Затмение";
        if(warning!=null){
            VrInkBand(c,246,344,70,31);
            VrText(warning,c,258,35,642,Warm);return;
        }
        if(waveId!=1||raisedCount<1)return;
        if(vrFirstWaveAt<0){
            if(raisedCount!=1)return;
            vrFirstWaveAt=clock;
        }
        float age=clock-vrFirstWaveAt;
        if(age>=2.4f)return;

        // Hysteresis keeps the caption stable as a side entrance crosses
        // the edge of the view. Turning around clears the rear warning.
        var forward=R.XZ(vrHeadRot*R.F).normalized;
        bool behind=false,alive=false;
        for(int i=0;i<walkers.Count;i++){
            var w=walkers[i];
            if(!w.live)continue;
            alive=true;
            var delta=R.XZ(w.Pos-vrHead);
            if(vr.tracked&&UnityEngine.Vector3.Dot(forward,delta.normalized)<(vrWaveBehind?-.05f:-.24f)){
                behind=true;
                break;
            }
        }
        vrWaveBehind=behind;
        if(!alive)return;
        const float y=246;
        float old=ui.fade;
        ui.fade*=R.S(0,.15f,age)*R.S(2.4f,2.02f,age);
        VrInkBand(c,y,312,70,31);
        for(int s=-1;s<=1;s+=2)ui.Gem(c+s*285,y,7,10);
        ui.Label(behind?"Утопленники за спиной":"Первая волна утопленников",
                 c,y+12,35,behind?Warm:White,1,0,.5f);
        ui.fade=old;
    }

    // Gild places text on its baseline. Cache the few changing digits so
    // neither the eyes nor a high refresh rate multiply string allocations.
    static readonly string[] vrVitalDigits=VrBuildDigits();
    static string[] VrBuildDigits(){
        var values=new string[(int)Full+1];
        for(int i=0;i<values.Length;i++)values[i]=i.ToString();
        return values;
    }

    void VrInkBand(float c,float y,float half,float height,float point){
        const int cloth=0x070912;
        float top=y-height*.5f,bottom=top+height;
        ui.Box(c-half,top,2*half,height,cloth,.72f);
        for(int s=-1;s<=1;s+=2){
            float x=c+s*half,p=x+s*point;
            ui.Tri(x,top,p,y,x,bottom,cloth,.72f);
            ui.Line(x,top,p,y,2,Gold,.64f);
            ui.Line(x,bottom,p,y,2,Gold,.64f);
            ui.Tint(x,top,-s*half*.72f,2,Gold,Gold,.66f,0,true);
            ui.Tint(x,bottom-2,-s*half*.72f,2,Gold,Gold,.66f,0,true);
            ui.Jewel(p,y,6,9,Edge);
        }
    }

    // Measure the actual face once per opponent, including the space between
    // letters. Give up tracking before reducing the cap height of a long name.
    string vrBossSource,vrBossCaption;
    float vrBossSize,vrBossSpacing,vrBossHalf;
    void VrFitBossName(){
        string name=Chapter.BossName;
        if(vrBossCaption!=null&&vrBossSource==name)return;
        vrBossSource=name;
        vrBossCaption=string.IsNullOrEmpty(name)?"БОСС":name.ToUpperInvariant();
        const float span=600,nominal=54;
        int gaps=Max(0,vrBossCaption.Length-1);
        float letters=ui.Width(vrBossCaption,nominal,1);
        vrBossSpacing=Clamp((span-letters)/Max(1,gaps),.6f,3.2f);
        vrBossSize=nominal*Min(1,(span-gaps*vrBossSpacing)/Max(1,letters));
        vrBossHalf=ui.Width(vrBossCaption,vrBossSize,1,vrBossSpacing)*.5f;
    }

    void VrBossStrip(float c){
        VrInkBand(c,110,367,158,58);
        bool ice=Chapter.Level==2;
        int bright=ice?(second?0xac9dff:0x83deff):second?0xff6935:0xec4740;
        int deep=ice?0x245683:0x770f23;
        float fraction=Clamp01(bhp/Health);
        VrFitBossName();
        ui.Label(vrBossCaption,c,62+vrBossSize*.315f,vrBossSize,White,1,1,.5f,vrBossSpacing);
        for(int s=-1;s<=1;s+=2){
            float edge=c+s*(vrBossHalf+25);
            ui.Jewel(edge,62,5,8,Gold);
            ui.Tint(edge+s*11,61,s*(315-vrBossHalf),2,Gold,Gold,.85f,0,true);
            ui.Finial(c+s*340,110,58*s,10);
        }
        Bar(c-330,101,660,18,fraction,fraction,bright,deep,0,5);

        bool open=m.open;
        string state=executeReady?"ПОВЕРЖЕН":m.act==Hunt.Stun?"ОГЛУШЁН":open?(openText??VrWeakSpot(true)):(coveredText??VrWeakSpot(false));
        int color=open||executeReady||m.act==Hunt.Stun?Warm:White;
        if(Chapter.Level==1&&m.act==Hunt.Sky&&m.high>.48f){state="КРЫЛЬЯ ОТКРЫТЫ";color=Warm;open=true;}
        if(second)VrText("II",c+301,167,34,52,Gold,.5f,1);
        float start=c-.5f*(ui.Width(state,36)+58);
        ui.Sigil(start+22,154,22,Chapter.Level,open?Edge:Gold,open?White:Warm);
        ui.Label(state,start+58,167,36,color);
    }

    // The XR path can create Gild without the desktop InitScreen captions.
    static string VrWeakSpot(bool open){
        if(Chapter.Level==1)return open?"КОЛОКОЛ ОТКРЫТ":"КОЛОКОЛ ЗАЩИЩЁН";
        if(Chapter.Level==2)return open?"КРИСТАЛЛ ОТКРЫТ":"КРИСТАЛЛ ЗАЩИЩЁН";
        return open?"ЯДРО ОТКРЫТО":"ЯДРО ЗАЩИЩЕНО";
    }

    void VrPlayerStrip(float c,float y){
        VrInkBand(c,y,552,144,54);
        float left=c-520,right=c+520;
        float life=Clamp01(hp/Full);
        ui.Label("ЗДОРОВЬЕ",left,y-19,36,White);
        ui.Label(vrVitalDigits[Clamp(CeilToInt(hp),0,(int)Full)],left+334,y-18,44,
            life<.25f?0xff927d:White,1,0,1);
        Bar(left,y+4,334,24,life,life,0xff5445,0x910f25,0,4);

        float fury=Clamp01(raging?boost/RageSpan:wrath*.01f);
        bool ready=!raging&&wrath>=99&&hand;
        int fire=ready||raging?Warm:Gold;
        ui.Label(raging?"В ЯРОСТИ":"ЯРОСТЬ",right-334,y-19,36,fire);
        if(ready)ui.Label("ГОТОВА",right,y-19,36,Warm,1,0,1);
        else{
            string unit=raging?"с":"%";
            int value=raging?CeilToInt(boost):FloorToInt(wrath);
            ui.Label(unit,right,y-19,36,fire,1,0,1);
            ui.Label(vrVitalDigits[Clamp(value,0,100)],right-ui.Width(unit,36)-5,y-18,42,White,1,0,1);
        }
        Bar(right-334,y+4,334,24,fury,fury,0xffde81,0xd36515);
        for(int s=-1;s<=1;s+=2){
            ui.Finial(c+s*529,y+16,42*s,8);
            ui.Jewel(c+s*163,y,5,8,Gold);
        }

        string steel=hand?"В РУКЕ":blade==Blade.Coming?"ВОЗВРАТ":
            blade==Blade.Flesh?"В ЦЕЛИ":blade==Blade.Stone?"ЗАСТРЯЛ":"БРОШЕН";
        float swordX=c-.5f*(ui.Width(steel,36)+57);
        ui.SwordMark(swordX+20,y-29,1.19f,hand?Edge:Sub);
        ui.Label(steel,swordX+57,y-17,36,hand?White:Warm);

        // Each shell has a distinct brass rim, even when the colour is lost.
        int rounds=Clamp(shots,0,MagazineSize);
        for(int i=0;i<MagazineSize;i++){
            float x=c-126+22*i;
            bool full=i<rounds;
            ui.Frame(x,y+6,15,28,full?Warm:Sub,full?1:.63f,2);
            if(full)ui.Tint(x+2,y+8,11,24,Edge,Ember,1,1,true);
            ui.Box(x-2,y+30,19,6,full?Gold:Sub,full?1:.64f);
        }
        ui.Label(vrVitalDigits[rounds],c+92,y+36,44,rounds==0?0xff927d:White,1,0,.5f);
        if(act==Act.Reload){
            ui.Box(c-126,y+47,230,4,Brass);
            ui.Box(c-126,y+47,230*Clamp01(h.u/.691f),4,Warm);
        }
    }

    void VrActionSeal(float c,float y){
        if(!vr.tracked||!vr.hasRight||vrSuspended||vrLost||blade==Blade.Coming||finishPending>0)return;
        bool pulling=!hand&&armedCall&&blade==Blade.Flesh;
        string action;
        if(!hand)action=pulling?"Вырвать меч":"Вернуть меч";
        else if(executeReady){
            if(!VrMayFinishBoss())return;
            action="Добить";
        }else if(CanCleave())action="Рассечь";
        else return;

        float width=ui.Width(action,42);
        float key=c-(width+87)*.5f+32;
        VrInkBand(c,y,width*.5f+68,92,34);
        ui.Circle(key,y,15,30,Soot);
        ui.Circle(key,y,31,3,Gold);
        if(pulling)ui.Circle(key,y,35,5,Warm,1,40,-PI*.5f,2*PI*Clamp01(callCharge/.32f));
        ui.Label("A",key,y+15,42,Edge,1,0,.5f);
        ui.Label(action,key+55,y+14,42,White);
    }
}
