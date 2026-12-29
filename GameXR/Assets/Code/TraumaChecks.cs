using System;
using System.Collections.Generic;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

// Run synchronously after BeginPlay, before combat. No XR input or simulation step.
public sealed partial class Chime
{
    bool VrTraumaChecks()
    {
        if (!Application.isPlaying || mode != Mode.Play || beast == null || chestZone == null) {
            Debug.Log("AUDIT VR TRAUMA ok=False stage=setup reason=requires-play");
            return false;
        }
        var feet = (Vector4[])Fresco.feet.Clone();
        var player = Fresco.player;
        var random = UnityEngine.Random.state;
        int passed = 0;
        float maxIndent = 0;
        try {
            for (int kind = 0; kind < 4; kind++) {
                TraumaSurvey survey = null;
                try {
                    survey = new TraumaSurvey(this, kind);
                    if (survey.Run()) passed++;
                    maxIndent = Mathf.Max(maxIndent, survey.maxIndent);
                } catch (Exception ex) {
                    Debug.Log($"AUDIT VR TRAUMA ok=False kind={kind} stage={survey?.phase ?? "setup"} exception={ex}");
                } finally {
                    Fresco.player = player;
                }
            }
        } finally {
            Array.Copy(feet, Fresco.feet, feet.Length);
            UnityEngine.Random.state = random;
        }
        Debug.Log($"AUDIT VR TRAUMA ok={passed == 4} chapter={Chapter.Level} passed={passed}/4 maxIndentMM={maxIndent*1000:F3}");
        return passed == 4;
    }

    // One fresh scene per take. Render eye before the next game update.
    void VrTraumaScene(int kind)
    {
        var survey = new TraumaSurvey(this, kind);
        survey.Place();
        int through = WoundLedger.ThroughCount, dents = WoundLedger.DentCount;
        int removed = TraumaMesh.Removed;
        Vector3 shot = survey.Paint(true);
        Vector3 cut = survey.Paint(false);
        bool ready = WoundLedger.ThroughCount == through + 1 && WoundLedger.DentCount == dents + 1 && TraumaMesh.Removed > removed;
        // Keep the lens on the bore axis even when framing the adjacent cut.
        var lens = shot + survey.front * (kind == 3 ? 1.45f : .91f);
        var aim = Vector3.Lerp(shot, cut, .38f);
        eye.transform.SetPositionAndRotation(lens, Quaternion.LookRotation(aim - lens, Vector3.up));
        eye.fieldOfView = Mathf.Clamp(2 * Mathf.Atan((.21f + .56f * Vector3.Distance(shot, cut))
            / Vector3.Distance(lens, aim)) * Mathf.Rad2Deg, 28, 54);
        vrHud = false;
        if (vrGuide) vrGuide.enabled = false;
        if (vrBore) vrBore.enabled = false;
        Fresco.still = true;
        Debug.Log($"AUDIT VR TRAUMA stage=scene ok={ready} kind={kind} rig={survey.rig.id} shot={shot:F3} cut={cut:F3} fov={eye.fieldOfView:F1} depth={WoundLedger.LastThroughDepth:F3} layers={WoundLedger.LastThroughLayers} removedIndices={3*(TraumaMesh.Removed-removed)}");
    }

    sealed class TraumaSurvey
    {
        public readonly AtelierRig rig;
        public readonly Vector3 front;
        public string phase = "setup";
        public float maxIndent;
        readonly Walker mob, peer;
        readonly Zone zone;
        readonly Vector3 site, target, side, up;
        readonly bool prepared;
        readonly Mesh[] source;
        readonly Mesh[] priorMesh;
        readonly int[] priorChildren;
        Cost gunCost, bladeCost;
        readonly Vector3[][] afterShot;
        readonly int[][] shotIndices;
        readonly bool[][] bladeVertices;
        readonly List<int> indices = new List<int>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly int nodesId = Shader.PropertyToID("_WoundNodes");
        readonly int countId = Shader.PropertyToID("_TraumaCount");
        readonly int mapId = Shader.PropertyToID("_TraumaData");
        readonly int flowId = Shader.PropertyToID("_FlowSlot");
        readonly int liningId = Shader.PropertyToID("_LiningBores");
        readonly int liningMapId = Shader.PropertyToID("_LiningMap");
        // The channel tree records every shot on every layer. The wall mesh
        // records each coincident passage only once on its primary part.
        sealed class Channels : Dictionary<(int, Vector4, Vector4, Vector4, Vector4), int> {}
        Channels firstChannels, cycleChannels;
        readonly List<(Transform part, Vector3 entry, Vector3 exit)> passages =
            new List<(Transform, Vector3, Vector3)>(5);
        readonly Dictionary<Transform, Vector3[]> walls = new Dictionary<Transform, Vector3[]>();
        int layerWrites, wallVertices;
        uint wallIndices;
        const int Places = 5, Repeats = 6;
        readonly float[] flow;
        readonly Vector4[] firstHole;
        int originalDraws;
        bool ok = true;

        public TraumaSurvey(Chime game, int kind)
        {
            if ((uint)kind > 3) throw new ArgumentOutOfRangeException(nameof(kind));
            if (kind == 3) {
                rig = game.beast.rig;
                zone = game.chestZone;
                // Aim past the hanging bell, or across the long insect thorax.
                float yaw = rig.id == "morok" ? 48 : rig.id == "spine" ? 65 : 12;
                var radial = Quaternion.AngleAxis(yaw, Vector3.up) * game.beast.Front;
                front = rig.id == "spine" ? (radial + Vector3.up * Mathf.Tan(24 * Mathf.Deg2Rad)).normalized : radial.normalized;
            } else {
                string id = kind == 0 ? "monk" : kind == 1 ? "cantor" : "guard";
                foreach (var actor in game.walkers) {
                    if (actor.rig.id != id) continue;
                    if (mob == null && !actor.live && !actor.visible && Clean(actor.rig)) mob = actor;
                    else peer = actor;
                }
                if (mob == null || peer == null) throw new InvalidOperationException("Need a free walker and its twin: " + id);
                rig = mob.rig;
                zone = mob.flesh.Find(z => z.part == Part.Torso && z.parent == mob.chest);
                target = game.Me;
                site = target + Quaternion.AngleAxis(16, Vector3.up) * Vector3.forward * 3;
                front = (target - site).normalized;
            }
            if (zone == null || !Clean(rig)) throw new InvalidOperationException("Need a fresh torso: " + rig.id);
            side = Vector3.Cross(Vector3.up, -front).normalized;
            up = Vector3.Cross(-front, side).normalized;
            prepared = WoundLedger.Generation(rig) != 0;
            source = Array.ConvertAll(rig.meshes, f => f.sharedMesh);
            priorMesh = new Mesh[source.Length];
            priorChildren = new int[source.Length];
            afterShot = new Vector3[source.Length][];
            shotIndices = new int[source.Length][];
            bladeVertices = new bool[source.Length][];
            firstHole = new Vector4[source.Length];
            flow = new float[source.Length];
        }

        static bool Clean(AtelierRig actor) => WoundLedger.Count(actor) == 0 && WoundLedger.Contacts(actor) == 0;
        static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        public void Place()
        {
            if (mob != null) {
                mob.Spawn(site, target);
                mob.spawn = 1;
                mob.Pose(0);
            }
            zone.Refresh();
            Fresco.player = zone.point + front * 3 - Vector3.up * 1.32f;
        }

        struct Cost
        {
            public int samples;
            long total, peak, bytes;
            public void Add(long ticks, long allocated)
            {
                samples++;
                total += ticks;
                peak = Math.Max(peak, ticks);
                bytes += allocated;
            }
            public override string ToString()
            {
                double ms = 1000.0 / Stopwatch.Frequency;
                return $"samples={samples} avgMS={total*ms/Math.Max(1,samples):F4} peakMS={peak*ms:F4} managedBytes={bytes}";
            }
        }

        public Vector3 Paint(bool gun, float offset = 0)
        {
            // Contact on the real spherical hit volume. Velocity is tangential for the sword.
            // Pass above the cantor's wrist and keep the hunter's cut on the gorget.
            float x = gun ? -.20f : rig.id == "cantor" ? .25f : rig.id == "spine" ? .22f : .36f;
            float y = gun ? -.29f : rig.id == "cantor" ? .22f : rig.id == "spine" ? -.12f : -.10f;
            x += offset;
            Vector3 outward = front * Mathf.Sqrt(1 - x*x - y*y) + side*x + up*y;
            Vector3 travel = gun ? -front : (side - up * .84f).normalized;
            var contact = zone.point + outward * zone.radius;
            bool sample = phase == "series";
            if (sample) for (int i = 0; i < source.Length; i++) {
                priorMesh[i] = rig.meshes[i].sharedMesh;
                priorChildren[i] = rig.meshes[i].transform.childCount;
            }
            long bytes = sample ? GC.GetAllocatedBytesForCurrentThread() : 0;
            long start = sample ? Stopwatch.GetTimestamp() : 0;
            WoundLedger.Paint(rig, zone, contact, travel, gun ? 1.85f : 1.45f, gun ? Damage.Pellets : Damage.Heavy);
            long ticks = sample ? Stopwatch.GetTimestamp() - start : 0;
            if (sample) bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            if (!WoundLedger.Latest(rig, out var anchor, out var hit, out var normal, out _) ||
                !Finite(hit.sqrMagnitude) || !Finite(normal.sqrMagnitude))
                throw new InvalidOperationException("Missing or non-finite impact: " + rig.id);
            if (gun) {
                layerWrites += WoundLedger.LastThroughLayers;
                var exit = hit + travel * WoundLedger.LastThroughDepth;
                // Fixed pose, direction and shot power. Resolve at 0.1 mm,
                // well below the separation of adjacent test rays.
                bool known = false;
                foreach (var old in passages)
                    if (old.part == anchor && (old.entry-hit).sqrMagnitude < 1e-8f &&
                        (old.exit-exit).sqrMagnitude < 1e-8f) { known = true; break; }
                if (!known) passages.Add((anchor, hit, exit));
            }
            // Only the primary hit can clone the body mesh or attach a lining.
            // Keep tree growth and texture updates in the measured Paint time.
            if (sample) for (int i = 0; i < source.Length; i++) {
                var part = rig.meshes[i];
                if (part.transform != anchor) continue;
                if (priorMesh[i] != source[i] && priorMesh[i] == part.sharedMesh && priorChildren[i] == anchor.childCount) {
                    if (gun) gunCost.Add(ticks, bytes);
                    else bladeCost.Add(ticks, bytes);
                }
                break;
            }
            return hit;
        }

        void Check(string stage, bool pass, string numbers)
        {
            ok &= pass;
            Debug.Log($"AUDIT VR TRAUMA rig={rig.id} stage={stage} ok={pass} {numbers}");
        }

        // Hash every original stream including packed half attributes and the
        // actual triangle order. Never read MeshFilter.mesh (it creates a copy).
        ulong Originals()
        {
            ulong hash = 14695981039346656037UL;
            using (var data = Mesh.AcquireReadOnlyMeshData(source)) {
                for (int i = 0; i < source.Length; i++) {
                    var mesh = source[i];
                    if (mesh.GetVertexBufferStride(0) != 52 || mesh.subMeshCount != 1)
                        throw new InvalidOperationException("Unexpected DCM layout: " + i);
                    var words = data[i].GetVertexData<uint>(0).AsReadOnlySpan();
                    for (int k = 0; k < words.Length; k++)
                        hash = unchecked((hash ^ words[k]) * 1099511628211UL);
                    mesh.GetIndices(indices, 0);
                    for (int k = 0; k < indices.Count; k++)
                        hash = unchecked((hash ^ (uint)indices[k]) * 1099511628211UL);
                }
            }
            return hash;
        }

        bool Twin()
        {
            if (peer == null) return true;
            for (int i = 0; i < source.Length; i++)
                if (peer.rig.meshes[i].sharedMesh != source[i]) return false;
            return true;
        }

        struct Change
        {
            public int copies, moved, removed, changedIndices, invalid, attributes, bladeTrace;
            public float peak, inward, indent;
            public bool Valid => copies > 0 && moved > 0 && invalid == 0 && attributes == 0 &&
                                 peak > .0001f && peak < .65f;
            public override string ToString() =>
                $"copies={copies} moved={moved} removedTris={removed} removedIndices={3*removed} changedIndices={changedIndices} peakMM={peak*1000:F3} inwardMM={inward*1000:F3} indentMM={indent*1000:F3} invalid={invalid} changedAttrs={attributes}";
        }

        // Compact preserves triangle order. A later hit may drop more faces,
        // but must never rebuild a face already removed by the first shot.
        bool RetainedFaces(int[] prior)
        {
            int j = 0;
            for (int k = 0; k + 2 < prior.Length && j + 2 < indices.Count; k += 3)
                if (prior[k] == indices[j] && prior[k+1] == indices[j+1] && prior[k+2] == indices[j+2]) j += 3;
            return j == indices.Count;
        }

        // Compare sword motion against the already shot mesh. Count only
        // displaced vertices still referenced by live faces.
        Change Geometry(bool saveShot = false, bool blade = false, bool series = false)
        {
            Change change = default;
            for (int i = 0; i < source.Length; i++) {
                var filter = rig.meshes[i];
                var mesh = filter.sharedMesh;
                var src = source[i];
                if (mesh == src) {
                    if ((blade || series) && shotIndices[i] != null) change.invalid++;
                    continue;
                }
                change.copies++;
                if (!mesh || !mesh.isReadable || mesh.vertexCount != src.vertexCount ||
                    mesh.GetVertexBufferStride(0) != 52 || mesh.subMeshCount != 1 ||
                    mesh.GetTopology(0) != MeshTopology.Triangles ||
                    !Finite(mesh.bounds.center.sqrMagnitude + mesh.bounds.extents.sqrMagnitude)) {
                    change.invalid++;
                    continue;
                }
                var used = new bool[mesh.vertexCount];
                mesh.GetIndices(indices, 0);
                if (indices.Count == 0 || indices.Count % 3 != 0 || indices.Count > src.GetIndexCount(0))
                    change.invalid++;
                // Compare positions in the drawn index buffer, including the dropped tail.
                var original = src.triangles;
                change.changedIndices += Math.Abs(original.Length - indices.Count);
                for (int k = 0; k < indices.Count && k < original.Length; k++)
                    if (original[k] != indices[k]) change.changedIndices++;
                if (!RetainedFaces((blade || series) && shotIndices[i] != null ? shotIndices[i] : original))
                    change.invalid++;
                if (saveShot) shotIndices[i] = indices.ToArray();
                for (int k = 0; k < indices.Count; k++) {
                    int id = indices[k];
                    if ((uint)id >= used.Length) change.invalid++;
                    else used[id] = true;
                }
                change.removed += ((int)src.GetIndexCount(0) - indices.Count) / 3;
                var before = blade && afterShot[i] != null ? afterShot[i] : src.vertices;
                var now = mesh.vertices;
                if (saveShot) afterShot[i] = now;
                if (blade) bladeVertices[i] = new bool[now.Length];
                var world = filter.transform.localToWorldMatrix;
                var normalMatrix = world.inverse.transpose;
                using (var data = Mesh.AcquireReadOnlyMeshData(new[] {src, mesh})) {
                    var a = data[0].GetVertexData<uint>(0).AsReadOnlySpan();
                    var b = data[1].GetVertexData<uint>(0).AsReadOnlySpan();
                    var rest = data[0].GetVertexData<float>(0).AsReadOnlySpan();
                    var floats = data[1].GetVertexData<float>(0).AsReadOnlySpan();
                    for (int v = 0; v < now.Length; v++) {
                        int start = 13 * v;
                        for (int j = 0; j < 6; j++)
                            if (!Finite(floats[start+j])) change.invalid++;
                        for (int j = 6; j < 13; j++)
                            if (a[start+j] != b[start+j]) change.attributes++;
                        if (!used[v]) continue;
                        // Absolute inward displacement along the original world normal,
                        // including persistent deformation from all earlier impacts.
                        var restPoint = new Vector3(rest[start], rest[start+1], rest[start+2]);
                        if (!now[v].Equals(restPoint)) {
                            var n = new Vector3(rest[start+3], rest[start+4], rest[start+5]);
                            var normal = normalMatrix.MultiplyVector(n).normalized;
                            float sink = Vector3.Dot(normal, world.MultiplyVector(restPoint - now[v]));
                            if (Finite(sink)) change.indent = Mathf.Max(change.indent, sink);
                            else change.invalid++;
                        }
                        var delta = world.MultiplyVector(now[v] - before[v]);
                        float metres = delta.magnitude;
                        if (!Finite(metres)) change.invalid++;
                        else if (metres > .000001f) {
                            change.moved++;
                            // Track only areas untouched by the original bore.
                            if (blade && metres > .0001f && before[v].Equals(restPoint))
                                bladeVertices[i][v] = true;
                            if ((blade || series) && bladeVertices[i] != null && bladeVertices[i][v]) change.bladeTrace++;
                            change.peak = Mathf.Max(change.peak, metres);
                            change.inward = Mathf.Max(change.inward, Vector3.Dot(-front, delta));
                        }
                    }
                }
            }
            maxIndent = Mathf.Max(maxIndent, change.indent);
            return change;
        }

        // Tree rebuilds permute leaves. Compare complete payloads and multiplicity,
        // not storage offsets. Only the four shifted rays are repeated.
        bool SameChannels(Channels actual, int shots)
        {
            if (shots == 0) return actual.Count == 0;
            if (firstChannels == null) return false;
            // Before the first repeat, each layer/axis pair must be distinct.
            if (shots == Places)
                foreach (int multiplicity in actual.Values) if (multiplicity != 1) return false;
            var baseline = shots > Places ? cycleChannels : firstChannels;
            if (baseline == null || (shots != Places && actual.Count != baseline.Count)) return false;
            foreach (var pair in baseline) {
                firstChannels.TryGetValue(pair.Key, out int first);
                int wanted = first + (pair.Value - first) * Repeats;
                if (!actual.TryGetValue(pair.Key, out int count) || count != wanted) return false;
            }
            return true;
        }

        bool SameWalls(MeshRenderer renderer, int count, Vector3[] points, uint indexCount, int shots)
        {
            var parent = renderer.transform.parent;
            if (!parent || count < 1 || points.Length == 0) return false;
            if (shots == 1 && wallVertices == 0) {
                wallVertices = points.Length;
                wallIndices = indexCount;
            }
            if (points.Length != count * wallVertices || indexCount != count * wallIndices) return false;
            // Existing shells append geometry. Neither a new passage nor an
            // identical repeat may overwrite the prefix of any previous wall.
            if (walls.TryGetValue(parent, out var saved)) {
                if (points.Length < saved.Length || (shots > Places && points.Length != saved.Length)) return false;
                for (int j = 0; j < saved.Length; j++) if (!points[j].Equals(saved[j])) return false;
            }
            if (shots <= Places) walls[parent] = points;

            var map = block.GetTexture(liningMapId) as Texture2D;
            if (count > 1 && (!map || !map.isReadable || map.format != TextureFormat.RGBAFloat ||
                              map.width != 3 || map.height < count)) return false;
            int row = 0;
            foreach (var path in passages) {
                if (path.part != parent) continue;
                if (row >= count) return false;
                if (count > 1) {
                    // _LiningMap stores three inverse-frame rows per passage.
                    // The actual impact and exit must map to z=0 and z=1.
                    var pixels = map.GetPixelData<Vector4>(0);
                    var frame = Matrix4x4.identity;
                    for (int j = 0; j < 3; j++) frame.SetRow(j, pixels[3*row+j]);
                    var a = frame.MultiplyPoint3x4(parent.InverseTransformPoint(path.entry));
                    var b = frame.MultiplyPoint3x4(parent.InverseTransformPoint(path.exit));
                    if (!(a.sqrMagnitude < 1e-6f && (b-Vector3.forward).sqrMagnitude < 1e-6f)) return false;
                }
                row++;
            }
            return row == count;
        }

        // Channels are uploaded as four RGBAFloat texels per tree node. Leaf
        // order can change when the tree grows. Match the first local start/depth.
        int Blocks(int shots, bool initial = false, bool remember = false, bool clear = false)
        {
            int nodes = 0, holes = 0, errors = 0, retained = 0, expected = 0;
            var actual = new Channels();
            float depth = 0;
            for (int i = 0; i < rig.renderers.Length; i++) {
                rig.renderers[i].GetPropertyBlock(block);
                if (initial) flow[i] = block.GetFloat(flowId);
                if (block.GetFloat(flowId) != flow[i]) errors++;
                float n = block.GetFloat(nodesId), h = block.GetFloat(countId);
                if (!Finite(n+h) || n < 0 || h < 0 || n != (int)n || h != (int)h) { errors++; continue; }
                nodes += (int)n;
                holes += (int)h;
                if (firstHole[i].w > 0) expected++;
                if (h == 0) {
                    var old = block.GetTexture(mapId);
                    if (old && old != Texture2D.blackTexture) errors++;
                    continue;
                }
                var tex = block.GetTexture(mapId) as Texture2D;
                int length = 4 * (2 * (int)h - 1);
                if (!tex || !tex.isReadable || tex.format != TextureFormat.RGBAFloat ||
                    length > tex.width * tex.height) { errors++; continue; }
                var pixels = tex.GetPixelData<Vector4>(0);
                int leaves = 0;
                bool found = false;
                for (int j = 0; j < length; j += 4) {
                    var p = pixels[j];
                    if (!Finite(p.sqrMagnitude)) errors++;
                    if (p.w < 0) continue;
                    leaves++;
                    var key = (i, p, pixels[j+1], pixels[j+2], pixels[j+3]);
                    actual.TryGetValue(key, out int copies);
                    actual[key] = copies + 1;
                    if (p.w <= 0 || !(pixels[j+3].w > 0)) errors++;
                    for (int k = 1; k < 4; k++)
                        if (!Finite(pixels[j+k].sqrMagnitude)) errors++;
                    depth = Mathf.Max(depth, p.w);
                    if (remember) firstHole[i] = p;
                    found |= p.Equals(firstHole[i]);
                }
                if (leaves != (int)h) errors++;
                if (found) retained++;
            }
            if (remember) firstChannels = actual;
            if (shots == Places) cycleChannels = actual;
            bool history = SameChannels(actual, shots);
            var hosts = new HashSet<Transform>();
            // Lining is batched per part. Count bores, not GameObjects.
            var draws = rig.root.GetComponentsInChildren<MeshRenderer>();
            if (initial) originalDraws = draws.Length;
            int lined = 0;
            foreach (var renderer in draws) {
                renderer.GetPropertyBlock(block);
                float bores = block.GetFloat(liningId);
                if (bores == 0) continue;
                var mf = renderer.GetComponent<MeshFilter>();
                if (!Finite(bores) || bores <= 0 || !mf || !mf.sharedMesh || !renderer.enabled ||
                    !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount == 0 || mf.sharedMesh.GetIndexCount(0) == 0) {
                    errors++;
                    continue;
                }
                lined += (int)bores;
                var points = mf.sharedMesh.vertices;
                if (bores != (int)bores || !hosts.Add(renderer.transform.parent) ||
                    !SameWalls(renderer, (int)bores, points, mf.sharedMesh.GetIndexCount(0), shots)) errors++;
                foreach (var p in points) if (!Finite(p.sqrMagnitude)) errors++;
            }
            bool valid = clear ? nodes == 0 : nodes > 0;
            valid &= shots == 0 ? holes == 0 && draws.Length == originalDraws :
                holes >= shots && depth > .02f && (remember || expected > 0 && retained == expected);
            int sites = shots == 0 ? 0 : passages.Count;
            valid &= history && lined == sites && sites == Math.Min(shots, Places) &&
                     holes == (shots == 0 ? 0 : layerWrites);
            Check(phase + "-blocks", valid && errors == 0,
                $"nodes={nodes} channels={holes} maxDepth={depth:F3} retained={retained} history={history} shots={shots} lined={lined}/{sites} extraDraws={draws.Length-originalDraws} invalid={errors}");
            return holes;
        }

        bool History(int expected, int generation)
        {
            if (generation == 0 || WoundLedger.Generation(rig) != generation ||
                WoundLedger.Contacts(rig) != expected) return false;
            for (int i = 0; i < expected; i++) {
                if (!WoundLedger.Locate(rig, i, out var p, out var n) ||
                    !Finite(p.sqrMagnitude + n.sqrMagnitude) || n.sqrMagnitude < .9f) return false;
            }
            return true;
        }

        void Recycle()
        {
            if (mob != null) {
                mob.live = false;
                mob.root.gameObject.SetActive(false);
                Place(); // Walker.Spawn must clear the old life itself.
            } else {
                WoundLedger.Clear(rig);
                WoundLedger.Prepare(rig);
            }
        }

        void Restored(ulong expected)
        {
            int restored = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] && rig.meshes[i].sharedMesh == source[i]) restored++;
            bool clean = Clean(rig) && !WoundLedger.Latest(rig, out _, out _, out _, out _) &&
                         !WoundLedger.Locate(rig, 0, out _, out _);
            ulong current = Originals();
            Check(phase, clean && restored == source.Length && current == expected && Twin(),
                $"restored={restored}/{source.Length} hash={current:X16} contacts={WoundLedger.Contacts(rig)} marks={WoundLedger.Count(rig)}");
            Blocks(0, clear:true);
        }

        public bool Run()
        {
            Vector3 oldPoint = zone.point;
            try {
                Place();
                ulong hash = Originals();
                Check(phase, zone.alive && Clean(rig) && Twin(),
                    $"parts={source.Length} radius={zone.radius:F3} hash={hash:X16} peer={(peer == null ? -1 : peer.id)}");
                Blocks(0, initial:true, clear:true);
                phase = "shot";
                int through = WoundLedger.ThroughCount, dents = WoundLedger.DentCount;
                int moved = TraumaMesh.Moved, removed = TraumaMesh.Removed;
                var entry = Paint(true);
                int life = WoundLedger.Generation(rig);
                int marks = WoundLedger.Count(rig);
                var shot = Geometry(saveShot:true);
                int holes = Blocks(1, remember:true);
                float depth = WoundLedger.LastThroughDepth;
                Check(phase, shot.Valid && shot.removed > 0 && shot.changedIndices >= 3 * shot.removed &&
                    shot.removed == TraumaMesh.Removed - removed &&
                    TraumaMesh.Moved > moved && WoundLedger.ThroughCount == through + 1 &&
                    Finite(depth) && depth > .5f * zone.radius && holes == WoundLedger.LastThroughLayers &&
                    marks >= 3 && marks <= 11 && History(1, life),
                    $"point={entry:F3} pellets={marks} through={WoundLedger.ThroughCount-through} depth={depth:F3} layers={WoundLedger.LastThroughLayers} {shot}");

                phase = "blade";
                moved = TraumaMesh.Moved;
                var cut = Paint(false);
                var blade = Geometry(blade:true);
                int afterCut = Blocks(1);
                Check(phase, blade.Valid && blade.inward > .0001f && blade.bladeTrace > 0 && blade.removed == shot.removed &&
                    blade.changedIndices == shot.changedIndices &&
                    TraumaMesh.Moved > moved && WoundLedger.DentCount == dents + 1 &&
                    WoundLedger.ThroughCount == through + 1 && afterCut == holes &&
                    WoundLedger.Count(rig) == marks + 1 && History(2, life),
                    $"point={cut:F3} dents={WoundLedger.DentCount-dents} bladeTrace={blade.bladeTrace} {blade}");

                phase = "series";
                // Include coincident rays and nearby hits. Grow past 24 shots
                // without ever refreshing the exact position of the first one.
                const int shots = 1 + (Places - 1) * Repeats, cuts = 1 + Repeats;
                int previous = WoundLedger.Count(rig);
                bool grows = true;
                for (int j = 1; j < shots; j++) {
                    Paint(true, .035f * (1 + j % (Places - 1)));
                    if (j % (Places - 1) == 0) Paint(false, -.04f * (j / (Places - 1)));
                    if (j == Places - 1) {
                        phase = "distinct";
                        Blocks(Places);
                        phase = "series";
                    }
                    int count = WoundLedger.Count(rig);
                    grows &= count > previous;
                    previous = count;
                }
                Check("repeat-shot", gunCost.samples > 0, gunCost.ToString());
                Check("repeat-blade", bladeCost.samples > 0, bladeCost.ToString());
                var series = Geometry(series:true);
                int channels = Blocks(shots);
                int bores = WoundLedger.ThroughCount - through, grooves = WoundLedger.DentCount - dents;
                Check(phase, series.Valid && series.removed >= shot.removed && series.removed == TraumaMesh.Removed - removed &&
                    grows && History(shots + cuts, life) && bores == shots && grooves == cuts &&
                    channels >= holes + shots - 1 && series.bladeTrace > 0,
                    $"contacts={WoundLedger.Contacts(rig)} marks={previous} through={bores} dents={grooves} bladeTrace={series.bladeTrace}/{blade.bladeTrace} maxIndentMM={maxIndent*1000:F3} {series}");
                ulong current = Originals();
                Check("shared", Twin() && current == hash, $"before={hash:X16} after={current:X16} twin={Twin()}");

                phase = "respawn";
                Recycle();
                Restored(hash);
                phase = "next-life";
                Paint(false);
                int next = WoundLedger.Generation(rig);
                var fresh = Geometry();
                Blocks(0);
                Check(phase, next != life && History(1, next) && WoundLedger.Count(rig) == 1 &&
                    fresh.Valid && fresh.removed == 0 && WoundLedger.ThroughCount == through + shots,
                    $"generation={life}->{next} {fresh}");
                phase = "cleanup";
                Recycle();
                Restored(hash);
                return ok;
            } finally {
                zone.point = oldPoint;
                if (mob != null) {
                    mob.live = false;
                    mob.root.gameObject.SetActive(false);
                }
                WoundLedger.Clear(rig);
                if (prepared) WoundLedger.Prepare(rig);
            }
        }
    }
}
