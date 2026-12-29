using UnityEngine;
using static R;

public sealed partial class Chime
{
    // One world bus per scene. Music and interface cues remain stereo.
    // 28 one-shots + 2 ambient beds + 2 music stems = 32 sources.
    Transform vrSoundWorld, vrSoundEar;
    AudioSource vrEastAir;
    uint vrVocalSlots;
    float[] vrEffectLevels;
    float vrEffectGain=1f,vrPreviousMix=-1f;
    int vrLastSoundFrame=-1;

    Transform SoundListener()
    {
        if(VrActive)vrSoundWorld=Node("Звуки зала",room.root);
        // Only our independent audio transform can be written to. An existing
        // listener (for example one on the XR camera) keeps its owner's pose.
        var existing=eye.GetComponent<AudioListener>();
        if(!existing)existing=UnityEngine.Object.FindAnyObjectByType<AudioListener>();
        if(existing)return existing.transform;
        var target=eye.transform;
        if(vrSoundWorld){
            vrSoundEar=Node("Слух",vrSoundWorld);
            target=vrSoundEar;
            SyncVrSound();
        }
        target.gameObject.AddComponent<AudioListener>();
        return target;
    }

    void SyncVrSound()
    {
        if(vrSoundEar){
            // The very first sound tick may precede the first XR pose.
            if(!vrBound)
                vrSoundEar.SetPositionAndRotation(eye.transform.position,eye.transform.rotation);
            else if(!vrSuspended&&!vrLost&&(!vrNative||vr.tracked)&&Quaternion.Dot(vrHeadRot,vrHeadRot)>.5f)
                vrSoundEar.SetPositionAndRotation(vrHead,vrHeadRot);
            // Hold the last good pose if tracking is interrupted.
        }
        if(vrVocalSlots==0)return;
        // A roar lasts several seconds. Keep it with the moving mouth. An
        // impact, even on the same actor, stays where the impact happened.
        for(int i=0;i<emitters.Length;i++){
            uint bit=1u<<i;
            if((vrVocalSlots&bit)==0)continue;
            var source=emitters[i];
            if(!source.isPlaying||beast==null||!beast.root||!beast.root.gameObject.activeInHierarchy)
                vrVocalSlots&=~bit;
            else source.transform.position=beast.Mask;
        }
    }

    System.Collections.IEnumerator VrSuspendedAudio()
    {
        // VrAdvance returns before SoundTick on tracking/display loss.
        // Only bridge skipped pause frames, never advance the game or pose.
        while(vrSoundWorld){
            yield return null;
            if(vrBound&&!changing&&mode==Mode.Pause&&(vrLost||vrSuspended)
                &&vrLastSoundFrame!=Time.frameCount)
                SoundTick(Mathf.Clamp(Time.unscaledDeltaTime,.0001f,.05f));
        }
    }

    void FadeVrEffects(float target,float dt)
    {
        float gain=Mathf.Lerp(vrEffectGain,target,Dmp(6f,dt));
        if(Mathf.Abs(gain-target)<.0001f)gain=target;
        if(gain==vrEffectGain&&mix==vrPreviousMix)return;
        vrPreviousMix=mix;
        vrEffectGain=gain;
        // Pending PlayDelayed layers must follow the fade too. The UI shares
        // this pool and clears its slot's dry level when it takes the voice.
        for(int i=0;i<emitters.Length;i++)
            if(vrEffectLevels[i]>0)emitters[i].volume=Mathf.Clamp01(vrEffectLevels[i]*mix)*gain;
    }

    void PrepareVrSound()
    {
        vrEffectLevels=new float[emitters.Length];
        // A gentle custom falloff keeps distant attack warnings audible.
        // Unity evaluates the curve against the current listener distance.
        var falloff=new AnimationCurve(new Keyframe(0,1),new Keyframe(.05f,.99f),
            new Keyframe(.12f,.88f),new Keyframe(.25f,.64f),
            new Keyframe(.5f,.38f),new Keyframe(1,.11f));
        foreach(var source in emitters){
            source.minDistance=1;
            source.maxDistance=48;
            source.rolloffMode=AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,falloff);
        }
        // Opposite transepts, with independent phases of the existing stereo
        // recording. Broad diffuse sound rather than a single spot at the head.
        vrEastAir=Channel("Ветер и капли · восток",library["amb"],vrSoundWorld);
        for(int side=0;side<2;side++){
            var source=side==0?ambience:vrEastAir;
            source.transform.position=V(side==0?-12.8f:12.8f,3.8f,side==0?-2.52f:2.52f);
            source.spatialBlend=.86f;
            source.spread=72;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.minDistance=5;
            source.maxDistance=43;
            source.reverbZoneMix=.13f;
            source.priority=96;
        }
        vrEastAir.time=vrEastAir.clip.length*.437f;
        if(!test)StartCoroutine(VrSuspendedAudio());
    }

    Vector3 VrSoundPoint(Sound cue,Vector3 position)
    {
        // Do not redirect enemy swings or surface impacts to a controller.
        if(cue==Sound.Catch&&vr.hasRight)return vrRight;
        if((cue==Sound.Reload||cue==Sound.Draw)&&vr.hasLeft)return vrLeft;
        if(crossing&&arch&&(cue==Sound.Ring||cue==Sound.Recall))return arch.position+Y(1.95f);
        if(cue==Sound.Roar||cue==Sound.Stun)return beast.Mask;
        return position;
    }

    void PlaceVrVoice(AudioSource source,int index,Sound cue,Vector3 position,bool stereo)
    {
        uint bit=1u<<index;
        bool vocal=cue==Sound.Roar||cue==Sound.Stun;
        if(vocal)vrVocalSlots|=bit;
        else vrVocalSlots&=~bit;
        // Reset all reused voice state, including channels previously used by UI.
        source.transform.position=position;
        source.panStereo=0;
        source.spatialBlend=stereo?0:1;
        source.spread=vocal?22:0;
        source.priority=stereo?24:vocal?44:cue==Sound.Fire||cue==Sound.Slam?64:128;
        source.reverbZoneMix=stereo?0:vocal?.28f:.19f;
    }
}
