using System;
using UnityEngine;

namespace Ushqyr.Geo
{
    /// <summary>The names of a generated location for its map: streets, water, squares and named places, in three languages.</summary>
    public sealed class GeoLabels : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string id, kind;
            /// <summary>Metres east and north of the location's origin.</summary>
            public float east, north;
            /// <summary>Degrees clockwise from north, along the feature.</summary>
            public float heading;
            public string kk, ru, en;
        }

        /// <summary>A street-name plate that stands in the scene: what it says and where its board is.</summary>
        [Serializable]
        public struct Plate
        {
            public string id, text;
            public Vector3 position;
        }

        public Entry[] entries = new Entry[0];
        public Plate[] plates = new Plate[0];
    }
}
