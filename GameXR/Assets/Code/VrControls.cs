using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR.Input;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using InputSystem = UnityEngine.InputSystem.InputSystem;
using TrackedDevice = UnityEngine.InputSystem.TrackedDevice;
#endif

// Sample in Unity tracking space. World origin, locomotion, turning and
// gameplay bindings belong to Chime. No subscriptions survive a scene change.
public sealed class VrControls
{
    public Vector3 head,left,right;
    public Quaternion headRot=Quaternion.identity,leftRot=Quaternion.identity,rightRot=Quaternion.identity;
    public Quaternion leftAim=Quaternion.identity,rightAim=Quaternion.identity;
    public Vector2 move,turn;
    public bool tracked,hasLeft,hasRight;
    public bool a,b,x,y,menu,lClick,rClick;
    public bool holdA,holdB,holdX,holdY,holdMenu,holdLClick,holdRClick;
    public float lGrip,rGrip,lTrigger,rTrigger;
    public bool justTurned;

    const InputTrackingState PoseFlags=InputTrackingState.Position|InputTrackingState.Rotation;
    const float MinHeadGripDistance=.05f;
    static readonly InputFeatureUsage<Quaternion> PointerRotation=new InputFeatureUsage<Quaternion>("PointerRotation");
    static readonly InputFeatureUsage<Quaternion> PointerRotationLower=new InputFeatureUsage<Quaternion>("pointerRotation");
    readonly Hand leftHand=new Hand(false),rightHand=new Hand(true);
    readonly List<InputDevice> candidates=new List<InputDevice>(4);
    InputDevice headset;
#if ENABLE_INPUT_SYSTEM
    XRHMD systemHead;
#endif

    static bool Valid(Quaternion q){
        float n=Quaternion.Dot(q,q);
        return n>.5f&&n<1.5f;
    }

    static bool NativePose(InputDevice device,bool eyes,out Vector3 p,out Quaternion q){
        p=default;q=default;
        if(!device.isValid)return false;
        if(device.TryGetFeatureValue(CommonUsages.isTracked,out bool trackedNow)&&!trackedNow)return false;
        if(device.TryGetFeatureValue(CommonUsages.trackingState,out InputTrackingState state)&&
           (state&PoseFlags)!=PoseFlags)return false;
        if(eyes&&device.TryGetFeatureValue(CommonUsages.centerEyePosition,out p)&&
           device.TryGetFeatureValue(CommonUsages.centerEyeRotation,out q)&&Valid(q)&&p.sqrMagnitude<float.PositiveInfinity)
            return true;
        return device.TryGetFeatureValue(CommonUsages.devicePosition,out p)&&
               device.TryGetFeatureValue(CommonUsages.deviceRotation,out q)&&Valid(q)&&p.sqrMagnitude<float.PositiveInfinity;
    }

    static XRInputSubsystem ActiveInput(){
        return XRGeneralSettings.Instance?.Manager?.activeLoader?.GetLoadedSubsystem<XRInputSubsystem>();
    }

    static bool GripClear(Vector3 grip,Vector3 headPosition){
        return (grip-headPosition).sqrMagnitude>MinHeadGripDistance*MinHeadGripDistance;
    }

    // Keep an already tracked device. A node may also contain a hand tracker
    // or a controller that is still registered after losing its tracking.
    static InputDevice SampleNative(InputDevice current,XRNode node,List<InputDevice> candidates,
                                    out Vector3 p,out Quaternion q,Vector3 headPosition=default){
        bool eyes=node==XRNode.Head;
        if(NativePose(current,eyes,out p,out q)&&(eyes||GripClear(p,headPosition)))return current;
        var required=eyes?InputDeviceCharacteristics.HeadMounted:
            InputDeviceCharacteristics.Controller|(node==XRNode.RightHand?
            InputDeviceCharacteristics.Right:InputDeviceCharacteristics.Left);
        var excluded=eyes?InputDeviceCharacteristics.None:
            (node==XRNode.RightHand?InputDeviceCharacteristics.Left:InputDeviceCharacteristics.Right);
        var active=ActiveInput();
        InputDevices.GetDevices(candidates);
        foreach(var candidate in candidates){
            if((candidate.characteristics&(required|excluded))!=required)continue;
            if(active!=null&&candidate.subsystem!=active)continue;
            if(NativePose(candidate,eyes,out p,out q)&&(eyes||GripClear(p,headPosition)))return candidate;
        }
        return default;
    }

#if ENABLE_INPUT_SYSTEM
    static bool SystemPose(TrackedDevice device,out Vector3 p,out Quaternion q){
        p=default;q=default;
        if(device==null||!device.added||!device.enabled||!device.isTracked.isPressed||
           ((InputTrackingState)device.trackingState.ReadValue()&PoseFlags)!=PoseFlags)return false;
        if(device is XRHMD hmd){
            p=hmd.centerEyePosition.ReadValue();
            q=hmd.centerEyeRotation.ReadValue();
            if(Valid(q)&&p.sqrMagnitude<float.PositiveInfinity)return true;
        }
        p=device.devicePosition.ReadValue();
        q=device.deviceRotation.ReadValue();
        return Valid(q)&&p.sqrMagnitude<float.PositiveInfinity;
    }
#endif

    sealed class Hand
    {
        readonly bool right;
        InputDevice device;
        bool seen,lost,reconnected,openXRImpulse,waitForStick,waitForGrip,waitForTrigger;
        const int Primary=1,Secondary=2,StickClick=4,Menu=8;
        int blocked;
        double restoredAt=-1;
        Vector3 oldPosition;
        Quaternion oldRotation,aimOffset=Quaternion.identity;
#if ENABLE_INPUT_SYSTEM
        XRController controller;
        bool systemImpulse;
        Vector2Control stick;
        ButtonControl primary,secondary,click,menu;
        AxisControl grip,trigger;
        ButtonControl pointerTracked;
        IntegerControl pointerState;
        QuaternionControl pointerRotation;

        bool Matches(XRController input,bool native,Vector3 p,Quaternion q,Vector3 headPosition){
            if(!SystemPose(input,out var handPos,out var handRot)||!GripClear(handPos,headPosition))return false;
            // Some runtimes publish multiple devices for one hand. Only use
            // another API's pointer/buttons when its grip matches this one.
            if(native&&((handPos-p).sqrMagnitude>.04f||Quaternion.Angle(handRot,q)>45f))return false;
            var usages=input.usages;
            bool isRight=false,isLeft=false;
            for(int i=0;i<usages.Count;i++){
                isRight|=usages[i]==UnityEngine.InputSystem.CommonUsages.RightHand;
                isLeft|=usages[i]==UnityEngine.InputSystem.CommonUsages.LeftHand;
            }
            if(isRight==isLeft||right!=isRight)return false;
            return input==controller?stick!=null:input.TryGetChildControl("thumbstick") is Vector2Control;
        }

        XRController FindController(bool native,Vector3 p,Quaternion q,Vector3 headPosition){
            if(Matches(controller,native,p,q,headPosition))return controller;
            var devices=InputSystem.devices;
            for(int i=0;i<devices.Count;i++)
                if(devices[i] is XRController candidate&&candidate!=controller&&Matches(candidate,native,p,q,headPosition))
                    return candidate;
            return null;
        }

        void Bind(XRController next){
            if(controller==next)return;
            StopSystemImpulse();
            if(!device.isValid){
                if(seen)lost=true;
                aimOffset=Quaternion.identity;
            }
            controller=next;
            stick=next?.TryGetChildControl("thumbstick") as Vector2Control;
            primary=next?.TryGetChildControl("primaryButton") as ButtonControl;
            secondary=next?.TryGetChildControl("secondaryButton") as ButtonControl;
            click=next?.TryGetChildControl("thumbstickClicked") as ButtonControl;
            // The profile maps the right-hand "menu" to the system button.
            menu=right?null:next?.TryGetChildControl("menu") as ButtonControl;
            grip=next?.TryGetChildControl("grip") as AxisControl;
            trigger=next?.TryGetChildControl("trigger") as AxisControl;
            // Both OpenXR.Input.PoseControl and InputSystem.XR.PoseControl
            // expose these children. They are distinct types in Unity 6.
            var pointer=next?.TryGetChildControl("pointer");
            pointerTracked=pointer?.TryGetChildControl("isTracked") as ButtonControl;
            pointerState=pointer?.TryGetChildControl("trackingState") as IntegerControl;
            pointerRotation=(pointer?.TryGetChildControl("rotation") ??
                             next?.TryGetChildControl("pointerRotation")) as QuaternionControl;
        }

        void StopSystemImpulse(){
            if(systemImpulse&&controller is XRControllerWithRumble rumble&&rumble.added)
                rumble.SendImpulse(0,0);
            systemImpulse=false;
        }
#endif
        public Hand(bool isRight){right=isRight;}

        public void ResetOrigin(){
            seen=lost=false;
            restoredAt=-1;
        }

        bool ReadAim(out Quaternion aim){
            if(device.isValid&&
               ((device.TryGetFeatureValue(PointerRotation,out aim)&&Valid(aim))||
                (device.TryGetFeatureValue(PointerRotationLower,out aim)&&Valid(aim))))return true;
#if ENABLE_INPUT_SYSTEM
            // Touch and Touch Plus both expose /input/aim/pose as pointer.
            if(pointerRotation!=null&&(pointerTracked==null||pointerTracked.isPressed)&&
               (pointerState==null||((InputTrackingState)pointerState.ReadValue()&InputTrackingState.Rotation)!=0)){
                aim=pointerRotation.ReadValue();
                if(Valid(aim))return true;
            }
#endif
            aim=default;
            return false;
        }

        public bool Pose(double now,List<InputDevice> candidates,bool headTracked,Vector3 headPosition,
                         ref Vector3 position,ref Quaternion rotation,ref Quaternion aim){
            var next=SampleNative(device,right?XRNode.RightHand:XRNode.LeftHand,candidates,out var p,out var q,headPosition);
            if(next!=device){
                if(seen)lost=true;
                Stop();
                device=next;
                aimOffset=Quaternion.identity;
                openXRImpulse=false;
            }
            bool good=device.isValid;
#if ENABLE_INPUT_SYSTEM
            Bind(FindController(good,p,q,headPosition));
            if(!good)good=SystemPose(controller,out p,out q);
#endif
            // Some runtimes mark placeholder poses as tracked, including all
            // three devices at (0,0,0). A local-space head at zero is valid.
            // Reject each raw grip independently before caching or blending it.
            if(!good||!headTracked||!GripClear(p,headPosition)){
                if(seen&&!lost)Stop();
                lost=true;
                return false;
            }
            if(lost){
                reconnected=true;
                if(seen){
                    restoredAt=now;
                    oldPosition=position;
                    oldRotation=rotation;
                }
            }
            seen=true;lost=false;
            q=q.normalized;
            if(ReadAim(out var pointerQ))aimOffset=Quaternion.Inverse(q)*pointerQ.normalized;
            // No filtering during normal tracking. Only ease in a re-acquired
            // hand. Keep the pointer's measured relation to the grip intact.
            float t=Mathf.Clamp01((float)((now-restoredAt)/.12));
            t=t*t*(3-2*t);
            position=t>=1?p:Vector3.Lerp(oldPosition,p,t);
            rotation=t>=1?q:Quaternion.Slerp(oldRotation,q,t);
            aim=rotation*aimOffset;
            // These intermediate poses are only for visual recovery. A lerp
            // across a tracking gap must not count as a physical sword swing.
            return t>=1;
        }

        bool Button(InputFeatureUsage<bool> usage,int bit){
            bool down=false;
            bool got=device.isValid&&device.TryGetFeatureValue(usage,out down);
#if ENABLE_INPUT_SYSTEM
            if(!got){
                var button=bit==Primary?primary:bit==Secondary?secondary:bit==StickClick?click:menu;
                if(button!=null){down=button.isPressed;got=true;}
            }
#endif
            // An absent sample must not rearm the button. In particular, holdA
            // itself is an action (pull), even when there is no rising edge.
            if(!got||reconnected)blocked|=bit;
            if(got&&!down)blocked&=~bit;
            return got&&down&&(blocked&bit)==0;
        }

        public bool Read(bool available,out Vector2 axis,out float squeeze,out float pull,
                         ref bool heldPrimary,ref bool heldSecondary,ref bool heldClick,ref bool heldMenu,
                         out bool pressedPrimary,out bool pressedSecondary,out bool pressedClick,out bool pressedMenu){
            bool one=false,two=false,stickDown=false,menuDown=false;
            axis=default;squeeze=pull=0;
            // A missing trigger is not a release. Mark this sample unavailable
            // so VrCommand cancels a pending throw and mutes fire until neutral.
            bool triggerGap=false;
            if(available){
                bool got=device.isValid&&device.TryGetFeatureValue(CommonUsages.trigger,out pull);
#if ENABLE_INPUT_SYSTEM
                if(!got&&trigger!=null){pull=trigger.ReadValue();got=true;}
#endif
                if(!got||float.IsNaN(pull)||float.IsInfinity(pull)){
                    triggerGap=true;available=false;pull=0;
                }
            }
            if(available){
                bool native=device.isValid;
                bool gotAxis=native&&device.TryGetFeatureValue(CommonUsages.primary2DAxis,out axis);
#if ENABLE_INPUT_SYSTEM
                if(!gotAxis&&stick!=null){axis=stick.ReadUnprocessedValue();gotAxis=true;}
#endif
                bool gotGrip=native&&device.TryGetFeatureValue(CommonUsages.grip,out squeeze);
#if ENABLE_INPUT_SYSTEM
                if(!gotGrip&&grip!=null){squeeze=grip.ReadValue();gotGrip=true;}
#endif
                one=Button(CommonUsages.primaryButton,Primary);
                two=Button(CommonUsages.secondaryButton,Secondary);
                stickDown=Button(CommonUsages.primary2DAxisClick,StickClick);
                menuDown=!right&&Button(CommonUsages.menuButton,Menu);
                float r=axis.magnitude;
                axis=r>.12f&&r<float.PositiveInfinity?axis*(Mathf.InverseLerp(.12f,1,r)/r):Vector2.zero;
                // VrTurn and menu repeat can both act on the first frame back.
                // Rearm just this hand after it actually reports neutral.
                if(reconnected||!gotAxis||!(r<float.PositiveInfinity))waitForStick=true;
                if(waitForStick){
                    if(gotAxis&&r<=.12f)waitForStick=false;
                    axis=Vector2.zero;
                }
                if(reconnected||!gotGrip||float.IsNaN(squeeze)||float.IsInfinity(squeeze))waitForGrip=true;
                if(waitForGrip){
                    if(gotGrip&&squeeze>=0&&squeeze<.28f)waitForGrip=false;
                    squeeze=0;
                }
                squeeze=Mathf.Clamp01(squeeze);
                if(reconnected)waitForTrigger=true;
                if(waitForTrigger){
                    if(pull>=0&&pull<.28f)waitForTrigger=false;
                    pull=0;
                }
                pull=Mathf.Clamp01(pull);
            }
            // A held control on a returning controller is not a new click.
            bool edges=available&&!reconnected;
            pressedPrimary=edges&&one&&!heldPrimary;
            pressedSecondary=edges&&two&&!heldSecondary;
            pressedClick=edges&&stickDown&&!heldClick;
            pressedMenu=edges&&menuDown&&!heldMenu;
            heldPrimary=one;heldSecondary=two;heldClick=stickDown;heldMenu=menuDown;
            reconnected=!available;
            return !triggerGap;
        }

        public void Pulse(float amplitude,float seconds){
            if(device.isValid){
                if(device.TryGetHapticCapabilities(out var caps)&&caps.supportsImpulse&&caps.numChannels>0&&
                   device.SendHapticImpulse(0,amplitude,seconds))return;
                OpenXRInput.SendHapticImpulse(device,amplitude,0,seconds);
                openXRImpulse=true;
                return;
            }
#if ENABLE_INPUT_SYSTEM
            if(controller is XRControllerWithRumble rumble&&rumble.added){
                rumble.SendImpulse(amplitude,seconds);
                systemImpulse=true;
            }
#endif
        }

        public void Stop(){
            if(device.isValid){
                device.StopHaptics();
                if(openXRImpulse)OpenXRInput.StopHapticImpulse(device);
            }
#if ENABLE_INPUT_SYSTEM
            StopSystemImpulse();
#endif
            openXRImpulse=false;
        }
    }

    public void RefreshPose(){
        headset=SampleNative(headset,XRNode.Head,candidates,out var p,out var q);
        tracked=headset.isValid;
#if ENABLE_INPUT_SYSTEM
        if(!tracked){
            tracked=SystemPose(systemHead,out p,out q);
            if(!tracked){
                var devices=InputSystem.devices;
                for(int i=0;i<devices.Count;i++)
                    if(devices[i] is XRHMD hmd&&SystemPose(hmd,out p,out q)){
                        systemHead=hmd;tracked=true;break;
                    }
            }
        }
#endif
        // Never delay head motion or replace a missing sample with the origin.
        if(tracked){head=p;headRot=q.normalized;}
        double now=Time.realtimeSinceStartupAsDouble;
        hasLeft=leftHand.Pose(now,candidates,tracked,head,ref left,ref leftRot,ref leftAim);
        hasRight=rightHand.Pose(now,candidates,tracked,head,ref right,ref rightRot,ref rightAim);
    }

    public void Poll(){
        RefreshPose();
        if(!leftHand.Read(tracked&&hasLeft,out move,out lGrip,out lTrigger,
            ref holdX,ref holdY,ref holdLClick,ref holdMenu,out x,out y,out lClick,out menu))hasLeft=false;
        bool unused=false;
        if(!rightHand.Read(tracked&&hasRight,out turn,out rGrip,out rTrigger,
            ref holdA,ref holdB,ref holdRClick,ref unused,out a,out b,out rClick,out _))hasRight=false;
    }

    public void Recenter(){
        // Leave the selected stage/local tracking mode and world offsets to
        // Chime. A floor-space runtime may legitimately decline TryRecenter.
        var subsystem=ActiveInput();
        if(subsystem!=null&&subsystem.running)subsystem.TryRecenter();
        leftHand.ResetOrigin();rightHand.ResetOrigin();
        RefreshPose();
    }

    public void Pulse(bool right,float amplitude,float seconds){
        if(!tracked||!(right?hasRight:hasLeft)||!(amplitude>0)||!(seconds>0)||float.IsInfinity(seconds))return;
        (right?rightHand:leftHand).Pulse(Mathf.Clamp01(amplitude),seconds);
    }

    // Called by the feedback mixer even while playing. Only stop vibration.
    public void Stop(){leftHand.Stop();rightHand.Stop();}
}
