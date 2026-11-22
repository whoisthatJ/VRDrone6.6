using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Pictures a second, on F10: the average of the last second and the slowest picture in it. For checking a school
    /// PC (EDU_PLAN §10) without any other tool. -show-fps on the command line starts with it shown.
    /// </summary>
    public sealed class EduFps : MonoBehaviour
    {
        // Numbers and units, the same in every language.
        private const string Format = "{0:0} fps   {1:0} ms";

        private Canvas _canvas;
        private TextMeshProUGUI _text;
        private float _since, _slowest;
        private int _frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("Pictures a second");
            DontDestroyOnLoad(go);
            var fps = go.AddComponent<EduFps>();
            foreach (string arg in System.Environment.GetCommandLineArgs())
                if (string.Equals(arg, "-show-fps", System.StringComparison.OrdinalIgnoreCase)) fps.Show(true);
        }

        private void Show(bool on)
        {
            if (on && _canvas == null)
            {
                _canvas = EduUi.Canvas("Pictures a second", 90);
                _canvas.transform.SetParent(transform, false);
                _canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false;
                _text = EduUi.Text(_canvas.transform, "", 16f, 1046f, 420f, 28f, 20f, new Color(0.6f, 1f, 0.6f));
            }
            if (_canvas != null) _canvas.gameObject.SetActive(on);
            _since = 0f;
            _frames = 0;
            _slowest = 0f;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f10Key.wasPressedThisFrame) Show(_canvas == null || !_canvas.gameObject.activeSelf);
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            _since += dt;
            _frames++;
            _slowest = Mathf.Max(_slowest, dt);
            if (_since < 1f) return;
            _text.SetText(Format, _frames / _since, _slowest * 1000f);
            _since = 0f;
            _frames = 0;
            _slowest = 0f;
        }
    }
}
