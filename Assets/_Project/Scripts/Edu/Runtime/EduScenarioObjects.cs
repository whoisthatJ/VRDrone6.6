using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Moves a person or a vehicle of a scenario along its line of points (EDU_PLAN §7), by the clock of the attempt:
    /// where it is at a moment of the flight is the same in the game, in the replay and in the grade
    /// (<see cref="MovingPath"/>). Before the pilot starts it stands at the beginning.
    /// </summary>
    public sealed class EduMover : MonoBehaviour
    {
        private readonly List<double[]> _path = new List<double[]>();
        private double _speed, _start;
        private bool _loop;
        private float _lift;

        /// <summary>The points are in the activity's frame, as the mover's parent is.</summary>
        public void Configure(List<double[]> path, double speed, bool loop, double start, float lift)
        {
            _path.Clear();
            if (path != null) _path.AddRange(path);
            _speed = speed;
            _loop = loop;
            _start = start;
            _lift = lift;
            Place(0);
        }

        private void Place(double clock)
        {
            if (_path.Count == 0) return;
            MovingPath.At(_path, _speed, clock - _start, _loop, out double x, out double y, out double z, out double heading);
            transform.localPosition = new Vector3((float)x, (float)y + _lift, (float)z);
            transform.localRotation = Quaternion.Euler(0f, (float)heading, 0f);
        }

        private void Update()
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            EduReplayViewer replay = EduReplayViewer.Current;
            // In a replay the scene follows the replay's own clock.
            double clock = replay != null && replay.Playback != null ? replay.Playback.Time : runner != null && runner.State == EduActivityRunner.Phase.Flying ? runner.Clock : 0;
            Place(clock);
        }
    }

    /// <summary>A person who waves: one arm swings above the head.</summary>
    public sealed class EduWave : MonoBehaviour
    {
        public Transform Arm;
        private float _phase;

        private void Start() => _phase = (Mathf.Abs(transform.position.GetHashCode()) & 255) / 40f;

        private void Update()
        {
            if (Arm != null) Arm.localRotation = Quaternion.Euler(0f, 0f, 150f + 35f * Mathf.Sin(Time.time * 5f + _phase));
        }
    }

    /// <summary>A flame that flickers.</summary>
    public sealed class EduFlicker : MonoBehaviour
    {
        private Vector3 _size;
        private float _phase;

        private void Start()
        {
            _size = transform.localScale;
            _phase = (Mathf.Abs(transform.position.GetHashCode()) & 255) / 20f;
        }

        private void Update()
        {
            float k = 1f + 0.18f * Mathf.Sin(Time.time * 9f + _phase) + 0.1f * Mathf.Sin(Time.time * 23f + _phase * 2f);
            transform.localScale = new Vector3(_size.x * (2f - k), _size.y * k, _size.z * (2f - k));
        }
    }

    /// <summary>Water that rises through the attempt (a flood): so many metres a minute, up to a highest level.</summary>
    public sealed class EduWater : MonoBehaviour
    {
        public float StartY, RisePerMinute, HighestRise;

        private void Update()
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            EduReplayViewer replay = EduReplayViewer.Current;
            double clock = replay != null && replay.Playback != null ? replay.Playback.Time : runner != null && runner.State != EduActivityRunner.Phase.Briefing ? runner.Clock : 0;
            Vector3 p = transform.localPosition;
            p.y = StartY + Mathf.Min(HighestRise, RisePerMinute * (float)clock / 60f);
            transform.localPosition = p;
        }
    }
}
