using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    float vrMouseYaw,vrMousePitch,vrSampleSwing=1;
    bool vrDemoBack;
    void VrStandIn(){
        vr.tracked=vr.hasLeft=vr.hasRight=true;
        vr.head=V(0,1.695f,0);vr.headRot=I;
        vr.left=V(-.296f,1.311f,.395f);vr.right=V(.311f,1.341f,.416f);
        vr.leftRot=Q(11,-5,-7);vr.rightRot=Q(17,11,7);
        vr.leftAim=Q(7,4);vr.rightAim=Q(-5,-1);
    }
    void VrPreviewInput(float dt){
        bool Key(KeyCode k)=>Input.GetKey(k);
        bool Tap(KeyCode k)=>Input.GetKeyDown(k);
        vr.a=Tap(KeyCode.Return)||Tap(KeyCode.KeypadEnter)||Tap(KeyCode.E)||Tap(KeyCode.F);
        vr.b=Tap(KeyCode.Backspace)||Tap(KeyCode.Space)||mode!=Mode.Play&&Tap(KeyCode.Escape);
        vr.menu=Tap(KeyCode.Escape)&&mode==Mode.Play;
        vr.holdA=Key(KeyCode.F)||Key(KeyCode.E);
        vr.x=Tap(KeyCode.R);vr.y=Tap(KeyCode.V);
        vr.rClick=Tap(KeyCode.X);vr.lClick=Tap(KeyCode.LeftShift);
        float axis(KeyCode a,KeyCode b)=>(Key(a)?1:0)-(Key(b)?1:0);
        vr.move=Vector2.ClampMagnitude(new Vector2(axis(KeyCode.D,KeyCode.A)+axis(KeyCode.RightArrow,KeyCode.LeftArrow),
            axis(KeyCode.W,KeyCode.S)+axis(KeyCode.UpArrow,KeyCode.DownArrow)),1);
        vr.turn=Vector2.zero;
        vr.lTrigger=Key(KeyCode.Q)?1:0;vr.rTrigger=Input.GetMouseButton(1)?1:0;
        vr.lGrip=Key(KeyCode.LeftAlt)?1:0;vr.rGrip=Key(KeyCode.LeftControl)?1:0;
        if(!vrAccepted){vr.a=vr.b=vr.menu=false;return;}
        if(mode!=Mode.Play)return;
        if(Application.isFocused&&Cursor.lockState!=CursorLockMode.Locked)VrCursor(true);
        var mouse=Command.ReadMouse();
        vrMouseYaw+=mouse.x*1.95f;vrMousePitch=Clamp(vrMousePitch-mouse.y*1.85f,-76,75);
        vr.headRot=Q(vrMousePitch,vrMouseYaw);
        if(Input.GetMouseButtonDown(0)&&vrSampleSwing>.82f){
            vrSampleSwing=0;vrDemoBack=!vrDemoBack;
        }
        vrSampleSwing=Min(1,vrSampleSwing+dt*1.82f);
        var p=vrSampleSwing;
        float swing=(vrDemoBack?1:-1)*Lerp(51,-63,S(.13f,.61f,p));
        float pull=S(0,.14f,p)*S(1,.63f,p);
        Quaternion gaze=vr.headRot;
        vr.right=vr.head+gaze*V(Lerp(.327f,swing*.005f,pull),Lerp(-.295f,-.196f,pull),.39f+.17f*pull);
        vr.rightRot=gaze*Q(Lerp(19,61,pull),Lerp(8,swing,pull),Lerp(15,76,pull));
        vr.rightAim=gaze*Q(-2,-3);
        vr.left=vr.head+gaze*V(-.266f,-.30f,.39f);vr.leftAim=gaze*Q(-1.6f,2.1f);vr.leftRot=vr.leftAim;
        if(vr.lGrip>.5f)vr.left=vr.right-vr.rightRot*Q(-55)*Z(Arsenal.SecondGrip);
    }
}
