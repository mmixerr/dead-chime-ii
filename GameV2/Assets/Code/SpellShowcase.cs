using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One call from the capture driver after BeginPlay. Leave the normal
    // combat clock, input, camera tracking and collision tests in charge.
    [UnityEngine.Scripting.Preserve]
    public void SpellShowcase(string id){
        if(!test||mode!=Mode.Play)return;
        if(id!="a"&&id!="b")throw new System.ArgumentOutOfRangeException(nameof(id));
        bool sky=id=="b";
        int level=Chapter.Level;
        Hunt attack=sky?Hunt.Sky:level==2?Hunt.Hook:Hunt.Toll;

        // Distances are measured between roots along the clear central aisle.
        // The extra orbit is the same offset used for manual lock-on framing.
        float x,range,zoom,yaw,pitch;
        if(level==1){
            // A long bell strike puts the three rings between the actors.
            // On the dive, allow room above both wings and behind the knight.
            x=sky?0:-.85f;
            range=sky?10.8f:6.65f;
            zoom=sky?1.31f:1.04f;
            yaw=sky?-3:-13;
            pitch=sky?2:6;
        }else if(level==2){
            // Keep the flight of the sphere on the far side of the greatsword.
            // The crown needs room for the lateral seals behind the knight.
            x=sky?0:1.38f;
            // Starting inside five metres makes Sky rise backwards, keeping
            // the crown in view as its two side shards spread towards us.
            range=sky?4.24f:8.6f;
            zoom=sky?1.35f:1.12f;
            yaw=sky?-2:21;
            pitch=sky?-4.5f:6;
        }else{
            // Watch the entire thorn ring from just outside its radius.
            // Leave an open flank on screen-left for the veiled approach.
            x=sky?1.92f:.82f;
            range=sky?8.3f:5.54f;
            zoom=sky?1.18f:1.23f;
            yaw=sky?16:9;
            pitch=sky?8:15;
        }

        var feet=V(x,0,-6.8f);
        knight.root.SetPositionAndRotation(feet,I);
        beast.root.SetPositionAndRotation(feet+Z(range),Q(0,180));
        engaged=locked=true;
        second=sky;
        bhp=sky?Health*.45f:Health;
        m.fury=sky?1:0;
        m.side=1;
        sequence=0;
        StartOffense(attack);
        noticeTime=0;

        // Seed the ordinary camera, including the first image when -frames 0
        // is used. Do not advance huntTime or count an extra simulation frame.
        zoomIn=zoomGoal=zoom;
        bool leftShoulder=level==3||(level==2&&!sky);
        shoulderBlend=shoulderSign=leftShoulder?-1:1;
        camNear=S(9,2.7f,range);
        FrameCamera(0);
        manualTime=4.6f;
        yawOffset=yaw;
        pitchOffset=pitch;
        azimuth=yaw-Asin(camSide/range)*Rad2Deg;
        tiltCam=pitch+3.2f+camNear*4.2f-.39f*Atan2(AimCenter.y-camHeight,range)*Rad2Deg;
        Look(default,0);
        eye.fieldOfView=camFov;
        CameraFollow(0);

        knight.Animate(h,1f/60);
        beast.Animate(m,1f/60);
        prevHilt=knight.RH;prevTip=knight.Tip;
        RefreshZones();
        ActorLight();
    }
}
