using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using Ushqyr.Core;
using Ushqyr.Flight;
using Ushqyr.Garage;
using Ushqyr.Vehicle;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// A match of drone soccer on the field (EDU_PLAN §6): while a soccer activity is flown this builds the arena by
    /// the rules file (cage, rings, lines), puts the pilot's ball and the computer's balls on their start areas, runs
    /// the match (<see cref="SoccerMatch"/>) from what the balls do, and shows the score.
    /// <para>The field's own frame: x across, y up, z along the field from its centre; team 0 (red, the pilot's)
    /// defends the ring at −z and starts there. Every ball is simulated on this PC; two balls that meet bounce once
    /// and not again until they have parted (D20).</para>
    /// </summary>
    public sealed partial class EduSoccer : MonoBehaviour
    {
        public static readonly Color Red = new Color(1f, 0.16f, 0.10f), Blue = new Color(0.15f, 0.45f, 1f);
        private static readonly Color[] PlayerLights = { new Color(0.2f, 1f, 0.3f), new Color(1f, 0.9f, 0.2f), Color.white, new Color(1f, 0.3f, 1f), new Color(0.3f, 1f, 1f) };
        private const string RulesPath = "Edu/Rules/soccer_f9a.json";
        /// <summary>How long a player who is not the Striker may be in its own ring, unpressed, before that is "staying to defend".</summary>
        private const float StayInRing = 2.5f;
        private const float Bounce = 0.6f, DownAfter = 10f;

        private static EduSoccer _instance;
        private static SoccerRules _rules;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("Soccer");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<EduSoccer>();
        }

        public static EduSoccer Instance => _instance;

        /// <summary>The pilot's own ball is flown by the computer too (for trials, and for a seat nobody sits at).</summary>
        public static bool Autoplay;

        /// <summary>What carries a match between PCs. The game's network code gives one; alone there is none.</summary>
        public interface IWire
        {
            /// <summary>This PC runs the clock and decides goals and fouls.</summary>
            bool Host { get; }
            /// <summary>The network's own clock, the same on every PC (seconds).</summary>
            double Now { get; }
            void ToHost(byte kind, byte[] data, bool reliable);
            void ToAll(byte kind, byte[] data, bool reliable);
        }

        public const byte MsgBall = 1, MsgBalls = 2, MsgMatch = 3;

        /// <summary>
        /// A match between PCs: set before the activity is opened, cleared when it ends. <see cref="MyPlayer"/> is this
        /// PC's player (0, 2, 4… are red, 1, 3, 5… blue) and <see cref="Humans"/> the players flown by people; the rest
        /// are flown by the host's computer.
        /// </summary>
        public static IWire Wire;
        public static int MyPlayer;
        public static HashSet<int> Humans = new HashSet<int>();
        /// <summary>Every contact of this PC's own ball with another, for the test that two PCs agree: written when set.</summary>
        public static Action<string> ContactLog;

        /// <summary>The rules file that comes with the simulator.</summary>
        public static SoccerRules Rules => _rules ??= SoccerRules.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, RulesPath)));

        private sealed class Ball
        {
            public SoccerPlayer Player;
            public bool Mine;
            public QuadState State;
            public CollisionHook Hook;
            public AssistState Assist;
            public float Accumulator;
            public Transform Visual;
            public Transform[] Props = new Transform[0];
            public Vector3 Place;            // where it stands when the balls are put down (the field's frame)
            public bool Held = true;
            public float OnFloorFor, InOwnRingFor, StepFor;
            public bool Pressed;             // a ball of the other team is against it
            public bool LeftGround, Moved;
            public int Step;                 // the computer Striker's place in its round
            public readonly SoccerGoalWatch[] Watch = new SoccerGoalWatch[2];
            public Vector3 Position, Velocity; // in the world, as of this frame
            // A ball flown on another PC: the last that was heard of it. It is shown where it would be by now.
            public bool Remote, NetArmed;
            public Vector3 NetPosition, NetVelocity;
            public Quaternion NetRotation = Quaternion.identity;
            public float NetAt = -1f;
        }

        private IWire _wire;
        private bool _decides = true, _wasPaused;
        private float _nextBalls, _nextMatch, _nextMine;
        private int _eventsSent, _shooterSeen = -1, _keeperSeen = -1;
        private SoccerPhase _phaseSent = (SoccerPhase)255;
        private readonly List<string> _contacts = new List<string>();

        private EduActivityRunner _for;
        private SoccerMatch _match;
        private SoccerClass _k;
        private Transform _field;
        private readonly List<Ball> _balls = new List<Ball>();
        private readonly HashSet<int> _touching = new HashSet<int>();
        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();
        private QuadProfile _profile;
        private AssistSettings _assist;
        private CollisionSettings _collision;
        private System.Random _random;
        private SoccerPhase _phase;
        private bool _placed;
        private float _wait, _breakSeconds, _botSpeed, _messageUntil;
        private int _eventsSeen, _myTeam;
        private Canvas _canvas;
        private TextMeshProUGUI _score, _clock, _sets, _message, _role;

        /// <summary>The match that is on; null when none is.</summary>
        public SoccerMatch Match => _match;
        /// <summary>Where a player's ball is, in the field's frame (for tests and for the referee's views).</summary>
        public Vector3 BallAt(int player) => player >= 0 && player < _balls.Count && _field != null ? _field.InverseTransformPoint(_balls[player].Position) : Vector3.zero;

        private void Update()
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            bool wanted = runner != null && runner.Activity.Type == SoccerActivities.Type && runner.State == EduActivityRunner.Phase.Flying && runner.Vehicle != null;
            if (!wanted)
            {
                if (_for != null) End();
                return;
            }
            if (_for != runner)
            {
                End();
                try { Begin(runner); }
                catch (Exception e)
                {
                    Debug.LogError("[Soccer] the match could not be set up: " + e);
                    End();
                    runner.Finish("error");
                    return;
                }
            }
            Step(Time.deltaTime);
        }

        private void OnDestroy()
        {
            End();
            if (_instance == this) _instance = null;
        }

        // ------------------------------------------------------------ setting up

        private void Begin(EduActivityRunner runner)
        {
            _for = runner;
            Dictionary<string, object> config = Json.Obj(runner.Activity.Raw, "soccer") ?? new Dictionary<string, object>();
            string classId = Json.Str(config, "class", "f9a-a");
            int perTeam = Mathf.Clamp((int)Json.Num(config, "per_team", 3), 1, Rules.MaxPlayers);
            _breakSeconds = (float)Json.Num(config, "break_seconds", Rules.BreakSeconds);
            _botSpeed = (float)Json.Num(config, "bot_speed", 3);
            _match = new SoccerMatch(Rules, classId, perTeam, Json.Str(config, "tie_break", "none"), RefereeLevel);
            _k = _match.Class;
            _wire = Wire;
            _decides = _wire == null || _wire.Host;
            // A host that only referees has no ball: every ball is somebody else's or the computer's.
            int me = _wire != null ? (RefereeOnly && _decides ? -1 : Mathf.Clamp(MyPlayer, 0, perTeam * 2 - 1)) : 0;
            _myTeam = me < 0 ? -1 : me % 2;
            _eventsSent = 0;
            _phaseSent = (SoccerPhase)255;
            _wasPaused = false;
            _shooterSeen = _keeperSeen = -1;
            _random = new System.Random(runner.Activity.Id.GetHashCode() ^ Environment.TickCount);

            QuadVehicle vehicle = runner.Vehicle;
            bool big = classId == "f9a-a";
            _profile = big ? EduDrones.Ball40 : EduDrones.Ball20;
            _assist = AssistTuning.For(_profile, vehicle.Gravity);
            _collision = vehicle.Collision;

            // The field lies ahead of the activity's start, clear of whatever the place has there (a launch pad), on
            // the ground as it is at the field's middle.
            FlightFrame frame = runner.Frame;
            Quaternion turn = Quaternion.Euler(0f, frame.HeadingDeg, 0f);
            if (!FindRoom(new Vector3(frame.X, frame.Y, frame.Z), turn, out Vector3 centre, out Quaternion facing))
                throw new InvalidOperationException("this place has no clear, level ground for a field of " + _k.Length + " by " + _k.Width + " m");
            _field = new GameObject("Soccer field").transform;
            _made.Add(_field.gameObject);
            _field.SetPositionAndRotation(centre, facing);
            int solid = 0;
            for (int i = 0; i < 32; i++)
                if ((_collision.TrackGeometry.value & (1 << i)) != 0) { solid = i; break; }
            BuildArena(solid);

            for (int i = 0; i < perTeam; i++)
                for (int team = 0; team < 2; team++)
                {
                    SoccerPlayer p = _match.AddPlayer(team, (team == 0 ? "R" : "B") + (i + 1).ToString(CultureInfo.InvariantCulture));
                    var ball = new Ball { Player = p, Mine = p.Id == me, Place = StartPlace(team, i, perTeam) };
                    // Flown on another PC: a person's ball that is not this PC's, and on a PC that only follows, the computer's too.
                    ball.Remote = !ball.Mine && _wire != null && (Humans.Contains(p.Id) || !_decides);
                    ball.Watch[0] = new SoccerGoalWatch(_k, _k.BallRadius, false); // the ring red defends, at −z
                    ball.Watch[1] = new SoccerGoalWatch(_k, _k.BallRadius, true);
                    _balls.Add(ball);
                    if (!ball.Mine) MakeBot(ball, big);
                    if (ball.Remote) { ball.NetPosition = ball.Position; ball.NetRotation = _field.rotation * Quaternion.Euler(0f, team == 0 ? 0f : 180f, 0f); }
                }
            PaintLights();
            EduFlight flight = vehicle.GetComponent<EduFlight>();
            if (flight != null) flight.PilotPresent = true;
            // Drone soccer is flown by sight from the players' area: outside the cage, behind the team's own baseline.
            var views = FindAnyObjectByType<Ushqyr.Cameras.ViewModeManager>();
            if (views != null && views.LosStand != null && me >= 0)
            {
                float behind = (_myTeam == 0 ? -1f : 1f) * ((float)_k.Length / 2f + 1.6f);
                views.LosStand.SetPositionAndRotation(World(new Vector3(0f, 0f, behind)), _field.rotation * Quaternion.Euler(0f, _myTeam == 0 ? 0f : 180f, 0f));
            }
            BuildHud();
            BuildReferee();
            if (me < 0) vehicle.HoldAtSpawn = true;
            _phase = SoccerPhase.Idle;
            _placed = false;
            _wait = 2.5f;
            _eventsSeen = 0;
        }

        private void End()
        {
            if (_for != null && _for.Vehicle != null) _for.Vehicle.HoldAtSpawn = _for.State != EduActivityRunner.Phase.Flying;
            foreach (UnityEngine.Object o in _made) if (o != null) Destroy(o);
            _made.Clear();
            _balls.Clear();
            _touching.Clear();
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = null;
            EndReferee();
            _field = null;
            _match = null;
            _for = null;
            _wire = null;
        }

        // ------------------------------------------------------------ between PCs

        private static void Put(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        private static Vector3 Take(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        private void PutBall(BinaryWriter w, Ball b)
        {
            w.Write((byte)b.Player.Id);
            bool armed;
            Quaternion q;
            Vector3 position = b.Position, velocity = b.Velocity;
            if (b.Mine) { armed = _for.Vehicle.State.Armed; q = CollisionHook.ToUnity(_for.Vehicle.State.Orientation); }
            else if (b.Remote) { armed = b.NetArmed; q = b.NetRotation; position = b.NetPosition; velocity = b.NetVelocity; }
            else { armed = b.State.Armed; q = CollisionHook.ToUnity(b.State.Orientation); }
            Put(w, position);
            Put(w, velocity);
            w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w);
            w.Write(armed);
        }

        private void TakeBall(BinaryReader r, bool fromOwner, int onlyFrom = -1)
        {
            int id = r.ReadByte();
            Vector3 position = Take(r), velocity = Take(r);
            var q = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            bool armed = r.ReadBoolean();
            if (id >= _balls.Count) return;
            Ball b = _balls[id];
            if (!b.Remote) return; // this PC flies it itself
            b.NetPosition = position;
            b.NetVelocity = velocity;
            b.NetRotation = q;
            b.NetArmed = armed;
            b.NetAt = Time.unscaledTime;
        }

        /// <summary>A message of the match from another PC (the game's network code calls this).</summary>
        public void Receive(byte kind, byte[] data)
        {
            if (_match == null || _wire == null || data == null) return;
            try
            {
                using (var r = new BinaryReader(new MemoryStream(data)))
                {
                    switch (kind)
                    {
                        case MsgBall:
                            if (_decides) TakeBall(r, true);
                            break;
                        case MsgBalls:
                            if (_decides) break;
                            for (int n = r.ReadByte(); n > 0; n--) TakeBall(r, false);
                            break;
                        case MsgMatch:
                            if (_decides) break;
                            _shooterSeen = r.ReadSByte();
                            _keeperSeen = r.ReadSByte();
                            _match.Apply(r.ReadBytes(data.Length - 2));
                            break;
                    }
                }
            }
            catch (EndOfStreamException) { /* a message cut short: the next one is whole */ }
        }

        private void Send()
        {
            if (_wire == null) return;
            float now = Time.unscaledTime;
            if (!_decides)
            {
                // This PC's own ball, to the host, ninety times a second at most.
                if (now < _nextMine) return;
                _nextMine = now + 1f / 90f;
                using (var m = new MemoryStream())
                using (var w = new BinaryWriter(m))
                {
                    foreach (Ball b in _balls) if (b.Mine) PutBall(w, b);
                    _wire.ToHost(MsgBall, m.ToArray(), false);
                }
                return;
            }
            if (now >= _nextBalls)
            {
                _nextBalls = now + 1f / 60f;
                using (var m = new MemoryStream())
                using (var w = new BinaryWriter(m))
                {
                    w.Write((byte)_balls.Count);
                    foreach (Ball b in _balls) PutBall(w, b);
                    _wire.ToAll(MsgBalls, m.ToArray(), false);
                }
            }
            // The match: at once when something happened, and a few times a second for the clocks.
            bool news = _match.Events.Count != _eventsSent || _match.Phase != _phaseSent;
            if (!news && now < _nextMatch) return;
            _nextMatch = now + 0.25f;
            using (var m = new MemoryStream())
            using (var w = new BinaryWriter(m))
            {
                w.Write((sbyte)(_shooter != null ? _shooter.Player.Id : -1));
                w.Write((sbyte)(_keeper != null ? _keeper.Player.Id : -1));
                w.Write(_match.Snapshot(_eventsSent));
                _wire.ToAll(MsgMatch, m.ToArray(), true);
            }
            _eventsSent = _match.Events.Count;
            _phaseSent = _match.Phase;
        }

        /// <summary>
        /// Looks for the nearest place to the start where the whole cage stands on level ground with nothing inside
        /// it: ahead of the start first, then round about, lengthways or across.
        /// </summary>
        private bool FindRoom(Vector3 start, Quaternion turn, out Vector3 centre, out Quaternion facing)
        {
            float length = (float)_k.Length, width = (float)_k.Width, height = (float)_k.Cage;
            LayerMask solid = _collision.TrackGeometry;
            var half = new Vector3(width / 2f + 0.35f, height / 2f - 0.2f, length / 2f + 0.35f);
            float best = float.MaxValue;
            centre = start;
            facing = turn;
            bool found = false;
            for (int quarter = 0; quarter < 2; quarter++)
            {
                Quaternion q = turn * Quaternion.Euler(0f, quarter * 90f, 0f);
                for (float ahead = -40f; ahead <= 40f; ahead += 1f)
                    for (float across = -40f; across <= 40f; across += 1f)
                    {
                        // A little is added for a field that is not straight ahead, so the plain choice wins a tie.
                        float cost = new Vector2(across, ahead - (length / 2f + 4f)).magnitude + quarter * 3f;
                        if (cost >= best) continue;
                        Vector3 at = start + turn * new Vector3(across, 0f, ahead);
                        if (!Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 20f, solid, QueryTriggerInteraction.Ignore)) continue;
                        at.y = hit.point.y;
                        // Level: the four corners and the middles of the long sides lie within 8 cm of the centre.
                        bool level = true;
                        foreach (Vector3 corner in new[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f) })
                        {
                            Vector3 c = at + q * new Vector3(corner.x * width / 2f, 1.5f, corner.z * length / 2f);
                            if (!Physics.Raycast(c, Vector3.down, out RaycastHit under, 3f, solid, QueryTriggerInteraction.Ignore) || Mathf.Abs(under.point.y - at.y) > 0.08f) { level = false; break; }
                        }
                        if (!level) continue;
                        if (Physics.CheckBox(at + Vector3.up * (height / 2f + 0.25f), half, q, solid, QueryTriggerInteraction.Ignore)) continue;
                        best = cost;
                        centre = at;
                        facing = q;
                        found = true;
                    }
            }
            return found;
        }

        /// <summary>Where a player's ball stands at a start, in the field's frame: rows of three at the middle of its baseline.</summary>
        private Vector3 StartPlace(int team, int index, int perTeam)
        {
            float gap = (float)_k.Ball + 0.2f, side = team == 0 ? -1f : 1f;
            int row = index / 3, inRow = Mathf.Min(3, perTeam - row * 3), column = index % 3;
            float x = (column - (inRow - 1) * 0.5f) * gap;
            float z = side * ((float)(_k.Length / 2 - _k.BallRadius) - 0.35f - row * gap);
            return new Vector3(x * -side, (float)_k.BallRadius + 0.03f, z);
        }

        private Transform Shape(PrimitiveType type, string name, Vector3 position, Vector3 size, Color color, bool solid, int layer, Vector3 euler = default)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Transform t = go.transform;
            t.SetParent(_field, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            t.localScale = type == PrimitiveType.Cylinder ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
            Collider collider = go.GetComponent<Collider>();
            if (!solid) Destroy(collider);
            else go.layer = layer;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = Paint(color);
            return t;
        }

        private readonly Dictionary<Color, Material> _paints = new Dictionary<Color, Material>();

        private Material Paint(Color color)
        {
            if (_paints.TryGetValue(color, out Material m) && m != null) return m;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            m = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            if (color.a < 0.99f)
            {
                // See-through: the net of the cage.
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            m.SetColor("_BaseColor", color);
            m.color = color;
            _paints[color] = m;
            _made.Add(m);
            return m;
        }

        private void BuildArena(int solid)
        {
            float length = (float)_k.Length, width = (float)_k.Width, height = (float)_k.Cage;
            var line = new Color(0.95f, 0.95f, 0.95f);
            var post = new Color(0.25f, 0.27f, 0.3f);
            var net = new Color(0.85f, 0.9f, 1f, 0.07f);
            const float mark = 0.05f, lift = 0.012f;

            // Markings: the outline, the centre line, the centre point, the two start areas (F9A.2.2).
            Shape(PrimitiveType.Cube, "Mat", new Vector3(0f, 0.004f, 0f), new Vector3(width, 0.008f, length), new Color(0.13f, 0.15f, 0.18f), false, 0);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(PrimitiveType.Cube, "Side line", new Vector3(s * width / 2, lift, 0f), new Vector3(mark, 0.004f, length), line, false, 0);
                Shape(PrimitiveType.Cube, "Baseline", new Vector3(0f, lift, s * length / 2), new Vector3(width, 0.004f, mark), s < 0 ? Red : Blue, false, 0);
                float areaWidth = Mathf.Max((float)_k.StartWidth, 3f * ((float)_k.Ball + 0.2f)), areaLength = (float)_k.Ball + 0.7f;
                Shape(PrimitiveType.Cube, "Start area", new Vector3(0f, lift, s * (length / 2 - areaLength)), new Vector3(areaWidth, 0.004f, mark), line, false, 0);
                foreach (float e in new[] { -1f, 1f })
                    Shape(PrimitiveType.Cube, "Start area", new Vector3(e * areaWidth / 2, lift, s * (length / 2 - areaLength / 2)), new Vector3(mark, 0.004f, areaLength), line, false, 0);
            }
            Shape(PrimitiveType.Cube, "Centre line", new Vector3(0f, lift, 0f), new Vector3(width, 0.004f, mark), line, false, 0);
            Shape(PrimitiveType.Cylinder, "Centre point", new Vector3(0f, lift, 0f), new Vector3(0.3f, 0.004f, 0.3f), line, false, 0);

            // The cage: solid walls and a ceiling just outside the flying zone, seen as a faint net on a frame.
            const float wall = 0.3f;
            Shape(PrimitiveType.Cube, "Ceiling", new Vector3(0f, height + wall / 2, 0f), new Vector3(width + 2 * wall, wall, length + 2 * wall), net, true, solid);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(PrimitiveType.Cube, "Side net", new Vector3(s * (width / 2 + wall / 2), height / 2, 0f), new Vector3(wall, height, length + 2 * wall), net, true, solid);
                Shape(PrimitiveType.Cube, "End net", new Vector3(0f, height / 2, s * (length / 2 + wall / 2)), new Vector3(width + 2 * wall, height, wall), net, true, solid);
                foreach (float e in new[] { -1f, 1f })
                {
                    Shape(PrimitiveType.Cube, "Post", new Vector3(e * width / 2, height / 2, s * length / 2), new Vector3(0.08f, height, 0.08f), post, false, 0);
                    Shape(PrimitiveType.Cube, "Top rail", new Vector3(e * width / 2, height, 0f), new Vector3(0.06f, 0.06f, length), post, false, 0);
                }
                Shape(PrimitiveType.Cube, "Top rail", new Vector3(0f, height, s * length / 2), new Vector3(width, 0.06f, 0.06f), post, false, 0);
                // A net that can be seen: thin cords every metre on the long sides and the ends.
                for (float y = 1f; y < height - 0.01f; y += 1f)
                {
                    Shape(PrimitiveType.Cube, "Cord", new Vector3(s * width / 2, y, 0f), new Vector3(0.012f, 0.012f, length), new Color(1f, 1f, 1f, 0.25f), false, 0);
                    Shape(PrimitiveType.Cube, "Cord", new Vector3(0f, y, s * length / 2), new Vector3(width, 0.012f, 0.012f), new Color(1f, 1f, 1f, 0.25f), false, 0);
                }
            }

            // The rings hang from the ceiling, facing the centre (F9A.3.2). Each is the colour of the team that defends it.
            for (int team = 0; team < 2; team++)
            {
                float z = (team == 0 ? -1f : 1f) * (float)_k.RingZ, y = (float)_k.RingHeight;
                float major = (float)(_k.RingOuter + _k.RingInner) / 4f, tube = (float)(_k.RingOuter - _k.RingInner) / 4f;
                var ring = new GameObject("Ring " + (team == 0 ? "red" : "blue")) { layer = solid };
                ring.transform.SetParent(_field, false);
                ring.transform.localPosition = new Vector3(0f, y, z);
                Mesh mesh = Torus(major, tube, (float)_k.RingThickness / 2f);
                _made.Add(mesh);
                ring.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = ring.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Paint(team == 0 ? Red : Blue);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.AddComponent<MeshCollider>().sharedMesh = mesh;
                float top = y + (float)_k.RingOuter / 2f;
                Shape(PrimitiveType.Cube, "Hanger", new Vector3(0f, (top + height) / 2f, z), new Vector3(0.04f, height - top, 0.04f), post, false, 0);
            }
        }

        /// <summary>A ring about the z axis: its middle circle, half its width across and half its depth along the axis.</summary>
        private static Mesh Torus(float major, float across, float along)
        {
            const int around = 40, section = 14;
            var vertices = new Vector3[around * section];
            var triangles = new int[around * section * 6];
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j < section; j++)
                {
                    float b = j * Mathf.PI * 2f / section;
                    vertices[i * section + j] = radial * (major + across * Mathf.Cos(b)) + Vector3.forward * (along * Mathf.Sin(b));
                    int i2 = (i + 1) % around, j2 = (j + 1) % section, t = (i * section + j) * 6;
                    triangles[t] = i * section + j; triangles[t + 1] = i2 * section + j; triangles[t + 2] = i * section + j2;
                    triangles[t + 3] = i * section + j2; triangles[t + 4] = i2 * section + j; triangles[t + 5] = i2 * section + j2;
                }
            }
            var mesh = new Mesh { name = "Goal ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void MakeBot(Ball ball, bool big)
        {
            var holder = new GameObject("Ball " + ball.Player.Name);
            _made.Add(holder);
            ball.Visual = holder.transform;
            if (EduDroneModel.Materials != null)
            {
                EduDroneModel.Result model = EduDroneModel.Build(big ? EduDroneKind.Ball40 : EduDroneKind.Ball20, EduDroneModel.Materials, holder.transform);
                ball.Props = model.Props;
            }
            else Shape(PrimitiveType.Sphere, "Ball", Vector3.zero, Vector3.one * (float)_k.Ball, new Color(0.8f, 0.8f, 0.85f, 0.5f), false, 0).SetParent(holder.transform, false);
            PutDown(ball, ball.Place);
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");

        private static void Light(Transform root, string name, Color colour)
        {
            if (root == null) return;
            var block = new MaterialPropertyBlock();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != name) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                {
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, colour);
                    block.SetColor(EmissionId, colour * 2f);
                    r.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>The team's colour on the strip; at the back the player's own colour, and on the Striker the other team's (F9A.1.5).</summary>
        private void PaintLights()
        {
            foreach (Ball b in _balls)
            {
                Transform root = b.Mine ? _for.Vehicle.transform : b.Visual;
                Color team = b.Player.Team == 0 ? Red : Blue, other = b.Player.Team == 0 ? Blue : Red;
                Light(root, "Team lights", team);
                Light(root, "Rear light", b.Player.Striker ? other : PlayerLights[(b.Player.Id / 2) % PlayerLights.Length]);
            }
        }

        // ------------------------------------------------------------ the balls

        private Vector3 World(Vector3 inField) => _field.TransformPoint(inField);

        /// <summary>Stands a ball on the floor at a place of the field, facing the other team's ring.</summary>
        private void PutDown(Ball ball, Vector3 place)
        {
            ball.Place = place;
            ball.Held = true;
            ball.OnFloorFor = 0f;
            ball.LeftGround = ball.Moved = false;
            ball.Step = 0;
            ball.Assist = default;
            Quaternion facing = _field.rotation * Quaternion.Euler(0f, ball.Player.Team == 0 ? 0f : 180f, 0f);
            Vector3 at = World(place);
            foreach (SoccerGoalWatch w in ball.Watch) w.Reset();
            if (ball.Mine)
            {
                QuadVehicle vehicle = _for.Vehicle;
                Transform spawn = vehicle.SpawnPoint;
                if (spawn != null) spawn.SetPositionAndRotation(at, facing);
                vehicle.HoldAtSpawn = true;
                vehicle.Respawn();
            }
            else
            {
                ball.State = QuadState.AtRest(CollisionHook.FromUnity(at), CollisionHook.FromUnity(facing));
                ball.Hook = new CollisionHook { Settings = _collision };
                ball.Hook.PrevPosition = ball.State.Position;
                ball.Hook.PrevOrientation = ball.State.Orientation;
                ball.Accumulator = 0f;
            }
            ball.Position = at;
            ball.Velocity = Vector3.zero;
        }

        private void PutAllDown()
        {
            for (int i = 0; i < _balls.Count; i++) PutDown(_balls[i], StartPlace(_balls[i].Player.Team, i / 2, _match.PerTeam));
            _touching.Clear();
        }

        private bool Plays(Ball b)
        {
            if (!b.Player.Active) return false;
            if (_match.Phase == SoccerPhase.Playing) return true;
            if (_match.Phase != SoccerPhase.Penalty) return false;
            return b == _shooter || b == _keeper;
        }

        private Ball _shooter, _keeper;

        private void Release(Ball b)
        {
            b.Held = false;
            if (b.Mine) _for.Vehicle.HoldAtSpawn = false;
        }

        /// <summary>Where the computer wants a ball to go next (the field's frame), and how fast.</summary>
        private Vector3 Aim(Ball b, out float speed)
        {
            SoccerPlayer p = b.Player;
            float side = p.Team == 0 ? 1f : -1f;          // towards the other team's ring
            float ringZ = (float)_k.RingZ, ringY = (float)_k.RingHeight, r = (float)_k.BallRadius;
            Vector3 here = _field.InverseTransformPoint(b.Position);
            speed = _botSpeed;
            var home = new Vector3(b.Place.x, ringY * 0.8f, -side * (float)_k.Length * 0.22f);
            if (p.Striker)
            {
                float beside = (float)_k.RingOuter / 2f + r + 0.6f;
                if (_match.MustReturn(p) && b.Step == 0) return home;
                switch (b.Step)
                {
                    case 0: // line up in front of the ring
                    {
                        var front = new Vector3(0f, ringY, side * (ringZ - 1.4f - r));
                        if ((here - front).magnitude < 0.25f && b.Velocity.magnitude < 1.2f) b.Step = 1;
                        return front;
                    }
                    case 1: // straight through
                        speed = Mathf.Min(_botSpeed, 1.8f);
                        b.StepFor += Time.deltaTime;
                        if (side * here.z > ringZ + (float)_k.RingThickness / 2f + r + 0.25f) b.Step = 2;
                        else if (b.StepFor > 6f) b.Step = 0;
                        if (b.Step != 1) b.StepFor = 0f;
                        return new Vector3(0f, ringY, side * (ringZ + 1.0f + r));
                    case 2: // out to the side behind the ring
                    {
                        var out_ = new Vector3(beside, ringY, side * (ringZ + 0.9f));
                        if ((here - out_).magnitude < 0.35f) b.Step = 3;
                        return out_;
                    }
                    case 3: // past the ring on its outside
                    {
                        var past = new Vector3(beside, ringY, side * (ringZ - 1.2f));
                        if ((here - past).magnitude < 0.4f) b.Step = 4;
                        return past;
                    }
                    default: // home, then again
                        if (side * here.z < -0.3f) b.Step = 0;
                        return home;
                }
            }
            // A defender stays between its own ring and the other team's Striker, never inside the ring.
            SoccerPlayer threat = _match.StrikerOf(1 - p.Team);
            Vector3 ring = new Vector3(0f, ringY, -side * ringZ), from = ring + new Vector3(0f, 0f, side * 3f);
            // Pushed into its own ring or behind it: out to the side first (never back through the ring), then forward.
            float behind = -side * here.z - ringZ, clear = (float)_k.RingOuter / 2f + r + 0.45f;
            if (behind > -((float)_k.RingThickness / 2f + r))
            {
                float sideways = here.x >= 0f ? clear : -clear;
                if (b.Watch[p.Team].InRing && behind < 0f) return new Vector3(here.x, ringY, -side * (ringZ - 1.5f)); // in from the front: straight back out
                return Mathf.Abs(here.x) < clear - 0.15f ? new Vector3(sideways, ringY, here.z) : new Vector3(sideways, ringY, -side * (ringZ - 1.5f));
            }
            if (threat != null && threat.Active) from = _field.InverseTransformPoint(_balls[threat.Id].Position);
            Vector3 way = from - ring;
            way.z = side * Mathf.Max(0.3f, side * way.z);
            // The first of them close in front of the opening, the next ones further out.
            Vector3 guard = ring + way.normalized * (0.8f + 0.7f * (Mathf.Max(0, p.Id / 2 - 1) % 3));
            guard.z = -side * Mathf.Min(ringZ - (float)_k.RingThickness / 2f - r - 0.35f, -side * guard.z);
            guard.y = Mathf.Clamp(guard.y, r + 0.4f, (float)_k.Cage - r - 0.4f);
            guard.x = Mathf.Clamp(guard.x, -(float)_k.Width / 2f + r + 0.3f, (float)_k.Width / 2f - r - 0.3f);
            return guard;
        }

        private void Step(float dt)
        {
            QuadVehicle vehicle = _for.Vehicle;
            EduFlight flight = vehicle.GetComponent<EduFlight>();
            ref readonly PhysicsSettings env = ref vehicle.Environment;

            // 1. The match's own state: put the balls down, arm, take penalty shots.
            Flow(dt);
            if (_match == null) return;

            // 2. The balls fly.
            foreach (Ball b in _balls)
            {
                if (b.Mine)
                {
                    b.Position = CollisionHook.ToUnity(vehicle.State.Position);
                    b.Velocity = CollisionHook.ToUnity(vehicle.State.Velocity);
                    TurnOver(b, vehicle);
                    if (Autoplay)
                    {
                        // With the assists off (as the rules ask) the flight layer is asleep; the computer needs it.
                        if (flight == null) flight = vehicle.gameObject.AddComponent<EduFlight>();
                        if (!flight.enabled)
                        {
                            flight.enabled = true;
                            flight.PilotAssist = AssistMode.Off;
                        }
                        bool plays = !b.Held && Plays(b);
                        flight.PilotPresent = false;
                        flight.ArmRequested = plays;
                        if (plays)
                        {
                            // Off the floor first, as a program does it; then to where the computer wants the ball.
                            float up = _field.InverseTransformPoint(b.Position).y - (float)_k.BallRadius;
                            Vector3 aim = World(Aim(b, out float mySpeed));
                            if (up > 0.5f) flight.Autopilot.GoTo(CollisionHook.FromUnity(aim), float.NaN, mySpeed);
                            else if (flight.Autopilot.Mode != GuidedMode.Takeoff) flight.Autopilot.Takeoff(vehicle.State, 1.5f, _field.position.y);
                        }
                        else if (flight.Autopilot.Mode != GuidedMode.Manual) flight.Autopilot.Manual();
                    }
                    continue;
                }
                if (b.Remote)
                {
                    // Shown where it would be by now (D20): the last place heard, moved on by the last speed.
                    float age = b.NetAt < 0f ? 0f : Mathf.Min(Time.unscaledTime - b.NetAt, 0.25f);
                    b.Position = b.NetPosition + b.NetVelocity * age;
                    b.Velocity = b.NetVelocity;
                    if (b.Visual != null)
                    {
                        b.Visual.SetPositionAndRotation(b.Position, b.NetRotation);
                        if (b.NetArmed)
                            foreach (Transform prop in b.Props) if (prop != null) prop.Rotate(0f, 2400f * dt, 0f, Space.Self);
                    }
                    continue;
                }
                if (b.Held || _frozen || dt <= 0f)
                {
                    if (b.Held) b.Velocity = Vector3.zero;
                }
                else
                {
                    PilotInput sticks;
                    if (Plays(b))
                    {
                        Vector3 aim = World(Aim(b, out float speed));
                        sticks = FlightAssist.GoTo(ref b.Assist, b.State, CollisionHook.FromUnity(aim), float.NaN, speed, _profile, _assist, env, dt);
                        sticks.Arm = true;
                    }
                    else sticks = default; // motors off: it stands, or comes down
                    QuadSimulator.Advance(ref b.State, sticks, _profile, env, ref b.Accumulator, dt, ref b.Hook);
                    b.Position = CollisionHook.ToUnity(b.State.Position);
                    b.Velocity = CollisionHook.ToUnity(b.State.Velocity);
                }
                if (b.Visual != null)
                {
                    b.Visual.SetPositionAndRotation(b.Position, CollisionHook.ToUnity(b.State.Orientation));
                    if (b.State.Armed)
                        foreach (Transform prop in b.Props) if (prop != null) prop.Rotate(0f, 2400f * dt, 0f, Space.Self);
                }
            }

            // 3. Two balls that meet bounce once, and not again until they have parted.
            float reach = (float)_k.Ball;
            foreach (Ball b in _balls) b.Pressed = false;
            for (int i = 0; i < _balls.Count; i++)
                for (int j = i + 1; j < _balls.Count; j++)
                {
                    Ball a = _balls[i], c = _balls[j];
                    int pair = i * 64 + j;
                    Vector3 between = c.Position - a.Position;
                    float distance = between.magnitude;
                    if (a.Player.Team != c.Player.Team && distance < reach * 1.3f) a.Pressed = c.Pressed = true;
                    if (distance > reach * 1.04f)
                    {
                        _touching.Remove(pair);
                        continue;
                    }
                    if (distance > reach || distance < 1e-4f) continue;
                    Vector3 n = between / distance;
                    float closing = Vector3.Dot(a.Velocity - c.Velocity, n);
                    if (closing <= 0f || _touching.Contains(pair)) continue;
                    _touching.Add(pair);
                    // Equal balls: each takes half of the change. A ball that is held is a wall to the other. A ball
                    // flown on another PC takes its own half there; here it is only met.
                    bool aFree = !a.Held && !a.Remote, cFree = !c.Held && !c.Remote;
                    if (!aFree && !cFree) continue;
                    bool both = (aFree || a.Remote) && (cFree || c.Remote);
                    Vector3 change = n * ((1f + Bounce) * closing * (both ? 0.5f : 1f));
                    if (aFree) Push(a, -change);
                    if (cFree) Push(c, change);
                    if (ContactLog != null && _wire != null && (a.Mine || c.Mine))
                    {
                        Ball mine = a.Mine ? a : c, other = a.Mine ? c : a;
                        _contacts.Add(mine.Player.Id + ";" + other.Player.Id + ";" + _wire.Now.ToString("0.0000", CultureInfo.InvariantCulture));
                    }
                }

            // 4. What the match is told: rings, halves, early starts, balls that are down.
            float floor = (float)_k.BallRadius;
            foreach (Ball b in _balls)
            {
                SoccerPlayer p = b.Player;
                Vector3 at = _field.InverseTransformPoint(b.Position);
                float above = at.y - floor;
                if (!_decides) continue; // the host alone tells the match what happened
                if (_match.Phase == SoccerPhase.Arming && (!b.Held || b.Remote))
                {
                    if (!b.LeftGround && above > 0.12f)
                    {
                        b.LeftGround = true;
                        _match.LiftedOff(p.Id);
                    }
                    else if (!b.Moved && !b.LeftGround && new Vector2(at.x - b.Place.x, at.z - b.Place.z).magnitude > 0.2f)
                    {
                        b.Moved = true;
                        _match.MovedOnGround(p.Id);
                    }
                }
                if (_match.Phase != SoccerPhase.Playing && _match.Phase != SoccerPhase.Penalty)
                {
                    foreach (SoccerGoalWatch w in b.Watch) w.Reset();
                    continue;
                }
                for (int ring = 0; ring < 2; ring++)
                {
                    if (!b.Watch[ring].Feed(at.x, at.y, at.z) || !Plays(b)) continue;
                    _match.WentThrough(p.Id, ring);
                }
                // A player who is not the Striker and stays in its own ring while the ring is attacked is defending
                // in it (F9A.8.4). A ball knocked into the ring is not: it has time to get out, and the time it
                // is held there by a ball of the other team does not count.
                bool sits = !p.Striker && p.Active && b.Watch[p.Team].InRing && _match.Phase == SoccerPhase.Playing;
                b.InOwnRingFor = sits && (Attacked(p.Team) || b.InOwnRingFor > 0f) ? b.InOwnRingFor + (b.Pressed ? 0f : dt) : 0f;
                if (b.InOwnRingFor > StayInRing)
                {
                    b.InOwnRingFor = float.NegativeInfinity; // once for each stay
                    _match.WentThrough(p.Id, p.Team, true);
                }
                if (!sits) b.InOwnRingFor = 0f;
                if ((p.Team == 0 ? -at.z : at.z) > 0.2f) _match.InOwnHalf(p.Id);
                if (_match.Phase == SoccerPhase.Playing && p.Active)
                {
                    b.OnFloorFor = above < 0.04f && b.Velocity.magnitude < 0.3f ? b.OnFloorFor + dt : 0f;
                    if (b.OnFloorFor > DownAfter) _match.IsDown(p.Id);
                }
            }
            if (flight != null && !Autoplay) flight.PilotPresent = true;

            if (_decides) _match.Tick(dt);
            else _match.TickFollowing(dt);
            Send();
            LogContacts();
            Notes();
            Hud();
            RefereeStep(dt);
        }

        /// <summary>
        /// For the test that two PCs agree about a contact (EDU_PLAN §6): 0.2 s after this PC's ball met another, where
        /// both are as this PC has them, by the network's clock and in the field's frame.
        /// </summary>
        private void LogContacts()
        {
            if (ContactLog == null || _wire == null) return;
            for (int i = _contacts.Count - 1; i >= 0; i--)
            {
                string[] parts = _contacts[i].Split(';');
                double at = double.Parse(parts[2], CultureInfo.InvariantCulture);
                if (_wire.Now - at < 0.2) continue;
                _contacts.RemoveAt(i);
                Vector3 mine = _field.InverseTransformPoint(_balls[int.Parse(parts[0])].Position), other = _field.InverseTransformPoint(_balls[int.Parse(parts[1])].Position);
                ContactLog(string.Format(CultureInfo.InvariantCulture, "contact me={0} other={1} at={2:0.000} mine={3:0.000},{4:0.000},{5:0.000} theirs={6:0.000},{7:0.000},{8:0.000}",
                    parts[0], parts[1], at, mine.x, mine.y, mine.z, other.x, other.y, other.z));
            }
        }

        private Vector3 _mineBefore;

        /// <summary>
        /// The pilot's "reset" in a match turns the ball over where it lies (the rules allow that after a crash) and
        /// does not take it back to its start: the place the ball is put back to follows the ball. On the floor it is
        /// stood upright there. In the air nothing is gained by it: the ball keeps the speed it had.
        /// </summary>
        private void TurnOver(Ball b, QuadVehicle vehicle)
        {
            if (b.Held || _frozen || vehicle.SpawnPoint == null) return;
            Vector3 at = _field.InverseTransformPoint(b.Position);
            bool onFloor = at.y - (float)_k.BallRadius < 0.06f;
            if (onFloor)
            {
                Vector3 ahead = Vector3.ProjectOnPlane(vehicle.transform.forward, Vector3.up);
                if (ahead.sqrMagnitude < 0.01f) ahead = _field.forward * (b.Player.Team == 0 ? 1f : -1f);
                vehicle.SpawnPoint.SetPositionAndRotation(World(new Vector3(at.x, (float)_k.BallRadius + 0.03f, at.z)), Quaternion.LookRotation(ahead.normalized, Vector3.up));
            }
            else
            {
                vehicle.SpawnPoint.SetPositionAndRotation(vehicle.transform.position, vehicle.transform.rotation);
                if (vehicle.LastInput.Reset && b.Velocity.magnitude < 0.05f && _mineBefore.magnitude > 0.3f) vehicle.ApplyImpulse(_mineBefore, false);
            }
            if (!vehicle.LastInput.Reset) _mineBefore = b.Velocity;
        }

        private void Push(Ball b, Vector3 change)
        {
            if (b.Mine) _for.Vehicle.ApplyImpulse(change, false);
            else b.State.Velocity = b.State.Velocity + CollisionHook.FromUnity(change);
            b.Velocity += change;
        }

        /// <summary>True while the other team's Striker is close in front of a team's ring and coming at it.</summary>
        private bool Attacked(int ringOf)
        {
            SoccerPlayer striker = _match.StrikerOf(1 - ringOf);
            if (striker == null || !striker.Active) return false;
            Ball b = _balls[striker.Id];
            Vector3 at = _field.InverseTransformPoint(b.Position), v = _field.InverseTransformDirection(b.Velocity);
            float side = ringOf == 0 ? -1f : 1f;          // the ring's end of the field
            float along = side * at.z - (float)_k.RingZ;  // below zero in front of the ring
            return along < 0f && along > -3f && Mathf.Abs(at.x) < 1.5f && side * v.z > 0.2f;
        }

        // ------------------------------------------------------------ the match's flow, refereed by the simulator

        private void Flow(float dt)
        {
            SoccerPhase phase = _match.Phase;
            if (phase != _phase)
            {
                _phase = phase;
                _placed = false;
                _wait = phase == SoccerPhase.Break ? _breakSeconds : 2.5f;
                if (phase == SoccerPhase.Playing)
                    foreach (Ball b in _balls) if (b.Player.Active) Release(b);
                if (!_decides && phase == SoccerPhase.Arming)
                    foreach (Ball b in _balls) if (b.Mine && b.Player.Active) Release(b);
                if (!_decides && phase == SoccerPhase.Penalty) FollowPenalty();
            }
            if (!_decides)
            {
                // A PC that follows: its ball goes where the match on the host says, and nothing is decided here.
                bool regroup = _match.Paused && _match.Regroup;
                if (regroup && !_wasPaused) PutAllDown();
                _wasPaused = regroup;
                if ((phase == SoccerPhase.Idle || phase == SoccerPhase.Break) && !_placed)
                {
                    PutAllDown();
                    PaintLights();
                    _placed = true;
                    _shooter = _keeper = null;
                }
                if (phase == SoccerPhase.Over) Finish();
                return;
            }
            bool auto = _match.Referee == SoccerReferee.Auto;
            if (auto && phase == SoccerPhase.Playing && _match.Owed.Count > 0 && !_match.Paused)
            {
                _match.Pause();
                _match.Regroup = true;
                PutAllDown();
                _wait = 2.5f;
                Say(Texts[3], 2.5f);
            }
            if (_match.Paused && _match.Regroup)
            {
                _wait -= dt;
                if (_wait > 0f) return;
                _match.Resume();
                BeginPenalty();
                return;
            }
            if (_match.Paused) return; // the referee's pause: nothing moves on until it is lifted
            switch (phase)
            {
                case SoccerPhase.Idle:
                case SoccerPhase.Break:
                    if (!_placed)
                    {
                        PutAllDown();
                        PaintLights();
                        _placed = true;
                        _shooter = _keeper = null;
                    }
                    if (!auto) break; // the referee arms, takes the shots and tosses the coin
                    if (_match.NeedsCoin)
                    {
                        _match.CoinToss(_random.Next(2));
                        break;
                    }
                    _wait -= dt;
                    if (_wait > 0f) break;
                    if (phase == SoccerPhase.Idle && _match.Owed.Count > 0) BeginPenalty();
                    else if (_match.ArmQuads(Rules.ArmToSignalMin + _random.NextDouble() * (Rules.ArmToSignalMax - Rules.ArmToSignalMin)))
                    {
                        Say(Texts[0], 2.5f);
                        // Armed and free to move: a pilot who lifts off now starts early.
                        foreach (Ball b in _balls) if ((b.Mine || b.Remote) && b.Player.Active) Release(b);
                    }
                    else _wait = 1f;
                    break;
                case SoccerPhase.Over:
                    Finish();
                    break;
            }
        }

        private void BeginPenalty()
        {
            int team = _match.Owed[0].Team;
            SoccerPlayer striker = _match.StrikerOf(team), keeper = null;
            foreach (SoccerPlayer p in _match.Players)
                if (p.Team != team && p.Active && (keeper == null || p.Striker)) keeper = p;
            if (!_match.StartPenalty()) return;
            _shooter = striker != null && striker.Active ? _balls[striker.Id] : null;
            _keeper = keeper != null ? _balls[keeper.Id] : null;
            float side = team == 0 ? 1f : -1f;
            if (_keeper != null) PutDown(_keeper, new Vector3(0f, (float)_k.BallRadius + 0.03f, side * ((float)_k.RingZ - 1.2f)));
            if (_shooter != null) PutDown(_shooter, new Vector3(0f, (float)_k.BallRadius + 0.03f, 0f));
            if (_shooter != null) Release(_shooter);
            if (_keeper != null) Release(_keeper);
            Say(Texts[3], 2.5f);
        }

        /// <summary>On a PC that follows: the penalty shot's two balls go to their places, as the host has them.</summary>
        private void FollowPenalty()
        {
            _shooter = _shooterSeen >= 0 && _shooterSeen < _balls.Count ? _balls[_shooterSeen] : null;
            _keeper = _keeperSeen >= 0 && _keeperSeen < _balls.Count ? _balls[_keeperSeen] : null;
            float side = _match.PenaltyTeam == 0 ? 1f : -1f;
            if (_keeper != null) PutDown(_keeper, new Vector3(0f, (float)_k.BallRadius + 0.03f, side * ((float)_k.RingZ - 1.2f)));
            if (_shooter != null) PutDown(_shooter, new Vector3(0f, (float)_k.BallRadius + 0.03f, 0f));
            if (_shooter != null) Release(_shooter);
            if (_keeper != null) Release(_keeper);
        }

        /// <summary>The protocol of the last match played on this PC (a PDF in the reports folder); "" when none was written.</summary>
        public static string LastProtocol { get; private set; } = "";

        private void Finish()
        {
            EduActivityRunner runner = _for;
            // The PC that decided keeps the protocol; alone, that is this one.
            if (_decides)
            {
                try { LastProtocol = EduTeacher.SaveSoccerProtocol(_match); }
                catch (Exception e) { Debug.LogWarning("[Soccer] the protocol was not written: " + e.Message); }
            }
            // The last word of the match goes out before this PC leaves it.
            if (_wire != null && _decides) { _nextMatch = 0f; Send(); }
            Notes();
            EduRecorder recorder = runner.Vehicle.GetComponent<EduRecorder>();
            if (recorder != null && _myTeam >= 0)
                recorder.Event(_match.Tied ? SoccerActivities.TiedMatch : _match.Winner == _myTeam ? SoccerActivities.Won : SoccerActivities.Lost,
                    _match.SetsWon(0).ToString(CultureInfo.InvariantCulture) + ":" + _match.SetsWon(1).ToString(CultureInfo.InvariantCulture));
            End();
            runner.Finish("match");
        }

        /// <summary>The match's protocol, written into the recording as it grows, and said on the screen.</summary>
        private void Notes()
        {
            EduRecorder recorder = _for.Vehicle.GetComponent<EduRecorder>();
            int mine = -1;
            foreach (Ball b in _balls) if (b.Mine) mine = b.Player.Id;
            for (; _eventsSeen < _match.Events.Count; _eventsSeen++)
            {
                SoccerEvent e = _match.Events[_eventsSeen];
                string data = e.Set.ToString(CultureInfo.InvariantCulture) + ";" + e.At.ToString("0.0", CultureInfo.InvariantCulture) + ";" + e.Team + ";" + e.Player + ";" + e.Note;
                recorder?.Event("soccer_" + e.Type, data);
                switch (e.Type)
                {
                    case SoccerMatch.Goal:
                        recorder?.Event(e.Team == _myTeam ? SoccerActivities.GoalFor : SoccerActivities.GoalAgainst, data);
                        if (e.Player == mine) recorder?.Event(SoccerActivities.MyGoal, data);
                        Say(Texts[1], 2.5f, e.Team == 0 ? Red : Blue);
                        break;
                    case SoccerMatch.Signal: Say(Texts[2], 1.2f); break;
                    case SoccerMatch.NoGoal:
                        if (e.Note == SoccerMatch.NotReturned) Say(Texts[4], 3f);
                        break;
                    case SoccerMatch.EarlyStart: Say(Texts[5], 3f); break;
                    case SoccerMatch.PenaltyGiven:
                        if (e.Player == mine && e.Team != _myTeam) recorder?.Event(SoccerActivities.MyFoul, data);
                        break;
                    case SoccerMatch.BallDown:
                        if (e.Player == mine) Say(Texts[6], 4f);
                        break;
                    case SoccerMatch.SetEnd:
                        if (e.Team == _myTeam) recorder?.Event(SoccerActivities.SetWon, data);
                        Say(Texts[7], 3f);
                        break;
                }
            }
        }

        // ------------------------------------------------------------ the screen

        /// <summary>The words of the match (sheet keys), kept in one place so the screen's lines hold no text of their own.</summary>
        private static readonly string[] Texts =
        {
            "Arm your quads", "GOAL", "GO", "Penalty shot", "No goal: the team was not back in its half", "Early start", "Your ball is down: out for this set",
            "End of the set", "Back to your own half", "Red", "Blue", "Set {0}", "Break", "You are the Striker", "Wait for the signal", "Sets",
        };

        private void BuildHud()
        {
            _canvas = EduUi.Canvas("Soccer score", 35);
            RectTransform bar = EduUi.Panel(_canvas.transform, "Score", 1304f, 14f, 600f, 118f, new Color(0.05f, 0.06f, 0.08f, 0.8f), false);
            _score = EduUi.Text(bar, "", 0f, 4f, 600f, 46f, 36f, Color.white, TextAlignmentOptions.Center);
            _score.richText = true;
            _clock = EduUi.Text(bar, "", 0f, 50f, 600f, 34f, 24f, EduUi.Dim, TextAlignmentOptions.Center);
            _sets = EduUi.Text(bar, "", 0f, 84f, 600f, 28f, 19f, EduUi.Dim, TextAlignmentOptions.Center);
            _role = EduUi.Text(_canvas.transform, "", 1304f, 136f, 600f, 30f, 22f, EduUi.Accent, TextAlignmentOptions.Center);
            _message = EduUi.Text(_canvas.transform, "", 360f, 300f, 1200f, 90f, 64f, Color.white, TextAlignmentOptions.Center);
        }

        private void Say(string key, float seconds, Color? colour = null)
        {
            if (_message == null) return;
            _message.text = L.T(key);
            _message.color = colour ?? Color.white;
            _messageUntil = Time.unscaledTime + seconds;
        }

        // The scoreboard's markup, kept off the lines that put words on the screen.
        private const string Gap = "  ", Versus = "  :  ", TintOpen = "<color=#", TintClose = ">", TintEnd = "</color>";

        private static string Tinted(Color c, string words) => TintOpen + ColorUtility.ToHtmlStringRGB(c) + TintClose + words + TintEnd;

        private void Hud()
        {
            if (_canvas == null || _match == null) return;
            int set = Mathf.Min(_match.Set, Mathf.Max(1, _match.SetsPlayed + (_match.Phase == SoccerPhase.Over ? 0 : 1)));
            _score.text = Tinted(Red, L.T(Texts[9]) + Gap + _match.Goals(set, 0)) + Versus + Tinted(Blue, _match.Goals(set, 1) + Gap + L.T(Texts[10]));
            string phase = _match.Phase == SoccerPhase.Break ? L.T(Texts[12]) : _match.Phase == SoccerPhase.Penalty ? L.T(Texts[3]) + "  " + Mathf.CeilToInt((float)_match.PenaltyClock)
                : _match.Phase == SoccerPhase.Arming ? L.T(Texts[14]) : "";
            _clock.text = L.F(Texts[11], set) + "   " + EduUi.Clock((float)_match.Clock) + (phase.Length > 0 ? "   " + phase : "");
            _sets.text = L.T(Texts[15]) + ":  " + _match.SetsWon(0) + " : " + _match.SetsWon(1);
            SoccerPlayer me = null;
            foreach (Ball b in _balls) if (b.Mine) me = b.Player;
            _role.text = me == null ? "" : _match.MustReturn(me) ? L.T(Texts[8]) : me.Striker ? L.T(Texts[13]) : "";
            if (Time.unscaledTime > _messageUntil) _message.text = "";
        }
    }
}
