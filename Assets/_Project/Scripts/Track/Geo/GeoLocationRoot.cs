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
        public string[] streetIds = new string[0];
        public string[] buildingIds = new string[0];
        public string[] skippedNotes = new string[0];
    }
}
