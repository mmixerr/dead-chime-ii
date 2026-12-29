using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // 0 drowned / knight, 1 Morok, 2 frost, 3 ichor.
    static int FluidTint(int breed,bool bright){
        if(breed==2)return bright?0xc1faff:0x2384dc;
        if(breed==3)return bright?0xe1fe44:0x7cad14;
        if(breed==1)return bright?0xca1408:0x750402;
        return bright?0xd61508:0x890703;
    }
    // The vulnerable organ shares the telegraph palette. Escaping fluid has its own hue.
    static int SealTint=>Chapter.Level==2?IceLight:Chapter.Level==3?NestLight:BellLight;
    static float FluidGain(int breed)=>breed==2?.82f:breed==3?.56f:.234f;
    struct JetSource
    {
        public Transform part;
        public Walker walker;
        public Vector3 anchor,normal,last;
        public float power,age,period,due;
        public int breed,left;
        public bool death,canSever;
    }
    JetSource[] jets=new JetSource[28];
    int jetSlot;
    Speck Bead(Vector3 origin,Vector3 velocity,float radius,int breed,bool strand,bool stain){
        int tint=FluidTint(breed,FxRand()<.31f);
        float life=Clamp(.77f+Max(0,velocity.y)*.141f+Max(0,origin.y-1)*.142f,.82f,2.25f);
        if(breed<2)radius*=.76f;
        var b=Emit(2,origin,velocity,radius,life,tint,FluidGain(breed)*FxRand(.65f,1.22f),9.81f,
            strand?.0012f:FxRand(.0007f,.0038f));
        b.drop=stain;
        if(strand){
            b.jet=true;
            b.normal=origin;
            b.axis=velocity;
        }
        return b;
    }
    // A pressure filament follows exactly the same ballistic law as its leading bead.
    // The thin tail develops necks which snap progressively, leaving separated beads.
    void DrawJet(Speck s,Vector3 look,Vector3 eyeX){
        float age=s.age,span=Min(age,.118f+.041f*Sin(s.seed));
        float fade=S(.33f,.134f,age)*s.alpha;
        var head=s.loc;
        var side=FxUnit(Vector3.Cross(s.dir,look),eyeX)*(s.scale*.73f);
        float split=S(.079f,.288f,age);
        for(int j=1;j<=7;j++){
            float u=j/7f,t=age-span*u;
            var p=s.normal+s.axis*t-Y(.5f*s.gravity*t*t);
            var right=FxUnit(Vector3.Cross(s.axis-Y(s.gravity*t),look),eyeX);
            float neck=.5f+.5f*Sin(16.2f*u+1.79f*s.seed+age*7);
            float thick=(.87f-.59f*u)*(.48f+.64f*neck)*s.scale;
            if(j==7)thick*=.13f;
            p+=right*(.32f*s.scale*u*Sin(s.seed+u*11.74f));
            var width=right*thick;
            if(neck>split*.72f||j==1){
                cloud.Add(head-side,head+side,p+width,p-width,12,s.tint,fade*(1-.41f*u),s.gain,age,s.seed,j==7?0:1);
            }else if(j%2==0){
                cloud.Rect(p,right*thick,Vector3.Cross(look,right)*thick,2,s.tint,fade,s.gain,age,s.seed);
            }
            head=p;side=width;
        }
    }
    void Blood(Vector3 p,Vector3 d,float k,int amount,int breed=-1){
        if(breed<0)breed=Chapter.Level;
        var axis=FxUnit(d,U);
        var edge=FxUnit(Vector3.Cross(axis,Abs(axis.y)<.86f?U:F),Rt);
        Spray(p,axis,edge,k,amount,breed,.74f);
    }
    void Spray(Vector3 p,Vector3 dir,Vector3 edge,float k,int amount,int breed,float spread){
        if(amount<=0)return;
        float force=Clamp(k,.44f,1.58f);
        var axis=FxUnit(dir,U);
        // Long, fast streaks on the cutting plane. Fine droplets leave the plane first.
        for(int i=0;i<amount;i++){
            bool jet=(i%9)==0;
            float size=jet?FxRand(.018f,.033f):FxRand(.006f,.022f);
            float speed=(jet?FxRand(3.21f,5.72f):FxRand(.83f,5.75f))*force;
            var scatter=FxScatter()*(jet?.32f:.61f);
            var vel=(axis+(edge*FxRand(-1.16f,1.16f)+scatter)*spread)*speed+Y(FxRand(.16f,1.91f)*force);
            Vector3 start=p+edge*FxRand(-.045f,.045f)*force+vel*.004f;
            Bead(start,Vector3.ClampMagnitude(vel,10.6f),size*(.62f+.43f*force),breed,jet,jet||i%6==1);
        }
        for(int j=0;j<(amount>=25?3:1);j++){
            var v=(axis+FxScatter())*FxRand(.59f,1.66f);
            Emit(7,p+v*.035f,v,FxRand(.132f,.294f)*force,FxRand(.124f,.256f),
                FluidTint(breed,false),FluidGain(breed)*.71f,1,0,breed<2?.21f:.33f);
        }
    }
    void StartJet(Zone zone,Vector3 contact,Vector3 normal,float power,int breed,bool severe){
        var tr=zone.parent;
        if(!tr)return;
        jets[jetSlot]=new JetSource{
            part=tr,walker=zone.mob,anchor=tr.InverseTransformPoint(contact),normal=tr.InverseTransformDirection(normal),
            last=contact,power=power,breed=breed,period=FxRand(.32f,.42f),left=severe?4:2,due=.042f,
            canSever=zone.mob!=null&&!zone.mob.sever
        };
        jetSlot=(jetSlot+1)%jets.Length;
    }
    void PulseTick(float dt){
        for(int i=0;i<jets.Length;i++){
            ref var j=ref jets[i];
            if(j.left<=0)continue;
            // DamageWalker performs severing immediately AFTER Mark. Move the
            // pressure source to the proximal cut even if its old zone was disabled.
            if(j.canSever){
                j.canSever=false;
                var w=j.walker;
                if(w.sever&&w.stump&&w.stump.gameObject.activeInHierarchy){
                    j.part=w.stump;j.anchor=O;j.normal=U;j.last=w.stump.position;
                    j.left=5;j.due=0;j.power=Max(1.11f,j.power);
                    Blood(j.last,w.stump.up,.87f,18,0);
                }
            }
            if(!j.part||!j.part.gameObject.activeInHierarchy){j=default;continue;}
            Vector3 p=j.part.TransformPoint(j.anchor);
            var delta=p-j.last;
            if(delta.sqrMagnitude>4||p.y<-.13f){j=default;continue;}
            j.last=p;
            j.age+=dt;j.due-=dt;
            bool died=j.walker!=null&&!j.walker.live&&!j.death;
            if(!died&&j.due>0)continue;
            var dir=j.part.TransformDirection(j.normal);
            if(died){
                j.death=true;
                j.left=Max(j.left,3);
                j.due=.058f;
                Blood(p,dir+U*.35f,.83f,14,0);
                continue;
            }
            Vector3 motion=Vector3.ClampMagnitude(delta/Max(.00045f,dt),3f);
            float pressure=Exp(-2.28f*j.age)*j.power;
            if(j.left==1)pressure*=.16f;
            Vector3 jet=motion*.37f+(dir+U*.23f)*(3.14f*pressure+.17f)-U*(.36f*S(.36f,.04f,pressure));
            int volume=j.left==1?2:5;
            for(int q=0;q<volume;q++){
                Vector3 v=jet*(1-.138f*q)+FxScatter()*(.16f+.64f*pressure);
                Bead(p,v,(q==0?.019f:.011f)*(.73f+.62f*pressure),j.breed,q==0&&pressure>.19f,q==0);
            }
            j.due+=j.period*(j.left==2?.92f:j.left%2==0?.26f:.74f);
            j.left--;
            if(j.left<=0)j=default;
        }
    }
    float fxPoseTime;
    // Exchange supplies the collision normal's relative direction of travel.
    // Recover the speed at the contact, not at the much faster tip.
    float EdgeForce(Vector3 p,Vector3 travel,Damage cause){
        if(cause==Damage.Thrown)return Lerp(.78f,1.21f,S(14,32,bladeVelocity.magnitude));
        if(cause==Damage.Return&&blade==Blade.Coming)return Lerp(.97f,1.19f,S(0,.64f,flightTime));
        if(!hand||!(sweep||act==Act.Crush||act==Act.Finisher))return 1;
        if(cause!=Damage.Heavy&&cause!=Damage.Swing&&cause!=Damage.Execute)return 1;
        float dt=Fresco.time-fxPoseTime;
        if(dt<.0005f||dt>.05f)return 1;
        var grip=knight.sword.position;
        var end=knight.Tip;
        var line=end-grip;
        float along=Clamp01(Vector3.Dot(p-grip,line)/Max(.001f,line.sqrMagnitude));
        var step=VL(grip-prevHilt,end-prevTip,along);
        float speed=Abs(Vector3.Dot(step,travel))/dt;
        float impact=Lerp(.76f,1.21f,S(3.2f,23.5f,speed));
        return cause==Damage.Heavy?impact*(.95f+.1f*Clamp01(h.weight)):impact;
    }
    partial void Mark(Zone region,Vector3 p,Vector3 d,float k,Damage cause){
        if(trackMatter)strikeSurface.Begin();
        WoundLedger.Paint(region.mob==null?beast.rig:region.mob.rig,region,p,d,k,cause);
        RecordFilm(region,p,d,k,cause);
        if(trackMatter){strikeSurface.End(sim);strikeMatter.Begin();}
        EmitStrike(region,p,d,k,cause);
        if(trackMatter)strikeMatter.End(sim);
    }
    void EmitStrike(Zone region,Vector3 p,Vector3 d,float k,Damage cause){
        bool mob=region.mob!=null;
        int breed=mob?0:Chapter.Level;
        bool pellet=cause==Damage.Pellets;
        bool brutal=cause==Damage.Heavy||cause==Damage.Tear||cause==Damage.Execute;
        bool thrust=cause==Damage.Thrown||cause==Damage.Return;
        bool fist=cause==Damage.Fist;
        bool seal=region.part==Part.Bell;
        bool head=region.part==Part.Head||region.part==Part.Mask;
        bool plate=mob&&region.mob.rig.id=="guard"&&(head||region.part==Part.Torso);
        bool hard=plate||seal||region.part==Part.Mask||region.part==Part.Claw||breed==2||breed==3;
        var travel=FxUnit(d,knight.Front);
        float impulse=EdgeForce(p,travel,cause);
        float force=Clamp(k*impulse,.52f,1.47f);
        var offset=p-region.point;
        var normal=FxUnit(offset,-travel);
        if(cause==Damage.Execute||cause==Damage.Flare){
            normal=FxUnit(Me+Y(1.32f)-region.point,normal);
            p=region.point+normal*region.radius*.87f;
        }else if(offset.sqrMagnitude<.0001f||offset.sqrMagnitude>Sqr(region.radius*1.41f))
            p=region.point+normal*region.radius*.87f;
        p.y=Max(.028f,p.y);
        offset=p-region.point;
        var cut=FxUnit(Vector3.ProjectOnPlane(travel,normal),FxUnit(Vector3.Cross(normal,Abs(normal.y)>.83f?F:U),Rt));
        var across=Vector3.Cross(normal,cut);
        if(hard){
            int chip=breed==2?6:breed==3?7:plate?9:seal?8:2;
            int n=brutal?9:pellet?5:3;
            for(int i=0;i<n;i++){
                Vector3 launch=normal+cut*FxRand(-.62f,.72f);
                float radius=FxRand(.038f,.121f)*force;
                if(chip==7){
                    // Shell flakes shear along the cutting plane, then spin away.
                    launch+=cut*.71f+across*FxRand(-.73f,.73f);
                    radius*=i==0?1.26f:.81f;
                }
                Fragment(chip,p+normal*.018f,launch,radius,FxRand(1.11f,3.8f)*impulse,4.6f,breed,normal);
            }
            Spark(p,normal,.69f*force,brutal?15:8,mob?0xffba57:SealTint);
        }
        if(seal){
            Emit(17,p+normal*.065f,O,.71f,.194f,SealTint,1.8f);
            return;
        }
        if(fist){Blood(p,normal,.56f,9,breed);return;}
        float tissue=hard&&!brutal?.81f:1;
        float power=force*tissue;
        if(pellet){
            // One damage event per victim. Distinct miniature entry fans share one wound pass.
            int hits=mob?4:6;
            float radius=Min(.187f,region.radius*.59f);
            for(int i=0;i<hits;i++){
                float angle=i*2.39996f;
                var off=(cut*Cos(angle)+across*Sin(angle))*radius*Sqrt(i/(float)hits);
                var dir=normal*.83f-travel*.48f+off*3.1f;
                Spray(p+off,dir,across,Max(.72f,power),i==0?10:4,breed,.49f);
            }
            // Through-shot on a narrow limb or a drowned target.
            if(mob||region.radius<.34f)
                Spray(region.point+travel*region.radius,travel,cut,.94f,13,breed,.5f);
        }else{
            int count=brutal?55:thrust?32:cause==Damage.Flare?20:35;
            if(head)count+=8;
            var outward=normal*(brutal?.74f:1.04f)+travel*(thrust?.41f:1.21f);
            Spray(p,FxUnit(outward,cut),cut,power,count*2/3,breed,.79f);
            // The follow-through leaves a second fan downrange, offset along the actual edge motion.
            float depth=Clamp(-2*Vector3.Dot(offset,travel),.038f,Min(.72f,region.radius*1.78f));
            Vector3 exit=p+travel*depth;
            exit.y=Max(.021f,exit.y);
            Spray(exit,travel+U*.16f,across,power*1.11f,count/3,breed,.56f);
            if(brutal||cause==Damage.Swing||thrust)BladeBleed(breed,power);
        }
        int pieces=brutal?8:head?5:pellet?3:2;
        for(int i=0;i<pieces;i++){
            int kind=head&&i==1?2:i%2==0?1:4;
            Vector3 outward=normal*.83f+travel*.68f+cut*FxRand(.12f,.58f);
            Fragment(kind,p+normal*.018f,outward,FxRand(.045f,.132f)*force,FxRand(1.18f,3.43f)*impulse,5.41f,breed);
        }
        StartJet(region,p,FxUnit(normal+cut*.29f,normal),power,breed,brutal||head);
        if(brutal){
            if(hard)Emit(17,p+normal*.102f,O,.31f,.091f,SealTint,.59f);
            if(breed<2)Fresco.flame=new Vector4(p.x,p.y,p.z,.51f);
        }
    }
}

