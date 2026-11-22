using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Ushqyr.Edu;

namespace Ushqyr.Game
{
    /// <summary>
    /// The automated matrix of EDU_PLAN §7: every ready scenario, on every place, for several seeds, is laid out,
    /// checked, and flown by its own reference flight on the real flight model; the result of each goes to a file.
    /// <para><c>-edu-matrix FILE</c> starts it; <c>-edu-matrix-places a,b</c>, <c>-edu-matrix-scenarios s01,s05</c>
    /// and <c>-edu-matrix-seeds N</c> (3) choose what is flown; <c>-edu-matrix-speed N</c> runs the simulator faster
    /// (the follow shot is always flown at its own speed); <c>-edu-matrix-quit</c> closes the program at the end.</para>
    /// One line a flight, tab separated: scenario, place, seed, "ok" or why it was not flown, score, passed, seconds,
    /// then each line of the rubric as id=value(share).
    /// </summary>
    public sealed class ScenarioMatrix : MonoBehaviour
    {
        public static readonly string[] AllPlaces = { "field", "hangar", "industrial", "stadium", "expo", "expo_v1", "steppe" };

        public static ScenarioMatrix Current { get; private set; }
        public int Flown { get; private set; }
        public int Passed { get; private set; }
        public int Total { get; private set; }
        public bool Done { get; private set; }

        private string _file;
        private string[] _places = AllPlaces, _scenarios = new string[0];
        private int _seeds = 3;
        private float _speed = 1f;
        private bool _quit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            string file = BenchmarkRunner.Arg(args, "-edu-matrix", null);
            if (file == null) return;
            string places = BenchmarkRunner.Arg(args, "-edu-matrix-places", null), scenarios = BenchmarkRunner.Arg(args, "-edu-matrix-scenarios", null);
            Run(file, places != null ? places.Split(',') : null, scenarios != null ? scenarios.Split(',') : null,
                int.Parse(BenchmarkRunner.Arg(args, "-edu-matrix-seeds", "3"), CultureInfo.InvariantCulture),
                float.Parse(BenchmarkRunner.Arg(args, "-edu-matrix-speed", "1"), CultureInfo.InvariantCulture),
                Array.Exists(args, a => string.Equals(a, "-edu-matrix-quit", StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>Starts the matrix; null or empty lists mean every place and every scenario.</summary>
        public static ScenarioMatrix Run(string file, string[] places, string[] scenarios, int seeds, float speed, bool quit)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("Scenario Matrix");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<ScenarioMatrix>();
            Current._file = file;
            if (places != null && places.Length > 0) Current._places = places;
            if (scenarios != null) Current._scenarios = scenarios;
            Current._seeds = Mathf.Clamp(seeds, 1, 20);
            Current._speed = Mathf.Clamp(speed, 1f, 8f);
            Current._quit = quit;
            Application.runInBackground = true;
            Current.StartCoroutine(Current.Fly());
            return Current;
        }

        private void Write(string line)
        {
            try { File.AppendAllText(_file, line + "\n", Encoding.UTF8); }
            catch (IOException e) { Debug.LogWarning("[Matrix] " + e.Message); }
            Debug.Log("[Matrix] " + line.Replace('\t', ' '));
        }

        private IEnumerator Fly()
        {
            yield return new WaitForSecondsRealtime(3f); // the menu sets itself up
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_file)) ?? ".");
                File.WriteAllText(_file, "");
            }
            catch (IOException e) { Debug.LogWarning("[Matrix] " + e.Message); }
            TrackCatalog catalog = GameFlow.Catalog;
            if (catalog == null)
                foreach (TrackCatalog found in Resources.FindObjectsOfTypeAll<TrackCatalog>()) catalog = found;
            if (catalog == null)
            {
                Write("no track catalogue is loaded");
                Done = true;
                yield break;
            }
            GameFlow.Catalog = catalog;
            var templates = new List<ScenarioTemplate>();
            foreach (ScenarioTemplate t in EduSession.Scenarios)
                if (_scenarios.Length == 0 || Array.Exists(_scenarios, s => t.Id.StartsWith(s, StringComparison.OrdinalIgnoreCase))) templates.Add(t);
            Total = templates.Count * _places.Length * _seeds;
            CultureInfo inv = CultureInfo.InvariantCulture;

            foreach (string place in _places)
                foreach (ScenarioTemplate t in templates)
                    for (int seed = 1; seed <= _seeds; seed++)
                    {
                        string head = t.Id + "\t" + place + "\t" + seed + "\t";
                        ActivityDefinition a = EduSession.Scenario(t, place, seed, out string problem);
                        if (a == null)
                        {
                            Write(head + problem);
                            Flown++;
                            continue;
                        }
                        // Out of whatever is open, into the place with this scenario.
                        if (EduActivityRunner.Current != null) EduActivityRunner.Current.Leave();
                        float waited = 0f;
                        while (EduActivityRunner.Current != null && waited < 20f) { waited += Time.unscaledDeltaTime; yield return null; }
                        EduActivityRunner.LeaveBlocked = false;
                        EduActivityRunner.SetPending(a);
                        if (!GameFlow.Activity(catalog, place))
                        {
                            Write(head + "the place has no scene");
                            Flown++;
                            continue;
                        }
                        waited = 0f;
                        while ((EduActivityRunner.Current == null || EduActivityRunner.Current.Activity.Id != a.Id) && waited < 40f) { waited += Time.unscaledDeltaTime; yield return null; }
                        EduActivityRunner runner = EduActivityRunner.Current;
                        if (runner == null || runner.Activity.Id != a.Id)
                        {
                            Write(head + "the scenario did not open");
                            Flown++;
                            continue;
                        }
                        yield return new WaitForSecondsRealtime(1.5f);
                        Time.timeScale = t.Kind == "follow" ? 1f : _speed;
                        EduReferencePilot pilot = EduReferencePilot.Fly(runner, runner.Vehicle);
                        float limit = (float)a.TimeLimit + 30f;
                        while (runner != null && runner.State == EduActivityRunner.Phase.Flying && runner.Clock < limit) yield return null;
                        Time.timeScale = 1f;
                        if (runner == null || runner.Result == null)
                        {
                            // Never came to an end by itself: ended here, so there is a grade to report.
                            if (runner != null && runner.State == EduActivityRunner.Phase.Flying) runner.Finish("matrix");
                            yield return null;
                        }
                        var line = new StringBuilder(head);
                        if (runner == null || runner.Result == null) line.Append("no result");
                        else
                        {
                            ScoreResult result = runner.Result;
                            line.Append("ok\t").Append(result.Score.ToString("0.#", inv)).Append('\t').Append(result.Passed ? "passed" : "FAILED").Append('\t')
                                .Append(runner.Clock.ToString("0", inv)).Append('\t').Append(runner.EndedBy);
                            foreach (CriterionResult c in result.Lines)
                                line.Append('\t').Append(c.Id).Append('=').Append(double.IsNaN(c.Value) ? "-" : c.Value.ToString("0.##", inv)).Append('(').Append(c.Fraction.ToString("0.00", inv)).Append(')');
                            if (pilot != null && pilot.Problem.Length > 0) line.Append("\tpilot: ").Append(pilot.Problem);
                            if (result.Passed) Passed++;
                        }
                        Flown++;
                        Write(line.ToString());
                    }
            if (EduActivityRunner.Current != null) EduActivityRunner.Current.Leave();
            Write("DONE\tpassed " + Passed + " of " + Total);
            Done = true;
            if (_quit) Application.Quit();
        }
    }
}
