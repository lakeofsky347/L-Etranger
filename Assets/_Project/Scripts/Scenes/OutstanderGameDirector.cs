using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
    /// Central Vertical-Slice Director orchestrating:
    /// Prologue Vigil (3D Inspection + Funeral Vertigo) ->
    /// 21-Day Algiers Street Hub (Persona 5 Event Map + Physical Walk-Up [E] Interaction + Detroit-Style Dialogue) ->
    /// 42°C Blinding Beach (Hold-Space Embodied Confrontation) ->
    /// Collapsed Prison Calendar -> Marionette Courtroom -> Prison Cell Chaplain Catharsis ->
    /// Post-Game Judicial Dossier.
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

        public GameStage CurrentStage { get; private set; } = GameStage.Title;
        public EndingId ResolvedEnding { get; private set; } = EndingId.None;
        public HiddenNarrativeEngine Engine { get; private set; } = new HiddenNarrativeEngine();

        // Active beat / stage state
        private int _vigilStep;
        private int _trialStep;
        private bool _calendarOpen;
        private bool _prisonCalendarOpen;
        private bool _algiersEventActive;
        private bool _day23EndingPending;
        private bool _beachResolved;
        private bool _chaplainResolved;
        private bool _pauseOpen;
        private bool _catharsisActive;

        // Look-away tracking
        private Vector3 _activeSpeakerWorldPos;
        private bool _checkLookAway;

        // Current subtitle/choices cache so physical world inspections can refresh prose without losing active dialogue choices
        private List<ChoiceSpec> _activeChoices;
        private float _activeSilenceDuration;
        private Action _activeOnSilence;

        // P5 Algiers street walk-up spots & markers
        private readonly Dictionary<string, WorldInteractable> _algiersEventSpots = new Dictionary<string, WorldInteractable>();
        private readonly Dictionary<string, GameObject> _algiersMarkers = new Dictionary<string, GameObject>();
        private readonly HashSet<string> _completedTodayEvents = new HashSet<string>();
        private string _trackedAlgiersEventId;
        private Transform _beachSpringAnchor;

        // Embodied Hold-Space action (42°C Beach trigger / lowering & Prison Cell Chaplain burst)
        private bool _holdActionArmed;
        private string _holdActionLabel;
        private float _holdActionProgress;
        private bool _holdMidClickPlayed;
        private Action _holdActionOnComplete;

        // Restore player movement/look state cleanly after closing Esc Pause Menu
        private bool _prePauseMoveAllowed;
        private bool _prePauseLookAllowed;
        private bool _prePauseInteractorEnabled;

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
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Esc Pause Menu during active gameplay stages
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

            // While a torn-paper rip or physical card-to-subtitle flight is playing,
            // allow Space / Left Click to fast-advance the card-hold phase and block competing inputs.
            if (ui != null && ui.IsChoiceTransitioning)
            {
                if ((kb != null && kb.spaceKey.wasPressedThisFrame) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    ui.SkipCardHoldIfReady();
                }
                return;
            }

            UpdateHoldActionInput(kb);
            UpdateTrackedMarkerPulse();

            if (kb == null) return;

            // Toggle Persona 5 Algiers Event Map with [M] or [Tab] when exploring Algiers street hub
            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive && !_day23EndingPending)
            {
                if (kb.mKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    if (_calendarOpen) CloseAlgiersCalendar();
                    else OpenAlgiersCalendar();
                    return;
                }
            }

            // Keyboard 1/2/3/4 shortcuts for dialogue choices (when P5 map is closed)
            if (!_calendarOpen && !_prisonCalendarOpen)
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
                // Capture live control state BEFORE setting _pauseOpen = true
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
            if (_calendarOpen || _prisonCalendarOpen || _pauseOpen || _day23EndingPending) return false;
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil: return true;
                case GameStage.AlgiersBalconyCalendar: return !_algiersEventActive;
                case GameStage.BeachClimax: return !_beachResolved;
                case GameStage.PrisonCellChaplain: return !_chaplainResolved;
                default: return false;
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
            if (_calendarOpen || _pauseOpen || _algiersEventActive ||
                CurrentStage == GameStage.Title || CurrentStage == GameStage.JudicialDossier)
            {
                ui.HideInteractPrompt();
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

            float proximity01 = 0.45f;
            if (_beachSpringAnchor != null && playerController != null)
            {
                float dist = Vector3.Distance(playerController.transform.position, _beachSpringAnchor.position);
                proximity01 = Mathf.Clamp01(Mathf.InverseLerp(12f, 2.2f, dist));
            }

            float heat = Mathf.Lerp(0.62f, 1.0f, proximity01);
            // Normal beach stays blazing vivid golden-orange; emotional vertigo & selective desaturation surge as player approaches Musa or holds [Space]!
            float vertigo = Mathf.Clamp01(Mathf.Lerp(0.22f, 0.92f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 1.0f, proximity01))) + _holdActionProgress * 0.55f);
            float tremor = Mathf.Clamp01(Mathf.Lerp(0.24f, 0.78f, proximity01) + _holdActionProgress * 0.35f);

            Engine.SensoryHeat = heat;
            vertigoDirector?.SetVertigoTarget(vertigo);
            audioDirector?.SetPhysiologicalState(heat, vertigo, false);
            handsAnimator?.SetTremor(tremor);
        }

        private void UpdateHoldActionInput(Keyboard kb)
        {
            if (!_holdActionArmed || _calendarOpen || _pauseOpen)
            {
                ui?.SetHoldActionPrompt(false);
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
                    if (!_holdMidClickPlayed && _holdActionProgress >= 0.52f && !Engine.CanReachTrueEndingOnBeach())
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

        private void ArmHoldAction(string label, Action onComplete)
        {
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
            ui?.SetHoldActionPrompt(false);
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
            CurrentStage = GameStage.Title;
            ResolvedEnding = EndingId.None;
            _pauseOpen = false;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _day23EndingPending = false;
            _catharsisActive = false;
            DisarmHoldAction();

            Engine.ResetAll();
            Palette.ResetGlobalVisualState();
            vertigoDirector?.ResetImmediate();
            marionetteStage?.ClearPlayerStrings();
            marionetteStage?.SetTheaterActive(false);

            SetZoneActive(vigil: true, algiers: false, beach: false, court: false, prison: false);
            if (vigilPlayerSpawn != null)
            {
                playerController?.TeleportTo(vigilPlayerSpawn.position, vigilPlayerSpawn.eulerAngles.y, 4f);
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
            _pauseOpen = false;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _day23EndingPending = false;
            _catharsisActive = false;
            DisarmHoldAction();
            playerController?.SetHandsVisible(true);
            ui?.CancelActiveChoiceTransition();
            ui?.SetPauseMenuVisible(false);
            ui?.HideCalendar();
            ui?.HideInteractPrompt();

            vertigoDirector?.ResetImmediate();
            marionetteStage?.ClearPlayerStrings();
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
        // STAGE 1: PROLOGUE — MARENGO VIGIL ROOM & FUNERAL SUN-GLARE VERTIGO
        // =========================================================================

        private void StartVigilStage()
        {
            CurrentStage = GameStage.PrologueVigil;
            SetZoneActive(vigil: true, algiers: false, beach: false, court: false, prison: false);

            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.90f, 0.72f);
                mainDirectionalLight.intensity = 1.25f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            }

            if (vigilPlayerSpawn != null)
            {
                playerController?.TeleportTo(vigilPlayerSpawn.position, vigilPlayerSpawn.eulerAngles.y, 4f);
            }

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.62f, 0.38f, 0.035f, 1.0f);
            vertigoDirector?.SetBaseFov(60f);
            handsAnimator?.SetHeldItem(HeldItemMode.None);

            audioDirector?.SetZoneAmbience(AudioZone.Vigil);
            audioDirector?.SetPhysiologicalState(0.28f, 0.18f, false);
            ui?.ShowDayTransition("周四 · 马朗戈养老院", 32, "白炽灯与松木漆味。可自由走动并按 [E] 观察室内物件。");

            _vigilStep = 0;
            AdvanceVigilBeat();
        }

        private void AdvanceVigilBeat()
        {
            _activeSpeakerWorldPos = vigilNurseTransform != null ? vigilNurseTransform.position : Vector3.zero;
            _checkLookAway = true;

            if (_vigilStep == 0)
            {
                vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);
                audioDirector?.SetPhysiologicalState(0.28f, 0.14f, false);

                var choices = new List<ChoiceSpec>
                {
                    MakeChoice(
                        "接过热牛奶咖啡，平静拒绝拧开棺盖",
                        isMask: false,
                        () =>
                        {
                            Engine.DrankCoffeeAtVigil = true;
                            Engine.RefusedCoffinView = true;
                            Engine.AdjustHiddenStats(1, 0, 0);
                            Engine.AddEvidence("E01_VIGIL", "第1日 守灵夜", "在母亲灵前喝了热牛奶咖啡，并平静拒绝拧开棺盖", "连生母遗容都不肯看一眼，却端着咖啡神色自若！", "养老院看门人");
                            _vigilStep = 1;
                            AdvanceVigilBeat();
                        }),
                    MakeChoice(
                        "压低声音说很悲痛，请他拧开螺丝鞠躬",
                        isMask: true,
                        () =>
                        {
                            Engine.RefusedCoffinView = false;
                            Engine.AdjustHiddenStats(0, 0, 1);
                            Engine.AddEvidence("E01_VIGIL_MASK", "第1日 守灵夜", "迎合看门人目光勉强表演哀悼礼节", "在众人注视下勉强做出了应有的悲伤姿态", "养老院看门人");
                            _vigilStep = 1;
                            AdvanceVigilBeat();
                        })
                };

                ShowDialogueBeat(
                    "【序章 · 马朗戈养老院守灵室】\n松木棺停在屋子中央，四枚银色螺丝还未拧紧。看门人端来亮黄搪瓷杯：『先生，夜长，喝杯热牛奶咖啡吗？要我把盖子掀开让你再看一眼吗？』（可走近物件按 [E] 观察）",
                    choices,
                    Engine.SensoryHeat,
                    silenceSeconds: 11.0f,
                    onSilence: () =>
                    {
                        Engine.RefusedCoffinView = true;
                        Engine.RecordSilence("第1日 守灵夜", "面对是否开棺的询问保持了长久沉默", "对生母后事毫无波动的冷漠缄默", "养老院看门人");
                        _vigilStep = 1;
                        AdvanceVigilBeat();
                    },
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
                        "问看门人是否介意，然后点燃一支烟慢慢抽完",
                        isMask: false,
                        () =>
                        {
                            Engine.SmokedAtVigil = true;
                            Engine.AdjustHiddenStats(1, 0, 0);
                            handsAnimator?.SetHeldItem(HeldItemMode.Cigarette);
                            audioDirector?.PlayCigaretteDraw();
                            Engine.AddEvidence("E02_VIGIL_SMOKE", "第1日 守灵夜", "在母亲棺木旁平静点燃香烟，并与看门人分了一支", "守灵当夜竟在生母遗体旁吞云吐雾，毫无伦理底线！", "养老院看门人");
                            _vigilStep = 2;
                            AdvanceVigilBeat();
                        }),
                    MakeChoice(
                        "把烟盒按回口袋，直挺挺坐着等天亮",
                        isMask: true,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 1);
                            _vigilStep = 2;
                            AdvanceVigilBeat();
                        })
                };

                ShowDialogueBeat(
                    "【守灵夜深 · 吊灯与毛线针】\n十来位老人坐在墙边打盹，吸吮牙床的声音断断续续。护士脸上的正红绷带在灯光里一动不动。口袋里的香烟盒顶着肋骨，你忽然很想抽一口。",
                    choices,
                    0.45f,
                    silenceSeconds: 9.5f,
                    onSilence: () =>
                    {
                        Engine.RecordSilence("第1日 守灵夜", "在静默的守灵室里独自出神直到黎明", "彻夜无语，对哀悼氛围漠不关心", "养老院看门人");
                        _vigilStep = 2;
                        AdvanceVigilBeat();
                    });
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
                ui?.ShowDayTransition("周五 · 烈日出殡", 37, "黑柏油晒软了，黏在鞋底。");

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
                        "拿手帕按住眼角，假装被烈日和悲伤逼出了眼泪",
                        isMask: true,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 1);
                            EnterAlgiersAfterPrologue();
                        })
                };

                ShowDialogueBeat(
                    "【第 2 日 · 黑柏油路烈日出殡】\n日光把路面晒成发亮的软泥，脚步像被热沥青拖住。正红绷带护士在前方低声说：『走慢了会中暑，走快了汗湿了进教堂又会着凉。』——横竖没有退路。",
                    choices,
                    0.88f,
                    silenceSeconds: 8.5f,
                    onSilence: () =>
                    {
                        Engine.RecordSilence("第2日 出殡", "在眩晕的酷暑里一语未发走完葬礼", "冷漠沉默地走完母丧全程", "托马·佩雷斯");
                        EnterAlgiersAfterPrologue();
                    },
                    presentation: ChoicePresentation.TornPaper);
            }
        }

        private void EnterAlgiersAfterPrologue()
        {
            Engine.StartJuneSummerCalendar();
            StartAlgiersStage();
        }

        // =========================================================================
        // STAGE 2: ALGIERS STREET HUB — P5 EVENT MAP + PHYSICAL WALK-UP [E]
        // =========================================================================

        private void StartAlgiersStage()
        {
            CurrentStage = GameStage.AlgiersBalconyCalendar;
            _calendarOpen = false;
            _algiersEventActive = false;
            _completedTodayEvents.Clear();
            _trackedAlgiersEventId = null;

            SetZoneActive(vigil: false, algiers: true, beach: false, court: false, prison: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            ApplyAlgiersDaySunlight();

            if (balconyPlayerSpawn != null)
            {
                playerController?.TeleportTo(balconyPlayerSpawn.position, balconyPlayerSpawn.eulerAngles.y, 4f);
            }

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(false);
            vertigoDirector?.SetBaseFov(62f);
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());

            handsAnimator?.SetHeldItem(HeldItemMode.Cigarette);
            handsAnimator?.SetTremor(0f);

            audioDirector?.SetZoneAmbience(AudioZone.Algiers);
            audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, 0f, false);
            audioDirector?.PlayCalendarFlip();

            DiscoverAlgiersEventSpots();
            RefreshAlgiersEventMarkers();

            ui?.HideCalendar();
            ui?.ShowDayTransition(
                Engine.GetDayWeekdayLabel(),
                Engine.CurrentTemperatureC,
                CamusNarrativeBank.GetDayTransitionSubline(Engine.CurrentDay, Engine.CurrentTemperatureC));

            ShowAlgiersStreetExplorationHint();
        }

        private void ApplyAlgiersDaySunlight()
        {
            if (mainDirectionalLight == null) return;
            float t = Mathf.InverseLerp(3f, 23f, Engine.CurrentDay);
            mainDirectionalLight.color = Color.Lerp(new Color(1f, 0.94f, 0.80f), new Color(1f, 0.80f, 0.46f), t);
            mainDirectionalLight.intensity = Mathf.Lerp(1.42f, 1.82f, t);
            mainDirectionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(48f, 70f, t), Mathf.Lerp(-42f, -22f, t), 0f);
        }

        private void DiscoverAlgiersEventSpots()
        {
            _algiersEventSpots.Clear();
            _algiersMarkers.Clear();
            if (algiersRoot == null) return;

            var interactables = algiersRoot.GetComponentsInChildren<WorldInteractable>(true);
            for (int i = 0; i < interactables.Length; i++)
            {
                var item = interactables[i];
                if (item == null) continue;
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
            foreach (var kv in _algiersMarkers)
            {
                if (kv.Value == null) continue;
                bool available = !IsAlgiersEventLocked(kv.Key, out _);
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

            string line = customLine;
            if (string.IsNullOrEmpty(line))
            {
                if (!string.IsNullOrEmpty(_trackedAlgiersEventId))
                {
                    line = $"【{Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C · 余 {Engine.RemainingSlotsToday} 行动】\n已标定目标：{GetAlgiersEventShortTitle(_trackedAlgiersEventId)} — 沿街道走近发光标记按 [E] 互动（按 [M]/[Tab] 随时重开事件地图）。";
                }
                else
                {
                    line = $"【{Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C · 余 {Engine.RemainingSlotsToday} 行动】\n按 [M] / [Tab] 打开阿尔及尔事件地图查看可触发日程，或直接走向街道上发光的标记按 [E] 互动。";
                }
            }

            ui?.SetHudDayInfo(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, Engine.RemainingSlotsToday);
            ui?.ShowSubtitleBeat(line, null, Engine.SensoryHeat);
        }

        public void OpenAlgiersCalendar()
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar || _algiersEventActive || _day23EndingPending || _pauseOpen) return;
            _calendarOpen = true;
            _prisonCalendarOpen = false;
            audioDirector?.PlayCalendarFlip();
            playerController?.SetControlMode(false, false);
            worldInteractor?.SetEnabled(false);
            ui?.HideInteractPrompt();

            var cards = BuildAlgiersMapCardsForCurrentDay();
            ui?.ShowCalendar(Engine, cards, false, CloseAlgiersCalendar);
        }

        public void CloseAlgiersCalendar()
        {
            if (!_calendarOpen || _prisonCalendarOpen) return;
            _calendarOpen = false;
            audioDirector?.PlayUiTick();
            ui?.HideCalendar();

            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive && !_day23EndingPending && !_pauseOpen)
            {
                playerController?.SetControlMode(true, true);
                worldInteractor?.SetEnabled(true);
                ShowAlgiersStreetExplorationHint();
            }
        }

        private bool IsAlgiersEventLocked(string id, out string reason)
        {
            reason = "";
            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(id);
            if (_completedTodayEvents.Contains(norm) && norm != "balcony")
            {
                reason = "今日已来过此处。";
                return true;
            }

            switch (norm)
            {
                case "marie":
                {
                    var p = Engine.Bonds[NpcId.Marie].phase;
                    if (p >= RelationshipPhase.AuthenticBond || p == RelationshipPhase.FalseEngagement || p == RelationshipPhase.HeartbrokenDistance)
                    {
                        reason = "你与玛丽的夏天已定下走向。";
                        return true;
                    }
                    return false;
                }
                case "salamano":
                {
                    var p = Engine.Bonds[NpcId.Salamano].phase;
                    if (p >= RelationshipPhase.AuthenticBond || p == RelationshipPhase.NumbBystander)
                    {
                        reason = "老萨拉马诺的房门静静掩着。";
                        return true;
                    }
                    return false;
                }
                case "raymond":
                {
                    var p = Engine.Bonds[NpcId.Raymond].phase;
                    if (p >= RelationshipPhase.AuthenticBond || p == RelationshipPhase.ViolentComplicity || p == RelationshipPhase.ColdRupture)
                    {
                        reason = "雷蒙今天不在台球吧里。";
                        return true;
                    }
                    return false;
                }
                case "celeste":
                {
                    var p = Engine.Bonds[NpcId.Celeste].phase;
                    if (p >= RelationshipPhase.AuthenticBond)
                    {
                        reason = "塞莱斯特正在柜台后擦拭玻璃杯，朝你点了点头。";
                        return true;
                    }
                    return false;
                }
                case "robot":
                {
                    var p = Engine.Bonds[NpcId.RobotWoman].phase;
                    if (p >= RelationshipPhase.AuthenticBond || p == RelationshipPhase.ClockworkAssimilation)
                    {
                        reason = "那张临窗餐桌此刻空着。";
                        return true;
                    }
                    return false;
                }
                case "boss":
                {
                    var p = Engine.Bonds[NpcId.Boss].phase;
                    if (p == RelationshipPhase.RegimeConformity || p == RelationshipPhase.ColdRupture)
                    {
                        reason = "货运行办公室拉上了百叶窗。";
                        return true;
                    }
                    return false;
                }
                default:
                    return false;
            }
        }

        private string GetAlgiersEventShortTitle(string id)
        {
            switch (CamusNarrativeBank.NormalizeAlgiersEventId(id))
            {
                case "marie": return "玛丽 · 海滨栈道与影院";
                case "celeste": return "塞莱斯特 · 街角小餐馆";
                case "robot": return "自动人偶女人 · 临窗餐桌";
                case "salamano": return "老萨拉马诺 · 公寓楼梯口";
                case "raymond": return "雷蒙 · 街角台球吧";
                case "boss": return "货运行老板 · 港口办事处";
                case "balcony": return "二楼阳台 · 独处抽烟与入睡";
                default: return id;
            }
        }

        private List<CalendarCardSpec> BuildAlgiersMapCardsForCurrentDay()
        {
            var list = new List<CalendarCardSpec>();

            // 1. Marie ("marie")
            var marieBond = Engine.Bonds[NpcId.Marie];
            bool marieMs = marieBond.CanTriggerMilestone;
            bool marieLocked = IsAlgiersEventLocked("marie", out string marieReason);
            list.Add(new CalendarCardSpec
            {
                id = "marie",
                locationTitle = marieMs ? "【转折】海滨栈道 · 玛丽的求婚拷问" : "海滨浴场 / 喜剧影院",
                npcTag = $"玛丽 · {(marieMs ? "关键抉择" : "日常相处")}",
                summary = marieLocked ? marieReason : (marieMs
                    ? "几次海泳之后，穿红橙条纹裙的玛丽直视着你，想听一句关于爱的实话。"
                    : "与玛丽跳进深蓝海水里游上木筏，或在凉爽影院看一场滑稽电影。"),
                accentColor = Palette.MarieStripeCrimson,
                locked = marieLocked,
                onSelect = () => TrackAlgiersEventFromMap("marie")
            });

            // 2. Celeste ("celeste")
            var celBond = Engine.Bonds[NpcId.Celeste];
            bool celMs = celBond.CanTriggerMilestone;
            bool celLocked = IsAlgiersEventLocked("celeste", out string celReason);
            list.Add(new CalendarCardSpec
            {
                id = "celeste",
                locationTitle = celMs ? "【转折】塞莱斯特餐馆 · 一盘热炖菜与闲谈" : "塞莱斯特小餐馆",
                npcTag = $"塞莱斯特 · {(celMs ? "真挚锚点" : "日常简餐")}",
                summary = celLocked ? celReason : (celMs
                    ? "午后空荡的餐馆里，塞莱斯特端来热汤，只是平淡地问你这阵子过得累不累。"
                    : "在塞莱斯特的油布桌前吃顿咸香的家常简餐，听海风穿过门帘。"),
                accentColor = Palette.TurquoiseSea,
                locked = celLocked,
                onSelect = () => TrackAlgiersEventFromMap("celeste")
            });

            // 3. Robot Woman ("robot")
            var robotBond = Engine.Bonds[NpcId.RobotWoman];
            bool robotMs = robotBond.CanTriggerMilestone;
            bool robotLocked = IsAlgiersEventLocked("robot", out string robotReason);
            list.Add(new CalendarCardSpec
            {
                id = "robot",
                locationTitle = robotMs ? "【转折】餐馆临窗 · 递来的广播节目表" : "临窗卡座 · 自动人偶女人",
                npcTag = $"自动人偶女人 · {(robotMs ? "规律同化" : "静默观察")}",
                summary = robotLocked ? robotReason : (robotMs
                    ? "戴柠檬黄圆顶礼帽的女人把一份空白时刻表推到你面前：『把每一格填满，就不会失控。』"
                    : "看她用上紧发条般的节奏切开面包，用铅笔精准勾选报上的每一档电台节目。"),
                accentColor = Palette.AccentCanary,
                locked = robotLocked,
                onSelect = () => TrackAlgiersEventFromMap("robot")
            });

            // 4. Salamano ("salamano")
            var salBond = Engine.Bonds[NpcId.Salamano];
            bool salMs = salBond.CanTriggerMilestone;
            bool salLocked = IsAlgiersEventLocked("salamano", out string salReason);
            list.Add(new CalendarCardSpec
            {
                id = "salamano",
                locationTitle = salMs ? "【转折】楼梯口 · 失狗之夜与老城港口" : "公寓楼梯走廊",
                npcTag = $"老萨拉马诺 · {(salMs ? "老城寻狗" : "日常偶遇")}",
                summary = salLocked ? salReason : (salMs
                    ? "那条老狗走丢了。你听见隔墙传来压抑的抽泣，或许可以陪他去老城港口找一找。"
                    : "柠檬黄狗绳在台阶上摩擦，老人一边骂着老狗，一边和它步调一致地挪下楼。"),
                accentColor = Palette.SunGold,
                locked = salLocked,
                onSelect = () => TrackAlgiersEventFromMap("salamano")
            });

            // 5. Raymond ("raymond")
            var rayBond = Engine.Bonds[NpcId.Raymond];
            bool rayMs = rayBond.CanTriggerMilestone;
            bool rayLocked = IsAlgiersEventLocked("raymond", out string rayReason);
            list.Add(new CalendarCardSpec
            {
                id = "raymond",
                locationTitle = rayMs ? "【转折】雷蒙屋里 · 代写设局信" : "街角台球吧",
                npcTag = $"雷蒙 · {(rayMs ? "道德分水岭" : "日常闲聊")}",
                summary = rayLocked ? rayReason : (rayMs
                    ? "红酒与血肠已经摆好，雷蒙把钢笔推过来，想请你替他写一封羞辱并诱骗情妇的信。"
                    : "雷蒙缠着紫红手绷带、戴着亮蓝领带靠在台球桌旁，邀你抽支烟。"),
                accentColor = Palette.RaymondTieCobalt,
                locked = rayLocked,
                onSelect = () => TrackAlgiersEventFromMap("raymond")
            });

            // 6. Boss ("boss")
            var bossBond = Engine.Bonds[NpcId.Boss];
            bool bossMs = bossBond.CanTriggerMilestone;
            bool bossLocked = IsAlgiersEventLocked("boss", out string bossReason);
            list.Add(new CalendarCardSpec
            {
                id = "boss",
                locationTitle = bossMs ? "【转折】货运行办公室 · 巴黎调职提议" : "港口货运行",
                npcTag = $"货运行老板 · {(bossMs ? "世俗升迁" : "职场寒暄")}",
                summary = bossLocked ? bossReason : (bossMs
                    ? "老板提起巴黎新分社的体面职位，等着你流露出年轻人应有的上进心。"
                    : "在咸涩的海港风里核对四小时航运提单，应付几句例行公事的盘问。"),
                accentColor = Palette.CobaltSky,
                locked = bossLocked,
                onSelect = () => TrackAlgiersEventFromMap("boss")
            });

            // 7. Balcony ("balcony")
            list.Add(new CalendarCardSpec
            {
                id = "balcony",
                locationTitle = "二楼铁艺阳台 · 抽烟发呆 / 入睡",
                npcTag = "独处逃避 · 推进时间",
                summary = "不想应付任何人。走回阳台反坐椅子看红黄电车空着驶过，直接睡到下一时段。",
                accentColor = Palette.ActorCoolSlate,
                locked = false,
                onSelect = () => TrackAlgiersEventFromMap("balcony")
            });

            return list;
        }

        /// <summary>
        /// P5 Map Pin selection: sets tracked objective, closes map, gently turns camera toward the 3D landmark,
        /// and lets the player physically walk over and press [E]!
        /// </summary>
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

        /// <summary>
        /// Public helper for both physical walk-up [E] interaction and automated verification.
        /// </summary>
        public void TriggerAlgiersEventById(string rawId)
        {
            if (CurrentStage != GameStage.AlgiersBalconyCalendar) return;

            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(rawId);
            if (IsAlgiersEventLocked(norm, out string reason))
            {
                audioDirector?.PlayInteractChime();
                ShowAlgiersStreetExplorationHint($"【{GetAlgiersEventShortTitle(norm)}】\n{reason}");
                return;
            }

            _calendarOpen = false;
            ui?.HideCalendar();
            ui?.HideInteractPrompt();
            _algiersEventActive = true;
            if (_trackedAlgiersEventId == norm) _trackedAlgiersEventId = null;

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            if (_algiersEventSpots.TryGetValue(norm, out var spot) && spot != null)
            {
                _activeSpeakerWorldPos = spot.transform.position + Vector3.up * 1.25f;
                _checkLookAway = true;
                playerController?.SmoothLookAt(_activeSpeakerWorldPos, 0.42f);
            }
            else
            {
                _checkLookAway = false;
            }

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
        }

        // Keep legacy public alias compatible
        public void SelectCalendarActivity(string activityId)
        {
            TriggerAlgiersEventById(activityId);
        }

        private void HandleMarieActivity()
        {
            var bond = Engine.Bonds[NpcId.Marie];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Marie);
                Engine.AdjustHiddenStats(0, 1, 0);
                bool firstTime = bond.casualHangouts <= 1;

                if (firstTime)
                {
                    Engine.AddEvidence("E04_MARIE_DATE", Engine.GetDayWeekdayLabel(), "在母亲下葬次日与玛丽下海游泳，并去看费尔南德尔滑稽电影", "母丧未寒便与女子戏水看喜剧，道德败坏至极！", "玛丽");
                }

                string prose = firstTime
                    ? "【玛丽 · 海滨浴场】\n港口海水微凉，玛丽红橙条纹裙贴着阳光晒得发亮。你们趴在木筏上听浪拍打木板，晚上去看了场滑稽电影——此刻皮肤上的温度无比真切。"
                    : "【玛丽 · 午后影院与海风】\n散场时街面还烫。玛丽挽住你的手臂笑出声，颈窝带着海盐与太阳的味道。你没说什么甜话，只是把步子放慢了些。";

                ShowDialogueBeat(
                    prose,
                    new List<ChoiceSpec>
                    {
                        MakeChoice("记住海水与她肩头的余温", false, () => CompleteAlgiersEvent("marie"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            bool maskLocked = Engine.IsAuthenticMarieLockedByMask();
            var choices = new List<ChoiceSpec>();
            if (!maskLocked)
            {
                choices.Add(MakeChoice(
                    "坦诚回答：『爱这个词或许没多少意义，但此刻和你在一起很真实。』",
                    false,
                    () =>
                    {
                        Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.AuthenticBond);
                        Engine.AdjustHiddenStats(1, 2, 0);
                        Engine.AddEvidence("E11_MARIE_HONEST", Engine.GetDayWeekdayLabel(), "拒绝说出空洞誓言，但坦率答应与玛丽真实相处", "竟当面告诉未婚妻『我不爱你』，毫无人类温情！", "玛丽");
                        CompleteAlgiersEvent("marie");
                    }));
            }

            choices.Add(MakeChoice(
                maskLocked
                    ? "（连日圆滑演戏成了惯性，你脱口说出标准情话）『我当然永远爱你。』"
                    : "违心哄骗：『我爱你，我们会拥有体面安稳的未来。』",
                true,
                () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.FalseEngagement, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(-1, 0, 2);
                    CompleteAlgiersEvent("marie");
                }));

            choices.Add(MakeChoice(
                "冷淡推开：『结婚和换个人都无所谓，别再问了。』",
                false,
                () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.HeartbrokenDistance, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(1, -1, 0);
                    CompleteAlgiersEvent("marie");
                }));

            ShowDialogueBeat(
                "【转折 · 海滨黄昏 · 玛丽的拷问】\n海风卷起她的裙角。玛丽停在石阶前凝视你：『默尔索，你到底爱不爱我？要是别的女人提出结婚，你是不是也会随口答应？』",
                choices,
                Engine.SensoryHeat,
                silenceSeconds: 10.0f,
                onSilence: () =>
                {
                    Engine.RecordSilence(Engine.GetDayWeekdayLabel(), "面对玛丽关于爱与婚姻的追问久久沉默", "连最亲近的女伴都冷漠以待", "玛丽");
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.HeartbrokenDistance, ideologicalFriction: true);
                    CompleteAlgiersEvent("marie");
                },
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleCelesteActivity()
        {
            var bond = Engine.Bonds[NpcId.Celeste];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Celeste);
                Engine.AdjustHiddenStats(0, 1, 0);
                Engine.AddEvidence("E07_CELESTE", Engine.GetDayWeekdayLabel(), "在塞莱斯特餐馆照常吃晚饭，未多谈母亲后事", "母丧之后胃口极佳，丝毫看不出悲痛！", "塞莱斯特");
                ShowDialogueBeat(
                    "【塞莱斯特 · 街角小餐馆】\n油布桌面擦得发亮。塞莱斯特把多盛了一勺汁的炖肉端上来，问了一句『这阵子还顺心吗』，听你说还好便不再追问。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("把热面包蘸着肉汁吃完", false, () => CompleteAlgiersEvent("celeste"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            ShowDialogueBeat(
                "【转折 · 餐馆午后 · 塞莱斯特的平实关照】\n午市的客人散了，风扇慢吞吞地转。塞莱斯特擦着围裙坐到你对面：『街上风言风语多，可我知道你是个实在人——只是这阵子天太热，别把自己憋坏了。』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "诚恳点头：『谢谢你，塞莱斯特，在这里吃饭一直很自在。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Celeste, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(1, 2, 0);
                            CompleteAlgiersEvent("celeste");
                        }),
                    MakeChoice(
                        "礼貌客套：『大家都是一场交情，您太客气了。』",
                        true,
                        () =>
                        {
                            Engine.AdjustHiddenStats(0, 0, 1);
                            CompleteAlgiersEvent("celeste");
                        })
                },
                Engine.SensoryHeat);
        }

        private void HandleRobotWomanActivity()
        {
            var bond = Engine.Bonds[NpcId.RobotWoman];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.RobotWoman);
                Engine.AdjustHiddenStats(1, 0, 0);
                ShowDialogueBeat(
                    "【自动人偶女人 · 临窗卡座】\n她戴着一顶亮柠檬黄圆顶礼帽，脱外套、算账、切肉块都像上了发条般分毫不差。她掏出铅笔，在广播节目单上迅速画满小钩。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("默默看着她把整张纸勾完", false, () => CompleteAlgiersEvent("robot"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            ShowDialogueBeat(
                "【转折 · 空白广播时刻表】\n她忽然停下铅笔，将一张印着精密刻度的空白节目表推到你手边，声音平直得像钟表齿轮：『把每一分钟都勾上，日子就不会塌下来。』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "把纸轻轻推回去：『我宁愿看着太阳照在墙上，也不想按格子活。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(2, 0, 0);
                            CompleteAlgiersEvent("robot");
                        }),
                    MakeChoice(
                        "接过时刻表与铅笔——按格勾选，从此不再追问任何意义",
                        true,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.ClockworkAssimilation, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-2, -1, 1, avoidanceDelta: 2);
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
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Salamano);
                Engine.AdjustHiddenStats(1, 1, 0);
                ShowDialogueBeat(
                    "【老萨拉马诺 · 公寓楼梯口】\n柠檬黄狗绳绷得笔直。老人一边咒骂那条掉毛的老猎犬，一边停在拐角喘气。八年下来，他们连步子和焦躁的呼吸都长得一模一样。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("侧身让开台阶，记下这份沉重的习惯", false, () => CompleteAlgiersEvent("salamano"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            bool musaLocked = Engine.IsMusaRouteLockedByRaymond();
            ShowDialogueBeat(
                "【转折 · 失狗之夜 · 老城港口】\n老狗彻底跑丢了。萨拉马诺隔着门板低声抽泣，像个丢了东西的孩子。他沙哑地说：『其实街坊们说你送走妈妈不好，可我知道，人只是习惯了彼此在场。』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        musaLocked
                            ? "开门陪他下楼，但因曾帮雷蒙写恶毒信，老城港口无人愿搭理你们"
                            : "开门陪老人去老城港口寻狗（在石阶旁结识热心引路的青年穆萨）",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(2, 2, 0);
                            if (!musaLocked)
                            {
                                Engine.MetMusaInOldTown = true;
                            }
                            Engine.AddEvidence("E10_SALAMANO", Engine.GetDayWeekdayLabel(), "深夜开门陪伴丢狗痛哭的老萨拉马诺，并平静谈起母亲", "老人悲痛欲绝时，他却只用冷冰冰的字眼应付（检方歪曲）", "老萨拉马诺");
                            CompleteAlgiersEvent("salamano");
                        }),
                    MakeChoice(
                        "拧灭电灯躺回凉席，把走廊的哭声关在门外",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.NumbBystander, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(0, -1, 0, avoidanceDelta: 1);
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
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Raymond);
                ShowDialogueBeat(
                    "【雷蒙 · 街角台球吧】\n雷蒙把缠着紫红绷带的右手敲在木桌上，扯松亮蓝领带，说有个女人的兄长在街口盯了他两天。临走前他邀你过几天去屋里吃血肠喝红酒。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("听完便点头离开", false, () => CompleteAlgiersEvent("raymond"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            ShowDialogueBeat(
                "【转折 · 雷蒙房间 · 代写设局信】\n红酒和煎血肠冒着油气。雷蒙把信纸和钢笔推过来：『你念过书，帮我写封信骂她又哄她回来，我要当面给她点颜色看看。算兄弟帮个忙，写不写？』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "『没什么理由不写。』—— 执笔替雷蒙写下诱骗信",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ViolentComplicity, ideologicalFriction: true);
                            Engine.AddEvidence("E08_RAYMOND_LETTER", Engine.GetDayWeekdayLabel(), "受雷蒙之托随手代写一封诱骗情妇回来的信", "恶棍团伙的幕后军师！亲手设局引诱受害者兄长复仇，铁证如山的预谋！", "雷蒙");
                            CompleteAlgiersEvent("raymond");
                        }),
                    MakeChoice(
                        "放下钢笔：『这是你自己的烂摊子，我不想沾暴力。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            CompleteAlgiersEvent("raymond");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleBossActivity()
        {
            var bond = Engine.Bonds[NpcId.Boss];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Boss);
                ShowDialogueBeat(
                    "【货运行老板 · 港口办事处】\n窗外传来吊机与货轮的汽笛。你核对了四个小时提单，老板从玻璃窗后打量你许久，说下周有一次重要调动要和你谈。",
                    new List<ChoiceSpec>
                    {
                        MakeChoice("合上账簿下班离开", false, () => CompleteAlgiersEvent("boss"))
                    },
                    Engine.SensoryHeat);
                return;
            }

            ShowDialogueBeat(
                "【转折 · 巴黎调职提议】\n老板靠在皮椅里敲着桌面：『公司准备在巴黎开新办事处，我打算派你去。这是改变人生、步步高升的好机会——你不觉得兴奋吗？』",
                new List<ChoiceSpec>
                {
                    MakeChoice(
                        "平静回应：『人是不可能真正改变生活的，留在这儿或去巴黎都一样。』",
                        false,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            Engine.AddEvidence("E06_PARIS", Engine.GetDayWeekdayLabel(), "婉拒巴黎升迁，坦言生活在哪里都差不多", "毫无世俗上进心与正常情感的怪胎！", "货运行老板");
                            CompleteAlgiersEvent("boss");
                        }),
                    MakeChoice(
                        "扬起热情笑容：『太感谢栽培了！我梦寐以求去巴黎大展宏图！』",
                        true,
                        () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.RegimeConformity, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-1, 0, 3);
                            CompleteAlgiersEvent("boss");
                        })
                },
                Engine.SensoryHeat,
                presentation: ChoicePresentation.TornPaper);
        }

        private void HandleBalconySleep()
        {
            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
            audioDirector?.PlayCigaretteDraw();
            ShowDialogueBeat(
                CamusNarrativeBank.GetBalconySolitudeLine(Engine.CurrentDay),
                new List<ChoiceSpec>
                {
                    MakeChoice("抽完烟，直接睡到下一时段", false, () => CompleteAlgiersEvent("balcony"))
                },
                Engine.SensoryHeat);
        }

        private void CompleteAlgiersEvent(string eventId)
        {
            string norm = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            if (!string.IsNullOrEmpty(norm) && norm != "balcony")
            {
                _completedTodayEvents.Add(norm);
            }
            _algiersEventActive = false;
            _checkLookAway = false;
            ConsumeSlotAndContinue();
        }

        private void ConsumeSlotAndContinue()
        {
            bool moreSlotsToday = Engine.SpendSlot();
            if (!moreSlotsToday)
            {
                if (Engine.CurrentDay >= 23)
                {
                    ResolveDay23Gate();
                    return;
                }

                // Condensed 21-day summer rhythm reaching Day 23 with escalating Mediterranean heat
                int jump = Engine.CurrentDay < 9 ? 5 : Engine.CurrentDay < 17 ? 5 : (23 - Engine.CurrentDay);
                Engine.AdvanceToNextDay(Mathf.Max(1, jump));
                _completedTodayEvents.Clear();
                _trackedAlgiersEventId = null;

                ApplyAlgiersDaySunlight();
                audioDirector?.PlayCalendarFlip();
                ui?.ShowDayTransition(
                    Engine.GetDayWeekdayLabel(),
                    Engine.CurrentTemperatureC,
                    CamusNarrativeBank.GetDayTransitionSubline(Engine.CurrentDay, Engine.CurrentTemperatureC));
            }

            vertigoDirector?.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
            audioDirector?.SetPhysiologicalState(Engine.SensoryHeat, 0f, false);
            ui?.SetHudDayInfo(Engine.GetDayWeekdayLabel(), Engine.CurrentTemperatureC, Engine.RemainingSlotsToday);
            RefreshAlgiersEventMarkers();

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ShowAlgiersStreetExplorationHint();
        }

        private void ResolveDay23Gate()
        {
            EndingId earlyRoute = Engine.EvaluatePreBeachRoute();
            if (earlyRoute != EndingId.None)
            {
                _day23EndingPending = true;
                _calendarOpen = false;
                _algiersEventActive = true;
                playerController?.SetControlMode(false, true);
                worldInteractor?.SetEnabled(false);
                handsAnimator?.SetHeldItem(HeldItemMode.None);

                if (earlyRoute == EndingId.DarkSea_2)
                {
                    // Poetically restrained, non-graphic Route 2 resolution
                    vertigoDirector?.SetVertigoTarget(0.92f);
                    ordealController?.SetOrdealState(true, 0.30f, 0.85f, 0.08f, 1.5f);
                    audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
                    audioDirector?.SetPhysiologicalState(0.82f, 0.90f, false);
                    ShowDialogueBeat(
                        "【崩溃绝望线 · 无锚之夜】\n你早已看清了所有辞藻与礼仪的空壳，却在这座酷热的海滨城里找不到一双愿意留住你的手。午夜的潮声平稳起伏，你走下石阶，将倦意交付给深蓝静默的海面。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("走向静默的夜潮（进入终幕卷宗）", false, () => FinishWithEnding(EndingId.DarkSea_2))
                        },
                        0.90f,
                        presentation: ChoicePresentation.TornPaper);
                }
                else if (earlyRoute == EndingId.GreyParis_1B)
                {
                    vertigoDirector?.SetPassiveDesaturation(0.95f);
                    audioDirector?.SetPhysiologicalState(0.20f, 0.10f, false);
                    ShowDialogueBeat(
                        "【平庸麻木线 · 阴冷巴黎】\n你完美避开了失控的海滩与正午烈日，穿着笔挺西装登上北行的客轮。同事为你鼓掌，阳光与咸风却在舷窗外迅速褪成均匀的铅灰。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("收好船票（进入终幕卷宗）", false, () => FinishWithEnding(EndingId.GreyParis_1B))
                        },
                        0.20f,
                        presentation: ChoicePresentation.TornPaper);
                }
                else
                {
                    vertigoDirector?.SetPassiveDesaturation(1.0f);
                    audioDirector?.SetPhysiologicalState(0.18f, 0.08f, false);
                    ShowDialogueBeat(
                        "【平庸麻木线 · 永恒的周日】\n鲜艳的珊瑚红与钴蓝从街区悄然退潮。你坐在阳台椅子上，用铅笔整齐勾满下一周的广播节目单，从此不再追问任何『为什么』。",
                        new List<ChoiceSpec>
                        {
                            MakeChoice("翻到下一个周日（进入终幕卷宗）", false, () => FinishWithEnding(EndingId.EternalSunday_1A))
                        },
                        0.15f,
                        presentation: ChoicePresentation.TornPaper);
                }
                return;
            }

            StartBeachStage();
        }

        // =========================================================================
        // STAGE 3: 42°C BLINDING BEACH — EMBODIED HOLD-SPACE CONFRONTATION
        // =========================================================================

        private void StartBeachStage()
        {
            CurrentStage = GameStage.BeachClimax;
            _beachResolved = false;
            _catharsisActive = false;

            SetZoneActive(vigil: false, algiers: false, beach: true, court: false, prison: false);
            if (beachSkyMaterial != null) RenderSettings.skybox = beachSkyMaterial;
            else if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.84f, 0.42f);
                mainDirectionalLight.intensity = 1.85f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
            }

            if (beachPlayerSpawn != null)
            {
                playerController?.TeleportTo(beachPlayerSpawn.position, beachPlayerSpawn.eulerAngles.y, 2f);
            }

            _beachSpringAnchor = FindInteractableTransform(beachRoot, "beach_spring");

            playerController?.SetControlMode(true, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.34f, 0.80f, 0.08f, 1.55f);
            vertigoDirector?.SetBaseFov(66f);
            // Start in blazing high-saturation 42°C golden-orange beach; selective desaturation & vertigo surge on approach / hold-space climax!
            vertigoDirector?.SetVertigoImmediate(0.22f, 0.0f);

            handsAnimator?.SetHeldItem(HeldItemMode.Revolver);
            handsAnimator?.SetTremor(0.48f);

            audioDirector?.SetZoneAmbience(AudioZone.Beach);
            audioDirector?.SetPhysiologicalState(0.88f, 0.84f, false);
            ui?.ShowDayTransition("六月第 23 日 · 周日", 42, "马松海滩。日光像一面烧红的铁板压在头顶。");

            PresentBeachConfrontation(fromSpringInspection: false);
        }

        private void PresentBeachConfrontation(bool fromSpringInspection)
        {
            bool canTrueEnding = Engine.CanReachTrueEndingOnBeach();
            var choices = new List<ChoiceSpec>();

            if (canTrueEnding)
            {
                choices.Add(MakeChoice(
                    "【顶住热浪】认出老城见过的穆萨——垂下左轮，转身走向海风",
                    false,
                    TriggerBeachTrueEnding));

                choices.Add(MakeChoice(
                    "被烈日与刀芒吞没——扣下第一枪，停顿后再补四枪",
                    false,
                    TriggerBeachGunshotAndArrest));

                ArmHoldAction("[长按 空格键] 顶住 42°C 热浪阻尼，看清穆萨并垂下左轮", TriggerBeachTrueEnding);
            }
            else
            {
                choices.Add(MakeChoice(
                    "汗水灌进双眼，白金刀芒刺来——沉重扣下第一枪，接着又补了四枪",
                    false,
                    TriggerBeachGunshotAndArrest));

                ArmHoldAction("[长按 空格键] 酷暑眩晕中压下沉重的左轮扳机", TriggerBeachGunshotAndArrest);
            }

            string lead = fromSpringInspection
                ? "【42°C 海滩泉眼 · 刀锋反光】\n你已经走到礁石阴影边缘。滚烫的空气顶着胸口，手里的左轮发烫。"
                : "【第 23 日 · 42°C 马松海滩】\n赤红礁石前闪出一道刺眼白芒。可向前缓慢走近泉眼按 [E] 观察，或直接长按 [空格键] / 选择行动。";

            if (canTrueEnding)
            {
                lead += "\n<color=#00B4D8>（因你在老城见过穆萨且守住了本心，白光深处浮现出一张具体的面孔。）</color>";
            }

            ShowDialogueBeat(lead, choices, 0.98f, presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerBeachTrueEnding()
        {
            if (_beachResolved) return;
            _beachResolved = true;
            _catharsisActive = true;
            DisarmHoldAction();

            ordealController?.TriggerCatharsisBreak();
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(0f);
            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0f);
            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            ShowDialogueBeat(
                "【不可战胜的夏天】\n紧绷的扳机重压轰然散去。你认出了石影里的青年穆萨，将温热的左轮垂在身侧。潮湿清爽的海风重新扑在脸上，你听见远处玛丽与大海的声音。",
                new List<ChoiceSpec>
                {
                    MakeChoice("步回盛夏海风之中（开启终幕卷宗）", false, () => FinishWithEnding(EndingId.InvincibleSummer_4))
                },
                0.05f,
                presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerBeachGunshotAndArrest()
        {
            if (_beachResolved) return;
            _beachResolved = true;
            DisarmHoldAction();

            audioDirector?.PlayTriggerClick();
            audioDirector?.PlayGunshotEcho();
            handsAnimator?.TriggerRecoil();
            handsAnimator?.SetTremor(0.95f);

            Engine.AddEvidence(
                "E12_BEACH_SHOTS",
                "六月第23日 42°C 海滩",
                "在刺眼眩晕中扣下第一枪，停顿片刻后向倒下的躯体连补四枪",
                "如同在不幸之门上接连叩响的四声重击——冷血蓄意的补枪！",
                "法医与检察官");

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(false);

            ShowDialogueBeat(
                "【五声枪响】\n扳机松动了。清脆而震耳的爆裂声撕开正午的寂静，接着你又对着不动的人影补了四枪——仿佛在不幸之门上叩响了四下短促的重击。",
                new List<ChoiceSpec>
                {
                    MakeChoice("步入十一个月的铁窗与重罪法庭", false, StartPrisonCollapseAndTrial)
                },
                0.92f,
                presentation: ChoicePresentation.TornPaper);
        }

        // =========================================================================
        // STAGE 4: COLLAPSED PRISON CALENDAR -> MARIONETTE COURTROOM
        // =========================================================================

        private void StartPrisonCollapseAndTrial()
        {
            CurrentStage = GameStage.PrisonCollapseAndTrial;
            Engine.EnterPrisonCollapse(11);
            DisarmHoldAction();

            SetZoneActive(vigil: false, algiers: false, beach: false, court: true, prison: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.85f, 0.56f);
                mainDirectionalLight.intensity = 1.45f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(46f, -52f, 0f);
            }

            if (courtPlayerSpawn != null)
            {
                playerController?.TeleportTo(courtPlayerSpawn.position, courtPlayerSpawn.eulerAngles.y, 8f);
            }

            playerController?.SetControlMode(false, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.40f, 0.70f, 0.04f, 1.25f);
            vertigoDirector?.SetBaseFov(62f);
            vertigoDirector?.SetVertigoImmediate(0.0f, 0.0f);

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0.18f);

            audioDirector?.SetZoneAmbience(AudioZone.Courtroom);
            audioDirector?.SetPhysiologicalState(0.45f, 0.28f, false);

            // Stage 1 opens as sunlit terracotta courtroom; Marionette Theater spotlights & strings drop dramatically on Trial Beat 1!
            marionetteStage?.SetTheaterActive(false, 1.0f);

            _trialStep = 0;
            AdvanceTrialBeat();
        }

        private void AdvanceTrialBeat()
        {
            if (_trialStep == 0)
            {
                audioDirector?.PlayCalendarFlip();
                _calendarOpen = false;
                _prisonCalendarOpen = true;
                worldInteractor?.SetEnabled(false);

                ui?.ShowCalendar(Engine, new List<CalendarCardSpec>
                {
                    new CalendarCardSpec
                    {
                        id = "PrisonTrial",
                        locationTitle = "铁窗坍缩日历 · 十一个月无声翻过 → 重罪法庭开庭",
                        npcTag = "点击步入红木被告席",
                        summary = "海滩、餐馆、阳台与街车皆已被铁栅锁死。穹顶之上，银白提线正垂向法官、陪审团与检察官的肩头。",
                        accentColor = Palette.ProsecutorScarlet,
                        locked = false,
                        onSelect = () =>
                        {
                            _prisonCalendarOpen = false;
                            _calendarOpen = false;
                            ui?.HideCalendar();
                            worldInteractor?.SetEnabled(true);
                            audioDirector?.PlayGavelStrike();
                            audioDirector?.PlayPuppetSnap();
                            _trialStep = 1;
                            AdvanceTrialBeat();
                        }
                    }
                }, collapsedPrisonMode: true, onClose: null);
                return;
            }

            if (_trialStep == 1)
            {
                // Activate Marionette Theater (dark canopy + golden conical spotlights + cross-paddles + silver strings)
                // and surge selective emotional vertigo so walls drain while scarlet sash, red bandage & yellow hat blaze!
                marionetteStage?.SetTheaterActive(true, 1.0f);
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
                            marionetteStage?.AttachStringsToPlayerHands();
                            FinishWithEnding(EndingId.MarionetteMask_3C);
                        })
                };

                ShowDialogueBeat(
                    $"【提线木偶戏法庭 · 猩红绶带检察官】\n银白提线猛然扯起检察官的手臂：『诸位陪审员！此人{dynamicIndictment}』（可按 [E] 握紧被告栏观察自己的双手）",
                    choices,
                    0.85f,
                    silenceSeconds: 9.5f,
                    onSilence: () =>
                    {
                        Engine.RecordSilence("第二部 庭审", "面对动机盘问保持了彻底沉默", "狂妄拒绝为自己辩护的铁石心肠", "猩红绶带检察官");
                        audioDirector?.PlayGavelStrike();
                        _trialStep = 2;
                        AdvanceTrialBeat();
                    },
                    presentation: ChoicePresentation.TornPaper);
                return;
            }

            if (_trialStep == 2)
            {
                audioDirector?.PlayGavelStrike();
                audioDirector?.PlayPuppetSnap();
                marionetteStage?.SetTheaterActive(true, 1.15f);
                vertigoDirector?.SetVertigoTarget(0.92f);

                string reaction = Engine.BlamedTheSunInCourt
                    ? "旁听席爆发出整齐的干笑。法官木槌落下，以法兰西人民的名义宣判在公共广场执行断头台死刑。"
                    : "你的沉默让检察官更加振奋。法官提线微微一顿，木槌敲响，宣判死刑成立。";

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
        // STAGE 5: ZONE_PRISONCELL — STARRY NIGHT & CHAPLAIN CATHARSIS
        // =========================================================================

        private void StartPrisonCellChaplainStage()
        {
            CurrentStage = GameStage.PrisonCellChaplain;
            _chaplainResolved = false;
            _catharsisActive = false;
            DisarmHoldAction();

            bool hasPrisonZone = prisonRoot != null;
            SetZoneActive(vigil: false, algiers: false, beach: false, court: !hasPrisonZone, prison: hasPrisonZone);

            if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(0.55f, 0.72f, 1.0f);
                mainDirectionalLight.intensity = 0.70f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            }

            if (hasPrisonZone && prisonPlayerSpawn != null)
            {
                playerController?.TeleportTo(prisonPlayerSpawn.position, prisonPlayerSpawn.eulerAngles.y, -4f);
            }

            marionetteStage?.SetTheaterActive(false);
            playerController?.SetControlMode(hasPrisonZone, true);
            worldInteractor?.SetEnabled(true);
            ordealController?.SetOrdealState(true, 0.58f, 0.42f, 0.03f, 1.25f);
            vertigoDirector?.SetBaseFov(60f);
            vertigoDirector?.SetVertigoTarget(0.38f);

            handsAnimator?.SetHeldItem(HeldItemMode.None);
            handsAnimator?.SetTremor(0.24f);

            audioDirector?.SetZoneAmbience(AudioZone.PrisonNight);
            audioDirector?.SetPhysiologicalState(0.45f, 0.42f, false);
            ui?.ShowDayTransition("死囚牢房 · 黎明前", 24, "高窗外星海明亮。可按 [E] 仰望星空，或直面走入牢房的神父。");

            ArmHoldAction("[长按 空格键] 冲破最后一层虚妄——向神父倾泻唯一的爆发", TriggerChaplainCatharsisBurst);

            var choices = new List<ChoiceSpec>
            {
                MakeChoice(
                    "【唯一爆发】揪住神父领口怒吼！挣脱一切虚妄，向星海温柔的冷漠敞开心扉",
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
                        marionetteStage?.AttachStringsToPlayerHands();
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
                        vertigoDirector?.SetVertigoTarget(0f);
                        FinishWithEnding(Engine.EvaluateTrialEnding());
                    })
            };

            ShowDialogueBeat(
                "【死囚牢房 · 黎明前的神父】\n神父未经允许推门进来，声音温软却步步紧逼，要你在石头缝里看见神明的面孔、祈求并不存在的来生。压抑了整整一夏的滞重在胸口绷到极限……（可先按 [E] 仰望星空铁窗，或长按 [空格键] 爆发）",
                choices,
                0.55f,
                presentation: ChoicePresentation.TornPaper);
        }

        private void TriggerChaplainCatharsisBurst()
        {
            if (_chaplainResolved) return;
            _chaplainResolved = true;
            _catharsisActive = true;
            DisarmHoldAction();

            Engine.BurstAtChaplain = true;
            ordealController?.TriggerCatharsisBreak();
            vertigoDirector?.SetVertigoTarget(0f);
            vertigoDirector?.SetPassiveDesaturation(0f);
            handsAnimator?.SetTremor(0f);

            audioDirector?.SetPhysiologicalState(0f, 0f, catharsisActive: true);
            audioDirector?.TriggerCatharsisChord();

            if (starSkyAnchor != null)
            {
                playerController?.SmoothLookAt(starSkyAnchor.position, 0.8f);
            }

            EndingId resolved = Engine.EvaluateTrialEnding();
            string epilogue = resolved == EndingId.GentleIndifference_3A
                ? "【温柔的冷漠】\n狱警拉开了神父。所有的愤怒与沉滞一扫而空，星光与海港的夏夜气息涌进牢房。你望着满天繁星，感到世界如此亲切、与你如此相像——你曾经幸福，现在依然幸福。"
                : "【孤岛回响】\n你把所有空洞的祈祷吼出了铁门，石室重新归于寂静。没有亲友的证词留在走廊里，唯有你独自清醒地迎向黎明。";

            ShowDialogueBeat(
                epilogue,
                new List<ChoiceSpec>
                {
                    MakeChoice("合上这一夏的呼吸（开启司法卷宗）", false, () => FinishWithEnding(resolved))
                },
                0.05f,
                presentation: ChoicePresentation.TornPaper);
        }

        // =========================================================================
        // PHYSICAL 3D WORLD INTERACTION DISPATCH ([E])
        // =========================================================================

        private void HandleWorldInteraction(WorldInteractable target)
        {
            if (target == null || _pauseOpen || _calendarOpen || _algiersEventActive) return;

            // 1. Check P5 Walk-Up Algiers Street Hub Event Spots first!
            if (CurrentStage == GameStage.AlgiersBalconyCalendar && CamusNarrativeBank.IsAlgiersEventId(target.interactId))
            {
                audioDirector?.PlayInteractChime();
                TriggerAlgiersEventById(target.interactId);
                return;
            }

            // 2. General physical sensory inspection across all 5 zones
            if (!CamusNarrativeBank.TryGetInspection(
                    target.interactId,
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

            if (CurrentStage == GameStage.AlgiersBalconyCalendar && !_algiersEventActive)
            {
                ShowAlgiersStreetExplorationHint(insp.sensoryLine);
            }
            else
            {
                // Update subtitle prose only so active choices and silence countdown remain intact
                ui?.UpdateSubtitleTextOnly(insp.sensoryLine);
            }
        }

        // =========================================================================
        // ENDING & UTILITIES
        // =========================================================================

        private void FinishWithEnding(EndingId ending)
        {
            ResolvedEnding = ending;
            CurrentStage = GameStage.JudicialDossier;
            _calendarOpen = false;
            _prisonCalendarOpen = false;
            _algiersEventActive = false;
            _day23EndingPending = false;
            DisarmHoldAction();

            if (ending == EndingId.MarionetteMask_3C)
            {
                marionetteStage?.AttachStringsToPlayerHands();
            }

            playerController?.SetControlMode(false, false);
            worldInteractor?.SetEnabled(false);
            ordealController?.SetOrdealState(false);
            ui?.CancelActiveChoiceTransition();
            ui?.HideInteractPrompt();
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

        private string CurrentStageLabel()
        {
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil: return "序章 · 马朗戈养老院 [WASD 移动 · E 观察 · 1/2 抉择 · Esc 暂停]";
                case GameStage.AlgiersBalconyCalendar: return $"第一部 · {Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C [WASD 走近标记按 E · M/Tab 地图 · Esc 暂停]";
                case GameStage.BeachClimax: return "第23日 · 42°C 马松海滩 [长按 空格键 或 1/2 抉择 · Esc 暂停]";
                case GameStage.PrisonCollapseAndTrial: return "第二部 · 提线木偶戏法庭 [E 握被告栏 · 1/2 抉择 · Esc 暂停]";
                case GameStage.PrisonCellChaplain: return "终幕 · 死囚牢房星空 [E 仰望星空 · 长按 空格键 爆发 · Esc 暂停]";
                default: return "";
            }
        }
    }
}
