using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Ushqyr.UI
{
    /// <summary>The map of Kazakhstan in the menu: the country's outline, and where the pins of the real places and their names go.</summary>
    public static class PlacesMap
    {
        public const string OutlineResource = "Geo/kazakhstan_outline";
        /// <summary>The map's frame, degrees; a degree of longitude is drawn narrower by the cosine of the middle latitude.</summary>
        public const double West = 46, East = 87.8, South = 40.2, North = 55.8;
        public static readonly float Aspect = (float)((East - West) * Math.Cos((South + North) / 2 * Math.PI / 180) / (North - South));

        /// <summary>A point on the map: 0..1 from the left and 0..1 from the top.</summary>
        public static Vector2 At(double lat, double lon) => new Vector2((float)((lon - West) / (East - West)), (float)((North - lat) / (North - South)));

        /// <summary>How wide a name's button is, pixels; the text shrinks a little when it is a long one.</summary>
        public static float NameWidth(string name) => Mathf.Clamp(name.Length * 10.5f + 24f, 110f, 300f);

        public static List<Vector2> Outline()
        {
            var points = new List<Vector2>();
            var file = Resources.Load<TextAsset>(OutlineResource);
            if (file == null) return points;
            foreach (string line in file.text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length == 2) points.Add(At(double.Parse(p[1], CultureInfo.InvariantCulture), double.Parse(p[0], CultureInfo.InvariantCulture)));
            }
            return points;
        }

        /// <summary>The country filled, its border brighter, the rest clear.</summary>
        public static Texture2D Picture(int width, Color32 land, Color32 border)
        {
            int height = Mathf.RoundToInt(width / Aspect);
            var px = new Color32[width * height];
            List<Vector2> outline = Outline();
            var cuts = new List<float>();
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                cuts.Clear();
                for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
                    if (outline[i].y > v != outline[j].y > v)
                        cuts.Add(outline[i].x + (v - outline[i].y) / (outline[j].y - outline[i].y) * (outline[j].x - outline[i].x));
                cuts.Sort();
                for (int c = 0; c + 1 < cuts.Count; c += 2)
                    for (int x = Mathf.Max(0, Mathf.CeilToInt(cuts[c] * width - 0.5f)); x < width && x + 0.5f < cuts[c + 1] * width; x++)
                        px[(height - 1 - y) * width + x] = land;
            }
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                Vector2 a = outline[j], b = outline[i];
                int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x) * width, Mathf.Abs(b.y - a.y) * height)) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    int x = (int)(Mathf.Lerp(a.x, b.x, s / (float)steps) * width), y = (int)(Mathf.Lerp(a.y, b.y, s / (float)steps) * height);
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                            if (x + dx >= 0 && x + dx < width && y + dy >= 0 && y + dy < height) px[(height - 1 - y - dy) * width + x + dx] = border;
                }
            }
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels32(px);
            picture.Apply();
            return picture;
        }

        /// <summary>
        /// Where the pins and the names stand, in pixels from the top left of the map. Pins that would cover each other
        /// are moved apart; a name goes to the side where it covers no pin and no other name.
        /// </summary>
        public static (Vector2[] pins, Rect[] names) Layout(IReadOnlyList<Vector2> places, IReadOnlyList<float> widths, Vector2 map, float pin, float height)
        {
            int n = places.Count;
            var pins = new Vector2[n];
            for (int i = 0; i < n; i++) pins[i] = new Vector2(places[i].x * map.x, places[i].y * map.y);
            for (int round = 0; round < 60; round++)
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                    {
                        Vector2 d = pins[j] - pins[i];
                        float far = d.magnitude, want = pin + 4f;
                        if (far >= want) continue;
                        Vector2 push = (far > 0.01f ? d / far : Vector2.up) * ((want - far) / 2f + 0.1f);
                        pins[i] -= push;
                        pins[j] += push;
                    }
            var names = new Rect[n];
            var taken = new List<Rect>();
            foreach (Vector2 p in pins) taken.Add(new Rect(p.x - pin / 2f, p.y - pin / 2f, pin, pin));
            for (int i = 0; i < n; i++)
            {
                float w = widths[i], gap = pin / 2f + 4f;
                Rect best = default;
                float least = float.MaxValue;
                // right, left, below, above, then the corners, then the same a little farther off
                for (int far = 0; far < 4; far++)
                {
                    float g = gap + far * height * 0.6f;
                    foreach (Vector2 at in new[]
                             {
                                 new Vector2(g, -height / 2f), new Vector2(-g - w, -height / 2f), new Vector2(-w / 2f, g), new Vector2(-w / 2f, -g - height),
                                 new Vector2(g, g - 4f), new Vector2(-g - w, g - 4f), new Vector2(g, -g - height + 4f), new Vector2(-g - w, -g - height + 4f),
                             })
                    {
                        var r = new Rect(pins[i] + at, new Vector2(w, height));
                        if (at.x < 0 && at.x > -w) r.x = Mathf.Clamp(r.x, 0f, Mathf.Max(0f, map.x - w));      // under or over the pin: slide along the map's edge
                        float bad = far * 0.5f;
                        if (r.xMin < 0 || r.yMin < 0 || r.xMax > map.x || r.yMax > map.y) bad += 1e6f;
                        for (int k = 0; k < taken.Count; k++)
                            if (k != i) bad += Common(r, taken[k]);
                        if (bad < least) { least = bad; best = r; }
                    }
                }
                names[i] = best;
                taken.Add(best);
            }
            return (pins, names);
        }

        private static float Common(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0 && h > 0 ? w * h : 0f;
        }
    }
}
