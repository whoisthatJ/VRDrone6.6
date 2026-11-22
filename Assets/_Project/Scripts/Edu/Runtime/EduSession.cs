using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The Education Suite's local data on this PC (EDU_PLAN F5): the class database, the folder of recordings, the
    /// shipped activities and the student who is flying. Everything lives under the user's data folder; nothing here
    /// opens a network connection.
    /// </summary>
    public static class EduSession
    {
        private static EduDatabase _db;
        private static EduStore _store;
        private static Dictionary<string, ActivityDefinition> _activities;

        private static string _folder;

        public static string Folder => _folder ?? Path.Combine(Application.persistentDataPath, "edu");

        /// <summary>
        /// Keeps the data somewhere else from now on (a check that must not touch the real class data; later, a
        /// folder the school chose). Null goes back to the user's data folder. Nobody is chosen afterwards.
        /// </summary>
        public static void UseFolder(string folder)
        {
            Close();
            _folder = string.IsNullOrEmpty(folder) ? null : folder;
            CurrentUserId = 0;
        }
        public static string DatabaseFile => Path.Combine(Folder, "class.db");
        public static string ReplayFolder => Path.Combine(Folder, "replays");

        /// <summary>The student at this seat; 0 until someone is chosen.</summary>
        public static long CurrentUserId { get; set; }

        /// <summary>The profile that is flying, or null when nobody was chosen (or the chosen one was deleted).</summary>
        public static EduUser CurrentUser
        {
            get
            {
                if (CurrentUserId == 0) return null;
                EduUser user = Store.User(CurrentUserId);
                if (user == null) CurrentUserId = 0;
                return user;
            }
        }

        /// <summary>
        /// The teacher opened every block of the course (EDU_PLAN §4). Kept in the class data, so it holds for the
        /// lesson and after a restart.
        /// </summary>
        public static bool EverythingUnlocked
        {
            get => Store != null && _db.Setting("unlock_all") == "1";
            set { if (Store != null) _db.SetSetting("unlock_all", value ? "1" : "0"); }
        }

        /// <summary>The name of this place when nobody is named: the computer's own name.</summary>
        public static string SeatName => string.IsNullOrEmpty(SeatNameOverride) ? SystemInfo.deviceName : SeatNameOverride;

        /// <summary>Another name for this seat than the computer's (several copies of the program on one PC, each a seat).</summary>
        public static string SeatNameOverride { get; set; }

        /// <summary>Flies as the seat, with no person named.</summary>
        public static void UseSeat() => CurrentUserId = Store.SeatUser(SeatName);

        public static EduStore Store
        {
            get
            {
                if (_store != null) return _store;
                Directory.CreateDirectory(Folder);
                _db = new EduDatabase(DatabaseFile);
                _store = new EduStore(_db, ReplayFolder);
                Application.quitting += Close;
                return _store;
            }
        }

        /// <summary>Closes the database file (before a backup is restored, and when the program ends).</summary>
        public static void Close()
        {
            _db?.Dispose();
            _db = null;
            _store = null;
        }

        /// <summary>Reads the shipped activities again the next time they are asked for (their files were changed).</summary>
        public static void ReloadActivities()
        {
            _activities = null;
            _scenarios = null;
            Places.Clear();
            Built.Clear();
        }

        private static List<ScenarioTemplate> _scenarios;
        private static readonly Dictionary<string, LocationProfile> Places = new Dictionary<string, LocationProfile>();

        /// <summary>The ready scenarios (EDU_PLAN §7), in the order of their numbers. A file that does not pass its checks is reported and left out.</summary>
        public static IReadOnlyList<ScenarioTemplate> Scenarios
        {
            get
            {
                if (_scenarios != null) return _scenarios;
                _scenarios = new List<ScenarioTemplate>();
                string folder = Path.Combine(Application.streamingAssetsPath, "Edu/Scenarios");
                if (!Directory.Exists(folder)) return _scenarios;
                foreach (string file in Directory.GetFiles(folder, "*.json"))
                {
                    try { _scenarios.Add(ScenarioTemplate.Parse(File.ReadAllText(file))); }
                    catch (FormatException e) { Debug.LogError("[Edu] " + Path.GetFileName(file) + " was left out: " + e.Message); }
                }
                _scenarios.Sort((a, b) => a.Number != b.Number ? a.Number.CompareTo(b.Number) : string.CompareOrdinal(a.Id, b.Id));
                return _scenarios;
            }
        }

        /// <summary>
        /// The activity with this id: one shipped with the program, or a scenario, whose id says which template it is,
        /// on which place and with which seed ("s01-missing-hikers.field.3"), so it can be laid out again exactly.
        /// </summary>
        public static bool Find(string id, out ActivityDefinition activity)
        {
            activity = null;
            if (string.IsNullOrEmpty(id)) return false;
            if (Activities.TryGetValue(id, out activity)) return true;
            if (OwnScenarios.TryGetValue(id, out activity)) return true;
            if (Built.TryGetValue(id, out activity)) return activity != null;
            if (ProgramTasks.TryParseId(id, out int taskNumber, out int taskSeed))
            {
                activity = ActivityDefinition.Parse(Json.Write(ProgramTasks.Build(taskNumber, taskSeed)));
                Built[id] = activity;
                return true;
            }
            if (SoccerActivities.TryParseId(id, out string soccerClass, out int perTeam))
            {
                activity = ActivityDefinition.Parse(Json.Write(SoccerActivities.Build(soccerClass, perTeam)));
                Built[id] = activity;
                return true;
            }
            string[] parts = id.Split('.');
            if (parts.Length == 3 && int.TryParse(parts[2], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int seed))
                foreach (ScenarioTemplate t in Scenarios)
                {
                    if (t.Id != parts[0]) continue;
                    foreach (string place in new[] { parts[1], parts[1].Replace('-', '_') })
                        if (activity == null && Place(place) != null) activity = Scenario(t, place, seed, out _);
                }
            if (activity != null && activity.Id != id) activity = null;
            Built[id] = activity;
            return activity != null;
        }

        private static readonly Dictionary<string, ActivityDefinition> Built = new Dictionary<string, ActivityDefinition>();

        private static Dictionary<string, ActivityDefinition> _own;
        private static string _ownFolder;

        /// <summary>Where the teacher's own scenarios are kept: beside the class data, one `.grscenario` file each.</summary>
        public static string ScenarioFolder => Path.Combine(Folder, "scenarios");

        /// <summary>The scenarios made in the editor on this PC or brought in from a file, by id.</summary>
        public static IReadOnlyDictionary<string, ActivityDefinition> OwnScenarios
        {
            get
            {
                string folder = ScenarioFolder;
                if (_own != null && _ownFolder == folder) return _own;
                _own = new Dictionary<string, ActivityDefinition>();
                _ownFolder = folder;
                if (!Directory.Exists(folder)) return _own;
                foreach (string file in Directory.GetFiles(folder, "*" + ScenarioDraft.Extension))
                {
                    try
                    {
                        ActivityDefinition a = ActivityDefinition.Parse(File.ReadAllText(file));
                        _own[a.Id] = a;
                    }
                    catch (FormatException e) { Debug.LogWarning("[Edu] " + Path.GetFileName(file) + " was left out: " + e.Message); }
                }
                return _own;
            }
        }

        /// <summary>Keeps a scenario made in the editor; returns it as the activity it now is. A fault is reported as a <see cref="FormatException"/> or <see cref="InvalidOperationException"/>.</summary>
        public static ActivityDefinition SaveScenario(ScenarioDraft draft)
        {
            if (draft.Id.Length == 0) draft.Id = ScenarioDraft.MakeId(draft.Title);
            string json = Json.Write(draft.ToActivity(Place(draft.Place)));
            ActivityDefinition a = ActivityDefinition.Parse(json);
            Directory.CreateDirectory(ScenarioFolder);
            File.WriteAllText(Path.Combine(ScenarioFolder, a.Id + ScenarioDraft.Extension), json);
            _own = null;
            Built.Remove(a.Id);
            return a;
        }

        public static void DeleteScenario(string id)
        {
            string file = Path.Combine(ScenarioFolder, id + ScenarioDraft.Extension);
            if (File.Exists(file)) File.Delete(file);
            _own = null;
        }

        /// <summary>Takes a `.grscenario` file from somewhere else into this PC's own scenarios; returns the scenario.</summary>
        public static ActivityDefinition ImportScenario(string file)
        {
            string json = File.ReadAllText(file);
            ActivityDefinition a = ActivityDefinition.Parse(json);
            if (a.Type != "scenario") throw new FormatException("the file is not a scenario");
            Directory.CreateDirectory(ScenarioFolder);
            File.WriteAllText(Path.Combine(ScenarioFolder, a.Id + ScenarioDraft.Extension), json);
            _own = null;
            return a;
        }

        /// <summary>What is known of a place for laying a scenario out there; null for a place that was never scanned.</summary>
        public static LocationProfile Place(string place)
        {
            if (string.IsNullOrEmpty(place)) return null;
            if (Places.TryGetValue(place, out LocationProfile known)) return known;
            string file = Path.Combine(Application.streamingAssetsPath, "Edu/Locations", place + ".json");
            LocationProfile profile = null;
            if (File.Exists(file))
            {
                try { profile = LocationProfile.Parse(File.ReadAllText(file)); }
                catch (FormatException e) { Debug.LogError("[Edu] the profile of " + place + ": " + e.Message); }
            }
            Places[place] = profile;
            return profile;
        }

        /// <summary>
        /// One concrete scenario: the template laid out on the place for the seed. Null, with the reason, when it does
        /// not fit there.
        /// </summary>
        public static ActivityDefinition Scenario(ScenarioTemplate template, string place, int seed, out string problem)
        {
            problem = "";
            LocationProfile profile = Place(place);
            if (profile == null)
            {
                problem = "the place \"" + place + "\" has not been scanned";
                return null;
            }
            try
            {
                Dictionary<string, object> built = ScenarioBuilder.Build(template, profile, seed);
                problem = ScenarioBuilder.Validate(built, profile);
                return problem.Length == 0 ? ActivityDefinition.Parse(Json.Write(built)) : null;
            }
            catch (InvalidOperationException e)
            {
                problem = e.Message;
                return null;
            }
        }

        /// <summary>Every activity shipped with the program, by id. A file that does not pass its checks is reported and left out.</summary>
        public static IReadOnlyDictionary<string, ActivityDefinition> Activities
        {
            get
            {
                if (_activities != null) return _activities;
                _activities = new Dictionary<string, ActivityDefinition>();
                string folder = Path.Combine(Application.streamingAssetsPath, "Edu/Activities");
                if (!Directory.Exists(folder)) return _activities;
                foreach (string file in Directory.GetFiles(folder, "*.json"))
                {
                    try
                    {
                        ActivityDefinition a = ActivityDefinition.Parse(File.ReadAllText(file));
                        _activities[a.Id] = a;
                    }
                    catch (FormatException e)
                    {
                        Debug.LogError("[Edu] " + Path.GetFileName(file) + " was left out: " + e.Message);
                    }
                }
                return _activities;
            }
        }

        /// <summary>
        /// The reference flight shipped with an activity (the demo before it, the flight to compare with after it):
        /// the file with the activity's id beside its definition. Null when the activity has none or it cannot be read.
        /// </summary>
        public static FlightRecording Reference(ActivityDefinition activity)
        {
            if (activity == null) return null;
            string file = Path.Combine(Application.streamingAssetsPath, "Edu/Activities", activity.Id + ".grreplay");
            if (!File.Exists(file)) return null;
            try { return FlightRecording.Load(file); }
            catch (InvalidDataException e)
            {
                Debug.LogError("[Edu] reference flight of " + activity.Id + ": " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Ends an attempt: grades the recorder's flight against the activity and stores it for the current student.
        /// With nobody chosen yet, the seat's own profile is used, so a first flight is never lost.
        /// </summary>
        public static AttemptRecord Finish(EduRecorder recorder, ActivityDefinition activity, IDictionary<string, object> flags = null, string program = null)
        {
            if (recorder == null || recorder.Recording == null) throw new ArgumentException("nothing was recorded");
            EduStore store = Store;
            // Nobody chosen: the flight is kept under the seat's name, never under some student's.
            if (CurrentUser == null) UseSeat();
            return ActivityAttempt.Finish(store, ReplayFolder, activity, recorder.Recording, CurrentUserId, Application.version, flags, program);
        }
    }
}
