using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Ushqyr.Edu;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// The <see cref="LocationProfile"/> of a generated location, made from its geodatabase and not by scanning a
    /// scene (LOCATIONS_PLAN.md §11): the ground, what stands on it and how tall, where on Earth the place is, the
    /// air's density there, and a 2 m obstacle map of the Core. The frame is the free-flight track's first start:
    /// x to its right, z ahead. Written beside the hand-built venues' profiles, with a map picture.
    /// </summary>
    public static class LocationProfileExport
    {
        public const string Folder = "Assets/StreamingAssets/Edu/Locations";
        public const int MapPx = 606;
        /// <summary>Under a tree the free air is the bare trunk: this share of the tree's height (as VegetationLayer builds it).</summary>
        public const float BareShare = 0.35f;

        public static string PathOf(string id) => $"{Folder}/{id}.json";

        /// <summary>The start the profile is measured from: the first start of the location's free-flight track.</summary>
        public static (Vector2 at, float yaw) Start(string id)
        {
            var track = Ushqyr.Edu.Json.ParseObject(File.ReadAllText(LocationFlight.TrackPath(id)));
            var spawn = Ushqyr.Edu.Json.Obj(track, "Spawn");
            var pos = Ushqyr.Edu.Json.Obj(spawn, "Position");
            return (new Vector2((float)Ushqyr.Edu.Json.Num(pos, "x", 0), (float)Ushqyr.Edu.Json.Num(pos, "z", 0)), (float)Ushqyr.Edu.Json.Num(spawn, "Yaw", 0));
        }

        public static LocationProfile Make(Geodatabase db, string id, Vector2 start, float yawDeg)
        {
            var p = new LocationProfile { Place = id };
            float yaw = yawDeg * Mathf.Deg2Rad, cos = Mathf.Cos(yaw), sin = Mathf.Sin(yaw);
            Vector2 World(double x, double z) => new Vector2(start.x + (float)x * cos + (float)z * sin, start.y - (float)x * sin + (float)z * cos);
            float ground0 = db.Ground(start.x, start.y);

            // what stands where: buildings by their outlines, trees by their crowns, found through a coarse grid
            const float bin = 50f;
            var buildings = new Dictionary<(int, int), List<Geodatabase.Building>>();
            foreach (var b in db.Buildings)
            {
                if (b.Outer == null || b.Outer.Length < 3 || b.HasParts) continue;
                float x0 = b.Outer.Min(v => v.x), x1 = b.Outer.Max(v => v.x), z0 = b.Outer.Min(v => v.y), z1 = b.Outer.Max(v => v.y);
                for (int i = Mathf.FloorToInt(x0 / bin); i <= Mathf.FloorToInt(x1 / bin); i++)
                    for (int j = Mathf.FloorToInt(z0 / bin); j <= Mathf.FloorToInt(z1 / bin); j++)
                    {
                        if (!buildings.TryGetValue((i, j), out var list)) buildings[(i, j)] = list = new List<Geodatabase.Building>();
                        list.Add(b);
                    }
            }
            var trees = new Dictionary<(int, int), List<Geodatabase.Tree>>();
            foreach (var t in db.Trees)
            {
                float r = Mathf.Clamp(t.Crown, 1.5f, 14f) * 0.5f;
                for (int i = Mathf.FloorToInt((t.Position.x - r) / bin); i <= Mathf.FloorToInt((t.Position.x + r) / bin); i++)
                    for (int j = Mathf.FloorToInt((t.Position.y - r) / bin); j <= Mathf.FloorToInt((t.Position.y + r) / bin); j++)
                    {
                        if (!trees.TryGetValue((i, j), out var list)) trees[(i, j)] = list = new List<Geodatabase.Tree>();
                        list.Add(t);
                    }
            }
            // the top of what stands at a point, and the free air under it (0 inside a building)
            void At(Vector2 w, out float top, out float air)
            {
                top = 0f;
                air = (float)LocationProfile.OpenSky;
                var key = (Mathf.FloorToInt(w.x / bin), Mathf.FloorToInt(w.y / bin));
                if (buildings.TryGetValue(key, out var bs))
                    foreach (var b in bs)
                    {
                        if (!GeoPolygon.Contains(b.Outer, w)) continue;
                        if (b.Holes != null && b.Holes.Any(h => GeoPolygon.Contains(h, w))) continue;
                        top = Mathf.Max(top, b.Height);
                        air = Mathf.Min(air, b.MinHeight > 2.5f ? b.MinHeight : 0f);
                    }
                if (trees.TryGetValue(key, out var ts))
                    foreach (var t in ts)
                    {
                        float r = Mathf.Clamp(t.Crown, 1.5f, 14f) * 0.5f, h = Mathf.Clamp(t.Height, 2f, 45f);
                        if ((t.Position - w).sqrMagnitude > r * r) continue;
                        top = Mathf.Max(top, h);
                        air = Mathf.Min(air, (t.Position - w).sqrMagnitude < 0.36f ? 0f : h * BareShare);
                    }
            }

            int cells = p.Side * p.Side;
            p.Ground = new double[cells];
            p.Ceiling = new double[cells];
            p.Top = new double[cells];
            p.WallE = new double[cells];
            p.WallN = new double[cells];
            for (int c = 0; c < cells; c++)
            {
                p.Centre(c, out double x, out double z);
                Vector2 w = World(x, z);
                p.Ground[c] = Math.Round(db.Ground(w.x, w.y) - ground0, 1);
                At(w, out float top, out float air);
                p.Top[c] = Math.Round(top, 1);
                p.Ceiling[c] = air >= LocationProfile.OpenSky ? LocationProfile.OpenSky : Math.Round(air, 1);
            }

            p.HasGeo = true;
            // the start's place on Earth, from the origin's: metres north and east on a sphere are close enough over a few kilometres
            p.Latitude = db.OriginLat + start.y / 111320.0;
            p.Longitude = db.OriginLon + start.x / (111320.0 * Math.Cos(db.OriginLat * Math.PI / 180.0));
            p.AltitudeMsl = Math.Round(ground0, 1);
            p.NorthHeadingDeg = yawDeg;
            p.AirDensity = Math.Round(LocationProfile.StandardDensity(ground0), 4);
            p.Flags.AddRange(new[] { "generated", "real_place", "outdoor", "free_flight" });

            // the obstacle map: the Core, as far as its farthest corner is from the start
            float reach = db.Core.Max(v => Mathf.Max(Mathf.Abs(v.x - start.x), Mathf.Abs(v.y - start.y))) * 1.42f;
            p.ObstacleHalf = Mathf.Clamp(Mathf.CeilToInt(reach / (float)p.ObstacleStep), 1, 400);
            p.Obstacles = new byte[p.ObstacleSide * p.ObstacleSide];
            for (int j = 0; j < p.ObstacleSide; j++)
                for (int i = 0; i < p.ObstacleSide; i++)
                {
                    At(World((i - p.ObstacleHalf) * p.ObstacleStep, (j - p.ObstacleHalf) * p.ObstacleStep), out float top, out _);
                    p.Obstacles[j * p.ObstacleSide + i] = (byte)Mathf.Clamp(Mathf.CeilToInt(top * 2f), 0, 255);
                }
            p.FindReach();
            p.FindStructures();
            return p;
        }

        /// <summary>The map picture: the profile's square from above, ahead of the start at the top; ground by its kind, buildings, trees.</summary>
        public static Texture2D Map(Geodatabase db, LocationProfile p, Vector2 start, float yawDeg)
        {
            float yaw = yawDeg * Mathf.Deg2Rad, cos = Mathf.Cos(yaw), sin = Mathf.Sin(yaw);
            float half = (float)(p.Half * p.Step + p.Step * 0.5);
            var px = new Color32[MapPx * MapPx];
            for (int v = 0; v < MapPx; v++)
                for (int u = 0; u < MapPx; u++)
                {
                    float x = ((u + 0.5f) / MapPx * 2f - 1f) * half, z = ((v + 0.5f) / MapPx * 2f - 1f) * half;
                    var w = new Vector2(start.x + x * cos + z * sin, start.y - x * sin + z * cos);
                    Color32 c = GeoPalette.Colour(db.SurfaceAt(w.x, w.y));
                    double top = p.ObstacleAt(x, z);
                    int cell = p.Cell(x, z);
                    if (top > 0 && cell >= 0 && p.Ceiling[cell] <= 0) c = new Color32(96, 92, 90, 255);                 // a building
                    else if (top > 0) c = new Color32(70, 110, 62, 255);                                                // a crown
                    px[v * MapPx + u] = c;
                }
            var tex = new Texture2D(MapPx, MapPx, TextureFormat.RGB24, false);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static string Export(string id)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(id));
            var (start, yaw) = Start(id);
            LocationProfile p = Make(db, id, start, yaw);
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOf(id), p.ToJson());
            p = LocationProfile.Parse(File.ReadAllText(PathOf(id)));          // as the simulator will read it
            var map = Map(db, p, start, yaw);
            File.WriteAllBytes($"{Folder}/{id}.png", map.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(map);
            AssetDatabase.Refresh();
            int reach = p.Reach.Count(r => r);
            return $"{id}: {reach * p.Step * p.Step / 10000.0:0.0} ha of open ground reached from the start, {p.Structures.Count} tall structures"
                   + (p.Structures.Count > 0 ? $" (the tallest {p.Structures.Max(s => s.Height):0} m)" : "")
                   + $", {p.AltitudeMsl:0} m above sea level, air {p.AirDensity:0.000} kg/m³, obstacle map {p.ObstacleSide}×{p.ObstacleSide} cells of {p.ObstacleStep:0} m. Written to {PathOf(id)}";
        }

        [MenuItem("Ushqyr/Locations/Export Location Profile (Pilot City)")]
        private static void Pilot() => Debug.Log(Export("kz_kyzylorda_centre"));
    }
}
