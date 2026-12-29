using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class Chime
{
    // Single-frame portrait for the current arena and equipped variant.
    // The caller renders immediately, before tracking updates the eye again.
    void CrownShot()
    {
        int level = Chapter.Level, variant = Chapter.Variant;
        bool cantor = level == 1, frost = level == 2;
        uiVisible = vrHud = false;
        if (vrGuide) vrGuide.enabled = false;
        if (vrBore) vrBore.enabled = false;
        knight.root.gameObject.SetActive(false);
        knight.sword.gameObject.SetActive(false);
        knight.gun.gameObject.SetActive(false);
        foreach (var w in walkers) w.root.gameObject.SetActive(false);
        Array.Clear(Fresco.feet, 0, Fresco.feet.Length);

        // Keep the lens over the open aisle. Turn the model slightly so the
        // paired blades, wings and shoulder ornaments have separate silhouettes.
        float side = (variant & 1) == 0 ? 1f : -1f;
        float yaw = side * (cantor ? 9f : frost ? 13f : 22f);
        var origin = new Vector3(0, 0, cantor ? 1.65f : frost ? .9f : 1.35f);
        beast.root.gameObject.SetActive(true);
        beast.root.SetPositionAndRotation(origin, Quaternion.Euler(0, 180f - yaw, 0));
        var pose = new BeastPose { act = Hunt.Howl, side = side, fury = .24f };
        beast.ChangePose(m.act, pose.act, m.u);
        float hold = cantor ? .235f : frost ? .253f : .284f;
        for (int i = 1; i <= 16; i++) {
            pose.u = hold * i / 16f;
            beast.Animate(pose, 1f / 60);
        }
        RefreshZones();

        // For each camera-space point the projected horizontal bound is
        // |x - centreX| <= tanX * (z + distance). Intersect both half-planes
        // per axis to find the nearest camera enclosing the posed figure.
        var view = Quaternion.Euler(cantor ? -6f : frost ? -4f : 8f, 0, 0);
        var toView = Quaternion.Inverse(view);
        eye.fieldOfView = cantor ? 40f : frost ? 37f : 43f;
        float slope = Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad);
        float tx = .925f * slope * Screen.width / Mathf.Max(1, Screen.height);
        float ty = .90f * slope;
        float left = float.PositiveInfinity, right = float.NegativeInfinity;
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
        float near = 0;
        void Include(Vector3 p, bool wing = false)
        {
            if (!(p.sqrMagnitude < float.PositiveInfinity)) return;
            if (wing) p.x *= .84f;
            left = Mathf.Min(left, p.x + tx * p.z);
            right = Mathf.Max(right, p.x - tx * p.z);
            bottom = Mathf.Min(bottom, p.y + ty * p.z);
            top = Mathf.Max(top, p.y - ty * p.z);
            near = Mathf.Max(near, .6f - p.z);
        }

        // Motion bounds in the DCM files include the entire wing cycle.
        // Sample the original surfaces in the current joint transforms instead.
        var worldToView = Matrix4x4.TRS(origin, view, Vector3.one).inverse;
        var vertices = new List<Vector3>();
        int gear = 0;
        foreach (var renderer in beast.root.GetComponentsInChildren<MeshRenderer>()) {
            if (!renderer.enabled || renderer.forceRenderingOff) continue;
            bool body = Array.IndexOf(beast.rig.renderers, renderer) >= 0;
            if (!body) gear++;
            var tr = renderer.transform;
            bool wing = cantor && body && (tr.IsChildOf(beast.rig.nodes[47]) || tr.IsChildOf(beast.rig.nodes[54]));
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = filter ? filter.sharedMesh : null;
            if (mesh && mesh.isReadable) {
                var matrix = worldToView * tr.localToWorldMatrix;
                mesh.GetVertices(vertices);
                int stride = body ? 11 : 1;
                for (int i = 0; i < vertices.Count; i += stride)
                    Include(matrix.MultiplyPoint3x4(vertices[i]), wing);
            } else {
                var bounds = renderer.bounds;
                var a = bounds.min;
                var b = bounds.max;
                for (int i = 0; i < 8; i++) {
                    var p = new Vector3((i & 1) == 0 ? a.x : b.x, (i & 2) == 0 ? a.y : b.y, (i & 4) == 0 ? a.z : b.z);
                    Include(toView * (p - origin), wing);
                }
            }
        }

        // Include floor contact and reserve space for moving crown details.
        Include(toView * (Vector3.back * .52f - Vector3.up * .06f));
        float padding = variant == 0 ? .08f : 1f;
        Include(toView * (beast.Mask - origin + Vector3.up * (padding + (frost ? .38f : .55f))));
        foreach (int s in new[] { -1, 1 })
            Include(toView * (beast.Shoulder(s) - origin + beast.Right * (s * padding)));

        float distance = Mathf.Max(near, Mathf.Max((right-left) / (2*tx), (top-bottom) / (2*ty)));
        var lens = origin + view * new Vector3((right+left)*.5f, (top+bottom)*.5f, -distance);
        eye.transform.SetPositionAndRotation(lens, view);

        // Preserve the animated heart and the crypt's wrist lights. Use the
        // arena's torch palette at the rim and a separate key on the face.
        Fresco.still = true;
        Fresco.dark = Fresco.injury = Fresco.impact = Fresco.blur = 0;
        Fresco.edgelight = Fresco.flame = Vector4.zero;
        Fresco.player = origin + Vector3.back * 2.8f;
        Fresco.boss = origin;
        room.Lights();
        ActorLight();
        float scale = cantor ? 1.2f : frost ? .91f : 1.06f;
        Vector4 Lamp(Vector3 at, float power) => new Vector4(at.x, at.y, at.z, power * scale * scale);
        var key = beast.Mask + new Vector3(-1.75f * side, 1.28f, -2.55f) * scale;
        Fresco.fireball = Lamp(key, cantor ? 22f : frost ? 15.5f : 20f);
        Fresco.fireColor = cantor ? new Color(1f,.83f,.65f) :
            frost ? new Color(.86f,.94f,1f) : new Color(.75f,1f,.88f);
        Fresco.fires[0] = Lamp(beast.Core + new Vector3(2.2f * side, .39f, -2.65f) * scale, 11f);
        Fresco.fires[1] = Lamp(beast.Core + new Vector3(-1.48f * side, 1.58f, 1.93f) * scale, 25f);
        Debug.Log($"AUDIT VR CROWN level={level} variant={variant} name={Chapter.BossName} rig={beast.rig.id} gear={gear} range={distance:F2} fov={eye.fieldOfView:F1} yaw={yaw:F1}");
    }
}
