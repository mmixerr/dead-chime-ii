using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    float LeftRail=>Max(72,ui.W*.069f);
    void MenuButtons(string[] labels,bool centered=false){
        MenuBounds(out float x,out float y,out float w,out float step,out int n);
        for(int i=0;i<n;i++){
            bool active=i==selection;
            float line=y+i*step;
            if(active){
                float alpha=.81f+.081f*Sin(clock*3.6f)+hoverGlow*.08f;
                ui.Metal(x,line-31,w,62,0x211c1c,alpha);
                ui.Tint(x,line-29,w,58,0x8e1819,0x301414,.73f*alpha,.05f,true);
                ui.Halo(x+w*.33f,line,w*.77f,55,0xd36527,.14f*alpha);
                foreach(int s in Both){
                    ui.Tint(x,line+s*30,w,1.6f,Gold,Brass,.97f,.15f,true);
                    ui.Tint(x,line+s*26,w*.76f,1.2f,Brass,Brass,.68f,0,true);
                }
                ui.Gem(x+4,line,8,12);ui.Finial(x+12,line,29,5);
                ui.Finial(x+w-4,line,-33,4,Gold,.8f);
                ui.Halo(x+4,line,50,45,Ember,.32f*alpha);
            }else if(!centered)ui.Jewel(x+4,line,3.8f,5.3f,Gold,.52f);
            float size=active?36:34;
            size=Min(size,size*(w-100)/Max(1,ui.Width(labels[i],size,1,.9f)));
            ui.Label(labels[i],centered?x+w*.5f:x+51,line+size*.30f,size,active?Warm:White,active?1:.87f,1,centered?.5f:0,.9f);
        }
        if(centered&&Outcome&&HasInspectableStrike)
            ui.Label("Нажать V    След удара",x+w*.5f,y+(n-1)*step+68,20,Gold,.96f,0,.5f);
    }
    void TitleMark(float x,float y){
        float pulse=.55f+.23f*Sin(clock*1.63f);
        // Two converging cusps and a suspended clapper above the wordmark.
        ui.Halo(x,y+15,244,141,0xce431d,.22f*pulse);
        foreach(int s in Both){
            ui.Line(x+s*5,y-76,x+s*50,y-25,1.5f,Gold,.71f);
            ui.Line(x+s*8,y-62,x+s*42,y-23,1.3f,Gold,.48f);
            ui.Line(x+s*50,y-25,x+s*50,y+17,1.7f,Gold,.74f);
            ui.Jewel(x+s*50,y+17,4,7,Gold);
            ui.Finial(x+s*58,y+10,s*106,6);
            ui.Tint(x+s*64,y+10,s*189,1.4f,Gold,Brass,.65f,0,true);
            ui.Jewel(x+s*183,y+10,4,4,Gold);
            ui.Jewel(x+s*197,y+10,2,2,Gold,.77f);
        }
        ui.Gem(x,y-76,4,7);
        ui.Medallion(x,y,39,1,Gold,Edge,pulse*.63f);
        ui.Halo(x,y+22,32,28,Ember,.51f*pulse);
        ui.Label("МЁРТВЫЙ",x,y+165,109,White,1,1,.5f,2.1f,true,true);
        ui.Label("ЗВОН",x+5,y+289,138,Edge,1,1,.5f,13,true,true);
        ui.Filigree(x,y+328,516);
    }
    void Home(){
        float w=ui.W,h=ui.H,x=LeftRail,mid=h*.5f;
        ui.Tint(0,0,x+864,h,0x05070b,0x070b12,.99f,0,true);
        ui.Tint(0,0,x+722,h,0x040608,0x040507,.92f,0,true);
        ui.Tint(0,0,w,106,Soot,Soot,.47f,0);
        ui.Tint(0,h-205,w,205,Soot,Soot,0,.85f);
        ui.Halo(x+225,mid-211,524,449,0x65140e,.17f);
        float rail=x-44;
        ui.Tint(rail,0,1.55f,mid,Gold,Gold,.06f,.56f);
        ui.Tint(rail,mid,1.55f,mid,Gold,Gold,.56f,.06f);
        ui.Gem(rail,mid,4,8);
        foreach(int s in Both){
            ui.Jewel(rail,mid+23*s,3,7,Gold);
            ui.Jewel(rail,mid+41*s,2,3,Gold,.6f);
        }
        if(mode==Mode.Title){
            TitleMark(x+272,mid-392);
            MenuButtons(home);
            MuseumLink();
            ui.Label("W / S    Навигация      •      Enter    Выбор",x+34,h-61,20,Sub,.94f);
        }else{
            ui.Medallion(x+79,mid-374,42,Chapter.Level,accent,shine,.19f);
            ui.Label("ПАУЗА",x+29,mid-246,81,White,1,1,0,6,true,true);
            ui.Tint(x+30,mid-211,473,1.5f,Gold,Gold,.9f,0,true);
            MenuButtons(escape);
            ui.Label("F2    Фоторежим      •      H    Интерфейс в бою",x+34,h-99,19,Sub,.94f);
            ui.Label("В бою     V    Скорость ×1 / ×0,4      •      Удержать V 0,35 с    След удара",x+34,h-61,19,Warm,.96f);
        }
        float right=w-78;
        ui.Halo(right-125,h-94,429,137,Soot,.77f);
        ui.Label(chapterNos[levelIndex],right,h-115,18,Gold,1,0,1,3.6f);
        ui.Label(Chapter.Place,right,h-65,39,White,.97f,1,1,1);
        ui.Tint(right,h-44,-330,1.5f,Gold,Gold,.76f,0,true);
        ui.Jewel(right,h-44,4,4,Gold);
    }
    void Pane(string name){
        float w=ui.W,h=ui.H,c=w/2,y=h*.5f;
        ui.Box(0,0,w,h,0x03070b,.736f);
        ui.Metal(c-678,y-500,1356,1000,0x101419,.935f);
        ui.Tint(c-675,y-498,1350,302,0x281b1a,Soot,.43f,0);
        ui.Tint(c-675,y+242,1350,256,Soot,Soot,0,.82f);
        ui.Frame(c-678,y-500,1356,1000,Brass,.41f,1.5f);
        ui.Corners(c-666,y-488,1332,976);
        ui.Halo(c,y-382,487,192,0xa44723,.12f);
        ui.Label(name,c,y-382,61,White,1,1,.5f,3.4f,true,true);
        ui.Filigree(c,y-340,945);
    }
    void Options(){
        Pane("НАСТРОЙКИ");
        MenuBounds(out float x,out float y,out float w,out float step,out int n);
        for(int i=0;i<n;i++){
            float v=y+step*i;
            bool on=i==selection;
            if(on){
                ui.Tint(x,v-24,w,48,0xb04723,0xba7b45,.28f,.061f,true);
                ui.Gem(x+11,v,4,6);
            }
            ui.Label(settings[i],x+34,v+8,23,on?Warm:White,.97f);
            if(i==BackOption)continue;
            if(i<6){
                float bar=x+w-444;
                ui.Box(bar,v-2,218,5,0x53463c);
                ui.Tint(bar,v-2,218*Option(i),5,Gold,Ember,1,.8f,true);
                ui.Gem(bar+218*Option(i),v,4,7,Brass,Edge);
            }
            if(on){
                ui.Label("<",x+w-193,v+8,21,Gold);
                ui.Label(">",x+w-27,v+8,21,Gold);
            }
            if(i==11||i==12)optionText[i]=Value(i);
            ui.Label(optionText[i],x+w-101,v+8,21,on?Warm:Sub,1,0,.5f);
        }
        ui.Rule(ui.W/2,ui.H/2+381,907);
        ui.Label("A / D    Изменить          Esc    Назад",ui.W/2,ui.H/2+433,19,Sub,.92f,0,.5f);
    }
    void Back(){
        float c=ui.W*.5f,b=ui.H*.5f+427;
        bool on=page==Page.Chapters?selection==3:Abs(mouseX-c)<=216&&Abs(mouseY-b)<35;
        ui.Rule(c,b-44,776);
        if(on)ui.Halo(c,b,225,48,Ember,.17f);
        ui.Label(mapPause?"Esc    Вернуться в бой":"Esc    Назад",c,b+7,22,on?Warm:White,1,0,.5f,.5f);
    }
    void Chapters(){
        Pane("БОССЫ    /    КРУГ "+(pcCycle+1)+" ИЗ 5");
        float c=ui.W*.5f,y=ui.H*.5f;
        for(int i=0;i<3;i++){
            float x=c+(i-1)*404;
            bool open=i<Chapter.MaxLevel,on=i==selection;
            int color=open?accents[i]:Sub,tip=open?lights[i]:Sub;
            float life=on?.74f+.22f*Sin(clock*2.7f):.17f;
            ui.Metal(x-190,y-268,380,519,0x080a0e);
            ui.Tint(x-190,y-268,380,519,color,Soot,on?.147f:.051f,0);
            ui.Frame(x-190,y-268,380,519,on?Gold:Brass,on?.87f:.5f,1.6f);
            ui.Corners(x-181,y-259,362,501,on?Gold:Sub,on?1:.36f);
            ui.fade=open?1:on?.75f:.55f;
            ui.Label(chapterNos[i],x,y-203,17,open?Gold:Sub,1,0,.5f,3);
            ui.Halo(x,y-85,159,153,color,.19f*life);
            ui.Medallion(x,y-85,60,i+1,color,tip,life);
            float font=Min(36,326/Max(1,ui.Width(places[i],36,1))*36);
            ui.Label(places[i],x,y+36,font,White,1,1,.5f);
            ui.Label(Chapter.Enemy(i+1,pcCycle),x,y+80,21,tip,.96f,0,.5f,.72f);
            ui.Rule(x,y+121,246,on?Gold:Brass);
            ui.fade=1;
            string state=open?on?"Начать бой":"Открыто":i==1?"Победите Морока":"Победите Измора";
            if(on)ui.Halo(x,y+179,165,52,open?color:Ruby,open?.17f:.19f*Clamp01(lockedNote));
            bool record=open&&Chapter.Cleared(i+1,pcCycle);
            ui.Label(state,x,y+(record?170:186),21,open?Warm:on&&lockedNote>0?0xff8968:Sub,1,0,.5f);
            if(record)ui.Label("Побеждён",x,y+207,18,Sub,1,0,.5f);
        }
        ui.Label("A / D    Босс      •      W / S или колесо    Круг      •      Enter    В бой",c,y+329,19,Sub,1,0,.5f);
        Back();
    }
    void Result(){
        float w=ui.W,h=ui.H,c=w/2;
        float show=S(1.23f,2.14f,ResultAge);
        float y=h*.5f-102+20*(1-show);
        if(show<=0)return;
        if(won){
            if(reportValues==null)return;
            ui.fade=show;
            ui.Tint(0,0,w,h,0x05080a,0x040608,.56f,.91f);
            VictoryReport(c,h*.5f,show);
            ui.fade=1;
            return;
        }
        if(firstLine==null){
            firstLine="Попадания    "+hits+"         Оглушения    "+bells+"         Утопленники    "+kills;
            secondLine="Броски меча    "+throws+"         Парирования    "+parries+"         Сильнейший удар    "+RoundToInt(mostDamage);
        }
        ui.fade=show;
        ui.Tint(0,0,w,h,0x05080a,0x040608,.32f,.89f);
        ui.Tint(0,h*.53f,w,h*.48f,0x030507,0x050608,0,.53f);
        int color=0xf28a76;
        ui.Halo(c,y-98,715,314,0xb82017,.19f);
        ui.Medallion(c,y-176,45,Chapter.Level,Ruby,0xff9f86,.67f);
        ui.Label(chapterNos[levelIndex],c,y-81,18,color,1,0,.5f,4);
        const string title="ВЫ ПАЛИ";
        float size=Min(86,86*(w*.81f)/Max(1,ui.Width(title,86,1,4)));
        ui.Label(title,c,y+12,size,color,1,1,.5f,4,true,true);
        ui.Filigree(c,y+54,857,color);
        ui.Label(firstLine,c,y+113,22,White,.95f,0,.5f);
        ui.Label(secondLine,c,y+156,19,Sub,1,0,.5f);
        MenuButtons(outcome,true);
        ui.fade=1;
    }
}



