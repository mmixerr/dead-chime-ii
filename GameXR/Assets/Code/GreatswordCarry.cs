using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    Vector3 carryAngles,carryRate;
    float drawClock;

    // Test the thin edge and the leather binding separately in blade space.
    // The asymmetric section matters on a roll, when the broad face lies flat.
    static Vector3 SteelOffset(Vector3 p,float radius,Vector3 outwards){
        radius+=.003f;
        if(p.z<-Arsenal.Pommel-radius-.033f||p.z>Arsenal.Tip+radius||Abs(p.x)>radius+.037f)return O;
        Vector3 edge=V(Clamp(p.x,-.022f,.022f),Clamp(p.y,-.164f,.164f),Clamp(p.z,.175f,2.38f))-p;
        Vector3 haft=Z(Clamp(p.z,-Arsenal.Pommel,.06f))-p;
        float de=edge.sqrMagnitude,dh=haft.sqrMagnitude;
        if(de>=radius*radius&&dh>=Sqr(radius+.033f))return O;
        float a=Sqrt(de),b=Sqrt(dh);
        bool nearGrip=b-.033f<a;
        Vector3 normal=nearGrip?haft:edge;
        float d=nearGrip?b:a;
        float overlap=radius+(nearGrip?.033f:0)-d;
        return (d<.009f?outwards:normal/d)*Max(0,overlap);
    }

    Vector3 ClearArmour(Vector3 handle,Quaternion orientation,Vector3 r,Vector3 l,float away,float reach){
        Quaternion inv=Quaternion.Inverse(orientation);
        Vector3 dir=inv*waist.forward;
        Vector3 breast=waist.TransformPoint(V(0,.419f,0));
        Vector3 ribs=waist.TransformPoint(V(0,.218f,.016f));
        Vector3 belt=pelvis.TransformPoint(Y(.951f));
        for(int pass=0;pass<3;pass++){
            Vector3 offset=SteelOffset(inv*(head.position-handle),.146f,dir);
            Vector3 n=SteelOffset(inv*(breast-handle),.179f,dir);
            if(n.sqrMagnitude>offset.sqrMagnitude)offset=n;
            n=SteelOffset(inv*(ribs-handle),.165f,dir);
            if(n.sqrMagnitude>offset.sqrMagnitude)offset=n;
            n=SteelOffset(inv*(belt-handle),.16f,dir);
            if(n.sqrMagnitude>offset.sqrMagnitude)offset=n;
            if(offset.sqrMagnitude<.00000025f)break;
            Vector3 candidate=handle+orientation*Vector3.ClampMagnitude(offset,.087f);
            handle=SingleGrip(VL(DoubleGrip(candidate,r,l,reach),candidate,away),r,reach,Front);
        }
        return handle;
    }

    void Carry(ref BodyPose f,Performance h,float dt,float t,float phase,float turn){
        // The sword follows the turn of the body with a short, damped delay.
        // Work in actor space so this never changes steering or the strike clock.
        float amount=h.held&&(h.act==Act.Rest||h.act==Act.Rush)?1-Clamp01(h.guard):0;
        float breathe=Sin(t*2.04f-.57f);
        float shift=Sin(t*1.19f+.42f);
        Vector3 wanted=V(3.2f+.88f*breathe+2.6f*walk*Cos(2*phase-.36f),
            -15*turn-3.1f*walk*pace.x+2.3f*shift,1.88f*shift-3.4f*turn)*amount;
        float step=Clamp(dt,0,.0667f);
        const float damping=13,omega=12;
        float decay=Exp(-damping*step),c=Cos(omega*step),s=Sin(omega*step)/omega;
        Vector3 dx=carryAngles-wanted,v=carryRate;
        carryAngles=wanted+decay*((c+s*damping)*dx+s*v);
        carryRate=decay*((c-s*damping)*v-s*(damping*damping+omega*omega)*dx);
        if(amount<=0)return;
        float active=amount*(1-Clamp01(h.gun));
        f.blade.q=Quaternion.Euler(carryAngles*active)*f.blade.q;
        f.blade.p+=V(.0036f*carryAngles.y,.009f*shift-.004f*carryAngles.x,.011f*breathe)*active;
        f.Turn(.68f*shift*active,1.08f*breathe*active,-.8f*shift*active);
    }

    // The local -Y axis of each gauntlet runs from wrist to knuckles.
    // Pronation is around that line, not around the former sword axis.
    static Quaternion Fist(float side,float pitch,float yaw,float twist)=>
        Q(pitch,yaw)*Q(0,side*twist);

    void BareHands(ref BodyPose f,Performance h,float u,float clock,float phase){
        f.off=1;
        float guard=h.act==Act.Throw?S(.58f,.974f,u):h.act==Act.Death?1-S(0,.35f,u):
            h.act==Act.Dash||h.act==Act.Roll?S(.46f,.974f,u):1;
        float run=swift*walk;
        float wave=walk*Cos(phase-.26f),bounce=walk*Sin(2*phase);
        float air=Sin(2.04f*clock-.25f);
        float weave=.018f*Sin(clock*2.63f)+.031f*wave;
        float pitch=Clamp(h.pitch,-22,24);
        f.Shift(V(weave,-.045f+.008f*air,.034f)*guard);
        f.Turn((5+1.4f*air+pitch*.13f)*guard,(11-8*run)*guard,-3*guard);
        f.belt.q=Q(0,7*guard)*f.belt.q;
        Vector3 rear=V(.193f+weave,1.444f+.012f*air+.021f*bounce,.303f-.069f*wave);
        Vector3 lead=V(-.155f+weave,1.395f+.018f*air-.013f*bounce,.482f+.073f*wave);
        rear=VL(rear,V(.316f,1.242f+.089f*wave,.246f-.253f*wave),run);
        lead=VL(lead,V(-.318f,1.247f-.089f*wave,.271f+.253f*wave),run);
        f.blade=new Joint(rear,Fist(1,-62+13*run,-9,24));
        f.free=new Joint(lead,Fist(-1,-55+11*run,8,31));
        f.twistR=I;
    }

    void PunchPose(ref BodyPose f,Performance h,float u){
        float s=h.mir?-1:1;
        float hit=Bump(.085f,.423f,.912f,u),wind=Bump(0,.137f,.347f,u);
        float pull=Bump(.433f,.67f,.985f,u);
        float dip=Clamp(h.pitch,-18,18);
        f.Shift(V(-.048f*s*hit,-.089f*hit-.024f*wind,.138f*hit-.025f*pull));
        f.Turn(13*hit,s*(-58*hit+15*wind+6*pull),5*s*hit);
        f.belt.q=Q(0,-24*s*hit+6*s*wind)*f.belt.q;
        Joint strike=h.mir?f.free:f.blade,cover=h.mir?f.blade:f.free;
        strike.p+=V(.044f*s,-.031f,-.076f)*wind+V(.024f*s,.033f,-.058f)*pull;
        strike.Toward(V(.032f*s,1.433f-.004f*dip,.966f),Fist(s,-86+.21f*dip,-4*s,66),hit);
        // Keep the other glove up over the ribs during the extension.
        cover.Toward(V(-s*.205f,1.483f,.247f),Fist(-s,-66,12*s,18),hit);
        if(h.mir){f.free=strike;f.blade=cover;}else{f.blade=strike;f.free=cover;}
        f.power=hit;
    }
}
