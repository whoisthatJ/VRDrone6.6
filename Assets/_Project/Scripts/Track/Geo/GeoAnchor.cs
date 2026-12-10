using UnityEngine;

namespace Ushqyr.Geo
{
    /// <summary>
    /// A hand-made object of a generated location (a landmark): where on Earth it stands and what it is. The
    /// generator puts the object's model at this place and leaves out the generic buildings it replaces.
    /// </summary>
    public sealed class GeoAnchor : MonoBehaviour
    {
        public string landmarkId;
        public string nameKk, nameRu, nameEn;
        /// <summary>A, B or C (LOCATIONS_PLAN.md §9).</summary>
        public string tier;
        /// <summary>faithful, inspired or mass. Faithful only with an approved row in the rights register.</summary>
        public string mode;
        public double latitude, longitude;
        /// <summary>Degrees clockwise from north that the object's front faces.</summary>
        public float heading;
        /// <summary>Map ids of the building outlines this object stands in place of.</summary>
        public string[] replaces = new string[0];
        /// <summary>How much of the model's ground outline and the mapped outline is common to both (0…1); 1 when it replaces nothing.</summary>
        public float outlineOverlap = 1f;
    }
}
