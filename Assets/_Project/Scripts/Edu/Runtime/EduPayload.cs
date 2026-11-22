using System.Collections.Generic;
using System.Globalization;
using Ushqyr.Flight;
using Ushqyr.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The delivery drone's load (EDU_PLAN F3): a box with mass under the drone. While it hangs there the drone is
    /// heavier and slower to turn; released (key B), the drone is light again and the box falls as an ordinary body
    /// and comes to rest somewhere. Both moments are events of the flight, so a delivery can be scored on where the
    /// box ended up. A new start (respawn) hangs a new box on the hook.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EduPayload : MonoBehaviour
    {
        private QuadVehicle _vehicle;
        private Transform _box;
        private QuadProfile _empty;
        private float _mass = 1f;
        private GameObject _dropped;
        private Rigidbody _body;
        private float _still;
        private bool _reported;

        public bool Attached { get; private set; }
        /// <summary>A failure: the release does not open.</summary>
        public bool Jammed { get; set; }
        /// <summary>Where the last dropped box came to rest; null while it hangs or is still moving.</summary>
        public Vector3? RestedAt { get; private set; }
        public float Mass => _mass;

        /// <summary>The longest line the winch can pay out, metres, and how fast it runs, metres a second.</summary>
        public const float MaxCable = 12f, WinchSpeed = 1.2f;
        /// <summary>Line paid out, metres: 0 with the box up against the drone.</summary>
        public float Cable { get; private set; }
        /// <summary>The box hangs on the line and has come to rest on something: the drone no longer carries its weight.</summary>
        public bool SetDown { get; private set; }

        private Vector3 _boxHome;
        private Quaternion _boxHomeTurn;
        private bool _homeKnown, _carrying;
        private LineRenderer _line;
        private float _winchNoted;

        /// <summary>Runs the winch: metres a second, positive lowers the box, negative raises it.</summary>
        public void Winch(float metresPerSecond, float dt)
        {
            if (!enabled || !Attached) return;
            Cable = Mathf.Clamp(Cable + Mathf.Clamp(metresPerSecond, -WinchSpeed, WinchSpeed) * dt, 0f, MaxCable);
        }

        /// <summary>The drone carries the box's weight, or (set down on the line) does not.</summary>
        private void Carry(bool carrying)
        {
            if (_carrying == carrying) return;
            _carrying = carrying;
            _vehicle.Configure(carrying ? EduDrones.WithPayload(_empty, _mass) : _empty, _vehicle.Collision);
        }

        private void LateUpdate()
        {
            if (!enabled || !Attached || _box == null) return;
            if (!_homeKnown)
            {
                _boxHome = _box.localPosition;
                _boxHomeTurn = _box.localRotation;
                _homeKnown = true;
            }
            if (Cable < 0.01f)
            {
                _box.localPosition = _boxHome;
                _box.localRotation = _boxHomeTurn;
                SetDown = false;
                Carry(true);
                if (_line != null) _line.enabled = false;
                return;
            }
            // The box hangs straight down on the line (no swing is modelled), level, turned as the drone is turned.
            Vector3 hook = _box.parent != null ? _box.parent.TransformPoint(_boxHome) : transform.position;
            Vector3 at = hook + Vector3.down * Cable;
            bool resting = false;
            if (Physics.Raycast(hook, Vector3.down, out RaycastHit hit, Cable + 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))
            {
                float lowest = hit.point.y + 0.09f; // half the box
                if (at.y <= lowest)
                {
                    at.y = lowest;
                    resting = true;
                }
            }
            _box.SetPositionAndRotation(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            SetDown = resting;
            Carry(!resting);
            if (_line == null)
            {
                _line = new GameObject("Winch Line").AddComponent<LineRenderer>();
                _line.transform.SetParent(transform, false);
                _line.useWorldSpace = true;
                _line.positionCount = 2;
                _line.startWidth = _line.endWidth = 0.012f;
                _line.material = new Material(Shader.Find("Sprites/Default"));
                _line.startColor = _line.endColor = new Color(0.1f, 0.1f, 0.1f, 1f);
                _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _line.enabled = true;
            _line.SetPosition(0, hook);
            _line.SetPosition(1, at);
            // Kept in the recording when the line length has changed by half a metre.
            if (Mathf.Abs(Cable - _winchNoted) >= 0.5f)
            {
                _winchNoted = Cable;
                EduRecorder recorder = GetComponent<EduRecorder>();
                if (recorder != null) recorder.Event("winch", Cable.ToString("0.0", CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Hangs a box of <paramref name="kilograms"/> on the drone; <paramref name="box"/> is the box of the model.</summary>
        public static EduPayload Attach(QuadVehicle vehicle, Transform box, float kilograms = 1f)
        {
            if (vehicle == null) return null;
            EduPayload payload = vehicle.GetComponent<EduPayload>();
            if (payload == null)
            {
                payload = vehicle.gameObject.AddComponent<EduPayload>();
                vehicle.Respawned += payload.Reload;
            }
            payload._vehicle = vehicle;
            payload._box = box;
            payload._mass = Mathf.Max(0f, kilograms);
            payload._empty = vehicle.Profile; // as configured for the empty drone
            payload.enabled = true;
            payload.Attached = false;
            payload.Reload();
            return payload;
        }

        /// <summary>Takes the payload off for good (another drone was chosen).</summary>
        public static void Detach(QuadVehicle vehicle)
        {
            EduPayload payload = vehicle != null ? vehicle.GetComponent<EduPayload>() : null;
            if (payload == null || !payload.enabled) return;
            payload.enabled = false;
            payload.Attached = false;
            if (payload._dropped != null) Destroy(payload._dropped);
        }

        private void OnDestroy()
        {
            if (_vehicle != null) _vehicle.Respawned -= Reload;
            if (_dropped != null) Destroy(_dropped);
            foreach (GameObject box in _left)
                if (box != null) Destroy(box);
            _left.Clear();
        }

        /// <summary>Loads still to come after the one on the hook (a scenario with several kits to deliver).</summary>
        public int Kits { get; private set; }
        private readonly List<GameObject> _left = new List<GameObject>();

        /// <summary>A new attempt with so many loads in all: the first is on the hook, what was left lying is cleared away.</summary>
        public void Stock(int loads)
        {
            foreach (GameObject box in _left)
                if (box != null) Destroy(box);
            _left.Clear();
            Kits = Mathf.Max(0, loads - 1);
            Reload();
        }

        /// <summary>A new box on the hook: the drone is heavy again.</summary>
        public void Reload()
        {
            if (!enabled || _vehicle == null) return;
            if (_dropped != null) Destroy(_dropped);
            _dropped = null;
            _body = null;
            RestedAt = null;
            if (_box != null) _box.gameObject.SetActive(true);
            Cable = 0f;
            _winchNoted = 0f;
            SetDown = false;
            if (_homeKnown && _box != null)
            {
                _box.localPosition = _boxHome;
                _box.localRotation = _boxHomeTurn;
            }
            if (_line != null) _line.enabled = false;
            if (!Attached || !_carrying) _vehicle.Configure(EduDrones.WithPayload(_empty, _mass), _vehicle.Collision);
            _carrying = true;
            Attached = true;
        }

        /// <summary>Opens the release. False when nothing hangs there or the release is jammed.</summary>
        public bool Drop()
        {
            if (!enabled || !Attached) return false;
            EduRecorder recorder = GetComponent<EduRecorder>();
            if (Jammed)
            {
                if (recorder != null) recorder.Event("drop_jammed");
                return false;
            }
            Attached = false;
            bool wasSetDown = SetDown;
            _carrying = false;
            SetDown = false;
            if (_line != null) _line.enabled = false;
            _vehicle.Configure(_empty, _vehicle.Collision);

            Vector3 at = _box != null ? _box.position : transform.position + Vector3.down * 0.17f;
            Quaternion facing = _box != null ? _box.rotation : transform.rotation;
            if (_box != null)
            {
                // The falling box is a copy; the model's own box only hides, ready for the next start.
                _dropped = Instantiate(_box.gameObject, at, facing);
                _box.gameObject.SetActive(false);
            }
            else _dropped = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _dropped.name = "Dropped Payload";
            _dropped.transform.SetParent(null, true);
            _dropped.transform.SetPositionAndRotation(at, facing);
            // Out of the way of the drone's own collision sweep, which looks at track geometry only.
            foreach (Transform t in _dropped.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            foreach (Collider c in _dropped.GetComponentsInChildren<Collider>()) Destroy(c);
            var collider = _dropped.AddComponent<BoxCollider>();
            collider.size = _box != null ? new Vector3(0.18f, 0.16f, 0.18f) : Vector3.one * 0.18f;
            _body = _dropped.AddComponent<Rigidbody>();
            _body.mass = Mathf.Max(0.05f, _mass);
            _body.linearDamping = 0.05f;
            _body.angularDamping = 0.5f;
            _body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            // Let go from the hook, it falls with the drone's own speed; set down on the line first, it simply stays.
            ref readonly QuadState s = ref _vehicle.State;
            _body.linearVelocity = wasSetDown ? Vector3.zero : new Vector3(s.Velocity.x, s.Velocity.y, s.Velocity.z);
            Cable = 0f;
            if (_homeKnown && _box != null)
            {
                _box.localPosition = _boxHome;
                _box.localRotation = _boxHomeTurn;
            }
            _still = 0f;
            _reported = false;
            if (recorder != null) recorder.Event("drop", Where(at));
            return true;
        }

        private static string Where(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "{0:0.00};{1:0.00};{2:0.00}", p.x, p.y, p.z);

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            // On a gamepad, in flight: B lets the load go, the cross right lowers it on the winch and left raises it.
            Gamepad pad = Gamepad.current;
            EduActivityRunner runner = EduActivityRunner.Current;
            if (runner != null && runner.State != EduActivityRunner.Phase.Flying) pad = null;
            if (EduReplayViewer.Current == null && ((kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))) Drop();
            // The winch: N lowers the box on its line, M raises it.
            if (EduReplayViewer.Current == null && (kb != null || pad != null))
            {
                float run = (kb != null ? (kb.nKey.isPressed ? 1f : 0f) - (kb.mKey.isPressed ? 1f : 0f) : 0f)
                            + (pad != null ? (pad.dpad.right.isPressed ? 1f : 0f) - (pad.dpad.left.isPressed ? 1f : 0f) : 0f);
                Winch(Mathf.Clamp(run, -1f, 1f) * WinchSpeed, Time.deltaTime);
            }

            if (_body == null || _reported) return;
            // At rest: slow for half a second (a box can sit on a slope without ever "sleeping").
            _still = _body.linearVelocity.sqrMagnitude < 0.01f ? _still + Time.deltaTime : 0f;
            if (_still < 0.5f && !_body.IsSleeping()) return;
            _reported = true;
            RestedAt = _body.position;
            EduRecorder recorder = GetComponent<EduRecorder>();
            if (recorder != null) recorder.Event("payload_landed", Where(_body.position));
            // More to deliver: this one stays where it lies, the next is on the hook.
            if (Kits <= 0) return;
            Kits--;
            Destroy(_body);
            _left.Add(_dropped);
            _dropped = null;
            Reload();
        }
    }
}
