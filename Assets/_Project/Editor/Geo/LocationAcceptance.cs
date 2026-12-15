using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Ushqyr.Geo;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Measures a generated location against acceptance tests 2–7 of LOCATIONS_PLAN.md §13 and writes the result to
    /// <c>Docs/locations/&lt;id&gt;/acceptance.md</c>. Everything is measured on the generated meshes, not on the data
    /// they were made from.
    /// </summary>
    public static class LocationAcceptance
    {
        public sealed class Row
        {
            public int Number;
            public string Test, Measured;
            public bool Pass;
        }

        public sealed class Result
        {
            public string LocationId;
            public readonly List<Row> Rows = new();
            public bool Pass => Rows.All(r => r.Pass);
        }

        public static string PathOf(string id) => $"Docs/locations/{id}/acceptance.md";

        /// <summary>Builds the location out to <paramref name="reach"/> metres (0 = the whole Ring) and measures it.</summary>
        public static Result Run(string locationId, float reach = 0f, bool write = true)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(locationId));
            var report = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions { RingLimit = reach, FarZone = false, Colliders = false });
            try
            {
                var result = Measure(db, report);
                if (write) Write(db, report, result, PathOf(locationId));
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(report.Root); }
        }

        private static string F(float v, string format = "0.0") => v.ToString(format, CultureInfo.InvariantCulture);

        public static Result Measure(Geodatabase db, BuildReport report)
        {
            var result = new Result { LocationId = db.Id };
            var marker = report.Root.GetComponent<GeoLocationRoot>();
            var core = db.Core;
            bool InCore(float x, float z) => GeoPolygon.Contains(core, new Vector2(x, z));

            // 2: area by the outline
            float area = Mathf.Abs(GeoPolygon.SignedArea(core));
            bool city = db.Kind == "city";
            result.Rows.Add(new Row
            {
                Number = 2, Test = "Area", Pass = !city || area >= 1_000_000f,
                Measured = $"Core {F(area / 1e6f, "0.000")} km² by its outline" + (city ? " (at least 1.00 km² is required)" : " (a natural location: the 1 km² rule is for cities)"),
            });

            // 3: every mapped street of the Core exists
            var built = new HashSet<string>(marker.streetIds);
            int wanted = 0, there = 0, tunnels = 0;
            var missing = new List<string>();
            foreach (var r in db.Roads)
            {
                if (!r.Centre.Any(c => InCore(c.x, c.z))) continue;
                float length = 0;
                for (int i = 1; i < r.Centre.Length; i++) length += Vector2.Distance(new Vector2(r.Centre[i].x, r.Centre[i].z), new Vector2(r.Centre[i - 1].x, r.Centre[i - 1].z));
                if (r.Class == "service" && length <= 30f) continue;
                if (r.Tunnel) { tunnels++; continue; }
                wanted++;
                if (built.Contains(r.Id)) there++; else missing.Add(r.Id);
            }
            result.Rows.Add(new Row
            {
                Number = 3, Test = "Streets: complete", Pass = there == wanted,
                Measured = $"{there} of {wanted} mapped streets and paths of the Core are in the scene" + (tunnels > 0 ? $"; {tunnels} tunnels are skipped, as the plan says" : "")
                           + (missing.Count > 0 ? "; missing: " + string.Join(", ", missing.Take(10)) : ""),
            });

            // 4: the street surface is under the map's centre-line (measured on the street meshes, every other point)
            var streets = new SurfaceIndex(report.Root.transform.Find("Streets"), 25f);
            int points = 0, on = 0;
            foreach (var r in db.Roads)
            {
                if (r.Tunnel) continue;
                for (int i = 0; i < r.Centre.Length; i += 2)
                {
                    var c = r.Centre[i];
                    if (!InCore(c.x, c.z)) continue;
                    points++;
                    float want = db.Y(c.y) + (r.Level > 0 ? 0f : StreetLayer.LiftAt(db, c.x, c.z));
                    if (streets.HasSurfaceAt(c.x, c.z, want, 0.3f)) on++;
                }
            }
            float share = points == 0 ? 1f : on / (float)points;
            result.Rows.Add(new Row
            {
                Number = 4, Test = "Streets: position", Pass = share >= 0.95f,
                Measured = $"the generated surface lies under the map's centre-line at {F(share * 100f)}% of {points} sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height)",
            });

            // 5: names on plates equal the snapshot's
            var labels = report.Root.transform.Find("Names")?.GetComponent<GeoLabels>();
            var texts = new HashSet<string>((labels?.plates ?? new GeoLabels.Plate[0]).Select(p => p.text));
            int named = 0, said = 0;
            var silent = new List<string>();
            var scraps = new List<string>();
            foreach (var r in db.Roads)
            {
                if (r.Name == null || r.Tunnel || r.Level > 0 || StreetLayer.IsWalk(r.Class) || !r.Centre.Any(c => InCore(c.x, c.z))) continue;
                string[] lines = GeoNames.PlateLines(r.Name);
                if (lines.Length == 0) continue;
                bool onAPlate = texts.Contains(string.Join("\n", lines));
                float metres = 0;
                for (int i = 1; i < r.Centre.Length; i++) metres += Vector2.Distance(new Vector2(r.Centre[i].x, r.Centre[i].z), new Vector2(r.Centre[i - 1].x, r.Centre[i - 1].z));
                if (!onAPlate && metres < NamesLayer.ShortestM) { scraps.Add(r.Id); continue; }
                named++;
                if (onAPlate) said++; else silent.Add(r.Id);
            }
            int labelled = labels == null ? 0 : labels.entries.Length;
            result.Rows.Add(new Row
            {
                Number = 5, Test = "Streets: names", Pass = said == named && labelled == db.Labels.Count,
                Measured = $"{said} of {named} named streets of the Core have a plate with the snapshot's Kazakh and Russian name; {labelled} of {db.Labels.Count} map labels are exported"
                           + (silent.Count > 0 ? "; without a plate: " + string.Join(", ", silent.Take(10)) : "")
                           + (scraps.Count > 0 ? $"; not counted: {scraps.Count} named pieces shorter than {F(NamesLayer.ShortestM, "0")} m inside junctions, which get no post ({string.Join(", ", scraps.Take(10))})" : ""),
            });

            // 6: building outlines present within 1 m (every corner of the outline has a wall corner within 1 m)
            var corners = new PointIndex(report.Root.transform.Find("Buildings"), 2f);
            int outlines = 0, present = 0, real = 0, models = 0;
            // an outline a landmark's model stands on is present if that model shares 0.8 of its ground with it
            var modelled = new Dictionary<string, float>();
            foreach (var a in report.Root.GetComponentsInChildren<Ushqyr.Geo.GeoAnchor>())
                foreach (string id in a.replaces) modelled[id] = a.outlineOverlap;
            foreach (var b in db.Buildings)
            {
                if (b.HasParts || !b.Outer.Any(p => InCore(p.x, p.y))) continue;
                outlines++;
                if (modelled.TryGetValue(b.Id, out float common))
                {
                    models++;
                    if (common >= LandmarkLayer.MinOverlap) present++;
                }
                else if (b.Outer.All(p => corners.Near(p, 1f))) present++;
                if (b.HeightSource != "neighbours" && b.HeightSource != "default") real++;
            }
            float presentShare = outlines == 0 ? 1f : present / (float)outlines;
            result.Rows.Add(new Row
            {
                Number = 6, Test = "Buildings", Pass = presentShare >= 0.98f,
                Measured = $"{present} of {outlines} Core outlines ({F(presentShare * 100f)}%) are present with every corner within 1 m (98% is required); {real} ({F(outlines == 0 ? 0 : real * 100f / outlines)}%) have a height from data, the rest from neighbours or the default of their kind"
                           + (models > 0 ? $"; {models} of the outlines carry a landmark's model" : ""),
            });

            // 7: the overlay picture
            string overlay = LocationOverlay.PathOf(db.Id);
            result.Rows.Add(new Row { Number = 7, Test = "Overlay proof", Pass = File.Exists(overlay), Measured = File.Exists(overlay) ? "`overlay.png` beside this file" : "no overlay picture yet" });
            return result;
        }

        private static void Write(Geodatabase db, BuildReport report, Result result, string path)
        {
            var sb = new StringBuilder();
            sb.Append($"# {db.Id}: acceptance tests 2–7\n\n");
            sb.Append("Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.\n\n");
            sb.Append($"- Geodatabase: `{db.ContentHash}`\n- Generator version: {LocationBuilder.GeneratorVersion}\n- Generated: {report.Triangles} triangles in {report.Objects} objects\n\n");
            sb.Append("| # | Test | Measured | Result |\n|---|---|---|---|\n");
            foreach (var r in result.Rows) sb.Append($"| {r.Number} | {r.Test} | {r.Measured} | {(r.Pass ? "passes" : "**fails**")} |\n");
            sb.Append("\nThese are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.\n");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString().Replace("\r\n", "\n"));
        }

        [MenuItem("Ushqyr/Locations/Measure Acceptance (Pilot City)")]
        private static void Pilot() => Debug.Log(Run("kz_kyzylorda_centre").Pass ? "acceptance 2–7: passes" : "acceptance 2–7: FAILS, see the file");

        /// <summary>All triangles of the meshes under a parent, in a grid, for "is there a surface at this place and height".</summary>
        private sealed class SurfaceIndex
        {
            private readonly Dictionary<(int, int), List<(Vector3, Vector3, Vector3)>> cells = new();
            private readonly float size;

            public SurfaceIndex(Transform parent, float cell)
            {
                size = cell;
                if (parent == null) return;
                foreach (var mf in parent.GetComponentsInChildren<MeshFilter>())
                {
                    var v = mf.sharedMesh.vertices;
                    var t = mf.sharedMesh.triangles;
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / size), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / size);
                        int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / size), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / size);
                        for (int x = x0; x <= x1; x++)
                            for (int z = z0; z <= z1; z++)
                            {
                                if (!cells.TryGetValue((x, z), out var list)) cells[(x, z)] = list = new List<(Vector3, Vector3, Vector3)>();
                                list.Add((a, b, c));
                            }
                    }
                }
            }

            public bool HasSurfaceAt(float x, float z, float y, float tolerance)
            {
                if (!cells.TryGetValue((Mathf.FloorToInt(x / size), Mathf.FloorToInt(z / size)), out var list)) return false;
                foreach (var (a, b, c) in list)
                {
                    float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(den) < 1e-9f) continue;
                    float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / den, wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / den, wc = 1 - wa - wb;
                    if (wa < -1e-3f || wb < -1e-3f || wc < -1e-3f) continue;
                    if (Mathf.Abs(wa * a.y + wb * b.y + wc * c.y - y) <= tolerance) return true;
                }
                return false;
            }
        }

        /// <summary>All mesh corners under a parent, in a grid, for "is there a corner within this distance".</summary>
        private sealed class PointIndex
        {
            private readonly HashSet<(int, int)> cells = new();
            private readonly Dictionary<(int, int), List<Vector2>> points = new();
            private readonly float size;

            public PointIndex(Transform parent, float cell)
            {
                size = cell;
                if (parent == null) return;
                foreach (var mf in parent.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        var key = (Mathf.FloorToInt(v.x / size), Mathf.FloorToInt(v.z / size));
                        if (!points.TryGetValue(key, out var list)) points[key] = list = new List<Vector2>();
                        if (list.Count < 64) list.Add(new Vector2(v.x, v.z));
                    }
            }

            public bool Near(Vector2 p, float within)
            {
                int cx = Mathf.FloorToInt(p.x / size), cz = Mathf.FloorToInt(p.y / size), r = Mathf.CeilToInt(within / size);
                for (int x = cx - r; x <= cx + r; x++)
                    for (int z = cz - r; z <= cz + r; z++)
                        if (points.TryGetValue((x, z), out var list))
                            foreach (var q in list)
                                if ((q - p).sqrMagnitude <= within * within) return true;
                return false;
            }
        }
    }
}
