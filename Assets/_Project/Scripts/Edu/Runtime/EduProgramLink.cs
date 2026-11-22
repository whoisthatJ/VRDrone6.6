using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using Ushqyr.Bench;
using Ushqyr.Flight;
using Ushqyr.Vehicle;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The link a student's program flies the drone through (EDU_PLAN §8): a server on this PC only (127.0.0.1) with
    /// a session token, speaking the AI Bench's wire format (a length, a message number, a MessagePack header, a
    /// payload). The program asks for one thing at a time ("take off to 2 m", "what does the range finder read");
    /// a movement is answered when the drone has got there, so a program reads top to bottom like a recipe.
    /// The drone is flown by the same autopilot on the same flight model as everything else; the grade comes from
    /// the recording of the flight, never from what the program says about itself.
    /// <para>The program's axes: x ahead (the way the drone faced at the start), y to the right, z up, metres from
    /// the start point. Headings are degrees clockwise from the way it faced at the start.</para>
    /// </summary>
    public sealed class EduProgramLink : MonoBehaviour
    {
        public const int Protocol = 1;
        public const byte Hello = 1, Call = 10, Welcome = 129, Error = 132, Result = 138;
        private const int MaxFrame = 1024 * 1024;

        private static EduProgramLink _instance;

        public static EduProgramLink Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Program Link");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<EduProgramLink>();
                return _instance;
            }
        }

        private struct Request
        {
            public byte Type;
            public Dictionary<string, object> Header;
            public int Connection;
        }

        private TcpListener _listener;
        private Thread _thread;
        private volatile bool _stop;
        private volatile Socket _client;
        private volatile int _connection;
        private bool _greeted;
        private readonly object _queueLock = new object(), _sendLock = new object();
        private readonly Queue<Request> _queue = new Queue<Request>();
        private readonly byte[] _prefix = new byte[9];

        public int Port { get; private set; }
        /// <summary>What a program must present to be listened to; made anew each time the link is opened.</summary>
        public string Token { get; private set; } = "";
        public bool Open => _listener != null;
        public bool Connected => _client != null && _greeted;
        /// <summary>Calls answered since the link was opened, and the last thing refused (for the console).</summary>
        public int Calls { get; private set; }
        public string LastProblem { get; private set; } = "";

        // ---------- the command in hand ----------

        private long _waitingId = -1;
        private string _waitingOp = "";
        private float _waitingSince, _waitUntil;
        private Vec3 _target;
        private float _heading;   // world degrees the nose is commanded to
        private bool _airborne, _hasTarget;
        private float _speed = 2f;
        private EduActivityRunner _for;

        /// <summary>Opens the link on a free port of this PC; safe to call again.</summary>
        public void OpenLink(int port = 0)
        {
            if (_listener != null) return;
            var bytes = new byte[18];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            Token = Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_');
            _listener = new TcpListener(IPAddress.Loopback, port);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _stop = false;
            _thread = new Thread(Listen) { IsBackground = true, Name = "Program link" };
            _thread.Start();
        }

        public void CloseLink()
        {
            _stop = true;
            try { _listener?.Stop(); } catch (SocketException) { /* closing */ }
            _listener = null;
            Drop("the link was closed");
        }

        private void OnDestroy()
        {
            if (_eyeTarget != null) _eyeTarget.Release();
            CloseLink();
            if (_instance == this) _instance = null;
        }

        private void Drop(string reason)
        {
            Socket c = _client;
            _client = null;
            _greeted = false;
            if (c == null) return;
            LastProblem = reason;
            try { c.Close(); } catch (SocketException) { /* gone already */ }
        }

        // ---------- the wire (a thread of its own reads; the game's thread answers) ----------

        private static bool ReadAll(Socket s, byte[] into, int count)
        {
            int got = 0;
            while (got < count)
            {
                int n = s.Receive(into, got, count - got, SocketFlags.None);
                if (n <= 0) return false;
                got += n;
            }
            return true;
        }

        private static uint U32(byte[] b, int at) => (uint)(b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24));

        private void Listen()
        {
            var head = new byte[4];
            var buffer = new byte[MaxFrame];
            while (!_stop)
            {
                Socket s;
                try { s = _listener.AcceptSocket(); }
                catch (Exception) { if (_stop) return; Thread.Sleep(50); continue; }
                // One program at a time: a new one takes the place of the old.
                Drop("another program connected");
                s.NoDelay = true;
                s.SendTimeout = 3000;
                int id = _connection + 1;
                lock (_queueLock) _queue.Clear();
                _connection = id;
                _client = s;
                string reason = "the program ended";
                try
                {
                    while (!_stop)
                    {
                        if (!ReadAll(s, head, 4)) break;
                        uint length = U32(head, 0);
                        if (length < 5 || length > MaxFrame) { reason = "a message of a size that is not accepted"; break; }
                        if (!ReadAll(s, buffer, (int)length)) break;
                        uint headerLength = U32(buffer, 1);
                        if (headerLength > length - 5 || !(MsgPackReader.Decode(buffer, 5, (int)headerLength) is Dictionary<string, object> header))
                        {
                            reason = "a message that cannot be read";
                            break;
                        }
                        lock (_queueLock)
                        {
                            if (_queue.Count > 64) { reason = "too many messages waiting"; break; }
                            _queue.Enqueue(new Request { Type = buffer[0], Header = header, Connection = id });
                        }
                    }
                }
                catch (FormatException e) { reason = "a message that cannot be read: " + e.Message; }
                catch (Exception) { reason = "the connection was lost"; }
                if (_connection == id && _client == s) Drop(reason);
            }
        }

        private bool Send(byte type, MsgPackWriter header, byte[] payload = null)
        {
            Socket c = _client;
            if (c == null) return false;
            ArraySegment<byte> h = header.Segment;
            int extra = payload != null ? payload.Length : 0;
            lock (_sendLock)
            {
                try
                {
                    uint total = (uint)(5 + h.Count + extra);
                    _prefix[0] = (byte)total; _prefix[1] = (byte)(total >> 8); _prefix[2] = (byte)(total >> 16); _prefix[3] = (byte)(total >> 24);
                    _prefix[4] = type;
                    uint n = (uint)h.Count;
                    _prefix[5] = (byte)n; _prefix[6] = (byte)(n >> 8); _prefix[7] = (byte)(n >> 16); _prefix[8] = (byte)(n >> 24);
                    c.Send(_prefix, 0, 9, SocketFlags.None);
                    int sent = 0;
                    while (sent < h.Count) sent += c.Send(h.Array, sent, h.Count - sent, SocketFlags.None);
                    sent = 0;
                    while (sent < extra) sent += c.Send(payload, sent, extra - sent, SocketFlags.None);
                    return true;
                }
                catch (Exception)
                {
                    Drop("the answer could not be sent");
                    return false;
                }
            }
        }

        private void Refuse(long id, string code, string message)
        {
            LastProblem = code + ": " + message;
            var w = new MsgPackWriter();
            w.Map(4).Key("id").Int(id).Key("ok").Bool(false).Key("code").Str(code).Key("error").Str(message);
            Send(Result, w);
        }

        private void Done(long id, Action<MsgPackWriter> value = null, int fields = 0, byte[] payload = null)
        {
            Calls++;
            var w = new MsgPackWriter();
            w.Map(2 + fields).Key("id").Int(id).Key("ok").Bool(true);
            value?.Invoke(w);
            Send(Result, w, payload);
        }

        // ---------- the cameras ----------

        public const int CameraWidth = 160, CameraHeight = 120;
        public const float CameraFov = 70f;
        private Camera _eye;
        private RenderTexture _eyeTarget;
        private Texture2D _eyePicture;

        /// <summary>
        /// A picture from one of the drone's two cameras, as rows of red, green, blue bytes from the top left. The
        /// front camera looks where the nose points, level; the down camera looks straight down with the top of its
        /// picture ahead of the drone. Neither shows the drone itself.
        /// </summary>
        private byte[] Picture(QuadVehicle vehicle, bool down)
        {
            if (_eye == null)
            {
                var go = new GameObject("Program Camera");
                go.transform.SetParent(transform, false);
                _eye = go.AddComponent<Camera>();
                _eye.enabled = false;
                _eye.fieldOfView = CameraFov;
                _eye.nearClipPlane = 0.25f;
                _eye.farClipPlane = 400f;
                _eye.allowHDR = false;
                _eyeTarget = new RenderTexture(CameraWidth, CameraHeight, 24, RenderTextureFormat.ARGB32);
                _eyePicture = new Texture2D(CameraWidth, CameraHeight, TextureFormat.RGB24, false);
                _eye.targetTexture = _eyeTarget;
            }
            Transform t = vehicle.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            if (ahead.sqrMagnitude < 0.5f) ahead = Vector3.forward;
            if (down) _eye.transform.SetPositionAndRotation(t.position + Vector3.down * 0.05f, Quaternion.LookRotation(Vector3.down, ahead));
            else _eye.transform.SetPositionAndRotation(t.position + ahead * 0.1f, Quaternion.LookRotation(ahead, Vector3.up));
            _eye.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _eyeTarget;
            _eyePicture.ReadPixels(new Rect(0, 0, CameraWidth, CameraHeight), 0, 0);
            RenderTexture.active = before;
            // The texture's first row is the bottom of the picture: the program gets it from the top.
            byte[] raw = _eyePicture.GetRawTextureData();
            var rows = new byte[raw.Length];
            int stride = CameraWidth * 3;
            for (int y = 0; y < CameraHeight; y++) Buffer.BlockCopy(raw, (CameraHeight - 1 - y) * stride, rows, y * stride, stride);
            return rows;
        }

        // ---------- the drone ----------

        private static double Num(Dictionary<string, object> h, string key, double fallback) =>
            h.TryGetValue(key, out object v) ? v is double d ? d : v is long l ? l : fallback : fallback;

        private static string Str(Dictionary<string, object> h, string key) => h.TryGetValue(key, out object v) && v is string s ? s : "";

        /// <summary>The flight the program may fly: an attempt in progress with a drone that has the flight layer.</summary>
        private bool Flying(out EduActivityRunner runner, out QuadVehicle vehicle, out EduFlight flight)
        {
            runner = EduActivityRunner.Current;
            vehicle = runner != null ? runner.Vehicle : null;
            flight = vehicle != null ? vehicle.GetComponent<EduFlight>() : null;
            return runner != null && runner.State == EduActivityRunner.Phase.Flying && flight != null;
        }

        private Vec3 World(FlightFrame f, double ahead, double right, double up)
        {
            f.ToWorld((float)right, (float)up, (float)ahead, out float x, out float y, out float z);
            return new Vec3(x, y, z);
        }

        private void Update()
        {
            if (_listener == null) return;
            if (_waitingId >= 0) Wait();
            while (_waitingId < 0)
            {
                Request r;
                lock (_queueLock)
                {
                    if (_queue.Count == 0) break;
                    r = _queue.Dequeue();
                }
                if (r.Connection != _connection) continue;
                Handle(r);
            }
            // A program that has gone leaves the drone holding where it is.
            if (_client == null && _waitingId >= 0) _waitingId = -1;
        }

        private void Handle(Request r)
        {
            Dictionary<string, object> h = r.Header;
            if (r.Type == Hello)
            {
                if (Num(h, "proto", 0) != Protocol || Str(h, "token") != Token)
                {
                    var no = new MsgPackWriter();
                    no.Map(2).Key("code").Str("refused").Key("message").Str("wrong token or protocol");
                    Send(Error, no);
                    Drop("a program with a wrong token");
                    return;
                }
                _greeted = true;
                EduActivityRunner now = EduActivityRunner.Current;
                var w = new MsgPackWriter();
                w.Map(3).Key("proto").Int(Protocol).Key("activity").Str(now != null ? now.Activity.Id : "").Key("flying").Bool(now != null && now.State == EduActivityRunner.Phase.Flying);
                Send(Welcome, w);
                return;
            }
            long id = (long)Num(h, "id", 0);
            if (!_greeted || r.Type != Call)
            {
                Refuse(id, "protocol", "say hello first");
                return;
            }
            string op = Str(h, "op");
            if (!Flying(out EduActivityRunner runner, out QuadVehicle vehicle, out EduFlight flight))
            {
                // The one thing a program may do before the flight: wait for it.
                if (op == "wait_start")
                {
                    _waitingId = id;
                    _waitingOp = op;
                    _waitingSince = Time.unscaledTime;
                    return;
                }
                Refuse(id, "not_flying", "there is no flight to fly: start the task first");
                return;
            }
            if (_for != runner)
            {
                // A new attempt: the program's drone starts where the drone is.
                _for = runner;
                // A new attempt: the signal light is out.
                EduLed old = vehicle.GetComponent<EduLed>();
                if (old != null) old.Set(Color.black);
                _airborne = false;
                _hasTarget = false;
                _speed = 2f;
                _heading = runner.Frame.HeadingDeg;
            }
            FlightFrame frame = runner.Frame;
            QuadState s = vehicle.State;
            flight.PilotPresent = false;
            // A task says which of the drone's abilities its programs may use; the rest is refused here, not in the package.
            Dictionary<string, object> program = Json.Obj(runner.Activity.Raw, "program");
            List<object> allowed = program != null ? Json.Arr(program, "allowed") : null;
            string needs = op == "range" ? "range" : op == "velocity" || op == "stop" ? "velocity" : op == "camera" || op == "marker" ? "camera" : op == "drop" ? "drop" : "";
            if (allowed != null && needs.Length > 0 && !allowed.Contains(needs))
            {
                Refuse(id, "not_allowed", "this task is flown without \"" + needs + "\"");
                return;
            }
            switch (op)
            {
                case "wait_start":
                    Done(id);
                    return;
                case "task":
                {
                    // The numbers that come with the task (how many sides, which reading to climb to).
                    Dictionary<string, object> values = program != null ? Json.Obj(program, "values") : null;
                    var numbers = new List<KeyValuePair<string, double>>();
                    if (values != null)
                        foreach (KeyValuePair<string, object> kv in values)
                            if (kv.Value is double d) numbers.Add(new KeyValuePair<string, double>(kv.Key, d));
                    Done(id, w =>
                    {
                        w.Key("values").Map(numbers.Count);
                        foreach (KeyValuePair<string, double> kv in numbers) w.Key(kv.Key).Double(kv.Value);
                    }, 1);
                    return;
                }
                case "takeoff":
                {
                    float height = Mathf.Clamp((float)Num(h, "height", 2), 0.5f, 60f);
                    flight.ArmRequested = true;
                    _target = new Vec3(s.Position.x, frame.Y + height, s.Position.z);
                    _hasTarget = true;
                    flight.Autopilot.Takeoff(s, height, frame.Y);
                    _airborne = true;
                    break;
                }
                case "land":
                    flight.Autopilot.Land();
                    break;
                case "move":
                case "go_to":
                {
                    if (!_airborne) { Refuse(id, "on_the_ground", "take off first"); return; }
                    if (!_hasTarget) _target = s.Position;
                    if (op == "go_to") _target = World(frame, Num(h, "x", 0), Num(h, "y", 0), Num(h, "z", 2));
                    else
                    {
                        // Along the drone's own axes, as it is commanded to face now.
                        float a = _heading * Mathf.Deg2Rad;
                        double ahead = Num(h, "x", 0), right = Num(h, "y", 0);
                        _target = new Vec3(_target.x + (float)(Math.Sin(a) * ahead + Math.Cos(a) * right), _target.y + (float)Num(h, "z", 0), _target.z + (float)(Math.Cos(a) * ahead - Math.Sin(a) * right));
                    }
                    if (_target.y < frame.Y + 0.3f) _target = new Vec3(_target.x, frame.Y + 0.3f, _target.z);
                    _hasTarget = true;
                    flight.Autopilot.GoTo(_target, _heading, _speed);
                    break;
                }
                case "rotate":
                case "heading":
                    if (!_airborne) { Refuse(id, "on_the_ground", "take off first"); return; }
                    if (!_hasTarget) _target = s.Position;
                    _heading = op == "rotate" ? _heading + (float)Num(h, "degrees", 0) : frame.HeadingDeg + (float)Num(h, "degrees", 0);
                    _hasTarget = true;
                    flight.Autopilot.GoTo(_target, _heading, _speed);
                    break;
                case "hover":
                    _waitUntil = Time.time + Mathf.Clamp((float)Num(h, "seconds", 1), 0f, 120f);
                    break;
                case "set_speed":
                    _speed = Mathf.Clamp((float)Num(h, "speed", 2), 0.2f, 8f);
                    Done(id);
                    return;
                case "velocity":
                {
                    // For control loops: a speed along the drone's own axes and a rate of turn, held for a second at most.
                    if (!_airborne) { Refuse(id, "on_the_ground", "take off first"); return; }
                    float a = FlightAssist.HeadingDeg(s) * Mathf.Deg2Rad;
                    double ahead = Num(h, "x", 0), right = Num(h, "y", 0);
                    var v = new Vec3((float)(Math.Sin(a) * ahead + Math.Cos(a) * right), (float)Num(h, "z", 0), (float)(Math.Cos(a) * ahead - Math.Sin(a) * right));
                    float limit = 8f, mag = v.Magnitude;
                    if (mag > limit) v = v * (limit / mag);
                    flight.Autopilot.SetVelocity(v, Mathf.Clamp((float)Num(h, "turn", 0), -180f, 180f));
                    _hasTarget = false;
                    Done(id);
                    return;
                }
                case "stop":
                    flight.Autopilot.Hold(s);
                    _target = s.Position;
                    _heading = FlightAssist.HeadingDeg(s);
                    _hasTarget = true;
                    Done(id);
                    return;
                case "telemetry":
                {
                    frame.ToLocal(s.Position.x, s.Position.y, s.Position.z, out float right, out float up, out float ahead);
                    float heading = Mathf.Repeat(FlightAssist.HeadingDeg(s) - frame.HeadingDeg, 360f);
                    Done(id, w => w.Key("x").Double(Math.Round(ahead, 2)).Key("y").Double(Math.Round(right, 2)).Key("z").Double(Math.Round(up, 2))
                        .Key("heading").Double(Math.Round(heading, 1)).Key("speed").Double(Math.Round(s.Velocity.Magnitude, 2))
                        .Key("battery").Double(Math.Round(flight.Battery * 100f, 1)).Key("flying").Bool(up > 0.15f), 7);
                    return;
                }
                case "camera":
                {
                    byte[] rows = Picture(vehicle, Str(h, "which") == "down");
                    Done(id, w => w.Key("width").Int(CameraWidth).Key("height").Int(CameraHeight), 2, rows);
                    return;
                }
                case "marker":
                {
                    // The marker reader of the down camera: the nearest marker in its picture, and what is written on
                    // it (which way and how far the next one is). It reads what a real reader would decode from the
                    // picture; the picture itself is not searched.
                    float up = s.Position.y - frame.Y, reach = Mathf.Max(0.6f, up * Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad) * 0.7f);
                    frame.ToLocal(s.Position.x, s.Position.y, s.Position.z, out float right, out _, out float ahead);
                    ActivityObject seen = null;
                    float nearest = reach;
                    foreach (ActivityObject o in runner.Activity.Setup.Objects)
                    {
                        if (o.Type != "marker" || o.Kind.Length == 0) continue;
                        float d = Mathf.Sqrt((float)((o.X - right) * (o.X - right) + (o.Z - ahead) * (o.Z - ahead)));
                        if (d >= nearest) continue;
                        nearest = d;
                        seen = o;
                    }
                    if (seen == null || up < 0.5f) Done(id, w => w.Key("found").Bool(false), 1);
                    else
                    {
                        string[] parts = seen.Kind.Split(';');
                        double next = parts.Length > 1 && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double a) ? a : 0;
                        double far = parts.Length > 2 && double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double b) ? b : 0;
                        Done(id, w => w.Key("found").Bool(true).Key("name").Str(parts[0]).Key("heading").Double(next).Key("distance").Double(far)
                            .Key("ahead").Double(Math.Round(seen.Z - ahead, 2)).Key("right").Double(Math.Round(seen.X - right, 2)), 6);
                    }
                    return;
                }
                case "led":
                {
                    // The signal light: red, green and blue from 0 to 255; all zero is off.
                    var colour = new Color(Mathf.Clamp01((float)Num(h, "r", 0) / 255f), Mathf.Clamp01((float)Num(h, "g", 0) / 255f), Mathf.Clamp01((float)Num(h, "b", 0) / 255f));
                    EduLed.On(vehicle.gameObject).Set(colour);
                    EduRecorder notes = vehicle.GetComponent<EduRecorder>();
                    if (notes != null)
                        notes.Event(EduLed.Note, Mathf.RoundToInt(colour.r * 255f) + ";" + Mathf.RoundToInt(colour.g * 255f) + ";" + Mathf.RoundToInt(colour.b * 255f));
                    Done(id);
                    return;
                }
                case "drop":
                {
                    EduPayload load = vehicle.GetComponent<EduPayload>();
                    bool let = load != null && load.enabled && load.Drop();
                    Done(id, w => w.Key("dropped").Bool(let), 1);
                    return;
                }
                case "range":
                {
                    // A range finder along one of the drone's own axes; what it cannot reach reads as its limit.
                    const float limit = 20f;
                    string way = Str(h, "direction");
                    Transform t = vehicle.transform;
                    Vector3 direction = way == "down" ? Vector3.down : way == "up" ? Vector3.up : way == "left" ? -t.right : way == "right" ? t.right : way == "back" ? -t.forward : t.forward;
                    if (way != "down" && way != "up") direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                    float reading = limit;
                    foreach (RaycastHit hit in Physics.RaycastAll(t.position, direction, limit, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        if (hit.collider.GetComponentInParent<QuadVehicle>() == null && hit.distance < reading) reading = hit.distance;
                    Done(id, w => w.Key("metres").Double(Math.Round(reading, 2)), 1);
                    return;
                }
                default:
                    Refuse(id, "unknown", "the drone does not know \"" + op + "\"");
                    return;
            }
            _waitingId = id;
            _waitingOp = op;
            _waitingSince = Time.time;
        }

        /// <summary>Looks whether the movement in hand is finished, and answers the program when it is.</summary>
        private void Wait()
        {
            long id = _waitingId;
            if (_waitingOp == "wait_start")
            {
                if (Flying(out _, out _, out _))
                {
                    _waitingId = -1;
                    Done(id);
                }
                else if (Time.unscaledTime - _waitingSince > 600f)
                {
                    _waitingId = -1;
                    Refuse(id, "timeout", "no flight was started");
                }
                return;
            }
            if (!Flying(out EduActivityRunner runner, out QuadVehicle vehicle, out EduFlight flight))
            {
                _waitingId = -1;
                Refuse(id, "ended", "the flight has ended");
                return;
            }
            QuadState s = vehicle.State;
            float waited = Time.time - _waitingSince;
            bool done;
            switch (_waitingOp)
            {
                case "land":
                    done = flight.Autopilot.Landed;
                    if (done)
                    {
                        flight.ArmRequested = false;
                        _airborne = false;
                        _hasTarget = false;
                    }
                    break;
                case "hover":
                    done = Time.time >= _waitUntil;
                    break;
                case "rotate":
                case "heading":
                    done = Mathf.Abs(Mathf.DeltaAngle(FlightAssist.HeadingDeg(s), _heading)) < 3f && waited > 0.3f;
                    break;
                default:
                    done = (s.Position - _target).Magnitude < 0.25f && s.Velocity.Magnitude < 0.35f && waited > 0.3f;
                    break;
            }
            if (done)
            {
                _waitingId = -1;
                Done(id);
            }
            else if (waited > 90f)
            {
                _waitingId = -1;
                Refuse(id, "timeout", "the drone did not get there in a minute and a half");
            }
        }
    }
}
