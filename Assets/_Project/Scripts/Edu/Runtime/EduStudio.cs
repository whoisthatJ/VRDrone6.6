using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Ushqyr.Core;
using Ushqyr.Vehicle;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Studio (EDU_PLAN §8): the page a student writes a program on, in blocks or in Python, and runs it from. The
    /// simulator serves the page to this PC only (127.0.0.1, a session token), from files it carries; nothing comes
    /// from the internet. "Run" starts the attempt of the programming task that is open and the program as a process
    /// of its own, with the bundled Python; the program flies the drone through <see cref="EduProgramLink"/>.
    /// What the program prints is shown on the page, and when the flight is over, so is the grade, which comes from
    /// the recording as for every exercise. The program is kept with the attempt for the teacher to read.
    /// <para>This is not a sandbox: the program is an ordinary process of the student's own account.</para>
    /// </summary>
    public sealed class EduStudio : MonoBehaviour
    {
        private const int MaxOutput = 200000;
        private const string ProgramType = "program";

        private static EduStudio _instance;

        public static EduStudio Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Studio");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<EduStudio>();
                return _instance;
            }
        }

        private HttpListener _http;
        private string _token = "", _root = "";
        private volatile bool _closed;
        private readonly object _lock = new object();
        private readonly StringBuilder _output = new StringBuilder();
        private readonly Queue<Action> _toDo = new Queue<Action>();
        private Process _program;
        private string _state = "{}", _texts = "{}", _note = "";
        private float _stateAt, _exitedAt = -1f;
        private int _runs;
        private EduActivityRunner _flown;
        private readonly Queue<string> _said = new Queue<string>();
        private bool _saidBattery;

        /// <summary>Runs a program as the page's Run does (for the tests that fly the reference solutions).</summary>
        public void RunProgram(string python)
        {
            OpenStudio();
            lock (_lock) _toDo.Enqueue(() => Run(python, "", "python"));
        }

        /// <summary>Everything the program of the last run has printed.</summary>
        public string Output
        {
            get { lock (_lock) return _output.ToString(); }
        }

        public int Port { get; private set; }
        public bool Open => _http != null;
        /// <summary>The page's address on this PC, with the token that lets it in.</summary>
        public string Url => "http://127.0.0.1:" + Port + "/?token=" + _token;
        public bool Running => _program != null || EduRouteFlight.Instance.Flying;

        /// <summary>Flies a route on the task that is open, as the page's Run does on its Route tab.</summary>
        public void RunRoute(RoutePlan plan)
        {
            OpenStudio();
            lock (_lock) _toDo.Enqueue(() => FlyRoute(plan));
        }
        public int Runs => _runs;

        // ---------- opening ----------

        /// <summary>Starts serving the page (once) and the program link beside it.</summary>
        public void OpenStudio()
        {
            if (_http != null) return;
            _root = Path.Combine(Application.streamingAssetsPath, "Edu/Studio");
            var bytes = new byte[18];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            _token = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            _http = new HttpListener();
            _http.Prefixes.Add("http://127.0.0.1:" + Port + "/");
            _http.Start();
            _closed = false;
            EduProgramLink.Instance.OpenLink();
            Texts();
            L.Changed -= Texts;
            L.Changed += Texts;
            new Thread(Listen) { IsBackground = true, Name = "Studio" }.Start();
        }

        /// <summary>Shows the page in a window of its own: Edge without its address bar where there is Edge, the usual browser otherwise.</summary>
        public void ShowWindow()
        {
            OpenStudio();
            foreach (string edge in new[]
                     {
                         Environment.ExpandEnvironmentVariables(@"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"),
                         Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"),
                     })
            {
                if (!File.Exists(edge)) continue;
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = edge, Arguments = "--app=\"" + Url + "\" --window-size=1100,820", UseShellExecute = false });
                    return;
                }
                catch (Exception e) { Debug.LogWarning("[Studio] Edge did not start: " + e.Message); }
            }
            Application.OpenURL(Url);
        }

        public void CloseStudio()
        {
            _closed = true;
            StopProgram();
            L.Changed -= Texts;
            try { _http?.Close(); } catch (Exception) { /* closing */ }
            _http = null;
        }

        private void OnDestroy()
        {
            CloseStudio();
            if (_instance == this) _instance = null;
        }

        private void OnApplicationQuit() => StopProgram();

        // ---------- the page's words, in the simulator's language ----------

        private static readonly string[] PageTexts =
        {
            "Run", "Stop", "Blocks", "Python", "Task", "Output", "Checks", "Save", "Saved", "The program is running", "Open a programming task in the simulator first.",
            "Python made from the blocks", "Passed", "Not passed yet", "Score", "Drone", "height", "battery", "heading",
            "Flight", "Take off to", "Land", "Fly", "forward", "back", "left", "right", "up", "down", "Turn", "Hover for", "seconds", "Speed", "Go to x", "Print",
            "Range finder", "front", "Height", "Battery", "Heading", "m", "degrees", "m/s", "Logic", "Loops", "Maths", "Variables", "Functions", "Sensors",
            "Wait for the flight to end before running again.", "The program has ended.", "Python was not found on this PC.",
            "Route", "Click the map to add a point; drag a point to move it. The wheel zooms.", "Wait", "Action", "fly on", "photo", "drop the load", "land here",
            "Delete", "Clear", "Survey grid", "ahead", "across", "spacing", "Make", "Read from the drone", "The drone holds {0} points.", "The drone holds no route yet.",
            "A red leg passes through a closed zone.", "After the last point the drone comes back to the start and lands.", "This task is not flown by a route.",
            "Add at least one point.", "The route is being flown", "Length", "Fit", "Point {0}",
            "Signal light", "red", "green", "blue", "yellow", "white", "off",
        };

        // ---------- a route planned on the map ----------

        private const string RouteHead = "# route\n";
        private static readonly string[] RouteTexts = { "Open a programming task in the simulator first.", "This task is not flown by a route.", "Point {0}" };
        private string _held = "null", _mapFile = "", _mapOf = "", _map = "null";

        private static bool AllowsRoute(ActivityDefinition a)
        {
            Dictionary<string, object> program = Json.Obj(a.Raw, "program");
            List<object> allowed = program != null ? Json.Arr(program, "allowed") : null;
            return allowed != null && allowed.Contains(EduRouteFlight.Allowed);
        }

        private void SayReached(int point) => Say(L.F(RouteTexts[2], point));

        /// <summary>Starts the attempt anew and gives the route to the drone. On the game's thread.</summary>
        private void FlyRoute(RoutePlan plan)
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            if (runner == null || runner.Activity.Type != ProgramType)
            {
                _note = L.T(RouteTexts[0]);
                return;
            }
            if (runner.Watching) return;
            if (!AllowsRoute(runner.Activity))
            {
                _note = L.T(RouteTexts[1]);
                return;
            }
            StopProgram();
            EduRouteFlight route = EduRouteFlight.Instance;
            route.StopRoute();
            runner.TeacherRestart();
            // The route is kept with the attempt, as a program is, for the teacher to read.
            runner.Program = RouteHead + Json.Write(plan.ToJson());
            _flown = runner;
            lock (_lock)
            {
                _said.Clear();
                _output.Length = 0;
            }
            _note = "";
            _exitedAt = -1f;
            route.Reached -= SayReached;
            route.Reached += SayReached;
            if (route.Fly(runner, plan)) _runs++;
        }

        /// <summary>The place's picture and what stands on it, for the page's map; made once for a task.</summary>
        private void Map(ActivityDefinition a)
        {
            if (_mapOf == a.Id) return;
            _mapOf = a.Id;
            string place = a.Setup.Place ?? "";
            string file = Path.Combine(Application.streamingAssetsPath, "Edu/Locations", Safe(place) + ".png");
            LocationProfile profile = null;
            try { profile = EduSession.Place(place); } catch (Exception) { /* a place with no survey: a map without a picture */ }
            bool picture = profile != null && File.Exists(file);
            var objects = new List<object>();
            foreach (ActivityObject o in a.Setup.Objects)
                objects.Add(new Dictionary<string, object> { ["type"] = o.Type ?? "", ["id"] = o.Id ?? "", ["kind"] = o.Kind ?? "", ["x"] = o.Z, ["y"] = o.X, ["size"] = o.Size, ["depth"] = o.Depth });
            string map = Json.Write(new Dictionary<string, object> { ["half"] = picture ? profile.Half * profile.Step + profile.Step * 0.5 : 0.0, ["objects"] = objects });
            lock (_lock)
            {
                _mapFile = picture ? file : "";
                _map = map;
            }
        }

        private void Texts()
        {
            var o = new Dictionary<string, object> { ["_lang"] = L.Current };
            foreach (string key in PageTexts) o[key] = L.T(key);
            lock (_lock) _texts = Json.Write(o);
        }

        // ---------- the program ----------

        /// <summary>The Python to run programs with: the one that comes with the simulator, else the PC's own.</summary>
        public static string PythonPath()
        {
            string app = Path.GetDirectoryName(Application.dataPath) ?? "";
            foreach (string candidate in new[]
                     {
                         Environment.GetEnvironmentVariable("USHQYR_PYTHON") ?? "",
                         Path.Combine(app, "Python", "python.exe"),
                         Path.Combine(app, "ThirdParty", "edu", "python", "python.exe"),
                     })
                if (candidate.Length > 0 && File.Exists(candidate)) return candidate;
            return "python";
        }

        private static string Safe(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "") sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
            return sb.Length > 0 ? sb.ToString() : "x";
        }

        /// <summary>Where a student's program for a task is kept between sessions.</summary>
        private static string ProgramFile(string activityId, string extension)
        {
            long user = 0;
            try { user = EduSession.CurrentUser != null ? EduSession.CurrentUserId : 0; } catch (Exception) { /* no class data: kept under 0 */ }
            string folder = Path.Combine(EduSession.Folder, "programs", user.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, Safe(activityId) + extension);
        }

        private void Say(string line)
        {
            lock (_lock)
                if (_output.Length < MaxOutput) _output.AppendLine(line);
        }

        /// <summary>Starts the attempt and the program. On the game's thread.</summary>
        private void Run(string python, string blocks, string mode)
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            if (runner == null || runner.Activity.Type != ProgramType)
            {
                _note = L.T("Open a programming task in the simulator first.");
                return;
            }
            if (runner.Watching) return;
            StopProgram();
            EduRouteFlight.Instance.StopRoute();
            string file = ProgramFile(runner.Activity.Id, ".py");
            try
            {
                File.WriteAllText(file, python ?? "", new UTF8Encoding(false));
                File.WriteAllText(ProgramFile(runner.Activity.Id, ".blocks"), blocks ?? "", new UTF8Encoding(false));
                File.WriteAllText(ProgramFile(runner.Activity.Id, ".mode"), mode ?? "", new UTF8Encoding(false));
            }
            catch (IOException e)
            {
                _note = e.Message;
                return;
            }
            // A new attempt from the start, whatever the last one came to.
            runner.TeacherRestart();
            runner.Program = python ?? "";
            _flown = runner;
            _saidBattery = false;
            lock (_lock) _said.Clear();
            // How the program is written, for the checks that ask ("uses a loop"): notes in the recording of this attempt.
            EduRecorder recorder = runner.Vehicle != null ? runner.Vehicle.GetComponent<EduRecorder>() : null;
            if (recorder != null)
                foreach (string note in ProgramTasks.Notes(python)) recorder.Event(note);
            EduProgramLink link = EduProgramLink.Instance;
            link.OpenLink();
            string starter = Path.Combine(_root, "python", "run_program.py");
            var info = new ProcessStartInfo
            {
                FileName = PythonPath(),
                Arguments = "-u \"" + starter + "\" \"" + file + "\"",
                WorkingDirectory = Path.GetDirectoryName(file) ?? "",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            info.EnvironmentVariables["GATERUSH_PORT"] = link.Port.ToString(CultureInfo.InvariantCulture);
            info.EnvironmentVariables["GATERUSH_TOKEN"] = link.Token;
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            Dictionary<string, object> task = Json.Obj(runner.Activity.Raw, "program");
            info.EnvironmentVariables["GATERUSH_TASK"] = Json.Write((task != null ? Json.Obj(task, "values") : null) ?? new Dictionary<string, object>());
            // No compiled copies written beside the package: the simulator's own folder stays as it was installed.
            info.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"] = "1";
            var p = new Process { StartInfo = info };
            DataReceivedEventHandler collect = (s, e) =>
            {
                if (e.Data == null) return;
                Say(e.Data);
                lock (_lock)
                    if (_said.Count < 200) _said.Enqueue(e.Data);
            };
            p.OutputDataReceived += collect;
            p.ErrorDataReceived += collect;
            lock (_lock) _output.Length = 0;
            _note = "";
            _exitedAt = -1f;
            try { p.Start(); }
            catch (Exception)
            {
                _note = L.T("Python was not found on this PC.");
                runner.Finish("no_python");
                return;
            }
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            _program = p;
            _runs++;
        }

        /// <summary>Stops the program, if one runs. The drone holds where it is; the attempt is ended by whoever asked.</summary>
        public void StopProgram()
        {
            Process p = _program;
            _program = null;
            if (p == null) return;
            try
            {
                if (!p.HasExited) p.Kill();
                p.Dispose();
            }
            catch (Exception) { /* gone already */ }
        }

        private void Update()
        {
            if (_http == null) return;
            while (true)
            {
                Action action;
                lock (_lock)
                {
                    if (_toDo.Count == 0) break;
                    action = _toDo.Dequeue();
                }
                try { action(); }
                catch (Exception e) { Debug.LogWarning("[Studio] " + e.Message); }
            }

            // The program has ended by itself: the flight ends too, a moment later (a landing is given time to be seen as one).
            if (_program != null && _program.HasExited)
            {
                int code = _program.ExitCode;
                _program.Dispose();
                _program = null;
                _exitedAt = Time.unscaledTime;
                if (code != 0) Say("[" + L.T("The program has ended.") + " " + code.ToString(CultureInfo.InvariantCulture) + "]");
            }
            EduActivityRunner runner = EduActivityRunner.Current;
            // What the program printed, looked at for what a task asks to be said (the battery).
            while (true)
            {
                string line;
                lock (_lock)
                {
                    if (_said.Count == 0) break;
                    line = _said.Dequeue();
                }
                if (_saidBattery || runner == null || runner != _flown || runner.State != EduActivityRunner.Phase.Flying || runner.Vehicle == null) continue;
                EduFlight flight = runner.Vehicle.GetComponent<EduFlight>();
                EduRecorder recorder = runner.Vehicle.GetComponent<EduRecorder>();
                if (flight == null || recorder == null || !ProgramTasks.SaysBattery(line, flight.Battery * 100f)) continue;
                _saidBattery = true;
                recorder.Event(ProgramTasks.ReportedBattery);
            }
            if (_exitedAt >= 0f && Time.unscaledTime - _exitedAt > 2.5f)
            {
                _exitedAt = -1f;
                if (runner != null && runner == _flown && runner.State == EduActivityRunner.Phase.Flying) runner.Finish("program");
            }
            // The flight ended while the program still runs (a crash, the time limit): the program is stopped.
            if (_program != null && (runner == null || runner != _flown || runner.State != EduActivityRunner.Phase.Flying)) StopProgram();

            if (Time.unscaledTime < _stateAt) return;
            _stateAt = Time.unscaledTime + 0.2f;
            string state = State(runner);
            lock (_lock) _state = state;
        }

        /// <summary>What the page shows, gathered on the game's thread.</summary>
        private string State(EduActivityRunner runner)
        {
            EduRouteFlight route = EduRouteFlight.Instance;
            var o = new Dictionary<string, object> { ["running"] = _program != null || route.Flying, ["route_flying"] = route.Flying, ["note"] = _note, ["runs"] = (double)_runs };
            RoutePlan held = runner != null && route.Held != null ? route.Held : null;
            string heldJson = held != null ? Json.Write(held.ToJson()) : "null";
            lock (_lock) _held = heldJson;
            if (runner != null && runner.Activity.Type == ProgramType)
            {
                ActivityDefinition a = runner.Activity;
                var lines = new List<object>();
                foreach (Criterion c in a.Criteria) lines.Add(L.T(c.Label));
                Dictionary<string, object> program = Json.Obj(a.Raw, "program");
                o["task"] = new Dictionary<string, object>
                {
                    ["id"] = a.Id, ["title"] = L.T(a.Title), ["briefing"] = L.T(a.Briefing), ["checks"] = lines,
                    ["values"] = (program != null ? Json.Obj(program, "values") : null) ?? new Dictionary<string, object>(),
                    ["route"] = AllowsRoute(a),
                };
                Map(a);
                o["phase"] = runner.State == EduActivityRunner.Phase.Flying ? "flying" : runner.State == EduActivityRunner.Phase.Result ? "result" : "briefing";
                QuadVehicle v = runner.Vehicle;
                if (v != null)
                {
                    FlightFrame f = runner.Frame;
                    f.ToLocal(v.State.Position.x, v.State.Position.y, v.State.Position.z, out float right, out float up, out float ahead);
                    EduFlight flight = v.GetComponent<EduFlight>();
                    o["drone"] = new Dictionary<string, object>
                    {
                        ["x"] = Math.Round(ahead, 1), ["y"] = Math.Round(right, 1), ["z"] = Math.Round(up, 1),
                        ["heading"] = Math.Round(Mathf.Repeat(v.transform.eulerAngles.y - f.HeadingDeg, 360f)), ["battery"] = Math.Round((flight != null ? flight.Battery : 1f) * 100f),
                    };
                }
                if (runner.State == EduActivityRunner.Phase.Result && runner.Result != null)
                {
                    var results = new List<object>();
                    foreach (CriterionResult line in runner.Result.Lines)
                        results.Add(new Dictionary<string, object> { ["label"] = L.T(line.Label), ["share"] = Math.Round(line.Fraction, 2), ["tip"] = line.Fraction < 0.9 && !string.IsNullOrEmpty(line.Tip) ? L.T(line.Tip) : "" });
                    o["result"] = new Dictionary<string, object> { ["score"] = Math.Round(runner.Result.Score), ["passed"] = runner.Result.Passed, ["lines"] = results };
                }
            }
            return Json.Write(o);
        }

        // ---------- the server (its own threads; nothing of the game is touched from them) ----------

        private void Listen()
        {
            HttpListener http = _http;
            while (!_closed && http != null)
            {
                HttpListenerContext ctx;
                try { ctx = http.GetContext(); }
                catch (Exception) { return; }
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try { Serve(ctx); }
                    catch (Exception e)
                    {
                        try { Reply(ctx, 500, "text/plain", e.Message); } catch (Exception) { /* the page went away */ }
                    }
                });
            }
        }

        private static readonly Dictionary<string, string> Types = new Dictionary<string, string>
        {
            [".html"] = "text/html; charset=utf-8", [".js"] = "text/javascript; charset=utf-8", [".css"] = "text/css; charset=utf-8", [".json"] = "application/json",
            [".png"] = "image/png", [".svg"] = "image/svg+xml", [".gif"] = "image/gif", [".cur"] = "image/x-icon", [".wav"] = "audio/wav", [".mp3"] = "audio/mpeg", [".ogg"] = "audio/ogg",
        };

        private void Serve(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            bool local = req.RemoteEndPoint != null && IPAddress.IsLoopback(req.RemoteEndPoint.Address);
            string path = req.Url.AbsolutePath;
            // The page's own files carry no data and are asked for without the token (a script tag cannot send it);
            // everything that says or does something needs it.
            bool isFile = path == "/studio.js" || path == "/studio.css" || path == "/route.js" || path.StartsWith("/blockly/", StringComparison.Ordinal);
            string given = req.QueryString["token"] ?? req.Headers["X-Token"];
            if (!local || (!isFile && given != _token))
            {
                Reply(ctx, 403, "text/plain", "forbidden");
                return;
            }
            if (path == "/" || isFile)
            {
                string relative = path == "/" ? "index.html" : path.Substring(1);
                string file = Path.GetFullPath(Path.Combine(_root, relative));
                string root = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
                if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(file) || !Types.TryGetValue(Path.GetExtension(file).ToLowerInvariant(), out string type))
                {
                    Reply(ctx, 404, "text/plain", "not found");
                    return;
                }
                ReplyBytes(ctx, 200, type, File.ReadAllBytes(file));
                return;
            }
            string body = "";
            if (req.HttpMethod == "POST")
                using (var reader = new StreamReader(req.InputStream, Encoding.UTF8)) body = reader.ReadToEnd();
            switch (path)
            {
                case "/state":
                {
                    int from = 0;
                    int.TryParse(req.QueryString["from"], out from);
                    string state, output;
                    int length;
                    lock (_lock)
                    {
                        state = _state;
                        length = _output.Length;
                        output = from >= 0 && from < length ? _output.ToString(from, length - from) : "";
                    }
                    // The state as the game's thread wrote it, with the program's new output put in.
                    string extra = "\"output\":" + Json.Write(output) + ",\"at\":" + length.ToString(CultureInfo.InvariantCulture);
                    Reply(ctx, 200, "application/json", "{" + extra + (state.Length > 2 ? "," + state.Substring(1) : "}"));
                    return;
                }
                case "/texts":
                    lock (_lock) Reply(ctx, 200, "application/json", _texts);
                    return;
                case "/map":
                {
                    // What stands on the task's map; with ?picture, the place seen from above.
                    string file, map;
                    lock (_lock)
                    {
                        file = _mapFile;
                        map = _map;
                    }
                    if (req.QueryString["picture"] == null) Reply(ctx, 200, "application/json", map);
                    else if (file.Length > 0 && File.Exists(file)) ReplyBytes(ctx, 200, "image/png", File.ReadAllBytes(file));
                    else Reply(ctx, 404, "text/plain", "not found");
                    return;
                }
                case "/route":
                {
                    if (req.HttpMethod != "POST")
                    {
                        // The route last saved for the task, and the one the drone holds now.
                        string id = req.QueryString["task"] ?? "", saved = "null", held;
                        string file = id.Length > 0 ? ProgramFile(id, ".route") : "";
                        if (file.Length > 0 && File.Exists(file))
                        {
                            try { saved = Json.Write(RoutePlan.Parse(Json.ParseObject(File.ReadAllText(file))).ToJson()); }
                            catch (FormatException) { /* a file that is not a route: none saved */ }
                        }
                        lock (_lock) held = _held;
                        Reply(ctx, 200, "application/json", "{\"saved\":" + saved + ",\"held\":" + held + "}");
                        return;
                    }
                    Dictionary<string, object> o = Json.ParseObject(body);
                    RoutePlan plan;
                    try { plan = RoutePlan.Parse(o); }
                    catch (FormatException e)
                    {
                        Reply(ctx, 200, "application/json", Json.Write(new Dictionary<string, object> { ["ok"] = false, ["problem"] = e.Message }));
                        return;
                    }
                    string task = Json.Str(o, "task", "");
                    if (task.Length > 0)
                    {
                        File.WriteAllText(ProgramFile(task, ".route"), Json.Write(plan.ToJson()), new UTF8Encoding(false));
                        File.WriteAllText(ProgramFile(task, ".mode"), "route", new UTF8Encoding(false));
                    }
                    if (Json.Flag(o, "fly")) lock (_lock) _toDo.Enqueue(() => FlyRoute(plan));
                    Reply(ctx, 200, "application/json", Json.Write(new Dictionary<string, object> { ["ok"] = true }));
                    return;
                }
                case "/program":
                {
                    // The student's own program for this task, as last saved or run.
                    string id = req.QueryString["task"] ?? "";
                    var o = new Dictionary<string, object> { ["python"] = "", ["blocks"] = "", ["mode"] = "" };
                    if (id.Length > 0)
                        foreach (string part in new[] { "python:.py", "blocks:.blocks", "mode:.mode" })
                        {
                            string[] kv = part.Split(':');
                            string file = ProgramFile(id, kv[1]);
                            if (File.Exists(file)) o[kv[0]] = File.ReadAllText(file);
                        }
                    Reply(ctx, 200, "application/json", Json.Write(o));
                    return;
                }
                case "/run":
                case "/save":
                {
                    if (req.HttpMethod != "POST") break;
                    Dictionary<string, object> o = Json.ParseObject(body);
                    string python = Json.Str(o, "python", ""), blocks = Json.Str(o, "blocks", ""), mode = Json.Str(o, "mode", ""), task = Json.Str(o, "task", "");
                    if (python.Length > 200000 || blocks.Length > 2000000)
                    {
                        Reply(ctx, 413, "text/plain", "too long");
                        return;
                    }
                    if (path == "/run") lock (_lock) _toDo.Enqueue(() => Run(python, blocks, mode));
                    else if (task.Length > 0)
                    {
                        File.WriteAllText(ProgramFile(task, ".py"), python, new UTF8Encoding(false));
                        File.WriteAllText(ProgramFile(task, ".blocks"), blocks, new UTF8Encoding(false));
                        File.WriteAllText(ProgramFile(task, ".mode"), mode, new UTF8Encoding(false));
                    }
                    Reply(ctx, 200, "text/plain", "ok");
                    return;
                }
                case "/stop":
                    if (req.HttpMethod != "POST") break;
                    lock (_lock)
                        _toDo.Enqueue(() =>
                        {
                            StopProgram();
                            EduRouteFlight.Instance.StopRoute();
                            EduActivityRunner runner = EduActivityRunner.Current;
                            if (runner != null && runner == _flown && runner.State == EduActivityRunner.Phase.Flying) runner.Finish("stopped");
                        });
                    Reply(ctx, 200, "text/plain", "ok");
                    return;
            }
            Reply(ctx, 404, "text/plain", "not found");
        }

        private static void Reply(HttpListenerContext ctx, int status, string type, string body) => ReplyBytes(ctx, status, type, Encoding.UTF8.GetBytes(body));

        private static void ReplyBytes(HttpListenerContext ctx, int status, string type, byte[] bytes)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = type;
            ctx.Response.Headers["Cache-Control"] = "no-store";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }
    }
}
