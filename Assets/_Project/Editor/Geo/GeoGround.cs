using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// How a stretch of ground looks (D-L71). The surface raster says one thing for each cell; drawn as it is, every
    /// border is a staircase. Here it becomes smooth maps: how much of each kind of ground there is at a place (eight
    /// kinds, two pictures), and the colour of the green kinds and of the others, each carried on past its own border.
    /// The shader mixes the two strongest kinds by their own relief, so grass thins out into soil over a metre or two.
    /// </summary>
    public sealed class GeoGround
    {
        /// <summary>The kinds the ground is made of, in the order of the weight pictures' channels (the shader's kGeoGroundKind).</summary>
        public static readonly string[] Kinds = { "grass", "dirt", "paving", "asphalt", "gravel", "granite", "sandstone", "plain" };

        public int Width, Height;
        public float Cell;
        public float[][] Weight;              // a plane for each kind, the south row first; they add up to 1 at every cell
        public Color32[] Green, Bare;         // the colour of the green kinds and of the rest, smooth, known everywhere

        /// <summary>The kind of ground a class of the surface raster is. A plot under a building is soil; so is the bed under water.</summary>
        public static int KindOf(string entry)
        {
            string layer = GeoCityLook.Layers[GeoCityLook.LayerOf(entry)].name;
            if (entry == "building" || entry == "water" || entry == "water_glacial") layer = "dirt";
            if (entry == "rock") layer = "granite";
            int k = Array.IndexOf(Kinds, layer);
            return k >= 0 ? k : Array.IndexOf(Kinds, entry == "snow" ? "plain" : "dirt");
        }

        /// <summary>How green a place is: the share of its open ground that is grass, park, crop or wood.</summary>
        public static float Greenness(Geodatabase db, Geodatabase.SurfaceRaster s)
        {
            var green = db.SurfaceClasses.Select(c => KindOf(db.LookOf(c)) == 0).ToArray();
            var open = db.SurfaceClasses.Select(c => c == "yard" || c == "bare" || c == "sand" || c == "ground").ToArray();
            long g = 0, o = 0;
            foreach (byte c in s.Data)
            {
                if (c >= green.Length) continue;
                if (green[c]) g++; else if (open[c]) o++;
            }
            return g + o == 0 ? 0f : g / (float)(g + o);
        }

        public static GeoGround From(Geodatabase db, Geodatabase.SurfaceRaster s, Func<string, Color32> colourOf)
        {
            int w = s.Width, h = s.Height, n = w * h;
            var look = db.SurfaceClasses.Select(db.LookOf).ToArray();
            var kind = look.Select(KindOf).ToArray();
            var colour = look.Select(colourOf).ToArray();
            Color32 grass = colourOf(db.LookOf("grass")), soil = colourOf(db.LookOf("yard"));
            int yard = Array.IndexOf(db.SurfaceClasses.ToArray(), "yard");
            for (int i = 0; i < look.Length; i++) if (look[i] == "building") colour[i] = soil;
            // under a sheet of water lies a bed of wet mud, so that no blue shows on the shore; water without a sheet is only this colour
            var sheeted = Sheeted(db, s);
            Color32 mud = Color32.Lerp(soil, new Color32(62, 70, 58, 255), 0.6f);
            var wet = look.Select(l => l.StartsWith("water")).ToArray();
            float green = Greenness(db, s);
            var dry = db.SurfaceClasses.Select(c => GeoCityStyle.Dryness(db.Id, c)).ToArray();
            int bare = KindOf("yard");

            var weight = new float[Kinds.Length][];
            for (int k = 0; k < weight.Length; k++) weight[k] = new float[n];
            var gc = new[] { new float[n], new float[n], new float[n], new float[n] };       // red, green, blue and how much is known
            var bc = new[] { new float[n], new float[n], new float[n], new float[n] };
            Parallel.For(0, h, row =>
            {
                int src = (h - 1 - row) * w;                // the raster's first row is the north edge
                float z = (float)(s.South + (row + 0.5) * s.Step);
                for (int col = 0; col < w; col++)
                {
                    int at = row * w + col;
                    int c = s.Data[src + col];
                    if (c >= kind.Length) c = 0;
                    float x = (float)(s.West + (col + 0.5) * s.Step);
                    // a yard is not one bare lot: weeds and worn lawn stand in it in patches, the more the greener the place is
                    float tufts = 0f, parched = c < dry.Length ? dry[c] : 0f;
                    float lump = c == yard || parched > 0f ? Noise(x / 23f, z / 23f) * 0.5f + Noise(x / 8.5f + 17f, z / 8.5f + 5f) * 0.32f + Noise(x / 3.1f + 3f, z / 3.1f + 29f) * 0.18f : 0f;
                    if (parched > 0f)
                    {
                        // dry land: sand with the grass left on it in patches, never quite without either
                        float sand = Mathf.Lerp(0.1f, 0.95f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f - 0.6f * parched, 0.95f - 0.6f * parched, lump)));
                        weight[bare][at] = sand;
                        weight[kind[c]][at] += 1f - sand;
                        Put(bc, at, soil, sand);
                        Put(gc, at, Color32.Lerp(colour[c], new Color32(134, 128, 82, 255), 0.6f * parched), 1f - sand);
                        continue;
                    }
                    if (c == yard)
                    {
                        tufts = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f - 0.42f * green, 0.90f - 0.42f * green, lump)) * 0.9f;
                    }
                    weight[kind[c]][at] = 1f - tufts;
                    if (tufts > 0f) { weight[0][at] += tufts; Put(gc, at, grass, tufts); }
                    Put(kind[c] == 0 ? gc : bc, at, wet[c] && sheeted[at] ? mud : colour[c], 1f - tufts);
                }
            });

            // a metre and a bit on a fine raster; a coarse one is smoothed by less than a cell, or its paths would go
            float sigma = Mathf.Clamp(1.3f / s.Step, 0.75f, 2.5f);
            foreach (var plane in weight) Blur(plane, w, h, sigma);
            foreach (var plane in gc.Concat(bc)) Blur(plane, w, h, sigma * 1.5f);
            return new GeoGround
            {
                Width = w, Height = h, Cell = (float)s.Step, Weight = weight,
                Green = Known(gc, w, h, grass), Bare = Known(bc, w, h, soil),
            };
        }

        /// <summary>The cells (the south row first) that lie under a drawn sheet of water or within two cells of one.</summary>
        public static bool[] Sheeted(Geodatabase db, Geodatabase.SurfaceRaster s)
        {
            int w = s.Width, h = s.Height;
            var on = new bool[w * h];
            float Col(float x) => (float)((x - s.West) / s.Step - 0.5);
            float Row(float z) => (float)((z - s.South) / s.Step - 0.5);
            foreach (var water in db.Waters)
            {
                if (water.Outer != null && water.Outer.Length >= 3)
                {
                    var rings = new[] { water.Outer }.Concat(water.Holes ?? Array.Empty<Vector2[]>()).Select(r => r.Select(p => new Vector2(Col(p.x), Row(p.y))).ToArray()).ToArray();
                    int from = Mathf.Max(0, Mathf.CeilToInt(rings[0].Min(p => p.y))), to = Mathf.Min(h - 1, Mathf.FloorToInt(rings[0].Max(p => p.y)));
                    var cuts = new List<float>();
                    for (int row = from; row <= to; row++)
                    {
                        cuts.Clear();
                        foreach (var r in rings)
                            for (int i = 0; i < r.Length; i++)
                            {
                                Vector2 a = r[i], b = r[(i + 1) % r.Length];
                                if ((a.y <= row) != (b.y <= row)) cuts.Add(a.x + (row - a.y) / (b.y - a.y) * (b.x - a.x));
                            }
                        cuts.Sort();
                        for (int i = 0; i + 1 < cuts.Count; i += 2)
                            for (int col = Mathf.Max(0, Mathf.CeilToInt(cuts[i])); col <= Mathf.Min(w - 1, Mathf.FloorToInt(cuts[i + 1])); col++) on[row * w + col] = true;
                    }
                }
                else if (water.Path != null && water.Width > 0.5f)
                    for (int i = 0; i + 1 < water.Path.Length; i++)
                    {
                        Vector2 a = new(Col(water.Path[i].x), Row(water.Path[i].y)), b = new(Col(water.Path[i + 1].x), Row(water.Path[i + 1].y));
                        float half = water.Width * 0.5f / (float)s.Step, length = Vector2.Distance(a, b);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(length));
                        for (int k = 0; k <= steps; k++)
                        {
                            Vector2 p = Vector2.Lerp(a, b, k / (float)steps);
                            for (int row = Mathf.Max(0, Mathf.RoundToInt(p.y - half)); row <= Mathf.Min(h - 1, Mathf.RoundToInt(p.y + half)); row++)
                                for (int col = Mathf.Max(0, Mathf.RoundToInt(p.x - half)); col <= Mathf.Min(w - 1, Mathf.RoundToInt(p.x + half)); col++) on[row * w + col] = true;
                        }
                    }
            }
            for (int round = 0; round < 2; round++)
            {
                var wider = (bool[])on.Clone();
                for (int row = 0; row < h; row++)
                    for (int col = 0; col < w; col++)
                        if (on[row * w + col])
                        {
                            if (col > 0) wider[row * w + col - 1] = true;
                            if (col < w - 1) wider[row * w + col + 1] = true;
                            if (row > 0) wider[(row - 1) * w + col] = true;
                            if (row < h - 1) wider[(row + 1) * w + col] = true;
                        }
                on = wider;
            }
            return on;
        }

        private static void Put(float[][] planes, int at, Color32 c, float share)
        {
            planes[0][at] += c.r * share; planes[1][at] += c.g * share; planes[2][at] += c.b * share; planes[3][at] += share;
        }

        /// <summary>A colour for every cell: the mean of the known ones round it, and a plain one where there is none near.</summary>
        private static Color32[] Known(float[][] p, int w, int h, Color32 plain)
        {
            var px = new Color32[w * h];
            Parallel.For(0, w * h, i =>
            {
                float a = p[3][i], keep = 0.0005f;
                float f = 1f / (a + keep);
                px[i] = new Color32((byte)Mathf.Clamp((p[0][i] + plain.r * keep) * f + 0.5f, 0f, 255f), (byte)Mathf.Clamp((p[1][i] + plain.g * keep) * f + 0.5f, 0f, 255f),
                                    (byte)Mathf.Clamp((p[2][i] + plain.b * keep) * f + 0.5f, 0f, 255f), 255);
            });
            return px;
        }

        /// <summary>A Gaussian blur in place; the edge cells are carried on outside.</summary>
        public static void Blur(float[] a, int w, int h, float sigma)
        {
            bool any = false;
            foreach (float v in a) if (v != 0f) { any = true; break; }
            if (!any) return;
            int r = Mathf.CeilToInt(sigma * 2.5f);
            var k = new float[2 * r + 1];
            float sum = 0f;
            for (int i = -r; i <= r; i++) sum += k[i + r] = Mathf.Exp(-i * i / (2f * sigma * sigma));
            for (int i = 0; i < k.Length; i++) k[i] /= sum;
            var t = new float[a.Length];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    float v = 0f;
                    for (int i = -r; i <= r; i++) v += a[y * w + Math.Min(w - 1, Math.Max(0, x + i))] * k[i + r];
                    t[y * w + x] = v;
                }
            });
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    float v = 0f;
                    for (int i = -r; i <= r; i++) v += t[Math.Min(h - 1, Math.Max(0, y + i)) * w + x] * k[i + r];
                    a[y * w + x] = v;
                }
            });
        }

        /// <summary>Smooth noise from 0 to 1, the same on every computer (whole-number hashing).</summary>
        public static float Noise(float x, float z)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iz), Hash(ix + 1, iz), fx), Mathf.Lerp(Hash(ix, iz + 1), Hash(ix + 1, iz + 1), fx), fz);
        }

        private static float Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // ---------- pictures ----------

        public Texture2D WeightPicture(int first, string name)
        {
            var px = new Color32[Width * Height];
            Parallel.For(0, px.Length, i => px[i] = new Color32(B(Weight[first][i]), B(Weight[first + 1][i]), B(Weight[first + 2][i]), B(Weight[first + 3][i])));
            return Picture(px, name, true, TextureFormat.BC7);
        }

        /// <summary>The mean colour of every cell, for the passes and devices that draw the ground without the mixing.</summary>
        public Texture2D MeanPicture(string name)
        {
            var px = new Color32[Width * Height];
            Parallel.For(0, px.Length, i => px[i] = Color32.Lerp(Bare[i], Green[i], Weight[0][i]));
            return Picture(px, name, false, TextureFormat.BC7);
        }

        public Texture2D Picture(Color32[] px, string name, bool linear, TextureFormat format)
        {
            // compressed pictures with smaller copies must be powers of two wide; the maps are smooth, so they bear it
            int w = Side(Width), h = Side(Height);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(Resized(px, w, h));
            tex.Apply(true);
            if (w >= 64 && h >= 64) EditorUtility.CompressTexture(tex, format, TextureCompressionQuality.Fast);
            return tex;
        }

        /// <summary>The power of two for a side: the one below when that loses less than a third of the points, else the one above.</summary>
        public static int Side(int n)
        {
            int p = Mathf.ClosestPowerOfTwo(n);
            while (p * 1.35f < n) p *= 2;
            while (p / 2 * 1.35f >= n) p /= 2;
            return Mathf.Min(p, 4096);
        }

        private Color32[] Resized(Color32[] px, int w, int h)
        {
            if (w == Width && h == Height) return px;
            var to = new Color32[w * h];
            Parallel.For(0, h, y =>
            {
                float v = Mathf.Clamp((y + 0.5f) * Height / h - 0.5f, 0f, Height - 1f);
                int y0 = (int)v, y1 = Math.Min(Height - 1, y0 + 1);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Clamp((x + 0.5f) * Width / w - 0.5f, 0f, Width - 1f);
                    int x0 = (int)u, x1 = Math.Min(Width - 1, x0 + 1);
                    to[y * w + x] = Color32.Lerp(Color32.Lerp(px[y0 * Width + x0], px[y0 * Width + x1], u - x0), Color32.Lerp(px[y1 * Width + x0], px[y1 * Width + x1], u - x0), v - y0);
                }
            });
            return to;
        }

        private static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
    }
}
