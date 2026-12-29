using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    Vector3 OrderCourse(Walker w,Vector3 desired,float d)
    {
        // March tests both timers after this call. Only extend a free beat;
        // never shorten Predator's reservation or interrupt a committed attack.
        if(w.attack<0&&w.delay<=0&&walkerBeat<=0&&d<(w.crawl?1.28f:1.46f)){
            // Leave room to react after contact before the next warning.
            // Even the .494 s wind-up then lands beyond the .572 s immunity.
            // Use one reservation for everyone so fast roles keep their turn.
            float hold=mercy-.425f;
            bool wait=false;
            foreach(var other in walkers){
                if(other==w||!other.live)continue;
                if(other.attack>=0){
                    hold=Max(hold,other.Contact-other.attack+.34f);
                }else if(!wait&&other.delay<w.delay-.22f){
                    // Prefer a ready neighbour skipped on earlier beats over
                    // the fixed list order. Do not wait on distant actors.
                    var toPlayer=XZ(Me-other.Pos);
                    wait=toPlayer.sqrMagnitude<Sqr(other.crawl?1.27f:1.45f)&&
                        Vector3.Dot(other.root.forward,toPlayer.normalized)>.84f;
                }
            }
            if(hold>0)walkerBeat=hold;
            else if(wait)w.delay=.062f;
            else{
                Vector3 height=Y(w.crawl?.38f:1.06f);
                if(Physics.Linecast(w.Pos+height,Me+height,StageMask,QueryTriggerInteraction.Ignore))
                    w.delay=.16f;
            }
        }

        // Preserve ProcessionCourse's detours around pillars and the boss.
        // Return to the original heading before the strike cone is tested.
        if(w.crawl||w.attack>=0||d<=1.5f||d>=10.5f)return desired;
        Vector3 inward=XZ(Me-w.Pos).normalized;
        float free=S(.73f,.98f,Vector3.Dot(inward,desired));
        if(free<=0)return desired;
        Vector3 tangent=Vector3.Cross(U,inward);
        float room=free*S(1.5f,2.38f,d)*(1-S(6.7f,10.5f,d));
        float bend;
        int role=w.Role;
        switch(role){
            case 0: // Give the swinging censer a broad approach from the weapon side.
                bend=.41f*(w.side>0?1:-1)*S(1.6f,3.8f,d);break;
            case 1: // A short outside step, then a straight thrust.
                bend=-.36f*Bump(1.62f,2.7f,4.2f,d);break;
            case 3: case 4: case 10:{
                Vector3 gaze=VrActive?XZ(vrHeadRot*F):XZ(knight.Front);
                if(gaze.sqrMagnitude<.01f)gaze=XZ(knight.Front);
                gaze.Normalize();
                // Positive tangent points to the player's left on a frontal approach.
                float behind=Vector3.Dot(inward,gaze);
                if(role==10){
                    float side=Vector3.Dot(tangent,gaze);
                    bend=(side<-.12f?1f:-1f)*1.92f*(1-S(.57f,.95f,behind));
                }else{
                    float flank=role==3?1.18f:-.91f*(.81f+.19f*Sin(w.life*3.4f));
                    bend=flank*Clamp(-behind,-1,1);
                }
                break;
            }
            case 5: bend=.24f*S(2.4f,5.6f,d);break;
            case 7:{ // Drift sideways on guard, close after the player's swing.
                float wait=Max(S(.05f,.75f,w.delay),vrCutMoving||sweep||act==Act.Crush?1f:0f);
                bend=(w.side>0?1:-1)*(.24f+2.35f*wait)*(1-S(2.6f,4.6f,d));
                break;
            }
            case 8: bend=.86f*Sin(4.44f*w.life+.48f*d)*(1-S(4.6f,7.8f,d));break;
            case 9: bend=-.51f*Bump(1.57f,2.27f,3.64f,d);break;
            case 11: bend=-.26f*S(2.8f,6f,d);break;
            default:bend=0;break; // Gatekeeper and prisoner advance head on.
        }
        Vector3 course=(desired+tangent*(bend*room)).normalized;
        // Stage the second row outside the attack cone. The first three keep
        // their approach. No radial teleport or position correction here.
        if(d<3.35f){
            int ahead=0;
            float inner=Min(1.73f,d-.04f);
            foreach(var other in walkers){
                if(other==w||!other.live||XZ(other.Pos-Me).sqrMagnitude>=inner*inner)continue;
                if(++ahead<3)continue;
                float ring=free*S(1.5f,1.92f,d)*(1-S(2.35f,3.35f,d));
                float turn=role==3?1:role==4?-1:role==10?Sign(bend):1;
                course=Vector3.Lerp(course,tangent*turn-inward*.16f,ring).normalized;
                break;
            }
        }
        // Reject an extra sidestep into a pillar, arena edge or grounded boss.
        // Let the existing route and collision solver handle the narrow gap.
        Vector3 probe=w.Pos+course*.54f;
        if(Boss.y<.99f&&XZ(probe-Boss).sqrMagnitude<Sqr(2.02f))return desired;
        if((Nave.ClampArena(probe,.321f)-probe).sqrMagnitude>.0001f)return desired;
        return course;
    }

    float OrderSpeed(Walker w,float d)
    {
        if(w.crawl)return 1f;
        switch(w.Role){
            case 0:return .92f+.08f*Cos(w.life*2.7f);
            case 1:return .9f+.22f*Bump(1.55f,2.85f,5.4f,d);
            case 2:return .78f+.08f*S(3,8,d);
            case 3:return 1.06f+.23f*(1-S(1.9f,4.3f,d));
            case 4:return 1.02f+.26f*Sin(w.life*3.4f);
            case 5:return .84f+.09f*S(2,5,d);
            case 6:return .97f+.46f*Bump(1.37f,3.2f,6.45f,d);
            case 7:{
                float guard=Max(S(.05f,.75f,w.delay),vrCutMoving||sweep||act==Act.Crush?1f:0f);
                return Lerp(1.17f,.71f,guard*(1-S(2.5f,4.4f,d)));
            }
            case 8:return 1.06f+.11f*Cos(w.life*4.44f+.48f*d);
            case 9:return 1.11f+.19f*(1-S(1.7f,3.8f,d));
            case 10:return .82f+.27f*S(2.3f,4.7f,d);
            case 11:return .74f+.13f*S(2.6f,7.5f,d);
            default:return 1;
        }
    }

    float OrderLunge(Walker w,float d)
    {
        if(w.crawl)return 1;
        // Only shape the motion under the authored contact envelope. The hand
        // still has to reach the player at the original animation's contact.
        float late=S(.59f,.88f,w.attack/w.Contact);
        float gap=S(1.05f,1.52f,d);
        switch(w.Role){
            case 0:return 1.12f+.09f*late;
            case 1:return .94f+.36f*late;
            case 2:return .88f+.09f*gap;
            case 3:return 1.34f-.12f*late;
            case 4:return 1.03f+.12f*gap;
            case 5:return 1.08f+.26f*late;
            case 6:return 1.21f+.12f*gap;
            case 7:return 1.02f+.29f*gap;
            case 8:return 1.06f;
            case 9:return 1.13f-.31f*late;
            case 10:return .93f+.13f*gap;
            case 11:return .81f+.33f*late;
            default:return 1;
        }
    }

    float OrderDamage(Walker w)
    {
        if(w.crawl)return 1.8f;
        switch(w.Role){
            case 0:return 3.2f;
            case 1:return 2.7f;
            case 2:return 3.9f;
            case 3:return 2.4f;
            case 4:return 2.2f;
            case 5:return 4.3f;
            case 6:return 3.1f;
            case 7:return 2.6f;
            case 8:return 3.4f;
            case 9:return 1.9f;
            case 10:return 2.3f;
            case 11:return 4.7f;
            default:return 2.9f;
        }
    }

    void OrderSignal(Walker w)
    {
        // Use the active wrist after BeginStrike chooses the surviving arm.
        // SoundAt keeps the warning spatial without invoking player feedback.
        int side=w.side>0?1:-1;
        Vector3 wrist=w.arms[side>0?1:0].tip.TransformPoint(Y(-.084f));
        Vector3 across=w.root.right*side;
        Vector3 origin=wrist+across*.045f;
        int tint,count;
        float lift,spread;
        switch(w.Role){
            case 0:
                SoundAt(Sound.Throw,origin,.47f);
                tint=0xff8126;count=4;lift=.93f;spread=1.13f;break;
            case 1:
                SoundAt(Sound.Charge,origin,.81f);
                tint=0xffdd85;count=3;lift=.83f;spread=.53f;break;
            case 2:
                SoundAt(Sound.Bash,origin,.74f);
                tint=0xc5cbd6;count=2;lift=.31f;spread=.82f;break;
            case 3:
                SoundAt(Sound.Cut,origin,.38f);
                tint=0xe6ecff;count=3;lift=.52f;spread=1.29f;break;
            case 4:
                SoundAt(Sound.Fly,origin,.38f);
                tint=0xffcf72;count=4;lift=1.16f;spread=.93f;break;
            case 5:
                SoundAt(Sound.Crack,origin,.46f);
                SoundAt(Sound.Steel,origin,.22f);
                tint=0x70e2ff;count=4;lift=.46f;spread=.78f;break;
            case 6:
                SoundAt(Sound.Land,w.Pos,.39f);
                SoundAt(Sound.Steel,origin,.43f);
                tint=0xef9264;count=3;lift=.55f;spread=.95f;break;
            case 7:
                SoundAt(Sound.Charge,origin,.54f);
                SoundAt(Sound.Drop,origin,.59f);
                tint=0xffad39;count=3;lift=1.29f;spread=.29f;break;
            case 8:
                SoundAt(Sound.Drop,origin,.72f);
                SoundAt(Sound.Whoosh,origin,.26f);
                tint=0xa7eb62;count=4;lift=.82f;spread=.67f;break;
            case 9:
                SoundAt(Sound.Dodge,origin,.59f);
                SoundAt(Sound.Steel,origin,.31f);
                tint=0xffe6c1;count=2;lift=.72f;spread=1.18f;break;
            case 10:
                SoundAt(Sound.Recall,origin,.63f);
                tint=0xbb8fff;count=3;lift=.97f;spread=.72f;break;
            case 11:
                SoundAt(Sound.Bash,origin,.62f);
                SoundAt(Sound.Whoosh,origin,.32f);
                tint=0xfe5732;count=4;lift=.38f;spread=1.24f;break;
            default:return;
        }
        for(int i=0;i<count;i++){
            float t=2f*i/(count-1)-1;
            var p=origin+across*(.047f*t)+U*(.022f*(i%2));
            var drift=across*(t*spread)+U*(lift+.27f*(1-t*t))-w.root.forward*(.12f+.07f*i);
            Emit(15,p,drift,.014f+.004f*(i%2),.21f+.027f*i,tint,2.75f,2.15f,.012f);
        }
    }
}
