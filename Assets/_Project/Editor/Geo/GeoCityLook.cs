using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// What makes a generated city look like stone, earth and glass and not like paint (LOCATIONS_PLAN.md D-L49):
    /// the textures the shader "Ushqyr/Geo City" reads beside the palette. Each palette row belongs to one kind of
    /// surface; the shader lays that kind's detail over the world in metres. The façade bands get a relief (panes set
    /// back in the wall) and a mask of what is glass. All of it is made by this code from the palette and from CC0
    /// textures already in the project (Assets/_Project/Art/ASSET_LICENSES.md).
    /// </summary>
    public static class GeoCityLook
    {
        public const string ShaderName = "Ushqyr/Geo City";
        public const string Dir = "Assets/_Project/Art/Materials/Geo";
        public const string MaskPath = Dir + "/GeoMask.png", FacadePath = Dir + "/GeoFacade.png";
        public const string DetailPath = Dir + "/GeoDetail.jpg", DetailNormalPath = Dir + "/GeoDetailNormal.jpg";
        public const int LayerPx = 512;

        /// <summary>The kinds of surface, in the shader's order (GeoCityForward.hlsl holds each one's tile and strength), and the texture each is made from.</summary>
        public static readonly (string name, string source)[] Layers =
        {
            ("plain", null),
            ("asphalt", "Ground/Asphalt_Old/Asphalt_Old"),
            ("paving", "Concrete/Concrete_GarageFloor/Concrete_GarageFloor"),
            ("dirt", "Ground/Dirt_Field/Dirt_Field"),
            ("grass", "Ground/Grass_Worn/Grass_Worn"),
            ("plaster", "Concrete/Concrete_Wall/Concrete_Wall"),
            ("brick", "Brick/Brick_Factory/Brick_Factory"),
            ("gravel", "Ground/Gravel/Gravel"),
            ("sheet", "Metal/Steel_Corrugated/Steel_Corrugated"),
            ("foliage", "Ground/Grass_Mossy/Grass_Mossy"),
            ("water", null),
            ("granite", "Rock/Rock_Granite/Rock_Granite"),
            ("sandstone", "Rock/Rock_Sandstone/Rock_Sandstone"),
        };

        public static int Layer(string name)
        {
            for (int i = 0; i < Layers.Length; i++) if (Layers[i].name == name) return i;
            throw new ArgumentException("no surface kind " + name);
        }

        /// <summary>The kind of surface a palette entry is.</summary>
        public static int LayerOf(string entry)
        {
            switch (entry)
            {
                case "carriageway": return Layer("asphalt");
                case "sidewalk": case "footway": case "paved": case "concrete": case "plinth": return Layer("paving");
                case "ground": case "bare": case "yard": case "sand": case "rock": return Layer("dirt");
                case "grass": case "park": case "median": case "crop": case "shrub": case "wetland": case "forest": return Layer("grass");
                case "roof_flat": case "scree": return Layer("gravel");
                case "roof_red": case "roof_green": case "roof_grey": case "roof_blue": case "roof_gold": return Layer("sheet");
                case "water": case "water_glacial": return Layer("water");
                case "rock_granite": case "cliff": return Layer("granite");
                case "rock_red": return Layer("sandstone");
                case "building": return Layer("plaster");
            }
            if (entry.StartsWith("leaf_")) return Layer("foliage");
            if (entry.StartsWith("wall_brick") || entry.StartsWith("wall_historic")) return Layer("brick");
            if (entry.StartsWith("wall_industrial")) return Layer("sheet");
            if (entry.StartsWith("wall_glass")) return Layer("plain");
            if (entry.StartsWith("wall_")) return Layer("plaster");
            return Layer("plain");
        }

        /// <summary>The kind of surface of every palette row (one byte a row).</summary>
        public static byte[] RowLayers()
        {
            var rows = new byte[GeoPalette.Height];
            for (int i = 0; i < GeoPalette.Entries.Length; i++)
                for (int y = i * GeoPalette.SwatchPx; y < (i + 1) * GeoPalette.SwatchPx; y++)
                    rows[y] = (byte)LayerOf(GeoPalette.Entries[i].name);
            foreach (var k in GeoPalette.Kits)
                for (int y = k.Row0; y < k.Row0 + 3 * k.Floors * GeoPalette.FloorPx; y++)
                    rows[y] = (byte)LayerOf(k.Family + "_a");
            return rows;
        }

        /// <summary>
        /// The façades' relief and glass, a pixel for each palette pixel: R and G the surface normal's lean along the
        /// wall and up it (128 = none), B how much of the pixel is glass. A pane is set back, a frame or a balcony
        /// stands out, a seam is a groove; found from the painted colours, so it always matches the palette.
        /// </summary>
        public static Color32[] Facade(Color32[] palette)
        {
            int w = GeoPalette.Width, h = GeoPalette.Height;
            var height = new float[w * h];
            var pane = new bool[w * h];
            // the first and last row of the band each row lies in: a slope is never taken across a band's edge
            var lo = new int[h];
            var hi = new int[h];
            for (int y = 0; y < h; y++) { lo[y] = 0; hi[y] = -1; }
            foreach (var k in GeoPalette.Kits)
                for (int v = 0; v < 3; v++)
                {
                    Color32 wall = GeoPalette.Colour(k.Family + "_" + "abc"[v]);
                    float wallLum = wall.r + wall.g + wall.b;
                    int y0 = k.Row0 + v * k.Floors * GeoPalette.FloorPx, y1 = y0 + k.Floors * GeoPalette.FloorPx;
                    for (int y = y0; y < y1; y++) { lo[y] = y0; hi[y] = y1 - 1; }
                    for (int y = y0; y < y1; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = palette[y * w + x];
                            if (c.r == wall.r && c.g == wall.g && c.b == wall.b) continue;
                            float lum = c.r + c.g + c.b;
                            if (GeoPalette.IsGlass(c)) { height[y * w + x] = -1f; pane[y * w + x] = true; }
                            else if (lum < wallLum * 0.62f) height[y * w + x] = -0.8f;       // a door, the shadow under a lintel
                            else if (lum < wallLum) height[y * w + x] = -0.3f;               // a seam, a canopy's underside
                            else height[y * w + x] = 0.35f;                                  // a frame, a balcony front
                        }
                }
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                if (hi[y] < 0)
                {
                    for (int x = 0; x < w; x++) px[y * w + x] = new Color32(128, 128, 0, 255);
                    continue;
                }
                int ya = Mathf.Max(y - 1, lo[y]), yb = Mathf.Min(y + 1, hi[y]);
                for (int x = 0; x < w; x++)
                {
                    int xa = (x + w - 1) % w, xb = (x + 1) % w;
                    // a Sobel step: the slope of the height, smoothed across the other direction
                    float dx = height[ya * w + xb] + 2f * height[y * w + xb] + height[yb * w + xb] - height[ya * w + xa] - 2f * height[y * w + xa] - height[yb * w + xa];
                    float dy = height[yb * w + xa] + 2f * height[yb * w + x] + height[yb * w + xb] - height[ya * w + xa] - 2f * height[ya * w + x] - height[ya * w + xb];
                    px[y * w + x] = new Color32(Pack(-dx * 0.2f), Pack(-dy * 0.2f), (byte)(pane[y * w + x] ? 255 : 0), 255);
                }
            }
            return px;
        }

        private static byte Pack(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 127f + 128f), 0, 255);

        // ---------- the detail layers ----------

        private static Texture2D Load(string path, bool linear)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
            src.LoadImage(File.ReadAllBytes(path));
            var rt = RenderTexture.GetTemporary(LayerPx, LayerPx, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            src.filterMode = FilterMode.Trilinear;
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var small = new Texture2D(LayerPx, LayerPx, TextureFormat.RGBA32, false, true);
            small.ReadPixels(new Rect(0, 0, LayerPx, LayerPx), 0, 0);
            small.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(src);
            return small;
        }

        /// <summary>
        /// The two sheets the detail layers are imported from, one square a layer, left to right. Colour: the source
        /// texture divided by its own average, so that 0.5 leaves the palette's colour as it is; a quarter of its own
        /// changes of hue is kept. Relief: the source normal map's two leans.
        /// </summary>
        public static (Texture2D colour, Texture2D relief) Sheets()
        {
            int n = Layers.Length;
            var colour = new Texture2D(LayerPx * n, LayerPx, TextureFormat.RGB24, false, true);
            var relief = new Texture2D(LayerPx * n, LayerPx, TextureFormat.RGB24, false, true);
            var flatColour = new Color32[LayerPx * LayerPx];
            var flatRelief = new Color32[LayerPx * LayerPx];
            for (int i = 0; i < flatColour.Length; i++) { flatColour[i] = new Color32(128, 128, 128, 255); flatRelief[i] = new Color32(128, 128, 255, 255); }
            for (int l = 0; l < n; l++)
            {
                Color32[] c = flatColour, r = flatRelief;
                if (Layers[l].source != null)
                {
                    string stem = "Assets/_Project/Art/Materials/" + Layers[l].source;
                    var albedo = Load(stem + "_Albedo.jpg", false);
                    var px = albedo.GetPixels();
                    double sr = 0, sg = 0, sb = 0;
                    foreach (var p in px) { sr += p.r; sg += p.g; sb += p.b; }
                    float mr = (float)(sr / px.Length), mg = (float)(sg / px.Length), mb = (float)(sb / px.Length);
                    c = new Color32[px.Length];
                    for (int i = 0; i < px.Length; i++)
                    {
                        float rr = px[i].r / mr, gg = px[i].g / mg, bb = px[i].b / mb, grey = (rr + gg + bb) / 3f;
                        c[i] = new Color32(Half(Mathf.Lerp(grey, rr, 0.25f)), Half(Mathf.Lerp(grey, gg, 0.25f)), Half(Mathf.Lerp(grey, bb, 0.25f)), 255);
                    }
                    UnityEngine.Object.DestroyImmediate(albedo);
                    var normal = Load(stem + "_Normal.jpg", true);
                    r = normal.GetPixels32();
                    UnityEngine.Object.DestroyImmediate(normal);
                }
                colour.SetPixels32(l * LayerPx, 0, LayerPx, LayerPx, c);
                relief.SetPixels32(l * LayerPx, 0, LayerPx, LayerPx, r);
            }
            colour.Apply();
            relief.Apply();
            return (colour, relief);
        }

        private static byte Half(float ratio) => (byte)Mathf.Clamp(Mathf.RoundToInt(ratio * 127.5f), 0, 255);

        // ---------- assets ----------

        public static void WriteAssets()
        {
            Directory.CreateDirectory(Dir);
            var rows = RowLayers();
            var mask = new Texture2D(1, GeoPalette.Height, TextureFormat.RGB24, false, true);
            var maskPx = new Color32[rows.Length];
            for (int i = 0; i < rows.Length; i++) maskPx[i] = new Color32(rows[i], 0, 0, 255);
            mask.SetPixels32(maskPx);
            File.WriteAllBytes(MaskPath, mask.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(mask);

            var facade = new Texture2D(GeoPalette.Width, GeoPalette.Height, TextureFormat.RGB24, false, true);
            facade.SetPixels32(Facade(GeoPalette.Pixels()));
            File.WriteAllBytes(FacadePath, facade.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(facade);

            var (colour, relief) = Sheets();
            File.WriteAllBytes(DetailPath, colour.EncodeToJPG(92));
            File.WriteAllBytes(DetailNormalPath, relief.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(colour);
            UnityEngine.Object.DestroyImmediate(relief);

            AssetDatabase.Refresh();
            Import(MaskPath, i =>
            {
                i.filterMode = FilterMode.Point; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed;
                i.wrapMode = TextureWrapMode.Clamp;
            });
            Import(FacadePath, i =>
            {
                i.filterMode = FilterMode.Trilinear; i.anisoLevel = 8; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.wrapModeU = TextureWrapMode.Repeat; i.wrapModeV = TextureWrapMode.Clamp;
            });
            foreach (string path in new[] { DetailPath, DetailNormalPath })
                Import(path, i =>
                {
                    i.textureShape = TextureImporterShape.Texture2DArray;
                    var s = new TextureImporterSettings();
                    i.ReadTextureSettings(s);
                    s.flipbookColumns = Layers.Length;
                    s.flipbookRows = 1;
                    i.SetTextureSettings(s);
                    i.filterMode = FilterMode.Trilinear; i.anisoLevel = 8; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.CompressedHQ;
                    i.wrapMode = TextureWrapMode.Repeat;
                });
        }

        private static void Import(string path, Action<TextureImporter> set)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.maxTextureSize = 8192;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.None;
            set(importer);
            importer.SaveAndReimport();
        }

        private static Texture2D flat;

        /// <summary>
        /// The material of a stretch of terrain: its surface texture as the colour, and, when the city shader is in
        /// the project, the kind of surface of every cell, so that earth, grass and asphalt each get their own detail.
        /// </summary>
        public static Material Terrain(Texture2D surface, Texture2D kinds, string name)
        {
            var m = GeoPalette.Lit(surface, name);
            var shader = Shader.Find(ShaderName);
            var detail = AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailPath);
            var relief = AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailNormalPath);
            if (shader == null || detail == null || relief == null) return m;
            if (flat == null)
            {
                flat = new Texture2D(1, 1, TextureFormat.RGB24, false, true) { name = "GeoFacadeNone" };
                flat.SetPixels32(new[] { new Color32(128, 128, 0, 255) });
                flat.Apply();
            }
            m.shader = shader;
            m.SetTexture("_BaseMap", surface);
            m.SetTexture("_GeoMask", kinds);
            m.SetTexture("_GeoFacadeNormal", flat);
            m.SetTexture("_GeoDetail", detail);
            m.SetTexture("_GeoDetailNormal", relief);
            return m;
        }

        /// <summary>Puts the city shader and its textures on the palette material, when all of them are in the project.</summary>
        public static bool Apply(Material m)
        {
            if (m == null) return false;
            var shader = Shader.Find(ShaderName);
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
            var facade = AssetDatabase.LoadAssetAtPath<Texture2D>(FacadePath);
            var detail = AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailPath);
            var relief = AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailNormalPath);
            if (shader == null || mask == null || facade == null || detail == null || relief == null) return false;
            if (m.shader == shader && m.GetTexture("_GeoMask") == mask && m.GetTexture("_GeoFacadeNormal") == facade
                && m.GetTexture("_GeoDetail") == detail && m.GetTexture("_GeoDetailNormal") == relief) return true;
            var baseMap = m.GetTexture("_BaseMap");
            m.shader = shader;
            m.SetTexture("_BaseMap", baseMap);
            m.SetTexture("_GeoMask", mask);
            m.SetTexture("_GeoFacadeNormal", facade);
            m.SetTexture("_GeoDetail", detail);
            m.SetTexture("_GeoDetailNormal", relief);
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return true;
        }
    }
}
