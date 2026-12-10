using UnityEngine;

namespace Ushqyr.Geo
{
    /// <summary>
    /// Sits on the root of a generated location and says what it was generated from: which geodatabase (by its content
    /// hash), by which generator version, and which map features are present. Authored content refers to map features
    /// by these ids, never to generated objects directly (LOCATIONS_PLAN.md §8).
    /// </summary>
    public sealed class GeoLocationRoot : MonoBehaviour
    {
        public string locationId;
        public string contentHash;
        public int generatorVersion;
        public double originLat, originLon, originAlt;
        public float coreAreaM2;
        /// <summary>Free flight: metres from the origin where the world ends, and the highest the pilot may fly (scene height); 0 = not set.</summary>
        public float flightRadius, flightCeiling;
        public string[] streetIds = new string[0];
        public string[] buildingIds = new string[0];
        public string[] skippedNotes = new string[0];
    }
}
