using UnityEngine;

public sealed partial class Chime
{
    // Full fight input playback. Begin at the normal spawn with the initial
    // sword, ammunition and eight-sided camera control unchanged. No teleports.
    Command OathInputs(){
        Command k=default;
        if(sim==5)k.lockTarget=true;
        if(sim<250){
            k.aim=sim>=19&&sim<177;
            k.attack=sim==38;
            k.call=sim==201;k.pull=sim>=201&&sim<224;
            if(sim>155&&sim<201)k.move=Vector2.right;
            if(sim>218)k.move=Vector2.up;
        }else if(sim<432){
            k.move=Range>3.18f?Vector2.up:Vector2.zero;
            k.rush=true;
            if(sim<297){
                if(sim>=260&&sim<294)k.move=new Vector2(-.61f,.81f);
                k.dodge=sim==260||sim==271;
            }else{
                k.hold=sim>=327&&sim<=381;
                k.attack=sim==327;
            }
        }else{
            k=Simulate("bot");
            if(executeReady)return k;
            // Occasional manual rolls and a shotgun burst in close quarters.
            if(sim==594||sim==613){k=default;k.move=Vector2.right;k.dodge=true;}
            if((sim==730||sim==793||sim==1055)&&shots>0){k=default;k.shot=true;}
        }
        return k;
    }
}
