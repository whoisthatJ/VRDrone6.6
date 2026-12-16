using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Ushqyr.Core;
using Ushqyr.Geo;
using Debug = UnityEngine.Debug;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Writes a generated location as a scene under <c>Assets/_Project/Locations/&lt;id&gt;/Generated</c>. That folder is
    /// not kept in the repository (LOCATIONS_PLAN.md D5): a clean clone plus one build command gives the scene again.
    /// </summary>
    public static class LocationScenes
    {
        public static string FolderOf(string id) => $"Assets/_Project/Locations/{id}/Generated";
        public static string PathOf(string id) => $"{FolderOf(id)}/{id}.unity";

        /// <summary>Builds the location and saves it as its scene. The scenes open in the editor stay as they are.</summary>
        public static BuildReport Save(string locationId, BuildOptions options = null)
        {
            AssetDatabase.Refresh();                                  // a landmark just exported by Blender is read again, not built from its old mesh
            Scene before = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                // the same saved world the flight scene uses (D-L53): this scene holds an instance of it
                var report = LocationWorld.Save(locationId, LayerMask.NameToLayer(LocationWorld.SolidLayer), options);
                var world = LocationWorld.Place(locationId, null);
                if (world.scene != scene) SceneManager.MoveGameObjectToScene(world, scene);

                var light = new GameObject("Light");
                LocationFlight.Look(light.transform, "CityBench_" + locationId);           // the light the flight scene has
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 60000f;
                cam.transform.SetPositionAndRotation(new Vector3(0, 60f, -200f), Quaternion.Euler(12f, 0f, 0f));
                camGo.AddComponent<AudioListener>();

                Directory.CreateDirectory(FolderOf(locationId));
                // Unity refuses to write over a scene that is open, and says so only in the log
                if (!EditorSceneManager.SaveScene(scene, PathOf(locationId)))
                    throw new IOException(PathOf(locationId) + " was not written: close that scene first (is it the open one?)");
                report.Notes.Add("scene written to " + PathOf(locationId));
                return report;
            }
            finally
            {
                if (before.IsValid()) SceneManager.SetActiveScene(before);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Ushqyr/Locations/Save Scene (TestTown)")]
        private static void TestTown() => Debug.Log(Save("testtown").ToString());

        [MenuItem("Ushqyr/Locations/Save Scene (Pilot City)")]
        private static void Pilot() => Debug.Log(Save("kz_kyzylorda_centre").ToString());

        /// <summary><c>-executeMethod Ushqyr.EditorTools.Geo.LocationScenes.SaveFromCommandLine -location &lt;id&gt;</c></summary>
        public static void SaveFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string id = null;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-location") id = args[i + 1];
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("-location <id> is required");
            Debug.Log(Save(id).ToString());
        }
    }

    /// <summary>
    /// The benchmark flight of LOCATIONS_PLAN.md §12, flown by a scripted camera in play mode: street level through the
    /// Core at 100 km/h, a climb to 150 m, a full turn, a dive back. 90 seconds; the first three are not counted.
    /// </summary>
    public static class LocationBenchmark
    {
        private const float Duration = 90f, Speed = 27.8f;
        private static Stopwatch clock;
        private static readonly List<float> Frames = new();
        /// <summary>What each frame's time went on, so that the game's own cost can be told from the editor's.</summary>
        private static readonly string[] Parts = { "PlayerLoop", "EditorLoop", "GC.Collect", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForCommands" };
        private static Recorder[] recorders;
        private static readonly List<float[]> Split = new();
        private static double last;
        private static long triSum, callSum, samples, triMax, callMax;
        private static string label, locationId;
        private static float reach;
        private static Geodatabase ground;
        public static string Result = "";
        public static bool Running;

        public static string Fly(string preset, string note = "")
        {
            if (!EditorApplication.isPlaying) return "not in play mode";
            var root = UnityEngine.Object.FindFirstObjectByType<GeoLocationRoot>();
            if (root == null) return "no generated location in the open scene";
            locationId = root.locationId;
            reach = Mathf.Sqrt(Mathf.Max(root.coreAreaM2, 10000f)) * 0.5f;
            ground = Geodatabase.Load(Geodatabase.FolderOf(locationId));
            GraphicsPrefs prefs = GraphicsPrefs.ForPreset(preset);
            prefs.VSync = false;
            prefs.FrameCap = 0;
            GraphicsQuality.Apply(prefs);
            GraphicsQuality.SetSceneShadowScale(2.5f);                 // as TrackSceneController does over a city
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            label = preset + (note.Length > 0 ? " (" + note + ")" : "");
            Frames.Clear();
            Split.Clear();
            recorders = Parts.Select(n => { var rec = Recorder.Get(n); rec.enabled = true; return rec; }).ToArray();
            triSum = callSum = samples = triMax = callMax = 0;
            clock = Stopwatch.StartNew();
            last = 0;
            Result = "";
            Running = true;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            return "flying " + locationId + " on " + label;
        }

        /// <summary>Where the camera is and looks at time <paramref name="t"/>: along the west–east street line through the origin.</summary>
        public static void Path(float t, float half, out Vector3 pos, out Quaternion rot)
        {
            float cross = 2f * half / Speed;                           // seconds to cross the Core at street level
            float low = Mathf.Min(40f, cross);
            if (t < low) { pos = new Vector3(-half + Speed * t, 12f, 0f); rot = Quaternion.Euler(2f, 90f, 0f); return; }
            t -= low;
            Vector3 top = new Vector3(-half + Speed * low + Speed * 15f, 150f, 0f);
            if (t < 15f) { float k = t / 15f; pos = Vector3.Lerp(new Vector3(-half + Speed * low, 12f, 0f), top, k); rot = Quaternion.Euler(-14f, 90f, 0f); return; }
            t -= 15f;
            if (t < 20f) { pos = top; rot = Quaternion.Euler(14f, 90f + 360f * t / 20f, 0f); return; }
            t -= 20f;
            float rest = Mathf.Max(1f, Duration - low - 35f);
            float back = Mathf.Clamp01(t / rest);
            pos = Vector3.Lerp(top, new Vector3(0f, 20f, 0f), back);
            rot = Quaternion.Euler(Mathf.Lerp(28f, 6f, back), 270f, 0f);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; Running = false; return; }
            Camera cam = Camera.main;
            if (cam == null) return;
            double now = clock.Elapsed.TotalSeconds;
            float t = (float)now;
            Path(t, reach, out Vector3 pos, out Quaternion rot);
            // the path's heights are over the ground under it: a city on a slope is not flown through its hillside
            if (ground != null) pos.y += ground.Y(ground.Ground(pos.x, pos.z));
            var marker = UnityEngine.Object.FindFirstObjectByType<GeoLocationRoot>();
            cam.transform.SetPositionAndRotation(pos, rot);
            if (t > 3f)
            {
                Frames.Add((float)(now - last));
                Split.Add(recorders.Select(x => x.isValid ? x.elapsedNanoseconds / 1e6f : -1f).ToArray());
                triSum += UnityStats.triangles;
                callSum += UnityStats.drawCalls;
                triMax = Math.Max(triMax, UnityStats.triangles);
                callMax = Math.Max(callMax, UnityStats.drawCalls);
                samples++;
            }
            last = now;
            if (t < Duration || marker == null) return;
            EditorApplication.update -= Tick;
            Running = false;
            var sorted = Frames.OrderByDescending(f => f).ToList();
            int worst = Mathf.Max(1, sorted.Count / 100);
            float avg = Frames.Average(), low = sorted.Take(worst).Average();
            Result = string.Format(CultureInfo.InvariantCulture,
                "| {0} | {1}×{2} | {3:0} | {4:0} | {5:0.00} M (most {6:0.00} M) | {7} (most {8}) | {9} MB | {10} MB |",
                label, Screen.width, Screen.height, 1f / avg, 1f / low, triSum / (double)samples / 1e6, triMax / 1e6, callSum / samples, callMax,
                Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024 * 1024), Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024));
            File.AppendAllText($"Temp/location_benchmark_{locationId}_split.txt", SplitReport());
            File.AppendAllText($"Temp/location_benchmark_{locationId}.txt", Result + "\n");
        }

        private static string SplitReport()
        {
            var ci = CultureInfo.InvariantCulture;
            var order = Enumerable.Range(0, Frames.Count).OrderByDescending(i => Frames[i]).ToList();
            var worst = order.Take(Mathf.Max(1, order.Count / 100)).ToList();
            string Means(IReadOnlyCollection<int> of) => string.Join(", ", Parts.Select((n, k) => n + " " + of.Average(i => Split[i][k]).ToString("0.00", ci)));
            return string.Format(ci, "{0}: {1} frames; median {2:0.00} ms, 99th {3:0.00} ms, longest {4}\n  all frames, ms: {5}\n  slowest 1%, ms: frame {6:0.00}, {7}\n",
                label, Frames.Count, Frames[order[order.Count / 2]] * 1000f, Frames[worst[^1]] * 1000f,
                string.Join(" ", order.Take(8).Select(i => (Frames[i] * 1000f).ToString("0", ci))), Means(order), worst.Average(i => Frames[i]) * 1000f, Means(worst));
        }
    }
}
