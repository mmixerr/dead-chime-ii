using UnityEngine;
using static UnityEngine.Mathf;
using static R;
using static Gild;

public sealed partial class Chime
{
    RenderTexture vrPanel;
    Vector3 vrPanelOrigin;
    Quaternion vrPanelTurn=I;
    bool vrResetPanel,vrDisplayDirty;
    Mode vrLastDisplay;
    int vrPanelNo;
    void VrSetupPanel(){
        vrPanel=new RenderTexture(1536,1080,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){
            name="Гравюра • Quest",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,useMipMap=false,antiAliasing=1};
        vrPanel.Create();
        fresco.vrPlate=this;
        vrResetPanel=true;VrUpdatePanel(1/72f);
    }
    void VrDropPanel(){
        if(fresco)fresco.vrPlate=null;
        if(vrPanel){vrPanel.Release();Destroy(vrPanel);vrPanel=null;}
    }
    void VrConnectCard(){
        ui.Box(123,136,1290,810,0x040910,.94f);
        ui.Corners(145,157,1246,767,Gold,.77f);
        ui.Medallion(768,266,61,1,0xd04826,0xffd792,.9f);
        ui.Label("МЁРТВЫЙ ЗВОН  II",768,421,81,White,1,1,.5f,3.8f);
        ui.Label("Q U E S T    3     /     P C   V R",768,479,25,Gold,.96f,0,.5f,2);
        ui.Line(380,526,1156,526,2,Gold,.43f);
        ui.Label("Запусти Quest Link или Air Link в шлеме.",768,598,40,White,1,0,.5f);
        ui.Label("F9    Подключить шлем",768,693,43,Warm,1,0,.5f);
        ui.Label("Enter    Посмотреть без шлема",768,760,34,White,.96f,0,.5f);
        ui.Label("Esc    Выйти",768,845,25,Sub,1,0,.5f);
    }
    void VrUpdatePanel(float dt){
        if(!vrPanel)return;
        bool play=mode==Mode.Play;
        var turn=vrHeadRot;
        if(!play){
            float pitch=Clamp(-Asin(Clamp((vrHeadRot*F).y,-1,1))*Rad2Deg,-14,18);
            turn=Q(pitch,VrHeading(vrHeadRot));
        }
        bool reset=vrResetPanel||vrLastDisplay!=mode||vr.justTurned;
        vrLastDisplay=mode;vrResetPanel=false;
        if(play||reset||Quaternion.Angle(vrPanelTurn,turn)>40){
            vrPanelTurn=turn;
            vrPanelOrigin=vrHead;
        }else if(!play){
            // A stable menu has a fixed world pose until the wearer walks away.
            if(Vector3.Distance(vrPanelOrigin,vrHead)>.42f)vrPanelOrigin=vrHead;
        }
        vrDisplayDirty=true;
    }
    public void VrPlateRender(){
        if(!vrPanel||!vrDisplayDirty||ui==null)return;
        vrDisplayDirty=false;vrPanelNo++;
        var last=RenderTexture.active;
        var prev=GL.sRGBWrite;
        try{
            RenderTexture.active=vrPanel;GL.sRGBWrite=false;GL.Clear(false,true,Color.clear);
            ui.Begin(vrPanel.width,vrPanel.height);
            if(!vrAccepted)VrConnectCard();
            else if(vrLost||vrSuspended){
                ui.Box(280,416,976,212,0x06090f,.88f);
                ui.Label("Игра приостановлена",768,509,57,Gold,1,1,.5f);
                ui.Label("Вернись в Quest Link и проверь трекинг",768,575,30,White,1,0,.5f);
            }else if(mode==Mode.Play){
                if(vrHud)VrVitalsDraw();
            }else VrMenuDraw();
            if(vrPreview&&mode!=Mode.Play&&vrAccepted){
                ui.Box(94,1030,1348,48,0x060910,.94f);
                ui.Label("ПРОСМОТР БЕЗ ШЛЕМА    ·    Стрелки     Enter     Esc     F9 подключить Quest",768,1060,23,Warm,1,0,.5f);
            }
            ui.Flush(vrPanel);
        }finally{RenderTexture.active=last;GL.sRGBWrite=prev;}
    }
    public void VrApplyGlass(Material glass,Vector3 origin){
        bool play=mode==Mode.Play;
        float range=play?1.64f:1.88f;
        float width=range*2*Tan((play?30.7f:33.5f)*Deg2Rad);
        Vector3 panel=vrPanelOrigin+vrPanelTurn*Z(range);
        Vector3 side=vrPanelTurn*Rt,up=vrPanelTurn*U,norm=vrPanelTurn*F;
        Vector3 offset=origin-panel;
        glass.SetTexture("_VrPlate",vrPanel);
        glass.SetVector("_VrRight",new Vector4(side.x,side.y,side.z,Vector3.Dot(side,offset)));
        glass.SetVector("_VrUp",new Vector4(up.x,up.y,up.z,Vector3.Dot(up,offset)));
        glass.SetVector("_VrNormal",new Vector4(norm.x,norm.y,norm.z,-Vector3.Dot(norm,offset)));
        // Obstruct the world without hiding pause or victory controls.
        float blackout=Max(vrFinishFade,Max(play?vrOcclusion:0,S(0,.27f,vrFadeIn)));
        if(vrLost||vrSuspended)blackout=0;
        float worldLight=vrLost||vrSuspended?0:play?1:.73f*(1-Clamp01(vrOcclusion));
        glass.SetVector("_VrParams",new Vector4(1f/width,vrVignette,blackout,worldLight));
    }
}
