using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Ushqyr.Core;

namespace Ushqyr.EditorTools.Geo.Spikes
{
    /// <summary>
    /// L0 performance spike (LOCATIONS_PLAN.md §12): a synthetic city of about 20 km² at the plan's densities, in
    /// 200 m cells, flown through on a fixed path while frame times are recorded. It is a measuring tool, not part of
    /// the product: nothing it makes is saved.
    /// </summary>
    public static class CityPerfSpike
    {
        private const float Size = 4400f, Cell = 200f, Block = 100f, Street = 14f;

        public static string LastBuild = "";

        /// <summary>Makes the city in a new, unsaved scene. detailRadius: inside it, housing blocks get wall detail (bays and windows) as geometry.</summary>
        public static string Build(float detailRadius)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(20261210);
            var wall = Lit(new Color(0.72f, 0.70f, 0.66f));
            var leaf = Lit(new Color(0.22f, 0.36f, 0.18f));
            var metal = Lit(new Color(0.30f, 0.31f, 0.33f));
            var ground = Lit(new Color(0.33f, 0.34f, 0.33f));

            var root = new GameObject("SpikeCity");
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.transform.SetParent(root.transform);
            plane.transform.localScale = Vector3.one * (Size * 3f / 10f);
            plane.GetComponent<MeshRenderer>().sharedMaterial = ground;

            int cells = Mathf.RoundToInt(Size / Cell);
            long tris = 0;
            int buildings = 0, trees = 0, lamps = 0, meshes = 0;
            for (int cz = 0; cz < cells; cz++)
            for (int cx = 0; cx < cells; cx++)
            {
                var b = new MeshBuilder();
                var t = new MeshBuilder();
                var l = new MeshBuilder();
                float x0 = -Size / 2 + cx * Cell, z0 = -Size / 2 + cz * Cell;
                for (float bz = z0; bz < z0 + Cell - 1; bz += Block)
                for (float bx = x0; bx < x0 + Cell - 1; bx += Block)
                {
                    float d = new Vector2(bx + Block / 2, bz + Block / 2).magnitude;
                    float inner = Block - Street;
                    float ox = bx + Street / 2, oz = bz + Street / 2;
                    if (d < 900f)
                    {
                        // The centre: two slabs of five to nine floors along the block's long sides, one public building.
                        for (int i = 0; i < 2; i++)
                        {
                            int floors = 5 + rng.Next(0, 3) * 2;
                            b.Block(new Vector3(ox + 4, 0, oz + 4 + i * (inner - 20)), new Vector3(inner - 8, floors * 2.8f + 1.2f, 12f), d < detailRadius);
                            buildings++;
                        }
                        b.Block(new Vector3(ox + 30, 0, oz + 34), new Vector3(26, 8, 18), false);
                        buildings++;
                    }
                    else if (d < 1700f)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            b.Block(new Vector3(ox + 4, 0, oz + 3 + i * 28), new Vector3(inner - 8, 5 * 2.8f + 1.2f, 12f), d < detailRadius);
                            buildings++;
                        }
                    }
                    else
                    {
                        // Private houses: two rows of plots.
                        for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 5; i++)
                        {
                            float w = 8 + (float)rng.NextDouble() * 4, dp = 7 + (float)rng.NextDouble() * 3;
                            b.Block(new Vector3(ox + 3 + i * 17, 0, oz + 5 + row * 44), new Vector3(w, 3.2f + (float)rng.NextDouble() * 2.5f, dp), false);
                            buildings++;
                        }
                    }
                    // Trees: a row along each street side and a few in the yard. About 2,000 a square kilometre.
                    for (int i = 0; i < 20; i++)
                    {
                        float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                        Vector3 p = i < 12 ? (i % 2 == 0 ? new Vector3(bx + u * Block, 0, bz + 2.5f) : new Vector3(bx + 2.5f, 0, bz + u * Block))
                            : new Vector3(ox + 10 + u * (inner - 20), 0, oz + 20 + v * (inner - 44));
                        t.Tree(p, 6f + (float)rng.NextDouble() * 8f, (float)rng.NextDouble() * 180f);
                        trees++;
                    }
                    // Lamps: one every 30 m along the two street sides of the block.
                    for (float s = 5; s < Block; s += 30f)
                    {
                        l.Box(new Vector3(bx + s, 0, bz + 1.2f), new Vector3(0.18f, 8f, 0.18f));
                        l.Box(new Vector3(bx + 1.2f, 0, bz + s), new Vector3(0.18f, 8f, 0.18f));
                        lamps += 2;
                    }
                }
                tris += Add(root, "b_" + cx + "_" + cz, b, wall) + Add(root, "t_" + cx + "_" + cz, t, leaf) + Add(root, "l_" + cx + "_" + cz, l, metal);
                meshes += 3;
            }

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48, -30, 0);
            var camGo = new GameObject("SpikeCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 8000;
            cam.fieldOfView = 100;
            camGo.transform.position = new Vector3(-Size / 2, 30, 0);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00012f;
            LastBuild = string.Format(CultureInfo.InvariantCulture, "{0:0.0} km2, {1} cells, {2} meshes, {3} buildings, {4} trees, {5} lamps, {6} triangles, detail radius {7} m",
                Size * Size / 1e6f, cells * cells, meshes, buildings, trees, lamps, tris, detailRadius);
            return LastBuild;
        }

        private static Material Lit(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
            m.SetFloat("_Smoothness", 0.15f);
            m.enableInstancing = true;
            return m;
        }

        private static long Add(GameObject root, string name, MeshBuilder b, Material m)
        {
            if (b.Vertices.Count == 0) return 0;
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            var mesh = new Mesh { indexFormat = b.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(b.Vertices);
            mesh.SetTriangles(b.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return b.Triangles.Count / 3;
        }

        private sealed class MeshBuilder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 1); Triangles.Add(i); Triangles.Add(i + 3); Triangles.Add(i + 2);
            }

            public void Box(Vector3 o, Vector3 s)
            {
                Vector3 a = o, b = o + new Vector3(s.x, 0, 0), c = o + new Vector3(s.x, 0, s.z), d = o + new Vector3(0, 0, s.z), up = new Vector3(0, s.y, 0);
                Quad(a, b, b + up, a + up); Quad(b, c, c + up, b + up); Quad(c, d, d + up, c + up); Quad(d, a, a + up, d + up);
                Quad(a + up, b + up, c + up, d + up);
            }

            /// <summary>A building. With detail, each long wall is cut into bays and floors with a recessed window in each: what a near-level façade costs.</summary>
            public void Block(Vector3 o, Vector3 s, bool detail)
            {
                if (!detail) { Box(o, s); return; }
                Box(o, new Vector3(s.x, 0.6f, s.z));
                Vector3 up = new Vector3(0, s.y, 0);
                Quad(o + up, o + up + new Vector3(s.x, 0, 0), o + up + new Vector3(s.x, 0, s.z), o + up + new Vector3(0, 0, s.z));
                Quad(o + new Vector3(s.x, 0, 0), o + new Vector3(s.x, 0, s.z), o + new Vector3(s.x, 0, s.z) + up, o + new Vector3(s.x, 0, 0) + up);
                Quad(o + new Vector3(0, 0, s.z), o, o + up, o + new Vector3(0, 0, s.z) + up);
                int bays = Mathf.Max(1, Mathf.RoundToInt(s.x / 3.2f)), floors = Mathf.Max(1, Mathf.RoundToInt((s.y - 1.2f) / 2.8f));
                float bw = s.x / bays;
                for (int side = 0; side < 2; side++)
                {
                    float z = side == 0 ? o.z : o.z + s.z, n = side == 0 ? 1f : -1f;
                    for (int f = 0; f < floors; f++)
                    for (int i = 0; i < bays; i++)
                    {
                        float u0 = o.x + i * bw, u1 = u0 + bw, v0 = 0.6f + f * 2.8f, v1 = v0 + 2.8f;
                        float w0 = u0 + (bw - 1.5f) / 2, w1 = w0 + 1.5f, s0 = v0 + 0.85f, s1 = s0 + 1.45f, r = z + n * 0.18f;
                        Wall(side, new Vector3(u0, v0, z), new Vector3(u1, s0, z));
                        Wall(side, new Vector3(u0, s1, z), new Vector3(u1, v1, z));
                        Wall(side, new Vector3(u0, s0, z), new Vector3(w0, s1, z));
                        Wall(side, new Vector3(w1, s0, z), new Vector3(u1, s1, z));
                        Wall(side, new Vector3(w0, s0, r), new Vector3(w1, s1, r));
                        // the four reveals of the window
                        Quad(new Vector3(w0, s0, z), new Vector3(w1, s0, z), new Vector3(w1, s0, r), new Vector3(w0, s0, r));
                        Quad(new Vector3(w0, s1, r), new Vector3(w1, s1, r), new Vector3(w1, s1, z), new Vector3(w0, s1, z));
                        Quad(new Vector3(w0, s0, z), new Vector3(w0, s0, r), new Vector3(w0, s1, r), new Vector3(w0, s1, z));
                        Quad(new Vector3(w1, s0, r), new Vector3(w1, s0, z), new Vector3(w1, s1, z), new Vector3(w1, s1, r));
                    }
                }
            }

            private void Wall(int side, Vector3 lo, Vector3 hi)
            {
                if (side == 0) Quad(new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(lo.x, hi.y, lo.z));
                else Quad(new Vector3(hi.x, lo.y, lo.z), new Vector3(lo.x, lo.y, lo.z), new Vector3(lo.x, hi.y, lo.z), new Vector3(hi.x, hi.y, lo.z));
            }

            public void Tree(Vector3 p, float h, float yaw)
            {
                float r = h * 0.28f;
                var q = Quaternion.Euler(0, yaw, 0);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 side = q * (i == 0 ? Vector3.right : Vector3.forward) * r;
                    Vector3 a = p - side + Vector3.up * h * 0.3f, b = p + side + Vector3.up * h * 0.3f, up = Vector3.up * h * 0.7f;
                    Quad(a, b, b + up, a + up);
                    Quad(b, a, a + up, b + up);
                }
                Box(p - new Vector3(0.12f, 0, 0.12f), new Vector3(0.24f, h * 0.35f, 0.24f));
            }
        }

        // ---- the flight and the measurement (play mode; driven from the editor's update) ----

        private static Stopwatch _clock;
        private static readonly List<float> Frames = new List<float>();
        private static double _last, _start;
        private static long _triSum, _batchSum, _samples;
        private static string _label;
        public static string Result = "";
        public static bool Running;
        private const float Duration = 60f;

        public static string Fly(string preset, string label)
        {
            if (!EditorApplication.isPlaying) return "not in play mode";
            GraphicsPrefs prefs = GraphicsPrefs.ForPreset(preset);
            prefs.VSync = false;
            prefs.FrameCap = 0;
            GraphicsQuality.Apply(prefs);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            _label = label + " | " + preset;
            Frames.Clear();
            _triSum = _batchSum = _samples = 0;
            _clock = Stopwatch.StartNew();
            _last = _start = 0;
            Result = "";
            Running = true;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            return "flying " + _label;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; Running = false; return; }
            Camera cam = Camera.main;
            if (cam == null) return;
            double now = _clock.Elapsed.TotalSeconds;
            float t = (float)(now - _start);
            // 0–25 s: street level through the centre at 100 km/h; 25–35 s: climb to 150 m; 35–50 s: a full turn; 50–60 s: a dive.
            Vector3 pos;
            Quaternion rot;
            const float v = 27.8f;
            if (t < 25f) { pos = new Vector3(-350f + v * t, 22f, 7f); rot = Quaternion.Euler(4, 90, 0); }
            else if (t < 35f) { float k = (t - 25f) / 10f; pos = new Vector3(345f + v * (t - 25f), Mathf.Lerp(22f, 150f, k), 7f); rot = Quaternion.Euler(-12, 90, 0); }
            else if (t < 50f) { float k = (t - 35f) / 15f; pos = new Vector3(623f, 150f, 7f); rot = Quaternion.Euler(12, 90 + 360f * k, 0); }
            else { float k = (t - 50f) / 10f; pos = new Vector3(623f - v * 1.5f * (t - 50f), Mathf.Lerp(150f, 25f, k), 7f); rot = Quaternion.Euler(25, 270, 0); }
            cam.transform.SetPositionAndRotation(pos, rot);
            if (t > 3f)
            {
                Frames.Add((float)(now - _last));
                _triSum += UnityStats.triangles;
                _batchSum += UnityStats.drawCalls;
                _samples++;
            }
            _last = now;
            if (t < Duration) return;
            EditorApplication.update -= Tick;
            Running = false;
            var sorted = Frames.OrderByDescending(f => f).ToList();
            int worst = Mathf.Max(1, sorted.Count / 100);
            float avg = Frames.Average(), low = sorted.Take(worst).Average();
            Result = string.Format(CultureInfo.InvariantCulture,
                "{0} | {1}x{2} | fps {3:0} | slowest 1% {4:0} | triangles {5:0}k | batches {6} | graphics memory {7} MB | process memory {8} MB | frames {9}",
                _label, Screen.width, Screen.height, 1f / avg, 1f / low, _triSum / (double)_samples / 1000.0, _batchSum / _samples,
                Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024 * 1024), Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024), Frames.Count);
            File.AppendAllText("Temp/city_perf_spike.txt", Result + "\n");
        }

        /// <summary>Switches the GPU Resident Drawer on the pipeline asset in use (not saved).</summary>
        public static string ResidentDrawer(bool on)
        {
            var asset = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (asset == null) return "no URP asset";
            // By reflection: the enum lives in the render-pipelines core assembly, which the editor tools do not reference.
            var property = asset.GetType().GetProperty("gpuResidentDrawerMode");
            property.SetValue(asset, System.Enum.ToObject(property.PropertyType, on ? 1 : 0));
            return asset.name + " resident drawer " + property.GetValue(asset);
        }
    }
}
