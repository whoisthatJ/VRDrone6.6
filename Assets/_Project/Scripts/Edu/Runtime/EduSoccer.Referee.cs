using System.Collections.Generic;
using TMPro;
using Ushqyr.Core;
using Ushqyr.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The referee's side of a soccer match (EDU_PLAN §6), on the PC that decides: a panel to answer the simulator's
    /// calls (Assisted) or to decide alone (Manual), to start, pause and end a set, to give and take back goals, to
    /// give penalty shots, warnings and cards, to name a new Striker; views of the field; and the last fifteen
    /// seconds again. A host that only referees has no ball of its own.
    /// </summary>
    public sealed partial class EduSoccer
    {
        /// <summary>How the next match on this PC is refereed, and whether this PC only referees (set with a session's match; alone it is the simulator).</summary>
        public static SoccerReferee RefereeLevel = SoccerReferee.Auto;
        public static bool RefereeOnly;

        private const float ReplaySeconds = 15f, ReplayRate = 30f;

        /// <summary>The words of the referee's panel (sheet keys).</summary>
        private static readonly string[] RefTexts =
        {
            "Referee", "Arm your quads", "Pause", "Go on", "End the set", "Goal", "Take back", "Penalty shot for", "Take the shot", "Warning", "Yellow", "Red card", "Striker",
            "View", "from above", "red ring", "blue ring", "from the side", "the pilot's", "Replay 15 s", "Agree", "Overrule", "The simulator saw", "Coin", "F2: the referee's panel",
            "Replay", "out", "Ball down", "No replay in a match by the rules",
        };

        private struct Frame { public Vector3[] At; }

        private Canvas _refCanvas;
        private RectTransform _refPanel, _refCalls, _refPlayers;
        private Camera _refCamera;
        private int _refView, _refShown = -1;
        private string _refState = "";
        private readonly List<Frame> _frames = new List<Frame>();
        private float _nextFrame, _replayAt = -1f;
        private bool _replayPaused, _frozen;
        private readonly List<GameObject> _ghosts = new List<GameObject>();
        private TextMeshProUGUI _refHint;

        private bool Referees => _decides && (_match.Referee != SoccerReferee.Auto || RefereeOnly);

        private void BuildReferee()
        {
            _frames.Clear();
            _replayAt = -1f;
            _frozen = false;
            _refView = RefereeOnly ? 4 : 0;
            if (!Referees) return;
            _refCanvas = EduUi.Canvas("Soccer referee", 36);
            _refHint = EduUi.Text(_refCanvas.transform, L.T(RefTexts[24]), 20f, 1040f, 500f, 30f, 18f, EduUi.Dim);
            _refPanel = EduUi.Panel(_refCanvas.transform, "Referee", 16f, 150f, 470f, 880f, new Color(0.05f, 0.06f, 0.08f, 0.88f));
            _refPanel.gameObject.SetActive(RefereeOnly);
            var cam = new GameObject("Referee camera");
            _made.Add(cam);
            _refCamera = cam.AddComponent<Camera>();
            _refCamera.depth = 50f;
            _refCamera.fieldOfView = 75f;
            _refCamera.nearClipPlane = 0.1f;
            _refCamera.enabled = false;
            DrawReferee();
        }

        private void EndReferee()
        {
            if (_refCanvas != null) Destroy(_refCanvas.gameObject);
            _refCanvas = null;
            _refPanel = null;
            _refCamera = null;
            foreach (GameObject g in _ghosts) if (g != null) Destroy(g);
            _ghosts.Clear();
            _frames.Clear();
        }

        // ------------------------------------------------------------ what the referee does

        private void RefArm()
        {
            if (_match.Paused) return;
            if (_match.ArmQuads(Rules.ArmToSignalMin + _random.NextDouble() * (Rules.ArmToSignalMax - Rules.ArmToSignalMin)))
            {
                Say(Texts[0], 2.5f);
                foreach (Ball b in _balls) if ((b.Mine || b.Remote) && b.Player.Active) Release(b);
            }
        }

        private void RefPause()
        {
            if (_match.Paused) _match.Resume();
            else _match.Pause();
        }

        /// <summary>The next penalty shot that was given: the balls go to their places and its ten seconds begin.</summary>
        private void RefTakeShot()
        {
            if (_match.Owed.Count == 0 || _match.Paused || (_match.Phase != SoccerPhase.Idle && _match.Phase != SoccerPhase.Playing)) return;
            PutAllDown();
            BeginPenalty();
        }

        private void RefStriker(int player)
        {
            if (_match.SetStriker(player)) PaintLights();
        }

        // ------------------------------------------------------------ the panel

        private void DrawReferee()
        {
            if (_refPanel == null) return;
            foreach (Transform child in _refPanel) Destroy(child.gameObject);
            float y = 10f;
            const float w = 450f, x = 10f, h = 40f;
            EduUi.Text(_refPanel, L.T(RefTexts[0]), x, y, w, 34f, 24f, EduUi.Accent);
            y += 40f;

            // What the simulator saw and has not been answered (Assisted).
            for (int i = 0; i < _match.Pending.Count && i < 3; i++)
            {
                SoccerCall call = _match.Pending[i];
                int index = i;
                string who = call.Team == 0 ? L.T(Texts[9]) : call.Team == 1 ? L.T(Texts[10]) : "";
                string what = call.Kind == SoccerMatch.Goal ? L.T(RefTexts[5]) : call.Kind == SoccerMatch.PenaltyGiven ? L.T(RefTexts[7]) : call.Kind == SoccerMatch.EarlyStart ? L.T(Texts[5]) : L.T(RefTexts[9]);
                EduUi.Text(_refPanel, L.T(RefTexts[22]) + ": " + what + "  " + who, x, y, 250f, h, 17f, Color.white);
                EduUi.Button(_refPanel, L.T(RefTexts[20]), x + 255f, y, 92f, h - 4f, () => { _match.Confirm(index); DrawReferee(); }, 17f);
                EduUi.Button(_refPanel, L.T(RefTexts[21]), x + 352f, y, 98f, h - 4f, () => { _match.Overrule(index); DrawReferee(); }, 17f);
                y += h + 2f;
            }

            float half = (w - 6f) / 2f, third = (w - 12f) / 3f;
            EduUi.Button(_refPanel, L.T(RefTexts[1]), x, y, half, h, RefArm, 18f);
            EduUi.Button(_refPanel, _match.Paused ? L.T(RefTexts[3]) : L.T(RefTexts[2]), x + half + 6f, y, half, h, () => { RefPause(); DrawReferee(); }, 18f);
            y += h + 6f;
            EduUi.Button(_refPanel, L.T(RefTexts[4]), x, y, half, h, () => _match.EndSetNow(), 18f);
            EduUi.Button(_refPanel, L.T(RefTexts[8]) + (_match.Owed.Count > 0 ? "  (" + _match.Owed.Count + ")" : ""), x + half + 6f, y, half, h, RefTakeShot, 18f);
            y += h + 10f;
            for (int team = 0; team < 2; team++)
            {
                int side = team;
                string name = team == 0 ? L.T(Texts[9]) : L.T(Texts[10]);
                EduUi.Text(_refPanel, name, x, y, 90f, h, 19f, team == 0 ? Red : Blue);
                EduUi.Button(_refPanel, L.T(RefTexts[5]), x + 92f, y, 100f, h, () => _match.AwardGoal(side), 17f);
                EduUi.Button(_refPanel, L.T(RefTexts[6]), x + 196f, y, 110f, h, () => _match.CancelGoal(side), 17f);
                EduUi.Button(_refPanel, L.T(RefTexts[3 + 4]), x + 310f, y, 140f, h, () => { _match.GivePenalty(side, SoccerMatch.ByReferee); DrawReferee(); }, 15f);
                y += h + 4f;
            }
            if (_match.NeedsCoin)
            {
                EduUi.Button(_refPanel, L.T(RefTexts[23]) + ": " + L.T(Texts[9]), x, y, half, h, () => _match.CoinToss(0), 18f);
                EduUi.Button(_refPanel, L.T(RefTexts[23]) + ": " + L.T(Texts[10]), x + half + 6f, y, half, h, () => _match.CoinToss(1), 18f);
                y += h + 4f;
            }
            y += 6f;

            // The players: a warning, a yellow or a red card, and the Striker's place.
            float bw = 78f;
            foreach (SoccerPlayer p in _match.Players)
            {
                int id = p.Id;
                string state = p.OutForMatch || p.OutForSet ? "  " + L.T(RefTexts[26]) : p.Down ? "  " + L.T(RefTexts[27]) : "";
                EduUi.Text(_refPanel, p.Name + (p.Striker ? " *" : "") + state, x, y, 110f, 34f, 17f, p.Team == 0 ? Red : Blue);
                EduUi.Button(_refPanel, L.T(RefTexts[9]), x + 112f, y, bw + 22f, 32f, () => { _match.Warn(id, SoccerMatch.ByReferee); DrawReferee(); }, 14f);
                EduUi.Button(_refPanel, L.T(RefTexts[10]), x + 216f + 0f, y, bw - 4f, 32f, () => { _match.GiveYellow(id, SoccerMatch.ByReferee); DrawReferee(); }, 14f);
                EduUi.Button(_refPanel, L.T(RefTexts[11]), x + 294f, y, bw, 32f, () => { _match.GiveRed(id, SoccerMatch.ByReferee); DrawReferee(); }, 14f);
                EduUi.Button(_refPanel, L.T(RefTexts[12]), x + 376f, y, bw - 4f, 32f, () => { RefStriker(id); DrawReferee(); }, 14f);
                y += 35f;
            }
            y += 8f;

            // The views, and the last seconds again.
            EduUi.Text(_refPanel, L.T(RefTexts[13]), x, y, w, 28f, 17f, EduUi.Dim);
            y += 28f;
            for (int view = 0; view < 5; view++)
            {
                int v = view;
                // 0 the pilot's own; 1 from above; 2 and 3 beside the rings; 4 from the side.
                string label = L.T(RefTexts[view == 0 ? 18 : view == 4 ? 17 : 13 + view]);
                Button b = EduUi.Button(_refPanel, label, x + (view % 3) * (third + 6f), y + (view / 3) * (h + 4f), third, h, () => { _refView = v; DrawReferee(); }, 15f);
                if (view == _refView) b.GetComponent<Image>().color = new Color(0.35f, 0.4f, 0.55f);
            }
            Button replay = EduUi.Button(_refPanel, L.T(RefTexts[19]), x + 2f * (third + 6f), y + h + 4f, third, h, RefReplay, 15f);
            if (!_match.ReplayAllowed) replay.interactable = false;
            _refShown = _match.Pending.Count * 1000 + _match.Owed.Count * 10 + (_match.Paused ? 1 : 0) + (_match.NeedsCoin ? 2 : 0);
            _refState = State();
        }

        /// <summary>What the panel shows of the players, to know when it must be drawn again.</summary>
        private string State()
        {
            var s = new System.Text.StringBuilder();
            foreach (SoccerPlayer p in _match.Players) s.Append(p.Striker ? 'S' : '-').Append(p.Down ? 'd' : '-').Append(p.OutForSet || p.OutForMatch ? 'o' : '-');
            return s.ToString();
        }

        // ------------------------------------------------------------ every frame

        /// <summary>A pause by the referee stops the balls where they are; they go on from there.</summary>
        private void Freeze(bool on)
        {
            _frozen = on;
            foreach (Ball b in _balls)
            {
                if (!b.Mine || b.Held) continue;
                QuadVehicle vehicle = _for.Vehicle;
                if (on && vehicle.SpawnPoint != null) vehicle.SpawnPoint.SetPositionAndRotation(vehicle.transform.position, vehicle.transform.rotation);
                vehicle.HoldAtSpawn = on;
            }
        }

        private void RefereeStep(float dt)
        {
            if (_match == null) return;
            bool frozen = _match.Paused && !_match.Regroup;
            if (frozen != _frozen) Freeze(frozen);
            if (RefereeOnly && _decides && _for.Vehicle != null) _for.Vehicle.HoldAtSpawn = true;

            // The last fifteen seconds, kept for the replay.
            if (_decides && _replayAt < 0f && !frozen && Time.time >= _nextFrame)
            {
                _nextFrame = Time.time + 1f / ReplayRate;
                var frame = new Frame { At = new Vector3[_balls.Count] };
                for (int i = 0; i < _balls.Count; i++) frame.At[i] = _balls[i].Position;
                _frames.Add(frame);
                int most = Mathf.RoundToInt(ReplaySeconds * ReplayRate);
                if (_frames.Count > most) _frames.RemoveRange(0, _frames.Count - most);
            }
            if (_replayAt >= 0f) ReplayStep();

            if (_refCanvas == null) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame && !RefereeOnly) _refPanel.gameObject.SetActive(!_refPanel.gameObject.activeSelf);
            bool open = _refPanel.gameObject.activeSelf;
            if (open)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                int shown = _match.Pending.Count * 1000 + _match.Owed.Count * 10 + (_match.Paused ? 1 : 0) + (_match.NeedsCoin ? 2 : 0);
                if (shown != _refShown || State() != _refState) DrawReferee();
            }
            _refHint.gameObject.SetActive(!RefereeOnly && !open);

            // The referee's view of the field.
            bool own = _refView == 0 && _replayAt < 0f;
            _refCamera.enabled = !own;
            if (own) return;
            float length = (float)_k.Length, width = (float)_k.Width, height = (float)_k.Cage, ringZ = (float)_k.RingZ, ringY = (float)_k.RingHeight;
            Vector3 from, at;
            switch (_refView)
            {
                case 1: from = new Vector3(0f, height + length * 0.62f, -0.01f); at = Vector3.zero; break;
                case 2: from = new Vector3(width * 0.75f, ringY + 0.6f, -ringZ - 0.2f); at = new Vector3(0f, ringY, -ringZ); break;
                case 3: from = new Vector3(width * 0.75f, ringY + 0.6f, ringZ + 0.2f); at = new Vector3(0f, ringY, ringZ); break;
                default: from = new Vector3(width / 2f + length * 0.62f, height * 0.75f, 0f); at = new Vector3(0f, height * 0.4f, 0f); break;
            }
            // Not from behind a wall of the hall: the camera comes in to this side of whatever stands in the way
            // (the cage's own net does not count).
            Vector3 eye = World(from), look = World(at), way = eye - look;
            float reach = way.magnitude;
            foreach (RaycastHit hit in Physics.RaycastAll(look, way / reach, reach, _collision.TrackGeometry, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(_field)) reach = Mathf.Min(reach, hit.distance - 0.4f);
            eye = look + way.normalized * Mathf.Max(1f, reach);
            _refCamera.transform.position = eye;
            _refCamera.transform.rotation = Quaternion.LookRotation(look - eye, _refView == 1 ? _field.forward : Vector3.up);
        }

        // ------------------------------------------------------------ the replay

        private void RefReplay()
        {
            if (_replayAt >= 0f || _frames.Count < 2) return;
            if (!_match.ReplayAllowed)
            {
                Say(RefTexts[28], 3f);
                return;
            }
            _replayPaused = !_match.Paused;
            if (_replayPaused) _match.Pause();
            foreach (Ball b in _balls)
            {
                GameObject ghost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(ghost.GetComponent<Collider>());
                ghost.transform.localScale = Vector3.one * (float)_k.Ball * (b.Player.Striker ? 1.05f : 0.9f);
                Color c = b.Player.Team == 0 ? Red : Blue;
                ghost.GetComponent<Renderer>().sharedMaterial = Paint(new Color(c.r, c.g, c.b, b.Player.Striker ? 0.95f : 0.55f));
                _ghosts.Add(ghost);
            }
            _replayAt = 0f;
            if (_refView == 0) _refView = 4;
            Say(RefTexts[25], 2f);
        }

        /// <summary>The kept seconds are shown again at half speed, as shapes in the teams' colours; then the match goes on.</summary>
        private void ReplayStep()
        {
            _replayAt += Time.unscaledDeltaTime * 0.5f;
            int index = Mathf.FloorToInt(_replayAt * ReplayRate);
            if (index >= _frames.Count - 1)
            {
                foreach (GameObject g in _ghosts) if (g != null) Destroy(g);
                _ghosts.Clear();
                _replayAt = -1f;
                if (_replayPaused) _match.Resume();
                return;
            }
            float blend = _replayAt * ReplayRate - index;
            for (int i = 0; i < _ghosts.Count && i < _frames[index].At.Length; i++)
                _ghosts[i].transform.position = Vector3.Lerp(_frames[index].At[i], _frames[index + 1].At[i], blend);
        }
    }
}
