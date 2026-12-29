using UnityEngine;

public sealed partial class Chime
{
    // One synchronous Play-mode probe. No frame advance, synthetic geometry or rendering.
    [UnityEngine.Scripting.Preserve]
    bool VrWallChecks()
    {
        if (mode != Mode.Play || !eye || knight == null || !knight.root || h == null)
        {
            Debug.Log("AUDIT VR WALL ok=False missing Play rig");
            return false;
        }
        var cameraRoot = eye.transform;
        var bodyRoot = knight.root;
        var eyeLocal = cameraRoot.localPosition;
        var bodyLocal = bodyRoot.localPosition;
        var eyeRotation = cameraRoot.localRotation;
        var options = (VrActive, vrComfort, vrSmoothTurn, vr.justTurned);
        var history = (vrLastBody, vrHaveBody, vrHeadBlocked, vrTurnHeld);
        var fades = (vrOcclusion, vrVignette, vrWallFade, vrSnapLeft);
        var actions = (h.act, shotBuffer, throwBuffer);
        const float dt = 1f / 90f;
        int checks = 0, errors = 0;
        void Check(bool pass, string key)
        {
            checks++;
            if (pass) return;
            errors++;
            Debug.Log("AUDIT VR WALL fail=" + key);
        }
        float Sample(Vector3 p, int frames = 1)
        {
            cameraRoot.position = p;
            for (int i = 0; i < frames; i++) VrComfortTick(dt);
            return vrOcclusion;
        }
        try
        {
            // Do not let an in-progress weapon animation enter Begin() during a probe.
            h.act = Act.Rest;
            VrActive = vrComfort = true;
            vrSmoothTurn = vr.justTurned = vrHaveBody = vrHeadBlocked = vrTurnHeld = false;
            vrOcclusion = vrVignette = vrWallFade = vrSnapLeft = 0f;
            Physics.SyncTransforms();
            var height = Vector3.up * 1.62f;
            var axis = Vector3.forward;
            foreach (int i in new int[] { 0, Nave.columns.Length - 1 })
            {
                bodyRoot.position = Nave.columns[i] + axis * 1.52f;
                Vector3 safe = Me + height;
                if (!Physics.Raycast(safe, -axis, out var hit, 1.52f, 1 << P.Column,
                    QueryTriggerInteraction.Ignore) || !(hit.collider is CapsuleCollider))
                {
                    Check(false, "column-missing-" + i);
                    continue;
                }
                float outside = Sample(safe);
                Check(outside < .001f && !vrHeadBlocked, "clear-start");
                float half = Sample(hit.point + axis * .245f);
                Check(Mathf.Abs(half - .5f) < .02f && !vrHeadBlocked, "approach");
                shotBuffer = throwBuffer = .25f;
                float near = Sample(hit.point + axis * .095f);
                Check(near == 1f && vrHeadBlocked && shotBuffer == 0f && throwBuffer == 0f, "near-block");
                float inside = Sample(hit.point - axis * .08f);
                Check(inside == 1f && vrHeadBlocked, "inside");
                Sample(hit.point + axis * .12f);
                Check(vrHeadBlocked, "release-hysteresis");
                float leaving = Sample(safe, 5);
                Check(!vrHeadBlocked && leaving > .64f && leaving < .69f, "release-fade");
                float clear = Sample(safe, 12);
                Check(clear < .001f && !vrHeadBlocked && vrVignette == 0f, "release-end");
                Debug.Log(System.FormattableString.Invariant($"AUDIT VR WALL column={i} distance={hit.distance:F3} outside={outside:F3} half={half:F3} near={near:F3} inside={inside:F3} leaving={leaving:F3} clear={clear:F3}"));
            }

            // East wall at z=0. Both endpoints must clear even the outer fade radius.
            bodyRoot.position = new Vector3(15.3f, 0f, 0f);
            var anchor = Me + height;
            var beyond = new Vector3(17.35f, anchor.y, 0f);
            bool actualWall = Physics.Linecast(anchor, beyond, out var wall, 1 << P.World,
                QueryTriggerInteraction.Ignore) && wall.collider is BoxCollider;
            float localGap = VrHeadClearance(beyond);
            Check(actualWall && VrHeadClearance(anchor) > .379f && localGap > .379f, "tether-geometry");
            vrComfort = false;
            float tether = Sample(beyond);
            Check(vrHeadBlocked && tether == 1f, "tether-comfort-off");
            float released = Sample(anchor, 17);
            Check(!vrHeadBlocked && released < .001f, "tether-exit");

            vrComfort = vr.justTurned = true;
            float snap = Sample(anchor);
            Check(!vrHeadBlocked && Mathf.Abs(snap - .48f) < .001f, "snap-start");
            vr.justTurned = false;
            float middle = Sample(anchor, 6);
            Check(middle > .20f && middle < .27f && !vrHeadBlocked, "snap-fade");
            float end = Sample(anchor, 6);
            Check(end < .001f && !vrHeadBlocked, "snap-end");
            vrSmoothTurn = vr.justTurned = true;
            float smooth = Sample(anchor);
            Check(smooth < .001f && !vrHeadBlocked, "smooth-turn");
            vr.justTurned = false;
            h.act = Act.Dash;
            Sample(anchor, 8);
            float dash = vrVignette;
            h.act = Act.Rest;
            Sample(anchor, 19);
            Check(dash > .99f && vrVignette < .001f && vrOcclusion == 0f, "dash-recovery");
            Check(cameraRoot.localRotation == eyeRotation, "eye-rotation");
            Debug.Log(System.FormattableString.Invariant($"AUDIT VR WALL wall={actualWall} gap={localGap:F3} tether={tether:F3} released={released:F3} snap={snap:F3}/{middle:F3}/{end:F3} smooth={smooth:F3} dash={dash:F3}/{vrVignette:F3}"));
        }
        catch (System.Exception ex)
        {
            Check(false, ex.GetType().Name + " " + ex.Message);
        }
        finally
        {
            bodyRoot.localPosition = bodyLocal;
            cameraRoot.localPosition = eyeLocal;
            cameraRoot.localRotation = eyeRotation;
            (VrActive, vrComfort, vrSmoothTurn, vr.justTurned) = options;
            (vrLastBody, vrHaveBody, vrHeadBlocked, vrTurnHeld) = history;
            (vrOcclusion, vrVignette, vrWallFade, vrSnapLeft) = fades;
            (h.act, shotBuffer, throwBuffer) = actions;
        }
        bool restored = bodyRoot.localPosition == bodyLocal && cameraRoot.localPosition == eyeLocal &&
            cameraRoot.localRotation == eyeRotation && (VrActive, vrComfort, vrSmoothTurn, vr.justTurned) == options &&
            (vrLastBody, vrHaveBody, vrHeadBlocked, vrTurnHeld) == history &&
            (vrOcclusion, vrVignette, vrWallFade, vrSnapLeft) == fades && (h.act, shotBuffer, throwBuffer) == actions;
        Check(restored, "restore");
        Debug.Log($"AUDIT VR WALL checks={checks} errors={errors} restored={restored} ok={errors == 0}");
        return errors == 0;
    }
}
