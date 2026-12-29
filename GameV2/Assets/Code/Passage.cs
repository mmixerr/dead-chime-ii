using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Behind the apse. At rest the mechanism is inert and the way is sealed.
    // The full-size portal is the animated continuation of the chapter button.
    Transform arch,seal,dial;
    Material way;
    bool crossing,steppedThrough;
    int destination;
    float passageTime,arrival;
    static bool arriving;
    static int lightTone;
    static readonly int CrossingID=Shader.PropertyToID("_Crossing");
    static readonly int ArchAmount=Shader.PropertyToID("_Open");
    static Vector4 TransitColor(float amount){
        var c=lightTone==2?new Vector4(.433f,.78f,.938f,amount):new Vector4(.842f,.755f,.245f,amount);
        return c;
    }
    void OpenReliquary(){
        arrival=arriving?.45f:0;
        arriving=false;
        Shader.SetGlobalVector(CrossingID,TransitColor(arrival>0?1:0));
        if(Chapter.Level==3)return;
        arch=Node("Северные врата",null,V(0,0,18.9f),I,P.World);
        way=P.Make("Archway");
        way.SetFloat("_Seed",Chapter.Level==1?0:1);
        var body=new Carve();
        int metal=0xca9b62,light=Chapter.Level==1?0x7deaff:0xbfe969;
        const float span=1.5f;
        body.M(way).Rect(V(0,2.411f,.024f),X(1.532f),Y(2.42f));
        Vector3 Path(int s,float t,float extra,float z){
            // Two circular arcs meet at a steep cusp.
            float a=t*Acos(.72f/(span+.72f));
            float r=span+.72f+extra;
            return V(s*(r*Cos(a)-.72f),2.67f+r*Sin(a),z);
        }
        foreach(int s in Both){
            for(int j=0;j<4;j++){
                float r=j==0?.069f:j==1?.138f:j==2?.048f:.071f;
                float z=j==0?-.098f:j==1?.082f:j==2?-.054f:.017f;
                float ex=j==0?.011f:j==1?.168f:j==2?.268f:.366f;
                body.M(j%2==0?P.gold:P.soot,j%2==0?metal:0x433543);
                body.Tube(37,j%2==0?12:16,t=>Path(s,t,ex,z),t=>r*(1-.65f*S(.892f,1,t)),F,1,.072f);
                body.Rod(V(s*(span+ex),.033f,z),Path(s,0,ex,z),r,r,16);
            }
            Vector3 foot=X(s*1.832f);
            body.M(P.soot,0x444350).Lathe(foot,12,(0,.38f),(.114f,.38f),(.22f,.31f),(.266f,.22f),(.32f,.242f),(.53f,.21f),
                (.561f,.156f),(2.383f,.156f),(2.414f,.24f),(2.475f,.237f),(2.5f,.19f),(2.589f,.227f),(2.65f,.227f),(2.77f,.16f),(2.975f,.117f),(3.39f,0f));
            body.M(P.gold,metal);
            foreach(float y in new[]{.12f,.261f,.558f,2.39f,2.563f,2.69f})
                body.Ring(foot+Y(y),y<.16f?.342f:.231f,.025f,I,20);
            for(int j=0;j<6;j++){
                float a=j*Tau/6f;
                body.Tube(19,5,t=>foot+Y(.565f+t*1.854f)+Rad(a+t*1.571f,.161f),t=>.014f);
            }
            for(int j=0;j<18;j++){
                float a=(j+.6f)/18f;
                var mid=Path(s,a,.15f,-.132f);
                body.M(P.gold,metal).Ball(mid,V(.069f,.069f,.042f),9,Q(0,0,45),.63f);
                body.M(P.glint,light).Orb(mid-Z(.039f),.034f,7);
            }
            body.M(P.gold,metal).Curve(V(0,4.77f,-.069f),V(.42f*s,4.61f,-.15f),V(.68f*s,4.886f,-.04f),.054f,.006f);
            body.Curve(V(0,4.86f,-.096f),V(.183f*s,4.82f,-.133f),V(.236f*s,5.09f,-.065f),.056f,.008f);
        }
        body.M(P.gold,metal).Ball(V(0,4.819f,-.16f),V(.16f,.367f,.129f),12,I,.58f);
        body.M(P.lamp,light).Ball(V(0,4.824f,-.242f),V(.116f,.246f,.051f),12,I,.65f);
        body.Finish(arch,"Архивольт");
        seal=Node("Диск",arch,V(0,2.19f,-.149f));
        dial=Node("Венец",arch,V(0,2.19f,-.267f));
        for(int k=0;k<2;k++){
            var rim=new Carve();
            float rad=k==0?.78f:1.26f;
            rim.M(P.gold,metal).Ring(O,rad,k==0?.037f:.024f,Q(90),88,9);
            rim.M(P.gold,metal).Ring(O,rad+.095f,.013f,Q(90),88,8);
            int count=k==0?12:24;
            for(int j=0;j<count;j++){
                var turn=Q(0,0,360f*j/count);
                var p=turn*Y(rad);
                rim.M(P.gold,metal).Ball(p,V(.041f,.12f,.023f),8,turn,.65f);
                rim.M(P.lamp,light).Ball(p-Z(.02f),V(.017f,.057f,.014f),7,turn,.65f);
                if(k==0){
                    var end=turn*Y(1.026f);
                    rim.M(P.gold,metal).Curve(p,turn*V(.096f,1,-.04f),end,.027f,.009f);
                    rim.Curve(end,turn*V(.113f,1.1f,-.04f),Q(0,0,30)*p,.01f,.021f);
                }
            }
            rim.Finish(k==0?seal:dial,"Солнечная печать");
        }
        LightArch(0);
    }

    void LightArch(float amount){
        way.SetFloat(ArchAmount,amount);
        seal.localRotation=Q(0,0,amount*79+Fresco.time*amount*22);
        dial.localRotation=Q(0,0,-amount*47-Fresco.time*amount*12);
    }
    void BeginCrossing(int chapter){
        crossing=true;destination=chapter;
        lightTone=chapter;
        passageTime=0;
        CursorMode(true);
        finalPass.drawUI=null;
        if(!arch){FinishCrossing();return;}
        Cue(Sound.Ring,Me,.74f);
        Cue(Sound.Recall,Me,.47f);
    }
    void PassArch(float dt){
        if(!test&&(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Space))){FinishCrossing();return;}
        if(test)sim++;
        passageTime+=dt;
        float t=passageTime;
        Fresco.Tick(dt);
        if(t<.224f){
            Shader.SetGlobalVector(CrossingID,TransitColor(S(0,.224f,t)));
            return;
        }
        t-=.224f;
        if(!steppedThrough){
            steppedThrough=true;
            beast.root.gameObject.SetActive(false);
            foreach(var w in walkers)w.root.gameObject.SetActive(false);
            blade=Blade.Hand;locked=false;finishing=false;
            Begin(Act.Rest,1);
            h=new Performance{act=Act.Rest,held=true,forward=F,move=F*1.72f};
            knight.root.SetPositionAndRotation(V(-.188f,0,14.4f),I);
            knight.sword.gameObject.SetActive(true);
            Cue(Sound.Charge,arch.position,.594f);
            Fresco.fireColor=destination==2?new Color(.14f,.64f,1):new Color(.56f,1,.194f);
            Fresco.dark=Fresco.injury=Fresco.blur=Fresco.impact=0;
        }
        float walk=Clamp01(t/2.655f);
        float blend=Ease(walk);
        h.u=Repeat(h.u+dt,1);
        h.move=F*1.76f;
        var pos=VL(V(-.188f,0,14.4f),V(.019f,0,19.04f),walk);
        knight.root.SetPositionAndRotation(pos,I);
        int feet=knight.footfalls;
        knight.Animate(h,dt);
        Fresco.boss=arch.position;
        Fresco.player=pos;
        if(feet!=knight.footfalls){
            Cue(pos.z<16?Sound.Wade:Sound.Step,pos,.96f);
            if(pos.z<16)Fresco.Wave(pos,.68f);
        }
        float visibility=.68f+.32f*S(0,.91f,t);
        LightArch(visibility);
        var target=V(0,1.95f,18.64f);
        var origin=VL(V(-1.83f,1.126f,10.45f),V(.66f,1.82f,15.303f),blend);
        var focal=VL(V(.188f,1.991f,17.04f),target,blend);
        eye.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(focal-origin));
        eye.fieldOfView=Lerp(48,55,blend);
        Fresco.fireball=new Vector4(0,2.1f,18.3f,4+12*S(.38f,2.446f,t));
        Fresco.edgelight=Vector4.zero;
        var fade=Max(S(.364f,0,t),S(1.958f,2.57f,t));
        Shader.SetGlobalVector(CrossingID,TransitColor(fade));
        room.Lights();MatterTick(dt);SoundTick(dt);
        if(t>2.65f)FinishCrossing();
    }
    void FinishCrossing(){
        if(test&&Arg("flow")!="1")return;
        arriving=true;
        crossing=false;
        Chapter.Set(destination,true);Restart();
    }
    void FromArch(float dt){
        arrival=Max(0,arrival-dt);
        Shader.SetGlobalVector(CrossingID,TransitColor(S(0,.45f,arrival)));
    }
}

