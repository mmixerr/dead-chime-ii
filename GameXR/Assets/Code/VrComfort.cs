using UnityEngine;

public sealed partial class Chime
{
    const float VrShotRelease=.028f;
    // Full-screen opacity and peripheral strength. No changes to either eye's pose.
    float vrOcclusion, vrVignette;
    bool vrHeadBlocked;
    readonly Collider[] vrNearHead = new Collider[12];
    Vector3 vrLastBody;
    bool vrHaveBody, vrTurnHeld;
    float vrWallFade, vrSnapLeft;

    const float VrEyeMargin = .11f, VrFadeRadius = .38f;

    float VrHeadClearance(Vector3 head)
    {
        // StageMask includes the floor, architecture, pews and pillars, but no actors.
        // Overlap also detects starting inside a solid, where a ray may miss it.
        int count = Physics.OverlapSphereNonAlloc(head, VrFadeRadius, vrNearHead,
            StageMask, QueryTriggerInteraction.Ignore);
        float nearest = VrFadeRadius * VrFadeRadius;
        for (int i = 0; i < count; ++i)
        {
            Collider wall = vrNearHead[i];
            nearest = Mathf.Min(nearest, (wall.ClosestPoint(head) - head).sqrMagnitude);
            vrNearHead[i] = null;
        }
        // A saturated result must never omit the solid containing the headset.
        if (count == vrNearHead.Length && Physics.CheckSphere(head, VrEyeMargin,
            StageMask, QueryTriggerInteraction.Ignore)) return 0f;
        return Mathf.Sqrt(nearest);
    }

    void VrComfortTick(float dt)
    {
        if (!VrActive || !eye || knight == null || mode == Mode.Title || mode == Mode.Pause)
        {
            vrHeadBlocked = vrHaveBody = vrTurnHeld = false;
            vrOcclusion = vrVignette = vrWallFade = vrSnapLeft = 0f;
            return;
        }

        Vector3 head = eye.transform.position;
        Vector3 body = Me;
        float clearance = VrHeadClearance(head);
        // Keep a tether at eye height. A player can lean far enough to put the
        // entire HMD beyond a thin wall, leaving its local overlap test clear.
        Vector3 anchor = new Vector3(body.x, head.y, body.z);
        bool crossed = (head - anchor).sqrMagnitude > .0001f &&
            Physics.CheckCapsule(anchor, head, .045f, StageMask, QueryTriggerInteraction.Ignore);
        vrHeadBlocked = crossed || clearance <= VrEyeMargin + (vrHeadBlocked ? .025f : 0f);

        if (vrHeadBlocked && mode == Mode.Play)
        {
            // Discard pending requests, including a wind-up begun on the safe
            // side. Never retract a released projectile or prevent sword recall.
            shotBuffer = throwBuffer = 0f;
            if (act == Act.Blast && h.u < VrShotRelease)
            {
                fireWait = 0f;
                Begin(Act.Rest, 1f);
            }
            else if (act == Act.Throw && hand && h.u < .49f) Begin(Act.Rest, 1f);
        }

        float step = Mathf.Clamp(dt, 0f, .1f);
        float wall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VrFadeRadius, VrEyeMargin, clearance));
        // Never delay an inward fade past the eye margin. Ease out on retreat.
        vrWallFade = vrHeadBlocked ? 1f : Mathf.Max(wall, Mathf.MoveTowards(vrWallFade, 0f, step * 6f));

        // Measure artificial locomotion, not physical leaning or turning in place.
        Vector3 travel = body - vrLastBody;
        travel.y = 0f;
        float speed = vrHaveBody && dt > .0001f && dt <= .1f && travel.sqrMagnitude < 1f
            ? travel.magnitude / dt : 0f;
        vrLastBody = body;
        vrHaveBody = true;
        bool comfort = vrComfort && mode == Mode.Play;
        float run = Mathf.SmoothStep(0f, .65f, Mathf.InverseLerp(4.2f, 6.45f, speed));
        float target = rolling ? 1f : run;
        vrVignette = comfort ? Mathf.MoveTowards(vrVignette, target,
            step * (target > vrVignette ? 12f : 5f)) : 0f;

        vrSnapLeft = Mathf.Max(0f, vrSnapLeft - step);
        if (!comfort) vrSnapLeft = 0f;
        else if (!vrSmoothTurn && vr.justTurned && !vrTurnHeld) vrSnapLeft = .115f;
        vrTurnHeld = vr.justTurned;
        float snap = Mathf.SmoothStep(0f, .48f, vrSnapLeft / .1f);
        vrOcclusion = Mathf.Max(vrWallFade, snap);
    }
}
