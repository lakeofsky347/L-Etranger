using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Starts a Humanoid character Animator immediately in its canonical pose state on Frame 0
    /// (preventing any A-Pose/T-Pose flash), calibrates seated hip alignment on 0.46m chairs/benches,
    /// staggers animation phases, adds subtle living micro-breathing & gentle head LookAt toward the player,
    /// and exposes smooth runtime PlayState(...) crossfading.
    /// </summary>
    public class ActorPoseInitializer : MonoBehaviour
    {
        [SerializeField] private string initialStateName = "Idle_Stand";
        [SerializeField] private float phaseOffset = -1f;
        [SerializeField] private float playbackSpeed = 1f;
        [SerializeField] private bool isSeated;
        [SerializeField] private Vector3 seatOffset = Vector3.zero;
        [SerializeField] private bool enableMicroBreathing = true;
        [SerializeField] private bool enableGentleHeadLookAt = true;
        [SerializeField] private float lookAtRadius = 4.5f;

        public string InitialStateName => initialStateName;
        public bool IsSeated => isSeated;
        public Vector3 SeatOffset => seatOffset;

        private Animator _animator;
        private Transform _spineBone;
        private Transform _headBone;
        private string _currentStateName;
        private float _breathPhase;
        private float _lookWeight;
        private Transform _temporaryLookTarget;
        private Vector3 _baseAnimLocalPos;
        private bool _basePosCaptured;

        public void Configure(
            string stateName,
            float normalizedPhase = -1f,
            float speed = 1f,
            bool seated = false,
            Vector3? seatLocalOffset = null,
            bool headLookAt = true)
        {
            initialStateName = stateName;
            phaseOffset = normalizedPhase;
            playbackSpeed = speed;
            isSeated = seated;
            seatOffset = seatLocalOffset ?? Vector3.zero;
            enableGentleHeadLookAt = headLookAt;
            ApplySeatOffsetNow();
        }

        public void SetDefaultState(string stateName)
        {
            if (!string.IsNullOrEmpty(stateName))
            {
                initialStateName = stateName;
            }
        }

        public void SetSeatedMode(bool seated, Vector3 seatLocalOffset)
        {
            isSeated = seated;
            seatOffset = seated ? seatLocalOffset : Vector3.zero;
            ApplySeatOffsetNow();
        }

        private void Awake()
        {
            CacheReferences();
            ApplySeatOffsetNow();
        }

        private void OnEnable()
        {
            CacheReferences();
            ApplySeatOffsetNow();
            ApplyInitialState();
        }

        private void Start()
        {
            CacheReferences();
            ApplySeatOffsetNow();
            ApplyInitialState();
        }

        private void CacheReferences()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>(true);
            }
            if (_animator != null)
            {
                if (!_basePosCaptured)
                {
                    _baseAnimLocalPos = _animator.transform.localPosition;
                    _basePosCaptured = true;
                }
                if (_animator.isHuman)
                {
                    if (_spineBone == null)
                    {
                        _spineBone = _animator.GetBoneTransform(HumanBodyBones.Chest)
                            ?? _animator.GetBoneTransform(HumanBodyBones.Spine);
                    }
                    if (_headBone == null)
                    {
                        _headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
                    }
                }
            }
            _breathPhase = Mathf.Repeat(Mathf.Abs(transform.position.x * 0.43f + transform.position.z * 0.61f), 6.283f);
        }

        public void ApplySeatOffsetNow()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>(true);
            }
            if (_animator == null) return;

            if (!_basePosCaptured)
            {
                _baseAnimLocalPos = Vector3.zero;
                _basePosCaptured = true;
            }
            _animator.transform.localPosition = isSeated ? (_baseAnimLocalPos + seatOffset) : _baseAnimLocalPos;
        }

        private void ApplyInitialState()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null || string.IsNullOrEmpty(initialStateName))
            {
                return;
            }

            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.applyRootMotion = false;
            _animator.speed = playbackSpeed;

            int stateHash = Animator.StringToHash(initialStateName);
            string resolvedState = initialStateName;
            if (!_animator.HasState(0, stateHash))
            {
                resolvedState = "Idle_Stand";
                stateHash = Animator.StringToHash(resolvedState);
                if (!_animator.HasState(0, stateHash))
                {
                    return;
                }
            }

            float phase = phaseOffset >= 0f
                ? Mathf.Repeat(phaseOffset, 1f)
                : Mathf.Repeat(Mathf.Abs(transform.position.x * 0.17f + transform.position.z * 0.29f), 1f);

            _currentStateName = resolvedState;
            _animator.Play(stateHash, 0, phase);
            _animator.Update(0f);
        }

        public void PlayState(string stateName, float crossFadeDuration = 0.2f)
        {
            if (string.IsNullOrEmpty(stateName)) return;
            CacheReferences();
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            int stateHash = Animator.StringToHash(stateName);
            if (!_animator.HasState(0, stateHash)) return;
            _currentStateName = stateName;
            _animator.CrossFadeInFixedTime(stateHash, crossFadeDuration, 0);
        }

        public void RevertToInitialState(float crossFadeDuration = 0.25f)
        {
            PlayState(initialStateName, crossFadeDuration);
        }

        public void SetTemporaryLookTarget(Transform target)
        {
            _temporaryLookTarget = target;
        }

        public void ClearTemporaryLookTarget()
        {
            _temporaryLookTarget = null;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _animator == null || !_animator.isHuman) return;
            if (string.Equals(_currentStateName, "Musa_Collapse", System.StringComparison.OrdinalIgnoreCase)) return;

            // 1. Subtle living micro-breathing on chest/spine
            if (enableMicroBreathing && _spineBone != null)
            {
                float breath = Mathf.Sin(Time.time * 1.45f + _breathPhase);
                _spineBone.localRotation *= Quaternion.Euler(breath * 1.25f, 0f, breath * 0.35f);
            }

            // 2. Gentle clamped head LookAt toward approaching player or active dialogue speaker
            if (!enableGentleHeadLookAt || _headBone == null) return;

            Transform lookTarget = _temporaryLookTarget;
            if (lookTarget == null && Camera.main != null)
            {
                lookTarget = Camera.main.transform;
            }

            float targetWeight = 0f;
            Vector3 localDir = Vector3.forward;
            if (lookTarget != null)
            {
                Vector3 toTarget = lookTarget.position - _headBone.position;
                float dist = toTarget.magnitude;
                if (dist > 0.35f && dist < lookAtRadius)
                {
                    localDir = transform.InverseTransformDirection(toTarget / dist);
                    if (localDir.z > 0.28f)
                    {
                        targetWeight = Mathf.InverseLerp(lookAtRadius, 1.2f, dist);
                    }
                }
            }

            _lookWeight = Mathf.Lerp(_lookWeight, targetWeight, Time.deltaTime * 4.0f);
            if (_lookWeight > 0.01f)
            {
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -22f, 22f) * _lookWeight;
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -10f, 10f) * _lookWeight;
                _headBone.localRotation *= Quaternion.Euler(pitch, yaw, 0f);
            }
        }
    }
}
