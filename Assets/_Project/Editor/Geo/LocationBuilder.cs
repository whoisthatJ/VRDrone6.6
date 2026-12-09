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
        None = 0, Terrain = 1, Streets = 2, Buildings = 4, Vegetation = 8, Water = 16,
        All = Terrain | Streets | Buildings | Vegetation | Water,
    }

    public sealed class BuildOptions
    {
        /// <summary>Metres between ground samples in the Core and in the Ring.</summary>
        public float CoreStep = 2f, RingStep = 8f;
        /// <summary>Generate features and Ring ground out to this distance from the origin; 0 = the whole Ring.</summary>
        public float RingLimit = 0f;
        public bool FarZone = true;
        public bool Colliders = true;
        public float ChunkSize = 200f;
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
        public Transform Root;
        public readonly List<string> StreetIds = new(), BuildingIds = new();
        private readonly Dictionary<(int, int), GeoMeshBuilder> chunks = new();

        public float Limit => Options.RingLimit > 0 ? Mathf.Min(Options.RingLimit, Db.RingRadius) : Db.RingRadius;
        public bool InReach(float x, float z) => Mathf.Abs(x) <= Limit && Mathf.Abs(z) <= Limit;
        public float GroundY(float x, float z) => Db.Y(Db.Ground(x, z));

        /// <summary>The collector of the chunk that holds (x, z). A feature goes whole into the chunk of its first point.</summary>
        public GeoMeshBuilder Chunk(float x, float z)
        {
            var key = (Mathf.FloorToInt(x / Options.ChunkSize), Mathf.FloorToInt(z / Options.ChunkSize));
            if (!chunks.TryGetValue(key, out var b)) chunks[key] = b = new GeoMeshBuilder();
            return b;
        }

        /// <summary>Turns the collected chunks into objects under a child named after the layer, and clears them.</summary>
        public void Flush(string layer, LayerReport report, Material material, bool collider)
        {
            var parent = new GameObject(layer).transform;
            parent.SetParent(Root, false);
            ulong hash = 1469598103934665603UL;
            foreach (var key in chunks.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2))
            {
                var b = chunks[key];
                if (b.IsEmpty) continue;
                AddObject(parent, $"{layer}_{key.Item1}_{key.Item2}", b, material, collider);
                report.Objects++;
                report.Triangles += b.TriangleCount;
                unchecked { hash = (hash ^ b.Hash()) * 1099511628211UL; }
            }
            report.MeshHash = hash.ToString("x16");
            chunks.Clear();
        }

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
            new TerrainLayer(), new WaterLayer(), new StreetLayer(), new BuildingLayer(), new VegetationLayer(),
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
            foreach (var g in Generators)
            {
                if ((layers & g.Layer) == 0) continue;
                var lr = new LayerReport { Layer = g.Layer.ToString(), MeshHash = "0" };
                var sw = Stopwatch.StartNew();
                g.Generate(ctx, lr);
                lr.Seconds = sw.Elapsed.TotalSeconds;
                report.Layers.Add(lr);
            }
            if (db.Roads.Any(r => r.Tunnel)) report.Notes.Add($"{db.Roads.Count(r => r.Tunnel)} tunnels are not generated");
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
