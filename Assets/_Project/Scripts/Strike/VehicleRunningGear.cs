using UnityEngine;

namespace Ushqyr.Strike
{
    /// <summary>
    /// Wheels that turn and track runs that slide as a range vehicle drives.
    /// <para>This component is saved in the Strike Range scene (the vehicles of the camp), so it lives in a file of
    /// its own name: a component kept in a scene whose class sits in another class's file has no script asset to
    /// point at, Unity then writes a script object into the scene itself, and a built player cannot read that scene
    /// ("the file level10 is corrupted"). A test keeps script objects out of the scenes.</para>
    /// </summary>
    public sealed class VehicleRunningGear : MonoBehaviour
    {
        [SerializeField] private Transform[] wheels;
        [SerializeField] private float[] radii;
        [SerializeField] private Transform trackTop, trackBottom;
        private float _distance;

        public void Set(Transform[] wheelTransforms, float[] wheelRadii, Transform top, Transform bottom)
        {
            wheels = wheelTransforms;
            radii = wheelRadii;
            trackTop = top;
            trackBottom = bottom;
        }

        /// <summary>Turns the wheels and runs the tracks for <paramref name="metres"/> driven forwards (negative: back).</summary>
        public void Advance(float metres)
        {
            _distance += metres;
            if (wheels != null)
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i] != null) wheels[i].localRotation = Quaternion.Euler(_distance / Mathf.Max(0.05f, radii[i]) * Mathf.Rad2Deg, 0f, 0f);
            // Over the ground the bottom run stands still, so on the hull it slides back; the top run slides forward.
            float slide = Mathf.Repeat(_distance, VehicleKit.CleatPitch);
            if (trackTop != null) trackTop.localPosition = new Vector3(0f, 0f, slide);
            if (trackBottom != null) trackBottom.localPosition = new Vector3(0f, 0f, -slide);
        }
    }
}
