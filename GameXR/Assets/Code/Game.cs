using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    Nave room;
    float clock;
    Knight knight;
    Morok beast;
    bool starts,uiVisible=true;
    int sim;
    string trial,view;
    partial void Setup(){
        trial=Arg("trial");view=Arg("view");
        studyStride=test&&Arg("study")=="1";
        Fresco.time=Fresco.dark=Fresco.thunder=Fresco.impact=Fresco.injury=Fresco.blur=0;
        Fresco.fireball=Fresco.flame=Fresco.edgelight=Vector4.zero;
        Fresco.still=false;Fresco.aperture=0;
        System.Array.Clear(Fresco.waves,0,Fresco.waves.Length);
        System.Array.Clear(Fresco.feet,0,Fresco.feet.Length);
        WoundLedger.Reset();
        room=new Nave();
        room.Lights();
        OpenReliquary();
        knight=new Knight();
        beast=new Morok();
        knight.Animate(h,.02f);
        Weather(0);
        beast.Animate(m,.02f);
        DefineZones();
        InitMatter();
        InitCemetery();
        PrepareArteries();
        InitArt();
        InitSound();
        Preview();
        mode=Mode.Title;
        CursorMode(false);
        InitScreen();
        if(test&&trial!=""){
            god=Arg("god","1")=="1";BeginPlay();Preset(trial);
        }
        if(test){ReadSlate();TimeSlate();}
        if(galleryPage>=0){
            int slot=galleryPage;galleryPage=-1;
            CabinetOpen(slot);
        }
        if(test&&int.TryParse(Arg("cabinet"),out int sample)){
            CabinetOpen(sample);
            if(Arg("detail")=="1")CabinetZoom();
            if(Arg("turn")=="1")exhibitTurn=true;
        }
        Debug.Log("CHIME Arena ready "+Time.realtimeSinceStartup);
    }
    void Preview(){
        eye.transform.SetPositionAndRotation(V(1.13f,1.30f,-12.02f),Q(-.13f,.64f));
        if(view=="face")eye.transform.SetPositionAndRotation(V(.67f,1.57f,-6.43f),Q(8,207));
        if(view=="armor")eye.transform.SetPositionAndRotation(V(1.13f,1.52f,-9.6f),Q(5,-40));
        if(view=="boss")eye.transform.SetPositionAndRotation(V(1.3f,1.95f,-3.76f),Q(-4.5f,0));
        if(view=="wing")eye.transform.SetPositionAndRotation(V(9.8f,2.1f,-4f),Q(-4.6f,-52));
    }
    float entry,entryFov;
    Vector3 entryPoint;
    Quaternion entryRot;
    void BeginPlay(){
        if(!VrActive&&(!test||trial=="intro")&&mode==Mode.Title){
            if(trial=="intro")TitleTick(0);
            entryPoint=eye.transform.position;entryRot=eye.transform.rotation;
            entryFov=eye.fieldOfView;entry=1;
        }
        mode=Mode.Play;elapsed=0;starts=true;
        if(VrActive)VrEnterArena();
        CursorMode(true);Cue(Sound.Open,Me);
        if(hints)Say(Chapter.Variant>0?Chapter.BossName+" ждёт в зале":Chapter.Level==1?"Морок ждёт у алтаря":Chapter.Level==2?"Измор поднимается из ледяного склепа":"Хищник пробудился",2.48f);
        prevHilt=knight.RH;prevTip=knight.Tip;
    }
    void Restart(){
        SceneManager.LoadScene(0);
    }
    void Pause(bool pause){
        CancelFocusKey();
        mode=pause?Mode.Pause:Mode.Play;
        CursorMode(!pause);
    }
    void OnApplicationFocus(bool active){
        if(VrActive)return;
        if(test)return;
        if(!active)CancelFocusKey();
        if(!active&&cabinet)CabinetClose();
        if(!active&&inspecting)EndInspection();
        if(!active&&mode==Mode.Play)Pause(true);
        if(active&&(mode==Mode.Play||mode==Mode.Photo))CursorMode(true);
    }
    void OnApplicationQuit(){
        if(VrActive)VrQuit();
        if(!test)CursorMode(false);
    }
    bool framePair;
    void Update(){
        if(!booted||freezeSimulation)return;
        if(VrActive){VrFrame();return;}
        float real=Min(Time.unscaledDeltaTime,.048f);
        if(test&&!liveWindow)real=1/60f;
        if(!test&&Input.GetKeyDown(KeyCode.F8)){
            framePair=!framePair;PlayerPrefs.SetInt("PC.FramePair",framePair?1:0);PlayerPrefs.Save();
            Say(framePair?"Генерация кадров   x2":"Генерация кадров выключена",2);
        }
        clock+=real;
        if(crossing){finalPass.Schedule(false);PassArch(real);return;}
        if(arrival>0)FromArch(real);
        if(CabinetControl(real))return;
        if(ScarInputs(real)){SoundTick(real);return;}
        bool playing=mode==Mode.Play;
        ViewUI(real);
        bool paired=framePair&&mode==Mode.Play&&!crossing&&!finishing;
        finalPass.Schedule(paired);
        if(!test){
            int limit=paired&&frameCap>0?frameCap*2:frameCap;
            if(Application.targetFrameRate!=limit)Application.targetFrameRate=limit;
        }
        if(crossing)return;
        if(!test||liveWindow)finalPass.Resize(renderScales[scaleIndex]);
        SoundTick(real);
        if(mode==Mode.Title){
            if(!test||view=="menu")TitleTick(real);
            Fresco.Tick(real);room.Lights();
            knight.Animate(h,real);
            beast.Animate(m,real);ActorLight();RefreshZones();
            MatterTick(real);
            SpecialTick(real);
            if(test)FrameSlate();

            return;
        }
        if(!test){
            if(mode==Mode.Play&&Input.GetKeyDown(KeyCode.H))uiVisible=!uiVisible;
        }
        if(mode==Mode.Photo||mode==Mode.Pause)return;
        Command k=mode!=Mode.Play||!playing?default:test?Simulate(trial):Command.Read();
        DoTick(k,real);
    }
    float resultHold;
    float ResultAge=>won?pauseTime-resultHold:pauseTime;
    void DoTick(Command k,float real){
        sim++;
        if(Outcome)pauseTime+=real;
        if(!won)resultHold=0;
        else if(finishing)resultHold=Max(0,pauseTime-.95f);
        if(finishing)finishTime+=real;
        if(entry>0){
            float amount=k.aim||k.attack||k.shot||k.dodge?3.14f:k.move.sqrMagnitude>.12f?1.87f:.935f;
            entry=Max(0,entry-real*amount);
        }
        if(test)PresentFocusKey();
        float dt=FocusStep(real);
        slow-=real;hitStop-=real;
        Countdown(dt);
        Fresco.Tick(dt);
        WoundLedger.Tick(dt);
        if(VrActive)VrFacing(k);else Look(k,real);
        room.Lights();
        BossMove(dt);ActorLight();
        Walkers(dt);
        RefreshZones();
        if(mode==Mode.Play&&k.perform&&!executeReady&&!finishing)InitiateMortal();
        if(mode==Mode.Play)Handle(k,dt);
        if(hp>0||act==Act.Death)TickActions(dt);
        if(condemned!=null&&act==Act.Finisher&&h.u>=1)EndMortal();
        if(VrActive)VrAfterAction(real);
        if(!won&&hp>0)Flight(dt);
        if(won&&act!=Act.Finisher&&act!=Act.Rest&&h.u>=.99f)Begin(Act.Rest,1);
        if(won&&act==Act.Finisher&&h.u==1){finishing=false;Begin(Act.Rest,1);}
        FinalCutTick(dt);
        ArterialTick(dt);
        if(Chapter.Variant>0)CrownMagicTick(dt);
        MatterTick(dt);
        SpecialTick(dt);
        if(!VrActive)CameraFollow(real);
        Weather(dt);
        if(won&&arch)LightArch(S(.5f,2.4f,pauseTime));
        if(test&&!VrActive)ReviewFrame();
        if(studyStride)ShowStride();
    }
    // Orbs in the crypt throw cyan light on the hands and face, even when paused.
    static readonly int OrbLeft=Shader.PropertyToID("_SconceA"),OrbRight=Shader.PropertyToID("_SconceB");
    void ActorLight(){
        if(Chapter.Level!=2)return;
        Vector4 a=beast.Claw(0),b=beast.Claw(1);
        a.w=b.w=(.71f+.084f*Sin(clock*5.31f))*(m.open?1.52f:1f);
        Shader.SetGlobalVector(OrbLeft,a);Shader.SetGlobalVector(OrbRight,b);
    }
    partial void TitleTick(float dt);
    partial void Preset(string key);
}

















