using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    readonly Dictionary<string,AudioClip> library=new Dictionary<string,AudioClip>();
    readonly AudioSource[] emitters=new AudioSource[28];
    AudioSource theme,score,ambience;
    int slot,stepID,badAudio;
    float music=.68f,mix=.89f,master=.86f;
    Transform ear;
    bool logSound,checkSound;
    SampleMeter levels;
    readonly List<string> voiceTrack=new List<string>();
    AudioSource Channel(string name,AudioClip clip=null,Transform parent=null){
        var a=Node(name,parent?parent:ear).gameObject.AddComponent<AudioSource>();
        a.playOnAwake=false;
        a.spatialBlend=0;
        a.volume=0;
        a.loop=clip!=null;
        a.dopplerLevel=0;
        a.reverbZoneMix=0;
        a.priority=clip?16:128;
        if(clip){
            a.clip=clip;
            if(!test||checkSound)a.Play();
        }
        return a;
    }
    void InitSound(){
        ear=SoundListener();
        logSound=test&&Arg("record")!="";
        checkSound=test&&Arg("mixcheck")=="1";
        if(checkSound)levels=ear.gameObject.AddComponent<SampleMeter>();
        string[] names={"theme","score","amb","wet","wet2","step","step2","step3","steel","wing","bell","roar","swing","gun"};
        foreach(string n in names){
            var clip=Resources.Load<AudioClip>("Audio/"+n);
            if(!clip)badAudio++;
            else library[n]=clip;
        }
        Debug.Log("CHIME Sound clips "+library.Count+" missing "+badAudio);
        if(badAudio>0)return;
        theme=Channel("Сумерки",library["theme"]);
        score=Channel("Последний звон",library["score"]);
        ambience=Channel("Ветер и капли",library["amb"],vrSoundWorld);
        for(int i=0;i<emitters.Length;i++)emitters[i]=Channel("Голос "+i,null,vrSoundWorld);
        if(vrSoundWorld)PrepareVrSound();
        var zone=ear.GetComponent<AudioReverbZone>();
        if(!zone)zone=ear.gameObject.AddComponent<AudioReverbZone>();
        zone.maxDistance=92;zone.minDistance=67;
        zone.reverbPreset=AudioReverbPreset.StoneCorridor;
        AudioListener.volume=master;
    }
    bool combatScore;
    void SoundTick(float dt){
        if(vrSoundWorld){
            vrLastSoundFrame=Time.frameCount;
            SyncVrSound();
        }
        if(!score||test&&!checkSound)return;
        bool fighting=engaged&&starts&&!Outcome;
        float gain=mode==Mode.Pause?.31f:mode==Mode.Photo?.41f:1;
        if(vrSoundWorld)FadeVrEffects(gain,dt);
        if(!combatScore&&fighting){
            score.time=0;combatScore=true;
        }
        theme.volume=Lerp(theme.volume,fighting?0:gain*music*(mode==Mode.Title?.39f:.334f),Dmp(1.38f,dt));
        float target=fighting?gain*music*(second?.408f:.335f):0;
        score.volume=Lerp(score.volume,target,Dmp(1.38f,dt));
        float air=gain*mix*(fighting?.193f:.333f);
        ambience.volume=Lerp(ambience.volume,vrEastAir?air*.73f:air,Dmp(2,dt));
        if(vrEastAir)vrEastAir.volume=ambience.volume;
        AudioListener.volume=master;
    }
    partial void SoundAt(Sound cue,Vector3 p,float power){
        if(!score||(test&&!logSound&&!checkSound))return;
        bool spatial=vrSoundWorld!=null;
        if(spatial)p=VrSoundPoint(cue,p);
        // The stereo exporter still needs a level and pan at cue time.
        // Live XR voices use only Unity's listener-relative spatial mix.
        float attenuation=1,pan=0;
        if(!spatial||logSound){
            Vector3 l=p-ear.position;
            attenuation=1/(1+Max(l.magnitude-5f,0)*.061f);
            pan=Vector3.Dot(l.normalized,ear.right);
        }
        void Play(string id,float vol,float pitch,int ms=0,bool head=false){
            if(spatial)head=cue==Sound.UI||cue==Sound.Open||cue==Sound.Win||cue==Sound.Loss;
            if(logSound){
                var level=Clamp01(vol*(head?1:attenuation)*mix*power);
                voiceTrack.Add(System.FormattableString.Invariant($"{sim} {id} {level:F5} {Clamp(pitch,.29f,2):F5} {(head?0:pan*.67f):F5} {ms} {slot%emitters.Length}"));
                slot++;return;
            }
            int index=slot++%emitters.Length;
            var s=emitters[index];
            s.Stop();s.clip=library[id];
            s.pitch=Clamp(pitch,.29f,2);
            if(spatial){
                vrEffectLevels[index]=head?0:vol*power;
                s.volume=Clamp01(vol*power*mix)*(head?1:vrEffectGain);
                PlaceVrVoice(s,index,cue,p,head);
            }else{
                s.volume=Clamp01(vol*(head?1:attenuation)*mix*power);
                s.panStereo=head?0:pan*.67f;
                s.reverbZoneMix=head?.18f:.34f;
            }
            if(ms==0)s.Play();else s.PlayDelayed(ms*.001f);
        }
        float f=.955f+Repeat(slot*.617f,1)*.112f;
        switch(cue){
            case Sound.Open: Play("bell",.58f,.635f,0,true);break;
            case Sound.UI:Play("steel",.147f,1.03f,0,true);break;
            case Sound.Wade:
            case Sound.Step:{
                bool wet=cue==Sound.Wade;
                bool iron=knight!=null&&power>.71f&&(p-Me).sqrMagnitude<1.78f&&(act==Act.Rest||act==Act.Rush||act==Act.Finisher);
                int foot=stepID++;
                if(iron){
                    float pace=velocity.sqrMagnitude>16.8f?1.13f:1;
                    Play(foot%2==0?"step3":"step",.383f,.694f*pace*f);
                    Play("step2",.163f,.83f*pace*f,34);
                    Play("steel",.073f,.487f*f,63+(foot%3)*7);
                    if(wet)Play(foot%2==0?"wet":"wet2",.292f,1.03f*f,12);
                }else if(wet)Play(foot%2==1?"wet":"wet2",.246f,1.21f*f);
                else Play(foot%3==0?"step":foot%3==1?"step2":"step3",.26f,f);
                break;
            }
            case Sound.Bleed:
                Play("wet2",.411f,.59f*f);Play("step3",.43f,.451f*f,13);
                Play("wet",.24f,.783f*f,79);Play("steel",.113f,.582f*f,102);break;

            case Sound.Cut:Play("swing",.63f,f*.832f);Play("wing",.257f,1.41f*f);break;
            case Sound.Steel:Play("steel",.459f,f*.81f);break;
            case Sound.Throw:Play("swing",.58f,f*.91f);Play("steel",.29f,1.23f*f,70);break;
            case Sound.Recall:Play("wing",.41f,.913f,0,true);Play("bell",.216f,1.513f,0,true);break;
            case Sound.Catch:Play("steel",.68f,.583f*f,0,true);Play("step",.39f,1.21f,0,true);break;
            case Sound.Draw:Play("steel",.44f,1.55f*f);break;
            case Sound.Dodge:Play("wing",.25f,1.422f*f);Play("step3",.148f,1.16f*f,116);break;
            case Sound.Charge:Play("bell",.328f,1.347f*f);break;
            case Sound.Fire:Play("gun",.96f,.82f*f);Play("steel",.255f,1.43f*f,133);break;
            case Sound.Reload:Play("steel",.28f,1.371f);Play("step2",.236f,1.53f,354);Play("step3",.284f,1.48f,491);break;
            case Sound.Ring:Play("bell",.91f,.89f,0,true);break;
            case Sound.Roar:Play("roar",.46f,.831f*f);break;
            case Sound.Fly:Play("wing",.588f,.647f*f);Play("wing",.442f,1.47f*f,76);break;
            case Sound.Whoosh:Play("wing",.576f,.896f*f);break;
            case Sound.Stun:Play("roar",.34f,1.31f*f);break;
            case Sound.Slam:Play("wing",.523f,.463f*f);Play("wet2",.613f,.68f);Play("step2",.522f,.41f);break;
            case Sound.Land:Play("step3",.536f,.59f*f);if(Nave.Water(p))Play("wet",.544f,.73f*f);break;
            case Sound.Crack:Play("steel",.612f,.677f*f);break;
            case Sound.Bash:Play("steel",.38f,.51f*f);break;
            case Sound.Slice:
                // The blade still rings on contact. Do not lose the confirmation
                // for normal hits merely because the enemy did not vocalise.
                Play("steel",.197f,Clamp(.79f/power,.53f,.91f)*f);
                if(power>1.16f&&slot%3==0)Play("roar",.194f,1.246f);break;
            case Sound.Burst:Play("bell",.66f,.55f);Play("wing",.629f,.44f);break;
            case Sound.Drop:Play("wet2",.254f,.85f);break;
            case Sound.Win:Play("bell",.813f,.678f,400,true);Play("bell",.534f,.83f,1891,true);break;
            case Sound.Loss:Play("bell",.645f,.412f,210,true);break;
        }
    }
}


