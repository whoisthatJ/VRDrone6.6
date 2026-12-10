using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>The look of generated cities (LOCATIONS_PLAN.md D-L49): the shader's textures agree with the palette and with the shader.</summary>
    public class GeoCityLookTests
    {
        [Test]
        public void EveryPaletteRowHasAKindOfSurfaceTheShaderKnows()
        {
            byte[] rows = GeoCityLook.RowLayers();
            Assert.AreEqual(GeoPalette.Height, rows.Length);
            Assert.IsTrue(rows.All(r => r < GeoCityLook.Layers.Length));
            Assert.AreEqual(GeoCityLook.Layer("asphalt"), rows[(int)(GeoPalette.Uv("carriageway").y * GeoPalette.Height)]);
            Assert.AreEqual(GeoCityLook.Layer("grass"), rows[(int)(GeoPalette.Uv("park").y * GeoPalette.Height)]);
            Assert.AreEqual(GeoCityLook.Layer("water"), rows[(int)(GeoPalette.Uv("water").y * GeoPalette.Height)]);
            Assert.AreEqual(GeoCityLook.Layer("foliage"), rows[(int)(GeoPalette.Uv("leaf_elm").y * GeoPalette.Height)]);
            var panel5 = GeoPalette.KitOf("panel5");
            Assert.AreEqual(GeoCityLook.Layer("brick"), rows[panel5.Row0 + 3]);
            Assert.AreEqual(GeoCityLook.Layer("plaster"), rows[GeoPalette.KitOf("panel9").Row0 + 3]);
        }

        [Test]
        public void TheShaderHoldsAsManyKindsAsTheCode()
        {
            string hlsl = File.ReadAllText("Assets/_Project/Art/Shaders/GeoCityForward.hlsl");
            Assert.AreEqual(GeoCityLook.Layers.Length, int.Parse(Regex.Match(hlsl, @"#define GEO_LAYERS (\d+)").Groups[1].Value));
            foreach (string table in new[] { "kGeoTile", "kGeoColour", "kGeoRelief", "kGeoSmooth" })
            {
                var m = Regex.Match(hlsl, table + @"\[GEO_LAYERS\]\s*=\s*\{([^}]*)\}");
                Assert.IsTrue(m.Success, table);
                Assert.AreEqual(GeoCityLook.Layers.Length, m.Groups[1].Value.Split(',').Length, table);
            }
        }

        [Test]
        public void EveryKindsSourceTextureIsInTheProject()
        {
            foreach (var (name, source) in GeoCityLook.Layers)
            {
                if (source == null) continue;
                Assert.IsTrue(File.Exists("Assets/_Project/Art/Materials/" + source + "_Albedo.jpg"), name);
                Assert.IsTrue(File.Exists("Assets/_Project/Art/Materials/" + source + "_Normal.jpg"), name);
            }
        }

        [Test]
        public void PanesAreGlassAndSetBackAndPlainWallIsFlat()
        {
            Color32[] palette = GeoPalette.Pixels();
            Color32[] facade = GeoCityLook.Facade(palette);
            Assert.AreEqual(palette.Length, facade.Length);
            int w = GeoPalette.Width;
            // no swatch is glass or has relief
            for (int i = 0; i < GeoPalette.SwatchSlots * GeoPalette.SwatchPx * w; i++)
                if (facade[i].r != 128 || facade[i].g != 128 || facade[i].b != 0) Assert.Fail("a swatch pixel has relief or glass, row " + i / w);
            foreach (var kit in GeoPalette.Kits)
            {
                int y0 = kit.Row0, y1 = kit.Row0 + 3 * kit.Floors * GeoPalette.FloorPx, panes = 0, leaning = 0;
                for (int y = y0; y < y1; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 f = facade[y * w + x];
                        if (f.b == 255) { panes++; Assert.IsTrue(GeoPalette.IsGlass(palette[y * w + x])); }
                        if (f.r != 128 || f.g != 128) leaning++;
                    }
                Assert.Greater(panes, (y1 - y0) * w / 20, kit.Name + ": panes");
                Assert.Greater(leaning, 0, kit.Name + ": relief");
            }
        }

        [Test]
        public void TheSharedMaterialDrawsWithTheCityShaderAndAllItsTextures()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(GeoPalette.MaterialPath);
            Assert.IsNotNull(m);
            Assert.AreEqual(GeoCityLook.ShaderName, m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
            Assert.AreEqual(0, ShaderUtil.GetShaderMessageCount(m.shader));
            foreach (string slot in new[] { "_BaseMap", "_GeoMask", "_GeoFacadeNormal", "_GeoDetail", "_GeoDetailNormal" })
                Assert.IsNotNull(m.GetTexture(slot), slot);
            Assert.AreEqual(GeoCityLook.Layers.Length, ((Texture2DArray)m.GetTexture("_GeoDetail")).depth);
            Assert.AreEqual(GeoCityLook.Layers.Length, ((Texture2DArray)m.GetTexture("_GeoDetailNormal")).depth);
            Assert.AreEqual(GeoPalette.Height, m.GetTexture("_GeoMask").height);
            Assert.AreEqual(FilterMode.Point, m.GetTexture("_GeoMask").filterMode);
        }

        [Test]
        public void TheSavedMaskAndFacadeAreWhatTheCodeMakesNow()
        {
            // a changed palette or kit without "Write Palette Material" would leave the saved textures behind
            var mask = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
            mask.LoadImage(File.ReadAllBytes(GeoCityLook.MaskPath));
            byte[] rows = GeoCityLook.RowLayers();
            Color32[] saved = mask.GetPixels32();
            Assert.AreEqual(rows.Length, saved.Length);
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(rows[i], saved[i].r, "row " + i);
            Object.DestroyImmediate(mask);

            var facade = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
            facade.LoadImage(File.ReadAllBytes(GeoCityLook.FacadePath));
            Color32[] now = GeoCityLook.Facade(GeoPalette.Pixels()), was = facade.GetPixels32();
            Assert.AreEqual(now.Length, was.Length);
            for (int i = 0; i < now.Length; i++)
                if (now[i].r != was[i].r || now[i].g != was[i].g || now[i].b != was[i].b) Assert.Fail("the saved façade relief differs at pixel " + i);
            Object.DestroyImmediate(facade);

            var palette = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            palette.LoadImage(File.ReadAllBytes(GeoPalette.TexturePath));
            Color32[] p = GeoPalette.Pixels(), q = palette.GetPixels32();
            for (int i = 0; i < p.Length; i++)
                if (p[i].r != q[i].r || p[i].g != q[i].g || p[i].b != q[i].b) Assert.Fail("the saved palette differs at pixel " + i);
            Object.DestroyImmediate(palette);
        }

        [Test]
        public void TerrainOfABuiltLocationCarriesTheKindOfEveryCell()
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            var report = LocationBuilder.Build(db, LocationLayers.Terrain, new Ushqyr.EditorTools.Geo.BuildOptions { Colliders = false });
            try
            {
                var terrain = report.Root.GetComponentsInChildren<MeshRenderer>().First(r => r.name.StartsWith("Terrain_Core"));
                Material m = terrain.sharedMaterial;
                Assert.AreEqual(GeoCityLook.ShaderName, m.shader.name);
                var kinds = (Texture2D)m.GetTexture("_GeoMask");
                var surface = (Texture2D)m.GetTexture("_BaseMap");
                Assert.AreEqual(surface.width, kinds.width);
                Assert.AreEqual(surface.height, kinds.height);
                Assert.IsTrue(kinds.GetPixelData<byte>(0).ToArray().All(k => k < GeoCityLook.Layers.Length));
                Assert.Greater(kinds.GetPixelData<byte>(0).ToArray().Distinct().Count(), 1);
            }
            finally { Object.DestroyImmediate(report.Root); }
        }
    }
}
