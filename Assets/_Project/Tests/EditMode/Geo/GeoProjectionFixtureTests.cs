using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ushqyr.Track.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// The simulator's projection and the Python pipeline's projection are held together by one fixture file, made
    /// with a third implementation (pyproj): geo/tests/fixtures/projection_fixtures.json (LOCATIONS_PLAN.md §7, step 1).
    /// </summary>
    public class GeoProjectionFixtureTests
    {
        private struct Point { public double OriginLat, OriginLon, Distance, Lat, Lon, East, North; }

        private static List<Point> Load()
        {
            string text = File.ReadAllText("geo/tests/fixtures/projection_fixtures.json");
            var list = new List<Point>();
            foreach (Match m in Regex.Matches(text, @"\{[^{}]*\}"))
            {
                double F(string key) => double.Parse(Regex.Match(m.Value, "\"" + key + "\":[ ]*(-?[0-9.eE+-]+)").Groups[1].Value, CultureInfo.InvariantCulture);
                list.Add(new Point { OriginLat = F("origin_lat"), OriginLon = F("origin_lon"), Distance = F("distance"), Lat = F("lat"), Lon = F("lon"), East = F("east"), North = F("north") });
            }
            return list;
        }

        [Test]
        public void MatchesTheSharedFixtures()
        {
            var points = Load();
            Assert.AreEqual(120, points.Count);
            foreach (var p in points)
            {
                var (e, n) = new GeoProjection(p.OriginLat, p.OriginLon).ToLocal(p.Lat, p.Lon);
                double err = Math.Sqrt((e - p.East) * (e - p.East) + (n - p.North) * (n - p.North));
                Assert.Less(err, p.Distance <= 2500 ? 0.01 : 0.10, $"{p.Lat},{p.Lon} at {p.Distance} m");
            }
        }

        [Test]
        public void RoundTripsToLatitudeAndLongitude()
        {
            foreach (var p in Load())
            {
                var (lat, lon) = new GeoProjection(p.OriginLat, p.OriginLon).ToLatLon(p.East, p.North);
                Assert.Less(Math.Abs(lat - p.Lat), 1e-7);
                Assert.Less(Math.Abs(lon - p.Lon), 1e-7);
            }
        }
    }
}
