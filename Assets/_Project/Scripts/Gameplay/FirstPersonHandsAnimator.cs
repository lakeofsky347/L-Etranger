using UnityEngine;

namespace Outstander.Gameplay
{
    public enum HeldItemMode
    {
        None,
        Cigarette,
        Revolver
    }

    /// <summary>
    /// Animates Meursault's unbound first-person cool grey-white hands with breathing sway,
    /// item transitions (None / Cigarette / Revolver), heat/vertigo tremor, and revolver recoil.
    /// </summary>
    public class FirstPersonHandsAnimator : MonoBehaviour
    {
        [SerializeField] private Transform leftHandRoot;
        [SerializeField] private Transform rightHandRoot;
        [SerializeField] private GameObject cigaretteObj;
        [SerializeField] private GameObject revolverObj;

        private Vector3 _leftRestPos;
        private Quaternion _leftRestRot;
        private Vector3 _rightRestPos;
        private Quaternion _rightRestRot;
        private bool _posesCaptured;

        private HeldItemMode _currentMode = HeldItemMode.None;
        private float _tremorIntensity;
        private float _recoilAmount;
        private float _recoilVelocity;
        private float _modeBlend;

        private void Awake()
        {
            CaptureRestPoses();
            ApplyItemVisibility();
        }

        public void Initialize(Transform leftHand, Transform rightHand, GameObject cigarette, GameObject revolver)
        {
            leftHandRoot = leftHand;
            rightHandRoot = rightHand;
            cigaretteObj = cigarette;
            revolverObj = revolver;
            _posesCaptured = false;
            CaptureRestPoses();
            ApplyItemVisibility();
        }

        public void SetHeldItem(HeldItemMode mode)
        {
            _currentMode = mode;
            ApplyItemVisibility();
        }

        public void SetTremor(float intensity01)
        {
            _tremorIntensity = Mathf.Clamp01(intensity01);
        }

        public void TriggerRecoil()
        {
            _recoilAmount = 1.0f;
            _recoilVelocity = 0f;
        }

        private void CaptureRestPoses()
        {
            if (_posesCaptured) return;
            if (leftHandRoot != null)
            {
                _leftRestPos = leftHandRoot.localPosition;
                _leftRestRot = leftHandRoot.localRotation;
            }
            if (rightHandRoot != null)
            {
                _rightRestPos = rightHandRoot.localPosition;
                _rightRestRot = rightHandRoot.localRotation;
            }
            _posesCaptured = leftHandRoot != null || rightHandRoot != null;
        }

        private void ApplyItemVisibility()
        {
            if (cigaretteObj != null)
            {
                cigaretteObj.SetActive(_currentMode == HeldItemMode.Cigarette);
            }
            if (revolverObj != null)
            {
                revolverObj.SetActive(_currentMode == HeldItemMode.Revolver);
            }
        }

        private void Update()
        {
            if (!_posesCaptured) CaptureRestPoses();

            float dt = Time.deltaTime;
            float t = Time.time;

            // Smooth spring decay for gunshot recoil
            if (_recoilAmount > 0.0005f || Mathf.Abs(_recoilVelocity) > 0.0005f)
            {
                _recoilAmount = Mathf.SmoothDamp(_recoilAmount, 0f, ref _recoilVelocity, 0.14f, 12f, dt);
            }
            else
            {
                _recoilAmount = 0f;
            }

            // Subtle breathing sway
            float breathY = Mathf.Sin(t * 1.65f) * 0.007f;
            float breathX = Mathf.Cos(t * 0.85f) * 0.004f;
            float breathRoll = Mathf.Sin(t * 1.15f) * 1.4f;

            // Multi-frequency heat/vertigo tremor
            Vector3 tremorOffsetL = Vector3.zero;
            Vector3 tremorOffsetR = Vector3.zero;
            Vector3 tremorEulerR = Vector3.zero;
            if (_tremorIntensity > 0.01f)
            {
                float amp = _tremorIntensity * 0.012f;
                tremorOffsetL = new Vector3(
                    Mathf.Sin(t * 21.3f) * amp * 0.7f,
                    Mathf.Cos(t * 26.7f) * amp * 0.7f,
                    Mathf.Sin(t * 18.1f) * amp * 0.4f);

                float rMult = _currentMode == HeldItemMode.Revolver ? 1.35f : 0.9f;
                tremorOffsetR = new Vector3(
                    Mathf.Cos(t * 24.5f) * amp * rMult,
                    Mathf.Sin(t * 29.1f) * amp * rMult,
                    Mathf.Cos(t * 19.7f) * amp * 0.5f * rMult);
                tremorEulerR = new Vector3(
                    Mathf.Sin(t * 22.9f) * 2.6f * _tremorIntensity,
                    Mathf.Cos(t * 19.3f) * 2.0f * _tremorIntensity,
                    Mathf.Sin(t * 27.4f) * 3.1f * _tremorIntensity);
            }

            // Target stance offsets per HeldItemMode
            Vector3 targetOffsetL = Vector3.zero;
            Vector3 targetEulerL = Vector3.zero;
            Vector3 targetOffsetR = Vector3.zero;
            Vector3 targetEulerR = Vector3.zero;

            switch (_currentMode)
            {
                case HeldItemMode.Cigarette:
                {
                    // Gentle rhythmic cigarette draw drift
                    float drawCycle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.42f)), 6f);
                    targetOffsetL = new Vector3(0.045f, 0.032f + drawCycle * 0.045f, 0.015f - drawCycle * 0.05f);
                    targetEulerL = new Vector3(-16f - drawCycle * 12f, 18f, -10f);
                    targetOffsetR = new Vector3(0.01f, -0.025f, -0.01f);
                    targetEulerR = new Vector3(8f, -6f, 4f);
                    break;
                }
                case HeldItemMode.Revolver:
                {
                    // Right hand raised forward gripping sculpted revolver, left hand steadying low
                    targetOffsetL = new Vector3(0.06f, -0.035f, -0.03f);
                    targetEulerL = new Vector3(14f, 14f, -8f);
                    targetOffsetR = new Vector3(-0.075f, 0.055f, 0.055f);
                    targetEulerR = new Vector3(-10f, -8f, -4f);
                    break;
                }
                default:
                {
                    // Relaxed unbound hands visible above letterbox
                    targetOffsetL = Vector3.zero;
                    targetEulerL = Vector3.zero;
                    targetOffsetR = Vector3.zero;
                    targetEulerR = Vector3.zero;
                    break;
                }
            }

            // Recoil kickback & muzzle pitch climb on right hand
            Vector3 recoilPos = new Vector3(0f, _recoilAmount * 0.055f, -_recoilAmount * 0.095f);
            Vector3 recoilEuler = new Vector3(-_recoilAmount * 34f, _recoilAmount * 4f, _recoilAmount * 8f);

            float lerpSpeed = Mathf.Clamp01(dt * 8.5f);
            if (leftHandRoot != null)
            {
                Vector3 desiredPosL = _leftRestPos + targetOffsetL + new Vector3(breathX, breathY, 0f) + tremorOffsetL;
                Quaternion desiredRotL = _leftRestRot * Quaternion.Euler(targetEulerL + new Vector3(0f, 0f, breathRoll));
                leftHandRoot.localPosition = Vector3.Lerp(leftHandRoot.localPosition, desiredPosL, lerpSpeed);
                leftHandRoot.localRotation = Quaternion.Slerp(leftHandRoot.localRotation, desiredRotL, lerpSpeed);
            }

            if (rightHandRoot != null)
            {
                Vector3 desiredPosR = _rightRestPos + targetOffsetR + new Vector3(-breathX, breathY, 0f) + tremorOffsetR + recoilPos;
                Quaternion desiredRotR = _rightRestRot * Quaternion.Euler(targetEulerR + new Vector3(0f, 0f, -breathRoll) + tremorEulerR + recoilEuler);
                float rSpeed = _recoilAmount > 0.1f ? Mathf.Clamp01(dt * 24f) : lerpSpeed;
                rightHandRoot.localPosition = Vector3.Lerp(rightHandRoot.localPosition, desiredPosR, rSpeed);
                rightHandRoot.localRotation = Quaternion.Slerp(rightHandRoot.localRotation, desiredRotR, rSpeed);
            }
        }
    }
}
