using UnityEngine;

namespace Outstander.Gameplay
{
    public enum ActorImpulse
    {
        SlamLectern,
        FlinchBack,
        EmphaticNod,
        PuppetYank,
        RecoilStagger
    }

    /// <summary>
    /// Starts a Humanoid character Animator immediately in its canonical pose state on Frame 0
    /// (preventing any A-Pose/T-Pose flash), calibrates seated hip alignment on 0.46m chairs/benches,
    /// staggers animation phases, drives dual-harmonic living breathing & gentle head-led smooth yaw turning,
    /// applies 2nd-order spring-damper physical impulses, and exposes smooth runtime PlayState(...) crossfading.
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
        private Transform _hipsBone;
        private Transform _spineBone;
        private Transform _headBone;
        private Transform _leftShoulderBone;
        private Transform _rightShoulderBone;
        private string _currentStateName;
        private float _breathPhase;
        private float _lookWeight;
        private Transform _temporaryLookTarget;
        private Vector3 _baseAnimLocalPos;
        private bool _basePosCaptured;

        // Smooth damped yaw facing override (head leads via LookAt, actor root follows via damped Slerp)
        private bool _hasFacingOverride;
        private bool _returningToBaseFacing;
        private bool _hasSavedFacing;
        private Quaternion _facingOverrideTarget = Quaternion.identity;
        private Quaternion _savedFacingLocalRot = Quaternion.identity;
        private float _facingTurnSpeed = 5.5f;
        private float _facingReturnSpeed = 4.0f;

        // 2nd-order Spring-Damper transient impulse state
        private Vector3 _spineSpringPos;
        private Vector3 _spineSpringVel;
        private Vector3 _headSpringPos;
        private Vector3 _headSpringVel;
        private float _rootLiftPos;
        private float _rootLiftVel;
        private float _shoulderSpringPos;
        private float _shoulderSpringVel;
        private float _springOmega = 14.5f;
        private float _springZeta = 0.46f;

        private Transform FacingTransform =>
            (transform.parent != null && string.Equals(name, "VisualRoot", System.StringComparison.OrdinalIgnoreCase))
                ? transform.parent
                : transform;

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

        /// <summary>
        /// Smoothly pivots this actor toward targetWorldRotation using exponential damped Slerp
        /// while LookAt lets the head lead naturally.
        /// </summary>
        public void SetFacingOverride(Quaternion targetWorldRotation, float turnSpeed = 5.5f)
        {
            Transform facingTf = FacingTransform;
            if (!_hasFacingOverride && !_returningToBaseFacing)
            {
                _savedFacingLocalRot = facingTf.localRotation;
                _hasSavedFacing = true;
            }
            _facingOverrideTarget = targetWorldRotation;
            _facingTurnSpeed = Mathf.Max(0.5f, turnSpeed);
            _hasFacingOverride = true;
            _returningToBaseFacing = false;
        }

        /// <summary>
        /// Releases the facing override and smoothly returns the actor to its pre-override orientation.
        /// </summary>
        public void ClearFacingOverride(float returnSpeed = 4.0f)
        {
            _hasFacingOverride = false;
            if (_hasSavedFacing)
            {
                _facingReturnSpeed = Mathf.Max(0.5f, returnSpeed);
                _returningToBaseFacing = true;
            }
        }

        /// <summary>
        /// Fires a physical 2nd-order spring-damper transient impulse layered cleanly on top of the
        /// Humanoid Animator in LateUpdate() (spine, head, shoulders, and subtle vertical root lift).
        /// </summary>
        public void TriggerImpulse(ActorImpulse type, float intensity = 1f)
        {
            CacheReferences();
            float k = Mathf.Clamp(intensity, 0.15f, 2.5f);

            switch (type)
            {
                case ActorImpulse.SlamLectern:
                    // Sharp forward pitch burst + downward chest punch + authoritative damped rebound
                    _springOmega = 15.5f;
                    _springZeta = 0.42f;
                    _spineSpringVel += new Vector3(195f, 0f, -20f) * k;
                    _headSpringVel += new Vector3(125f, 0f, 0f) * k;
                    _rootLiftVel -= 0.42f * k;
                    _shoulderSpringVel += 110f * k;
                    break;

                case ActorImpulse.FlinchBack:
                    // Sudden backward torso recoil + head whip + damped settle
                    _springOmega = 14.0f;
                    _springZeta = 0.48f;
                    _spineSpringVel += new Vector3(-165f, 38f, 24f) * k;
                    _headSpringVel += new Vector3(-140f, -45f, -18f) * k;
                    _rootLiftVel += 0.16f * k;
                    _shoulderSpringVel -= 95f * k;
                    break;

                case ActorImpulse.RecoilStagger:
                    // Heavier impact stagger + lateral roll whip + elastic recovery
                    _springOmega = 11.8f;
                    _springZeta = 0.44f;
                    _spineSpringVel += new Vector3(-225f, -55f, 48f) * k;
                    _headSpringVel += new Vector3(-185f, 65f, -36f) * k;
                    _rootLiftVel -= 0.22f * k;
                    _shoulderSpringVel -= 130f * k;
                    break;

                case ActorImpulse.EmphaticNod:
                    // Decisive weighted chin drop & clean return
                    _springOmega = 13.8f;
                    _springZeta = 0.56f;
                    _spineSpringVel += new Vector3(58f, 0f, 0f) * k;
                    _headSpringVel += new Vector3(235f, 0f, 0f) * k;
                    _rootLiftVel -= 0.08f * k;
                    break;

                case ActorImpulse.PuppetYank:
                    // Sharp vertical chest/shoulder upward jolt + elastic marionette overshoot settle
                    _springOmega = 17.5f;
                    _springZeta = 0.34f;
                    _spineSpringVel += new Vector3(-95f, 26f, 32f) * k;
                    _headSpringVel += new Vector3(-125f, -35f, -42f) * k;
                    _rootLiftVel += 0.72f * k;
                    _shoulderSpringVel += 185f * k;
                    break;
            }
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
                    if (_hipsBone == null)
                    {
                        _hipsBone = _animator.GetBoneTransform(HumanBodyBones.Hips);
                    }
                    if (_spineBone == null)
                    {
                        _spineBone = _animator.GetBoneTransform(HumanBodyBones.Chest)
                            ?? _animator.GetBoneTransform(HumanBodyBones.Spine);
                    }
                    if (_headBone == null)
                    {
                        _headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
                    }
                    if (_leftShoulderBone == null)
                    {
                        _leftShoulderBone = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
                    }
                    if (_rightShoulderBone == null)
                    {
                        _rightShoulderBone = _animator.GetBoneTransform(HumanBodyBones.RightShoulder);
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
            _animator.transform.localPosition = (isSeated ? (_baseAnimLocalPos + seatOffset) : _baseAnimLocalPos)
                + new Vector3(0f, _rootLiftPos, 0f);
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
            if (!Application.isPlaying) return;

            float dt = Mathf.Min(0.04f, Time.deltaTime);

            // 0. Smooth damped yaw turning (root pivots gracefully while head leads via LookAt)
            if (_hasFacingOverride)
            {
                Transform facingTf = FacingTransform;
                float blend = 1f - Mathf.Exp(-_facingTurnSpeed * dt);
                facingTf.rotation = Quaternion.Slerp(facingTf.rotation, _facingOverrideTarget, blend);
            }
            else if (_returningToBaseFacing)
            {
                Transform facingTf = FacingTransform;
                float blend = 1f - Mathf.Exp(-_facingReturnSpeed * dt);
                facingTf.localRotation = Quaternion.Slerp(facingTf.localRotation, _savedFacingLocalRot, blend);
                if (Quaternion.Angle(facingTf.localRotation, _savedFacingLocalRot) < 0.15f)
                {
                    facingTf.localRotation = _savedFacingLocalRot;
                    _returningToBaseFacing = false;
                }
            }

            if (_animator == null || !_animator.isHuman) return;

            // 1. Integrate 2nd-order Spring-Damper transient impulses
            bool springActive = StepImpulseSprings(dt);
            bool isCollapsed = string.Equals(_currentStateName, "Musa_Collapse", System.StringComparison.OrdinalIgnoreCase);

            // 2. Dual-harmonic chest breathing + gentle pelvic/shoulder postural micro-sway
            if (!isCollapsed && enableMicroBreathing)
            {
                float t = Time.time;
                float breathPrimary = Mathf.Sin(t * 1.38f + _breathPhase);
                float breathHarmonic = 0.36f * Mathf.Sin(t * 2.76f + _breathPhase * 1.3f + 0.55f);
                float breath = breathPrimary + breathHarmonic;

                float slowSwayA = Mathf.Sin(t * 0.58f + _breathPhase * 0.7f);
                float slowSwayB = Mathf.Cos(t * 0.44f + _breathPhase * 1.1f);

                if (_spineBone != null)
                {
                    float pitch = breath * 1.15f + slowSwayB * 0.35f;
                    float yaw = slowSwayA * (isSeated ? 0.55f : 0.95f);
                    float roll = slowSwayB * (isSeated ? 0.35f : 0.65f) + breathPrimary * 0.25f;
                    _spineBone.localRotation *= Quaternion.Euler(pitch, yaw, roll);
                }

                // Subtle pelvic weight-shift when standing (kept still when seated so hips stay planted)
                if (!isSeated && _hipsBone != null)
                {
                    _hipsBone.localRotation *= Quaternion.Euler(0f, slowSwayA * 0.45f, slowSwayB * 0.55f);
                }

                // Gentle chest-coupled shoulder breath rise
                float shoulderBreath = breathPrimary * 0.75f;
                if (_leftShoulderBone != null)
                {
                    _leftShoulderBone.localRotation *= Quaternion.Euler(0f, 0f, shoulderBreath);
                }
                if (_rightShoulderBone != null)
                {
                    _rightShoulderBone.localRotation *= Quaternion.Euler(0f, 0f, -shoulderBreath);
                }
            }

            // 3. Apply spring-damper impulse offsets cleanly onto spine, head, shoulders & animator micro-lift
            if (springActive)
            {
                if (_spineBone != null && _spineSpringPos.sqrMagnitude > 0.0001f)
                {
                    _spineBone.localRotation *= Quaternion.Euler(_spineSpringPos);
                }
                if (_headBone != null && _headSpringPos.sqrMagnitude > 0.0001f)
                {
                    _headBone.localRotation *= Quaternion.Euler(_headSpringPos);
                }
                if (Mathf.Abs(_shoulderSpringPos) > 0.01f)
                {
                    if (_leftShoulderBone != null)
                    {
                        _leftShoulderBone.localRotation *= Quaternion.Euler(0f, 0f, _shoulderSpringPos);
                    }
                    if (_rightShoulderBone != null)
                    {
                        _rightShoulderBone.localRotation *= Quaternion.Euler(0f, 0f, -_shoulderSpringPos);
                    }
                }
                ApplySeatOffsetNow();
            }
            else if (_rootLiftPos != 0f)
            {
                _rootLiftPos = 0f;
                ApplySeatOffsetNow();
            }

            if (isCollapsed) return;

            // 4. Gentle clamped head LookAt toward approaching player or active dialogue speaker (leads yaw turn)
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
                    if (localDir.z > 0.28f || _temporaryLookTarget != null)
                    {
                        targetWeight = _temporaryLookTarget != null
                            ? 1f
                            : Mathf.InverseLerp(lookAtRadius, 1.2f, dist);
                    }
                }
            }

            float lookLerpSpeed = _hasFacingOverride ? 8.0f : 4.5f;
            _lookWeight = Mathf.Lerp(_lookWeight, targetWeight, 1f - Mathf.Exp(-lookLerpSpeed * dt));
            if (_lookWeight > 0.01f)
            {
                float maxYaw = _hasFacingOverride ? 30f : 22f;
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.05f, localDir.z)) * Mathf.Rad2Deg, -maxYaw, maxYaw) * _lookWeight;
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -12f, 12f) * _lookWeight;
                _headBone.localRotation *= Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        private bool StepImpulseSprings(float dt)
        {
            bool anyActive =
                _spineSpringPos.sqrMagnitude > 0.0004f || _spineSpringVel.sqrMagnitude > 0.0004f ||
                _headSpringPos.sqrMagnitude > 0.0004f || _headSpringVel.sqrMagnitude > 0.0004f ||
                Mathf.Abs(_rootLiftPos) > 0.0002f || Mathf.Abs(_rootLiftVel) > 0.0004f ||
                Mathf.Abs(_shoulderSpringPos) > 0.005f || Mathf.Abs(_shoulderSpringVel) > 0.01f;

            if (!anyActive)
            {
                _spineSpringPos = _spineSpringVel = Vector3.zero;
                _headSpringPos = _headSpringVel = Vector3.zero;
                _rootLiftPos = _rootLiftVel = 0f;
                _shoulderSpringPos = _shoulderSpringVel = 0f;
                return false;
            }

            float w = _springOmega;
            float w2 = w * w;
            float twoZetaW = 2f * _springZeta * w;

            // Sub-step once if dt is large so underdamped springs stay unconditionally stable
            int steps = dt > 0.02f ? 2 : 1;
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                Vector3 spineAcc = -w2 * _spineSpringPos - twoZetaW * _spineSpringVel;
                _spineSpringVel += spineAcc * h;
                _spineSpringPos += _spineSpringVel * h;

                Vector3 headAcc = -(w2 * 1.15f) * _headSpringPos - (twoZetaW * 1.05f) * _headSpringVel;
                _headSpringVel += headAcc * h;
                _headSpringPos += _headSpringVel * h;

                float liftAcc = -(w2 * 1.25f) * _rootLiftPos - (twoZetaW * 1.1f) * _rootLiftVel;
                _rootLiftVel += liftAcc * h;
                _rootLiftPos += _rootLiftVel * h;

                float shAcc = -(w2 * 1.20f) * _shoulderSpringPos - (twoZetaW * 1.0f) * _shoulderSpringVel;
                _shoulderSpringVel += shAcc * h;
                _shoulderSpringPos += _shoulderSpringVel * h;
            }

            // Clamp safely so extreme stacked impulses never twist rigs past anatomical bounds
            _spineSpringPos = new Vector3(
                Mathf.Clamp(_spineSpringPos.x, -26f, 26f),
                Mathf.Clamp(_spineSpringPos.y, -22f, 22f),
                Mathf.Clamp(_spineSpringPos.z, -20f, 20f));
            _headSpringPos = new Vector3(
                Mathf.Clamp(_headSpringPos.x, -28f, 28f),
                Mathf.Clamp(_headSpringPos.y, -28f, 28f),
                Mathf.Clamp(_headSpringPos.z, -22f, 22f));
            _rootLiftPos = Mathf.Clamp(_rootLiftPos, -0.045f, 0.080f);
            _shoulderSpringPos = Mathf.Clamp(_shoulderSpringPos, -18f, 18f);
            return true;
        }
    }
}
