using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>The sea beyond the far view (LOCATIONS_PLAN.md §14, L5): drawn on from the edge of the data, facing up.</summary>
    public class SeaTests
    {
        [Test]
        public void TheSeaGoesOnPastTheEdgeOfTheDataAndOnlyThere()
        {
            // a sea that fills the west half of a 2 km square: three of its sides lie on the edge, the shore does not
            var outer = new[] { new Vector2(-1000, -1000), new Vector2(0, -1000), new Vector2(0, 1000), new Vector2(-1000, 1000) };
            foreach (bool turned in new[] { false, true })
            {
                var ring = (Vector2[])outer.Clone();
                if (turned) System.Array.Reverse(ring);
                var b = new GeoMeshBuilder();
                WaterLayer.Offing(b, ring, -28f, GeoPalette.Uv("water"));
                var mesh = b.ToMesh("sea");
                try
                {
                    Assert.AreEqual(3 * 4, mesh.vertexCount, "the three sides that lie on the edge; the shore, whose ends do, is not one");
                    float far = 0f;
                    foreach (var v in mesh.vertices) { Assert.AreEqual(-28f, v.y, 1e-3f); Assert.LessOrEqual(v.x, 0.01f); far = Mathf.Max(far, -v.x); }
                    Assert.AreEqual(1000f * WaterLayer.OffingScale, far, 1f);
                    foreach (var n in mesh.normals) Assert.Greater(n.y, 0.99f);
                }
                finally { Object.DestroyImmediate(mesh); }
            }
        }
    }
}
