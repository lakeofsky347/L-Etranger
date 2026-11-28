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

        private CharacterController _cc;
        private FirstPersonHandsAnimator _handsAnimator;
        private float _yaw;
        private float _pitch;
        private float _smoothedYaw;
        private float _smoothedPitch;
        private float _verticalVelocity;
        private float _stepTimer;
        private int _lastStepHalfCycle;
        private Vector3 _basePivotLocalPos;
        private bool _movementEnabled = true;
        private bool _lookEnabled = true;

        private bool _autoLookActive;
        private bool _cinematicSkyTiltActive;
        private float _autoLookTargetYaw;
        private float _autoLookTargetPitch;
        private float _autoLookRemaining;
        private float _autoLookDuration;

        public void Initialize(CinemachineCamera vcam, Transform pivot, Transform handsRoot, OrdealController ordeal)
        {
            playerVcam = vcam;
            cameraPivot = pivot;
            handsVisualRoot = handsRoot;
            ordealController = ordeal;
            if (cameraPivot != null) _basePivotLocalPos = cameraPivot.localPosition;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (ordealController == null) ordealController = GetComponent<OrdealController>();
            if (handsVisualRoot != null) _handsAnimator = handsVisualRoot.GetComponent<FirstPersonHandsAnimator>();
            if (cameraPivot != null) _basePivotLocalPos = cameraPivot.localPosition;
        }

        public void TeleportTo(Vector3 worldPos, float yaw, float pitch = 0f)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = worldPos;
            _yaw = _smoothedYaw = yaw;
            _pitch = _smoothedPitch = pitch;
            _verticalVelocity = 0f;
            _stepTimer = 0f;
            _lastStepHalfCycle = 0;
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

        public void SetControlMode(bool allowMove, bool allowLook)
        {
            _movementEnabled = allowMove;
            _lookEnabled = allowLook;

            if (!allowLook)
            {
                SetMouseLookToggle(false);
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
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (_cinematicSkyTiltActive)
            {
                _autoLookRemaining = Mathf.Max(0f, _autoLookRemaining - Time.deltaTime);
                float t = 1f - (_autoLookRemaining / Mathf.Max(0.1f, _autoLookDuration));
                float easeSpeed = Mathf.Lerp(1.1f, 2.2f, t);
                _pitch = Mathf.Lerp(_pitch, _autoLookTargetPitch, Time.deltaTime * easeSpeed);
                _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, Time.deltaTime * 6f);
                _smoothedYaw = Mathf.LerpAngle(_smoothedYaw, _autoLookTargetYaw, Time.deltaTime * 3f);

                transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);
                if (cameraPivot != null)
                {
                    cameraPivot.localRotation = Quaternion.Euler(_smoothedPitch, 0f, 0f);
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
                    if (kb.leftArrowKey.isPressed) lookDelta.x -= 68f * Time.deltaTime;
                    if (kb.rightArrowKey.isPressed) lookDelta.x += 68f * Time.deltaTime;
                    if (kb.upArrowKey.isPressed) lookDelta.y += 48f * Time.deltaTime;
                    if (kb.downArrowKey.isPressed) lookDelta.y -= 48f * Time.deltaTime;
                }

                if (lookDelta.sqrMagnitude > 0.0001f)
                {
                    _autoLookActive = false;
                }

                if (_autoLookActive)
                {
                    _autoLookRemaining -= Time.deltaTime;
                    float ease = Mathf.Clamp01(Time.deltaTime * (5.5f / Mathf.Max(0.25f, _autoLookDuration)));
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
                    _pitch = Mathf.Clamp(_pitch - lookDelta.y, -58f, 58f);
                }

                float viscosity = ordealController != null ? ordealController.LookViscosity : 0f;
                float smoothSpeed = Mathf.Lerp(26f, 3.2f, viscosity);
                _smoothedYaw = Mathf.Lerp(_smoothedYaw, _yaw, Time.deltaTime * smoothSpeed);
                _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, Time.deltaTime * smoothSpeed);

                if (_handsAnimator == null && handsVisualRoot != null)
                {
                    _handsAnimator = handsVisualRoot.GetComponent<FirstPersonHandsAnimator>();
                }
                if (_handsAnimator != null)
                {
                    _handsAnimator.SetLookSway(lookDelta);
                }

                transform.rotation = Quaternion.Euler(0f, _smoothedYaw, 0f);
                if (cameraPivot != null)
                {
                    cameraPivot.localRotation = Quaternion.Euler(_smoothedPitch, 0f, 0f);
                }
            }

            if (_movementEnabled && _cc != null && kb != null)
            {
                Vector2 move = Vector2.zero;
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;

                if (move.sqrMagnitude > 1f) move.Normalize();
                float mult = ordealController != null ? ordealController.MoveSpeedMultiplier : 1f;
                Vector3 worldMove = (transform.forward * move.y + transform.right * move.x) * (baseWalkSpeed * mult);

                // Grounded check + smooth gravity accumulation instead of constant downward shove
                if (_cc.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -1.5f;
                }
                else
                {
                    _verticalVelocity = Mathf.Max(_verticalVelocity - 18.0f * Time.deltaTime, -20.0f);
                }
                worldMove.y = _verticalVelocity;
                _cc.Move(worldMove * Time.deltaTime);

                if (move.sqrMagnitude > 0.05f)
                {
                    float cadence = mult < 0.6f ? 3.4f : 6.4f;
                    _stepTimer += Time.deltaTime * cadence;

                    int halfCycle = Mathf.FloorToInt(_stepTimer / Mathf.PI);
                    if (halfCycle > _lastStepHalfCycle)
                    {
                        _lastStepHalfCycle = halfCycle;
                        OnFootstep?.Invoke();
                    }

                    if (cameraPivot != null)
                    {
                        float sink = ordealController != null ? ordealController.StepSinkDepth : 0.018f;
                        float offsetY = -Mathf.Abs(Mathf.Sin(_stepTimer)) * sink;
                        cameraPivot.localPosition = Vector3.Lerp(
                            cameraPivot.localPosition,
                            _basePivotLocalPos + new Vector3(0f, offsetY, 0f),
                            Time.deltaTime * 10f);
                    }

                    _handsAnimator?.SetMovementMotion(move.magnitude * mult, _stepTimer);
                }
                else
                {
                    if (cameraPivot != null)
                    {
                        cameraPivot.localPosition = Vector3.Lerp(
                            cameraPivot.localPosition,
                            _basePivotLocalPos,
                            Time.deltaTime * 6f);
                    }
                    _handsAnimator?.SetMovementMotion(0f, _stepTimer);
                }
            }
            else
            {
                _handsAnimator?.SetMovementMotion(0f, _stepTimer);
            }
        }
    }
}
