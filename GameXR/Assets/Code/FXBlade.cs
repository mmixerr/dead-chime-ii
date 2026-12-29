using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    struct BladeSample
    {
        public Vector3 heel,tip;
        public float time;
        public int stroke;
    }
    BladeSample[] arc=new BladeSample[32];
    int arcStart,arcCount,arcRun,bladeTint;
    float trailLast,swordEmbers,nextFling,bleedTime,bleedPower;
    bool sweepingLast;
    Vector3 priorSteel;
    void BladeBleed(int breed,float power){
        bladeTint=breed;
        bleedTime=.43f;
        bleedPower=power;
        nextFling=0;
        priorSteel=hand?prevTip:knight.Tip;
    }
    void SwordSmoke(float dt){
        bool flying=blade==Blade.Cast||blade==Blade.Coming;
        bool active=flying||(hand&&(sweep||act==Act.Crush||act==Act.Finisher)&&
            h.u>(act==Act.Reap?.20f:act==Act.Finisher?.49f:.286f)&&h.u<(act==Act.Reap?.806f:.722f));
        if(!active&&!sweepingLast&&arcCount==0&&!raging&&!armedCall&&bleedTime<=0)return;
        Vector3 heel=knight.sword.TransformPoint(Z(.286f)),tip=knight.Tip;
        TraceBlade(heel,tip,Fresco.time,dt,active,flying);
    }
    void TraceBlade(Vector3 heel,Vector3 tip,float now,float dt,bool active,bool flying){
        float keep=flying?.072f:raging?.139f:.104f;
        while(arcCount>0&&now-arc[arcStart].time>keep){
            arcStart=(arcStart+1)%arc.Length;arcCount--;
        }
        // Keep history at fixed spacing during hit stop, but attach the visible
        // leading edge to this pose even on sub-millisecond simulation steps.
        BladeSample live=default;
        bool append=false;
        if(active){
            if(flying)heel=VL(heel,tip,.73f);
            if(!sweepingLast||now-trailLast>.067f)arcRun++;
            var prev=arc[(arcStart+arcCount+arc.Length-1)%arc.Length];
            bool jump=arcCount>0&&(tip-prev.tip).sqrMagnitude>6.76f;
            if(jump)arcRun++;
            live=new BladeSample{heel=heel,tip=tip,time=now,stroke=arcRun};
            if(arcCount==0||!sweepingLast||jump||now-trailLast>=.0047f){
                if(arcCount==arc.Length){arcStart=(arcStart+1)%arc.Length;arcCount--;}
                int index=(arcStart+arcCount++)%arc.Length;
                arc[index]=live;
                trailLast=now;
            }else append=now>trailLast;
        }
        sweepingLast=active;
        if(active||raging||armedCall){
            swordEmbers+=dt*(raging||armedCall?53:24);
            while(swordEmbers>=1){
                swordEmbers--;
                float edge=FxRand(.39f,1);
                var p=VL(heel,tip,edge);
                if(raging||armedCall){
                    // Shed narrow tongues in the direction of the blade instead
                    // of leaving bright round billboards across the target.
                    Vector3 drift=O;
                    if(active&&arcCount>=2){
                        var prev=arc[(arcStart+arcCount-2)%arc.Length];
                        if(prev.stroke==arcRun)
                            drift=Vector3.ClampMagnitude((p-VL(prev.heel,prev.tip,edge))/Max(.006f,now-prev.time),16);
                    }
                    var vel=drift*.14f+FxScatter()*.59f+U*1.11f;
                    Emit(11,p,vel,FxRand(.043f,.078f),FxRand(.117f,.218f),0xff5009,2.25f,0,.017f);
                }
                Emit(15,p,FxScatter()*1.44f+U*.54f,.0123f,.23f,0xffbc47,4.24f,1.6f,.013f);
            }
        }
        if(bleedTime>0){
            bleedTime-=dt;nextFling-=dt;
            if(nextFling<=0){
                var velocity=Vector3.ClampMagnitude((tip-priorSteel)/Max(.00045f,dt),21);
                nextFling=FxRand(.025f,.061f);
                if(velocity.sqrMagnitude>3){
                    Vector3 shed=VL(heel,tip,FxRand(.54f,1));
                    Bead(shed,velocity*FxRand(.17f,.29f)+FxScatter()*.79f,
                        .013f*bleedPower,bladeTint,false,bleedTime>.25f);
                }
            }
            priorSteel=tip;
        }
        int samples=arcCount+(append?1:0);
        for(int i=1;i<samples;i++){
            var a=arc[(arcStart+i-1)%arc.Length];var b=i==arcCount?live:arc[(arcStart+i)%arc.Length];
            if(a.stroke!=b.stroke)continue;
            float chord=(b.tip-a.tip).magnitude;
            float speed=chord/Max(.0001f,b.time-a.time);
            if(speed<1.6f)continue;
            int steps=Clamp(CeilToInt(chord/.31f),1,5);
            var p=a.heel;var q=a.tip;
            var prevDir=a.tip-a.heel;var dir=b.tip-b.heel;
            float fromLength=steps>1?prevDir.magnitude:0,toLength=steps>1?dir.magnitude:0;
            float gain=S(1.6f,11.3f,speed);
            for(int j=1;j<=steps;j++){
                float u=j/(float)steps;
                var t=j==steps?b.heel:VL(a.heel,b.heel,u);
                var w=j==steps?b.tip:t+FxUnit(VL(prevDir,dir,u),dir/Max(.0001f,toLength))*Lerp(fromLength,toLength,u);
                float age=Clamp01((now-Lerp(a.time,b.time,u))/keep);
                float tail=Clamp01(age+(b.time-a.time)/(keep*steps));
                float opacity=S(1,0,age)*gain;
                int tint=raging?0xff6419:0xffaf52;
                // Reverse winding in time so the old end tapers continuously into the next span.
                float tipAlpha=S(1,0,tail)/Max(.001f,S(1,0,age));
                cloud.Add(t,w,q,p,5,tint,opacity,raging?.34f:.19f,age,tail,tipAlpha);
                cloud.Add(VL(t,w,.989f),w,q,VL(p,q,.989f),22,0xffdf93,opacity,raging?2.16f:1.41f,age,tail,tipAlpha);
                p=t;q=w;
            }
        }
    }
    void DrawSignals(Vector3 x,Vector3 y,Vector3 look){
        // Enemy attack indicators belong to BossSpells. Only highlight the exposed objective.
        if(m.open&&!won){
            var p=beast.Heart;
            float r=.624f+.045f*Sin(Fresco.time*11);
            cloud.Rect(p-look*.411f,x*r,y*r,10,SealTint,.66f,1.77f);
            cloud.Rect(p-look*.39f,x*.56f,y*.56f,0,SealTint,.37f,1.33f);
        }
        if(armedCall&&!hand){
            float a=Clamp01(callCharge*2.7f);
            float r=a*.431f;
            cloud.Rect(knight.Tip,x*r,y*r,0,0xff4a04,.9f,4.21f);
            var glove=knight.RH;
            var path=glove-bladePosition;
            var glow=glove-Vector3.ClampMagnitude(path,.142f);
            cloud.Rect(glow,x*r*.39f,y*r*.39f,0,0xff9014,.68f,2.07f);
            var across=Vector3.Cross(look,path).normalized*.0091f;
            for(int j=0;j<14;j++){
                float s=Repeat(Fresco.time*1.52f+j*.106f,1);
                var jitter=Rad(s*10+j*3.47f,.102f*Sin(s*PI));
                var p=VL(bladePosition,glove,s)+jitter+Y(.05f*Cos(13*s+j));
                cloud.Rect(p,across,path*.025f,0,0xffc749,.77f,a*4.31f,s,j);
            }
        }
    }
}
