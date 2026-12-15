using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Ushqyr.Edu;
using Ushqyr.Game;
using Ushqyr.Geo;
using Ushqyr.Track;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Free flight over a generated location (LOCATIONS_PLAN.md §11): the flyable scene, its spawn points, its
    /// boundary and ceiling, and its place in the menu. The scene is generated and not kept in the repository; the
    /// location appears in the menu only on a PC where it has been generated.
    /// </summary>
    public static class LocationFlight
    {
        /// <summary>Locations offered for free flight, in menu order.</summary>
        public static readonly string[] Offered =
        {
            "kz_kyzylorda_centre", "kz_almaty_centre", "kz_astana_nurzhol", "kz_shymkent_centre",
            "kz_karaganda_centre", "kz_aktobe_centre", "kz_aktau_seafront", "kz_oskemen_strelka", "kz_pavlodar_embankment", "kz_turkistan_azret_sultan",
            "kz_nature_ile_alatau", "kz_nature_burabay", "kz_nature_charyn",
        };

        /// <summary>A natural place (L6), by its id: mountains to the horizon in clear air, no streets to race along.</summary>
        public static bool IsNature(string id) => id != null && id.Contains("kz_nature_");

        public const float CeilingOverGround = 250f, EdgeMargin = 50f, MinSpawns = 6;

        public static bool IsLocation(string environment) =>
            !string.IsNullOrEmpty(environment) && File.Exists(Path.Combine(Geodatabase.FolderOf(environment), "manifest.json"));

        public static string SceneName(string id) => "Flight_" + id;
        public static string ScenePath(string id) => $"{LocationScenes.FolderOf(id)}/{SceneName(id)}.unity";
        public static string TrackId(string id) => "free-" + id;
        public static string TrackPath(string id) => $"{Ushqyr.EditorTools.Builders.CourseLibrary.TrackDir}/{TrackId(id)}.json";

        /// <summary>How far the camera must see: the Far zone's skyline.</summary>
        public static float FarClip(string id)
        {
            var manifest = (Dictionary<string, object>)Json.Parse(File.ReadAllText(Path.Combine(Geodatabase.FolderOf(id), "manifest.json"), Encoding.UTF8));
            var zones = (Dictionary<string, object>)manifest["zones"];
            return (float)Json.Num(zones, "far_radius_m", 6000) * 1.15f;
        }

        /// <summary>
        /// The world of a location inside a track scene (called by <c>EnvironmentBuilder</c>): everything on the
        /// collision layer, a sun, the flight boundary on the location's marker, and the free-flight track written
        /// from what was built.
        /// </summary>
        public static void BuildWorld(string id, Transform parent, int layer)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(id));
            // the world is kept once, as a prefab over binary mesh files (D-L53): the scene holds an instance of it
            LocationWorld.Save(id, layer);
            var world = LocationWorld.Place(id, parent);

            Look(parent, "City_" + id);

            var track = Track(db, world);
            File.WriteAllText(TrackPath(id), track.ToJson().Replace("\r\n", "\n"));
            AssetDatabase.ImportAsset(TrackPath(id), ImportAssetOptions.ForceSynchronousImport);
            // and the gate courses that its streets allow (D-L55)
            if (!IsNature(id)) LocationCourses.WriteAll(db, world);
        }

        /// <summary>
        /// The light of a summer day (D15): a real sky with its own sun, light from that sky on every surface, haze
        /// that takes the far streets, and the camera's tone curve. The same art pass the hand-built venues use.
        /// The tone curve is an asset named after <paramref name="name"/>, written anew with each scene (git-ignored).
        /// </summary>
        public static void Look(Transform parent, string name)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.SetParent(parent, false);
            var ctx = new Ushqyr.EditorTools.Art.ArtContext { Scene = parent.gameObject.scene, Env = name, Environment = parent, Dressing = parent, Sun = sun };
            Ushqyr.EditorTools.Art.ArtPass.ApplyLook(ctx, new Ushqyr.EditorTools.Art.SceneLook
            {
                Hdri = "hilly_terrain_01_puresky",
                SkyExposure = 0.8f,
                AmbientIntensity = 1.15f,
                SunIntensity = 2.3f,
                SunTint = new Color(1f, 0.97f, 0.93f),
                ShadowStrength = 0.85f,
                // the Ring's edge, 2.5 km away, keeps most of its colour; the skyline 10 km away is haze. Mountain air is clearer: peaks show at 15 km
                FogDensity = IsNature(name) ? 0.00007f : 0.00016f,
                FogBrightness = 0.9f,
                PostExposure = 0f,
                Contrast = 12f,
                Saturation = -8f,
                BloomIntensity = 0.25f,
                Vignette = 0f,
            });
            // that sky's own sun is 11 degrees up, an evening; a city is looked at under a day's sun, from the same side
            float side = sun.transform.eulerAngles.y;
            sun.transform.rotation = Quaternion.Euler(46f, side, 0f);
            sun.shadowBias = 0.3f;               // the city is seen from far away: the shadow map's texels are metres wide
            sun.shadowNormalBias = 0.8f;
        }

        /// <summary>A picture of the open scene as the game draws it (sky, fog, shadows, tone curve), for looking at the look.</summary>
        public static string Shot(Vector3 from, Vector3 euler, string path, int width = 1600, int height = 900)
        {
            var go = new GameObject("ShotCamera") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = 70f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 60000f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.transform.SetPositionAndRotation(from, Quaternion.Euler(euler));
                var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
                data.renderPostProcessing = true;
                data.renderShadows = true;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(path, path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? tex.EncodeToPNG() : tex.EncodeToJPG(88));
                return path;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        public static float HighestGround(Geodatabase db)
        {
            float top = 0f, r = db.RingRadius;
            for (float x = -r; x <= r; x += 100f)
                for (float z = -r; z <= r; z += 100f)
                    if (x * x + z * z <= r * r) top = Mathf.Max(top, db.Y(db.Ground(x, z)));
            return top;
        }

        /// <summary>Generates the flyable scene of a location and lists it in the menu. The open scene is replaced.</summary>
        public static string Save(string id)
        {
            Directory.CreateDirectory(LocationScenes.FolderOf(id));
            string path = Ushqyr.EditorTools.Builders.TrackSceneBuilder.Build(id);
            WritePreview(id);
            Ushqyr.EditorTools.Builders.CatalogBuilder.BuildTracks();
            AssetDatabase.SaveAssets();
            return path;
        }

        public static string PreviewPath(string id) => $"{Ushqyr.EditorTools.Builders.CatalogBuilder.PreviewDir}/{TrackId(id)}.png";

        /// <summary>The picture beside the track in the menu: the open flight scene from 45 m over a point south-west of its origin, looking across the centre.</summary>
        public static string WritePreview(string id)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(id));
            var from = new Vector3(-120f, db.Y(db.Ground(-120f, -160f)) + 45f, -160f);
            Directory.CreateDirectory(Ushqyr.EditorTools.Builders.CatalogBuilder.PreviewDir);
            Shot(from, new Vector3(14f, 35f, 0f), PreviewPath(id), 640, 360);
            AssetDatabase.ImportAsset(PreviewPath(id));
            return PreviewPath(id);
        }

        [MenuItem("Ushqyr/Locations/Save Flight Scene (Pilot City)")]
        private static void SavePilot() => Debug.Log(Save("kz_kyzylorda_centre"));

        [MenuItem("Ushqyr/Locations/Save Flight Scene (Almaty)")]
        private static void SaveAlmaty() => Debug.Log(Save("kz_almaty_centre"));

        // ---------- the free-flight track ----------

        /// <summary>The free-flight track of a built location: its spawn points, found on what was built.</summary>
        public static TrackData Track(Geodatabase db, GameObject root)
        {
            Physics.SyncTransforms();
            var spawns = Spawns(db, root);
            var t = new TrackData { Id = TrackId(db.Id), Name = db.Id, Author = "Ushqyr", Environment = db.Id, Laps = 1, FreeFlight = true };
            t.Spawn = spawns[0];
            t.ExtraSpawns.AddRange(spawns.Skip(1));
            return t;
        }

        /// <summary>
        /// At least six places to start from: the centre, an open square and a park (for beginners), a rooftop, a view
        /// of a landmark, a street between buildings and a high overview. Every one is tested against the colliders.
        /// </summary>
        public static List<SpawnData> Spawns(Geodatabase db, GameObject root)
        {
            var finder = new Finder(db, root);
            var list = new List<SpawnData>();
            // a start is taken only if it is not beside one already taken; the caller then tries its next place
            bool Add(string name, Vector3? p, float yaw)
            {
                if (!p.HasValue || list.Any(s => Vector3.Distance(s.Position, p.Value) < 15f)) return false;
                list.Add(new SpawnData { Name = name, Position = Round(p.Value), Yaw = Mathf.Round(yaw) });
                return true;
            }

            Vector3 centre = finder.Ground(Vector2.zero, Mathf.Min(300f, db.RingRadius * 0.8f), null) ?? new Vector3(0f, finder.Top(0f, 0f) + 30f, 0f);
            bool wild = IsNature(db.Id);
            Add(wild ? "Centre" : "City centre", centre, finder.OpenYaw(centre));

            foreach (string kind in new[] { "square", "park" })
            {
                foreach (var area in db.Areas.Where(a => a.Kind == kind && a.Outer.Length >= 3 && db.InCore(Centroid(a.Outer))).OrderByDescending(a => Area(a.Outer)).ThenBy(a => a.Id, StringComparer.Ordinal).Take(3))
                {
                    var p = finder.Ground(Centroid(area.Outer), 120f, area.Outer);
                    if (p.HasValue && Add(kind == "square" ? "Town square" : "Park", p, finder.OpenYaw(p.Value))) break;
                }
            }

            var replaced = LandmarkLayer.Replaced(db);
            foreach (var b in db.Buildings.Where(b => !b.Part && !b.HasParts && !replaced.Contains(b.Id) && b.Outer.Length >= 3 && Area(b.Outer) >= 200f && db.InCore(Centroid(b.Outer)))
                         .OrderByDescending(b => b.Height).ThenBy(b => b.Id, StringComparer.Ordinal).Take(12))
            {
                var p = finder.Roof(Centroid(b.Outer), b.Outer);
                if (p.HasValue && Add("Rooftop", p, finder.OpenYaw(p.Value))) break;
            }

            // a view of a landmark; without one, of the largest building of the Core
            var sights = root.GetComponentsInChildren<GeoAnchor>().OrderBy(a => a.landmarkId, StringComparer.Ordinal)
                .Select(a => (name: "Landmark view", at: new Vector2(a.transform.position.x, a.transform.position.z), heading: a.heading, height: Mathf.Max(12f, db.Landmarks.Where(l => l.Id == a.landmarkId).Select(l => l.Height).FirstOrDefault()))).ToList();
            var largest = db.Buildings.Where(b => !b.Part && b.Outer.Length >= 3 && db.InCore(Centroid(b.Outer))).OrderByDescending(b => Area(b.Outer)).ThenBy(b => b.Id, StringComparer.Ordinal).FirstOrDefault();
            if (largest != null) sights.Add(("Building view", Centroid(largest.Outer), 0f, Mathf.Max(12f, largest.Height)));
            foreach (var s in sights)
            {
                var view = finder.View(s.at, s.heading, Mathf.Clamp(s.height * 1.2f, 15f, 60f));
                if (view.HasValue && Add(s.name, view.Value.position, view.Value.yaw)) break;
            }

            if (wild)
            {
                // the shore of the largest water of the hero area, and the foot and the top of its steepest rocks
                foreach (var w in db.Waters.Where(w => w.Outer != null && w.Outer.Length >= 3).OrderByDescending(w => Area(w.Outer)).Take(2))
                {
                    var shore = w.Outer.Where(p => db.InCore(p)).OrderBy(p => p.sqrMagnitude).ThenBy(p => p.x).Cast<Vector2?>().FirstOrDefault();
                    if (shore.HasValue && finder.Ground(shore.Value, 80f, null) is Vector3 s && Add("Shore", s, Mathf.Atan2(Centroid(w.Outer).x - s.x, Centroid(w.Outer).y - s.z) * Mathf.Rad2Deg)) break;
                }
                Vector2 high = Vector2.zero, low = Vector2.zero;
                var box = db.HeightCore;
                for (float x = box.West + 150f; x < box.West + box.Width * box.Step - 150f; x += 25f)
                    for (float z = box.South + 150f; z < box.North - 150f; z += 25f)
                    {
                        if (box.Sample(x, z) > box.Sample(high.x, high.y)) high = new Vector2(x, z);
                        if (box.Sample(x, z) < box.Sample(low.x, low.y)) low = new Vector2(x, z);
                    }
                Add("High ground", finder.Ground(high, 120f, null), Mathf.Atan2(-high.x, -high.y) * Mathf.Rad2Deg);
                if (finder.Ground(low, 150f, null) is Vector3 bottom) Add("Valley floor", bottom, finder.OpenYaw(bottom));
            }

            foreach (var street in finder.Streets().Take(40))
            {
                var p = finder.OnStreet(street, out float yaw);
                if (Add(wild ? "Road" : "Street", p, yaw)) break;
            }

            Add("Overview", new Vector3(centre.x, finder.Top(centre.x, centre.z) + 120f, centre.z), 0f);

            // a location with no park, no roof or no street still gets its six
            float d = Mathf.Min(250f, db.RingRadius * 0.45f);
            Vector2[] corners = { new(d, d), new(-d, -d), new(-d, d), new(d, -d) };
            for (int i = 0; list.Count < MinSpawns && i < corners.Length; i++)
            {
                var p = new Vector3(corners[i].x, finder.Top(corners[i].x, corners[i].y) + 60f, corners[i].y);
                if (!Physics.CheckSphere(p, 5f)) Add("Overview " + (i + 2), p, Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg);
            }
            return list;
        }

        private static Vector3 Round(Vector3 p) => new(Mathf.Round(p.x * 100f) / 100f, Mathf.Round(p.y * 100f) / 100f, Mathf.Round(p.z * 100f) / 100f);

        public static float Area(Vector2[] ring)
        {
            float a = 0f;
            for (int i = 0; i < ring.Length; i++) { Vector2 p = ring[i], q = ring[(i + 1) % ring.Length]; a += p.x * q.y - q.x * p.y; }
            return Mathf.Abs(a) * 0.5f;
        }

        public static Vector2 Centroid(Vector2[] ring)
        {
            float a = 0f, cx = 0f, cy = 0f;
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % ring.Length];
                float k = p.x * q.y - q.x * p.y;
                a += k; cx += (p.x + q.x) * k; cy += (p.y + q.y) * k;
            }
            if (Mathf.Abs(a) < 1e-6f) return ring.Aggregate(Vector2.zero, (s, p) => s + p) / ring.Length;
            return new Vector2(cx / (3f * a), cy / (3f * a));
        }

        /// <summary>Looks for places on what was built, with rays and overlap tests against its colliders.</summary>
        private sealed class Finder
        {
            private readonly Geodatabase db;
            private readonly Transform root;

            public Finder(Geodatabase db, GameObject root) { this.db = db; this.root = root.transform; }

            /// <summary>Which generated layer a collider belongs to ("Terrain", "Streets", "Buildings", …); "" if none.</summary>
            private string LayerOf(Collider c)
            {
                Transform t = c.transform;
                while (t != null && t.parent != root) t = t.parent;
                return t == null ? "" : t.name;
            }

            private bool Hit(float x, float z, out RaycastHit hit) => Physics.Raycast(new Vector3(x, 5000f, z), Vector3.down, out hit, 10000f);

            /// <summary>The height of whatever is highest at a place.</summary>
            public float Top(float x, float z) => Hit(x, z, out var hit) ? hit.point.y : db.Y(db.Ground(x, z));

            /// <summary>Open ground or street: nothing within 2.5 m beside it, nothing over it up to 40 m.</summary>
            private Vector3? OpenGround(float x, float z, float overhead, float room = 2.5f)
            {
                if (!Hit(x, z, out var hit)) return null;
                string layer = LayerOf(hit.collider);
                if (layer != "Terrain" && !layer.StartsWith("Street", StringComparison.Ordinal)) return null;
                if (hit.normal.y < 0.94f) return null;                                   // steeper than about 20°
                if (layer == "Terrain" && Wet(new Vector2(x, z))) return null;           // water stops no ray: the bed under it answers
                Vector3 p = hit.point;
                if (Physics.CheckSphere(p + Vector3.up * (room + 0.5f), room)) return null;
                if (Physics.CheckCapsule(p + Vector3.up * (room + 0.5f), p + Vector3.up * overhead, room)) return null;
                return p + Vector3.up * 0.15f;
            }

            /// <summary>Whether a place lies in a lake or a river of the map.</summary>
            private bool Wet(Vector2 q)
            {
                foreach (var w in db.Waters)
                {
                    if (w.Outer != null && w.Outer.Length >= 3)
                    {
                        if (GeoPolygon.Contains(w.Outer, q) && !(w.Holes != null && w.Holes.Any(h => GeoPolygon.Contains(h, q)))) return true;
                    }
                    else if (w.Path != null)
                        for (int i = 0; i + 1 < w.Path.Length; i++)
                        {
                            Vector2 a = w.Path[i], d = w.Path[i + 1] - a;
                            float t = d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude);
                            if ((a + d * t - q).sqrMagnitude < w.Width * w.Width * 0.25f) return true;
                        }
                }
                return false;
            }

            /// <summary>The open ground nearest to a place, within a distance and, if given, inside an outline.</summary>
            public Vector3? Ground(Vector2 around, float within, Vector2[] inside)
            {
                const float step = 4f;
                int n = Mathf.CeilToInt(within / step);
                var offsets = new List<(float d, int i, int j)>();
                for (int i = -n; i <= n; i++)
                    for (int j = -n; j <= n; j++)
                        if (i * i + j * j <= n * n) offsets.Add((i * i + j * j, i, j));
                foreach (var o in offsets.OrderBy(o => o.d).ThenBy(o => o.i).ThenBy(o => o.j))
                {
                    var q = new Vector2(around.x + o.i * step, around.y + o.j * step);
                    if (inside != null && !GeoPolygon.Contains(inside, q)) continue;
                    if (q.magnitude > db.RingRadius - 100f) continue;
                    var p = OpenGround(q.x, q.y, 40f);
                    if (p.HasValue) return p;
                }
                return null;
            }

            /// <summary>The direction with the longest free view from a place, of sixteen (degrees clockwise from north).</summary>
            public float OpenYaw(Vector3 from)
            {
                float best = -1f, yaw = 0f;
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f;
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    float free = Physics.SphereCast(from + Vector3.up * 1.5f, 1f, dir, out var hit, 400f) ? hit.distance : 400f;
                    if (free > best + 0.5f) { best = free; yaw = a; }
                }
                return yaw;
            }

            /// <summary>On a roof: the highest thing at the place is a building, and the place is free.</summary>
            public Vector3? Roof(Vector2 at, Vector2[] outline)
            {
                if (!GeoPolygon.Contains(outline, at) || !Hit(at.x, at.y, out var hit)) return null;
                if (LayerOf(hit.collider) != "Buildings" || hit.normal.y < 0.94f) return null;
                if (Physics.CheckSphere(hit.point + Vector3.up * 2f, 1.5f)) return null;
                return hit.point + Vector3.up * 0.15f;
            }

            /// <summary>A place in the air from which a sight is seen: before its front first, then from its other sides.</summary>
            public (Vector3 position, float yaw)? View(Vector2 sight, float heading, float up)
            {
                foreach (float turn in new[] { 0f, 180f, 90f, 270f })
                    foreach (float far in new[] { 70f, 100f, 50f, 130f })
                    {
                        float a = (heading + turn) * Mathf.Deg2Rad;
                        float x = sight.x + Mathf.Sin(a) * far, z = sight.y + Mathf.Cos(a) * far;
                        if (new Vector2(x, z).magnitude > db.RingRadius - 100f) continue;
                        var p = new Vector3(x, db.Y(db.Ground(x, z)) + up, z);
                        if (Physics.CheckSphere(p, 6f)) continue;
                        var target = new Vector3(sight.x, p.y, sight.y);
                        if (Physics.Raycast(p, (target - p).normalized, out var hit, far) && hit.distance < far * 0.6f) continue;   // something stands between
                        return (p, Mathf.Repeat(heading + turn + 180f, 360f));
                    }
                return null;
            }

            /// <summary>Streets of the Core with the most tall buildings beside their middle, best first.</summary>
            public IEnumerable<Vector2[]> Streets()
            {
                var tall = db.Buildings.Where(b => !b.Part && b.Outer.Length >= 3 && b.Height >= 9f).Select(b => Centroid(b.Outer)).ToList();
                var scored = new List<(int score, string id, Vector2[] path)>();
                foreach (var r in db.Roads)
                {
                    if (r.Bridge || r.Tunnel || r.Roundabout || r.Centre.Length < 2) continue;
                    if (r.Class != "primary" && r.Class != "secondary" && r.Class != "tertiary" && r.Class != "residential" && r.Class != "unclassified") continue;
                    float length = 0f;
                    for (int i = 1; i < r.Centre.Length; i++) length += Vector2.Distance(new Vector2(r.Centre[i].x, r.Centre[i].z), new Vector2(r.Centre[i - 1].x, r.Centre[i - 1].z));
                    if (length < 60f) continue;
                    var path = r.Centre.Select(c => new Vector2(c.x, c.z)).ToArray();
                    Vector2 mid = Along(path, 0.5f, out _);
                    if (db.InCore(mid)) scored.Add((tall.Count(c => (c - mid).sqrMagnitude < 40f * 40f), r.Id, path));
                }
                return scored.OrderByDescending(s => s.score).ThenBy(s => s.id, StringComparer.Ordinal).Select(s => s.path);
            }

            /// <summary>The point a share of the way along a line, and the direction of travel there (degrees clockwise from north).</summary>
            private static Vector2 Along(Vector2[] path, float share, out float yaw)
            {
                float length = 0f, walked = 0f;
                for (int i = 1; i < path.Length; i++) length += Vector2.Distance(path[i], path[i - 1]);
                yaw = 0f;
                for (int i = 1; i < path.Length; i++)
                {
                    float seg = Vector2.Distance(path[i], path[i - 1]);
                    if (seg < 1e-3f) continue;
                    yaw = Mathf.Repeat(Mathf.Atan2(path[i].x - path[i - 1].x, path[i].y - path[i - 1].y) * Mathf.Rad2Deg, 360f);
                    if (walked + seg >= length * share) return Vector2.Lerp(path[i - 1], path[i], (length * share - walked) / seg);
                    walked += seg;
                }
                return path[path.Length - 1];
            }

            /// <summary>On a carriageway, with nothing over it up to 12 m (wires hang lower than that).</summary>
            public Vector3? OnStreet(Vector2[] path, out float yaw)
            {
                yaw = 0f;
                foreach (float share in new[] { 0.5f, 0.42f, 0.58f, 0.34f, 0.66f, 0.26f, 0.74f })
                {
                    Vector2 at = Along(path, share, out yaw);
                    if (!db.InCore(at) || !Hit(at.x, at.y, out var hit) || !LayerOf(hit.collider).StartsWith("Street", StringComparison.Ordinal)) continue;
                    var p = OpenGround(at.x, at.y, 12f, 1.5f);
                    if (p.HasValue) return p;
                }
                return null;
            }
        }

        // ---------- the menu ----------

        /// <summary>Adds the generated locations to the catalogue: a venue with its card and its free-flight track.</summary>
        public static void AddToCatalog(TrackCatalog catalog)
        {
            foreach (string id in Offered)
            {
                if (!File.Exists(ScenePath(id)) || !File.Exists(TrackPath(id)) || !IsLocation(id)) continue;
                var card = Card(id);
                catalog.Tracks.Add(new TrackCatalog.Entry
                {
                    Id = TrackId(id), Environment = id, Variation = "Free flight", DisplayName = card.NameEn,
                    Description = IsNature(id) ? "No gates: fly anywhere over the valley. F / D-pad up switches between the start points, T resets."
                        : "No gates: fly anywhere over the city. F / D-pad up switches between the start points, T resets.",
                    Json = AssetDatabase.LoadAssetAtPath<TextAsset>(TrackPath(id)),
                    Preview = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ushqyr.EditorTools.Builders.CatalogBuilder.PreviewDir}/{TrackId(id)}.png"),
                });
                foreach (var kind in LocationCourses.Kinds)
                {
                    string course = LocationCourses.TrackPath(id, kind);
                    if (!File.Exists(course)) continue;
                    catalog.Tracks.Add(new TrackCatalog.Entry
                    {
                        Id = LocationCourses.TrackId(id, kind), Environment = id, Variation = kind.Name, DisplayName = card.NameEn + " " + kind.Name,
                        Description = kind == LocationCourses.Sprint
                            ? "A gate course along the city's real streets, low where the street is free and over the wires and trees where it is not. Trainer guidance recommended."
                            : "The long gate course: streets, hops over wires and trees, and two stretches flown over the roofs.",
                        Json = AssetDatabase.LoadAssetAtPath<TextAsset>(course),
                        Preview = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ushqyr.EditorTools.Builders.CatalogBuilder.PreviewDir}/{TrackId(id)}.png"),
                    });
                }
                catalog.Environments.Add(new TrackCatalog.EnvironmentScene
                {
                    Environment = id, SceneName = SceneName(id), DisplayName = card.NameEn,
                    Description = IsNature(id) ? "A real place built from open elevation and map data. The land follows the measured heights; single rocks and trees are typical, not copies."
                        : "A real city centre built from open map data. The streets and outlines follow the map; ordinary buildings are typical, not copies.",
                    Card = card,
                });
            }
        }

        /// <summary>The facts of the location card, from the geodatabase and the lock file.</summary>
        public static TrackCatalog.LocationCard Card(string id)
        {
            string folder = Geodatabase.FolderOf(id);
            var manifest = (Dictionary<string, object>)Json.Parse(File.ReadAllText(Path.Combine(folder, "manifest.json"), Encoding.UTF8));
            var zones = (Dictionary<string, object>)manifest["zones"];
            var origin = (Dictionary<string, object>)manifest["origin"];
            var card = new TrackCatalog.LocationCard
            {
                Has = true,
                HeightM = Mathf.Round((float)Json.Num(origin, "alt_msl", 0)),
                Lat = (float)Json.Num(origin, "lat", 0), Lon = (float)Json.Num(origin, "lon", 0),
                CoreKm2 = Mathf.Round((float)Json.Num(zones, "core_area_m2", 0) / 10000f) / 100f,
                SizeMb = Mathf.Round(Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")).Sum(f => new FileInfo(f).Length) / 10485.76f) / 100f,
                DataDate = DataDate(),
            };
            var names = manifest.TryGetValue("name", out object n) ? n as Dictionary<string, object> : null;
            card.NameKk = names != null ? Json.Str(names, "kk", id) : id;
            card.NameRu = names != null ? Json.Str(names, "ru", id) : id;
            card.NameEn = names != null ? Json.Str(names, "en", id) : id;
            string marks = Path.Combine(folder, "landmarks.json");
            if (File.Exists(marks))
            {
                var all = ((List<object>)Json.Parse(File.ReadAllText(marks, Encoding.UTF8))).Cast<Dictionary<string, object>>().ToList();
                // a plain mass and an Inspired building are both stand-ins: only a faithful model is the place itself
                card.StandIns = all.Count > 0 && all.All(l => Json.Str(l, "mode", "") != "faithful");
                var list = all.Select(l => (Dictionary<string, object>)l["name"]).ToList();
                card.LandmarksKk = list.Select(l => Json.Str(l, "kk", "")).ToArray();
                card.LandmarksRu = list.Select(l => Json.Str(l, "ru", "")).ToArray();
                card.LandmarksEn = list.Select(l => Json.Str(l, "en", "")).ToArray();
            }
            return card;
        }

        /// <summary>The day the map data were taken (the OpenStreetMap extract's own timestamp), as 2026-12-08.</summary>
        private static string DataDate()
        {
            const string path = "geo/sources.lock.json";
            if (!File.Exists(path)) return "";
            var lockFile = (Dictionary<string, object>)Json.Parse(File.ReadAllText(path, Encoding.UTF8));
            foreach (var s in ((List<object>)lockFile["sources"]).Cast<Dictionary<string, object>>())
            {
                if (Json.Str(s, "id", "") != "osm" || !(s.TryGetValue("files", out object f) && f is List<object> files) || files.Count == 0) continue;
                string stamp = Json.Str((Dictionary<string, object>)files[0], "data_timestamp", "");
                return stamp.Length >= 10 ? stamp.Substring(0, 10) : stamp;
            }
            return "";
        }
    }
}
