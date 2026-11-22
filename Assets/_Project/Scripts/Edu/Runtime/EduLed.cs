using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The drone's signal light, set from a program (EDU_PLAN §8, extras): a lamp under the body that glows in the
    /// colour asked for and lights the ground a little. Black is off. It goes out when a new attempt starts.
    /// </summary>
    public sealed class EduLed : MonoBehaviour
    {
        public const string Note = "led";

        private Light _light;
        private Renderer _lamp;
        private MaterialPropertyBlock _block;

        public Color Colour { get; private set; } = Color.black;

        public static EduLed On(GameObject drone)
        {
            EduLed led = drone.GetComponent<EduLed>();
            return led != null ? led : drone.AddComponent<EduLed>();
        }

        public void Set(Color colour)
        {
            colour.a = 1f;
            Colour = colour;
            bool on = colour.maxColorComponent > 0.02f;
            if (_lamp == null && on)
            {
                GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.name = "Signal light";
                Destroy(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                lamp.transform.localScale = Vector3.one * 0.09f;
                _lamp = lamp.GetComponent<Renderer>();
                _lamp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null) _lamp.sharedMaterial = new Material(shader);
                _light = lamp.AddComponent<Light>();
                _light.type = LightType.Point;
                _light.range = 6f;
                _light.shadows = LightShadows.None;
                _block = new MaterialPropertyBlock();
            }
            if (_lamp == null) return;
            _lamp.gameObject.SetActive(on);
            if (!on) return;
            _light.color = colour;
            _light.intensity = 4f;
            _block.SetColor("_BaseColor", colour);
            _lamp.SetPropertyBlock(_block);
        }
    }
}
