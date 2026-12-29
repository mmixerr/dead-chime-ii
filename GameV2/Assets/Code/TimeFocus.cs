using UnityEngine;

// A slow combat clock, independent from the mouse, pause page, accessibility
// controls, camera and the 60 Hz render clock. The same scale applies to a
// sword in flight, its victim, enemy spells and secondary motion.
public sealed partial class Chime
{
    const float FocusScale=1f/2.5f;
    const float HoldForInspection=.35f;
    bool timeFocus,watchFocus;
    float focusHold;
    int previewTimeOn=-1,previewTimeOff=-1;
    float FocusStep(float real){
        float speed=hitStop>0?.055f:slow>0?.37f:1;
        return real*speed*(timeFocus?FocusScale:1);
    }
    void CancelFocusKey(){
        watchFocus=false;focusHold=0;
    }
    void SetTimeFocus(bool enabled){
        if(timeFocus==enabled)return;
        timeFocus=enabled;
        if(!test||logSound||checkSound)SoundAt(Sound.UI,Me,enabled?.69f:.45f);
    }
    bool FocusKey(bool down,bool held,bool up,float real){
        if(inspecting||crossing||mode!=Mode.Play){
            CancelFocusKey();
            return down&&Outcome&&!crossing&&!inspecting&&StartInspection();
        }
        if(down){watchFocus=true;focusHold=0;}
        if(!watchFocus)return false;
        // Count real time so a long press feels identical at either speed.
        if(held||up)focusHold+=real;
        if(focusHold+.00001f>=HoldForInspection){
            CancelFocusKey();PruneScars();
            if(strikes.Count>0)return StartInspection();
            // The first interaction can be a long press before any contact.
            SetTimeFocus(!timeFocus);
            return false;
        }
        if(up){
            CancelFocusKey();
            SetTimeFocus(!timeFocus);
        }else if(!held&&!down)CancelFocusKey();
        return false;
    }
    void TimeSlate(){
        if(int.TryParse(Arg("slowat"),out int k))previewTimeOn=k;
        if(int.TryParse(Arg("normalat"),out int n))previewTimeOff=n;
    }
    void PresentFocusKey(){
        if(sim==previewTimeOn&&!timeFocus||sim==previewTimeOff&&timeFocus){
            FocusKey(true,true,false,1f/60f);
            FocusKey(false,false,true,1f/60f);
        }
    }
}
