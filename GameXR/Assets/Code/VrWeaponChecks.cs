using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // Synchronous probe for a fresh play session. No headset, AI or scheduler ticks.
    bool VrWeaponChecks()
    {
        if (mode != Mode.Play || knight == null || !knight.sword || !hand || hp <= 0 || won || finishing)
        {
            Debug.Log("AUDIT VR WEAPON ok=False reason=requires-live-knight");
            return false;
        }
        Walker target = walkers.Find(w => !w.live && !w.visible && WoundLedger.Contacts(w.rig) == 0);
        if (target == null)
        {
            Debug.Log("AUDIT VR WEAPON ok=False reason=no-free-walker");
            return false;
        }

        const int hz = 90, half = 12;
        const float dt = 1f / hz;
        var hero = (knight.root.position, knight.root.rotation);
        var sword = (knight.sword.localPosition, knight.sword.localRotation);
        var actor = (target.root.position, target.root.rotation, target.health, target.spawn, target.knock, target.hurt);
        var controls = (VrActive, vr.tracked, vr.hasRight, vr.justTurned, vrSupport,
                        vrRight, vrRightRot, vr.right, vr.rightRot);
        var combat = (h, zones, slashes, hits, hp, bhp, kills, bladeWounds, wrath, engaged, raging);
        var history = (vrCutHilt, vrCutTip, vrLocalHilt, vrLocalTip, vrCutLead, vrCutDirection,
                       vrCutReady, vrCutMoving, vrCutSupport, vrCutRest, vrCutAdvance, vrCutZones);
        var bodies = vrCutBodies.ToArray();
        var contacts = vrCutHits.ToArray();
        var scars = strikes.ToArray();
        var film = (Vector4[])bladeFilm.Clone();
        var effects = (plateFilm, filmWet, changedFilm, points, nextNote, feedback,
                       hitStop, shake, camKick, Fresco.impact, Random.state);
        var taps = (TouchTap[])touchTaps.Clone();
        var touch = (touchPending, touchFrame, touchShotStep);

        bool ok = true;
        int frames = 0, checks = 0;
        Vector3 grip = O;
        Zone chest = null;
        int Marks() => WoundLedger.Contacts(target.rig);
        void Check(bool condition, string reason)
        {
            ++checks;
            if (condition) return;
            ok = false;
            Debug.Log($"AUDIT VR WEAPON fail={reason} frame={frames} life={target.health:F2} contacts={Marks()}");
        }

        // Reproduce VrPose's grip-to-blade correction on the actual sword. Leave
        // the avatar's IK untouched. A moving origin can move the displayed
        // sword even when the controller has not moved in tracking space.
        float Sample(float u, bool active = true, bool headset = true, bool right = true,
                     bool movingOrigin = false, float seconds = dt)
        {
            vr.tracked = headset;
            vr.hasRight = right;
            vrRight = grip + X(.20f * u);
            vrRightRot = Q(0, 32 * u) * Q(55);
            vr.right = (movingOrigin ? grip : vrRight) - Me;
            vr.rightRot = movingOrigin ? Q(55) : vrRightRot;
            knight.sword.SetPositionAndRotation(vrRight, vrRightRot * Q(-55));
            VrMelee(seconds, active);
            ++frames;
            return Vector3.Distance(Nearest(vrRight, knight.Tip, chest.point), chest.point) - chest.radius;
        }

        // Lose exactly one device mid-stroke. Move through the target while
        // blind, then reacquire inside it. Neither event may connect the gap.
        float DropTracking(bool loseHead)
        {
            string label = loseHead ? "head" : "right";
            float before = target.health;
            int count = Marks();
            Sample(-1, false);
            Sample(-1);
            for (int i = 1; i <= 6; ++i) Sample(-1 + .55f * i / 6);
            Check(vrCutMoving && target.health == before, label + "-lead");
            for (int i = 1; i <= 6; ++i)
                Sample(-.45f * (1 - i / 6f), headset: !loseHead, right: loseHead);
            Check(!vrCutReady && !vrCutMoving, label + "-not-disabled");
            Sample(0);
            Check(vrCutReady && !vrCutMoving && target.health == before && Marks() == count,
                  label + "-phantom-hit");
            return before - target.health;
        }

        try
        {
            VrActive = true;
            vr.justTurned = vrSupport = raging = false;
            h = new Performance { act = Act.Rest, held = true, forward = F, shots = shots };
            points = new ScoreNote[points.Length];
            vrCutBodies.Clear();
            vrCutHits.Clear();
            vrCutZones = new PreviousZone[4];
            knight.root.SetPositionAndRotation(V(0, 0, -12), I);
            float length = Vector3.Distance(knight.sword.position, knight.Tip);
            float reach = Min(2f, .75f * length);
            target.Spawn(Me + F * (reach + .45f), Me);
            target.health = 2500; // Keep one life through all strikes and reversals.
            target.spawn = 1;
            target.Pose(0);
            zones = new List<Zone>();
            foreach (Zone z in target.flesh)
            {
                if (z.part != Part.Torso) continue;
                z.Refresh();
                zones.Add(z);
                if (chest == null || z.point.y > chest.point.y) chest = z;
            }
            if (chest == null || !chest.alive)
            {
                Debug.Log("AUDIT VR WEAPON ok=False reason=no-live-torso");
                return false;
            }
            grip = chest.point - F * reach;
            Physics.SyncTransforms();
            Check(!Physics.Linecast(grip, chest.point, StageMask, QueryTriggerInteraction.Ignore), "blocked-lane");

            float life = target.health;
            float lostRight = DropTracking(false);
            float lostHead = DropTracking(true);
            Sample(-1, false);
            for (int i = -half; i <= half; ++i) Sample(i / (float)half, movingOrigin: true);
            float originDamage = life - target.health;
            Check(originDamage == 0 && Marks() == 0, "locomotion-cut");

            // The hilt moves 40 cm while the edge turns 64 degrees. Stop with
            // the blade inside the chest, then flex the wrist without exiting.
            Sample(-1, false);
            float startGap = Sample(-1);
            for (int i = 1; i < half; ++i) Sample(-1 + i / (float)half);
            float middleGap = Sample(0);
            float first = target.health;
            Check(startGap > .10f && middleGap < 0, "bad-path");
            Check(target.live && first < life && Marks() == 1, "first-hit");
            for (int i = 0; i < 12; ++i) Sample(0);
            for (int i = 0; i < 8; ++i) Sample((i & 1) == 0 ? -.08f : .08f);
            for (int i = 1; i <= half; ++i) Sample(i / (float)half);
            float repeat = first - target.health;
            Check(repeat == 0 && Marks() == 1, "duplicate-hit");

            // A real backhand after clearing the body must be able to hit again.
            for (int i = 0; i < 12; ++i) Sample(1);
            for (int i = half - 1; i >= -half; --i) Sample(i / (float)half);
            float second = target.health;
            Check(target.live && first > second && Marks() == 2, "backhand");

            // Both sampled edges miss, but the swept blade crosses the torso.
            for (int i = 0; i < 12; ++i) Sample(-1);
            float gapA = Sample(-.5f, seconds: .04f);
            Check(gapA > .08f && target.health == second, "early-contact");
            float gapB = Sample(.5f, seconds: .04f);
            Check(gapB > .08f && target.health < second && Marks() == 3, "missed-sweep");
            Check(hp == combat.hp && bhp == combat.bhp && target.live, "other-body");
            Check(bladeWounds - combat.bladeWounds == 3, "damage-events");

            Debug.Log($"AUDIT VR WEAPON ok={ok} hz={hz} frames={frames} checks={checks} length={length:F3} " +
                      $"life={life:F1}->{target.health:F1} first={life-first:F2} repeat={repeat:F2} " +
                      $"backhand={first-second:F2} sweep={second-target.health:F2} gaps={gapA:F3}/{gapB:F3} " +
                      $"lostRight={lostRight:F2} lostHead={lostHead:F2} origin={originDamage:F2} contacts={Marks()} events={bladeWounds-combat.bladeWounds}");
            return ok;
        }
        catch (System.Exception ex)
        {
            Debug.Log($"AUDIT VR WEAPON ok=False frame={frames} exception={ex}");
            return false;
        }
        finally
        {
            target.live = false;
            target.root.gameObject.SetActive(false);
            WoundLedger.Clear(target.rig);
            (target.root.position, target.root.rotation, target.health, target.spawn, target.knock, target.hurt) = actor;
            (knight.root.position, knight.root.rotation) = hero;
            (knight.sword.localPosition, knight.sword.localRotation) = sword;
            (VrActive, vr.tracked, vr.hasRight, vr.justTurned, vrSupport,
             vrRight, vrRightRot, vr.right, vr.rightRot) = controls;
            (h, zones, slashes, hits, hp, bhp, kills, bladeWounds, wrath, engaged, raging) = combat;
            (vrCutHilt, vrCutTip, vrLocalHilt, vrLocalTip, vrCutLead, vrCutDirection,
             vrCutReady, vrCutMoving, vrCutSupport, vrCutRest, vrCutAdvance, vrCutZones) = history;
            vrCutBodies.Clear(); vrCutBodies.AddRange(bodies);
            vrCutHits.Clear(); vrCutHits.AddRange(contacts);
            strikes.Clear(); strikes.AddRange(scars);
            film.CopyTo(bladeFilm, 0);
            (plateFilm, filmWet, changedFilm, points, nextNote, feedback,
             hitStop, shake, camKick, Fresco.impact, Random.state) = effects;
            taps.CopyTo(touchTaps, 0);
            (touchPending, touchFrame, touchShotStep) = touch;
            RefreshZones();
            Physics.SyncTransforms();
        }
    }
}
