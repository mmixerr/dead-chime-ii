using UnityEngine;
using static UnityEngine.Mathf;
using static R;
using System;
using System.Text;
using System.Globalization;

// The -audit Knight entry point is called synchronously after BeginPlay.
// Exercise the loaded actor, its own meshes, sockets and the room colliders.
// This does not start actions, spend ammunition, spawn actors or deal damage.
public sealed partial class Chime
{
    sealed class KnightSurvey
    {
        const float SolePivot=.106f;
        readonly Knight k;
        readonly Transform socket,barrel;
        readonly Vector3 inset;
        static readonly Vector3 Seam=V(0,1.554f,-.145f);
        static readonly Vector3 Edge=Seam+V(.274f,-1.35f,-.457f);
        struct Series
        {
            public int count,held,both;
            public float grip,off,reach,foot,tipStep,bladeStep,clothStep,spin,elbowStep,shoulderStep;
        }
        readonly Series[] byAct=new Series[Enum.GetValues(typeof(Act)).Length];
        readonly Vector3[] oldSole=new Vector3[2],oldElbow=new Vector3[2],oldShoulder=new Vector3[2];
        readonly bool[] planted=new bool[2];
        Quaternion oldBlade,oldCloth,oldPivot;
        Vector3 oldTip;
        bool linked,lastHeld;
        int samples,grips,pairs,free,shots,steps,wallFrames,blocked,grounded,rolls;
        int cut,back,reap,braced,fistImpacts;
        float foreGap,fistError,minBlade=100,minHandle=100,minRadius=100;
        Act closeBlade,closeHilt;
        float bladeAt,hiltAt;
        float rightGap,leftGap,gunGap,handleError,armError,legError,reach,tipError;
        float soleLow=100,soleHigh=-100,tipLow=100,tipHigh=-100,edgeLow=100;
        float seamError,cornerError,clothLengthError,clothStep,clothTravel,slip;
        float wallTurn,through,barrelLength,rollMin=1000,rollMax,rollTravel;
        float releaseError,detachedMotion,peakRootTurn,previousX;
        string failure;
        Act worst;
        float worstTime;

        public KnightSurvey(Knight knight){
            k=knight;
            socket=k.rig.Find("swordGrip");
            var gunNodes=k.gun.GetComponentsInChildren<Transform>(true);
            foreach(var tr in gunNodes)if(tr.name=="Ствол с перфорированным кожухом"){barrel=tr;break;}
            inset=socket.localPosition;
        }

        public void BreakTrack(){
            linked=false;
            planted[0]=planted[1]=false;
        }

        // Same clip boundaries for each clock. Use full steps and let the last
        // one overrun the event as in TickActions, rather than rounding every
        // clip to an integral number of evenly spaced samples.
        public void Clock(int hz,Vector3 start,Quaternion facing,float time){
            int tick=0,paired=0,fore=0,shotsSeen=0,releases=0;
            float pairGap=0,frontGap=0,gunError=0,supportGap=0,clearance=100;
            float roll=0,release=0,worstElbow=0,seamDrift=0,catchAt=-1;
            k.root.SetPositionAndRotation(start,facing);
            Fresco.time=time;
            var pose=new Performance{forward=k.Front,evade=k.Front};
            k.ChangePose(Act.Rest,Act.Rest,1);
            k.Animate(pose,.25f);
            Vector3 left=k.arms[0].bend,right=k.arms[1].bend;
            void Clip(Act act,float duration){
                k.ChangePose(pose.act,act,pose.u);
                pose.act=act;pose.u=0;
                bool blast=act==Act.Blast;
                float elapsed=0;
                while(elapsed<duration){
                    int rate=hz>0?hz:(tick%4==0?30:tick%4==1?60:tick%4==2?45:50);
                    tick++;
                    float dt=1f/rate,prev=pose.u;
                    elapsed+=dt;Fresco.time+=dt;
                    float u=pose.u=Clamp01(elapsed/duration);
                    pose.aim=blast?1:0;
                    pose.gun=Lerp(pose.gun,pose.aim,Dmp(20,dt));
                    bool approaching=blast&&u>=.50f&&!pose.held;
                    pose.receiving=approaching&&hz!=0;
                    // This is a staged approach to the live hand, not a second
                    // simulation of the damage sweep or the flight controller.
                    if(!pose.held){
                        if(approaching){
                            float gap=Max(0,(.81f-u)*duration*24);
                            k.sword.SetPositionAndRotation(k.RH+k.Front*gap,k.bladeAngle);
                        }else k.sword.SetPositionAndRotation(k.Pos+Y(1.37f)+k.Front*5.7f,facing);
                    }
                    var pivot=k.motion.localRotation;
                    if(act==Act.Roll)k.root.position=start+k.Front*(3.5f*(.32f*u+.68f*Ease(u)));
                    k.Animate(pose,dt);
                    if(act==Act.Roll)roll+=Quaternion.Angle(pivot,k.motion.localRotation);
                    seamDrift=Max(seamDrift,Vector3.Distance(k.chest.TransformPoint(Seam),k.cape.TransformPoint(Seam)));
                    if(blast){
                        worstElbow=Max(worstElbow,Max(Vector3.Distance(left,k.arms[0].bend),Vector3.Distance(right,k.arms[1].bend)));
                        if(prev<.182f&&u>=.182f){pose.shots--;shotsSeen++;}
                        if(u>=.182f){
                            gunError=Max(gunError,Vector3.Distance(k.arms[0].tip.TransformPoint(inset),k.gun.position));
                            float gap=Vector3.Distance(socket.position,barrel.TransformPoint(V(0,-.051f,.262f)));
                            if(u<.5f){supportGap=Max(supportGap,gap);fore++;}
                            if(u>=.81f){
                                clearance=Min(clearance,gap);
                                if(!pose.held){
                                    k.sword.SetPositionAndRotation(k.RH,k.bladeAngle);
                                    pose.held=true;
                                }
                            }
                        }
                    }
                    left=k.arms[0].bend;right=k.arms[1].bend;
                    if(pose.held){
                        frontGap=Max(frontGap,Vector3.Distance(socket.position,k.sword.position));
                        if(act==Act.Roll||act==Act.Rest&&elapsed>.21f||act==Act.Catch&&u>=.55f){
                            float error=Vector3.Distance(k.arms[0].tip.TransformPoint(inset),k.sword.TransformPoint(Z(-Arsenal.SecondGrip)));
                            pairGap=Max(pairGap,error);paired++;
                            if(act==Act.Catch&&catchAt<0)catchAt=elapsed;
                        }
                    }
                    if(act==Act.Throw&&prev<.49f&&u>=.49f){
                        releases++;
                        release=Max(release,Vector3.Angle(k.sword.forward,pose.forward));
                        pose.held=false;
                    }
                }
            }
            Clip(Act.Throw,.609f);
            Clip(Act.Blast,.551f);
            Clip(Act.Rest,.49f);
            Clip(Act.Roll,.626f);
            Clip(Act.Throw,.609f);
            Clip(Act.Reach,.36f);
            pose.held=true;
            Clip(Act.Catch,.363f);
            bool ok=shotsSeen==1&&releases==2&&paired>0&&fore>0&&catchAt>0&&clearance>.14f&&clearance<100&&
                pairGap<.0015f&&frontGap<.0015f&&supportGap<.0015f&&gunError<.0015f&&
                release<.25f&&seamDrift<.001f&&roll>345&&roll<375;
            Debug.Log(FormattableString.Invariant($"KNIGHT CLOCK hz={hz} ok={ok} n={tick} paired={paired} fore={fore} gripMM={frontGap*1000:F3}/{pairGap*1000:F3} gunMM={gunError*1000:F3}/{supportGap*1000:F3} separated={clearance:F3} catchS={catchAt:F3} releaseDeg={release:F2} spin={roll:F1} seamMM={seamDrift*1000:F3} blastElbow={worstElbow:F3}"));
            if(!ok)throw new InvalidOperationException("Knight clock failed at "+hz);
        }
        public void StartRoll(){rollTravel=0;}
        public void EndRoll(){
            rollMin=Min(rollMin,rollTravel);rollMax=Max(rollMax,rollTravel);rolls++;
        }
        public void Wall(Quaternion before,RaycastHit hit,bool touched){
            wallFrames++;
            float angle=Quaternion.Angle(before,k.sword.rotation);
            wallTurn=Max(wallTurn,angle);
            if(touched&&angle>.1f){
                blocked++;
                through=Max(through,-Vector3.Dot(k.Tip-hit.point,hit.normal));
            }
        }
        static bool Finite(float a)=>!float.IsNaN(a)&&!float.IsInfinity(a);
        void BodyDistance(Vector3 point,float radius,Performance p){
            var x=k.sword.InverseTransformPoint(point);
            float metal=Vector3.Distance(x,V(Clamp(x.x,-.022f,.022f),Clamp(x.y,-.164f,.164f),Clamp(x.z,.175f,2.38f)))-radius;
            float binding=Vector3.Distance(x,Z(Clamp(x.z,-.43f,.06f)))-radius-.033f;
            if(metal<minBlade){minBlade=metal;closeBlade=p.act;bladeAt=p.u;}
            if(binding<minHandle){minHandle=binding;closeHilt=p.act;hiltAt=p.u;}
        }
        void Check(bool good,string message,Performance p){
            if(!good&&failure==null)failure=message+" "+p.act+" u="+p.u.ToString("F4",CultureInfo.InvariantCulture);
        }

        public void Sample(Performance p,bool rear,bool firearm,float prevU,Vector3 freePos,Quaternion freeAngle){
            ref Series r=ref byAct[(int)p.act];
            r.count++;samples++;
            var inv=Quaternion.Inverse(k.root.rotation);
            var q=inv*k.sword.rotation;
            Vector3 localTip=k.root.InverseTransformPoint(k.Tip);
            Vector3 front=q*F;
            float radius=Vector3.Distance(k.Tip,k.sword.position);
            tipError=Max(tipError,Abs(radius-Arsenal.Tip));
            Check(Finite(radius+localTip.sqrMagnitude+k.Muzzle.sqrMagnitude+k.Eye.sqrMagnitude),"invalid weapon or head",p);
            if(p.held){
                grips++;r.held++;
                BodyDistance(k.chest.TransformPoint(Y(1.439f)),.179f,p);
                BodyDistance(k.chest.TransformPoint(V(0,1.238f,.016f)),.165f,p);
                BodyDistance(k.pelvis.TransformPoint(Y(.951f)),.16f,p);
                BodyDistance(k.head.position,.146f,p);
                // The socket on the glove, rather than RH copied from the IK target.
                float rg=Vector3.Distance(socket.position,k.sword.position);
                float left=Vector3.Distance(k.arms[0].tip.TransformPoint(inset),k.sword.TransformPoint(Z(-Arsenal.SecondGrip)));
                rightGap=Max(rightGap,rg);r.grip=Max(r.grip,rg);
                if(rear){
                    pairs++;r.both++;
                    leftGap=Max(leftGap,left);r.off=Max(r.off,left);
                    Check(left<.0015f,"rear grip",p);
                }
                Check(rg<.0015f,"lead grip",p);
                Check(Quaternion.Angle(socket.rotation,k.sword.rotation)<.25f,"guard rotation",p);
                tipLow=Min(tipLow,localTip.y);tipHigh=Max(tipHigh,localTip.y);
                if(linked&&lastHeld){
                    float jump=Vector3.Distance(oldTip,localTip);
                    r.tipStep=Max(r.tipStep,jump);
                    r.bladeStep=Max(r.bladeStep,Quaternion.Angle(oldBlade,q));
                    if(front.z>.8f&&front.x*previousX<=0&&Abs(front.x-previousX)>.00001f){
                        if(p.act==Act.Cut&&p.u>=.349f&&prevU<=.667f)cut++;
                        if(p.act==Act.Back&&p.u>=.349f&&prevU<=.667f)back++;
                        if(p.act==Act.Reap&&p.u>=.224f&&prevU<=.787f)reap++;
                    }
                }
                if(p.act==Act.Throw&&prevU<.49f&&p.u>=.49f)
                    releaseError=Max(releaseError,Vector3.Angle(k.sword.forward,p.forward));
            }else{
                free++;
                if(p.act==Act.Punch&&prevU<.423f&&p.u>=.423f){
                    fistImpacts++;
                    fistError=Max(fistError,Vector3.Angle(-k.arms[p.mir?0:1].tip.up,k.Front));
                }
                float delta=Vector3.Distance(freePos,k.sword.position);
                detachedMotion=Max(detachedMotion,delta);
                Check(delta<.0001f&&Quaternion.Angle(freeAngle,k.sword.rotation)<.25f,"free sword overwritten",p);
            }
            if(firearm){
                shots++;
                float gun=Vector3.Distance(k.arms[0].tip.TransformPoint(inset),k.gun.position);
                gunGap=Max(gunGap,gun);
                barrelLength=Max(barrelLength,Vector3.Distance(k.gun.position,k.Muzzle));
                Check(gun<.0015f,"gun hand",p);
                if(!p.held&&p.act==Act.Blast){
                    braced++;
                    float hand=Vector3.Distance(barrel.TransformPoint(V(0,-.051f,.262f)),k.arms[1].tip.TransformPoint(inset));
                    foreGap=Max(foreGap,hand);
                    Check(hand<.0015f,"fore-end",p);
                }
            }
            oldBlade=q;oldTip=localTip;previousX=front.x;lastHeld=p.held;

            for(int i=0;i<2;i++){
                Limb a=k.arms[i],leg=k.legs[i];
                Vector3 shoulder=a.upper.position,elbow=a.lower.position,wrist=a.tip.position;
                float span=Vector3.Distance(shoulder,wrist);
                minRadius=Min(minRadius,span);
                reach=Max(reach,span);r.reach=Max(r.reach,span);
                armError=Max(armError,Max(Abs(Vector3.Distance(shoulder,elbow)-a.a),
                    Abs(Vector3.Distance(elbow,wrist)-a.b)));
                handleError=Max(handleError,Vector3.Distance(a.end,a.tip.TransformPoint(inset)));
                var ankle=leg.tip.TransformPoint(Y(SolePivot));
                float residual=Max(Abs(Vector3.Distance(leg.upper.position,leg.lower.position)-leg.a),
                    Abs(Vector3.Distance(leg.lower.position,ankle)-leg.b));
                legError=Max(legError,residual);
                Check(residual<.001f,i==0?"left leg":"right leg",p);
                Check(Finite(span+elbow.sqrMagnitude+ankle.sqrMagnitude+leg.lower.position.sqrMagnitude),"invalid joint",p);
                Check(span<=a.a+a.b+.001f&&span>=Abs(a.a-a.b)-.001f,"arm range",p);

                Vector3 sole=leg.tip.position;
                float dz=leg.tip.forward.y;
                float height=sole.y-k.Pos.y-Max(-.223f*dz,.083f*dz)-.063f*Abs(leg.tip.right.y);
                soleLow=Min(soleLow,height);soleHigh=Max(soleHigh,height);
                r.foot=Max(r.foot,height);
                bool down=Abs(height)<.004f&&Abs(dz)<.035f;
                if(down)grounded++;
                if((k.footfalls&(1<<i))!=0)steps++;
                if(linked){
                    if(planted[i]&&down&&p.act==Act.Rush&&p.u>.2f)
                        slip=Max(slip,XZ(sole-oldSole[i]).magnitude);
                    r.shoulderStep=Max(r.shoulderStep,Vector3.Distance(oldShoulder[i],k.root.InverseTransformPoint(shoulder)));
                    r.elbowStep=Max(r.elbowStep,Vector3.Distance(oldElbow[i],k.root.InverseTransformPoint(elbow)));
                }
                planted[i]=down;
                oldSole[i]=sole;oldShoulder[i]=k.root.InverseTransformPoint(shoulder);oldElbow[i]=k.root.InverseTransformPoint(elbow);
            }

            // This measures the transform and the analytical hem point, not
            // the individual GPU-deformed fringe vertices.
            Transform cloth=k.cape;
            Vector3 seam=cloth.TransformPoint(Seam),edge=cloth.TransformPoint(Edge);
            seamError=Max(seamError,Vector3.Distance(k.chest.TransformPoint(Seam),seam));
            for(int i=-1;i<=1;i+=2){
                var corner=Seam+X(.17f*i);
                cornerError=Max(cornerError,Vector3.Distance(k.chest.TransformPoint(corner),cloth.TransformPoint(corner)));
            }
            edgeLow=Min(edgeLow,edge.y-k.Pos.y);
            clothLengthError=Max(clothLengthError,Abs(Vector3.Distance(edge,seam)-(Edge-Seam).magnitude));
            Check(Finite(edge.sqrMagnitude+seam.sqrMagnitude),"invalid cloak",p);
            if(linked){
                float angle=Quaternion.Angle(cloth.localRotation,oldCloth);
                if(angle>clothStep){clothStep=angle;worst=p.act;worstTime=p.u;}
                clothTravel+=angle;
                r.clothStep=Max(r.clothStep,angle);
                float turn=Quaternion.Angle(k.motion.localRotation,oldPivot);
                peakRootTurn=Max(peakRootTurn,turn);
                if(p.act==Act.Roll)rollTravel+=turn;
                r.spin+=turn;
            }
            oldPivot=k.motion.localRotation;oldCloth=cloth.localRotation;linked=true;
        }

        public void Finish(){
            int actions=0;
            var rows=new StringBuilder(2400);
            for(int i=0;i<byAct.Length;i++){
                Series m=byAct[i];
                if(m.count==0)continue;
                actions++;
                rows.AppendFormat(CultureInfo.InvariantCulture,
                    "\n{0} n={1} held={2} both={3} gripMM={4:F3}/{5:F3} reach={6:F3} footHigh={7:F3} shoulderStep={8:F3} elbowStep={9:F3} tipStep={10:F3} bladeDeg={11:F1} capeDeg={12:F1} spin={13:F1}",
                    (Act)i,m.count,m.held,m.both,m.grip*1000,m.off*1000,m.reach,m.foot,m.shoulderStep,m.elbowStep,m.tipStep,m.bladeStep,m.clothStep,m.spin);
            }
            bool geometry=armError<.001f&&legError<.001f&&handleError<.001f&&tipError<.001f&&
                seamError<.001f&&cornerError<.027f&&clothLengthError<.001f;
            bool coverage=actions==byAct.Length&&free>0&&shots>0&&pairs>0&&steps>0&&grounded>0&&
                wallFrames>0&&blocked>0&&cut>0&&back>0&&reap>=2&&rolls>=8&&rollMin>345&&rollMax<375&&clothTravel>20;
            bool pass=geometry&&coverage&&failure==null;
            Debug.Log(FormattableString.Invariant($"KNIGHT CLEARANCE proxiesMM blade={minBlade*1000:F1}@{closeBlade}/{bladeAt:F3} handle={minHandle*1000:F1}@{closeHilt}/{hiltAt:F3} foreGripMM={foreGap*1000:F3} frames={braced} minReach={minRadius:F3} fistDeg={fistError:F1} punches={fistImpacts}"));
            Debug.Log("KNIGHT SERIES (m, degrees per sample)"+rows);
            Debug.Log("AUDIT KNIGHT "+FormattableString.Invariant(
                $"ok={pass} geometry={geometry} cover={coverage} acts={actions} n={samples} held={grips} paired={pairs} away={free} gunFrames={shots} gripMM={rightGap*1000:F3}/{leftGap*1000:F3} gunMM={gunGap*1000:F3} handleMM={handleError*1000:F3} shoulderReach={reach:F3} armMM={armError*1000:F3} legMM={legError*1000:F3} feet={soleLow:F3}..{soleHigh:F3} steps={steps} support={grounded} runSlip={slip:F3} rolls={rolls} rollDeg={rollMin:F1}..{rollMax:F1} pivotStep={peakRootTurn:F1} seamMM={seamError*1000:F3} cornersMM={cornerError*1000:F2} clothLengthMM={clothLengthError*1000:F3} hemProxyY={edgeLow:F3} capeMax={clothStep:F1}@{worst}/{worstTime:F3} tipY={tipLow:F3}..{tipHigh:F3} bladeMM={tipError*1000:F3} muzzleSpan={barrelLength:F3} passes={cut}/{back}/{reap} releaseDeg={releaseError:F2} freeDrift={detachedMotion:F5} wall={blocked}/{wallFrames} deflectDeg={wallTurn:F2} wallDepth={through:F4} first={failure??"none"}"));
            if(!pass)throw new InvalidOperationException("Knight rig audit failed: "+(failure??(geometry?"scenario coverage":"joint or cloth geometry")));
        }
    }

    public void VerifyKnight(){
        var saved=h;
        Vector3 home=knight.Pos;
        Quaternion facing=knight.root.rotation;
        var modeBefore=blade;
        var oldDrag=drag;
        Vector3 pointBefore=dragPoint,resistanceBefore=bladeResistance;
        float age=resistanceAge,water=waterDelay,scrape=scrapeDelay,at=Fresco.time;
        Vector4 footL=Fresco.feet[0],footR=Fresco.feet[1];
        var survey=new KnightSurvey(knight);
        RaycastHit wall=default;
        bool rearWasFree=false;
        try{
            h=new Performance{act=saved.act,u=saved.u};
            blade=Blade.Hand;
            void Track(Act action,float seconds,float end=1,float pitch=0,Vector3 velocity=default,
                Vector3 evade=default,bool gun=false,bool away=false,bool mirror=false,
                int ammo=8,float yawRate=0,bool contact=false,int hz=60,bool summon=false){
                knight.ChangePose(h.act,action,h.u);
                var p=h=new Performance{act=action,pitch=pitch,held=!away,shots=ammo,mir=mirror,
                    move=velocity,evade=evade.sqrMagnitude>.001f?evade.normalized:knight.Front,
                    aim=gun||action==Act.Throw?1:0,gun=gun?1:0,turn=yawRate};
                int count=Max(1,CeilToInt(hz*seconds*end));
                float dt=seconds*end/count;
                Vector3 start=knight.Pos;
                if(action==Act.Roll)survey.StartRoll();
                for(int j=1;j<=count;j++){
                    float prev=p.u;
                    float u=p.u=end*j/count;
                    float time=u*seconds;
                    Fresco.time+=dt;
                    if(yawRate!=0)knight.root.rotation=Q(0,yawRate*dt)*knight.root.rotation;
                    p.forward=knight.root.rotation*Q(pitch)*F;
                    p.guard=action==Act.Guard?S(0,.14f,u):0;
                    p.stagger=action==Act.Hurt?Exp(-9*time):0;
                    p.blood=action==Act.Hurt||action==Act.Death?1:0;
                    p.weight=action==Act.Wind?u:action==Act.Crush?1:0;
                    p.summon=summon?S(0,.7f,u):0;
                    if(action==Act.Throw)p.held=prev<.49f;
                    if(action==Act.Blast&&prev>=.182f)p.shots=Max(0,ammo-1);
                    if(action==Act.Reload&&u>=.691f)p.shots=8;
                    Vector3 pos=start+velocity*time;
                    if(action==Act.Roll)pos+=p.evade*(3.5f*(.32f*u+.68f*Ease(u)));
                    if(action==Act.Dash)pos+=p.evade*(2.86f*(1-Pow(1-u,2.1f)));
                    if(action==Act.Cut||action==Act.Back||action==Act.Reap||action==Act.Crush||action==Act.Punch){
                        float span=action==Act.Crush?1.285f:action==Act.Reap?1.33f:action==Act.Punch?.462f:.887f;
                        pos+=knight.Front*(span*S(.157f,.623f,u));
                    }
                    if(action==Act.Throw)pos+=knight.Front*(.464f*S(.211f,.612f,u));
                    if(action==Act.Blast)pos-=knight.Front*(.193f*S(.174f,.42f,u));
                    if(contact)pos=XZ(wall.point)+wall.normal*Lerp(4.1f,1.12f,Bump(.07f,.53f,.91f,u));
                    knight.root.position=pos;
                    // The flight system owns the free sword. Its world transform
                    // must not be overwritten by the IK pass.
                    var freePos=knight.sword.position;
                    var freeAngle=knight.sword.rotation;
                    knight.Animate(p,dt);
                    if(contact){
                        var before=knight.sword.rotation;
                        bool touched=Intersect(knight.sword.position,knight.sword.forward,Arsenal.Tip+.034f,.096f,out var hit)
                            &&hit.collider==wall.collider;
                        BladeContact(dt);
                        survey.Wall(before,wall,touched);
                    }
                    bool pair=p.held&&!gun&&action!=Act.Throw&&action!=Act.Reach&&
                        (action!=Act.Catch||u>.55f)&&(action!=Act.Death||u<.22f);
                    survey.Sample(p,pair&&(!rearWasFree||time>.16f),gun&&time>.16f,prev,freePos,freeAngle);
                }
                if(action==Act.Roll)survey.EndRoll();
                rearWasFree=gun||!p.held||action==Act.Death;
            }
            void ResetMark(){
                survey.BreakTrack();
                knight.root.SetPositionAndRotation(home,facing);
                Track(Act.Rest,.34f);
            }

            ResetMark();
            Track(Act.Rest,1.26f,velocity:facing*Z(3.96f));
            Track(Act.Rush,1.52f,velocity:facing*Z(6.48f));
            Track(Act.Rest,.44f);
            Track(Act.Rest,.7f,velocity:facing*X(2.45f),yawRate:270);
            Track(Act.Rest,.73f,velocity:facing*Z(-2.45f),yawRate:-330);
            ResetMark();
            // The input controller may transition through a very short Wind.
            Track(Act.Cut,.807f,.724f);
            Track(Act.Wind,.72f,.092f);
            Track(Act.Back,.772f,.728f);
            Track(Act.Wind,.72f,.077f);
            Track(Act.Reap,1.012f);
            foreach(float tilt in new[]{-19f,16f}){
                ResetMark();
                Track(Act.Cut,.807f,pitch:tilt);
                Track(Act.Back,.772f,pitch:tilt);
                Track(Act.Reap,1.012f,pitch:tilt);
                Track(Act.Wind,.72f,pitch:tilt);
                Track(Act.Crush,.952f,pitch:tilt);
            }
            ResetMark();
            Track(Act.Guard,.76f);Track(Act.Hurt,.421f);
            Track(Act.Rage,1.67f);Track(Act.Finisher,1.581f);
            foreach(float angle in new[]{0f,45f,90f,125f,130f,135f,180f,225f,270f,315f}){
                ResetMark();
                Vector3 dir=facing*Q(0,angle)*F;
                Track(Act.Dash,.309f,.51f,evade:dir);
                Track(Act.Roll,.626f,evade:dir,hz:120);
            }
            ResetMark();
            Track(Act.Dash,.309f,evade:-(facing*F));
            Track(Act.Rest,.62f,gun:true,pitch:-11);
            for(int i=8;i>=1;i--)Track(Act.Blast,.551f,pitch:18-i*4,gun:true,ammo:i);
            Track(Act.Reload,1.26f,gun:true,ammo:0);
            Track(Act.Rest,.35f);
            Track(Act.Throw,.609f,pitch:-13);
            Track(Act.Punch,.483f,away:true);
            Track(Act.Punch,.483f,away:true,mirror:true);
            Track(Act.Blast,.551f,gun:true,away:true);
            Track(Act.Rest,.42f,away:true,summon:true);
            Track(Act.Reach,1.26f,.39f,away:true);
            Track(Act.Catch,.363f);
            // Interrupt an actual aim pose at the earliest permitted beats.
            ResetMark();
            Track(Act.Blast,.551f,.57f,gun:true,pitch:-16);
            Track(Act.Roll,.626f,.85f,evade:facing*V(.7071f,0,.7071f),hz:120);
            Track(Act.Throw,.609f,pitch:9);
            Track(Act.Rest,.64f,away:true);
            Track(Act.Guard,.53f,away:true);
            Track(Act.Punch,.483f,away:true,mirror:true,pitch:11);
            Track(Act.Blast,.551f,.62f,gun:true,away:true);
            Track(Act.Roll,.626f,away:true,evade:-(facing*X(1)),hz:120);
            Track(Act.Reach,1.26f,.37f,away:true);
            Track(Act.Catch,.363f,.71f);
            Track(Act.Wind,.72f);
            Track(Act.Crush,.952f);
            Track(Act.Finisher,1.581f);
            ResetMark();

            // Existing end wall. No temporary geometry, sparks, hit events or
            // enemy damage. Idle pressure still invokes the real prop refit.
            if(!Physics.Raycast(V(0,1.3f,17),F,out wall,8,StageMask,QueryTriggerInteraction.Ignore)||
                Abs(wall.normal.y)>.05f)
                throw new InvalidOperationException("Knight audit could not find the nave end wall");
            survey.BreakTrack();
            knight.root.rotation=Q(0,Az(-wall.normal)-25);
            drag=I;dragPoint=O;bladeResistance=O;
            scrapeDelay=waterDelay=10;
            Track(Act.Rest,1.53f,contact:true);
            ResetMark();
            Track(Act.Death,1.911f);
            foreach(int rate in new[]{30,45,50,60,0})survey.Clock(rate,home,facing,at);
            survey.Finish();
        }finally{
            var last=h;
            h=saved;blade=modeBefore;
            drag=oldDrag;dragPoint=pointBefore;bladeResistance=resistanceBefore;
            resistanceAge=age;waterDelay=water;scrapeDelay=scrape;
            Fresco.time=at;
            knight.root.SetPositionAndRotation(home,facing);
            knight.ChangePose(last.act,h.act,last.u);
            knight.Animate(h,.25f);
            Fresco.feet[0]=footL;Fresco.feet[1]=footR;
        }
    }
}
