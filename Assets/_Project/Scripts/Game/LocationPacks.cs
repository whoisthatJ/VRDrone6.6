using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ushqyr.Game
{
    /// <summary>
    /// The real places as content packs (LOCATIONS_PLAN §11, "Installer"): one file per place beside the program plus
    /// one with what several places use, so that a school installs only the places it wants. A scene that is part of the
    /// program opens as before; one that is not is taken from its pack.
    /// </summary>
    public static class LocationPacks
    {
        public const string Shared = "shared.pack";
        /// <summary>Where the installer puts the packs.</summary>
        public static string Folder { get; set; } = Path.Combine(Application.streamingAssetsPath, "Packs");

        public static string FileOf(string scene) => Path.Combine(Folder, scene.ToLowerInvariant() + ".pack");

        private static readonly Dictionary<string, AssetBundle> Places = new Dictionary<string, AssetBundle>();
        private static AssetBundle _shared;

        private static bool InProgram(string scene) => Application.CanStreamedLevelBeLoaded(scene);

        /// <summary>True when the scene can be opened: it is in the program, in a pack already open, or in a pack on the disk.</summary>
        public static bool Installed(string scene) =>
            !string.IsNullOrEmpty(scene) && (InProgram(scene) || (File.Exists(FileOf(scene)) && File.Exists(Path.Combine(Folder, Shared))));

        /// <summary>Makes a scene ready to be loaded by its name; false when this copy of the simulator does not have it.</summary>
        public static bool Open(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            if (Places.ContainsKey(scene) || InProgram(scene)) return true;
            if (!Installed(scene)) return false;
            if (_shared == null) _shared = AssetBundle.LoadFromFile(Path.Combine(Folder, Shared));
            AssetBundle pack = _shared != null ? AssetBundle.LoadFromFile(FileOf(scene)) : null;
            if (pack == null)
            {
                Debug.LogWarning($"[Ushqyr] The pack of '{scene}' is damaged or was made for another version");
                return false;
            }
            if (Places.Count == 0) SceneManager.sceneLoaded += CloseTheOthers;
            Places[scene] = pack;
            return true;
        }

        /// <summary>Once another scene is there, the packs of the places left behind give their memory back.</summary>
        private static void CloseTheOthers(Scene now, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            foreach (string scene in new List<string>(Places.Keys))
            {
                if (scene == now.name) continue;
                if (Places[scene] != null) Places[scene].Unload(true);
                Places.Remove(scene);
            }
            if (Places.Count == 0) SceneManager.sceneLoaded -= CloseTheOthers;
        }

        /// <summary>Takes the real places that are not installed, and their tracks, out of the lists of a catalogue.</summary>
        public static void LeaveOutMissing(List<TrackCatalog.Entry> tracks, List<TrackCatalog.EnvironmentScene> places, System.Func<string, bool> installed)
        {
            var missing = new HashSet<string>();
            foreach (TrackCatalog.EnvironmentScene place in places)
                if (place.Card != null && place.Card.Has && !installed(place.SceneName)) missing.Add(place.Environment);
            if (missing.Count == 0) return;
            places.RemoveAll(p => missing.Contains(p.Environment));
            tracks.RemoveAll(t => missing.Contains(t.Environment));
        }
    }
}
