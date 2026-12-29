using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    struct ScoreNote{
        public Vector3 point;
        public float life;
        public string text;
        public bool bright;
    }
    ScoreNote[] points=new ScoreNote[8];
    int nextNote;
    partial void Indicate(int score,Vector3 p,bool critical){
        CountWeaponWound(p);
        if(!numbers)return;
        points[nextNote]=new ScoreNote{point=p,life=gameTime,text=score.ToString(),bright=critical};
        nextNote=(nextNote+1)%points.Length;
    }
    float lastLife=Full,lastBossLife=Health,hurtHold,enemyHold,damageFlash,enemyFlash,shotFlash,refillFlash;
    int seenShots=8;
    static readonly string[] shellCount={"0","1","2","3","4","5","6","7","8"};
    static readonly string[] approach={"Подойдите к Мороку","Подойдите к Измору","Подойдите к Хищнику"};
    const float ScarHintLifetime=4.8f;
    float scarHintAge;
    bool HasInspectableStrike{
        get{
            // Same eligibility as StartInspection, without pruning the gallery while drawing.
            for(int i=strikes.Count-1;i>=0;i--)if(strikes[i].Active)return true;
            return false;
        }
    }
    void TickScarHint(float dt){
        if(scarHintAge>=ScarHintLifetime)return;
        if(beforeInspection==Mode.Play){scarHintAge=ScarHintLifetime;return;}
        if(hints&&uiVisible&&!noUI&&!finishing&&HasInspectableStrike)scarHintAge+=dt;
    }
    void TickGauges(float dt){
        TickScarHint(dt);
        damageFlash=Max(0,damageFlash-dt*2.7f);
        enemyFlash=Max(0,enemyFlash-dt*4.9f);
        shotFlash=Max(0,shotFlash-dt*5);
        refillFlash=Max(0,refillFlash-dt*3);
        if(hp<lastLife){
            damageFlash=Min(1,.38f+(lastLife-hp)/Full*3.1f);
            hurtHold=.24f;
        }
        if(bhp<lastBossLife){
            enemyFlash=Min(1,.36f+(lastBossLife-bhp)/Health*8.6f);
            enemyHold=.17f;
        }
        if(shots<seenShots)shotFlash=1;
        else if(shots>seenShots)refillFlash=1;
        seenShots=shots;lastLife=hp;lastBossLife=bhp;
        // Hold the amber edge for a beat, then catch up even through a combo.
        hurtHold-=dt;enemyHold-=dt;
        if(trailHp<hp)trailHp=hp;
        else if(hurtHold<=0)trailHp=MoveTowards(trailHp,hp,dt*Max(17,(trailHp-hp)*5.3f));
        if(shadowLife<bhp)shadowLife=bhp;
        else if(enemyHold<=0)shadowLife=MoveTowards(shadowLife,bhp,dt*Max(Health*.049f,(shadowLife-bhp)*4.7f));
    }
    void Bar(float x,float y,float width,float height,float percent,float previous,int high,int low,float heat=0,int divisions=0){
        float w=width*Clamp01(percent);
        ui.Box(x-6,y-6,width+12,height+12,0x030304,.95f);
        ui.Metal(x-5,y-5,width+10,height+10,0x443832);
        ui.Tint(x-4,y-5,width+8,1.55f,Gold,Brass,.89f,.52f,true);
        ui.Tint(x-4,y+height+3,width+8,1.3f,Brass,Gold,.52f,.81f,true);
        ui.Box(x-2,y-2,width+4,height+4,Soot);
        ui.Metal(x,y,width,height,0x211218);
        float catchup=width*Clamp01(previous);
        if(catchup>w){
            ui.Tint(x+w,y,catchup-w,height,Edge,Ember,.92f,.63f);
            ui.Box(x+catchup-1,y,1.7f,height,Edge,.86f);
        }
        if(w>.1f){
            ui.Tint(x,y,w,height,high,low,1,1);
            ui.Tint(x,y,w,height*.46f,0xffd49a,high,.31f,0);
            ui.Box(x,y+height-1.6f,w,1.6f,high,.64f);
            ui.Tint(x+w,y,-Min(49,w),height,Edge,Ember,.15f+.51f*heat,0,true);
            ui.Box(x+w-1,y,1.78f,height,0xffe6c6,.815f);
            if(heat>0)ui.Halo(x+w,y+height*.5f,61,36,Ember,.41f*heat);
        }
        for(int i=1;i<divisions;i++){
            float mark=x+width*i/divisions;
            ui.Box(mark-.8f,y,1.6f,height,Soot,.53f);
            ui.Tri(mark-3,y-3,mark+3,y-3,mark,y+3,Gold);
        }
    }
    void HurtEdges(){
        float danger=S(.32f,.048f,hp/Full),hit=damageFlash*damageFlash;
        float pulse=.51f+.45f*Cos(clock*5.36f)+.04f*Sin(clock*10.72f);
        float intensity=.49f*hit+danger*(.048f+.133f*pulse);
        if(intensity<.004f)return;
        float w=ui.W,h=ui.H;
        foreach(int s in Both){
            float x=s==1?0:w,y=s==1?0:h;
            ui.Tint(x,0,s*(127+141*hit),h,0xaf0712,0x470912,intensity,0,true);
            ui.Tint(0,y,w,s*(66+51*hit),0xb50c15,0x640915,intensity*.84f,0);
            ui.Halo(x,h*.48f,121,681,0xf5271c,hit*.17f);
        }
    }
    void Shell(float x,float y,bool full,float refill){
        int rim=full?Warm:0x9c8c79;
        ui.Box(x-1,y-2,15,28,Soot,.91f);
        ui.Frame(x,y,13,22,rim,full?.91f:.63f,1.5f);
        ui.Tint(x+2,y+2,9,16,0xef8836,0x92241a,full?1:refill,full?1:refill,true);
        ui.Box(x+2,y+1,2.1f,16,Edge,full?.61f:.5f*refill);
        ui.Box(x-1,y+17,15,5.2f,rim,full?1:.56f);
        ui.Box(x-2,y+24,17,1.6f,rim,full?1:.52f);
    }
    void PlayerGauge(){
        float x=90,y=81;
        float fury=raging?boost/RageSpan:wrath*.01f;
        bool ready=wrath>=99&&hand;
        float flare=raging||ready?.7f+.27f*Cos(clock*6.38f):0;
        ui.Corner(0,943,398,Soot,.79f);
        ui.Halo(x+142,y,412,118,Soot,.62f);
        if(damageFlash>0)ui.Halo(x+175,y-7,402,90,Ruby,damageFlash*.43f);
        Bar(x+31,y-16,307,15,hp/Full,trailHp/Full,0xea3935,0x730d19,damageFlash,4);
        Bar(x+32,y+12,250,6,fury,fury,0xffdd82,0xdf6516,flare);
        ui.Finial(x+342,y-8,43,9);
        ui.Gem(x+343,y-8,4,6);
        ui.Finial(x+286,y+15,29,6);
        ui.Circle(x,y,23,46,Soot,.97f,44);
        ui.Circle(x,y,42,4,0x60432f,1,44);
        ui.Circle(x,y,44,1.5f,Gold,.93f,44);
        ui.Circle(x,y,34,1.7f,Gold,.59f,40);
        ui.Halo(x,y,72,72,ready||raging?Ember:Ruby,.18f+flare*.56f);
        foreach(int s in Both){
            ui.Jewel(x,y+s*42,6,9,Gold);
            ui.Jewel(x,y+s*42,3,5,Brass);
            ui.Finial(x+s*38,y,s*20,5);
        }
        if(hand){
            ui.SwordMark(x,y,1.13f,ready||raging?Warm:White);
            if(act==Act.Wind)ui.Circle(x,y,36,3.8f,Ember,1,44,-PI*.5f,Tau*Clamp01(h.weight));
        }else{
            ui.SwordMark(x,y,.76f,Sub);
            ui.Circle(x,y,33,3.2f,Warm,1,29,clock*5.2f,armedCall?Tau*Clamp01(callCharge/.32f):PI*.82f);
        }
        float row=y+43,left=x+41;
        for(int i=0;i<8;i++){
            float sx=left+i*22+(i>=4?6:0);
            bool full=i<shots;
            float fill=act==Act.Reload?S(i/8f,(i+1f)/8f,h.u/.691f):0;
            Shell(sx,row,full,fill*.62f);
            if(!full&&i==shots&&shotFlash>0)ui.Halo(sx+6,row+11,34,30,Ember,shotFlash*.82f);
        }
        if(refillFlash>0)ui.Halo(left+86,row+11,177,49,Ember,.29f*refillFlash);
        ui.Label(shellCount[Clamp(shots,0,8)],left+200,row+22,26,shots==0?0xff7350:White);
        ui.Label("/ 8",left+224,row+22,17,Sub);
        if(act==Act.Reload){
            ui.Box(left,row+33,173,2.7f,Brass);
            ui.Box(left,row+33,173*Clamp01(h.u/.691f),2.7f,Warm);
        }else if(shots==0&&hints)ui.Label("R",left+268,row+22,20,Warm);
        if(raging||ready||!hand)ui.Halo(left+112,y+102,318,51,Soot,.77f);
        if(raging||ready)
            ui.Label(raging?"СУД ПОЛУНОЧИ":"X    СУД ПОЛУНОЧИ",left,y+109,17,Warm,1,0,0,1.7f);
        if(!hand){
            string state=blade==Blade.Coming?"Меч возвращается":armedCall?"Вырвать меч":
                blade==Blade.Flesh?"Меч в ране":blade==Blade.Cast?"Меч в полёте":"Меч застрял";
            float label=y+(raging?143:109);
            ui.Label(state,left,label,20,White);
            if(hints&&blade!=Blade.Coming&&!armedCall)
                ui.Label(blade==Blade.Flesh?"F    Удержать":"F    Вернуть",left+181,label,18,Warm);
            if(armedCall)ui.Box(left,label+8,149*Clamp01(callCharge/.32f),3,Gold);
        }
    }
    void BossGauge(){
        float w=ui.W,c=w*.5f,by=ui.H-78;
        float width=Min(884,w*.51f),l=c-width*.5f,r=c+width*.5f;
        bool open=m.open,stunned=m.act==Hunt.Stun;
        float shineTime=open?.73f+.22f*Sin(clock*9.2f):stunned?.33f:0;
        ui.Tint(0,ui.H-177,w,177,Soot,Soot,0,.68f);
        ui.Halo(c,by,width*.83f,138,Soot,.77f);
        if(open)ui.Halo(c,by+10,width*.77f,91,accent,.19f*shineTime);
        int high=second?0xe4512c:0xc83634;
        int low=second?0x9d1315:0x660d18;
        if(levelIndex==1){high=second?0x82e0ff:0x579fce;low=second?0x2366a1:0x253c63;}
        else if(levelIndex==2){high=second?0xff6340:0xc93241;low=second?0x9a1d10:0x531126;}
        Bar(l,by,width,12,bhp/Health,shadowLife/Health,high,low,enemyFlash,5);
        foreach(int s in Both){
            float tip=c+s*(width*.5f+28);
            ui.Finial(tip+27*s,by+6,s*60,7);
            ui.Finial(tip+s*19,by-6,s*34,3.8f,Gold,.64f);
            ui.Finial(tip+s*19,by+18,s*34,3.8f,Gold,.64f);
        }
        ui.Medallion(l-28,by+6,30,Chapter.Level,open?accent:Gold,open?shine:Edge,shineTime);
        if(open){
            ui.Halo(l-28,by+6,88,88,accent,.36f*shineTime);
            ui.Circle(l-28,by+6,37,2,shine,.83f,40);
        }
        ui.Circle(r+28,by+6,15,30,Soot,.97f);
        ui.Circle(r+28,by+6,29,2.1f,Gold,.91f);
        ui.Circle(r+28,by+6,24,1.3f,Brass);
        if(second)ui.Halo(r+28,by+6,52,54,accent,.33f);
        ui.Label(second?"II":"I",r+28,by+16,31,second?shine:Edge,1,1,.5f);
        float titleEdge=ui.Width(bossCaps,35,1,3.2f)*.5f+23;
        ui.Label(bossCaps,c,by-23,35,White,1,1,.5f,3.2f,true,true);
        foreach(int s in Both){
            ui.Jewel(c+s*titleEdge,by-34,4,5,Gold);
            ui.Tint(c+s*(titleEdge+11),by-34,s*108,1.43f,Gold,Gold,.81f,0,true);
        }
        string state=executeReady?"ПОВЕРЖЕН":stunned?"ОГЛУШЁН":open?openText:coveredText;
        ui.Halo(c,by+44,358,48,Soot,.61f);
        ui.Label(state,c,by+50,18,open||stunned?shine:Sub,open||stunned?1:.94f,0,.5f,1.8f);
        if(executeReady){
            ui.Halo(c,by-115,338,68,Soot,.91f);
            ui.Label(Range<5.3f?"E    Добить":approach[levelIndex],c,by-106,29,Warm,1,0,.5f);
            ui.Rule(c,by-82,244);
        }else if(CanCleave()){
            ui.Halo(c,by-114,426,65,Soot,.95f);
            ui.Label("E    Рассечь",c,by-105,29,Warm,1,0,.5f);
            ui.Rule(c,by-82,205);
        }else if(noticeTime>0&&!string.IsNullOrEmpty(notice)){
            float a=Clamp01(noticeTime*2.9f);
            float nx=ui.Width(notice,28,1,.77f)*.5f+6;
            ui.Box(c-nx,by-129,2*nx,53,Soot,.73f*a);
            foreach(int s in Both)ui.Tint(c+s*nx,by-129,s*74,53,Soot,Soot,.73f*a,0,true);
            ui.Label(notice,c,by-94,28,Warm,a,1,.5f,.77f);
        }
    }
    void Reticle(){
        float x=ui.W*.5f,y=ui.H*.5f,a=lensAim;
        if(locked){
            var v=eye.WorldToViewportPoint(AimCenter);
            if(v.z<=0)return;
            x=ui.W*v.x;y=ui.H*(1-v.y);
        }
        float hit=Clamp01(feedback/.139f);
        if(!locked&&a<.01f)return;
        float opacity=locked?1:Clamp01(a*2.3f);
        int col=m.open&&locked?shine:White;
        ui.Jewel(x,y,4.9f,4.9f,Soot,.86f*opacity);
        ui.Jewel(x,y,3.02f,3.02f,col,opacity);
        float ring=15.3f+6*a+shotFlash*10+hit*5;
        for(int i=0;i<4;i++){
            float u=i*PI/2-.304f;
            ui.Circle(x,y,ring,3.77f,Soot,.73f*opacity,7,u,.608f);
            ui.Circle(x,y,ring,1.86f,col,.96f*opacity,7,u,.608f);
            if(hit>0&&(locked||a>.05f)){
                float t=u+1.064f,co=Cos(t),si=Sin(t);
                ui.Line(x+9*co,y+9*si,x+21*co,y+21*si,3,Warm,Clamp01(hit*3));
            }
        }
        if(m.open&&locked)ui.Circle(x,y,ring+10,1.77f,shine,.811f+.162f*Cos(clock*7.7f));
    }
    void ScarHint(){
        if(!hints||scarHintAge<=0||scarHintAge>=ScarHintLifetime||!HasInspectableStrike)return;
        // Below the chapter heading and both action prompts, including when
        // the first wound arrives long after the tutorial has faded away.
        float rise=S(0,.35f,scarHintAge);
        float a=rise*S(ScarHintLifetime,ScarHintLifetime-.73f,scarHintAge);
        float x=ui.W-61+12*(1-rise),y=207;
        float glow=.24f+.35f*S(1.34f,.23f,scarHintAge);
        float keyX=x-244;
        ui.Tint(x-329,y-35,342,74,Soot,Soot,0,.92f*a,true);
        ui.Tint(x-286,y-35,299,1.5f,Brass,Gold,0,.84f*a,true);
        ui.Tint(x-286,y+39,299,1.5f,Brass,Gold,0,.64f*a,true);
        ui.Halo(keyX,y,62,43,Ember,glow*a);
        ui.Jewel(keyX,y,29,32,Gold,a);
        ui.Jewel(keyX,y,27,30,0x390e10,a);
        ui.Label("V",keyX,y+9,27,Edge,a,1,.5f);
        ui.Label("След удара",x,y-6,27,Warm,a,1,1,.66f);
        ui.Label("Удерживайте V 0,35 с",x,y+22,18,White,.96f*a,0,1);
    }
    void Tips(){
        if(lensAim>.51f||elapsed>=15||m.open||executeReady)return;
        // A single short pair of prompts, then leave the field of view clear.
        float a=S(15,13,elapsed),x=ui.W-61,y=83;
        if(elapsed<3.42f&&!engaged){
            float show=S(.18f,.89f,elapsed)*S(3.42f,2.52f,elapsed);
            float offset=(1-show)*27;
            ui.Corner(ui.W,-753,457,Soot,.89f*show);
            ui.Label(chapterNos[levelIndex],x+offset,y,17,Gold,show,0,1,3.8f);
            ui.Label(Chapter.Place,x+offset,y+51,38,White,show,1,1,.6f);
            ui.Tint(x+offset,y+73,-372,1.42f,Gold,Gold,.91f*show,0,true);
            ui.Jewel(x+offset,y+73,4,5,Gold,show);
            return;
        }
        if(!hints)return;
        string first,secondHint;
        if(elapsed<7){
            first=locked?"Tab    Снять захват":"Tab    Захват цели";
            secondHint="ЛКМ    Удар";
        }else if(elapsed<11){
            first="ПКМ + ЛКМ    Бросить меч";
            secondHint="F    Вернуть меч";
        }else{
            first="Q    Выстрел     •     F1    Справка";
            secondHint=timeFocus?"V    Обычная скорость":"V    Замедлить время";
        }
        ui.Corner(ui.W,-649,359,Soot,.77f*a);
        ui.Label(first,x,y,19,White,.95f*a,0,1);
        ui.Label(secondHint,x,y+34,18,Warm,.95f*a,0,1);
    }
    void TimeEmblem(float x,float y){
        // A steady fill denotes a toggle. Only the falling grain moves.
        ui.Halo(x,y,176,51,Soot,.81f);
        ui.Jewel(x-106,y,22,22,Brass);
        ui.Jewel(x+106,y,22,22,Brass);
        ui.Metal(x-108,y-22,216,44,0x191518,.97f);
        ui.Tint(x-107,y-20,214,40,0x49170e,Soot,.78f,.81f,true);
        foreach(int s in Both){
            ui.Tint(x-108,y+s*21-1,216,2,Gold,Brass,.97f,.92f,true);
            ui.Jewel(x+s*109,y,7,9,Soot);
            ui.Jewel(x+s*109,y,4,6,Gold);
        }
        float h=x-81;
        ui.Halo(h,y,33,27,Ember,.25f);
        foreach(int s in Both){
            float rim=y+s*15;
            ui.Line(h-13,rim,h+13,rim,3,Gold);
            ui.Line(h-10,rim,h-9,y+s*9,2,Edge);
            ui.Line(h+10,rim,h+9,y+s*9,2,Gold);
            ui.Line(h-9,y+s*9,h,y,2,Edge);
            ui.Line(h+9,y+s*9,h,y,2,Gold);
        }
        ui.Tri(h-6,y-9,h+6,y-9,h,y-2,Ember);
        ui.Tri(h-8,y+13,h+8,y+13,h,y+7,Warm);
        ui.Jewel(h,y+1+6*Repeat(clock*1.45f,1),1.5f,2,White);
        ui.Label("ВРЕМЯ ×0,4",x+19,y+7,22,Edge,1,0,.5f,1.24f);
    }
    void HUD(){
        float w=ui.W,screenH=ui.H;
        if(finishing||Outcome){
            float height=53f*(Outcome?1:S(0,.25f,finishTime));
            ui.Box(0,0,w,height,0x030506);ui.Box(0,screenH-height,w,height,0x030506);
            if(Outcome)Result();
            return;
        }
        HurtEdges();
        PlayerGauge();
        Tips();
        ScarHint();
        BossGauge();
        bool focused=mode==Mode.Play&&timeFocus;
        float badgeY=62;
        if(focused){
            if(locked){
                var target=eye.WorldToViewportPoint(AimCenter);
                // Reserve the entire lock ring, including its shot and hit flashes.
                if(target.z>0&&Abs(target.x-.5f)*w<182&&Abs((1-target.y)*screenH-badgeY)<76)
                    badgeY=220;
            }
            TimeEmblem(w*.5f,badgeY);
        }
        Reticle();
        if(numbers)foreach(var p in points)if(p.text!=null){
            float u=(gameTime-p.life)/.837f;
            if(u>1)continue;
            var v=eye.WorldToViewportPoint(p.point);
            if(v.z<=0)continue;
            float px=v.x*w+38,py=(1-v.y)*screenH-51-u*78;
            if(focused&&Abs(px-w*.5f)<204&&py>badgeY-36&&py<badgeY+57)py=badgeY+57;
            ui.Label(p.text,px,py,p.bright?33:25,p.bright?Warm:White,S(1,.577f,u),0,.5f);
        }
    }
}

