using System;
using UnityEngine;

public sealed partial class Chime
{
    const int OrderSize = 12;

    Walker OrderMember(int id)
    {
        foreach (var w in walkers) if (w.id == id) return w;
        return null;
    }

    // One opponent at a time leaves every approach lane open. Drive the same
    // fixed-step movement, attack gating, death and retirement as the arena.
    bool VrOrderCheck()
    {
        if (mode != Mode.Play || finishing || hp <= 0 || walkers.Count != OrderSize ||
            poseDebt.Length < OrderSize || Walker.OrderNames.Length != OrderSize) {
            Debug.Log($"AUDIT VR ORDER ok=False stage=setup mode={mode} pool={walkers.Count} debt={poseDebt.Length} roles={Walker.OrderNames.Length}");
            return false;
        }
        foreach (var w in walkers) {
            if (w.live || w.visible || WoundLedger.Contacts(w.rig) != 0) {
                Debug.Log($"AUDIT VR ORDER ok=False stage=setup occupied={w.id}");
                return false;
            }
        }

        const float dt = 1f / 60;
        var state = (hp, wrath, kills, hitStop, feedback, camKick, shake, bladeWounds, pelletWounds, numbers);
        var clockState = (nextWave, walkerBeat, Fresco.impact, Fresco.waveIndex);
        var debt = (float[])poseDebt.Clone();
        var feet = (Vector4[])Fresco.feet.Clone();
        var waves = (Vector4[])Fresco.waves.Clone();
        var random = UnityEngine.Random.state;
        int spawned = 0, moved = 0, attacks = 0, dead = 0, pooled = 0, reused = 0;
        int frames = 0, passed = 0;
        float metres = 0;
        try {
            numbers = false;
            nextWave = 1000; // The audit schedules its own entries.
            walkerBeat = 0;
            for (int id = 0; id < OrderSize; id++) {
                var w = OrderMember(id);
                string expected = id % 3 == 0 ? "monk" : id % 3 == 1 ? "cantor" : "guard";
                if (w == null || w.Role != id || w.rig.id != expected || w.root.name != Walker.OrderNames[id]) {
                    Debug.Log($"AUDIT VR ORDER ok=False stage=roster id={id} expected={expected} actual={w?.rig.id}");
                    continue;
                }
                string step = "spawn";
                try {
                    Vector3 start = Me + new Vector3((id % 3 - 1) * .48f, 0, 3.65f);
                    Raise(w, start);
                    var torso = w.flesh.Find(z => z.part == Part.Torso && z.parent == w.chest);
                    float health = w.health;
                    bool fresh = w.live && w.visible && health > 0 && w.attack < 0 && torso != null &&
                        torso.alive && torso.mob == w && Vector3.Distance(w.Pos, start) < .001f;
                    if (fresh) spawned++;

                    step = "approach";
                    float run = 0, wait = 0;
                    bool finite = true;
                    for (int frame = 0; frame < 600 && w.live; frame++) {
                        Walkers(dt);
                        frames++;
                        wait += dt;
                        run = Mathf.Max(run, w.run);
                        finite &= w.Pos.sqrMagnitude < float.PositiveInfinity &&
                                  w.chest.position.sqrMagnitude < float.PositiveInfinity;
                        if (!finite || w.attack >= .23f * w.Contact) break;
                    }
                    float distance = Vector3.Distance(start, w.Pos);
                    bool walked = finite && distance > .6f && run > .1f && w.spawn >= .99f;
                    bool swung = w.live && w.attack > 0 && w.attack < w.Contact && w.Contact > 0;
                    if (walked) { moved++; metres += distance; }
                    if (swung) attacks++;

                    step = "death";
                    if (torso == null || !finite) throw new InvalidOperationException("Invalid torso or position");
                    torso.Refresh();
                    var dir = (w.Pos - Me).normalized;
                    int beforeKills = kills;
                    DamageWalker(w, torso, torso.point - dir * torso.radius, dir, health + 1, Damage.Fist);
                    bool killed = !w.live && w.visible && w.health <= 0 && w.attack < 0 &&
                        kills == beforeKills + 1 && WoundLedger.Contacts(w.rig) == 1;
                    if (killed) dead++;

                    step = "retire";
                    bool settled = false, sinking = false;
                    for (int frame = 0; frame < 540 && w.visible && !w.live; frame++) {
                        Walkers(dt);
                        frames++;
                        settled |= w.damaged && w.fall >= w.landAt;
                        sinking |= w.visible && w.fade > 0;
                    }
                    float age = w.fall;
                    bool retired = settled && sinking && !w.live && !w.visible && !torso.alive &&
                        age >= w.RetireAt && age < w.RetireAt + dt + .001f &&
                        (6 + id >= Fresco.feet.Length || Fresco.feet[6 + id].sqrMagnitude < .000001f);
                    if (retired) pooled++;

                    step = "reuse";
                    var rig = w.rig;
                    if (retired) Raise(w, start);
                    bool clean = retired && OrderMember(id) == w && w.rig == rig && w.live && w.visible &&
                        torso.alive && w.health == health && w.attack < 0 && w.fall == 0 && w.fade == 0 &&
                        !w.damaged && !w.sever && !w.Bisected && !w.crawl && w.lost == 0 &&
                        WoundLedger.Contacts(rig) == 0 && WoundLedger.Count(rig) == 0;
                    if (clean) reused++;
                    bool ok = fresh && walked && swung && killed && retired && clean;
                    if (ok) passed++;
                    Debug.Log($"AUDIT VR ORDER id={id} role={w.OrderName} rig={rig.id} ok={ok} spawn={fresh} hp={health:F0} moved={walked} metres={distance:F2} attack={swung} approachS={wait:F2} death={killed} retire={retired} fallS={age:F2} reuse={clean}");
                } catch (Exception ex) {
                    Debug.Log($"AUDIT VR ORDER ok=False id={id} stage={step} error={ex}");
                } finally {
                    WoundLedger.Clear(w.rig);
                    w.live = false;
                    w.root.gameObject.SetActive(false);
                    w.Passes(0);
                }
            }
        } finally {
            (hp, wrath, kills, hitStop, feedback, camKick, shake, bladeWounds, pelletWounds, numbers) = state;
            (nextWave, walkerBeat, Fresco.impact, Fresco.waveIndex) = clockState;
            Array.Copy(debt, poseDebt, debt.Length);
            Array.Copy(feet, Fresco.feet, feet.Length);
            Array.Copy(waves, Fresco.waves, waves.Length);
            UnityEngine.Random.state = random;
            RefreshZones();
        }
        Debug.Log($"AUDIT VR ORDER ok={passed == OrderSize} passed={passed}/{OrderSize} spawn={spawned} move={moved} attack={attacks} death={dead} pool={pooled} reuse={reused} metres={metres:F2} steps={frames} simS={frames*dt:F2}");
        return passed == OrderSize;
    }

    // Four consecutive trios from the roster. Render immediately in a fresh
    // chapter-one scene, before the next tracking or simulation update.
    void VrOrderShot(int group)
    {
        if ((uint)group >= 4 || mode != Mode.Play) {
            Debug.LogError($"AUDIT VR RANK invalid group={group} mode={mode}");
            return;
        }
        uiVisible = vrHud = false;
        if (vrGuide) vrGuide.enabled = false;
        if (vrBore) vrBore.enabled = false;
        knight.root.gameObject.SetActive(false);
        knight.sword.gameObject.SetActive(false);
        knight.gun.gameObject.SetActive(false);
        beast.root.gameObject.SetActive(false);
        foreach (var actor in walkers) {
            actor.live = false;
            actor.root.gameObject.SetActive(false);
        }
        Array.Clear(Fresco.feet, 0, Fresco.feet.Length);

        const float row = -3.8f;
        Vector3 lens = new Vector3(0, 1.12f, row - 5.85f);
        float top = 2.24f, width = 2.15f;
        int extras = 0;
        for (int i = 0; i < 3; i++) {
            var w = OrderMember(group * 3 + i);
            if (w == null) {
                Debug.LogError($"AUDIT VR RANK missing id={group*3+i}");
                return;
            }
            int side = i - 1;
            var at = new Vector3(side * 1.48f, 0, row + (i == 1 ? -.23f : .08f));
            var face = new Vector3(-side * .26f, 0, lens.z);
            w.Spawn(at, face);
            w.Passes(0);
            w.spawn = 1;
            w.life = .39f + .22f * i;
            w.step = .18f + .31f * i;
            w.run = i == 1 ? .13f : .32f;
            w.BeginStrike();
            w.attack = w.Contact * (i == 0 ? .24f : i == 1 ? .16f : .29f);
            w.Pose(.14f);
            foreach (var z in w.flesh) z.Refresh();
            top = Mathf.Max(top, w.skull.position.y + .34f);
            // The authored body bounds include a large motion envelope.
            // Use the actual added headgear and weapons to extend the frame.
            foreach (var r in w.root.GetComponentsInChildren<MeshRenderer>()) {
                if (!r.enabled || r.forceRenderingOff || Array.IndexOf(w.rig.renderers, r) >= 0) continue;
                var b = r.bounds;
                top = Mathf.Max(top, b.max.y);
                width = Mathf.Max(width, Mathf.Abs(b.center.x) + b.extents.x);
                extras++;
            }
        }

        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float halfHeight = Mathf.Max(.5f * top + .17f, (width + .18f) / aspect);
        var aim = new Vector3(0, top * .5f, row);
        eye.transform.SetPositionAndRotation(lens, Quaternion.LookRotation(aim - lens, Vector3.up));
        eye.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(halfHeight / (row - lens.z - .64f));

        // Atelier shades from Fresco's light slots. Amber across the faces,
        // cool fill from camera right and a high rear accent on the silhouettes.
        Fresco.still = true;
        Fresco.dark = Fresco.impact = Fresco.injury = Fresco.blur = 0;
        Fresco.player = lens;
        Fresco.boss = aim;
        Fresco.edgelight = Fresco.flame = Vector4.zero;
        Fresco.torch = new Vector4(-1.72f, 2.85f, row - 2.52f, 16.8f);
        Fresco.fireball = new Vector4(2.23f, 2.11f, row - 2.38f, 10.1f);
        Fresco.fireColor = new Color(.42f, .68f, 1f);
        Fresco.fires[0] = new Vector4(.37f, 3.24f, row + 1.49f, 19.2f);
        Debug.Log($"AUDIT VR RANK group={group} ids={group*3}..{group*3+2} extras={extras} height={top:F2} width={width*2:F2} fov={eye.fieldOfView:F1}");
    }
}
