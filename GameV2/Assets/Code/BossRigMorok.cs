using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    readonly Quaternion[] gripBend={I,I};
    internal Vector3 GripPoint(int s,Vector3 local){
        var pivot=V(s*.105f,-.317f,.299f);
        float weight=S(.174f,.684f,-local.y)*Max(S(-.471f,-.241f,s*local.x),S(.524f,.648f,local.z));
        return VL(local,pivot+gripBend[s>0?1:0]*(local-pivot),weight);
    }
    static Vector3 Nail(int s)=>V(-s*.216f,-1.061f,.852f);
    static Vector3 WingPoint(int s,int j){
        switch(j){
            case 0:return V(s*.86f,.86f,-.591f);
            case 1:return V(s*1.666f,1.194f,-.43f);
            case 2:return V(s*2.634f,1.012f,-.31f);
            case 3:return V(s*3.563f,.7f,-.275f);
            case 4:return V(s*4.283f,.209f,-.112f);
            case 5:return V(s*4.382f,-.778f,.13f);
            case 6:return V(s*4.39f,-1.815f,.511f);
            case 7:return V(s*4.26f,-2.624f,.816f);
            case 8:return V(s*.216f,.141f,-.35f);
            case 9:return V(s*1.188f,1.486f,-.38f);
            case 10:return V(s*1.21f,-.067f,-.668f);
            case 11:return V(s*2.029f,.112f,-.478f);
            case 12:return V(s*2.805f,-.21f,-.216f);
            default:return V(s*3.556f,-.551f,.031f);
        }
    }

    // Same pivots, YXZ angles and cubic falloff as the original vertex morphs.
    // Moving the hit sockets separately keeps both the source mesh and its GPU morph intact.
    void FlexSockets(int i,int s,float a,bool action){
        float grip=action?Sin(a):0,swell=action?.5f-.5f*Cos(a):0;
        float beat=action?Sin(2*a-1.11f):0;
        var bend=Q((.083f*Cos(a)+.412f*swell-.26f*grip)*Rad2Deg,s*.07f*swell*Rad2Deg,s*.112f*swell*Rad2Deg);
        gripBend[i]=bend;
        edge[i].localPosition=GripPoint(s,Nail(s));
        var pivot=V(s*1.126f,1.576f,-.316f);
        bend=Q(.036f*beat*Rad2Deg,s*(.049f*Cos(a)+.324f*beat)*Rad2Deg,s*(.016f*Sin(a)+.053f*beat)*Rad2Deg);
        for(int j=0;j<WingSamples;j++){
            var p=WingPoint(s,j);
            rib[i,j].localPosition=VL(p,pivot+bend*(p-pivot),S(.97f,3.14f,Abs(p.x)));
        }
    }

    // The heels and toes belong to the same uninterrupted mesh. Counter the
    // motion of the loaded sole at the pelvis without changing gameplay root.
    static float HeelRoll(float stance){
        // Near-constant yaw across midstance, rounded through weight transfer.
        float d=Min(stance,.5f-stance);
        float edge=Max(0,.085f-d);
        return Sign(.25f-stance)*(1-4*d-2*edge*edge/.085f);
    }
    float stepTurn;
    Vector3 SoleShift(float stance,bool left,Quaternion lean,Vector3 offset,float walk){
        var sole=left?V(-1.907f,.002f,.202f):V(2.087f,.002f,.782f);
        var drift=(stance-.25f)*2.22f*travel;
        var error=XZ(Q(0,-stepTurn*(stance-.25f))*sole-lean*sole-offset-drift);
        float load=S(0,.136f,Min(stance,.5f-stance))*walk;
        return Vector3.ClampMagnitude(error,.24f)*(.94f*load);
    }
    void AnimateCantor(Motion m,BeastPose pose,float clip,bool action){
        float u=m.u,t=m.t,swing=m.side,down=m.drop,dead=m.death;
        float hook=m.hook?Window(0,.274f,.67f,.981f,u):0;
        float cut=S(.342f,.634f,u),arc=Sin(PI*cut);
        float slam=m.hammer||m.toll?Window(.01f,.31f,.766f,.984f,u):0;
        float strike=S(.486f,.658f,u),wind=slam*(1-strike),crush=slam*strike;
        float jump=m.sky||m.bound?1:0;
        float launch=m.sky?.114f:.177f,land=m.sky?.749f:.66f;
        float load=jump*Bump(0,launch,launch+.128f,u);
        float air=jump*Window(launch,launch+.118f,land-.109f,land,u);
        float dive=S(m.sky?.555f:.435f,land,u);
        float impact=jump*Bump(land-.087f,land+.012f,.967f,u);
        float flare=m.howl?Bump(0,.119f,.334f,u):0;
        float recoil=Bump(.64f,.689f,.782f,u)*slam;
        pose.high=m.sky?air:0;
        float mantle=m.phase*(1-Max(hook,Max(slam,jump)));
        float snarl=mantle*(.63f+.37f*Sin(m.pulse*19));
        float wingBeat=m.rage?Bump(.142f,.336f,.533f,u)-.72f*Bump(.422f,.548f,.743f,u):0;
        float chime=m.rage?Sin(32*Max(0,u-.336f))*Exp(-4.3f*Max(0,u-.336f)):0;

        // Alternate weight across the two taloned feet of the continuous lower body.
        // During collapse the knees fold under the thorax around the original hip pivot.
        float sway=Sin(m.beat)*m.walk,step=Cos(m.beat)*m.walk;
        float rock=4.8f*sway+2.25f*(legPain[0]-legPain[1]);
        float basePitch=6.5f*crush+4.4f*hook*arc+6*impact-8*air*(1-dive);
        float buckle=78*down+8*dead;
        var hip=V(0,2.065f,-.14f);
        var pivot=Q(buckle);
        float stance=Repeat(gait,.5f);
        bool left=Repeat(gait,1)<.5f;
        float stride=HeelRoll(stance)*(left?1:-1)*m.walk;
        var lean=Q(basePitch,15.95f*stride*travel.z,rock);
        var offset=V(-.142f*sway+.088f*m.turn,Abs(Sin(rock*Deg2Rad))*1.81f,.144f*crush);
        if(m.walk>0)offset+=SoleShift(stance,left,lean,offset,m.walk*(1-down));
        offset+=V(.193f*swing*down,-.074f*m.shock+.084f*m.jolt,down*.131f-.184f*m.jolt);
        float sink=Max(0,hip.y-2.065f*Cos(buckle*Deg2Rad)-1.242f*Sin(buckle*Deg2Rad));
        n[0].SetLocalPositionAndRotation(offset+lean*(hip-pivot*hip)-Y(sink),lean*pivot);
        if(Pos.y<.24f)GroundCantor();
        float pitch=9*m.walk+12*flare-14*m.call+hook*(4+24*arc+12*cut)
            -18*wind+54*crush+3*recoil+17*load+36*impact+air*(-9+39*dive)
            -6*m.hurt-22*m.jolt+5*m.shock-5*m.torso+6*snarl+14*m.gather-9*m.burst+5*m.echo;
        float twist=swing*hook*(33-74*cut)+m.turn*9-12.4f*step*travel.z;
        float roll=-rock*.83f-m.veer+12*m.turn+swing*(hook*(10-19*cut)+6*down+9*dead);
        AddRot(body,pitch-17*down+12*dead,twist,roll);
        if(down>0){
            var goal=Q(60-20*m.jolt+7*dead+3*m.shock-3.1f*m.bounce,8*swing*dead,roll);
            body.localRotation=Quaternion.Slerp(body.localRotation,Quaternion.Inverse(lean*pivot)*goal,down);
        }
        // Keep the mouth and its flexing lining on the same hinge through the roar.
        float jaw=7*m.call+6*m.jolt+8*m.head+3*air+5*dead+4*snarl+7*m.burst+3*chime;
        AddRot(n[25],jaw);AddRot(n[32],jaw);
        AddRot(face,-pitch*.73f-17*m.head-18*down+12*dead+5*m.call*Sin(29*u),-.78f*twist,8*m.turn-9*swing*down+8*wingBeat+4*m.bounce);
        if(m.collapse)YieldToBlade(m,n[0],body);
        float ring=m.toll?Window(.084f,.213f,.623f,.87f,u):0;
        float swingBell=12*Sin(25*u)*ring-14*m.open-16*air+13*m.jolt-13*crush+6*step;
        swingBell+=23*m.weak+9*m.torso-17*m.gather+21*chime-11*m.tail+8*m.bounce;
        float rollBell=13*sway-11*swing*arc*hook+8*m.turn+13*swing*m.weak+9*snarl*Sin(m.pulse*15);
        AddRot(bell,swingBell,0,rollBell);
        AddRot(n[61],swingBell*.7f,0,rollBell*.7f);
        AddRot(n[65],31*ring*Sin(31*u-1)+24*m.jolt-36*m.weak-32*chime+16*m.bounce,0,15*step);
        AddRot(n[87],-21*air-8*crush+6*step+12*m.torso-10*m.burst,8*sway,-5*rock);

        for(int i=0;i<2;i++){
            int s=2*i-1;
            var arm=arms[i];
            FlexSockets(i,s,Tau*clip/3.95f,action);
            AddRot(n[i==0?83:79],-18*air-12*s*step,4*sway,s*(4*m.call+8*air));
            float pain=armPain[i],loss=lost[i]?S(0,.322f,brokenTime[i]):0;
            float pull=lost[i]?Bump(.01f,.203f,.723f,brokenTime[i]):0;
            AddRot(arm.upper,-12*s*step-15*m.call-17*pain-24*pull+11*loss,
                -s*(7*air-21*loss),s*(12*m.call+18*air+7*pain-14*loss));
            AddRot(arm.lower,-13*pain-38*loss-13*pull+11*air,7*s*sway,-9*s*m.call);
            AddRot(arm.tip,15*air+9*m.call-9*pain,4*s*step,7*step);
            // The wrists curl over the bell before the two wings snap open.
            float clench=gripSnap[i].Value;
            AddRot(arm.upper,11*m.gather-23*m.burst-8*snarl,
                s*(29*m.gather-16*m.burst),s*(24*m.burst-12*m.gather+6*snarl));
            AddRot(arm.lower,-13*m.gather-9*clench,s*(13*m.gather+7*m.echo),0);
            AddRot(arm.tip,16*clench+14*m.gather-12*m.burst+7*snarl,0,s*(9*clench-14*m.echo));
            if(m.hook&&s==swing){
                // The arc passes through x=0 on the AI contact frame, u=.488.
                Vector3 goal=Bez(V(3.24f*s,3.03f,.246f),V(.74f*s,.702f,5.94f),V(-1.69f*s,.606f,2.04f),cut);
                goal.x-=.7575f*s*arc;
                var dir=V(s*(.29f-.99f*cut),-.818f-.21f*cut,.59f+.38f*arc);
                Strike(i,goal,dir,V(s*1.27f,.46f,-1.06f),s*(24-69*cut),hook);
            }
            if(slam>0&&(m.hammer||s==swing)){
                Vector3 raised=V(s*1.93f,5.98f,1.472f),ground=V(s*(m.hammer?.637f:.315f),.044f,3.46f);
                var goal=Bez(raised,V(s*1.51f,4.27f,5.01f),ground,strike);
                var dir=VL(V(.24f*s,.78f,.793f),V(-.31f*s,-1.144f,.623f),strike);
                Strike(i,goal,dir,V(s*1.2f,.23f,-1.418f),s*(22-25*strike),slam);
            }
            if(m.toll&&s!=swing){
                float brace=Window(.492f,.627f,.783f,.939f,u);
                Strike(i,V(s*2.09f,.147f,2.24f),V(.19f*s,-.744f,.92f),V(s,.34f,-.91f),s*13,brace);
            }
            if(jump>0){
                float p=Window(launch,launch+.187f,land+.063f,.961f,u);
                var goal=VL(V(s*2.38f,2.52f,1.946f),V(s*1.263f,.065f,3.266f),dive);
                Strike(i,goal,V(-s*.13f,-.88f,.642f),V(s,.5f,-1.07f),7*s,p);
            }
            if(down>0){
                Vector3 goal=V(s*(2.127f+.55f*dead),.107f+.046f*dead+.051f*Sin(t*2)*(1-dead),2.289f-.6f*dead);
                if(lost[i])Strike(i,V(s*1.647f,.256f,1.52f),-U,V(s,.1f,-.28f),0,down*loss,true);
                else Strike(i,goal,V(.161f*s,-.682f,.95f),V(s,.21f,-.816f),s*dead*49,down);
            }

            var wing=n[i==0?54:47];
            float beat=air*Sin((m.sky?9:4)*PI*(u-launch)/(land-launch)-.65f);
            float fold=S(4,9,Abs(Pos.x))*.53f+.29f*hook+.4f*crush+.46f*load+.22f*down;
            float broken=wings[i].ruin;
            float flap=beat*(1-.114f*broken)+m.call*.46f*Sin(22*u)+.31f*wind-.25f*crush;
            flap+=.88f*wingBeat+.26f*snarl*Sin(m.pulse*14+s*.31f)+.21f*m.torso;
            if(Intact==0)flap+=.51f*wind-.77f*slam*Sin(PI*strike);
            AddRot(wing,-.72f*(pitch+basePitch)-42*down+10*flap,
                s*(32*fold+29*flap+4*broken+12*wingPain[i]),
                s*(17*flap+8*m.call-3*broken+11*wingPain[i]-4*down));
            if(dead>0){
                // The long spars lag behind the torso and settle broadside on the floor.
                var flat=root.rotation*Q(0,s*49)*Q(0,0,-s*(20-4*m.bounce))*Q(78+6*m.tail);
                float settle=S(.232f+.03f*s,.732f+.03f*s,u);
                wing.rotation=Quaternion.Slerp(wing.rotation,flat,settle);
            }
            // Stop the low outer spur from slicing through the nave on a downstroke.
            var toe=rib[i,7].position;
            float height=.026f-toe.y;
            if(height>0){
                Vector3 lever=toe-wing.position;
                float reach=Max(.001f,lever.magnitude);
                float rise=Asin(Clamp((lever.y+height)/reach,-1,1))-Asin(Clamp(lever.y/reach,-1,1));
                var axis=Vector3.Cross(lever,U);
                if(axis.sqrMagnitude>.0001f)wing.rotation=Quaternion.AngleAxis(rise*Rad2Deg,axis)*wing.rotation;
            }
        }
    }
}
