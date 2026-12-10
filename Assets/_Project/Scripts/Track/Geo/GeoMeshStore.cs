using UnityEngine;

namespace Ushqyr.Geo
{
    /// <summary>
    /// The file that holds one layer's meshes of a generated location (D-L53). It carries nothing itself: being the
    /// file's main object, it makes Unity keep the whole file in binary form, at half the size of the text form,
    /// whatever the project's setting. The meshes are generated, never edited or compared by hand.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class GeoMeshStore : ScriptableObject
    {
        public string locationId;
        public string layer;
        public int meshes;
    }
}
