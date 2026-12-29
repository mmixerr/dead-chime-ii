using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    // Sample the thrust once. The hero and the camera both move during recovery.
    // Work in the actor's frame so none of this moves the gameplay root.
    Vector3 impactMask,withdraw,screenLeft;
    bool onBlade;
    const float DieSeconds=3.176f;
    void CaptureThrust(){
        impactMask=root.InverseTransformPoint(Mask);
        withdraw=XZ(root.InverseTransformDirection(Mask-Fresco.player));
        if(withdraw.sqrMagnitude<.01f||withdraw.z>-.05f)withdraw=-F;
        else withdraw.Normalize();
        screenLeft=Vector3.Cross(withdraw,U);
    }

    // The first yielding support coincides with the existing land cue at u=.17.
    // Keep the remaining weight on the other arm, mantle or hind legs until
    // the second fall. The old final joint angles and ground stops still apply.
    float FallContact=>chapter==1?.556f:chapter==2?.667f:.423f;
    void ExecutionTiming(ref Motion m){
        float u=m.u;
        float first=chapter==1?.32f:chapter==2?.23f:.44f;
        float release=chapter==1?.207f:chapter==2?.242f:.181f;
        float catchWeight=S(.039f,.17f,u);
        float second=S(release,FallContact,u);
        m.death=first*catchWeight+(1-first)*second;
        // The sword has already connected. Do not replay the standing
        // stagger (which would pull the mouth upwards through the blade).
        m.jolt=.047f*Bump(.021f,.043f,.088f,u);
        m.shock=.47f*Bump(.096f,.17f,.244f,u);
        m.head*=.18f;
        m.hurt*=.12f;
        m.turn*=.19f;
        m.torso*=.24f;
        m.collapse=true;
    }

    // Swing a low point onto the floor around its actual hinge. The vertical
    // row includes scale and handedness, even on the mirrored left feeler.
    static void RestOnFloor(Transform hinge,Vector3 tip,float weight){
        var matrix=hinge.localToWorldMatrix;
        Vector3 height=V(matrix.m10,matrix.m11,matrix.m12);
        float current=Vector3.Dot(height,tip);
        float lift=SoftStop(.009f-(matrix.m13+current),.009f);
        if(lift<=0)return;
        var axis=Vector3.Cross(tip,height);
        float reach=tip.magnitude*height.magnitude;
        if(reach<.001f||axis.sqrMagnitude<.000001f)return;
        float delta=Asin(Clamp((current+lift)/reach,-1,1))-Asin(Clamp(current/reach,-1,1));
        hinge.localRotation*=Quaternion.AngleAxis(weight*Min(19,delta*Rad2Deg),axis);
    }

    void SettleJaw(float weight){
        if(chapter==1){
            // Both linings follow the same head, leaving the dental hinge intact.
            var chin=n[25].TransformPoint(V(0,-.453f,.47f));
            RestOnFloor(face,face.InverseTransformPoint(chin),weight);
        }else if(chapter==3){
            var tip=V(.114f,-.322f,.310f);
            var inner=V(.064f,-.316f,.252f);
            for(int i=0;i<2;i++){
                var feeler=n[12+23*i];
                RestOnFloor(feeler,tip,weight);
                RestOnFloor(feeler,inner,weight);
            }
        }
    }

    // A broad first recoil followed by a much smaller return. The neck lags
    // the chest and settles independently of the wing tips, mantle and jaws.
    // Apply this before the limb solvers so their ground targets stay fixed.
    void YieldToBlade(Motion m,Transform support,Transform steering){
        float u=m.u;
        float strike=S(.038f,.173f,u);
        float slip=S(.173f,FallContact,u);
        float follow=S(FallContact-.078f,FallContact+.145f,u);
        float brace=Bump(.038f,.102f,.172f,u);
        float recoil=Bump(.105f,.173f,.285f,u);
        float lag=Bump(.18f,FallContact-.045f,FallContact+.062f,u);
        float after=Max(0,u-FallContact);
        float roll=Sin(after*38f)*Exp(-9.4f*after)*S(0,.044f,after)*S(.98f,.80f,u);
        float mass=chapter==1?1f:chapter==2?.82f:.76f;
        float neck=chapter==1?1f:chapter==2?1.19f:.64f;

        AddRot(face,neck*(-2.2f*brace+4.1f*recoil-3.6f*lag-2.6f*roll),
            neck*(6.4f*recoil+3.1f*lag+4.1f*roll),
            neck*(3.4f*brace-6.2f*recoil-3.2f*lag+4.5f*roll));
        float yaw=mass*(3.4f*strike+5.6f*slip-2.1f*follow+1.6f*roll);
        steering.rotation=Quaternion.AngleAxis(yaw,root.up)*steering.rotation;

        // Correct horizontal drift of the actual mask, not the head pivot.
        // Vertical movement comes solely from the hinged, supported collapse.
        var target=impactMask+mass*(withdraw*(.156f*strike+.147f*slip+.028f*roll)
            +screenLeft*(.067f*strike+.253f*slip+.034f*follow+.021f*roll));
        var delta=XZ(target-root.InverseTransformPoint(Mask));
        support.position+=root.TransformVector(Vector3.ClampMagnitude(delta,chapter==3?.29f:.49f));
    }
}
