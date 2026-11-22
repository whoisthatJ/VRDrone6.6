using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Scans the place the simulator is in (EDU_PLAN §7, the location analyzer): rays straight down on a grid round
    /// the start point find the ground, what stands on it and how much free air there is above it. The result is the
    /// place's <see cref="LocationProfile"/>, from which scenarios lay themselves out.
    /// </summary>
    public static class EduLocationScan
    {
        /// <summary>The scan reaches this far above and below the start point.</summary>
        private const float Above = 400f, Below = 12f;

        public static LocationProfile Scan(string place, FlightFrame frame, double step = 3, int half = 50)
        {
            var profile = new LocationProfile { Place = place, Step = step, Half = half };
            int side = profile.Side, cells = side * side;
            profile.Ground = new double[cells];
            profile.Ceiling = new double[cells];
            profile.Top = new double[cells];
            Quaternion turn = Quaternion.Euler(0f, frame.HeadingDeg, 0f);
            var origin = new Vector3(frame.X, frame.Y, frame.Z);
            var hits = new RaycastHit[64];
            var heights = new List<float>();
            for (int c = 0; c < cells; c++)
            {
                profile.Centre(c, out double x, out double z);
                Vector3 at = origin + turn * new Vector3((float)x, 0f, (float)z);
                int n = Physics.RaycastNonAlloc(at + Vector3.up * Above, Vector3.down, hits, Above + Below, ~(1 << 2), QueryTriggerInteraction.Ignore);
                heights.Clear();
                for (int k = 0; k < n; k++)
                    // The drone itself, and anything that belongs to an exercise, is not the place.
                    if (hits[k].collider != null && hits[k].collider.GetComponentInParent<Ushqyr.Vehicle.QuadVehicle>() == null) heights.Add(hits[k].point.y - frame.Y);
                if (heights.Count == 0)
                {
                    profile.Ground[c] = double.NaN;
                    continue;
                }
                heights.Sort();
                // The ground is the lowest thing a ray from above stops on; what is within arm's reach above it stands
                // on it, what is higher is a roof (the hits are tops of things: a roof's own thickness is unknown).
                float ground = heights[0], top = ground, roof = float.PositiveInfinity;
                for (int k = 1; k < heights.Count; k++)
                {
                    if (heights[k] - top < 2.5f) top = heights[k];
                    else
                    {
                        roof = heights[k];
                        break;
                    }
                }
                profile.Ground[c] = Math.Round(ground, 2);
                float highest = heights[heights.Count - 1] - ground;
                profile.Top[c] = highest < 0.4f ? 0 : Math.Round(highest, 2);
                profile.Ceiling[c] = top - ground >= 0.4f ? 0 : float.IsPositiveInfinity(roof) ? LocationProfile.OpenSky : Math.Round(Math.Max(0f, roof - ground - 0.6f), 2);
            }
            // Walls and fences: thin things a ray from above misses. Between each cell and its neighbours to the east and
            // to the north a line is tried at walking height; where it is stopped, higher lines find how tall the wall is.
            profile.WallE = new double[cells];
            profile.WallN = new double[cells];
            for (int c = 0; c < cells; c++)
            {
                if (double.IsNaN(profile.Ground[c])) continue;
                int i = c % side, j = c / side;
                profile.Centre(c, out double x, out double z);
                Vector3 here = origin + turn * new Vector3((float)x, (float)profile.Ground[c], (float)z);
                if (i + 1 < side && !double.IsNaN(profile.Ground[c + 1]))
                    profile.WallE[c] = Wall(here, origin + turn * new Vector3((float)(x + step), (float)profile.Ground[c + 1], (float)z));
                if (j + 1 < side && !double.IsNaN(profile.Ground[c + side]))
                    profile.WallN[c] = Wall(here, origin + turn * new Vector3((float)x, (float)profile.Ground[c + side], (float)(z + step)));
            }
            profile.FindReach();
            profile.FindStructures();
            return profile;
        }

        private static readonly float[] WallHeights = { 1.2f, 2.5f, 4f, 6f, 9f, 12f, 16f, 22f, 30f, 45f };

        /// <summary>How tall the wall between two neighbouring points on the ground is: 0 for none.</summary>
        private static double Wall(Vector3 a, Vector3 b)
        {
            double wall = 0;
            foreach (float h in WallHeights)
            {
                Vector3 from = a + Vector3.up * h, to = b + Vector3.up * h;
                // Both ways: a wall made of one-sided faces stops a line from one side only.
                bool stopped = Blocked(from, to) || Blocked(to, from);
                if (!stopped) return wall;
                wall = h + 0.5;
            }
            return LocationProfile.WallToTheRoof;
        }

        private static bool Blocked(Vector3 from, Vector3 to)
        {
            if (!Physics.Linecast(from, to, out RaycastHit hit, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
            return hit.collider.GetComponentInParent<Ushqyr.Vehicle.QuadVehicle>() == null;
        }
    }
}
