using UnityEngine;
using static UnityEngine.Mathf;

// Rank a small fan of directions around the actual struck triangle. A raised
// forearm, another rib or hanging cloth can move in front of an older strike.
public static partial class WoundLedger
{
    internal static Vector3 SightLine(AtelierRig rig, Vector3 hit, Vector3 outward,Vector3 originalView,
                                     float distance,out bool blocked){
        blocked=false;
        if(!actors.TryGetValue(rig,out var body))return outward;
        return body.SightLine(hit,outward,originalView,distance,out blocked);
    }
    sealed partial class Body
    {
        bool Covered(Vector3 start,Vector3 look,float stop){
            var inv=new Vector3(Reciprocal(look.x),Reciprocal(look.y),Reciprocal(look.z));
            for(int j=0;j<n;j++)
                if(active[j].Intersect(start,look,inv,ref stop,out _,out _))return true;
            return false;
        }
        public Vector3 SightLine(Vector3 hit, Vector3 normal, Vector3 gameView,float radius,out bool blocked){
            n=0;
            foreach(var part in parts)if(part.Snapshot(false))active[n++]=part;
            Vector3 best=normal;
            float bestScore=-1000;
            var up=Vector3.up;
            var view=Quaternion.LookRotation(normal,Abs(normal.y)>.94f?Vector3.right:up);
            blocked=true;
            const int mask=(1<<P.World)|(1<<P.Floor)|(1<<P.Column);
            for(int i=0;i<77;i++){
                float cosine=1-.884f*i/76;
                float sine=Sqrt(Max(0,1-cosine*cosine));
                float spin=i*2.39996323f;
                Vector3 dir=view*new Vector3(sine*Cos(spin),sine*Sin(spin),cosine);
                var eye=hit+dir*radius;
                if(eye.y<.103f||Abs(dir.y)>.943f)continue;
                float score=cosine*.68f+Vector3.Dot(dir,gameView)*.21f-.204f*Abs(dir.y)+.118f*dir.y;
                if(score<bestScore)continue;
                if(Physics.Raycast(hit,dir,radius+.06f,mask,QueryTriggerInteraction.Ignore))score-=.74f;
                bool obstacle=Covered(eye,-dir,radius-.026f);
                if(obstacle)score-=2.2f;
                if(score<bestScore)continue;
                // Two rings at the inspection plane catch cloth, jewellery and
                // raised limbs, even with a clear ray through a narrow gap.
                var right=Vector3.Cross(up,dir).normalized;
                var top=Vector3.Cross(dir,right);
                int inner=0,outer=0;
                for(int j=0;j<16;j++){
                    float a=j*.785398163f+(j>=8?.39269908f:0);
                    var sample=hit+(right*Cos(a)+top*Sin(a))*(j<8?.072f:.154f);
                    if(!Covered(eye,(sample-eye).normalized,radius-(j<8?.046f:.096f)))continue;
                    if(j<8){inner++;score-=.118f;}else{outer++;score-=.063f;}
                    if(score<bestScore)break;
                }
                if(score>bestScore){bestScore=score;best=dir;blocked=obstacle||inner>=3||outer>=5||inner+outer>=6;}
            }
            return best;
        }
    }
}

