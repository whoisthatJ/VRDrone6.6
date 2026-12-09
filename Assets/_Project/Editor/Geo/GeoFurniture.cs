using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// What stands along the streets and crosses the sky, as simple shapes in the chunk meshes: lamps, signals, bus
    /// shelters, fences and walls, power lines with their poles, heating pipes on supports, railway tracks.
    /// </summary>
    public sealed class FurnitureLayer : ILayerGenerator
    {
        public const float SeenTo = 900f;         // not drawn from further away than this
        public const float WireRadius = 0.15f, PoleRadius = 0.2f;      // of their capsules: wider than they look, for a quad at 40 m/s
        public LocationLayers Layer => LocationLayers.Furniture;

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            Vector2 metal = GeoPalette.Uv("metal"), concrete = GeoPalette.Uv("concrete"), glass = GeoPalette.Uv("wall_glass"),
                    rock = GeoPalette.Uv("rock"), pipe = GeoPalette.Uv("wall_generic_b"), lampHead = GeoPalette.Uv("marking");

            foreach (var p in db.Points.OrderBy(p => p.Id, StringComparer.Ordinal))
            {
                if (!ctx.InReach(p.Position.x, p.Position.y)) continue;
                var mesh = ctx.Chunk(p.Position.x, p.Position.y);
                Vector3 foot = Foot(ctx, p.Position);
                float h = p.Heading * Mathf.Deg2Rad;
                Vector3 ahead = new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h)), side = new Vector3(ahead.z, 0, -ahead.x);
                switch (p.Kind)
                {
                    case "street_lamp":
                        Column(mesh, foot, ahead, side, 0.07f, 0.07f, 8.5f, metal);
                        ctx.Capsules.Add((foot, foot + Vector3.up * 8.5f, PoleRadius));
                        Column(mesh, foot + Vector3.up * 8.4f + ahead * 0.9f, ahead, side, 0.9f, 0.05f, 0.1f, metal);          // the arm, towards the street
                        Column(mesh, foot + Vector3.up * 8.25f + ahead * 1.6f, ahead, side, 0.3f, 0.12f, 0.12f, lampHead);
                        break;
                    case "traffic_signals":
                        Column(mesh, foot, ahead, side, 0.06f, 0.06f, 3.4f, metal);
                        ctx.Capsules.Add((foot, foot + Vector3.up * 3.4f, PoleRadius));
                        Column(mesh, foot + Vector3.up * 2.5f + ahead * 0.14f, ahead, side, 0.12f, 0.16f, 0.95f, GeoPalette.Uv("plinth"));
                        break;
                    case "bus_stop":
                        Column(mesh, foot - side * 1.5f - ahead * 0.7f, ahead, side, 0.04f, 0.04f, 2.3f, metal);
                        Column(mesh, foot + side * 1.5f - ahead * 0.7f, ahead, side, 0.04f, 0.04f, 2.3f, metal);
                        Column(mesh, foot - ahead * 0.72f + Vector3.up * 0.4f, ahead, side, 0.02f, 1.5f, 1.8f, glass);         // the back wall
                        Column(mesh, foot + Vector3.up * 2.3f, ahead, side, 0.8f, 1.6f, 0.06f, metal);                         // the roof
                        break;
                    case "power_pole":
                        Column(mesh, foot, ahead, side, 0.12f, 0.12f, 9f, concrete);
                        ctx.Capsules.Add((foot, foot + Vector3.up * 9f, PoleRadius));
                        break;
                    default:
                        continue;
                }
                report.Features++;
            }

            foreach (var l in db.Lines.OrderBy(l => l.Id, StringComparer.Ordinal))
            {
                if (l.Path.Length < 2 || !l.Path.Any(c => ctx.InReach(c.x, c.y))) continue;
                var mesh = ctx.Chunk(l.Path[0].x, l.Path[0].y);
                switch (l.Kind)
                {
                    case "barrier_fence":
                    case "barrier_wall":
                    {
                        float height = l.Height > 0.3f ? l.Height : 1.8f;
                        Vector2 uv = l.Kind == "barrier_wall" ? concrete : metal;
                        var path = Dense(l.Path, 6f);
                        for (int i = 0; i < path.Count - 1; i++)
                        {
                            Vector3 a = Foot(ctx, path[i]) + Vector3.down * 0.2f, b = Foot(ctx, path[i + 1]) + Vector3.down * 0.2f, up = Vector3.up * (height + 0.2f);
                            mesh.Quad(a, a + up, b + up, b, uv);
                            mesh.Quad(b, b + up, a + up, a, uv);
                        }
                        break;
                    }
                    case "power_line":
                    case "power_minor_line":
                    {
                        float height = l.Height > 3f ? l.Height : 9f;
                        bool tower = l.Kind == "power_line";
                        var tops = new List<Vector3>();
                        foreach (var p in l.Path)
                        {
                            Vector3 foot = Foot(ctx, p);
                            if (tower) Tapered(mesh, foot, 1.3f, 0.35f, height, metal);
                            else
                            {
                                Column(mesh, foot, Vector3.forward, Vector3.right, 0.11f, 0.11f, height, concrete);
                                ctx.Capsules.Add((foot, foot + Vector3.up * height, PoleRadius));
                            }
                            tops.Add(foot + Vector3.up * height);
                        }
                        for (int i = 0; i < tops.Count - 1; i++)
                        {
                            Vector3 run = tops[i + 1] - tops[i];
                            Vector3 across = new Vector3(run.z, 0, -run.x).normalized;
                            foreach (float off in tower ? new[] { -3f, 0f, 3f } : new[] { -0.5f, 0.5f })
                            {
                                Vector3 from = tops[i] + across * off + Vector3.down * 0.3f, to = tops[i + 1] + across * off + Vector3.down * 0.3f;
                                Wire(mesh, from, to, metal);
                                int parts = Mathf.Max(3, Mathf.CeilToInt(Vector3.Distance(from, to) / WireCapsuleM));
                                for (int k = 0; k < parts; k++) ctx.Capsules.Add((WirePoint(from, to, k / (float)parts), WirePoint(from, to, (k + 1) / (float)parts), WireRadius));
                            }
                        }
                        break;
                    }
                    case "pipeline":
                    {
                        float height = l.Height > 0.3f ? l.Height : 2.5f;
                        var path = Dense(l.Path, 8f);
                        for (int i = 0; i < path.Count - 1; i++)
                        {
                            Vector3 a = Foot(ctx, path[i]) + Vector3.up * height, b = Foot(ctx, path[i + 1]) + Vector3.up * height;
                            Tube(mesh, a, b, 0.3f, pipe);
                            Column(mesh, Foot(ctx, path[i]), Vector3.forward, Vector3.right, 0.08f, 0.08f, height - 0.3f, concrete);      // a support
                        }
                        break;
                    }
                    case "rail":
                    case "tram":
                    {
                        if (l.Height > 0.5f) continue;                           // a railway bridge: its deck comes later, with the bridges
                        var path = Dense(l.Path, 10f);
                        var centre = path.Select(p => Foot(ctx, p) + Vector3.up * (StreetLayer.LiftAt(db, p.x, p.y) + 0.05f)).ToArray();
                        if (l.Kind == "rail") StreetLayer.Ribbon(mesh, centre, 3.2f, 0f, rock);                                     // the ballast
                        StreetLayer.Edges(centre, 1.52f, out var left, out var right);
                        StreetLayer.Ribbon(mesh, left, 0.1f, 0.12f, metal);
                        StreetLayer.Ribbon(mesh, right, 0.1f, 0.12f, metal);
                        break;
                    }
                    default:
                        continue;
                }
                report.Features++;
            }
            ctx.Flush("Furniture", report, GeoPalette.Material(), ctx.Options.Colliders, SeenTo);
            ctx.FlushCapsules(ctx.Root.Find("Furniture"));
        }

        private static Vector3 Foot(BuildContext ctx, Vector2 p) => new(p.x, ctx.GroundY(p.x, p.y), p.y);

        /// <summary>A path with a point at least every <paramref name="step"/> metres, so that what follows it follows the ground.</summary>
        public static List<Vector2> Dense(Vector2[] path, float step)
        {
            var result = new List<Vector2> { path[0] };
            for (int i = 1; i < path.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(path[i - 1], path[i]) / step));
                for (int k = 1; k <= n; k++) result.Add(Vector2.Lerp(path[i - 1], path[i], k / (float)n));
            }
            return result;
        }

        /// <summary>An upright box on <paramref name="foot"/>: half-sizes along two level directions, and a height.</summary>
        public static void Column(GeoMeshBuilder mesh, Vector3 foot, Vector3 a, Vector3 b, float halfA, float halfB, float height, Vector2 uv)
        {
            Vector3 top = foot + Vector3.up * height;
            Vector3[] ring = { a * halfA + b * halfB, a * halfA - b * halfB, -a * halfA - b * halfB, -a * halfA + b * halfB };
            for (int i = 0; i < 4; i++) mesh.Quad(foot + ring[i], top + ring[i], top + ring[(i + 1) % 4], foot + ring[(i + 1) % 4], uv);
            mesh.Quad(top + ring[0], top + ring[3], top + ring[2], top + ring[1], uv);
            mesh.Quad(foot + ring[0], foot + ring[1], foot + ring[2], foot + ring[3], uv);
        }

        private static void Tapered(GeoMeshBuilder mesh, Vector3 foot, float half0, float half1, float height, Vector2 uv)
        {
            Vector3 top = foot + Vector3.up * height;
            Vector3[] ring = { new Vector3(1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1), new Vector3(-1, 0, 1) };
            for (int i = 0; i < 4; i++) mesh.Quad(foot + ring[i] * half0, top + ring[i] * half1, top + ring[(i + 1) % 4] * half1, foot + ring[(i + 1) % 4] * half0, uv);
            // the cross-arm the wires hang from
            Column(mesh, top + Vector3.down * 0.5f, Vector3.forward, Vector3.right, 3.2f, 0.12f, 0.2f, uv);
            Column(mesh, top + Vector3.down * 0.5f, Vector3.forward, Vector3.right, 0.12f, 3.2f, 0.2f, uv);
        }

        public const float WireCapsuleM = 20f;     // a capsule at most this long: the wire's curve then stays inside it on any span

        /// <summary>Where a wire hung between two points is, a share <paramref name="t"/> of the way along: it sags by 3% of its span.</summary>
        public static Vector3 WirePoint(Vector3 from, Vector3 to, float t) => Vector3.Lerp(from, to, t) + Vector3.down * (Vector3.Distance(from, to) * 0.03f * 4f * t * (1f - t));

        /// <summary>A wire that sags by 3% of its span: two crossed ribbons, seen from every side.</summary>
        private static void Wire(GeoMeshBuilder mesh, Vector3 from, Vector3 to, Vector2 uv)
        {
            const int parts = 6;
            const float half = 0.035f;
            Vector3 run = (to - from).normalized, across = new Vector3(run.z, 0, -run.x).normalized;
            Vector3 P(int i) => WirePoint(from, to, i / (float)parts);
            for (int i = 0; i < parts; i++)
            {
                Vector3 a = P(i), b = P(i + 1);
                foreach (Vector3 w in new[] { across * half, Vector3.up * half })
                {
                    mesh.Quad(a - w, a + w, b + w, b - w, uv);
                    mesh.Quad(b - w, b + w, a + w, a - w, uv);
                }
            }
        }

        /// <summary>A square tube between two points.</summary>
        private static void Tube(GeoMeshBuilder mesh, Vector3 from, Vector3 to, float half, Vector2 uv)
        {
            Vector3 run = (to - from).normalized, across = new Vector3(run.z, 0, -run.x).normalized * half, up = Vector3.up * half;
            Vector3[] ring = { across + up, across - up, -across - up, -across + up };
            for (int i = 0; i < 4; i++) mesh.Quad(from + ring[i], to + ring[i], to + ring[(i + 1) % 4], from + ring[(i + 1) % 4], uv);
        }
    }
}
