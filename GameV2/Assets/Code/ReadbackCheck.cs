using UnityEngine;
using System;
using System.Collections.Generic;

// Replay a crowded fight and make sure inspection cannot alter gameplay or
// strand a renderer, camera flag or paused simulation at any point in a combo.
public sealed partial class Chime
{
    public void VerifyExamine(){
        if(!test||mode!=Mode.Play)throw new InvalidOperationException();
        int screens=0,turned=0,checks=0,oblique=0,states=0,bookmarks=0;
        var visited=new HashSet<Renderer>();
        var offs=new HashSet<Renderer>();
        void Require(bool good,string reason){
            checks++;
            if(!good)throw new Exception("inspection "+reason+" sim="+sim+" selected="+readIndex);
        }
        void Add(Renderer r){
            if(!r)return;
            visited.Add(r);
            if(r.forceRenderingOff)offs.Add(r);
        }
        void Capture(bool tour){
            visited.Clear();offs.Clear();
            foreach(var r in knight.root.GetComponentsInChildren<Renderer>(true))Add(r);
            foreach(var r in beast.rig.renderers)Add(r);
            foreach(var w in walkers)foreach(var r in w.rig.renderers)Add(r);
            var position=eye.transform.position;var q=eye.transform.rotation;
            float fov=eye.fieldOfView,cp=eye.nearClipPlane;
            int mask=eye.cullingMask,cur=sim;
            var oldMode=mode;var player=Me;
            float enemy=bhp,ours=hp,y=azimuth;
            PruneScars();
            int len=strikes.Count;
            if(len==0)return;
            Require(StartInspection(0),"start");
            Require(mode==Mode.Photo&&Fresco.still,"pause");
            Require(readIndex==len-1,"index");
            screens++;
            for(int j=0;j<(tour?len:1);j++){
                if(j>0){readIndex=(readIndex+len-1)%len;FrameSubject();}
                if(cutAway)oblique++;
                bookmarks++;
                var p=eye.transform.position;
                var vp=eye.WorldToViewportPoint(readFocus);
                Require(p.y>.08f&&vp.z>eye.nearClipPlane-.0001f,"frustum");
                Require(Mathf.Abs(vp.x-.5f)+Mathf.Abs(vp.y-.5f)<.016f,"projection");
                Require(strikes[readIndex].Active&&readSubject.Length>2,"anchor");
                Require(WoundLedger.Locate(strikes[readIndex].rig,strikes[readIndex].contactIndex,
                    out var spot,out var face)&&(readFocus-spot).magnitude<.16f,"material point");
                lensYaw+=7.5f;lensDistance*=.82f;FocusScar();
                Require(eye.transform.position!=p,"orbit");
            }
            EndInspection();
            Require(!Fresco.still&&!inspecting&&mode==oldMode&&hidden.Count==0,"dismiss");
            Require(sim==cur&&player==Me&&bhp==enemy&&hp==ours&&azimuth==y,"simulation");
            Require(eye.cullingMask==mask&&Mathf.Abs(cp-eye.nearClipPlane)<.00001f,"mask");
            Require(Vector3.Distance(eye.transform.position,position)<.00001f&&
                Quaternion.Angle(q,eye.transform.rotation)<.09f&&Mathf.Abs(fov-eye.fieldOfView)<.001f,"restore");
            foreach(var r in visited)Require(r.forceRenderingOff==offs.Contains(r),"renderer "+r.name);
            states++;
            if(oldMode==Mode.Play){
                var k=new Command{mouse=new Vector2(1.63f,.21f)};
                locked=false;Look(k,1f/60f);
                Require(Mathf.Abs(Mathf.DeltaAngle(y,azimuth))>.1f,"mouse");
                turned++;
            }
        }
        Require(!StartInspection(),"empty history");
        trial="squad";Preset(trial);
        float start=Time.realtimeSinceStartup;
        for(int i=0;i<910;i++){
            DoTick(Simulate(trial),1/60f);
            if(i%103==82)Capture(i==803||i==391);
        }
        Capture(true);
        mode=Mode.Won;Capture(false);
        mode=Mode.Lost;Capture(false);
        Require(screens>=6&&turned>=4&&states==screens,"coverage");
        Debug.Log(FormattableString.Invariant($"AUDIT EXAMINE ok=True level={Chapter.Level} screens={screens} bookmarks={bookmarks} tests={checks} turns={turned} cutaway={oblique} elapsed={Time.realtimeSinceStartup-start:F3}"));
    }
}
