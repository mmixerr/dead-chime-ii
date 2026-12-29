using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

// The lumbar mesh spans both sides of the actual cut. Use two complementary
// object-space clipping planes on *the same* sculpt and wound texture. The
// lower short section stays attached to the pelvic girdle, the upper section
// and the whole arm/neck hierarchy travel together. No replacement body.
public sealed partial class Walker
{
    public bool Bisected { get; private set; }
    public Transform TopCut { get; private set; }
    public Transform BottomCut { get; private set; }
    internal float torsoLand;
    internal bool topLanded,lowerLanded;
    internal Vector3 cutForce,cutPlaneUp;
    internal float splitStrength;
    Transform lowerRim;
    struct Band {
        public MeshRenderer main, twin;
        public float flow;
    }
    readonly List<Band> bands=new List<Band>(2);
    static readonly int halfSpace=Shader.PropertyToID("_HalfSpace");
    static readonly int flowTag=Shader.PropertyToID("_FlowSlot");
    static MaterialPropertyBlock pieceProperties;
    Vector3 splitOrigin,splitDir,splitRest,axisRest,cutLocal;
    Quaternion startChest,restChest;
    float cutRoll,loft,splitSign;

    void CreateSeam(){
        if(lowerRim)return;
        if(pieceProperties==null)pieceProperties=new MaterialPropertyBlock();
        lowerRim=Node("Пояс • нижний фрагмент",hip,O,I,P.Actor);
        TopCut=CutFace.Make(chest,style,true);
        BottomCut=CutFace.Make(lowerRim,style,false);
        for(int i=0;i<rig.meshes.Length;i++){
            var source=rig.meshes[i];
            if(source.transform.parent!=chest)continue;
            var target=Node("Пояс • "+source.name,lowerRim,O,I,P.Actor);
            var main=rig.renderers[i];
            var twin=Show(target,source.sharedMesh,main.sharedMaterials);
            ActorFlow.Register(twin,target);
            twin.GetPropertyBlock(pieceProperties);
            bands.Add(new Band{main=main,twin=twin,flow=pieceProperties.GetFloat(flowTag)});
        }
        lowerRim.gameObject.SetActive(false);TopCut.gameObject.SetActive(false);
    }
    void ResetSeam(){
        if(!Bisected)return;
        foreach(var b in bands){
            b.main.GetPropertyBlock(pieceProperties);
            pieceProperties.SetVector(halfSpace,Vector4.zero);
            b.main.SetPropertyBlock(pieceProperties);
            b.twin.SetPropertyBlock(null);
        }
        TopCut.gameObject.SetActive(false);lowerRim.gameObject.SetActive(false);
        Bisected=topLanded=lowerLanded=false;
    }

    internal void SeverTrunk(Vector3 hit,Vector3 direction,Vector3 attacker,Damage cause){
        if(Bisected||live)return;
        CreateSeam();
        if(bands.Count==0)return;
        topLanded=lowerLanded=false;
        Bisected=true;
        bool driven=cause==Damage.Heavy;
        bool back=cause==Damage.Return||cause==Damage.Tear;
        splitStrength=driven?1.22f:back?1.08f:.94f;
        var local=chest.InverseTransformDirection(direction.normalized);
        float sideSign=Abs(local.x)>.09f?Sign(local.x):handed;
        splitSign=sideSign;
        float slope=Clamp(local.y*sideSign,-.48f,.48f);
        float height=Clamp(chest.InverseTransformPoint(hit).y,.105f,.205f);
        // Keep the oblique cut above the belt even on a steep descending blow.
        float level=Lerp(.148f,height,.63f);
        Vector3 normal=V(-slope,1,local.z*.142f+.053f*sideSign).normalized;
        cutPlaneUp=chest.TransformDirection(normal);
        cutForce=direction.normalized;
        cutLocal=V(0,level,.004f);
        Vector4 plane=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,cutLocal));
        var size=V(Variant(.167f,.151f,.207f)*Sqrt(1+slope*slope),.146f,Variant(.131f,.126f,.166f));
        Put(TopCut,cutLocal,Quaternion.FromToRotation(U,normal)*Q(180));
        Put(BottomCut,cutLocal,Quaternion.FromToRotation(U,normal));
        BottomCut.localScale=TopCut.localScale=size;
        lowerRim.SetPositionAndRotation(chest.position,chest.rotation);
        // Limit twisting of a detached girdle relative to its belt; the actual
        // contact frame retains the exact cut before the two start to separate.
        foreach(var b in bands){
            b.main.GetPropertyBlock(pieceProperties);
            pieceProperties.SetVector(halfSpace,plane);
            b.main.SetPropertyBlock(pieceProperties);
            pieceProperties.SetVector(halfSpace,-plane);
            pieceProperties.SetFloat(flowTag,b.flow);
            b.twin.SetPropertyBlock(pieceProperties);
            b.twin.gameObject.layer=b.main.gameObject.layer;
        }
        splitOrigin=TopCut.position;startChest=chest.rotation;
        var outward=XZ(splitOrigin-attacker).normalized;
        if(outward.sqrMagnitude<.1f)outward=-root.forward;
        Vector3 across=XZ(direction);
        if(across.sqrMagnitude<.04f)across=sideSign*root.right;
        across.Normalize();
        splitDir=(across*(driven?.96f:.83f)+outward*(back?.28f:.56f)).normalized;
        if(Vector3.Dot(splitDir,outward)<-.28f)
            splitDir=(splitDir+outward*.85f).normalized;
        // The pelvis absorbs the blow through the planted feet. Momentum in
        // the severed torso continues along the direction of the blade.
        knock=knock*.20f-outward*.22f;
        if(ground!=null)splitDir=WalkerFloor.Landing(XZ(splitOrigin),splitDir,sideSign);
        if(splitDir.sqrMagnitude<.1f)splitDir=outward;
        splitDir=XZ(splitDir).normalized;
        var landing=Nave.ClampArena(XZ(splitOrigin)+splitDir*(driven?1.89f:back?1.62f:1.41f),.61f);
        if((landing-XZ(splitOrigin)).sqrMagnitude<.58f){
            var other=Nave.ClampArena(XZ(splitOrigin)+Quaternion.AngleAxis(sideSign*89,U)*splitDir*1.41f,.59f);
            if((other-XZ(splitOrigin)).sqrMagnitude>(landing-XZ(splitOrigin)).sqrMagnitude)landing=other;
        }
        splitRest=landing;
        axisRest=XZ(landing-splitOrigin).normalized;
        if(axisRest.sqrMagnitude<.1f)axisRest=splitDir;
        axisRest=Quaternion.AngleAxis((back?-27:21)*sideSign,U)*axisRest;
        var face=Vector3.Dot(chest.forward,axisRest)>.12f?-U:U;
        cutRoll=(style==1?10:style==0?7:4)*sideSign;
        restChest=Quaternion.LookRotation(Quaternion.AngleAxis(cutRoll,axisRest)*face,axisRest);
        float groundH=ground==null?0:Max(ground.Height(landing),ground.Height(landing+axisRest*.44f));
        splitRest.y=Variant(.175f,.168f,.216f)*scale+Min(.217f,groundH);
        loft=(driven?.26f:back?.214f:.152f)+Clamp(direction.y*.22f,-.084f,.09f);
        float v0=1.3f+loft*3.1f;
        torsoLand=Clamp((v0+Sqrt(v0*v0+2*13.8f*Max(0,splitOrigin.y-splitRest.y)))/13.8f,.39f,.71f);
        TopCut.gameObject.SetActive(true);lowerRim.gameObject.SetActive(true);
    }

    void SplitPose(float dt){
        if(!Bisected)return;
        float age=Max(0,fall-.019f),x=Clamp01(age/torsoLand);
        float after=Max(0,age-torsoLand),bounce=Bump(0,.078f,.215f,after);
        float slide=S(0,.31f,after);
        float sway=Sin(after*21)*Exp(-after*9);
        float t=1-(1-x)*(1-.11f*x);
        var target=VL(splitOrigin,splitRest,t*.91f+.09f*slide);
        // Grace period while the edge is inside the body, then a parabola.
        float lift=1.3f+loft*3.1f;
        target.y=splitOrigin.y+(splitRest.y-splitOrigin.y)*x*x+lift*torsoLand*x*(1-x)
            +bounce*(wet?.039f:.078f)+sway*.012f;
        var capped=Nave.ClampArena(XZ(target),.41f);
        target.x=capped.x;target.z=capped.z;
        var q=Quaternion.Slerp(startChest,restChest,x*(.66f+.34f*x));
        q=Quaternion.AngleAxis(splitSign*(19*Sin(PI*x)+5*sway),axisRest)*q;
        q=Quaternion.AngleAxis(-6*bounce,Vector3.Cross(axisRest,U))*q;
        chest.rotation=q;
        chest.position=target-chest.TransformVector(cutLocal);
        float land=S(.51f,.98f,x);
        float seat=0;
        // Keep the jaw and both pauldron edges above the same floor as the hips.
        if(land>.001f){
            float support=Max(0,splitRest.y-Variant(.175f,.168f,.216f)*scale);
            seat=Max(seat,.127f*scale+support-skull.position.y);
            for(int j=0;j<2;j++)
                seat=Max(seat,(style==2?.155f:.126f)*scale+support-arms[j].upper.position.y);
            chest.position+=Y(seat*land);
        }
        var lateral=Vector3.Cross(U,axisRest);
        float reach=S(.08f,.81f,x);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var shoulder=arms[i].upper.position;
            float lag=Sin(x*PI)*(side==splitSign?.28f:.187f);
            var across=Vector3.Dot(shoulder-chest.position,lateral)>0?lateral:-lateral;
            var goal=shoulder+across*(.32f+lag*.47f)-axisRest*(.192f+side*.14f+.18f*lag);
            goal.y=Lerp(shoulder.y-.3f+lag, .079f+Max(0,splitRest.y-.19f)+bounce*.077f,land);
            var pole=model.InverseTransformDirection(across*.73f-axisRest*.3f-Y(.55f));
            var fingers=model.InverseTransformDirection(across*.41f-axisRest*.74f-Y(.16f));
            ArmPose(i,model.InverseTransformPoint(goal),pole,fingers,reach);
            arms[i].bend=arms[i].lower.position;arms[i].end=arms[i].tip.position;
        }
    }
}

