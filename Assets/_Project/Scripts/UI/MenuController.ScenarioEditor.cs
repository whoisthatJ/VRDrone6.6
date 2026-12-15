using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Ushqyr.Core;
using Ushqyr.Edu;
using Ushqyr.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ushqyr.UI
{
    /// <summary>Tells where on a picture it was clicked: the point in the picture's own rectangle, from its top left corner.</summary>
    public sealed class MapClick : MonoBehaviour, IPointerClickHandler
    {
        public Action<Vector2> Clicked;

        public void OnPointerClick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out Vector2 local)) return;
            Rect r = ((RectTransform)transform).rect;
            Clicked?.Invoke(new Vector2(local.x - r.xMin, r.yMax - local.y));
        }
    }

    /// <summary>
    /// The teacher's scenario editor (EDU_PLAN §7), the "Scenarios" tab of the console: the teacher's own scenarios in
    /// a list, and for one of them a map of the place to put people, vehicles, fires, zones, pads and checkpoints on,
    /// with the drone, the night, the wind, the time allowed and the instructions. What the scenario is scored on
    /// follows from what is on the map. From here it is test-flown, saved, exported to a file, taken in from a
    /// file, and started on the seats.
    /// </summary>
    public sealed partial class MenuController
    {
        // The draft outlives the menu (a test flight loads another scene and comes back).
        private static ScenarioDraft _draft;
        private static int _draftSelected = -1;
        private static string _draftTool = "";
        private static bool _draftMoving, _draftDestination;
        private static double _mapX, _mapZ = 30, _mapSpan = 75;
        private static int _draftReady;
        private static Texture2D _mapDisc, _mapRing;
        private readonly Dictionary<string, Texture2D> _maps = new Dictionary<string, Texture2D>();

        private const float MapSize = 700f;
        private static readonly string[] Arrows = { "<", "^", "v", ">" };
        private static readonly double[] MapSpans = { 150, 75, 40, 20 };
        private static readonly int[] DraftWinds = { 0, 3, 6, 9 };
        private static readonly int[] DraftTimes = { 120, 180, 240, 300, 420, 600 };
        private static readonly string[] ToolNames =
        {
            "Person", "Vehicle", "Fire", "Defect", "Pole", "Pad", "Checkpoint", "Warm thing",
            "Search area", "Survey area", "Danger zone", "No-fly zone", "Water",
        };
        private static readonly Color[] ToolColors =
        {
            new Color(1f, 0.85f, 0.2f), new Color(0.85f, 0.85f, 0.9f), new Color(1f, 0.4f, 0.1f), new Color(0.95f, 0.2f, 0.2f), new Color(0.75f, 0.55f, 0.35f),
            new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.85f, 1f), new Color(1f, 0.5f, 0.6f),
            new Color(0.3f, 0.6f, 1f), new Color(0.3f, 1f, 0.45f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.15f, 0.1f), new Color(0.2f, 0.4f, 0.75f),
        };

        // ---------- the list ----------

        private void ShowTeacherScenarios()
        {
            RectTransform p = TeacherPage();
            var own = new List<ActivityDefinition>(EduSession.OwnScenarios.Values);
            own.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase));
            UiKit.Button(p, L.T("New scenario"), new Vector2(Margin, -125f), new Vector2(330f, 60f), () =>
            {
                _draft = new ScenarioDraft { Place = ScenarioPlaces().Count > 0 ? ScenarioPlaces()[0] : "field" };
                _draftSelected = -1;
                _draftTool = "";
                ShowScenarioEditor();
            }, 26f);
            if (_draft != null) UiKit.Button(p, L.T("Back to the one being made"), new Vector2(Margin + 345f, -125f), new Vector2(420f, 60f), ShowScenarioEditor, 24f);
            UiKit.Button(p, L.T("Take in files"), new Vector2(Width - Margin - 330f, -125f), new Vector2(330f, 60f), () =>
            {
                string folder = Path.Combine(EduSession.Folder, "import");
                Directory.CreateDirectory(folder);
                int taken = 0;
                string fault = "";
                foreach (string file in Directory.GetFiles(folder, "*" + ScenarioDraft.Extension))
                {
                    try
                    {
                        EduSession.ImportScenario(file);
                        taken++;
                    }
                    catch (Exception e) { fault = Path.GetFileName(file) + ": " + e.Message; }
                }
                _tMessage = fault.Length > 0 ? L.F("Not taken in: {0}", fault) : taken > 0 ? L.F("Scenarios taken in: {0}", taken) : L.F("Put .grscenario files into {0} and press again.", folder);
                ShowTeacherScenarios();
            }, 26f);
            if (own.Count == 0)
                UiKit.Label(p, L.T("No scenarios of your own yet. Make one, or start from a ready scenario and change it."), new Vector2(Margin, -210f), new Vector2(ContentWidth, 60f), 28f,
                    TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
            const int perPage = 9;
            int pages = Mathf.Max(1, (own.Count + perPage - 1) / perPage);
            _tPage = Mathf.Clamp(_tPage, 0, pages - 1);
            float y = -200f;
            for (int i = _tPage * perPage; i < own.Count && i < (_tPage + 1) * perPage; i++)
            {
                ActivityDefinition a = own[i];
                TrackCatalog.EnvironmentScene venue = tracks != null ? tracks.Venue(a.Setup.Place) : null;
                RectTransform row = UiKit.Rect(p, "Row", new Vector2(Margin, y), new Vector2(ContentWidth, 62f));
                UiKit.Image(row, new Color(1f, 1f, 1f, 0.04f));
                UiKit.Fit(UiKit.Label(row, a.Title, new Vector2(16f, 0f), new Vector2(520f, 62f), 27f, TextAlignmentOptions.MidlineLeft));
                UiKit.Label(row, venue != null && !string.IsNullOrEmpty(venue.DisplayName) ? L.T(venue.DisplayName) : a.Setup.Place, new Vector2(550f, 0f), new Vector2(250f, 62f), 21f,
                    TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                UiKit.Button(row, L.T("Change"), new Vector2(810f, -6f), new Vector2(150f, 50f), () =>
                {
                    _draft = ScenarioDraft.FromActivity(a);
                    _draftSelected = -1;
                    _draftTool = "";
                    MapOnto(_draft);
                    ShowScenarioEditor();
                }, 22f);
                UiKit.Button(row, L.T("On the seats"), new Vector2(970f, -6f), new Vector2(180f, 50f), () =>
                {
                    StartScenarioOnSeats(a);
                    ShowTeacherScenarios();
                }, 22f);
                UiKit.Button(row, L.T("To a file"), new Vector2(1160f, -6f), new Vector2(150f, 50f), () =>
                {
                    try
                    {
                        Directory.CreateDirectory(EduTeacher.ReportsFolder);
                        string file = Path.Combine(EduTeacher.ReportsFolder, a.Id + ScenarioDraft.Extension);
                        File.Copy(Path.Combine(EduSession.ScenarioFolder, a.Id + ScenarioDraft.Extension), file, true);
                        _tMessage = L.F("Saved: {0}", file);
                    }
                    catch (Exception e) { _tMessage = L.F("Not saved: {0}", e.Message); }
                    ShowTeacherScenarios();
                }, 22f);
                long arm = a.Id.GetHashCode();
                Button delete = UiKit.Button(row, _tArmed == arm ? L.T("Sure?") : L.T("Delete"), new Vector2(1320f, -6f), new Vector2(150f, 50f), () =>
                {
                    if (_tArmed == arm)
                    {
                        EduSession.DeleteScenario(a.Id);
                        _tArmed = 0;
                    }
                    else _tArmed = arm;
                    ShowTeacherScenarios();
                }, 22f);
                if (_tArmed == arm) UiKit.SetButtonColor(delete, new Color(0.6f, 0.2f, 0.15f, 1f));
                y -= 68f;
            }
            TeacherNote(p);
            TeacherPager(p, pages, ShowTeacherScenarios);
        }

        private void StartScenarioOnSeats(ActivityDefinition a)
        {
            EduClassroom room = EduClassroom.Instance;
            if (room.Host == null)
            {
                _tMessage = L.T("Open the class first (the Class tab).");
                return;
            }
            GameFlow.Catalog = tracks;
            _tMessage = L.F("Started on {0} seats.", room.StartOn(null, a));
        }

        // ---------- the editor ----------

        private Texture2D PlaceMap(string place)
        {
            if (_maps.TryGetValue(place, out Texture2D known)) return known;
            Texture2D map = null;
            string file = Path.Combine(Application.streamingAssetsPath, "Edu/Locations", place + ".png");
            if (File.Exists(file))
            {
                map = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
                if (!map.LoadImage(File.ReadAllBytes(file))) map = null;
            }
            _maps[place] = map;
            return map;
        }

        private static void MakeMapMarks()
        {
            if (_mapDisc != null) return;
            const int n = 64;
            _mapDisc = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            _mapRing = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var disc = new Color32[n * n];
            var ring = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f;
                    disc[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 16f));
                    ring[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 16f) * Mathf.Clamp01((d - 0.88f) * 16f) + (d < 0.9f ? 0.07f : 0f));
                }
            _mapDisc.SetPixels32(disc);
            _mapDisc.Apply();
            _mapRing.SetPixels32(ring);
            _mapRing.Apply();
        }

        /// <summary>Puts the middle of the map on the things of the scenario, and shows as much of the place as holds them all.</summary>
        private static void MapOnto(ScenarioDraft d)
        {
            if (d.Objects.Count == 0) return;
            double minX = double.MaxValue, maxX = double.MinValue, minZ = double.MaxValue, maxZ = double.MinValue;
            foreach (DraftObject o in d.Objects)
            {
                double r = o.Tool.StartsWith("zone") || o.Tool == "water" ? o.Size / 2 : 3;
                minX = Math.Min(minX, o.X - r); maxX = Math.Max(maxX, o.X + r);
                minZ = Math.Min(minZ, o.Z - r); maxZ = Math.Max(maxZ, o.Z + r);
            }
            // The start is part of the picture.
            minX = Math.Min(minX, -3); maxX = Math.Max(maxX, 3); minZ = Math.Min(minZ, -3); maxZ = Math.Max(maxZ, 3);
            _mapX = Math.Round((minX + maxX) / 2);
            _mapZ = Math.Round((minZ + maxZ) / 2);
            double need = Math.Max(maxX - minX, maxZ - minZ) / 2 + 4;
            _mapSpan = MapSpans[0];
            foreach (double span in MapSpans)
                if (span >= need) _mapSpan = span;
        }

        private static string DraftProblem(Exception e) => e is InvalidOperationException || e is FormatException ? e.Message : e.GetType().Name + ": " + e.Message;

        private void ShowScenarioEditor()
        {
            if (_draft == null)
            {
                ShowTeacherScenarios();
                return;
            }
            RectTransform p = TeacherPage(ShowTeacherScenarios);
            ScenarioDraft d = _draft;
            List<string> places = ScenarioPlaces();
            if (places.Count == 0)
            {
                UiKit.Label(p, L.T("No place has been prepared for scenarios."), new Vector2(Margin, -140f), new Vector2(ContentWidth, 60f), 30f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                return;
            }
            if (!places.Contains(d.Place)) d.Place = places[0];
            LocationProfile profile = EduSession.Place(d.Place);
            MakeMapMarks();

            // ----- the map, with what stands on it
            double half = profile.Half * profile.Step + profile.Step * 0.5, span = _mapSpan;
            _mapX = Math.Max(-half + span, Math.Min(half - span, _mapX));
            _mapZ = Math.Max(-half + span, Math.Min(half - span, _mapZ));
            RectTransform box = UiKit.Rect(p, "Map", new Vector2(Margin, -118f), new Vector2(MapSize, MapSize));
            UiKit.Image(box, new Color(0.05f, 0.06f, 0.08f, 1f), true);
            var picture = UiKit.Rect(box, "Picture", Vector2.zero, new Vector2(MapSize, MapSize)).gameObject.AddComponent<RawImage>();
            picture.texture = PlaceMap(d.Place);
            picture.color = picture.texture != null ? new Color(0.85f, 0.85f, 0.85f, 1f) : new Color(0.15f, 0.17f, 0.2f, 1f);
            picture.uvRect = new Rect((float)((_mapX - span + half) / (2 * half)), (float)((_mapZ - span + half) / (2 * half)), (float)(span / half), (float)(span / half));
            picture.raycastTarget = false;
            float scale = MapSize / (float)(2 * span); // pixels a metre
            Vector2 OnMap(double x, double z) => new Vector2((float)(x - _mapX + span) * scale, -(float)(_mapZ + span - z) * scale);
            RectTransform marks = UiKit.Rect(box, "Marks", Vector2.zero, new Vector2(MapSize, MapSize));
            marks.gameObject.AddComponent<RectMask2D>();
            EduPilotMap.WriteStreets(marks, profile, _mapX, _mapZ, span, scale, OnMap, new Vector2(0f, 1f), 15f);
            void Mark(double x, double z, float size, Texture2D shape, Color colour, string text)
            {
                Vector2 at = OnMap(x, z);
                if (at.x < -size || at.x > MapSize + size || at.y > size || at.y < -MapSize - size) return;
                var image = UiKit.Rect(marks, "Mark", at + new Vector2(-size / 2f, size / 2f), new Vector2(size, size)).gameObject.AddComponent<RawImage>();
                image.texture = shape;
                image.color = colour;
                image.raycastTarget = false;
                if (text.Length > 0) UiKit.Label(image.transform, text, Vector2.zero, new Vector2(size, size), Mathf.Min(18f, size * 0.7f), TextAlignmentOptions.Center, Color.black);
            }
            // The start, and a ring where the scale is easy to read (every 25 m).
            Mark(0, 0, 18f, _mapDisc, Color.white, "S");
            Mark(0, 0, 50f * scale, _mapRing, new Color(1f, 1f, 1f, 0.25f), "");
            List<string> problems = d.Problems(profile);
            for (int i = 0; i < d.Objects.Count; i++)
            {
                DraftObject o = d.Objects[i];
                int tool = Mathf.Max(0, Array.IndexOf(ScenarioDraft.Tools, o.Tool));
                Color colour = ToolColors[tool];
                bool selected = i == _draftSelected, area = o.Tool.StartsWith("zone") || o.Tool == "water";
                if (area) Mark(o.X, o.Z, Mathf.Max(14f, (float)o.Size * scale), _mapRing, selected ? Color.white : colour, "");
                if (o.Moves)
                {
                    Mark(o.ToX, o.ToZ, 12f, _mapDisc, new Color(colour.r, colour.g, colour.b, 0.6f), "");
                    for (int k = 1; k < 8; k++) Mark(o.X + (o.ToX - o.X) * k / 8.0, o.Z + (o.ToZ - o.Z) * k / 8.0, 5f, _mapDisc, new Color(colour.r, colour.g, colour.b, 0.7f), "");
                }
                if (selected) Mark(o.X, o.Z, 34f, _mapRing, Color.white, "");
                if (problems.Contains((i + 1).ToString(CultureInfo.InvariantCulture))) Mark(o.X, o.Z, 30f, _mapRing, new Color(1f, 0.1f, 0.1f), "");
                Mark(o.X, o.Z, area ? 16f : 22f, _mapDisc, colour, (i + 1).ToString(CultureInfo.InvariantCulture));
            }
            box.gameObject.AddComponent<MapClick>().Clicked = at =>
            {
                double x = Math.Round(_mapX - span + at.x / scale, 1), z = Math.Round(_mapZ + span - at.y / scale, 1);
                if (_draftDestination && _draftSelected >= 0 && _draftSelected < d.Objects.Count)
                {
                    DraftObject o = d.Objects[_draftSelected];
                    o.Moves = true;
                    o.ToX = x;
                    o.ToZ = z;
                    _draftDestination = false;
                }
                else if (_draftMoving && _draftSelected >= 0 && _draftSelected < d.Objects.Count)
                {
                    d.Objects[_draftSelected].X = x;
                    d.Objects[_draftSelected].Z = z;
                    _draftMoving = false;
                }
                else if (_draftTool.Length > 0)
                {
                    d.Objects.Add(ScenarioDraft.New(_draftTool, x, z));
                    _draftSelected = d.Objects.Count - 1;
                    _draftTool = "";
                }
                else
                {
                    // The nearest thing within a finger's width, or nothing.
                    int best = -1;
                    double bestD = 16.0 / scale;
                    for (int i = 0; i < d.Objects.Count; i++)
                    {
                        double dist = Math.Sqrt((d.Objects[i].X - x) * (d.Objects[i].X - x) + (d.Objects[i].Z - z) * (d.Objects[i].Z - z));
                        if (dist < bestD) { bestD = dist; best = i; }
                    }
                    _draftSelected = best;
                }
                ShowScenarioEditor();
            };

            // Under the map: how much of the place is shown, and where.
            float my = -118f - MapSize - 10f;
            var spans = new string[MapSpans.Length];
            for (int i = 0; i < spans.Length; i++) spans[i] = L.F("Map: {0} m across", (MapSpans[i] * 2).ToString("0", CultureInfo.InvariantCulture));
            Stepper(p, Margin, 380f, spans, Mathf.Max(0, Array.IndexOf(MapSpans, _mapSpan)), i => { _mapSpan = MapSpans[i]; ShowScenarioEditor(); }, my, 20f);
            float step = (float)span * 0.5f;
            UiKit.Button(p, Arrows[0], new Vector2(Margin + 400f, my), new Vector2(70f, 60f), () => { _mapX -= step; ShowScenarioEditor(); }, 30f);
            UiKit.Button(p, Arrows[1], new Vector2(Margin + 475f, my), new Vector2(70f, 60f), () => { _mapZ += step; ShowScenarioEditor(); }, 30f);
            UiKit.Button(p, Arrows[2], new Vector2(Margin + 550f, my), new Vector2(70f, 60f), () => { _mapZ -= step; ShowScenarioEditor(); }, 30f);
            UiKit.Button(p, Arrows[3], new Vector2(Margin + 625f, my), new Vector2(70f, 60f), () => { _mapX += step; ShowScenarioEditor(); }, 30f);

            // ----- the right side: the scenario itself
            float x0 = Margin + MapSize + 20f, w = Width - Margin - x0;
            InputBox(p, new Vector2(x0, -118f), new Vector2(w, 60f), d.Title, v => d.Title = v, false, false, 60).placeholder = null;
            if (string.IsNullOrEmpty(d.Title)) UiKit.Label(p, L.T("The scenario's name"), new Vector2(x0 + 16f, -118f), new Vector2(w - 32f, 60f), 26f, TextAlignmentOptions.MidlineLeft, new Color(1f, 1f, 1f, 0.3f));
            var placeNames = new string[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                TrackCatalog.EnvironmentScene venue = tracks.Venue(places[i]);
                placeNames[i] = venue != null && !string.IsNullOrEmpty(venue.DisplayName) ? L.T(venue.DisplayName) : places[i];
            }
            Stepper(p, x0, w * 0.5f - 5f, placeNames, places.IndexOf(d.Place), i => { d.Place = places[i]; ShowScenarioEditor(); }, -186f, 22f);
            Stepper(p, x0 + w * 0.5f + 5f, w * 0.5f - 5f, new[] { L.T("Camera drone"), L.T("Delivery drone") }, Mathf.Max(0, Array.IndexOf(ScenarioDraft.Drones, d.Drone)),
                i => { d.Drone = ScenarioDraft.Drones[i]; ShowScenarioEditor(); }, -186f, 22f);
            Button night = UiKit.Button(p, d.Night ? L.T("Night") : L.T("Day"), new Vector2(x0, -254f), new Vector2(150f, 60f), () => { d.Night = !d.Night; ShowScenarioEditor(); }, 24f);
            if (d.Night) UiKit.SetButtonColor(night, UiKit.SelectedColor);
            var winds = new string[DraftWinds.Length];
            for (int i = 0; i < winds.Length; i++) winds[i] = L.F("Wind: {0} m/s", DraftWinds[i]);
            int windNow = 0;
            for (int i = 0; i < DraftWinds.Length; i++) if (Math.Abs(DraftWinds[i] - d.Wind) < 0.5) windNow = i;
            Stepper(p, x0 + 160f, 290f, winds, windNow, i => { d.Wind = DraftWinds[i]; ShowScenarioEditor(); }, -254f, 20f);
            var times = new string[DraftTimes.Length];
            int timeNow = 3;
            for (int i = 0; i < times.Length; i++)
            {
                times[i] = L.F("Time: {0} min", (DraftTimes[i] / 60.0).ToString("0.#", CultureInfo.InvariantCulture));
                if (Math.Abs(DraftTimes[i] - d.TimeLimit) < 1) timeNow = i;
            }
            Stepper(p, x0 + 460f, w - 460f, times, timeNow, i => { d.TimeLimit = DraftTimes[i]; ShowScenarioEditor(); }, -254f, 20f);
            InputBox(p, new Vector2(x0, -322f), new Vector2(w, 100f), d.Briefing, v => d.Briefing = v, false, true, 400);
            if (string.IsNullOrEmpty(d.Briefing))
                UiKit.Label(p, L.T("What the pilot has to do (in your own words)"), new Vector2(x0 + 16f, -322f), new Vector2(w - 32f, 50f), 24f, TextAlignmentOptions.MidlineLeft, new Color(1f, 1f, 1f, 0.3f));

            // A ready scenario laid out here, to change.
            IReadOnlyList<ScenarioTemplate> ready = EduSession.Scenarios;
            if (ready.Count > 0)
            {
                _draftReady = Mathf.Clamp(_draftReady, 0, ready.Count - 1);
                var names = new string[ready.Count];
                for (int i = 0; i < names.Length; i++) names[i] = L.T(ready[i].Title);
                Stepper(p, x0, w - 260f, names, _draftReady, i => { _draftReady = i; ShowScenarioEditor(); }, -432f, 22f);
                UiKit.Button(p, L.T("Lay it out here"), new Vector2(x0 + w - 250f, -432f), new Vector2(250f, 60f), () =>
                {
                    ActivityDefinition laid = EduSession.Scenario(ready[_draftReady], d.Place, UnityEngine.Random.Range(1, 1000), out string why);
                    if (laid == null) _tMessage = why;
                    else
                    {
                        ScenarioDraft from = ScenarioDraft.FromActivity(laid);
                        d.Objects.Clear();
                        d.Objects.AddRange(from.Objects);
                        d.Drone = from.Drone;
                        d.Night = from.Night;
                        d.Height = from.Height;
                        if (string.IsNullOrWhiteSpace(d.Title)) d.Title = L.T(laid.Title);
                        if (string.IsNullOrWhiteSpace(d.Briefing)) d.Briefing = L.T(laid.Briefing);
                        _draftSelected = -1;
                        MapOnto(d);
                    }
                    ShowScenarioEditor();
                }, 22f);
            }

            // The things to put on the map.
            const int perRow = 5;
            float tw = (w - (perRow - 1) * 6f) / perRow;
            for (int i = 0; i < ScenarioDraft.Tools.Length; i++)
            {
                string tool = ScenarioDraft.Tools[i];
                Button b = UiKit.Button(p, L.T(ToolNames[i]), new Vector2(x0 + (i % perRow) * (tw + 6f), -500f - (i / perRow) * 52f), new Vector2(tw, 46f), () =>
                {
                    _draftTool = _draftTool == tool ? "" : tool;
                    _draftMoving = _draftDestination = false;
                    ShowScenarioEditor();
                }, 19f);
                UiKit.SetButtonColor(b, _draftTool == tool ? UiKit.SelectedColor : new Color(ToolColors[i].r * 0.3f, ToolColors[i].g * 0.3f, ToolColors[i].b * 0.3f, 1f));
            }

            // The thing chosen on the map.
            float sy = -664f;
            string hint = _draftTool.Length > 0 ? L.T("Click the map where it should stand.") : _draftMoving ? L.T("Click the map where it should go.")
                : _draftDestination ? L.T("Click the map where it walks to and back from.") : "";
            if (_draftSelected >= 0 && _draftSelected < d.Objects.Count && hint.Length == 0)
            {
                DraftObject o = d.Objects[_draftSelected];
                int tool = Mathf.Max(0, Array.IndexOf(ScenarioDraft.Tools, o.Tool));
                bool area = o.Tool.StartsWith("zone") || o.Tool == "water", tall = o.Tool == "pole" || o.Tool == "defect" || o.Tool == "checkpoint" || o.Tool == "zone:nofly" || o.Tool == "zone:survey";
                UiKit.Label(p, (_draftSelected + 1).ToString(CultureInfo.InvariantCulture) + ".  " + L.T(ToolNames[tool]) + "     " + L.F("size {0} m", o.Size.ToString("0.#", CultureInfo.InvariantCulture))
                    + (tall ? "     " + (o.Tool == "zone:survey" ? L.F("depth {0} m", o.Height.ToString("0.#", CultureInfo.InvariantCulture)) : L.F("height {0} m", o.Height.ToString("0.#", CultureInfo.InvariantCulture))) : ""),
                    new Vector2(x0, sy), new Vector2(w, 40f), 22f, TextAlignmentOptions.MidlineLeft, ToolColors[tool]);
                float bx = x0;
                void Act(string text, float width, Action act)
                {
                    UiKit.Button(p, text, new Vector2(bx, sy - 44f), new Vector2(width, 50f), () => { act(); ShowScenarioEditor(); }, 20f);
                    bx += width + 6f;
                }
                Act(L.T("Move"), 96f, () => _draftMoving = true);
                double grow = area ? 10 : o.Tool == "defect" ? 0.2 : 1;
                Act(L.T("Smaller"), 110f, () => o.Size = Math.Max(area ? 10 : 0.4, Math.Round(o.Size - grow, 1)));
                Act(L.T("Larger"), 100f, () => o.Size = Math.Min(area ? 300 : 20, Math.Round(o.Size + grow, 1)));
                if (tall)
                {
                    double up = o.Tool == "zone:survey" ? 10 : 1;
                    Act(L.T("Lower"), 90f, () => o.Height = Math.Max(1, o.Height - up));
                    Act(L.T("Higher"), 90f, () => o.Height = Math.Min(o.Tool == "zone:survey" ? 300 : 60, o.Height + up));
                }
                if (o.Tool == "person")
                    Act(o.Moves ? L.T("Walks") : o.Pose == "wave" ? L.T("Waves") : o.Pose == "lie" ? L.T("Lies") : L.T("Stands"), 110f, () =>
                    {
                        if (o.Moves) { o.Moves = false; o.Pose = ""; }
                        else if (o.Pose == "") o.Pose = "wave";
                        else if (o.Pose == "wave") o.Pose = "lie";
                        else _draftDestination = true;
                    });
                if (o.Tool == "vehicle") Act(o.Moves ? L.T("Drives") : L.T("Parked"), 110f, () => { if (o.Moves) o.Moves = false; else _draftDestination = true; });
                if (o.Tool == "defect" || o.Tool == "vehicle") Act(L.T("Turn"), 80f, () => o.HeadingDeg = (o.HeadingDeg + 45) % 360);
                Act(L.T("Delete"), 100f, () => { d.Objects.RemoveAt(_draftSelected); _draftSelected = -1; });
            }
            else
                UiKit.Label(p, hint.Length > 0 ? hint : L.T("Choose a thing above and click the map to put it there; click a thing on the map to change it."), new Vector2(x0, sy), new Vector2(w, 60f), 21f,
                    TextAlignmentOptions.MidlineLeft, hint.Length > 0 ? UiKit.AccentColor : UiKit.DimTextColor);

            // What it will be scored on, as it stands.
            string scored;
            try
            {
                ActivityDefinition a = ActivityDefinition.Parse(Json.Write(d.ToActivity(profile)));
                var lines = new List<string>();
                foreach (Criterion c in a.Criteria) lines.Add(L.T(c.Label));
                scored = L.T("Scored on") + ":  " + string.Join(",  ", lines);
            }
            catch (Exception e) { scored = DraftProblem(e); }
            if (problems.Count > 0) scored += "\n" + L.F("Not on open ground (red ring): {0}", string.Join(", ", problems));
            TextMeshProUGUI summary = UiKit.Label(p, scored, new Vector2(x0, -770f), new Vector2(w, 86f), 19f, TextAlignmentOptions.TopLeft, UiKit.DimTextColor);
            summary.textWrappingMode = TextWrappingModes.Normal;

            // ----- what to do with it
            float by = -(Height - 110f);
            UiKit.Button(p, L.T("Test flight"), new Vector2(Width - Margin - 250f, by), new Vector2(250f, 70f), () =>
            {
                try
                {
                    ActivityDefinition a = EduSession.SaveScenario(d);
                    StartExercise(a, true);
                }
                catch (Exception e)
                {
                    _tMessage = DraftProblem(e);
                    ShowScenarioEditor();
                }
            }, 26f);
            UiKit.Button(p, L.T("Save"), new Vector2(Width - Margin - 250f - 190f, by), new Vector2(180f, 70f), () =>
            {
                try
                {
                    EduSession.SaveScenario(d);
                    _tMessage = L.T("Saved.");
                }
                catch (Exception e) { _tMessage = DraftProblem(e); }
                ShowScenarioEditor();
            }, 26f);
            UiKit.Button(p, L.T("On the seats"), new Vector2(Width - Margin - 250f - 190f - 230f, by), new Vector2(220f, 70f), () =>
            {
                try { StartScenarioOnSeats(EduSession.SaveScenario(d)); }
                catch (Exception e) { _tMessage = DraftProblem(e); }
                ShowScenarioEditor();
            }, 24f);
            UiKit.Label(p, _tMessage, new Vector2(Margin + 270f, by), new Vector2(Width - 2f * Margin - 270f - 700f, 70f), 20f, TextAlignmentOptions.MidlineLeft, UiKit.AccentColor);
            _tMessage = "";
        }
    }
}
