using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    void SplitImpact(Walker w,Vector3 contact,Vector3 direction,Damage cause){
        Vector3 p=w.TopCut.position;
        var normal=FxUnit(w.cutPlaneUp,U);
        var outflow=FxUnit(XZ(Me-p),-knight.Front);
        var carry=FxUnit(Vector3.ProjectOnPlane(direction,normal),knight.Right);
        float k=w.splitStrength;
        BleedCut(p+outflow*.103f+carry*.035f,carry,normal,k,0);
        BleedCut(p+outflow*.13f-carry*.052f,-carry,-normal,.66f*k,0);
        Blood(p+outflow*.094f,carry+outflow*.34f+U*.18f,.88f*k,15,0);
        for(int i=0;i<5;i++){
            Vector3 jet=carry*FxRand(.55f,1.12f)+outflow*FxRand(-.24f,.52f)+normal*FxRand(-.62f,.78f);
            Fragment(i==0?2:4,p+outflow*.109f,jet,FxRand(.048f,.094f),FxRand(1.81f,3.8f)*k,3.18f,0);
        }
        // The common slash already handles recoil. Hold the edge for just a
        // few extra milliseconds at the moment the waist separates.
        hitStop=Max(hitStop,cause==Damage.Heavy?.083f:.055f);
        SoundAt(Sound.Bleed,p,.93f*k);
        if(test&&traceCuts)Debug.Log($"SPLIT model={w.rig.id} sim={sim} weapon={cause} original={contact:F2} face={p:F2} normal={normal:F2}");
    }
    void SplitDebris(Walker w,float before){
        float t=w.fall;
        // A second pressure pulse starts at the now exposed vessel, not
        // at the original point in space. It carries the upper part's motion.
        if(before<.123f&&t>=.123f){
            var toward=FxUnit(XZ(w.TopCut.position-w.BottomCut.position),w.root.forward);
            var away=FxUnit(XZ(Me-w.Pos),-w.root.forward);
            BleedCut(w.BottomCut.position+away*.072f,away*.35f-toward*.72f+U*.42f,w.BottomCut.up,.99f,0);
            BleedCut(w.TopCut.position+away*.09f,toward+away*.42f,w.TopCut.up,.84f,0);
        }
        if(t<=.56f){
            int pulse=FloorToInt(t*18);
            if(pulse!=FloorToInt(before*18)){
                var at=w.TopCut.position;
                var dir=w.TopCut.up;
                Blood(at+dir*.018f,dir+w.cutForce*.33f,.92f-.72f*t,pulse<5?5:3,0);
                if((pulse&1)==0){
                    var lip=w.BottomCut.position;
                    Blood(lip,w.BottomCut.up*.78f-w.cutForce*.17f,.82f-.47f*t,4,0);
                }
            }
        }
        if(!w.topLanded&&t>=w.torsoLand+.019f){
            w.topLanded=true;
            Vector3 p=XZ(w.chest.TransformPoint(Y(.34f)));
            Vector3 outward=FxUnit(XZ(w.TopCut.up),w.root.forward);
            bool pool=Nave.Water(p);
            if(pool)Fresco.Wave(p,.93f);
            Splash(p,pool?.95f:.57f,outward,pool?18:8);
            SoundAt(pool?Sound.Drop:Sound.Land,p,.64f);
            Decal(4,p+outward*.12f,U,pool?.55f:.42f,1.38f,0x680308,.19f,pool?.51f:.82f,pool?8:27,outward);
            Blood(p+Y(.092f),outward+U*.23f,.58f,8,0);
        }
        if(!w.lowerLanded&&t>=w.landAt+.068f){
            w.lowerLanded=true;
            Vector3 p=XZ(w.BottomCut.position);
            Decal(4,p,U,.38f,1.33f,0x690506,.22f,.69f,Nave.Water(p)?7:21,w.BottomCut.up);
        }
        if(test&&traceCuts){
            if((t>=.25f&&before<.25f)||(t>=.76f&&before<.76f)||(t>=1.97f&&before<1.97f))
               Debug.Log($"HALVES model={w.rig.id} t={t:F2} gap={Vector3.Distance(w.TopCut.position,w.BottomCut.position):F3} upper={w.TopCut.position:F2} lower={w.BottomCut.position:F2}");
        }
    }

    bool traceCuts;
    float cutAfter=-1;
    Vector3 entryCut,entryVelocity,entryOut;
    Transform cutFollow;
    int finalDrip;
    void BeginFinalCut(Vector3 contact,Vector3 direction){
        cutAfter=0;finalDrip=0;
        cutFollow=skull!=null&&skull.alive?skull.parent:null;
        entryCut=cutFollow?cutFollow.InverseTransformPoint(contact):contact;
        entryVelocity=FxUnit(direction,-U);
        entryOut=FxUnit(XZ(Me-contact),-knight.Front);
        BleedCut(contact+entryOut*.115f,entryVelocity,entryOut,1.5f,Chapter.Level);
        SoundAt(Sound.Bleed,contact,1.29f);
        if(test&&traceCuts){
            var hilt=knight.sword.position;
            var near=Nearest(hilt,knight.Tip,contact);
            Debug.Log($"FINISH impact sim={sim} u={h.u:F3} target={contact:F3} nearest={near:F3} dist={(near-contact).magnitude:F3} reach={(near-hilt).magnitude:F3}");
        }
    }
    void FinalCutTick(float dt){
        if(cutAfter<0)return;
        cutAfter+=dt;
        if(cutAfter>.76f){cutAfter=-1;cutFollow=null;return;}
        var p=cutFollow?cutFollow.TransformPoint(entryCut):entryCut;
        int n=(int)(cutAfter*44);
        if(n<=finalDrip)return;
        finalDrip=n;
        float age=S(.02f,.25f,cutAfter);
        var current=p+entryVelocity*(age*.187f)+entryOut*.18f;
        if(cutAfter<.21f&&hand){
            Vector3 edge=Nearest(knight.sword.position,knight.Tip,current);
            if((edge-current).sqrMagnitude<.54f)current=VL(current,edge,.49f);
        }
        var spray=entryVelocity*.56f+entryOut*.43f+knight.Right*(.84f*Sin(n*1.7f));
        if(n==6||n==10)BleedCut(current,entryVelocity+knight.Right*(n==6?1.13f:-.61f),entryOut,.96f,Chapter.Level);
        if(cutAfter<.29f){
            Blood(current,spray,.97f,6,Chapter.Level);
            if(n%3==0)Fragment(4,current,spray,.098f,2.38f,3.66f,Chapter.Level);
        }else if(n%3==0&&current.y>.05f)Blood(current,entryVelocity+entryOut*.37f,.54f,3,Chapter.Level);
    }
}



