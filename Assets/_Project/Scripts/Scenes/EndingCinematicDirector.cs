using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Outstander.Audio;
using Outstander.Core;
using Outstander.Gameplay;
using Outstander.UI;
using Outstander.Visuals;

namespace Outstander.Scenes
{
    /// <summary>
    /// Orchestrates bespoke V3 art-cinema 3D cinematography (10.8s-13.5s) for all 8 Camus endings
    /// using MeursaultFirstPersonController.SetCinematicCameraPose(...), OutstanderUI cinematic overlay,
    /// multi-beat Hermite/SmoothStep camera choreography, breathing painterly holds, dynamic sky/lighting
    /// transitions, and coordinate-resilient V3 landmark anchor discovery (with full V2 scene compatibility).
    /// Also exposes ConfigureEndingKeyFrame(...) and RestoreDefaultStaging() for OutstanderAssetAudit & PlayMode safety.
    /// </summary>
    public class EndingCinematicDirector : MonoBehaviour
    {
        // V3 Art-Cinema Breathing Cadence Constants (10.5s - 13.5s per ending; skip locked until 3.5s)
        public const float MinWatchBeforeSkip = 3.5f;

        public const float DurationEternalSunday1A = 11.2f;
        public const float DurationGreyParis1B = 11.6f;
        public const float DurationDarkSea2 = 11.0f;
        public const float DurationGentleIndifference3A = 12.4f;
        public const float DurationIsolatedScapegoat3B = 10.8f;
        public const float DurationMarionetteMask3C = 11.8f;
        public const float DurationThreeYearsLight3D = 12.2f;
        public const float DurationInvincibleSummer4PartA = 5.4f;
        public const float DurationInvincibleSummer4PartB = 8.1f;
        public const float DurationInvincibleSummer4 = DurationInvincibleSummer4PartA + DurationInvincibleSummer4PartB; // 13.5f

        // Optional V3 Named Landmark Anchors (full backward compatibility with V2 fallback coordinates)
        public const string AnchorBalcony1A = "V3_RueDeLyon_Balcony";
        public const string AnchorEastCargoSteamer1B = "V3_EastCargoPier_Steamer";
        public const string AnchorWestBathingSteps2 = "V3_WestBathingCove_Steps";
        public const string AnchorPrisonStarryWindow = "V3_Prison_StarryWindow";
        public const string AnchorCourtDefendantDock = "V3_Court_DefendantDock";
        public const string AnchorCourtPublicGallery = "V3_Court_PublicGallery";
        public const string AnchorApartmentSteps3D = "V3_Apartment_Steps";
        public const string AnchorBeachSpring4 = "V3_Beach_Spring";
        public const string AnchorBelcourtHarborOverview4 = "V3_Belcourt_HarborOverview";
        public const string AnchorPrisonChaplainDefault = "V3_Prison_ChaplainSpawn";

        [Header("Zone Roots & Lighting")]
        public Transform vigilRoot;
        public Transform algiersRoot;
        public Transform beachRoot;
        public Transform courtRoot;
        public Transform prisonRoot;
        public Transform starSkyAnchor;
        public Light mainDirectionalLight;
        public Material daySkyMaterial;
        public Material beachSkyMaterial;
        public Material nightSkyMaterial;

        [Header("Controllers")]
        public MeursaultFirstPersonController playerController;
        public FirstPersonHandsAnimator handsAnimator;
        public VertigoDistortionDirector vertigoDirector;
        public MarionetteCourtStage marionetteStage;
        public AlgiersScheduleDirector scheduleDirector;
        public PhysiologicalAudioDirector audioDirector;
        public OutstanderUI ui;

        public bool IsPlaying { get; private set; }

        private Coroutine _activeRoutine;
        private Action _onCompleteCallback;

        public void Initialize(OutstanderGameDirector director)
        {
            if (director == null) return;
            vigilRoot = director.vigilRoot;
            algiersRoot = director.algiersRoot;
            beachRoot = director.beachRoot;
            courtRoot = director.courtRoot;
            prisonRoot = director.prisonRoot;
            starSkyAnchor = director.starSkyAnchor;
            mainDirectionalLight = director.mainDirectionalLight;
            daySkyMaterial = director.daySkyMaterial;
            beachSkyMaterial = director.beachSkyMaterial;
            nightSkyMaterial = director.nightSkyMaterial;
            playerController = director.playerController;
            handsAnimator = director.handsAnimator;
            vertigoDirector = director.vertigoDirector;
            marionetteStage = director.marionetteStage;
            scheduleDirector = director.scheduleDirector;
            audioDirector = director.audioDirector;
            ui = director.ui;
        }

        public static float GetEndingDuration(EndingId ending)
        {
            switch (ending)
            {
                case EndingId.EternalSunday_1A:      return DurationEternalSunday1A;
                case EndingId.GreyParis_1B:          return DurationGreyParis1B;
                case EndingId.DarkSea_2:             return DurationDarkSea2;
                case EndingId.GentleIndifference_3A: return DurationGentleIndifference3A;
                case EndingId.IsolatedScapegoat_3B:  return DurationIsolatedScapegoat3B;
                case EndingId.MarionetteMask_3C:     return DurationMarionetteMask3C;
                case EndingId.ThreeYearsLight_3D:    return DurationThreeYearsLight3D;
                case EndingId.InvincibleSummer_4:    return DurationInvincibleSummer4;
                default:                             return 10.5f;
            }
        }

        public void PlayEndingCinematic(EndingId ending, Action onComplete)
        {
            StopCinematic(restoreHud: false);
            _onCompleteCallback = onComplete;
            IsPlaying = true;
            _activeRoutine = StartCoroutine(RunEndingSequence(ending));
        }

        public void StopCinematic(bool restoreHud = true)
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            IsPlaying = false;
            _onCompleteCallback = null;

            handsAnimator?.SetForcedMarionettePose(false);
            playerController?.ReleaseCinematicCamera();
            ui?.ShowEndingCinematicOverlay(false);
            if (restoreHud)
            {
                ui?.SetGameplayHudChromeVisible(true);
            }
        }

        /// <summary>
        /// Restores every scene actor, light, spectator prop, vertical-string marionette rig, global visual state,
        /// and HUD/camera state mutated by any of the 8 ending cinematics so PlayMode restarts,
        /// stage jumps, and EditMode QA captures are 100% clean.
        /// </summary>
        public void RestoreDefaultStaging()
        {
            Vector3 chaplainDefaultLocal = new Vector3(0.45f, 0f, 1.35f);
            Quaternion chaplainDefaultRot = Quaternion.Euler(0f, -164f, 0f);
            Transform chaplainSpawnAnchor = FindDescendantByName(prisonRoot, AnchorPrisonChaplainDefault);
            if (chaplainSpawnAnchor != null && prisonRoot != null)
            {
                chaplainDefaultLocal = prisonRoot.InverseTransformPoint(chaplainSpawnAnchor.position);
                chaplainDefaultRot = Quaternion.Inverse(prisonRoot.rotation) * chaplainSpawnAnchor.rotation;
            }

            SetPrisonChaplainState(visible: true, state: "Idle_Stand", localOffset: chaplainDefaultLocal);
            Transform chaplain = FindDescendantByName(prisonRoot, "Prison_Chaplain");
            if (chaplain != null)
            {
                chaplain.localRotation = chaplainDefaultRot;
            }

            SetPrisonLanternEnabled(true, 5.2f);
            SetGreyParisSpectatorsActive(false);

            if (beachRoot != null)
            {
                ActorPoseInitializer musaPose = FindBeachMusaPose();
                if (musaPose != null)
                {
                    musaPose.SetDefaultState("Musa_Threat");
                    if (Application.isPlaying && beachRoot.gameObject.activeInHierarchy)
                    {
                        musaPose.PlayState("Musa_Threat", 0.15f);
                    }
                }
            }

            if (marionetteStage != null)
            {
                marionetteStage.SetTheaterActive(false);
                marionetteStage.ClearPlayerStrings();
            }
            handsAnimator?.SetForcedMarionettePose(false);
            vertigoDirector?.ResetImmediate();
            Palette.ResetGlobalVisualState();
            playerController?.ReleaseCinematicCamera();
            ui?.ShowEndingCinematicOverlay(false);
            ui?.SetGameplayHudChromeVisible(true);
        }

        private IEnumerator RunEndingSequence(EndingId ending)
        {
            string title = GetEndingCinematicTitle(ending);
            string epigraph = CamusNarrativeBank.GetEndingEpigraph(ending);

            ui?.CancelActiveChoiceTransition();
            ui?.HideCalendar();
            ui?.HideInteractPrompt();
            ui?.SetHoldActionPrompt(false);
            ui?.SetGameplayHudChromeVisible(false);
            ui?.ShowEndingCinematicOverlay(true, title, epigraph, 0f);

            playerController?.SetControlMode(false, false);
            bool showHands = ending == EndingId.MarionetteMask_3C;
            playerController?.SetHandsVisible(showHands);
            if (!showHands)
            {
                handsAnimator?.SetHeldItem(HeldItemMode.None);
                handsAnimator?.SetForcedMarionettePose(false);
            }

            switch (ending)
            {
                case EndingId.EternalSunday_1A:
                    yield return PlayEternalSunday1A(title, epigraph);
                    break;
                case EndingId.GreyParis_1B:
                    yield return PlayGreyParis1B(title, epigraph);
                    break;
                case EndingId.DarkSea_2:
                    yield return PlayDarkSea2(title, epigraph);
                    break;
                case EndingId.GentleIndifference_3A:
                    yield return PlayGentleIndifference3A(title, epigraph);
                    break;
                case EndingId.IsolatedScapegoat_3B:
                    yield return PlayIsolatedScapegoat3B(title, epigraph);
                    break;
                case EndingId.MarionetteMask_3C:
                    yield return PlayMarionetteMask3C(title, epigraph);
                    break;
                case EndingId.ThreeYearsLight_3D:
                    yield return PlayThreeYearsLight3D(title, epigraph);
                    break;
                case EndingId.InvincibleSummer_4:
                    yield return PlayInvincibleSummer4(title, epigraph);
                    break;
                default:
                    yield return new WaitForSecondsRealtime(1.5f);
                    break;
            }

            // Clean handoff to Judicial Dossier
            handsAnimator?.SetForcedMarionettePose(false);
            ui?.ShowEndingCinematicOverlay(false);
            IsPlaying = false;
            _activeRoutine = null;

            var cb = _onCompleteCallback;
            _onCompleteCallback = null;
            cb?.Invoke();
        }

        // =========================================================================
        // ART-CINEMA TIMING, SKIP GUARD, HERMITE MOTION & ANCHOR DISCOVERY HELPERS
        // =========================================================================

        private static bool CheckSkipPressed(float elapsed)
        {
            if (elapsed < MinWatchBeforeSkip) return false;
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        private void UpdateOverlayAlpha(string title, string epigraph, float elapsed, float duration)
        {
            // Give the 3D frame 1.4s of pure unencumbered visual breathing before slowly unveiling the epigraph,
            // then hold gracefully across the final painterly frame and dissolve out over the closing 1.35s.
            float fadeIn = SmootherStep(Mathf.InverseLerp(1.40f, 3.25f, elapsed));
            float fadeOut = 1f - SmootherStep(Mathf.InverseLerp(duration - 1.35f, duration, elapsed));
            ui?.ShowEndingCinematicOverlay(true, title, epigraph, fadeIn * fadeOut);
        }

        /// <summary>
        /// C2-continuous quintic Hermite curve (zero velocity and acceleration jerk at both ends).
        /// </summary>
        private static float SmootherStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>
        /// Smooth cubic Hermite interpolation with explicit endpoint tangents.
        /// </summary>
        private static Vector3 EvaluateCubicHermite(Vector3 p0, Vector3 m0, Vector3 p1, Vector3 m1, float t)
        {
            t = Mathf.Clamp01(t);
            float t2 = t * t;
            float t3 = t2 * t;
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = t3 - 2f * t2 + t;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = t3 - t2;
            return h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1;
        }

        /// <summary>
        /// Convex-hull-safe quadratic Bezier arc (p0 -> control p1 -> p2) evaluated with quintic ease,
        /// guaranteeing graceful crane rises and serene orbits without ever overshooting into walls.
        /// </summary>
        private static Vector3 EvaluateSafeArc(Vector3 p0, Vector3 controlP1, Vector3 p2, float normalizedT)
        {
            float u = SmootherStep(normalizedT);
            float inv = 1f - u;
            return (inv * inv) * p0 + (2f * inv * u) * controlP1 + (u * u) * p2;
        }

        private static Quaternion SafeLookRotation(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            if (dir.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        private static Transform FindDescendantByName(Transform root, string exactName)
        {
            if (root == null || string.IsNullOrEmpty(exactName)) return null;
            Transform direct = root.Find(exactName);
            if (direct != null) return direct;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendantByName(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Coordinate-resilient landmark discovery: resolves an optional V3 named anchor anywhere under zoneRoot,
        /// falling back cleanly to V2 zone-local coordinates when no V3 anchor is present.
        /// </summary>
        private static Vector3 FindAnchorOrFallback(
            Transform zoneRoot,
            string anchorName,
            Vector3 fallbackLocalOffset,
            out Transform resolvedAnchor)
        {
            resolvedAnchor = FindDescendantByName(zoneRoot, anchorName);
            if (resolvedAnchor != null)
            {
                return resolvedAnchor.position;
            }
            Vector3 origin = zoneRoot != null ? zoneRoot.position : Vector3.zero;
            return origin + fallbackLocalOffset;
        }

        /// <summary>
        /// Resolves a camera/look world position relative to an optional V3 anchor (rotation-aware, scale-safe)
        /// or falls back cleanly to exact V2 zone-local offsets.
        /// </summary>
        private static Vector3 ResolveAnchorOffset(
            Transform anchor,
            Vector3 anchorLocalOffset,
            Transform zoneRoot,
            Vector3 fallbackZoneLocalOffset)
        {
            if (anchor != null)
            {
                return anchor.position + anchor.rotation * anchorLocalOffset;
            }
            Vector3 origin = zoneRoot != null ? zoneRoot.position : Vector3.zero;
            return origin + fallbackZoneLocalOffset;
        }

        private Vector3 ResolveStarSkyLookTarget(Transform windowAnchor)
        {
            if (starSkyAnchor != null)
            {
                return starSkyAnchor.position + Vector3.up * 0.45f;
            }
            return ResolveAnchorOffset(
                windowAnchor,
                new Vector3(0.0f, 2.95f, 19.5f),
                prisonRoot,
                new Vector3(0.0f, 4.45f, 22.0f));
        }

        private ActorPoseInitializer FindBeachMusaPose()
        {
            if (beachRoot == null) return null;
            Transform musa = FindDescendantByName(beachRoot, "Beach_Musa");
            if (musa != null)
            {
                var specific = musa.GetComponentInChildren<ActorPoseInitializer>(true);
                if (specific != null) return specific;
            }
            return beachRoot.GetComponentInChildren<ActorPoseInitializer>(true);
        }

        // =========================================================================
        // 1. ETERNAL SUNDAY (1A — 11.2s): 2F Balcony slow drift + monochrome drain + hold
        // =========================================================================
        private IEnumerator PlayEternalSunday1A(string title, string epigraph)
        {
            StageEternalSunday1A(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0.18f, 0.08f, false);

            FindAnchorOrFallback(algiersRoot, AnchorBalcony1A, new Vector3(0f, 4.35f, -19.05f), out Transform anchor);

            Vector3 p0 = ResolveAnchorOffset(anchor, new Vector3(1.85f, 1.52f, 1.05f), algiersRoot, new Vector3(1.95f, 5.82f, -17.30f));
            Vector3 p1 = ResolveAnchorOffset(anchor, new Vector3(0.92f, 1.38f, 0.62f), algiersRoot, new Vector3(1.05f, 5.64f, -17.65f));
            Vector3 p2 = ResolveAnchorOffset(anchor, new Vector3(-0.10f, 0.96f, 0.20f), algiersRoot, new Vector3(-0.08f, 5.26f, -18.08f));

            Vector3 l0 = ResolveAnchorOffset(anchor, new Vector3(-1.25f, -0.45f, 13.50f), algiersRoot, new Vector3(-1.35f, 3.85f, -5.50f));
            Vector3 l1 = ResolveAnchorOffset(anchor, new Vector3(-0.85f, 0.15f, 5.20f), algiersRoot, new Vector3(-0.92f, 4.32f, -12.60f));
            Vector3 l2 = ResolveAnchorOffset(anchor, new Vector3(-0.42f, 0.58f, -0.95f), algiersRoot, new Vector3(-0.45f, 4.92f, -19.25f));

            Color startAmbientSky = new Color(0.64f, 0.62f, 0.58f);
            Color endAmbientSky = new Color(0.50f, 0.52f, 0.55f);
            Color startSun = new Color(0.95f, 0.90f, 0.80f);
            Color endSun = new Color(0.80f, 0.82f, 0.85f);

            const float duration = DurationEternalSunday1A;
            const float travelFraction = 0.78f; // 0..8.74s multi-beat balcony arc; 8.74..11.2s painterly hold
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);
                float uTravel = Mathf.Clamp01(t / travelFraction);
                float holdU = SmootherStep(Mathf.InverseLerp(travelFraction, 1f, t));

                Vector3 pos = EvaluateSafeArc(p0, p1, p2, uTravel);
                Vector3 look = EvaluateSafeArc(l0, l1, l2, uTravel);
                // Subtle breathing stillness during closing hold
                pos += Vector3.up * (Mathf.Sin(holdU * Mathf.PI) * 0.03f);
                float fov = Mathf.Lerp(56f, 47.5f, SmootherStep(uTravel)) - holdU * 0.8f;

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                float drain = SmootherStep(Mathf.InverseLerp(0.05f, 0.88f, t));
                float desat = Mathf.Lerp(0.28f, 1.0f, drain);
                RenderSettings.ambientSkyColor = Color.Lerp(startAmbientSky, endAmbientSky, drain);
                RenderSettings.fogDensity = Mathf.Lerp(0.0048f, 0.0082f, drain);
                SetSun(Color.Lerp(startSun, endSun, drain), Mathf.Lerp(1.26f, 1.02f, drain), new Vector3(52f, -32f, 0f));
                vertigoDirector?.SetVertigoImmediate(0.10f, desat);
                Palette.SetGlobalVertigoState(desat, Vector3.zero, Mathf.Lerp(0.06f, 0.12f, drain));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 2. GREY PARIS (1B — 11.6s): Departing steamer stern pullback + rising mist + hold
        // =========================================================================
        private IEnumerator PlayGreyParis1B(string title, string epigraph)
        {
            StageGreyParis1B(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0.15f, 0.05f, false);

            FindAnchorOrFallback(algiersRoot, AnchorEastCargoSteamer1B, new Vector3(21.2f, 0.06f, 28.4f), out Transform anchor);

            Vector3 p0 = ResolveAnchorOffset(anchor, new Vector3(-0.6f, 2.30f, -6.0f), algiersRoot, new Vector3(20.6f, 2.35f, 34.4f));
            Vector3 p1 = ResolveAnchorOffset(anchor, new Vector3(-1.5f, 3.45f, -12.4f), algiersRoot, new Vector3(19.6f, 3.45f, 40.6f));
            Vector3 p2 = ResolveAnchorOffset(anchor, new Vector3(-2.6f, 4.95f, -19.2f), algiersRoot, new Vector3(18.3f, 4.95f, 48.0f));

            Vector3 l0 = ResolveAnchorOffset(anchor, new Vector3(0.2f, 2.30f, 2.2f), algiersRoot, new Vector3(21.2f, 2.35f, 26.2f));
            Vector3 l1 = ResolveAnchorOffset(anchor, new Vector3(0.0f, 2.65f, 2.6f), algiersRoot, new Vector3(21.0f, 2.68f, 25.8f));

            const float duration = DurationGreyParis1B;
            const float travelFraction = 0.80f; // 0..9.28s gentle ocean pullback; 9.28..11.6s misty horizon hold
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);
                float uTravel = Mathf.Clamp01(t / travelFraction);
                float holdU = SmootherStep(Mathf.InverseLerp(travelFraction, 1f, t));

                Vector3 pos = EvaluateSafeArc(p0, p1, p2, uTravel);
                // Slow oceanic steamer deck swell (damped slightly during final hold)
                float swellAmp = Mathf.Lerp(0.10f, 0.055f, holdU);
                Vector3 swayRight = anchor != null ? anchor.right : Vector3.right;
                pos += Vector3.up * (Mathf.Sin(elapsed * 0.92f) * swellAmp) + swayRight * (Mathf.Cos(elapsed * 0.55f) * 0.04f);

                Vector3 look = Vector3.Lerp(l0, l1, SmootherStep(t));
                float fov = Mathf.Lerp(52f, 44.5f, SmootherStep(uTravel));

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                float mist = SmootherStep(t);
                RenderSettings.fogDensity = Mathf.Lerp(0.0110f, 0.0185f, mist);
                SetSun(Color.Lerp(new Color(0.80f, 0.82f, 0.88f), new Color(0.68f, 0.72f, 0.80f), mist), Mathf.Lerp(1.02f, 0.78f, mist), new Vector3(28f, -54f, 0f));
                float desat = Mathf.Lerp(0.68f, 0.96f, mist);
                vertigoDirector?.SetVertigoImmediate(0.14f, desat);
                Palette.SetGlobalVertigoState(desat, Vector3.zero, 0.12f);
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 3. DARK SEA (2 — 11.0s): West Bathing Cove midnight stone steps descent + dark sea hold
        // =========================================================================
        private IEnumerator PlayDarkSea2(string title, string epigraph)
        {
            StageDarkSea2(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.45f, 0.48f, false);

            FindAnchorOrFallback(algiersRoot, AnchorWestBathingSteps2, new Vector3(-16.0f, 0.55f, 33.4f), out Transform anchor);

            Vector3 p0 = ResolveAnchorOffset(anchor, new Vector3(0.0f, 1.45f, 0.0f), algiersRoot, new Vector3(-16.0f, 1.95f, 33.4f));
            Vector3 p1 = ResolveAnchorOffset(anchor, new Vector3(-0.14f, 0.65f, 3.2f), algiersRoot, new Vector3(-16.08f, 1.18f, 36.6f));
            Vector3 p2 = ResolveAnchorOffset(anchor, new Vector3(-0.24f, 0.04f, 6.2f), algiersRoot, new Vector3(-16.0f, 0.56f, 39.6f));

            Vector3 l0 = ResolveAnchorOffset(anchor, new Vector3(-0.45f, 0.15f, 8.2f), algiersRoot, new Vector3(-16.5f, 0.65f, 41.5f));
            Vector3 l1 = ResolveAnchorOffset(anchor, new Vector3(-1.10f, -0.05f, 18.0f), algiersRoot, new Vector3(-17.2f, 0.44f, 51.5f));
            Vector3 l2 = ResolveAnchorOffset(anchor, new Vector3(-1.80f, -0.22f, 28.6f), algiersRoot, new Vector3(-17.8f, 0.28f, 62.0f));

            const float duration = DurationDarkSea2;
            const float travelFraction = 0.78f; // 0..8.58s slow stone descent; 8.58..11.0s midnight water breathing hold
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);
                float uTravel = Mathf.Clamp01(t / travelFraction);

                Vector3 pos = EvaluateSafeArc(p0, p1, p2, uTravel);
                // Gentle nocturnal sea-level breathing near the water
                pos.y += Mathf.Sin(elapsed * 0.78f) * (0.035f * SmootherStep(uTravel));
                Vector3 look = EvaluateSafeArc(l0, l1, l2, uTravel);
                float fov = Mathf.Lerp(55f, 63f, SmootherStep(uTravel));

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                float nightDeepen = SmootherStep(t);
                RenderSettings.fogDensity = Mathf.Lerp(0.0125f, 0.0190f, nightDeepen);
                SetSun(Color.Lerp(new Color(0.38f, 0.54f, 0.88f), new Color(0.24f, 0.38f, 0.72f), nightDeepen), Mathf.Lerp(0.54f, 0.36f, nightDeepen), new Vector3(26f, 150f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 4. GENTLE INDIFFERENCE (3A — 12.4s): Serene crane ascent to barred starry window + radiance hold
        // =========================================================================
        private IEnumerator PlayGentleIndifference3A(string title, string epigraph)
        {
            StageGentleIndifference3A(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            FindAnchorOrFallback(prisonRoot, AnchorPrisonStarryWindow, new Vector3(0.0f, 1.50f, 2.62f), out Transform windowAnchor);

            Vector3 p0 = ResolveAnchorOffset(windowAnchor, new Vector3(-0.62f, -0.62f, -3.87f), prisonRoot, new Vector3(-0.62f, 0.88f, -1.25f));
            Vector3 p1 = ResolveAnchorOffset(windowAnchor, new Vector3(-0.28f, 0.06f, -2.62f), prisonRoot, new Vector3(-0.28f, 1.56f, 0.00f));
            Vector3 p2 = ResolveAnchorOffset(windowAnchor, new Vector3(0.0f, 0.68f, -1.37f), prisonRoot, new Vector3(0.0f, 2.18f, 1.25f));

            Vector3 l0 = ResolveAnchorOffset(windowAnchor, new Vector3(0.0f, 0.35f, 0.03f), prisonRoot, new Vector3(0.0f, 1.85f, 2.65f));
            Vector3 l1 = ResolveAnchorOffset(windowAnchor, new Vector3(0.0f, 1.05f, 4.60f), prisonRoot, new Vector3(0.0f, 2.55f, 7.22f));
            Vector3 l2 = ResolveStarSkyLookTarget(windowAnchor);

            Color startSkyAmb = new Color(0.11f, 0.21f, 0.44f);
            Color endSkyAmb = new Color(0.22f, 0.36f, 0.68f);

            const float duration = DurationGentleIndifference3A;
            const float travelFraction = 0.77f; // 0..9.55s serene crane ascent; 9.55..12.4s starry sky breathing hold
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);
                float uTravel = Mathf.Clamp01(t / travelFraction);
                float holdU = SmootherStep(Mathf.InverseLerp(travelFraction, 1f, t));

                Vector3 pos = EvaluateSafeArc(p0, p1, p2, uTravel);
                pos += Vector3.up * (holdU * 0.06f);
                Vector3 look = EvaluateSafeArc(l0, l1, l2, uTravel);
                float fov = Mathf.Lerp(58f, 49f, SmootherStep(uTravel)) - holdU * 1.2f;

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                // Gradual nocturnal catharsis bloom: moonlight clarifies & starry sky opens
                float bloom = SmootherStep(t);
                RenderSettings.ambientSkyColor = Color.Lerp(startSkyAmb, endSkyAmb, bloom);
                RenderSettings.fogDensity = Mathf.Lerp(0.0105f, 0.0068f, bloom);
                SetSun(Color.Lerp(new Color(0.54f, 0.72f, 0.96f), new Color(0.72f, 0.88f, 1.0f), bloom), Mathf.Lerp(0.64f, 1.02f, bloom), new Vector3(32f, 145f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 5. ISOLATED SCAPEGOAT (3B — 10.8s): Cold high-angle cell pullback + footsteps + still hold
        // =========================================================================
        private IEnumerator PlayIsolatedScapegoat3B(string title, string epigraph)
        {
            StageIsolatedScapegoat3B(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.32f, 0.24f, false);

            FindAnchorOrFallback(prisonRoot, AnchorPrisonStarryWindow, new Vector3(0.0f, 1.50f, 2.62f), out Transform windowAnchor);

            Vector3 p0 = ResolveAnchorOffset(windowAnchor, new Vector3(-0.15f, -0.02f, -2.97f), prisonRoot, new Vector3(-0.15f, 1.48f, -0.35f));
            Vector3 p1 = ResolveAnchorOffset(windowAnchor, new Vector3(-1.15f, 0.88f, -3.95f), prisonRoot, new Vector3(-1.15f, 2.38f, -1.33f));
            Vector3 p2 = ResolveAnchorOffset(windowAnchor, new Vector3(-2.05f, 1.68f, -4.80f), prisonRoot, new Vector3(-2.05f, 3.18f, -2.18f));

            Vector3 l0 = ResolveAnchorOffset(windowAnchor, new Vector3(0.20f, -0.40f, -1.07f), prisonRoot, new Vector3(0.20f, 1.10f, 1.55f));
            Vector3 l1 = ResolveAnchorOffset(windowAnchor, new Vector3(0.14f, -0.50f, -1.10f), prisonRoot, new Vector3(0.14f, 1.00f, 1.52f));

            const float duration = DurationIsolatedScapegoat3B;
            const float travelFraction = 0.78f; // 0..8.42s high-corner isolation pull; 8.42..10.8s cold silence hold
            float elapsed = 0f;
            float nextStepTime = 1.8f;
            int stepCount = 0;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                // Measured distant corridor footsteps fading before final silence
                if (stepCount < 5 && elapsed >= nextStepTime)
                {
                    audioDirector?.PlayFootstep("wood");
                    stepCount++;
                    nextStepTime += 1.55f;
                }

                float t = Mathf.Clamp01(elapsed / duration);
                float uTravel = Mathf.Clamp01(t / travelFraction);

                Vector3 pos = EvaluateSafeArc(p0, p1, p2, uTravel);
                Vector3 look = Vector3.Lerp(l0, l1, SmootherStep(t));
                float fov = Mathf.Lerp(56f, 65f, SmootherStep(uTravel));

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                float chill = SmootherStep(t);
                RenderSettings.fogDensity = Mathf.Lerp(0.0135f, 0.0195f, chill);
                SetSun(new Color(0.36f, 0.50f, 0.78f), Mathf.Lerp(0.42f, 0.26f, chill), new Vector3(28f, 152f, 0f));
                float desat = Mathf.Lerp(0.24f, 0.44f, chill);
                vertigoDirector?.SetVertigoImmediate(0.18f, desat);
                Palette.SetGlobalVertigoState(desat, Vector3.zero, 0.12f);
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 6. MARIONETTE MASK (3C — 11.8s): Strings-Only Cour d'Assises pullback + unstrung gallery contrast
        // =========================================================================
        private IEnumerator PlayMarionetteMask3C(string title, string epigraph)
        {
            StageMarionetteMask3C(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Courtroom);
            audioDirector?.SetPhysiologicalState(0.75f, 0.80f, false);
            audioDirector?.PlayPuppetSnap();
            marionetteStage?.TriggerGavelPuppetYank(1.2f);
            handsAnimator?.SetForcedMarionettePose(true);
            marionetteStage?.AttachStringsToPlayerHands();

            // Strictly vertical silver strings descending from ceiling shadow onto Meursault's wrists & shoulders
            // inside the French Cour d'Assises while unstrung friends watch from the gallery.
            FindAnchorOrFallback(courtRoot, AnchorCourtDefendantDock, new Vector3(0.0f, 0.0f, 0.08f), out Transform dockAnchor);
            Transform galleryAnchor = FindDescendantByName(courtRoot, AnchorCourtPublicGallery);

            Vector3 p0 = ResolveAnchorOffset(dockAnchor, new Vector3(0.0f, 1.68f, 0.07f), courtRoot, new Vector3(0.0f, 1.68f, 0.15f));
            Vector3 p1 = ResolveAnchorOffset(dockAnchor, new Vector3(-0.92f, 2.18f, -0.92f), courtRoot, new Vector3(-0.92f, 2.18f, -0.84f));
            Vector3 p2 = ResolveAnchorOffset(dockAnchor, new Vector3(-1.90f, 2.68f, -2.14f), courtRoot, new Vector3(-1.90f, 2.68f, -2.06f));

            Vector3 l0 = ResolveAnchorOffset(dockAnchor, new Vector3(0.55f, 1.84f, 5.42f), courtRoot, new Vector3(0.55f, 1.84f, 5.50f));
            Vector3 l1 = ResolveAnchorOffset(dockAnchor, new Vector3(0.12f, 2.12f, 5.88f), courtRoot, new Vector3(0.12f, 2.12f, 5.96f));
            Vector3 l2 = ResolveAnchorOffset(dockAnchor, new Vector3(-0.28f, 2.32f, 6.32f), courtRoot, new Vector3(-0.28f, 2.32f, 6.40f));
            if (galleryAnchor != null)
            {
                // Bias closing composition subtly so both stringed officials/dock AND unstrung gallery friends stay cleanly framed
                Vector3 gallerySight = galleryAnchor.position + Vector3.up * 1.45f;
                l2 = Vector3.Lerp(l2, gallerySight, 0.28f);
            }

            const float duration = DurationMarionetteMask3C;
            const float beat1End = 0.30f;       // 0.00..3.54s: Dock vertical silver strings tension on wrists/shoulders
            const float travelFraction = 0.78f; // 3.54..9.20s: Slow diagonal crane sweep revealing judicial strings vs unstrung gallery
                                                // 9.20..11.80s: Haunted silver-and-ultramarine breathing hold
            float elapsed = 0f;
            bool secondYankFired = false;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);

                if (!secondYankFired && elapsed >= 3.65f)
                {
                    secondYankFired = true;
                    marionetteStage?.TriggerGavelPuppetYank(0.72f);
                }

                Vector3 pos;
                Vector3 look;
                float fov;
                float tiltRoll;

                if (t < beat1End)
                {
                    float a = SmootherStep(t / beat1End);
                    pos = Vector3.Lerp(p0, Vector3.Lerp(p0, p1, 0.38f), a);
                    look = Vector3.Lerp(l0, Vector3.Lerp(l0, l1, 0.45f), a);
                    fov = Mathf.Lerp(60f, 57.5f, a);
                    tiltRoll = Mathf.Lerp(0f, -1.6f, a);
                }
                else
                {
                    float b = Mathf.Clamp01((t - beat1End) / (travelFraction - beat1End));
                    float bSmooth = SmootherStep(b);
                    float holdU = SmootherStep(Mathf.InverseLerp(travelFraction, 1f, t));

                    Vector3 bStartPos = Vector3.Lerp(p0, p1, 0.38f);
                    Vector3 bStartLook = Vector3.Lerp(l0, l1, 0.45f);
                    pos = EvaluateSafeArc(bStartPos, p1, p2, b) + Vector3.up * (holdU * 0.04f);
                    look = EvaluateSafeArc(bStartLook, l1, l2, b);
                    fov = Mathf.Lerp(57.5f, 53.0f, bSmooth);
                    tiltRoll = Mathf.Lerp(-1.6f, -4.6f, bSmooth);
                }

                Quaternion rot = SafeLookRotation(pos, look) * Quaternion.Euler(0f, 0f, tiltRoll);
                playerController?.SetCinematicCameraPose(pos, rot, fov);

                float coldShift = SmootherStep(t);
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.18f, 0.20f, 0.30f), new Color(0.11f, 0.14f, 0.26f), coldShift);
                RenderSettings.fogDensity = Mathf.Lerp(0.0105f, 0.0145f, coldShift);
                SetSun(Color.Lerp(new Color(1.0f, 0.84f, 0.48f), new Color(0.84f, 0.78f, 0.64f), coldShift), Mathf.Lerp(0.92f, 0.74f, coldShift), new Vector3(48f, -52f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 7. THREE YEARS LIGHT (3D — 12.2s): Golden morning reunion + crane rise to Algerian sky + hold
        // =========================================================================
        private IEnumerator PlayThreeYearsLight3D(string title, string epigraph)
        {
            StageThreeYearsLight3D(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            FindAnchorOrFallback(algiersRoot, AnchorApartmentSteps3D, new Vector3(0.0f, 0.0f, -19.0f), out Transform stepsAnchor);

            Vector3 p0 = ResolveAnchorOffset(stepsAnchor, new Vector3(0.55f, 1.62f, 8.0f), algiersRoot, new Vector3(0.55f, 1.62f, -11.0f));
            Vector3 p1 = ResolveAnchorOffset(stepsAnchor, new Vector3(0.0f, 1.66f, 5.6f), algiersRoot, new Vector3(0.0f, 1.66f, -13.4f));
            Vector3 p2 = ResolveAnchorOffset(stepsAnchor, new Vector3(-0.18f, 2.24f, 5.15f), algiersRoot, new Vector3(-0.18f, 2.24f, -13.85f));

            Vector3 friendsLook = ResolveAnchorOffset(stepsAnchor, new Vector3(0.05f, 1.34f, 3.0f), algiersRoot, new Vector3(0.05f, 1.34f, -16.0f));
            Vector3 balconyMidLook = ResolveAnchorOffset(stepsAnchor, new Vector3(0.02f, 6.20f, 0.6f), algiersRoot, new Vector3(0.02f, 6.20f, -18.4f));
            Vector3 skyLook = ResolveAnchorOffset(stepsAnchor, new Vector3(0.0f, 36.0f, -3.0f), algiersRoot, new Vector3(0.0f, 36.0f, -22.0f));

            const float duration = DurationThreeYearsLight3D;
            const float approachEnd = 0.42f; // 0.00..5.12s: Serene approach toward Marie, Celeste & Salamano (+dog)
            const float tiltEnd = 0.80f;     // 5.12..9.76s: Graceful crane rise & upward tilt into bright cobalt sky
                                             // 9.76..12.20s: Luminous Mediterranean sky breathing hold
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float t = Mathf.Clamp01(elapsed / duration);

                Vector3 pos;
                Vector3 look;
                float fov;
                if (t < approachEnd)
                {
                    float a = SmootherStep(t / approachEnd);
                    Vector3 arcSide = stepsAnchor != null ? -stepsAnchor.right : Vector3.left;
                    Vector3 m0 = (p1 - p0) * 0.8f + arcSide * 0.35f;
                    Vector3 m1 = (p1 - p0) * 0.4f;
                    pos = EvaluateCubicHermite(p0, m0, p1, m1, a);
                    look = friendsLook;
                    fov = Mathf.Lerp(54f, 49.5f, a);
                }
                else
                {
                    float b = Mathf.Clamp01((t - approachEnd) / (tiltEnd - approachEnd));
                    float bSmooth = SmootherStep(b);
                    float holdU = SmootherStep(Mathf.InverseLerp(tiltEnd, 1f, t));

                    pos = Vector3.Lerp(p1, p2, bSmooth) + Vector3.up * (holdU * 0.08f);
                    look = EvaluateSafeArc(friendsLook, balconyMidLook, skyLook, b);
                    fov = Mathf.Lerp(49.5f, 62.5f, bSmooth);
                }

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                // Morning warmth blooms into vivid cobalt clarity
                float morningGlow = SmootherStep(t);
                SetSun(Color.Lerp(new Color(1.0f, 0.86f, 0.64f), new Color(1.0f, 0.94f, 0.80f), morningGlow), Mathf.Lerp(1.22f, 1.50f, morningGlow), new Vector3(36f, -40f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 8. INVINCIBLE SUMMER (4 — 13.5s): Two-part true finale
        //    Part A (5.4s): Azure Beach spring orbit & Musa peace
        //    Part B (8.1s): Golden-Dusk Belcourt harbor crane soar & panoramic hold
        // =========================================================================
        private IEnumerator PlayInvincibleSummer4(string title, string epigraph)
        {
            const float partADur = DurationInvincibleSummer4PartA; // 5.4s
            const float partBDur = DurationInvincibleSummer4PartB; // 8.1s
            const float totalDur = DurationInvincibleSummer4;      // 13.5s

            // --- Part A (0.0..5.4s): Heatwave shatters, sky turns vivid azure, Musa relaxes & nods ---
            StageInvincibleSummerPartA(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Beach);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            FindAnchorOrFallback(beachRoot, AnchorBeachSpring4, new Vector3(1.85f, 0.14f, 9.35f), out Transform springAnchor);

            Vector3 aP0 = ResolveAnchorOffset(springAnchor, new Vector3(-2.50f, 1.54f, -5.15f), beachRoot, new Vector3(-0.65f, 1.68f, 4.20f));
            Vector3 aP1 = ResolveAnchorOffset(springAnchor, new Vector3(-3.05f, 1.72f, -4.05f), beachRoot, new Vector3(-1.20f, 1.84f, 5.30f));
            Vector3 aP2 = ResolveAnchorOffset(springAnchor, new Vector3(-3.45f, 1.88f, -3.05f), beachRoot, new Vector3(-1.60f, 2.02f, 6.30f));

            Vector3 aL0 = ResolveAnchorOffset(springAnchor, new Vector3(-0.70f, 1.12f, -1.15f), beachRoot, new Vector3(1.15f, 1.25f, 8.20f));
            Vector3 aL1 = ResolveAnchorOffset(springAnchor, new Vector3(-0.55f, 1.24f, -0.75f), beachRoot, new Vector3(1.30f, 1.38f, 8.60f));

            float elapsed = 0f;
            while (elapsed < partADur)
            {
                if (CheckSkipPressed(elapsed)) yield break;
                float tA = Mathf.Clamp01(elapsed / partADur);
                float uTravel = Mathf.Clamp01(tA / 0.80f); // 0..4.32s serene coastal arc; 4.32..5.40s calm hold
                float holdU = SmootherStep(Mathf.InverseLerp(0.80f, 1f, tA));

                Vector3 pos = EvaluateSafeArc(aP0, aP1, aP2, uTravel) + Vector3.up * (holdU * 0.04f);
                Vector3 look = Vector3.Lerp(aL0, aL1, SmootherStep(tA));
                float fov = Mathf.Lerp(54f, 58.5f, SmootherStep(uTravel));

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                float clarity = SmootherStep(tA);
                RenderSettings.fogDensity = Mathf.Lerp(0.0052f, 0.0034f, clarity);
                SetSun(Color.Lerp(new Color(1.0f, 0.96f, 0.88f), new Color(1.0f, 0.93f, 0.80f), clarity), Mathf.Lerp(1.52f, 1.42f, clarity), new Vector3(44f, -38f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, totalDur);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // --- Part B (5.4..13.5s): Golden-Dusk Belcourt harbor crane soar & painterly panoramic hold ---
            StageInvincibleSummerPartB(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);

            FindAnchorOrFallback(algiersRoot, AnchorBelcourtHarborOverview4, Vector3.zero, out Transform harborAnchor);

            Vector3 bP0 = ResolveAnchorOffset(harborAnchor, new Vector3(0.5f, 3.6f, -12.5f), algiersRoot, new Vector3(0.5f, 3.6f, -12.5f));
            Vector3 bP1 = ResolveAnchorOffset(harborAnchor, new Vector3(-0.6f, 8.5f, -3.5f), algiersRoot, new Vector3(-0.6f, 8.5f, -3.5f));
            Vector3 bP2 = ResolveAnchorOffset(harborAnchor, new Vector3(-1.8f, 13.0f, 5.2f), algiersRoot, new Vector3(-1.8f, 13.0f, 5.2f));

            Vector3 bL0 = ResolveAnchorOffset(harborAnchor, new Vector3(1.5f, 1.6f, 6.5f), algiersRoot, new Vector3(1.5f, 1.6f, 6.5f));
            Vector3 bL1 = ResolveAnchorOffset(harborAnchor, new Vector3(-0.2f, 1.75f, 18.0f), algiersRoot, new Vector3(-0.2f, 1.75f, 18.0f));
            Vector3 bL2 = ResolveAnchorOffset(harborAnchor, new Vector3(-1.6f, 1.85f, 30.0f), algiersRoot, new Vector3(-1.6f, 1.85f, 30.0f));

            Color duskStartEq = new Color(0.95f, 0.62f, 0.36f);
            Color duskEndEq = new Color(0.86f, 0.48f, 0.32f);

            while (elapsed < totalDur)
            {
                if (CheckSkipPressed(elapsed)) break;
                float tB = Mathf.Clamp01((elapsed - partADur) / partBDur);
                float uTravel = Mathf.Clamp01(tB / 0.72f); // 5.40..11.23s sweeping crane soar; 11.23..13.50s panoramic hold
                float holdU = SmootherStep(Mathf.InverseLerp(0.72f, 1f, tB));

                Vector3 holdDrift = new Vector3(-holdU * 0.18f, holdU * 0.12f, 0f);
                if (harborAnchor != null) holdDrift = harborAnchor.rotation * holdDrift;
                Vector3 pos = EvaluateSafeArc(bP0, bP1, bP2, uTravel) + holdDrift;
                Vector3 look = EvaluateSafeArc(bL0, bL1, bL2, uTravel);
                float fov = Mathf.Lerp(56f, 61.5f, SmootherStep(uTravel));

                playerController?.SetCinematicCameraPose(pos, SafeLookRotation(pos, look), fov);

                // Golden sunset deepens warmly into luminous Mediterranean dusk
                float dusk = SmootherStep(tB);
                RenderSettings.ambientEquatorColor = Color.Lerp(duskStartEq, duskEndEq, dusk);
                SetSun(Color.Lerp(new Color(1.0f, 0.74f, 0.42f), new Color(0.98f, 0.60f, 0.34f), dusk), Mathf.Lerp(1.42f, 1.24f, dusk), new Vector3(Mathf.Lerp(24f, 18f, dusk), -64f, 0f));
                UpdateOverlayAlpha(title, epigraph, elapsed, totalDur);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // SHARED STAGING + EDITMODE BATCHMODE KEYFRAME HELPER (ALL 8 ENDINGS)
        // =========================================================================

        public bool ConfigureEndingKeyFrame(string endingId)
        {
            return ConfigureEndingKeyFrame(endingId, out _, out _, out _, out _);
        }

        public bool ConfigureEndingKeyFrame(
            string endingId,
            out GameObject activeZone,
            out Vector3 camPos,
            out Vector3 lookAt,
            out float fov)
        {
            if (TryParseEndingId(endingId, out EndingId parsed))
            {
                return ConfigureEndingKeyFrame(parsed, out activeZone, out camPos, out lookAt, out fov);
            }
            activeZone = null;
            camPos = Vector3.zero;
            lookAt = Vector3.forward;
            fov = 56f;
            return false;
        }

        public static bool TryParseEndingId(string endingId, out EndingId parsed)
        {
            parsed = EndingId.None;
            if (string.IsNullOrWhiteSpace(endingId)) return false;

            string key = endingId.Trim();
            if (Enum.TryParse(key, ignoreCase: true, out parsed) && parsed != EndingId.None)
            {
                return true;
            }

            switch (key.ToUpperInvariant())
            {
                case "1A":
                case "ETERNALSUNDAY":
                    parsed = EndingId.EternalSunday_1A;
                    return true;
                case "1B":
                case "GREYPARIS":
                    parsed = EndingId.GreyParis_1B;
                    return true;
                case "2":
                case "DARKSEA":
                    parsed = EndingId.DarkSea_2;
                    return true;
                case "3A":
                case "GENTLEINDIFFERENCE":
                    parsed = EndingId.GentleIndifference_3A;
                    return true;
                case "3B":
                case "ISOLATEDSCAPEGOAT":
                    parsed = EndingId.IsolatedScapegoat_3B;
                    return true;
                case "3C":
                case "COURTMARIONETTE":
                case "MARIONETTEMASK":
                    parsed = EndingId.MarionetteMask_3C;
                    return true;
                case "3D":
                case "THREEYEARSLIGHT":
                    parsed = EndingId.ThreeYearsLight_3D;
                    return true;
                case "4":
                case "INVINCIBLESUMMER":
                    parsed = EndingId.InvincibleSummer_4;
                    return true;
                default:
                    parsed = EndingId.None;
                    return false;
            }
        }

        public bool ConfigureEndingKeyFrame(
            EndingId ending,
            out GameObject activeZone,
            out Vector3 camPos,
            out Vector3 lookAt,
            out float fov)
        {
            activeZone = null;
            camPos = Vector3.zero;
            lookAt = Vector3.forward;
            fov = 56f;

            switch (ending)
            {
                case EndingId.EternalSunday_1A:
                {
                    StageEternalSunday1A(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    FindAnchorOrFallback(algiersRoot, AnchorBalcony1A, new Vector3(0f, 4.35f, -19.05f), out Transform anchor);
                    camPos = ResolveAnchorOffset(anchor, new Vector3(1.45f, 1.27f, 1.50f), algiersRoot, new Vector3(1.45f, 5.62f, -17.55f));
                    lookAt = ResolveAnchorOffset(anchor, new Vector3(-1.20f, -0.70f, 13.55f), algiersRoot, new Vector3(-1.20f, 3.65f, -5.50f));
                    fov = 54f;
                    return activeZone != null;
                }
                case EndingId.GreyParis_1B:
                {
                    StageGreyParis1B(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    FindAnchorOrFallback(algiersRoot, AnchorEastCargoSteamer1B, new Vector3(21.2f, 0.06f, 28.4f), out Transform anchor);
                    camPos = ResolveAnchorOffset(anchor, new Vector3(-1.6f, 3.09f, -10.8f), algiersRoot, new Vector3(19.6f, 3.15f, 39.2f));
                    lookAt = ResolveAnchorOffset(anchor, new Vector3(0.0f, 2.29f, 2.2f), algiersRoot, new Vector3(21.2f, 2.35f, 26.2f));
                    fov = 50f;
                    return activeZone != null;
                }
                case EndingId.DarkSea_2:
                {
                    StageDarkSea2(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    FindAnchorOrFallback(algiersRoot, AnchorWestBathingSteps2, new Vector3(-16.0f, 0.55f, 33.4f), out Transform anchor);
                    camPos = ResolveAnchorOffset(anchor, new Vector3(0.0f, 0.83f, 2.0f), algiersRoot, new Vector3(-16.0f, 1.38f, 35.4f));
                    lookAt = ResolveAnchorOffset(anchor, new Vector3(-1.8f, -0.30f, 14.6f), algiersRoot, new Vector3(-17.8f, 0.25f, 48.0f));
                    fov = 58f;
                    return activeZone != null;
                }
                case EndingId.GentleIndifference_3A:
                {
                    StageGentleIndifference3A(isEditModeKeyFrame: true);
                    activeZone = prisonRoot != null ? prisonRoot.gameObject : null;
                    FindAnchorOrFallback(prisonRoot, AnchorPrisonStarryWindow, new Vector3(0.0f, 1.50f, 2.62f), out Transform windowAnchor);
                    camPos = ResolveAnchorOffset(windowAnchor, new Vector3(-0.35f, 0.05f, -2.97f), prisonRoot, new Vector3(-0.35f, 1.55f, -0.35f));
                    lookAt = ResolveAnchorOffset(windowAnchor, new Vector3(0.05f, 0.75f, 1.58f), prisonRoot, new Vector3(0.05f, 2.25f, 4.20f));
                    fov = 54f;
                    return activeZone != null;
                }
                case EndingId.IsolatedScapegoat_3B:
                {
                    StageIsolatedScapegoat3B(isEditModeKeyFrame: true);
                    activeZone = prisonRoot != null ? prisonRoot.gameObject : null;
                    FindAnchorOrFallback(prisonRoot, AnchorPrisonStarryWindow, new Vector3(0.0f, 1.50f, 2.62f), out Transform windowAnchor);
                    camPos = ResolveAnchorOffset(windowAnchor, new Vector3(-2.05f, 1.65f, -4.80f), prisonRoot, new Vector3(-2.05f, 3.15f, -2.18f));
                    lookAt = ResolveAnchorOffset(windowAnchor, new Vector3(0.20f, -0.50f, -1.07f), prisonRoot, new Vector3(0.20f, 1.00f, 1.55f));
                    fov = 62f;
                    return activeZone != null;
                }
                case EndingId.MarionetteMask_3C:
                {
                    StageMarionetteMask3C(isEditModeKeyFrame: true);
                    activeZone = courtRoot != null ? courtRoot.gameObject : null;
                    FindAnchorOrFallback(courtRoot, AnchorCourtDefendantDock, new Vector3(0.0f, 0.0f, 0.08f), out Transform dockAnchor);
                    camPos = ResolveAnchorOffset(dockAnchor, new Vector3(-1.45f, 2.35f, -1.73f), courtRoot, new Vector3(-1.45f, 2.35f, -1.65f));
                    lookAt = ResolveAnchorOffset(dockAnchor, new Vector3(0.10f, 2.15f, 6.42f), courtRoot, new Vector3(0.10f, 2.15f, 6.50f));
                    Transform galleryAnchor = FindDescendantByName(courtRoot, AnchorCourtPublicGallery);
                    if (galleryAnchor != null)
                    {
                        lookAt = Vector3.Lerp(lookAt, galleryAnchor.position + Vector3.up * 1.45f, 0.22f);
                    }
                    fov = 56f;
                    return activeZone != null;
                }
                case EndingId.ThreeYearsLight_3D:
                {
                    StageThreeYearsLight3D(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    FindAnchorOrFallback(algiersRoot, AnchorApartmentSteps3D, new Vector3(0.0f, 0.0f, -19.0f), out Transform stepsAnchor);
                    camPos = ResolveAnchorOffset(stepsAnchor, new Vector3(0.0f, 1.62f, 7.6f), algiersRoot, new Vector3(0.0f, 1.62f, -11.4f));
                    lookAt = ResolveAnchorOffset(stepsAnchor, new Vector3(0.05f, 1.35f, 3.0f), algiersRoot, new Vector3(0.05f, 1.35f, -16.0f));
                    fov = 50f;
                    return activeZone != null;
                }
                case EndingId.InvincibleSummer_4:
                {
                    StageInvincibleSummerPartB(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    FindAnchorOrFallback(algiersRoot, AnchorBelcourtHarborOverview4, Vector3.zero, out Transform harborAnchor);
                    camPos = ResolveAnchorOffset(harborAnchor, new Vector3(-1.0f, 9.6f, -4.5f), algiersRoot, new Vector3(-1.0f, 9.6f, -4.5f));
                    lookAt = ResolveAnchorOffset(harborAnchor, new Vector3(-1.0f, 1.6f, 22.0f), algiersRoot, new Vector3(-1.0f, 1.6f, 22.0f));
                    fov = 58f;
                    return activeZone != null;
                }
                default:
                    return false;
            }
        }

        private void StageEternalSunday1A(bool isEditModeKeyFrame)
        {
            SetZones(algiers: true);
            SetGreyParisSpectatorsActive(false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.56f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.48f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.33f, 0.35f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.66f, 0.67f, 0.69f);
            RenderSettings.fogDensity = 0.0065f;
            SetSun(new Color(0.86f, 0.86f, 0.88f), 1.15f, new Vector3(52f, -32f, 0f));
            scheduleDirector?.SetAllStreetLampsEnabled(false);

            float desat = isEditModeKeyFrame ? 0.96f : 0.28f;
            vertigoDirector?.SetVertigoImmediate(0.10f, desat);
            Palette.SetGlobalVertigoState(desat, Vector3.zero, 0.08f);
        }

        private void StageGreyParis1B(bool isEditModeKeyFrame)
        {
            SetZones(algiers: true);
            SetGreyParisSpectatorsActive(true);
            HideAllAlgiersNpcsExcept(null);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.46f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.41f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.27f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.54f, 0.58f, 0.64f);
            RenderSettings.fogDensity = isEditModeKeyFrame ? 0.0145f : 0.0110f;
            SetSun(new Color(0.74f, 0.78f, 0.86f), 0.92f, new Vector3(28f, -54f, 0f));
            scheduleDirector?.SetAllStreetLampsEnabled(false);

            float desat = isEditModeKeyFrame ? 0.92f : 0.68f;
            vertigoDirector?.SetVertigoImmediate(0.15f, desat);
            Palette.SetGlobalVertigoState(desat, Vector3.zero, 0.12f);
        }

        private void StageDarkSea2(bool isEditModeKeyFrame)
        {
            SetZones(algiers: true);
            SetGreyParisSpectatorsActive(false);
            HideAllAlgiersNpcsExcept(null);
            if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.06f, 0.11f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.14f, 0.28f);
            RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.72f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.08f, 0.18f);
            RenderSettings.fogDensity = isEditModeKeyFrame ? 0.0155f : 0.0125f;
            SetSun(new Color(0.34f, 0.50f, 0.85f), 0.48f, new Vector3(26f, 150f, 0f));
            scheduleDirector?.SetAllStreetLampsEnabled(false);

            vertigoDirector?.SetVertigoImmediate(0.25f, 0.18f);
            Palette.SetGlobalVertigoState(0.18f, Vector3.zero, 0.18f);
        }

        private void StageGentleIndifference3A(bool isEditModeKeyFrame)
        {
            SetZones(prison: true);
            if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.28f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.28f, 0.50f);
            RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.88f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.13f, 0.28f);
            RenderSettings.fogDensity = 0.0085f;
            SetSun(new Color(0.62f, 0.80f, 1.0f), 0.82f, new Vector3(32f, 145f, 0f));
            SetPrisonLanternEnabled(true, 4.2f);
            Vector3 chaplainStaggerLocal = new Vector3(1.18f, 0f, 0.68f);
            Transform chaplainSpawnAnchor = FindDescendantByName(prisonRoot, AnchorPrisonChaplainDefault);
            if (chaplainSpawnAnchor != null && prisonRoot != null)
            {
                chaplainStaggerLocal = prisonRoot.InverseTransformPoint(chaplainSpawnAnchor.position + chaplainSpawnAnchor.rotation * new Vector3(0.73f, 0f, -0.67f));
            }
            SetPrisonChaplainState(visible: true, state: "Chaplain_Recoil_Stagger", localOffset: chaplainStaggerLocal);

            vertigoDirector?.SetVertigoImmediate(0f, 0f);
            Palette.ResetGlobalVisualState();
        }

        private void StageIsolatedScapegoat3B(bool isEditModeKeyFrame)
        {
            SetZones(prison: true);
            if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.08f, 0.13f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.14f, 0.26f);
            RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.65f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.16f);
            RenderSettings.fogDensity = 0.016f;
            SetSun(new Color(0.36f, 0.50f, 0.78f), 0.36f, new Vector3(28f, 152f, 0f));
            SetPrisonLanternEnabled(false, 0f);
            SetPrisonChaplainState(visible: false, state: "Idle_Stand", localOffset: new Vector3(0.45f, 0f, 1.35f));

            vertigoDirector?.SetVertigoImmediate(0.18f, 0.32f);
            Palette.SetGlobalVertigoState(0.32f, Vector3.zero, 0.12f);
        }

        private void StageMarionetteMask3C(bool isEditModeKeyFrame)
        {
            SetZones(court: true);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.18f, 0.28f);
            RenderSettings.ambientEquatorColor = Palette.CoralTerracotta * 0.28f;
            RenderSettings.ambientGroundColor = Palette.CourtFloorUltramarine * 0.58f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.14f, 0.14f, 0.22f);
            RenderSettings.fogDensity = 0.012f;
            SetSun(new Color(1.0f, 0.82f, 0.44f), 0.88f, new Vector3(48f, -52f, 0f));

            // Activates vertical silver strings on judicial officials & jurors only (unstrung gallery friends remain free)
            marionetteStage?.SetTheaterActive(true, 1.18f);
            vertigoDirector?.SetVertigoImmediate(0.76f, 0.15f);
            Palette.SetGlobalVertigoState(0.15f, Vector3.zero, 0.65f);
        }

        private void StageThreeYearsLight3D(bool isEditModeKeyFrame)
        {
            SetZones(algiers: true);
            SetGreyParisSpectatorsActive(false);
            scheduleDirector?.RefreshAlgiersWorldForCurrentTime(null, null, null, isEndingReunion: true);
            vertigoDirector?.SetVertigoImmediate(0f, 0f);
            Palette.ResetGlobalVisualState();
        }

        private void StageInvincibleSummerPartA(bool isEditModeKeyFrame)
        {
            SetZones(beach: true);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.72f;
            RenderSettings.ambientEquatorColor = Palette.WarmPlaster * 0.54f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.44f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.84f, 0.98f);
            RenderSettings.fogDensity = 0.0040f;
            SetSun(new Color(1.0f, 0.95f, 0.84f), 1.48f, new Vector3(44f, -38f, 0f));

            ActorPoseInitializer musaPose = FindBeachMusaPose();
            if (musaPose != null)
            {
                musaPose.SetDefaultState("Idle_Stand");
                if (Application.isPlaying)
                {
                    musaPose.PlayState("Idle_Stand", 0.35f);
                    musaPose.TriggerImpulse(ActorImpulse.EmphaticNod, 0.9f);
                }
            }

            vertigoDirector?.SetVertigoImmediate(0f, 0f);
            Palette.ResetGlobalVisualState();
        }

        private void StageInvincibleSummerPartB(bool isEditModeKeyFrame)
        {
            SetZones(algiers: true);
            SetGreyParisSpectatorsActive(false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.46f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.92f, 0.56f, 0.32f);
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.62f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.58f, 0.44f);
            RenderSettings.fogDensity = 0.0052f;
            SetSun(new Color(1.0f, 0.70f, 0.38f), 1.38f, new Vector3(22f, -64f, 0f));
            scheduleDirector?.SetAllStreetLampsEnabled(true);

            // Stage warm golden-dusk Belcourt town: Marie along harbor promenade, Celeste at Café, Salamano waving (+dog!)
            if (algiersRoot != null)
            {
                HideAllAlgiersNpcsExcept(new[] { "Street_Marie", "Street_Celeste", "Street_Salamano" });
                Transform harborAnchor = FindDescendantByName(algiersRoot, AnchorBelcourtHarborOverview4);

                Transform marie = FindDescendantByName(algiersRoot, "Street_Marie");
                if (marie != null)
                {
                    Vector3 marieWorld = ResolveAnchorOffset(harborAnchor, new Vector3(-2.4f, 0.04f, 21.8f), algiersRoot, new Vector3(-2.4f, 0.04f, 21.8f));
                    marie.position = marieWorld;
                    marie.rotation = (harborAnchor != null ? harborAnchor.rotation : algiersRoot.rotation) * Quaternion.Euler(0f, 168f, 0f);
                    var mp = marie.GetComponentInChildren<ActorPoseInitializer>(true);
                    mp?.SetDefaultState("NPC_Wave_Greet");
                    if (Application.isPlaying) mp?.PlayState("NPC_Wave_Greet", 0.25f);
                }

                Transform sal = FindDescendantByName(algiersRoot, "Street_Salamano");
                if (sal != null)
                {
                    Vector3 salWorld = ResolveAnchorOffset(harborAnchor, new Vector3(-9.5f, 0.03f, 2.4f), algiersRoot, new Vector3(-9.5f, 0.03f, 2.4f));
                    sal.position = salWorld;
                    sal.rotation = (harborAnchor != null ? harborAnchor.rotation : algiersRoot.rotation) * Quaternion.Euler(0f, 75f, 0f);
                    var sp = sal.GetComponentInChildren<ActorPoseInitializer>(true);
                    sp?.SetDefaultState("NPC_Wave_Greet");
                    if (Application.isPlaying) sp?.PlayState("NPC_Wave_Greet", 0.25f);
                }
            }

            vertigoDirector?.SetVertigoImmediate(0f, 0f);
            Palette.ResetGlobalVisualState();
        }

        private void SetZones(bool vigil = false, bool algiers = false, bool beach = false, bool court = false, bool prison = false)
        {
            if (vigilRoot != null) vigilRoot.gameObject.SetActive(vigil);
            if (algiersRoot != null) algiersRoot.gameObject.SetActive(algiers);
            if (beachRoot != null) beachRoot.gameObject.SetActive(beach);
            if (courtRoot != null) courtRoot.gameObject.SetActive(court);
            if (prisonRoot != null) prisonRoot.gameObject.SetActive(prison);
        }

        private void SetSun(Color color, float intensity, Vector3 euler)
        {
            if (mainDirectionalLight == null) return;
            mainDirectionalLight.color = color;
            mainDirectionalLight.intensity = intensity;
            mainDirectionalLight.transform.rotation = Quaternion.Euler(euler);
        }

        private void SetGreyParisSpectatorsActive(bool active)
        {
            if (algiersRoot == null) return;
            Transform row = FindDescendantByName(algiersRoot, "GreyParisSpectatorsRoot");
            if (row != null) row.gameObject.SetActive(active);
        }

        private void HideAllAlgiersNpcsExcept(string[] keepNames)
        {
            if (algiersRoot == null) return;
            string[] allNames = { "Street_Marie", "Street_Celeste", "Street_RobotWoman", "Street_Salamano", "Street_Raymond", "Street_Boss" };
            for (int i = 0; i < allNames.Length; i++)
            {
                Transform t = FindDescendantByName(algiersRoot, allNames[i]);
                if (t == null) continue;
                bool keep = false;
                if (keepNames != null)
                {
                    for (int k = 0; k < keepNames.Length; k++)
                    {
                        if (string.Equals(allNames[i], keepNames[k], StringComparison.Ordinal))
                        {
                            keep = true;
                            break;
                        }
                    }
                }
                t.gameObject.SetActive(keep);
            }
            // Hide P5 diamond markers during ending cinematics
            for (int i = 0; i < algiersRoot.childCount; i++)
            {
                Transform child = algiersRoot.GetChild(i);
                if (child.name.StartsWith("P5Marker_", StringComparison.OrdinalIgnoreCase))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void SetPrisonLanternEnabled(bool enabled, float intensity)
        {
            if (prisonRoot == null) return;
            Transform lt = FindDescendantByName(prisonRoot, "PrisonLanternFill");
            if (lt != null)
            {
                var l = lt.GetComponent<Light>();
                if (l != null)
                {
                    l.enabled = enabled;
                    l.intensity = intensity;
                }
            }
        }

        private void SetPrisonChaplainState(bool visible, string state, Vector3 localOffset)
        {
            if (prisonRoot == null) return;
            Transform chaplain = FindDescendantByName(prisonRoot, "Prison_Chaplain");
            if (chaplain == null) return;
            chaplain.gameObject.SetActive(visible);
            chaplain.localPosition = localOffset;
            if (!visible) return;
            var pose = chaplain.GetComponentInChildren<ActorPoseInitializer>(true);
            if (pose != null)
            {
                pose.SetDefaultState(state);
                if (Application.isPlaying) pose.PlayState(state, 0.12f);
            }
        }

        public static string GetEndingCinematicTitle(EndingId ending)
        {
            switch (ending)
            {
                case EndingId.EternalSunday_1A:      return "终幕 1A · 永恒的周日";
                case EndingId.GreyParis_1B:          return "终幕 1B · 阴冷巴黎的发条人";
                case EndingId.DarkSea_2:             return "终幕 2 · 坠入暗海";
                case EndingId.GentleIndifference_3A: return "终幕 3A · 温柔的冷漠";
                case EndingId.IsolatedScapegoat_3B:  return "终幕 3B · 孤岛回响";
                case EndingId.MarionetteMask_3C:     return "终幕 3C · 提线假面";
                case EndingId.ThreeYearsLight_3D:    return "终幕 3D · 三年后的蓝天";
                case EndingId.InvincibleSummer_4:    return "真结局 4 · 不可战胜的夏天";
                default:                             return "终幕";
            }
        }
    }
}
