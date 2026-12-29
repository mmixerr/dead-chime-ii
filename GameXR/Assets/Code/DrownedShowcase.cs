using UnityEngine;
using static R;

public sealed partial class Chime
{
    // One fresh BeginPlay per take. Keep the naturally selected opening bearing
    // and the live hero, camera, equipment, AI and spawn animation.
    float drownedOpeningPitch;

    [UnityEngine.Scripting.Preserve]
    public void DrownedShowcase(int id){
        if(id<1||id>3)return;
        int count=id==2?3:4;
        if(walkers.Count<count)return;
        for(int i=0;i<count;i++)if(walkers[i].visible||walkers[i].live)return;
        drownedOpeningPitch=tiltCam;
        var origin=Me;
        var view=Q(0,azimuth);
        void Place(int slot,float side,float depth){
            Raise(walkers[slot],Nave.ClampArena(origin+view*V(side,0,depth),.321f));
        }

        if(id==1){
            // Offset the second rank so it enters during the reversed stroke.
            Place(0, 1.44f,2.95f);
            Place(1,-.73f,5.25f);
            Place(2, 1.88f,5.89f);
            Place(3,  .73f,7.46f);
        }else if(id==2){
            // Near centre, right, then the faster cantor on the left.
            Place(0, 1.12f,3.68f);
            Place(1,-.68f,6.70f);
            Place(2, 2.86f,4.47f);
        }else{
            // The guard is beyond the open lane on the right. A left dash
            // puts the other three between the thrown blade and the hand.
            Place(0,-1.19f,4.90f);
            Place(1,-1.44f,3.64f);
            Place(2, 1.01f,8.24f);
            Place(3, -.67f,6.12f);
        }
    }

    [UnityEngine.Scripting.Preserve]
    public Command DrownedInput(int id,int frame){
        if(id<1||id>3||frame<0||frame>210)return default;
        Command k=default;
        // Integrate an eased mouse stroke in input units, one tick at a time.
        // Each interval uses a single lens gain throughout (see Look).
        float Stroke(int first,int ticks){
            float f=frame-first;
            return Ease((f+1)/ticks)-Ease(f/ticks);
        }
        void Press(int start,int length){
            if(frame==start)k.attack=true;
            if(frame>=start&&frame<start+length)k.hold=true;
        }
        float yaw=0;
        float pitch=(id==1?4.7f:id==2?4.4f:2.35f)-drownedOpeningPitch;
        if(id==1){
            Press(21,3);
            Press(59,3);
            Press(98,3);
            yaw=-16*Stroke(53,16)+12*Stroke(87,17);
        }else if(id==2){
            k.aim=frame<150;
            k.shot=frame==44||frame==85||frame==131;
            yaw=17.6f*Stroke(61,20)-35.1f*Stroke(102,25);
            k.reload=frame==163;
        }else{
            k.aim=frame<57;
            Press(29,3);
            if(frame==55){k.move=Vector2.left;k.dodge=true;}
            k.call=frame==76;
            k.pull=frame>=76&&frame<79;
            yaw=12*Stroke(86,18);
            Press(115,3);
        }
        float gain=Mathf.Max(.01f,sensitivity)*(k.aim?.72f:1);
        k.mouse=new Vector2(yaw/(2.15f*gain),-pitch*Stroke(2,18)/(1.89f*gain));
        return k;
    }
}
