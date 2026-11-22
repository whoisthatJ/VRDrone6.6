using System;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Watches one ball at one ring and says when it has gone through (F9A.8.4): the <b>whole</b> ball through the
    /// <b>whole</b> ring, from the field's side towards the baseline behind the ring. Coming back through from behind,
    /// passing beside or over the ring, or brushing through with part of the ball outside the opening is no pass.
    /// <para>The field's frame: x across, y up, z along the field from the centre. A ring stands at z = ±RingZ and is
    /// entered moving away from the centre. Fed with the ball's centre as often as it is known; a fast ball's way
    /// between two readings is walked in steps of two centimetres, so no pass is jumped over.</para>
    /// </summary>
    public sealed class SoccerGoalWatch
    {
        private enum Where { Unknown, Front, InsideClean, Spoiled, Behind }

        private readonly double _ringZ, _ringY, _half, _clear, _side;
        private Where _where = Where.Unknown;
        private bool _has;
        private double _x, _y, _z;

        /// <param name="k">The subclass: its ring and field.</param>
        /// <param name="ballRadius">The ball's own radius (a ball may be up to the tolerance bigger than nominal).</param>
        /// <param name="positiveEnd">True for the ring at +z, false for the one at −z.</param>
        public SoccerGoalWatch(SoccerClass k, double ballRadius, bool positiveEnd)
        {
            _side = positiveEnd ? 1 : -1;
            _ringZ = k.RingZ;
            _ringY = k.RingHeight;
            // The stretch along the field in which some part of the ball is level with the ring.
            _half = k.RingThickness / 2 + ballRadius;
            // How far the ball's centre may be from the ring's axis with the whole ball still inside the opening.
            _clear = k.RingInner / 2 - ballRadius;
        }

        /// <summary>True while the ball is level with the ring (some part of it between the ring's two faces).</summary>
        public bool InRing => _where == Where.InsideClean || _where == Where.Spoiled;

        /// <summary>True while the ball is inside the opening and has come in from the field's side.</summary>
        public bool PassingCleanly => _where == Where.InsideClean;

        public void Reset()
        {
            _where = Where.Unknown;
            _has = false;
        }

        /// <summary>Takes the ball's centre. True at the reading with which a whole pass through the ring is complete.</summary>
        public bool Feed(double x, double y, double z)
        {
            bool through = false;
            if (!_has)
            {
                Step(x, y, z);
                _has = true;
            }
            else
            {
                double dx = x - _x, dy = y - _y, dz = z - _z;
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy + dz * dz) / 0.02));
                if (steps > 2000) steps = 2000; // a ball that was put somewhere else: not a flight through anything
                for (int i = 1; i <= steps; i++)
                {
                    double t = (double)i / steps;
                    through |= Step(_x + dx * t, _y + dy * t, _z + dz * t);
                }
            }
            _x = x;
            _y = y;
            _z = z;
            return through;
        }

        private bool Step(double x, double y, double z)
        {
            double along = z * _side - _ringZ; // below zero on the field's side of the ring
            double off = Math.Sqrt(x * x + (y - _ringY) * (y - _ringY));
            if (along < -_half)
            {
                _where = Where.Front;
                return false;
            }
            if (along > _half)
            {
                bool through = _where == Where.InsideClean;
                _where = Where.Behind;
                return through;
            }
            // Level with the ring: clean only if it came from the field's side and the whole ball is in the opening.
            if (_where == Where.Front || _where == Where.InsideClean) _where = off <= _clear ? Where.InsideClean : Where.Spoiled;
            else _where = Where.Spoiled;
            return false;
        }
    }
}
