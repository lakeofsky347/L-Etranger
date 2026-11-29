using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outstander.Gameplay
{
    public class MeursaultFirstPersonController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera playerVcam;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform handsVisualRoot;
        [SerializeField] private OrdealController ordealController;
        [SerializeField] private float baseWalkSpeed = 3.2f;
        [SerializeField] private float lookSensitivity = 0.14f;

        public event Action OnFootstep;
        public bool IsMouseLookToggled { get; private set; }
        public bool IsCinematicCameraActive => _cinematicPoseActive;
        public bool IsSeated { get; private set; }
        public bool IsLyingOnCot => _spatialPoseState == SpatialPoseState.LyingOnCot;
        public bool IsAnchoredPose => _spatialPoseState == SpatialPoseState.HoldingAnchor;
        public bool IsSpatialTransitionActive => _spatialPoseState == SpatialPoseState.Transitioning;

        private enum SpatialPoseState
        {
            Standing,
            Transitioning,
            Seated,
            HoldingAnchor,
            LyingOnCot
        }

        private CharacterController _cc;
        private FirstPersonHandsAnimator _handsAnimator;
        private float _yaw;
        private float _pitch;
        private float _smoothedYaw;
        private float _smoothedPitch;
        private float _verticalVelocity;
        private Vector3 _currentHorizontalVel;
        private float _stepTimer;
        private int _lastStepHalfCycle;
        private Vector3 _basePivotLocalPos;
        private bool _movementEnabled = true;
        private bool _lookEnabled = true;

        // Grounded stride weight: landing micro-dip spring + subtle ±0.45° gait roll
        private float _strideBobOffsetY;
        private float _stepDipPos;
        private float _stepDipVel;
        private float _currentGaitRoll;

        // 2nd-order damped camera punch & decaying high-frequency trauma shake
        private Vector3 _punchPos;
        private Vector3 _punchPosVel;
        private Vector3 _punchRot;
        private Vector3 _punchRotVel;
        private float _shakeAmp;
        private float _shakeDuration = 0.25f;
        private float _shakeRemaining;
        private float _shakeSeed;

        // Auto-look & sky tilt state
        private bool _autoLookActive;
        private bool _cinematicSkyTiltActive;
        private float _autoLookTargetYaw;
        private float _autoLookTargetPitch;
        private float _autoLookRemaining;
        private float _autoLookDuration;

        // Full 3D Ending Cinematic camera takeover state
        private bool _cinematicPoseActive;
        private Vector3 _cinematicWorldPos;
        private Quaternion _cinematicWorldRot = Quaternion.identity;
        private float _cinematicFov = -1f;
        private bool _hasSavedFov;
        private float _savedFov = 60f;
        private bool _savedCcWasEnabled = true;

        // V3 Embodied Spatial Transition state (Sit / Stand / ApproachAndHold / LieOnCot)
        private SpatialPoseState _spatialPoseState = SpatialPoseState.Standing;
        private SpatialPoseState _spatialDestState = SpatialPoseState.Standing;
        private Vector3 _spatialStartRootPos;
        private Vector3 _spatialTargetRootPos;
        private float _spatialStartYaw;
        private float _spatialTargetYaw;
        private float _spatialStartPitch;
        private float _spatialTargetPitch;
        private float _spatialDuration = 1.2f;
        private float _spatialElapsed;
        private float _spatialArcY;
        private float _spatialArcRoll;
        private Action _spatialOnComplete;

        public void Initialize(CinemachineCamera vcam, Transform pivot, Transform handsRoot, OrdealController ordeal)
        {
            playerVcam = vcam;
            cameraPivot = pivot;
            handsVisualRoot = handsRoot;
            ordealController = ordeal;
            if (cameraPivot != null) _basePivotLocalPos = cameraPivot.localPosition;
            ConfigureCharacterController();
        }

        private void Awake()
        {
            ConfigureCharacterController();
            if (ordealController == null) ordealController = GetComponent<OrdealController>();
            if (handsVisualRoot != null) _handsAnimator = handsVisualRoot.GetComponent<FirstPersonHandsAnimator>();
            if (cameraPivot != null) _basePivotLocalPos = cameraPivot.localPosition;
        }

        private void ConfigureCharacterController()
        {
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                _cc.stepOffset = 0.45f;
                _cc.slopeLimit = 50f;
            }
        }

        public void TeleportTo(Vector3 worldPos, float yaw, float pitch = 0f)
        {
            if (_cinematicPoseActive)
            {
                ReleaseCinematicCamera();
            }

            CancelSpatialTransitionInternal(resetToStanding: true);

            ConfigureCharacterController();
            if (_cc != null) _cc.enabled = false;
            transform.position = worldPos;
            _yaw = _smoothedYaw = yaw;
            _pitch = _smoothedPitch = pitch;
            _verticalVelocity = 0f;
            _currentHorizontalVel = Vector3.zero;
            _stepTimer = 0f;
            _lastStepHalfCycle = 0;
            _strideBobOffsetY = 0f;
            _stepDipPos = _stepDipVel = 0f;
            _currentGaitRoll = 0f;
            _punchPos = _punchPosVel = Vector3.zero;
            _punchRot = _punchRotVel = Vector3.zero;
            _shakeRemaining = 0f;
            _shakeAmp = 0f;
            _autoLookActive = false;
            _cinematicSkyTiltActive = false;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                cameraPivot.localPosition = _basePivotLocalPos;
            }
            Physics.SyncTransforms();
            if (_cc != null) _cc.enabled = true;
            Physics.SyncTransforms();

            if (playerVcam != null && cameraPivot != null)
            {
                playerVcam.ForceCameraPosition(cameraPivot.position, cameraPivot.rotation);
            }
            var mainCam = Camera.main;
            if (mainCam != null && cameraPivot != null)
            {
                mainCam.transform.SetPositionAndRotation(cameraPivot.position, cameraPivot.rotation);
            }
        }

        public void SetHandsVisible(bool visible)
        {
            if (handsVisualRoot != null)
            {
                handsVisualRoot.gameObject.SetActive(visible);
            }
        }

        public void SmoothLookAt(Vector3 targetWorldPos, float duration = 0.45f)
        {
            Vector3 origin = cameraPivot != null ? cameraPivot.position : (transform.position + Vector3.up * 1.55f);
            Vector3 delta = targetWorldPos - origin;
            if (delta.sqrMagnitude < 0.001f) return;

            Quaternion lookRot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Vector3 euler = lookRot.eulerAngles;
            float pitch = euler.x > 180f ? euler.x - 360f : euler.x;

            _autoLookTargetYaw = euler.y;
            _autoLookTargetPitch = Mathf.Clamp(pitch, -42f, 42f);
            _autoLookDuration = Mathf.Max(0.1f, duration);
            _autoLookRemaining = _autoLookDuration;
            _autoLookActive = true;
            _cinematicSkyTiltActive = false;
        }

        /// <summary>
        /// Cinematic film-style upward camera tilt toward the open Mediterranean sky (used by Ending 3D).
        /// Smoothly overrides pitch up to -76 degrees even when manual look input is locked.
        /// </summary>
        public void SmoothTiltToSky(float targetPitch = -70f, float duration = 3.4f)
        {
            _autoLookTargetYaw = _yaw;
            _autoLookTargetPitch = Mathf.Clamp(targetPitch, -78f, -20f);
            _autoLookDuration = Mathf.Max(0.5f, duration);
            _autoLookRemaining = _autoLookDuration;
            _autoLookActive = true;
            _cinematicSkyTiltActive = true;
        }

        /// <summary>
        /// Applies a physical 2nd-order damped positional/rotational camera punch plus decaying
        /// high-frequency trauma shake cleanly onto cameraPivot (gunshots, gavel slams, collar grab).
        /// </summary>
        public void TriggerCameraPunch(Vector3 posKick, Vector3 rotKick, float shakeAmp = 0.02f, float shakeDur = 0.25f)
        {
            _punchPos += posKick * 0.28f;
            _punchPosVel += posKick * 16.5f;
            _punchRot += rotKick * 0.28f;
            _punchRotVel += rotKick * 16.5f;

            if (shakeAmp > 0.0001f && shakeDur > 0.005f)
            {
                _shakeAmp = Mathf.Max(_shakeAmp, Mathf.Abs(shakeAmp));
                _shakeDuration = Mathf.Max(_shakeDuration, shakeDur);
                _shakeRemaining = Mathf.Max(_shakeRemaining, shakeDur);
                _shakeSeed += 13.7f;
            }
        }

        /// <summary>
        /// V3 Embodied Spatial Transition: smoothly arcs Meursault's eyes onto a seat (chair/bench/cafe)
        /// over duration (default 1.4s), rotating gently toward lookTarget and setting IsSeated = true.
        /// </summary>
        public void SmoothSitOnSeat(Vector3 seatEyePos, Vector3 lookTarget, float duration = 1.4f, Action onSeated = null)
        {
            BeginEmbodiedEyeTransition(
                seatEyePos,
                lookTarget,
                duration,
                SpatialPoseState.Seated,
                arcY: -0.035f,
                arcRoll: 1.4f,
                onComplete: onSeated);
        }

        /// <summary>
        /// V3 Embodied Spatial Transition: smoothly rises from a seated, docked, or lying pose
        /// to standWorldPos over duration (default 1.2s), restoring CharacterController locomotion and clearing IsSeated.
        /// </summary>
        public void SmoothStandUp(Vector3 standWorldPos, float duration = 1.2f, Action onStood = null)
        {
            if (_cinematicPoseActive)
            {
                ReleaseCinematicCamera();
            }

            ConfigureCharacterController();
            if (_cc != null) _cc.enabled = false;

            _autoLookActive = false;
            _cinematicSkyTiltActive = false;
            _currentHorizontalVel = Vector3.zero;
            _verticalVelocity = 0f;

            _spatialStartRootPos = transform.position;
            _spatialTargetRootPos = standWorldPos;
            _spatialStartYaw = _smoothedYaw;
            _spatialTargetYaw = _smoothedYaw;
            _spatialStartPitch = _smoothedPitch;
            _spatialTargetPitch = Mathf.Clamp(_smoothedPitch, -12f, 12f);
            _spatialDuration = Mathf.Max(0f, duration);
            _spatialElapsed = 0f;
            _spatialArcY = 0.042f;
            _spatialArcRoll = -1.2f;
            _spatialDestState = SpatialPoseState.Standing;
            _spatialOnComplete = onStood;
            _spatialPoseState = SpatialPoseState.Transitioning;
            IsSeated = false;

            if (_spatialDuration <= 0.01f)
            {
                FinishSpatialTransitionNow();
            }
        }

        /// <summary>
        /// V3 Embodied Spatial Transition: smoothly steps forward and settles into a held spatial anchor
        /// (e.g., gripping the Act 4 Defendant Dock mahogany rail or leaning on the Act 2 2F Balcony railing).
        /// </summary>
        public void SmoothApproachAndHold(Vector3 eyePos, Vector3 lookTarget, float duration = 1.2f, Action onArrived = null)
        {
            BeginEmbodiedEyeTransition(
                eyePos,
                lookTarget,
                duration,
                SpatialPoseState.HoldingAnchor,
                arcY: 0.018f,
                arcRoll: 0.6f,
                onComplete: onArrived);
        }

        /// <summary>
        /// V3 Embodied Spatial Transition: smoothly reclines onto the Act 5 Prison iron cot,
        /// angling gaze upward toward the stone ceiling & starry high window over duration (default 1.5s).
        /// </summary>
        public void SmoothLieOnCot(Vector3 eyePos, Vector3 ceilingLookTarget, float duration = 1.5f, Action onLaid = null)
        {
            BeginEmbodiedEyeTransition(
                eyePos,
                ceilingLookTarget,
                duration,
                SpatialPoseState.LyingOnCot,
                arcY: -0.048f,
                arcRoll: 2.6f,
                onComplete: onLaid);
        }

        /// <summary>
        /// Immediately releases an active seated/held/lying pose and re-enables standard CharacterController walking.
        /// </summary>
        public void ReleaseEmbodiedPose()
        {
            CancelSpatialTransitionInternal(resetToStanding: true);
            ConfigureCharacterController();
            Physics.SyncTransforms();
            if (_cc != null) _cc.enabled = true;
            Physics.SyncTransforms();
        }

        private void BeginEmbodiedEyeTransition(
            Vector3 targetEyePos,
            Vector3 lookTarget,
            float duration,
            SpatialPoseState destinationState,
            float arcY,
            float arcRoll,
            Action onComplete)
        {
            if (_cinematicPoseActive)
            {
                ReleaseCinematicCamera();
            }

            ConfigureCharacterController();
            if (_cc != null) _cc.enabled = false;

            _autoLookActive = false;
            _cinematicSkyTiltActive = false;
            _currentHorizontalVel = Vector3.zero;
            _verticalVelocity = 0f;

            float targetYaw = _smoothedYaw;
            float targetPitch = _smoothedPitch;
            Vector3 lookDelta = lookTarget - targetEyePos;
            if (lookDelta.sqrMagnitude > 0.0001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(lookDelta.normalized, Vector3.up);
                Vector3 euler = lookRot.eulerAngles;
                targetYaw = euler.y;
                float rawPitch = euler.x > 180f ? euler.x - 360f : euler.x;
                float minPitch = destinationState == SpatialPoseState.LyingOnCot ? -85f : -58f;
                float maxPitch = destinationState == SpatialPoseState.LyingOnCot ? 25f : 58f;
                targetPitch = Mathf.Clamp(rawPitch, minPitch, maxPitch);
            }

            Vector3 pivotWorldOffset = Quaternion.Euler(0f, targetYaw, 0f) * _basePivotLocalPos;
            Vector3 targetRootPos = targetEyePos - pivotWorldOffset;

            _spatialStartRootPos = transform.position;
            _spatialTargetRootPos = targetRootPos;
            _spatialStartYaw = _smoothedYaw;
            _spatialTargetYaw = targetYaw;
            _spatialStartPitch = _smoothedPitch;
            _spatialTargetPitch = targetPitch;
            _spatialDuration = Mathf.Max(0f, duration);
            _spatialElapsed = 0f;
            _spatialArcY = arcY;
            _spatialArcRoll = arcRoll;
            _spatialDestState = destinationState;
            _spatialOnComplete = onComplete;
            _spatialPoseState = SpatialPoseState.Transitioning;
            IsSeated = false;

            if (_spatialDuration <= 0.01f)
            {
                FinishSpatialTransitionNow();
            }
        }

        private void FinishSpatialTransitionNow()
        {
            transform.position = _spatialTargetRootPos;
            _yaw = _smoothedYaw = _spatialTargetYaw;
            _pitch = _smoothedPitch = _spatialTargetPitch;
            transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = _basePivotLocalPos;
                cameraPivot.localRotation = Quaternion.Euler(_smoothedPitch, 0f, 0f);
            }

            _spatialPoseState = _spatialDestState;
            IsSeated = _spatialPoseState == SpatialPoseState.Seated;

            Physics.SyncTransforms();
            if (_spatialPoseState == SpatialPoseState.Standing && _cc != null)
            {
                _cc.enabled = true;
                Physics.SyncTransforms();
            }

            Action cb = _spatialOnComplete;
            _spatialOnComplete = null;
            cb?.Invoke();
        }

        private void CancelSpatialTransitionInternal(bool resetToStanding)
        {
            _spatialOnComplete = null;
            if (resetToStanding)
            {
                _spatialPoseState = SpatialPoseState.Standing;
                _spatialDestState = SpatialPoseState.Standing;
                IsSeated = false;
            }
            else if (_spatialPoseState == SpatialPoseState.Transitioning)
            {
                _spatialPoseState = SpatialPoseState.Standing;
                IsSeated = false;
            }
        }

        /// <summary>
        /// Takes over camera placement for 3D ending cinematography: temporarily disables CharacterController,
        /// places cameraPivot, Cinemachine vcam, and MainCamera cleanly at worldPos/worldRot (with optional FOV)
        /// without snapping back.
        /// </summary>
        public void SetCinematicCameraPose(Vector3 worldPos, Quaternion worldRot, float fov = -1f)
        {
            if (!_cinematicPoseActive)
            {
                CancelSpatialTransitionInternal(resetToStanding: false);
                _cinematicPoseActive = true;
                _cinematicSkyTiltActive = false;
                _autoLookActive = false;
                _currentHorizontalVel = Vector3.zero;

                ConfigureCharacterController();
                if (_cc != null)
                {
                    _savedCcWasEnabled = _cc.enabled;
                    _cc.enabled = false;
                }

                if (!_hasSavedFov)
                {
                    if (playerVcam != null)
                    {
                        _savedFov = playerVcam.Lens.FieldOfView;
                        _hasSavedFov = true;
                    }
                    else if (Camera.main != null)
                    {
                        _savedFov = Camera.main.fieldOfView;
                        _hasSavedFov = true;
                    }
                }
            }

            _cinematicWorldPos = worldPos;
            _cinematicWorldRot = worldRot;
            _cinematicFov = fov;
            ApplyCinematicCameraPoseNow();
        }

        /// <summary>
        /// Releases cinematic camera takeover and restores normal first-person player camera & CharacterController.
        /// </summary>
        public void ReleaseCinematicCamera()
        {
            if (!_cinematicPoseActive) return;
            _cinematicPoseActive = false;
            _cinematicFov = -1f;

            if (cameraPivot != null)
            {
                cameraPivot.localPosition = _basePivotLocalPos;
                cameraPivot.localRotation = Quaternion.Euler(_smoothedPitch, 0f, 0f);
            }

            if (_hasSavedFov)
            {
                if (playerVcam != null)
                {
                    var lens = playerVcam.Lens;
                    lens.FieldOfView = _savedFov;
                    playerVcam.Lens = lens;
                }
                var mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.fieldOfView = _savedFov;
                }
                _hasSavedFov = false;
            }

            if (_cc != null)
            {
                _cc.enabled = _savedCcWasEnabled;
            }
            Physics.SyncTransforms();

            if (cameraPivot != null)
            {
                if (playerVcam != null)
                {
                    playerVcam.ForceCameraPosition(cameraPivot.position, cameraPivot.rotation);
                }
                var mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.transform.SetPositionAndRotation(cameraPivot.position, cameraPivot.rotation);
                }
            }
        }

        private void ApplyCinematicCameraPoseNow()
        {
            if (cameraPivot != null)
            {
                cameraPivot.SetPositionAndRotation(_cinematicWorldPos, _cinematicWorldRot);
            }
            if (playerVcam != null)
            {
                playerVcam.ForceCameraPosition(_cinematicWorldPos, _cinematicWorldRot);
                if (_cinematicFov > 1f)
                {
                    var lens = playerVcam.Lens;
                    lens.FieldOfView = _cinematicFov;
                    playerVcam.Lens = lens;
                }
            }
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.SetPositionAndRotation(_cinematicWorldPos, _cinematicWorldRot);
                if (_cinematicFov > 1f)
                {
                    mainCam.fieldOfView = _cinematicFov;
                }
            }
        }

        public void SetControlMode(bool allowMove, bool allowLook)
        {
            _movementEnabled = allowMove;
            _lookEnabled = allowLook;

            if (!allowLook)
            {
                SetMouseLookToggle(false);
            }
            if (!allowMove)
            {
                _currentHorizontalVel = Vector3.zero;
            }
        }

        public void SetMouseLookToggle(bool locked)
        {
            IsMouseLookToggled = locked && _lookEnabled;
            Cursor.lockState = IsMouseLookToggled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsMouseLookToggled;
        }

        public float CurrentLookAngleOffsetFrom(Vector3 targetWorldPos)
        {
            if (cameraPivot == null) return 0f;
            Vector3 toTarget = (targetWorldPos - cameraPivot.position).normalized;
            return Vector3.Angle(cameraPivot.forward, toTarget);
        }

        private void Update()
        {
            if (_cinematicPoseActive)
            {
                _handsAnimator?.SetMovementMotion(0f, _stepTimer);
                return;
            }

            float dt = Time.deltaTime;
            float clampedDt = Mathf.Min(0.04f, dt);
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (_spatialPoseState == SpatialPoseState.Transitioning)
            {
                _spatialElapsed += dt;
                float rawT = Mathf.Clamp01(_spatialElapsed / Mathf.Max(0.01f, _spatialDuration));
                float smoothT = rawT * rawT * (3f - 2f * rawT);
                float arcWave = Mathf.Sin(rawT * Mathf.PI);

                transform.position = Vector3.Lerp(_spatialStartRootPos, _spatialTargetRootPos, smoothT)
                    + Vector3.up * (_spatialArcY * arcWave);
                _yaw = _smoothedYaw = Mathf.LerpAngle(_spatialStartYaw, _spatialTargetYaw, smoothT);
                _pitch = _smoothedPitch = Mathf.Lerp(_spatialStartPitch, _spatialTargetPitch, smoothT);
                transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);

                _currentHorizontalVel = Vector3.zero;
                _strideBobOffsetY = Mathf.Lerp(_strideBobOffsetY, 0f, 1f - Mathf.Exp(-10f * dt));
                _currentGaitRoll = Mathf.Lerp(_currentGaitRoll, 0f, 1f - Mathf.Exp(-10f * dt));
                _handsAnimator?.SetMovementMotion(0f, _stepTimer);

                StepCameraPunchAndShake(clampedDt, out Vector3 transPunchPos, out Vector3 transPunchRot);
                if (cameraPivot != null)
                {
                    cameraPivot.localPosition = _basePivotLocalPos + transPunchPos;
                    cameraPivot.localRotation = Quaternion.Euler(
                        _smoothedPitch + transPunchRot.x,
                        transPunchRot.y,
                        (_spatialArcRoll * arcWave) + transPunchRot.z);
                }

                if (rawT >= 1f)
                {
                    FinishSpatialTransitionNow();
                }
                return;
            }

            if (_cinematicSkyTiltActive)
            {
                _autoLookRemaining = Mathf.Max(0f, _autoLookRemaining - dt);
                float t = 1f - (_autoLookRemaining / Mathf.Max(0.1f, _autoLookDuration));
                float easeSpeed = Mathf.Lerp(1.1f, 2.2f, t);
                _pitch = Mathf.Lerp(_pitch, _autoLookTargetPitch, dt * easeSpeed);
                _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, dt * 6f);
                _smoothedYaw = Mathf.LerpAngle(_smoothedYaw, _autoLookTargetYaw, dt * 3f);

                transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);
                StepCameraPunchAndShake(clampedDt, out Vector3 skyPunchPos, out Vector3 skyPunchRot);
                if (cameraPivot != null)
                {
                    cameraPivot.localPosition = _basePivotLocalPos + skyPunchPos;
                    cameraPivot.localRotation = Quaternion.Euler(
                        _smoothedPitch + skyPunchRot.x,
                        skyPunchRot.y,
                        skyPunchRot.z);
                }
                return;
            }

            if (_lookEnabled)
            {
                // Toggle smooth mouse-look with F or middle click (right-click drag always works too)
                if ((kb != null && kb.fKey.wasPressedThisFrame) ||
                    (mouse != null && mouse.middleButton.wasPressedThisFrame))
                {
                    SetMouseLookToggle(!IsMouseLookToggled);
                }

                Vector2 lookDelta = Vector2.zero;
                bool mouseLookActive = mouse != null &&
                    (IsMouseLookToggled || Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed);
                if (mouseLookActive)
                {
                    lookDelta = mouse.delta.ReadValue() * lookSensitivity;
                }

                if (kb != null)
                {
                    if (kb.leftArrowKey.isPressed) lookDelta.x -= 68f * dt;
                    if (kb.rightArrowKey.isPressed) lookDelta.x += 68f * dt;
                    if (kb.upArrowKey.isPressed) lookDelta.y += 48f * dt;
                    if (kb.downArrowKey.isPressed) lookDelta.y -= 48f * dt;
                }

                if (lookDelta.sqrMagnitude > 0.0001f)
                {
                    _autoLookActive = false;
                }

                if (_autoLookActive)
                {
                    _autoLookRemaining -= dt;
                    float ease = Mathf.Clamp01(dt * (5.5f / Mathf.Max(0.25f, _autoLookDuration)));
                    _yaw = Mathf.LerpAngle(_yaw, _autoLookTargetYaw, ease);
                    _pitch = Mathf.Lerp(_pitch, _autoLookTargetPitch, ease);
                    if (_autoLookRemaining <= 0f)
                    {
                        _autoLookActive = false;
                    }
                }
                else
                {
                    _yaw += lookDelta.x;
                    float minPitch = _spatialPoseState == SpatialPoseState.LyingOnCot ? -85f : -58f;
                    float maxPitch = _spatialPoseState == SpatialPoseState.LyingOnCot ? 25f : 58f;
                    _pitch = Mathf.Clamp(_pitch - lookDelta.y, minPitch, maxPitch);
                }

                float viscosity = ordealController != null ? ordealController.LookViscosity : 0f;
                float smoothSpeed = Mathf.Lerp(26f, 3.2f, viscosity);
                _smoothedYaw = Mathf.Lerp(_smoothedYaw, _yaw, dt * smoothSpeed);
                _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, dt * smoothSpeed);

                if (_handsAnimator == null && handsVisualRoot != null)
                {
                    _handsAnimator = handsVisualRoot.GetComponent<FirstPersonHandsAnimator>();
                }
                if (_handsAnimator != null)
                {
                    _handsAnimator.SetLookSway(lookDelta);
                }

                transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);
            }

            float mult = ordealController != null ? ordealController.MoveSpeedMultiplier : 1f;
            float speed01 = 0f;

            if (_movementEnabled && _spatialPoseState == SpatialPoseState.Standing && _cc != null && _cc.enabled && kb != null)
            {
                Vector2 move = Vector2.zero;
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;

                if (move.sqrMagnitude > 1f) move.Normalize();
                Vector3 desiredHoriz = (transform.forward * move.y + transform.right * move.x) * (baseWalkSpeed * mult);

                // Smooth horizontal acceleration / deceleration inertia
                float rate = move.sqrMagnitude > 0.01f ? 12.0f : 10.5f;
                _currentHorizontalVel = Vector3.Lerp(_currentHorizontalVel, desiredHoriz, 1f - Mathf.Exp(-rate * dt));
                if (move.sqrMagnitude <= 0.01f && _currentHorizontalVel.sqrMagnitude < 0.0009f)
                {
                    _currentHorizontalVel = Vector3.zero;
                }

                // Grounded check + smooth gravity accumulation instead of constant downward shove
                if (_cc.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -1.5f;
                }
                else
                {
                    _verticalVelocity = Mathf.Max(_verticalVelocity - 18.0f * dt, -20.0f);
                }

                Vector3 worldMove = _currentHorizontalVel;
                worldMove.y = _verticalVelocity;
                _cc.Move(worldMove * dt);

                speed01 = Mathf.Clamp01(_currentHorizontalVel.magnitude / Mathf.Max(0.1f, baseWalkSpeed));
                if (speed01 > 0.06f)
                {
                    float cadence = mult < 0.6f ? 3.4f : 6.4f;
                    _stepTimer += dt * cadence * Mathf.Clamp(speed01 / Mathf.Max(0.25f, mult), 0.35f, 1.15f);

                    int halfCycle = Mathf.FloorToInt(_stepTimer / Mathf.PI);
                    if (halfCycle > _lastStepHalfCycle)
                    {
                        _lastStepHalfCycle = halfCycle;
                        // Grounded footstep landing micro-dip impulse
                        _stepDipVel -= 0.19f * Mathf.Clamp01(0.55f + speed01 * 0.45f);
                        OnFootstep?.Invoke();
                    }

                    float sink = ordealController != null ? ordealController.StepSinkDepth : 0.018f;
                    float targetBobY = -Mathf.Abs(Mathf.Sin(_stepTimer)) * sink * speed01;
                    _strideBobOffsetY = Mathf.Lerp(_strideBobOffsetY, targetBobY, 1f - Mathf.Exp(-12f * dt));

                    // Subtle ±0.45° gait camera roll synchronized to footstep cycle
                    float targetRoll = Mathf.Sin(_stepTimer) * 0.45f * speed01;
                    _currentGaitRoll = Mathf.Lerp(_currentGaitRoll, targetRoll, 1f - Mathf.Exp(-10f * dt));

                    _handsAnimator?.SetMovementMotion(speed01, _stepTimer);
                }
                else
                {
                    _strideBobOffsetY = Mathf.Lerp(_strideBobOffsetY, 0f, 1f - Mathf.Exp(-8f * dt));
                    _currentGaitRoll = Mathf.Lerp(_currentGaitRoll, 0f, 1f - Mathf.Exp(-8f * dt));
                    _handsAnimator?.SetMovementMotion(0f, _stepTimer);
                }
            }
            else
            {
                _currentHorizontalVel = Vector3.zero;
                _strideBobOffsetY = Mathf.Lerp(_strideBobOffsetY, 0f, 1f - Mathf.Exp(-8f * dt));
                _currentGaitRoll = Mathf.Lerp(_currentGaitRoll, 0f, 1f - Mathf.Exp(-8f * dt));
                _handsAnimator?.SetMovementMotion(0f, _stepTimer);
            }

            // Integrate footstep landing micro-dip spring (critically damped, feels grounded & weighty)
            if (Mathf.Abs(_stepDipPos) > 0.0001f || Mathf.Abs(_stepDipVel) > 0.0005f)
            {
                const float dipOmega = 20f;
                const float dipZeta = 0.88f;
                float dipAcc = -(dipOmega * dipOmega) * _stepDipPos - (2f * dipZeta * dipOmega) * _stepDipVel;
                _stepDipVel += dipAcc * clampedDt;
                _stepDipPos = Mathf.Clamp(_stepDipPos + _stepDipVel * clampedDt, -0.022f, 0.010f);
            }
            else
            {
                _stepDipPos = _stepDipVel = 0f;
            }

            // Integrate 2nd-order camera punch & decaying trauma shake (runs even when movement/look are locked!)
            StepCameraPunchAndShake(clampedDt, out Vector3 punchOffsetPos, out Vector3 punchOffsetRot);

            if (cameraPivot != null)
            {
                Vector3 strideOffset = new Vector3(0f, _strideBobOffsetY + _stepDipPos, 0f);
                cameraPivot.localPosition = _basePivotLocalPos + strideOffset + punchOffsetPos;
                cameraPivot.localRotation = Quaternion.Euler(
                    _smoothedPitch + punchOffsetRot.x,
                    punchOffsetRot.y,
                    _currentGaitRoll + punchOffsetRot.z);
            }
        }

        private void LateUpdate()
        {
            if (_cinematicPoseActive)
            {
                ApplyCinematicCameraPoseNow();
            }
        }

        private void StepCameraPunchAndShake(float dt, out Vector3 totalPosOffset, out Vector3 totalRotOffset)
        {
            // 2nd-order damped punch spring
            bool punchActive =
                _punchPos.sqrMagnitude > 0.000001f || _punchPosVel.sqrMagnitude > 0.00001f ||
                _punchRot.sqrMagnitude > 0.0001f || _punchRotVel.sqrMagnitude > 0.001f;

            if (punchActive)
            {
                const float omega = 19.0f;
                const float zeta = 0.56f;
                const float w2 = omega * omega;
                const float twoZetaW = 2f * zeta * omega;

                int steps = dt > 0.02f ? 2 : 1;
                float h = dt / steps;
                for (int s = 0; s < steps; s++)
                {
                    Vector3 posAcc = -w2 * _punchPos - twoZetaW * _punchPosVel;
                    _punchPosVel += posAcc * h;
                    _punchPos += _punchPosVel * h;

                    Vector3 rotAcc = -w2 * _punchRot - twoZetaW * _punchRotVel;
                    _punchRotVel += rotAcc * h;
                    _punchRot += _punchRotVel * h;
                }

                _punchPos = Vector3.ClampMagnitude(_punchPos, 0.25f);
                _punchRot = new Vector3(
                    Mathf.Clamp(_punchRot.x, -18f, 18f),
                    Mathf.Clamp(_punchRot.y, -14f, 14f),
                    Mathf.Clamp(_punchRot.z, -14f, 14f));
            }
            else
            {
                _punchPos = _punchPosVel = Vector3.zero;
                _punchRot = _punchRotVel = Vector3.zero;
            }

            // Decaying high-frequency trauma shake
            Vector3 shakePos = Vector3.zero;
            Vector3 shakeRot = Vector3.zero;
            if (_shakeRemaining > 0f && _shakeAmp > 0.0001f)
            {
                _shakeRemaining = Mathf.Max(0f, _shakeRemaining - dt);
                float remain01 = _shakeRemaining / Mathf.Max(0.01f, _shakeDuration);
                float trauma = remain01 * remain01;
                float amp = _shakeAmp * trauma;
                float t = Time.unscaledTime * 38f + _shakeSeed;

                float nx = Mathf.Sin(t * 1.13f) * 0.65f + Mathf.Cos(t * 2.31f) * 0.35f;
                float ny = Mathf.Cos(t * 1.47f) * 0.65f + Mathf.Sin(t * 2.73f) * 0.35f;
                float nz = Mathf.Sin(t * 1.89f) * 0.60f + Mathf.Cos(t * 3.11f) * 0.40f;

                shakePos = new Vector3(nx, ny, nz * 0.5f) * amp;
                shakeRot = new Vector3(ny * 26f, nx * 20f, nz * 38f) * amp;

                if (_shakeRemaining <= 0f)
                {
                    _shakeAmp = 0f;
                    _shakeDuration = 0.25f;
                }
            }

            totalPosOffset = _punchPos + shakePos;
            totalRotOffset = _punchRot + shakeRot;
        }
    }
}
