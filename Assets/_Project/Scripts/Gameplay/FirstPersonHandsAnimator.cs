using System;
using UnityEngine;

namespace Outstander.Gameplay
{
    public enum HeldItemMode
    {
        None,
        Cigarette,
        CoffeeMug,
        Revolver,
        ShieldSun,
        GripDock
    }

    /// <summary>
    /// Animates Meursault's rigged 12-bone first-person hands (FP_LeftHand & FP_RightHand):
    /// - Drives Generic bones (Forearm -> Hand -> Thumb/Index/Middle/Ring/Pinky _01/_02)
    ///   using verified NEGATIVE local X rotation to curl fingers downward toward the palm.
    /// - Supports 6 distinct narrative stances (None, Cigarette, CoffeeMug, Revolver, ShieldSun, GripDock),
    ///   smooth walk-cycle bob, camera-turn sway lag, heat/vertigo tremor, and revolver trigger pull + recoil.
    /// </summary>
    public class FirstPersonHandsAnimator : MonoBehaviour
    {
        [SerializeField] private Transform leftHandRoot;
        [SerializeField] private Transform rightHandRoot;
        [SerializeField] private GameObject cigaretteObj;
        [SerializeField] private GameObject revolverObj;
        [SerializeField] private GameObject coffeeMugObj;

        public HeldItemMode CurrentMode => _currentMode;

        private struct HandBoneRig
        {
            public Transform forearm;
            public Transform hand;
            public Transform thumb01, thumb02;
            public Transform index01, index02;
            public Transform middle01, middle02;
            public Transform ring01, ring02;
            public Transform pinky01, pinky02;

            public Quaternion restForearm, restHand;
            public Quaternion restThumb01, restThumb02;
            public Quaternion restIndex01, restIndex02;
            public Quaternion restMiddle01, restMiddle02;
            public Quaternion restRing01, restRing02;
            public Quaternion restPinky01, restPinky02;

            public int BoundCount;
        }

        private struct FingerPose
        {
            public float thumb1, thumb2;
            public float index1, index2;
            public float middle1, middle2;
            public float ring1, ring2;
            public float pinky1, pinky2;
            public float wristPitch, wristRoll;
        }

        private HandBoneRig _leftRig;
        private HandBoneRig _rightRig;
        private bool _rigsBound;

        private Vector3 _leftRestPos;
        private Quaternion _leftRestRot;
        private Vector3 _rightRestPos;
        private Quaternion _rightRestRot;
        private bool _posesCaptured;

        private HeldItemMode _currentMode = HeldItemMode.None;
        private float _tremorIntensity;
        private float _recoilAmount;
        private float _recoilVelocity;

        // Walk bob & camera-turn sway lag
        private float _walkSpeed01;
        private float _walkPhase;
        private Vector2 _swayLag;
        private Vector2 _pendingLookDelta;

        // Current smoothly interpolated finger poses
        private FingerPose _curLeftFingers;
        private FingerPose _curRightFingers;

        public int BoundBoneCount
        {
            get
            {
                if (!_rigsBound) BindHandRigs();
                return _leftRig.BoundCount + _rightRig.BoundCount;
            }
        }

        private void Awake()
        {
            CaptureRestPoses();
            BindHandRigs();
            ApplyItemVisibility();
        }

        public void Initialize(
            Transform leftHand,
            Transform rightHand,
            GameObject cigarette,
            GameObject revolver,
            GameObject coffeeMug = null)
        {
            leftHandRoot = leftHand;
            rightHandRoot = rightHand;
            cigaretteObj = cigarette;
            revolverObj = revolver;
            coffeeMugObj = coffeeMug;
            _posesCaptured = false;
            _rigsBound = false;
            CaptureRestPoses();
            BindHandRigs();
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

        public void SetMovementMotion(float walkSpeed01, float stepPhase)
        {
            _walkSpeed01 = Mathf.Clamp01(walkSpeed01);
            _walkPhase = stepPhase;
        }

        public void SetLookSway(Vector2 lookDelta)
        {
            _pendingLookDelta = lookDelta;
        }

        /// <summary>
        /// Immediately snaps hand roots & 12-bone finger curls to the active HeldItemMode (useful for EditMode QA captures).
        /// </summary>
        public void ApplyPoseImmediate()
        {
            CaptureRestPoses();
            BindHandRigs();
            ApplyItemVisibility();

            ComputeTargetsForMode(
                _currentMode,
                0f,
                out Vector3 targetOffsetL,
                out Vector3 targetEulerL,
                out Vector3 targetOffsetR,
                out Vector3 targetEulerR,
                out FingerPose leftFingers,
                out FingerPose rightFingers);

            if (leftHandRoot != null)
            {
                leftHandRoot.localPosition = _leftRestPos + targetOffsetL;
                leftHandRoot.localRotation = _leftRestRot * Quaternion.Euler(targetEulerL);
            }
            if (rightHandRoot != null)
            {
                rightHandRoot.localPosition = _rightRestPos + targetOffsetR;
                rightHandRoot.localRotation = _rightRestRot * Quaternion.Euler(targetEulerR);
            }

            _curLeftFingers = leftFingers;
            _curRightFingers = rightFingers;
            ApplyFingerRig(ref _leftRig, _curLeftFingers, isLeft: true);
            ApplyFingerRig(ref _rightRig, _curRightFingers, isLeft: false);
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

        private void BindHandRigs()
        {
            if (_rigsBound) return;
            _leftRig = BuildBoneRig(leftHandRoot);
            _rightRig = BuildBoneRig(rightHandRoot);
            _rigsBound = _leftRig.BoundCount > 0 || _rightRig.BoundCount > 0;
        }

        private static HandBoneRig BuildBoneRig(Transform root)
        {
            var rig = new HandBoneRig();
            if (root == null) return rig;

            rig.forearm = FindBone(root, "Forearm", ref rig.BoundCount, out rig.restForearm);
            rig.hand = FindBone(root, "Hand", ref rig.BoundCount, out rig.restHand);
            rig.thumb01 = FindBone(root, "Thumb_01", ref rig.BoundCount, out rig.restThumb01);
            rig.thumb02 = FindBone(root, "Thumb_02", ref rig.BoundCount, out rig.restThumb02);
            rig.index01 = FindBone(root, "Index_01", ref rig.BoundCount, out rig.restIndex01);
            rig.index02 = FindBone(root, "Index_02", ref rig.BoundCount, out rig.restIndex02);
            rig.middle01 = FindBone(root, "Middle_01", ref rig.BoundCount, out rig.restMiddle01);
            rig.middle02 = FindBone(root, "Middle_02", ref rig.BoundCount, out rig.restMiddle02);
            rig.ring01 = FindBone(root, "Ring_01", ref rig.BoundCount, out rig.restRing01);
            rig.ring02 = FindBone(root, "Ring_02", ref rig.BoundCount, out rig.restRing02);
            rig.pinky01 = FindBone(root, "Pinky_01", ref rig.BoundCount, out rig.restPinky01);
            rig.pinky02 = FindBone(root, "Pinky_02", ref rig.BoundCount, out rig.restPinky02);
            return rig;
        }

        private static Transform FindBone(Transform root, string exactName, ref int count, out Quaternion restRot)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, exactName, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                    restRot = all[i].localRotation;
                    return all[i];
                }
            }
            restRot = Quaternion.identity;
            return null;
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
            if (coffeeMugObj != null)
            {
                coffeeMugObj.SetActive(_currentMode == HeldItemMode.CoffeeMug);
            }
        }

        private void Update()
        {
            if (!_posesCaptured) CaptureRestPoses();
            if (!_rigsBound) BindHandRigs();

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

            // Smooth camera-turn sway lag
            Vector2 targetSway = new Vector2(
                Mathf.Clamp(-_pendingLookDelta.x * 0.0032f, -0.024f, 0.024f),
                Mathf.Clamp(_pendingLookDelta.y * 0.0024f, -0.018f, 0.018f));
            _swayLag = Vector2.Lerp(_swayLag, targetSway, Mathf.Clamp01(dt * 9.5f));
            _pendingLookDelta = Vector2.zero;

            // Walk-cycle bob
            float bobAmp = _walkSpeed01 * 0.012f;
            float walkBobX = Mathf.Cos(_walkPhase) * bobAmp * 0.75f;
            float walkBobY = -Mathf.Abs(Mathf.Sin(_walkPhase)) * bobAmp;
            Vector3 motionOffset = new Vector3(_swayLag.x + walkBobX, _swayLag.y + walkBobY, 0f);
            Vector3 swayEuler = new Vector3(_swayLag.y * 95f, -_swayLag.x * 110f, _swayLag.x * 85f);

            // Subtle breathing sway
            float breathY = Mathf.Sin(t * 1.65f) * 0.006f;
            float breathX = Mathf.Cos(t * 0.85f) * 0.0035f;
            float breathRoll = Mathf.Sin(t * 1.15f) * 1.2f;

            // Multi-frequency heat/vertigo tremor
            Vector3 tremorOffsetL = Vector3.zero;
            Vector3 tremorOffsetR = Vector3.zero;
            Vector3 tremorEulerR = Vector3.zero;
            if (_tremorIntensity > 0.01f)
            {
                float amp = _tremorIntensity * 0.011f;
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
                    Mathf.Sin(t * 22.9f) * 2.4f * _tremorIntensity,
                    Mathf.Cos(t * 19.3f) * 1.8f * _tremorIntensity,
                    Mathf.Sin(t * 27.4f) * 2.8f * _tremorIntensity);
            }

            ComputeTargetsForMode(
                _currentMode,
                t,
                out Vector3 targetOffsetL,
                out Vector3 targetEulerL,
                out Vector3 targetOffsetR,
                out Vector3 targetEulerR,
                out FingerPose targetLeftFingers,
                out FingerPose targetRightFingers);

            // Recoil kickback & muzzle pitch climb on right hand
            Vector3 recoilPos = new Vector3(0f, _recoilAmount * 0.055f, -_recoilAmount * 0.095f);
            Vector3 recoilEuler = new Vector3(-_recoilAmount * 34f, _recoilAmount * 4f, _recoilAmount * 8f);

            float lerpSpeed = Mathf.Clamp01(dt * 8.5f);
            if (leftHandRoot != null)
            {
                Vector3 desiredPosL = _leftRestPos + targetOffsetL + motionOffset + new Vector3(breathX, breathY, 0f) + tremorOffsetL;
                Quaternion desiredRotL = _leftRestRot * Quaternion.Euler(targetEulerL + swayEuler + new Vector3(0f, 0f, breathRoll));
                leftHandRoot.localPosition = Vector3.Lerp(leftHandRoot.localPosition, desiredPosL, lerpSpeed);
                leftHandRoot.localRotation = Quaternion.Slerp(leftHandRoot.localRotation, desiredRotL, lerpSpeed);
            }

            if (rightHandRoot != null)
            {
                Vector3 desiredPosR = _rightRestPos + targetOffsetR + motionOffset + new Vector3(-breathX, breathY, 0f) + tremorOffsetR + recoilPos;
                Quaternion desiredRotR = _rightRestRot * Quaternion.Euler(targetEulerR + swayEuler + new Vector3(0f, 0f, -breathRoll) + tremorEulerR + recoilEuler);
                float rSpeed = _recoilAmount > 0.1f ? Mathf.Clamp01(dt * 24f) : lerpSpeed;
                rightHandRoot.localPosition = Vector3.Lerp(rightHandRoot.localPosition, desiredPosR, rSpeed);
                rightHandRoot.localRotation = Quaternion.Slerp(rightHandRoot.localRotation, desiredRotR, rSpeed);
            }

            // Smoothly articulate 12 Generic finger bones per hand
            float fingerLerp = Mathf.Clamp01(dt * 11f);
            _curLeftFingers = LerpFingers(_curLeftFingers, targetLeftFingers, fingerLerp);
            _curRightFingers = LerpFingers(_curRightFingers, targetRightFingers, fingerLerp);
            ApplyFingerRig(ref _leftRig, _curLeftFingers, isLeft: true);
            ApplyFingerRig(ref _rightRig, _curRightFingers, isLeft: false);
        }

        private void ComputeTargetsForMode(
            HeldItemMode mode,
            float t,
            out Vector3 targetOffsetL,
            out Vector3 targetEulerL,
            out Vector3 targetOffsetR,
            out Vector3 targetEulerR,
            out FingerPose leftFingers,
            out FingerPose rightFingers)
        {
            FingerPose relaxed = new FingerPose
            {
                thumb1 = 10f, thumb2 = 12f,
                index1 = 12f, index2 = 16f,
                middle1 = 16f, middle2 = 20f,
                ring1 = 20f, ring2 = 24f,
                pinky1 = 24f, pinky2 = 28f
            };

            leftFingers = relaxed;
            rightFingers = relaxed;

            switch (mode)
            {
                case HeldItemMode.Cigarette:
                {
                    float drawCycle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.42f)), 6f);
                    targetOffsetL = new Vector3(0.045f, 0.032f + drawCycle * 0.045f, 0.015f - drawCycle * 0.05f);
                    targetEulerL = new Vector3(-16f - drawCycle * 12f, 18f, -10f);
                    targetOffsetR = new Vector3(0.01f, -0.025f, -0.01f);
                    targetEulerR = new Vector3(8f, -6f, 4f);

                    leftFingers = new FingerPose
                    {
                        thumb1 = 24f, thumb2 = 20f,
                        index1 = 14f, index2 = 12f,
                        middle1 = 16f, middle2 = 14f,
                        ring1 = 58f, ring2 = 64f,
                        pinky1 = 64f, pinky2 = 68f,
                        wristPitch = -6f
                    };
                    break;
                }
                case HeldItemMode.CoffeeMug:
                {
                    targetOffsetL = new Vector3(-0.01f, -0.03f, -0.01f);
                    targetEulerL = new Vector3(10f, 8f, -6f);
                    targetOffsetR = new Vector3(-0.065f, 0.045f, 0.042f);
                    targetEulerR = new Vector3(-8f, -12f, 6f);

                    rightFingers = new FingerPose
                    {
                        thumb1 = 34f, thumb2 = 28f,
                        index1 = 68f, index2 = 72f,
                        middle1 = 72f, middle2 = 76f,
                        ring1 = 72f, ring2 = 76f,
                        pinky1 = 68f, pinky2 = 70f,
                        wristPitch = 4f
                    };
                    break;
                }
                case HeldItemMode.Revolver:
                {
                    targetOffsetL = new Vector3(0.055f, 0.015f, -0.02f);
                    targetEulerL = new Vector3(6f, 16f, -10f);
                    targetOffsetR = new Vector3(-0.070f, 0.052f, 0.048f);
                    targetEulerR = new Vector3(-8f, -10f, -4f);

                    leftFingers = new FingerPose
                    {
                        thumb1 = 22f, thumb2 = 18f,
                        index1 = 42f, index2 = 46f,
                        middle1 = 46f, middle2 = 50f,
                        ring1 = 48f, ring2 = 52f,
                        pinky1 = 48f, pinky2 = 52f
                    };

                    float triggerPull = _recoilAmount * 28f;
                    rightFingers = new FingerPose
                    {
                        thumb1 = 30f, thumb2 = 26f,
                        index1 = 24f + triggerPull, index2 = 34f + triggerPull,
                        middle1 = 74f, middle2 = 82f,
                        ring1 = 78f, ring2 = 84f,
                        pinky1 = 76f, pinky2 = 82f,
                        wristPitch = -4f
                    };
                    break;
                }
                case HeldItemMode.ShieldSun:
                {
                    // Left hand raised high toward brow with open flat palm shielding blinding 42°C sun
                    targetOffsetL = new Vector3(0.055f, 0.165f, -0.035f);
                    targetEulerL = new Vector3(-34f, 24f, -38f);
                    targetOffsetR = new Vector3(0.01f, -0.02f, 0.0f);
                    targetEulerR = new Vector3(6f, -8f, 4f);

                    leftFingers = new FingerPose
                    {
                        thumb1 = 12f, thumb2 = 8f,
                        index1 = 4f, index2 = 5f,
                        middle1 = 5f, middle2 = 6f,
                        ring1 = 6f, ring2 = 7f,
                        pinky1 = 8f, pinky2 = 9f,
                        wristPitch = 10f
                    };
                    break;
                }
                case HeldItemMode.GripDock:
                {
                    // Both hands raised forward gripping the heavy mahogany Courtroom defendant dock rail
                    targetOffsetL = new Vector3(0.035f, 0.015f, 0.065f);
                    targetEulerL = new Vector3(12f, 8f, -6f);
                    targetOffsetR = new Vector3(-0.035f, 0.015f, 0.065f);
                    targetEulerR = new Vector3(12f, -8f, 6f);

                    FingerPose railGrip = new FingerPose
                    {
                        thumb1 = 28f, thumb2 = 24f,
                        index1 = 66f, index2 = 72f,
                        middle1 = 68f, middle2 = 74f,
                        ring1 = 68f, ring2 = 74f,
                        pinky1 = 64f, pinky2 = 70f,
                        wristPitch = 8f
                    };
                    leftFingers = railGrip;
                    rightFingers = railGrip;
                    break;
                }
                default:
                {
                    targetOffsetL = Vector3.zero;
                    targetEulerL = Vector3.zero;
                    targetOffsetR = Vector3.zero;
                    targetEulerR = Vector3.zero;
                    break;
                }
            }
        }

        private static FingerPose LerpFingers(FingerPose a, FingerPose b, float t)
        {
            return new FingerPose
            {
                thumb1 = Mathf.Lerp(a.thumb1, b.thumb1, t),
                thumb2 = Mathf.Lerp(a.thumb2, b.thumb2, t),
                index1 = Mathf.Lerp(a.index1, b.index1, t),
                index2 = Mathf.Lerp(a.index2, b.index2, t),
                middle1 = Mathf.Lerp(a.middle1, b.middle1, t),
                middle2 = Mathf.Lerp(a.middle2, b.middle2, t),
                ring1 = Mathf.Lerp(a.ring1, b.ring1, t),
                ring2 = Mathf.Lerp(a.ring2, b.ring2, t),
                pinky1 = Mathf.Lerp(a.pinky1, b.pinky1, t),
                pinky2 = Mathf.Lerp(a.pinky2, b.pinky2, t),
                wristPitch = Mathf.Lerp(a.wristPitch, b.wristPitch, t),
                wristRoll = Mathf.Lerp(a.wristRoll, b.wristRoll, t)
            };
        }

        private static void ApplyFingerRig(ref HandBoneRig rig, FingerPose pose, bool isLeft)
        {
            if (rig.BoundCount == 0) return;

            // Verified curl axis from Wave 1 asset-fixer: NEGATIVE local X curls fingers downward toward palm!
            if (rig.hand != null)
            {
                rig.hand.localRotation = rig.restHand * Quaternion.Euler(pose.wristPitch, 0f, isLeft ? pose.wristRoll : -pose.wristRoll);
            }

            float thumbInward = isLeft ? 10f : -10f;
            if (rig.thumb01 != null) rig.thumb01.localRotation = rig.restThumb01 * Quaternion.Euler(-pose.thumb1, thumbInward, 0f);
            if (rig.thumb02 != null) rig.thumb02.localRotation = rig.restThumb02 * Quaternion.Euler(-pose.thumb2, 0f, 0f);

            if (rig.index01 != null) rig.index01.localRotation = rig.restIndex01 * Quaternion.Euler(-pose.index1, 0f, 0f);
            if (rig.index02 != null) rig.index02.localRotation = rig.restIndex02 * Quaternion.Euler(-pose.index2, 0f, 0f);

            if (rig.middle01 != null) rig.middle01.localRotation = rig.restMiddle01 * Quaternion.Euler(-pose.middle1, 0f, 0f);
            if (rig.middle02 != null) rig.middle02.localRotation = rig.restMiddle02 * Quaternion.Euler(-pose.middle2, 0f, 0f);

            if (rig.ring01 != null) rig.ring01.localRotation = rig.restRing01 * Quaternion.Euler(-pose.ring1, 0f, 0f);
            if (rig.ring02 != null) rig.ring02.localRotation = rig.restRing02 * Quaternion.Euler(-pose.ring2, 0f, 0f);

            if (rig.pinky01 != null) rig.pinky01.localRotation = rig.restPinky01 * Quaternion.Euler(-pose.pinky1, 0f, 0f);
            if (rig.pinky02 != null) rig.pinky02.localRotation = rig.restPinky02 * Quaternion.Euler(-pose.pinky2, 0f, 0f);
        }
    }
}
