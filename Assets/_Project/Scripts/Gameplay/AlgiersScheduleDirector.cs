using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Outstander.Core;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    public enum AlgiersTimeOfDay
    {
        MorningReunion,
        MiddaySun,
        WeekdayAfternoon,
        SaturdayDusk,
        Day11Night
    }

    /// <summary>
    /// Synchronizes the 3D Algiers Street Hub and Courtroom Witnesses with HiddenNarrativeEngine's
    /// 18-day calendar, weekly NPC schedules, time-of-day lighting/streetlamps, Day 11 lost dog state,
    /// Trial Beat 2 dynamic witness stand, and Ending 3D 3-years-later sunlit reunion.
    /// </summary>
    public class AlgiersScheduleDirector : MonoBehaviour
    {
        [Header("Scene Roots & Lighting")]
        public Transform algiersRoot;
        public Transform courtRoot;
        public Light mainDirectionalLight;
        public Material daySkyMaterial;
        public Material nightSkyMaterial;

        public AlgiersTimeOfDay CurrentTimeOfDay { get; private set; } = AlgiersTimeOfDay.WeekdayAfternoon;

        private struct NpcBinding
        {
            public NpcId id;
            public string eventKey;
            public string objectName;
            public GameObject npcObject;
            public GameObject markerObject;
            public Vector3 defaultLocalPos;
            public Quaternion defaultLocalRot;
        }

        private readonly Dictionary<NpcId, NpcBinding> _npcs = new Dictionary<NpcId, NpcBinding>();
        private readonly List<Light> _streetLampLights = new List<Light>();
        private Light _celesteCafeGlow;
        private Light _salamanoPorchLight;
        private Light _oldTownKeroseneLight;
        private GameObject _balconyMarker;
        private GameObject _salamanoDog;
        private GameObject _salamanoGriefChair;
        private GameObject _tramShadowFigures;
        private DynamicLeashRenderer _salamanoLeash;

        // Canonical V3 Belcourt 3-Tier Coastal Town Dynamic Relocation Anchors (Local to Zone_AlgiersBalcony @ (0,0,420))
        private static readonly Vector3 V3MarieJettyLocalPos = new Vector3(-62.0f, 0.55f, 54.8f);
        private static readonly Vector3 V3MarieCinemaLocalPos = new Vector3(7.5f, 0.03f, 11.4f);
        private static readonly Vector3 V3CelesteTerraceLocalPos = new Vector3(16.8f, 0.03f, 11.6f);
        private static readonly Vector3 V3RobotCafeLocalPos = new Vector3(19.8f, 0.03f, 12.2f);
        private static readonly Vector3 V3RobotTramLocalPos = new Vector3(-19.5f, 0.03f, -7.2f);
        private static readonly Vector3 V3RaymondBilliardLocalPos = new Vector3(26.6f, 0.03f, 11.5f);
        private static readonly Vector3 V3RaymondTramShadowLocalPos = new Vector3(-21.8f, 0.03f, -7.5f);
        private static readonly Vector3 V3RaymondUpstairsLocalPos = new Vector3(6.2f, 4.35f, -11.4f);
        private static readonly Vector3 V3SalamanoAlleyLocalPos = new Vector3(-28.5f, 0.03f, -16.8f);
        private static readonly Vector3 V3SalamanoDoorwayLocalPos = new Vector3(-34.0f, 0.03f, -22.8f);
        private static readonly Vector3 V3BossPierLocalPos = new Vector3(74.5f, 0.06f, 32.0f);
        private static readonly Vector3 V3CasbahKeroseneLightLocalPos = new Vector3(-31.82f, 2.85f, -23.35f);

        private Transform _marieJettyAnchor;
        private Transform _marieCinemaAnchor;
        private Transform _celesteTerraceAnchor;
        private Transform _raymondBilliardAnchor;
        private Transform _raymondTramShadowAnchor;
        private Transform _raymondUpstairsAnchor;
        private Transform _robotCafeAnchor;
        private Transform _robotTramAnchor;
        private Transform _salamanoAlleyAnchor;
        private Transform _salamanoDoorwayAnchor;
        private Transform _bossPierAnchor;
        private Transform _apartmentStepsAnchor;
        private bool _isV3Layout;
        private bool _initialized;

        public void Initialize(
            Transform algiersZoneRoot,
            Transform courtZoneRoot,
            Light sunLight,
            Material daySky,
            Material nightSky)
        {
            algiersRoot = algiersZoneRoot;
            courtRoot = courtZoneRoot;
            mainDirectionalLight = sunLight;
            daySkyMaterial = daySky;
            nightSkyMaterial = nightSky;
            _initialized = false;
            EnsureDiscovered();
        }

        public void EnsureDiscovered()
        {
            if (_initialized || algiersRoot == null) return;
            _initialized = true;
            _npcs.Clear();
            _streetLampLights.Clear();

            RegisterNpc(NpcId.Marie, "marie", "Street_Marie");
            RegisterNpc(NpcId.Celeste, "celeste", "Street_Celeste");
            RegisterNpc(NpcId.RobotWoman, "robot", "Street_RobotWoman");
            RegisterNpc(NpcId.Salamano, "salamano", "Street_Salamano");
            RegisterNpc(NpcId.Raymond, "raymond", "Street_Raymond");
            RegisterNpc(NpcId.Boss, "boss", "Street_Boss");

            Transform balMarker = FindChildByName(algiersRoot, "P5Marker_event_balcony");
            _balconyMarker = balMarker != null ? balMarker.gameObject : null;

            Transform shadowT = FindChildByName(algiersRoot, "Algiers_TramShadowFigures");
            _tramShadowFigures = shadowT != null ? shadowT.gameObject : null;

            _marieJettyAnchor        = FindChildByName(algiersRoot, "MarieJettyAnchor");
            _marieCinemaAnchor       = FindChildByName(algiersRoot, "MarieCinemaAnchor");
            _celesteTerraceAnchor    = FindChildByName(algiersRoot, "CelesteTerraceAnchor");
            _raymondBilliardAnchor   = FindChildByName(algiersRoot, "RaymondBilliardAnchor");
            _raymondTramShadowAnchor = FindChildByName(algiersRoot, "RaymondTramShadowAnchor");
            _raymondUpstairsAnchor   = FindChildByName(algiersRoot, "RaymondUpstairsAnchor");
            _robotCafeAnchor         = FindChildByName(algiersRoot, "RobotCafeAnchor");
            _robotTramAnchor         = FindChildByName(algiersRoot, "RobotTramAnchor");
            _salamanoAlleyAnchor     = FindChildByName(algiersRoot, "SalamanoAlleyAnchor");
            _salamanoDoorwayAnchor   = FindChildByName(algiersRoot, "SalamanoDoorwayAnchor");
            _bossPierAnchor          = FindChildByName(algiersRoot, "BossPierAnchor");
            _apartmentStepsAnchor    = FindChildByName(algiersRoot, "V3_Apartment_Steps")
                                    ?? FindChildByName(algiersRoot, "V3_Apartment_WhiteSteps");
            _isV3Layout              = FindChildByName(algiersRoot, "V3_RueDeLyon_Balcony") != null
                                    || _apartmentStepsAnchor != null
                                    || algiersRoot.position.z >= 400f;

            if (_npcs.TryGetValue(NpcId.Salamano, out var sal) && sal.npcObject != null)
            {
                Transform dogT = FindChildByName(sal.npcObject.transform, "Char_SalamanoDog")
                    ?? FindChildByName(algiersRoot, "Char_SalamanoDog");
                _salamanoDog = dogT != null ? dogT.gameObject : null;
                Transform chairT = FindChildByName(sal.npcObject.transform, "SalamanoGriefChair");
                _salamanoGriefChair = chairT != null ? chairT.gameObject : null;
                _salamanoLeash = sal.npcObject.GetComponentInChildren<DynamicLeashRenderer>(true)
                    ?? algiersRoot.GetComponentInChildren<DynamicLeashRenderer>(true);
            }

            var lights = algiersRoot.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null) continue;
                if (l.name.StartsWith("StreetLampLight_", StringComparison.OrdinalIgnoreCase))
                {
                    _streetLampLights.Add(l);
                }
                else if (string.Equals(l.name, "CafeCelesteWarmLight", StringComparison.OrdinalIgnoreCase))
                {
                    _celesteCafeGlow = l;
                }
                else if (string.Equals(l.name, "SalamanoPorchLight", StringComparison.OrdinalIgnoreCase))
                {
                    _salamanoPorchLight = l;
                }
                else if (string.Equals(l.name, "OldTownKeroseneLight", StringComparison.OrdinalIgnoreCase))
                {
                    _oldTownKeroseneLight = l;
                }
            }
        }

        private void RegisterNpc(NpcId id, string eventKey, string objectName)
        {
            Transform npcT = FindChildByName(algiersRoot, objectName);
            Transform markerT = FindChildByName(algiersRoot, $"P5Marker_event_{eventKey}");
            if (npcT == null) return;

            _npcs[id] = new NpcBinding
            {
                id = id,
                eventKey = eventKey,
                objectName = objectName,
                npcObject = npcT.gameObject,
                markerObject = markerT != null ? markerT.gameObject : null,
                defaultLocalPos = npcT.localPosition,
                defaultLocalRot = npcT.localRotation
            };
        }

        public AlgiersTimeOfDay ResolveTimeOfDay(HiddenNarrativeEngine engine, bool isEndingReunion = false)
        {
            if (isEndingReunion) return AlgiersTimeOfDay.MorningReunion;
            if (engine == null) return AlgiersTimeOfDay.WeekdayAfternoon;

            if (engine.CurrentDay == 11 && engine.Day11IncidentResolved)
            {
                return AlgiersTimeOfDay.Day11Night;
            }
            if (engine.CurrentDay == 10 || engine.CurrentDay == 17)
            {
                return engine.RemainingSlotsToday >= 2
                    ? AlgiersTimeOfDay.MiddaySun
                    : AlgiersTimeOfDay.SaturdayDusk;
            }
            return AlgiersTimeOfDay.WeekdayAfternoon;
        }

        /// <summary>
        /// Updates 3D NPC visibility, placement shifts, Day 11 lost-dog state, P5 markers,
        /// skybox, directional light, ambient trilight, fog, and streetlamps for the current calendar state.
        /// </summary>
        public void RefreshAlgiersWorldForCurrentTime(
            HiddenNarrativeEngine engine,
            HashSet<string> completedToday = null,
            string trackedEventId = null,
            bool isEndingReunion = false)
        {
            EnsureDiscovered();
            if (algiersRoot == null) return;

            CurrentTimeOfDay = ResolveTimeOfDay(engine, isEndingReunion);
            ApplyAlgiersLightingForTimeOfDay(CurrentTimeOfDay, engine != null ? engine.CurrentDay : 5);

            if (isEndingReunion)
            {
                ApplyEnding3DReunionLayout();
                return;
            }

            if (engine == null) return;

            bool isEveningOrNight = CurrentTimeOfDay == AlgiersTimeOfDay.SaturdayDusk || CurrentTimeOfDay == AlgiersTimeOfDay.Day11Night;
            bool dogLost = engine.CurrentDay >= 11 && engine.Day11IncidentResolved;

            // Activate dark-shadow smoking silhouettes opposite Tram/Bus Stop on Raymond Beat 2 or Days 11-17
            bool showTramShadows = engine.Bonds[NpcId.Raymond].casualHangouts == 1
                || (engine.CurrentDay >= 11 && engine.CurrentDay <= 17);
            if (_tramShadowFigures != null)
            {
                _tramShadowFigures.SetActive(showTramShadows);
            }

            foreach (var kv in _npcs)
            {
                NpcId npc = kv.Key;
                NpcBinding b = kv.Value;
                if (b.npcObject == null) continue;

                var bond = engine.Bonds[npc];
                // Restore baseline placement before canonical story-beat relocation
                b.npcObject.transform.localPosition = b.defaultLocalPos;
                b.npcObject.transform.localRotation = b.defaultLocalRot;

                var interactable = b.npcObject.GetComponent<WorldInteractable>();
                var pose = b.npcObject.GetComponentInChildren<ActorPoseInitializer>(true);

                // 1:1 Canonical V3 Belcourt 3-Tier Dynamic Relocation (Manifest §1.3)
                if (npc == NpcId.Raymond)
                {
                    if (bond.CanTriggerMilestone)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _raymondUpstairsAnchor, V3RaymondUpstairsLocalPos, -90f);
                        interactable?.Configure("event_raymond", "雷蒙 · 公寓二楼走廊（血肠与红酒）");
                    }
                    else if (bond.casualHangouts == 1)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _raymondTramShadowAnchor, V3RaymondTramShadowLocalPos, 15f);
                        interactable?.Configure("event_raymond", "雷蒙 · 里昂街电车站阴影");
                    }
                    else
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _raymondBilliardAnchor, V3RaymondBilliardLocalPos, 172f);
                        interactable?.Configure("event_raymond", "雷蒙 · 街角台球吧");
                    }
                }
                else if (npc == NpcId.RobotWoman)
                {
                    bool atTramStop = bond.casualHangouts == 1 && !bond.IsFinalized;
                    if (atTramStop)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _robotTramAnchor, V3RobotTramLocalPos, 25f);
                        interactable?.Configure("event_robot", "自动人偶女人 · 里昂街电车站");
                        if (pose != null)
                        {
                            pose.SetDefaultState("Idle_Stand");
                            pose.SetSeatedMode(false, Vector3.zero);
                            if (Application.isPlaying && b.npcObject.activeInHierarchy) pose.PlayState("Idle_Stand", 0.2f);
                        }
                    }
                    else
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _robotCafeAnchor, V3RobotCafeLocalPos, -165f);
                        interactable?.Configure("event_robot", "自动人偶女人 · 塞莱斯特餐馆临窗");
                        if (pose != null)
                        {
                            pose.SetDefaultState("Idle_Sit");
                            pose.SetSeatedMode(true, new Vector3(0f, -0.015f, 0.06f));
                            if (Application.isPlaying && b.npcObject.activeInHierarchy) pose.PlayState("Idle_Sit", 0.2f);
                        }
                    }
                }
                else if (npc == NpcId.Marie)
                {
                    bool atCinema = (bond.casualHangouts == 1 || bond.casualHangouts == 2) && !bond.CanTriggerMilestone && !bond.IsFinalized;
                    if (atCinema)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _marieCinemaAnchor, V3MarieCinemaLocalPos, 180f);
                        interactable?.Configure("event_marie", "玛丽 · 费尔南德尔滑稽影院街角");
                    }
                    else
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _marieJettyAnchor, V3MarieJettyLocalPos, 180f);
                        interactable?.Configure("event_marie", "玛丽 · 西湾浴场栈桥与浮筏");
                    }
                }
                else if (npc == NpcId.Celeste)
                {
                    if (_celesteTerraceAnchor != null || _isV3Layout)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _celesteTerraceAnchor, V3CelesteTerraceLocalPos, 180f);
                    }
                    interactable?.Configure("event_celeste", "塞莱斯特 · 街角餐馆露台");
                }
                else if (npc == NpcId.Salamano)
                {
                    if (dogLost)
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _salamanoDoorwayAnchor, V3SalamanoDoorwayLocalPos, 18f);
                        interactable?.Configure("event_salamano", "老萨拉马诺 · 老城煤油灯拱巷（失狗之夜）");
                    }
                    else
                    {
                        ApplyAnchorOrFallback(b.npcObject.transform, _salamanoAlleyAnchor, V3SalamanoAlleyLocalPos, 12f);
                        interactable?.Configure("event_salamano", "老萨拉马诺与狗 · 老城卡斯巴拱巷");
                    }
                }
                else if (npc == NpcId.Boss)
                {
                    ApplyAnchorOrFallback(b.npcObject.transform, _bossPierAnchor, V3BossPierLocalPos, -145f);
                    interactable?.Configure("event_boss", "货运行老板 · 东港货运码头办事处");
                }

                bool completedNow = completedToday != null && completedToday.Contains(b.eventKey);
                bool available =
                    !bond.IsFinalized &&
                    !completedNow &&
                    engine.IsNpcAvailableOnDay(npc, engine.CurrentDay, out _);

                // Boss is only present during daytime weekday / Saturday Slot 1 hours
                if (npc == NpcId.Boss && isEveningOrNight)
                {
                    available = false;
                }

                b.npcObject.SetActive(available);

                if (b.markerObject != null)
                {
                    b.markerObject.transform.localPosition = b.npcObject.transform.localPosition + Vector3.up * 2.45f;
                    b.markerObject.SetActive(available);
                    if (!string.Equals(b.eventKey, trackedEventId, StringComparison.OrdinalIgnoreCase))
                    {
                        b.markerObject.transform.localScale = Vector3.one;
                    }
                }
            }

            if (_balconyMarker != null)
            {
                _balconyMarker.SetActive(true);
            }

            // Day 11+ Lost Dog: hide Char_SalamanoDog & leash cleanly, switch Salamano to stooped grief posture (Walk_Stooped) grounded on y=0.03!
            if (_salamanoDog != null)
            {
                _salamanoDog.SetActive(!dogLost);
            }
            if (_salamanoGriefChair != null)
            {
                _salamanoGriefChair.SetActive(false);
            }
            if (_salamanoLeash != null)
            {
                _salamanoLeash.UpdateLeashNow();
                if (dogLost)
                {
                    var lr = _salamanoLeash.GetComponent<LineRenderer>();
                    if (lr != null) lr.enabled = false;
                }
            }

            if (_npcs.TryGetValue(NpcId.Salamano, out var salBinding) && salBinding.npcObject != null)
            {
                Vector3 salPos = salBinding.npcObject.transform.localPosition;
                salPos.y = 0.03f;
                salBinding.npcObject.transform.localPosition = salPos;

                var pose = salBinding.npcObject.GetComponentInChildren<ActorPoseInitializer>(true);
                if (pose != null)
                {
                    string targetState = dogLost ? "Walk_Stooped" : "Idle_Stand";
                    pose.SetDefaultState(targetState);
                    pose.SetSeatedMode(false, Vector3.zero);
                    if (Application.isPlaying && salBinding.npcObject.activeInHierarchy)
                    {
                        pose.PlayState(targetState, 0.25f);
                    }
                }
            }
        }

        private void ApplyAnchorOrFallback(Transform target, Transform anchor, Vector3 v3FallbackLocalPos, float v3FallbackYaw)
        {
            if (target == null) return;
            if (anchor != null)
            {
                target.localPosition = anchor.localPosition;
                target.localRotation = anchor.localRotation;
            }
            else if (_isV3Layout)
            {
                target.localPosition = v3FallbackLocalPos;
                target.localRotation = Quaternion.Euler(0f, v3FallbackYaw, 0f);
            }
        }

        private void ApplyEnding3DReunionLayout()
        {
            if (_tramShadowFigures != null) _tramShadowFigures.SetActive(false);

            bool hasV3Steps = _apartmentStepsAnchor != null && algiersRoot != null;

            foreach (var kv in _npcs)
            {
                var b = kv.Value;
                if (b.markerObject != null) b.markerObject.SetActive(false);
                if (b.npcObject == null) continue;

                bool keep = kv.Key == NpcId.Marie || kv.Key == NpcId.Celeste || kv.Key == NpcId.Salamano;
                b.npcObject.SetActive(keep);
                if (!keep) continue;

                // Position Marie, Celeste, and Salamano (+ newly adopted dog) waving warmly in golden morning sun ahead of the white apartment steps!
                if (hasV3Steps)
                {
                    if (kv.Key == NpcId.Marie)
                    {
                        b.npcObject.transform.position = _apartmentStepsAnchor.TransformPoint(new Vector3(-1.35f, 0.03f, 3.15f));
                        b.npcObject.transform.rotation = _apartmentStepsAnchor.rotation * Quaternion.Euler(0f, 16f, 0f);
                    }
                    else if (kv.Key == NpcId.Celeste)
                    {
                        b.npcObject.transform.position = _apartmentStepsAnchor.TransformPoint(new Vector3(0.05f, 0.03f, 2.75f));
                        b.npcObject.transform.rotation = _apartmentStepsAnchor.rotation;
                    }
                    else if (kv.Key == NpcId.Salamano)
                    {
                        b.npcObject.transform.position = _apartmentStepsAnchor.TransformPoint(new Vector3(1.50f, 0.03f, 3.25f));
                        b.npcObject.transform.rotation = _apartmentStepsAnchor.rotation * Quaternion.Euler(0f, -18f, 0f);
                    }
                }
                else
                {
                    if (kv.Key == NpcId.Marie)
                    {
                        b.npcObject.transform.localPosition = new Vector3(-1.35f, 0.03f, -15.85f);
                        b.npcObject.transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
                    }
                    else if (kv.Key == NpcId.Celeste)
                    {
                        b.npcObject.transform.localPosition = new Vector3(0.05f, 0.03f, -16.25f);
                        b.npcObject.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    }
                    else if (kv.Key == NpcId.Salamano)
                    {
                        b.npcObject.transform.localPosition = new Vector3(1.50f, 0.03f, -15.75f);
                        b.npcObject.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
                    }
                }

                var pose = b.npcObject.GetComponentInChildren<ActorPoseInitializer>(true);
                if (pose != null)
                {
                    pose.SetDefaultState("NPC_Wave_Greet");
                    pose.SetSeatedMode(false, Vector3.zero);
                    if (Application.isPlaying) pose.PlayState("NPC_Wave_Greet", 0.2f);
                }
            }

            if (_balconyMarker != null) _balconyMarker.SetActive(false);
            if (_salamanoGriefChair != null) _salamanoGriefChair.SetActive(false);
            if (_salamanoDog != null) _salamanoDog.SetActive(true);
            if (_salamanoLeash != null) _salamanoLeash.UpdateLeashNow();
        }

        private void ApplyAlgiersLightingForTimeOfDay(AlgiersTimeOfDay tod, int day)
        {
            float heatT = Mathf.InverseLerp(3f, 18f, day);
            bool lampsOn = tod == AlgiersTimeOfDay.SaturdayDusk || tod == AlgiersTimeOfDay.Day11Night;
            bool cafeGlowOn = tod == AlgiersTimeOfDay.SaturdayDusk || tod == AlgiersTimeOfDay.Day11Night;
            bool porchGlowOn = tod == AlgiersTimeOfDay.Day11Night;

            for (int i = 0; i < _streetLampLights.Count; i++)
            {
                if (_streetLampLights[i] == null) continue;
                _streetLampLights[i].enabled = lampsOn;
                _streetLampLights[i].intensity = tod == AlgiersTimeOfDay.Day11Night ? 6.2f : 4.8f;
            }
            if (_celesteCafeGlow != null)
            {
                _celesteCafeGlow.enabled = cafeGlowOn;
                _celesteCafeGlow.intensity = tod == AlgiersTimeOfDay.SaturdayDusk ? 6.5f : 4.5f;
            }
            if (_salamanoPorchLight != null)
            {
                _salamanoPorchLight.enabled = porchGlowOn;
                _salamanoPorchLight.intensity = 6.2f;
            }
            if (_oldTownKeroseneLight != null)
            {
                if (_isV3Layout && algiersRoot != null)
                {
                    Vector3 curLocal = algiersRoot.InverseTransformPoint(_oldTownKeroseneLight.transform.position);
                    if ((curLocal - V3CasbahKeroseneLightLocalPos).sqrMagnitude > 16f)
                    {
                        _oldTownKeroseneLight.transform.position = algiersRoot.TransformPoint(V3CasbahKeroseneLightLocalPos);
                    }
                }
                _oldTownKeroseneLight.enabled = lampsOn;
                _oldTownKeroseneLight.intensity = tod == AlgiersTimeOfDay.Day11Night ? 8.2f : 5.4f;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;

            switch (tod)
            {
                case AlgiersTimeOfDay.MorningReunion:
                    if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
                    RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.72f;
                    RenderSettings.ambientEquatorColor = Palette.WarmPlaster * 0.56f;
                    RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.45f;
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = new Color(0.62f, 0.84f, 0.98f);
                    RenderSettings.fogDensity = 0.0042f;
                    if (mainDirectionalLight != null)
                    {
                        mainDirectionalLight.color = new Color(1.0f, 0.96f, 0.84f);
                        mainDirectionalLight.intensity = 1.62f;
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
                    }
                    break;

                case AlgiersTimeOfDay.MiddaySun:
                    if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
                    RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.70f;
                    RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.54f;
                    RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = new Color(0.76f, 0.86f, 0.94f);
                    RenderSettings.fogDensity = 0.0052f;
                    if (mainDirectionalLight != null)
                    {
                        mainDirectionalLight.color = Color.Lerp(new Color(1f, 0.95f, 0.80f), new Color(1f, 0.84f, 0.52f), heatT);
                        mainDirectionalLight.intensity = Mathf.Lerp(1.58f, 1.88f, heatT);
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(66f, -26f, 0f);
                    }
                    break;

                case AlgiersTimeOfDay.SaturdayDusk:
                    if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
                    RenderSettings.ambientSkyColor = new Color(0.32f, 0.40f, 0.72f);
                    RenderSettings.ambientEquatorColor = new Color(0.86f, 0.46f, 0.28f);
                    RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.85f;
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = new Color(0.68f, 0.44f, 0.38f);
                    RenderSettings.fogDensity = 0.0068f;
                    if (mainDirectionalLight != null)
                    {
                        mainDirectionalLight.color = new Color(1.0f, 0.62f, 0.34f);
                        mainDirectionalLight.intensity = 1.15f;
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(19f, -68f, 0f);
                    }
                    break;

                case AlgiersTimeOfDay.Day11Night:
                    if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
                    RenderSettings.ambientSkyColor = new Color(0.11f, 0.19f, 0.40f);
                    RenderSettings.ambientEquatorColor = new Color(0.16f, 0.24f, 0.44f);
                    RenderSettings.ambientGroundColor = Palette.CellNightBlue * 0.90f;
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = new Color(0.08f, 0.13f, 0.28f);
                    RenderSettings.fogDensity = 0.0095f;
                    if (mainDirectionalLight != null)
                    {
                        mainDirectionalLight.color = new Color(0.46f, 0.64f, 0.96f);
                        mainDirectionalLight.intensity = 0.58f;
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(34f, 138f, 0f);
                    }
                    break;

                default: // WeekdayAfternoon
                    if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
                    RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.62f;
                    RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.46f;
                    RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = new Color(0.64f, 0.82f, 0.96f);
                    RenderSettings.fogDensity = 0.0048f;
                    if (mainDirectionalLight != null)
                    {
                        mainDirectionalLight.color = Color.Lerp(new Color(1f, 0.94f, 0.80f), new Color(1f, 0.78f, 0.44f), heatT);
                        mainDirectionalLight.intensity = Mathf.Lerp(1.42f, 1.80f, heatT);
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(48f, 64f, heatT), Mathf.Lerp(-42f, -24f, heatT), 0f);
                    }
                    break;
            }
        }

        /// <summary>
        /// Dynamically reveals and positions Courtroom Trial Beat 2 witnesses based on player AuthenticBond states.
        /// </summary>
        public void ConfigureCourtroomWitnesses(Transform courtZoneRoot, HiddenNarrativeEngine engine, int trialStep)
        {
            Transform root = courtZoneRoot != null ? courtZoneRoot : courtRoot;
            if (root == null) return;

            string[] witnessNames =
            {
                "Witness_Celeste",
                "Witness_Marie",
                "Witness_Salamano",
                "Witness_Caretaker",
                "Witness_Boss",
                "Witness_Raymond"
            };

            var map = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < witnessNames.Length; i++)
            {
                Transform t = FindChildByName(root, witnessNames[i]);
                if (t != null)
                {
                    map[witnessNames[i]] = t.gameObject;
                    t.gameObject.SetActive(false);
                }
            }

            if (trialStep != 2 || engine == null) return;

            Transform standAnchor = FindChildByName(root, "WitnessStandAnchor");
            Transform[] galleryAnchors =
            {
                FindChildByName(root, "WitnessGalleryAnchor_0"),
                FindChildByName(root, "WitnessGalleryAnchor_1"),
                FindChildByName(root, "WitnessGalleryAnchor_2")
            };

            var orderedWitnesses = new List<string>();
            if (engine.Bonds[NpcId.Celeste].phase == RelationshipPhase.AuthenticBond) orderedWitnesses.Add("Witness_Celeste");
            if (engine.Bonds[NpcId.Marie].phase == RelationshipPhase.AuthenticBond) orderedWitnesses.Add("Witness_Marie");
            if (engine.Bonds[NpcId.Salamano].phase == RelationshipPhase.AuthenticBond) orderedWitnesses.Add("Witness_Salamano");

            if (orderedWitnesses.Count == 0)
            {
                orderedWitnesses.Add("Witness_Caretaker");
                orderedWitnesses.Add("Witness_Boss");
                orderedWitnesses.Add("Witness_Raymond");
            }

            for (int i = 0; i < orderedWitnesses.Count; i++)
            {
                if (!map.TryGetValue(orderedWitnesses[i], out GameObject wObj) || wObj == null) continue;
                Transform anchor = (i == 0 && standAnchor != null)
                    ? standAnchor
                    : (i - 1 >= 0 && i - 1 < galleryAnchors.Length ? galleryAnchors[i - 1] : standAnchor);

                if (anchor != null)
                {
                    wObj.transform.position = anchor.position;
                    wObj.transform.rotation = anchor.rotation;
                }
                wObj.SetActive(true);

                var pose = wObj.GetComponentInChildren<ActorPoseInitializer>(true);
                if (pose != null && Application.isPlaying)
                {
                    pose.PlayState(i == 0 ? "Talk_Restrained" : "Idle_Stand", 0.2f);
                }
            }
        }

        public GameObject GetAlgiersNpcObject(string eventId)
        {
            EnsureDiscovered();
            string key = CamusNarrativeBank.NormalizeAlgiersEventId(eventId);
            foreach (var kv in _npcs)
            {
                if (string.Equals(kv.Value.eventKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    return kv.Value.npcObject;
                }
            }
            return null;
        }

        public bool IsNpcVisibleInScene(NpcId npc)
        {
            EnsureDiscovered();
            return _npcs.TryGetValue(npc, out var b) && b.npcObject != null && b.npcObject.activeSelf;
        }

        public bool IsSalamanoDogVisibleInScene()
        {
            EnsureDiscovered();
            return _salamanoDog != null && _salamanoDog.activeSelf;
        }

        public Vector3 GetNpcLocalPosition(NpcId npc)
        {
            EnsureDiscovered();
            return _npcs.TryGetValue(npc, out var b) && b.npcObject != null
                ? b.npcObject.transform.localPosition
                : Vector3.zero;
        }

        public bool IsTramShadowFiguresVisible()
        {
            EnsureDiscovered();
            return _tramShadowFigures != null && _tramShadowFigures.activeSelf;
        }

        public bool IsOldTownKeroseneLightLit()
        {
            EnsureDiscovered();
            return _oldTownKeroseneLight != null && _oldTownKeroseneLight.enabled;
        }

        public void SetAllStreetLampsEnabled(bool enabled)
        {
            EnsureDiscovered();
            for (int i = 0; i < _streetLampLights.Count; i++)
            {
                if (_streetLampLights[i] != null) _streetLampLights[i].enabled = enabled;
            }
            if (_celesteCafeGlow != null) _celesteCafeGlow.enabled = enabled;
            if (_salamanoPorchLight != null) _salamanoPorchLight.enabled = enabled;
            if (_oldTownKeroseneLight != null) _oldTownKeroseneLight.enabled = enabled;
        }

        private static Transform FindChildByName(Transform parent, string name)
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, name, StringComparison.Ordinal))
                {
                    return all[i];
                }
            }
            return null;
        }
    }
}
