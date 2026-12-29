using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Kind 0..12 is shared with combat and spells. 13 stone stain, 14 ripple,
    // 15 spark, 16 flash, 17 shock, 18 mud, 19 wall run, 20 tracer, 21 crown.
    sealed class Speck
    {
        public Vector3 loc,dir,normal,axis,probe;
        public float age,life,len,scale,gravity,gain,alpha,seed;
        public int kind,tint;
        public bool settled,drop,jet,bounce;
    }
    // Marks do not carry trajectory, physics probes or emitter state.
    struct SurfaceMark
    {
        public Vector3 loc,normal,axis;
        public float age,life,len,scale,gain,alpha,seed,kick;
        public int kind,tint;
    }
    Speck[] effects=new Speck[2048];
    SurfaceMark[] marks=new SurfaceMark[448];
    const int FxStains=320,FxWallSlots=40;
    int speckSlot,speckSpan,markSlot,stainSlot,wallSlot,probeBudget;
    float nextDrip,waveDelay;
    Cards cloud,groundCards;
    // Keep visual variation out of weapon spread and the AI's random stream.
    uint fxState=0xb1ade527u;
    float FxRand(float lo=0,float hi=1){
        uint x=fxState;
        x^=x<<13;x^=x>>17;x^=x<<5;fxState=x;
        return lo+(hi-lo)*((x>>8)*(1f/16777216));
    }
    Vector3 FxScatter(){
        Vector3 p;
        do{p=V(FxRand(-1,1),FxRand(-1,1),FxRand(-1,1));}while(p.sqrMagnitude>1);
        return p;
    }
    Quaternion FxRotation(){
        float u=FxRand(),a=FxRand(0,Tau),b=FxRand(0,Tau);
        float x=Sqrt(1-u),y=Sqrt(u);
        return new Quaternion(x*Sin(a),x*Cos(a),y*Sin(b),y*Cos(b));
    }
    void InitMatter(){
        fxCylinder=knight.gun.Find("Псалом VIII · барабанный дробовик/Шарнир/Ствол и колодка/Барабан на восемь патронов");
        groundCards=new Cards("Отражения и следы",P.HiddenMirror,896);
        cloud=new Cards("Капли и искры",P.Effects,7168);
        for(int i=0;i<effects.Length;i++)effects[i]=new Speck();
        InitChips();
        // Both shaders have one untagged built-in pass and no keyword variants.
        // Limit first-use warmup to the two materials owned by this subsystem.
        var variants=P.Keep(new ShaderVariantCollection());
        variants.Add(new ShaderVariantCollection.ShaderVariant(cloud.DrawShader,UnityEngine.Rendering.PassType.Normal));
        variants.Add(new ShaderVariantCollection.ShaderVariant(solids.DrawShader,UnityEngine.Rendering.PassType.Normal));
        variants.WarmUp();
        trackMatter=test&&trial=="squad";
    }
    Speck Emit(int kind,Vector3 p,Vector3 v,float size,float life,int color,float energy=1,float gravity=0,float length=0,float alpha=1){
        var s=effects[speckSlot];speckSlot=(speckSlot+1)%effects.Length;
        if(trackMatter){fxEmitted++;if(s.life>0)fxOverwrites++;}
        if(speckSpan<effects.Length)speckSpan++;
        // The large wound emitter also uses kind 2. Keep the red discharge
        // in the same scale range as the droplets shed by the blade.
        if(kind==2&&(color>>16)>2*((color>>8)&255)){
            size=Min(size,.023f);length=Min(length,.0061f);
        }
        s.kind=kind;s.loc=s.probe=p;s.dir=v;s.gravity=gravity;s.tint=color;s.scale=size;s.len=length;
        s.age=0;s.life=life;s.gain=energy;s.alpha=alpha;s.seed=FxRand(0,70);
        s.settled=s.drop=s.jet=s.bounce=false;s.normal=O;s.axis=O;
        return s;
    }
    static Vector3 FxUnit(Vector3 v,Vector3 fallback)=>v.sqrMagnitude>.00001f?v.normalized:fallback;

    void Decal(int kind,Vector3 p,Vector3 n,float r,float scale,int color,float gain,float alpha,float life,Vector3 axis=default,float kick=0,float contactDelay=0){
        n=FxUnit(n,U);
        bool liquid=kind==4||kind==13||kind==19;
        if(kind==4){
            if(n.y<.85f)kind=19;
            else if(!Nave.Water(p))kind=13;
        }
        // Separate rings/footprints from blood so a sprint cannot erase the fight.
        int slot;
        if(kind==19){
            slot=wallSlot;wallSlot=(wallSlot+1)%FxWallSlots;
        }else if(liquid){
            slot=FxWallSlots+stainSlot;stainSlot=(stainSlot+1)%(FxStains-FxWallSlots);
        }else{
            slot=FxStains+markSlot;markSlot=(markSlot+1)%(marks.Length-FxStains);
        }
        ref var e=ref marks[slot];
        e.loc=p+n*(n.y>.85f?FxRand(.012f,.018f):FxRand(.004f,.008f));
        e.normal=n;e.scale=r;e.kind=kind;e.tint=color;e.gain=gain;
        // DrawMarks advances the entire step. An impact partway through it
        // should begin with only the post-impact fraction of that step.
        e.alpha=alpha;e.age=-contactDelay;e.life=life;e.seed=FxRand(0,82);
        if(axis==default)axis=Abs(n.y)<.78f?Vector3.Cross(n,U):Rad(FxRand(0,Tau));
        e.axis=FxUnit(Vector3.ProjectOnPlane(axis,n),Abs(n.y)<.78f?Vector3.Cross(n,U).normalized:Rt);
        e.len=scale;
        e.kick=kick;
        if(kind==19)e.seed=Atan2(n.x,n.z);
    }
    void Stain(Vector3 p,Vector3 normal,Vector3 velocity,Color32 tint,float radius,float contactDelay=0){
        int color=(tint.r<<16)|(tint.g<<8)|tint.b;
        bool floor=normal.y>.85f,wet=floor&&p.y<.08f&&Nave.Water(p),mud=floor&&p.y<.08f&&Nave.Mud(p);
        Vector3 flow=floor?Vector3.ProjectOnPlane(velocity,normal):-U;
        float speed=flow.magnitude;
        var axis=speed>.1f?Vector3.Cross(flow,normal).normalized:Rad(FxRand(0,Tau));
        float stretch=floor?Clamp(1+speed*.116f,1,1.98f):1.24f;
        float r=Clamp(radius,.041f,.72f);
        if(floor&&speed>.1f)p+=flow*(r*.18f/speed);
        if(!floor&&normal.y>-.6f)r=Min(r,Max(.038f,p.y*.53f));
        bool red=tint.r>2*tint.g;
        Decal(floor?(wet?4:13):19,p,normal,r,stretch,color,
            (red?.61f:1)*(wet?.29f:mud?.155f:.192f),wet?.86f:.98f,wet?FxRand(7,14):FxRand(35,64),axis,0,contactDelay);
        if(wet&&radius>.092f)WaterTouch(p,r*.95f,velocity,contactDelay);
    }
    void WaterTouch(Vector3 p,float power,Vector3 velocity=default,float contactDelay=0){
        power=Clamp(power,.092f,1.6f);
        if(waveDelay<=0){
            Fresco.Wave(p,power);waveDelay=.098f;
        }
        Decal(14,XZ(p),U,.145f+.83f*power,1,0x92d6ff,.43f,.63f,.36f+power*.4f,
            XZ(velocity).normalized,S(1.7f,8.2f,-velocity.y),contactDelay);
    }
    // Sweep only important particles. Contacts with the flat floor are analytical.
    // Probe the whole chord since the last test if this frame's budget is exhausted.
    bool ProbeMatter(ref Vector3 from,Vector3 to,out RaycastHit hit){
        hit=default;
        if(Abs(to.x)<5.38f&&Abs(to.z)<15.8f&&Abs(from.x)<5.38f&&Abs(from.z)<15.8f){
            from=to;return false;
        }
        if(probeBudget<=0||((to-from).sqrMagnitude<.034f&&to.y>.04f))return false;
        probeBudget--;
        bool touch=Physics.Linecast(from,to,out hit,StageMask,QueryTriggerInteraction.Ignore);
        from=to;
        return touch&&hit.point.y>.013f;
    }
    // A low crown around the first wet impact. Evaluate exactly from the ripple
    // age so secondary drops never emit other drops or consume collision probes.
    void WetCrown(in SurfaceMark g,Vector3 eyeX,Vector3 eyeY){
        float speed=.56f+.43f*g.kick,t=g.age;
        if(t>speed*(2f/9.81f))return;
        Vector3 side=Vector3.Cross(U,g.axis);
        for(int j=0;j<3;j++){
            float height=t*(speed*(1-.116f*j)-4.905f*t);
            if(height<=0)continue;
            Vector3 offset=g.axis*(j==0?.72f:.17f)+side*(j==0?.07f:j==1?.69f:-.53f);
            Vector3 p=g.loc+offset*(speed*t)+Y(height);
            float r=.0045f+.006f*g.kick;
            cloud.Rect(p,eyeX*r,eyeY*(r*1.32f),3,0x87c9e5,.68f,.56f,0,g.seed+j);
        }
    }
    void DrawMarks(float dt,Vector3 eyeX,Vector3 eyeY){
        Vector3 viewer=eye.transform.position;
        DrawMarkRange(0,FxWallSlots,wallSlot,dt,eyeX,eyeY,viewer);
        DrawMarkRange(FxWallSlots,FxStains,stainSlot,dt,eyeX,eyeY,viewer);
        DrawMarkRange(FxStains,marks.Length,markSlot,dt,eyeX,eyeY,viewer);
    }
    void DrawMarkRange(int start,int end,int cursor,float dt,Vector3 eyeX,Vector3 eyeY,Vector3 viewer){
        int index=start+cursor;
        for(int i=start;i<end;i++){
            ref var g=ref marks[index];
            if(++index==end)index=start;
            if(g.life<=0)continue;
            g.age+=dt;
            if(g.age>=g.life){g.life=0;continue;}
            float t=g.age/g.life,radius=g.scale;
            if(g.kind==4||g.kind==13||g.kind==19)
                radius*=.49f+.51f*S(0,.122f,g.age)+(g.kind==4?.78f:.12f)*S(0,1,t);
            if(g.kind==14){
                if(g.kick>0)WetCrown(in g,eyeX,eyeY);
                radius*=.08f+.92f*(1-Sqr(1-t));
            }
            float alpha=g.alpha*(g.kind==14?S(1,0,t):S(1,.74f,t));
            if(g.kind==19){
                var ray=viewer-g.loc;
                if(Vector3.Dot(ray,g.normal)<.042f||ray.sqrMagnitude>441||ray.sqrMagnitude<.053f)continue;
                // Vertex shader expands the proxy into a view-facing bounding quad.
                groundCards.Rect(g.loc,O,O,19,g.tint,alpha,radius,t,g.seed);
                continue;
            }
            groundCards.Rect(g.loc,g.axis*radius,Vector3.Cross(g.normal,g.axis)*radius*g.len,g.kind,g.tint,alpha,g.gain,t,g.seed);
        }
    }
    void UpdateParticles(Speck s,float dt,Vector3 eyeX,Vector3 eyeY,Vector3 look){
        s.age+=dt;
        if(s.age>=s.life){s.life=0;return;}
        float a=s.age/s.life,width=s.scale,opacity=s.alpha*(1-a*a);
        if(s.kind==2)opacity=s.alpha*S(1,.71f,a);
        if(!s.settled){
            var old=s.loc;
            s.loc+=dt*(s.dir-Y(.5f*s.gravity*dt));s.dir.y-=s.gravity*dt;
            if(s.gravity>0){
                bool floor=s.loc.y<.012f&&s.dir.y<0;
                if(floor&&!s.drop&&!s.bounce){s.life=0;return;}
                Vector3 at=O,normal=U;
                float contactDelay=0;
                if(floor){
                    // Stop the wall probe at the analytical water/ground crossing.
                    // Use the conjugate root for a descending drop close to the floor.
                    float vy=s.dir.y+s.gravity*dt,h0=Max(0,old.y-.012f);
                    float fall=Sqrt(vy*vy+2*s.gravity*h0);
                    float t=vy<0?2*h0/(fall-vy):(vy+fall)/s.gravity;
                    contactDelay=Clamp(t,0,dt);
                    at=XZ(old+s.dir*contactDelay);
                    s.dir.y=-fall;
                }
                if((s.drop||s.bounce)&&ProbeMatter(ref s.probe,floor?at+Y(.012f):s.loc,out var wall)){
                    at=wall.point;normal=wall.normal;contactDelay=0;
                }else if(!floor)normal=O;
                if(normal!=O){
                    if(s.drop){
                        if(s.kind==18)Decal(18,at,normal,width*2.7f,1.05f,s.tint,.41f,.84f,9,contactDelay:contactDelay);
                        else if(s.kind==3){
                            if(normal.y>.85f&&at.y<.08f&&Nave.Water(at))WaterTouch(at,.142f,s.dir,contactDelay);
                            else Decal(3,at,normal,width*1.65f,1.3f,s.tint,.41f,.59f,.31f,contactDelay:contactDelay);
                        }
                        else Stain(at,normal,s.dir,C(s.tint),width*FxRand(4.2f,9.3f),contactDelay);
                    }
                    if(s.bounce&&s.dir.sqrMagnitude>4&&(normal.y<.84f||(!Nave.Water(at)&&!Nave.Mud(at)))){
                        s.bounce=false;s.loc=at+normal*.013f;
                        s.dir=Vector3.Reflect(s.dir,normal)*.51f;s.gain*=.68f;
                    }else{s.life=0;return;}
                }
            }
        }
        if(s.jet&&s.age<.33f)DrawJet(s,look,eyeX);
        if(s.kind==6){
            float r=s.scale*(1-Sqr(1-a));
            groundCards.Rect(s.loc,X(r),Z(r),6,s.tint,opacity,s.gain,a,s.seed);
        }else if(s.kind==5){
            // Short, fast travelling section instead of persistent beams from the muzzle.
            float t=1-Sqr(1-a),head=Min(1,.44f+t*1.6f),tail=Max(0,1.48f*t-.17f);
            if(tail>=head)return;
            var z=s.dir*(head-tail);
            var x=FxUnit(Vector3.Cross(look,s.dir),eyeX)*width;
            cloud.Rect(s.loc+s.dir*(head+tail-1),x,z,20,s.tint,opacity,s.gain,a,s.seed);
        }else if(s.kind==17){
            float r=width*(.23f+.77f*(1-Sqr(1-a)));
            cloud.Rect(s.loc,eyeX*r,eyeY*r,17,s.tint,opacity,s.gain,a,s.seed);
        }else{
            if(s.kind==1||s.kind==7)width*=.36f+1.26f*a;
            if(s.kind==15)opacity*=S(1,.24f,a);
            Vector3 x=eyeX*width,y=eyeY*width;
            var center=s.loc;
            if(s.len>0){
                // Place the leading bead at the simulated point. Shorten when viewed end-on.
                Vector3 vel=s.dir-look*Vector3.Dot(look,s.dir);
                var along=FxUnit(vel,eyeY);
                x=Vector3.Cross(along,look)*width;
                var streak=vel*Min(s.len,s.age*.5f+.002f);
                y=along*width+streak;
                center-=streak;
            }
            cloud.Rect(center,x,y,s.kind,s.tint,opacity,s.gain,a,s.seed);
        }
    }
    void MatterTick(float dt){
        if(trackMatter)BeginMatterFrame();
        fxPoseTime=Fresco.time;
        groundCards.HoldOverlay();
        probeBudget=56;
        waveDelay-=dt;nextDrip-=dt;
        if(nextDrip<=0){
            nextDrip=FxRand(.3f,.751f);
            var puddle=Me+V(FxRand(-4.3f,4.3f),0,FxRand(-1.9f,5.6f));
            if(Nave.Water(puddle)){
                WaterTouch(puddle,.285f);
                Emit(3,puddle+Y(.018f),V(.004f,.817f,.034f),.012f,.169f,0xc0e5ff,1.33f,9.81f,.005f);
            }
        }
        InjuryTick(dt);
        var cam=eye.transform;
        Vector3 x=cam.right,y=cam.up,look=cam.forward;
        if(!starts&&mode==Mode.Title&&FxRand()<.034f)Fresco.Wave(Me+X(FxRand(-.3f,.3f)),.515f);
        PulseTick(dt);
        EjectCases();
        ChipTick(dt);
        SwordSmoke(dt);
        StreamMatter(dt,x,y,look);
        DrawSignals(x,y,look);
        if(trackMatter)TimeCardUpload();
        cloud.Done();groundCards.Done();
        if(trackMatter)EndMatterFrame();
    }
    void StreamMatter(float dt,Vector3 x,Vector3 y,Vector3 look){
        // Emit always appends. Keep the span from the oldest survivor to the
        // next write, including any holes. Impacts write only to the mark pool.
        int index=speckSlot-speckSpan,remaining=0;
        if(index<0)index+=effects.Length;
        for(int left=speckSpan;left>0;left--){
            var s=effects[index];
            if(++index==effects.Length)index=0;
            if(s.life<=0)continue;
            UpdateParticles(s,dt,x,y,look);
            if(remaining==0&&s.life>0)remaining=left;
        }
        speckSpan=remaining;
        DrawMarks(dt,x,y);
    }
}
