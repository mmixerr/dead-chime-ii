using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class Chime
{
    // Fresh Play probe. The game owns health, Down, the finisher hit and victory.
    // No preset, chapter selection, death callback or menu confirmation here.
    bool VrChapterCheck()
    {
        const float dt = 1f / 72;
        const int approachLimit = 432, hitLimit = 96, finishLimit = 1200;
        int level = Chapter.Level, variant = Chapter.Variant, number = Chapter.Number;
        int expectedCrowns = Chapter.Crowns | (1 << (number - 1));
        var scene = SceneManager.GetActiveScene();
        int frames = 0, strikes = 0;
        float startHP = bhp;
        string phase = "setup";
        bool Fail(string reason)
        {
            Debug.Log($"AUDIT VR CHAPTER ok=False level={level} stage={phase} reason={reason} frames={frames} blows={strikes} hp={hp:F1} bossHP={bhp:F1} range={Range:F2} mode={mode} hunt={m.act} act={act} ready={executeReady} finishing={finishing} landed={executionLanded} won={won}");
            return false;
        }
        bool Step()
        {
            VrAdvance(dt);
            frames++;
            return Chapter.Level == level && Chapter.Variant == variant && SceneManager.GetActiveScene() == scene &&
                   !changing && !crossing && hp > 0 && (mode == Mode.Play || mode == Mode.Won);
        }

        if (!test || !VrActive || mode != Mode.Play || !hand || hp <= 0 || !(bhp > 0) ||
            won || finishing || executeReady || condemned != null || changing || crossing ||
            !vr.tracked || !vr.hasRight || !vr.hasLeft || vrLost || vrSuspended)
            return Fail("requires-fresh-vr-play");

        try {
            phase = "approach";
            VrReviewPose();
            vr.holdA = vr.holdB = vr.holdX = vr.holdY = false;
            vr.lTrigger = vr.rTrigger = vr.lGrip = vr.rGrip = 0;
            float initialRange = Range;
            for (int i = 0; i < approachLimit && Range > 3.95f; i++) {
                // Invert the heading used by Handle for the left stick.
                var local = Quaternion.Euler(0, -VrHeading(vrHeadRot), 0) * (Boss - Me);
                vr.move = new Vector2(local.x, local.z).normalized;
                vr.lClick = !vrSprint;
                if (!Step()) return Fail("movement");
                vr.lClick = false;
            }
            vr.move = Vector2.zero;
            if (!(Range < 5.3f) || !hand || mode != Mode.Play) return Fail("out-of-reach");
            Debug.Log($"AUDIT VR CHAPTER stage=approach ok=True level={level} rig={beast.rig.id} range={initialRange:F2}->{Range:F2} frames={frames}");

            phase = "damage";
            // The high end of a one-handed VR swing. Deal applies the current
            // chapter's armour, hit reactions, wounds and execution threshold.
            int beforeContacts = WoundLedger.Contacts(beast.rig);
            for (int i = 0; i < hitLimit && !executeReady; i++) {
                if (won || mode != Mode.Play || !chestZone.alive) return Fail("invalid-target");
                chestZone.Refresh();
                var toward = (Me + Vector3.up * 1.36f - chestZone.point).normalized;
                var point = chestZone.point + toward * chestZone.radius;
                var edge = (knight.Right * ((i & 1) == 0 ? 1f : -1f) - Vector3.up * .32f).normalized;
                float prior = bhp;
                Deal(chestZone, point, edge, 155f, Damage.Heavy);
                strikes++;
                if (!(bhp > 0 && bhp < prior) || won) return Fail("damage-path");
                if (!executeReady && !Step()) return Fail("combat");
            }
            int contacts = WoundLedger.Contacts(beast.rig) - beforeContacts;
            if (strikes == 0 || contacts < strikes || !executeReady || m.act != Hunt.Down ||
                !hand || !engaged || finishing || won || !(Range < 5.3f)) return Fail("no-opening");
            Debug.Log($"AUDIT VR CHAPTER stage=down ok=True level={level} bossHP={startHP:F1}->{bhp:F1} blows={strikes} contacts={contacts} range={Range:F2}");

            phase = "button";
            int beforeHit = hits;
            int pressed = frames;
            // Deliver one A edge through VrCommand, then release before any
            // possible result-menu frame. Handle may queue it during descent.
            vr.a = vr.holdA = true;
            bool advanced = Step();
            vr.a = vr.holdA = false;
            if (!advanced || (!finishing && finishPending <= 0)) return Fail("a-not-consumed");

            phase = "execution";
            int began = -1, landed = -1;
            for (int i = 0; i < finishLimit; i++) {
                if (finishing && act == Act.Finisher && condemned == null && began < 0) began = frames;
                if (won && landed < 0) {
                    if (began < 0 || !executionLanded || mode != Mode.Won || bhp != 0 ||
                        m.act != Hunt.Die || hits != beforeHit + 1) return Fail("missing-execution-hit");
                    landed = frames;
                    phase = "recovery";
                }
                if (landed >= 0 && !finishing && act != Act.Finisher && m.u >= .999f && vrReveal >= .999f) break;
                if (!Step()) return Fail("interrupted");
            }
            if (landed < 0 || !won || mode != Mode.Won || bhp != 0 || m.act != Hunt.Die ||
                !(m.u >= .999f) || !executionLanded || finishing || act == Act.Finisher || executeReady ||
                !(vrReveal >= .999f) || hits != beforeHit + 1 || Chapter.Level != level)
                return Fail("incomplete-victory");

            if (!Chapter.Cleared(level, variant) || Chapter.Crowns != expectedCrowns) return Fail("crown-record");
            Debug.Log($"AUDIT VR CHAPTER ok=True level={level} variant={variant} number={number} crowns={Chapter.Crowns} rig={beast.rig.id} blows={strikes} bossHP={bhp:F0} playerHP={hp:F1} A={pressed} start={began} impact={landed} frames={frames} death={m.u:F3} result={vrReveal:F3} mode={mode} open={Chapter.MaxLevel}");
            return true;
        } catch (Exception ex) {
            return Fail(ex.ToString());
        } finally {
            vr.move = Vector2.zero;
            vr.lClick = vr.a = vr.holdA = false;
        }
    }
}
