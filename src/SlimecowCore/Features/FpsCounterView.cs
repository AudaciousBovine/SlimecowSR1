using InControl;
using TMPro;
using UnityEngine;

namespace SlimecowCore.Features
{
    // [CHANGED] Measures FPS and updates the counter text.
    // [SOURCE] Frame counting over an interval is the usual Unity FPS-counter approach;
    //          TMP_Text.SetText(format, float...) formats without allocating (TextMeshPro API).
    // [PERFORMANCE] Per frame: one add, one float add, one key check. Text rebuilt only every `interval` seconds.

    /// <summary>Lives on the FPS counter object. Counts frames and refreshes the text periodically.</summary>
    internal sealed class FpsCounterView : MonoBehaviour
    {
        private const string FormatFps = "{0:0} FPS";
        private const string FormatFpsMs = "{0:0} FPS ({1:1} ms)";

        public TMP_Text Text;
        public float Interval = 0.5f;
        public bool ShowFrameTime;
        public PlayerAction ToggleAction; // may be null

        private int _frames;
        private float _elapsed;

        private void Update()
        {
            if (ToggleAction != null && ToggleAction.WasPressed) Text.enabled = !Text.enabled;

            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < Interval) return;

            float fps = _frames / _elapsed;
            if (ShowFrameTime) Text.SetText(FormatFpsMs, fps, 1000f * _elapsed / _frames);
            else Text.SetText(FormatFps, fps);

            _frames = 0;
            _elapsed = 0f;
        }
    }
}
