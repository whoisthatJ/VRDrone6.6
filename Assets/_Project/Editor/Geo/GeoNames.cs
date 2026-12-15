using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using Ushqyr.Geo;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>What a street-name plate says: Kazakh first, Russian under it, shortened by the usual abbreviations when long.</summary>
    public static class GeoNames
    {
        public const int PlateChars = 24;
        public const string KazakhLetters = "әғқңөұүһіӘҒҚҢӨҰҮҺІ";

        // the longer forms first, so that "тұйық көшесі" is not caught by "көшесі"
        private static readonly (string word, string shortForm)[] Short =
        {
            ("шағын ауданы", "ш/а"), ("тұйық көшесі", "тұйығы"), ("көшесі", "к-сі"), ("даңғылы", "даңғ."), ("бульвары", "б-ры"), ("алаңы", "ал."),
            ("жағалауы", "жағ."), ("микрорайон", "мкр"), ("набережная", "наб."), ("переулок", "пер."), ("проспект", "пр."), ("площадь", "пл."),
            ("бульвар", "б-р"), ("проезд", "пр-д"), ("улица", "ул."), ("шоссе", "ш."), ("имени", "им."), ("атындағы", "ат."),
        };

        /// <summary>The first name there is, in the order Kazakh, Russian, English.</summary>
        public static string Kazakh(Geodatabase.Name n) => First(n?.Kk, n?.Ru, n?.En);
        public static string Russian(Geodatabase.Name n) => First(n?.Ru, n?.Kk, n?.En);

        private static string First(params string[] names) => names.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim();

        /// <summary>A name shortened by the usual abbreviations when it is longer than <paramref name="max"/> characters.</summary>
        public static string Abbreviate(string name, int max = PlateChars)
        {
            if (string.IsNullOrEmpty(name) || name.Length <= max) return name;
            foreach (var (word, shortForm) in Short)
            {
                int at = name.IndexOf(word, StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                bool wholeWord = (at == 0 || !char.IsLetter(name[at - 1])) && (at + word.Length == name.Length || !char.IsLetter(name[at + word.Length]));
                if (!wholeWord) continue;
                name = name.Substring(0, at) + shortForm + name.Substring(at + word.Length);
                if (name.Length <= max) break;
            }
            return name;
        }

        /// <summary>The lines of a plate: one when the Kazakh and Russian names are the same, otherwise Kazakh over Russian. Empty without a name.</summary>
        public static string[] PlateLines(Geodatabase.Name n, int max = PlateChars)
        {
            string kk = Kazakh(n), ru = Russian(n);
            if (kk == null) return new string[0];
            return string.Equals(kk, ru, StringComparison.OrdinalIgnoreCase) ? new[] { Abbreviate(kk, max) } : new[] { Abbreviate(kk, max), Abbreviate(ru, max) };
        }
    }

    /// <summary>Street-name plates on posts at the ends of every named street, and the list of names for the location's map.</summary>
    public sealed class NamesLayer : ILayerGenerator
    {
        public const string FontPath = "Assets/_Project/Art/Materials/Geo/GeoPlates SDF.asset";
        public const string FontSource = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        public const float BoardWidth = 1.7f, BoardHeight = 0.46f, BoardAt = 2.9f, TextWidth = 1.58f, TextHeight = 0.38f;
        public const float ReadableTo = 250f;     // the lettering is not drawn from further away than this; the boards from twice as far
        /// <summary>A named piece shorter than this is a scrap inside a junction: a post there would stand on the crossing street.</summary>
        public const float ShortestM = 12f;
        public LocationLayers Layer => LocationLayers.Names;

        public static TMP_FontAsset Font() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        /// <summary>Every character a plate may need: Latin, digits, Russian and Kazakh Cyrillic, and the usual signs.</summary>
        public static string PlateCharacters()
        {
            var sb = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            for (char c = 'Ѐ'; c <= 'џ'; c++) sb.Append(c);
            sb.Append(GeoNames.KazakhLetters).Append("№«»–—…’");
            return sb.ToString();
        }

        /// <summary>
        /// Writes the plates' own font asset: a fixed atlas with every character of <see cref="PlateCharacters"/>, so
        /// that building a location never changes a font of the user interface, and all lettering is one material.
        /// </summary>
        [MenuItem("Ushqyr/Locations/Write Plate Font")]
        public static void WriteFont()
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSource);
            if (source == null) throw new InvalidOperationException("no font at " + FontSource);
            var font = TMP_FontAsset.CreateFontAsset(source, 72, 7, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            font.name = "GeoPlates SDF";
            font.TryAddCharacters(PlateCharacters(), out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("the plate font lacks: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.DeleteAsset(FontPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FontPath));
            AssetDatabase.CreateAsset(font, FontPath);
            font.atlasTexture.name = "GeoPlates Atlas";
            font.material.name = "GeoPlates Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            var parent = new GameObject("Names").transform;
            parent.SetParent(ctx.Root, false);
            var texts = new GameObject("Plates").transform;
            texts.SetParent(parent, false);
            var baked = new Dictionary<(int, int, Material), List<CombineInstance>>();
            var plates = new List<GeoLabels.Plate>();
            var font = Font();
            if (font == null) ctx.Report.Notes.Add("no font for name plates at " + FontPath);
            Vector2 blue = GeoPalette.Uv("plate"), metal = GeoPalette.Uv("metal");
            var placed = new HashSet<(string, int, int)>();

            foreach (var r in db.Roads.OrderBy(r => r.Id, StringComparer.Ordinal))
            {
                if (r.Name == null || r.Centre.Length < 2 || r.Tunnel || r.Level > 0 || StreetLayer.IsWalk(r.Class)) continue;
                string[] lines = GeoNames.PlateLines(r.Name);
                if (lines.Length == 0) continue;
                float length = 0;
                for (int i = 1; i < r.Centre.Length; i++) length += Flat(r.Centre[i] - r.Centre[i - 1]).magnitude;
                if (length < ShortestM) continue;
                for (int end = 0; end < 2; end++)
                {
                    // a little way in from the end, on the right of someone entering the street there
                    Along(r.Centre, end == 0, Mathf.Min(7f, length * 0.3f), out Vector3 at, out Vector3 dir);
                    Vector3 side = new Vector3(dir.z, 0, -dir.x);
                    Vector3 foot = at + side * (r.Width * 0.5f + 1.3f);
                    if (!ctx.InReach(foot.x, foot.z)) continue;
                    if (!placed.Add((lines[0], Mathf.RoundToInt(foot.x / 25f), Mathf.RoundToInt(foot.z / 25f)))) continue;
                    foot.y = ctx.GroundY(foot.x, foot.z);
                    string text = string.Join("\n", lines);
                    Vector3 centre = Plate(ctx.Chunk(foot.x, foot.z), foot, dir, side, blue, metal);
                    plates.Add(new GeoLabels.Plate { id = r.Id + (end == 0 ? ":a" : ":b"), text = text, position = centre });
                    if (font != null)
                    {
                        var ck = ctx.ChunkKey(foot.x, foot.z);
                        var key = (ck.Item1 * 100000 + ck.Item2, ck.Item3);
                        var tmp = Text(texts, font, "plate", centre + side * 0.016f, side, text);
                        Bake(tmp, key, baked);
                        tmp.transform.SetPositionAndRotation(centre - side * 0.016f, Quaternion.LookRotation(side, Vector3.up));
                        Bake(tmp, key, baked);
                        UnityEngine.Object.DestroyImmediate(tmp.gameObject);
                    }
                    report.Features++;
                }
            }
            // the boards and posts, chunked like everything else, sit beside the texts
            var holder = ctx.Root;
            ctx.Root = parent;
            ctx.Flush("Boards", report, GeoPalette.Material(), false, ReadableTo * 2f);
            ctx.Root = holder;
            // the lettering of all plates of a chunk is one mesh per font material: no text components are left in the scene
            foreach (var key in baked.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ThenBy(k => k.Item3.name, StringComparer.Ordinal))
            {
                var mesh = new Mesh { name = $"Plates_{key.Item1}_{key.Item2}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(baked[key].ToArray(), true, true);
                mesh.tangents = null;                                  // lettering is not lit: 16 bytes a vertex nothing reads
                foreach (var c in baked[key]) UnityEngine.Object.DestroyImmediate(c.mesh);
                var go = new GameObject(mesh.name) { isStatic = true };
                go.transform.SetParent(texts, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = key.Item3;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                BuildContext.HideBeyond(go, ReadableTo);
                report.Objects++;
                report.Triangles += (int)(mesh.GetIndexCount(0) / 3);
            }

            var labels = parent.gameObject.AddComponent<GeoLabels>();
            labels.plates = plates.ToArray();
            labels.entries = db.Labels.Select(l => new GeoLabels.Entry
            {
                id = l.Id, kind = l.Kind, east = l.Position.x, north = l.Position.y, heading = l.Heading,
                kk = GeoNames.Kazakh(l.Name), ru = GeoNames.Russian(l.Name), en = l.Name?.En ?? GeoNames.Kazakh(l.Name),
            }).ToArray();
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

        /// <summary>The point <paramref name="distance"/> metres along a line from one of its ends, and the direction of travel into the line there.</summary>
        private static void Along(Vector3[] line, bool fromStart, float distance, out Vector3 at, out Vector3 dir)
        {
            int n = line.Length;
            at = fromStart ? line[0] : line[n - 1];
            dir = Vector3.forward;
            for (int k = 1; k < n; k++)
            {
                Vector3 a = fromStart ? line[k - 1] : line[n - k], b = fromStart ? line[k] : line[n - k - 1];
                Vector3 step = Flat(b - a);
                float len = step.magnitude;
                if (len < 1e-4f) continue;
                dir = step / len;
                if (distance <= len) { at = a + (b - a) * (distance / len); return; }
                distance -= len;
                at = b;
            }
        }

        /// <summary>The post and the blue board; returns the middle of the board.</summary>
        private static Vector3 Plate(GeoMeshBuilder mesh, Vector3 foot, Vector3 dir, Vector3 side, Vector2 blue, Vector2 metal)
        {
            const float p = 0.04f;
            Vector3 top = foot + Vector3.up * (BoardAt + BoardHeight * 0.5f), bottom = foot + Vector3.down * 0.3f;
            Vector3[] ring = { dir * p + side * p, dir * p - side * p, -dir * p - side * p, -dir * p + side * p };
            for (int i = 0; i < 4; i++) mesh.Quad(bottom + ring[i], top + ring[i], top + ring[(i + 1) % 4], bottom + ring[(i + 1) % 4], metal);
            // the board: along the street, readable from both sides
            Vector3 centre = foot + Vector3.up * BoardAt + side * (p + 0.012f);
            Vector3 halfW = dir * (BoardWidth * 0.5f), halfH = Vector3.up * (BoardHeight * 0.5f), thick = side * 0.01f;
            mesh.Quad(centre - halfW - halfH + thick, centre - halfW + halfH + thick, centre + halfW + halfH + thick, centre + halfW - halfH + thick, blue);
            mesh.Quad(centre + halfW - halfH - thick, centre + halfW + halfH - thick, centre - halfW + halfH - thick, centre - halfW - halfH - thick, blue);
            return centre;
        }

        /// <summary>Copies the letters a text component has laid out, where it stands now, into the lists to be merged.</summary>
        private static void Bake(TextMeshPro tmp, (int, int) chunk, Dictionary<(int, int, Material), List<CombineInstance>> into)
        {
            tmp.ForceMeshUpdate();
            void Take(Mesh mesh, Material material, Matrix4x4 place)
            {
                if (mesh == null || material == null || mesh.vertexCount == 0) return;
                var key = (chunk.Item1, chunk.Item2, material);
                if (!into.TryGetValue(key, out var list)) into[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = UnityEngine.Object.Instantiate(mesh), transform = place });
            }
            Take(tmp.mesh, tmp.fontSharedMaterial, tmp.transform.localToWorldMatrix);
            foreach (var sub in tmp.GetComponentsInChildren<TMP_SubMesh>())                  // letters that came from a fallback font
                Take(sub.mesh, sub.sharedMaterial, sub.transform.localToWorldMatrix);
        }

        /// <summary>White text on a face whose outward direction is <paramref name="normal"/>; it shrinks to fit the plate.</summary>
        public static TextMeshPro Text(Transform parent, TMP_FontAsset font, string name, Vector3 position, Vector3 normal, string text)
        {
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-normal, Vector3.up));
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.rectTransform.sizeDelta = new Vector2(TextWidth, TextHeight);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.45f;
            tmp.fontSizeMax = 1.7f;
            tmp.lineSpacing = -12f;
            tmp.color = Color.white;
            tmp.text = text;
            tmp.ForceMeshUpdate();
            return tmp;
        }
    }
}
