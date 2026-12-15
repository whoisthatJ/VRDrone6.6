using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;
using Ushqyr.Edu;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// One location's geodatabase, schema 1, as written by the Python pipeline (<c>geo/grgeo/export.py</c>;
    /// LOCATIONS_PLAN.md §7). Read-only. Positions are metres east (Unity X) and north (Unity Z) of the origin;
    /// heights are metres above sea level, and <see cref="Y"/> turns them into scene heights (origin ground = 0).
    /// </summary>
    public sealed class Geodatabase
    {
        public const int Schema = 1;

        public string Folder, Id, Kind, ContentHash;
        public double OriginLat, OriginLon, OriginAlt;
        public float RingRadius, FarRadius, CoreArea, CellSize;
        public Vector2[] Core;
        public string[] SurfaceClasses;
        public readonly List<Building> Buildings = new();
        public readonly List<Road> Roads = new();
        public readonly List<Tree> Trees = new();
        public readonly List<PointFeature> Points = new();
        public readonly List<LineFeature> Lines = new();
        public readonly List<Water> Waters = new();
        public readonly List<Area> Areas = new();
        public readonly List<Label> Labels = new();
        public readonly List<Landmark> Landmarks = new();
        public HeightRaster HeightCore, HeightRing, HeightFar, Canopy;
        public SurfaceRaster SurfaceCore, SurfaceRing, SurfaceFar;
        /// <summary>A natural place's loose rocks and towers (grgeo/nature.py); empty for a city.</summary>
        public readonly List<Rock> Rocks = new();
        /// <summary>Surface class (or "water") to the palette entry that colours it here; empty for a city.</summary>
        public readonly Dictionary<string, string> Look = new();
        public string LookOf(string entry) => Look.TryGetValue(entry, out string own) ? own : entry;

        public sealed class Name { public string Kk, Ru, En, Old; }

        public sealed class Building
        {
            public string Id, HeightSource, RoofShape, Kit, Colour, HouseNumber, Landmark;
            public Vector2[] Outer;
            public Vector2[][] Holes;
            public float Height, MinHeight, Levels, RoofHeight;
            public int Layer;
            public bool Part, HasParts;
            public Name Name;
        }

        public sealed class Road
        {
            public string Id, Class, Sidewalk, Surface, WidthSource;
            /// <summary>x = east, y = height above sea level, z = north.</summary>
            public Vector3[] Centre;
            public float Width;
            public int LanesForward, LanesBackward, Level;
            public bool OneWay, Bridge, Tunnel, Lit, Roundabout;
            public Name Name;
        }

        public sealed class Tree { public Vector2 Position; public float Height, Crown; public string Species, Source; }
        public sealed class Rock { public Vector2 Position; public float Size; public string Kind; public int Seed; }
        public sealed class PointFeature { public string Id, Kind, Source; public Vector2 Position; public float Heading; public Name Name; }
        public sealed class LineFeature { public string Id, Kind; public Vector2[] Path; public float Height; }
        public sealed class Area { public string Id, Kind; public Vector2[] Outer; public Vector2[][] Holes; public Name Name; }
        /// <summary>An object made by hand. Its outline is in its own axes: x to its right, y to its front, around its anchor.</summary>
        public sealed class Landmark
        {
            public string Id, Tier, Route, Mode, Model;
            public Name Name;
            public double Latitude, Longitude;
            public Vector2 Position;
            public float Heading, Height;
            public string[] Replaces;
            public Vector2[] Outline;
        }

        public sealed class Label { public string Id, Kind; public Vector2 Position; public float Heading; public Name Name; }

        public sealed class Water
        {
            public string Id, Kind;
            public Vector2[] Outer;            // an area, or null
            public Vector2[][] Holes;
            public Vector2[] Path;             // a centre-line, or null
            public float[] Levels;             // one for an area; one per point of a centre-line (above sea level)
            public float Width;
            public Name Name;
        }

        /// <summary>Heights on a regular grid; row 0 is the north edge.</summary>
        public sealed class HeightRaster
        {
            public float West, South, Step, MinHeight, Unit;
            public int Width, Height;
            public ushort[] Data;

            public float North => South + Height * Step;
            public float At(int col, int row) => MinHeight + Data[row * Width + col] * Unit;
            public bool Contains(float x, float z) => x >= West && z >= South && x <= West + Width * Step && z <= North;

            /// <summary>Bilinear height above sea level at (east, north); clamped at the edges.</summary>
            public float Sample(float x, float z)
            {
                float fc = Mathf.Clamp((x - West) / Step - 0.5f, 0f, Width - 1f);
                float fr = Mathf.Clamp((North - z) / Step - 0.5f, 0f, Height - 1f);
                int c0 = Mathf.Min((int)fc, Width - 2 < 0 ? 0 : Width - 2), r0 = Mathf.Min((int)fr, Height - 2 < 0 ? 0 : Height - 2);
                int c1 = Mathf.Min(c0 + 1, Width - 1), r1 = Mathf.Min(r0 + 1, Height - 1);
                float tc = fc - c0, tr = fr - r0;
                float top = Mathf.Lerp(At(c0, r0), At(c1, r0), tc), bottom = Mathf.Lerp(At(c0, r1), At(c1, r1), tc);
                return Mathf.Lerp(top, bottom, tr);
            }
        }

        public sealed class SurfaceRaster
        {
            public float West, South, Step;
            public int Width, Height;
            public byte[] Data;                // row 0 is the north edge

            public byte At(float x, float z)
            {
                int c = Mathf.Clamp((int)((x - West) / Step), 0, Width - 1);
                int r = Mathf.Clamp((int)((South + Height * Step - z) / Step), 0, Height - 1);
                return Data[r * Width + c];
            }
        }

        /// <summary>Scene height of a height above sea level: the ground at the origin is 0.</summary>
        public bool InCore(Vector2 p) => GeoPolygon.Contains(Core, p);

        public float Y(float aboveSeaLevel) => (float)(aboveSeaLevel - OriginAlt);

        /// <summary>Ground height above sea level from the finest raster that covers the point.</summary>
        public float Ground(float x, float z)
        {
            if (HeightCore != null && HeightCore.Contains(x, z)) return HeightCore.Sample(x, z);
            if (HeightRing != null && HeightRing.Contains(x, z)) return HeightRing.Sample(x, z);
            return HeightFar != null ? HeightFar.Sample(x, z) : (HeightRing ?? HeightCore).Sample(x, z);
        }

        public string SurfaceAt(float x, float z)
        {
            SurfaceRaster s = SurfaceCore != null && x >= SurfaceCore.West && z >= SurfaceCore.South && x < SurfaceCore.West + SurfaceCore.Width * SurfaceCore.Step
                              && z < SurfaceCore.South + SurfaceCore.Height * SurfaceCore.Step ? SurfaceCore : SurfaceRing;
            return s == null ? "ground" : SurfaceClasses[s.At(x, z)];
        }

        public static string FolderOf(string locationId) => Path.Combine("Assets", "_Project", "Data", "Geo", locationId);

        public static Geodatabase Load(string folder)
        {
            string manifestPath = Path.Combine(folder, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("No geodatabase here (run `python -m grgeo build <id>` in geo/): " + manifestPath);
            var m = Json.ParseObject(File.ReadAllText(manifestPath, Encoding.UTF8));
            int schema = (int)Json.Num(m, "schema", 0);
            if (schema != Schema) throw new FormatException($"{manifestPath}: schema {schema}, this reader understands schema {Schema}");
            var db = new Geodatabase { Folder = folder, Id = Json.Str(m, "id"), Kind = Json.Str(m, "kind"), ContentHash = Json.Str(m, "content_hash") };
            var origin = Json.Obj(m, "origin");
            db.OriginLat = Json.Num(origin, "lat", 0);
            db.OriginLon = Json.Num(origin, "lon", 0);
            db.OriginAlt = Json.Num(origin, "alt_msl", 0);
            var zones = Json.Obj(m, "zones");
            db.Core = Points2(zones["core"]);
            db.CoreArea = (float)Json.Num(zones, "core_area_m2", 0);
            db.RingRadius = (float)Json.Num(zones, "ring_radius_m", 0);
            db.FarRadius = (float)Json.Num(zones, "far_radius_m", 0);
            db.CellSize = (float)Json.Num(m, "cell_m", 200);
            var classes = Json.Arr(m, "surface_classes");
            db.SurfaceClasses = new string[classes.Count];
            for (int i = 0; i < classes.Count; i++) db.SurfaceClasses[i] = (string)classes[i];

            if (m.TryGetValue("look", out object look) && look is Dictionary<string, object> looks)
                foreach (var pair in looks) db.Look[pair.Key] = pair.Value.ToString();

            foreach (object cell in Json.Arr(m, "cells"))
            {
                var pair = (List<object>)cell;
                string path = Path.Combine(folder, "cells", $"{(int)(double)pair[0]}_{(int)(double)pair[1]}.json.gz");
                db.ReadCell(Json.ParseObject(Encoding.UTF8.GetString(Gunzip(path))));
            }
            var rasters = Json.Obj(m, "rasters");
            db.HeightCore = Heights(folder, rasters, "height_core");
            db.HeightRing = Heights(folder, rasters, "height_ring");
            db.HeightFar = Heights(folder, rasters, "height_far");
            db.Canopy = Heights(folder, rasters, "canopy");
            db.SurfaceCore = Surface(folder, rasters, "surface_core");
            db.SurfaceRing = Surface(folder, rasters, "surface_ring");
            db.SurfaceFar = Surface(folder, rasters, "surface_far");
            string labels = Path.Combine(folder, "labels.json");
            if (File.Exists(labels))
                foreach (object o in (List<object>)Json.Parse(File.ReadAllText(labels, Encoding.UTF8)))
                {
                    var l = (Dictionary<string, object>)o;
                    db.Labels.Add(new Label { Id = Json.Str(l, "id"), Kind = Json.Str(l, "kind"), Position = XZ(l), Heading = (float)Json.Num(l, "heading", 0), Name = NameOf(l) });
                }
            string landmarks = Path.Combine(folder, "landmarks.json");
            if (File.Exists(landmarks))
                foreach (object o in (List<object>)Json.Parse(File.ReadAllText(landmarks, Encoding.UTF8)))
                {
                    var l = (Dictionary<string, object>)o;
                    db.Landmarks.Add(new Landmark
                    {
                        Id = Json.Str(l, "id"), Tier = Json.Str(l, "tier"), Route = Json.Str(l, "route"), Mode = Json.Str(l, "mode"), Model = Json.Str(l, "model", ""),
                        Name = NameOf(l), Latitude = Json.Num(l, "lat", 0), Longitude = Json.Num(l, "lon", 0),
                        Position = new Vector2((float)Json.Num(l, "east", 0), (float)Json.Num(l, "north", 0)), Heading = (float)Json.Num(l, "heading", 0),
                        Height = (float)Json.Num(l, "height_m", 0),
                        Replaces = l.TryGetValue("replaces", out object r) && r is List<object> ids ? ids.Select(i => i.ToString()).ToArray() : new string[0],
                        Outline = l.TryGetValue("outline", out object ol) && ol is List<object> ? Points2(ol) : new Vector2[0],
                    });
                }
            return db;
        }

        private void ReadCell(Dictionary<string, object> cell)
        {
            foreach (var b in Items(cell, "buildings"))
            {
                var roof = Json.Obj(b, "roof");
                Buildings.Add(new Building
                {
                    Id = Json.Str(b, "id"), Outer = Points2(b["outer"]), Holes = Rings(b, "holes"),
                    Height = (float)Json.Num(b, "height", 3), MinHeight = (float)Json.Num(b, "min_height", 0), Levels = (float)Json.Num(b, "levels", 0),
                    HeightSource = Json.Str(b, "height_source"), RoofShape = roof != null ? Json.Str(roof, "shape", "flat") : "flat",
                    RoofHeight = roof != null ? (float)Json.Num(roof, "height", 0) : 0f, Kit = Json.Str(b, "kit", "generic"), Colour = Json.Str(b, "colour", ""),
                    HouseNumber = Json.Str(b, "housenumber", ""), Landmark = Json.Str(b, "landmark", ""), Layer = (int)Json.Num(b, "layer", 0),
                    Part = Json.Flag(b, "part"), HasParts = Json.Flag(b, "has_parts"), Name = NameOf(b),
                });
            }
            foreach (var r in Items(cell, "roads"))
            {
                var centre = (List<object>)r["centre"];
                var pts = new Vector3[centre.Count];
                for (int i = 0; i < pts.Length; i++)
                {
                    var p = (List<object>)centre[i];
                    pts[i] = new Vector3((float)(double)p[0], (float)(double)p[2], (float)(double)p[1]);
                }
                Roads.Add(new Road
                {
                    Id = Json.Str(r, "id"), Class = Json.Str(r, "class"), Centre = pts, Width = (float)Json.Num(r, "width", 4), WidthSource = Json.Str(r, "width_source"),
                    LanesForward = (int)Json.Num(r, "lanes_fwd", 1), LanesBackward = (int)Json.Num(r, "lanes_bwd", 0), OneWay = Json.Flag(r, "oneway"),
                    Sidewalk = Json.Str(r, "sidewalk", "no"), Surface = Json.Str(r, "surface", ""), Bridge = Json.Flag(r, "bridge"), Tunnel = Json.Flag(r, "tunnel"),
                    Level = (int)Json.Num(r, "level", 0), Lit = Json.Flag(r, "lit"), Roundabout = Json.Flag(r, "roundabout"), Name = NameOf(r),
                });
            }
            foreach (var t in Items(cell, "trees"))
                Trees.Add(new Tree { Position = XZ(t), Height = (float)Json.Num(t, "height", 8), Crown = (float)Json.Num(t, "crown", 4), Species = Json.Str(t, "species", ""), Source = Json.Str(t, "source", "") });
            foreach (var r in Items(cell, "rocks"))
                Rocks.Add(new Rock { Position = XZ(r), Size = (float)Json.Num(r, "size", 1), Kind = Json.Str(r, "kind", "boulder"), Seed = (int)Json.Num(r, "seed", 0) });
            foreach (var p in Items(cell, "points"))
                Points.Add(new PointFeature { Id = Json.Str(p, "id"), Kind = Json.Str(p, "kind"), Source = Json.Str(p, "source", ""), Position = XZ(p), Heading = (float)Json.Num(p, "heading", 0), Name = NameOf(p) });
            foreach (var l in Items(cell, "lines"))
                Lines.Add(new LineFeature { Id = Json.Str(l, "id"), Kind = Json.Str(l, "kind"), Path = Points2(l["path"]), Height = (float)Json.Num(l, "height", 0) });
            foreach (var a in Items(cell, "areas"))
                Areas.Add(new Area { Id = Json.Str(a, "id"), Kind = Json.Str(a, "kind"), Outer = Points2(a["outer"]), Holes = Rings(a, "holes"), Name = NameOf(a) });
            foreach (var w in Items(cell, "water"))
            {
                var water = new Water { Id = Json.Str(w, "id"), Kind = Json.Str(w, "kind"), Width = (float)Json.Num(w, "width", 0), Name = NameOf(w) };
                if (w.TryGetValue("outer", out object outer))
                {
                    water.Outer = Points2(outer);
                    water.Holes = Rings(w, "holes");
                    water.Levels = new[] { (float)Json.Num(w, "level", 0) };
                }
                else
                {
                    water.Path = Points2(w["path"]);
                    var levels = Json.Arr(w, "level");
                    water.Levels = new float[levels.Count];
                    for (int i = 0; i < levels.Count; i++) water.Levels[i] = (float)(double)levels[i];
                }
                Waters.Add(water);
            }
        }

        private static IEnumerable<Dictionary<string, object>> Items(Dictionary<string, object> cell, string key)
        {
            if (!cell.TryGetValue(key, out object list)) yield break;
            foreach (object o in (List<object>)list) yield return (Dictionary<string, object>)o;
        }

        private static Vector2 XZ(Dictionary<string, object> o) => new((float)Json.Num(o, "x", 0), (float)Json.Num(o, "z", 0));

        private static Vector2[] Points2(object list)
        {
            var src = (List<object>)list;
            var pts = new Vector2[src.Count];
            for (int i = 0; i < pts.Length; i++)
            {
                var p = (List<object>)src[i];
                pts[i] = new Vector2((float)(double)p[0], (float)(double)p[1]);
            }
            return pts;
        }

        private static Vector2[][] Rings(Dictionary<string, object> o, string key)
        {
            if (!o.TryGetValue(key, out object list) || list == null) return Array.Empty<Vector2[]>();
            var src = (List<object>)list;
            var rings = new Vector2[src.Count][];
            for (int i = 0; i < rings.Length; i++) rings[i] = Points2(src[i]);
            return rings;
        }

        private static Name NameOf(Dictionary<string, object> o)
        {
            if (!o.TryGetValue("name", out object v) || v is not Dictionary<string, object> n) return null;
            return new Name { Kk = Json.Str(n, "kk"), Ru = Json.Str(n, "ru"), En = Json.Str(n, "en"), Old = Json.Str(n, "old_name") };
        }

        private static byte[] Gunzip(string path)
        {
            using var file = File.OpenRead(path);
            using var gz = new GZipStream(file, CompressionMode.Decompress);
            using var mem = new MemoryStream();
            gz.CopyTo(mem);
            return mem.ToArray();
        }

        private static HeightRaster Heights(string folder, Dictionary<string, object> rasters, string name)
        {
            if (rasters == null || !rasters.TryGetValue(name, out object v)) return null;
            var r = (Dictionary<string, object>)v;
            var h = new HeightRaster
            {
                West = (float)Json.Num(r, "west", 0), South = (float)Json.Num(r, "south", 0), Step = (float)Json.Num(r, "step_m", 1),
                Width = (int)Json.Num(r, "width", 0), Height = (int)Json.Num(r, "height", 0), MinHeight = (float)Json.Num(r, "min_height", 0), Unit = (float)Json.Num(r, "unit_m", 0.01),
            };
            byte[] raw = Gunzip(Path.Combine(folder, Json.Str(r, "file")));
            if (raw.Length != h.Width * h.Height * 2) throw new FormatException($"{name}: {raw.Length} bytes for {h.Width} x {h.Height} samples");
            h.Data = new ushort[h.Width * h.Height];
            Buffer.BlockCopy(raw, 0, h.Data, 0, raw.Length);          // little-endian in the file, as on every platform Unity edits on
            return h;
        }

        private static SurfaceRaster Surface(string folder, Dictionary<string, object> rasters, string name)
        {
            if (rasters == null || !rasters.TryGetValue(name, out object v)) return null;
            var r = (Dictionary<string, object>)v;
            var s = new SurfaceRaster
            {
                West = (float)Json.Num(r, "west", 0), South = (float)Json.Num(r, "south", 0), Step = (float)Json.Num(r, "step_m", 1),
                Width = (int)Json.Num(r, "width", 0), Height = (int)Json.Num(r, "height", 0),
            };
            var tex = new Texture2D(2, 2, TextureFormat.R8, false, true);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(Path.Combine(folder, Json.Str(r, "file"))), false) || tex.width != s.Width || tex.height != s.Height)
                    throw new FormatException($"{name}: the picture is {tex.width} x {tex.height}, the manifest says {s.Width} x {s.Height}");
                var px = tex.GetPixels32();                              // Unity's row 0 is the bottom of the picture
                s.Data = new byte[s.Width * s.Height];
                for (int row = 0; row < s.Height; row++)
                    for (int col = 0; col < s.Width; col++)
                        s.Data[row * s.Width + col] = px[(s.Height - 1 - row) * s.Width + col].r;
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
            return s;
        }
    }
}
