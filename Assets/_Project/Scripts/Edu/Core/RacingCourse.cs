using System;
using System.Collections.Generic;

namespace Ushqyr.Edu
{
    /// <summary>One track of the racing course, with the times that earn its medals.</summary>
    public sealed class RaceTrackInfo
    {
        public string Id = "", Level = "", Class = "";
        public int Number, Laps;
        /// <summary>The lap time of the baked racing line (the best this class of quad can do), and the line's length in metres.</summary>
        public double LapIdeal, Length;
        /// <summary>Race times, in seconds from the start signal to the end of the last lap, that earn each medal.</summary>
        public double Bronze, Silver, Gold;

        /// <summary>3 for gold, 2 for silver, 1 for bronze, 0 for a finished race slower than bronze.</summary>
        public int Medal(double raceSeconds)
        {
            if (raceSeconds <= 0 || double.IsNaN(raceSeconds)) return 0;
            return raceSeconds <= Gold ? 3 : raceSeconds <= Silver ? 2 : raceSeconds <= Bronze ? 1 : 0;
        }
    }

    /// <summary>
    /// The racing course (EDU_PLAN §5): ten tracks from beginner to advanced, each with bronze, silver and gold
    /// times. The list is a data file (<c>StreamingAssets/Edu/Racing/tracks.json</c>) written from the tracks and
    /// their baked racing lines, so the medal times follow the tracks. A finished race is stored like any other
    /// attempt, under the activity "race-" + the track's id, with a medal as its stars.
    /// </summary>
    public static class RacingCourse
    {
        public static readonly string[] Levels = { "beginner", "intermediate", "advanced" };
        /// <summary>The share of the racing line's pace a medal asks for: bronze, silver, gold (the Rookie, Amateur and Pilot bots).</summary>
        public static readonly double[] MedalPace = { 0.50, 0.64, 0.76 };
        /// <summary>Seconds allowed from the start signal to the first pass of the start gate.</summary>
        public const double StartAllowance = 3.0;
        /// <summary>The grade a race earns by its medal: none, bronze, silver, gold (the pass mark and the star marks of training).</summary>
        public static readonly double[] MedalScore = { 30, 60, 80, 95 };

        public static string ActivityId(string trackId) => "race-" + trackId;

        /// <summary>The race time that earns a medal on a track of this many laps with this ideal lap.</summary>
        public static double MedalTime(double lapIdeal, int laps, double pace) => Math.Round(StartAllowance + laps * lapIdeal / pace, 1);

        public static List<RaceTrackInfo> Parse(string json)
        {
            Dictionary<string, object> o = Json.ParseObject(json);
            List<object> list = Json.Arr(o, "tracks") ?? throw new FormatException("the racing course has no \"tracks\"");
            var tracks = new List<RaceTrackInfo>();
            var seen = new HashSet<string>();
            foreach (object x in list)
            {
                var m = x as Dictionary<string, object> ?? throw new FormatException("a track of the racing course is not an object");
                var t = new RaceTrackInfo
                {
                    Id = Json.Str(m, "id", ""), Level = Json.Str(m, "level", ""), Class = Json.Str(m, "class", ""), Number = (int)Json.Num(m, "number", 0),
                    Laps = (int)Json.Num(m, "laps", 0), LapIdeal = Json.Num(m, "lap_ideal", 0), Length = Json.Num(m, "length", 0),
                    Bronze = Json.Num(m, "bronze", 0), Silver = Json.Num(m, "silver", 0), Gold = Json.Num(m, "gold", 0),
                };
                string where = "racing course, track \"" + t.Id + "\"";
                if (t.Id.Length == 0 || !seen.Add(t.Id)) throw new FormatException(where + ": every track needs an id of its own");
                if (Array.IndexOf(Levels, t.Level) < 0) throw new FormatException(where + ": the level is one of " + string.Join(", ", Levels));
                if (t.Laps < 1) throw new FormatException(where + ": at least one lap");
                if (!(t.Gold > 0 && t.Gold < t.Silver && t.Silver < t.Bronze)) throw new FormatException(where + ": gold must be faster than silver, and silver than bronze");
                tracks.Add(t);
            }
            tracks.Sort((a, b) => a.Number.CompareTo(b.Number));
            return tracks;
        }

        /// <summary>The attempt a finished race is stored as: the medal is its stars, and bronze or better passes.</summary>
        public static AttemptRecord Attempt(RaceTrackInfo track, long userId, double raceSeconds, double bestLap, string build)
        {
            int medal = track.Medal(raceSeconds);
            return new AttemptRecord
            {
                UserId = userId, ActivityId = ActivityId(track.Id), ActivityHash = "race:" + track.Laps + ":" + track.Gold + ":" + track.Silver + ":" + track.Bronze,
                Duration = raceSeconds, Score = MedalScore[medal], Passed = medal >= 1, Stars = medal, Build = build,
                Metrics = Json.Write(new Dictionary<string, object> { ["race_time"] = Math.Round(raceSeconds, 3), ["best_lap"] = Math.Round(bestLap, 3), ["medal"] = (double)medal }),
            };
        }

        /// <summary>The student's fastest finished race on the track; NaN when there is none.</summary>
        public static double Best(EduStore store, long userId, string trackId)
        {
            double best = double.NaN;
            foreach (AttemptRecord a in store.Attempts(userId, ActivityId(trackId)))
                if (a.Duration > 0 && (double.IsNaN(best) || a.Duration < best)) best = a.Duration;
            return best;
        }
    }
}
