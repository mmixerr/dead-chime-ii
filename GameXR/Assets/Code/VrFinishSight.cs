using UnityEngine;

public sealed partial class Chime
{
    // Pure eligibility check for the prompt, A press and deferred start.
    // Re-evaluate the posed target each time. Do not cache a clear sight line.
    bool VrMayFinishBoss()
    {
        if (!executeReady || mode != Mode.Play || finishing || won || hp <= 0f) return false;

        // Preserve the desktop request distance, queued grace and automatic recall.
        if (!VrActive) return Range < (finishPending > 0f ? 5.87f : 5.3f);
        if (!hand || Range >= 5.3f || !vr.tracked || !vr.hasRight ||
            vrLost || vrSuspended || vrHeadBlocked) return false;

        var zone = ExecutionZone();
        if (zone == null) return false;
        Vector3 target = ExecutionPoint(zone);
        // VrPosition supplies the same world pose for OpenXR, stand-in and preview.
        Vector3 local = Quaternion.Inverse(vrHeadRot) * (target - vrHead);
        if (!(local.z > 0f) || local.x * local.x + local.y * local.y > local.z * local.z)
            return false; // 45 degrees from gaze, including vertical displacement

        // The mono preview can show less than the headset, especially vertically.
        if (!vrNative && eye)
        {
            float halfHeight = local.z * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad);
            if (Mathf.Abs(local.y) > halfHeight || Mathf.Abs(local.x) > halfHeight * eye.aspect)
                return false;
        }

        // Head and hand may be on different sides of a pillar during room-scale play.
        return !VrHandBlocked(vrRight, out _) &&
               !Physics.Linecast(vrHead, target, StageMask, QueryTriggerInteraction.Ignore) &&
               !Physics.Linecast(vrRight, target, StageMask, QueryTriggerInteraction.Ignore);
    }
}
