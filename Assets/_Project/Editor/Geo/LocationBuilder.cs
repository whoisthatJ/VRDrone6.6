using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Ushqyr.Geo;
using Debug = UnityEngine.Debug;

namespace Ushqyr.EditorTools.Geo
{
    [Flags]
    public enum LocationLayers
    {
        None = 0, Terrain = 1, Streets = 2, Buildings = 4, Vegetation = 8, Water = 16, Names = 32, Furniture = 64, Landmarks = 128, Rocks = 256,
        All = Terrain | Streets | Buildings | Vegetation | Water | Names | Furniture | Landmarks | Rocks,
    }

    public sealed class BuildOptions
    {
        /// <summary>Metres between ground samples in the Core and in the Ring.</summary>
        public float CoreStep = 2f, RingStep = 8f;
        /// <summary>Flat ground gets a coarser mesh: each step may double this many times while the mesh stays this close to the data (metres).</summary>
        public int Coarsen = 2;
        public float CoreError = 0.06f, RingError = 0.25f;
        /// <summary>Trees further than this outside the Core's ground are the simplest shape that still reads as a tree from the Core.</summary>
        public float SimpleTreesBeyond = 400f;
        /// <summary>A Ring ground chunk on a slope is drawn four times coarser from further than this (at High's detail setting); 0 = never.</summary>
        public float RingFarBeyond = 600f;
        /// <summary>The same for a Core ground chunk, and for a chunk of trees, which from further are the simplest shapes.</summary>
        public float CoreFarBeyond = 250f, TreesFarBeyond = 280f;
        /// <summary>Trees are not drawn from further than this at a detail setting of 1: from 3.6 km on High (1.5), from 1.7 km on Low (0.7).</summary>
        public float TreesSeenTo = 2400f;
        /// <summary>Generate features and Ring ground out to this distance from the origin; 0 = the whole Ring.</summary>
        public float RingLimit = 0f;
        public bool FarZone = true;
        public bool Colliders = true;
        public float ChunkSize = 200f;
        /// <summary>Outside the Core chunks are this many times larger.</summary>
        public float RingChunks = 2f;
    }

    public sealed class LayerReport
    {
        public string Layer;
        public int Objects, Triangles, Features;
        public string MeshHash;
        public double Seconds;
    }

    public sealed class BuildReport
    {
        public string LocationId, ContentHash;
        public readonly List<LayerReport> Layers = new();
        public readonly List<string> Notes = new();
        public GameObject Root;

        public int Triangles => Layers.Sum(l => l.Triangles);
        public int Objects => Layers.Sum(l => l.Objects);
        /// <summary>One value for the whole build: the same geodatabase and generator version always give the same.</summary>
        public string MeshHash => string.Join("-", Layers.Select(l => l.MeshHash));

        public override string ToString()
        {
            var sb = new StringBuilder($"{LocationId}: {Triangles} triangles in {Objects} objects\n");
            foreach (var l in Layers) sb.Append($"  {l.Layer}: {l.Features} features, {l.Triangles} triangles, {l.Objects} objects, {l.Seconds:0.0} s, hash {l.MeshHash}\n");
            foreach (string n in Notes) sb.Append("  note: " + n + "\n");
            return sb.ToString();
        }
    }

    /// <summary>What a layer generator works with: the data, where to put objects, and chunked mesh collectors.</summary>
    public sealed class BuildContext
    {
        public Geodatabase Db;
        public BuildOptions Options;
        public BuildReport Report;
        public Transform Root;                 // a generator may point this at its own child while it flushes
        public readonly List<string> StreetIds = new(), BuildingIds = new();
        /// <summary>Buildings a landmark's model stands in place of (empty when the landmarks are not being built).</summary>
        public HashSet<string> ReplacedByLandmarks = new();
        /// <summary>What the ground of each zone is drawn with (finest zone first), for what must look like the ground beside it. Empty when the terrain is not built.</summary>
        public readonly List<(Geodatabase.SurfaceRaster surface, Material material)> GroundLooks = new();
        private readonly Dictionary<(int, int, int), GeoMeshBuilder> chunks = new();

        public float Limit => Options.RingLimit > 0 ? Mathf.Min(Options.RingLimit, Db.RingRadius) : Db.RingRadius;
        public bool InReach(float x, float z) => Mathf.Abs(x) <= Limit && Mathf.Abs(z) <= Limit;
        public float GroundY(float x, float z) => Db.Y(Db.Ground(x, z));

        /// <summary>The collector of the chunk that holds (x, z). A feature goes whole into the chunk of its first point.</summary>
        public GeoMeshBuilder Chunk(float x, float z)
        {
            var key = ChunkKey(x, z);
            if (!chunks.TryGetValue(key, out var b)) chunks[key] = b = new GeoMeshBuilder();
            return b;
        }

        private readonly Dictionary<(int, int, int), GeoMeshBuilder> farChunks = new();

        /// <summary>The collector of the same chunk's simpler stand-in, drawn in its place from afar (see <see cref="Flush"/>'s farBeyond).</summary>
        public GeoMeshBuilder ChunkFar(float x, float z)
        {
            var key = ChunkKey(x, z);
            if (!farChunks.TryGetValue(key, out var b)) farChunks[key] = b = new GeoMeshBuilder();
            return b;
        }

        /// <summary>Draws <paramref name="near"/> to about <paramref name="metres"/> away and <paramref name="far"/> from there on (at a detail setting of 1).</summary>
        public static void SwapBeyond(GameObject near, GameObject far, float metres, float hideBeyond = 0f)
        {
            var a = near.GetComponent<Renderer>();
            var group = near.AddComponent<LODGroup>();
            float size = Mathf.Max(a.bounds.size.x, a.bounds.size.y, a.bounds.size.z);
            group.SetLODs(new[] { new LOD(Mathf.Clamp(size / (metres * 1.1547f), 0.02f, 0.95f), new[] { a }), new LOD(hideBeyond > metres ? Mathf.Clamp(size / (hideBeyond * 1.1547f), 0.001f, 0.9f) : 0f, new[] { far.GetComponent<Renderer>() }) });
            group.RecalculateBounds();
        }

        /// <summary>Whether a place lies over the Core's fine ground (the square around the Core's outline).</summary>
        public bool OverCore(float x, float z)
        {
            var c = Db.HeightCore;
            return x >= c.West && z >= c.South && x < c.West + c.Width * c.Step && z < c.South + c.Height * c.Step;
        }

        /// <summary>Chunks are <see cref="BuildOptions.ChunkSize"/> across over the Core's ground and twice that outside it, where things are only seen from afar.</summary>
        public (int, int, int) ChunkKey(float x, float z)
        {
            bool core = OverCore(x, z);
            float size = core ? Options.ChunkSize : Options.ChunkSize * Options.RingChunks;
            return (core ? 0 : 1, Mathf.FloorToInt(x / size), Mathf.FloorToInt(z / size));
        }

        /// <summary>Turns the collected chunks into objects under a child named after the layer, and clears them.</summary>
        public void Flush(string layer, LayerReport report, Material material, bool collider, float hideBeyond = 0f, bool shadows = true, float farBeyond = 0f)
        {
            var parent = new GameObject(layer).transform;
            parent.SetParent(Root, false);
            ulong hash = 1469598103934665603UL;
            foreach (var key in chunks.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ThenBy(k => k.Item3))
            {
                var b = chunks[key];
                if (b.IsEmpty) continue;
                var go = AddObject(parent, $"{layer}_{(key.Item1 == 0 ? "c" : "r")}_{key.Item2}_{key.Item3}", b, material, collider);
                if (!shadows) NoShadow(go);
                report.Objects++;
                report.Triangles += b.TriangleCount;
                unchecked { hash = (hash ^ b.Hash()) * 1099511628211UL; }
                // a stand-in is worth an object of its own only where it is much the lighter
                if (farBeyond > 0f && farChunks.TryGetValue(key, out var f) && !f.IsEmpty && f.TriangleCount < b.TriangleCount * 0.75f)
                {
                    var stand = AddObject(go.transform, go.name + "_far", f, material, false);
                    if (!shadows) NoShadow(stand);
                    SwapBeyond(go, stand, farBeyond, hideBeyond);
                    report.Objects++;
                    report.Triangles += f.TriangleCount;
                    unchecked { hash = (hash ^ f.Hash()) * 1099511628211UL; }
                }
                else if (hideBeyond > 0f) HideBeyond(go, hideBeyond);
            }
            report.MeshHash = hash.ToString("x16");
            chunks.Clear();
            farChunks.Clear();
        }

        /// <summary>Thin things a fast quad could pass through between two physics steps: each gets a capsule.</summary>
        public readonly List<(Vector3 from, Vector3 to, float radius)> Capsules = new();

        /// <summary>
        /// Turns the collected capsules into colliders under <paramref name="parent"/>, and clears them. Upright ones
        /// share one object per chunk; a slanted one (a wire) needs its own object, because a capsule lies along an axis.
        /// </summary>
        public int FlushCapsules(Transform parent)
        {
            int count = Capsules.Count;
            if (count == 0 || !Options.Colliders) { Capsules.Clear(); return 0; }
            var holder = new GameObject("Capsules") { isStatic = true }.transform;
            holder.SetParent(parent, false);
            var upright = new Dictionary<(int, int, int), GameObject>();
            int n = 0;
            foreach (var (from, to, radius) in Capsules)
            {
                Vector3 run = to - from;
                float length = run.magnitude;
                if (length < 1e-3f) continue;
                if (Mathf.Abs(run.x) < 1e-3f && Mathf.Abs(run.z) < 1e-3f)
                {
                    var key = ChunkKey(from.x, from.z);
                    if (!upright.TryGetValue(key, out var go))
                    {
                        upright[key] = go = new GameObject($"Upright_{(key.Item1 == 0 ? "c" : "r")}_{key.Item2}_{key.Item3}") { isStatic = true };
                        go.transform.SetParent(holder, false);
                    }
                    var c = go.AddComponent<CapsuleCollider>();
                    c.direction = 1;
                    c.center = (from + to) * 0.5f;
                    c.radius = radius;
                    c.height = length + 2f * radius;
                }
                else
                {
                    var go = new GameObject("Wire_" + n++) { isStatic = true };
                    go.transform.SetParent(holder, false);
                    go.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, run / length));
                    var c = go.AddComponent<CapsuleCollider>();
                    c.direction = 1;
                    c.radius = radius;
                    c.height = length + 2f * radius;
                }
            }
            Capsules.Clear();
            return count;
        }

        /// <summary>Stops drawing an object when the camera is further than about <paramref name="metres"/> from it (at a 60° view).</summary>
        public static void HideBeyond(GameObject go, float metres)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            var group = go.AddComponent<LODGroup>();
            float size = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y, renderer.bounds.size.z);
            float share = Mathf.Clamp(size / (metres * 1.1547f), 0.01f, 0.9f);          // the object's height on screen at that distance
            group.SetLODs(new[] { new LOD(share, new[] { renderer }) });
            group.RecalculateBounds();
        }

        /// <summary>What lies on the ground throws no shadow of its own: drawing it into the shadow maps is work for nothing.</summary>
        public static void NoShadow(GameObject go) => go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        public static GameObject AddObject(Transform parent, string name, GeoMeshBuilder b, Material material, bool collider)
        {
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(parent, false);
            var mesh = b.ToMesh(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
    }

    public interface ILayerGenerator
    {
        LocationLayers Layer { get; }
        void Generate(BuildContext ctx, LayerReport report);
    }

    /// <summary>
    /// Builds a location's world from its geodatabase (LOCATIONS_PLAN.md §8). Each layer can be re-run alone. The
    /// result is a root object with a <see cref="GeoLocationRoot"/>; nothing generated is saved into the project here.
    /// </summary>
    public static class LocationBuilder
    {
        public const int GeneratorVersion = 1;

        public static readonly ILayerGenerator[] Generators =
        {
            new TerrainLayer(), new WaterLayer(), new StreetLayer(), new BuildingLayer(), new VegetationLayer(), new NamesLayer(), new FurnitureLayer(), new LandmarkLayer(), new RockLayer(),
        };

        public static BuildReport Build(string locationId, LocationLayers layers = LocationLayers.All, BuildOptions options = null) =>
            Build(Geodatabase.Load(Geodatabase.FolderOf(locationId)), layers, options);

        public static BuildReport Build(Geodatabase db, LocationLayers layers, BuildOptions options)
        {
            options ??= new BuildOptions();
            var report = new BuildReport { LocationId = db.Id, ContentHash = db.ContentHash };
            var root = new GameObject("Location_" + db.Id);
            report.Root = root;
            var ctx = new BuildContext { Db = db, Options = options, Report = report, Root = root.transform };
            if ((layers & LocationLayers.Landmarks) != 0) ctx.ReplacedByLandmarks = LandmarkLayer.Replaced(db);
            foreach (var g in Generators)
            {
                if ((layers & g.Layer) == 0 || (g.Layer == LocationLayers.Rocks && db.Rocks.Count == 0)) continue;
                var lr = new LayerReport { Layer = g.Layer.ToString(), MeshHash = "0" };
                var sw = Stopwatch.StartNew();
                g.Generate(ctx, lr);
                lr.Seconds = sw.Elapsed.TotalSeconds;
                report.Layers.Add(lr);
            }
            report.Notes.Sort(StringComparer.Ordinal);
            if (db.Roads.Any(r => r.Tunnel)) report.Notes.Add($"{db.Roads.Count(r => r.Tunnel)} tunnels are not generated");
            // Everything is already merged per cell, so Unity's own static batching has nothing to add: it would keep a
            // second copy of every mesh, and it does not carry the byte-sized directions of these meshes (the city
            // came out unlit in play mode). The other static flags stay.
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0) GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
            }
            var marker = root.AddComponent<GeoLocationRoot>();
            marker.locationId = db.Id;
            marker.contentHash = db.ContentHash;
            marker.generatorVersion = GeneratorVersion;
            marker.originLat = db.OriginLat;
            marker.originLon = db.OriginLon;
            marker.originAlt = db.OriginAlt;
            marker.coreAreaM2 = db.CoreArea;
            marker.streetIds = ctx.StreetIds.ToArray();
            marker.buildingIds = ctx.BuildingIds.ToArray();
            marker.skippedNotes = report.Notes.ToArray();
            return report;
        }

        [MenuItem("Ushqyr/Locations/Build TestTown Here")]
        private static void BuildTestTown() => Debug.Log(Build("testtown").ToString());

        [MenuItem("Ushqyr/Locations/Build Pilot City Core Here (Kyzylorda)")]
        private static void BuildPilot() => Debug.Log(Build("kz_kyzylorda_centre", LocationLayers.All, new BuildOptions { RingLimit = 900f, FarZone = false }).ToString());

        /// <summary><c>-executeMethod Ushqyr.EditorTools.Geo.LocationBuilder.BuildFromCommandLine -location &lt;id&gt; -layers &lt;list or all&gt;</c></summary>
        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string id = null, list = "all";
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-location") id = args[i + 1];
                if (args[i] == "-layers") list = args[i + 1];
            }
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("-location <id> is required");
            var layers = LocationLayers.None;
            if (list == "all") layers = LocationLayers.All;
            else foreach (string name in list.Split(',')) layers |= (LocationLayers)Enum.Parse(typeof(LocationLayers), name.Trim(), true);
            Debug.Log(Build(id, layers).ToString());
        }
    }
}
