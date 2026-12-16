using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ushqyr.EditorTools
{
    /// <summary>
    /// Makes the materials of the training scenarios and sets up their models and flipbooks (Resources/Training). The
    /// sources are made by Tools/Blender/training. Run again after any of them changes; it gives the same result.
    /// </summary>
    public static class TrainingProps
    {
        public const string Folder = "Assets/_Project/Resources/Training";

        [MenuItem("Ushqyr/Art/Training Props")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            foreach (string name in new[] { "Flame_Sheet", "Smoke_Sheet" }) Sheet(Folder + "/" + name + ".png");
            foreach (string fx in new[] { "Flame", "Smoke", "Spark", "Embers", "Scorch", "Flood", "Defect" })
            {
                Material m = Make(fx, "Ushqyr/Training/" + fx);
                if (fx == "Flame" || fx == "Smoke") m.SetTexture("_Sheet", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + fx + "_Sheet.png"));
            }
            Lit("Cloth", Color.white, 0.12f);
            Lit("Trousers", new Color(0.07f, 0.08f, 0.11f), 0.10f);
            Lit("Skin", new Color(0.58f, 0.36f, 0.25f), 0.35f);
            Lit("Hair", new Color(0.035f, 0.025f, 0.02f), 0.35f);
            Lit("Boots", new Color(0.05f, 0.035f, 0.025f), 0.30f);
            Lit("Pack", new Color(0.10f, 0.13f, 0.09f), 0.20f);
            Lit("Paint", Color.white, 0.88f, 0.15f);
            Lit("Glass", new Color(0.015f, 0.018f, 0.02f), 0.96f);
            Lit("Trim", new Color(0.02f, 0.02f, 0.02f), 0.35f);
            Lit("Tyre", new Color(0.018f, 0.018f, 0.018f), 0.12f);
            Lit("Rim", new Color(0.45f, 0.46f, 0.48f), 0.65f, 0.9f);
            Lit("Lamp", new Color(0.85f, 0.87f, 0.9f), 0.92f);
            Lit("TailLamp", new Color(0.4f, 0.01f, 0.01f), 0.85f);
            Lit("Structure", Color.white, 0.45f);
            Material concrete = Lit("Concrete", Color.white, 0.2f);
            var wall = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Materials/Concrete/Concrete_Wall/Concrete_Wall_Albedo.jpg");
            var bumps = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Materials/Concrete/Concrete_Wall/Concrete_Wall_Normal.jpg");
            concrete.SetTexture("_BaseMap", wall);
            concrete.SetTexture("_BumpMap", bumps);
            concrete.SetTextureScale("_BaseMap", new Vector2(0.5f, 0.5f));
            concrete.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(concrete);
            AssetDatabase.SaveAssets();
            foreach (string name in new[] { "Person_A", "Person_B", "Person_C", "Car", "Pile" }) Model(Folder + "/" + name + ".fbx");
            Debug.Log("[TrainingProps] done");
        }

        private static Material Make(string name, string shader)
        {
            string path = Folder + "/M_Training_" + name + ".mat";
            Shader s = Shader.Find(shader);
            if (s == null) throw new IOException("no shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = s;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Lit(string name, Color colour, float smooth, float metal = 0f)
        {
            Material m = Make(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        private static void Sheet(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) throw new IOException("no flipbook " + path);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.streamingMipmaps = false;
            ti.maxTextureSize = 2048;
            TextureImporterPlatformSettings pc = ti.GetPlatformTextureSettings("Standalone");
            pc.overridden = true;
            pc.maxTextureSize = 2048;
            pc.format = TextureImporterFormat.BC7;
            ti.SetPlatformTextureSettings(pc);
            ti.SaveAndReimport();
        }

        private static void Model(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) throw new IOException("no model " + path);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.isReadable = false;
            mi.addCollider = false;
            mi.generateSecondaryUV = false;
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(part is Material m)) continue;
                string want = m.name == "Char" ? "Embers" : m.name;
                var mine = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/M_Training_" + want + ".mat");
                if (mine != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mine);
            }
            mi.SaveAndReimport();
        }
    }
}
