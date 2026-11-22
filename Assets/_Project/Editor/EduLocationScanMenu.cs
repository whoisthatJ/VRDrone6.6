using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Ushqyr.Edu;

namespace Ushqyr.EditorTools
{
    /// <summary>
    /// The location analyzer of EDU_PLAN §7. In play mode, with an exercise open in a place (any exercise: its start
    /// point is the place's own), "Ushqyr &gt; Edu &gt; Scan This Place" writes that place's profile and its map from
    /// above to StreamingAssets/Edu/Locations. Scenarios lay themselves out from those files, so a place that has
    /// been changed has to be scanned again.
    /// </summary>
    public static class EduLocationScanMenu
    {
        public const string Folder = "Edu/Locations";
        private const int MapSize = 768;

        [MenuItem("Ushqyr/Edu/Scan This Place")]
        private static void ScanFromMenu() => Debug.Log("[Edu] " + ScanCurrent());

        /// <summary>Scans the place of the exercise that is open now; returns what it found in a line.</summary>
        public static string ScanCurrent()
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            if (!Application.isPlaying || runner == null) return "Open an exercise in the place first (play mode): its start point is the place's own.";
            string place = runner.Activity.Setup.Place;
            if (string.IsNullOrEmpty(place)) return "The exercise that is open names no place.";
            string folder = Path.Combine(Application.streamingAssetsPath, Folder);
            Directory.CreateDirectory(folder);
            FlightFrame frame = runner.Frame;
            LocationProfile profile = EduLocationScan.Scan(place, frame);
            string file = Path.Combine(folder, place + ".json");
            File.WriteAllText(file, profile.ToJson());
            profile = LocationProfile.Parse(File.ReadAllText(file)); // as the simulator will read it

            // The map: straight down on the same square; the top of the picture is ahead of the start point. Under a
            // roof the camera hangs just below it.
            float half = (float)(profile.Half * profile.Step + profile.Step * 0.5);
            double roof = profile.RoofNear(20);
            float up = roof < LocationProfile.OpenSky ? (float)roof - 0.3f : 380f;
            var go = new GameObject("Map Camera");
            var texture = new Texture2D(MapSize, MapSize, TextureFormat.RGB24, false);
            var target = new RenderTexture(MapSize, MapSize, 24);
            bool fog = RenderSettings.fog;
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = half;
                camera.aspect = 1f;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = up + 40f;
                go.transform.SetPositionAndRotation(new Vector3(frame.X, frame.Y + up, frame.Z), Quaternion.Euler(90f, frame.HeadingDeg, 0f));
                RenderSettings.fog = false;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, MapSize, MapSize), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, place + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(go);
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(texture);
            }

            int reach = 0, roofed = 0, walls = 0;
            for (int c = 0; c < profile.Ground.Length; c++)
            {
                if (profile.WallE[c] > 0.6) walls++;
                if (profile.WallN[c] > 0.6) walls++;
                if (!profile.Reach[c]) continue;
                reach++;
                if (profile.Ceiling[c] < LocationProfile.OpenSky) roofed++;
            }
            var tall = new List<LocationStructure>(profile.Structures);
            tall.Sort((a, b) => b.Height.CompareTo(a.Height));
            string tallest = tall.Count > 0 ? ", the tallest " + tall[0].Height.ToString("0") + " m" : "";
            return place + ": " + (reach * profile.Step * profile.Step / 10000.0).ToString("0.0") + " ha of open ground can be reached from the start (" + roofed + " cells of it under a roof, "
                   + (roof >= LocationProfile.OpenSky ? "open sky at the start" : "a roof " + roof.ToString("0.0") + " m over the start") + "), " + walls + " walls and fences, "
                   + profile.Structures.Count + " tall structures" + tallest + ". Written to " + file;
        }
    }
}
