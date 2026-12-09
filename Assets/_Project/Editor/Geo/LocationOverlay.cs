using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// The overlay proof (LOCATIONS_PLAN.md §13, row 7): a picture of the generated scene from straight above, north
    /// up, with the map drawn over it: street centre-lines, building outlines, water and the Core's outline.
    /// </summary>
    public static class LocationOverlay
    {
        public static readonly Color32 Street = new(230, 40, 40, 255), Outline = new(255, 220, 0, 255), WaterLine = new(0, 220, 255, 255), CoreLine = new(255, 255, 255, 255);

        public static string PathOf(string locationId) => $"Docs/locations/{locationId}/overlay.png";

        /// <summary>Builds the location out to <paramref name="half"/> metres from its origin and writes the picture.</summary>
        public static string Write(string locationId, float half, int pixels = 4096, string path = null)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(locationId));
            var report = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions { RingLimit = half, FarZone = false, Colliders = false });
            try { return Write(db, report.Root, half, pixels, path ?? PathOf(locationId)); }
            finally { if (report.Root != null) Object.DestroyImmediate(report.Root); }
        }

        public static string Write(Geodatabase db, GameObject root, float half, int pixels, string path)
        {
            Scene home = root.scene;
            Scene stage = EditorSceneManager.NewPreviewScene();
            var made = new List<Object>();
            try
            {
                SceneManager.MoveGameObjectToScene(root, stage);
                var camGo = new GameObject("OverlayCamera");
                SceneManager.MoveGameObjectToScene(camGo, stage);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = stage;
                cam.orthographic = true;
                cam.orthographicSize = half;
                cam.aspect = 1f;
                cam.transform.SetPositionAndRotation(new Vector3(0, 3000f, 0), Quaternion.Euler(90f, 0f, 0f));      // looks down; north is up
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 8000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
                cam.enabled = false;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                var sunGo = new GameObject("OverlaySun");
                SceneManager.MoveGameObjectToScene(sunGo, stage);
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.4f;
                sun.transform.rotation = Quaternion.Euler(55f, 135f, 0f);

                var rt = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                made.Add(rt);
                cam.targetTexture = rt;
                bool fog = RenderSettings.fog;                       // the open scene's fog would hide everything from this height
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                try { cam.Render(); }
                finally { Unsupported.SetRenderSettingsUseFogNoDirty(fog); }
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
                made.Add(tex);
                tex.ReadPixels(new Rect(0, 0, pixels, pixels), 0, 0);
                RenderTexture.active = prev;
                cam.targetTexture = null;

                var px = tex.GetPixels32();
                Draw(db, px, pixels, half);
                tex.SetPixels32(px);
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                return path;
            }
            finally
            {
                if (root != null && home.IsValid()) SceneManager.MoveGameObjectToScene(root, home);
                foreach (var o in made) Object.DestroyImmediate(o);
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        /// <summary>A picture of a generated location from a place in it (metres east, up, north of the origin; up is over the ground there).</summary>
        public static string Picture(string locationId, Vector3 from, Vector3 euler, string path, float reach = 700f, int width = 1920, int height = 1080)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(locationId));
            var report = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions { RingLimit = reach, FarZone = false, Colliders = false });
            Scene home = report.Root.scene;
            Scene stage = EditorSceneManager.NewPreviewScene();
            var made = new List<Object>();
            try
            {
                SceneManager.MoveGameObjectToScene(report.Root, stage);
                var camGo = new GameObject("PictureCamera");
                SceneManager.MoveGameObjectToScene(camGo, stage);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = stage;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 6000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
                cam.enabled = false;
                from.y += db.Y(db.Ground(from.x, from.z));
                cam.transform.SetPositionAndRotation(from, Quaternion.Euler(euler));
                var sunGo = new GameObject("PictureSun");
                SceneManager.MoveGameObjectToScene(sunGo, stage);
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.5f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                made.Add(rt);
                cam.targetTexture = rt;
                bool fog = RenderSettings.fog;
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                try { cam.Render(); }
                finally { Unsupported.SetRenderSettingsUseFogNoDirty(fog); }
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                made.Add(tex);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = prev;
                cam.targetTexture = null;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, tex.EncodeToJPG(88));
                return path;
            }
            finally
            {
                foreach (var o in made) Object.DestroyImmediate(o);
                if (report.Root != null) Object.DestroyImmediate(report.Root);
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        /// <summary>Draws the map into a picture whose lower left corner is (-half, -half) metres and whose side is 2 × half.</summary>
        public static void Draw(Geodatabase db, Color32[] px, int size, float half)
        {
            float scale = size / (2f * half);
            void Line(Vector2 a, Vector2 b, Color32 c, int thick)
            {
                float x0 = (a.x + half) * scale, y0 = (a.y + half) * scale, x1 = (b.x + half) * scale, y1 = (b.y + half) * scale;
                if ((x0 < 0 && x1 < 0) || (y0 < 0 && y1 < 0) || (x0 >= size && x1 >= size) || (y0 >= size && y1 >= size)) return;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                    for (int dy = -(thick / 2); dy <= (thick - 1) / 2; dy++)
                        for (int dx = -(thick / 2); dx <= (thick - 1) / 2; dx++)
                        {
                            int x = cx + dx, y = cy + dy;
                            if (x >= 0 && y >= 0 && x < size && y < size) px[y * size + x] = c;
                        }
                }
            }
            void Ring(IReadOnlyList<Vector2> r, Color32 c, int thick)
            {
                for (int i = 0; i < r.Count; i++) Line(r[i], r[(i + 1) % r.Count], c, thick);
            }

            foreach (var w in db.Waters)
            {
                if (w.Outer != null) Ring(w.Outer, WaterLine, 1);
                else if (w.Path != null) for (int i = 1; i < w.Path.Length; i++) Line(w.Path[i - 1], w.Path[i], WaterLine, 1);
            }
            foreach (var b in db.Buildings)
            {
                Ring(b.Outer, Outline, 1);
                foreach (var h in b.Holes) Ring(h, Outline, 1);
            }
            foreach (var r in db.Roads)
                for (int i = 1; i < r.Centre.Length; i++)
                    Line(new Vector2(r.Centre[i - 1].x, r.Centre[i - 1].z), new Vector2(r.Centre[i].x, r.Centre[i].z), Street, 1);
            Ring(db.Core, CoreLine, 3);
        }

        [MenuItem("Ushqyr/Locations/Write Overlay (TestTown)")]
        private static void TestTown() => Debug.Log(Write("testtown", 200f, 2048));

        [MenuItem("Ushqyr/Locations/Write Overlay (Pilot City Core)")]
        private static void Pilot() => Debug.Log(Write("kz_kyzylorda_centre", 900f));
    }
}
