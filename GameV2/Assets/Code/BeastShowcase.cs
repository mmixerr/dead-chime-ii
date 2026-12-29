using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Called after the Title pose. The two takes are stateless: the capture
    // driver can sample either endpoint or seek without replaying camera motion.
    public void FrameBeast(int id,float t){
        if(mode!=Mode.Title||beast==null||!eye||(id!=1&&id!=2))return;
        t=Clamp01(t);
        float pan=.32f*t+.68f*Ease(t);
        float lift=S(-.075f,1.04f,t);
        var rig=beast.rig.nodes;
        var root=beast.root;
        Vector3 aim;
        float range,yaw,elevation;
        if(id==1){
            float arc=Sin(PI*pan);
            switch(Chapter.Level){
                case 1:{
                    // The bronze lip, the teeth above it, then the eyes.
                    var bronze=beast.bell.TransformPoint(V(.025f,-.351f,.318f));
                    var jaw=rig[25].TransformPoint(V(-.105f,-.138f,.298f));
                    var eyes=beast.face.TransformPoint(V(.014f,-.145f,.522f));
                    aim=Bez(bronze,jaw,eyes,lift);
                    range=Lerp(1.43f,1.68f,pan)+.81f*arc;
                    yaw=Lerp(-31,18,pan);
                    elevation=Lerp(-11,3,lift);
                    break;
                }
                case 2:{
                    // Glide past the facets of the breast star. Finish inside
                    // the outer halo, with the skull and crown on the same axis.
                    var crystal=beast.Heart+Y(.056f);
                    var chin=rig[21].TransformPoint(V(-.065f,-.067f,.169f));
                    var brow=beast.face.TransformPoint(V(.009f,.148f,.167f));
                    aim=Bez(crystal,chin,brow,lift);
                    range=Lerp(.99f,1.20f,pan)+.726f*arc;
                    yaw=Lerp(29,-17,pan);
                    elevation=Lerp(-7,1,lift);
                    break;
                }
                default:{
                    // Both mandibles have mirrored parents. Compute their
                    // midpoint in world space before rising to the mask.
                    var a=rig[5].TransformPoint(V(-.074f,-.292f,.575f));
                    var b=rig[28].TransformPoint(V(-.074f,-.292f,.575f));
                    var trap=VL(a,b,.352f)+Y(.117f);
                    var eyes=beast.face.TransformPoint(V(0,.199f,.877f));
                    aim=VL(trap,eyes,lift);
                    range=Lerp(1.69f,1.91f,pan)+.585f*arc;
                    yaw=Lerp(-26,17,pan);
                    elevation=Lerp(-9,6,lift);
                    break;
                }
            }
        }else{
            float pull=.21f*t+.79f*Ease(t);
            switch(Chapter.Level){
                case 1:{
                    // Track from the deltoid across the thorax. A shallow
                    // rising angle keeps the full wing span against the vault.
                    var muscle=VL(rig[13].position,rig[14].position,.34f);
                    var ribs=beast.body.TransformPoint(V(.442f,1.196f,.491f));
                    aim=Bez(muscle,ribs,root.TransformPoint(V(-.12f,2.46f,.06f)),lift);
                    range=Lerp(2.61f,7.83f,pull);
                    yaw=Lerp(57,-7,pan);
                    elevation=Lerp(8,-7,lift);
                    break;
                }
                case 2:{
                    // Pass above the floating orb to keep the engraved
                    // pauldron visible, then open out to both hands and hem.
                    var pauldron=rig[126].position;
                    var breast=VL(beast.Heart,rig[49].position,.26f);
                    var full=VL(rig[1].position,root.TransformPoint(Y(2.12f)),.62f);
                    aim=Bez(pauldron,breast,full,lift);
                    range=Lerp(1.56f,5.48f,pull);
                    yaw=Lerp(62,-15,pan);
                    elevation=Lerp(29,-5,lift);
                    break;
                }
                default:{
                    // Skim the dorsal seam, clearing the outer leg before
                    // descending toward the scythes in three-quarter view.
                    var shell=VL(rig[84].position,rig[98].position,.59f);
                    var ridge=VL(shell,rig[82].TransformPoint(V(.17f,.78f,-1.62f)),.655f);
                    aim=Bez(ridge,beast.Core+Y(.637f),root.TransformPoint(V(0,1.12f,.27f)),lift);
                    range=Lerp(2.86f,6.32f,pull);
                    yaw=Lerp(122,26,pan);
                    elevation=Lerp(48,9,lift);
                    break;
                }
            }
        }
        // Probe and interactive title cameras have different vertical FOVs.
        // Adjust the dolly radius only. Leave lens, focus, lighting and rig intact.
        float fit=Tan(27*Deg2Rad)/Tan(eye.fieldOfView*.5f*Deg2Rad);
        fit*=Max(1,(id==1?1.26f:1.72f)/Max(.1f,eye.aspect));
        var radial=root.rotation*(Q(-elevation,yaw)*F);
        var position=aim+radial*(range*fit);
        eye.transform.SetPositionAndRotation(position,Quaternion.LookRotation(-radial,U));
    }
}
