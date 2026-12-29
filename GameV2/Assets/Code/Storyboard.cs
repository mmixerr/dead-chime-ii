using UnityEngine;
using System;
using System.Reflection;

// Capture helpers. Every frame is drawn in the same scene using the shipping camera
// and original rigs. The input sequences only run in a separate -probe invocation.
public sealed partial class Chime
{
    Action<int,float> dolly;
    Func<int,int,Command> demonstration;
    int cameraTake,actorTake,clipFrame,clipDuration;
    T Drive<T>(string method) where T:Delegate{
        var f=typeof(Chime).GetMethod(method,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        if(f==null)throw new MissingMethodException(method);
        return (T)Delegate.CreateDelegate(typeof(T),this,f);
    }
    void ReadSlate(){
        if(!test)return;
        if(trial=="spellA"||trial=="spellB")Drive<Action<string>>("SpellShowcase")(trial=="spellA"?"a":"b");
        if(trial=="drowned1"||trial=="drowned2"||trial=="drowned3"){
            actorTake=trial[trial.Length-1]-'0';
            Drive<Action<int>>("DrownedShowcase")(actorTake);
            demonstration=Drive<Func<int,int,Command>>("DrownedInput");
        }
        if(view.StartsWith("vista")||view.StartsWith("knightcam")||view.StartsWith("beastcam")){
            string routine=view.StartsWith("vista")?"FrameVista":view.StartsWith("knightcam")?"FrameKnight":"FrameBeast";
            dolly=Drive<Action<int,float>>(routine);
            cameraTake=(int)Mathf.Clamp(view[view.Length-1]-'0',1,3);
            clipDuration=int.Parse(Arg("length",routine=="FrameVista"?"240":"180"));
        }
    }
    void FrameSlate(){
        if(dolly!=null)dolly(cameraTake,Mathf.Clamp01(clipFrame++/(float)Mathf.Max(1,clipDuration-1)));
    }
}
