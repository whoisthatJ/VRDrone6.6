using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The racing course inside the program: reads the list of tracks with their medal times, and stores a finished
    /// race for whoever is flying (the seat, when nobody is named).
    /// </summary>
    public static class EduRacing
    {
        private static List<RaceTrackInfo> _tracks;

        /// <summary>The ten tracks in the order of the course; empty when the list cannot be read.</summary>
        public static IReadOnlyList<RaceTrackInfo> Tracks
        {
            get
            {
                if (_tracks != null) return _tracks;
                _tracks = new List<RaceTrackInfo>();
                try { _tracks = RacingCourse.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Edu/Racing/tracks.json"))); }
                catch (Exception e) { Debug.LogWarning("[Edu] the racing course could not be read: " + e.Message); }
                return _tracks;
            }
        }

        public static void Reload() => _tracks = null;

        public static RaceTrackInfo Find(string trackId)
        {
            foreach (RaceTrackInfo t in Tracks)
                if (t.Id == trackId) return t;
            return null;
        }

        /// <summary>
        /// Stores a finished race on a track of the course and returns the medal (0 to 3); -1 when the track is not
        /// in the course or the race could not be stored.
        /// </summary>
        public static int Record(string trackId, double raceSeconds, double bestLap)
        {
            RaceTrackInfo track = Find(trackId);
            if (track == null || raceSeconds <= 0) return -1;
            try
            {
                EduStore store = EduSession.Store;
                if (EduSession.CurrentUser == null) EduSession.UseSeat();
                store.SaveAttempt(RacingCourse.Attempt(track, EduSession.CurrentUserId, raceSeconds, bestLap, Application.version));
                return track.Medal(raceSeconds);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Edu] the race was not stored: " + e.Message);
                return -1;
            }
        }
    }
}
