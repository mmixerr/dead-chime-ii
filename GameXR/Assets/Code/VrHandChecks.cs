using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Synchronous in-scene probe. The caller has already entered Play and called
// VrConceal. No headset, XR polling, effects, damage or simulation steps.
public sealed partial class Chime
{
    bool VrHandChecks()
    {
        if (!test || mode != Mode.Play || knight == null) {
            Debug.Log("AUDIT VR HANDS ok=False reason=requires-test-play");
            return false;
        }

        // Use the existing actor. Preserve the caller's transforms, visibility
        // and public IK outputs even when an assertion or an asset lookup fails.
        var nodes = knight.root.GetComponentsInChildren<Transform>(true);
        var poses = Array.ConvertAll(nodes, t => new Pose(t.localPosition, t.localRotation));
        var scales = Array.ConvertAll(nodes, t => t.localScale);
        var plates = knight.rig.renderers;
        var hidden = Array.ConvertAll(plates, r => r.forceRenderingOff);
        var left = knight.arms[0];
        var right = knight.arms[1];
        var joints = (left.bend, left.end, right.bend, right.end);
        var grip = (knight.leftGrip, knight.rightGrip, knight.bladeAngle, knight.gunAngle);
        try {
            return new VrHandSurvey(knight).Run();
        }
        catch (Exception ex) {
            Debug.Log($"AUDIT VR HANDS ok=False exception={ex}");
            return false;
        }
        finally {
            for (int i = 0; i < nodes.Length; i++) {
                var t = nodes[i];
                if (!t.localPosition.Equals(poses[i].position) || !t.localRotation.Equals(poses[i].rotation))
                    t.SetLocalPositionAndRotation(poses[i].position, poses[i].rotation);
                if (!t.localScale.Equals(scales[i])) t.localScale = scales[i];
            }
            for (int i = 0; i < plates.Length; i++)
                if (plates[i].forceRenderingOff != hidden[i]) plates[i].forceRenderingOff = hidden[i];
            (left.bend, left.end, right.bend, right.end) = joints;
            (knight.leftGrip, knight.rightGrip, knight.bladeAngle, knight.gunAngle) = grip;
        }
    }

    sealed class VrHandSurvey
    {
        enum Pass { Walk, Aim, Reach, Guard, Support, Release, Catch }

        // Limits are in world metres and degrees. The controller sample is
        // authoritative even on a late update with dt == 0.
        const float PositionTolerance = .0015f, AngleTolerance = .20f;
        readonly Knight knight;
        readonly Performance h = new Performance { act = Act.Rest, held = true };
        readonly Transform socket, holster, barrel;
        readonly MeshRenderer visor, breast, leftGlove, rightGlove, rightSleeve;
        readonly Vector3 origin, inset;
        readonly Quaternion basis;
        readonly Vector3[] oldElbow = new Vector3[2];

        int hz, frame, checks, errors, single, paired, released, caught, late, extended;
        int unbraced, nearEye, clearEye;
        bool wasHeld = true, wasPaired;
        Pass pass;
        float headError, rightError, leftError, binding, sleeve, hinge, span, elbowStep;
        float swordPosition, swordAngle, tip, gunPosition, muzzle, aim, stowed;
        float drift, spin, palmAngle, supportOffset, bore;
        string firstFailure;

        public VrHandSurvey(Knight actor)
        {
            knight = actor;
            origin = actor.Pos;
            basis = actor.root.rotation;
            socket = actor.rig.Find("swordGrip");
            holster = actor.rig.Find("gunGrip");
            if (socket) inset = socket.localPosition;
            foreach (var r in actor.rig.renderers) {
                var joint = r.transform.parent;
                if (joint == actor.head) visor = r;
                if (joint == actor.chest) breast = r;
                if (joint == actor.arms[0].tip) leftGlove = r;
                if (joint == actor.arms[1].tip) rightGlove = r;
                if (joint == actor.arms[1].lower) rightSleeve = r;
            }
            foreach (var t in actor.gun.GetComponentsInChildren<Transform>(true)) {
                if (t.name == "Ствол с перфорированным кожухом") { barrel = t; break; }
            }
        }

        void Expect(bool condition, string reason)
        {
            checks++;
            if (condition) return;
            if (errors++ == 0)
                firstFailure = $"{reason}@{pass}/{hz}Hz/{frame}";
        }

        void Measure(ref float peak, float error, float tolerance, string reason)
        {
            // A NaN fails the comparison even if Mathf.Max would discard it.
            bool valid = error >= 0f && error <= tolerance;
            if (!valid && errors == 0)
                Debug.Log(FormattableString.Invariant($"AUDIT VR HANDS fail={reason} pass={pass} hz={hz} frame={frame} value={error:G6} max={tolerance:G6}"));
            Expect(valid, reason);
            if (error > peak) peak = error;
        }

        // Use the relative quaternion so small rotations aren't lost to the
        // near-identity cutoff of Quaternion.Angle on long transform chains.
        static float RotationError(Quaternion actual, Quaternion target)
        {
            var delta = Quaternion.Inverse(target) * actual;
            return 2f * Rad2Deg * Atan2(new Vector3(delta.x, delta.y, delta.z).magnitude, Abs(delta.w));
        }

        static bool Valid(Transform joint)
        {
            var q = joint.rotation;
            return joint.gameObject.activeInHierarchy && joint.position.sqrMagnitude < 1e6f
                && Abs(Quaternion.Dot(q, q) - 1f) < .001f;
        }

        void Arm(int side, Vector3 target, Quaternion palm, bool linked)
        {
            var a = knight.arms[side];
            bool right = side == 1;
            var shoulder = a.upper.position;
            var elbow = a.lower.position;
            var wrist = a.tip.position;
            var centre = a.tip.TransformPoint(inset);
            Expect(Valid(a.upper) && Valid(a.lower) && Valid(a.tip), right ? "right-joints" : "left-joints");
            Measure(ref sleeve, Abs(Vector3.Distance(shoulder, elbow) - a.a), .001f, "upper-length");
            Measure(ref sleeve, Abs(Vector3.Distance(elbow, wrist) - a.b), .001f, "lower-length");
            Measure(ref hinge, Vector3.Distance(elbow, a.bend), .001f, "elbow-cache");
            Measure(ref hinge, Vector3.Distance(centre, a.end), .001f, "hand-cache");
            Measure(ref hinge, Vector3.Distance(centre, right ? knight.rightGrip : knight.leftGrip), .001f, "grip-cache");
            Measure(ref palmAngle, RotationError(a.tip.rotation, palm), AngleTolerance, "wrist-rotation");
            if (right) Measure(ref rightError, Vector3.Distance(centre, target), PositionTolerance, "right-controller");
            else Measure(ref leftError, Vector3.Distance(centre, target), PositionTolerance, "left-target");
            float reach = Vector3.Distance(shoulder, wrist);
            Measure(ref span, reach, a.a + a.b + .001f, "overextended");
            Expect(reach >= Abs(a.a - a.b) - .001f, "folded");
            if (pass == Pass.Reach && right && reach > .60f &&
                Vector3.Distance(knight.Eye, centre) > .70f) extended++;
            if (linked) Measure(ref elbowStep, Vector3.Distance(oldElbow[side], elbow), .12f, "elbow-jump");
            oldElbow[side] = elbow;
        }

        void Sample(float t, float dt, bool linked)
        {
            frame++;
            float x = 2f * PI * t, s = Sin(x), c = Cos(x);
            bool aiming = pass == Pass.Aim;
            bool held = pass != Pass.Release;
            // Drop and immediately retake the off-hand grip during the sweep.
            bool second = pass == Pass.Support && (t <= .45f || t >= .61f);
            // Keep the grip button down briefly across release. The free
            // weapon must still belong to flight, and the gun to the left hand.
            bool support = second || (!held && t < .23f);
            var torso = basis * Quaternion.Euler(0, aiming ? 32f : 38f * s, 0);
            var head = origin + basis * new Vector3(.089f * s, 1.66f + .034f * c - .19f * s * s, .12f * c);
            var headRot = torso * Quaternion.Euler(-16f * c, 0, 7f * s);
            var right = head + torso * new Vector3(.254f + .13f * s, -.32f + .111f * c, .368f - .11f * c);
            var rightRot = torso * Quaternion.Euler(34f + 32f * c, 52f * s, 46f * Sin(2f * x));
            var left = head + torso * new Vector3(-.25f + .064f * c, -.34f - .078f * s, .333f + .083f * s);
            var leftRot = torso * Quaternion.Euler(23f * s, -13f, -39f * c);
            var leftAim = torso * Quaternion.Euler(-22f * c, -37f * s, 18f * c);

            if (aiming) {
                // Hold the left grip still and steer the separate OpenXR aim ray.
                left = origin + basis * new Vector3(-.24f, 1.36f, .43f);
                leftRot = basis * Quaternion.Euler(-8, -12, 27);
            }
            if (pass == Pass.Reach) {
                float u = .5f - .5f * c;
                right = head + torso * new Vector3(.21f, -.15f - .09f * u, .185f + .56f * u);
                left = head + torso * new Vector3(-.216f, -.248f, .71f - .47f * u);
            }
            if (pass == Pass.Guard) {
                float block = .5f - .5f * c;
                var rest = new Vector3(.26f, -.33f, .35f);
                var raised = new Vector3(.046f, -.10f, .054f);
                right = head + torso * Vector3.Lerp(rest, raised, block);
                rightRot = torso * Quaternion.Euler(55f, 0, 0);
            }

            // The hilt is mounted 55 degrees up from the tracked grip. Rear
            // binding position is defined by the metalwork, not hand separation.
            var blade = rightRot * Quaternion.Euler(-55, 0, 0);
            var rear = right - blade * Vector3.forward * Arsenal.SecondGrip;
            float roll = 46f * s;
            if (pass == Pass.Support) {
                right = head + torso * new Vector3(.084f + .074f * s, -.27f + .093f * c, .46f + .044f * c);
                rear = right - blade * Vector3.forward * Arsenal.SecondGrip;
                left = rear + torso * new Vector3(.016f * c, .012f * s, -.014f);
                leftRot = blade * Quaternion.Euler(0, 0, roll);
                supportOffset = Max(supportOffset, Vector3.Distance(left, rear));
            }

            h.held = held;
            h.act = !held ? Act.Reach : pass == Pass.Catch ? Act.Catch :
                    pass == Pass.Guard ? Act.Guard : Act.Rest;
            h.forward = torso * Vector3.forward;
            var freePos = origin + basis * new Vector3(.34f * s, 1.48f + .43f * Sin(PI * t), 2f + 2.8f * t);
            var freeRot = basis * Quaternion.Euler(21f * s, 33f * c, 390f * t);
            if (!held) knight.sword.SetPositionAndRotation(freePos, freeRot);

            knight.VrPose(h, head, headRot, right, rightRot, left, leftRot, leftAim, support, dt);

            Expect(Valid(knight.head) && Valid(knight.sword) && Valid(knight.gun) && Valid(barrel), "pose-finite");
            Measure(ref headError, Vector3.Distance(knight.Eye, head), PositionTolerance, "head-position");
            Expect(RotationError(knight.head.rotation, headRot) <= AngleTolerance, "head-angle");
            Expect(Vector3.Distance(knight.Pos, origin) < .0001f && RotationError(knight.root.rotation, basis) <= AngleTolerance, "player-moved");

            Expect(visor.forceRenderingOff && breast.forceRenderingOff, "first-person-plates");
            Expect(!leftGlove.forceRenderingOff && !rightGlove.forceRenderingOff, "hidden-glove");
            if (pass == Pass.Guard) {
                float wristToEye = Vector3.Distance(head, knight.arms[1].tip.position);
                if (wristToEye < .106f) {
                    nearEye++;
                    Expect(rightSleeve.forceRenderingOff, "plate-in-eye");
                }
                if (wristToEye > .36f) {
                    clearEye++;
                    Expect(!rightSleeve.forceRenderingOff, "plate-still-hidden");
                }
            }

            Arm(1, right, blade * Quaternion.Euler(0, 0, -23), linked);
            var leftPalm = second ? blade * Quaternion.Euler(0, 0, 25f + Clamp(roll, -32f, 32f))
                                  : leftAim * Quaternion.Euler(-43, 0, -18);
            Arm(0, second ? rear : left, leftPalm, linked && second == wasPaired);
            Measure(ref binding, Vector3.Distance(socket.position, right), PositionTolerance, "hilt-controller");
            Measure(ref swordAngle, RotationError(socket.rotation, blade), AngleTolerance, "hilt-orientation");
            Measure(ref swordAngle, RotationError(knight.bladeAngle, blade), AngleTolerance, "catch-orientation");
            if (held) {
                if (!wasHeld) caught++;
                Measure(ref swordPosition, Vector3.Distance(knight.sword.position, right), PositionTolerance, "sword-grip");
                Measure(ref swordAngle, RotationError(knight.sword.rotation, blade), AngleTolerance, "sword-angle");
                Measure(ref tip, Vector3.Distance(knight.Tip, right + blade * Vector3.forward * Arsenal.Tip), .003f, "tip");
            }
            else {
                released++;
                Measure(ref drift, Vector3.Distance(knight.sword.position, freePos), .0001f, "free-position");
                Measure(ref spin, RotationError(knight.sword.rotation, freeRot), AngleTolerance, "free-angle");
            }
            if (second) {
                paired++;
                var rearSocket = knight.sword.TransformPoint(Vector3.back * Arsenal.SecondGrip);
                Measure(ref binding, Vector3.Distance(knight.arms[0].tip.TransformPoint(inset), rearSocket), PositionTolerance, "rear-grip");
                Measure(ref stowed, Vector3.Distance(knight.gun.position, holster.position), PositionTolerance, "holster");
                Expect(RotationError(knight.gun.rotation, holster.rotation) <= AngleTolerance, "holster-angle");
            }
            else {
                if (held) single++;
                if (held && wasPaired) unbraced++;
                Measure(ref gunPosition, Vector3.Distance(knight.gun.position, left), PositionTolerance, "gun-grip");
                Measure(ref aim, RotationError(knight.gun.rotation, leftAim), AngleTolerance, "gun-frame");
                Measure(ref bore, Vector3.Angle(barrel.forward, leftAim * Vector3.forward), AngleTolerance, "barrel-direction");
                // The bore centre is 89 mm above the grip. Aiming from the grip
                // to the muzzle incorrectly bakes in an upward pitch.
                var expectedMuzzle = left + leftAim * new Vector3(0, .089f, .694f);
                Measure(ref muzzle, Vector3.Distance(knight.Muzzle, expectedMuzzle), .002f, "muzzle-position");
            }
            wasHeld = held;
            wasPaired = second;
            if (dt == 0f) late++;
        }

        static string LogPart(FormattableString text) => FormattableString.Invariant(text);

        public bool Run()
        {
            if (!socket || !holster || !barrel) {
                Debug.Log("AUDIT VR HANDS ok=False reason=missing-socket-or-barrel");
                return false;
            }
            if (!visor || !breast || !rightSleeve || !leftGlove || !rightGlove) {
                Debug.Log("AUDIT VR HANDS ok=False reason=missing-armour-renderer");
                return false;
            }
            foreach (int rate in new[] {72, 90, 120}) {
                hz = rate;
                foreach (Pass track in Enum.GetValues(typeof(Pass))) {
                    pass = track;
                    int count = track == Pass.Catch ? 8 : rate;
                    for (int i = 0; i <= count; i++) {
                        // Each pass starts independently, so don't include a
                        // discontinuous change of fixture in the elbow metric.
                        Sample((float)i / rate, 1f / rate, i != 0);
                        if (i % 9 == 4 && i < count) Sample((i + .39f) / rate, 0, true);
                    }
                }
            }
            Expect(single > 0 && paired > 0 && released > 0 && caught == 3 && late > 0 &&
                   extended > 0 && unbraced == 3 && nearEye > 0 && clearEye > 0 &&
                   supportOffset > .015f, "coverage");
            Debug.Log(LogPart($"AUDIT VR JOINTS headMM={headError * 1000:F3} rightMM={rightError * 1000:F3} leftMM={leftError * 1000:F3}") +
                      LogPart($" handDeg={palmAngle:F3} jointsMM={hinge * 1000:F3} linksMM={sleeve * 1000:F3}") +
                      LogPart($" reachM={span:F3} elbowStepMM={elbowStep * 1000:F2} supportOffsetMM={supportOffset * 1000:F2}"));
            Debug.Log(LogPart($"AUDIT VR PROPS bindingMM={binding * 1000:F3} swordMM={swordPosition * 1000:F3}") +
                      LogPart($" swordDeg={swordAngle:F3} tipMM={tip * 1000:F3} gunMM={gunPosition * 1000:F3}") +
                      LogPart($" gunDeg={aim:F3} barrelDeg={bore:F3} muzzleMM={muzzle * 1000:F3}") +
                      LogPart($" holsterMM={stowed * 1000:F3} freeMM={drift * 1000:F4} freeDeg={spin:F3}"));
            Debug.Log($"AUDIT VR HANDS ok={errors == 0} samples={frame} checks={checks} errors={errors} first={firstFailure ?? "none"} " +
                      $"hz=72/90/120 single={single} paired={paired} unbrace={unbraced} release={released} catch={caught} " +
                      $"late={late} extended={extended} eyeNear={nearEye} eyeClear={clearEye}");
            return errors == 0;
        }
    }
}
