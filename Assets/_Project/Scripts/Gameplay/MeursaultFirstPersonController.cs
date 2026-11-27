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

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _smoothedYaw;
        private float _smoothedPitch;
        private float _stepTimer;
        private Vector3 _basePivotLocalPos;
        private bool _movementEnabled = true;
        private bool _lookEnabled = true;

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
            if (cameraPivot != null) _basePivotLocalPos = cameraPivot.localPosition;
        }

        public void TeleportTo(Vector3 worldPos, float yaw, float pitch = 0f)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = worldPos;
            _yaw = _smoothedYaw = yaw;
            _pitch = _smoothedPitch = pitch;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            if (_cc != null) _cc.enabled = true;
        }

        public void SetControlMode(bool allowMove, bool allowLook)
        {
            _movementEnabled = allowMove;
            _lookEnabled = allowLook;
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

            if (_lookEnabled)
            {
                Vector2 lookDelta = Vector2.zero;
                if (mouse != null && (Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed))
                {
                    lookDelta = mouse.delta.ReadValue() * lookSensitivity;
                }
                if (kb != null)
                {
                    if (kb.leftArrowKey.isPressed) lookDelta.x -= 65f * Time.deltaTime;
                    if (kb.rightArrowKey.isPressed) lookDelta.x += 65f * Time.deltaTime;
                    if (kb.upArrowKey.isPressed) lookDelta.y += 45f * Time.deltaTime;
                    if (kb.downArrowKey.isPressed) lookDelta.y -= 45f * Time.deltaTime;
                }

                _yaw += lookDelta.x;
                _pitch = Mathf.Clamp(_pitch - lookDelta.y, -55f, 55f);

                float viscosity = ordealController != null ? ordealController.LookViscosity : 0f;
                float smoothSpeed = Mathf.Lerp(26f, 3.2f, viscosity);
                _smoothedYaw = Mathf.Lerp(_smoothedYaw, _yaw, Time.deltaTime * smoothSpeed);
                _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, Time.deltaTime * smoothSpeed);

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
                worldMove.y = -4.5f;
                _cc.Move(worldMove * Time.deltaTime);

                if (cameraPivot != null)
                {
                    if (move.sqrMagnitude > 0.05f)
                    {
                        _stepTimer += Time.deltaTime * (mult < 0.6f ? 3.2f : 6.4f);
                        float sink = ordealController != null ? ordealController.StepSinkDepth : 0.018f;
                        float offsetY = -Mathf.Abs(Mathf.Sin(_stepTimer)) * sink;
                        cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, _basePivotLocalPos + new Vector3(0f, offsetY, 0f), Time.deltaTime * 10f);
                    }
                    else
                    {
                        cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, _basePivotLocalPos, Time.deltaTime * 6f);
                    }
                }
            }
        }
    }
}
