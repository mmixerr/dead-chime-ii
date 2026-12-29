using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    Transform fxCylinder;
    int spentCases;
    void EjectCases(){
        if(spentCases==0)return;
        if(act!=Act.Reload){spentCases=0;return;}
        // GunPose advances its open/action clip to 4.48+.71 at u=.369.
        if(h.u<.369f)return;
        var drum=fxCylinder?fxCylinder:knight.gun;
        var origin=fxCylinder?drum.position:drum.TransformPoint(V(0,.054f,.062f));
        for(int i=0;i<spentCases;i++){
            float angle=(i+8-spentCases)*PI/4;
            var radial=drum.up*Cos(angle)+drum.right*Sin(angle);
            var p=origin+radial*.035f-drum.forward*.076f;
            Fragment(5,p,-drum.forward*1.41f+radial*.41f-knight.Right*.43f,.077f,FxRand(.77f,1.14f),4.3f);
        }
        spentCases=0;
    }
    void Spark(Vector3 p,Vector3 d,float k,int n,int tint=0xff8024){
        var axis=FxUnit(d,U);
        bool cold=((tint&255)>196);
        for(int i=0;i<n;i++){
            float speed=FxRand(2.4f,10.43f)*Clamp(k,.24f,1.9f);
            var fan=FxScatter().normalized;
            var vel=(fan*.79f+axis*(i%4==0?.29f:.83f))*speed+U*FxRand(.2f,1.93f);
            float duration=FxRand(.134f,.61f);
            var s=Emit(15,p+vel*.003f,vel,FxRand(.006f,.018f),duration,
                i%4==1?(cold?0xcffaff:0xffe6ae):tint,FxRand(2.71f,7.53f),9.81f,FxRand(.006f,.018f));
            s.bounce=i%3==0;
        }
    }
    void Splash(Vector3 p,float power,Vector3 direction,int amount){
        bool mud=Nave.Mud(p);
        if(!mud&&!Nave.Water(p))return;
        power=Clamp(power,.24f,1.79f);
        direction=Vector3.ClampMagnitude(direction,2.1f);
        p=XZ(p)+Y(.029f);
        int spokes=Clamp(amount/4,3,14);
        float start=FxRand(0,Tau);
        for(int i=0;i<amount;i++){
            var side=Rad(start+(i%spokes)*Tau/spokes+FxRand(-.19f,.19f));
            var v=(side*FxRand(.43f,2.48f)+Y(FxRand(.37f,mud?2.16f:3.26f))+direction*.78f)*power;
            var o=p+side*FxRand(.036f,.152f)*power;
            if(mud){
                var s=Emit(18,o,v,FxRand(.015f,.048f)*power,.96f,i%3==0?0x9e6d3c:0x5d361a,.46f,9.81f,.0047f);
                s.drop=i%5==1;
                if(i%11==0)Emit(7,o,v*.62f,.119f*power,.25f,0x704428,.54f,4,0,.33f);
            }else{
                var s=Emit(3,o,v,FxRand(.008f,.025f)*power,1.21f,0xb7e6ff,FxRand(.57f,1.47f),9.81f,.0048f);
                s.drop=i==0&&power>.6f;
                if(i<spokes&&power>.43f){
                    // Thin torn sheets separate into the beads above them.
                    Emit(21,o,v*.76f,.096f*power,FxRand(.11f,.195f),0x92d8ff,.69f,9.81f,.041f,.53f);
                }
            }
        }
        if(!mud)Decal(14,XZ(p),U,.62f*power,1,0xade1ff,.59f,.71f,.64f);
    }
    partial void Footprint(Vector3 p,int who,float f){
        p=XZ(p);
        bool mud=Nave.Mud(p),wet=Nave.Water(p);
        if(who==1||who==2)f*=1.24f;
        if(wet||mud){
            Fresco.Wave(p,.74f*f);
            Splash(p,f,who<5?-knight.Front:-beast.Front,who==4?14:who<5?18:35);
        }else if(f>.87f){
            for(int i=0;i<3;i++)
                Emit(1,p+Y(.043f),FxScatter()*.33f+Y(.31f),.14f,.38f,0xb09d86,.48f,0,0,.29f);
        }
        if(who==1||who==2){
            Decal(8,p+knight.Front*.062f,U,.122f,1.79f,mud?0x59311b:0x101f25,.21f,
                mud?.94f:wet?.29f:.15f,mud?19:wet?1.39f:4.7f,knight.Right);
        }
    }
    partial void Tracer(Vector3 start,Vector3 end,float size){
        var s=Emit(5,(start+end)*.5f,(end-start)*.5f,.0078f,.092f,0xffcb85,size*2.39f,0,0,.72f);
        s.settled=true;
    }
    void RingFX(Vector3 pos,float radius,float duration,int color=0xff8319,float gain=2.64f){
        Emit(6,XZ(pos)+Y(.038f),O,radius,duration,color,gain);
    }
    void MuzzleFX(Vector3 p,Vector3 d){
        var dir=FxUnit(d,knight.Front);
        var right=FxUnit(Vector3.Cross(U,dir),knight.Right);
        var up=Vector3.Cross(dir,right);
        Emit(0,p+dir*.127f,O,.482f,.088f,0xff7c1d,3.54f);
        Emit(17,p+dir*.145f,dir*2.57f,.291f,.113f,0xffc475,1.74f);
        for(int i=0;i<6;i++){
            float a=Tau*i/6;
            var vent=right*Cos(a)+up*Sin(a);
            var z=dir*(i==0?1:.57f)+vent*(i==0?0:.32f);
            Emit(16,p,z*6.41f,i==0?.141f:.065f,FxRand(.061f,.09f),i==0?0xffe4a4:0xff7816,4.21f,0,.028f);
        }
        for(int i=0;i<7;i++){
            var drift=dir*FxRand(.76f,2.62f)+U*FxRand(.25f,.89f)+FxScatter()*.59f;
            Emit(1,p+dir*FxRand(.085f,.49f),drift,FxRand(.179f,.387f),FxRand(.37f,.61f),0xb6a48f,.58f,0,0,.32f);
        }
        Spark(p+dir*.077f,dir,1.16f,21);
    }
    partial void Impact(Sound cue,Vector3 p,float power,Vector3 d){
        switch(cue){
            case Sound.Throw:{
                // Cast is fired from the palm before TraceThrow tests a hit.
                // Trail the moving blade without an impact flash or radial sparks.
                var axis=FxUnit(d,F);
                for(int i=0;i<14;i++){
                    var along=axis*FxRand(.29f,1.14f);
                    Emit(0,p+along+FxScatter()*.041f,axis*FxRand(3,8),FxRand(.018f,.039f),
                        FxRand(.057f,.117f),0xffb358,1.17f);
                }
                break;
            }
            case Sound.Catch:{
                var guard=p+knight.bladeAngle*Z(.262f);
                Spark(guard,U,power*.53f,13);
                Emit(0,guard,O,.17f,.103f,0xff8e32,1.61f);break;
            }
            case Sound.Recall:Spark(p,d,power*.84f,19);break;
            case Sound.Steel:
                // Guard contacts arrive at the grip. Light the blocking steel
                // above the crossguard, leaving the gauntlet readable.
                if(act==Act.Guard&&p==knight.RH)p+=knight.sword.forward*.49f;
                Spark(p,d,power+.19f,power>.45f?22:6);
                if(power>.37f)Emit(0,p,O,.32f*power,.091f,0xffae51,4);
                break;
            case Sound.Crack:Spark(p,d,power*.51f,14,SealTint);break;
            case Sound.Fire:MuzzleFX(p,d);break;
            case Sound.Reload:
                spentCases=Clamp(8-shots,0,8);
                break;
            case Sound.Burst:
                Spark(p+U,U,1.37f,105);
                RingFX(p,14.61f,1.524f);RingFX(p,10.26f,.927f,0xffca5e,3.8f);
                for(int i=0;i<32;i++){
                    var a=Rad(i*Tau/32,FxRand(.5f,4.22f));
                    Emit(11,XZ(p)+a,2*a+Y(FxRand(.21f,2.1f)),.373f,.663f,0xff3808,1.47f);
                }
                break;
            case Sound.Land:
            case Sound.Slam:{
                Vector3 v=XZ(p);
                Fresco.Wave(v,power*1.52f);
                Splash(v,power*1.08f,O,cue==Sound.Slam?58:39);
                if(cue==Sound.Slam){
                    if(Chapter.Level==1)RingFX(v,3.31f*power,.54f,0xff8734,1.41f);
                    int n=Chapter.Level==1?15:7;
                    for(int i=0;i<n;i++){
                        var a=Rad(FxRand(0,Tau),FxRand(.158f,.72f));
                        var vel=a*FxRand(2,7)+U*FxRand(.5f,2);
                        Emit(1,v+a,vel,.421f,FxRand(.36f,.81f),Chapter.Level==2?0x76bdff:0x978679,.67f,0,0,.36f);
                        Fragment(Chapter.Level==2?6:0,v+a,vel.normalized,FxRand(.061f,.213f),FxRand(1.15f,3.14f));
                    }
                }
                break;
            }
            case Sound.Ring:
                Spark(p,F,power,18,SealTint);
                Emit(17,p,O,.96f,.247f,SealTint,1.43f);break;
            case Sound.Fly:
                for(int i=0;i<10;i++){
                    Vector3 a=Rad(Tau*i/10,FxRand(1.2f,3.7f));
                    Emit(1,XZ(p)+a,a*1.44f+U*.371f,.81f,.89f,0x93afbb,.58f,0,0,.34f);
                }
                break;
            case Sound.Bash:
                Spark(p,d,power,12);Blood(p,d,.66f,14,0);break;
            case Sound.Stun:
                // The review presets set the initial pose before the first tick.
                if(test&&sim==0)break;
                Spark(p,d,1,28,SealTint);
                Emit(0,p,O,.764f,.162f,SealTint,2.91f);break;
        }
    }
    partial void Debris(Vector3 p,Vector3 n,float radius){
        foreach(var b in room.pews){
            if(!b.gameObject.activeSelf)continue;
            var v=b.InverseTransformPoint(p);
            if(Abs(v.x)<1.17f+radius&&Abs(v.y-.42f)<.64f+radius&&Abs(v.z)<.33f+radius){
                b.gameObject.SetActive(false);
                for(int i=0;i<21;i++){
                    Vector3 pos=b.TransformPoint(V(FxRand(-1,1),FxRand(.29f,.83f),FxRand(-.144f,.161f)));
                    Fragment(3,pos,FxUnit(n,U),FxRand(.156f,.77f),FxRand(.45f,3.67f),9);
                    if(i%4==0)Emit(1,pos,FxScatter()+Y(.51f),.26f,.56f,0x9a6d4b,.46f,0,0,.42f);
                }
                return;
            }
        }
        n=FxUnit(n,U);
        if(n.y>.9f&&p.y<.11f){
            Splash(XZ(p),.86f,O,23);
            if(radius>.41f)Decal(9,XZ(p),U,Min(1.41f,radius*1.95f),.93f,0x141519,.073f,.96f,33);
            if(Nave.Water(p)||Nave.Mud(p))return;
        }
        int count=radius<.22f?2:6;
        for(int i=0;i<count;i++)Fragment(0,p,n,FxRand(.027f,.137f),FxRand(.47f,1.81f));
        Emit(1,p,n*.54f,.189f,.379f,0xb4a190,.53f,0,0,.48f);
        if(n.y<=.9f||p.y>=.11f||radius<=.41f)
            Decal(9,p,n,Max(.15f,radius),1.146f,0x0d0a08,.087f,1,65f);
    }
}

