using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Ushqyr.Core;
using Ushqyr.Edu;
using Ushqyr.Net;
using Ushqyr.Race;

namespace Ushqyr.Game
{
    /// <summary>
    /// The race director's view of a LAN race, which is also the big screen of the room (EDU_PLAN §5): a camera of
    /// its own that draws over the director's own (unused) view. Left alone it directs itself
    /// (<see cref="RaceBroadcast"/>): the closest fight before a lonely leader, from behind, from a gate ahead and
    /// from the pilot's own seat in turn, and the run to the finish from the finish gate. Tab takes the next pilot by
    /// hand, Backspace the leader, O the view over the start; A gives the cameras back to the automatic director.
    /// </summary>
    public sealed class DirectorCamera : MonoBehaviour
    {
        private const float ChaseFov = 70f, OnboardFov = 105f, OnboardTilt = 25f;

        private OnlineRaceDriver _driver;
        private Transform _start;
        private Gate[] _gates = new Gate[0];
        private int _laps = 1;
        private Camera _camera;
        private int _pick = -1;
        private bool _overview;
        private readonly RaceBroadcast _broadcast = new RaceBroadcast();
        private int _cutsShown = -1;
        private TextMeshProUGUI _caption;
        private string _captionShown;

        /// <summary>The pilot being followed; null on the overview or before anyone flies.</summary>
        public NetPilot Following { get; private set; }
        /// <summary>The cameras are switched by the automatic director (the big-screen mode).</summary>
        public bool Automatic { get; private set; } = true;
        /// <summary>What the picture is now.</summary>
        public BroadcastShot Shot { get; private set; }
        public RaceBroadcast Broadcast => _broadcast;

        public void Configure(OnlineRaceDriver driver, Transform start, Gate[] gates, int laps)
        {
            _driver = driver;
            _start = start;
            _gates = gates ?? new Gate[0];
            _laps = Mathf.Max(1, laps);
        }

        private void Start()
        {
            var go = new GameObject("Director Camera");
            go.transform.SetParent(transform, false);
            _camera = go.AddComponent<Camera>();
            _camera.depth = 60f;
            _camera.fieldOfView = ChaseFov;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 3000f;
            Overview(true);

            Canvas canvas = EduUi.Canvas("Director Caption", 640);
            canvas.transform.SetParent(transform, false);
            RectTransform bar = EduUi.Rect(canvas.transform, "Caption", 0f, 0f, 1200f, 60f);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 70f);
            _caption = EduUi.Text(bar, "", 0f, 0f, 1200f, 60f, 40f, Color.white, TextAlignmentOptions.Midline);
            RectTransform keys = EduUi.Rect(canvas.transform, "Keys", 0f, 0f, 1200f, 30f);
            keys.anchorMin = keys.anchorMax = keys.pivot = new Vector2(0.5f, 0f);
            keys.anchoredPosition = new Vector2(0f, 24f);
            EduUi.Text(keys, L.T("A: automatic cameras    Tab: next pilot    Backspace: the leader    O: the start"), 0f, 0f, 1200f, 30f, 18f, EduUi.Dim, TextAlignmentOptions.Midline);
        }

        private void Overview(bool atOnce)
        {
            if (_start == null) return;
            Vector3 pos = _start.position - _start.forward * 14f + Vector3.up * 9f;
            Quaternion rot = Quaternion.LookRotation(_start.position + _start.forward * 12f - pos, Vector3.up);
            float k = atOnce ? 1f : 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime);
            _camera.transform.SetPositionAndRotation(Vector3.Lerp(_camera.transform.position, pos, k), Quaternion.Slerp(_camera.transform.rotation, rot, k));
            _camera.fieldOfView = ChaseFov;
        }

        private void LateUpdate()
        {
            if (_camera == null || _driver == null) return;
            Keyboard kb = Keyboard.current;
            var views = new List<RemotePilotView>();
            foreach (RemotePilotView v in _driver.Views)
                if (v != null && v.Pilot != null) views.Add(v);
            views.Sort((a, b) => a.Pilot.Slot.CompareTo(b.Pilot.Slot));
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame && views.Count > 0) { _pick = (_pick + 1) % views.Count; _overview = false; Automatic = false; }
                if (kb.backspaceKey.wasPressedThisFrame) { _pick = -1; _overview = false; Automatic = false; }
                if (kb.oKey.wasPressedThisFrame) { _overview = !_overview; Automatic = false; }
                if (kb.aKey.wasPressedThisFrame) { Automatic = true; _pick = -1; _overview = false; }
            }

            RemotePilotView target = null;
            BroadcastShot shot = BroadcastShot.Chase;
            bool cut = false;
            if (Automatic)
            {
                var progress = new double[views.Count];
                var flying = new bool[views.Count];
                for (int i = 0; i < views.Count; i++)
                {
                    progress[i] = views[i].Pilot.Progress;
                    flying[i] = views[i].Visible && !views[i].Pilot.Finished;
                }
                _broadcast.Tick(Time.unscaledTimeAsDouble, progress, flying, _laps * _gates.Length + 1);
                shot = _broadcast.Shot;
                if (_broadcast.Subject >= 0 && _broadcast.Subject < views.Count) target = views[_broadcast.Subject];
                cut = _broadcast.Cuts != _cutsShown;
                _cutsShown = _broadcast.Cuts;
            }
            else if (!_overview)
            {
                if (_pick >= 0 && _pick < views.Count) target = views[_pick];
                else
                    foreach (RemotePilotView v in views)
                        if (v.Visible && (target == null || v.Pilot.Progress > target.Pilot.Progress)) target = v;
            }
            // Before the start everyone is on the grid: the view over the start shows them all.
            if (target == null || !target.Visible || target.Pilot.Progress <= 0f || shot == BroadcastShot.Overview)
            {
                Following = null;
                Shot = BroadcastShot.Overview;
                Overview(cut);
                Caption(null, views);
                return;
            }
            Following = target.Pilot;
            Shot = shot;
            Caption(target, views);
            Transform t = target.transform;
            Transform cam = _camera.transform;
            if (shot == BroadcastShot.Onboard)
            {
                // The pilot's own view: the camera of a racing quad looks up from the frame.
                cam.SetPositionAndRotation(t.position + t.up * 0.04f, t.rotation * Quaternion.Euler(-OnboardTilt, 0f, 0f));
                _camera.fieldOfView = OnboardFov;
                return;
            }
            if (shot == BroadcastShot.Trackside && _gates.Length > 0)
            {
                // A camera standing past the gate, to one side of the line: the pilot comes at it through the gate,
                // and it turns and zooms to keep the pilot in the picture.
                Gate gate = _gates[RaceBroadcast.GateIndex(_broadcast.Gate, _gates.Length)];
                Transform g = gate.transform;
                Vector3 stand = gate.OpeningCenterWorld + g.forward * 7f + g.right * 3.5f;
                stand.y = Mathf.Max(g.position.y + 1.3f, gate.OpeningCenterWorld.y - 0.6f);
                Quaternion look = Quaternion.LookRotation(t.position - stand, Vector3.up);
                float turn = cut ? 1f : 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
                cam.SetPositionAndRotation(stand, Quaternion.Slerp(cam.rotation, look, turn));
                float wanted = Mathf.Clamp(2f * Mathf.Atan(5f / Mathf.Max(1f, Vector3.Distance(stand, t.position))) * Mathf.Rad2Deg, 14f, 60f);
                _camera.fieldOfView = cut ? wanted : Mathf.Lerp(_camera.fieldOfView, wanted, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                return;
            }
            Vector3 back = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (back.sqrMagnitude < 0.01f) back = cam.forward;
            Vector3 pos = t.position - back.normalized * 4.5f + Vector3.up * 1.8f;
            float k = cut ? 1f : 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            cam.position = Vector3.Lerp(cam.position, pos, k);
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(t.position + Vector3.up * 0.3f - cam.position, Vector3.up), k);
            _camera.fieldOfView = ChaseFov;
        }

        /// <summary>Who is in the picture: the place in the race and the name.</summary>
        private void Caption(RemotePilotView target, List<RemotePilotView> views)
        {
            string text = null;
            if (target != null)
            {
                int place = 1;
                foreach (RemotePilotView v in views)
                    if (v != target && v.Pilot.Progress > target.Pilot.Progress) place++;
                text = place + "    " + target.Pilot.Name;
            }
            if (text == _captionShown || _caption == null) return;
            _captionShown = text;
            _caption.text = text ?? string.Empty;
        }
    }
}
