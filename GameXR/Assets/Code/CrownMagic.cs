using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One world-locked cast, independent of the Hunt clock and its contact flags.
    int crownMagicKey;
    float crownMagicWait, crownMagicAge;
    bool crownMagicLive;
    Vector3 crownMagicPoint, crownMagicAxis;

    // Run once per simulation tick, after combat and before MatterTick uploads the cards.
    void CrownMagicTick(float dt)
    {
        int level=Chapter.Level, variant=Chapter.Variant;
        if(variant<1||variant>4||level<1||level>3){
            if(crownMagicKey!=0){crownMagicKey=0;crownMagicLive=false;}
            return;
        }
        int key=4*(level-1)+variant;
        float period,warning,damage;
        int tint;
        switch(key){
            case 1: period=10.4f; warning=1.12f; damage=14; tint=0xff4058;break;
            case 2: period=9.4f;  warning=1.04f; damage=13; tint=0x4feaff;break;
            case 3: period=11.8f; warning=1.22f; damage=16; tint=0xffaa37;break;
            case 4: period=12.4f; warning=1.17f; damage=15; tint=0xc19aff;break;
            case 5: period=10.7f; warning=1.15f; damage=14; tint=0x83ceff;break;
            case 6: period=9.8f;  warning=1.10f; damage=13; tint=0x47ffc3;break;
            case 7: period=11.3f; warning=1.14f; damage=15; tint=0xff7443;break;
            case 8: period=12.7f; warning=1.24f; damage=16; tint=0xffdc58;break;
            case 9: period=10.1f; warning=1.13f; damage=14; tint=0xff3262;break;
            case 10:period=11.6f; warning=1.21f; damage=15; tint=0xff9f22;break;
            case 11:period=9.6f;  warning=1.08f; damage=13; tint=0x43fbe2;break;
            default:period=12.1f;warning=1.19f; damage=16; tint=0xbb7eff;break;
        }
        if(key!=crownMagicKey||mode==Mode.Title){
            crownMagicKey=key;crownMagicLive=false;crownMagicWait=period;
        }
        if(mode==Mode.Pause||mode==Mode.Photo)return;
        // A stagger cancels the telegraph, not merely its graphics. Do not resume a
        // nearly complete warning after the player has been in a finisher.
        if(mode!=Mode.Play||!engaged||hp<=0||bhp<=0||won||finishing||executeReady||
            act==Act.Finisher||(!second&&(dusk||bhp<=Health*.52f))||
            m.exposed||m.act==Hunt.Howl||m.act==Hunt.Wrath||m.act==Hunt.Watch||m.act==Hunt.Die||
            m.act==Hunt.Stun||m.act==Hunt.Down||groundCards==null||cloud==null){
            crownMagicLive=false;
            return;
        }
        dt=Max(0f,dt);
        crownMagicWait=Max(0f,crownMagicWait-dt);
        if(!crownMagicLive){
            if(dt<=0||crownMagicWait>0||m.open||frostLife>0||frozen>0)return;
            // Spend the cooldown in recovery, after the last scheduled impact.
            // The following Walk supplies extra warning time without extending it.
            if(m.act==Hunt.Walk){
                // A direct ice hit slows for 1.68 s, outlasting recovery and
                // the first 0.08 s of Walk. Give a thawed target the full warning.
                // Winter walks can end at 1.08 s, so keep at least 0.50 s clear.
                float startBy=level==2?Min(1.08f,huntDuration)-.50f:.08f;
                if(huntTime>startBy||huntDuration<.7f)return;
            }else{
                float last;
                if(level==1)
                    last=m.act==Hunt.Sky?DiveHit:m.act==Hunt.Bound?LeapHit:m.act==Hunt.Hook?SweepHit:BellHit;
                else if(level==2)
                    last=m.act==Hunt.Bound?.72f:m.act==Hunt.Hook?OrbHit:m.act==Hunt.Toll?FrostHit:HailHit+2*VolleyGap;
                else
                    last=m.act==Hunt.Hook?SweepHit:m.act==Hunt.Hammer?ThornHit+2*VolleyGap:m.act==Hunt.Toll?NestNova:RushEnd;
                if((m.u-last)*huntDuration<.21f||huntDuration-huntTime<.18f)return;
            }
            crownMagicPoint=XZ(Me);
            crownMagicAxis=XZ(Me-Boss).normalized;
            if(crownMagicAxis.sqrMagnitude<.5f)crownMagicAxis=F;
            crownMagicAge=0;crownMagicWait=period;crownMagicLive=true;
            SoundAt(level==1?Sound.Ring:level==2?Sound.Charge:Sound.Steel,beast.Core,.72f);
            dt=0; // the first rendered sample always gets the full warning
        }
        float previous=crownMagicAge;
        crownMagicAge+=dt;
        float age=crownMagicAge;
        if(age>=warning+.18f){crownMagicLive=false;return;}
        bool impact=previous<warning&&age>=warning;
        float t=Clamp01(age/warning);
        float flash=age<warning?0:1-S(warning,warning+.18f,age);
        float alpha=age<warning?.78f+.18f*t:flash;
        float power=1.2f+.62f*t+.83f*S(.76f,1,t)+.45f*flash;
        var center=crownMagicPoint;
        var forward=crownMagicAxis;
        var right=Vector3.Cross(U,forward);
        var player=XZ(Me);
        var lift=Y(SealY+.012f);
        bool contact=false;

        // Kind 5 is the static, soft-edged stroke in Matter.shader. All surfaces
        // use the existing overlay buffers, rebuilt once per frame without trails.
        void Stroke(Vector3 a,Vector3 b,float width,float intensity=1f){
            var half=(b-a)*.5f;
            if(half.sqrMagnitude<.000001f)return;
            groundCards.Rect((a+b)*.5f+lift,half,Vector3.Cross(U,half).normalized*width,
                5,tint,alpha*intensity,power);
        }
        // A small floating point descends to the footprint. A narrow, tapered
        // shard replaces it on contact. Do not place a flash at the viewer's eyes.
        void Beacon(Vector3 p,float height){
            float h0=.17f+height*(1-t);
            var view=XZ(eye.transform.position-p);
            var lateral=view.sqrMagnitude>.01f?Vector3.Cross(U,view.normalized):right;
            float span=flash>0?.104f*flash:.037f;
            var basePoint=p+lift;
            var tip=basePoint+Y(flash>0?(.25f+height)*flash:h0);
            cloud.Add(basePoint-lateral*span,basePoint+lateral*span,tip+lateral*.006f,tip-lateral*.006f,
                5,tint,(flash>0?.8f:.34f)*alpha,power,0,0);
            if(flash==0&&(tip-eye.transform.position).sqrMagnitude>.16f){
                float glow=.075f+.06f*t;
                cloud.Rect(tip,eye.transform.right*glow,eye.transform.up*glow,0,tint,.68f,power);
            }
        }
        // A strip with unequal widths is a bounded cone. Test against the same
        // interpolated width that defines the four corners drawn below.
        void Strip(Vector3 a,Vector3 b,float ra,float rb){
            Vector3 line=b-a;
            float length=line.magnitude;
            if(length<.001f)return;
            var dir=line/length;
            var side=Vector3.Cross(U,dir);
            float along=Vector3.Dot(player-a,dir)/length;
            if(along>=0&&along<=1&&Abs(Vector3.Dot(player-a,side))<=Lerp(ra,rb,along))contact=true;
            var a0=a-side*ra;var a1=a+side*ra;
            var b0=b-side*rb;var b1=b+side*rb;
            groundCards.Add(a0+lift,b0+lift,b1+lift,a1+lift,5,tint,alpha*(.22f+.3f*flash),power,0,0);
            Stroke(a0,b0,.046f);Stroke(a1,b1,.046f);
            Stroke(a0,a1,.034f);Stroke(b0,b1,.034f);
            var lineAt=VL(a,b,t);var w=side*Lerp(ra,rb,t);
            Stroke(lineAt-w,lineAt+w,.047f,.76f);
        }
        void Disk(Vector3 p,float r){
            if((player-p).sqrMagnitude<=r*r)contact=true;
            float outer=r/.912f;
            groundCards.Rect(p+lift,X(outer),Z(outer),6,tint,alpha,power);
            float inner=outer*(.83f-.64f*t);
            groundCards.Rect(p+lift,X(inner),Z(inner),6,tint,.58f*alpha,power);
            Beacon(p,.75f);
        }
        void Band(Vector3 p,float inner,float outer,float halfArc){
            var offset=player-p;
            float distance=offset.magnitude;
            if(distance>=inner&&distance<=outer&&Vector3.Dot(offset,forward)>=distance*Cos(halfArc))
                contact=true;
            int steps=halfArc>=PI?44:22;
            Vector3 prev=forward*Cos(halfArc)-right*Sin(halfArc);
            for(int j=1;j<=steps;j++){
                float angle=halfArc*(2f*j/steps-1);
                Vector3 ray=forward*Cos(angle)+right*Sin(angle);
                Stroke(p+prev*inner,p+ray*inner,.042f);
                Stroke(p+prev*outer,p+ray*outer,.042f);
                if(j%2==0)Stroke(p+ray*inner,p+ray*outer,.023f,.52f);
                if(j%5==1)Beacon(p+ray*Lerp(inner,outer,.5f),.52f);
                prev=ray;
            }
            if(halfArc<PI){
                Stroke(p+prev*inner,p+prev*outer,.04f);
                var other=forward*Cos(halfArc)-right*Sin(halfArc);
                Stroke(p+other*inner,p+other*outer,.04f);
            }
        }

        switch(key){
            case 1: // Кровавый регент — two intersecting chain blades
                for(int s=-1;s<=1;s+=2){
                    var arm=(forward+right*s).normalized*2.86f;
                    Strip(center-arm,center+arm,.46f,.46f);
                    Beacon(center-arm,.79f);Beacon(center+arm,.79f);
                }
                break;
            case 2: // Громокрыл — angular bolt with a fork at the grounded end
            {
                var joint=center-forward*1.25f+right*.93f;
                var start=center-forward*2.76f-right*.58f;
                var end=center+forward*1.71f+right*1.24f;
                var spur=center+forward*.68f-right*1.92f;
                Strip(start,joint,.34f,.38f);
                Strip(joint,center,.38f,.46f);
                Strip(center,end,.46f,.28f);
                Strip(center,spur,.46f,.22f);
                Disk(center,.55f);
                Beacon(start,1.28f);Beacon(joint,.87f);Beacon(end,.67f);Beacon(spur,.67f);
                break;
            }
            case 3: // Пепельный епископ — a fan of votive flames
            {
                var origin=center-forward*2.84f;
                var rim=center+forward*1.24f;
                Strip(origin,rim,.18f,1.92f);
                for(int i=-2;i<=2;i++){
                    var flame=rim+right*(i*.88f);
                    Stroke(origin,flame,.021f,.46f);
                    Beacon(flame,.92f-.12f*Abs(i));
                }
                break;
            }
            case 4: // Властелин затмения — the eye of the eclipse is safe
                Band(center-forward*1.83f,1.08f,2.58f,PI);
                break;
            case 5: // Снегобор — three parallel frozen furrows
                for(int s=-1;s<=1;s++){
                    var p=center+right*(s*1.94f);
                    var end=p+forward*(s==0?2.36f:1.55f);
                    Strip(p-forward*2.82f,end,.42f,.42f);
                    for(int j=0;j<4;j++)Beacon(VL(p-forward*2.82f,end,j/3f),.68f+.11f*j);
                }
                break;
            case 6: // Ткач душ — three threads with a hollow triangular interior
            {
                var left=center-right*2.15f;
                var rightEnd=center+right*2.15f;
                var apex=center-forward*3.58f;
                Strip(left,rightEnd,.39f,.39f);Strip(rightEnd,apex,.39f,.39f);Strip(apex,left,.39f,.39f);
                Beacon(left,1.03f);Beacon(rightEnd,1.03f);Beacon(apex,1.03f);
                break;
            }
            case 7: // Князь погребений — oblique sarcophagus with gold ribs
            {
                var axis=Q(0,29)*forward;
                var edge=Vector3.Cross(U,axis)*.93f;
                var a=center-axis*1.97f;var b=center+axis*1.97f;
                Strip(a,b,.93f,.93f);
                for(int j=1;j<=5;j++){
                    var row=VL(a,b,j/6f);
                    Stroke(row-edge,row+edge,.029f,.64f);
                }
                Beacon(a+edge,.94f);Beacon(a-edge,.94f);Beacon(b+edge,.63f);Beacon(b-edge,.63f);
                break;
            }
            case 8: // Слепое солнце — six flaring rays, with open sectors between them
            {
                var hub=center-forward*2.22f;
                for(int j=0;j<6;j++){
                    var axis=Q(0,j*60)*forward;
                    Strip(hub+axis*.66f,hub+axis*3.63f,.16f,.60f);
                    Beacon(hub+axis*3.63f,.72f);
                }
                break;
            }
            case 9: // Шипоцвет — a corolla with a hollow centre
            {
                var heart=center-forward*1.49f;
                for(int j=0;j<5;j++){
                    var axis=Q(0,72*j)*forward;
                    var bud=heart+axis*1.49f;
                    Disk(bud,.92f);
                    Stroke(bud-axis*.64f,bud+axis*.64f,.032f);
                    Beacon(bud+axis*.64f,.49f);
                }
                break;
            }
            case 10: // Янтарная матка — contiguous cells of a honeycomb
                for(int cell=-1;cell<=1;cell++){
                    const float radius=1.04f;
                    var p=cell==0?center:center+(right*(cell*.8660254f)-forward*1.5f)*radius;
                    bool inside=true;
                    for(int j=0;j<6;j++){
                        var a=Q(0,60*j)*forward;
                        var b=Q(0,60*j+60)*forward;
                        var normal=(a+b).normalized;
                        if(Vector3.Dot(player-p,normal)>radius*.8660254f)inside=false;
                        Stroke(p+a*radius,p+b*radius,.048f);
                        Stroke(p+a*(radius*.82f),p+a*(radius*(.75f-.53f*t)),.036f,.65f);
                    }
                    contact|=inside;
                    Beacon(p,.94f);
                }
                break;
            case 11: // Ловец прилива — a single curved breaker across the approach
                Band(center-forward*3.12f,2.51f,3.73f,1.10f);
                break;
            case 12: // Пожиратель звёзд — an asymmetric meteor field
                Disk(center,1.09f);
                Disk(center+right*2.13f+forward*.71f,.81f);
                Disk(center-right*1.86f+forward*1.54f,.96f);
                Disk(center-right*.59f-forward*2.45f,.73f);
                break;
        }

        // A small light on the caster is visible while looking at its torso.
        // Keep the edge colour and the sound local to this pattern.
        if(age<warning){
            float radius=.21f-.13f*t;
            cloud.Rect(beast.Heart,eye.transform.right*radius,eye.transform.up*radius,
                10,tint,.78f,power);
            if(previous<warning-.24f&&age>=warning-.24f)
                SoundAt(Sound.Whoosh,center+Y(.24f),.62f);
        }
        if(!impact)return;
        SoundAt(level==2?Sound.Crack:Sound.Slam,center+Y(.1f),.91f);
        // Only a single contact is possible, including overlapping cells.
        if(contact)BossContact(damage);
    }
}
