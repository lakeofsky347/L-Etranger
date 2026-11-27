using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Marks a 3D prop or actor in the world as physically inspectable/interactable via [E].
    /// </summary>
    public class WorldInteractable : MonoBehaviour
    {
        [SerializeField] public string interactId;
        [SerializeField] public string promptLabel;
        [SerializeField] private bool enableFocusPulse = true;
        [SerializeField] private float focusScaleBoost = 1.022f;

        private Vector3 _baseLocalScale;
        private bool _hasCapturedScale;
        private bool _isFocused;

        public string EffectivePrompt =>
            string.IsNullOrWhiteSpace(promptLabel) ? interactId : promptLabel;

        public bool IsFocused => _isFocused;

        private void Awake()
        {
            CaptureBaseScale();
        }

        private void OnEnable()
        {
            CaptureBaseScale();
            _isFocused = false;
        }

        private void OnDisable()
        {
            _isFocused = false;
            if (_hasCapturedScale)
            {
                transform.localScale = _baseLocalScale;
            }
        }

        public void Configure(string id, string label)
        {
            interactId = id;
            promptLabel = label;
            CaptureBaseScale();
        }

        public void SetFocused(bool focused)
        {
            if (_isFocused == focused) return;
            CaptureBaseScale();
            _isFocused = focused;
            if (!focused && _hasCapturedScale)
            {
                transform.localScale = _baseLocalScale;
            }
        }

        private void Update()
        {
            if (!enableFocusPulse || !_hasCapturedScale) return;

            if (_isFocused)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                float scale = Mathf.Lerp(1f, focusScaleBoost, 0.45f + 0.55f * wave);
                transform.localScale = Vector3.Lerp(transform.localScale, _baseLocalScale * scale, Time.unscaledDeltaTime * 12f);
            }
            else if ((transform.localScale - _baseLocalScale).sqrMagnitude > 0.000001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _baseLocalScale, Time.unscaledDeltaTime * 14f);
            }
        }

        private void CaptureBaseScale()
        {
            if (_hasCapturedScale) return;
            _baseLocalScale = transform.localScale;
            _hasCapturedScale = true;
        }
    }
}
