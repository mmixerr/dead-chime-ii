using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    // Analytic damped rotation. Adding an impulse changes velocity, never position.
    // Successive hits therefore keep the previous motion, including during hit stop.
    struct Response
    {
        float offset,drive;
        public float Value=>offset;
        public void Hit(float amount){drive=Clamp(drive+1.53f*amount,-1.7f,1.7f);}
        public void Tick(float dt,float frequency,float drag){
            if(offset==0&&drive==0)return;
            float a=frequency*dt,d=Exp(-drag*dt),c=Cos(a)*d,s=Sin(a)*d;
            float next=offset*c+drive*s;
            drive=drive*c-offset*s;
            offset=next;
            if(offset*offset+drive*drive<.000008f)offset=drive=0;
        }
    }
    Response headSnap,sternum,weakSnap,bodyRoll;
    readonly Response[] elbowSnap=new Response[2],gripSnap=new Response[2],
        shellSnap=new Response[2],kneeSnap=new Response[4];
    float phaseClock;
    public void React(Zone z,float damage)=>React(z,damage,z.point,-Front,Damage.Swing);
    public void React(Zone z,float damage,Vector3 p,Vector3 dir,Damage cause){
        Vector3 point=root.InverseTransformPoint(p);
        Vector3 travelLocal=root.InverseTransformDirection(dir.normalized);
        float side=z.sign!=0?z.sign:point.x>=0?1:-1;
        int i=side<0?0:1;
        float hit=Clamp(.216f+damage*.0054f,.24f,1);
        if(cause==Damage.Tear)hit=Min(1.16f,1.32f*hit);
        float roll=Clamp(.68f*travelLocal.x-.33f*point.x,-1,1);
        bodyRoll.Hit(roll*hit);
        switch(z.part){
            case Part.Mask:case Part.Head:
                headSnap.Hit(hit);break;
            case Part.Bell:
                weakSnap.Hit(hit);sternum.Hit(.46f*hit);break;
            case Part.Torso:
                sternum.Hit(hit);
                if(chapter==2&&z.sign!=0)elbowSnap[i].Hit(.57f*hit);
                break;
            case Part.Wing:
                shellSnap[i].Hit(hit);break;
            case Part.Arm:case Part.Claw:
                elbowSnap[i].Hit(hit);
                if(z.part==Part.Claw||z.parent==arms[i].lower)gripSnap[i].Hit(hit);
                break;
            case Part.Leg:
                if(chapter==3&&(z.parent==hind[i].upper||z.parent==hind[i].lower||z.parent==hind[i].tip))i+=2;
                kneeSnap[i].Hit(hit);
                break;
        }
    }
    void Responses(ref Motion m,BeastPose pose,float dt){
        headSnap.Tick(dt,26,10);sternum.Tick(dt,19,8.5f);
        weakSnap.Tick(dt,24,6.75f);bodyRoll.Tick(dt,17,9);
        for(int i=0;i<2;i++){
            elbowSnap[i].Tick(dt,22,9);gripSnap[i].Tick(dt,34,11);
            shellSnap[i].Tick(dt,chapter==3?31:16,7.5f);
            kneeSnap[i].Tick(dt,21,9);kneeSnap[i+2].Tick(dt,21,9);
            armPain[i]=elbowSnap[i].Value;
            wingPain[i]=shellSnap[i].Value;
            legPain[i]=kneeSnap[i].Value;
        }
        m.rage=pose.act==Hunt.Wrath;
        m.phase=Clamp01(pose.fury)*(1-m.drop);
        phaseClock=Repeat(phaseClock+dt*m.phase,24);
        m.pulse=phaseClock*(Tau/24);
        if(m.rage){
            m.gather=Bump(.015f,.187f,.336f,m.u);
            m.burst=Window(.19f,.336f,.393f,.665f,m.u);
            m.echo=Bump(.389f,.617f,.921f,m.u);
        }
        float alive=1-m.death;
        m.head+=.34f*headSnap.Value*alive;
        m.turn+=.47f*bodyRoll.Value*alive;
        m.torso=sternum.Value*alive;
        m.weak=weakSnap.Value*alive;
        if(pose.act==Hunt.Die){
            // After body contact, the sets of appendages settle at different rates.
            float contact=FallContact;
            float f=Max(0,m.u-contact);
            m.bounce=Sin(f*49)*Exp(-14*f)*S(1,.8f,m.u);
            m.tail=Window(contact-.12f,contact+.026f,contact+.057f,contact+.255f,m.u);
        }
    }
    static float Low(Transform parent,Vector3 point)=>parent.TransformPoint(point).y;
    void GroundHunter(){
        // Belly, front keel and lateral seams, measured in the original .dcm.
        // Shift the thorax before solving all four legs. The feet stay planted.
        float y=Low(body,V(0,-.851f,.17f));
        for(int i=0;i<2;i++){
            int s=2*i-1;
            y=Min(y,Low(n[82],V(.31f*s,-.92f,-.73f)));
            y=Min(y,Low(n[2],V(.2f*s,-.819f,.31f)));
        }
        if(y<.012f)body.localPosition+=Y(.012f-y);
    }
    void GroundCantor(){
        // The entire lower body is a single batch. Rotate it around its actual
        // contact hull, then let the wrist solver track the requested strike.
        var lower=n[0];
        float y=Min(Low(lower,V(1.80f,.004f,1.101f)),Low(lower,V(2.287f,.004f,1.003f)));
        y=Min(y,Low(lower,V(-2.106f,.004f,.424f)));
        y=Min(y,Low(lower,V(-1.62f,.004f,.52f)));
        y=Min(y,Low(lower,V(-1.667f,.001f,-.137f)));
        y=Min(y,Low(lower,V(1.66f,.002f,.295f)));
        y=Min(y,Low(lower,V(-1.720f,.001f,-.139f)));
        y=Min(y,Low(lower,V(1.908f,.003f,.437f)));
        if(y<.001f)lower.localPosition+=Y(.001f-y);
    }
}
