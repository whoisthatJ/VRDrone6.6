using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Ushqyr.AI;
using Ushqyr.Edu;
using Ushqyr.Game;

namespace Ushqyr.EditorTools
{
    /// <summary>
    /// Writes the racing course's list (<c>StreamingAssets/Edu/Racing/tracks.json</c>) from the tracks themselves: the
    /// laps of each track and the lap time and length of its baked racing line give the medal times. Run it again
    /// after a track or its racing line changes: Ushqyr > Edu > Write Racing Course.
    /// </summary>
    public static class RacingCourseBuilder
    {
        public const string Path = "Assets/StreamingAssets/Edu/Racing/tracks.json";

        /// <summary>The ten tracks in the order of the course, with their levels. All are flown with the 5-inch racer.</summary>
        public static readonly string[][] Course =
        {
            new[] { "stadium-oval", "beginner" }, new[] { "field", "beginner" }, new[] { "spline-test", "beginner" },
            new[] { "hangar", "intermediate" }, new[] { "industrial", "intermediate" }, new[] { "serpent-arena", "intermediate" }, new[] { "expo-astana", "intermediate" },
            new[] { "expo-v2-sprint", "advanced" }, new[] { "expo-pro", "advanced" }, new[] { "expo-v2-pro", "advanced" },
        };

        [MenuItem("Ushqyr/Edu/Write Racing Course")]
        public static string Write()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TrackCatalog>("Assets/_Project/Data/TrackCatalog.asset");
            CultureInfo inv = CultureInfo.InvariantCulture;
            var b = new StringBuilder("{\n  \"format\": 1,\n  \"tracks\": [\n");
            for (int i = 0; i < Course.Length; i++)
            {
                string id = Course[i][0];
                TrackCatalog.Entry entry = catalog.Find(id);
                var line = Resources.Load<RacingLineAsset>(RacingLineAsset.Folder + "/" + RacingLineAsset.NameFor(id, 3));
                if (entry == null || line == null || !line.Line.IsValid) throw new System.InvalidOperationException("no track or no baked racing line for " + id);
                int laps = catalog.Load(entry).Laps;
                double lap = System.Math.Round(line.Line.LapTime, 2);
                b.Append("    { \"number\": ").Append(i + 1).Append(", \"id\": \"").Append(id).Append("\", \"level\": \"").Append(Course[i][1])
                    .Append("\", \"class\": \"race5\", \"laps\": ").Append(laps).Append(", \"lap_ideal\": ").Append(lap.ToString(inv))
                    .Append(", \"length\": ").Append(System.Math.Round(line.Line.Length).ToString(inv))
                    .Append(", \"bronze\": ").Append(RacingCourse.MedalTime(lap, laps, RacingCourse.MedalPace[0]).ToString(inv))
                    .Append(", \"silver\": ").Append(RacingCourse.MedalTime(lap, laps, RacingCourse.MedalPace[1]).ToString(inv))
                    .Append(", \"gold\": ").Append(RacingCourse.MedalTime(lap, laps, RacingCourse.MedalPace[2]).ToString(inv))
                    .Append(i + 1 < Course.Length ? " },\n" : " }\n");
            }
            b.Append("  ]\n}\n");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            File.WriteAllText(Path, b.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            return Path + ": " + RacingCourse.Parse(b.ToString()).Count + " tracks";
        }
    }
}
