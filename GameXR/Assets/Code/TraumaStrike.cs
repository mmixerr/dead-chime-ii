using UnityEngine;
using static UnityEngine.Mathf;

public static partial class WoundLedger
{
    public static int ThroughCount, DentCount;
    public static int LastThroughLayers;
    public static float LastThroughDepth;

    static void ResetTrauma() {
        TraumaLining.Reset();
        TraumaChannels.Reset();
        TraumaMesh.Reset();
        ThroughCount=DentCount=LastThroughLayers=0;
        LastThroughDepth=0;
    }

    sealed partial class Body
    {
        // Scratch for one centre ray. Each slot is overwritten before use, even
        // when the active renderer order changes after a limb is detached.
        Hit[] crossings;

        float FindExit(Vector3 entry,Vector3 axis,float limit) {
            if(crossings==null)crossings=new Hit[parts.Length];
            // A nearest hit from the far side is the LAST surface along the
            // shot, even when both sides of several garments share one mesh.
            Vector3 end=entry+axis*limit,back=-axis;
            var inv=new Vector3(Reciprocal(back.x),Reciprocal(back.y),Reciprocal(back.z));
            float depth=0;
            for(int i=0;i<n;i++) {
                var part=active[i];
                crossings[i]=default;
                float stop=limit+.02f;
                if(!part.Intersect(end,back,inv,ref stop,out _,out int face))continue;
                float distance=limit-stop;
                crossings[i]=new Hit{part=part,triangle=face,point=entry+axis*distance};
                depth=Max(depth,distance);
            }
            return depth;
        }

        // A narrow strip or seam can overlap the bore without touching its
        // axis. Cover the finite cylinder with balls and query real triangles
        // only after culling by the expanded renderer bounds. The shader does
        // the exact radial clip, so a conservative edge is harmless.
        static Hit RimContact(PartMesh part,Vector3 entry,Vector3 axis,Vector3 inv,float radius,float depth) {
            var pad=Vector3.one*radius;
            var start=entry-axis*.02f;
            float span=depth+.02f;
            if(!Crosses(part.min-pad,part.max+pad,start,inv,span))return default;
            part.Pose();
            int steps=Max(1,CeilToInt(span/(2*radius)));
            float step=span/steps;
            for(int i=0;i<steps;i++) {
                var point=start+axis*((i+.5f)*step);
                float best=radius*radius+.25f*step*step;
                Hit hit=default;
                part.shape.Nearest(part,point,ref best,ref hit);
                if(hit.part!=null)return hit;
            }
            return default;
        }

        // Stamp and Bore take world coordinates, but operate on vertices before
        // shape keys. Undo the pose of the actual contact face, as PartMesh.Add
        // does for the original wound texture. Rigid batches need no conversion.
        static Matrix4x4 ToRestWorld(Hit hit) {
            var part=hit.part;
            if(part.shape.vertices==part.shape.rest)return Matrix4x4.identity;
            return part.toWorld*part.shape.FaceFrame(hit.triangle).inverse*part.toLocal;
        }

        void OpenChannel(Hit first,Vector3 axis,Vector3 tangent,float radius,float depth) {
            // Give sloped exit triangles a little clearance. The lining itself
            // ends exactly on the measured back surface.
            var inv=new Vector3(Reciprocal(axis.x),Reciprocal(axis.y),Reciprocal(axis.z));
            int layers=0;
            for(int i=0;i<n;i++) {
                var part=active[i];
                bool main=part==first.part;
                var crossing=crossings[i];
                var anchor=main ? first : crossing;
                if(anchor.part==null)
                    anchor=RimContact(part,first.point,axis,inv,radius,depth+radius);
                if(anchor.part==null || !part.filter)continue;

                var start=first.point;
                var dir=axis;
                var along=tangent;
                float length=depth;
                if(part.shape.vertices!=part.shape.rest) {
                    // A folded coat can move its front and back independently,
                    // even if another renderer supplies the final exit.
                    if(!main && crossing.part!=null) {
                        float stop=depth+.021f;
                        if(part.Intersect(first.point-axis*.02f,axis,inv,ref stop,out _,out int face))
                            anchor=new Hit{part=part,triangle=face,point=first.point+axis*(stop-.02f)};
                    }
                    var frame=ToRestWorld(anchor);
                    var at=frame.MultiplyPoint3x4(anchor.point);
                    along=frame.MultiplyVector(tangent);
                    dir=Unit(frame.MultiplyVector(axis),axis);
                    float span=crossing.part==null ? 0 : Vector3.Dot(crossing.point-anchor.point,axis);
                    if(span>.004f) {
                        var chord=ToRestWorld(crossing).MultiplyPoint3x4(crossing.point)-at;
                        float size=chord.magnitude;
                        if(size>.004f) {
                            length+=size-span;
                            dir=chord/size;
                        }
                    }
                    start=at-dir*Vector3.Dot(anchor.point-first.point,axis);
                }
                part.hasTrauma=true;
                if(main)TraumaMesh.Stamp(part.filter,start,dir,along,radius,radius,length+radius,true);
                TraumaChannels.Bore(part.filter,start,dir,radius,length+radius);
                layers++;
            }
            TraumaLining.Build(first.part.filter,first.point,axis,radius,depth);
            ThroughCount++;
            LastThroughDepth=depth;
            LastThroughLayers=layers;
        }

        void StrikeTrauma(Hit first,Vector3 center,float zoneRadius,Vector3 outward,Vector3 travel,
                          float power,Damage cause,Vector3 line,float len,float width) {
            var part=first.part;
            if(!part.filter)return;
            bool shot=cause==Damage.Pellets;
            bool tear=cause==Damage.Tear;
            if(shot || tear || (cause==Damage.Thrown && power>=1f)) {
                // Recall supplies the direction towards the hand. Trace the
                // rip from the lodged point back into the victim.
                Vector3 axis=tear ? Unit(-travel,-outward) : -outward;
                if(Vector3.Dot(axis,first.normal)>0)axis=-outward;
                float r=(large?.084f:.044f)*(.78f+.22f*power)*(shot?1:tear?.91f:.72f);
                float toCenter=Vector3.Dot(center-first.point,axis);
                float limit=Clamp(Max(2.35f*zoneRadius,toCenter+1.4f*zoneRadius),
                                  large?.62f:.32f,large?2.65f:.74f);
                float depth=FindExit(first.point,axis,limit);
                // Reject the entry itself on a double-sided sheet or graze.
                if(depth>.004f) {
                    OpenChannel(first,axis,line,r,depth);
                    return;
                }
            }

            // Match the projected stroke, including its original cosmetic
            // jitter. A fist or a pellet grazing a single sheet leaves a pit.
            bool pit=len<=0;
            float breadth=pit ? (large?.063f:.038f) : len*.134f*width;
            float sink=pit ? breadth*.39f : len*(.072f+.026f*power);
            var inward=-Unit(Vector3.Lerp(outward,first.normal,.58f),outward);
            var frame=ToRestWorld(first);
            var along=Vector3.ProjectOnPlane(line,inward);
            if(along.sqrMagnitude<.008f)
                along=Vector3.Cross(Abs(inward.y)<.96f?Vector3.up:Vector3.forward,inward);
            part.hasTrauma=true;
            int before=TraumaMesh.Moved;
            TraumaMesh.Stamp(part.filter,frame.MultiplyPoint3x4(first.point),
                             Unit(frame.MultiplyVector(inward),inward),frame.MultiplyVector(along),
                             breadth,pit?breadth*1.25f:len,sink,false);
            if(TraumaMesh.Moved!=before)DentCount++;
        }
    }
}
