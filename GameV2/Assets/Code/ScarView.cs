using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Gild;
using static R;

public sealed partial class Chime
{
    // A material-space gallery of the real encounter. No photographs and
    // no duplicate actors. Each bookmark belongs to a specific life of a rig.
    struct Bookmark
    {
        public AtelierRig rig;
        public Transform part;
        public Vector3 point,normal;
        public int generation,sign,contactIndex;
        public Damage cause;
        public Part zone;
        public bool Active=>part&&part.gameObject.activeInHierarchy&&
            WoundLedger.Generation(rig)==generation;
    }
    readonly List<Bookmark> strikes=new List<Bookmark>(108);
    readonly List<Renderer> hidden=new List<Renderer>(256);
    int readIndex,previousMask;
    Vector3 readFocus;
    bool inspecting,notes=true,cutAway;
    Mode beforeInspection;
    float lensYaw,lensTilt,orbitDist,lensDistance;
    string readTitle,readSubject,readCounter;
    float priorNear,previewSpin;
    void RememberScar(Zone hit,Damage cause){
        var rig=hit.mob==null?beast.rig:hit.mob.rig;
        if(!WoundLedger.Latest(rig,out Transform bone,out Vector3 contact,out Vector3 outward,out int generation)||!bone)return;
        if(outward.sqrMagnitude<.1f)outward=(Me+U-contact).normalized;
        var item=new Bookmark{rig=rig,part=bone,point=bone.InverseTransformPoint(contact),
            normal=bone.InverseTransformDirection(outward).normalized,generation=generation,
            cause=cause,zone=hit.part,sign=hit.sign,contactIndex=WoundLedger.Contacts(rig)-1};
        strikes.Add(item);
        if(strikes.Count>120&&strikes.Count%36==0)PruneScars();
    }
    void PruneScars(){
        int n=0;
        for(int i=0;i<strikes.Count;i++)if(strikes[i].Active)strikes[n++]=strikes[i];
        if(n<strikes.Count)strikes.RemoveRange(n,strikes.Count-n);
    }
    void RevealBodies(){
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        hidden.Clear();
    }
    void FrameSubject(){
        var item=strikes[readIndex];
        RevealBodies();
        void Conceal(AtelierRig body){
            if(body==item.rig||!body.root.gameObject.activeInHierarchy)return;
            foreach(var r in body.renderers)if(r&&!r.forceRenderingOff){hidden.Add(r);r.forceRenderingOff=true;}
        }
        Conceal(beast.rig);
        foreach(var w in walkers)Conceal(w.rig);
        foreach(var r in knight.root.GetComponentsInChildren<Renderer>(true))
            if(r&&!r.forceRenderingOff){hidden.Add(r);r.forceRenderingOff=true;}
        var point=item.part.TransformPoint(item.point);
        Vector3 outside=item.part.TransformDirection(item.normal).normalized;
        if(WoundLedger.Locate(item.rig,item.contactIndex,out var deformed,out var corrected)){
            if(test)Debug.Log($"AUDIT RESOLVE {readIndex} error={(point-deformed).magnitude:F4} normal={corrected} point={deformed}");
            point=deformed;
            if(corrected.sqrMagnitude>.061f)outside=corrected.normalized;
        }
        readFocus=point;
        orbitDist=lensDistance=(item.rig==beast.rig?1.49f:1.04f)*(item.cause==Damage.Pellets?.803f:1f);
        if(item.zone==Part.Claw&&item.rig.id=="morok"){
            readFocus+=Y(.11f);orbitDist=lensDistance=1.677f;
        }
        outside=WoundLedger.SightLine(item.rig,point,outside,(oldView-point).normalized,lensDistance,out cutAway);
        // Keep the original actor pose even when the last cut faces the floor.
        // Clipping the near surface is limited to this optical inspection.
        if(readFocus.y<.047f)cutAway=true;
        if(test)Debug.Log($"AUDIT FOCUS target={readFocus} view={outside} tight={cutAway}");
        lensYaw=Az(outside);
        lensTilt=Clamp(-Asin(Clamp(outside.y,-1,1))*Rad2Deg,-72,62);
        string name=item.rig.id=="monk"?"МОНАХ":item.rig.id=="guard"?"СТРАЖ":item.rig.id=="cantor"?"ПЕВЧИЙ":Chapter.BossName.ToUpperInvariant();
        string region=item.zone switch{
            Part.Wing=>"КРЫЛО",Part.Bell=>Chapter.WeakPoint.ToUpperInvariant(),Part.Claw=>item.rig.id=="knight"?"КИСТЬ":item.rig.id=="spine"?"КЛЕШНЯ":item.rig.id=="morok"?"КОГОТЬ":"КИСТЬ",
            Part.Arm=>"РУКА",Part.Leg=>"НОГА",Part.Head=>"ГОЛОВА",Part.Mask=>"ГОЛОВА",_=>"КОРПУС"};
        readSubject=name+"    •    "+region;
        readTitle=item.cause switch{
            Damage.Heavy=>"Тяжёлый удар",Damage.Thrown=>"Бросок меча",Damage.Pellets=>"Выстрел дробью",
            Damage.Return=>"Возврат меча",Damage.Fist=>"Удар латной перчаткой",Damage.Flare=>"Суд полуночи",
            Damage.Tear=>"Извлечение клинка",Damage.Execute=>"Добивание",_=>"Удар мечом"};
        readCounter=(readIndex+1).ToString("00")+"    /    "+strikes.Count.ToString("00");
        FocusScar();
    }
    void FocusScar(){
        var target=readFocus;
        var outward=Q(lensTilt,lensYaw)*F;
        float dst=lensDistance;
        if(Physics.Raycast(target,outward,out var hit,dst+.09f,StageMask,QueryTriggerInteraction.Ignore))
            dst=Min(dst,Max(.2f,hit.distance-.095f));
        Vector3 position=target+outward*dst;
        position.y=Max(.092f,position.y);
        if((position-target).sqrMagnitude<.001f)position=target+Y(.24f)-Z(.07f);
        eye.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
        eye.fieldOfView=36;
        int stage=previousMask&~(1<<P.Effects);
        if(cutAway&&target.y<.047f)stage&=~(1<<P.Floor);
        eye.cullingMask=stage;
        float skin=strikes[readIndex].rig==beast.rig?.054f:.024f;
        eye.nearClipPlane=cutAway?Max(.018f,Vector3.Distance(position,target)-skin):.018f;
    }
    bool StartInspection(int skip=0){
        if(inspecting||crossing||!(mode==Mode.Play||Outcome))return false;
        PruneScars();
        if(strikes.Count==0){
            if(mode==Mode.Play)Say("Сначала нанеси удар",1.17f);
            return false;
        }
        CancelFocusKey();
        readIndex=Clamp(strikes.Count-1-skip,0,strikes.Count-1);
        previousMask=eye.cullingMask;priorNear=eye.nearClipPlane;
        if(test&&int.TryParse(Arg("spin"),out int rate))previewSpin=rate;
        beforeInspection=mode;
        Photo(true);Fresco.aperture=.26f;
        eye.cullingMask&=~(1<<P.Effects);eye.nearClipPlane=.018f;
        CursorMode(true);inspecting=true;notes=true;
        finalPass.drawUI=DrawScars;
        FrameSubject();
        return true;
    }
    void EndInspection(){
        if(!inspecting)return;
        RevealBodies();
        CancelFocusKey();
        inspecting=false;
        eye.cullingMask=previousMask;eye.nearClipPlane=priorNear;
        Photo(false);mode=beforeInspection;
        finalPass.drawUI=Display;CursorMode(mode==Mode.Play);
    }
    bool ScarInputs(float dt){
        if(test){
            if(inspecting&&previewSpin!=0){
                lensYaw+=dt*previewSpin;
                lensDistance=Max(.36f,lensDistance-dt*.032f);
                FocusScar();
            }
            return inspecting;
        }
        bool v=Input.GetKeyDown(KeyCode.V);
        if(!inspecting)return FocusKey(v,Input.GetKey(KeyCode.V),Input.GetKeyUp(KeyCode.V),dt);
        if(v||Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F2)){
            EndInspection();return true;
        }
        if(Input.GetKeyDown(KeyCode.H))notes=!notes;
        if(Input.GetKeyDown(KeyCode.F11))Screenshot(true);
        if(Input.GetKeyDown(KeyCode.F12))Screenshot();
        int step=(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))?-1:
            (Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.Tab))?1:0;
        if(step!=0){
            readIndex=(readIndex+step+strikes.Count)%strikes.Count;
            FrameSubject();
        }
        if(Input.GetKeyDown(KeyCode.R))FrameSubject();
        if(Input.GetMouseButtonDown(1))cutAway=!cutAway;
        lensYaw+=Input.GetAxisRaw("Mouse X")*sensitivity*1.08f;
        lensTilt=Clamp(lensTilt-Input.GetAxisRaw("Mouse Y")*sensitivity*1.08f,-83,78);
        orbitDist=Clamp(orbitDist*Exp(-Input.mouseScrollDelta.y*.146f),.143f,4.76f);
        lensDistance=Lerp(lensDistance,orbitDist,Dmp(21,dt));
        FocusScar();
        return true;
    }
    void DrawScars(RenderTexture dest){
        if(!notes||noUI||photoCaptureFrame==Time.frameCount)return;
        ui.Begin(dest?dest.width:Screen.width,dest?dest.height:Screen.height);
        float w=ui.W,h=ui.H;
        ui.Tint(0,0,w,234,0x040608,0x040608,.93f,0);
        ui.Tint(0,h-146,w,146,0x040608,0x040608,0,.91f);
        ui.Gem(74,76,9,16,0x9b2215,0xff8e53);
        ui.Label(readSubject,104,84,21,Gold,1,0,0,2.4f);
        ui.Label(readTitle,63,151,53,White,.99f,1,0,1.56f,true,true);
        ui.Label("СЛЕД УДАРА",w-64,82,18,Gold,1,0,1,2.6f);
        ui.Label(readCounter,w-64,139,39,White,1,1,1,2.2f);
        const string legend="A / D    Удары         Мышь    Поворот         Колесо    Зум       ПКМ    Срез       R    Центр       H    Скрыть         F11    4К         V    Назад";
        ui.Label(legend,w*.5f,h-55,21*Min(1,(w-90)/ui.Width(legend,21,0,.14f)),White,.91f,0,.5f,.14f);
        ui.Flush(dest);
    }
}





