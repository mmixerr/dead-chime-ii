using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;
using static R;

// This is a second view of the current level. No extra scene, mesh, texture
// or baked character photographs are allocated when the player opens it.
public sealed partial class Chime
{
    static int galleryPage=-1;
    bool cabinet, exhibitUI, exhibitTurn, exhibitDetail;
    int sampleId;
    float sampleYaw,samplePitch,sampleFov,sampleDist,sampleZoom,samplePan,sampleTime,exhibitNear;
    string sampleName,sampleClass,sampleLineA,sampleLineB,sampleNumber;
    Walker sampleMob;
    readonly BeastPose exhibitBoss=new BeastPose();
    readonly Performance exhibitHero=new Performance();
    const int entries=8;
    Vector3 sampleCenter;
    Quaternion initialSword,initialGun;
    Vector3 initialGrip,initialBarrel;
    bool HotExhibit(float x,float y)=>x>LeftRail+10&&x<LeftRail+445&&Abs(y-(ui.H-124))<29;
    void MuseumLink(){
        float x=LeftRail+39,y=ui.H-124;
        bool hot=HotExhibit(mouseX,mouseY);
        if(hot)ui.Tint(x-38,y-27,362,54,0x82190d,0x540f09,.83f,0,true);
        ui.Gem(x+7,y-1,5,10,hot?0xe5a863:0x9b2215,0xffca74);
        ui.Label("F3     Галерея моделей",x+27,y+9,24,hot?White:Warm,1,0,0,.7f);
    }
    void CabinetOpen(int id){
        if(cabinet||mode!=Mode.Title)return;
        cabinet=true;exhibitUI=true;exhibitTurn=false;
        CursorMode(true);exhibitNear=eye.nearClipPlane;
        eye.nearClipPlane=.032f;
        initialSword=knight.sword.rotation;initialGrip=knight.sword.position;
        initialGun=knight.gun.rotation;initialBarrel=knight.gun.position;
        finalPass.drawUI=CabinetPanel;
        SoundAt(Sound.UI,Me,.72f);
        Exhibit(id);
    }
    void ReturnExhibit(){
        if(sampleMob!=null){
            sampleMob.live=false;
            sampleMob.root.gameObject.SetActive(false);
            if(6+sampleMob.id<Fresco.feet.Length)Fresco.feet[6+sampleMob.id]=Vector4.zero;
            sampleMob=null;
        }
        knight.motion.gameObject.SetActive(true);
        knight.sword.gameObject.SetActive(true);
        knight.gun.gameObject.SetActive(true);
        knight.sword.SetPositionAndRotation(initialGrip,initialSword);
        knight.gun.SetPositionAndRotation(initialBarrel,initialGun);
        beast.root.gameObject.SetActive(true);
    }
    void CabinetClose(){
        if(!cabinet)return;
        ReturnExhibit();cabinet=false;
        eye.nearClipPlane=exhibitNear;
        finalPass.drawUI=Display;
        CursorMode(false);
        knight.Animate(h,.025f);beast.Animate(m,.025f);RefreshZones();ActorLight();
        TitleTick(0);
        SoundAt(Sound.UI,Me,.72f);
    }
    void Exhibit(int id){
        ReturnExhibit();
        sampleId=id=(id+entries)%entries;
        sampleTime=0;exhibitDetail=false;
        sampleNumber="0"+(id+1)+"     /     08";
        bool armor=id<=1;
        knight.motion.gameObject.SetActive(armor);
        knight.sword.gameObject.SetActive(armor||id==2);
        knight.gun.gameObject.SetActive(armor||id==3);
        beast.root.gameObject.SetActive(id==7);
        switch(id){
            case 0:
                sampleName="Рыцарь";sampleClass="ЧЁРНЫЕ ЛАТЫ";
                sampleLineA="Подними взгляд к забралу. Поверни";
                sampleLineB="камеру, чтобы рассмотреть плащ.";break;
            case 1:
                sampleName="Хват";sampleClass="ДВУРУЧНАЯ СТОЙКА";
                sampleLineA="Правая рука у гарды задаёт ход.";
                sampleLineB="Левая у навершия меняет направление.";break;
            case 2:
                sampleName="Двуручник";sampleClass="СТАЛЬ    •    3,10 М";
                sampleLineA="Зажми ПКМ и нажми ЛКМ для броска.";
                sampleLineB="Клавиша F вернёт меч в руку.";break;
            case 3:
                sampleName="Дробовик";sampleClass="ВОСЕМЬ ПАТРОНОВ";
                sampleLineA="Выстрели в открытое слабое место,";
                sampleLineB="пока враг готовит удар.";break;
            case 4:
                sampleName="Монах";sampleClass="УТОПЛЕННИК    I";
                sampleLineA="Даже потеряв опору, он может";
                sampleLineB="продолжить преследование.";break;
            case 5:
                sampleName="Певчий";sampleClass="УТОПЛЕННИК    II";
                sampleLineA="Следи за руками. Сделай рывок";
                sampleLineB="в сторону в начале замаха.";break;
            case 6:
                sampleName="Страж";sampleClass="УТОПЛЕННИК    III";
                sampleLineA="Пропусти его мимо себя и отзови";
                sampleLineB="меч через всю группу.";break;
            default:
                sampleName=Chapter.BossName;sampleClass="ХОЗЯИН ЗАЛА";
                sampleLineA=Chapter.Level==1?"Выстрел в колокол прервёт звон.":Chapter.Level==2?"Целься в кристалл на груди.":"Следи за открывающимся ядром.";
                sampleLineB="Подойди для удара после оглушения.";break;
        }
        if(id>=4&&id<=6){
            var pick=id==4?"monk":id==5?"cantor":"guard";
            foreach(var w in walkers)if(w.rig.id==pick){
                sampleMob=w;w.Spawn(Me,Me-Z(4));w.spawn=1;w.Pose(.021f);w.Passes(0);break;
            }
        }
        ArrangeExhibit();
        CabinetTick(0);
    }
    void ArrangeExhibit(){
        samplePan=0;
        var id=sampleId;
        sampleYaw=id==0?-17:id==1?Az(-knight.sword.right):id==2?181:id==3?164:id==7?Az(beast.Front)+18:155;
        samplePitch=id==1?-8:id==3?-8:id==7?3:-4;
        sampleFov=id==7?37:33;
        sampleZoom=sampleDist=id==0?4.75f:id==1?1.09f:id==2?4.56f:id==3?1.87f:
            id==7?(Chapter.Level==1?11.2f:Chapter.Level==2?9.8f:9.5f):4.44f;
    }
    void PlaceExhibit(){
        float distance=sampleDist*Lerp(1.265f,1,InverseLerp(1.29f,1.76f,eye.aspect));
        var pivot=sampleCenter+Y(samplePan);
        var outward=Q(samplePitch,sampleYaw)*F;
        if(Physics.Raycast(pivot,outward,out var obstruction,distance+.14f,StageMask,QueryTriggerInteraction.Ignore))
            distance=Min(distance,Max(.2f,obstruction.distance-.16f));
        Vector3 from=pivot+outward*distance;from.y=Max(.092f,from.y);
        float offset=exhibitUI?Atan(.201f*eye.aspect*Tan(sampleFov*Deg2Rad*.5f))*Rad2Deg:0;
        eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(pivot-from,U)*Q(0,-offset));
        eye.fieldOfView=sampleFov;
    }
    void CabinetTick(float dt){
        sampleTime+=dt;
        Fresco.Tick(dt);room.Lights();MatterTick(dt);SpecialTick(dt);
        if(exhibitTurn)sampleYaw-=dt*16;
        sampleDist=Lerp(sampleDist,sampleZoom,Dmp(16,dt));
        if(sampleId==7){
            exhibitBoss.act=Hunt.Watch;
            exhibitBoss.u=Repeat(sampleTime*.147f,1);
            beast.Animate(exhibitBoss,dt);ActorLight();
            sampleCenter=exhibitDetail?beast.face.position:Boss+Y(Chapter.Level==1?2.54f:Chapter.Level==2?2.48f:1.75f);
        }else if(sampleMob!=null){
            sampleMob.life+=dt;sampleMob.Pose(dt);
            sampleCenter=exhibitDetail?sampleMob.skull.position:sampleMob.Pos+Y(1.03f);
        }else if(sampleId==2||sampleId==3){
            var centre=Me+Y(1.46f+.016f*Sin(sampleTime*1.23f));
            var weapon=sampleId==2?knight.sword:knight.gun;
            var angle=sampleId==2?Q(-16,90,exhibitDetail?3:12):Q(-8,90,0);
            weapon.SetPositionAndRotation(centre-angle*Z(sampleId==2?1.122f:.17f),angle);
            sampleCenter=exhibitDetail?weapon.position+angle*Z(sampleId==2?.028f:.14f):centre;
        }else{
            exhibitHero.act=Act.Rest;exhibitHero.forward=knight.Front;exhibitHero.weight=1;
            exhibitHero.u=Repeat(sampleTime*.23f,1);
            knight.Animate(exhibitHero,dt);
            sampleCenter=sampleId==0?(exhibitDetail?knight.Eye:Me+Y(1.04f)):
               (exhibitDetail?knight.Tip-.16f*knight.sword.forward:.5f*(knight.RH+knight.LH));
        }
        PlaceExhibit();
    }
    void CabinetZoom(){
        exhibitDetail=!exhibitDetail;
        float old=sampleDist;
        ArrangeExhibit();
        if(exhibitDetail)sampleZoom=sampleId==7?4.2f:sampleId==1||sampleId==3?.88f:1.16f;
        sampleDist=old;
    }
    bool VisitChapter(int delta){
        if(!cabinet||changing||Chapter.MaxLevel<2)return false;
        int target=1+((Chapter.Level-1+delta+Chapter.MaxLevel)%Chapter.MaxLevel);
        galleryPage=sampleId;
        CabinetClose();changing=true;
        Chapter.Set(target,false);Restart();
        return true;
    }
    bool CabinetControl(float dt){
        if(!cabinet){
            if(mode!=Mode.Title||page!=Page.Home||test)return false;
            if(Input.GetKeyDown(KeyCode.F3)||Input.GetMouseButtonDown(0)&&
              HotExhibit(Input.mousePosition.x/ui.scale,(Screen.height-Input.mousePosition.y)/ui.scale))CabinetOpen(0);
            return cabinet;
        }
        if(!test){
            bool key(KeyCode code)=>Input.GetKeyDown(code);
            if(key(KeyCode.F3)||key(KeyCode.Escape)){CabinetClose();return true;}
            if((key(KeyCode.Q)||key(KeyCode.E))&&VisitChapter(key(KeyCode.Q)?-1:1))return true;
            int d=(key(KeyCode.A)||key(KeyCode.LeftArrow))?-1:(key(KeyCode.D)||key(KeyCode.RightArrow)||key(KeyCode.Tab))?1:0;
            if(d!=0){Exhibit(sampleId+d);SoundAt(Sound.UI,Me,.53f);}
            if(key(KeyCode.R)){exhibitDetail=false;ArrangeExhibit();}
            if(key(KeyCode.H))exhibitUI=!exhibitUI;
            if(key(KeyCode.Space))exhibitTurn=!exhibitTurn;
            if(Input.GetMouseButtonDown(1))CabinetZoom();
            Vector2 delta=Command.ReadMouse()*sensitivity;
            if(delta.sqrMagnitude>.01f)exhibitTurn=false;
            sampleYaw-=delta.x*1.29f;samplePitch=Clamp(samplePitch-delta.y*1.18f,-83,76);
            int pan=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            samplePan=Clamp(samplePan+pan*dt*sampleDist*.372f,-3.3f,4.2f);
            sampleZoom=Clamp(sampleZoom*Exp(-Input.mouseScrollDelta.y*.126f),.27f,14.7f);
            if(key(KeyCode.F11)||key(KeyCode.F12)){photoCaptureFrame=Time.frameCount;Screenshot(key(KeyCode.F11));}
        }
        SoundTick(dt);CabinetTick(dt);
        return true;
    }
    void ReviewMuseum(RenderTexture target){
        noUI=false;
        if(mode!=Mode.Title)throw new System.Exception("gallery expects title");
        void Snap(string label){
            for(int i=0;i<5;i++)Present();
            Dump(target,"-"+label);
        }
        Snap("menu");
        Vector3 p=Me,b=Boss;
        int available=0;
        CabinetOpen(0);
        for(int i=0;i<entries;i++){
            Exhibit(i);
            for(int j=0;j<20;j++)CabinetTick(.016667f);
            Snap("m"+i);
            if(i>=4&&i<7&&sampleMob!=null&&sampleMob.visible)available++;
            CabinetZoom();
            for(int j=0;j<30;j++)CabinetTick(.016667f);
            Snap("d"+i);
        }
        CabinetClose();Snap("back");
        if(mode!=Mode.Title||cabinet||!knight.motion.gameObject.activeSelf||!beast.root.gameObject.activeSelf||available!=3||Me!=p||Boss!=b)throw new System.Exception("gallery exit");
        foreach(var w in walkers)if(w.live||w.visible)throw new System.Exception("inactive extra");
        BeginPlay();trial="squad";Preset(trial);
        for(int i=0;i<272;i++)DoTick(Simulate(trial),1/60f);
        Snap("play");
        Debug.Log($"AUDIT CABINET ok=True inputs={entries} details={entries} restored={available} at={Chapter.Level}");
    }
    void CabinetPanel(RenderTexture dest){
        if(!exhibitUI||noUI||photoCaptureFrame==Time.frameCount)return;
        ui.Begin(dest?dest.width:Screen.width,dest?dest.height:Screen.height);
        float w=ui.W,h=ui.H,x=Max(64,ui.W*.053f);
        ui.Tint(0,0,x+672,h,0x040608,0x06080b,.96f,0,true);
        ui.Tint(0,0,x+588,h,0x060306,0x060204,.84f,0,true);
        ui.Tint(0,0,x+540,h,0x060306,0x060204,.61f,0,true);
        ui.Tint(0,h-158,w,158,0x030304,0x030304,0,.95f);
        ui.Gem(x+5,95,8,15,0x9b2215,0xffbe6a);
        ui.Label("ГАЛЕРЕЯ",x+35,104,23,Gold,1,0,0,4);
        ui.Label(sampleNumber,x+232,104,22,White,.92f,0,0,1.2f);
        if(Chapter.MaxLevel>1)ui.Label("Q / E      "+Chapter.Place,w-83,104,23,Warm,1,0,1,.6f);
        else ui.Label("Затопленный собор",w-83,104,23,Warm,1,0,1,.6f);
        float cy=h*.5f;
        ui.Label(sampleClass,x,cy-113,20,Gold,1,0,0,2.1f);
        float size=Min(76,440/Max(1,ui.Width(sampleName,76,1,1.24f))*76);
        ui.Label(sampleName,x-3,cy-23,size,White,1,1,0,1.24f,true,true);
        ui.Rule(x,cy+18,365);
        ui.Label(sampleLineA,x,cy+74,22,White,.98f);
        ui.Label(sampleLineB,x,cy+107,22,White,.98f);
        for(int i=0;i<entries;i++){
            float r=i==sampleId?8:4;
            if(i==sampleId)ui.Gem(x+7+i*42,cy+198,r,r*1.75f,0x88220c,0xffbd63);
            else ui.Jewel(x+7+i*42,cy+198,r,r*1.51f,Gold,.76f);
        }
        const string legend="A / D    Модель      Мышь    Поворот      W / S    Высота      Колесо    Зум      ПКМ    Деталь      Пробел    Обзор      H    Скрыть      F11    4К      Esc    Назад";
        ui.Label(legend,w*.5f,h-54,20*Min(1,(w-90)/ui.Width(legend,20,0,.07f)),White,1,0,.5f,.07f);
        ui.Flush(dest);
    }
}


