using UnityEngine;
using static R;
public sealed partial class Chime
{
    partial void Preset(string key){
        if(key=="cleave"||key=="quarter"){
            int slot=Mathf.Clamp(int.Parse(Arg("victim","0")),0,2);
            var victim=walkers[slot];
            var point=Me+Q(0,azimuth)*V(.23f,0,2.95f);
            Raise(victim,point);victim.spawn=1;victim.delay=1.84f;
            victim.Pose(0);
            locked=false;
        }
        if(key=="gate"&&Chapter.Level<3){Chapter.Win();mode=Mode.Won;won=true;EnterChapter(Chapter.Level+1);return;}
        if(key=="bot"||key=="duel"||key=="squad"||key=="toll"||key=="sky"||key=="throw"||key=="shot"||key=="finish"||key=="finalcall"||key=="burst"||key=="calibrated")locked=true;
        if(key=="wounds"||key=="cuts"||key=="testarm"||key=="marks"||key=="burst"||key=="squad"||key=="calibrated"||key=="bleed"||key=="mortal")PrepareReview(key);
        if(key=="close"||key=="finalcall"||key=="duel"||key=="toll"||key=="finish"||key=="dance"||key=="heavy"||key=="quake"||key=="rage"){
            beast.root.position=V(0,0,-4.9f);
            beast.root.rotation=Q(0,180);
            knight.root.position=V(0,0,-8.28f);
            knight.root.rotation=I;engaged=true;
        }
        if(key=="toll")SetHunt(Hunt.Toll,3.257f);
        if(key=="parry"||key=="perfect"){
            beast.root.position=V(0,0,-4.76f);beast.root.rotation=Q(0,180);
            knight.root.position=V(0,0,-8.28f);knight.root.rotation=I;
            engaged=true;SetHunt(Hunt.Hammer,2.86f);
        }
        if(key=="quake")SetHunt(Hunt.Hammer,2.86f);
        if(key=="sky"||key=="eclipse"){engaged=true;second=true;bhp=Health*.45f;SetHunt(Hunt.Sky,4.61f);}
        if(key=="rage")wrath=100;
        if(key=="finish"||key=="finalcall"){
            bhp=141;Downed();
            if(key=="finalcall"){
                h.held=false;
                Embed(null,Me+V(3.41f,.42f,5.88f),V(.2f,-.5f,.86f).normalized,false);
            }
        }
        if(key=="mob"||key=="horde"){
            Raise(walkers[0],Me+V(-.885f,0,2.73f));
            Raise(walkers[1],Me+V(.885f,0,2.43f));
            locked=false;azimuth=8;
        }
        if(key=="wall"){azimuth=-83;locked=false;}
        if(key=="sever"||key=="lacerate"){
            locked=false;
            SetHunt(Hunt.Stun,4.87f);engaged=true;
            var arm=beast.arms[1];
            knight.root.position=XZ(arm.tip.position)+beast.Front*(key=="sever"?4.366f:2.92f)+beast.Right*(key=="sever"?.45f:.15f);
            knight.root.rotation=Q(0,Az(-beast.Front));
            azimuth=Az(-beast.Front);tiltCam=6;
        }
    }
    Command Simulate(string key){
        if(demonstration!=null)return demonstration(actorTake,sim);
        if(key=="oath")return OathInputs();
        Command k=default;
        if(key=="cleave")k.perform=sim==18;
        if(key=="quarter"){k.attack=sim==18;k.hold=sim<74;}
        if(key=="march")k.move=sim<128?Vector2.up:Vector2.zero;
        if(key=="march"&&sim==178)k.attack=true;
        if(key=="walk"||key=="wall")k.move=Vector2.up;
        if(key=="walk")k.rush=true;
        if(key=="sever"||key=="lacerate"){
            k.attack=sim==1;
            k.hold=sim<85;
        }
        if(key=="shot"||key=="throw"||key=="toll"||key=="wall"||key=="sky"){
            k.aim=sim<97||key=="sky";
            k.shot=key=="shot"?sim==37:key=="toll"&&sim==63;
            k.attack=(key=="throw"||key=="wall")&&sim==27||key=="sky"&&sim==85;
            k.call=sim==104;k.pull=sim>=104&&sim<=139;
        }
        if(key=="eclipse"&&sim>173&&sim<222){k.move=Vector2.right;k.dodge=sim==181||sim==195;}
        if(key=="dance"){k.move=Vector2.right;k.dodge=sim==21||sim==33;}
        if(key=="rage")k.fury=sim==20;
        if(key=="perfect"){k.dodge=sim==102;k.move=sim<102?Vector2.zero:Vector2.left;}
        if(key=="parry"){k.block=sim>=102&&sim<138;k.attack=sim==145;}
        if(key=="finish"||key=="finalcall")k.perform=sim==34;
        if(key=="horde")k.attack=sim==18||sim==81;
        if(key=="close")k.attack=sim==15;
        if(key=="heavy"){k.attack=sim==15;k.hold=sim<73;}
        if(key=="duel"||key=="bot"||key=="squad"){
            k.move=Range>3.32f?Vector2.up:Vector2.zero;
            if(m.open&&shots>0)k.shot=true;
            else if(executeReady)k.perform=true;
            else if(key!="duel"&&wrath>=99&&hand)k.fury=true;
            else if(key!="duel"&&Range>6.11f&&!hand&&blade!=Blade.Cast){k.call=true;}
            else if(key!="duel"&&Range>6.11f&&hand){k.aim=true;k.attack=sim%36==4;}
            else k.attack=sim%23==1;
        }
        CommandsForReview(key,ref k);
        return k;
    }
    void Report(){
        Debug.Log($"RESULT {trial} frame={sim} mode={mode} actor={act} u={h.u:F2} hp={hp:F1} boss={m.act}@{m.u:F2} hp={bhp:F0} arms={beast.Intact} dist={Range:F2} sword={blade} hits={hits}/{slashes} bell={bells} throws={throws} back={recalls} age={elapsed:F1} shots={shots} kills={kills} player={Me} bossPos={Boss}");
    }
}






