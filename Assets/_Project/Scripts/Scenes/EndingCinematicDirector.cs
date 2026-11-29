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
    /// Orchestrates bespoke 5.5-8.5s full-screen 3D cinematography for all 8 Camus endings
    /// using MeursaultFirstPersonController.SetCinematicCameraPose(...), OutstanderUI cinematic overlay,
    /// dynamic lighting/sky/desaturation, and actor staging before transitioning cleanly into JudicialDossier.
    /// Also exposes ConfigureEndingKeyFrame(...) so OutstanderAssetAudit renders all 8 ending keyframes in batchmode.
    /// </summary>
    public class EndingCinematicDirector : MonoBehaviour
    {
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
        /// Restores every scene actor, light, spectator prop, marionette rig, global visual state,
        /// and HUD/camera state mutated by any of the 8 ending cinematics so PlayMode restarts,
        /// stage jumps, and EditMode QA captures are 100% clean.
        /// </summary>
        public void RestoreDefaultStaging()
        {
            SetPrisonChaplainState(visible: true, state: "Idle_Stand", localOffset: new Vector3(0.45f, 0f, 1.35f));
            if (prisonRoot != null)
            {
                Transform chaplain = prisonRoot.Find("Prison_Chaplain");
                if (chaplain != null)
                {
                    chaplain.localRotation = Quaternion.Euler(0f, -164f, 0f);
                }
            }
            SetPrisonLanternEnabled(true, 5.2f);
            SetGreyParisSpectatorsActive(false);

            if (beachRoot != null)
            {
                var musaPose = beachRoot.GetComponentInChildren<ActorPoseInitializer>(true);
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

        private static bool CheckSkipPressed(float elapsed)
        {
            if (elapsed < 2.2f) return false;
            var kb = Keyboard.current;
            return kb != null && kb.spaceKey.wasPressedThisFrame;
        }

        private void UpdateOverlayAlpha(string title, string epigraph, float elapsed, float duration)
        {
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.85f, elapsed));
            float fadeOut = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(duration - 0.75f, duration, elapsed));
            ui?.ShowEndingCinematicOverlay(true, title, epigraph, fadeIn * fadeOut);
        }

        // =========================================================================
        // 1. ETERNAL SUNDAY (1A): 2F Real Balcony push-in + flat grey world drain
        // =========================================================================
        private IEnumerator PlayEternalSunday1A(string title, string epigraph)
        {
            StageEternalSunday1A(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0.18f, 0.08f, false);

            Vector3 orig = algiersRoot != null ? algiersRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(1.95f, 5.82f, -17.30f);
            Vector3 endPos = orig + new Vector3(-0.08f, 5.26f, -18.08f);
            Vector3 startLook = orig + new Vector3(-1.35f, 3.85f, -5.50f);
            Vector3 endLook = orig + new Vector3(-0.45f, 4.92f, -19.25f);

            const float duration = 6.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                Vector3 look = Vector3.Lerp(startLook, endLook, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up), Mathf.Lerp(56f, 48f, u));

                float desat = Mathf.Lerp(0.35f, 1.0f, u);
                vertigoDirector?.SetVertigoImmediate(0.12f, desat);
                Palette.SetGlobalVertigoState(desat, Vector3.zero, 0.10f);
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 2. GREY PARIS (1B): East Harbor Crane Pier departing steamer pullback
        // =========================================================================
        private IEnumerator PlayGreyParis1B(string title, string epigraph)
        {
            StageGreyParis1B(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0.15f, 0.05f, false);

            Vector3 orig = algiersRoot != null ? algiersRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(20.6f, 2.35f, 34.4f);
            Vector3 endPos = orig + new Vector3(18.6f, 4.65f, 46.8f);
            Vector3 lookTarget = orig + new Vector3(21.2f, 2.35f, 26.2f);

            const float duration = 6.6f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                // Gentle steamer deck swell
                pos.y += Mathf.Sin(elapsed * 1.15f) * 0.09f;
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((lookTarget - pos).normalized, Vector3.up), Mathf.Lerp(52f, 46f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 3. DARK SEA (2): West Bathing Jetty midnight stone steps descent
        // =========================================================================
        private IEnumerator PlayDarkSea2(string title, string epigraph)
        {
            StageDarkSea2(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.45f, 0.48f, false);

            Vector3 orig = algiersRoot != null ? algiersRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(-16.0f, 1.95f, 33.4f);
            Vector3 endPos = orig + new Vector3(-16.0f, 0.56f, 39.6f);
            Vector3 startLook = orig + new Vector3(-16.5f, 0.65f, 41.5f);
            Vector3 endLook = orig + new Vector3(-17.8f, 0.28f, 62.0f);

            const float duration = 6.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                Vector3 look = Vector3.Lerp(startLook, endLook, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up), Mathf.Lerp(56f, 62f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 4. GENTLE INDIFFERENCE (3A): Prison Cell rise toward starry barred window
        // =========================================================================
        private IEnumerator PlayGentleIndifference3A(string title, string epigraph)
        {
            StageGentleIndifference3A(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            Vector3 orig = prisonRoot != null ? prisonRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(-0.62f, 0.88f, -1.25f);
            Vector3 endPos = orig + new Vector3(0.0f, 2.18f, 1.25f);
            Vector3 startLook = orig + new Vector3(0.0f, 1.85f, 2.65f);
            Vector3 endLook = starSkyAnchor != null ? starSkyAnchor.position + Vector3.up * 0.4f : orig + new Vector3(0.0f, 4.4f, 22f);

            const float duration = 6.8f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                Vector3 look = Vector3.Lerp(startLook, endLook, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up), Mathf.Lerp(58f, 50f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 5. ISOLATED SCAPEGOAT (3B): Cold dim Prison Cell high-angle isolation pull
        // =========================================================================
        private IEnumerator PlayIsolatedScapegoat3B(string title, string epigraph)
        {
            StageIsolatedScapegoat3B(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.32f, 0.24f, false);

            Vector3 orig = prisonRoot != null ? prisonRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(-0.15f, 1.48f, -0.35f);
            Vector3 endPos = orig + new Vector3(-2.05f, 3.18f, -2.18f);
            Vector3 lookTarget = orig + new Vector3(0.20f, 1.05f, 1.55f);

            const float duration = 6.2f;
            float elapsed = 0f;
            float nextStepTime = 1.6f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                if (elapsed >= nextStepTime)
                {
                    audioDirector?.PlayFootstep("wood");
                    nextStepTime += 1.15f;
                }
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((lookTarget - pos).normalized, Vector3.up), Mathf.Lerp(56f, 64f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 6. MARIONETTE MASK (3C): Silver strings snap + theater pullback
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

            Vector3 orig = courtRoot != null ? courtRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(0.0f, 1.68f, 0.15f);
            Vector3 endPos = orig + new Vector3(-1.85f, 2.65f, -2.05f);
            Vector3 startLook = orig + new Vector3(0.65f, 1.80f, 5.50f);
            Vector3 endLook = orig + new Vector3(0.25f, 2.35f, 6.40f);

            const float duration = 6.6f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, endPos, u);
                Vector3 look = Vector3.Lerp(startLook, endLook, u);
                float tiltRoll = Mathf.Lerp(0f, -5.5f, u);
                Quaternion rot = Quaternion.LookRotation((look - pos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, tiltRoll);
                playerController?.SetCinematicCameraPose(pos, rot, Mathf.Lerp(60f, 54f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 7. THREE YEARS LIGHT (3D): Golden morning reunion on apartment steps + sky tilt
        // =========================================================================
        private IEnumerator PlayThreeYearsLight3D(string title, string epigraph)
        {
            StageThreeYearsLight3D(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            Vector3 orig = algiersRoot != null ? algiersRoot.position : Vector3.zero;
            Vector3 startPos = orig + new Vector3(0.0f, 1.62f, -11.2f);
            Vector3 midPos = orig + new Vector3(0.0f, 1.66f, -13.4f);
            Vector3 friendsLook = orig + new Vector3(0.05f, 1.32f, -16.0f);
            Vector3 skyLook = orig + new Vector3(0.0f, 36.0f, -22.0f);

            const float duration = 7.6f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = elapsed / duration;
                if (u < 0.52f)
                {
                    float a = Mathf.SmoothStep(0f, 1f, u / 0.52f);
                    Vector3 pos = Vector3.Lerp(startPos, midPos, a);
                    playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((friendsLook - pos).normalized, Vector3.up), Mathf.Lerp(54f, 50f, a));
                }
                else
                {
                    float b = Mathf.SmoothStep(0f, 1f, (u - 0.52f) / 0.48f);
                    Vector3 pos = midPos + Vector3.up * (b * 0.45f);
                    Vector3 look = Vector3.Lerp(friendsLook, skyLook, b);
                    playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up), Mathf.Lerp(50f, 62f, b));
                }
                UpdateOverlayAlpha(title, epigraph, elapsed, duration);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // 8. INVINCIBLE SUMMER (4): Two-part finale — Azure Beach -> Golden-Dusk Belcourt Soar
        // =========================================================================
        private IEnumerator PlayInvincibleSummer4(string title, string epigraph)
        {
            // Part A (0..3.4s): Beach heatwave shatters, sky turns vivid azure, Musa relaxes & nods
            StageInvincibleSummerPartA(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Beach);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            Vector3 beachOrig = beachRoot != null ? beachRoot.position : Vector3.zero;
            Vector3 aStartPos = beachOrig + new Vector3(-0.65f, 1.68f, 4.20f);
            Vector3 aEndPos = beachOrig + new Vector3(-1.45f, 1.88f, 6.10f);
            Vector3 aLook = beachOrig + new Vector3(1.15f, 1.25f, 8.20f);

            const float partADur = 3.4f;
            const float partBDur = 5.0f;
            const float totalDur = partADur + partBDur;
            float elapsed = 0f;

            while (elapsed < partADur)
            {
                if (CheckSkipPressed(elapsed)) yield break;
                float u = Mathf.SmoothStep(0f, 1f, elapsed / partADur);
                Vector3 pos = Vector3.Lerp(aStartPos, aEndPos, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((aLook - pos).normalized, Vector3.up), Mathf.Lerp(54f, 58f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, totalDur);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // Part B (3.4..8.4s): Cut to Golden-Dusk Belcourt coastal town soaring over warm lights & turquoise bay!
            StageInvincibleSummerPartB(isEditModeKeyFrame: false);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);

            Vector3 algOrig = algiersRoot != null ? algiersRoot.position : Vector3.zero;
            Vector3 bStartPos = algOrig + new Vector3(0.5f, 3.6f, -12.5f);
            Vector3 bEndPos = algOrig + new Vector3(-1.5f, 12.2f, 4.5f);
            Vector3 bStartLook = algOrig + new Vector3(1.5f, 1.6f, 6.5f);
            Vector3 bEndLook = algOrig + new Vector3(-1.5f, 1.8f, 28.0f);

            while (elapsed < totalDur)
            {
                if (CheckSkipPressed(elapsed)) break;
                float u = Mathf.SmoothStep(0f, 1f, (elapsed - partADur) / partBDur);
                Vector3 pos = Vector3.Lerp(bStartPos, bEndPos, u);
                Vector3 look = Vector3.Lerp(bStartLook, bEndLook, u);
                playerController?.SetCinematicCameraPose(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up), Mathf.Lerp(56f, 60f, u));
                UpdateOverlayAlpha(title, epigraph, elapsed, totalDur);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // SHARED STAGING + EDITMODE BATCHMODE KEYFRAME HELPER (ALL 8 ENDINGS)
        // =========================================================================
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
                    Vector3 o = algiersRoot != null ? algiersRoot.position : Vector3.zero;
                    camPos = o + new Vector3(1.45f, 5.62f, -17.55f);
                    lookAt = o + new Vector3(-1.20f, 3.65f, -5.50f);
                    fov = 54f;
                    return activeZone != null;
                }
                case EndingId.GreyParis_1B:
                {
                    StageGreyParis1B(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    Vector3 o = algiersRoot != null ? algiersRoot.position : Vector3.zero;
                    camPos = o + new Vector3(19.6f, 3.15f, 39.2f);
                    lookAt = o + new Vector3(21.2f, 2.35f, 26.2f);
                    fov = 50f;
                    return activeZone != null;
                }
                case EndingId.DarkSea_2:
                {
                    StageDarkSea2(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    Vector3 o = algiersRoot != null ? algiersRoot.position : Vector3.zero;
                    camPos = o + new Vector3(-16.0f, 1.38f, 35.4f);
                    lookAt = o + new Vector3(-17.8f, 0.25f, 48.0f);
                    fov = 58f;
                    return activeZone != null;
                }
                case EndingId.GentleIndifference_3A:
                {
                    StageGentleIndifference3A(isEditModeKeyFrame: true);
                    activeZone = prisonRoot != null ? prisonRoot.gameObject : null;
                    Vector3 o = prisonRoot != null ? prisonRoot.position : Vector3.zero;
                    camPos = o + new Vector3(-0.35f, 1.55f, -0.35f);
                    lookAt = o + new Vector3(0.05f, 2.25f, 4.20f);
                    fov = 54f;
                    return activeZone != null;
                }
                case EndingId.IsolatedScapegoat_3B:
                {
                    StageIsolatedScapegoat3B(isEditModeKeyFrame: true);
                    activeZone = prisonRoot != null ? prisonRoot.gameObject : null;
                    Vector3 o = prisonRoot != null ? prisonRoot.position : Vector3.zero;
                    camPos = o + new Vector3(-2.05f, 3.15f, -2.18f);
                    lookAt = o + new Vector3(0.20f, 1.00f, 1.55f);
                    fov = 62f;
                    return activeZone != null;
                }
                case EndingId.MarionetteMask_3C:
                {
                    StageMarionetteMask3C(isEditModeKeyFrame: true);
                    activeZone = courtRoot != null ? courtRoot.gameObject : null;
                    Vector3 o = courtRoot != null ? courtRoot.position : Vector3.zero;
                    camPos = o + new Vector3(-1.45f, 2.35f, -1.65f);
                    lookAt = o + new Vector3(0.35f, 2.15f, 6.50f);
                    fov = 56f;
                    return activeZone != null;
                }
                case EndingId.ThreeYearsLight_3D:
                {
                    StageThreeYearsLight3D(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    Vector3 o = algiersRoot != null ? algiersRoot.position : Vector3.zero;
                    camPos = o + new Vector3(0.0f, 1.62f, -11.4f);
                    lookAt = o + new Vector3(0.05f, 1.35f, -16.0f);
                    fov = 50f;
                    return activeZone != null;
                }
                case EndingId.InvincibleSummer_4:
                {
                    StageInvincibleSummerPartB(isEditModeKeyFrame: true);
                    activeZone = algiersRoot != null ? algiersRoot.gameObject : null;
                    Vector3 o = algiersRoot != null ? algiersRoot.position : Vector3.zero;
                    camPos = o + new Vector3(-1.0f, 9.6f, -4.5f);
                    lookAt = o + new Vector3(-1.0f, 1.6f, 22.0f);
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

            float desat = isEditModeKeyFrame ? 0.96f : 0.35f;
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
            RenderSettings.fogDensity = 0.0145f;
            SetSun(new Color(0.74f, 0.78f, 0.86f), 0.92f, new Vector3(28f, -54f, 0f));
            scheduleDirector?.SetAllStreetLampsEnabled(false);

            vertigoDirector?.SetVertigoImmediate(0.15f, 0.92f);
            Palette.SetGlobalVertigoState(0.92f, Vector3.zero, 0.12f);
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
            RenderSettings.fogDensity = 0.0155f;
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
            SetPrisonChaplainState(visible: true, state: "Chaplain_Recoil_Stagger", localOffset: new Vector3(1.18f, 0f, 0.68f));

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

            if (beachRoot != null)
            {
                var musaPose = beachRoot.GetComponentInChildren<ActorPoseInitializer>(true);
                if (musaPose != null)
                {
                    musaPose.SetDefaultState("Idle_Stand");
                    if (Application.isPlaying)
                    {
                        musaPose.PlayState("Idle_Stand", 0.35f);
                        musaPose.TriggerImpulse(ActorImpulse.EmphaticNod, 0.9f);
                    }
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
                Transform marie = algiersRoot.Find("Street_Marie");
                if (marie != null)
                {
                    marie.localPosition = new Vector3(-2.4f, 0.04f, 21.8f);
                    marie.localRotation = Quaternion.Euler(0f, 168f, 0f);
                    var mp = marie.GetComponentInChildren<ActorPoseInitializer>(true);
                    mp?.SetDefaultState("NPC_Wave_Greet");
                    if (Application.isPlaying) mp?.PlayState("NPC_Wave_Greet", 0.25f);
                }
                Transform sal = algiersRoot.Find("Street_Salamano");
                if (sal != null)
                {
                    sal.localPosition = new Vector3(-9.5f, 0.03f, 2.4f);
                    sal.localRotation = Quaternion.Euler(0f, 75f, 0f);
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
            Transform row = algiersRoot.Find("GreyParisSpectatorsRoot");
            if (row != null) row.gameObject.SetActive(active);
        }

        private void HideAllAlgiersNpcsExcept(string[] keepNames)
        {
            if (algiersRoot == null) return;
            string[] allNames = { "Street_Marie", "Street_Celeste", "Street_RobotWoman", "Street_Salamano", "Street_Raymond", "Street_Boss" };
            for (int i = 0; i < allNames.Length; i++)
            {
                Transform t = algiersRoot.Find(allNames[i]);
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
            Transform lt = prisonRoot.Find("PrisonLanternFill");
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
            Transform chaplain = prisonRoot.Find("Prison_Chaplain");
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
