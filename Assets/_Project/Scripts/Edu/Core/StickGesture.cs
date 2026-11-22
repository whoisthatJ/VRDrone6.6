using System;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Working a screen with the right stick of a radio (or of any controller), as the menus of a flight controller
    /// are worked: the stick pushed fully one way and held is a choice. The stick has to be let back to the middle
    /// before the first choice and between two, so a stick still held over from the flight chooses nothing.
    /// </summary>
    public sealed class StickGesture
    {
        public const int None = 0, Right = 1, Left = 2, Forward = 3, Back = 4;
        /// <summary>The stick counts as pushed past this, and as let go under <see cref="Middle"/>.</summary>
        public const float Pushed = 0.8f, Middle = 0.3f;
        /// <summary>How long it has to be held, seconds.</summary>
        public const double Hold = 0.5;

        private bool _ready;
        private int _way;
        private double _held;

        /// <summary>Forget everything: a new screen starts from a stick in the middle.</summary>
        public void Reset()
        {
            _ready = false;
            _way = None;
            _held = 0;
        }

        /// <summary>One look at the stick; gives a choice once, at the moment it has been held long enough.</summary>
        public int Tick(float roll, float pitch, double dt)
        {
            float ar = Math.Abs(roll), ap = Math.Abs(pitch);
            if (ar < Middle && ap < Middle)
            {
                _ready = true;
                _way = None;
                _held = 0;
                return None;
            }
            if (!_ready) return None;
            // One way only: a stick pushed into a corner is no choice.
            int way = ar >= Pushed && ap < Middle ? (roll > 0 ? Right : Left) : ap >= Pushed && ar < Middle ? (pitch > 0 ? Forward : Back) : None;
            if (way == None || way != _way)
            {
                _way = way;
                _held = 0;
                return None;
            }
            _held += dt;
            if (_held < Hold) return None;
            _ready = false; // until the stick is let go
            _way = None;
            _held = 0;
            return way;
        }
    }
}
