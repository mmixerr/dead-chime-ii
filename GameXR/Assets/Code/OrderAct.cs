using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    // One call immediately after LivePose(dt), before Blend and Dress.
    // Sample("idle"/"action") resets all nine joints used here on every rig.
    // No accessory transform, planted foot or history buffer is integrated.
    void OrderAct(float dt){
        if(!live||crawl||Bisected||hurt>0||lost==3)return;
        float show=S(0,.35f,spawn);
        if(show<=0)return;

        float contact=Contact;
        float t=Clamp01(attack/contact);
        float back=Clamp01((attack-contact)/(Recovery-contact));
        float rise=Bump(0,.38f,1,spawn);
        float walk=run*S(.18f,.89f,spawn);
        float stride=step*Tau;
        float rock=walk*Sin(stride),lag=walk*Sin(stride-.79f);
        float breath=Sin(life*2.15f+id*1.41f);
        float load=Bump(0,.5f,.95f,t);
        float drive=S(.52f,.96f,t)*(1-S(.04f,.59f,back));
        float settle=Bump(.015f,.29f,.92f,back);
        float carry=1-S(.015f,.56f,t)+S(.41f,1,back);
        // March samples the striking knuckle after Pose. Leave its complete
        // ancestor chain at the authored pose for the contact sample, even
        // if the tick crosses the threshold by more than one normal frame.
        bool crossing=attack>=contact&&(!struck||attack-dt<contact);
        float free=crossing?0:1-S(.67f,.96f,t)+S(.02f,.26f,back);
        int lead=side>0?1:0;

        void Bearing(Vector3 body,Vector3 face){
            // Turn around the lumbar pivot; the gaze partially counters the
            // turn. Headgear can still follow through at the instant of impact.
            body*=show*free;
            if(body.sqrMagnitude>0){
                chest.localRotation=Quaternion.Euler(body)*chest.localRotation;
                neck.localRotation=Q(-.54f*body.x,-.62f*body.y,-.57f*body.z)*neck.localRotation;
            }
            skull.localRotation=Quaternion.Euler(face*show)*skull.localRotation;
        }
        // Targets are measured from the current belt, not from the floor.
        // ArmPose solves the existing upper/lower chain without stretching it.
        void Guide(int i,Vector3 at,Vector3 fingers,float amount,float twist=0,float elbow=.68f){
            int s=2*i-1;
            if(lost==s)return;
            float weight=show*Clamp01(amount)*(i==lead?free:1);
            if(weight<=0)return;
            ArmPose(i,chest.localPosition+at,V(s*elbow,-.64f,-.58f),fingers,weight);
            if(twist!=0)arms[i].tip.localRotation*=Q(0,twist*weight,0);
        }

        switch(Role){
            case 0:{ // Censer on wrist 0: basket trails the carrier, then sweeps wide.
                float pendulum=Sin(life*2.7f-.65f);
                Bearing(V(-8*rise-3*load,5*pendulum+10*load-8*settle,4*load-3*lag),
                        V(-6*rise+4*drive,-4*pendulum,-3*rock));
                Guide(0,V(-.39f-.17f*load+.15f*settle,.16f+.22f*load+.06f*rise,
                          .34f+.072f*rock-.22f*load+.10f*settle),
                      V(.32f*pendulum-.48f*load+.33f*settle,-1,.22f-.24f*lag+.71f*settle),
                      .88f,-15*lag);
                Guide(1,V(.36f,.25f+.2f*load,.24f),V(.2f,-.42f,1),.43f*load);
                break;
            }
            case 1:{ // The double bell on the left dips before the clapper thrust.
                float toll=Bump(.04f,.28f,.56f,t)-Bump(.32f,.58f,.91f,t);
                Bearing(V(-6*rise+4*settle,-6*load,3+9*toll+3*lag-5*settle),
                        V(4*drive,-7*toll,-4*lag+6*settle));
                Guide(1,V(.32f+.11f*load,.29f+.12f*toll+.03f*breath,.38f-.36f*load),
                      V(-.14f,-.55f+load*.36f,1),.72f,18*toll-11*settle);
                break;
            }
            case 2:{ // Broken gate on forearm 1. Brace it even on the opposite punch.
                Bearing(V(5-8*rise+4*load,-12+5*rock-8*load,3-4*settle),
                        V(4+3*drive,6,-3*load));
                Guide(1,V(.135f+.18f*load,.39f+.087f*load+.07f*rise,.386f-.15f*load+.053f*breath),
                      V(-.52f,.13f,1),.91f,0,1.08f);
                Guide(0,V(-.35f,.13f+.13f*load,.18f-.19f*load),V(0,-.8f,.42f),.52f*carry+.58f*load);
                break;
            }
            case 3:{ // Listen with one ear, spread the claws, rake inward on recovery.
                float listen=Sin(life*3.13f);
                Bearing(V(9-12*rise+4*load,6*lag-9*side*settle,-6+4*rock),
                        V(3-9*drive,15*listen*carry,12-9*drive));
                for(int i=0;i<2;i++){
                    int s=i*2-1;
                    Guide(i,V(s*(.29f+.25f*load-.16f*settle),.24f+.075f*s*rock+.17f*load,
                              .41f-.29f*load+.09f*settle),
                          V(s*(.21f-.69f*settle),-.32f+.32f*load,1),.71f,s*(17*load-29*settle));
                }
                break;
            }
            case 4:{ // Fan follows the same wave as the right-flank approach.
                float wave=Sin(3.4f*life),echo=Sin(3.4f*life-.72f);
                Bearing(V(-5-8*rise+3*wave,8*echo+13*side*load-9*side*settle,6*wave),
                        V(-5*load+6*drive,5*wave,-6*echo));
                for(int i=0;i<2;i++){
                    int s=i*2-1;
                    float open=Bump(.02f,.44f+s*.11f,.95f,t);
                    Guide(i,V(s*(.31f+.32f*open+.06f*rise),.35f+s*.104f*echo+.12f*open-.15f*settle,
                              .29f+.037f*s*wave-.22f*open),
                          V(s*.43f,.27f*open-.38f,1),.66f+.18f*open,s*(17*wave+14*open));
                }
                break;
            }
            case 5:{ // Loaded ice bracers: deep preload and a slow, low follow-through.
                float brace=Bump(.08f,.64f,.97f,t);
                Bearing(V(6-10*rise-11*brace+9*settle,9*side*brace,3*lag-6*side*settle),
                        V(5+5*brace-7*drive,0,-4*rock));
                for(int i=0;i<2;i++){
                    int s=i*2-1;
                    Guide(i,V(s*(.36f+.09f*brace),.035f+(i==lead?.55f:.22f)*brace+.07f*rise,
                              .24f-.18f*brace+.22f*settle),V(-s*.28f,-.95f+.81f*brace,.5f),
                          .58f+.23f*brace,-s*13*settle);
                }
                break;
            }
            case 6:{ // Tuck the horns and pull the two broken shackles apart.
                Bearing(V(11-14*rise+6*load-7*settle,3*rock,2*lag),
                        V(10+9*load-13*drive,3*lag,-4*rock));
                for(int i=0;i<2;i++){
                    int s=2*i-1;
                    Guide(i,V(s*(.14f+.39f*load+.14f*settle),.17f+.13f*rise+.06f*s*lag,
                              .4f-.37f*load),V(-s*.31f,-.64f,1),.74f,s*(12+26*load-17*settle));
                }
                break;
            }
            case 7:{ // Carry the lamp on forearm 0, hide it behind the counter.
                float search=Sin(life*1.87f);
                Bearing(V(-4-7*rise,8+7*load,2*rock-4*load),
                        V(4*carry,11*search*carry,-3*lag));
                Guide(0,V(-.29f+.085f*search-.117f*load,.36f+.034f*breath+.055f*rise,
                          .513f-.28f*load-.14f*drive+.027f*lag),
                      V(-.12f,-.07f,1),.96f,0,.27f);
                Guide(1,V(.28f+.14f*load,.21f+.24f*load,.21f-.22f*load),V(-.3f,-.46f,1),.61f);
                break;
            }
            case 8:{ // The beak scouts the zigzag a beat before the vial harness.
                float weave=Sin(life*4.44f);
                Bearing(V(3-10*rise+6*settle,8*weave*walk,6*Sin(life*4.44f-.57f)*walk-8*side*load),
                        V(6*breath+7*load-6*drive,12*Sin(life*4.44f+.44f)*walk,5*weave));
                Guide(0,V(-.14f-.15f*load,.32f-.08f*lag,.32f-.21f*load),V(.81f,-.1f,.45f),
                      .63f*carry+.42f*load);
                break;
            }
            case 9:{ // Surgical hook on wrist 1: cock close, then curl the hook back.
                float cock=Bump(.22f,.60f,.89f,t);
                Bearing(V(5-9*rise,-8+11*cock-12*settle,-5+4*rock),
                        V(3*drive,5*carry,7-10*cock));
                Guide(1,V(.23f+.12f*cock-.12f*settle,.38f+.066f*breath+.11f*cock-.14f*settle,
                          .31f-.20f*cock+.16f*settle),V(-.44f-.53f*settle,.16f+.37f*cock,1),
                      .84f,24+26*cock-56*settle,.87f);
                break;
            }
            case 10:{ // Keep the astrolabe nearly level while the collar turns.
                float orbit=life*1.63f;
                Bearing(V(-7-8*rise,10*Sin(orbit)+10*side*load,3*rock),
                        V(2*breath+5*drive,-5*Sin(orbit),-3*rock-4*Cos(orbit)));
                for(int i=0;i<2;i++){
                    int s=i*2-1;
                    Guide(i,V(s*(.235f+.19f*load+.045f*Cos(orbit)),.41f+.092f*s*Sin(orbit)-.21f*settle,
                              .356f+.063f*s*Cos(orbit)-.19f*load),
                          V(-s*.54f,.36f-.63f*settle,1),.79f,s*(29+15*Sin(orbit)));
                }
                break;
            }
            case 11:{ // The axe rises beside the crown, then settles across the body.
                float hoist=S(.01f,.48f,t)*(1-S(.64f,.96f,t));
                Bearing(V(2-9*rise-12*hoist+11*settle,11*hoist-14*settle,-3*rock-5*hoist),
                        V(4*hoist+7*drive-4*settle,0,3*lag));
                Guide(1,V(.39f+.09f*hoist-.24f*settle,.13f+.64f*hoist+.11f*rise,
                          .24f-.21f*hoist+.22f*settle),
                      V(-.14f,-.68f+1.41f*hoist,.79f),.79f+.13f*hoist,-19+38*hoist-31*settle);
                Guide(0,V(-.36f,.26f+.21f*hoist,.28f),V(.25f,.04f,1),.56f*hoist);
                break;
            }
        }
    }
}
