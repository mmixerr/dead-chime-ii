using UnityEngine;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    void Guide(){
        Pane("КАК ИГРАТЬ");
        float c=ui.W*.5f,y=ui.H*.5f;
        int hover=GuideTabAt(mouseX,mouseY);
        for(int i=0;i<guideTabs.Length;i++){
            float span=GuideTabWidth;
            float x=c-590+(i+.5f)*span,left=x-span*.5f+6;
            bool on=i==guideTab;
            if(on||i==hover){
                ui.Tint(left,y-311,span-12,59,Gold,Ember,.03f,on?.18f:.083f);
                ui.Box(left,y-253,span-12,1.8f,Gold,on?1:.52f);
                if(on)ui.Gem(x,y-251,3.8f,5.1f);
            }
            ui.Label(guideTabs[i],x,y-275,22,on?Warm:White,on||i==hover?1:.82f,0,.5f);
        }
        if(guideTab==0)Controls(c,y);
        else if(guideTab==1||guideTab==5)Training(c,y);
        else Bestiary(c,y,guideTab-2);
        ui.Label("A / D    Сменить вкладку      •      Tab    Следующая",c,y+338,18,Sub,.95f,0,.5f);
        Back();
    }
    void Controls(float c,float mid){
        void Binding(int side,int row,string button,string text){
            float x=c-588+side*612,y=mid-192+row*40;
            ui.Label(button,x,y,19,Warm);
            ui.Label(text,x+171,y,20,White,.96f);
            ui.Tint(x,y+15,562,1.31f,Gold,Gold,.175f,.017f,true);
        }
        Binding(0,0,"W A S D","Движение");
        Binding(0,1,"Shift","Бег");
        Binding(0,2,"Пробел","Рывок");
        Binding(0,3,"Пробел × 2","Перекат");
        Binding(0,4,"Ctrl","Блок и парирование");
        Binding(0,5,"Колесо / C","Дистанция камеры / смена плеча");
        Binding(0,6,"СКМ / Tab","Захват цели");
        Binding(0,7,"M / F1","Карта / справка");
        Binding(0,8,"F2","Фоторежим  •  H  Подсказки");
        Binding(0,9,"F11 / F12","Снимок в 4К / снимок экрана");
        Binding(0,10,"H / Esc","Скрыть интерфейс / пауза");
        Binding(0,11,"Нажать V","Скорость ×1 / ×0,4 без лимита");
        Binding(1,0,"ЛКМ","Удар мечом или латной перчаткой");
        Binding(1,1,"Удержать ЛКМ","Тяжёлый удар мечом");
        Binding(1,2,"ПКМ","Прицелиться");
        Binding(1,3,"ПКМ + ЛКМ","Бросить меч");
        Binding(1,4,"F / Боковая 2","Призвать меч");
        Binding(1,5,"Удержать F","Вырвать клинок из раны");
        Binding(1,6,"Q / Боковая 1","Выстрелить");
        Binding(1,7,"R","Перезарядить ружьё");
        Binding(1,8,"X","Суд полуночи при полной ярости");
        Binding(1,9,"E","Рассечь врага / добить босса");
        Binding(1,10,"Мышь","Осмотреться / навести прицел");
        Binding(1,11,"Удержать V","Через 0,35 с — осмотр раны");
        ui.Label("След удара",c-588,mid+300,20,Warm);
        ui.Label("Мышь   Поворот • Колесо  Зум • A/D  Удары • ПКМ  Срез • R  Центр • H  Подсказки • V/Esc  Назад",c+588,mid+300,19,White,.96f,0,1);
    }
    void Training(float c,float mid){
        void Lesson(int n,string number,string title,string step,string effect){
            float x=c-493,y=mid-174+128*n;
            ui.Gem(x-39,y+23,4,7);
            ui.Label(number,x-70,y+31,27,Gold,1,1,1);
            ui.Label(title,x,y,30,Warm,1,1);
            ui.Label(step,x,y+36,21,White);
            ui.Label(effect,x,y+68,20,Sub);
        }
        if(guideTab==5){
            Lesson(0,"I","Точное уклонение",
                "Нажмите пробел перед тяжёлым ударом. Если уйти вовремя, бой на миг замедлится.",
                "Сразу нажмите пробел ещё раз, чтобы продлить рывок перекатом.");
            Lesson(1,"II","Встречный блок",
                "Повернитесь к врагу, отпустите ПКМ и нажмите Ctrl перед самым попаданием.",
                "Парирование тяжёлого удара оглушает босса. Пока он не пришёл в себя, зажмите ЛКМ.");
            Lesson(2,"III","Второй бросок",
                "Нажмите F, зажмите ПКМ и нажмите ЛКМ перед поимкой меча. Рыцарь сразу бросит его снова.",
                "Удерживайте ПКМ до броска. Если цель скрыта плечом рыцаря, смените сторону клавишей C.");
            Lesson(3,"IV","Добивание с призывом",
                "Меч всё ещё во враге? Подойдите к поверженному боссу и нажмите E без клинка в руке.",
                "Рыцарь вернёт меч и начнёт добивание. До поимки не отступайте и не делайте рывок.");
            return;
        }
        Lesson(0,"I","Поймайте ритм",
            "Захватите цель клавишей Tab. Сблизьтесь и трижды нажмите ЛКМ для серии ударов.",
            "Зажмите ЛКМ для тяжёлого удара. Для рывка в сторону нажмите пробел во время замаха врага.");
        Lesson(1,"II","Сорвите атаку",
            "Когда знак у имени босса вспыхнет, цельтесь в открывшееся слабое место и нажмите Q.",
            "Попадание оглушит врага. В ружье восемь патронов. Перезаряжайте его клавишей R.");
        Lesson(2,"III","Верните клинок",
            "Удерживая ПКМ, нажмите ЛКМ для броска. Сместитесь так, чтобы враги встали на пути меча.",
            "Нажмите F для возврата. Если меч застрял во враге, удерживайте F, чтобы вырвать его.");
        Lesson(3,"IV","Завершите бой",
            "Нажмите Ctrl перед самым ударом для парирования. Удары заполняют золотую шкалу ярости.",
            "С полной шкалой и мечом в руке нажмите X. Для добивания подойдите к боссу и нажмите E.");
    }
    void Bestiary(float c,float mid,int i){
        float x=c-362;
        int tint=accents[i],light=lights[i];
        ui.Halo(x,mid,289,312,tint,.1f);
        ui.Medallion(x,mid-66,98,i+1,tint,light,.72f+.13f*Sin(clock*2.7f));
        ui.Label(chapterNos[i],x,mid+103,16,Gold,1,0,.5f,3.3f);
        ui.Label(places[i],x,mid+153,34,White,1,1,.5f);
        ui.Rule(x,mid+186,257);
        ui.Label(weaknesses[i],x,mid+232,24,light,1,0,.5f);
        x=c-98;
        ui.Label(bosses[i],x,mid-139,51,White,1,1);
        ui.Tint(x,mid-108,647,1.56f,Gold,Gold,.91f,0,true);
        void Move(int n,string name,string tell,string counter){
            float b=mid-54+n*131;
            ui.Label(name,x,b,24,light);
            ui.Label(tell,x,b+38,21,White);
            ui.Label(counter,x,b+70,21,Sub);
        }
        if(i==0){
            Move(0,"Колокол на груди","Морок поднимает руки, обнажая колокол.","Выстрелите в него до удара, чтобы прервать замах.");
            Move(1,"Когти и молот","От взмаха когтей защитит своевременный блок.","При двойном замахе уходите с линии удара вбок.");
            Move(2,"Пикирование","Стреляйте по крыльям, пока Морок в воздухе.","Когда он устремится вниз, перекатитесь в сторону.");
        }else if(i==1){
            Move(0,"Ледяной кристалл","Измор воздевает руки или взмывает в воздух.","Стреляйте в кристалл, пока он светится.");
            Move(1,"Сфера на цепи","Уйдите из отмеченной зоны до удара сферы.","Цепь и возвращающаяся сфера не наносят урона.");
            Move(2,"Град","Сверху падают три глыбы одна за другой.","Продолжайте бежать до третьего падения.");
        }else{
            Move(0,"Ядро под панцирем","Сомкнутый панцирь гасит удары. Дождитесь вспышки.","Попадание в открытое ядро прерывает выброс шипов.");
            Move(1,"Костяной гребень","Враг бьёт по земле. Шипы вырастают рядами.","Уйдите в сторону, пока волна не достигла вас.");
            Move(2,"Охота","Перед рывком Хищник исчезает и смещается вбок.","Ищите свечение ядра. Уклоняйтесь поперёк броска.");
        }
    }
    bool MapHelpAt(float x,float y)=>Abs(x-ui.W*.5f-253)<169&&Abs(y-ui.H*.5f-275)<22;
    void MapTactics(){
        Cover(Page.Guide);
        guideTab=2+levelIndex;
        Cue(Sound.UI,Me,.57f);
    }
    void MapPanel(){
        Pane("КАРТА");
        float mid=ui.H*.5f,c=ui.W*.5f,cx=c-274,cy=mid+19,unit=14.9f;
        const int teal=0x70e2ff,red=0xff7466,ash=0xb3ba9a,pale=0xb5ae96,wood=0xbe905d;
        int water=levelIndex==0?0x163746:levelIndex==1?0x20415c:0x372535;
        float xx(float x)=>cx+x*unit;
        float yy(float z)=>cy-z*unit;
        void Band(float x1,float z1,float x2,float z2,int color,float alpha){
            ui.Box(xx(x1),yy(z1),unit*(x2-x1),unit*(z1-z2),color,alpha);
        }
        void Wall(float x,float z,float tx,float tz,float thickness=2.7f){
            ui.Line(xx(x),yy(z),xx(tx),yy(tz),thickness,Gold,.817f);
        }
        ui.Corners(cx-302,cy-317,604,634,Gold,.47f);
        Band(-13.03f,17.42f,13.03f,-19.8f,0x1b222a,1);
        Band(-15.73f,4.87f,15.73f,-4.87f,0x392c22,.81f);
        Band(-7.43f,19.86f,7.43f,17.42f,0x35312d,1);
        Band(-6.8f,16,6.8f,-16,water,1);
        for(int i=-15;i<=15;i+=3)ui.Line(xx(-6.8f),yy(i),xx(6.8f),yy(i),1.2f,shine,.135f);
        for(int i=1;i<=3;i++)ui.Circle(cx,cy,32*i,1.52f,accent,.26f,60);
        ui.Sigil(cx,cy,23,Chapter.Level,accent,shine);
        foreach(int s in Both){
            Wall(s*7.43f,19.86f,s*7.43f,17.42f);Wall(s*7.43f,17.42f,s*13.03f,17.42f);
            Wall(s*13.03f,17.42f,s*13.03f,4.87f);Wall(s*13.03f,4.87f,s*15.73f,4.87f);
            Wall(s*15.73f,4.87f,s*15.73f,-4.87f);
            Wall(s*15.73f,-4.87f,s*13.03f,-4.87f);Wall(s*13.03f,-4.87f,s*13.03f,-19.8f);
            Wall(s*2.7f,-19.8f,s*13.03f,-19.8f);
        }
        Wall(-7.43f,19.86f,7.43f,19.86f);
        ui.Label(levelIndex==2?"СЕВЕР":"СЕВЕРНЫЕ ВРАТА",cx,yy(18.64f)+5,15,Gold,1,0,.5f,1.6f);
        // Match the live obstacles. A shattered bench disappears from the map.
        foreach(var bench in room.pews)if(bench&&bench.gameObject.activeSelf){
            var p=bench.position;
            var arm=bench.right*1.115f;
            float ax=xx(p.x-arm.x),ay=yy(p.z-arm.z),bx0=xx(p.x+arm.x),by0=yy(p.z+arm.z);
            ui.Line(ax,ay,bx0,by0,.6f*unit,0x0d0a08);
            ui.Line(ax,ay,bx0,by0,.39f*unit,wood,.88f);
        }
        foreach(var p in Nave.columns){
            ui.Circle(xx(p.x),yy(p.z),11,2,pale,.75f,8);ui.Jewel(xx(p.x),yy(p.z),7,7,pale,.68f);
        }
        foreach(var p in Nave.sconces)ui.Jewel(xx(p.x),yy(p.z),6,8,accent);
        foreach(var p in Nave.vents)ui.Frame(xx(p.x)-7,yy(p.z)-12,14,24,ash,1,3);
        foreach(var a in walkers)if(a.live)ui.Circle(xx(a.Pos.x),yy(a.Pos.z),4.3f,6,ash,1,14);
        float bx=xx(Boss.x),by=yy(Boss.z),hx=xx(Me.x),hy=yy(Me.z);
        ui.Halo(bx,by,41,41,Ruby,.55f);
        ui.Circle(bx,by,17,2,red);ui.Jewel(bx,by,10,14,red);
        ui.Circle(hx,hy,11,4,0x000003);ui.Circle(hx,hy,10,3,teal);
        ui.Jewel(hx,hy,5,5,White);
        var facing=knight.Front;
        float aimX=hx+facing.x*16,aimY=hy-facing.z*16;
        ui.Tri(aimX-facing.z*6,aimY-facing.x*6,aimX+facing.z*6,aimY+facing.x*6,
               hx+facing.x*28,hy-facing.z*28,teal);
        float tx=c+99,ty=mid-213;
        ui.Label(chapterNos[levelIndex],tx,ty-57,16,Gold,1,0,0,3);
        ui.Label(Chapter.Place,tx,ty,43,White,1,1);
        ui.Tint(tx,ty+23,482,1.61f,Gold,Gold,.97f,.04f,true);
        void Legend(int i,string title,int hex){
            float l=ty+73+i*42;
            if(i==0)ui.Circle(tx+11,l-7,9,3,hex);
            else if(i==2)ui.Circle(tx+11,l-7,4.4f,6,hex);
            else if(i==4)ui.Frame(tx+4,l-19,14,24,hex,1,3);
            else if(i==5){ui.Box(tx+1,l-17,20,20,hex);ui.Frame(tx+1,l-17,20,20,shine,.62f,1.3f);}
            else if(i==6)ui.Circle(tx+11,l-7,10,2,hex,1,8);
            else if(i==7)ui.Line(tx,l-5,tx+23,l-9,6,hex);
            else ui.Jewel(tx+11,l-7,i==1?10:6,i==1?13:8,hex);
            ui.Label(title,tx+45,l,22,White,.92f);
        }
        Legend(0,"Рыцарь",teal);Legend(1,Chapter.BossName,red);Legend(2,"Утопленники",ash);Legend(3,"Жаровни",accent);
        Legend(4,"Боковые проходы",ash);Legend(5,"Мелководье",water);Legend(6,"Колонны",pale);Legend(7,"Скамьи",wood);
        ui.Tint(tx,ty+404,482,1.61f,Gold,Gold,.77f,.04f,true);
        ui.Label("Уязвимое место",tx,ty+449,20,Sub);
        ui.Label(weaknesses[levelIndex],tx+227,ty+449,22,shine);
        bool over=MapHelpAt(mouseX,mouseY);
        if(over)ui.Tint(tx-14,ty+466,338,44,Gold,Gold,.17f,0,true);
        ui.Label("F1    Тактика против босса",tx,ty+495,20,over?Warm:Gold);
        Back();
    }
}

