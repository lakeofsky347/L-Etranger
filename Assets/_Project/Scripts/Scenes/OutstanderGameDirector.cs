using System;
using System.Collections;
using System.Collections.Generic;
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
    public enum GameStage
    {
        Title,
        PrologueVigil,
        AlgiersBalconyCalendar,
        BeachClimax,
        PrisonCollapseAndTrial,
        PrisonCellChaplain,
        JudicialDossier
    }

    /// <summary>
    /// Central Narrative Director (V2.3 · 18-Day Canonical Summer Edition):
    /// - Prologue Vigil & Funeral (Day 1-2)
    /// - 18-Day Algiers Street Hub (Day 3-4 Forced Story Days + Day 5-17 Free Schedule [15 slots] + P5 Weekly NPC Roster + Day 11 Incident + Day 12 Beach Countdown)
    /// - 42°C Blinding Beach (Normal Hold-Space Gunshot vs. Ultra-Hardcore Secret 25s Rapid-Tap QTE Easter-Egg True Ending 4)
    /// - Collapsed Prison Calendar -> Marionette Courtroom (with Dynamic Authentic Witness Testimony Beat)
    /// - Prison Cell Chaplain Catharsis (High-Mask 3C Reversal / Canonical 3A / Isolated 3B / Regular Good Ending 3D with Sky Tilt-Up Cinematography)
    /// - Post-Game Judicial Dossier.
    /// </summary>
    public class OutstanderGameDirector : MonoBehaviour
    {
        [Header("Scene Zone Anchors")]
        public Transform vigilPlayerSpawn;
        public Transform vigilNurseTransform;
        public Transform balconyPlayerSpawn;
        public Transform beachPlayerSpawn;
        public Transform courtPlayerSpawn;
        public Transform prisonPlayerSpawn;
        public Transform vigilRoot;
        public Transform algiersRoot;
        public Transform beachRoot;
        public Transform courtRoot;
        public Transform prisonRoot;
        public Transform starSkyAnchor;

        [Header("Controllers")]
        public MeursaultFirstPersonController playerController;
        public OrdealController ordealController;
        public GazeTracker gazeTracker;
        public VertigoDistortionDirector vertigoDirector;
        public MarionetteCourtStage marionetteStage;
        public OutstanderUI ui;
        public Transform playerCameraPivot;
        public Light mainDirectionalLight;
        public Material daySkyMaterial;
        public Material beachSkyMaterial;
        public Material nightSkyMaterial;
        public FirstPersonHandsAnimator handsAnimator;
        public WorldInteractor worldInteractor;
        public PhysiologicalAudioDirector audioDirector;
        public AlgiersScheduleDirector scheduleDirector;
        public EndingCinematicDirector endingCinematicDirector;

        public GameStage CurrentStage { get; private set; } = GameStage.Title;
        public EndingId ResolvedEnding { get; private set; } = EndingId.None;
        public HiddenNarrativeEngine Engine { get; private set; } = new HiddenNarrativeEngine();

        // V3 Diegetic Spatial Agency Phases
        private enum VigilPhase
        {
            FreeRoam,
            SeatedTransition,
            SeatedBeat0,
            SeatedBeat1,
            ReadyToExit,
            FuneralSunGlare
        }

        private enum CourtPhase
        {
            PreTrialObservation,
            GrippingDock,
            TrialActive
        }

        private enum PrisonPhase
        {
            Solitude,
            ChaplainConfrontation
        }

        // Active beat / stage state
        private int _vigilStep;
        private int _trialStep;
        private VigilPhase _vigilPhase = VigilPhase.FreeRoam;
        private CourtPhase _courtPhase = CourtPhase.PreTrialObservation;
        private PrisonPhase _prisonPhase = PrisonPhase.Solitude;
        private bool _calendarOpen;
        private bool _prisonCalendarOpen;
        private bool _algiersEventActive;
        private bool _day18EndingPending;
        private bool _day18BusReady;
        private bool _beachConfrontationStarted;
        private bool _beachResolved;
        private bool _chaplainResolved;
        private bool _pauseOpen;
        private bool _catharsisActive;

        // V3 Embodied Leisure Pose (Sit / HoldAnchor / LieOnCot with [E] stand-up) & Ephemeral Inspection Prose
        private bool _inLeisurePose;
        private bool _leisurePoseStandingUp;
        private Vector3 _leisureStandUpPos;
        private string _leisureStandUpPrompt = "[E] 起身离开";
        private Vector3 _vigilStandUpPos;
        private Vector3 _algiersEventStandUpPos;
        private bool _algiersEventSeated;
        private bool _ephemeralInspectActive;
        private float _ephemeralInspectTimer;
        private WorldInteractable _busDepartInteractable;

        // Look-away tracking
        private Vector3 _activeSpeakerWorldPos;
        private string _activeSpeakerName;
        private bool _checkLookAway;

        // Current subtitle/choices cache
        private List<ChoiceSpec> _activeChoices;
        private float _activeSilenceDuration;
        private Action _activeOnSilence;

        // P5 Algiers street walk-up spots & markers
        private readonly Dictionary<string, WorldInteractable> _algiersEventSpots = new Dictionary<string, WorldInteractable>();
        private readonly Dictionary<string, GameObject> _algiersMarkers = new Dictionary<string, GameObject>();
        private readonly HashSet<string> _completedTodayEvents = new HashSet<string>();
        private string _trackedAlgiersEventId;
        private Transform _beachSpringAnchor;

        // Embodied Hold-Space action (Normal Beach trigger & Prison Cell Chaplain burst)
        private bool _holdActionArmed;
        private string _holdActionLabel;
        private float _holdActionProgress;
        private bool _holdMidClickPlayed;
        private Action _holdActionOnComplete;

        // Ultra-hardcore Easter-Egg 25s Rapid-Tap [Space] QTE on 42°C Beach
        private const float SecretBeachQteDuration = 25.0f;
        private bool _tapQteArmed;
        private bool _tapQteStarted;
        private float _tapQteElapsed;
        private float _tapQteWillpower; // 0..1; falls steadily under heat, rises only on discrete Space presses
        private int _tapQtePhaseIndex;
        private int _tapQteTapCount;

        // Restore player movement/look state cleanly after closing Esc Pause Menu
        private bool _prePauseMoveAllowed;
        private bool _prePauseLookAllowed;
        private bool _prePauseInteractorEnabled;

        // Active Algiers dialogue NPC animation/facing restoration & 5-shot beach coroutine
        private ActorPoseInitializer _activeDialoguePose;
        private bool _hasActiveDialogueNpc;
        private Coroutine _beachShotsRoutine;

        private void Awake()
        {
            ResolveMissingReferences();

            if (gazeTracker != null)
            {
                gazeTracker.Initialize(playerCameraPivot, Engine);
            }
            if (worldInteractor != null && playerCameraPivot != null)
            {
                worldInteractor.Initialize(playerCameraPivot, 4.5f);
            }
        }

        private void OnEnable()
        {
            if (playerController != null) playerController.OnFootstep += HandlePlayerFootstep;
            if (worldInteractor != null) worldInteractor.OnInteracted += HandleWorldInteraction;
        }

        private void OnDisable()
        {
            if (playerController != null) playerController.OnFootstep -= HandlePlayerFootstep;
            if (worldInteractor != null) worldInteractor.OnInteracted -= HandleWorldInteraction;
        }

        private void Start()
        {
            ui?.BindPauseCallbacks(
                onResume: () => SetPaused(false),
                onRestart: () =>
                {
                    SetPaused(false);
                    RestartRun();
                },
                onJumpStage: JumpToStageByIndex,
                onVolumeChanged: (amb, sfx) => audioDirector?.SetVolumes(amb, sfx));

            EnterTitle();
        }

        private void ResolveMissingReferences()
        {
            if (playerController == null) playerController = FindAnyObjectByType<MeursaultFirstPersonController>();
            if (ordealController == null) ordealController = FindAnyObjectByType<OrdealController>();
            if (gazeTracker == null) gazeTracker = FindAnyObjectByType<GazeTracker>();
            if (vertigoDirector == null) vertigoDirector = FindAnyObjectByType<VertigoDistortionDirector>();
            if (marionetteStage == null) marionetteStage = FindAnyObjectByType<MarionetteCourtStage>();
            if (ui == null) ui = FindAnyObjectByType<OutstanderUI>();
            if (handsAnimator == null) handsAnimator = FindAnyObjectByType<FirstPersonHandsAnimator>();
            if (worldInteractor == null) worldInteractor = FindAnyObjectByType<WorldInteractor>();
            if (audioDirector == null) audioDirector = FindAnyObjectByType<PhysiologicalAudioDirector>();
            if (scheduleDirector == null) scheduleDirector = FindAnyObjectByType<AlgiersScheduleDirector>();
            if (scheduleDirector != null)
            {
                scheduleDirector.Initialize(algiersRoot, courtRoot, mainDirectionalLight, daySkyMaterial, nightSkyMaterial);
            }
            if (endingCinematicDirector == null) endingCinematicDirector = FindAnyObjectByType<EndingCinematicDirector>();
            if (endingCinematicDirector != null)
            {
                endingCinematicDirector.Initialize(this);
            }
        }

        private void Update()
        {
            if (endingCinematicDirector != null && endingCinematicDirector.IsPlaying)
            {
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame &&
                CurrentStage != GameStage.Title &&
                CurrentStage != GameStage.JudicialDossier)
            {
                if (_calendarOpen && !_prisonCalendarOpen && !_pauseOpen)
                {
                    CloseAlgiersCalendar();
                    return;
                }
                SetPaused(!_pauseOpen);
                return;
            }

            if (_pauseOpen) return;

            if (CurrentStage == GameStage.Title)
            {
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame)))
                {
                    audioDirector?.PlayUiTick();
                    StartGame();
                }
                return;
            }

            if (CurrentStage == GameStage.JudicialDossier)
            {
                if (kb == null) return;
                if (kb.rKey.wasPressedThisFrame) RestartRun();
                else if (kb.digit1Key.wasPressedThisFrame) JumpToStage(GameStage.PrologueVigil);
                else if (kb.digit2Key.wasPressedThisFrame) JumpToStage(GameStage.AlgiersBalconyCalendar);
                else if (kb.digit3Key.wasPressedThisFrame) JumpToStage(GameStage.BeachClimax);
                else if (kb.digit4Key.wasPressedThisFrame) JumpToStage(GameStage.PrisonCollapseAndTrial);
                else if (kb.digit5Key.wasPressedThisFrame) JumpToStage(GameStage.PrisonCellChaplain);
                return;
            }

            UpdateTopGazeAndObjectiveBar();
            UpdateWorldInteractPrompt();
            UpdateBeachProximityTension();
            UpdateEphemeralInspectTimer();

            if (ui != null && ui.IsChoiceTransitioning)
            {
                if ((kb != null && kb.spaceKey.wasPressedThisFrame) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    ui.SkipCardHoldIfReady();
                }
                return;
            }

            // V3 Embodied Leisure Stand-Up ([E] rises cleanly from seated bench/chair, balcony railing, raft, or prison cot/window)
            if (_inLeisurePose && !_leisurePoseStandingUp && playerController != null && !playerController.IsSpatialTransitionActive)
            {
                if (kb != null && kb.eKey.wasPressedThisFrame)
                {
                    ExitLeisurePose();
                    return;
                }
            }

            if (_tapQteArmed)
            {
                UpdateSecretBeachTapQte(kb);
            }
            else
            {
                UpdateHoldActionInput(kb);
            }

            UpdateTrackedMarkerPulse();

            if (kb == null) return;

            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive && !_day18EndingPending && !_inLeisurePose)
            {
                if (kb.mKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    if (_calendarOpen) CloseAlgiersCalendar();
                    else OpenAlgiersCalendar();
                    return;
                }
            }

            if (!_calendarOpen && !_prisonCalendarOpen && (ui == null || !ui.IsFreeExplorationMode))
            {
                if (kb.digit1Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(0);
                else if (kb.digit2Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(1);
                else if (kb.digit3Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(2);
                else if (kb.digit4Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(3);
            }
        }

        private void SetPaused(bool paused)
        {
            if (_pauseOpen == paused) return;

            if (paused)
            {
                _prePauseMoveAllowed = IsMovementAllowedForCurrentState();
                _prePauseLookAllowed = IsLookAllowedForCurrentState();
                _prePauseInteractorEnabled = worldInteractor != null && worldInteractor.InteractionEnabled;
            }

            _pauseOpen = paused;
            audioDirector?.PlayUiTick();

            if (paused)
            {
                playerController?.SetControlMode(false, false);
                worldInteractor?.SetEnabled(false);
                ui?.HideInteractPrompt();
                ui?.SetHoldActionPrompt(false);
                ui?.SetPauseMenuVisible(true);
            }
            else
            {
                ui?.SetPauseMenuVisible(false);
                if (CurrentStage != GameStage.Title && CurrentStage != GameStage.JudicialDossier && !_calendarOpen && !_prisonCalendarOpen)
                {
                    playerController?.SetControlMode(_prePauseMoveAllowed, _prePauseLookAllowed);
                    worldInteractor?.SetEnabled(_prePauseInteractorEnabled);
                }
            }
        }

        private bool IsMovementAllowedForCurrentState()
        {
            if (_inLeisurePose || _calendarOpen || _prisonCalendarOpen || _pauseOpen || _day18EndingPending) return false;
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil:
                    return _vigilPhase == VigilPhase.FreeRoam || _vigilPhase == VigilPhase.ReadyToExit;
                case GameStage.AlgiersBalconyCalendar:
                    return !_algiersEventActive;
                case GameStage.BeachClimax:
                    return !_beachResolved && !_tapQteStarted;
                case GameStage.PrisonCollapseAndTrial:
                    return _courtPhase == CourtPhase.PreTrialObservation;
                case GameStage.PrisonCellChaplain:
                    return _prisonPhase == PrisonPhase.Solitude && !_chaplainResolved;
                default:
                    return false;
            }
        }

        private bool IsInFreeExplorationPhase()
        {
            if (_calendarOpen || _prisonCalendarOpen || _pauseOpen || _day18EndingPending) return false;
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil:
                    return _vigilPhase == VigilPhase.FreeRoam || _vigilPhase == VigilPhase.ReadyToExit;
                case GameStage.AlgiersBalconyCalendar:
                    return !_algiersEventActive;
                case GameStage.BeachClimax:
                    return !_beachConfrontationStarted && !_beachResolved;
                case GameStage.PrisonCollapseAndTrial:
                    return _courtPhase == CourtPhase.PreTrialObservation;
                case GameStage.PrisonCellChaplain:
                    return _prisonPhase == PrisonPhase.Solitude && !_chaplainResolved;
                default:
                    return false;
            }
        }

        private void ShowFreeExploreSensoryLine(string line, float holdSeconds = 5.5f)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            _activeChoices = null;
            _activeSilenceDuration = 0f;
            _activeOnSilence = null;
            _ephemeralInspectActive = true;
            _ephemeralInspectTimer = Mathf.Max(2.0f, holdSeconds);
            ui?.SetFreeExplorationMode(false);
            ui?.ShowSubtitleBeat(line, null, Engine.SensoryHeat);
        }

        private void ClearEphemeralInspectAndRestoreFreeExplore()
        {
            _ephemeralInspectActive = false;
            _ephemeralInspectTimer = 0f;
            if (IsInFreeExplorationPhase())
            {
                ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
                ui?.SetFreeExplorationMode(true);
            }
        }

        private void UpdateEphemeralInspectTimer()
        {
            if (!_ephemeralInspectActive) return;
            if (!IsInFreeExplorationPhase())
            {
                _ephemeralInspectActive = false;
                return;
            }
            _ephemeralInspectTimer -= Time.deltaTime;
            if (_ephemeralInspectTimer <= 0f)
            {
                ClearEphemeralInspectAndRestoreFreeExplore();
            }
        }

        private void EnterLeisureSitPose(Vector3 seatEyePos, Vector3 lookTarget, Vector3 standUpPos, float duration, string standPrompt, Action onSeated = null)
        {
            if (playerController == null)
            {
                onSeated?.Invoke();
                return;
            }
            _leisureStandUpPos = standUpPos;
            _leisureStandUpPrompt = string.IsNullOrEmpty(standPrompt) ? "[E] 起身离开" : standPrompt;
            _inLeisurePose = true;
            _leisurePoseStandingUp = false;
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();
            playerController.SetControlMode(false, true);
            playerController.SmoothSitOnSeat(seatEyePos, lookTarget, duration, onSeated);
        }

        private void EnterLeisureHoldAnchorPose(Vector3 eyePos, Vector3 lookTarget, Vector3 standUpPos, float duration, string standPrompt, Action onArrived = null)
        {
            if (playerController == null)
            {
                onArrived?.Invoke();
                return;
            }
            _leisureStandUpPos = standUpPos;
            _leisureStandUpPrompt = string.IsNullOrEmpty(standPrompt) ? "[E] 退回一步" : standPrompt;
            _inLeisurePose = true;
            _leisurePoseStandingUp = false;
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();
            playerController.SetControlMode(false, true);
            playerController.SmoothApproachAndHold(eyePos, lookTarget, duration, onArrived);
        }

        private void EnterLeisureCotPose(Vector3 eyePos, Vector3 ceilingLookTarget, Vector3 standUpPos, float duration, string standPrompt, Action onLaid = null)
        {
            if (playerController == null)
            {
                onLaid?.Invoke();
                return;
            }
            _leisureStandUpPos = standUpPos;
            _leisureStandUpPrompt = string.IsNullOrEmpty(standPrompt) ? "[E] 起身离开铁床" : standPrompt;
            _inLeisurePose = true;
            _leisurePoseStandingUp = false;
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();
            playerController.SetControlMode(false, true);
            playerController.SmoothLieOnCot(eyePos, ceilingLookTarget, duration, onLaid);
        }

        private void ExitLeisurePose()
        {
            if (!_inLeisurePose || _leisurePoseStandingUp) return;
            _leisurePoseStandingUp = true;
            ui?.HideInteractPrompt();
            audioDirector?.PlayUiTick();

            if (playerController == null)
            {
                FinishExitLeisurePose();
                return;
            }
            playerController.SmoothStandUp(_leisureStandUpPos, 1.2f, FinishExitLeisurePose);
        }

        private void FinishExitLeisurePose()
        {
            _inLeisurePose = false;
            _leisurePoseStandingUp = false;
            handsAnimator?.SetHeldItem(HeldItemMode.None);
            playerController?.SetControlMode(IsMovementAllowedForCurrentState(), IsLookAllowedForCurrentState());
            worldInteractor?.SetEnabled(true);
            if (_ephemeralInspectActive)
            {
                ClearEphemeralInspectAndRestoreFreeExplore();
            }
        }

        private bool IsLookAllowedForCurrentState()
        {
            if (_calendarOpen || _prisonCalendarOpen || _pauseOpen) return false;
            return CurrentStage != GameStage.Title && CurrentStage != GameStage.JudicialDossier;
        }

        private void UpdateTopGazeAndObjectiveBar()
        {
            if (ui == null) return;

            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive && !_calendarOpen)
            {
                if (!string.IsNullOrEmpty(_trackedAlgiersEventId) &&
                    _algiersEventSpots.TryGetValue(_trackedAlgiersEventId, out var spot) &&
                    spot != null && playerController != null)
                {
                    float dist = Vector3.Distance(playerController.transform.position, spot.transform.position);
                    string targetLabel = GetAlgiersEventShortTitle(_trackedAlgiersEventId);
                    ui.SetGazeIndicator($"已标定目标：{targetLabel}（约 {dist:F1}m · 走近按 [E]）｜ [M]/[Tab] 事件地图");
                    return;
                }
            }

            string gazeLabel = gazeTracker != null ? gazeTracker.CurrentTargetLabel : null;
            ui.SetGazeIndicator(!string.IsNullOrEmpty(gazeLabel) ? gazeLabel : CurrentStageLabel());
        }

        private void UpdateWorldInteractPrompt()
        {
            if (ui == null) return;
            if (_calendarOpen || _pauseOpen || _algiersEventActive || _tapQteStarted ||
                CurrentStage == GameStage.Title || CurrentStage == GameStage.JudicialDossier)
            {
                ui.HideInteractPrompt();
                return;
            }

            if (_inLeisurePose)
            {
                if (!_leisurePoseStandingUp && playerController != null && !playerController.IsSpatialTransitionActive)
                {
                    ui.ShowInteractPrompt(_leisureStandUpPrompt);
                }
                else
                {
                    ui.HideInteractPrompt();
                }
                return;
            }

            if (worldInteractor != null && worldInteractor.InteractionEnabled && worldInteractor.CurrentTarget != null)
            {
                ui.ShowInteractPrompt(worldInteractor.CurrentTarget.EffectivePrompt);
            }
            else
            {
                ui.HideInteractPrompt();
            }
        }

        private void UpdateBeachProximityTension()
        {
            if (CurrentStage != GameStage.BeachClimax || _beachResolved || _catharsisActive) return;

            if (_tapQteArmed && _tapQteStarted)
            {
                float progress01 = Mathf.Clamp01(_tapQteElapsed / SecretBeachQteDuration);
                float strain = Mathf.Clamp01(0.55f + progress01 * 0.45f - (_tapQteWillpower - 0.5f) * 0.25f);
                Engine.SensoryHeat = Mathf.Lerp(0.85f, 1.0f, progress01);
                vertigoDirector?.SetVertigoTarget(strain);
                audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, strain, false);
                handsAnimator?.SetTremor(Mathf.Clamp01(0.52f + progress01 * 0.48f));
                return;
            }

            float playerLocalX = 0f;
            float distToSpring = 999f;
            if (playerController != null)
            {
                playerLocalX = beachRoot != null
                    ? beachRoot.InverseTransformPoint(playerController.transform.position).x
                    : playerController.transform.position.x;

                if (_beachSpringAnchor != null)
                {
                    distToSpring = Vector3.Distance(playerController.transform.position, _beachSpringAnchor.position);
                }
            }

            // V3 Distance-Driven Escalation across ~160m Curved Beach (Manifest §1.4)
            float walkProgress01 = Mathf.Clamp01(Mathf.InverseLerp(12f, 152f, playerLocalX));
            float springNear01 = _beachSpringAnchor != null ? Mathf.Clamp01(Mathf.InverseLerp(18f, 3.5f, distToSpring)) : 0f;
            float progress = Mathf.Max(walkProgress01, springNear01 * 0.85f);

            float heat = Mathf.Lerp(0.35f, 1.00f, progress);
            float vertigo = Mathf.Clamp01(Mathf.Lerp(0.05f, 0.92f, Mathf.SmoothStep(0f, 1f, progress)) + _holdActionProgress * 0.45f);
            float tremor = Mathf.Clamp01(Mathf.Lerp(0.04f, 0.78f, progress) + _holdActionProgress * 0.35f);

            float moveMult = Mathf.Lerp(1.00f, 0.34f, progress);
            float lookVisc = Mathf.Lerp(0.10f, 0.80f, progress);
            float stepSink = Mathf.Lerp(0.018f, 0.080f, progress);
            float holdDur = Mathf.Lerp(1.00f, 1.55f, progress);
            ordealController?.SetOrdealState(true, moveMult, lookVisc, stepSink, holdDur);

            Engine.SensoryHeat = heat;
            vertigoDirector?.SetVertigoTarget(vertigo);
            audioDirector?.SetPhysiologicalState(heat, vertigo, false);
            handsAnimator?.SetTremor(tremor);

            if (handsAnimator != null && !handsAnimator.IsLeisureActionPlaying)
            {
                // Manifest §1.4 automatic FP hand transitions:
                // Shaded veranda (X < 35) -> None | Mid-beach (X >= 35) -> ShieldSun | Headland (X >= 135) -> Revolver
                bool drawRevolver = _beachConfrontationStarted
                    || _holdActionProgress > 0.02f
                    || playerLocalX >= 135f
                    || distToSpring <= 22f
                    || Engine.InspectedBeachSpringForSecret;

                if (drawRevolver)
                {
                    if (handsAnimator.CurrentMode != HeldItemMode.Revolver)
                        handsAnimator.SetHeldItem(HeldItemMode.Revolver);
                }
                else if (playerLocalX >= 35f)
                {
                    if (handsAnimator.CurrentMode != HeldItemMode.ShieldSun)
                        handsAnimator.SetHeldItem(HeldItemMode.ShieldSun);
                }
                else
                {
                    if (handsAnimator.CurrentMode != HeldItemMode.None)
                        handsAnimator.SetHeldItem(HeldItemMode.None);
                }
            }

            // Auto-proximity confrontation trigger upon entering spring cove shadow (< 4.5m, Manifest §3.3)
            if (!_beachConfrontationStarted && _beachSpringAnchor != null && distToSpring < 4.5f)
            {
                PresentBeachConfrontation(fromSpringInspection: false);
            }
        }

        private void UpdateHoldActionInput(Keyboard kb)
        {
            if (!_holdActionArmed || _calendarOpen || _pauseOpen)
            {
                if (!_tapQteArmed) ui?.SetHoldActionPrompt(false);
                return;
            }

            bool holding = kb != null && kb.spaceKey.isPressed;
            float duration = ordealController != null ? Mathf.Max(0.75f, ordealController.HoldActionDuration) : 1.4f;

            if (holding)
            {
                _holdActionProgress = Mathf.Clamp01(_holdActionProgress + Time.deltaTime / duration);

                if (CurrentStage == GameStage.BeachClimax)
                {
                    handsAnimator?.SetTremor(Mathf.Clamp01(0.55f + _holdActionProgress * 0.45f));
                    if (!_holdMidClickPlayed && _holdActionProgress >= 0.52f)
                    {
                        _holdMidClickPlayed = true;
                        audioDirector?.PlayTriggerClick();
                    }
                }
                else if (CurrentStage == GameStage.PrisonCellChaplain)
                {
                    handsAnimator?.SetTremor(Mathf.Clamp01(0.25f + _holdActionProgress * 0.55f));
                }

                if (_holdActionProgress >= 1f)
                {
                    var callback = _holdActionOnComplete;
                    DisarmHoldAction();
                    callback?.Invoke();
                    return;
                }
            }
            else if (_holdActionProgress > 0f)
            {
                _holdActionProgress = Mathf.Max(0f, _holdActionProgress - Time.deltaTime * 1.15f);
                if (_holdActionProgress < 0.25f) _holdMidClickPlayed = false;
            }

            ui?.SetHoldActionPrompt(true, _holdActionLabel, _holdActionProgress);
        }

        /// <summary>
        /// Ultra-hardcore Easter-Egg 25-second discrete rapid-tap [Space] QTE against 42°C Mediterranean heat.
        /// Holding Space does NOTHING; only discrete presses keep willpower above 0 for the full 25 seconds.
        /// </summary>
        private void UpdateSecretBeachTapQte(Keyboard kb)
        {
            if (!_tapQteArmed || _beachResolved || _calendarOpen || _pauseOpen)
            {
                ui?.SetHoldActionPrompt(false);
                return;
            }

            bool tapped = kb != null && kb.spaceKey.wasPressedThisFrame;

            if (!_tapQteStarted)
            {
                ui?.SetHoldActionPrompt(true, "[连续敲击 空格键] 压住发颤的手指，对抗 42°C 热浪", _tapQteWillpower);
                if (tapped)
                {
                    _tapQteStarted = true;
                    _tapQteElapsed = 0f;
                    _tapQteWillpower = 0.52f;
                    _tapQtePhaseIndex = 0;
                    _tapQteTapCount = 1;
                    playerController?.SetControlMode(false, true);
                    worldInteractor?.SetEnabled(false);
                    audioDirector?.PlayUiTick();
                }
                return;
            }

            float dt = Time.deltaTime;
            _tapQteElapsed += dt;

            // Escalating 3-phase heat drag across 25 seconds (0-10s / 10-18s / 18-25s)
            float decayPerSec;
            string phasePrompt;
            if (_tapQteElapsed < 10f)
            {
                decayPerSec = 0.26f;
                phasePrompt = "[连续敲击 空格键] 热浪涌了上来……稳住手臂，别扣下去！";
            }
            else if (_tapQteElapsed < 18f)
            {
                decayPerSec = 0.33f;
                phasePrompt = "[连续敲击 空格键] 刀锋白芒刺进眼睛！不要停——稳住！";
                if (_tapQtePhaseIndex < 1)
                {
                    _tapQtePhaseIndex = 1;
                    audioDirector?.PlayTriggerClick();
                    ui?.UpdateSubtitleTextOnly("【42°C 热浪反扑】\n汗水蜇得睁不开眼，刀锋反光像一根白金长针扎进眉心。你的手指正在不受控制地往扳机上滑——别停下来！");
                }
            }
            else
            {
                decayPerSec = 0.39f;
                phasePrompt = "[急促敲击 空格键] 撑住最后这股眩晕……认出他是穆萨！";
                if (_tapQtePhaseIndex < 2)
                {
                    _tapQtePhaseIndex = 2;
                    audioDirector?.PlayTriggerClick();
                    ui?.UpdateSubtitleTextOnly("【极限阻尼 · 最后的拉锯】\n耳鸣吞没了海浪，滚烫的空气像要把肺压扁。老城那盏煤油灯就在白光后面——再撑一会儿，压下这把枪！");
                }
            }

            if (tapped)
            {
                _tapQteTapCount++;
                _tapQteWillpower = Mathf.Min(1f, _tapQteWillpower + 0.095f);
                audioDirector?.PlayUiTick();
            }

            _tapQteWillpower -= decayPerSec * dt;

            // If willpower collapses to 0 before 25s -> instinctive gunshot into Trial
            if (_tapQteWillpower <= 0f)
            {
                DisarmSecretBeachTapQte();
                TriggerBeachGunshotAndArrest();
                return;
            }

            // Survived full 25 seconds of discrete tapping -> Easter-Egg True Ending 4!
            if (_tapQteElapsed >= SecretBeachQteDuration)
            {
                DisarmSecretBeachTapQte();
                TriggerBeachTrueEnding();
                return;
            }

            ui?.SetHoldActionPrompt(true, phasePrompt, Mathf.Clamp01(_tapQteWillpower));
        }

        private void ArmSecretBeachTapQte()
        {
            DisarmHoldAction();
            _tapQteArmed = true;
            _tapQteStarted = false;
            _tapQteElapsed = 0f;
            _tapQteWillpower = 0.42f;
            _tapQtePhaseIndex = 0;
            _tapQteTapCount = 0;
            ui?.SetHoldActionPrompt(true, "[连续敲击 空格键] 压住发颤的手指，对抗 42°C 热浪", _tapQteWillpower);
        }

        private void DisarmSecretBeachTapQte()
        {
            _tapQteArmed = false;
            _tapQteStarted = false;
            _tapQteElapsed = 0f;
            _tapQteWillpower = 0f;
            _tapQtePhaseIndex = 0;
            ui?.SetHoldActionPrompt(false);
        }

        private void ArmHoldAction(string label, Action onComplete)
        {
            DisarmSecretBeachTapQte();
            _holdActionArmed = true;
            _holdActionLabel = label;
            _holdActionProgress = 0f;
            _holdMidClickPlayed = false;
            _holdActionOnComplete = onComplete;
            ui?.SetHoldActionPrompt(true, label, 0f);
        }

        private void DisarmHoldAction()
        {
            _holdActionArmed = false;
            _holdActionLabel = "";
            _holdActionProgress = 0f;
            _holdMidClickPlayed = false;
            _holdActionOnComplete = null;
            if (!_tapQteArmed) ui?.SetHoldActionPrompt(false);
        }

        private void HandlePlayerFootstep()
        {
            if (_pauseOpen || _calendarOpen || audioDirector == null) return;
            audioDirector.PlayFootstep(GetCurrentFootstepSurface());
        }

        private string GetCurrentFootstepSurface()
        {
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil:
                    return _vigilStep >= 2 ? "tar" : "wood";
                case GameStage.BeachClimax:
                    return "sand";
                default:
                    return "wood";
            }
        }

        public void EnterTitle()
        {
            if (_beachShotsRoutine != null) { StopCoroutine(_beachShotsRoutine); _beachShotsRoutine = null; }
            endingCinematicDirector?.StopCinematic(restoreHud: true);
            endingCinematicDirector?.RestoreDefaultStaging();
            playerController?.ReleaseEmbodiedPose();
            CurrentStage = GameStage.Title;
            ResolvedEnding = EndingId.None;
            _vigilPhase = VigilPhase.FreeRoam;
            _courtPhase = CourtPhase.PreTrialObservation;
            _prisonPhase = PrisonPhase.Solitude;
            _pauseOpen = false;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _algiersEventSeated = false;
            _day18EndingPending = false;
            _day18BusReady = false;
            _beachConfrontationStarted = false;
            _inLeisurePose = false;
            _leisurePoseStandingUp = false;
            _ephemeralInspectActive = false;
            _catharsisActive = false;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            Engine.ResetAll();
            Palette.ResetGlobalVisualState();
            vertigoDirector?.ResetImmediate();
            marionetteStage?.SetPlayerMarionetteMode(false);
            marionetteStage?.SetTheaterActive(false);

            SetZoneActive(vigil: true, algiers: false, beach: false, court: false, prison: false);
            if (vigilPlayerSpawn != null)
            {
                playerController?.TeleportTo(vigilPlayerSpawn.position, vigilPlayerSpawn.eulerAngles.y, 4f);
            }
            else
            {
                playerController?.TeleportTo(new Vector3(-18.50f, 0.06f, 0.00f), 90f, 4f);
            }
            playerController?.SetHandsVisible(false);
            playerController?.SetControlMode(false, false);
            worldInteractor?.SetEnabled(false);
            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0f);

            audioDirector?.SetZoneAmbience(AudioZone.Title);
            audioDirector?.SetPhysiologicalState(0.12f, 0f, false);

            ui?.CancelActiveChoiceTransition();
            ui?.SetPauseMenuVisible(false);
            ui?.HideInteractPrompt();
            ui?.ShowTitle(true);
        }

        public void StartGame()
        {
            Engine.ResetAll();
            ResolvedEnding = EndingId.None;
            _completedTodayEvents.Clear();
            _trackedAlgiersEventId = null;
            ui?.ShowTitle(false);
            JumpToStage(GameStage.PrologueVigil);
        }

        public void RestartRun()
        {
            StartGame();
        }

        private void JumpToStageByIndex(int index)
        {
            SetPaused(false);
            switch (index)
            {
                case 0: JumpToStage(GameStage.PrologueVigil); break;
                case 1: JumpToStage(GameStage.AlgiersBalconyCalendar); break;
                case 2: JumpToStage(GameStage.BeachClimax); break;
                case 3: JumpToStage(GameStage.PrisonCollapseAndTrial); break;
                case 4: JumpToStage(GameStage.PrisonCellChaplain); break;
                default: JumpToStage(GameStage.PrologueVigil); break;
            }
        }

        public void JumpToStage(GameStage stage)
        {
            if (_beachShotsRoutine != null) { StopCoroutine(_beachShotsRoutine); _beachShotsRoutine = null; }
            endingCinematicDirector?.StopCinematic(restoreHud: true);
            endingCinematicDirector?.RestoreDefaultStaging();
            playerController?.ReleaseEmbodiedPose();
            _vigilPhase = VigilPhase.FreeRoam;
            _courtPhase = CourtPhase.PreTrialObservation;
            _prisonPhase = PrisonPhase.Solitude;
            _pauseOpen = false;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _algiersEventSeated = false;
            _day18EndingPending = false;
            _day18BusReady = false;
            _beachConfrontationStarted = false;
            _inLeisurePose = false;
            _leisurePoseStandingUp = false;
            _ephemeralInspectActive = false;
            _catharsisActive = false;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();
            playerController?.SetHandsVisible(true);
            ui?.CancelActiveChoiceTransition();
            ui?.SetPauseMenuVisible(false);
            ui?.HideCalendar();
            ui?.HideInteractPrompt();

            vertigoDirector?.ResetImmediate();
            marionetteStage?.SetPlayerMarionetteMode(false);
            marionetteStage?.SetTheaterActive(false);
            handsAnimator?.SetTremor(0f);

            switch (stage)
            {
                case GameStage.PrologueVigil:
                    StartVigilStage();
                    break;
                case GameStage.AlgiersBalconyCalendar:
                    if (Engine.CurrentDay < 3 || Engine.IsInPrisonPhase)
                    {
                        Engine.StartJuneSummerCalendar();
                    }
                    StartAlgiersStage();
                    break;
                case GameStage.BeachClimax:
                    StartBeachStage();
                    break;
                case GameStage.PrisonCollapseAndTrial:
                    StartPrisonCollapseAndTrial();
                    break;
                case GameStage.PrisonCellChaplain:
                    StartPrisonCellChaplainStage();
                    break;
            }
        }

        // =========================================================================
        // STAGE 1: PROLOGUE — MARENGO VIGIL ROOM & FUNERAL SUN-GLARE VERTIGO (DAY 1-2)
        // =========================================================================

        private void StartVigilStage()
        {
            CurrentStage = GameStage.PrologueVigil;
            _vigilPhase = VigilPhase.FreeRoam;
            _vigilStep = 0;
            SetZoneActive(vigil: true, algiers: false, beach: false, court: false, prison: false);
            ApplyZoneAtmosphere(GameStage.PrologueVigil);

            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.90f, 0.72f);
                mainDirectionalLight.intensity = 1.25f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            }

            Vector3 spawnPos = vigilPlayerSpawn != null
                ? vigilPlayerSpawn.position
                : (vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(-18.50f, 0.06f, 0.00f)) : new Vector3(-18.50f, 0.06f, 0.00f));
            float spawnYaw = vigilPlayerSpawn != null ? vigilPlayerSpawn.eulerAngles.y : 90f;
            playerController?.TeleportTo(spawnPos, spawnYaw, 2f);

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.86f, 0.18f, 0.022f, 1.0f);
            vertigoDirector?.SetBaseFov(60f);
            vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);
            handsAnimator?.SetHeldItem(HeldItemMode.None);

            audioDirector?.SetZoneAmbience(AudioZone.Vigil);
            audioDirector?.SetPhysiologicalState(0.24f, 0.10f, false);

            // V3 Free Exploration Default: zero forced dialogue popup on arrival in Sunlit Cypress Courtyard
            ui?.ShowSubtitleBeat("", null, 0.24f);
            ui?.SetFreeExplorationMode(true);
            ui?.ShowDayTransition("第 1 日 · 周四 · 马朗戈养老院", 32, "柏树荫与白石回廊。自由漫步院落，或步入灵堂坐上空木椅守灵。");
        }

        private void TriggerVigilEmptyChair()
        {
            if (CurrentStage != GameStage.PrologueVigil) return;
            if (_vigilPhase == VigilPhase.ReadyToExit)
            {
                ShowFreeExploreSensoryLine("【棺木旁的空木椅】\n漫长的守灵夜已经过去。西墙的钴蓝落地大门外日光炽烈，起身走向大门送葬吧。", 5.0f);
                return;
            }
            if (_vigilPhase != VigilPhase.FreeRoam) return;

            _vigilPhase = VigilPhase.SeatedTransition;
            _ephemeralInspectActive = false;
            _vigilStandUpPos = playerController != null
                ? playerController.transform.position
                : (vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(-2.45f, 0.30f, -1.85f)) : new Vector3(-2.45f, 0.30f, -1.85f));

            // Keep stand-up position safely inside mortuary hall aisle beside the chair
            Vector3 chairWorld = vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(-1.45f, 0.24f, -1.65f)) : new Vector3(-1.45f, 0.24f, -1.65f);
            if (Vector3.Distance(_vigilStandUpPos, chairWorld) < 0.75f)
            {
                _vigilStandUpPos = vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(-2.55f, 0.30f, -1.95f)) : new Vector3(-2.55f, 0.30f, -1.95f);
            }

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();

            Vector3 seatEye = vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(-1.45f, 1.32f, -1.65f)) : new Vector3(-1.45f, 1.32f, -1.65f);
            Vector3 lookTarget = vigilRoot != null ? vigilRoot.TransformPoint(new Vector3(0.60f, 1.05f, 0.40f)) : new Vector3(0.60f, 1.05f, 0.40f);

            Action startVigilBeats = () =>
            {
                _vigilPhase = VigilPhase.SeatedBeat0;
                _vigilStep = 0;
                ordealController?.SetOrdealState(true, 0.62f, 0.38f, 0.035f, 1.0f);
                ui?.SetFreeExplorationMode(false);
                AdvanceVigilBeat();
            };

            if (playerController != null)
            {
                playerController.SmoothSitOnSeat(seatEye, lookTarget, 1.4f, startVigilBeats);
            }
            else
            {
                startVigilBeats();
            }
        }

        private void CompleteSeatedVigilAndStandUp()
        {
            _vigilPhase = VigilPhase.ReadyToExit;
            _checkLookAway = false;
            handsAnimator?.SetHeldItem(HeldItemMode.None);
            vertigoDirector?.SetVertigoTarget(0.16f);
            audioDirector?.SetPhysiologicalState(0.36f, 0.18f, false);
            ui?.ShowSubtitleBeat("", null, 0.36f);
            ui?.SetFreeExplorationMode(true);

            Action onStood = () =>
            {
                playerController?.SetControlMode(true, true);
                worldInteractor?.SetEnabled(true);
                ShowFreeExploreSensoryLine("【天亮了 · 守灵结束】\n看门人拉灭了头顶白炽灯，早晨的烈日从西侧钴蓝落地大门的门缝里涌了进来。起身走向西墙钴蓝大门，迈入烈日院落。", 6.0f);
            };

            if (playerController != null)
            {
                playerController.SmoothStandUp(_vigilStandUpPos, 1.2f, onStood);
            }
            else
            {
                onStood();
            }
        }

        private void TriggerVigilExitFrenchDoors()
        {
            if (CurrentStage != GameStage.PrologueVigil) return;
            if (_vigilPhase != VigilPhase.ReadyToExit)
            {
                ShowFreeExploreSensoryLine("【西墙钴蓝落地大门】\n门外是洒满午后日光的白石回廊与柏树院落。守灵尚未开始，先坐上棺木旁的空木椅守完这一夜吧。", 5.0f);
                return;
            }

            _vigilPhase = VigilPhase.FuneralSunGlare;
            _ephemeralInspectActive = false;
            _vigilStep = 2;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();
            ui?.SetFreeExplorationMode(false);
            AdvanceVigilBeat();
        }

        private void AdvanceVigilBeat()
        {
            _activeSpeakerWorldPos = vigilNurseTransform != null ? vigilNurseTransform.position : Vector3.zero;
            _activeSpeakerName = "看门人与守灵护士";
            _checkLookAway = true;

            if (_vigilStep == 0)
            {
                vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);
                audioDirector?.SetPhysiologicalState(0.28f, 0.14f, false);

                var choices = new List<ChoiceSpec>
                {
                    MakeChoice(
                        "接过热牛奶咖啡，平静地说不用打开棺盖",
                        isMask: false,
                        () =>
                        {
                            Engine.DrankCoffeeAtVigil = true;
                            Engine.RefusedCoffinView = true;
                            Engine.AdjustHiddenStats(1, 0, 0);
                            handsAnimator?.PlayLeisureDrinkCoffee(2.2f);
                            Engine.AddEvidence("E01_VIGIL", "第1日 守灵夜", "在母亲灵前喝了热牛奶咖啡，并平静地说不用打开棺盖", "连生母遗容都不肯看一眼，却端着咖啡神色自若！", "养老院看门人");
                            _vigilPhase = VigilPhase.SeatedBeat1;
                            _vigilStep = 1;
                            AdvanceVigilBeat();
                        }),
                    MakeChoice(
                        "压低声音说心里太难受，请他揭开棺盖鞠个躬",
                        isMask: true,
                        () =>
                        {
                            Engine.RefusedCoffinView = false;
                            Engine.AdjustHiddenStats(0, 0, 1);
                            Engine.AddEvidence("E01_VIGIL_MASK", "第1日 守灵夜", "迎合看门人目光勉强表演哀悼礼节", "在众人注视下勉强做出了应有的悲伤姿态", "养老院看门人");
                            _vigilPhase = VigilPhase.SeatedBeat1;
                            _vigilStep = 1;
                            AdvanceVigilBeat();
                        }),
                    MakeChoice(
                        "摇头谢绝咖啡，只说路上颠簸得眼睛发干，不必打开了",
                        isMask: false,
                        () =>
                        {
                            Engine.RefusedCoffinView = true;
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            Engine.AddEvidence("E01_VIGIL_TIRED", "第1日 守灵夜", "因长途劳顿婉拒开棺，态度平淡", "推说劳累连生母最后一面都不愿看，冷漠至极！", "养老院看门人");
                            _vigilPhase = VigilPhase.SeatedBeat1;
                            _vigilStep = 1;
                            AdvanceVigilBeat();
                        })
                };

                ShowDialogueBeat(
                    "【序章 · 马朗戈养老院守灵室】\n松木棺停在屋子中央，四枚银色螺丝还未拧紧。你刚在空木椅上坐定，看门人端着亮黄搪瓷杯走过来：『先生，夜还很长，要来杯热牛奶咖啡吗？或者需要我帮您把棺盖打开，您再看老夫人一眼吗？』",
                    choices,
                    Engine.SensoryHeat,
                    silenceSeconds: 0f,
                    onSilence: null,
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            if (_vigilStep == 1)
            {
                CheckLookAwayPenalty("第1日 守灵夜", "看门人与守灵护士");
                vertigoDirector?.SetVertigoTarget(0.32f);
                audioDirector?.SetPhysiologicalState(0.42f, 0.34f, false);

                var choices = new List<ChoiceSpec>
                {
                    MakeChoice(
                        "轻声问看门人介不介意，掏出烟盒分他一支慢慢抽完",
                        isMask: false,
                        () =>
                        {
                            Engine.SmokedAtVigil = true;
                            Engine.AdjustHiddenStats(1, 0, 0);
                            handsAnimator?.PlayLeisureSmokeCigarette(2.6f);
                            audioDirector?.PlayCigaretteDraw();
                            Engine.AddEvidence("E02_VIGIL_SMOKE", "第1日 守灵夜", "在母亲棺木旁平静点燃香烟，并与看门人分了一支", "守灵当夜竟在生母遗体旁吞云吐雾，毫无伦理底线！", "养老院看门人");
                            CompleteSeatedVigilAndStandUp();
                        }),
                    MakeChoice(
                        "把烟盒按回口袋，刻意挺直脊背盯着棺木等天亮",
                        isMask: true,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 1);
                            handsAnimator?.SetHeldItem(HeldItemMode.None);
                            CompleteSeatedVigilAndStandUp();
                        })
                };

                ShowDialogueBeat(
                    "【守灵夜深 · 吊灯与毛线针】\n几位老人坐在东墙下打盹，吸吮牙床的声音断断续续。护士脸上的正红绷带在白炽灯里一动不动。口袋里的香烟盒顶着肋骨，你忽然很想抽一口。",
                    choices,
                    0.45f,
                    silenceSeconds: 0f,
                    onSilence: null);
                return;
            }

            if (_vigilStep == 2)
            {
                CheckLookAwayPenalty("第2日 出殡", "正红绷带护士");
                handsAnimator?.SetHeldItem(HeldItemMode.None);
                handsAnimator?.SetTremor(0.42f);
                vertigoDirector?.SetVertigoTarget(0.88f);
                ordealController?.SetOrdealState(true, 0.35f, 0.78f, 0.08f, 1.4f);
                audioDirector?.SetPhysiologicalState(0.88f, 0.88f, false);
                ui?.ShowDayTransition("第 2 日 · 周五 · 烈日出殡", 37, "黑柏油晒软了，黏在鞋底。");

                var choices = new List<ChoiceSpec>
                {
                    MakeChoice(
                        "『太晒了，我只想着快点坐车回阿尔及尔睡十二个小时。』",
                        isMask: false,
                        () =>
                        {
                            Engine.AdjustHiddenStats(1, 0, 0);
                            Engine.AddEvidence("E03_FUNERAL", "第2日 出殡", "在烈日送葬途中未落一滴泪，只盼着回去睡觉", "对比热晕的佩雷斯老人，被告人简直冷酷无情！", "托马·佩雷斯");
                            EnterAlgiersAfterPrologue();
                        }),
                    MakeChoice(
                        "拿手帕按住眼角，假装被悲伤和汗水逼出了眼泪",
                        isMask: true,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 1);
                            EnterAlgiersAfterPrologue();
                        })
                };

                ShowDialogueBeat(
                    "【第 2 日 · 黑柏油路烈日出殡】\n推开钴蓝落地大门的一刻，日光把黑柏油晒成发亮的软泥，脚步像被滚烫的沥青拖住。佩雷斯老人在身后热得晕倒。正红绷带护士在前方低声说：『走慢了会中暑，走快了汗湿了进教堂又会着凉。』——横竖没有退路。",
                    choices,
                    0.88f,
                    silenceSeconds: 0f,
                    onSilence: null,
                    presentation: ChoicePresentation.TornPaper);
            }
        }

        private void EnterAlgiersAfterPrologue()
        {
            Engine.StartJuneSummerCalendar();
            StartAlgiersStage();
        }

        // =========================================================================
        // STAGE 2: 18-DAY ALGIERS STREET HUB — FORCED CANONICAL DAYS + 15 FREE SLOTS
        // =========================================================================

        private void StartAlgiersStage()
        {
            CurrentStage = GameStage.AlgiersBalconyCalendar;
            _calendarOpen = false;
            _algiersEventActive = false;
            _algiersEventSeated = false;
            _day18BusReady = false;
            _completedTodayEvents.Clear();
            _trackedAlgiersEventId = null;

            SetZoneActive(vigil: false, algiers: true, beach: false, court: false, prison: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            ApplyAlgiersDaySunlight();

            Vector3 balconyPos = balconyPlayerSpawn != null
                ? balconyPlayerSpawn.position
                : (algiersRoot != null ? algiersRoot.TransformPoint(new Vector3(0.0f, 4.41f, -9.20f)) : new Vector3(0.0f, 4.41f, 410.80f));
            float balconyYaw = balconyPlayerSpawn != null ? balconyPlayerSpawn.eulerAngles.y : 0f;
            playerController?.TeleportTo(balconyPos, balconyYaw, 4f);

            ordealController?.SetOrdealState(false);
            vertigoDirector?.SetBaseFov(62f);
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0f);

            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, 0f, false);
            audioDirector?.PlayCalendarFlip();

            DiscoverAlgiersEventSpots();
            ui?.HideCalendar();
            ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
            ui?.SetFreeExplorationMode(true);

            BeginCurrentAlgiersDay();
        }

        private void BeginCurrentAlgiersDay()
        {
            _completedTodayEvents.Clear();
            _trackedAlgiersEventId = null;
            _day18BusReady = Engine.CurrentDay >= 18;

            ApplyAlgiersDaySunlight();
            scheduleDirector?.RefreshAlgiersWorldForCurrentTime(Engine, _completedTodayEvents, _trackedAlgiersEventId, isEndingReunion: false);
            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
            audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, 0f, false);
            audioDirector?.PlayCalendarFlip();

            if (_busDepartInteractable != null)
            {
                _busDepartInteractable.Configure(
                    "belcourt_bus_depart",
                    _day18BusReady
                        ? "[E] 登上城郊巴士赴马松海滩"
                        : "[E] 查看停靠在里昂街的城郊海滩巴士");
            }

            if (_day18BusReady)
            {
                ui?.SetHudDayInfo("六月第 18 日 · 周日清晨", 42, 0);
                ui?.ShowDayTransition("六月第 18 日 · 周日清晨", 42, "城郊巴士已停在里昂街候车湾。走向巴士按 [E] 赴马松海滩。");
                EnterAlgiersFreeExploration();
                return;
            }

            ui?.SetHudDayInfo(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, Engine.RemainingSlotsToday);

            string transitionSub = CamusNarrativeBank.GetDayTransitionSubline(Engine.CurrentDay, Engine.CurrentTemperatureC);
            if (Engine.CurrentDay == 3)
                transitionSub = "睡足了十二个小时。自由走下二楼阳台去西湾浴场找玛丽，或在街区漫步。";
            else if (Engine.CurrentDay == 4)
                transitionSub = "漫长的星期天。在阳台抽烟、喝咖啡或俯瞰电车，翻开阳台日程本结束今日。";
            else if (Engine.CurrentDay == 11 && !Engine.Day11IncidentResolved)
                transitionSub = "气温升至 37°C，楼道与老城拱巷隐约传来争吵与犬吠。";
            else if (Engine.CurrentDay == 12 && !Engine.Day12InviteReceived)
                transitionSub = "周一正午，货运行与街区传来了本周日去马松海滩的邀约。";

            ui?.ShowDayTransition(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, transitionSub);

            // V3 Free Exploration Default: EVERY day begins cleanly in Free Exploration Mode (ZERO forced dialogue popups!)
            EnterAlgiersFreeExploration();
        }

        private void EnterAlgiersFreeExploration(string customHint = null)
        {
            _algiersEventActive = false;
            _algiersEventSeated = false;
            _checkLookAway = false;
            RefreshAlgiersEventMarkers();
            ui?.SetHudDayInfo(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, Engine.RemainingSlotsToday);
            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);

            if (!string.IsNullOrEmpty(customHint))
            {
                ShowFreeExploreSensoryLine(customHint, 5.5f);
            }
            else
            {
                _ephemeralInspectActive = false;
                ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
                ui?.SetFreeExplorationMode(true);
            }
        }

        // --- FORCED STORY DAY 3: MARIE SWIM & COMEDY FILM (AUTO RANK 1) ---

        private void PlayForcedDay3MarieSwim()
        {
            _algiersEventActive = true;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            var choices = new List<ChoiceSpec>
            {
                MakeChoice(
                    "『那不是我的错。这会儿海水温度正好，游去浮标吗？』",
                    false,
                    () =>
                    {
                        Engine.AdjustHiddenStats(1, 1, 0);
                        Engine.AddEvidence("E04_MARIE_DATE", "第3日 周六", "母亲下葬次日便与玛丽下海游泳、看费尔南德尔滑稽电影", "母丧未寒便与女子戏水看喜剧，道德败坏至极！", "玛丽");
                        PlayForcedDay3Part2Cinema();
                    }),
                MakeChoice(
                    "『对不起，不该扫了你的兴，我其实心里挺难受的。』",
                    true,
                    () =>
                    {
                        Engine.AdjustHiddenStats(0, 1, 1);
                        Engine.AddEvidence("E04_MARIE_DATE", "第3日 周六", "母亲下葬次日与玛丽下海游泳并看滑稽电影", "嘴上说着难过，转头便与女子戏水看喜剧！", "玛丽");
                        PlayForcedDay3Part2Cinema();
                    })
            };

            ShowDialogueBeat(
                "【第 3 日 · 周六 · 海滨浴场重逢玛丽】\n昨晚你一觉睡了十二个小时。清晨的地中海亮得发蓝，你在浴场木筏旁认出了以前公司的打字员玛丽·卡多纳。她穿着红橙条纹泳衣，笑着把湿发甩在阳光里。你顺口提了一句，妈妈是昨天刚下葬的。她微微一怔，却什么也没说。",
                choices,
                Engine.SensoryHeat,
                silenceSeconds: 0f,
                onSilence: null);
        }

        private void PlayForcedDay3Part2Cinema()
        {
            ShowDialogueBeat(
                "【第 3 日夜 · 滑稽影院与海风窗帘】\n傍晚你们去看了费尔南德尔的滑稽电影。黑暗里她的腿贴着你的腿，影院里笑声起伏。散场后她跟你回了公寓，海风吹鼓白色的窗帘。",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "把手臂垫在她颈下，记住她皮肤上的盐味与微热",
                        false,
                        () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie); // Rank 1 achieved
                            Engine.AdjustHiddenStats(0, 1, 0);
                            AdvanceDayFromForcedBeat();
                        }),
                    MakeChoice(
                        "熄灯前点燃一支烟，看着天花板上晃动的路灯光斑",
                        false,
                        () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie); // Rank 1 achieved
                            Engine.AdjustHiddenStats(1, 0, 0);
                            audioDirector?.PlayCigaretteDraw();
                            AdvanceDayFromForcedBeat();
                        })
                },
                Engine.SensoryHeat);
        }

        // --- FORCED STORY DAY 4: CANONICAL EMPTY BALCONY SUNDAY ---

        private void PlayForcedDay4EmptySunday()
        {
            _algiersEventActive = true;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            ShowDialogueBeat(
                "【第 4 日 · 周日 · 漫长而空洞的星期天】\n醒来时玛丽已经走了，她说要去探望姑妈。房间里只剩温热的空气。你赖在床上抽完半包烟，平底锅里煎了两个鸡蛋，就着面包端着锅吃掉，又从旧报纸上剪下一则浴盐广告贴进本子。",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "把木椅反过来搬到铁艺阳台，手臂搭着椅背看一整天街景",
                        false,
                        () =>
                        {
                            Engine.AdjustHiddenStats(1, 0, 0, avoidanceDelta: 1);
                            PlayForcedDay4Evening();
                        }),
                    MakeChoice(
                        "去洗把冷水脸，听着楼下空荡的脚步声发呆",
                        false,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            PlayForcedDay4Evening();
                        })
                },
                Engine.SensoryHeat);
        }

        private void PlayForcedDay4Evening()
        {
            ShowDialogueBeat(
                "【第 4 日黄昏 · 红黄电车与街灯】\n下午四点，红黄电车叮当驶过珊瑚色的墙面。天色转紫时街灯一盏盏亮起来，散步的人成群折返。你忽然觉得，又熬过了一个星期天——妈妈已经下葬，明天还要上班，一切其实什么也没有改变。",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "『什么也没有改变，但此刻傍晚的风吹在脸上很凉。』",
                        false,
                        () =>
                        {
                            Engine.AdjustHiddenStats(1, 0, 0);
                            AdvanceDayFromForcedBeat();
                        }),
                    MakeChoice(
                        "连灯也懒得开，和衣倒在凉席上等周一到来",
                        false,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            AdvanceDayFromForcedBeat();
                        })
                },
                Engine.SensoryHeat);
        }

        // --- FORCED STORY DAY 11: RAYMOND POLICE INCIDENT + SALAMANO LOST DOG ---

        private void PlayForcedDay11Incident()
        {
            _algiersEventActive = true;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            bool helpedRaymondWrite = Engine.Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity;

            if (helpedRaymondWrite)
            {
                ShowDialogueBeat(
                    "【第 11 日 · 周日正午 · 公寓风波】\n楼道尽头雷蒙屋里突然爆出女人的尖叫和巴掌声，警察很快推门冲了进去。警察登记姓名时，雷蒙抹着嘴角扭头冲你喊：『默尔索！你替我写的信、你也看见那女人怎么耍我的——回头去警局给我作个证，行不行？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice(
                            "『没什么不可以的，我说我看见的就行。』",
                            false,
                            () =>
                            {
                                Engine.HelpedRaymondAtPolice = true;
                                Engine.AdjustHiddenStats(-1, 0, 0);
                                Engine.AddEvidence("E09_POLICE_WITNESS", "第11日 周日", "答应替殴打情妇的雷蒙向警方作证开脱", "与暴徒狼狈为奸，主动为施暴者作伪证开脱！", "阿尔及尔警官");
                                PlayForcedDay11LostDog();
                            }),
                        MakeChoice(
                            "『我只写了信，屋里发生了什么我没看见。』",
                            false,
                            () =>
                            {
                                Engine.AdjustHiddenStats(1, 0, 0);
                                PlayForcedDay11LostDog();
                            })
                    },
                    Engine.SensoryHeat,
                    presentation: ChoicePresentation.TornPaper);
            }
            else
            {
                ShowDialogueBeat(
                    "【第 11 日 · 周日正午 · 公寓风波】\n楼道尽头雷蒙屋里突然爆出女人的尖叫与争执，很快引来了警察。警察站在楼梯口打量围观的邻居，问你平时认不认识楼里这个男人。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice(
                            "『他是我的邻居，仅此而已。』",
                            false,
                            () =>
                            {
                                Engine.AdjustHiddenStats(1, 0, 0);
                                PlayForcedDay11LostDog();
                            }),
                        MakeChoice(
                            "『警官先生，我对这种粗鲁行径深感愤慨，平日从不与他来往。』",
                            true,
                            () =>
                            {
                                Engine.AdjustHiddenStats(0, 0, 1);
                                PlayForcedDay11LostDog();
                            })
                    },
                    Engine.SensoryHeat);
            }
        }

        private void PlayForcedDay11LostDog()
        {
            ShowDialogueBeat(
                "【第 11 日傍晚 · 空荡的柠檬黄狗绳】\n警车开走后，楼道重归死寂。傍晚你刚上二楼，老萨拉马诺攥着一根空荡荡的柠檬黄狗绳站在门前——他的老猎犬在练兵场挣脱跑丢了。老人嘴唇哆嗦，关上门后，隔着薄木板传来一阵压抑、像孩子一样的抽泣。",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "站在昏黄的楼道灯光下听了一会儿（今晚剩余 1 行动，可自由走动）",
                        false,
                        () =>
                        {
                            Engine.Day11IncidentResolved = true;
                            EnterAlgiersFreeExploration("【第 11 日夜 · 37°C · 余 1 行动】\n老萨拉马诺的房门静静虚掩着（若此前已与他相熟两回，今晚即可触发「失狗之夜」）。按 [M]/[Tab] 查看事件地图。");
                        })
                },
                Engine.SensoryHeat);
        }

        // --- FORCED STORY DAY 12: BEACH INVITE & 6-DAY COUNTDOWN ---

        private void PlayForcedDay12BeachInvite()
        {
            _algiersEventActive = true;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            string inviter = Engine.Bonds[NpcId.Raymond].phase == RelationshipPhase.ColdRupture
                ? "货运行同事转来口信，说雷蒙在海边有个叫马松的朋友，仍托人邀你和玛丽本周日去海边木屋避暑"
                : "桌上的黑电话响了，雷蒙在听筒里兴冲冲地说，他在海边有个叫马松的朋友有一栋木屋，邀你和玛丽本周日去海滩避暑";

            ShowDialogueBeat(
                $"【第 12 日 · 周一晨间 · 周日海滩邀约】\n刚在货运行坐下，{inviter}。你挂断电话，窗外阿尔及尔的阳光白得发晃——距离周日的马松海滩，还有 6 天。",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "合上提单簿，迎来下班后的傍晚（今日余 1 行动）",
                        false,
                        () =>
                        {
                            Engine.Day12InviteReceived = true;
                            EnterAlgiersFreeExploration();
                        })
                },
                Engine.SensoryHeat);
        }

        private void AdvanceDayFromForcedBeat()
        {
            Engine.AdvanceToNextDay(1);
            BeginCurrentAlgiersDay();
        }

        private void ApplyAlgiersDaySunlight()
        {
            if (mainDirectionalLight == null) return;
            float t = Mathf.InverseLerp(3f, 18f, Engine.CurrentDay);
            mainDirectionalLight.color = Color.Lerp(new Color(1f, 0.94f, 0.80f), new Color(1f, 0.78f, 0.44f), t);
            mainDirectionalLight.intensity = Mathf.Lerp(1.42f, 1.85f, t);
            mainDirectionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(48f, 70f, t), Mathf.Lerp(-42f, -22f, t), 0f);
        }

        private void DiscoverAlgiersEventSpots()
        {
            _algiersEventSpots.Clear();
            _algiersMarkers.Clear();
            _busDepartInteractable = null;
            if (algiersRoot == null) return;

            var interactables = algiersRoot.GetComponentsInChildren<WorldInteractable>(true);
            for (int i = 0; i < interactables.Length; i++)
            {
                var item = interactables[i];
                if (item == null) continue;
                if (string.Equals(item.interactId, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase))
                {
                    _busDepartInteractable = item;
                    _algiersEventSpots["bus_depart"] = item;
                    continue;
                }
                string norm = CamusNarrativeBank.NormalizeAlgiersEventId(item.interactId);
                if (CamusNarrativeBank.IsAlgiersEventId(norm))
                {
                    _algiersEventSpots[norm] = item;
                }
            }

            var transforms = algiersRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                var tr = transforms[i];
                if (tr == null) continue;
                string lower = tr.name.ToLowerInvariant();
                if (lower.StartsWith("p5marker_"))
                {
                    string markerKey = CamusNarrativeBank.NormalizeAlgiersEventId(lower.Substring("p5marker_".Length));
                    if (!string.IsNullOrEmpty(markerKey))
                    {
                        _algiersMarkers[markerKey] = tr.gameObject;
                    }
                }
            }

            foreach (var kv in _algiersEventSpots)
            {
                if (_algiersMarkers.ContainsKey(kv.Key) || kv.Value == null) continue;
                var children = kv.Value.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] != kv.Value.transform &&
                        children[i].name.IndexOf("p5marker", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _algiersMarkers[kv.Key] = children[i].gameObject;
                        break;
                    }
                }
            }
        }

        private void RefreshAlgiersEventMarkers()
        {
            if (scheduleDirector != null)
            {
                scheduleDirector.RefreshAlgiersWorldForCurrentTime(Engine, _completedTodayEvents, _trackedAlgiersEventId, isEndingReunion: false);
            }

            foreach (var kv in _algiersMarkers)
            {
                if (kv.Value == null) continue;
                bool available = !IsAlgiersEventLocked(kv.Key, out _);
                if (scheduleDirector != null && string.Equals(kv.Key, "boss", StringComparison.OrdinalIgnoreCase) &&
                    (scheduleDirector.CurrentTimeOfDay == AlgiersTimeOfDay.SaturdayDusk ||
                     scheduleDirector.CurrentTimeOfDay == AlgiersTimeOfDay.Day11Night))
                {
                    available = false;
                }
                kv.Value.SetActive(available);
                if (kv.Key != _trackedAlgiersEventId)
                {
                    kv.Value.transform.localScale = Vector3.one;
                }
            }
        }

        private void UpdateTrackedMarkerPulse()
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar) return;
            foreach (var kv in _algiersMarkers)
            {
                if (kv.Value == null || !kv.Value.activeSelf) continue;
                if (kv.Key == _trackedAlgiersEventId)
                {
                    float pulse = 1.12f + Mathf.Sin(Time.time * 5.2f) * 0.12f;
                    kv.Value.transform.localScale = Vector3.one * pulse;
                }
                else if ((kv.Value.transform.localScale - Vector3.one).sqrMagnitude > 0.0001f)
                {
                    kv.Value.transform.localScale = Vector3.Lerp(kv.Value.transform.localScale, Vector3.one, Time.deltaTime * 10f);
                }
            }
        }

        private void ShowAlgiersStreetExplorationHint(string customLine = null)
        {
            _activeChoices = null;
            _activeSilenceDuration = 0f;
            _activeOnSilence = null;

            ui?.SetHudDayInfo(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, Engine.RemainingSlotsToday);
            if (!string.IsNullOrEmpty(customLine))
            {
                ShowFreeExploreSensoryLine(customLine, 5.5f);
            }
            else
            {
                _ephemeralInspectActive = false;
                ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
                ui?.SetFreeExplorationMode(true);
            }
        }

        public void OpenAlgiersCalendar()
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar || _algiersEventActive || _day18EndingPending || _pauseOpen) return;
            _calendarOpen = true;
            _prisonCalendarOpen = false;
            _ephemeralInspectActive = false;
            audioDirector?.PlayCalendarFlip();
            playerController?.SetControlMode(false, false);
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();
            ui?.SetFreeExplorationMode(false);

            var cards = BuildAlgiersMapCardsForCurrentDay();
            ui?.ShowCalendar(Engine, cards, false, CloseAlgiersCalendar);
        }

        public void CloseAlgiersCalendar()
        {
            if (!_calendarOpen || _prisonCalendarOpen) return;
            _calendarOpen = false;
            audioDirector?.PlayUiTick();
            ui?.HideCalendar();

            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive && !_day18EndingPending && !_pauseOpen)
            {
                playerController?.SetControlMode(true, true);
                worldInteractor?.SetEnabled(true);
                ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
                ui?.SetFreeExplorationMode(true);
            }
        }

        private bool IsAlgiersEventLocked(string id, out string reason)
        {
            reason = "";
            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(id);
            if (norm == "bus_depart" || string.Equals(id, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase))
            {
                if (!_day18BusReady)
                {
                    reason = "城郊海滩巴士要等到周日清晨（第 18 日）才会发车。";
                    return true;
                }
                return false;
            }

            if (_day18BusReady)
            {
                reason = "今天是约好去马松海滩的周日，城郊巴士正在里昂街西侧等候。";
                return true;
            }

            if (norm == "balcony") return false;

            if (Engine.CurrentDay == 3)
            {
                if (norm == "marie") return false;
                reason = "睡足十二小时后的周六清晨，先去西湾海滨浴场看看吧。";
                return true;
            }

            if (Engine.CurrentDay == 4)
            {
                reason = "星期天街区静悄悄的，不妨在二楼阳台抽烟、喝咖啡，再翻开日程本结束今日。";
                return true;
            }

            if (_completedTodayEvents.Contains(norm))
            {
                reason = "今日已来过此处。";
                return true;
            }

            if (!TryMapEventIdToNpc(norm, out NpcId npc)) return false;

            var bond = Engine.Bonds[npc];
            if (bond.IsFinalized)
            {
                reason = GetFinalizedLockReason(npc);
                return true;
            }

            if (!Engine.IsNpcAvailableOnDay(npc, Engine.CurrentDay, out string scheduleReason))
            {
                reason = scheduleReason;
                return true;
            }

            return false;
        }

        private static bool TryMapEventIdToNpc(string norm, out NpcId npc)
        {
            switch (norm)
            {
                case "marie": npc = NpcId.Marie; return true;
                case "celeste": npc = NpcId.Celeste; return true;
                case "robot": npc = NpcId.RobotWoman; return true;
                case "salamano": npc = NpcId.Salamano; return true;
                case "raymond": npc = NpcId.Raymond; return true;
                case "boss": npc = NpcId.Boss; return true;
                default: npc = NpcId.Marie; return false;
            }
        }

        private static string GetFinalizedLockReason(NpcId npc)
        {
            switch (npc)
            {
                case NpcId.Marie: return "你与玛丽的夏天已定下走向。";
                case NpcId.Salamano: return "老萨拉马诺的房门静静掩着。";
                case NpcId.Raymond: return "雷蒙今天不在台球吧里。";
                case NpcId.Celeste: return "塞莱斯特在柜台后擦拭玻璃杯，朝你点了点头。";
                case NpcId.RobotWoman: return "那张临窗餐桌此刻空着。";
                case NpcId.Boss: return "货运行办公室拉上了百叶窗。";
                default: return "此刻无人应门。";
            }
        }

        private string GetAlgiersEventShortTitle(string id)
        {
            if (string.Equals(id, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "bus_depart", StringComparison.OrdinalIgnoreCase))
            {
                return "城郊海滩巴士 · 里昂街候车湾";
            }

            switch (CamusNarrativeBank.NormalizeAlgiersEventId(id))
            {
                case "marie": return "玛丽 · 西湾浴场与影院";
                case "celeste": return "塞莱斯特 · 街角小餐馆露台";
                case "robot": return "自动人偶女人 · 临窗餐桌 / 电车站";
                case "salamano": return "老萨拉马诺 · 老城卡斯巴拱巷";
                case "raymond": return "雷蒙 · 台球吧 / 二楼走廊";
                case "boss": return "货运行老板 · 东港货运办事处";
                case "balcony": return "二楼阳台 · 翻开日程本结束今日";
                default: return id;
            }
        }

        private string ComputeDistanceLabelForEvent(string eventId)
        {
            if (playerController == null) return "";
            string key = string.Equals(eventId, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase)
                ? "bus_depart"
                : CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (_algiersEventSpots.TryGetValue(key, out var spot) && spot != null)
            {
                float d = Vector3.Distance(playerController.transform.position, spot.transform.position);
                return $"约 {d:F0}m";
            }
            return "";
        }

        private Vector2 ComputeDynamicMapPinPos(string eventId)
        {
            if (string.Equals(eventId, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(eventId, "bus_depart", StringComparison.OrdinalIgnoreCase))
            {
                return new Vector2(0.32f, 0.44f);
            }

            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (norm == "marie")
            {
                var b = Engine.Bonds[NpcId.Marie];
                bool atCinema = (b.casualHangouts == 1 || b.casualHangouts == 2) && !b.CanTriggerMilestone && !b.IsFinalized;
                return atCinema ? new Vector2(0.54f, 0.54f) : new Vector2(0.18f, 0.78f);
            }
            if (norm == "raymond")
            {
                var b = Engine.Bonds[NpcId.Raymond];
                if (b.CanTriggerMilestone) return new Vector2(0.53f, 0.40f);
                if (b.casualHangouts == 1) return new Vector2(0.39f, 0.44f);
                return new Vector2(0.64f, 0.54f);
            }
            if (norm == "robot")
            {
                var b = Engine.Bonds[NpcId.RobotWoman];
                return (b.casualHangouts == 1 && !b.IsFinalized) ? new Vector2(0.41f, 0.44f) : new Vector2(0.60f, 0.55f);
            }
            if (norm == "celeste") return new Vector2(0.58f, 0.54f);
            if (norm == "boss") return new Vector2(0.84f, 0.66f);
            if (norm == "salamano") return new Vector2(0.32f, 0.31f);
            if (norm == "balcony") return new Vector2(0.49f, 0.41f);
            return new Vector2(0.50f, 0.50f);
        }

        private List<CalendarCardSpec> BuildAlgiersMapCardsForCurrentDay()
        {
            var list = new List<CalendarCardSpec>();

            if (_day18BusReady)
            {
                list.Add(new CalendarCardSpec
                {
                    id = "bus_depart",
                    locationTitle = "【第 18 日清晨】里昂街城郊巴士 · 赴马松海滩",
                    npcTag = "主线启程 · 42°C 周日",
                    summary = "城郊海滩巴士已停在里昂街候车湾。走近巴士按 [E] 登车，开启周日的终局抉择。",
                    distanceLabel = ComputeDistanceLabelForEvent("bus_depart"),
                    customMapPinPos = ComputeDynamicMapPinPos("bus_depart"),
                    accentColor = Palette.SunGold,
                    locked = false,
                    onSelect = () => TrackAlgiersEventFromMap("bus_depart"),
                    onFastTravel = () => FastTravelToAlgiersEventFromMap("bus_depart")
                });
            }

            // 1. Marie
            var marieBond = Engine.Bonds[NpcId.Marie];
            bool marieMs = marieBond.CanTriggerMilestone;
            bool marieLocked = IsAlgiersEventLocked("marie", out string marieReason);
            list.Add(new CalendarCardSpec
            {
                id = "marie",
                locationTitle = marieMs ? "【转折】西港浴场栈桥 · 玛丽的求婚拷问" : ((marieBond.casualHangouts == 1 || marieBond.casualHangouts == 2) ? "费尔南德尔影院 · 傍晚流言与并肩" : "西港浴场浮筏 · 咸湿午后"),
                npcTag = $"玛丽 · {(marieMs ? "关键抉择" : (marieBond.casualHangouts >= 2 ? "暗流渐起" : "日常相处"))}",
                summary = marieLocked ? marieReason : (marieMs
                    ? "几次海泳之后，穿红橙条纹裙的玛丽站在西港浴场栈桥尽头直视着你，想听一句关于爱的实话。"
                    : ((marieBond.casualHangouts == 1 || marieBond.casualHangouts == 2)
                        ? "费尔南德尔影院散场后的街角闷热，玛丽走在你身侧，街坊的低语飘了过来。"
                        : "在西港木栈桥与浮筏旁游泳晒太阳，吹着地中海咸湿的午后微风。")),
                distanceLabel = ComputeDistanceLabelForEvent("marie"),
                customMapPinPos = ComputeDynamicMapPinPos("marie"),
                accentColor = Palette.MarieStripeCrimson,
                locked = marieLocked,
                onSelect = () => TrackAlgiersEventFromMap("marie"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("marie")
            });

            // 2. Celeste
            var celBond = Engine.Bonds[NpcId.Celeste];
            bool celMs = celBond.CanTriggerMilestone;
            bool celLocked = IsAlgiersEventLocked("celeste", out string celReason);
            list.Add(new CalendarCardSpec
            {
                id = "celeste",
                locationTitle = celMs ? "【转折】塞莱斯特餐馆 · 茴香酒与真挚锚点" : (celBond.casualHangouts >= 1 ? "塞莱斯特餐馆 · 冰水与街坊流言" : "塞莱斯特餐馆 · 露台热炖牛肉"),
                npcTag = $"塞莱斯特 · {(celMs ? "真挚锚点" : (celBond.casualHangouts >= 1 ? "暗流渐起" : "日常简餐"))}",
                summary = celLocked ? celReason : (celMs
                    ? "午后空荡的餐馆里，塞莱斯特解下围裙坐到你对面，倒了两杯茴香酒。"
                    : (celBond.casualHangouts >= 1
                        ? "临桌码头工正低声议论葬礼传闻，塞莱斯特端来一杯冰水。"
                        : "在塞莱斯特的油布桌前吃顿咸香炖牛肉，听海风拍打门帘。")),
                distanceLabel = ComputeDistanceLabelForEvent("celeste"),
                customMapPinPos = ComputeDynamicMapPinPos("celeste"),
                accentColor = Palette.TurquoiseSea,
                locked = celLocked,
                onSelect = () => TrackAlgiersEventFromMap("celeste"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("celeste")
            });

            // 3. Robot Woman
            var robotBond = Engine.Bonds[NpcId.RobotWoman];
            bool robotMs = robotBond.CanTriggerMilestone;
            bool robotLocked = IsAlgiersEventLocked("robot", out string robotReason);
            list.Add(new CalendarCardSpec
            {
                id = "robot",
                locationTitle = robotMs ? "【转折】餐馆临窗 · 递来的广播节目表" : (robotBond.casualHangouts == 1 ? "里昂街电车站 · 街角尾随与秩序" : "餐馆临窗卡座 · 自动人偶女人"),
                npcTag = $"自动人偶女人 · {(robotMs ? "规律同化" : (robotBond.casualHangouts == 1 ? "机械诱惑" : "静默观察"))}",
                summary = robotLocked ? robotReason : (robotMs
                    ? "戴柠檬黄圆顶礼帽的女人把一份空白时刻表推到你面前：『把每一格填满，就不会失控。』"
                    : (robotBond.casualHangouts == 1
                        ? "她如精准的子弹走出餐馆停在里昂街电车站前，你出于闲散好奇在烈日阴影里跟了过来。"
                        : "看她像上了发条般切开面包，用削尖的铅笔在广播节目单上画满小钩。")),
                distanceLabel = ComputeDistanceLabelForEvent("robot"),
                customMapPinPos = ComputeDynamicMapPinPos("robot"),
                accentColor = Palette.AccentCanary,
                locked = robotLocked,
                onSelect = () => TrackAlgiersEventFromMap("robot"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("robot")
            });

            // 4. Salamano
            var salBond = Engine.Bonds[NpcId.Salamano];
            bool salMs = salBond.CanTriggerMilestone;
            bool salLocked = IsAlgiersEventLocked("salamano", out string salReason);
            list.Add(new CalendarCardSpec
            {
                id = "salamano",
                locationTitle = salMs ? "【转折】老城煤油灯巷口 · 失狗之夜与寻狗" : (salBond.casualHangouts >= 1 ? "老城拱巷 · 药膏气味与谈起母亲" : "老城卡斯巴拱巷 · 柠檬黄狗绳"),
                npcTag = $"老萨拉马诺 · {(salMs ? "老城寻狗" : (salBond.casualHangouts >= 1 ? "暗流渐起" : "日常偶遇"))}",
                summary = salLocked ? salReason : (salMs
                    ? "那条老狗彻底走丢了。老城拱桥煤油灯下传来老人压抑的抽泣，或许可以陪他去西港找一找。"
                    : (salBond.casualHangouts >= 1
                        ? "傍晚老人坐在拱巷台阶上给老狗涂药膏，忽然压低声音提起养老院与你的母亲。"
                        : "柠檬黄狗绳绷得笔直，老人一边咒骂老狗，一边和它步调一致地挪过拱巷。")),
                distanceLabel = ComputeDistanceLabelForEvent("salamano"),
                customMapPinPos = ComputeDynamicMapPinPos("salamano"),
                accentColor = Palette.SunGold,
                locked = salLocked,
                onSelect = () => TrackAlgiersEventFromMap("salamano"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("salamano")
            });

            // 5. Raymond
            var rayBond = Engine.Bonds[NpcId.Raymond];
            bool rayMs = rayBond.CanTriggerMilestone;
            bool rayLocked = IsAlgiersEventLocked("raymond", out string rayReason);
            list.Add(new CalendarCardSpec
            {
                id = "raymond",
                locationTitle = rayMs ? "【转折】二楼走廊雷蒙房门 · 红酒血肠与代写信" : (rayBond.casualHangouts == 1 ? "里昂街电车站阴影 · 街口的注视" : "东南角台球吧 · 紫红手绷带"),
                npcTag = $"雷蒙 · {(rayMs ? "道德分水岭" : (rayBond.casualHangouts == 1 ? "暗流渐起" : "日常闲聊"))}",
                summary = rayLocked ? rayReason : (rayMs
                    ? "顺外楼梯登上公寓二楼，红酒与血肠已经摆好，雷蒙想请你替他写一封羞辱并诱骗情妇的信。"
                    : (rayBond.casualHangouts == 1
                        ? "雷蒙躲在里昂街电车站阴影里，指着马路对面抽烟的身影邀你过两天去楼上喝红酒。"
                        : "雷蒙缠着紫红手绷带靠在台球吧门廊下，邀你喝杯茴香酒。")),
                distanceLabel = ComputeDistanceLabelForEvent("raymond"),
                customMapPinPos = ComputeDynamicMapPinPos("raymond"),
                accentColor = Palette.RaymondTieCobalt,
                locked = rayLocked,
                onSelect = () => TrackAlgiersEventFromMap("raymond"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("raymond")
            });

            // 6. Boss
            var bossBond = Engine.Bonds[NpcId.Boss];
            bool bossMs = bossBond.CanTriggerMilestone;
            bool bossLocked = IsAlgiersEventLocked("boss", out string bossReason);
            list.Add(new CalendarCardSpec
            {
                id = "boss",
                locationTitle = bossMs ? "【转折】东港货运行 · 巴黎调职提议" : (bossBond.casualHangouts >= 1 ? "东港吊机码头 · 试探你的野心" : "东港货运行 · 航运提单与销假"),
                npcTag = $"货运行老板 · {(bossMs ? "世俗升迁" : (bossBond.casualHangouts >= 1 ? "职场试探" : "职场日常"))}",
                summary = bossLocked ? bossReason : (bossMs
                    ? "老板在东港货运行提起巴黎新分社的体面职位，等着你流露出年轻人应有的上进心。"
                    : (bossBond.casualHangouts >= 1
                        ? "老板站在港口吊机旁指着吞吐货物的蒸汽轮船，问你有没有往高处走的野心。"
                        : "核对四个小时航运提单，应付老板关于母亲后事的几句试探。")),
                distanceLabel = ComputeDistanceLabelForEvent("boss"),
                customMapPinPos = ComputeDynamicMapPinPos("boss"),
                accentColor = Palette.CobaltSky,
                locked = bossLocked,
                onSelect = () => TrackAlgiersEventFromMap("boss"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("boss")
            });

            // 7. Balcony (Real 2nd Floor y = 4.35m!)
            list.Add(new CalendarCardSpec
            {
                id = "balcony",
                locationTitle = "二楼实景铁艺阳台 · 抽烟独处 / 入睡",
                npcTag = "独处放空 · 随时可用",
                summary = "沿外阶登上二楼铁艺阳台，反坐椅子俯瞰里昂街红黄电车与滑稽影院，在热风里消磨这一时段。",
                distanceLabel = ComputeDistanceLabelForEvent("balcony"),
                customMapPinPos = ComputeDynamicMapPinPos("balcony"),
                accentColor = Palette.ActorCoolSlate,
                locked = false,
                onSelect = () => TrackAlgiersEventFromMap("balcony"),
                onFastTravel = () => FastTravelToAlgiersEventFromMap("balcony")
            });

            return list;
        }

        private void FastTravelToAlgiersEventFromMap(string eventId)
        {
            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (IsAlgiersEventLocked(norm, out _)) return;

            _trackedAlgiersEventId = norm;
            CloseAlgiersCalendar();

            if (_algiersEventSpots.TryGetValue(norm, out var spot) && spot != null && playerController != null)
            {
                Vector3 targetPos = spot.transform.position;
                Vector3 approachOffset;
                if (norm == "balcony")
                {
                    approachOffset = new Vector3(1.15f, 0.08f, -0.55f);
                }
                else if (norm == "bus_depart")
                {
                    approachOffset = new Vector3(0.0f, 0.08f, -2.85f);
                }
                else
                {
                    Vector3 fwd = spot.transform.forward;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    approachOffset = fwd.normalized * 1.95f + Vector3.up * 0.06f;
                }
                Vector3 dest = targetPos + approachOffset;
                Vector3 toTarget = (targetPos - dest);
                toTarget.y = 0f;
                float yaw = toTarget.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(toTarget.normalized, Vector3.up).eulerAngles.y
                    : 0f;
                playerController.TeleportTo(dest, yaw, 2f);
            }

            ShowAlgiersStreetExplorationHint(
                $"已快速抵达：{GetAlgiersEventShortTitle(norm)} — 按 [E] 立即开始互动。");
        }

        private void TrackAlgiersEventFromMap(string eventId)
        {
            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (IsAlgiersEventLocked(norm, out _)) return;

            _trackedAlgiersEventId = norm;
            CloseAlgiersCalendar();

            if (_algiersEventSpots.TryGetValue(norm, out var spot) && spot != null)
            {
                playerController?.SmoothLookAt(spot.transform.position + Vector3.up * 1.15f, 0.5f);
            }

            ShowAlgiersStreetExplorationHint(
                $"已标定目标：{GetAlgiersEventShortTitle(norm)} — 沿街道走近发光标记并按 [E] 互动。");
        }

        public void TriggerAlgiersEventById(string rawId)
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar) return;

            if (string.Equals(rawId, "belcourt_bus_depart", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(rawId, "bus_depart", StringComparison.OrdinalIgnoreCase))
            {
                TriggerBelcourtBusDeparture();
                return;
            }

            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(rawId);
            if (IsAlgiersEventLocked(norm, out string reason))
            {
                audioDirector?.PlayInteractChime();
                ShowFreeExploreSensoryLine($"【{GetAlgiersEventShortTitle(norm)}】\n{reason}", 4.5f);
                return;
            }

            _calendarOpen = false;
            _ephemeralInspectActive = false;
            ui?.HideCalendar();
            ui?.HideInteractPrompt();
            _algiersEventActive = true;
            _algiersEventSeated = false;
            if (_trackedAlgiersEventId == norm) _trackedAlgiersEventId = null;

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            // Diegetic routing for canonical Day 3 / Day 4 / Day 11 / Day 12 story beats (ZERO forced entry popups!)
            if (Engine.CurrentDay == 3)
            {
                ui?.SetFreeExplorationMode(false);
                if (norm == "marie")
                {
                    PlayForcedDay3MarieSwim();
                }
                else
                {
                    HandleBalconySleep();
                }
                return;
            }
            if (Engine.CurrentDay == 4)
            {
                ui?.SetFreeExplorationMode(false);
                PlayForcedDay4EmptySunday();
                return;
            }
            if (Engine.CurrentDay == 11 && !Engine.Day11IncidentResolved)
            {
                ui?.SetFreeExplorationMode(false);
                PlayForcedDay11Incident();
                return;
            }
            if (Engine.CurrentDay == 12 && !Engine.Day12InviteReceived)
            {
                if (norm == "boss" || norm == "raymond")
                {
                    ui?.SetFreeExplorationMode(false);
                    PlayForcedDay12BeachInvite();
                    return;
                }
                Engine.Day12InviteReceived = true;
            }

            _algiersEventStandUpPos = playerController != null ? playerController.transform.position : Vector3.zero;
            WorldInteractable spot = null;
            _algiersEventSpots.TryGetValue(norm, out spot);

            if (spot != null && norm != "balcony")
            {
                _activeSpeakerWorldPos = spot.transform.position + Vector3.up * 1.25f;
                _activeSpeakerName = GetAlgiersEventShortTitle(norm);
                _checkLookAway = true;
                BeginNpcDialoguePose(norm);
            }
            else
            {
                _checkLookAway = false;
                _activeSpeakerName = "";
            }

            // V3 Embodied Seating on Café Céleste, Robot Woman Café table, Shipping Office Desk, and 2F Balcony
            bool shouldSit = false;
            Vector3 seatEye = Vector3.zero;
            Vector3 seatLook = Vector3.zero;

            if (norm == "balcony")
            {
                shouldSit = true;
                seatEye = algiersRoot != null ? algiersRoot.TransformPoint(new Vector3(-0.35f, 5.20f, -9.15f)) : new Vector3(-0.35f, 5.20f, 410.85f);
                seatLook = algiersRoot != null ? algiersRoot.TransformPoint(new Vector3(-2.0f, 3.2f, 26.0f)) : new Vector3(-2.0f, 3.2f, 446.0f);
            }
            else if (norm == "celeste" && spot != null)
            {
                shouldSit = true;
                Vector3 fwd = spot.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.back;
                seatEye = spot.transform.position + fwd.normalized * 1.45f + Vector3.up * 1.15f;
                seatLook = spot.transform.position + Vector3.up * 1.22f;
            }
            else if (norm == "robot" && spot != null)
            {
                var robBond = Engine.Bonds[NpcId.RobotWoman];
                bool atTram = robBond.casualHangouts == 1 && !robBond.IsFinalized;
                if (!atTram)
                {
                    shouldSit = true;
                    Vector3 fwd = spot.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.back;
                    seatEye = spot.transform.position + fwd.normalized * 1.35f + Vector3.up * 1.12f;
                    seatLook = spot.transform.position + Vector3.up * 1.18f;
                }
            }
            else if (norm == "boss" && spot != null)
            {
                shouldSit = true;
                Vector3 fwd = spot.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.back;
                seatEye = spot.transform.position + fwd.normalized * 1.55f + Vector3.up * 1.15f;
                seatLook = spot.transform.position + Vector3.up * 1.24f;
            }

            Action beginDialogue = () =>
            {
                ui?.SetFreeExplorationMode(false);
                switch (norm)
                {
                    case "marie": HandleMarieActivity(); break;
                    case "celeste": HandleCelesteActivity(); break;
                    case "robot": HandleRobotWomanActivity(); break;
                    case "salamano": HandleSalamanoActivity(); break;
                    case "raymond": HandleRaymondActivity(); break;
                    case "boss": HandleBossActivity(); break;
                    default: HandleBalconySleep(); break;
                }
            };

            if (shouldSit && playerController != null)
            {
                _algiersEventSeated = true;
                playerController.SmoothSitOnSeat(seatEye, seatLook, 1.4f, beginDialogue);
            }
            else
            {
                if (spot != null && norm != "balcony")
                {
                    playerController?.SmoothLookAt(_activeSpeakerWorldPos, 0.42f);
                }
                beginDialogue();
            }
        }

        private void TriggerBelcourtBusDeparture()
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar) return;
            if (!_day18BusReady)
            {
                ShowFreeExploreSensoryLine("【里昂街 · 城郊海滩巴士】\n车窗拉着防晒布帘，司机靠在方向盘旁打盹。要等到周日清晨（第 18 日），这班车才会发往马松海滩。", 5.0f);
                return;
            }
            _ephemeralInspectActive = false;
            ui?.HideInteractPrompt();
            ui?.SetFreeExplorationMode(false);
            ResolveDay18Gate();
        }

        public void SelectCalendarActivity(string activityId)
        {
            TriggerAlgiersEventById(activityId);
        }

        // =========================================================================
        // 6 NPC MULTI-RANK SCRIPTS & CROSS-NPC ECHOES (V2.3)
        // =========================================================================

        private void HandleMarieActivity()
        {
            var bond = Engine.Bonds[NpcId.Marie];

            // Rank 2 (casualHangouts == 1, since Day 3 gave Rank 1)
            if (bond.casualHangouts <= 1)
            {
                ShowDialogueBeat(
                    "【玛丽 · 城外海滨木筏】\n你们坐巴士去了城外安静的海滩。玛丽踩着碎浪扑进水里，红橙条纹裙摆摊在礁石上晒得滚烫。她游回木筏边，水珠顺着锁骨滑下来，忽然问你：『默尔索，你平时一个人待在公寓里，都在想些什么呀？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『通常什么也不想，听楼下的电车声，看墙上的光线移动。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(1, 1, 0);
                            CompleteAlgiersEvent("marie");
                        }),
                        MakeChoice("『在想怎么把工作做好，攒点钱带你去更好的餐厅。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("marie");
                        }),
                        MakeChoice("伸手拂去她额前的湿发：『现在只觉得你肩膀被太阳晒得很暖。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(0, 2, 0);
                            CompleteAlgiersEvent("marie");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 (casualHangouts == 2, IntimateFriction with cross-NPC echoes)
            if (!bond.CanTriggerMilestone)
            {
                string echoLine;
                if (Engine.Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity)
                {
                    echoLine = "玛丽停下脚步，轻轻拉住你的手腕：『那晚楼下闹得那么凶，你真的还要和雷蒙混在一起吗？他看人的眼神让我不舒服。』";
                }
                else if (Engine.Bonds[NpcId.Boss].phase == RelationshipPhase.RegimeConformity)
                {
                    echoLine = "玛丽替你理了理浆洗硬挺的白领口：『你这几天好像总在练习怎么对人微笑，我差点认不出你了。』";
                }
                else
                {
                    echoLine = "玛丽转过身倒着走，轻快地问你：『要是别人背地里说你古怪、说你冷血，你会在意吗？』";
                }

                ShowDialogueBeat(
                    $"【玛丽 · 傍晚街角与流言】\n散场后的街面仍留着余热，杂货店老板娘盯着你们的背影窃窃私语。{echoLine}",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『他们爱怎么说就怎么说，风吹过耳朵也就散了。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(1, 1, 0);
                            CompleteAlgiersEvent("marie");
                        }),
                        MakeChoice("『我会注意分寸的，绝不让你跟着我被人指指点点。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(0, 0, 2);
                            CompleteAlgiersEvent("marie");
                        }),
                        MakeChoice("『别人怎么想无所谓，其实你也不用勉强陪我走这条街。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Marie);
                            Engine.AdjustHiddenStats(0, -1, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("marie");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 4 Milestone: Marriage & Love Questioning
            bool maskLocked = Engine.IsAuthenticMarieLockedByMask();
            var choices = new List<ChoiceSpec>();
            if (!maskLocked)
            {
                choices.Add(MakeChoice(
                    "坦诚回答：『爱这种话其实没什么意思，我想大概算不上；不过要是你愿意，我们可以结婚——和你待在一起我觉得很踏实。』",
                    false,
                    () =>
                    {
                        Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.AuthenticBond);
                        Engine.AdjustHiddenStats(2, 3, 0);
                        Engine.AddEvidence("E11_MARIE_HONEST", Engine.GetDayWeekdayLabel(), "坦言爱这种话没什么意思，但愿意和玛丽真实地在一起", "竟当面告诉未婚妻『我大概不爱你』，毫无人类温情！", "玛丽");
                        CompleteAlgiersEvent("marie");
                    }));
            }

            choices.Add(MakeChoice(
                maskLocked
                    ? "（连日圆滑演戏早已成了本能，你熟练地牵起她的手）『我当然永远爱你，玛丽。』"
                    : "违心哄骗：『别胡思乱想，我当然深深爱着你，我们会拥有体面安稳的未来。』",
                true,
                () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.FalseEngagement, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(-2, 0, 2);
                    CompleteAlgiersEvent("marie");
                }));

            choices.Add(MakeChoice(
                "冷淡推开：『结婚和换个人都无所谓，别再追问这种没有意义的问题了。』",
                false,
                () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.HeartbrokenDistance, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(1, -2, 0);
                    CompleteAlgiersEvent("marie");
                }));

            ShowDialogueBeat(
                "【转折 · 海滨黄昏 · 玛丽的拷问】\n日落把港口石阶染成浓烈的橙红，海风掀起她的裙角。玛丽突然站定直视你：『默尔索，我想问你一句实话——你到底爱不爱我？要是今天站在你面前提出结婚的是另一个女人，你是不是也会随口答应？』",
                choices,
                Engine.SensoryHeat,
                silenceSeconds: 0f,
                onSilence: null,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleCelesteActivity()
        {
            var bond = Engine.Bonds[NpcId.Celeste];

            // Rank 1
            if (bond.casualHangouts == 0)
            {
                ShowDialogueBeat(
                    "【塞莱斯特 · 油布桌与热炖肉】\n午后门帘被海风吹得轻轻拍打门框。塞莱斯特擦干手，端来一盘多盛了一勺浓汁的炖牛肉和半根脆面包，照例在围裙上蹭了蹭手：『这阵子天热，胃口还行吗？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『挺好的，今天的肉汁咸淡刚好。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(0, 1, 0);
                            Engine.AddEvidence("E07_CELESTE", Engine.GetDayWeekdayLabel(), "在塞莱斯特餐馆照常吃炖牛肉，未多谈母亲后事", "母丧之后胃口极佳，丝毫看不出悲痛！", "塞莱斯特");
                            CompleteAlgiersEvent("celeste");
                        }),
                        MakeChoice("『勉强吃得下吧，心里总归空落落的。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("celeste");
                        }),
                        MakeChoice("点点头低头掰面包，一句话也没多说", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("celeste");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 2
            if (!bond.CanTriggerMilestone)
            {
                string echo = Engine.Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity
                    ? "『小子，街上都在传你替楼上那个红领带的家伙写信设局……听老哥一句，那人沾不得。』"
                    : "『街上闲人嘴碎，一个人难不难过，哪是靠流多少眼泪算得清的？』";

                ShowDialogueBeat(
                    $"【塞莱斯特 · 冰水与街坊流言】\n临桌两个码头工低声议论着养老院葬礼的传闻。塞莱斯特故意重重把水瓶顿在他们桌上，回来顺手给你添了半杯冰水，低声嘟囔：{echo}",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『谢谢你，塞莱斯特。你一直很实在。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(1, 2, 0);
                            CompleteAlgiersEvent("celeste");
                        }),
                        MakeChoice("『我其实挺在意大家的看法，以后会更加注意的。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("celeste");
                        }),
                        MakeChoice("『随他们说吧，不过谢了，水冰得刚好。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Celeste);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("celeste");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 Milestone
            ShowDialogueBeat(
                "【转折 · 午后空荡餐馆 · 真挚锚点】\n午市散尽，吊扇慢吞吞搅动热风。塞莱斯特解下围裙坐到你对面，给你倒了一小杯茴香酒：『默尔索，认识你这么多年，我知道你从不爱说假话。只是这阵子太阳毒得很，心里有闷气别全憋着——要是哪天遇上难处，我这儿永远有张桌子留给你。』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "举杯轻轻碰了下他的玻璃杯：『好，塞莱斯特，在这里吃饭我一直觉得很自在。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Celeste, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(1, 3, 0);
                            CompleteAlgiersEvent("celeste");
                        }),
                    MakeChoice(
                        "礼貌地欠了欠身：『老板您太客气了，不过是老主顾的一点交情，账我还是照结。』",
                        true,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Celeste, RelationshipPhase.PoliteDistance, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(0, 0, 2);
                            CompleteAlgiersEvent("celeste");
                        }),
                    MakeChoice(
                        "放下没碰的酒杯站起身：『天热，我先回去午睡了。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Celeste, RelationshipPhase.PoliteDistance, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(0, -1, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("celeste");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleRobotWomanActivity()
        {
            var bond = Engine.Bonds[NpcId.RobotWoman];

            // Rank 1
            if (bond.casualHangouts == 0)
            {
                ShowDialogueBeat(
                    "【自动人偶女人 · 发条般的午餐节奏】\n她戴着一顶亮柠檬黄圆顶礼帽坐到你对面。脱外套、点餐、精准算出零钱、把肉块切成大小一致的方块——每个动作都像上了发条。等上菜的间隙，她掏出一支削得极尖的铅笔，在报纸广播节目单上“嚓嚓”画满小钩。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("默默盯着她铅笔尖移动的节奏，直到她勾完最后一行", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("robot");
                        }),
                        MakeChoice("礼貌搭话：『女士，今晚八点的交响乐听起来很不错。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("robot");
                        }),
                        MakeChoice("下意识按着她的频次切起盘子里的面包", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("robot");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 2
            if (!bond.CanTriggerMilestone)
            {
                ShowDialogueBeat(
                    "【自动人偶女人 · 街角尾随与秩序】\n她吃完便像一颗精准的子弹走出餐馆。出于纯粹的闲散好奇，你在骑楼阴影里跟着她走了三条街。在电车站台前，她突然停步回头，声音像钟表齿轮啮合：『你不累吗？把一天留给偶然和太阳，迟早会被晒化掉。』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『可太阳照在墙上，原本就没有时刻表。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(2, 0, 0);
                            CompleteAlgiersEvent("robot");
                        }),
                        MakeChoice("『……有时候确实觉得，不用做选择会轻松很多。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(-1, 0, 0, avoidanceDelta: 2);
                            CompleteAlgiersEvent("robot");
                        }),
                        MakeChoice("『失礼了女士，我只是恰好顺路。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.RobotWoman);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("robot");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 Milestone
            ShowDialogueBeat(
                "【转折 · 递来的空白广播时刻表】\n临窗的阳光白得刺眼。她没有立刻动笔，而是将一张印着精密 24 小时刻度的空白节目表和一支铅笔推过桌面：『把每一分钟都填满、勾掉，就没有葬礼，没有酷暑，也不会再有任何失控的周日。』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "把纸和铅笔轻轻推回她手边：『我宁愿被太阳晒痛眼睛，也不想活成一格一格的铅笔印。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(3, 0, 0);
                            CompleteAlgiersEvent("robot");
                        }),
                    MakeChoice(
                        "接过铅笔，在表格上工整画下第一道钩——从此不再追问任何『为什么』",
                        true,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.ClockworkAssimilation, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-3, -2, 1, avoidanceDelta: 3);
                            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
                            CompleteAlgiersEvent("robot");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleSalamanoActivity()
        {
            var bond = Engine.Bonds[NpcId.Salamano];

            // Rank 1
            if (bond.casualHangouts == 0)
            {
                ShowDialogueBeat(
                    "【老萨拉马诺 · 柠檬黄狗绳与八年步调】\n楼梯拐角光线昏暗。老萨拉马诺攥着一根醒目的柠檬黄狗绳，嘴里骂骂咧咧地咒着那条长满皮肤病的老猎犬，可他自己喘气的频率、佝偻的背影和焦躁的脚步，八年下来已经和老狗长得一模一样。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("侧身让开台阶：『天太热了，老家伙走不动了。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(1, 1, 0);
                            CompleteAlgiersEvent("salamano");
                        }),
                        MakeChoice("『您对它其实挺上心的，老邻居都看得出。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("salamano");
                        }),
                        MakeChoice("什么也不说，径直贴墙绕过去", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("salamano");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 2
            if (!bond.CanTriggerMilestone)
            {
                ShowDialogueBeat(
                    "【老萨拉马诺 · 走廊烟雾与习惯的重量】\n傍晚你在楼梯口抽烟，老萨拉马诺坐在台阶上给老狗涂药膏。老人忽然抬头看着你，声音难得放低：『听说你把令堂送去了马朗戈养老院……楼下长舌妇都在背后议论你。可我知道，人老了、穷了，待在一间屋子里说不出话，其实也没什么法子。』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『我们在家本来就没什么话可说，在养老院她倒有同龄人作伴。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(2, 1, 0);
                            CompleteAlgiersEvent("salamano");
                        }),
                        MakeChoice("『那也是迫不得已，我每天都在自责。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(0, 0, 2);
                            CompleteAlgiersEvent("salamano");
                        }),
                        MakeChoice("把烟头摁灭在鞋底，沉默着没有接话", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Salamano);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("salamano");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 Milestone (requires Day 11 lost dog event)
            bool musaLocked = Engine.IsMusaRouteLockedByRaymond();
            ShowDialogueBeat(
                "【转折 · 失狗之夜与老城港口】\n走廊灯泡发黄。老萨拉马诺的房门虚掩着，屋里没有狗叫，只有老人压抑的抽泣。见你停在门口，他胡乱抹了把脸，沙哑地问：『他们说老城港口那边收留流浪狗，可我腿脚不灵，这么晚了……』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        musaLocked
                            ? "拿上外套陪老人去老城港口找狗（但巷口青年认出你替雷蒙写了恶毒信，冷冷闭门）"
                            : "拿上外套陪老人走进海风咸涩的老城港口寻狗（石阶旁修渔网的青年穆萨提灯照路并递来凉水）",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.AuthenticBond);
                            if (!musaLocked)
                            {
                                Engine.MetMusaInOldTown = true;
                                Engine.AdjustHiddenStats(2, 3, 0);
                            }
                            else
                            {
                                Engine.AdjustHiddenStats(1, 2, 0);
                            }
                            Engine.AddEvidence("E10_SALAMANO", Engine.GetDayWeekdayLabel(), "深夜开门陪伴丢狗痛哭的老萨拉马诺去老城寻狗，并平静谈起母亲", "老人悲痛欲绝时，他却只用冷冰冰的字眼应付（检方歪曲）", "老萨拉马诺");
                            CompleteAlgiersEvent("salamano");
                        }),
                    MakeChoice(
                        "轻轻带回房门，拧灭电灯躺回凉席，把走廊的抽泣声隔在门外",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.NumbBystander, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(0, -2, 0, avoidanceDelta: 2);
                            Engine.AddEvidence("E10_SALAMANO_SLEEP", Engine.GetDayWeekdayLabel(), "听见老邻居隔门痛哭却未开门", "对孤寡老人的悲痛无动于衷，铁石心肠！", "老萨拉马诺");
                            CompleteAlgiersEvent("salamano");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleRaymondActivity()
        {
            var bond = Engine.Bonds[NpcId.Raymond];

            // Rank 1
            if (bond.casualHangouts == 0)
            {
                ShowDialogueBeat(
                    "【雷蒙 · 街角台球吧与紫红绷带】\n街角台球吧弥漫着劣质烟草和茴香酒味。雷蒙系着亮蓝领带，把缠着紫红绷带的右手磕在桌沿上，吹嘘自己在电车上和个女人兄长干了一架，又拍着你肩膀说：『老弟，我看你是个明白人，咱们算交个朋友？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『随你便，我倒无所谓。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("raymond");
                        }),
                        MakeChoice("『只是同住一栋楼的邻居，酒我喝完就走。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("raymond");
                        }),
                        MakeChoice("『当然，邻里之间本就该互相照应。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("raymond");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 2
            if (!bond.CanTriggerMilestone)
            {
                ShowDialogueBeat(
                    "【雷蒙 · 电车站阴影与血肠邀约】\n黄昏路过电车站，雷蒙把你拉到阴影里，指着马路对面几个静静抽烟的年轻人：『看见没？那个女人的哥哥一直盯着我。过两天来我屋里吃煎血肠喝红酒，我有件小事想请你帮忙。』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『那是你们之间的烂账，别把我牵扯进拳脚里。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("raymond");
                        }),
                        MakeChoice("『血肠和红酒倒不错，正好省得自己做饭。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("raymond");
                        }),
                        MakeChoice("『如果只是吃顿便饭，我很乐意捧场。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Raymond);
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("raymond");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 Milestone
            ShowDialogueBeat(
                "【转折 · 雷蒙房间 · 代写设局信】\n红酒和煎血肠冒着滚烫油气。吃饱后雷蒙擦净油手，把信纸和蘸水钢笔推过来：『你念过书，字写得漂亮。替我写封信——前头狠狠骂她一顿，后头再装作后悔哄她回来，等她进门我就当面吐她一脸唾沫。算兄弟帮个忙，写不写？』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "『没什么理由不写。』—— 执笔替雷蒙写下羞辱诱骗信",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ViolentComplicity, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-1, 0, 0, avoidanceDelta: 1);
                            Engine.AddEvidence("E08_RAYMOND_LETTER", Engine.GetDayWeekdayLabel(), "受雷蒙之托随手代写一封羞辱并诱骗情妇回来的信", "恶棍团伙的幕后军师！亲手设局引诱受害者兄长复仇，铁证如山的预谋！", "雷蒙");
                            CompleteAlgiersEvent("raymond");
                        }),
                    MakeChoice(
                        "把钢笔轻轻放回墨水瓶旁：『这是你自己的烂摊子，我不想替人写羞辱和诱骗的信。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(2, 0, 0);
                            CompleteAlgiersEvent("raymond");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleBossActivity()
        {
            var bond = Engine.Bonds[NpcId.Boss];

            // Rank 1
            if (bond.casualHangouts == 0)
            {
                ShowDialogueBeat(
                    "【货运行老板 · 航运提单与销假试探】\n办公室电扇嗡嗡作响。你核对了四个小时提单，手背沾满复写纸的蓝墨。临下班时老板推门进来，盯着你平静的面孔试探着问：『你母亲的后事……没耽误你这周的工作吧？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『没有，睡足之后一切照常。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("boss");
                        }),
                        MakeChoice("『承蒙关照，我强忍悲痛才没让工作出纰漏。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(0, 0, 2);
                            CompleteAlgiersEvent("boss");
                        }),
                        MakeChoice("『提单都在桌上，我下班了。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("boss");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 2
            if (!bond.CanTriggerMilestone)
            {
                ShowDialogueBeat(
                    "【货运行老板 · 码头窗前与野心试探】\n午休时老板罕见地叫住你，指着窗外吞吐货物的蒸汽轮船：『默尔索，你办事利落、从不抱怨。像你这个年纪，总该有点往高处走的野心吧？难道你想一辈子窝在阿尔及尔这个晒脱皮的小仓库里？』",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("『年轻时也有过，后来发现那其实没什么重要。』", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("boss");
                        }),
                        MakeChoice("『当然想！如果有机会，我愿意付出全部精力去争取。』", true, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(0, 0, 2);
                            CompleteAlgiersEvent("boss");
                        }),
                        MakeChoice("望着远处发白的海平线笑了笑，没有正面回答", false, () =>
                        {
                            Engine.RecordCasualHangout(NpcId.Boss);
                            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
                            CompleteAlgiersEvent("boss");
                        })
                    },
                    Engine.SensoryHeat);
                return;
            }

            // Rank 3 Milestone
            ShowDialogueBeat(
                "【转折 · 巴黎新分社调职提议】\n百叶窗半掩，老板靠在皮椅里敲击红木桌面：『公司决定在巴黎设立新办事处，我打算派你去常驻。这不仅薪水翻倍，更是彻底改变人生、挤进上流圈子的绝佳机会——年轻人，你不觉得兴奋吗？』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "平静婉拒：『人是不可能真正改变生活的，反正哪种生活都差不多，我在这里过得并不坏。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(2, 0, 0);
                            Engine.AddEvidence("E06_PARIS", Engine.GetDayWeekdayLabel(), "婉拒巴黎升迁，坦言哪种生活都差不多", "毫无世俗上进心与正常情感的怪胎！", "货运行老板");
                            CompleteAlgiersEvent("boss");
                        }),
                    MakeChoice(
                        "扬起热情笑容双手接过调令：『太感谢您的栽培了！我梦寐以求能去巴黎大展宏图！』",
                        true,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.RegimeConformity, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-2, 0, 3);
                            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
                            CompleteAlgiersEvent("boss");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleBalconySleep()
        {
            handsAnimator?.PlayLeisureSmokeCigarette(2.6f);
            audioDirector?.PlayCigaretteDraw();
            bool clockwork = Engine.Bonds[NpcId.RobotWoman].phase == RelationshipPhase.ClockworkAssimilation;

            ShowDialogueBeat(
                CamusNarrativeBank.GetBalconySolitudeLine(Engine.CurrentDay, clockwork),
                new List<ChoiceSpec>
                {
                    MakeChoice("把烟抽完，辨认海风里夹杂的沥青、海盐与橘皮气味", false, () =>
                    {
                        Engine.AdjustHiddenStats(1, 0, 0, avoidanceDelta: 1);
                        CompleteAlgiersEvent("balcony");
                    }),
                    MakeChoice("拉上百叶窗隔绝光线，和衣躺倒在凉席上直接睡去", false, () =>
                    {
                        Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 2);
                        CompleteAlgiersEvent("balcony");
                    })
                },
                Engine.SensoryHeat);
        }

        private void CompleteAlgiersEvent(string eventId)
        {
            // Settle look-away check on Algiers street NPC conversations too!
            if (_checkLookAway && !string.IsNullOrEmpty(_activeSpeakerName))
            {
                CheckLookAwayPenalty(Engine.GetDayWeekdayLabel(), _activeSpeakerName);
            }

            EndNpcDialoguePose();
            handsAnimator?.SetHeldItem(HeldItemMode.None);

            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (!string.IsNullOrEmpty(norm) && norm != "balcony")
            {
                _completedTodayEvents.Add(norm);
            }
            _algiersEventActive = false;
            _checkLookAway = false;
            _activeSpeakerName = "";

            if (_algiersEventSeated && playerController != null)
            {
                _algiersEventSeated = false;
                ui?.ShowSubtitleBeat("", null, Engine.SensoryHeat);
                ui?.SetFreeExplorationMode(true);
                playerController.SmoothStandUp(_algiersEventStandUpPos, 1.2f, ConsumeSlotAndContinue);
            }
            else
            {
                _algiersEventSeated = false;
                ConsumeSlotAndContinue();
            }
        }

        private void ConsumeSlotAndContinue()
        {
            bool moreSlotsToday = Engine.SpendSlot();
            if (!moreSlotsToday)
            {
                if (Engine.CurrentDay >= 17)
                {
                    // V3 Day 18 Morning: remain in Belcourt in Free Exploration Mode and enable Colonial Bus departure!
                    Engine.AdvanceToNextDay(1); // Day 18 Decision Sunday
                    BeginCurrentAlgiersDay();
                    return;
                }

                // Day-by-day 18-day canonical progression (zero skipped days!)
                Engine.AdvanceToNextDay(1);
                BeginCurrentAlgiersDay();
                return;
            }

            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
            audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, 0f, false);
            EnterAlgiersFreeExploration();
        }

        private void ResolveDay18Gate()
        {
            EndingId earlyRoute = Engine.EvaluatePreBeachRoute();
            if (earlyRoute != EndingId.None)
            {
                _day18EndingPending = true;
                _calendarOpen = false;
                _algiersEventActive = true;
                playerController?.SetControlMode(false, true);
                worldInteractor?.SetEnabled(false);
                handsAnimator?.SetHeldItem(HeldItemMode.None);

                if (earlyRoute == EndingId.DarkSea_2)
                {
                    vertigoDirector?.SetVertigoTarget(0.92f);
                    ordealController?.SetOrdealState(true, 0.30f, 0.85f, 0.08f, 1.5f);
                    audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
                    audioDirector?.SetPhysiologicalState(0.82f, 0.90f, false);
                    ShowDialogueBeat(
                        "【崩溃绝望线 · 坠入暗海】\n所有的虚饰、寒暄与体面都在这场酷暑里剥落得一干二净。你看清了一切，却在这座海滨小城里听不见任何一个喊你名字的声音。周日尚未天亮，你独自走下港口湿冷的石阶，平静地步入深蓝无声的水面。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("走向静默的夜潮（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.DarkSea_2))
                        },
                        0.90f,
                        presentation: ChoicePresentation.TornPaper);
                }
                else if (earlyRoute == EndingId.GreyParis_1B)
                {
                    vertigoDirector?.SetPassiveDesaturation(0.95f);
                    audioDirector?.SetPhysiologicalState(0.20f, 0.10f, false);
                    ShowDialogueBeat(
                        "【平庸麻木线 · 阴冷巴黎的发条人】\n轮船在晨雾里拉响长笛。你穿着浆洗挺括的新西装站在甲板上，对着岸边鼓掌的同事露出早已练熟的体面微笑。马松的海滩、四十二度的烈日和阿尔及尔咸涩的风，在舷窗外迅速褪成均匀的铅灰。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("收好船票，走进头等舱（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.GreyParis_1B))
                        },
                        0.20f,
                        presentation: ChoicePresentation.TornPaper);
                }
                else
                {
                    vertigoDirector?.SetPassiveDesaturation(1.0f);
                    audioDirector?.SetPhysiologicalState(0.18f, 0.08f, false);
                    ShowDialogueBeat(
                        "【平庸麻木线 · 永恒的周日】\n阿尔及尔的珊瑚墙与深蓝海面褪尽了颜色。星期天早上，你没有去任何海滩，只是坐在阳台木椅上，用削得极尖的铅笔在广播节目表上工整画满小钩。你不再觉得热，也不再记得太阳照在眼睛上的重量。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("翻开下周的节目表（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.EternalSunday_1A))
                        },
                        0.15f,
                        presentation: ChoicePresentation.TornPaper);
                }
                return;
            }

            StartBeachStage();
        }

        // =========================================================================
        // STAGE 3: DAY 18 · 42°C BLINDING BEACH — HOLD GUNSHOT vs 25s TAP QTE EASTER EGG
        // =========================================================================

        private void StartBeachStage()
        {
            CurrentStage = GameStage.BeachClimax;
            _beachConfrontationStarted = false;
            _beachResolved = false;
            _catharsisActive = false;
            Engine.InspectedBeachSpringForSecret = false;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            SetZoneActive(vigil: false, algiers: false, beach: true, court: false, prison: false);
            ApplyZoneAtmosphere(GameStage.BeachClimax);
            if (beachSkyMaterial != null) RenderSettings.skybox = beachSkyMaterial;
            else if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.84f, 0.42f);
                mainDirectionalLight.intensity = 1.85f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
            }

            Vector3 verandaSpawn = beachPlayerSpawn != null
                ? beachPlayerSpawn.position
                : (beachRoot != null ? beachRoot.TransformPoint(new Vector3(0.0f, 1.21f, -2.60f)) : new Vector3(0.0f, 1.21f, 897.40f));
            float verandaYaw = beachPlayerSpawn != null ? beachPlayerSpawn.eulerAngles.y : 24f;
            playerController?.TeleportTo(verandaSpawn, verandaYaw, 2f);

            _beachSpringAnchor = FindInteractableTransform(beachRoot, "beach_spring");

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 1.0f, 0.12f, 0.018f, 1.0f);
            vertigoDirector?.SetBaseFov(62f);
            vertigoDirector?.SetVertigoImmediate(0.05f, 0.0f);

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0.04f);

            audioDirector?.SetZoneAmbience(AudioZone.Beach);
            audioDirector?.SetPhysiologicalState(0.35f, 0.08f, false);

            // V3 Free Exploration Default on Masson's shaded sea-facing veranda (ZERO forced confrontation popup!)
            ui?.ShowSubtitleBeat("", null, 0.35f);
            ui?.SetFreeExplorationMode(true);
            ui?.ShowDayTransition("六月第 18 日 · 周日 · 马松海滩", 42, "面海木屋的遮阳篷下还有一丝海风。走下木阶，沿弧形海滩走向东端赤红礁石。");
        }

        private void PresentBeachConfrontation(bool fromSpringInspection)
        {
            _beachConfrontationStarted = true;
            _ephemeralInspectActive = false;
            ui?.SetFreeExplorationMode(false);
            handsAnimator?.SetHeldItem(HeldItemMode.Revolver);

            Transform musaTf = FindChildTransformByName(beachRoot, "Beach_Musa");
            if (musaTf != null)
            {
                playerController?.SmoothLookAt(musaTf.position + Vector3.up * 1.45f, 0.55f);
            }

            bool canSecretQte = Engine.CanReachTrueEndingOnBeach();
            var choices = new List<ChoiceSpec>();

            // Easter-Egg True Ending is NEVER telegraphed upfront.
            // Only after the player satisfies all hardcore prerequisites AND walks up to inspect the spring [E]
            // does the hidden 25-second rapid-tap QTE arm!
            if (fromSpringInspection && canSecretQte)
            {
                Engine.InspectedBeachSpringForSecret = true;
                choices.Add(MakeChoice(
                    "扛不住眩晕与刀芒——扣下第一枪，停顿片刻后再补四枪",
                    false,
                    TriggerBeachGunshotAndArrest));

                ArmSecretBeachTapQte();

                ShowDialogueBeat(
                    "【42°C 海滩泉眼 · 煤油灯下的记忆】\n滚烫的空气压得胸口发紧，手指贴在发烫的左轮扳机上剧烈打颤。可就在白光即将吞没视线的一瞬，老城港口那盏摇晃的煤油灯从记忆深处浮了上来——阴影里那个眼神戒备的年轻人，正是那晚替老萨拉马诺照亮石阶的穆萨。\n（连续敲击 [空格键] 压住发颤的手指，对抗 42°C 热浪；停下来或按 [1] 将扣下扳机）",
                    choices,
                    0.98f,
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            choices.Add(MakeChoice(
                "汗水灌进双眼，白金刀芒刺来——沉重扣下第一枪，接着又补了四枪",
                false,
                TriggerBeachGunshotAndArrest));

            ArmHoldAction("[长按 空格键] 酷暑眩晕中压下沉重的左轮扳机", TriggerBeachGunshotAndArrest);

            string lead;
            if (fromSpringInspection)
            {
                lead = "【42°C 海滩泉眼 · 刀锋反光】\n你已经走到赤红礁石阴影边缘。滚烫的空气顶着胸口，手里的左轮发烫，刀刃白芒直刺瞳孔。";
            }
            else if (canSecretQte)
            {
                // Subtle non-spoilery hint only when all ultra-hardcore conditions are met
                lead = "【42°C 赤红礁石泉眼 · 阴影中的目光】\n阴影里那名青年猛然抽出折刀，四十二度的白光在刀刃上炸成一根长针……可那道戒备的目光，似乎在哪盏煤油灯下见过。（按 [E] 细看泉眼与青年，或长按 [空格键] 扣下扳机）";
            }
            else
            {
                lead = "【42°C 赤红礁石泉眼 · 白金刀芒】\n你终于走到赤红礁石后的阴影边缘。青年抽出折刀，四十二度的烈日瞬间在刀锋上炸成刺进瞳孔的白刃。";
            }

            ShowDialogueBeat(lead, choices, 0.98f, presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerBeachTrueEnding()
        {
            if (_beachResolved) return;
            _beachResolved = true;
            _catharsisActive = true;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            ordealController?.TriggerCatharsisBreak();
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(0f);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0f);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            ShowDialogueBeat(
                "【不可战胜的夏天 · 其一 · 礁石下的清风】\n随着手臂缓缓垂下，紧绷了整整二十五秒的沉重阻尼轰然散去。刺目的白光退回它原本的颜色——海面重新亮起纯粹的钴蓝与松石绿。穆萨愣了一下，看清你的脸后，紧攥折刀的手松开了半寸。你朝礁石后滴落的泉水点了点头，把左轮塞回口袋，转身踩着发烫的沙地往回走。",
                new List<ChoiceSpec>
                {
                    MakeChoice("沿着海风走回马松木屋与阿尔及尔", false, TriggerBeachTrueEndingAct2)
                },
                0.05f,
                presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerBeachTrueEndingAct2()
        {
            playerController?.SmoothTiltToSky(-38f, 2.8f);

            ShowDialogueBeat(
                "【不可战胜的夏天 · 其二 · 归返盛夏人群】\n走回木屋时，玛丽赤着脚站在阴凉处张望，见你走来便笑着跑过来挽住你的胳膊。傍晚回到阿尔及尔，红黄电车叮当驶过街角；楼梯口的老萨拉马诺搬了张矮凳乘凉，朝你抬了抬手；塞莱斯特餐馆亮起暖黄灯光，飘出炖肉与茴香酒的香气。\n荒诞与酷暑或许明天还会再来，但在盛夏最灼热的深处，你终于亲手触碰到了那个不可战胜的夏天。",
                new List<ChoiceSpec>
                {
                    MakeChoice("迎着海风走回阿尔及尔（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.InvincibleSummer_4))
                },
                0.0f,
                presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerBeachGunshotAndArrest()
        {
            if (_beachResolved) return;
            _beachResolved = true;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            Engine.AddEvidence(
                "E12_BEACH_SHOTS",
                "六月第18日 42°C 海滩",
                "在刺眼眩晕中扣下第一枪，停顿片刻后向倒下的躯体连补四枪",
                "如同在不幸之门上接连叩响的四声重击——冷血蓄意的补枪！",
                "法医与检察官");

            if (_beachShotsRoutine != null) StopCoroutine(_beachShotsRoutine);
            _beachShotsRoutine = StartCoroutine(RunBeachFiveShotSequence());
        }

        private IEnumerator RunBeachFiveShotSequence()
        {
            ui?.SetFreeExplorationMode(false);
            ui?.ShowSubtitleBeat("", null, 0.98f);

            // V3 Extended 5-Shot Sequence (~5.5s total):
            // Shot 1 decisive impact + brief freeze-frame -> 1.65s dead silence -> 4 heavy follow-up shots at 0.65s intervals!
            audioDirector?.PlayTriggerClick();
            audioDirector?.PlayGunshotEcho();
            handsAnimator?.SetHeldItem(HeldItemMode.Revolver);
            handsAnimator?.TriggerRecoil(1.30f);
            handsAnimator?.TriggerMuzzleFlash(0.085f);
            handsAnimator?.SetTremor(0.95f);
            playerController?.TriggerCameraPunch(
                new Vector3(0f, -0.024f, -0.09f),
                new Vector3(-6.0f, 0.85f, 2.0f),
                0.038f,
                0.30f);

            ActorPoseInitializer musaPose = FindActorPoseByName(beachRoot, "Beach_Musa");
            if (musaPose != null)
            {
                musaPose.PlayState("Musa_Collapse", 0.06f);
                musaPose.TriggerImpulse(ActorImpulse.RecoilStagger, 1.35f);
            }

            // Crisp Shot 1 freeze-frame hitstop
            yield return new WaitForSeconds(0.12f);

            // 1.65s heavy Camusian dead silence between Shot 1 and the 4 knocks on the door of unhappiness
            audioDirector?.SetPhysiologicalState(0.22f, 0.15f, false);
            handsAnimator?.SetTremor(0.30f);
            yield return new WaitForSeconds(1.65f);

            // 4 heavy follow-up shots at 0.65s intervals (4 * 0.65s = 2.60s)
            audioDirector?.SetPhysiologicalState(0.92f, 0.88f, false);
            for (int shot = 0; shot < 4; shot++)
            {
                audioDirector?.PlayGunshotEcho();
                handsAnimator?.TriggerRecoil(1.05f);
                handsAnimator?.TriggerMuzzleFlash(0.075f);
                handsAnimator?.SetTremor(0.85f);
                float yawKick = (shot % 2 == 0) ? 0.75f : -0.75f;
                float rollKick = (shot % 2 == 0) ? 1.65f : -1.65f;
                playerController?.TriggerCameraPunch(
                    new Vector3(0f, -0.018f, -0.07f),
                    new Vector3(-4.6f, yawKick, rollKick),
                    0.028f,
                    0.24f);
                yield return new WaitForSeconds(0.65f);
            }

            // Lingering aftermath silence before reflection (~5.47s total)
            yield return new WaitForSeconds(1.10f);

            _beachShotsRoutine = null;

            ShowDialogueBeat(
                "【五声枪响】\n扳机松动了。清脆而震耳的爆裂声撕开正午的寂静。一切都结束了。你抖掉汗水和阳光，知道自己打破了这片海滩上非同寻常的寂静。于是你又对着一动不动的躯体连开了四枪——仿佛在不幸之门上接连叩响了四下短促的重击。",
                new List<ChoiceSpec>
                {
                    MakeChoice("步入十一个月的铁窗与重罪法庭", false, StartPrisonCollapseAndTrial)
                },
                0.92f,
                presentation: ChoicePresentation.TornPaper);
        }

        // =========================================================================
        // STAGE 4: COLLAPSED PRISON CALENDAR -> MARIONETTE COURTROOM (WITH WITNESS BEAT)
        // =========================================================================

        private void StartPrisonCollapseAndTrial()
        {
            CurrentStage = GameStage.PrisonCollapseAndTrial;
            _courtPhase = CourtPhase.PreTrialObservation;
            _trialStep = 0;
            Engine.EnterPrisonCollapse(11);
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            SetZoneActive(vigil: false, algiers: false, beach: false, court: true, prison: false);
            ApplyZoneAtmosphere(GameStage.PrisonCollapseAndTrial);
            scheduleDirector?.ConfigureCourtroomWitnesses(courtRoot, Engine, 0);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.85f, 0.56f);
                mainDirectionalLight.intensity = 1.45f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(46f, -52f, 0f);
            }

            Vector3 spawnPos = courtPlayerSpawn != null
                ? courtPlayerSpawn.position
                : (courtRoot != null ? courtRoot.TransformPoint(new Vector3(0.0f, 0.06f, 0.25f)) : new Vector3(0.0f, 0.06f, 1300.25f));
            float spawnYaw = courtPlayerSpawn != null ? courtPlayerSpawn.eulerAngles.y : 0f;
            playerController?.TeleportTo(spawnPos, spawnYaw, 4f);

            // V3 Act 4 Pre-Trial Observation: spawn in open rear of Defendant Dock in quiet Free Exploration Mode!
            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.72f, 0.30f, 0.025f, 1.25f);
            vertigoDirector?.SetBaseFov(62f);
            vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0.06f);

            audioDirector?.SetZoneAmbience(AudioZone.Courtroom);
            audioDirector?.SetPhysiologicalState(0.32f, 0.16f, false);

            marionetteStage?.SetPlayerMarionetteMode(false);
            marionetteStage?.SetTheaterActive(false, 1.0f);

            ui?.ShowSubtitleBeat("", null, 0.32f);
            ui?.SetFreeExplorationMode(true);
            ui?.ShowDayTransition("铁窗第 11 个月 · 法国重罪法庭", 38, "开庭前的片刻寂静。低头看双手、回望旁听席，或走上前双手扶上红木被告栏。");
        }

        private void TriggerCourtDockGrip()
        {
            if (CurrentStage != GameStage.PrisonCollapseAndTrial) return;
            if (_courtPhase != CourtPhase.PreTrialObservation) return;

            _courtPhase = CourtPhase.GrippingDock;
            _ephemeralInspectActive = false;
            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();

            Vector3 dockEye = courtRoot != null
                ? courtRoot.TransformPoint(new Vector3(0.0f, 1.64f, 1.60f))
                : new Vector3(0.0f, 1.64f, 1301.60f);
            Vector3 judgeLook = courtRoot != null
                ? courtRoot.TransformPoint(new Vector3(0.0f, 1.65f, 11.40f))
                : new Vector3(0.0f, 1.65f, 1311.40f);

            handsAnimator?.PlayGripDockTransition(1.2f);
            ordealController?.SetOrdealState(true, 0.40f, 0.70f, 0.04f, 1.25f);

            if (playerController != null)
            {
                playerController.SmoothApproachAndHold(dockEye, judgeLook, 1.2f, BeginCourtroomTrialAfterDockGrip);
            }
            else
            {
                BeginCourtroomTrialAfterDockGrip();
            }
        }

        private void BeginCourtroomTrialAfterDockGrip()
        {
            _courtPhase = CourtPhase.TrialActive;
            _prisonCalendarOpen = false;
            _calendarOpen = false;

            EnsureJudicialPuppetsRegistered();

            audioDirector?.PlayGavelStrike();
            audioDirector?.PlayPuppetSnap();
            ui?.SetFreeExplorationMode(false);
            worldInteractor?.SetEnabled(true);

            _trialStep = 1;
            AdvanceTrialBeat();
        }

        /// <summary>
        /// Defensive V3 registration pass: ensures judicial officials & 12 jurors (and NEVER gallery friends/witnesses)
        /// are registered via MarionetteCourtStage.RegisterJudicialPuppet (strictly strings-only, zero cross-paddles).
        /// </summary>
        private void EnsureJudicialPuppetsRegistered()
        {
            if (marionetteStage == null || courtRoot == null) return;
            var all = courtRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null || t == courtRoot) continue;
                string n = t.name;
                bool isJudicialActor =
                    n.StartsWith("Court_Judge", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("Court_Assessor", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("Court_Clerk", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("Court_Prosecutor", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("Court_Juror", StringComparison.OrdinalIgnoreCase);

                if (isJudicialActor)
                {
                    marionetteStage.RegisterJudicialPuppet(t);
                }
            }
        }

        private void AdvanceTrialBeat()
        {
            if (_trialStep == 0)
            {
                TriggerCourtDockGrip();
                return;
            }

            if (_trialStep == 1)
            {
                marionetteStage?.SetTheaterActive(true, 1.0f);
                marionetteStage?.TriggerGavelPuppetYank(1.1f);
                TriggerCourtProsecutorSlam(1.15f);
                playerController?.TriggerCameraPunch(new Vector3(0f, -0.02f, -0.04f), new Vector3(-3.0f, 0.5f, 1.2f), 0.024f, 0.26f);
                vertigoDirector?.SetVertigoTarget(0.82f);
                audioDirector?.SetPhysiologicalState(0.76f, 0.72f, false);
                audioDirector?.PlayPuppetSnap();
                handsAnimator?.SetTremor(0.32f);

                string dynamicIndictment = Engine.BuildDynamicProsecutorIndictment();

                var choices = new List<ChoiceSpec>
                {
                    MakeChoice(
                        "诚实回答：『是因为太阳……太阳实在太刺眼了。』",
                        false,
                        () =>
                        {
                            Engine.BlamedTheSunInCourt = true;
                            audioDirector?.PlayGavelStrike();
                            _trialStep = 2;
                            AdvanceTrialBeat();
                        }),
                    MakeChoice(
                        "屈服演戏：扑在被告栏前痛哭流涕，高喊自己罪孽深重！",
                        true,
                        () =>
                        {
                            Engine.WeptForJudge = true;
                            audioDirector?.PlayPuppetSnap();
                            marionetteStage?.SetPlayerMarionetteMode(true);
                            FinishWithEnding(EndingId.MarionetteMask_3C);
                        }),
                    MakeChoice(
                        "什么也不替自己辩解，在满场寂静中保持沉默",
                        false,
                        () =>
                        {
                            Engine.RecordSilence("第二部 庭审", "面对动机盘问保持了彻底沉默", "狂妄拒绝为自己辩护的铁石心肠", "猩红绶带检察官");
                            audioDirector?.PlayGavelStrike();
                            _trialStep = 2;
                            AdvanceTrialBeat();
                        })
                };

                ShowDialogueBeat(
                    $"【法国重罪法庭 · 猩红绶带检察官】\n银白提线从穹顶暗影垂落，猛然扯起检察官的手臂：『诸位陪审员！此人{dynamicIndictment}』",
                    choices,
                    0.85f,
                    silenceSeconds: 0f,
                    onSilence: null,
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            // Beat 2: Dynamic Witness Testimony Beat
            if (_trialStep == 2)
            {
                scheduleDirector?.ConfigureCourtroomWitnesses(courtRoot, Engine, 2);
                int witnessCount = Engine.CountAuthenticWitnesses();
                string witnessProse;
                if (witnessCount >= 3)
                {
                    marionetteStage?.SetTheaterActive(true, 0.85f);
                    handsAnimator?.SetTremor(0.14f);
                    witnessProse = "【证人席 · 三道真实的证言】\n证人席没有沦为检方的独角戏。塞莱斯特穿着洗得发白的旧西装涨红着脸喊道：『老爷们，这不过是一场倒霉透顶的不幸！默尔索是个实在人，是我的朋友！』紧接着玛丽忍着眼泪讲起你们在海滨栈道的寻常日子；最后，连一向佝偻的老萨拉马诺也拄着拐杖挪上台：『他丢了母亲，我也丢了狗——他不是什么怪物，是个懂人情的好邻居。』\n穹顶之上，几根紧绷的银白提线第一次发出了细微的颤音，陪审团里两道身影微微偏头低语起来。";
                }
                else if (witnessCount >= 1)
                {
                    var parts = new List<string>();
                    if (Engine.Bonds[NpcId.Celeste].phase == RelationshipPhase.AuthenticBond)
                        parts.Add("塞莱斯特穿着洗得发白的旧西装涨红着脸对陪审团喊道：『这不过是一场倒霉透顶的不幸！默尔索是我的朋友！』");
                    if (Engine.Bonds[NpcId.Marie].phase == RelationshipPhase.AuthenticBond)
                        parts.Add("玛丽攥着裙角想替你说明那天的海泳与电影只是寻常的夏天，却在满场提线木偶的窃笑声中无力地捂住脸。");
                    if (Engine.Bonds[NpcId.Salamano].phase == RelationshipPhase.AuthenticBond)
                        parts.Add("老萨拉马诺扶着证人席木栏沙哑地替你辩白，说你并不是街坊口中冷血的怪人。");
                    witnessProse = "【证人席 · 喧嚣中的微弱真声】\n" + string.Join("\n", parts) + "\n提线检察官粗暴打断了证词，但在满场喧嚣里，你掌心的颤抖平复了一瞬。";
                }
                else
                {
                    witnessProse = "【证人席 · 整齐划一的控诉】\n证人席上轮番走过养老院看门人、货运行老板与神色慌张的雷蒙，每一句零碎的证词都被精准剪裁成铁证。陪审团的头颅随着银白提线整齐地一同点下。";
                }

                ShowDialogueBeat(
                    witnessProse,
                    new List<ChoiceSpec>
                    {
                        MakeChoice("听取终审判决", false, () =>
                        {
                            _trialStep = 3;
                            AdvanceTrialBeat();
                        })
                    },
                    0.75f);
                return;
            }

            if (_trialStep == 3)
            {
                scheduleDirector?.ConfigureCourtroomWitnesses(courtRoot, Engine, 3);
                audioDirector?.PlayGavelStrike();
                audioDirector?.PlayPuppetSnap();
                marionetteStage?.SetTheaterActive(true, 1.15f);
                marionetteStage?.TriggerGavelPuppetYank(1.15f);
                TriggerCourtProsecutorSlam(1.15f);
                playerController?.TriggerCameraPunch(new Vector3(0f, -0.028f, -0.05f), new Vector3(-3.6f, -0.6f, 1.6f), 0.028f, 0.30f);
                vertigoDirector?.SetVertigoTarget(0.92f);

                int witnessCount = Engine.CountAuthenticWitnesses();
                string reaction;
                if (witnessCount >= 3)
                {
                    reaction = "法官木槌落下，一审仍宣判死刑，但书记官紧皱着眉记录下了三位证人关于『并无冷血预谋、系酷暑失控』的联名申诉附议。";
                }
                else if (Engine.BlamedTheSunInCourt)
                {
                    reaction = "旁听席爆发出整齐而刺耳的干笑。法官木槌落下，以法兰西人民的名义宣判在公共广场执行断头台死刑。";
                }
                else
                {
                    reaction = "你的沉默让检察官更加振奋。法官提线微微一顿，木槌敲响，宣判死刑成立。";
                }

                ShowDialogueBeat(
                    $"【终审判决】\n{reaction} 暑气里，提线木偶们纷纷退场，法警把你带回海边的石砌死囚牢房。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("步入夜色笼罩的死囚牢房", false, StartPrisonCellChaplainStage)
                    },
                    0.65f,
                    presentation: ChoicePresentation.TornPaper);
            }
        }

        // =========================================================================
        // STAGE 5: ZONE_PRISONCELL — STARRY NIGHT, CHAPLAIN CATHARSIS & ENDING 3D SKY TILT
        // =========================================================================

        private void StartPrisonCellChaplainStage()
        {
            CurrentStage = GameStage.PrisonCellChaplain;
            _prisonPhase = PrisonPhase.Solitude;
            _chaplainResolved = false;
            _catharsisActive = false;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();
            endingCinematicDirector?.RestoreDefaultStaging();

            bool hasPrisonZone = prisonRoot != null;
            SetZoneActive(vigil: false, algiers: false, beach: false, court: !hasPrisonZone, prison: hasPrisonZone);
            ApplyZoneAtmosphere(GameStage.PrisonCellChaplain);

            // V3 Act 5 Starry Solitude: Prison_Chaplain is initially hidden until player triggers prison_door_footsteps!
            Transform chaplainTf = FindChildTransformByName(prisonRoot, "Prison_Chaplain");
            if (chaplainTf != null)
            {
                chaplainTf.gameObject.SetActive(false);
            }

            if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(0.55f, 0.72f, 1.0f);
                mainDirectionalLight.intensity = 0.70f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            }

            if (hasPrisonZone)
            {
                Vector3 prisonPos = prisonPlayerSpawn != null
                    ? prisonPlayerSpawn.position
                    : prisonRoot.TransformPoint(new Vector3(-0.30f, 0.06f, -1.65f));
                float prisonYaw = prisonPlayerSpawn != null ? prisonPlayerSpawn.eulerAngles.y : 6f;
                playerController?.TeleportTo(prisonPos, prisonYaw, -4f);
            }

            marionetteStage?.SetPlayerMarionetteMode(false);
            marionetteStage?.SetTheaterActive(false);
            playerController?.SetControlMode(hasPrisonZone, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.80f, 0.24f, 0.02f, 1.25f);
            vertigoDirector?.SetBaseFov(60f);
            vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0.05f);

            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.20f, 0.10f, false);

            // V3 Free Exploration Default: quiet starry solitude (ZERO forced Chaplain popup!)
            ui?.ShowSubtitleBeat("", null, 0.20f);
            ui?.SetFreeExplorationMode(true);
            ui?.ShowDayTransition("死囚牢房 · 黎明前", 24, "高窗外星海寂静。可躺上铁床、翻读旧报，或走向拱形铁门回应走廊脚步声。");
        }

        private void TriggerPrisonDoorFootsteps()
        {
            if (CurrentStage != GameStage.PrisonCellChaplain) return;
            if (_prisonPhase != PrisonPhase.Solitude || _chaplainResolved) return;

            _prisonPhase = PrisonPhase.ChaplainConfrontation;
            _ephemeralInspectActive = false;
            ui?.HideInteractPrompt();
            ui?.SetFreeExplorationMode(false);

            Transform chaplainTf = FindChildTransformByName(prisonRoot, "Prison_Chaplain");
            if (chaplainTf != null)
            {
                // Manifest §1.6 / §3.5: reveal Prison_Chaplain at local (+0.55, 0.0, +1.15) = world (+0.55, 0.0, 1651.15)
                chaplainTf.localPosition = new Vector3(0.55f, 0.0f, 1.15f);
                chaplainTf.localRotation = Quaternion.Euler(0f, -162f, 0f);
                chaplainTf.gameObject.SetActive(true);
                var chaplainPose = chaplainTf.GetComponentInChildren<ActorPoseInitializer>(true);
                chaplainPose?.PlayState("Talk_Restrained", 0.25f);
                playerController?.SmoothLookAt(chaplainTf.position + Vector3.up * 1.45f, 0.65f);
            }

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);
            ordealController?.SetOrdealState(true, 0.58f, 0.42f, 0.03f, 1.25f);
            vertigoDirector?.SetVertigoTarget(0.38f);
            handsAnimator?.SetTremor(0.24f);
            audioDirector?.SetPhysiologicalState(0.45f, 0.42f, false);

            ArmHoldAction("[长按 空格键] 冲破最后一层虚妄——向神父倾泻唯一的爆发", TriggerChaplainCatharsisBurst);

            var choices = new List<ChoiceSpec>
            {
                MakeChoice(
                    "【唯一爆发】揪住神父领口怒吼！挣脱一切虚妄，倾泻积攒了一夏的滞重",
                    false,
                    TriggerChaplainCatharsisBurst),
                MakeChoice(
                    "屈服跪下：对着十字架流泪忏悔，乞求来世的宽恕",
                    true,
                    () =>
                    {
                        _chaplainResolved = true;
                        DisarmHoldAction();
                        Engine.WeptForJudge = true;
                        audioDirector?.PlayPuppetSnap();
                        marionetteStage?.SetPlayerMarionetteMode(true);
                        FinishWithEnding(EndingId.MarionetteMask_3C);
                    }),
                MakeChoice(
                    "不再争辩，沉默转身面向石墙等待黎明脚步声",
                    false,
                    () =>
                    {
                        _chaplainResolved = true;
                        DisarmHoldAction();
                        Engine.BurstAtChaplain = false;
                        EndingId resolved = Engine.EvaluateTrialEnding();
                        if (resolved == EndingId.MarionetteMask_3C)
                        {
                            audioDirector?.PlayPuppetSnap();
                            marionetteStage?.SetPlayerMarionetteMode(true);
                        }
                        vertigoDirector?.SetVertigoTarget(0f);
                        FinishWithEnding(resolved);
                    })
            };

            ShowDialogueBeat(
                "【死囚牢房 · 黎明前的神父】\n铁门吱呀推开，神父走进月光里。他的声音温软却步步紧逼，执意要你在石墙缝里看见神明的面孔、祈求并不存在的来生。压抑了整整一夏的滞重与荒诞在胸口绷到了极限……（长按 [空格键] 爆发，或直接抉择）",
                choices,
                0.55f,
                presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerCourtProsecutorSlam(float intensity)
        {
            ActorPoseInitializer pose = FindActorPoseByName(courtRoot, "Court_Prosecutor");
            pose?.TriggerImpulse(ActorImpulse.SlamLectern, intensity);
        }

        private void TriggerChaplainCatharsisBurst()
        {
            if (_chaplainResolved) return;
            _chaplainResolved = true;
            DisarmHoldAction();

            Engine.BurstAtChaplain = true;

            // Physical two-hand collar surge + heavy camera lunge + Chaplain recoil stagger!
            handsAnimator?.TriggerTwoHandSurge(0.60f);
            playerController?.TriggerCameraPunch(
                new Vector3(0f, 0.01f, 0.09f),
                new Vector3(-3.8f, 0f, 1.6f),
                0.03f,
                0.34f);

            ActorPoseInitializer chaplainPose = FindActorPoseByName(prisonRoot, "Prison_Chaplain");
            if (chaplainPose != null)
            {
                chaplainPose.PlayState("Chaplain_Recoil_Stagger", 0.08f);
                chaplainPose.TriggerImpulse(ActorImpulse.RecoilStagger, 1.25f);
            }
            EndingId resolved = Engine.EvaluateTrialEnding();

            // High-Mask Reversal (Mask >= 6): tries to scream, but conditioned politeness & silver strings pull player back into Ending 3C!
            if (resolved == EndingId.MarionetteMask_3C)
            {
                audioDirector?.PlayPuppetSnap();
                marionetteStage?.SetPlayerMarionetteMode(true);
                vertigoDirector?.SetVertigoTarget(0.88f);
                handsAnimator?.SetTremor(0.65f);

                ShowDialogueBeat(
                    "【提线回拉 · 驯服的喉咙】\n你揪住神父的衣领，用尽全身力气想把积攒了一整个夏天的愤怒吼出来——可喉咙却像生了锈的发条一样卡住了。连日来熟练演习的体面与迎合早已长进了你的骨头里，脱口而出的竟是一声颤抖而驯服的忏悔。\n寂静中，两根银白提线悄然穿过高窗，精准地扣住了你的双腕。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("垂下双手（开启司法卷宗）", true, () => FinishWithEnding(EndingId.MarionetteMask_3C))
                    },
                    0.85f,
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            _catharsisActive = true;
            ordealController?.TriggerCatharsisBreak();
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(0f);
            handsAnimator?.SetTremor(0f);

            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            // Regular Good Ending 3D: All 3 authentic witnesses + chaplain burst -> 3-year commuted sentence -> release & cinematic sky tilt-up!
            if (resolved == EndingId.ThreeYearsLight_3D)
            {
                playerController?.SetControlMode(false, true);
                worldInteractor?.SetEnabled(false);

                ShowDialogueBeat(
                    "【黎明前的改判 · 服刑三年】\n你揪着神父的领口，把胸口所有的愤怒、滞重与虚妄一股脑倾泻了出来，直到狱警将他拉开。你第一次彻底清空了心里的重负，靠着石墙听海风吹过窗棂。\n天亮时门锁响了——走进来的不是行刑队，而是拿着牛皮纸卷宗的典狱长。玛丽、塞莱斯特与老萨拉马诺三人的诚恳作证与奔走申诉终究撬动了那台生锈的机器：死刑复审撤回，改判有期徒刑三年。你平静地接过判决书——你愿意用这三年，为那个四十二度的正午付清代价。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("翻过三年铁窗，走向刑满释放的清晨", false, TriggerEnding3DReleaseSkyCinematography)
                    },
                    0.05f,
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            if (starSkyAnchor != null)
            {
                playerController?.SmoothLookAt(starSkyAnchor.position, 0.8f);
            }

            string epilogue = resolved == EndingId.GentleIndifference_3A
                ? "【温柔的冷漠】\n狱警拉开了神父。所有的愤怒与沉滞一扫而空，星光与海港的夏夜气息涌进牢房。你望着满天繁星，感到世界如此亲切、与你如此相像——你曾经幸福，现在依然幸福。"
                : "【孤岛回响】\n你把所有空洞的祈祷吼出了铁门，石室重新归于彻骨的寂静。你没有撒谎，也没有戴上假面，可走廊尽头空无一人曾为你停留或回望。唯有冷硬的石墙与黎明前的脚步声，陪你独自走到尽头。";

            ShowDialogueBeat(
                epilogue,
                new List<ChoiceSpec>
                {
                    MakeChoice("合上这一夏的呼吸（开启司法卷宗）", false, () => FinishWithEnding(resolved))
                },
                0.05f,
                presentation: ChoicePresentation.TornPaper);
        }

        /// <summary>
        /// Ending 3D (Regular Good Ending) cinematic finale:
        /// Clears prison ceiling visuals into open Mediterranean daylight sky, triggers clean morning light & catharsis chord,
        /// and performs a slow film-style camera pitch tilt-up toward the blue sky symbolizing a life beginning anew.
        /// </summary>
        private void TriggerEnding3DReleaseSkyCinematography()
        {
            // Switch lighting and skybox to crisp, sunlit Mediterranean morning sky and arrange ONLY Marie, Celeste & Salamano (+dog) at sunlit steps!
            SetZoneActive(vigil: false, algiers: true, beach: false, court: false, prison: false);
            scheduleDirector?.RefreshAlgiersWorldForCurrentTime(Engine, null, null, isEndingReunion: true);
            if (balconyPlayerSpawn != null)
            {
                playerController?.TeleportTo(balconyPlayerSpawn.position, balconyPlayerSpawn.eulerAngles.y, 2f);
            }

            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1.0f, 0.96f, 0.86f);
                mainDirectionalLight.intensity = 1.48f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
            }

            vertigoDirector?.SetVertigoImmediate(0f, 0f);
            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            playerController?.SetControlMode(false, false);
            playerController?.SetHandsVisible(false);
            // Film-style slow camera tilt upward to the open blue sky!
            playerController?.SmoothTiltToSky(-70f, 3.6f);

            ui?.ShowDayTransition("三年后 · 清晨", 27, "铁门在身后缓缓关上，地中海的晨风扑进衣领。");

            ShowDialogueBeat(
                "【三年后的蓝天 · 重新来过的人生】\n门外的白石阶下，三个人早已等在阳光里：玛丽穿着那条洗得发旧却依然明艳的红橙条纹裙，笑着快步迎上来握住你的手；塞莱斯特提着刚出炉的热面包纸袋，说餐馆还给你留着临窗的位子；老萨拉马诺站在半步之后，手里牵着一只刚领养的小土狗，眯着眼朝你郑重地点了点头。\n你仰起头，阳光落满眼底，不再刺痛——旧的日子结束了，而人生可以重新来过。",
                new List<ChoiceSpec>
                {
                    MakeChoice("迈步走进清晨的阳光里（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.ThreeYearsLight_3D))
                },
                0.0f,
                presentation: ChoicePresentation.TornPaper);
        }

        // =========================================================================
        // PHYSICAL 3D WORLD INTERACTION DISPATCH ([E])
        // =========================================================================

        private void HandleWorldInteraction(WorldInteractable target)
        {
            if (target == null || _pauseOpen || _calendarOpen || _algiersEventActive || _tapQteStarted || _inLeisurePose) return;

            string id = (target.interactId ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(id)) return;

            // --- ACT 1 MAIN & EXIT DIEGETIC TRIGGERS ---
            if (CurrentStage == GameStage.PrologueVigil)
            {
                if (id == "vigil_empty_chair")
                {
                    audioDirector?.PlayInteractChime();
                    Engine.RecordInspection(id);
                    TriggerVigilEmptyChair();
                    return;
                }
                if (id == "vigil_exit_french_doors")
                {
                    audioDirector?.PlayInteractChime();
                    Engine.RecordInspection(id);
                    TriggerVigilExitFrenchDoors();
                    return;
                }
            }

            // --- ACT 2 STORY & DAY 18 DEPARTURE TRIGGERS ---
            if (CurrentStage == GameStage.AlgiersBalconyCalendar)
            {
                if (id == "belcourt_bus_depart")
                {
                    audioDirector?.PlayInteractChime();
                    Engine.RecordInspection(id);
                    TriggerBelcourtBusDeparture();
                    return;
                }
                if (CamusNarrativeBank.IsAlgiersEventId(target.interactId))
                {
                    audioDirector?.PlayInteractChime();
                    TriggerAlgiersEventById(target.interactId);
                    return;
                }
            }

            // --- ACT 4 MAIN DIEGETIC TRIGGER (accepts both court_dock and court_dock_grip) ---
            if (CurrentStage == GameStage.PrisonCollapseAndTrial &&
                (id == "court_dock" || id == "court_dock_grip") &&
                _courtPhase == CourtPhase.PreTrialObservation)
            {
                audioDirector?.PlayInteractChime();
                Engine.RecordInspection("court_dock");
                TriggerCourtDockGrip();
                return;
            }

            // --- ACT 5 MAIN DIEGETIC TRIGGER ---
            if (CurrentStage == GameStage.PrisonCellChaplain && id == "prison_door_footsteps")
            {
                audioDirector?.PlayInteractChime();
                Engine.RecordInspection(id);
                TriggerPrisonDoorFootsteps();
                return;
            }

            if (!CamusNarrativeBank.TryGetInspection(
                    id,
                    Engine.CurrentDay,
                    Engine.CurrentTemperatureC,
                    Engine.CanReachTrueEndingOnBeach(),
                    out WorldInspectionData insp))
            {
                return;
            }

            audioDirector?.PlayInteractChime();
            bool firstInspect = Engine.RecordInspection(insp.interactId);

            if (firstInspect)
            {
                if (insp.lucidityDelta != 0 || insp.tetherDelta != 0 || insp.maskDelta != 0 || insp.avoidanceDelta != 0)
                {
                    Engine.AdjustHiddenStats(insp.lucidityDelta, insp.tetherDelta, insp.maskDelta, insp.avoidanceDelta);
                }
                if (!string.IsNullOrEmpty(insp.evidenceId))
                {
                    Engine.AddEvidence(insp.evidenceId, insp.evidenceDay, insp.objectiveAction, insp.prosecutorSpin, insp.witnessName);
                }
            }

            if (insp.marksDrankCoffeeAtVigil) Engine.DrankCoffeeAtVigil = true;
            if (insp.marksSmokedAtVigil) Engine.SmokedAtVigil = true;
            if (insp.triggersCigaretteDraw) audioDirector?.PlayCigaretteDraw();

            if (insp.opensCalendar && CurrentStage == GameStage.AlgiersBalconyCalendar)
            {
                OpenAlgiersCalendar();
                return;
            }

            if (insp.startsBeachConfrontation && CurrentStage == GameStage.BeachClimax && !_beachResolved)
            {
                PresentBeachConfrontation(fromSpringInspection: true);
                return;
            }

            Vector3 standPos = playerController != null ? playerController.transform.position : target.transform.position;

            // --- V3 EMBODIED LEISURE ACTIONS (ZERO SLOT COST, NO PLOT ADVANCE) ---
            switch (id)
            {
                case "vigil_courtyard_bench":
                {
                    Vector3 benchEye = target.transform.position + Vector3.up * 0.55f;
                    Vector3 verandaLook = vigilRoot != null
                        ? vigilRoot.TransformPoint(new Vector3(-7.0f, 1.85f, 0.0f))
                        : new Vector3(-7.0f, 1.85f, 0.0f);
                    EnterLeisureSitPose(benchEye, verandaLook, standPos, 1.4f, "[E] 起身离开石凳", () =>
                    {
                        handsAnimator?.PlayLeisureSmokeCigarette(2.6f);
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
                    });
                    return;
                }

                case "vigil_coffee":
                    handsAnimator?.PlayLeisureDrinkCoffee(2.2f);
                    ShowFreeExploreSensoryLine(insp.sensoryLine, 5.0f);
                    return;

                case "leisure_balcony_smoke":
                {
                    Vector3 balEye = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(-0.35f, 5.20f, -9.15f))
                        : new Vector3(-0.35f, 5.20f, 410.85f);
                    Vector3 streetLook = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(-2.0f, 2.8f, 28.0f))
                        : new Vector3(-2.0f, 2.8f, 448.0f);
                    EnterLeisureSitPose(balEye, streetLook, standPos, 1.4f, "[E] 起身离开阳台木椅", () =>
                    {
                        handsAnimator?.PlayLeisureSmokeCigarette(2.6f);
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
                    });
                    return;
                }

                case "leisure_balcony_coffee":
                    handsAnimator?.PlayLeisureDrinkCoffee(2.2f);
                    ShowFreeExploreSensoryLine(insp.sensoryLine, 4.8f);
                    return;

                case "leisure_balcony_clipping":
                    handsAnimator?.PlayReadNewspaper(2.0f);
                    ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
                    return;

                case "algiers_railing":
                {
                    Vector3 railEye = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(1.65f, 5.85f, -8.55f))
                        : new Vector3(1.65f, 5.85f, 411.45f);
                    Vector3 bayLook = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(0.0f, 2.2f, 26.0f))
                        : new Vector3(0.0f, 2.2f, 446.0f);
                    EnterLeisureHoldAnchorPose(railEye, bayLook, standPos, 1.2f, "[E] 离开铁艺栏杆", () =>
                    {
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
                    });
                    return;
                }

                case "leisure_raft_swim":
                {
                    Vector3 raftEye = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(-69.50f, 1.35f, 63.50f))
                        : new Vector3(-69.50f, 1.35f, 483.50f);
                    Vector3 seaLook = algiersRoot != null
                        ? algiersRoot.TransformPoint(new Vector3(-69.50f, 1.30f, 96.0f))
                        : new Vector3(-69.50f, 1.30f, 516.0f);
                    EnterLeisureHoldAnchorPose(raftEye, seaLook, standPos, 1.4f, "[E] 离开浮木筏", () =>
                    {
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
                    });
                    return;
                }

                case "beach_veranda_wine":
                    handsAnimator?.PlayLeisureDrinkCoffee(2.2f);
                    ShowFreeExploreSensoryLine(insp.sensoryLine, 5.0f);
                    return;

                case "prison_cot":
                {
                    Vector3 cotEye = prisonRoot != null
                        ? prisonRoot.TransformPoint(new Vector3(-1.82f, 0.90f, 0.25f))
                        : new Vector3(-1.82f, 0.90f, 1650.25f);
                    Vector3 starLook = prisonRoot != null
                        ? prisonRoot.TransformPoint(new Vector3(0.0f, 3.60f, 2.65f))
                        : new Vector3(0.0f, 3.60f, 1652.65f);
                    Vector3 cotStand = prisonRoot != null
                        ? prisonRoot.TransformPoint(new Vector3(-0.85f, 0.06f, -0.35f))
                        : new Vector3(-0.85f, 0.06f, 1649.65f);
                    EnterLeisureCotPose(cotEye, starLook, cotStand, 1.5f, "[E] 起身离开铁床", () =>
                    {
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 6.0f);
                    });
                    return;
                }

                case "prison_czech_paper":
                    handsAnimator?.PlayReadNewspaper(2.0f);
                    ShowFreeExploreSensoryLine(insp.sensoryLine, 8.5f);
                    return;

                case "prison_window":
                {
                    Vector3 winEye = prisonRoot != null
                        ? prisonRoot.TransformPoint(new Vector3(0.0f, 1.62f, 1.55f))
                        : new Vector3(0.0f, 1.62f, 1651.55f);
                    Vector3 skyLook = starSkyAnchor != null
                        ? starSkyAnchor.position
                        : (prisonRoot != null ? prisonRoot.TransformPoint(new Vector3(0.0f, 3.20f, 12.0f)) : new Vector3(0.0f, 3.20f, 1662.0f));
                    EnterLeisureHoldAnchorPose(winEye, skyLook, standPos, 1.2f, "[E] 离开铁窗", () =>
                    {
                        ShowFreeExploreSensoryLine(insp.sensoryLine, 6.0f);
                    });
                    return;
                }
            }

            if (IsInFreeExplorationPhase())
            {
                ShowFreeExploreSensoryLine(insp.sensoryLine, 5.5f);
            }
            else
            {
                ui?.UpdateSubtitleTextOnly(insp.sensoryLine);
            }
        }

        // =========================================================================
        // ENDING & UTILITIES
        // =========================================================================

        private void FinishWithEnding(EndingId ending)
        {
            ResolvedEnding = ending;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _algiersEventSeated = false;
            _day18EndingPending = false;
            _inLeisurePose = false;
            _leisurePoseStandingUp = false;
            _ephemeralInspectActive = false;
            DisarmHoldAction();
            DisarmSecretBeachTapQte();

            playerController?.ReleaseEmbodiedPose();
            playerController?.SetControlMode(false, false);
            worldInteractor?.SetEnabled(false);
            ordealController?.SetOrdealState(false);
            ui?.CancelActiveChoiceTransition();
            ui?.HideInteractPrompt();
            ui?.SetFreeExplorationMode(false);

            if (endingCinematicDirector != null && Application.isPlaying)
            {
                endingCinematicDirector.PlayEndingCinematic(ending, () => ShowFinalJudicialDossier(ending));
            }
            else
            {
                ShowFinalJudicialDossier(ending);
            }
        }

        private void ShowFinalJudicialDossier(EndingId ending)
        {
            CurrentStage = GameStage.JudicialDossier;
            if (ending == EndingId.MarionetteMask_3C)
            {
                marionetteStage?.SetPlayerMarionetteMode(true);
            }
            ui?.SetFreeExplorationMode(false);
            ui?.SetGameplayHudChromeVisible(true);
            ui?.ShowEndingCinematicOverlay(false);
            ui?.ShowJudicialDossier(ending, Engine);
        }

        private ChoiceSpec MakeChoice(
            string label,
            bool isMask,
            Action onSelected,
            ChoicePresentation presentation = ChoicePresentation.TactileCard)
        {
            return new ChoiceSpec
            {
                label = label,
                isHypocriticalMask = isMask,
                presentation = presentation,
                onSelected = () =>
                {
                    audioDirector?.PlayChoiceConfirm(isMask);
                    onSelected?.Invoke();
                }
            };
        }

        private void ShowDialogueBeat(
            string line,
            List<ChoiceSpec> choices,
            float sensoryHeat,
            float silenceSeconds = 0f,
            Action onSilence = null,
            ChoicePresentation presentation = ChoicePresentation.TactileCard)
        {
            _ephemeralInspectActive = false;
            ui?.SetFreeExplorationMode(false);

            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    if (choices[i] != null)
                    {
                        choices[i].presentation = presentation;
                    }
                }
            }
            _activeChoices = choices;
            _activeSilenceDuration = silenceSeconds;
            _activeOnSilence = onSilence;
            ui?.ShowSubtitleBeat(line, choices, sensoryHeat, presentation, silenceSeconds, onSilence);
        }

        private void CheckLookAwayPenalty(string dayLabel, string speaker)
        {
            if (!_checkLookAway || playerController == null) return;
            float angle = playerController.CurrentLookAngleOffsetFrom(_activeSpeakerWorldPos);
            if (angle > 48f)
            {
                Engine.RecordLookAway(dayLabel, $"对话时将视线移开 {speaker} {angle:F0}° 看向别处", "连直视对话者都不愿，心不在焉的轻蔑姿态", speaker);
            }
        }

        private void SetZoneActive(bool vigil, bool algiers, bool beach, bool court, bool prison = false)
        {
            if (vigilRoot != null) vigilRoot.gameObject.SetActive(vigil);
            if (algiersRoot != null) algiersRoot.gameObject.SetActive(algiers);
            if (beachRoot != null) beachRoot.gameObject.SetActive(beach);
            if (courtRoot != null) courtRoot.gameObject.SetActive(court);
            if (prisonRoot != null) prisonRoot.gameObject.SetActive(prison);
        }

        private static Transform FindInteractableTransform(Transform root, string id)
        {
            if (root == null) return null;
            var all = root.GetComponentsInChildren<WorldInteractable>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].interactId, id, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i].transform;
                }
            }
            return null;
        }

        private static Transform FindChildTransformByName(Transform root, string exactName)
        {
            if (root == null || string.IsNullOrEmpty(exactName)) return null;
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, exactName, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return null;
        }

        private static ActorPoseInitializer FindActorPoseByName(Transform root, string actorName)
        {
            if (root == null) return null;
            Transform named = FindChildTransformByName(root, actorName);
            if (named != null)
            {
                var pose = named.GetComponentInChildren<ActorPoseInitializer>(true);
                if (pose != null) return pose;
            }
            return root.GetComponentInChildren<ActorPoseInitializer>(true);
        }

        private void BeginNpcDialoguePose(string eventKey)
        {
            EndNpcDialoguePose();
            if (scheduleDirector == null) return;
            GameObject npcGo = scheduleDirector.GetAlgiersNpcObject(eventKey);
            if (npcGo == null) return;

            _activeDialoguePose = npcGo.GetComponentInChildren<ActorPoseInitializer>(true);
            _hasActiveDialogueNpc = true;

            if (_activeDialoguePose != null)
            {
                if (!_activeDialoguePose.IsSeated && playerController != null)
                {
                    Vector3 toPlayer = playerController.transform.position - npcGo.transform.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f)
                    {
                        _activeDialoguePose.SetFacingOverride(Quaternion.LookRotation(toPlayer.normalized, Vector3.up), 5.5f);
                    }
                    _activeDialoguePose.PlayState("Talk_Restrained", 0.2f);
                }
                _activeDialoguePose.TriggerImpulse(ActorImpulse.EmphaticNod, 0.72f);
                if (playerCameraPivot != null)
                {
                    _activeDialoguePose.SetTemporaryLookTarget(playerCameraPivot);
                }
            }
        }

        private void EndNpcDialoguePose()
        {
            if (!_hasActiveDialogueNpc) return;
            if (_activeDialoguePose != null)
            {
                _activeDialoguePose.ClearTemporaryLookTarget();
                _activeDialoguePose.ClearFacingOverride(4.0f);
                _activeDialoguePose.RevertToInitialState(0.25f);
            }
            _activeDialoguePose = null;
            _hasActiveDialogueNpc = false;
        }

        private void ApplyZoneAtmosphere(GameStage stage)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            switch (stage)
            {
                case GameStage.PrologueVigil:
                    RenderSettings.ambientSkyColor = new Color(0.54f, 0.44f, 0.30f);
                    RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.44f;
                    RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.56f;
                    RenderSettings.fogColor = new Color(0.58f, 0.46f, 0.34f);
                    RenderSettings.fogDensity = 0.011f;
                    break;

                case GameStage.BeachClimax:
                    RenderSettings.ambientSkyColor = Palette.BeachSkyTop * 0.68f;
                    RenderSettings.ambientEquatorColor = Palette.BeachSkyHorizon * 0.58f;
                    RenderSettings.ambientGroundColor = Palette.CoralTerracotta * 0.48f;
                    RenderSettings.fogColor = new Color(0.98f, 0.80f, 0.46f);
                    RenderSettings.fogDensity = 0.0082f;
                    break;

                case GameStage.PrisonCollapseAndTrial:
                    RenderSettings.ambientSkyColor = Palette.SaffronWall * 0.48f;
                    RenderSettings.ambientEquatorColor = Palette.CoralTerracotta * 0.38f;
                    RenderSettings.ambientGroundColor = Palette.CourtFloorUltramarine * 0.62f;
                    RenderSettings.fogColor = new Color(0.48f, 0.35f, 0.26f);
                    RenderSettings.fogDensity = 0.0085f;
                    break;

                case GameStage.PrisonCellChaplain:
                    RenderSettings.ambientSkyColor = new Color(0.14f, 0.24f, 0.48f);
                    RenderSettings.ambientEquatorColor = new Color(0.18f, 0.26f, 0.46f);
                    RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.88f;
                    RenderSettings.fogColor = new Color(0.06f, 0.11f, 0.24f);
                    RenderSettings.fogDensity = 0.0135f;
                    break;

                default:
                    RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.62f;
                    RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.45f;
                    RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;
                    RenderSettings.fogColor = new Color(0.64f, 0.82f, 0.96f);
                    RenderSettings.fogDensity = 0.0048f;
                    break;
            }
        }

        private string CurrentStageLabel()
        {
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil: return "序章 · 马朗戈养老院 [WASD 移动 · 右键拖拽 / F 锁定视角 · E 观察 · 1/2/3 抉择 · Esc 暂停]";
                case GameStage.AlgiersBalconyCalendar: return $"第一部 · {Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C [WASD 移动 · 右键拖拽 / F 锁定视角 · E 互动 · M/Tab 地图 · Esc 暂停]";
                case GameStage.BeachClimax: return "第18日 · 42°C 马松海滩 [WASD 移动 · 右键拖拽 / F 锁定视角 · E 观察泉眼 · 长按空格/1 抉择 · Esc 暂停]";
                case GameStage.PrisonCollapseAndTrial: return "第二部 · 提线木偶戏法庭 [右键拖拽 / F 锁定视角 · E 握被告栏 · 1/2 抉择 · Esc 暂停]";
                case GameStage.PrisonCellChaplain: return "终幕 · 死囚牢房星空 [WASD 移动 · 右键拖拽 / F 锁定视角 · E 仰望星空 · 长按空格爆发 · Esc 暂停]";
                default: return "";
            }
        }
    }
}
