using UnityEngine;
using static UnityEngine.Mathf;
using static R;
public sealed partial class Chime
{
    LineRenderer vrGuide,vrBore;
    readonly Vector3[] vrCurve=new Vector3[26];
    void VrSetupAim(){
        var paint=P.Make("VrGuide");
        LineRenderer Beam(string name){
            var obj=new GameObject(name){layer=P.HiddenMirror};
            var lr=obj.AddComponent<LineRenderer>();
            lr.useWorldSpace=true;lr.sharedMaterial=paint;
            lr.textureMode=LineTextureMode.Stretch;
            lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows=false;lr.numCapVertices=4;lr.positionCount=2;lr.enabled=false;
            return lr;
        }
        vrGuide=Beam("Бросок");vrGuide.startWidth=.0048f;vrGuide.endWidth=.011f;
        vrGuide.startColor=new Color(.91f,.64f,.21f,.54f);vrGuide.endColor=new Color(1,.68f,.18f,.89f);
        vrBore=Beam("Мушка");vrBore.startColor=new Color(1,.14f,.044f,.82f);vrBore.endColor=new Color(1,.46f,.13f,.64f);
    }
    void VrDropAim(){
        if(vrGuide)Destroy(vrGuide.gameObject);
        if(vrBore)Destroy(vrBore.gameObject);
    }
    void VrUpdateAim(){
        if(!vrGuide||!vrBore)return;
        bool play=mode==Mode.Play&&hp>0&&!finishing&&!vrHeadBlocked;
        vrGuide.enabled=play&&hand&&vrThrowHeld&&vr.hasRight;
        if(vrGuide.enabled){
            var offset=VrThrowOffset(vrRight);
            float speed=raging?27.2f:23.6f;
            float t=Max(0,(offset.magnitude-Arsenal.Tip)/speed);
            Vector3 axis=(offset+Y(gravityBlade*t*(.5f*t+Nose/speed))).normalized;
            int samples=0;Vector3 last=vrRight;
            for(int i=0;i<vrCurve.Length;i++){
                float s=.17f+i*.91f;
                float age=Max(0,(s-Arsenal.Tip)/speed);
                Vector3 p=vrRight+axis*s-Y(gravityBlade*age*(.5f*age+Nose/speed));
                float limit=Vector3.Distance(last,p);var d=(p-last).normalized;
                bool wall=Physics.Linecast(last,p,out var cover,StageMask,QueryTriggerInteraction.Ignore);
                if(wall)limit=cover.distance;
                bool hit=FirstZone(last,d,0,ref limit,out _)!=null;
                if(hit||wall)p=last+d*limit;
                vrCurve[samples++]=p;last=p;
                if(hit||wall)break;
            }
            vrGuide.positionCount=samples;
            for(int i=0;i<samples;i++)vrGuide.SetPosition(i,vrCurve[i]);
        }
        var dir=vrLeftAim*F;
        vrBore.enabled=play&&vr.hasLeft&&!vrSupport&&act!=Act.Reload&&shots>0&&
            Vector3.Dot(vrHeadRot*F,dir)>.87f&&vrLeft.y>vrHead.y-.315f;
        if(vrBore.enabled){
            // VrShot only resolves geometry. It checks the tracked arm and
            // barrel first, and retracts the origin for point-blank shots.
            bool blocked=VrShot(out var origin,out dir,out _,out var cover);
            float reach;
            Vector3 pos;
            if(blocked){
                // The blocked segment need not lie along the bore. Use its
                // actual surface point instead of projecting from the muzzle.
                reach=Vector3.Distance(vrHead,cover.point);
                pos=cover.point+cover.normal*.004f;
            }else{
                // Same range, radius and order of contacts as the centre pellet.
                reach=33f;
                bool wall=Physics.Raycast(origin,dir,out var obstacle,reach,StageMask,QueryTriggerInteraction.Ignore);
                if(wall)reach=obstacle.distance;
                bool hit=FirstZone(origin,dir,.035f,ref reach,out _)!=null;
                if(!hit&&!wall){vrBore.enabled=false;return;}
                pos=hit?origin+dir*Max(0,reach-.032f):obstacle.point+obstacle.normal*.004f;
            }
            float r=Clamp(reach*.0026f,.005f,.036f);
            vrBore.startWidth=vrBore.endWidth=r;
            vrBore.SetPosition(0,pos);vrBore.SetPosition(1,pos+vrHeadRot*Y(r*.35f));
        }
    }
}
