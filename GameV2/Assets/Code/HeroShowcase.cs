using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Called at the end of the Title tick. The capture driver supplies the
    // normalised exposure time (both endpoints included).
    Vector3 knightSlateOrigin;
    int knightSlate;
    float knightPrepared=-1;

    public void FrameKnight(int id,float t){
        if(id<1||id>3||mode!=Mode.Title)return;
        t=Clamp01(t);
        if(knightSlate==0)knightSlateOrigin=knight.Pos;
        if(knightSlate==3&&id!=3){
            knight.root.position=knightSlateOrigin;
            KnightCue(0);
            knight.Animate(h,.25f);
            knightPrepared=-1;
        }
        knightSlate=id;
        switch(id){
            case 1:KnightPortrait(t);break;
            case 2:KnightBinding(t);break;
            case 3:KnightTracking(t);break;
        }
        Fresco.player=knight.Pos;
    }

    void KnightLens(Vector3 from,Vector3 at,float fov,float aperture,float bank=0){
        eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from,U)*Q(0,0,bank));
        eye.fieldOfView=fov;
        Fresco.still=aperture>.001f;
        Fresco.aperture=aperture;
    }

    void KnightPortrait(float t){
        // Pass the unarmed shoulder. The sword is on the other side of the
        // orbit, so the guard cannot wipe across the visor on the approach.
        float pan=.32f*t+.68f*Ease(t);
        float rise=S(-.07f,.88f,t);
        float close=S(.31f,1.08f,t);
        Vector3 rag=knight.cape.TransformPoint(V(.063f,.77f,-.445f));
        Vector3 shoulder=knight.Shoulder(-1)+Y(.036f);
        Vector3 brow=knight.head.TransformPoint(V(0,.01f,.058f));
        Vector3 target=Bez(rag,shoulder,brow,rise);
        Vector3 radial=knight.root.rotation*Dir(Lerp(-159,-14,pan));
        Vector3 from=target+radial*Lerp(1.54f,.91f,close)
            +Y(-.197f-.094f*Sin(PI*pan)+.129f*close);
        // Keep full depth while the centre of frame crosses the torn hem.
        KnightLens(from,target,Lerp(40,32,close),.94f*S(.37f,.64f,t),-1.6f*Sin(PI*pan));
    }

    void KnightBinding(float t){
        // The middle of the two live palm sockets, then the actual bevel.
        // Leave the extreme tip inside the frame with a little breathing room.
        Transform steel=knight.sword;
        float slide=S(.192f,.942f,t),arc=.55f*t+.45f*Ease(t);
        Vector3 palms=(knight.RH+knight.LH)*.5f;
        Vector3 edge=knight.Tip-.211f*steel.forward;
        Vector3 at=VL(palms,edge,slide)+steel.forward*(.081f*(arc-.29f))
            +steel.up*(.012f*(1-S(.18f,.48f,t)));
        float angle=Lerp(-19,31,arc)*Deg2Rad;
        Vector3 normal=-steel.right*Cos(angle)+steel.forward*Sin(angle);
        float breadth=Sin(PI*slide);
        // The curved gold quillons reach above and below the blade flats.
        float guardRoom=.155f*(1-S(.37f,.69f,t));
        Vector3 from=at+normal*(.881f+.237f*breadth-.081f*arc+guardRoom)
            +steel.up*(.166f-.258f*arc);
        KnightLens(from,at,30.5f+3.1f*breadth-1.5f*arc,.91f,-2.5f+5.4f*arc);
    }

    // The full 3.5 m game roll occupies 1.2 s here. The remap slows the
    // inverted part while matching the 1.68 m/s approach at both ends.
    const float KnightIn=.78f,KnightOut=1.98f,KnightPace=1.68f,KnightBrake=.59f;
    static float KnightSpin(float seconds){
        float v=Clamp01((seconds-KnightIn)/(KnightOut-KnightIn));
        return v+.8f*v*(1-v)*(1-2*v);
    }

    static float KnightRunup(float seconds,float ramp){
        // Integral of smoothstep, then constant velocity.
        float x=Clamp01(seconds/ramp);
        return KnightPace*(ramp*x*x*x*(1-.5f*x)+Max(0,seconds-ramp));
    }

    static float KnightTravel(float seconds){
        float u=KnightSpin(seconds);
        float walk=KnightRunup(Min(seconds,KnightIn),.34f);
        float runout=KnightRunup(3-KnightOut,KnightBrake)-KnightRunup(3-Max(KnightOut,seconds),KnightBrake);
        return walk+3.5f*(.32f*u+.68f*Ease(u))+runout;
    }

    void KnightCue(float t){
        float seconds=t*3;
        bool roll=seconds>=KnightIn&&seconds<=KnightOut;
        Act next=roll?Act.Roll:Act.Rest;
        if(h.act!=next)knight.ChangePose(h.act,next,h.u);
        h.act=next;
        h.u=roll?KnightSpin(seconds):0;
        h.forward=h.evade=knight.Front;
        h.move=roll?O:knight.Front*(KnightPace*S(0,.34f,seconds)*S(3,3-KnightBrake,seconds));
    }

    void KnightTracking(float t){
        float seconds=t*3;
        Vector3 front=knight.Front;
        knight.root.position=knightSlateOrigin+front*KnightTravel(seconds);
        // In the usual sequence Animate has already solved this exposure.
        // Only re-sample on a direct seek into the middle of the take.
        if(Abs(knightPrepared-t)>.0001f&&(t>0||knightPrepared>=0)){
            KnightCue(t);
            knight.Animate(h,.17f);
        }
        // Title moved the root after the solve, so follow the actual shoes
        // with their screen-space contact shadows and the nave ripples.
        for(int i=0;i<2;i++){
            Transform shoe=knight.legs[i].tip;
            Fresco.Foot(i,shoe.TransformPoint(Z(.072f)),.421f);
            if(Chapter.Level==1&&(knight.footfalls&(1<<i))!=0)
                Fresco.Wave(shoe.position,.79f);
        }

        float pan=.57f*t+.43f*Ease(t);
        float tuck=S(.77f,1.15f,seconds)*S(1.95f,1.54f,seconds);
        float sweep=S(.46f,1.14f,seconds)*S(2.11f,1.43f,seconds);
        Vector3 radial=knight.root.rotation*Dir(Lerp(-76,-39,pan));
        // Track the line of travel, not the spinning chest or helmet.
        Vector3 at=knight.Pos+Y(.963f-.393f*tuck)+front*(.94f-.78f*sweep)
            +knight.Right*(.478f-.08f*sweep);
        Vector3 from=at+front*(.38f*sweep)+radial*(3.98f-.35f*pan-.27f*sweep)
            +Y(.29f-.64f*pan+.064f*sweep);
        KnightLens(from,at,37.5f,0);

        // Stage inputs, never a second animation tick. Drape and the joint
        // solvers keep their real previous positions and advance at 60 Hz.
        knightPrepared=Min(1,t+(clipDuration>1?1f/(clipDuration-1):1f/179));
        KnightCue(knightPrepared);
    }
}
