using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Consumed by the headset compositor, not by the desktop execution camera.
    float vrFinishFade;

    // Distance from the tracked eye midpoint to the *posed* greatsword in metres.
    // The guard curves forwards and can reach the face even when both wrists clear it.
    static float VrFinishSteelGap(Vector3 p){
        float grip=(p-Z(Clamp(p.z,-Arsenal.Pommel,.112f))).magnitude-.047f;
        float width=.164f*S(Arsenal.Tip,2.38f,p.z);
        Vector3 flat=V(Clamp(p.x,-.022f,.022f),Clamp(p.y,-width,width),Clamp(p.z,.146f,Arsenal.Tip));
        float bladeGap=(p-flat).magnitude;
        p.y=Abs(p.y);
        float guard=(p-Nearest(V(0,0,.116f),V(0,.257f,.248f),p)).magnitude-.052f;
        return Min(grip,Min(guard,bladeGap));
    }

    void VrExecutionPose(float dt){
        if(!VrActive||act!=Act.Finisher||!finishing||!hand){
            vrFinishFade=0;
            return;
        }

        // TickActions has solved the two wrists and edge together against the
        // live mask or lumbar mark. The mark freezes on impact. Re-aiming at
        // a falling head or split torso here would pull steel out of the grip.
        Vector3 eyePoint=vrHead;
        knight.VrFinishArmVisibility(eyePoint);
        float gap=VrFinishSteelGap(knight.sword.InverseTransformPoint(eyePoint));
        gap=Min(gap,(Nearest(knight.LH,knight.RH,eyePoint)-eyePoint).magnitude-.091f);

        // Query live sockets after the impact. A bisected walker's damage
        // zones are no longer alive, but its moving upper half remains visible.
        for(int i=0;i<zones.Count;i++){
            var zone=zones[i];
            if(zone.mob!=null&&zone.mob!=condemned)continue;
            if(!zone.parent||!zone.parent.gameObject.activeInHierarchy)continue;
            Vector3 center=zone.parent.TransformPoint(zone.local);
            gap=Min(gap,(center-eyePoint).magnitude-zone.radius);
        }
        if(condemned!=null&&condemned.Bisected){
            gap=Min(gap,(condemned.TopCut.position-eyePoint).magnitude-.223f);
            gap=Min(gap,(condemned.BottomCut.position-eyePoint).magnitude-.223f);
        }

        // Leave room for both eyes. Close immediately, reopen on render time
        // so hit stop and slow motion cannot hold the display dark.
        float cover=S(.222f,.090f,gap);
        // During the automatic stroke the tracked-arm solver is suspended.
        // Check the animated elbow plates as well, particularly on the high guard.
        for(int i=0;i<2;i++){
            var arm=knight.arms[i];
            float upper=Vector3.Distance(eyePoint,Nearest(arm.upper.position,arm.bend,eyePoint));
            float lower=Vector3.Distance(eyePoint,Nearest(arm.bend,arm.tip.position,eyePoint));
            cover=Max(cover,Max(S(.236f,.171f,upper),S(.201f,.140f,lower)));
        }
        float step=Clamp(Max(dt,Time.unscaledDeltaTime),0,.05f);
        vrFinishFade=Max(cover,vrFinishFade-8f*step);
    }
}

// VrPose deliberately skips the authored finisher. Refresh only visibility:
// a plate hidden during the last tracked guard must reappear on the downswing.
public sealed partial class Knight
{
    internal void VrFinishArmVisibility(Vector3 eyePoint){
        for(int i=0;i<2;i++){
            var arm=arms[i];
            VrEyeClearance(vrUpperPlate[i],eyePoint,arm.upper.position,arm.bend,.154f);
            VrEyeClearance(vrElbowCup[i],eyePoint,arm.bend,arm.bend,.15f);
            VrEyeClearance(vrForearm[i],eyePoint,arm.bend,arm.tip.position,.117f);
        }
    }
}
