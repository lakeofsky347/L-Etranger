using System;
using UnityEngine;
using UnityEngine.Rendering;
using Outstander.Visuals;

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
    ///   smooth walk-cycle bob, camera-turn sway lag, heat/vertigo tremor, 2nd-order underdamped revolver recoil
    ///   with warm HDR muzzle flash, two-hand collar-grab surge, and Ending 3C forced marionette suspension.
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

        // 2nd-order underdamped wrist-kick recoil spring + sharp trigger-finger squeeze snap
        private float _recoilSpringPos;
        private float _recoilSpringVel;
        private float _triggerSnap;

        // Reusable warm HDR revolver muzzle flash (PointLight + faceted starburst quad)
        private GameObject _muzzleFlashRoot;
        private Transform _muzzleStarburstTf;
        private Light _muzzleFlashLight;
        private float _muzzleFlashDuration = 0.075f;
        private float _muzzleFlashRemaining;
        private static Mesh _cachedStarburstMesh;

        // Prison Chaplain collar-grab two-hand surge
        private bool _twoHandSurgeActive;
        private float _twoHandSurgeElapsed;
        private float _twoHandSurgeDuration = 0.55f;

        // Ending 3C forced marionette string seizure pose + mechanical yank spring
        private bool _forcedMarionettePose;
        private float _marionetteBlend;
        private float _marionetteYankPos;
        private float _marionetteYankVel;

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

        /// <summary>
        /// Fires a crisp 2nd-order underdamped wrist-kick recoil spring with upward barrel flip,
        /// backward kick, and sharp trigger-finger squeeze snap. Default strength=1.0f preserves full backward compatibility.
        /// </summary>
        public void TriggerRecoil(float strength = 1.0f)
        {
            float s = Mathf.Clamp(strength, 0.2f, 2.5f);
            _recoilSpringPos = Mathf.Clamp(_recoilSpringPos + 0.34f * s, 0f, 1.85f);
            _recoilSpringVel += 19.0f * s;
            _triggerSnap = Mathf.Clamp01(_triggerSnap + 1.0f * s);
        }

        /// <summary>
        /// Flashes a reusable warm HDR PointLight + tiny faceted emissive starburst quad at the tip of revolverObj
        /// for ~75ms on each beach gunshot.
        /// </summary>
        public void TriggerMuzzleFlash(float duration = 0.075f)
        {
            EnsureMuzzleFlashRig();
            if (_muzzleFlashRoot == null) return;

            _muzzleFlashDuration = Mathf.Max(0.02f, duration);
            _muzzleFlashRemaining = _muzzleFlashDuration;
            _muzzleFlashRoot.SetActive(true);

            if (_muzzleStarburstTf != null)
            {
                _muzzleStarburstTf.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                _muzzleStarburstTf.localScale = Vector3.one * 1.15f;
            }
            if (_muzzleFlashLight != null)
            {
                _muzzleFlashLight.intensity = 9.5f;
            }
        }

        /// <summary>
        /// Prison Chaplain collar-grab outburst: both hands surge decisively forward with clenched fists
        /// and damped physical rebound.
        /// </summary>
        public void TriggerTwoHandSurge(float duration = 0.55f)
        {
            _twoHandSurgeDuration = Mathf.Max(0.20f, duration);
            _twoHandSurgeElapsed = 0f;
            _twoHandSurgeActive = true;
        }

        /// <summary>
        /// Ending 3C marionette seizure: mechanically yanks both wrists upward and suspends them stiffly
        /// in quantized puppet-string cadence as silver strings attach to Meursault's hands.
        /// </summary>
        public void SetForcedMarionettePose(bool active)
        {
            if (active && !_forcedMarionettePose)
            {
                _marionetteYankVel = 15.0f;
            }
            _forcedMarionettePose = active;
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

        private void EnsureMuzzleFlashRig()
        {
            if (_muzzleFlashRoot != null) return;
            Transform parentTf = revolverObj != null ? revolverObj.transform : rightHandRoot;
            if (parentTf == null) return;

            // Compute revolver barrel tip cleanly in revolverObj local space (handles FBX child rotations)
            Vector3 muzzleLocalPos = new Vector3(0f, 0.042f, 0.215f);
            if (revolverObj != null)
            {
                var filters = revolverObj.GetComponentsInChildren<MeshFilter>(true);
                bool hasLocalBounds = false;
                Bounds localBounds = default;
                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    Bounds mb = mf.sharedMesh.bounds;
                    Vector3 ext = mb.extents;
                    Vector3 ctr = mb.center;
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sy = -1; sy <= 1; sy += 2)
                        {
                            for (int sz = -1; sz <= 1; sz += 2)
                            {
                                Vector3 cornerMesh = ctr + new Vector3(ext.x * sx, ext.y * sy, ext.z * sz);
                                Vector3 cornerWorld = mf.transform.TransformPoint(cornerMesh);
                                Vector3 cornerLocal = revolverObj.transform.InverseTransformPoint(cornerWorld);
                                if (!hasLocalBounds)
                                {
                                    localBounds = new Bounds(cornerLocal, Vector3.zero);
                                    hasLocalBounds = true;
                                }
                                else
                                {
                                    localBounds.Encapsulate(cornerLocal);
                                }
                            }
                        }
                    }
                }
                if (hasLocalBounds && localBounds.max.z > 0.08f && localBounds.max.z < 0.65f)
                {
                    float tipY = Mathf.Clamp(Mathf.Lerp(localBounds.center.y, localBounds.max.y, 0.45f), 0.01f, 0.09f);
                    muzzleLocalPos = new Vector3(localBounds.center.x, tipY, localBounds.max.z + 0.016f);
                }
            }

            _muzzleFlashRoot = new GameObject("RevolverMuzzleFlash");
            _muzzleFlashRoot.transform.SetParent(parentTf, false);
            _muzzleFlashRoot.transform.localPosition = muzzleLocalPos;
            _muzzleFlashRoot.transform.localRotation = Quaternion.identity;

            // Warm HDR muzzle flash PointLight
            _muzzleFlashLight = _muzzleFlashRoot.AddComponent<Light>();
            _muzzleFlashLight.type = LightType.Point;
            _muzzleFlashLight.color = new Color(1.0f, 0.78f, 0.36f);
            _muzzleFlashLight.range = 5.8f;
            _muzzleFlashLight.intensity = 9.5f;
            _muzzleFlashLight.shadows = LightShadows.None;

            // Tiny faceted emissive starburst quad assembly
            var burstGo = new GameObject("MuzzleStarburst");
            burstGo.transform.SetParent(_muzzleFlashRoot.transform, false);
            _muzzleStarburstTf = burstGo.transform;

            var burstMf = burstGo.AddComponent<MeshFilter>();
            burstMf.sharedMesh = GetOrCreateMuzzleStarburstMesh();

            var burstMr = burstGo.AddComponent<MeshRenderer>();
            burstMr.sharedMaterial = Palette.GetSignatureAccentMaterial("RevolverMuzzleFlashHDR", new Color(1.0f, 0.88f, 0.46f), 3.0f);
            burstMr.shadowCastingMode = ShadowCastingMode.Off;
            burstMr.receiveShadows = false;

            _muzzleFlashRoot.SetActive(false);
        }

        private static Mesh GetOrCreateMuzzleStarburstMesh()
        {
            if (_cachedStarburstMesh != null) return _cachedStarburstMesh;

            var mesh = new Mesh { name = "FacetedMuzzleStarburst" };
            const int spikes = 8;
            int ringVerts = spikes * 2;
            var verts = new Vector3[ringVerts + 2 + 8];
            var tris = new int[ringVerts * 6 + 12];

            // Front-facing 8-point starburst (double-sided for clean visibility)
            verts[0] = Vector3.zero;
            verts[1] = new Vector3(0f, 0f, 0.008f);
            for (int i = 0; i < ringVerts; i++)
            {
                float ang = (i / (float)ringVerts) * Mathf.PI * 2f;
                bool isTip = (i % 2 == 0);
                float r = isTip ? 0.058f : 0.017f;
                float zOff = isTip ? 0.014f : 0.003f;
                verts[2 + i] = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, zOff);
            }

            int ti = 0;
            for (int i = 0; i < ringVerts; i++)
            {
                int next = (i + 1) % ringVerts;
                // Back face (seen from first-person camera looking down +Z barrel)
                tris[ti++] = 0;
                tris[ti++] = 2 + i;
                tris[ti++] = 2 + next;
                // Front face
                tris[ti++] = 1;
                tris[ti++] = 2 + next;
                tris[ti++] = 2 + i;
            }

            // Longitudinal +Z faceted flame plume diamond (crossed vertical & horizontal planes)
            int baseIdx = 2 + ringVerts;
            verts[baseIdx + 0] = new Vector3(0f, 0f, 0f);
            verts[baseIdx + 1] = new Vector3(0f, 0.026f, 0.035f);
            verts[baseIdx + 2] = new Vector3(0f, 0f, 0.095f);
            verts[baseIdx + 3] = new Vector3(0f, -0.026f, 0.035f);

            verts[baseIdx + 4] = new Vector3(0f, 0f, 0f);
            verts[baseIdx + 5] = new Vector3(0.026f, 0f, 0.035f);
            verts[baseIdx + 6] = new Vector3(0f, 0f, 0.095f);
            verts[baseIdx + 7] = new Vector3(-0.026f, 0f, 0.035f);

            // Vertical diamond (double-sided)
            tris[ti++] = baseIdx + 0; tris[ti++] = baseIdx + 1; tris[ti++] = baseIdx + 2;
            tris[ti++] = baseIdx + 0; tris[ti++] = baseIdx + 2; tris[ti++] = baseIdx + 3;
            // Horizontal diamond
            tris[ti++] = baseIdx + 4; tris[ti++] = baseIdx + 5; tris[ti++] = baseIdx + 6;
            tris[ti++] = baseIdx + 4; tris[ti++] = baseIdx + 6; tris[ti++] = baseIdx + 7;

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _cachedStarburstMesh = mesh;
            return _cachedStarburstMesh;
        }

        private void Update()
        {
            if (!_posesCaptured) CaptureRestPoses();
            if (!_rigsBound) BindHandRigs();

            float dt = Time.deltaTime;
            float clampedDt = Mathf.Min(0.04f, dt);
            float t = Time.time;

            // 1. Crisp 2nd-order underdamped wrist-kick recoil spring + trigger snap decay
            if (Mathf.Abs(_recoilSpringPos) > 0.0008f || Mathf.Abs(_recoilSpringVel) > 0.002f)
            {
                const float omega = 22.0f;
                const float zeta = 0.38f;
                int steps = clampedDt > 0.02f ? 2 : 1;
                float h = clampedDt / steps;
                for (int s = 0; s < steps; s++)
                {
                    float acc = -(omega * omega) * _recoilSpringPos - (2f * zeta * omega) * _recoilSpringVel;
                    _recoilSpringVel += acc * h;
                    _recoilSpringPos += _recoilSpringVel * h;
                }
                _recoilSpringPos = Mathf.Clamp(_recoilSpringPos, -0.35f, 1.95f);
            }
            else
            {
                _recoilSpringPos = 0f;
                _recoilSpringVel = 0f;
            }
            if (_triggerSnap > 0.001f)
            {
                _triggerSnap = Mathf.MoveTowards(_triggerSnap, 0f, dt * 6.5f);
            }

            // 2. Muzzle flash decay (~75ms warm HDR burst)
            if (_muzzleFlashRemaining > 0f)
            {
                _muzzleFlashRemaining = Mathf.Max(0f, _muzzleFlashRemaining - dt);
                float flash01 = _muzzleFlashRemaining / Mathf.Max(0.01f, _muzzleFlashDuration);
                if (_muzzleFlashLight != null)
                {
                    _muzzleFlashLight.intensity = 9.5f * flash01 * flash01;
                }
                if (_muzzleStarburstTf != null)
                {
                    float sc = Mathf.Lerp(0.25f, 1.25f, Mathf.Sqrt(flash01));
                    _muzzleStarburstTf.localScale = new Vector3(sc, sc, sc * 1.15f);
                }
                if (_muzzleFlashRemaining <= 0f && _muzzleFlashRoot != null)
                {
                    _muzzleFlashRoot.SetActive(false);
                }
            }

            // 3. Prison Chaplain collar-grab two-hand surge envelope
            float surgeWeight = 0f;
            if (_twoHandSurgeActive)
            {
                _twoHandSurgeElapsed += dt;
                float u = _twoHandSurgeElapsed / _twoHandSurgeDuration;
                if (u >= 1f)
                {
                    _twoHandSurgeActive = false;
                    surgeWeight = 0f;
                }
                else if (u < 0.28f)
                {
                    // Explosive forward lunge
                    float k = u / 0.28f;
                    surgeWeight = Mathf.Sin(k * Mathf.PI * 0.5f);
                }
                else if (u < 0.52f)
                {
                    // Clenched collar-grip tension hold with subtle shudder
                    surgeWeight = 1.0f + Mathf.Sin(u * 46f) * 0.04f;
                }
                else
                {
                    // Damped physical rebound settle
                    float r = (u - 0.52f) / 0.48f;
                    surgeWeight = Mathf.Pow(1f - r, 1.7f) * Mathf.Cos(r * Mathf.PI * 1.1f);
                }
            }

            // 4. Ending 3C forced marionette suspension blend & upward yank spring
            float targetMarionette = _forcedMarionettePose ? 1f : 0f;
            _marionetteBlend = Mathf.Lerp(_marionetteBlend, targetMarionette, 1f - Mathf.Exp(-(_forcedMarionettePose ? 12f : 6f) * dt));
            if (Mathf.Abs(_marionetteYankPos) > 0.0005f || Mathf.Abs(_marionetteYankVel) > 0.002f)
            {
                const float mOmega = 17.5f;
                const float mZeta = 0.34f;
                float mAcc = -(mOmega * mOmega) * _marionetteYankPos - (2f * mZeta * mOmega) * _marionetteYankVel;
                _marionetteYankVel += mAcc * clampedDt;
                _marionetteYankPos = Mathf.Clamp(_marionetteYankPos + _marionetteYankVel * clampedDt, -0.35f, 1.25f);
            }
            else
            {
                _marionetteYankPos = 0f;
                _marionetteYankVel = 0f;
            }

            // 5. Smooth camera-turn sway lag
            Vector2 targetSway = new Vector2(
                Mathf.Clamp(-_pendingLookDelta.x * 0.0032f, -0.024f, 0.024f),
                Mathf.Clamp(_pendingLookDelta.y * 0.0024f, -0.018f, 0.018f));
            _swayLag = Vector2.Lerp(_swayLag, targetSway, Mathf.Clamp01(dt * 9.5f));
            _pendingLookDelta = Vector2.zero;

            // 6. Walk-cycle bob
            float bobAmp = _walkSpeed01 * 0.012f;
            float walkBobX = Mathf.Cos(_walkPhase) * bobAmp * 0.75f;
            float walkBobY = -Mathf.Abs(Mathf.Sin(_walkPhase)) * bobAmp;
            Vector3 motionOffset = new Vector3(_swayLag.x + walkBobX, _swayLag.y + walkBobY, 0f);
            Vector3 swayEuler = new Vector3(_swayLag.y * 95f, -_swayLag.x * 110f, _swayLag.x * 85f);

            // 7. Subtle breathing sway
            float breathY = Mathf.Sin(t * 1.65f) * 0.006f;
            float breathX = Mathf.Cos(t * 0.85f) * 0.0035f;
            float breathRoll = Mathf.Sin(t * 1.15f) * 1.2f;

            // 8. Multi-frequency heat/vertigo tremor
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

            // Layer two-hand collar-grab surge cleanly on top of current stance
            if (_twoHandSurgeActive)
            {
                targetOffsetL += new Vector3(0.068f, 0.072f, 0.195f) * surgeWeight;
                targetEulerL += new Vector3(-22f, 24f, -18f) * surgeWeight;
                targetOffsetR += new Vector3(-0.068f, 0.072f, 0.195f) * surgeWeight;
                targetEulerR += new Vector3(-22f, -24f, 18f) * surgeWeight;

                float fistBlend = Mathf.Clamp01(surgeWeight * 1.35f);
                FingerPose clenchedFist = new FingerPose
                {
                    thumb1 = 44f, thumb2 = 38f,
                    index1 = 84f, index2 = 90f,
                    middle1 = 86f, middle2 = 92f,
                    ring1 = 86f, ring2 = 92f,
                    pinky1 = 82f, pinky2 = 88f,
                    wristPitch = -10f
                };
                targetLeftFingers = LerpFingers(targetLeftFingers, clenchedFist, fistBlend);
                targetRightFingers = LerpFingers(targetRightFingers, clenchedFist, fistBlend);
            }

            // Layer Ending 3C forced marionette wrist seizure & 3.8 FPS puppet-string cadence
            if (_marionetteBlend > 0.005f)
            {
                float stepped = Mathf.Floor(t * 3.8f) / 3.8f;
                float yankLift = _marionetteYankPos * 0.065f;
                float twitchY = Mathf.Sin(stepped * 2.8f) * 0.014f;
                float twitchPitch = Mathf.Cos(stepped * 2.2f) * 7.5f;
                float twitchRoll = Mathf.Sin(stepped * 3.1f) * 9.0f;

                Vector3 marOffsetL = new Vector3(-0.025f, 0.145f + yankLift + twitchY, 0.078f);
                Vector3 marEulerL = new Vector3(-42f + twitchPitch, 14f, -22f + twitchRoll);
                Vector3 marOffsetR = new Vector3(0.025f, 0.155f + yankLift - twitchY, 0.078f);
                Vector3 marEulerR = new Vector3(-44f - twitchPitch, -14f, 22f - twitchRoll);

                targetOffsetL = Vector3.Lerp(targetOffsetL, marOffsetL, _marionetteBlend);
                targetEulerL = Vector3.Lerp(targetEulerL, marEulerL, _marionetteBlend);
                targetOffsetR = Vector3.Lerp(targetOffsetR, marOffsetR, _marionetteBlend);
                targetEulerR = Vector3.Lerp(targetEulerR, marEulerR, _marionetteBlend);

                FingerPose suspendedMarionette = new FingerPose
                {
                    thumb1 = 18f, thumb2 = 16f,
                    index1 = 30f, index2 = 38f,
                    middle1 = 34f, middle2 = 42f,
                    ring1 = 38f, ring2 = 46f,
                    pinky1 = 42f, pinky2 = 48f,
                    wristPitch = 34f,
                    wristRoll = twitchRoll * 0.6f
                };
                targetLeftFingers = LerpFingers(targetLeftFingers, suspendedMarionette, _marionetteBlend);
                targetRightFingers = LerpFingers(targetRightFingers, suspendedMarionette, _marionetteBlend);
            }

            // Crisp 2nd-order underdamped recoil kickback & upward barrel flip on right hand
            Vector3 recoilPos = new Vector3(0f, _recoilSpringPos * 0.060f, -_recoilSpringPos * 0.105f);
            Vector3 recoilEuler = new Vector3(-_recoilSpringPos * 38f, _recoilSpringPos * 4.5f, _recoilSpringPos * 9f);
            targetRightFingers.wristPitch -= _recoilSpringPos * 14f;

            float baseLerp = Mathf.Clamp01(dt * 8.5f);
            float surgeOrPuppetSpeed = (_twoHandSurgeActive || _forcedMarionettePose) ? Mathf.Clamp01(dt * 24f) : baseLerp;
            bool recoilHot = Mathf.Abs(_recoilSpringPos) > 0.02f || Mathf.Abs(_recoilSpringVel) > 0.05f;
            float rSpeed = recoilHot ? Mathf.Clamp01(dt * 36f) : surgeOrPuppetSpeed;

            if (leftHandRoot != null)
            {
                float motionScale = 1f - _marionetteBlend * 0.75f;
                Vector3 desiredPosL = _leftRestPos + targetOffsetL + (motionOffset + new Vector3(breathX, breathY, 0f)) * motionScale + tremorOffsetL;
                Quaternion desiredRotL = _leftRestRot * Quaternion.Euler(targetEulerL + (swayEuler + new Vector3(0f, 0f, breathRoll)) * motionScale);
                leftHandRoot.localPosition = Vector3.Lerp(leftHandRoot.localPosition, desiredPosL, surgeOrPuppetSpeed);
                leftHandRoot.localRotation = Quaternion.Slerp(leftHandRoot.localRotation, desiredRotL, surgeOrPuppetSpeed);
            }

            if (rightHandRoot != null)
            {
                float motionScale = 1f - _marionetteBlend * 0.75f;
                Vector3 desiredPosR = _rightRestPos + targetOffsetR + (motionOffset + new Vector3(-breathX, breathY, 0f)) * motionScale + tremorOffsetR + recoilPos;
                Quaternion desiredRotR = _rightRestRot * Quaternion.Euler(targetEulerR + (swayEuler + new Vector3(0f, 0f, -breathRoll)) * motionScale + tremorEulerR + recoilEuler);
                rightHandRoot.localPosition = Vector3.Lerp(rightHandRoot.localPosition, desiredPosR, rSpeed);
                rightHandRoot.localRotation = Quaternion.Slerp(rightHandRoot.localRotation, desiredRotR, rSpeed);
            }

            // Smoothly articulate 12 Generic finger bones per hand (snappier on trigger pull or collar surge)
            float fingerLerpL = _twoHandSurgeActive ? Mathf.Clamp01(dt * 22f) : Mathf.Clamp01(dt * 11f);
            float fingerLerpR = (recoilHot || _triggerSnap > 0.05f || _twoHandSurgeActive) ? Mathf.Clamp01(dt * 28f) : Mathf.Clamp01(dt * 11f);
            _curLeftFingers = LerpFingers(_curLeftFingers, targetLeftFingers, fingerLerpL);
            _curRightFingers = LerpFingers(_curRightFingers, targetRightFingers, fingerLerpR);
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

                    float triggerPull = Mathf.Max(Mathf.Clamp01(_recoilSpringPos), _triggerSnap) * 34f;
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
