using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Knight
{
    // Binds both hands by default. The off hand leaves only for a separate task.
    void Choreograph(ref BodyPose f,Performance h,float u,float clock){
        switch(h.act){
            case Act.Cut:case Act.Back:case Act.Reap:
                SlashPose(ref f,h,u);
                break;
            case Act.Finisher:
                ExecutionPose(ref f,h,u);
                break;
            case Act.Crush:case Act.Wind:
                Overhead(ref f,h,u,clock);
                break;
            case Act.Rage:{
                float gather=S(0,.27f,u),drive=S(.3f,.483f,u),rise=S(.61f,.96f,u);
                float force=gather*(1-rise),sink=drive*force;
                f.Shift(V(-.078f*sink,.078f*force-.314f*sink,.154f*sink));
                f.spine.q=Quaternion.Slerp(f.spine.q,Q(-17+56*drive,-8+15*drive,-8),force);
                f.neck.q=Quaternion.Slerp(f.neck.q,Q(15-25*drive,0,8),force);
                f.blade.Toward(V(.06f,.89f+1.12f*(1-drive),.51f+.153f*drive+.12f*Sin(PI*drive)),
                    Q(-97+117*drive,3-7*drive,0),force);
                f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,41),force);
                f.twistL=Quaternion.Slerp(f.twistL,Q(0,0,-38),force);
                f.lag+=Bump(.35f,.48f,.78f,u)*.6f;
                break;
            }
            case Act.Throw:{
                float load=S(0,.224f,u),snap=S(.23f,.486f,u),extension=S(.222f,.512f,u);
                float stay=1-S(.612f,.978f,u),force=load*stay;
                f.off=1;
                f.free.Toward(V(-.116f-.375f*extension,1.392f-.372f*extension,.605f-.758f*extension),
                    Q(-19,13-62*extension,-51),force);
                f.Shift(V(.075f-.14f*extension,-.064f-.078f*extension,-.062f+.215f*extension)*force);
                f.belt.q=Q(0,(22-46*extension)*force,0)*f.belt.q;
                f.Turn((-18+48*extension)*force,(39-94*extension)*force,(-12+22*extension)*force);
                Quaternion along=AimLocal(h);
                Vector3 release=V(.096f,1.43f,.12f)+along*Z(.684f);
                float flick=h.held?0:Bump(.49f,.622f,.863f,u);
                f.blade.Toward(VL(V(.465f,1.862f,.056f),release,extension)-Y(.223f*S(.51f,.69f,u)),
                    Quaternion.Slerp(Q(-117,18,8),along*Q(32*flick,-12*flick),snap),force);
                f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,36-44*snap+41*flick),force);
                f.power=force;
                break;
            }
            case Act.Reach:case Act.Catch:{
                bool take=h.act==Act.Catch;
                float brace=take?1-S(.37f,.974f,u):S(0,.21f,u);
                float recoil=take?Bump(0,.313f,.823f,u):0;
                f.off=take?1-S(.14f,.548f,u):1;
                f.Shift(V(.07f*recoil,-.082f*brace-.102f*recoil,.092f*brace-.191f*recoil));
                f.Turn(7*brace-24*recoil,-28*brace+32*recoil,6*brace-17*recoil);
                f.blade.Toward(V(.223f+.25f*recoil,1.403f+.166f*recoil,.744f-.439f*recoil),
                    Q(-36-32*recoil,17+41*recoil,22),brace);
                f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,30),brace);
                f.free.Toward(V(-.494f,1.007f,.092f+.159f*recoil),Q(-13,-12,-36),brace);
                f.power=brace;
                break;
            }
            case Act.Dash:case Act.Roll:
                EvadePose(ref f,h,u);
                break;
            case Act.Punch:{
                if(!h.held)PunchPose(ref f,h,u);
                break;
            }
            case Act.Hurt:{
                float jerk=Bump(-.09f,.173f,.87f,u),flinch=Bump(.16f,.48f,1,u);
                f.Shift(V(.098f*jerk,-.106f*jerk-.146f*flinch,-.172f*jerk));
                f.Turn(-31*jerk+22*flinch,-28*jerk,19*jerk,.25f);
                f.neck.q=Q(-23*jerk+24*flinch,14*jerk)*f.neck.q;
                // A failed guard folds in on its own side instead of flipping
                // the weapon through a half turn in the first two frames.
                if(guardImpact)
                    f.blade.Toward(V(.14f,1.34f,.435f),Q(-54+36*flinch,-42+28*flinch,-38),jerk);
                else f.blade.Toward(V(.275f,1.198f,.53f),Q(-26+43*flinch,78,33),jerk);
                f.free.Toward(V(-.615f,1.127f,.11f),Q(-10,-30,-44),jerk);
                break;
            }
            case Act.Death:{
                float buckle=S(0,.483f,u),fall=S(.395f,.804f,u),bounce=Bump(.784f,.843f,.969f,u);
                float y=1.02f-.492f*buckle-.316f*fall+.037f*bounce;
                f.dead=fall;
                f.off=Max(f.off,S(.24f,.62f,u));
                f.belt.p=V(.095f*fall,y-1.02f,-.176f*buckle);
                f.spine.p=f.belt.p+Y(1.02f);
                f.spine.q=Q(7+30*buckle-121*fall+7*bounce,-8*fall,-18*buckle+8*fall);
                f.neck.q=Q(3+33*buckle-24*fall-11*bounce,22*fall,9*fall);
                f.belt.q=Q(0,12*fall,-3*buckle);
                f.blade.Toward(V(.556f,.36f-.251f*fall,.29f-.914f*fall),Q(4-3*fall,84+17*fall,83),buckle);
                f.free.Toward(V(-.526f,.293f-.19f*fall,.071f-.754f*fall),Q(-6,-19,-83),buckle);
                break;
            }
        }
        if(!h.held&&h.summon>.001f&&h.act!=Act.Catch&&h.act!=Act.Reach&&h.act!=Act.Death){
            float a=h.summon;
            f.Turn(-15*a,-34*a,7*a);f.Shift(V(.062f,-.092f,-.089f)*a);
            f.blade.Toward(V(.238f,1.496f,.724f),Q(-47,22,10),a);
            f.free.Toward(V(-.51f,1.096f,-.144f),Q(-11,-28,-41),a);
        }
        float guard=h.act==Act.Guard?Max(h.guard,S(0,.147f,u)):
            h.act==Act.Rest?h.guard:0;
        if(guard>.001f){
            f.Shift(V(-.067f,-.149f,.074f)*guard);
            f.Turn(12*guard,18*guard,13*guard);
            if(!h.held){
                f.blade.Toward(V(.109f,1.512f,.365f),Fist(1,-72,-18,18),guard);
                f.free.Toward(V(-.119f,1.463f,.417f),Fist(-1,-68,12,22),guard);
                return;
            }
            f.blade.Toward(V(.099f,1.356f,.52f),Q(-47,-65,-43),guard);
            f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,53),guard);
            f.twistL=Quaternion.Slerp(f.twistL,Q(0,0,-27),guard);
            f.free.Toward(V(-.224f,1.494f,.428f),Q(-32,-12,-43),guard);
        }
    }

    void SlashPose(ref BodyPose f,Performance h,float u){
        float work=S(0,.254f,u)*S(1,.761f,u),drive=S(.17f,.586f,u);
        float level=Clamp(h.pitch,-38,30)*work;
        float contact=Bump(.306f,.504f,.708f,u);
        float side=h.act==Act.Back?-1:1;
        f.Shift(V(.031f*side*(1-2*drive),-.038f*contact,.074f*drive)*work);
        f.Turn(level*.32f,0,-side*3*contact);
        f.blade.p.y-=level*.0033f;
        f.blade.q=Q(level,0,0)*f.blade.q;
        if(h.act==Act.Back){
            // The reversed recovery cuts upwards, with a different line through the ribs.
            f.blade.p.y+=work*Lerp(-.087f,.117f,drive);
            f.blade.q=Q((9-21*drive)*work,0,0)*f.blade.q;
            f.Turn(-5*drive*work,0,6*work);
        }
        if(h.act==Act.Reap){
            float spin=S(.121f,.878f,u),lift=Sin(PI*spin);
            f.pivot.q=Q(0,-360*spin);
            f.swirl=-lift;
            f.Shift(V(-.048f*Cos(Tau*spin),-.124f+.079f*lift,.063f)*work);
            f.blade.p.y+=(-.31f+.325f*drive)*work;
            // Keep the edge out to the side during both passes of the turn.
            Vector3 flat=XZ(f.blade.q*F).normalized;
            if(flat.sqrMagnitude>.5f)f.blade.q=Quaternion.Slerp(f.blade.q,
                Quaternion.LookRotation(flat,U)*Q(9-16*drive+.7f*level,0,-77),work*.87f);
            f.Turn(9*work,0,14*Sin(Tau*spin));
            f.neck.q=Q(0,-27*lift,0)*f.neck.q;
        }
        if(h.act!=Act.Back){
            // Return above the contact line, with the elbows drawing in.
            float recovery=Bump(.748f,.869f,.998f,u);
            f.blade.p+=V(.028f,.123f,-.102f)*recovery;
            f.blade.q=Q(-48*recovery,0,14*recovery)*f.blade.q;
        }
    }

    Vector3 executionMark;
    float executionOffset;
    void ExecutionPose(ref BodyPose f,Performance h,float u){
        // The boss may start falling immediately after the hit. Cut through
        // the last live point rather than chasing the collapsing skull.
        Vector3 mark=h.executionTarget==O?root.TransformPoint(V(0,1.32f,2.48f)):h.executionTarget;
        bool first=executionMark==O||u<lastActionU;
        if(first||u<=.638f||lastActionU<.638f)executionMark=mark;
        Vector3 local=root.InverseTransformPoint(executionMark);
        // Finish the approach before planting. Adapt the stance to the
        // available distance without changing the gameplay root or timing.
        if(first||u<.523f||lastActionU<.523f)
            executionOffset=Clamp(local.z-2.484f,-.89f,.39f);
        float set=S(.075f,.348f,u)*S(1,.794f,u);
        f.pivot.p.z+=executionOffset*set;
        float gather=S(0,.35f,u),plant=S(.282f,.453f,u),coil=S(.119f,.462f,u);
        float unwind=S(.444f,.64f,u),drive=S(.501f,.645f,u);
        float shock=Bump(.625f,.651f,.698f,u),press=S(.659f,.742f,u);
        float draw=S(.756f,.894f,u),returning=S(.849f,1,u);
        float weight=S(0,.174f,u)*(1-returning);
        float targetHeight=Clamp(local.y-1.32f,-.49f,.65f);
        float impact=drive*(1-draw);
        float strain=Sin((u-.638f)*186)*Bump(.638f,.659f,.71f,u);
        float balance=.087f*coil-.118f*unwind-.057f*press+.113f*draw;
        float sink=-.118f*gather+.072f*plant-.097f*unwind-.034f*shock
            -.063f*press+.132f*draw+.128f*targetHeight*impact;
        float lean=-.057f*coil+.129f*unwind+.036f*press-.14f*draw;
        var belt=V(balance,sink,lean);
        float twist=31*coil-43*unwind-17*press+41*draw;
        f.belt.Toward(belt,Q(0,.63f*twist),weight);
        f.spine.Toward(belt+Y(1.02f),Q(8-24*coil+34*unwind+5*shock+
            12*press-31*draw-8*targetHeight*impact,twist,-8*coil+12*unwind+7*press-12*draw),weight);
        f.neck.q=Quaternion.Slerp(f.neck.q,Q(1+14*coil-23*unwind-4*press+13*draw-
            16*targetHeight*impact,-.79f*twist,5*coil-9*unwind),weight);

        // A two-handed lift off the right shoulder, a delayed blade, then
        // a short recoil at contact and a pull back across the left hip.
        float lift=S(.062f,.406f,u),arc=Sin(PI*drive);
        float cut=S(.505f,.666f,u);
        Vector3 load=VL(V(.15f,1.19f,.503f),V(.274f,1.934f,.263f),lift);
        load+=V(.08f,-.048f,-.046f)*Bump(.344f,.46f,.544f,u);
        Vector3 handle=VL(load,V(.041f,1.177f+.468f*targetHeight,.697f),drive);
        handle+=V(.078f,.208f,.133f)*arc+V(0,.017f,-.027f)*shock;
        handle+=V(-.197f,-.2f,.011f)*press+V(.003f,.006f,-.004f)*strain;
        handle=VL(handle,V(-.219f,1.269f,.447f),draw)+Y(.128f*Bump(.821f,.889f,.96f,u));
        float pitch=-12-108*lift+129*cut+17*press-58*draw;
        float yaw=13+12*lift-26*cut-26*press+4*draw;
        f.blade.Toward(handle,Q(pitch,yaw,-13-14*cut+22*draw),weight);
        f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,45+12*coil-14*drive),weight);
        f.twistL=Quaternion.Slerp(f.twistL,Q(0,0,-36-9*coil+8*drive),weight);
        f.off=0;
        f.lag+=weight*(1.17f*coil-2.48f*unwind+.55f*shock+2.12f*draw);
        f.power=weight*(.5f+.5f*plant);
    }

    void Overhead(ref BodyPose f,Performance h,float u,float clock){
        bool charging=h.act==Act.Wind;
        float strength=charging?u:Lerp(h.weight,1,S(0,.292f,u));
        if(charging&&linkFrom!=Act.Rest)strength=S(.159f,.661f,u);
        if(h.act==Act.Crush&&linkFrom!=Act.Rest)strength=Lerp(S(.159f,.661f,h.weight),1,S(0,.226f,u));
        float strike=charging?0:S(.304f,.651f,u);
        float follow=charging?0:S(.725f,1,u);
        float a=strength*(1-follow),arc=Sin(strike*PI);
        float quake=.012f*Sin(23*clock)*a*(1-strike);
        float tilt=Clamp(h.pitch,-36,25);
        f.Shift(V(-.046f*strike,.081f-.206f*strike,-.086f+.233f*strike)*a);
        f.spine.q=Quaternion.Slerp(f.spine.q,Q(-16+56*strike+tilt*.23f,15-27*strike,-7+9*strike),a);
        f.neck.q=Quaternion.Slerp(f.neck.q,Q(16-36*strike,-11+15*strike,4),a);
        f.belt.q=Quaternion.Slerp(f.belt.q,Q(0,14-23*strike),a);
        float endPitch=23+Min(0,tilt)*.55f;
        Vector3 p=V(.082f-.135f*strike,2.057f-1.089f*strike+quake,.315f+.313f*strike+.261f*arc);
        Quaternion q=Q(-116+(116+endPitch)*strike+tilt*.53f*arc,11-16*strike,9-19*strike);
        f.blade.Toward(p,q,a);
        f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,49),a);
        f.twistL=Quaternion.Slerp(f.twistL,Q(0,0,-47),a);
        f.lag+=a*(.146f-.29f*strike);f.power=a;
    }

    Vector3 DodgeLocal(Performance h){
        var dir=XZ(root.InverseTransformDirection(h.evade));
        return dir.sqrMagnitude>.001f?dir.normalized:F;
    }
    void EvadePose(ref BodyPose f,Performance h,float u){
        var dir=DodgeLocal(h);
        bool roll=h.act==Act.Roll;
        float push=Bump(-.06f,.297f,.978f,u),tuck=roll?S(.031f,.243f,u)*S(.941f,.698f,u):0;
        float land=Bump(.662f,.829f,.986f,u);
        f.tuck=tuck;
        f.Shift(dir*(.164f*push-.091f*land)-Y(.218f*push+.11f*land+.072f*tuck));
        f.Turn(23*dir.z*push+39*tuck,13*dir.x*push,-31*dir.x*push+12*tuck,.31f);
        f.neck.q=Q(24*tuck,-16*tuck,0)*f.neck.q;
        // The cuirass travels a long way during an oblique roll. Carry the
        // handle relative to it instead of leaving the fists in actor space.
        Vector3 brace=f.spine.p+f.spine.q*V(.156f,.207f,.371f);
        f.blade.Toward(brace,Q(-8,83,56),push);
        f.free.Toward(f.spine.p+f.spine.q*V(-.284f,.226f,.365f),Q(-45,-21,-19),push);
        f.power=push;
        if(!roll)return;
        float k=S(.091f,.873f,u);
        Vector3 axis=Vector3.Cross(U,dir);
        Vector3 across=axis.z<-.001f||Abs(axis.z)<=.001f&&axis.x<0?-axis:axis;
        var spin=Quaternion.AngleAxis(360*k,axis);
        var pivot=V(0,.724f,.067f);
        f.pivot=new Joint(pivot-spin*pivot-Y(.151f*tuck),spin);
        // Carry low across the tuck, then lift clear of the belt before turning the pommel in.
        float lift=Lerp(.17f,.357f,S(.61f,.8f,u));
        var binding=f.spine.p+f.spine.q*V(.039f+.13f*across.z,lift,.38f+.101f*across.z);
        f.blade.Toward(binding+across*.108f,Quaternion.LookRotation(across,U)*Q(0,0,72),
            S(0,.147f,u)*S(.983f,.84f,u));
        f.blade.p+=X(.06f*Bump(.788f,.89f,.98f,u));
        f.twistR=Quaternion.Slerp(f.twistR,Q(0,0,-16),tuck);
        f.twistL=Quaternion.Slerp(f.twistL,Q(0,0,-39),tuck);
    }
}
