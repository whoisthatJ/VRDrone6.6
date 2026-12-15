using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Ushqyr.Game;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Writes the content packs of the generated places (<see cref="LocationPacks"/>): <c>shared.pack</c> with every
    /// asset that two or more places use, and one pack per place. The school build leaves the places' scenes out of the
    /// program, and its installer offers each pack as a component.
    /// </summary>
    public static class LocationPackBuilder
    {
        public const string Folder = "Builds/School/Packs";

        /// <summary>The places whose flight scene has been generated on this PC.</summary>
        public static string[] Ready() => LocationFlight.Offered.Where(id => File.Exists(LocationFlight.ScenePath(id))).ToArray();

        /// <summary>The assets that go to the shared pack: whatever more than one of the scenes needs, scripts and scenes aside.</summary>
        public static string[] SharedAssets(IEnumerable<string> scenes)
        {
            var users = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string scene in scenes)
                foreach (string asset in AssetDatabase.GetDependencies(scene, true))
                    if (Packable(asset)) users[asset] = users.TryGetValue(asset, out int n) ? n + 1 : 1;
            return users.Where(u => u.Value > 1).Select(u => u.Key).OrderBy(a => a, StringComparer.Ordinal).ToArray();
        }

        private static bool Packable(string asset)
        {
            if (!asset.StartsWith("Assets/", StringComparison.Ordinal) && !asset.StartsWith("Packages/", StringComparison.Ordinal)) return false;
            if (asset.IndexOf("/Editor/", StringComparison.Ordinal) >= 0) return false;
            string kind = Path.GetExtension(asset).ToLowerInvariant();
            return kind != ".cs" && kind != ".unity" && kind != ".dll" && kind != ".asmdef" && kind != ".hlsl" && kind != ".cginc";
        }

        /// <summary>Builds the packs of some scenes into a folder, for Windows; returns the report, and throws when Unity refuses.</summary>
        public static string Build(string folder, string[] scenes)
        {
            if (scenes.Length == 0) throw new InvalidOperationException("no place has been generated on this PC: there is nothing to pack");
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.pack")) File.Delete(old);          // a place that is no longer offered leaves nothing behind
            var packs = new List<AssetBundleBuild> { new AssetBundleBuild { assetBundleName = LocationPacks.Shared, assetNames = SharedAssets(scenes) } };
            foreach (string scene in scenes)
                packs.Add(new AssetBundleBuild { assetBundleName = Path.GetFileNameWithoutExtension(scene).ToLowerInvariant() + ".pack", assetNames = new[] { scene } });
            if (packs[0].assetNames.Length == 0) throw new InvalidOperationException("the places share nothing: the shared pack would be empty");
            var made = BuildPipeline.BuildAssetBundles(folder, packs.ToArray(), BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
            if (made == null) throw new InvalidOperationException("Unity did not build the packs: see the console");
            var report = new StringBuilder();
            double total = 0;
            foreach (AssetBundleBuild pack in packs)
            {
                double mb = new FileInfo(Path.Combine(folder, pack.assetBundleName)).Length / 1048576.0;
                total += mb;
                report.Append(pack.assetBundleName).Append(' ').Append(mb.ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(" MB\n");
            }
            return report.Append("together ").Append(total.ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(" MB").ToString();
        }

        /// <summary>The list of what the packs use, for the program's build: without it the engine would leave out parts that only the places need.</summary>
        public static string ManifestOf(string folder) => $"{folder}/{Path.GetFileName(folder)}.manifest";
    }
}
