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
        public void OnlyTheDryCitiesHaveParchedGrassAndWateredLandStaysGreener()
        {
            Assert.AreEqual(0f, GeoCityStyle.Dryness("kz_almaty_centre", "grass"));
            Assert.AreEqual(0f, GeoCityStyle.Dryness(null, "grass"));
            float grass = GeoCityStyle.Dryness("kz_turkistan_azret_sultan", "grass"), park = GeoCityStyle.Dryness("kz_turkistan_azret_sultan", "park");
            Assert.Greater(grass, park);
            Assert.Greater(park, 0f);
            Assert.AreEqual(0f, GeoCityStyle.Dryness("kz_turkistan_azret_sultan", "crop"));
        }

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
            var palette = GeoPalette.Paint();
            Color32[] facade = GeoCityLook.Facade(palette);
            Assert.AreEqual(palette.Colour.Length, facade.Length);
            int w = GeoPalette.Width;
            // no swatch has relief, and only the glass_ ones are glass
            for (int i = 0; i < GeoPalette.SwatchSlots * GeoPalette.SwatchPx * w; i++)
                {
                int slot = i / w / GeoPalette.SwatchPx;
                bool glass = slot < GeoPalette.Entries.Length && GeoPalette.Entries[slot].name.StartsWith("glass_");
                if (facade[i].r != 128 || facade[i].g != 128 || facade[i].b != (glass ? 255 : 0)) Assert.Fail("a swatch pixel has relief or the wrong glass, row " + i / w);
            }
            foreach (var kit in GeoPalette.Kits)
            {
                int y0 = kit.Row0, y1 = kit.Row0 + kit.Rows, panes = 0, leaning = 0;
                for (int y = y0; y < y1; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 f = facade[y * w + x];
                        if (f.b == 255) { panes++; if (!palette.Glass[y * w + x]) Assert.Fail(kit.Name + ": glass where none is painted"); }
                        if (f.r != 128 || f.g != 128) leaning++;
                    }
                Assert.Greater(panes, (y1 - y0) * w / 30, kit.Name + ": panes");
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
            Color32[] now = GeoCityLook.Facade(GeoPalette.Paint()), was = facade.GetPixels32();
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
                Assert.AreEqual(1f, m.GetVector("_GeoGround").x);
                foreach (string slot in new[] { "_GeoWeightA", "_GeoWeightB", "_GeoGreen", "_GeoBare" })
                {
                    Assert.IsNotNull(m.GetTexture(slot), slot);
                    Assert.AreEqual(GeoGround.Side(db.SurfaceCore.Width), m.GetTexture(slot).width, slot);
                    Assert.AreEqual(GeoGround.Side(db.SurfaceCore.Height), m.GetTexture(slot).height, slot);
                }
            }
            finally { Object.DestroyImmediate(report.Root); }
        }

        [Test]
        public void GroundPassesFromOneKindToTheNextInSmallSteps()
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            var ground = GeoGround.From(db, db.SurfaceCore, GeoPalette.Colour);
            int w = ground.Width, n = w * ground.Height;
            float steepest = 0f;
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                foreach (var plane in ground.Weight)
                {
                    sum += plane[i];
                    if (i % w > 0) steepest = Mathf.Max(steepest, Mathf.Abs(plane[i] - plane[i - 1]));
                }
                Assert.AreEqual(1f, sum, 0.001f, "the shares of a cell add up to one");
            }
            Assert.Less(steepest, 0.6f, "no border is a step from all to nothing");
            Assert.Greater(steepest, 0.05f, "the kinds still differ");
            var again = GeoGround.From(db, db.SurfaceCore, GeoPalette.Colour);
            CollectionAssert.AreEqual(ground.Weight[0], again.Weight[0], "the same ground every time");
        }

        [Test]
        public void TheShaderAndTheCodeAgreeOnTheKindsOfGround()
        {
            string hlsl = File.ReadAllText("Assets/_Project/Art/Shaders/GeoCityForward.hlsl");
            var m = Regex.Match(hlsl, @"kGeoGroundKind\[8\]\s*=\s*\{([^}]*)\}");
            Assert.IsTrue(m.Success);
            int[] kinds = m.Groups[1].Value.Split(',').Select(v => int.Parse(v.Trim())).ToArray();
            CollectionAssert.AreEqual(GeoGround.Kinds.Select(GeoCityLook.Layer).ToArray(), kinds);
        }
    }
}
