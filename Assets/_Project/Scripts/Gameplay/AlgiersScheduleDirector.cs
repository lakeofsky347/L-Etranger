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
        private GameObject _balconyMarker;
        private GameObject _salamanoDog;
        private GameObject _salamanoGriefChair;
        private DynamicLeashRenderer _salamanoLeash;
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

            if (_npcs.TryGetValue(NpcId.Salamano, out var sal) && sal.npcObject != null)
            {
                Transform dogT = FindChildByName(sal.npcObject.transform, "Char_SalamanoDog");
                _salamanoDog = dogT != null ? dogT.gameObject : null;
                Transform chairT = FindChildByName(sal.npcObject.transform, "SalamanoGriefChair");
                _salamanoGriefChair = chairT != null ? chairT.gameObject : null;
                _salamanoLeash = sal.npcObject.GetComponentInChildren<DynamicLeashRenderer>(true);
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

            foreach (var kv in _npcs)
            {
                NpcId npc = kv.Key;
                NpcBinding b = kv.Value;
                if (b.npcObject == null) continue;

                // Restore baseline placement before time-of-day shifts
                b.npcObject.transform.localPosition = b.defaultLocalPos;
                b.npcObject.transform.localRotation = b.defaultLocalRot;

                // Time-of-day placement shift: Raymond moves near the warm east billiard bar at Saturday dusk
                if (npc == NpcId.Raymond && CurrentTimeOfDay == AlgiersTimeOfDay.SaturdayDusk)
                {
                    b.npcObject.transform.localPosition = b.defaultLocalPos + new Vector3(1.6f, 0f, -1.2f);
                    b.npcObject.transform.localRotation = Quaternion.Euler(0f, -75f, 0f);
                }

                var bond = engine.Bonds[npc];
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

            // Day 11+ Lost Dog: hide Char_SalamanoDog & leash, switch Salamano to stooped grief posture (Walk_Stooped) grounded cleanly on sidewalk y=0.03!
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
            }

            if (_npcs.TryGetValue(NpcId.Salamano, out var salBinding) && salBinding.npcObject != null)
            {
                // Ground Salamano cleanly on top of SidewalkLeft (y=0.03)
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

        private void ApplyEnding3DReunionLayout()
        {
            foreach (var kv in _npcs)
            {
                var b = kv.Value;
                if (b.markerObject != null) b.markerObject.SetActive(false);
                if (b.npcObject == null) continue;

                bool keep = kv.Key == NpcId.Marie || kv.Key == NpcId.Celeste || kv.Key == NpcId.Salamano;
                b.npcObject.SetActive(keep);
                if (!keep) continue;

                // Position Marie, Celeste, and Salamano (+ newly adopted dog) waiting at the sunlit steps ahead of BalconySpawn (0, 0, -4.5)
                if (kv.Key == NpcId.Marie)
                {
                    b.npcObject.transform.localPosition = new Vector3(-1.15f, 0f, -1.10f);
                    b.npcObject.transform.localRotation = Quaternion.Euler(0f, 162f, 0f);
                }
                else if (kv.Key == NpcId.Celeste)
                {
                    b.npcObject.transform.localPosition = new Vector3(0.15f, 0f, -0.75f);
                    b.npcObject.transform.localRotation = Quaternion.Euler(0f, 182f, 0f);
                }
                else if (kv.Key == NpcId.Salamano)
                {
                    b.npcObject.transform.localPosition = new Vector3(1.40f, 0f, -1.25f);
                    b.npcObject.transform.localRotation = Quaternion.Euler(0f, 202f, 0f);
                    var pose = b.npcObject.GetComponentInChildren<ActorPoseInitializer>(true);
                    if (pose != null)
                    {
                        pose.SetDefaultState("Idle_Stand");
                        pose.SetSeatedMode(false, Vector3.zero);
                        if (Application.isPlaying) pose.PlayState("Idle_Stand", 0.2f);
                    }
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
                _salamanoPorchLight.intensity = 6.0f;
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
                        mainDirectionalLight.color = new Color(1.0f, 0.96f, 0.86f);
                        mainDirectionalLight.intensity = 1.48f;
                        mainDirectionalLight.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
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
