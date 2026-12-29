using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using static UnityEngine.Mathf;
using static R;

// One OpenXR session survives a change of chapter. Entering the review player
// is opt-in. The desktop 2.2 rendering loop remains available with -desktop 1.
public sealed partial class Chime
{
    public static bool VrActive;
    readonly VrControls vr=new VrControls();
    Vector3 vrRight,vrLeft,vrHead;
    Quaternion vrRightRot=I,vrLeftRot=I,vrRightAim=I,vrLeftAim=I,vrHeadRot=I;
    bool vrSupport, vrComfort=true,vrSmoothTurn;
    float vrTurnStep=30,vrResolution=1;
    bool vrNative,vrProbe,vrNativeProbe,vrSimulated,vrPreview,vrAccepted,vrAttempted,vrBound,vrCentered,vrLost,vrSuspended;
    bool vrCanMove,vrHud=true;
    string vrCase;
    float vrLostFor,vrMenuHold,vrSeconds,vrReal,vrFadeIn;
    static bool vrPreviewSession;
    XRDisplaySubsystem vrDisplay;
    XRInputSubsystem vrInput;
    XRManagerSettings vrManager;
    float vrLastConnect;
    static bool vrQuitRequested;

    IEnumerator VrStart(){
        vrCase=Arg("vrtest","");
        vrProbe=test&&vrCase!="";
        vrNativeProbe=test&&Arg("vrnative")=="1";
        vrSimulated=vrProbe&&!vrNativeProbe;
        vrPreview=Arg("vrpreview")=="1"||vrPreviewSession;
        bool skip=vrSimulated||vrPreview;
        // Don't initialise the graphics provider in Awake (the D3D device
        // and the OpenXR render callbacks may not exist at that point).
        yield return null;
        if(!skip)yield return VrConnect();
        vrAccepted=vrNative||vrSimulated||vrPreview;
        if(!vrNative)Application.targetFrameRate=vrProbe?-1:60;
        if(vrProbe&&!vrNativeProbe)Launch(false);
        else yield return Preparation();
    }
    bool vrConnecting;
    bool VrStartSession(){
        vrLastConnect=Time.realtimeSinceStartup;
        if(vrNative||vrQuitRequested)return false;
        try{
            var settings=XRGeneralSettings.Instance;
            if(settings==null||settings.Manager==null){Debug.LogError("XR manager not installed.");return false;}
            vrManager=settings.Manager;
            if(!vrManager.activeLoader)vrManager.InitializeLoaderSync();
            if(!vrManager.activeLoader){
                Debug.LogWarning("XR: No runtime with an active headset. Waiting for Quest Link.");
                if(vrManager.isInitializationComplete)vrManager.DeinitializeLoader();
                return false;
            }
            vrDisplay=vrManager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
            vrInput=vrManager.activeLoader.GetLoadedSubsystem<XRInputSubsystem>();
            if(vrDisplay==null||!vrDisplay.running)vrManager.StartSubsystems();
            vrDisplay=vrManager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
            vrInput=vrManager.activeLoader.GetLoadedSubsystem<XRInputSubsystem>();
            return vrDisplay!=null;
        }catch(System.Exception ex){
            Debug.LogWarning("XR start request: "+ex.Message);
            return false;
        }
    }
    IEnumerator VrConnect(){
        if(vrConnecting||vrNative)yield break;
        vrConnecting=true;
        if(!VrStartSession()){vrConnecting=false;yield break;}
        // xrCreateSession returns before READY. Let the loader receive its
        // next native frame events and open the display before querying it.
        float deadline=Time.realtimeSinceStartup+9f;
        while(vrDisplay!=null&&!vrDisplay.running&&Time.realtimeSinceStartup<deadline){
            yield return null;
        }
        vrConnecting=false;
        if(vrDisplay==null||!vrDisplay.running){
            Debug.LogWarning("XR: Session did not reach READY. Retry with F9.");
            if(vrManager!=null&&vrManager.activeLoader){vrManager.StopSubsystems();vrManager.DeinitializeLoader();}
            yield break;
        }
        try{
            vrNative=true;
            vrInput=vrManager.activeLoader.GetLoadedSubsystem<XRInputSubsystem>();
            if(vrBound){Application.onBeforeRender-=VrBeforeRender;Application.onBeforeRender+=VrBeforeRender;VrCursor(false);}
            vrPreviewSession=vrPreview=vrSimulated=false;vrAccepted=true;
            if(vrInput!=null&&(vrInput.GetSupportedTrackingOriginModes()&TrackingOriginModeFlags.Floor)!=0)
                vrInput.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            if(vrInput!=null){vrInput.trackingOriginUpdated-=VrOriginChanged;vrInput.trackingOriginUpdated+=VrOriginChanged;}
            vrDisplay.TryGetDisplayRefreshRate(out var hz);
            vrDisplay.displayFocusChanged-=VrDisplayFocus;
            vrDisplay.displayFocusChanged+=VrDisplayFocus;
            Application.targetFrameRate=-1;
            XRSettings.eyeTextureResolutionScale=vrResolution;
            if(eye)eye.stereoTargetEye=StereoTargetEyeMask.Both;
            vrCentered=false;vrFadeIn=.38f;
            Debug.Log($"XR READY {OpenXRRuntime.name} {OpenXRRuntime.version} {XRSettings.stereoRenderingMode} eye={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight} hz={hz} origin={vrInput?.GetTrackingOriginMode()}");
        }catch(System.Exception ex){
            Debug.LogWarning("XR startup: "+ex.GetType().Name+" "+ex.Message);
            vrNative=false;
        }
    }
    void VrBind(){
        vrBound=true;
        eye.allowMSAA=false;eye.nearClipPlane=.034f;
        eye.fieldOfView=vrNative?91:72;
        eye.tag="MainCamera";
        eye.enabled=!vrProbe||vrNativeProbe;
        eye.stereoTargetEye=vrNative?StereoTargetEyeMask.Both:StereoTargetEyeMask.None;
        vrReal=1/72f;
        if(vrNative)vr.Poll();else VrStandIn();
        VrSetOrigin();
        VrPosition(false);
        VrSetupPanel();
        VrSetupAim();
        if(vrNative)Application.onBeforeRender+=VrBeforeRender;
        Debug.Log($"XR BIND native={vrNative} review={vrProbe} preview={vrPreview} play={mode} tracked={vr.tracked} right={vr.hasRight} left={vr.hasLeft}");
        if(vrProbe)StartCoroutine(VrReview());
    }
    void VrCursor(bool play){
        if(test)return;
        bool capture=play&&vrPreview&&Application.isFocused;
        Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!capture;
    }
    void VrChangeResolution(float factor){
        vrResolution=Clamp(factor,.7f,1.3f);
        if(vrNative&&Abs(XRSettings.eyeTextureResolutionScale-vrResolution)>.001f)
            XRSettings.eyeTextureResolutionScale=vrResolution;
    }
    void VrDisplayFocus(bool value){
        vrSuspended=!value;
        if(!value)VrSuspend();
    }
    void VrOriginChanged(XRInputSubsystem _){
        vrCentered=false;vrFadeIn=.25f;vrCutReady=false;
    }
    void VrSuspend(){
        if(!vrBound)return;
        if(mode==Mode.Play){Pause(true);vrMenuFresh=false;}
        vr.Stop();VrCancelArmed();
    }
    void VrQuit(){
        vrQuitRequested=true;
        VrUnbind();
        if(vrManager!=null&&vrManager.activeLoader){
            vrManager.StopSubsystems();vrManager.DeinitializeLoader();
        }
    }
    void VrUnbind(){
        if(!vrBound)return;
        vrBound=false;
        Application.onBeforeRender-=VrBeforeRender;
        if(vrDisplay!=null)vrDisplay.displayFocusChanged-=VrDisplayFocus;
        if(vrInput!=null)vrInput.trackingOriginUpdated-=VrOriginChanged;
        vr.Stop();VrSaveMenu();
        VrDropPanel();VrDropAim();
    }
    // Position samples are refreshed by OpenXR before rendering. Damage, audio
    // and button edges remain single-shot in Update, independent of eye count.
    [BeforeRenderOrder(110)]
    void VrBeforeRender(){
        if(!vrBound||!vrNative||!booted||changing||vrSimulated)return;
        vr.RefreshPose();
        if(!vr.tracked||!vrCentered)return;
        VrPosition(false);
        if(mode!=Mode.Title&&mode!=Mode.Lost&&act!=Act.Finisher)VrArms(0);
        VrUpdateAim();
    }
    void VrEnterArena(){
        entry=0;entryFov=0;
        knight.VrConceal();
        vrCutReady=false;vrMenuFresh=false;vrCanMove=false;
        vrFadeIn=.25f;
        VrCancelArmed();
        if(!vrCentered)VrSetOrigin();
        VrPosition(false);
        VrArms(.04f);
    }
    void VrFrame(){
        if(vrProbe||!vrBound||changing||vrConnecting)return;
        float dt=Clamp(Time.unscaledDeltaTime,.0001f,.05f);
        if(!vrNative){
            if(!vrAccepted&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))){
                vrAccepted=vrPreview=vrPreviewSession=true;
                VrRecenter();
                return;
            }
            if(Input.GetKeyDown(KeyCode.F9)&&Time.realtimeSinceStartup>vrLastConnect+1.5f){
                StartCoroutine(VrConnect());
                return;
            }
            if(!vrAccepted&&Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
            VrPreviewInput(dt);
        }else{
            if(vrDisplay==null||!vrDisplay.running){
                VrSuspend();
                Application.onBeforeRender-=VrBeforeRender;
                if(vrDisplay!=null)vrDisplay.displayFocusChanged-=VrDisplayFocus;
                if(vrInput!=null)vrInput.trackingOriginUpdated-=VrOriginChanged;
                vrNative=vrAccepted=vrSuspended=false;
                eye.stereoTargetEye=StereoTargetEyeMask.None;
                Application.targetFrameRate=60;
                if(vrManager!=null&&vrManager.activeLoader){vrManager.StopSubsystems();vrManager.DeinitializeLoader();}
                return;
            }
            vr.Poll();
            if(!vr.tracked){
                vrLostFor+=dt;
                if(vrLostFor>.16f&&!vrLost){vrLost=true;VrSuspend();}
            }else{
                if(vrLost){vrFadeIn=.36f;vrCutReady=false;}
                vrLost=false;vrLostFor=0;
            }
        }
        if(Input.GetKeyDown(KeyCode.F2))VrRecenter();
        if(Input.GetKeyDown(KeyCode.Escape)&&vrNative)vr.menu=true;
        if(Input.GetKeyDown(KeyCode.H))uiVisible=!uiVisible;
        VrAdvance(dt);
    }
}

