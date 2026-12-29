using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Morok
{
    static readonly int[] Folds={233,239,244,249,255,260,265,271,276,281,287,292,297};
    static readonly int[] Tails={303,310,318,326,333,341,349,356,364,372,379};
    static readonly int[] Fingers={21,26,34,39,47};

    // Extremal crystal tips of each orbit, in its own frame. During a spell
    // both the source track and the storm expand, sometimes more than a metre
    // below the floor. Lift the shared pivot, keeping all three rings together.
    static readonly Vector3[][] FrostTips={
        new[]{V(-.943f,-1.506f,.782f),V(-.771f,-1.754f,-.527f),V(-.733f,-1.75f,-.565f),
            V(-.667f,-1.737f,-.647f),V(-.469f,-1.625f,.702f),V(-.26f,-1.619f,-1.199f),
            V(.538f,-1.675f,1.154f),V(.596f,-1.801f,.665f),V(.616f,-1.596f,-.799f),
            V(1.037f,-1.712f,.27f),V(1.051f,-1.579f,-.542f)},
        new[]{V(-1.217f,-1.453f,-.319f),V(-.789f,-1.509f,-.333f),V(-.784f,-1.508f,-.341f),
            V(-.158f,-1.309f,-1.105f),V(-.086f,-1.359f,1.136f),V(.004f,-1.351f,-.985f),
            V(.723f,-1.497f,.94f),V(1.144f,-1.46f,.39f)},
        new[]{V(-.859f,-1.175f,-.806f),V(-.823f,-1.172f,-.836f),V(-.818f,-1.174f,-.793f),
            V(-.004f,-1.005f,1.174f),V(.838f,-.803f,-1.083f),V(1.073f,-1.006f,-.037f)}
    };
    void GroundFrost(){
        float low=100;
        for(int i=0;i<FrostTips.Length;i++){
            var frame=n[452+i*4].localToWorldMatrix;
            foreach(var p in FrostTips[i])
                low=Min(low,frame.m10*p.x+frame.m11*p.y+frame.m12*p.z+frame.m13);
        }
        if(low<.104f)n[451].position+=Y(SoftStop(.033f-low,.071f));
    }

    void AnimateWinter(Motion m){
        float u=m.u,t=m.t,drop=m.drop,dead=m.death;
        float slide=m.bound?Window(.083f,.234f,.618f,.86f,u):0;
        float sky=m.sky?Window(.056f,.192f,.506f,.825f,u):0;
        float cast=m.hook||m.toll||m.hammer||m.sky?1:0;
        float release=m.hook?.4f:m.sky?.5f:m.hammer?.55f:.66f;
        float charge=cast*Window(.023f,release-.141f,release-.098f,release+.022f,u);
        float blast=cast*Window(release-.112f,release,release+.065f,release+.275f,u);
        float returnOrb=m.hook?Window(.4f,.453f,.795f,.877f,u):0;
        float wave=m.hammer||m.sky?
            Bump(release+.015f,release+.11f,release+.182f,u)+
            .84f*Bump(release+.132f,release+.21f,release+.286f,u)+
            .65f*Bump(release+.238f,release+.31f,release+.404f,u):0;
        float life=1-dead;
        float ritual=m.rage?Window(.04f,.254f,.524f,.79f,u):0;
        float orbit=m.rage?S(.19f,.685f,u):0;
        float focus=m.phase*(1-Max(blast,charge));
        float surge=Sin(m.pulse*17)*focus;
        float cold=legPain[1]-legPain[0];
        float drift=Sin(t*2.35f),sway=Sin(t*1.67f-.54f);
        float bank=slide*m.side;
        var levitate=n[1];
        // The AI owns altitude. This small, independent heave keeps the hem clear even at rest.
        levitate.localPosition+=V(.061f*sway+.15f*m.turn-.166f*bank,
            .117f+.067f*drift+.098f*sky+.187f*m.call+.081f*slide-.087f*blast-.065f*wave+.095f*focus+.046f*surge-.27f*m.gather+.32f*m.burst,
            .089f*m.walk-.16f*m.hurt-.293f*m.jolt+.168f*blast)*life;
        if(drop>0){
            levitate.localPosition=VL(levitate.localPosition,
                V(m.side*(.112f+.097f*dead),.859f-.28f*dead-.056f*m.shock+.026f*drift*life+.082f*Max(0,m.bounce),.183f+.19f*dead),drop);
        }
        AddRot(levitate,0,9*bank+11*m.turn,0);
        float lean=8*m.walk*travel.z-11*m.call-18*m.jolt-7*m.hurt+4*blast+5*wave+15*m.gather-11*m.burst-5*m.torso;
        float roll=9*m.turn-m.veer-13*bank-6*m.walk*travel.x;
        AddRot(body,lean,-7*bank,roll);
        if(drop>0)body.localRotation=Quaternion.Slerp(body.localRotation,Q(56+37*dead+3*m.shock-9*m.jolt-3*m.bounce,4*m.side,8*m.side+11*m.turn),drop);
        AddRot(face,-lean*.48f-14*m.head-18*drop+13*dead+4*sky-10*m.burst+6*m.tail+5*m.bounce,-4*sway-5*bank,7*m.turn-roll*.31f);
        if(m.collapse)YieldToBlade(m,levitate,levitate);
        AddRot(n[21],7*m.head+9*charge+14*m.call+6*drop+6*m.burst);
        AddRot(n[222],4*m.torso,0,18*m.call+9*wave-13*drop+8*drift+360*orbit+17*surge+13*m.weak+10*m.tail);
        AddRot(n[26],-4*headSnap.Value,0,6*m.bounce);
        // Winter star and belt gem are separate objects. The breast crystal brightens by
        // rising clear of the breastplate, leaving the belt buckle where it belongs.
        bell.localScale*=1+.87f*m.open+.25f*m.call+.09f*wave+.22f*m.phase+.47f*m.burst+.18f*m.weak;
        bell.localPosition+=Z(.141f*m.open);
        AddRot(bell,9*m.weak,0,8*drift*m.open+14*m.weak+7*m.torso);
        AddRot(n[49],0,0,-4*sway);
        for(int i=0;i<2;i++){
            int s=2*i-1,k=i==0?139:56;
            var arm=n[k];var pad=n[k+68];
            bool lead=m.side==s;
            float active=m.hook&&!lead?.22f:1;
            float grip=gripSnap[i].Value;
            float raise=(m.hammer?33:m.sky?38:m.toll?24:11)*active*charge+15*m.call+17*m.burst-10*m.gather+7*focus;
            float chop=(m.hook?13:m.hammer?41:32)*blast*active+8*wave;
            float flinch=armPain[i],loss=lost[i]?S(0,.27f,brokenTime[i]):0;
            if(m.hook&&!lead)arm.localRotation=Quaternion.Slerp(arm.localRotation,I,.78f*Max(blast,charge));
            float inward=m.hook&&lead?(s<0?22:5)*blast:0;
            float wing=raise-9*slide+10*flinch+5*m.walk*s*Cos(m.beat)-14*drop;
            AddRot(arm,chop-.56f*raise-14*flinch-17*slide-43*drop+10*dead,
                s*(9*slide-inward-12*m.call+16*drop+15*dead-20*m.gather+13*m.burst),s*wing+7*bank);
            AddRot(pad,-.19f*raise+6*blast,0,s*(.42f*wing-8*loss));
            if(lost[i])continue;
            for(int j=0;j<Fingers.Length;j++){
                float delay=Sin(t*4.28f+.47f*j+s*.4f)*(1.6f+3*charge);
                float close=17*charge*active-12*blast*active+11*drop+9*flinch+15*grip+13*m.gather-16*m.burst+6*surge;
                AddRot(n[k+Fingers[j]],(close+delay)*(j==4?-.5f:.68f),0,(close+delay)*(j==4?.53f:-.65f));
            }
            var globe=orb[i];
            float shrink=lead?returnOrb:0;
            globe.localScale*=(1+.074f*Sin(t*6+s)+.32f*charge+.17f*wave)*(1-.97f*shrink)*(1-.93f*drop)*(1-.99f*dead);
            globe.localPosition+=V(0,.05f*drift+.107f*charge,.053f*wave);
            // The two existing stars draw together, split high over the crown and
            // return to their own hands. A missing arm takes its star with it.
            if(ritual>0){
                float split=S(.245f,.422f,u);
                var path=Bez(V(.31f*s,1.33f,1.04f),V(.92f*s,2.77f,.8f),V(2.079f*s,1.411f,.25f),split);
                globe.position=VL(globe.position,body.TransformPoint(path),ritual);
            }
            globe.localPosition+=Y(.096f*grip+.07f*surge);
            globe.localScale*=1+.17f*m.phase+.23f*m.burst;
            AddRot(n[k+59],0,s*(110*charge+360*orbit),46*blast+19*grip);
            AddRot(n[k+64],38*wave+17*m.call+23*surge,0,s*(24*charge-360*orbit));
        }
        // Keep the entire cloak attached to the levitation pivot. Only the free ends
        // receive a phase delay, so the embroidered strips trail behind the turn.
        float trail=(m.walk*travel.z*9+4*Sin(t*1.87f)+9*blast-6*charge)*life;
        float drag=(-14*bank-6*m.walk*travel.x+3*Cos(t*2.04f))*life;
        AddRot(n[228],trail+drop*(64+14*dead)+4*m.tail+5*m.bounce+11*m.echo,
            -m.veer+8*bank+11*m.burst+5*m.torso,drag+5*cold);
        for(int j=0;j<Folds.Length;j++){
            float phase=t*3.23f+j*Tau/Folds.Length;
            float ripple=life*(1.72f+3.1f*slide+2.25f*charge+1.62f*m.phase+4*m.echo)*Sin(phase)
                +7*cold*Cos(j*Tau/Folds.Length)+3*m.tail*Sin(4*j);
            AddRot(n[Folds[j]],ripple,0,.68f*ripple);
            if(j<Tails.Length)AddRot(n[Tails[j]],.72f*ripple,2*bank,.34f*ripple);
        }
        AddRot(n[387],-3*drift*life-4*m.walk-2*dead,0,3*bank+6*cold);
        // Keep the stole from passing through the floor on a heavy interruption.
        if(drop>0){
            float bottom=Low(n[387],V(-.09f,-1.41f,.219f));
            bottom=Min(bottom,Low(n[229],V(-.11f,-1.52f,.112f)));
            bottom=Min(bottom,Low(bell,V(.07f,-.29f,.899f)));
            for(int i=0;i<2;i++)if(!lost[i]){
                int k=i==0?139:56;
                bottom=Min(bottom,Low(n[k],V(i==0?-.01f:.01f,-.81f,.09f)));
                bottom=Min(bottom,Low(n[k+21],V(.12f,.16f,.14f)));
            }
            if(bottom<.015f)levitate.localPosition+=Y(.015f-bottom);
        }
        var storm=n[451];
        storm.localScale*=(1+.18f*charge+.32f*m.call+.23f*blast+.18f*m.phase+.36f*m.burst)*(1-.75f*drop)*(1-.99f*dead);
        for(int j=0;j<3;j++){
            var ring=n[452+4*j];
            AddRot(ring,3*sway,(j==1?-1:1)*(91*charge+176*blast+38*wave+70*sky+360*orbit+12*m.pulse*Rad2Deg),6*drift);
            ring.localPosition+=Y(.19f*Sin(3*t+j*.83f)*life+.14f*m.call+.23f*wave+.28f*m.phase+.38f*m.burst+.12f*m.weak);
        }
    }
}
