using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Outstander.Audio;
using Outstander.Gameplay;
using Outstander.Scenes;
using Outstander.UI;
using Outstander.Visuals;

namespace Outstander.EditorTools
{
    public static class OutstanderSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/OutstanderPrototype.unity";
        private const string SceneModelsDir = "Assets/_Project/Models/Scenes";
        private const string TripoHeroModelsDir = "Assets/_Project/Models/TripoHero";
        private const string LightingSettingsPath = "Assets/_Project/Settings/OutstanderLightingSettings.lighting";

        // V3 5-Zone Spatial Isolation (>= 316m static edge-to-edge gap so Baked GI lightmaps & probes NEVER bleed)
        public static readonly Vector3 VigilZoneOrigin   = new Vector3(0f, 0f, 0f);
        public static readonly Vector3 AlgiersZoneOrigin = new Vector3(0f, 0f, 420f);
        public static readonly Vector3 BeachZoneOrigin   = new Vector3(0f, 0f, 900f);
        public static readonly Vector3 CourtZoneOrigin   = new Vector3(0f, 0f, 1300f);
        public static readonly Vector3 PrisonZoneOrigin  = new Vector3(0f, 0f, 1650f);

        private const StaticEditorFlags StaticArchFlags =
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        [MenuItem("Outstander/Build Vertical-Slice Prototype Scene")]
        private static void BuildPrototypeSceneMenu() => BuildPrototypeScene();

        public static string BuildPrototypeScene()
        {
            Palette.ClearCaches();
            FacetedMeshFactory.ClearCache();

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Scenes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Meshes");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Settings"))
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");

            // Ensure canonical materials, Global Volume Profile (6 persisted VolumeComponents), and both AnimatorControllers exist
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
            VolumeProfile volumeProfile = OutstanderVolumeBuilder.EnsureGlobalVolumeProfile();
            OutstanderAnimatorBuilder.EnsureSharedActorController();
            OutstanderAnimatorBuilder.EnsureDogController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // THREE Distinct Vibrant Skyboxes:
            var daySky = Palette.CreateSkyMaterial(
                Palette.CobaltSky,
                Palette.AzureHorizon,
                Palette.UltramarineShadow,
                Palette.BladeFlareWhite,
                exposure: 1.16f,
                starDensity: 0f,
                matName: "VibrantDaySky");
            var beachSky = Palette.CreateSkyMaterial(
                Palette.BeachSkyTop,
                Palette.BeachSkyHorizon,
                Palette.CoralTerracotta,
                Palette.BladeFlareWhite,
                exposure: 1.18f,
                starDensity: 0f,
                matName: "BeachBlazingSky");
            var nightSky = Palette.CreateSkyMaterial(
                Palette.CellNightBlue,
                Palette.CobaltSky * 0.42f,
                Palette.ScorchedTar,
                Palette.SunShaftGold,
                exposure: 0.98f,
                starDensity: 1.45f,
                matName: "StarryNightSky");

            if (daySky != null)
            {
                daySky = PersistAsset(daySky, "Assets/_Project/Settings/VibrantDaySky.mat");
                RenderSettings.skybox = daySky;
            }
            if (beachSky != null)
            {
                beachSky = PersistAsset(beachSky, "Assets/_Project/Settings/BeachBlazingSky.mat");
            }
            if (nightSky != null)
            {
                nightSky = PersistAsset(nightSky, "Assets/_Project/Settings/StarryNightSky.mat");
            }

            // Luminous High-Key Mediterranean Trilight Ambient Lighting + Subtle Atmospheric Fog
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.68f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.50f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.44f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.64f, 0.82f, 0.96f);
            RenderSettings.fogDensity = 0.0045f;

            // Main Directional Key Light (Crisp Physical Mediterranean Daylight; Mixed for Baked GI bounce + dynamic soft shadows)
            var lightGo = new GameObject("Sun Key Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.lightmapBakeType = LightmapBakeType.Mixed;
            dirLight.color = HexColor(0xFFF3DC);
            dirLight.intensity = 2.4f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            RenderSettings.sun = dirLight;

            // Global Volume wired to persisted 6-component GlobalVolumeProfile
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // Main Camera + CinemachineBrain (renderPostProcessing = true, farClipPlane = 1000f for 2000m seamless Mediterranean panorama)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 1000f;
            var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            brain.IgnoreTimeScale = true;

            // Player Rig (dynamic - NEVER static)
            var playerGo = new GameObject("MeursaultPlayer");
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.89f, 0f);

            var pivotGo = new GameObject("CameraPivot");
            pivotGo.transform.SetParent(playerGo.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            var vcamGo = new GameObject("PlayerVCam");
            vcamGo.transform.SetParent(pivotGo.transform, false);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = pivotGo.transform;
            vcamGo.AddComponent<CinemachineHardLockToTarget>();
            vcamGo.AddComponent<CinemachineRotateWithFollowTarget>();
            var lens = vcam.Lens;
            lens.FieldOfView = 60f;
            vcam.Lens = lens;

            // Sculpted Rigged 12-Bone First-Person Blender Hands + Cigarette + CoffeeMug + Revolver
            var handsRoot = BuildFirstPersonHands(
                pivotGo.transform,
                out Transform handL,
                out Transform handR,
                out FirstPersonHandsAnimator handsAnimator);

            var ordeal = playerGo.AddComponent<OrdealController>();
            var fps = playerGo.AddComponent<MeursaultFirstPersonController>();
            fps.Initialize(vcam, pivotGo.transform, handsRoot, ordeal);

            var worldInteractor = playerGo.AddComponent<WorldInteractor>();
            worldInteractor.Initialize(pivotGo.transform, 4.5f);

            // Build ALL 5 Spatially Isolated V3 Architectural Stage Zones (z = 0 / 420 / 900 / 1300 / 1650)
            var vigilZone = BuildVigilZone(out Transform vigilSpawn, out Transform nurseAnchor);
            var algiersZone = BuildAlgiersWalkableHubZone(out Transform balconySpawn);
            var beachZone = BuildBeachZone(out Transform beachSpawn);
            var courtZone = BuildCourtroomZone(out Transform courtSpawn, out MarionetteCourtStage marionetteStage, handL, handR);
            var prisonZone = BuildPrisonCellZone(out Transform prisonSpawn, out Transform starSkyAnchor);

            // Guarantee canonical URP materials across all instantiated Blender & TripoHero scene/character FBXs
            OutstanderModelImporter.ApplyCanonicalMaterials(handsRoot.gameObject, isFirstPerson: true);
            OutstanderModelImporter.ApplyCanonicalMaterials(vigilZone);
            OutstanderModelImporter.ApplyCanonicalMaterials(algiersZone);
            OutstanderModelImporter.ApplyCanonicalMaterials(beachZone);
            OutstanderModelImporter.ApplyCanonicalMaterials(courtZone);
            OutstanderModelImporter.ApplyCanonicalMaterials(prisonZone);

            // Game Director & Systems
            var sysGo = new GameObject("OutstanderDirector");
            var vertigo = sysGo.AddComponent<VertigoDistortionDirector>();
            vertigo.Initialize(volume, vcam, 60f);

            var gaze = sysGo.AddComponent<GazeTracker>();
            var audioDirector = sysGo.AddComponent<PhysiologicalAudioDirector>();
            var ui = sysGo.AddComponent<OutstanderUI>();
            ui.BuildUI(cam);

            var scheduleDirector = sysGo.AddComponent<AlgiersScheduleDirector>();
            scheduleDirector.Initialize(algiersZone.transform, courtZone.transform, dirLight, daySky, nightSky);

            var endingCinematicDirector = sysGo.AddComponent<EndingCinematicDirector>();

            var director = sysGo.AddComponent<OutstanderGameDirector>();
            director.vigilPlayerSpawn = vigilSpawn;
            director.vigilNurseTransform = nurseAnchor;
            director.balconyPlayerSpawn = balconySpawn;
            director.beachPlayerSpawn = beachSpawn;
            director.courtPlayerSpawn = courtSpawn;
            director.prisonPlayerSpawn = prisonSpawn;
            director.vigilRoot = vigilZone.transform;
            director.algiersRoot = algiersZone.transform;
            director.beachRoot = beachZone.transform;
            director.courtRoot = courtZone.transform;
            director.prisonRoot = prisonZone.transform;
            director.starSkyAnchor = starSkyAnchor;
            director.playerController = fps;
            director.ordealController = ordeal;
            director.gazeTracker = gaze;
            director.vertigoDirector = vertigo;
            director.marionetteStage = marionetteStage;
            director.ui = ui;
            director.playerCameraPivot = pivotGo.transform;
            director.mainDirectionalLight = dirLight;
            director.daySkyMaterial = daySky;
            director.beachSkyMaterial = beachSky;
            director.nightSkyMaterial = nightSky;
            director.handsAnimator = handsAnimator;
            director.worldInteractor = worldInteractor;
            director.audioDirector = audioDirector;
            director.scheduleDirector = scheduleDirector;
            director.endingCinematicDirector = endingCinematicDirector;
            endingCinematicDirector.Initialize(director);

            gaze.Initialize(pivotGo.transform, director.Engine);

            // EventSystem for Input System UI
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            PersistSceneMeshesAndMaterials();

            // Assign clean Progressive Lightmapper settings before saving
            EnsureAndAssignLightingSettings();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            return $"Built V3 {ScenePath} cleanly (5 spatially isolated zones [z=0/420/900/1300/1650], Marengo compound, 220x185m 3-tier Belcourt port town, sea-facing Masson Bungalow & 160m beach, strings-only French Cour d'Assises, vaulted prison cell, 5 TripoHero assets, all V3 ending anchors).";
        }

        [MenuItem("Outstander/Bake Prototype Lighting")]
        private static void BakePrototypeLightingMenu() => BakePrototypeLighting();

        /// <summary>
        /// Configures the Progressive Lightmapper, activates all 5 spatially isolated zone roots simultaneously,
        /// executes a synchronous Lightmapping.Bake(), restores zone states, saves the scene, and verifies LightingData + lightmaps.
        /// </summary>
        public static bool BakePrototypeLighting()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !string.Equals(activeScene.path, ScenePath, System.StringComparison.OrdinalIgnoreCase))
            {
                activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            EnsureAndAssignLightingSettings();
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            DynamicGI.UpdateEnvironment();

            string[] zoneNames =
            {
                "Zone_MarengoVigil",
                "Zone_AlgiersBalcony",
                "Zone_BlindingBeach",
                "Zone_MarionetteCourt",
                "Zone_PrisonCell"
            };

            var zones = new List<(GameObject go, bool prevActive)>();
            foreach (string zName in zoneNames)
            {
                GameObject go = GameObject.Find(zName);
                if (go != null)
                {
                    zones.Add((go, go.activeSelf));
                    go.SetActive(true);
                }
            }

            // Guarantee every placed ReflectionProbe bakes cleanly with Box Projection at 256px during Lightmapping.Bake()
            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include);
            for (int i = 0; i < probes.Length; i++)
            {
                ReflectionProbe probe = probes[i];
                if (probe == null) continue;
                probe.mode = ReflectionProbeMode.Baked;
                probe.boxProjection = true;
                probe.resolution = 256;
                probe.intensity = 0.9f;
                probe.clearFlags = ReflectionProbeClearFlags.Skybox;
                EditorUtility.SetDirty(probe);
            }

            EditorSceneManager.SaveScene(activeScene, ScenePath);

            Debug.Log($"[OutstanderSceneBuilder] Starting ProgressiveGPU + OpenImage Lightmapping.Bake() across all 5 spatially isolated zones ({probes.Length} baked box-projected ReflectionProbes)...");
            Lightmapping.Clear();
            bool bakeOk = Lightmapping.Bake();

            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i].go != null)
                {
                    zones[i].go.SetActive(zones[i].prevActive);
                }
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string lightingDir = "Assets/_Project/Scenes/OutstanderPrototype";
            string lightingDataPath = $"{lightingDir}/LightingData.asset";
            bool hasLightingData = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), lightingDataPath));
            int lightmapCount = LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : 0;
            int exrFiles = Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), lightingDir))
                ? Directory.GetFiles(Path.Combine(Directory.GetCurrentDirectory(), lightingDir), "Lightmap-*.exr").Length
                : 0;

            Debug.Log($"[OutstanderSceneBuilder] Lightmapping.Bake() finished: ok={bakeOk}, LightingData={hasLightingData}, LightmapSettings={lightmapCount}, EXRs={exrFiles}");
            return bakeOk && hasLightingData && (lightmapCount > 0 || exrFiles > 0);
        }

        private static LightingSettings EnsureAndAssignLightingSettings()
        {
            LightingSettings settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "OutstanderLightingSettings" };
                AssetDatabase.CreateAsset(settings, LightingSettingsPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.denoiserTypeDirect = LightingSettings.DenoiserType.OpenImage;
            settings.denoiserTypeIndirect = LightingSettings.DenoiserType.OpenImage;
            settings.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage;
            settings.mixedBakeMode = MixedLightingMode.Shadowmask;
            settings.directionalityMode = LightmapsMode.CombinedDirectional;
            settings.lightmapResolution = 10f;
            settings.lightmapMaxSize = 2048;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 64;
            settings.indirectSampleCount = 512;
            settings.environmentSampleCount = 256;
            settings.maxBounces = 3;
            settings.ao = true;
            settings.aoMaxDistance = 1.4f;
            settings.aoExponentDirect = 0.45f;
            settings.aoExponentIndirect = 1.15f;

            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
            return settings;
        }

        /// <summary>
        /// Builds a temporary sunlit Mediterranean arcade lineup of the core sculpted Blender characters
        /// for visual QA inspection. Does NOT overwrite OutstanderPrototype.unity.
        /// </summary>
        public static string OpenCharacterLineupShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
            VolumeProfile profile = OutstanderVolumeBuilder.EnsureGlobalVolumeProfile();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var daySky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/VibrantDaySky.mat");
            if (daySky != null) RenderSettings.skybox = daySky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.65f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.48f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.55f;

            var lightGo = new GameObject("LineupSun");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.94f, 0.82f);
            dirLight.intensity = 1.48f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(32f, -44f, 0f);

            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            if (profile != null) volume.sharedProfile = profile;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(0.05f, 1.10f, -5.85f);
            camGo.transform.rotation = Quaternion.Euler(2.0f, 0f, 0f);

            var root = new GameObject("LineupShowcaseRoot");
            var floorMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            CreateFacetedCube("LineupFloor", root.transform, new Vector3(0f, -0.10f, 0.5f), new Vector3(18f, 0.20f, 10f), Vector3.zero, floorMat, keepCollider: false);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "BackdropArcade", root.transform, new Vector3(0f, 0f, 2.4f), new Vector3(0f, 180f, 0f), Vector3.one);

            SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Lineup_Nurse", root.transform, new Vector3(-2.65f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Lineup_Marie", root.transform, new Vector3(-1.60f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Lineup_Raymond", root.transform, new Vector3(-0.52f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Lineup_Salamano", root.transform, new Vector3(0.45f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Lineup_Prosecutor", root.transform, new Vector3(1.75f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Lineup_RobotWoman", root.transform, new Vector3(2.80f, 0f, 0f), 180f, seated: false);

            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary Character Lineup Showcase (6 sculpted characters + Salamano's dog).";
        }

        public static string OpenCharacterCloseupShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
            VolumeProfile profile = OutstanderVolumeBuilder.EnsureGlobalVolumeProfile();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var daySky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/VibrantDaySky.mat");
            if (daySky != null) RenderSettings.skybox = daySky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.65f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.48f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.55f;

            var lightGo = new GameObject("CloseupSun");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.94f, 0.82f);
            dirLight.intensity = 1.48f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(30f, -52f, 0f);

            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            if (profile != null) volume.sharedProfile = profile;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(0.02f, 1.15f, -4.65f);
            camGo.transform.rotation = Quaternion.Euler(1.0f, 0f, 0f);

            var root = new GameObject("CloseupShowcaseRoot");
            var floorMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            CreateFacetedCube("CloseupFloor", root.transform, new Vector3(0f, -0.10f, 0.5f), new Vector3(14f, 0.20f, 10f), Vector3.zero, floorMat, keepCollider: false);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "BackdropArcade", root.transform, new Vector3(0f, 0f, 2.35f), new Vector3(0f, 180f, 0f), Vector3.one);

            SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Close_Nurse", root.transform, new Vector3(-1.74f, 0f, 0.04f), 172f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Close_Marie", root.transform, new Vector3(-0.94f, 0f, 0.00f), 176f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Close_Raymond", root.transform, new Vector3(-0.14f, 0f, -0.04f), 182f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Close_Salamano", root.transform, new Vector3(0.66f, 0f, 0.02f), 188f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Close_Prosecutor", root.transform, new Vector3(1.64f, 0f, 0.08f), 192f, seated: false);

            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary Character Close-Up Showcase.";
        }

        public static string OpenFirstPersonHandsShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
            VolumeProfile profile = OutstanderVolumeBuilder.EnsureGlobalVolumeProfile();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var daySky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/VibrantDaySky.mat");
            if (daySky != null) RenderSettings.skybox = daySky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.65f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.50f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;

            var lightGo = new GameObject("HandsSun");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.94f, 0.80f);
            dirLight.intensity = 1.48f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(34f, -40f, 0f);

            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            if (profile != null) volume.sharedProfile = profile;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(0f, 1.62f, 0f);
            camGo.transform.rotation = Quaternion.Euler(6f, 8f, 0f);

            var root = new GameObject("FPHandsShowcaseRoot");
            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            CreateFacetedCube("BeachGround", root.transform, new Vector3(2f, -0.10f, 18f), new Vector3(68f, 0.20f, 48f), Vector3.zero, sandMat, keepCollider: false);
            InstantiateSceneFbx("Beach_OceanWaves.fbx", "ShowcaseWaves", root.transform, new Vector3(-18.5f, -0.35f, 17f), Vector3.zero, new Vector3(1.1f, 1.15f, 1.3f));
            CreateFacetedCube("DeepHorizon", root.transform, new Vector3(-48f, -0.25f, 22f), new Vector3(48f, 0.2f, 90f), Vector3.zero, deepSeaMat, keepCollider: false);
            InstantiateSceneFbx("Beach_CoastalCliff.fbx", "ShowcaseCliff", root.transform, new Vector3(10.5f, -0.25f, 19f), new Vector3(0f, 12f, 0f), Vector3.one);

            var handsRoot = BuildFirstPersonHands(camGo.transform, out Transform lHand, out Transform rHand, out FirstPersonHandsAnimator anim);
            handsRoot.localPosition = new Vector3(0f, -0.14f, 0.36f);
            anim.SetHeldItem(HeldItemMode.Revolver);
            anim.ApplyPoseImmediate();

            OutstanderModelImporter.ApplyCanonicalMaterials(handsRoot.gameObject, isFirstPerson: true);
            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary First-Person Rigged Hands + Revolver Showcase.";
        }

        // =========================================================================
        // FIRST-PERSON RIGGED 12-BONE HANDS + CIGARETTE + COFFEE MUG + REVOLVER
        // =========================================================================
        private static Transform BuildFirstPersonHands(
            Transform cameraPivot,
            out Transform leftHand,
            out Transform rightHand,
            out FirstPersonHandsAnimator animator)
        {
            var hands = new GameObject("PlayerHands_VisualRoot");
            hands.transform.SetParent(cameraPivot, false);
            hands.transform.localPosition = new Vector3(0f, -0.23f, 0.42f);
            hands.transform.localScale = Vector3.one * 0.90f;

            var lHandRoot = new GameObject("LeftHand");
            lHandRoot.transform.SetParent(hands.transform, false);
            lHandRoot.transform.localPosition = new Vector3(-0.22f, -0.02f, 0.05f);
            lHandRoot.transform.localRotation = Quaternion.Euler(8f, 16f, -10f);

            var rHandRoot = new GameObject("RightHand");
            rHandRoot.transform.SetParent(hands.transform, false);
            rHandRoot.transform.localPosition = new Vector3(0.22f, -0.02f, 0.05f);
            rHandRoot.transform.localRotation = Quaternion.Euler(8f, -16f, 10f);

            GameObject leftFbx = InstantiateSceneFbx("FP_LeftHand.fbx", "FP_LeftHandMesh", lHandRoot.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true);
            GameObject rightFbx = InstantiateSceneFbx("FP_RightHand.fbx", "FP_RightHandMesh", rHandRoot.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true);

            if (leftFbx == null || rightFbx == null)
            {
                var bodyMat = Palette.GetActorBodyMaterial();
                var cuffMat = Palette.GetActorSlateAccentMaterial();
                if (leftFbx == null) BuildFallbackFPHand(lHandRoot.transform, -1f, bodyMat, cuffMat);
                if (rightFbx == null) BuildFallbackFPHand(rHandRoot.transform, 1f, bodyMat, cuffMat);
            }

            var cigObj = new GameObject("HeldCigarette");
            cigObj.transform.SetParent(lHandRoot.transform, false);
            cigObj.transform.localPosition = new Vector3(0.024f, 0.020f, 0.112f);
            cigObj.transform.localRotation = Quaternion.Euler(-16f, 20f, -8f);
            cigObj.transform.localScale = Vector3.one * 1.25f;
            if (InstantiateSceneFbx("FP_Cigarette.fbx", "FP_CigaretteMesh", cigObj.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true) == null)
            {
                var whiteMat = Palette.GetSignatureAccentMaterial("CigarettePaper", Palette.BladeFlareWhite, 1.15f);
                Mesh cigMesh = FacetedMeshFactory.CreateTaperedPrism("CigaretteBody", 6, 0.0055f, 0.0055f, 0.0055f, 0.0055f, 0.095f);
                CreateFacetedMesh("CigarettePaper", cigObj.transform, Vector3.zero, Vector3.one, new Vector3(90f, 0f, 0f), whiteMat, cigMesh);
            }

            var mugObj = new GameObject("HeldCoffeeMug");
            mugObj.transform.SetParent(rHandRoot.transform, false);
            mugObj.transform.localPosition = new Vector3(-0.022f, -0.028f, 0.092f);
            mugObj.transform.localRotation = Quaternion.Euler(4f, -24f, 8f);
            mugObj.transform.localScale = Vector3.one * 0.92f;
            InstantiateSceneFbx("Prop_CanaryMug.fbx", "FP_CoffeeMugMesh", mugObj.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true);

            var revObj = new GameObject("HeldRevolver");
            revObj.transform.SetParent(rHandRoot.transform, false);
            revObj.transform.localPosition = new Vector3(-0.004f, 0.026f, 0.140f);
            revObj.transform.localRotation = Quaternion.Euler(-8f, -4f, 4f);
            revObj.transform.localScale = Vector3.one * 0.96f;
            if (InstantiateSceneFbx("FP_Revolver.fbx", "FP_RevolverMesh", revObj.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true) == null)
            {
                var gunmetalMat = Palette.GetFacetedWorldMaterial("RevolverGunmetal", Palette.GunmetalDark, Palette.UltramarineShadow, skewFactor: 0.25f, desatResistance: 0.4f, outlineWidth: 0f);
                CreateFacetedMesh("RevolverFrame", revObj.transform, Vector3.zero, Vector3.one, Vector3.zero, gunmetalMat, FacetedMeshFactory.CreateRevolverMesh("SculptedRevolver"));
            }

            animator = hands.AddComponent<FirstPersonHandsAnimator>();
            animator.Initialize(lHandRoot.transform, rHandRoot.transform, cigObj, revObj, mugObj);
            animator.SetHeldItem(HeldItemMode.None);

            leftHand = lHandRoot.transform;
            rightHand = rHandRoot.transform;
            return hands.transform;
        }

        private static void BuildFallbackFPHand(Transform handRoot, float sideSign, Material bodyMat, Material cuffMat)
        {
            Mesh cuffMesh = FacetedMeshFactory.CreateTaperedPrism("FPShirtCuff", 6, 0.038f, 0.030f, 0.044f, 0.034f, 0.14f);
            Mesh palmMesh = FacetedMeshFactory.CreateTaperedPrism("FPHandPalm", 6, 0.036f, 0.018f, 0.043f, 0.020f, 0.105f);
            CreateFacetedMesh("ShirtCuff", handRoot, new Vector3(0f, -0.012f, -0.095f), Vector3.one, new Vector3(88f, 0f, 0f), cuffMat, cuffMesh);
            CreateFacetedMesh("Palm", handRoot, new Vector3(0f, 0f, 0.025f), Vector3.one, new Vector3(90f, 0f, 0f), bodyMat, palmMesh);
        }

        // =========================================================================
        // ZONE 1: V3 MARENGO ASYLUM COMPOUND (Origin = (0, 0, 0))
        // 1A Sunlit Cypress Courtyard -> 1B Veranda Steps -> 1C Arched Veranda
        // -> 1D Flat-Beamed Skylight Mortuary Hall (ZERO vaults!) -> 1E Pure Indoor Corridor
        // =========================================================================
        private static GameObject BuildVigilZone(out Transform playerSpawn, out Transform nurseAnchor)
        {
            var root = new GameObject("Zone_MarengoVigil");
            root.transform.position = VigilZoneOrigin;

            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var ochreMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ironMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WroughtIron");
            var coralMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var emeraldMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PalmEmerald");
            var trunkMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PalmTrunk");
            var mosaicFloorMat = OutstanderModelImporter.EnsureVigilMosaicFloorMaterial();
            if (mosaicFloorMat != null)
            {
                // V4 Fine-Scale 1940s Mediterranean encaustic mosaic tile scale (4.5 x 4.5)
                if (mosaicFloorMat.HasProperty("_BaseMap"))
                {
                    mosaicFloorMat.SetTextureScale("_BaseMap", new Vector2(4.5f, 4.5f));
                }
                mosaicFloorMat.mainTextureScale = new Vector2(4.5f, 4.5f);
                EditorUtility.SetDirty(mosaicFloorMat);
            }
            var vigilBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilShutterBeam", new Color(1.0f, 0.92f, 0.62f, 0.068f), intensity: 0.95f, edgePower: 2.0f);
            var vigilSkylightBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilSkylightBeam", new Color(1.0f, 0.95f, 0.72f, 0.092f), intensity: 1.08f, edgePower: 1.85f);

            // -----------------------------------------------------------------
            // 1A. SUNLIT CYPRESS COURTYARD (X ∈ [-23.2, -9.1], Z ∈ [-9.7, +9.7], Y = 0.000m)
            // -----------------------------------------------------------------
            GameObject courtyardGravel = CreateFacetedCube("CourtyardGravelGround", root.transform, new Vector3(-16.2f, -0.10f, 0f), new Vector3(15.6f, 0.20f, 20.6f), Vector3.zero, sandMat, keepCollider: true);
            MarkStatic(courtyardGravel);
            SetLightmapScale(courtyardGravel, 0.20f);
            GameObject courtyardApron = CreateFacetedCube("CourtyardOuterApproachApron", root.transform, new Vector3(-28.5f, -0.12f, 0f), new Vector3(11.0f, 0.20f, 28.0f), Vector3.zero, ochreMat, keepCollider: false);
            MarkStatic(courtyardApron);
            SetLightmapScale(courtyardApron, 0.20f);
            MarkStatic(CreateFacetedCube("CourtyardStonePathway", root.transform, new Vector3(-16.3f, 0.004f, 0f), new Vector3(13.4f, 0.012f, 3.2f), Vector3.zero, creamMat, keepCollider: false));

            // Courtyard Perimeter Walls, West Wrought-Iron Gate, Brass Plaque & 2 Limestone Benches
            // Placed at (-16.10, 0, 0) so West Gate sits at X=-23.0, benches at exact (-16.0, 0, ±7.2), East ends at X=-9.0
            GameObject courtyardWall = InstantiateSceneFbx("Vigil_MarengoCourtyardWall.fbx", "VigilMarengoCourtyardWall", root.transform, new Vector3(-16.10f, 0f, 0f), Vector3.zero, Vector3.one);
            MarkStatic(courtyardWall);
            AddInvisibleBoxCollider(root.transform, "CourtyardWall_WestGate", new Vector3(-23.00f, 1.85f, 0f), new Vector3(0.55f, 3.70f, 19.4f));
            AddInvisibleBoxCollider(root.transform, "CourtyardWall_North", new Vector3(-16.10f, 1.85f, 9.50f), new Vector3(14.2f, 3.70f, 0.50f));
            AddInvisibleBoxCollider(root.transform, "CourtyardWall_South", new Vector3(-16.10f, 1.85f, -9.50f), new Vector3(14.2f, 3.70f, 0.65f));
            AddInvisibleBoxCollider(root.transform, "CourtyardBenchSolid_S", new Vector3(-16.00f, 0.225f, -7.20f), new Vector3(2.40f, 0.45f, 0.58f));
            AddInvisibleBoxCollider(root.transform, "CourtyardBenchSolid_N", new Vector3(-16.00f, 0.225f,  7.20f), new Vector3(2.40f, 0.45f, 0.58f));

            // 6 Mediterranean Cypress Trees framing the sunlit courtyard (clear of central sightline & audit ray)
            Vector3[] cypressPositions =
            {
                new Vector3(-21.5f, 0f, -7.6f),
                new Vector3(-12.4f, 0f, -7.5f),
                new Vector3(-21.5f, 0f,  7.6f),
                new Vector3(-17.8f, 0f,  7.7f),
                new Vector3(-12.4f, 0f,  7.5f),
                new Vector3(-21.4f, 0f,  3.8f)
            };
            float[] cypressScales = { 1.04f, 0.96f, 1.08f, 0.94f, 1.02f, 0.98f };
            for (int c = 0; c < cypressPositions.Length; c++)
            {
                GameObject cy = InstantiateSceneFbx("Vigil_CypressTree.fbx", $"VigilCypress_{c}", root.transform, cypressPositions[c], new Vector3(0f, c * 53f, 0f), Vector3.one * cypressScales[c]);
                if (cy != null)
                {
                    MarkStatic(cy);
                    AddInvisibleBoxCollider(cy.transform, "CypressTrunkCol", new Vector3(0f, 1.50f, 0f), new Vector3(0.60f, 3.00f, 0.60f));
                }
            }

            // Courtyard Interactables: Brass Asylum Plaque + Sunlit Shaded Limestone Bench
            AddWorldInspectionTrigger(root.transform, "Trigger_CourtyardPlaque", new Vector3(-22.40f, 1.45f, 0.00f), new Vector3(1.20f, 1.60f, 1.60f), "vigil_courtyard_plaque", "阅读马朗戈养老院铜牌");
            AddWorldInspectionTrigger(root.transform, "Trigger_CourtyardBench", new Vector3(-16.00f, 0.55f, -7.20f), new Vector3(2.60f, 1.10f, 1.20f), "vigil_courtyard_bench", "在柏树荫石凳小坐抽烟");

            // V4 Courtyard & Veranda Dressing: 2x Mediterranean Bench + Terracotta Olive Planters flanking the Veranda entry steps
            InstantiateBenchPlanterOrFallback("VigilVerandaBenchPlanter_S", root.transform, new Vector3(-10.35f, 0f, -4.75f), -90f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("VigilVerandaBenchPlanter_N", root.transform, new Vector3(-10.35f, 0f,  4.75f), -90f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);

            // -----------------------------------------------------------------
            // 1B & 1C. VERANDA ENTRY STEPS + SHADED 3-ARCH STONE VERANDA (Y = +0.240m)
            // Placed at (-7.40, 0.24, 0) -> steps X∈[-9.60,-9.10], arches at X=-8.87, East edge flush at X=-5.20
            // -----------------------------------------------------------------
            GameObject veranda = InstantiateSceneFbx("Vigil_ArchedVerandaBay.fbx", "VigilArchedVerandaBay", root.transform, new Vector3(-7.40f, 0.24f, 0f), Vector3.zero, Vector3.one);
            MarkStatic(veranda);
            AddInvisibleBoxCollider(root.transform, "VerandaFloorCollider", new Vector3(-7.15f, 0.12f, 0f), new Vector3(4.10f, 0.24f, 19.0f));
            // Smooth CharacterController sloped ramp climbing X: -9.70 (Y=0) -> -9.10 (Y=0.24m), 21.8°
            AddSlopedBoxCollider(root.transform, "VerandaEntryStepsRamp", new Vector3(-9.40f, 0.064f, 0f), new Vector3(0.66f, 0.12f, 6.40f), new Vector3(0f, 0f, 21.8f));
            float[] verandaPierZs = { -6.30f, -2.10f, 2.10f, 6.30f };
            for (int p = 0; p < verandaPierZs.Length; p++)
            {
                AddInvisibleBoxCollider(root.transform, $"VerandaPierCol_{p}", new Vector3(-8.87f, 2.10f, verandaPierZs[p]), new Vector3(0.50f, 3.80f, 0.50f));
            }
            AddInvisibleBoxCollider(root.transform, "VerandaWingWall_S", new Vector3(-8.87f, 2.10f, -8.02f), new Vector3(0.50f, 3.80f, 2.98f));
            AddInvisibleBoxCollider(root.transform, "VerandaWingWall_N", new Vector3(-8.87f, 2.10f,  8.02f), new Vector3(0.50f, 3.80f, 2.98f));
            AddInvisibleBoxCollider(root.transform, "VerandaReturnWall_S", new Vector3(-7.15f, 2.10f, -9.45f), new Vector3(4.10f, 3.80f, 0.30f));
            AddInvisibleBoxCollider(root.transform, "VerandaReturnWall_N", new Vector3(-7.15f, 2.10f,  9.45f), new Vector3(4.10f, 3.80f, 0.30f));

            // -----------------------------------------------------------------
            // 1D & 1E. FLAT-BEAMED SKYLIGHT MORTUARY HALL + PURE-INDOOR CORRIDOR (Y = +0.240m)
            // ZERO medieval vaults! Vigil_VaultedBackWall.fbx is RETIRED in V3!
            // Placed at (+0.60, 0.24, 0) -> West interior X=-4.95, East interior X=+6.15, Skylight at (+0.60, 4.60, 0)
            // -----------------------------------------------------------------
            GameObject mortuaryShell = InstantiateSceneFbx("Vigil_SkylightMortuaryShell.fbx", "VigilSkylightMortuaryShell", root.transform, new Vector3(0.60f, 0.24f, 0f), Vector3.zero, Vector3.one);
            MarkStatic(mortuaryShell);

            // Walkable floor collider covering Hall + Pure-Indoor Director Corridor (top flush at exact Y = +0.240m)
            AddInvisibleBoxCollider(root.transform, "MortuaryAndCorridorFloorCol", new Vector3(0.60f, 0.12f, 2.65f), new Vector3(11.60f, 0.24f, 18.80f));

            // Strictly clipped Mat_VigilMosaicFloor spanning ONLY hall interior X:[-4.95,+6.15], Z:[-6.45,+6.45] at Y=+0.242m
            var mosaicFloor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mosaicFloor.name = "VigilMosaicFloor";
            mosaicFloor.transform.SetParent(root.transform, false);
            mosaicFloor.transform.localPosition = new Vector3(0.60f, 0.242f, 0.00f);
            mosaicFloor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mosaicFloor.transform.localScale = new Vector3(11.10f, 12.90f, 1.0f);
            mosaicFloor.GetComponent<MeshRenderer>().sharedMaterial = mosaicFloorMat;
            SafeDestroy(mosaicFloor.GetComponent<Collider>());
            MarkStatic(mosaicFloor);

            // Hall & Corridor wall colliders leaving West French Doors (Z=±2.60) & North Corridor Doorway (X∈[-0.45,+1.65]) OPEN
            AddInvisibleBoxCollider(root.transform, "HallWallCol_South", new Vector3(0.60f, 2.40f, -6.60f), new Vector3(11.60f, 4.60f, 0.30f));
            AddInvisibleBoxCollider(root.transform, "HallWallCol_East", new Vector3(6.28f, 2.40f, 2.65f), new Vector3(0.30f, 4.60f, 18.80f));
            AddInvisibleBoxCollider(root.transform, "HallWallCol_WestSouth", new Vector3(-5.08f, 2.40f, -5.00f), new Vector3(0.30f, 4.60f, 2.98f));
            AddInvisibleBoxCollider(root.transform, "HallWallCol_WestCenterPier", new Vector3(-5.08f, 2.40f, 0.00f), new Vector3(0.30f, 4.60f, 3.38f));
            AddInvisibleBoxCollider(root.transform, "HallWallCol_WestNorthCorridor", new Vector3(-5.08f, 2.40f, 7.78f), new Vector3(0.30f, 4.60f, 8.54f));
            AddInvisibleBoxCollider(root.transform, "HallPartitionCol_NorthLeft", new Vector3(-2.72f, 2.40f, 6.60f), new Vector3(4.55f, 4.60f, 0.32f));
            AddInvisibleBoxCollider(root.transform, "HallPartitionCol_NorthRight", new Vector3(3.92f, 2.40f, 6.60f), new Vector3(4.55f, 4.60f, 0.32f));
            AddInvisibleBoxCollider(root.transform, "CorridorEndWallCol_North", new Vector3(0.60f, 2.20f, 11.90f), new Vector3(11.60f, 4.00f, 0.32f));

            // 2× Cobalt-Blue Colonial French Double Doors along West Wall (X = -5.08)
            // South Door (Exit / Funeral Trigger): closed in frame at (-5.08, 0.24, -2.60)
            GameObject southFrenchDoor = InstantiateSceneFbx("Vigil_FrenchDoorDouble.fbx", "VigilFrenchDoor_SouthExit", root.transform, new Vector3(-5.08f, 0.24f, -2.60f), new Vector3(0f, 90f, 0f), Vector3.one);
            if (southFrenchDoor != null)
            {
                MarkStatic(southFrenchDoor);
                AddInvisibleBoxCollider(southFrenchDoor.transform, "SouthDoorLeafSolid", new Vector3(0f, 1.48f, 0f), new Vector3(1.84f, 2.95f, 0.24f));
            }
            AddWorldInspectionTrigger(root.transform, "Trigger_VigilExitFrenchDoors", new Vector3(-5.00f, 1.50f, -2.60f), new Vector3(1.10f, 2.80f, 1.90f), "vigil_exit_french_doors", "推开钴蓝落地大门迈入烈日院落");

            // North Door (Open Passage): swung open inward against NW wall so doorway Z∈[+1.69,+3.51] is 100% unobstructed & walkable!
            GameObject northFrenchDoor = InstantiateSceneFbx("Vigil_FrenchDoorDouble.fbx", "VigilFrenchDoor_NorthOpen", root.transform, new Vector3(-4.15f, 0.24f, 3.62f), new Vector3(0f, 16f, 0f), Vector3.one);
            MarkStatic(northFrenchDoor);

            // East High Cobalt Shutter Windows at X=+6.15, Z=±2.40 (above seated elderly inmates)
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "VigilEastShutter_S", root.transform, new Vector3(6.16f, 1.69f, -2.40f), new Vector3(0f, -90f, 0f), new Vector3(0.88f, 0.66f, 1.0f)));
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "VigilEastShutter_N", root.transform, new Vector3(6.16f, 1.69f,  2.40f), new Vector3(0f, -90f, 0f), new Vector3(0.88f, 0.66f, 1.0f)));
            AddWorldInspectionTrigger(root.transform, "Trigger_VigilShutter", new Vector3(5.85f, 1.85f, 0.00f), new Vector3(1.20f, 2.60f, 6.20f), "vigil_shutter", "推开钴蓝百叶窗缝");

            // White Conical Enamel Pendant Lamp hanging from skylight boss (+0.60, 4.60, 0.00) down to Y = 3.44m
            MarkStatic(InstantiateSceneFbx("Vigil_EnamelPendantLamp.fbx", "VigilEnamelPendantLamp", root.transform, new Vector3(0.60f, 4.60f, 0.00f), Vector3.zero, Vector3.one));

            // Crisp Diagonal Volumetric Sunlight Beams from Skylight cleanly onto Empty Rush Chair (-1.45, 0.24, -1.65) & Coffin
            BuildVolumetricBeamQuad(root.transform, "VigilSkylightShaft_A", new Vector3(-0.50f, 2.38f, -0.88f), new Vector3(3.1f, 4.4f, 1f), new Vector3(18f, 22f, -26f), vigilSkylightBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilSkylightShaft_B", new Vector3(-0.50f, 2.38f, -0.88f), new Vector3(2.8f, 4.2f, 1f), new Vector3(18f, -34f, -26f), vigilSkylightBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilVerandaDoorShaft_N", new Vector3(-3.30f, 1.72f, 2.55f), new Vector3(2.8f, 1.9f, 1f), new Vector3(0f, 14f, -30f), vigilBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilEastShutterShaft_S", new Vector3(4.60f, 2.15f, -2.20f), new Vector3(2.6f, 1.5f, 1f), new Vector3(0f, -14f, 34f), vigilBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilEastShutterShaft_N", new Vector3(4.60f, 2.15f,  2.20f), new Vector3(2.6f, 1.5f, 1f), new Vector3(0f, -14f, 34f), vigilBeamMat);

            // V4 Plan A Physical PBR Lighting: 5 Baked Rectangular Portal Area Lights (Skylight + 2 West French Doors + 2 East Shutter Windows)
            // Flat unshadowed fill point lights removed so Progressive GPU 3-bounce GI + OIDN sculpt real architectural depth!
            AddBakedAreaLight(root.transform, "VigilSkylightAreaLight",    new Vector3( 0.60f, 4.52f,  0.00f), new Vector3(90f,   0f, 0f), new Vector2(4.0f, 3.2f), HexColor(0xE6F2FF), 4.2f, range: 16.0f);
            AddBakedAreaLight(root.transform, "VigilWestDoorAreaLight_N",  new Vector3(-4.85f, 1.55f,  2.60f), new Vector3( 0f,  90f, 0f), new Vector2(1.7f, 2.7f), HexColor(0xFFEBD0), 3.6f, range: 14.0f);
            AddBakedAreaLight(root.transform, "VigilWestDoorAreaLight_S",  new Vector3(-4.85f, 1.55f, -2.60f), new Vector3( 0f,  90f, 0f), new Vector2(1.7f, 2.7f), HexColor(0xFFEBD0), 3.6f, range: 14.0f);
            AddBakedAreaLight(root.transform, "VigilEastWindowAreaLight_N",new Vector3( 5.95f, 2.55f,  2.40f), new Vector3( 0f, -90f, 0f), new Vector2(1.4f, 1.9f), HexColor(0xFFF2DC), 2.4f, range: 14.0f);
            AddBakedAreaLight(root.transform, "VigilEastWindowAreaLight_S",new Vector3( 5.95f, 2.55f, -2.40f), new Vector3( 0f, -90f, 0f), new Vector2(1.4f, 1.9f), HexColor(0xFFF2DC), 2.4f, range: 14.0f);
            AddPointLight(root.transform, "VigilMainPendantLight", new Vector3(0.60f, 3.22f, 0.00f), HexColor(0xFFDFAA), 1.8f, 7.5f, LightmapBakeType.Mixed, LightShadows.Soft);
            AddSpotLight(root.transform, "VigilSkylightChairSpot", new Vector3(0.45f, 4.35f, -0.15f), new Vector3(-1.35f, 0.45f, -1.55f), HexColor(0xFFF2DC), 6.5f, 12.0f, 44f, 20f, LightmapBakeType.Mixed, LightShadows.Soft);
            AddPointLight(root.transform, "VigilCorridorCoolFill", new Vector3(0.60f, 3.05f, 9.20f), new Color(0.92f, 0.96f, 1.00f), 0.9f, 11.0f, LightmapBakeType.Baked, LightShadows.None);

            // 2 Baked Box-Projected Reflection Probes (Hall Interior + Sunlit Cypress Courtyard)
            AddBakedReflectionProbe(root.transform, "VigilHallReflectionProbe",      new Vector3(  0.6f, 2.2f, 0.0f), new Vector3(12.2f,  4.8f, 13.5f));
            AddBakedReflectionProbe(root.transform, "VigilCourtyardReflectionProbe", new Vector3(-16.0f, 3.0f, 0.0f), new Vector3(24.0f, 10.0f, 24.0f));

            // -----------------------------------------------------------------
            // CENTER COFFIN, SUNLIT EMPTY RUSH CHAIR & GROUNDED ACTORS (Y = +0.240m)
            // -----------------------------------------------------------------
            GameObject coffinGo = InstantiateSceneFbx("Vigil_CoffinAssembly.fbx", "CoffinBody", root.transform, new Vector3(0.60f, 0.24f, 0.40f), Vector3.zero, Vector3.one);
            if (coffinGo == null)
            {
                coffinGo = CreateFacetedMesh("CoffinBody", root.transform, new Vector3(0.60f, 0.90f, 0.40f), Vector3.one, Vector3.zero, OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_AmberCoffin"), FacetedMeshFactory.CreateBeveledCoffinMesh("FrenchHexCoffin"));
            }
            MarkStatic(coffinGo);
            var coffinCol = coffinGo.AddComponent<BoxCollider>();
            coffinCol.center = new Vector3(0f, 0.62f, 0f);
            coffinCol.size = new Vector3(2.14f, 1.24f, 0.92f);
            coffinGo.AddComponent<GazeTarget>().Set("CoffinScrews", "未拧紧的亮银色棺木螺丝");
            coffinGo.AddComponent<WorldInteractable>().Configure("vigil_coffin", "端详松木棺与四枚未拧紧螺丝");

            // Sunlit Empty Rush Chair Main Trigger: TripoHero/Vigil_RushChair_Tripo.fbx (fallback Vigil_WoodenChair.fbx)
            GameObject emptyChair = InstantiateTripoOrFallbackFbx(
                "Vigil_RushChair_Tripo.fbx",
                "Vigil_WoodenChair.fbx",
                "VigilSunlitEmptyRushChair",
                root.transform,
                new Vector3(-1.45f, 0.24f, -1.65f),
                new Vector3(0f, 36f, 0f),
                Vector3.one);
            if (emptyChair != null)
            {
                MarkStatic(emptyChair);
                var chairCol = emptyChair.AddComponent<BoxCollider>();
                chairCol.center = new Vector3(0f, 0.46f, 0f);
                chairCol.size = new Vector3(0.56f, 0.94f, 0.56f);
                emptyChair.AddComponent<WorldInteractable>().Configure("vigil_empty_chair", "坐上棺木旁的空木椅守灵");
            }
            else
            {
                AddWorldInspectionTrigger(root.transform, "Trigger_VigilEmptyChair", new Vector3(-1.45f, 0.75f, -1.65f), new Vector3(0.75f, 1.0f, 0.75f), "vigil_empty_chair", "坐上棺木旁的空木椅守灵");
            }

            // Actor_Nurse seated right of coffin (nudged forward-right for 100% unobstructed #E60012 red facial bandage)
            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Nurse", root.transform, new Vector3(2.55f, 0.24f, 0.95f), new Vector3(0f, -140f, 0f), Vector3.one));
            var nurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Actor_Nurse", root.transform, new Vector3(2.55f, 0.24f, 0.95f), -140f, seated: true);
            nurse.AddComponent<GazeTarget>().Set("NurseRedBandage", "护士脸上的正红绷带");
            nurse.AddComponent<WorldInteractable>().Configure("vigil_nurse", "凝视静默织毛线的红绷带护士");
            nurseAnchor = nurse.transform;

            // Actor_Caretaker standing upright (Idle_Stand) beside Coffee Side Table against West wall pier holding canary mug
            var caretaker = SculptedActorBuilder.CreateActor(ActorArchetype.Caretaker, "Actor_Caretaker", root.transform, new Vector3(-3.55f, 0.24f, 0.35f), 95f, seated: false, overrideInitialState: "Idle_Stand");
            caretaker.AddComponent<GazeTarget>().Set("YellowCoffeeCup", "看门人的亮黄色热咖啡杯");

            GameObject coffeeStool = InstantiateSceneFbx("Vigil_SideTableCoffee.fbx", "VigilCoffeeStool", root.transform, new Vector3(-3.85f, 0.24f, -0.75f), new Vector3(0f, 18f, 0f), Vector3.one);
            if (coffeeStool == null)
            {
                coffeeStool = new GameObject("VigilCoffeeStool");
                coffeeStool.transform.SetParent(root.transform, false);
                coffeeStool.transform.localPosition = new Vector3(-3.85f, 0.24f, -0.75f);
            }
            MarkStatic(coffeeStool);
            var stoolCol = coffeeStool.AddComponent<BoxCollider>();
            stoolCol.center = new Vector3(0f, 0.45f, 0f);
            stoolCol.size = new Vector3(0.68f, 0.90f, 0.68f);
            coffeeStool.AddComponent<WorldInteractable>().Configure("vigil_coffee", "端起看门人的热牛奶咖啡");

            // 5 Elderly Inmates (Actor_Perez + 4 Elders) seated neatly along East wall X=+5.10, Y=+0.24m
            var eastInmates = new (ActorArchetype arch, string name, float z, string state)[]
            {
                (ActorArchetype.Juror, "Actor_Elder_0", -3.40f, "Idle_Sit"),
                (ActorArchetype.Juror, "Actor_Elder_1", -1.70f, "Chaplain_Hands"),
                (ActorArchetype.Perez, "Actor_Perez",    0.00f, null),
                (ActorArchetype.Juror, "Actor_Elder_2",  1.70f, "Idle_Sit"),
                (ActorArchetype.Juror, "Actor_Elder_3",  3.40f, "Chaplain_Hands")
            };
            for (int i = 0; i < eastInmates.Length; i++)
            {
                var inm = eastInmates[i];
                Vector3 pos = new Vector3(5.10f, 0.24f, inm.z);
                MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", $"Chair_{inm.name}", root.transform, pos, new Vector3(0f, -90f, 0f), Vector3.one));
                SculptedActorBuilder.CreateActor(inm.arch, inm.name, root.transform, pos, -90f, seated: true, overrideInitialState: inm.state);
            }

            // 3 LightProbeGroups covering Courtyard, Veranda+Hall, and Pure-Indoor Director Corridor
            AddLightProbeGroup(root.transform, "VigilProbes_Courtyard",   new Vector3(-16.0f, 1.40f, 0.0f), new Vector3(12.0f, 2.4f, 16.0f), 4, 2, 4);
            AddLightProbeGroup(root.transform, "VigilProbes_VerandaHall", new Vector3(  0.5f, 1.60f, 0.0f), new Vector3(18.0f, 2.4f, 14.0f), 6, 3, 5);
            AddLightProbeGroup(root.transform, "VigilProbes_Corridor",    new Vector3(  0.6f, 1.50f, 9.0f), new Vector3( 9.0f, 2.2f,  4.5f), 4, 2, 2);

            // Spawn & Audit Camera Anchors (per Manifest §1.2 & §4.2)
            var spawnGo = CreateAnchor("VigilSpawn", root.transform, new Vector3(-18.50f, 0.06f, 0.00f), new Vector3(0f, 90f, 0f));
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(-3.20f, 2.05f, -4.40f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3( 1.10f, 1.15f,  1.20f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 2: V3 220m x 185m 3-TIER PARALLEL BELCOURT PORT TOWN (Origin = (0, 0, 420))
        // Tier 1 (North +Z): West Bathing Cove | Center Sailboat Basin | East Commercial Cargo Port
        // Tier 2 (Middle):   Horizontal E-W Rue de Lyon Tram Blvd + 3 Palm Sea-Alleys + Meursault 2F Balcony
        // Tier 3 (South -Z): SW Casbah Stepped Arch Alley + South Terraced Hillside + NE Courthouse Dome
        // =========================================================================
        private static GameObject BuildAlgiersWalkableHubZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_AlgiersBalcony");
            root.transform.position = AlgiersZoneOrigin;

            var terracottaDarkMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var coralMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var saffronMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var warmPlasterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var ochreMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var cobaltShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CobaltShutter");
            var turqShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseShutter");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ironMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WroughtIron");
            var seaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseSea");
            var emeraldMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PalmEmerald");
            var trunkMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PalmTrunk");
            var emberMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Accent_NurseRed");
            var brassMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_BrassGold");
            var slateMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_ActorCoolSlate");

            // ---------------------------------------------------------------------
            // 0. TOWN BASE GROUND, CONTINUOUS OCHRE HILLSIDE TERRAIN, RUE DE LYON & CORNICHE
            // ---------------------------------------------------------------------
            // Continuous ochre Mediterranean terrain base slab across South/SW Hillside & Casbah (X ∈ [-120, +120], Z ∈ [-105, +35], top Y = -0.15m)
            GameObject hillsideTerrainBase = CreateFacetedCube("BelcourtHillsideTerrainBase", root.transform, new Vector3(0f, -0.35f, -35.0f), new Vector3(240f, 0.40f, 140.0f), Vector3.zero, ochreMat, keepCollider: false);
            MarkStatic(hillsideTerrainBase);
            SetLightmapScale(hillsideTerrainBase, 0.20f);
            MarkStatic(CreateFacetedCube("BelcourtGroundCollider", root.transform, new Vector3(0f, -0.10f, 4.0f), new Vector3(212f, 0.20f, 64.0f), Vector3.zero, warmPlasterMat, keepCollider: true));
            // Horizontal East-West Rue de Lyon roadway Z ∈ [-5.0, +9.0]
            MarkStatic(CreateFacetedCube("RueDeLyonRoadwayEW", root.transform, new Vector3(0f, 0.005f, 2.0f), new Vector3(200f, 0.014f, 14.0f), Vector3.zero, ochreMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonSidewalk_S", root.transform, new Vector3(0f, 0.015f, -7.5f), new Vector3(200f, 0.030f, 5.2f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonSidewalk_N", root.transform, new Vector3(0f, 0.015f, 11.5f), new Vector3(200f, 0.030f, 5.2f), Vector3.zero, creamMat, keepCollider: false));

            // V4 Raised Cream-Stone Sidewalk Curbs (H = 0.14m) framing Rue de Lyon North (Z=+9.1, open at 3 Sea-Alleys) & South (Z=-5.1, open at Bus bay)
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_N_W1", root.transform, new Vector3(-78.9f, 0.07f,  9.10f), new Vector3(38.2f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_N_W2", root.transform, new Vector3(-30.0f, 0.07f,  9.10f), new Vector3(44.4f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_N_C",  root.transform, new Vector3( 24.3f, 0.07f,  9.10f), new Vector3(49.0f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_N_E",  root.transform, new Vector3( 78.6f, 0.07f,  9.10f), new Vector3(38.8f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_S_W",  root.transform, new Vector3(-68.4f, 0.07f, -5.10f), new Vector3(59.2f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RueDeLyonCurb_S_E",  root.transform, new Vector3( 34.4f, 0.07f, -5.10f), new Vector3(127.2f, 0.14f, 0.26f), Vector3.zero, creamMat, keepCollider: false));

            // 3 Perpendicular Palm Sea-Alleys connecting Rue de Lyon to Corniche (X = -56, -4, +54)
            MarkStatic(CreateFacetedCube("SeaAlleyPaving_West",   root.transform, new Vector3(-56.0f, 0.015f, 20.0f), new Vector3(7.6f, 0.030f, 13.0f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("SeaAlleyPaving_Center", root.transform, new Vector3( -4.0f, 0.015f, 20.0f), new Vector3(7.6f, 0.030f, 13.0f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("SeaAlleyPaving_East",   root.transform, new Vector3( 54.0f, 0.015f, 20.0f), new Vector3(10.4f, 0.030f, 13.0f), Vector3.zero, creamMat, keepCollider: false));
            // Corniche Palm Promenade Z ∈ [+26.0, +36.0], Y = +0.040m
            MarkStatic(CreateFacetedCube("CornichePromenadeSlab", root.transform, new Vector3(0f, 0.020f, 31.0f), new Vector3(198f, 0.040f, 10.2f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CornicheSeawallBulkhead", root.transform, new Vector3(0f, -0.95f, 36.0f), new Vector3(204f, 1.90f, 0.65f), Vector3.zero, creamMat, keepCollider: false));

            // ---------------------------------------------------------------------
            // TIER 1: NORTH 3-BASIN MEDITERRANEAN WATERFRONT (Z ∈ [+26, +95])
            // ---------------------------------------------------------------------
            // V4 Seamless Infinite-Horizon Mediterranean Sea (2000m x 1400m centered at (0, -0.50, +680), Coast world Z = 456.0, non-ContributeGI)
            // _HorizonColor matched to exact lower sky blue (0.34, 0.71, 0.89) so even Y=68m aerials are 100% seamless infinite ocean!
            Material medSeaMat = EnsureMediterraneanSeaMaterial(
                "Mat_AlgiersMediterraneanSea",
                coastZ: 456.0f,
                coastBlendWidth: 52.0f,
                horizonStart: 200.0f,
                horizonEnd: 620.0f,
                horizonColor: new Color(0.16f, 0.58f, 0.86f, 1f),
                fallbackMat: seaMat);
            if (medSeaMat != null && medSeaMat.HasProperty("_ShallowColor"))
            {
                medSeaMat.SetColor("_ShallowColor", new Color(0.018f, 0.560f, 0.640f, 1f));
                medSeaMat.SetColor("_MidColor", new Color(0.028f, 0.340f, 0.680f, 1f));
                medSeaMat.SetColor("_DeepColor", new Color(0.022f, 0.180f, 0.500f, 1f));
                EditorUtility.SetDirty(medSeaMat);
            }
            var unifiedSea = GameObject.CreatePrimitive(PrimitiveType.Quad);
            unifiedSea.name = "AlgiersMediterraneanSea";
            unifiedSea.transform.SetParent(root.transform, false);
            unifiedSea.transform.localPosition = new Vector3(0f, -0.50f, 680.0f);
            unifiedSea.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            unifiedSea.transform.localScale = new Vector3(2000f, 1400f, 1f);
            var seaRenderer = unifiedSea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = medSeaMat;
            seaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            seaRenderer.receiveShadows = true;
            SafeDestroy(unifiedSea.GetComponent<Collider>());

            // Modular Corniche Balustrades along Z = +35.8 (open at West Cove steps X∈[-66,-58] and East Cargo Quay X>=+34)
            float[] balustradeXs = { -92f, -84f, -76f, -69.5f, -52f, -44f, -36f, -28f, -20f, -12f, -4f, 4f, 12f, 20f, 28f };
            for (int i = 0; i < balustradeXs.Length; i++)
            {
                GameObject bal = InstantiateSceneFbx("Algiers_CornicheBalustrade.fbx", $"CornicheBalustrade_{i}", root.transform, new Vector3(balustradeXs[i], 0.04f, 35.8f), Vector3.zero, Vector3.one);
                if (bal != null)
                {
                    MarkStatic(bal);
                    AddInvisibleBoxCollider(bal.transform, "BalustradeCol", new Vector3(0f, 0.58f, 0f), new Vector3(8.0f, 1.15f, 0.48f));
                }
            }

            // 12 Corniche Date Palms along Z = +32.5 + Sea-Alley Palms framing all 3 north-south sightlines
            float[] cornichePalmXs = { -90f, -76f, -50f, -34f, -18f, -8f, 4f, 18f, 32f, 44f, 62f, 82f };
            for (int p = 0; p < cornichePalmXs.Length; p++)
            {
                float sc = 0.96f + (p % 4) * 0.05f;
                MarkStatic(InstantiateSceneFbx("Algiers_PalmTree.fbx", $"CornichePalm_{p}", root.transform, new Vector3(cornichePalmXs[p], 0.04f, 32.5f), new Vector3(0f, p * 37f, 0f), Vector3.one * sc));
            }
            Vector3[] alleyPalmPos =
            {
                new Vector3(-59.2f, 0.03f, 16.5f), new Vector3(-52.8f, 0.03f, 16.5f),
                new Vector3(-59.2f, 0.03f, 22.8f), new Vector3(-52.8f, 0.03f, 22.8f),
                new Vector3( -7.2f, 0.03f, 16.5f), new Vector3( -0.8f, 0.03f, 16.5f),
                new Vector3( -7.2f, 0.03f, 22.8f), new Vector3( -0.8f, 0.03f, 22.8f),
                new Vector3( 49.4f, 0.03f, 17.5f), new Vector3( 58.6f, 0.03f, 17.5f),
                new Vector3( 49.4f, 0.03f, 23.5f), new Vector3( 58.6f, 0.03f, 23.5f)
            };
            for (int p = 0; p < alleyPalmPos.Length; p++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_PalmTree.fbx", $"SeaAlleyPalm_{p}", root.transform, alleyPalmPos[p], new Vector3(0f, p * 49f, 0f), Vector3.one * (0.94f + (p % 3) * 0.06f)));
            }

            // --- TIER 1A: WEST BATHING COVE (Bains du Port, X ∈ [-105, -34]) ---
            MarkStatic(CreateFacetedCube("WestCoveBeachSand", root.transform, new Vector3(-66.0f, -0.06f, 39.6f), new Vector3(58.0f, 0.14f, 7.2f), Vector3.zero, sandMat, keepCollider: true));
            // Curving Ochre/Terracotta Reef Promontories shielding West Bathing Cove
            var coveRocks = new (string name, Vector3 pos, float yaw, Vector3 scale)[]
            {
                ("WestCoveRock_W1", new Vector3(-98.0f, -0.45f, 52.0f),  22f, Vector3.one),
                ("WestCoveRock_W2", new Vector3(-102.0f,-0.45f, 66.0f), -15f, new Vector3(1.10f, 1.05f, 1.15f)),
                ("WestCoveRock_E1", new Vector3(-36.0f, -0.45f, 54.0f), -28f, Vector3.one),
                ("WestCoveRock_E2", new Vector3(-34.0f, -0.45f, 68.0f),  12f, new Vector3(0.95f, 0.90f, 1.05f))
            };
            for (int r = 0; r < coveRocks.Length; r++)
            {
                var cr = coveRocks[r];
                GameObject rk = InstantiateSceneFbx("Algiers_CoveBreakwaterRock.fbx", cr.name, root.transform, cr.pos, new Vector3(0f, cr.yaw, 0f), cr.scale);
                if (rk != null)
                {
                    MarkStatic(rk);
                    AddInvisibleBoxCollider(rk.transform, "RockCol", new Vector3(0f, 2.4f, 0f), new Vector3(14.0f, 5.0f, 10.5f));
                }
            }

            // 2× ChangingCabanaRow (6 total striped blue/white cabanas facing +Z sea along Z = +39.5)
            float[] cabanaXs = { -73.0f, -52.0f };
            for (int cb = 0; cb < cabanaXs.Length; cb++)
            {
                GameObject cab = InstantiateSceneFbx("Algiers_ChangingCabanaRow.fbx", $"WestCoveCabanaRow_{cb}", root.transform, new Vector3(cabanaXs[cb], 0.00f, 39.5f), Vector3.zero, Vector3.one);
                if (cab != null)
                {
                    MarkStatic(cab);
                    AddInvisibleBoxCollider(cab.transform, "CabanaSolid", new Vector3(0f, 1.40f, 0f), new Vector3(4.80f, 2.80f, 2.00f));
                }
            }

            // Walkable West Bathing Jetty extending from Corniche Z=+36.0 smoothly to Z=+58.5 (deck top Y=+0.550m!)
            // Approach boardwalk Z∈[+36.4,+48.2] + Algiers_BathingJettyRaft at (-62.0, 0.0, +48.1) ending at Z=+58.5!
            MarkStatic(CreateFacetedCube("WestJettyApproachDeck", root.transform, new Vector3(-62.0f, 0.48f, 42.3f), new Vector3(3.80f, 0.14f, 11.8f), Vector3.zero, woodMat, keepCollider: false));
            AddInvisibleBoxCollider(root.transform, "WestJettyApproachCol", new Vector3(-62.0f, 0.275f, 42.3f), new Vector3(3.80f, 0.55f, 11.8f));
            AddSlopedBoxCollider(root.transform, "WestJettyCornicheRamp", new Vector3(-62.0f, 0.24f, 35.85f), new Vector3(4.20f, 0.14f, 1.35f), new Vector3(-24.5f, 0f, 0f));
            AddInvisibleBoxCollider(root.transform, "WestJettyApproachGuardW", new Vector3(-63.95f, 1.35f, 42.3f), new Vector3(0.16f, 1.60f, 11.8f));
            AddInvisibleBoxCollider(root.transform, "WestJettyApproachGuardE", new Vector3(-60.05f, 1.35f, 42.3f), new Vector3(0.16f, 1.60f, 11.8f));

            GameObject jetty = InstantiateSceneFbx("Algiers_BathingJettyRaft.fbx", "AlgiersWestBathingJetty", root.transform, new Vector3(-62.0f, 0f, 48.1f), Vector3.zero, Vector3.one);
            if (jetty != null)
            {
                MarkStatic(jetty);
                AddInvisibleBoxCollider(jetty.transform, "JettyCabanaDeckCollider", new Vector3(0f, 0.275f, 2.20f), new Vector3(5.6f, 0.55f, 4.40f));
                AddInvisibleBoxCollider(jetty.transform, "JettySeawardPierCollider", new Vector3(0f, 0.275f, 7.40f), new Vector3(3.6f, 0.55f, 6.00f));
                AddInvisibleBoxCollider(jetty.transform, "JettyCabanaLeftSolid", new Vector3(-1.96f, 1.65f, 2.25f), new Vector3(1.48f, 2.25f, 1.76f));
                AddInvisibleBoxCollider(jetty.transform, "JettyCabanaRightSolid", new Vector3(1.96f, 1.65f, 2.25f), new Vector3(1.48f, 2.25f, 1.76f));
                AddInvisibleBoxCollider(jetty.transform, "JettyGuardLeft", new Vector3(-1.86f, 1.35f, 7.40f), new Vector3(0.14f, 1.60f, 6.20f));
                AddInvisibleBoxCollider(jetty.transform, "JettyGuardRight", new Vector3(1.86f, 1.35f, 7.40f), new Vector3(0.14f, 1.60f, 6.20f));
                AddInvisibleBoxCollider(jetty.transform, "JettyGuardEnd", new Vector3(0f, 1.35f, 10.45f), new Vector3(3.7f, 1.60f, 0.16f));
                AddInvisibleBoxCollider(jetty.transform, "JettySideGuardW", new Vector3(-2.85f, 1.35f, 2.20f), new Vector3(0.14f, 1.60f, 4.50f));
                AddInvisibleBoxCollider(jetty.transform, "JettySideGuardE", new Vector3(2.85f, 1.35f, 2.20f), new Vector3(0.14f, 1.60f, 4.50f));
            }

            // Floating Bathing Raft beside West Jetty + leisure_raft_swim & belcourt_raft triggers
            MarkStatic(InstantiateSceneFbx("Algiers_BathingRaft.fbx", "AlgiersFloatingBathingRaft", root.transform, new Vector3(-69.5f, -0.34f, 63.5f), new Vector3(0f, 18f, 0f), Vector3.one));
            AddWorldInspectionTrigger(root.transform, "Trigger_LeisureRaftSwim", new Vector3(-69.50f, 0.80f, 63.50f), new Vector3(4.2f, 2.2f, 4.2f), "leisure_raft_swim", "登上西湾浮木筏听海浪晒太阳");
            AddWorldInspectionTrigger(root.transform, "Inspect_BathingRaft", new Vector3(-63.10f, 1.25f, 56.50f), new Vector3(3.2f, 2.2f, 3.4f), "belcourt_raft", "俯望西湾海滨浴场浮木筏");

            // Far-West Cliffside Coastal Road Ramp visually leading toward Masson's Beach (-102, 0 -> +4.5, +22)
            MarkStatic(CreateFacetedCube("WestCoastalRoadRamp", root.transform, new Vector3(-103.5f, 2.15f, 22.0f), new Vector3(16.0f, 0.50f, 7.6f), new Vector3(0f, 0f, -15.5f), ochreMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("WestCoastalCliffBacking", root.transform, new Vector3(-108.0f, 5.20f, 14.0f), new Vector3(12.0f, 10.4f, 32.0f), new Vector3(0f, 8f, 0f), coralMat, keepCollider: true));

            // --- TIER 1B: CENTER SAILBOAT BASIN (X ∈ [-34, +34]) ---
            // Stone Inner Mole Pier jutting North at X = +10.0, Z ∈ [+36, +64], deck Y = +0.35m
            float[] moleZs = { 42.0f, 54.0f, 62.0f };
            for (int m = 0; m < moleZs.Length; m++)
            {
                GameObject mq = InstantiateSceneFbx("Algiers_BreakwaterQuayWall.fbx", $"CenterMolePier_{m}", root.transform, new Vector3(10.0f, 0.35f, moleZs[m]), new Vector3(0f, 90f, 0f), new Vector3(m == 2 ? 0.50f : 1.0f, 1.0f, 1.0f));
                if (mq != null)
                {
                    MarkStatic(mq);
                    AddInvisibleBoxCollider(mq.transform, "MoleDeckCol", new Vector3(0f, -0.25f, 0f), new Vector3(12.0f, 0.50f, 4.2f));
                }
            }
            AddSlopedBoxCollider(root.transform, "CenterMoleStepRamp", new Vector3(10.0f, 0.16f, 35.8f), new Vector3(4.0f, 0.14f, 1.0f), new Vector3(-19f, 0f, 0f));

            // 7 Moored Sailboats framed cleanly through Central Palm Sea-Alley (X = -4.0)
            Vector3[] sailboatPositions =
            {
                new Vector3(-22.0f, -0.34f, 50.0f),
                new Vector3(-12.5f, -0.34f, 46.5f),
                new Vector3( -4.8f, -0.34f, 52.5f),
                new Vector3( -1.2f, -0.34f, 64.0f),
                new Vector3(  4.5f, -0.34f, 48.5f),
                new Vector3( 19.5f, -0.34f, 54.0f),
                new Vector3( 27.0f, -0.34f, 62.0f)
            };
            for (int b = 0; b < sailboatPositions.Length; b++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_Sailboat.fbx", $"HarborSailboat_{b}", root.transform, sailboatPositions[b], new Vector3(0f, 18f + b * 31f, 0f), Vector3.one));
            }

            // --- TIER 1C: EAST COMMERCIAL CARGO PORT (X ∈ [+34, +105], Quay Y = +0.060m) ---
            MarkStatic(CreateFacetedCube("EastCargoPortApron_S", root.transform, new Vector3(68.0f, -0.02f, 33.0f), new Vector3(68.0f, 0.16f, 14.0f), Vector3.zero, creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("EastCargoPortApron_Pier", root.transform, new Vector3(87.0f, -0.02f, 62.0f), new Vector3(30.0f, 0.16f, 48.0f), Vector3.zero, creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("EastCargoPierBulkhead", root.transform, new Vector3(72.0f, -1.15f, 62.0f), new Vector3(0.60f, 2.30f, 48.0f), Vector3.zero, creamMat, keepCollider: false));
            AddInvisibleBoxCollider(root.transform, "EastCargoQuayGuard_W", new Vector3(71.8f, 0.90f, 62.0f), new Vector3(0.28f, 1.80f, 46.0f));
            AddInvisibleBoxCollider(root.transform, "EastCargoQuayGuard_N", new Vector3(87.0f, 0.90f, 86.0f), new Vector3(32.0f, 1.80f, 0.30f));
            AddInvisibleBoxCollider(root.transform, "EastCargoQuayGuard_E", new Vector3(102.5f, 2.0f, 56.0f), new Vector3(0.50f, 4.0f, 64.0f));

            // L-Shaped Concrete Breakwater along Z = +84.0 (X ∈ [+30, +104]) + East Quay Wall segments
            float[] northBreakwaterXs = { 36f, 48f, 60f, 72f, 84f, 96f };
            for (int i = 0; i < northBreakwaterXs.Length; i++)
            {
                GameObject bw = InstantiateSceneFbx("Algiers_BreakwaterQuayWall.fbx", $"EastBreakwaterNorth_{i}", root.transform, new Vector3(northBreakwaterXs[i], 0.06f, 84.0f), Vector3.zero, Vector3.one);
                if (bw != null)
                {
                    MarkStatic(bw);
                    AddInvisibleBoxCollider(bw.transform, "BreakwaterDeckCol", new Vector3(0f, -0.20f, 0f), new Vector3(12.0f, 0.40f, 4.2f));
                }
            }
            float[] eastQuayZs = { 45f, 57f, 69f, 79f };
            for (int i = 0; i < eastQuayZs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_BreakwaterQuayWall.fbx", $"EastCargoQuayWall_{i}", root.transform, new Vector3(73.8f, 0.06f, eastQuayZs[i]), new Vector3(0f, -90f, 0f), Vector3.one));
            }

            // Harbor Lighthouse on West Tip of Concrete Breakwater (+36.0, 0.06, +84.0)
            GameObject lighthouse = InstantiateSceneFbx("Algiers_HarborLighthouse.fbx", "AlgiersHarborLighthouse", root.transform, new Vector3(36.0f, 0.06f, 84.0f), Vector3.zero, Vector3.one);
            if (lighthouse != null)
            {
                MarkStatic(lighthouse);
                AddInvisibleBoxCollider(lighthouse.transform, "LighthouseCol", new Vector3(0f, 7.0f, 0f), new Vector3(4.2f, 14.0f, 4.2f));
            }

            // 2× TripoHero Cargo Steamers moored cleanly in East Cargo Basin (waterline Y = -1.65f so lower terracotta hull sits half-submerged!)
            GameObject steamer1 = InstantiateTripoOrFallbackFbx("Algiers_CargoSteamer_Tripo.fbx", "Algiers_Sailboat.fbx", "AlgiersCargoSteamer_1", root.transform, new Vector3(66.0f, -1.65f, 54.0f), Vector3.zero, Vector3.one);
            if (steamer1 != null)
            {
                MarkStatic(steamer1);
                AddInvisibleBoxCollider(steamer1.transform, "SteamerCol_1", new Vector3(0f, 4.25f, 0f), new Vector3(6.0f, 8.5f, 23.5f));
            }
            GameObject steamer2 = InstantiateTripoOrFallbackFbx("Algiers_CargoSteamer_Tripo.fbx", "Algiers_Sailboat.fbx", "AlgiersCargoSteamer_2", root.transform, new Vector3(52.0f, -1.65f, 77.5f), new Vector3(0f, 90f, 0f), Vector3.one);
            if (steamer2 != null)
            {
                MarkStatic(steamer2);
                AddInvisibleBoxCollider(steamer2.transform, "SteamerCol_2", new Vector3(0f, 4.25f, 0f), new Vector3(6.0f, 8.5f, 23.5f));
            }

            // Hero TripoHero Harbor Crane (+75.5, 0.06, +58.0, canonical landmark name "AlgiersHarborCranePier") + Secondary Crane (+75.5, 0.06, +74.0)
            GameObject heroCrane = InstantiateTripoOrFallbackFbx("Algiers_HarborCrane_Tripo.fbx", "Algiers_HarborCranePier.fbx", "AlgiersHarborCranePier", root.transform, new Vector3(75.5f, 0.06f, 58.0f), new Vector3(0f, -90f, 0f), Vector3.one);
            if (heroCrane != null)
            {
                MarkStatic(heroCrane);
                AddInvisibleBoxCollider(heroCrane.transform, "CraneBaseSolid", new Vector3(0f, 1.60f, 0f), new Vector3(3.8f, 3.2f, 3.8f));
            }
            AddWorldInspectionTrigger(root.transform, "Inspect_HarborCrane", new Vector3(75.50f, 1.40f, 56.20f), new Vector3(5.6f, 2.8f, 4.2f), "belcourt_crane", "仰望东港货运吊机与蒸汽货轮");

            GameObject secCrane = InstantiateSceneFbx("Algiers_HarborCranePier.fbx", "AlgiersHarborCrane_Secondary", root.transform, new Vector3(75.5f, 0.06f, 74.0f), new Vector3(0f, -90f, 0f), Vector3.one);
            if (secCrane != null)
            {
                MarkStatic(secCrane);
                AddInvisibleBoxCollider(secCrane.transform, "CraneSecBaseSolid", new Vector3(0f, 1.40f, 0f), new Vector3(3.3f, 2.8f, 3.3f));
            }

            // 2× Cargo Warehouses along East Quay X=+91.0 (Z=+46 & +65, loading arches facing West -X onto apron!)
            float[] warehouseZs = { 46.0f, 65.0f };
            for (int w = 0; w < warehouseZs.Length; w++)
            {
                GameObject wh = InstantiateSceneFbx("Algiers_CargoWarehouse.fbx", $"AlgiersCargoWarehouse_{w}", root.transform, new Vector3(91.0f, 0.06f, warehouseZs[w]), new Vector3(0f, -90f, 0f), Vector3.one);
                if (wh != null)
                {
                    MarkStatic(wh);
                    AddInvisibleBoxCollider(wh.transform, "WarehouseCol", new Vector3(0f, 3.70f, 0f), new Vector3(16.0f, 7.4f, 9.8f));
                }
            }

            // V4 East Cargo Port Wooden Shipping Crate Stacks neatly aligned along warehouse apron (X∈[+83,+86], Z∈[+46,+65])
            BuildCargoCrateStack(root.transform, "EastPortCrateStack_0", new Vector3(84.4f, 0.06f, 46.8f),   6f, woodMat, ochreMat, ironMat, creamMat);
            BuildCargoCrateStack(root.transform, "EastPortCrateStack_1", new Vector3(83.6f, 0.06f, 52.5f), -11f, woodMat, ochreMat, ironMat, creamMat);
            BuildCargoCrateStack(root.transform, "EastPortCrateStack_2", new Vector3(84.8f, 0.06f, 59.5f),  14f, woodMat, ochreMat, ironMat, creamMat);
            BuildCargoCrateStack(root.transform, "EastPortCrateStack_3", new Vector3(83.8f, 0.06f, 65.2f),  -5f, woodMat, ochreMat, ironMat, creamMat);

            // Colonial Shipping Office at (+78.0, 0.06, +29.5) facing North (+Z) onto East Cargo Apron
            GameObject shippingOffice = InstantiateSceneFbx("Algiers_ShippingOffice.fbx", "AlgiersShippingOffice", root.transform, new Vector3(78.0f, 0.06f, 29.5f), Vector3.zero, Vector3.one);
            if (shippingOffice != null)
            {
                MarkStatic(shippingOffice);
                AddInvisibleBoxCollider(shippingOffice.transform, "ShippingOfficeRearSolid", new Vector3(0f, 4.20f, -1.40f), new Vector3(11.6f, 8.4f, 5.2f));
                AddInvisibleBoxCollider(shippingOffice.transform, "ShippingOfficeDeskSolid", new Vector3(0f, 0.55f, 1.98f), new Vector3(3.4f, 1.10f, 0.85f));
            }

            // Hidden Ending 1B Grey Paris quay spectators (staged along East Cargo Quay facing Steamer 1; activated only in Ending 1B!)
            var greyParisRow = new GameObject("GreyParisSpectatorsRoot");
            greyParisRow.transform.SetParent(root.transform, false);
            for (int g = 0; g < 5; g++)
            {
                var spec = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"GreyParisSpectator_{g}", greyParisRow.transform, new Vector3(72.6f, 0.06f, 47.0f + g * 1.65f), -90f, seated: false);
                var specCol = spec.GetComponent<Collider>();
                if (specCol != null) specCol.enabled = false;
            }
            greyParisRow.SetActive(false);

            // ---------------------------------------------------------------------
            // TIER 2: HORIZONTAL EAST-WEST RUE DE LYON TRAM BOULEVARD (X ∈ [-98, +98])
            // ---------------------------------------------------------------------
            // Dual East-West Steel Tram Tracks (Eastbound Z=+0.60, Westbound Z=+3.40, X ∈ [-94, +94])
            MarkStatic(CreateFacetedCube("TramTrack_EB_S", root.transform, new Vector3(0f, 0.016f, -0.10f), new Vector3(188f, 0.02f, 0.08f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TramTrack_EB_N", root.transform, new Vector3(0f, 0.016f,  1.30f), new Vector3(188f, 0.02f, 0.08f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TramTrack_WB_S", root.transform, new Vector3(0f, 0.016f,  2.70f), new Vector3(188f, 0.02f, 0.08f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TramTrack_WB_N", root.transform, new Vector3(0f, 0.016f,  4.10f), new Vector3(188f, 0.02f, 0.08f), Vector3.zero, ironMat, keepCollider: false));

            // Continuous Overhead Contact Wires at exact Y = 3.850m over both E-W tram tracks
            MarkStatic(CreateFacetedCube("TramOverheadWire_EB", root.transform, new Vector3(0f, 3.850f, 0.60f), new Vector3(184f, 0.026f, 0.026f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TramOverheadWire_WB", root.transform, new Vector3(0f, 3.850f, 3.40f), new Vector3(184f, 0.026f, 0.026f), Vector3.zero, ironMat, keepCollider: false));

            // 12 Offset Rotated Catenary Arches spanning horizontal E-W Rue de Lyon (NO pole at X = 0 so 2F Balcony has panoramic view!)
            float[] catenaryXs = { -88f, -72f, -56f, -40f, -24f, -8f, 8f, 24f, 40f, 56f, 72f, 88f };
            for (int c = 0; c < catenaryXs.Length; c++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_CatenaryArch.fbx", $"AlgiersCatenaryArch_{c}", root.transform, new Vector3(catenaryXs[c], 0f, 2.0f), new Vector3(0f, 90f, 0f), Vector3.one));
            }

            // Patrolling Belcourt Tram (TripoHero/Algiers_BelcourtTram_Tripo.fbx, fallback Algiers_Streetcar.fbx)
            // Parent rotated yaw = +90° so StreetcarPatrol's local-Z motion drives cleanly East-West along X ∈ [-78, +78] at Z = +0.60!
            var tramPivot = new GameObject("AlgiersTramTrackPivot");
            tramPivot.transform.SetParent(root.transform, false);
            tramPivot.transform.localPosition = new Vector3(0f, 0f, 0.60f);
            tramPivot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            GameObject tram = InstantiateTripoOrFallbackFbx("Algiers_BelcourtTram_Tripo.fbx", "Algiers_Streetcar.fbx", "AlgiersStreetcar", tramPivot.transform, new Vector3(0f, 0f, -4.0f), Vector3.zero, Vector3.one);
            if (tram != null)
            {
                var tramCol = tram.AddComponent<BoxCollider>();
                tramCol.center = new Vector3(0f, 1.48f, 0f);
                tramCol.size = new Vector3(2.20f, 2.95f, 6.65f);
                var patrol = tram.AddComponent<StreetcarPatrol>();
                patrol.Configure(-78f, 78f, 2.10f, 5.5f);
            }

            // Colonial Suburban Bus (TripoHero/Algiers_ColonialBus_Tripo.fbx) at (-34.0, 0, -5.2) yaw -90° + Day 18 Exit Trigger
            GameObject colonialBus = InstantiateTripoOrFallbackFbx("Algiers_ColonialBus_Tripo.fbx", "Algiers_Streetcar.fbx", "AlgiersColonialBus", root.transform, new Vector3(-34.0f, 0f, -5.2f), new Vector3(0f, -90f, 0f), Vector3.one);
            if (colonialBus != null)
            {
                MarkStatic(colonialBus);
                AddInvisibleBoxCollider(colonialBus.transform, "ColonialBusSolid", new Vector3(0f, 1.55f, 0f), new Vector3(2.45f, 3.10f, 8.10f));
            }
            AddWorldInspectionTrigger(root.transform, "Trigger_BelcourtBusDepart", new Vector3(-34.00f, 1.35f, -5.20f), new Vector3(8.6f, 2.8f, 3.8f), "belcourt_bus_depart", "登上城郊巴士赴马松海滩");

            // South Sidewalk Street Furniture: Tram/Bus Stop (-22, -8.2), Corner Fountain (-14.5, -7.8), Newsstand (+18.5, -7.8)
            GameObject busStop = InstantiateSceneFbx("Algiers_TramBusStop.fbx", "AlgiersTramBusStop", root.transform, new Vector3(-22.0f, 0.03f, -8.20f), Vector3.zero, Vector3.one);
            if (busStop != null)
            {
                MarkStatic(busStop);
                AddInvisibleBoxCollider(busStop.transform, "TramStopBackSolid", new Vector3(0f, 1.30f, -0.76f), new Vector3(4.3f, 2.6f, 0.28f));
            }
            AddWorldInspectionTrigger(root.transform, "Inspect_TramBusStop", new Vector3(-22.00f, 1.25f, -7.60f), new Vector3(4.6f, 2.4f, 2.0f), "belcourt_busstop", "查看电车与马松海滩巴士时刻表");

            // Subtle Dark-Shadow Smoking Silhouettes opposite Tram Stop under North Arcade (activated Raymond Beat 2 / Days 11-17)
            var shadowGroup = new GameObject("Algiers_TramShadowFigures");
            shadowGroup.transform.SetParent(root.transform, false);
            BuildTramShadowSilhouette(shadowGroup.transform, "TramShadow_A", new Vector3(-23.2f, 0.03f, 10.4f), 174f, slateMat, emberMat);
            BuildTramShadowSilhouette(shadowGroup.transform, "TramShadow_B", new Vector3(-21.6f, 0.03f, 10.4f), -170f, slateMat, emberMat);
            shadowGroup.SetActive(false);

            GameObject fountain = InstantiateSceneFbx("Algiers_CornerFountain.fbx", "AlgiersCornerFountain", root.transform, new Vector3(-14.50f, 0.03f, -7.80f), Vector3.zero, Vector3.one);
            if (fountain != null)
            {
                MarkStatic(fountain);
                AddInvisibleBoxCollider(fountain.transform, "FountainSolid", new Vector3(0f, 0.90f, 0f), new Vector3(2.0f, 1.8f, 2.0f));
            }
            AddWorldInspectionTrigger(root.transform, "Inspect_Fountain", new Vector3(-14.50f, 1.05f, -7.80f), new Vector3(2.9f, 2.0f, 2.9f), "belcourt_fountain", "掬一捧街角石砌饮水泉凉水");

            GameObject newsstand = InstantiateSceneFbx("Algiers_NewsstandKiosk.fbx", "AlgiersNewsstandKiosk", root.transform, new Vector3(18.50f, 0.03f, -7.80f), new Vector3(0f, -25f, 0f), Vector3.one);
            if (newsstand != null)
            {
                MarkStatic(newsstand);
                AddInvisibleBoxCollider(newsstand.transform, "NewsstandSolid", new Vector3(0f, 1.50f, 0f), new Vector3(2.2f, 3.0f, 2.2f));
            }
            AddWorldInspectionTrigger(root.transform, "Inspect_Newsstand", new Vector3(18.50f, 1.25f, -7.80f), new Vector3(2.9f, 2.4f, 2.9f), "belcourt_newsstand", "翻看报刊亭《阿尔及尔晚报》");

            // ---------------------------------------------------------------------
            // NORTH COMMERCIAL STRIP (OPPOSITE BALCONY, Z = +15.8, yaw = 180° facing South -Z)
            // Leaves 3 Perpendicular Palm Sea-Alleys WIDE OPEN at X=-56, X=-4, X=+54!
            // ---------------------------------------------------------------------
            // Block A (Far-West X ∈ [-96, -60])
            float[] northBlockAXs = { -91.6f, -82.4f, -73.2f, -64.0f };
            for (int i = 0; i < northBlockAXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"NorthArcade_W_{i}", root.transform, new Vector3(northBlockAXs[i], 0f, 16.2f), new Vector3(0f, 180f, 0f), Vector3.one));
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"CornicheBackFacade_W_{i}", root.transform, new Vector3(northBlockAXs[i], 0f, 23.6f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "NorthBlockA_Solid", new Vector3(-77.8f, 4.6f, 19.9f), new Vector3(36.8f, 9.2f, 10.6f));

            // Block B (Mid-West X ∈ [-52, -8])
            float[] northBlockBXs = { -47.2f, -38.0f, -28.8f, -19.6f };
            for (int i = 0; i < northBlockBXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"NorthArcade_MW_{i}", root.transform, new Vector3(northBlockBXs[i], 0f, 16.2f), new Vector3(0f, 180f, 0f), Vector3.one));
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"CornicheBackFacade_MW_{i}", root.transform, new Vector3(northBlockBXs[i], 0f, 23.6f), Vector3.zero, Vector3.one));
            }
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "NorthArcade_MW_End", root.transform, new Vector3(-11.4f, 0f, 16.2f), new Vector3(0f, 180f, 0f), new Vector3(0.78f, 1f, 1f)));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "CornicheBackFacade_MW_End", root.transform, new Vector3(-11.4f, 0f, 23.6f), Vector3.zero, new Vector3(0.78f, 1f, 1f)));
            AddInvisibleBoxCollider(root.transform, "NorthBlockB_Solid", new Vector3(-29.9f, 4.6f, 19.9f), new Vector3(44.2f, 9.2f, 10.6f));

            // Block C (Opposite Balcony Hero Commercial Strip X ∈ [+1.5, +48.5], yaw = 180° facing South -Z!)
            // 1) Cinéma Fernandel (+7.5, 0, +16.4)
            GameObject cinema = InstantiateSceneFbx("Algiers_CinemaFacade.fbx", "AlgiersCinemaFernandel", root.transform, new Vector3(7.50f, 0f, 16.40f), new Vector3(0f, 180f, 0f), Vector3.one);
            MarkStatic(cinema);
            AddWorldInspectionTrigger(root.transform, "Inspect_Cinema", new Vector3(7.50f, 1.50f, 12.60f), new Vector3(6.8f, 3.0f, 2.6f), "belcourt_cinema", "驻足费尔南德尔滑稽影院海报橱窗");
            AddPointLight(root.transform, "CinemaMarqueeLight", new Vector3(7.50f, 3.35f, 13.0f), new Color(1.0f, 0.80f, 0.40f), 6.2f, 11.5f, LightmapBakeType.Baked, LightShadows.None);

            // 2) Café Céleste (+17.2, 0, +16.4) + Striped Awning + Signboard + Menu Easel + 4 Terrace Bistro Tables
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "NorthArcade_CafeCeleste", root.transform, new Vector3(17.20f, 0f, 16.40f), new Vector3(0f, 180f, 0f), Vector3.one));
            MarkStatic(CreateFacetedCube("CafeCelesteAwningBase", root.transform, new Vector3(17.20f, 3.28f, 13.60f), new Vector3(9.0f, 0.14f, 2.6f), new Vector3(-18f, 0f, 0f), cobaltShutterMat, keepCollider: false));
            for (int st = 0; st < 6; st++)
            {
                MarkStatic(CreateFacetedCube($"CafeAwningStripe_{st}", root.transform, new Vector3(13.40f + st * 1.52f, 3.35f, 13.58f), new Vector3(0.76f, 0.08f, 2.62f), new Vector3(-18f, 0f, 0f), creamMat, keepCollider: false));
            }
            MarkStatic(CreateFacetedCube("CafeSignBoard", root.transform, new Vector3(17.20f, 4.02f, 14.75f), new Vector3(4.8f, 0.62f, 0.16f), Vector3.zero, cobaltShutterMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CafeMenuEasel", root.transform, new Vector3(13.20f, 0.65f, 11.40f), new Vector3(0.62f, 1.15f, 0.08f), new Vector3(8f, -18f, 0f), woodMat, keepCollider: false));
            var celesteGlow = AddPointLight(root.transform, "CafeCelesteWarmLight", new Vector3(17.2f, 2.65f, 12.6f), new Color(1.0f, 0.76f, 0.36f), 6.8f, 12.0f, LightmapBakeType.Realtime, LightShadows.None);
            celesteGlow.enabled = false;

            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "CelesteBistroSet_1", root.transform, new Vector3(14.20f, 0.03f, 11.80f), new Vector3(0f, 180f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "CelesteBistroSet_2", root.transform, new Vector3(16.80f, 0.03f, 10.60f), new Vector3(0f, 165f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "CelesteBistroSet_3", root.transform, new Vector3(18.60f, 0.03f, 10.60f), new Vector3(0f, 195f, 0f), Vector3.one));

            // V4 3x Striped Cobalt & Cream Café Parasols over Café Céleste's outdoor bistro terrace (X∈[+15,+21], Z≈+11.2)
            Mesh parasolGoreMesh = CreateParasolGoreMesh("CafeParasolGore", 1.15f, 0.34f, 0.16f);
            BuildStripedCafeParasol(root.transform, "CafeCelesteParasol_1", new Vector3(15.20f, 0.03f, 11.10f), parasolGoreMesh, cobaltShutterMat, creamMat, woodMat, ironMat, brassMat);
            BuildStripedCafeParasol(root.transform, "CafeCelesteParasol_2", new Vector3(17.80f, 0.03f, 10.90f), parasolGoreMesh, cobaltShutterMat, creamMat, woodMat, ironMat, brassMat);
            BuildStripedCafeParasol(root.transform, "CafeCelesteParasol_3", new Vector3(20.60f, 0.03f, 11.40f), parasolGoreMesh, cobaltShutterMat, creamMat, woodMat, ironMat, brassMat);

            // 3) Raymond's Billiard Bar (+26.6, 0, +16.4)
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "NorthArcade_BilliardBar", root.transform, new Vector3(26.60f, 0f, 16.40f), new Vector3(0f, 180f, 0f), Vector3.one));
            MarkStatic(CreateFacetedCube("RaymondBarAwning", root.transform, new Vector3(26.60f, 3.20f, 13.70f), new Vector3(5.2f, 0.14f, 2.2f), new Vector3(-16f, 0f, 0f), terracottaDarkMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RaymondBarSign", root.transform, new Vector3(26.60f, 3.88f, 14.75f), new Vector3(3.2f, 0.50f, 0.16f), Vector3.zero, brassMat, keepCollider: false));
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "RaymondBarTable", root.transform, new Vector3(28.40f, 0.03f, 11.60f), new Vector3(0f, 170f, 0f), Vector3.one));

            // 4) East Shops + Fruit Grocer Stall (+35.0, 0.03, +13.6)
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "NorthArcade_EastShops_1", root.transform, new Vector3(35.80f, 0f, 16.40f), new Vector3(0f, 180f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "NorthArcade_EastShops_2", root.transform, new Vector3(44.40f, 0f, 16.40f), new Vector3(0f, 180f, 0f), new Vector3(0.92f, 1f, 1f)));
            GameObject grocer = InstantiateSceneFbx("Algiers_GrocerStall.fbx", "AlgiersGrocerStall", root.transform, new Vector3(35.00f, 0.03f, 13.60f), new Vector3(0f, 180f, 0f), Vector3.one);
            if (grocer != null)
            {
                MarkStatic(grocer);
                AddInvisibleBoxCollider(grocer.transform, "GrocerSolid", new Vector3(0f, 1.20f, -0.10f), new Vector3(3.7f, 2.4f, 1.5f));
            }
            AddWorldInspectionTrigger(root.transform, "Inspect_Grocer", new Vector3(35.00f, 1.15f, 12.60f), new Vector3(4.2f, 2.2f, 2.0f), "belcourt_grocer", "查看街角杂货铺柑橘木箱");

            // Corniche-facing rear facades behind Block C
            float[] northBlockCBackXs = { 7.5f, 17.2f, 26.6f, 35.8f, 44.4f };
            for (int i = 0; i < northBlockCBackXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"CornicheBackFacade_C_{i}", root.transform, new Vector3(northBlockCBackXs[i], 0f, 23.6f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "NorthBlockC_Solid", new Vector3(25.6f, 4.6f, 20.0f), new Vector3(46.5f, 9.2f, 10.6f));

            // Block D (Far-East X ∈ [+60, +96])
            float[] northBlockDXs = { 64.0f, 73.2f, 82.4f, 91.6f };
            for (int i = 0; i < northBlockDXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"NorthArcade_E_{i}", root.transform, new Vector3(northBlockDXs[i], 0f, 16.2f), new Vector3(0f, 180f, 0f), Vector3.one));
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"CornicheBackFacade_E_{i}", root.transform, new Vector3(northBlockDXs[i], 0f, 23.6f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "NorthBlockD_Solid", new Vector3(77.8f, 4.6f, 19.9f), new Vector3(36.8f, 9.2f, 10.6f));

            // ---------------------------------------------------------------------
            // MEURSAULT 2F APARTMENT, EXTERIOR STAIRCASE & REAL 2F BALCONY (Y = 4.350m)
            // ---------------------------------------------------------------------
            // South Rue de Lyon Arcade Row facing North (+Z), leaving SW Casbah mouth (X∈[-33,-23]) & Hillside Stairs (X∈[+24,+28]) OPEN!
            float[] southMeursaultXs = { -18.4f, -9.2f, 0.0f, 9.2f, 18.4f };
            for (int i = 0; i < southMeursaultXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"SouthArcade_Center_{i}", root.transform, new Vector3(southMeursaultXs[i], 0f, -14.20f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "SouthWallCollider_Center", new Vector3(0.0f, 4.6f, -14.2f), new Vector3(46.0f, 9.2f, 3.2f));

            float[] southWestXs = { -93.2f, -84.0f, -74.8f, -65.6f, -56.4f, -47.2f, -38.0f };
            for (int i = 0; i < southWestXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"SouthArcade_West_{i}", root.transform, new Vector3(southWestXs[i], 0f, -14.20f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "SouthWallCollider_West", new Vector3(-65.6f, 4.6f, -14.2f), new Vector3(64.5f, 9.2f, 3.2f));

            float[] southEastXs = { 34.0f, 43.2f, 52.4f, 61.6f, 70.8f, 80.0f, 89.2f };
            for (int i = 0; i < southEastXs.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", $"SouthArcade_East_{i}", root.transform, new Vector3(southEastXs[i], 0f, -14.20f), Vector3.zero, Vector3.one));
            }
            AddInvisibleBoxCollider(root.transform, "SouthWallCollider_East", new Vector3(61.6f, 4.6f, -14.2f), new Vector3(64.5f, 9.2f, 3.2f));

            // V4 ELIMINATE BLANK SOUTH BACK-WALLS: Dress rear faces (Z=-16.25, yaw=180° facing South -Z) with modular Algiers_RearTownhouseFacade.fbx
            // Leaves BOTH the SW Casbah alley mouth (X∈[-33.4,-23.0]) and the Hillside Stairs passage (X∈[+23.0,+29.4]) 100% open!
            float[] rearWestXs = { -91.36f, -78.48f, -65.60f, -52.72f, -39.84f };
            for (int i = 0; i < rearWestXs.Length; i++)
            {
                InstantiateRearTownhouseOrFallback($"SouthRearFacade_West_{i}", root.transform, new Vector3(rearWestXs[i], 0f, -16.25f), 180f, new Vector3(0.92f, 1f, 1f), warmPlasterMat, saffronMat, creamMat, coralMat, cobaltShutterMat, turqShutterMat, woodMat);
            }
            float[] rearCenterXs = { -15.33f, 0.00f, 15.33f };
            for (int i = 0; i < rearCenterXs.Length; i++)
            {
                InstantiateRearTownhouseOrFallback($"SouthRearFacade_Center_{i}", root.transform, new Vector3(rearCenterXs[i], 0f, -16.25f), 180f, new Vector3(1.095f, 1f, 1f), warmPlasterMat, saffronMat, creamMat, coralMat, cobaltShutterMat, turqShutterMat, woodMat);
            }
            float[] rearEastXs = { 35.84f, 48.72f, 61.60f, 74.48f, 87.36f };
            for (int i = 0; i < rearEastXs.Length; i++)
            {
                InstantiateRearTownhouseOrFallback($"SouthRearFacade_East_{i}", root.transform, new Vector3(rearEastXs[i], 0f, -16.25f), 180f, new Vector3(0.92f, 1f, 1f), warmPlasterMat, saffronMat, creamMat, coralMat, cobaltShutterMat, turqShutterMat, woodMat);
            }
            AddInvisibleBoxCollider(root.transform, "SouthRearFacadeCol_West",   new Vector3(-65.6f, 4.6f, -16.35f), new Vector3(64.4f, 9.2f, 1.25f));
            AddInvisibleBoxCollider(root.transform, "SouthRearFacadeCol_Center", new Vector3(  0.0f, 4.6f, -16.35f), new Vector3(46.0f, 9.2f, 1.25f));
            AddInvisibleBoxCollider(root.transform, "SouthRearFacadeCol_East",   new Vector3( 61.6f, 4.6f, -16.35f), new Vector3(64.4f, 9.2f, 1.25f));

            // V4 6x Algiers_StreetBenchPlanter.fbx along Palm Corniche Promenade (Z=+33.8) & Rue de Lyon Sidewalks (Z=-8.4 / +12.0)
            // Zero blockage of doors, bus stop, stairs, sea-alleys, or NPC anchors!
            InstantiateBenchPlanterOrFallback("CornicheBenchPlanter_W", root.transform, new Vector3(-26.0f, 0.04f,  33.8f),   0f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("CornicheBenchPlanter_E", root.transform, new Vector3( 26.0f, 0.04f,  33.8f),   0f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("RueLyonBenchPlanter_SW", root.transform, new Vector3( -7.0f, 0.03f,  -8.4f),   0f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("RueLyonBenchPlanter_SE", root.transform, new Vector3(  7.5f, 0.03f,  -8.4f),   0f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("RueLyonBenchPlanter_NW", root.transform, new Vector3(-14.0f, 0.03f,  12.0f), 180f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);
            InstantiateBenchPlanterOrFallback("RueLyonBenchPlanter_NE", root.transform, new Vector3( 42.5f, 0.03f,  12.0f), 180f, woodMat, ironMat, coralMat, emeraldMat, trunkMat);

            // Exterior Cream-Stone Staircase on East Flank rising Y=0.000 -> exact Y=4.350m parallel to South sidewalk!
            // yaw = -90°: bottom step at (+19.0, 0, -11.5), climbs West (-X) to landing X∈[+9.44,+11.64] at exact Y=4.350m!
            MarkStatic(InstantiateSceneFbx("Algiers_ExteriorStaircase.fbx", "MeursaultExteriorStaircase", root.transform, new Vector3(19.00f, 0f, -11.50f), new Vector3(0f, -90f, 0f), Vector3.one));
            AddSlopedBoxCollider(root.transform, "StaircaseWalkRampCollider", new Vector3(15.32f, 2.09f, -11.50f), new Vector3(8.46f, 0.18f, 1.88f), new Vector3(0f, 0f, -29.53f));
            AddSlopedBoxCollider(root.transform, "StaircaseGuardNorth", new Vector3(15.32f, 2.85f, -10.46f), new Vector3(8.46f, 1.35f, 0.18f), new Vector3(0f, 0f, -29.53f));
            AddSlopedBoxCollider(root.transform, "StaircaseGuardSouth", new Vector3(15.32f, 2.85f, -12.54f), new Vector3(8.46f, 1.35f, 0.18f), new Vector3(0f, 0f, -29.53f));
            AddInvisibleBoxCollider(root.transform, "StaircaseLandingFloorCol", new Vector3(10.54f, 4.21f, -11.50f), new Vector3(2.26f, 0.28f, 3.20f));

            // Continuous 2F Corridor Deck (Y=4.350m, X∈[-12.0,+9.5], Z∈[-12.6,-10.4])
            MarkStatic(CreateFacetedCube("SecondFloorCorridorSlab", root.transform, new Vector3(-1.25f, 4.21f, -11.50f), new Vector3(21.50f, 0.28f, 2.24f), Vector3.zero, creamMat, keepCollider: false));
            AddInvisibleBoxCollider(root.transform, "SecondFloorCorridorCollider", new Vector3(-1.25f, 4.21f, -11.50f), new Vector3(21.60f, 0.28f, 2.28f));

            float[] pierXs = { -11.20f, -3.75f, 3.75f, 8.80f };
            for (int p = 0; p < pierXs.Length; p++)
            {
                MarkStatic(CreateFacetedCube($"SecondFloorPier_{p}", root.transform, new Vector3(pierXs[p], 2.04f, -10.56f), new Vector3(0.34f, 4.08f, 0.34f), Vector3.zero, creamMat, keepCollider: true));
            }

            // 2F Corridor Wrought-Iron Guard Rails (leaving X ∈ [-3.47, +3.47] WIDE OPEN onto Meursault's Balcony!)
            BuildCorridorIronRail(root.transform, "CorridorRail_West", new Vector3(-7.75f, 4.35f, -10.44f), 8.50f, ironMat, brassMat);
            BuildCorridorIronRail(root.transform, "CorridorRail_East", new Vector3( 6.50f, 4.35f, -10.44f), 6.00f, ironMat, brassMat);
            AddInvisibleBoxCollider(root.transform, "CorridorEndGuard_W", new Vector3(-12.05f, 5.10f, -11.50f), new Vector3(0.18f, 1.50f, 2.30f));
            AddInvisibleBoxCollider(root.transform, "CorridorBackGuard", new Vector3(-1.25f, 5.10f, -12.68f), new Vector3(21.6f, 1.50f, 0.18f));

            // 3 Apartment Doors along 2F Corridor (Salamano -9.2, Meursault 0.0, Raymond +6.5)
            BuildApartmentDoor(root.transform, "Door_2F_Salamano",  new Vector3(-9.20f, 4.35f, -12.56f), woodMat, creamMat, brassMat);
            BuildApartmentDoor(root.transform, "Door_2F_Meursault", new Vector3( 0.00f, 4.35f, -12.56f), woodMat, creamMat, brassMat);
            BuildApartmentDoor(root.transform, "Door_2F_Raymond",   new Vector3( 6.50f, 4.35f, -12.56f), woodMat, creamMat, brassMat);

            // Real Overhanging 2F Iron Balcony at (0.0, 4.11, -10.40) -> top slab flush EXACT Y = +4.350m, Z ∈ [-10.40, -8.30]
            MarkStatic(InstantiateSceneFbx("Algiers_OverhangingBalcony.fbx", "MeursaultOverhangingBalcony", root.transform, new Vector3(0.0f, 4.11f, -10.40f), Vector3.zero, Vector3.one));
            AddInvisibleBoxCollider(root.transform, "BalconyFloorCollider", new Vector3(0.0f, 4.23f, -9.35f), new Vector3(7.12f, 0.24f, 2.12f));
            AddInvisibleBoxCollider(root.transform, "BalconyRailFrontCollider", new Vector3(0.0f, 5.05f, -8.32f), new Vector3(7.12f, 1.40f, 0.16f));
            AddInvisibleBoxCollider(root.transform, "BalconyRailLeftCollider", new Vector3(-3.52f, 5.05f, -9.35f), new Vector3(0.16f, 1.40f, 2.12f));
            AddInvisibleBoxCollider(root.transform, "BalconyRailRightCollider", new Vector3(3.52f, 5.05f, -9.35f), new Vector3(0.16f, 1.40f, 2.12f));

            // Ground-Floor White Stone Apartment Entry Steps (Ending 3D sunlit reunion landmark at (0, 0, -10.2))
            MarkStatic(CreateFacetedCube("ApartmentWhiteStep_1", root.transform, new Vector3(0.0f, 0.08f, -10.20f), new Vector3(4.6f, 0.16f, 1.3f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("ApartmentWhiteStep_2", root.transform, new Vector3(0.0f, 0.18f, -10.80f), new Vector3(4.0f, 0.16f, 0.7f), Vector3.zero, creamMat, keepCollider: false));

            // ---------------------------------------------------------------------
            // TIER 3A: SW CASBAH OLD-TOWN STEPPED ARCH ALLEY (X ∈ [-88, -18], Z ∈ [-76, -13.5])
            // ---------------------------------------------------------------------
            // Landing 1 (Y=0.0), Landing 2 (Y=+1.80), Landing 3 (Y=+3.60) + smooth sloped ramps
            MarkStatic(CreateFacetedCube("CasbahCobble_L1", root.transform, new Vector3(-31.0f, -0.08f, -20.5f), new Vector3(14.0f, 0.20f, 16.0f), Vector3.zero, ochreMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CasbahRamp_1to2", root.transform, new Vector3(-37.8f, 0.80f, -30.0f), new Vector3(8.5f, 0.22f, 9.2f), new Vector3(-12.5f, 28f, 0f), creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CasbahCobble_L2", root.transform, new Vector3(-44.0f, 1.70f, -36.5f), new Vector3(16.0f, 0.20f, 14.0f), Vector3.zero, ochreMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CasbahRamp_2to3", root.transform, new Vector3(-51.5f, 2.60f, -45.5f), new Vector3(8.5f, 0.22f, 9.2f), new Vector3(-12.5f, 28f, 0f), creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CasbahCobble_L3", root.transform, new Vector3(-58.0f, 3.50f, -52.5f), new Vector3(18.0f, 0.20f, 16.0f), Vector3.zero, ochreMat, keepCollider: true));

            // 2× Flying Stone Arch Bridges with Overhead Laundry & Wall Kerosene Lantern
            GameObject arch1 = InstantiateSceneFbx("Algiers_AlleyArchBridge.fbx", "AlgiersAlleyArch_Main", root.transform, new Vector3(-34.0f, 0f, -24.5f), Vector3.zero, Vector3.one);
            if (arch1 != null)
            {
                MarkStatic(arch1);
                AddInvisibleBoxCollider(arch1.transform, "Arch1PierL", new Vector3(-3.28f, 3.5f, 0f), new Vector3(1.36f, 7.0f, 2.70f));
                AddInvisibleBoxCollider(arch1.transform, "Arch1PierR", new Vector3( 3.28f, 3.5f, 0f), new Vector3(1.36f, 7.0f, 2.70f));
            }
            // Wall Kerosene Lantern Realtime PointLight mounted at exact lantern socket (-31.82, 2.85, -23.35)
            var keroseneLight = AddPointLight(root.transform, "OldTownKeroseneLight", new Vector3(-31.82f, 2.85f, -23.35f), new Color(1.0f, 0.72f, 0.28f), 7.8f, 12.5f, LightmapBakeType.Realtime, LightShadows.None);
            keroseneLight.enabled = false;
            var porchLight = AddPointLight(root.transform, "SalamanoPorchLight", new Vector3(-29.2f, 2.65f, -16.8f), new Color(1.0f, 0.74f, 0.32f), 6.2f, 10.0f, LightmapBakeType.Realtime, LightShadows.None);
            porchLight.enabled = false;
            AddWorldInspectionTrigger(root.transform, "Inspect_OldTownKerosene", new Vector3(-32.40f, 1.35f, -19.80f), new Vector3(3.0f, 2.4f, 2.8f), "belcourt_kerosene", "端详老城拱桥壁挂煤油灯");

            GameObject arch2 = InstantiateSceneFbx("Algiers_AlleyArchBridge.fbx", "AlgiersAlleyArch_North", root.transform, new Vector3(-46.5f, 1.80f, -36.0f), new Vector3(0f, 28f, 0f), Vector3.one);
            if (arch2 != null)
            {
                MarkStatic(arch2);
                AddInvisibleBoxCollider(arch2.transform, "Arch2PierL", new Vector3(-3.28f, 3.5f, 0f), new Vector3(1.36f, 7.0f, 2.70f));
                AddInvisibleBoxCollider(arch2.transform, "Arch2PierR", new Vector3( 3.28f, 3.5f, 0f), new Vector3(1.36f, 7.0f, 2.70f));
            }

            // Enclosing SW Casbah Colonial Alley Facades
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "CasbahWall_E1", root.transform, new Vector3(-23.0f, 0f, -22.5f), new Vector3(0f, -90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "CasbahWall_W1", root.transform, new Vector3(-38.5f, 0f, -22.5f), new Vector3(0f,  90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "CasbahWall_E2", root.transform, new Vector3(-36.0f, 1.80f, -36.5f), new Vector3(0f, -62f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "CasbahWall_W2", root.transform, new Vector3(-53.0f, 1.80f, -34.0f), new Vector3(0f, 118f, 0f), Vector3.one));
            AddInvisibleBoxCollider(root.transform, "CasbahWallCol_E1", new Vector3(-23.0f, 4.6f, -22.5f), new Vector3(3.2f, 9.2f, 12.0f));
            AddInvisibleBoxCollider(root.transform, "CasbahWallCol_W1", new Vector3(-38.5f, 4.6f, -22.5f), new Vector3(3.2f, 9.2f, 12.0f));

            // ---------------------------------------------------------------------
            // TIER 3B: SOUTH TERRACED HILLSIDE RESIDENCES & WALKABLE HILLSIDE STAIRS
            // ---------------------------------------------------------------------
            // 3 Stepped Hillside Ground Terraces (Y = +2.40m, +5.20m, +8.40m)
            MarkStatic(CreateFacetedCube("HillsideTerrace_T1", root.transform, new Vector3(36.0f, 1.20f, -30.5f), new Vector3(114f, 2.40f, 14.0f), Vector3.zero, creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("HillsideTerrace_T2", root.transform, new Vector3(32.0f, 2.60f, -46.5f), new Vector3(122f, 5.20f, 18.0f), Vector3.zero, ochreMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("HillsideTerrace_T3", root.transform, new Vector3(26.0f, 4.20f, -66.5f), new Vector3(132f, 8.40f, 22.0f), Vector3.zero, warmPlasterMat, keepCollider: true));
            // Hillside Bay Overlook Deck (+32.0, +5.20, -48.0) with balustrade
            MarkStatic(InstantiateSceneFbx("Algiers_CornicheBalustrade.fbx", "HillsideOverlookBalustrade_W", root.transform, new Vector3(29.0f, 5.20f, -38.0f), Vector3.zero, Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_CornicheBalustrade.fbx", "HillsideOverlookBalustrade_E", root.transform, new Vector3(37.0f, 5.20f, -38.0f), Vector3.zero, Vector3.one));

            // Walkable Cream-Stone Hillside Stairs (X = +26.0, climbing South -Z via yaw = 180°)
            GameObject hillStairs1 = InstantiateSceneFbx("Algiers_HillsideStairs.fbx", "AlgiersHillsideStairs_1", root.transform, new Vector3(26.0f, 0.00f, -19.0f), new Vector3(0f, 180f, 0f), Vector3.one);
            MarkStatic(hillStairs1);
            AddSlopedBoxCollider(root.transform, "HillsideStairsRamp_1", new Vector3(26.0f, 1.12f, -21.40f), new Vector3(2.60f, 0.18f, 5.38f), new Vector3(26.57f, 0f, 0f));

            GameObject hillStairs2 = InstantiateSceneFbx("Algiers_HillsideStairs.fbx", "AlgiersHillsideStairs_2", root.transform, new Vector3(26.0f, 2.40f, -33.2f), new Vector3(0f, 180f, 0f), new Vector3(1.0f, 1.167f, 1.0f));
            MarkStatic(hillStairs2);
            AddSlopedBoxCollider(root.transform, "HillsideStairsRamp_2", new Vector3(26.0f, 3.72f, -35.60f), new Vector3(2.60f, 0.18f, 5.56f), new Vector3(30.25f, 0f, 0f));

            // 13× Stepped Saffron/Coral Hillside Terrace Blocks across all 3 elevation tiers (leaving Bay Overlook clear!)
            var terraceBlocks = new (Vector3 pos, float yaw)[]
            {
                // Tier 1 (Y = +2.40m)
                (new Vector3( -4.0f, 2.40f, -31.0f),   0f),
                (new Vector3( 12.0f, 2.40f, -31.0f),   0f),
                (new Vector3( 42.0f, 2.40f, -31.0f),   0f),
                (new Vector3( 58.0f, 2.40f, -31.0f),   0f),
                (new Vector3( 74.0f, 2.40f, -31.0f),   0f),
                // Tier 2 (Y = +5.20m)
                (new Vector3( -8.0f, 5.20f, -48.0f),   0f),
                (new Vector3(  9.0f, 5.20f, -48.0f),   0f),
                (new Vector3( 50.0f, 5.20f, -48.0f),   0f),
                (new Vector3( 66.0f, 5.20f, -48.0f),   0f),
                // Tier 3 (Y = +8.40m)
                (new Vector3(-14.0f, 8.40f, -66.0f),   0f),
                (new Vector3(  4.0f, 8.40f, -66.0f),   0f),
                (new Vector3( 22.0f, 8.40f, -66.0f),   0f),
                (new Vector3( 40.0f, 8.40f, -66.0f),   0f),
                (new Vector3( 58.0f, 8.40f, -66.0f),   0f),
                // SW Casbah Upper Skyline Backdrop
                (new Vector3(-62.0f, 3.60f, -52.0f),  16f),
                (new Vector3(-78.0f, 5.20f, -62.0f),  12f)
            };
            for (int tb = 0; tb < terraceBlocks.Length; tb++)
            {
                GameObject blk = InstantiateSceneFbx("Algiers_HillsideTerraceBlock.fbx", $"HillsideTerraceBlock_{tb}", root.transform, terraceBlocks[tb].pos, new Vector3(0f, terraceBlocks[tb].yaw, 0f), Vector3.one);
                if (blk != null)
                {
                    MarkStatic(blk);
                    AddInvisibleBoxCollider(blk.transform, "TerraceBlockCol", new Vector3(0f, 5.20f, 0f), new Vector3(14.0f, 10.4f, 8.8f));
                }
            }

            // ---------------------------------------------------------------------
            // TIER 3C: NE DISTANT COURTHOUSE HILL & DOME (+96.0, 18.0, -62.0)
            // Foreshadows Act 4 Cour d'Assises on the terraced ochre ridge!
            // ---------------------------------------------------------------------
            MarkStatic(CreateFacetedCube("CourthouseHillBase_1", root.transform, new Vector3(96.0f, 4.5f, -62.0f), new Vector3(44.0f, 9.0f, 40.0f), Vector3.zero, ochreMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourthouseHillBase_2", root.transform, new Vector3(96.0f, 11.5f, -62.0f), new Vector3(36.0f, 6.0f, 32.0f), Vector3.zero, coralMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourthouseHillPlateau", root.transform, new Vector3(96.0f, 16.0f, -62.0f), new Vector3(28.0f, 4.0f, 24.0f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(InstantiateSceneFbx("Algiers_CourthouseDome.fbx", "AlgiersCourthouseDome", root.transform, new Vector3(96.0f, 18.0f, -62.0f), new Vector3(0f, -24f, 0f), Vector3.one));

            // ---------------------------------------------------------------------
            // STREET LAMPS (14) ALONG HORIZONTAL RUE DE LYON & CORNICHE
            // ---------------------------------------------------------------------
            var lampSpecs = new (string name, Vector3 pos, float yaw, Vector3 lightOffset)[]
            {
                ("S1", new Vector3(-68f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("S2", new Vector3(-44f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("S3", new Vector3(-20f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("S4", new Vector3(  4f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("S5", new Vector3( 28f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("S6", new Vector3( 52f, 0.03f, -5.4f),   0f, new Vector3(0f, 3.85f,  0.64f)),
                ("N1", new Vector3(-68f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("N2", new Vector3(-44f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("N3", new Vector3(-20f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("N4", new Vector3(  4f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("N5", new Vector3( 28f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("N6", new Vector3( 52f, 0.03f,  9.4f), 180f, new Vector3(0f, 3.85f, -0.64f)),
                ("CornicheW", new Vector3(-58f, 0.04f, 34.4f), 0f, new Vector3(0f, 3.85f, 0.64f)),
                ("CornicheE", new Vector3( 22f, 0.04f, 34.4f), 0f, new Vector3(0f, 3.85f, 0.64f))
            };
            for (int i = 0; i < lampSpecs.Length; i++)
            {
                var ls = lampSpecs[i];
                MarkStatic(InstantiateSceneFbx("Algiers_StreetLamp.fbx", $"AlgiersStreetLamp_{ls.name}", root.transform, ls.pos, new Vector3(0f, ls.yaw, 0f), Vector3.one));
                var lampLight = AddPointLight(root.transform, $"StreetLampLight_{ls.name}", ls.pos + ls.lightOffset, new Color(1.0f, 0.78f, 0.42f), 5.6f, 11.5f, LightmapBakeType.Realtime, LightShadows.None);
                lampLight.enabled = false;
            }

            // Perimeter safety colliders along Far-West & Far-East town boundaries
            AddInvisibleBoxCollider(root.transform, "TownPerimeterWest", new Vector3(-99.5f, 3.0f, 10.0f), new Vector3(1.5f, 6.0f, 56.0f));
            AddInvisibleBoxCollider(root.transform, "TownPerimeterEast", new Vector3( 99.5f, 3.0f, 10.0f), new Vector3(1.5f, 6.0f, 56.0f));

            // ---------------------------------------------------------------------
            // DYNAMIC RELOCATION ANCHORS, ALL 7 STORY LANDMARKS & BALCONY LEISURE TRIGGERS
            // ---------------------------------------------------------------------
            Mesh p5DiamondMesh = FacetedMeshFactory.CreateFacetedDiamondMesh("P5DiamondMarker", 0.16f, 0.38f);

            // Canonical Dynamic Relocation Anchors (read by AlgiersScheduleDirector!)
            CreateAnchor("MarieJettyAnchor",        root.transform, new Vector3(-62.0f, 0.55f,  54.8f), new Vector3(0f,  180f, 0f));
            CreateAnchor("MarieCinemaAnchor",       root.transform, new Vector3(  7.5f, 0.03f,  11.4f), new Vector3(0f,  180f, 0f));
            CreateAnchor("CelesteTerraceAnchor",    root.transform, new Vector3( 16.8f, 0.03f,  11.6f), new Vector3(0f,  180f, 0f));
            CreateAnchor("RobotTramAnchor",         root.transform, new Vector3(-19.5f, 0.03f,  -7.2f), new Vector3(0f,   25f, 0f));
            CreateAnchor("RaymondBilliardAnchor",   root.transform, new Vector3( 26.6f, 0.03f,  11.5f), new Vector3(0f,  172f, 0f));
            CreateAnchor("RaymondTramShadowAnchor", root.transform, new Vector3(-21.8f, 0.03f,  -7.5f), new Vector3(0f,   15f, 0f));
            CreateAnchor("RaymondUpstairsAnchor",   root.transform, new Vector3(  6.2f, 4.35f, -11.4f), new Vector3(0f,  -90f, 0f));
            CreateAnchor("SalamanoAlleyAnchor",     root.transform, new Vector3(-28.5f, 0.03f, -16.8f), new Vector3(0f,   12f, 0f));
            CreateAnchor("SalamanoDoorwayAnchor",   root.transform, new Vector3(-34.0f, 0.03f, -22.8f), new Vector3(0f,   18f, 0f));
            CreateAnchor("BossPierAnchor",          root.transform, new Vector3( 74.5f, 0.06f,  32.0f), new Vector3(0f, -145f, 0f));

            // (1) event_marie on West Bathing Jetty
            var marie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Street_Marie", root.transform, new Vector3(-62.0f, 0.55f, 54.8f), 180f);
            marie.AddComponent<GazeTarget>().Set("MarieStreet", "西湾浴场栈桥上穿红橙条纹裙的玛丽");
            marie.AddComponent<WorldInteractable>().Configure("event_marie", "走向玛丽 · 西湾浮筏 / 影院街角");
            AddP5EventMarker(root.transform, "event_marie", new Vector3(-62.0f, 3.00f, 54.8f), Palette.MarieStripeOrange, p5DiamondMesh);

            // (2) event_celeste at Café Céleste terrace
            var celeste = SculptedActorBuilder.CreateActor(ActorArchetype.Celeste, "Street_Celeste", root.transform, new Vector3(16.8f, 0.03f, 11.6f), 180f);
            celeste.AddComponent<WorldInteractable>().Configure("event_celeste", "坐进塞莱斯特餐馆露台空位");
            AddP5EventMarker(root.transform, "event_celeste", new Vector3(16.8f, 2.48f, 11.6f), Palette.SunGold, p5DiamondMesh);

            // (3) event_robot cleanly seated in Café Céleste window bistro chair (zero duplicate chair!)
            Vector3 robotChairSeatPos = new Vector3(19.8f, 0.03f, 12.2f);
            float robotBistroYaw = -165f;
            Vector3 robotBistroPos = robotChairSeatPos - Quaternion.Euler(0f, robotBistroYaw, 0f) * new Vector3(0.744f, 0f, -0.12f);
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "RobotCafeTable", root.transform, robotBistroPos, new Vector3(0f, robotBistroYaw, 0f), Vector3.one));
            CreateAnchor("RobotCafeAnchor", root.transform, robotChairSeatPos, new Vector3(0f, robotBistroYaw, 0f));
            var robot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Street_RobotWoman", root.transform, robotChairSeatPos, robotBistroYaw, seated: true);
            robot.AddComponent<GazeTarget>().Set("RobotWomanHat", "戴柠檬黄礼帽的自动人偶女人");
            robot.AddComponent<WorldInteractable>().Configure("event_robot", "坐到自动人偶女人对面临窗桌");
            AddP5EventMarker(root.transform, "event_robot", robotChairSeatPos + Vector3.up * 2.45f, Palette.AccentCanary, p5DiamondMesh);

            // (4) event_salamano at SW Casbah Arch Alley entrance with dog
            var salamano = SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Street_Salamano", root.transform, new Vector3(-28.5f, 0.03f, -16.8f), 12f);
            salamano.AddComponent<WorldInteractable>().Configure("event_salamano", "叩响萨拉马诺木门 / 老城煤油灯巷交谈");
            AddP5EventMarker(root.transform, "event_salamano", new Vector3(-28.5f, 2.48f, -16.8f), Palette.AccentCanary, p5DiamondMesh);

            // (5) event_raymond outside Billiard Bar
            var raymond = SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Street_Raymond", root.transform, new Vector3(26.6f, 0.03f, 11.5f), 172f);
            raymond.AddComponent<WorldInteractable>().Configure("event_raymond", "走进台球吧 / 叩响二楼雷蒙木门");
            AddP5EventMarker(root.transform, "event_raymond", new Vector3(26.6f, 2.48f, 11.5f), Palette.RaymondTieCobalt, p5DiamondMesh);

            // (6) event_boss at East Shipping Office portico overlooking Steamers & Crane
            var boss = SculptedActorBuilder.CreateActor(ActorArchetype.Boss, "Street_Boss", root.transform, new Vector3(74.5f, 0.06f, 32.0f), -145f);
            boss.AddComponent<WorldInteractable>().Configure("event_boss", "走进东港货运行坐上办公桌");
            AddP5EventMarker(root.transform, "event_boss", new Vector3(74.5f, 2.51f, 32.0f), Palette.CoralTerracotta, p5DiamondMesh);

            // (7) Meursault 2F Balcony Props + All Balcony Leisure & Day-End Triggers (Y = 4.350m)
            var balconySpot = new GameObject("Spot_BalconyChair");
            balconySpot.transform.SetParent(root.transform, false);
            balconySpot.transform.localPosition = new Vector3(-0.35f, 4.35f, -9.15f);
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "SolitudeBistroSet", balconySpot.transform, Vector3.zero, new Vector3(0f, 196f, 0f), Vector3.one));
            MarkStatic(CreateFacetedCube("JuneCalendarLedger", balconySpot.transform, new Vector3(-0.10f, 0.78f, 0.25f), new Vector3(0.24f, 0.025f, 0.30f), new Vector3(0f, -14f, 0f), creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TableCigPack", balconySpot.transform, new Vector3(-0.38f, 0.785f, 0.05f), new Vector3(0.08f, 0.026f, 0.11f), new Vector3(0f, 22f, 0f), emberMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TableBathSaltsClipping", balconySpot.transform, new Vector3(0.16f, 0.782f, 0.10f), new Vector3(0.16f, 0.012f, 0.12f), new Vector3(0f, 12f, 0f), ochreMat, keepCollider: false));
            MarkStatic(InstantiateSceneFbx("Prop_CanaryMug.fbx", "BalconyCoffeeMug", balconySpot.transform, new Vector3(0.55f, 0.78f, 0.06f), new Vector3(0f, -30f, 0f), Vector3.one * 0.90f));

            AddWorldInspectionTrigger(root.transform, "Trigger_LeisureBalconySmoke",    new Vector3(-1.05f, 5.05f, -9.20f), new Vector3(0.75f, 1.10f, 0.85f), "leisure_balcony_smoke",    "反坐二楼阳台木椅 · 抽烟看电车");
            AddWorldInspectionTrigger(root.transform, "Trigger_LeisureBalconyClipping", new Vector3(-0.15f, 5.10f, -9.05f), new Vector3(0.55f, 0.85f, 0.55f), "leisure_balcony_clipping", "端详剪下的旧报浴盐广告");
            AddWorldInspectionTrigger(root.transform, "Trigger_LeisureBalconyCoffee",   new Vector3( 0.45f, 5.10f, -9.05f), new Vector3(0.55f, 0.85f, 0.55f), "leisure_balcony_coffee",   "饮一口阳台温热咖啡");
            AddWorldInspectionTrigger(root.transform, "Trigger_EventBalcony",           new Vector3(-0.35f, 5.15f, -8.65f), new Vector3(0.85f, 1.00f, 0.65f), "event_balcony",            "翻开二楼阳台日程本（结束今日）");
            AddWorldInspectionTrigger(root.transform, "Inspect_BalconyRailing",         new Vector3( 1.85f, 5.15f, -8.45f), new Vector3(2.10f, 1.20f, 0.85f), "algiers_railing",          "扶着滚烫铁艺栏杆俯瞰里昂街与海湾");
            AddP5EventMarker(root.transform, "event_balcony", new Vector3(-0.35f, 6.65f, -8.85f), Palette.BladeFlareWhite, p5DiamondMesh);

            // ---------------------------------------------------------------------
            // 7 DISTRICT LIGHT PROBE GROUPS (Manifest §1.3)
            // ---------------------------------------------------------------------
            AddLightProbeGroup(root.transform, "AlgiersProbes_RueDeLyon_W",      new Vector3(-42.0f, 1.50f,   2.0f), new Vector3(76f, 2.6f, 22f), 6, 2, 3);
            AddLightProbeGroup(root.transform, "AlgiersProbes_RueDeLyon_E",      new Vector3( 42.0f, 1.50f,   2.0f), new Vector3(76f, 2.6f, 22f), 6, 2, 3);
            AddLightProbeGroup(root.transform, "AlgiersProbes_Balcony2F",        new Vector3( -1.0f, 5.45f, -10.8f), new Vector3(24f, 2.2f,  6f), 5, 2, 3);
            AddLightProbeGroup(root.transform, "AlgiersProbes_WestBathingCove",  new Vector3(-66.0f, 1.50f,  50.0f), new Vector3(48f, 2.6f, 32f), 5, 2, 4);
            AddLightProbeGroup(root.transform, "AlgiersProbes_CenterCorniche",   new Vector3(  0.0f, 1.50f,  31.0f), new Vector3(68f, 2.6f, 14f), 6, 2, 2);
            AddLightProbeGroup(root.transform, "AlgiersProbes_EastCargoPort",    new Vector3( 72.0f, 1.80f,  52.0f), new Vector3(48f, 3.0f, 48f), 5, 2, 5);
            AddLightProbeGroup(root.transform, "AlgiersProbes_SWCasbahAlley",    new Vector3(-40.0f, 2.40f, -30.0f), new Vector3(34f, 4.2f, 34f), 4, 3, 4);

            // 3 Baked Box-Projected Reflection Probes across Rue de Lyon, West Bathing Cove, and East Cargo Port
            AddBakedReflectionProbe(root.transform, "BelcourtStreetProbe",   new Vector3(  0.0f, 3.5f,  2.0f), new Vector3(90f, 24f, 38f));
            AddBakedReflectionProbe(root.transform, "BelcourtWestCoveProbe", new Vector3(-62.0f, 4.5f, 52.0f), new Vector3(70f, 24f, 65f));
            AddBakedReflectionProbe(root.transform, "BelcourtEastPortProbe", new Vector3( 72.0f, 5.5f, 56.0f), new Vector3(75f, 28f, 75f));

            // Named V3 Ending Anchors (EXACT names read by EndingCinematicDirector.cs + Manifest §4.1)
            CreateAnchor(EndingCinematicDirector.AnchorBalcony1A,             root.transform, new Vector3(  0.00f, 4.35f,  -9.20f), Vector3.zero);
            CreateAnchor(EndingCinematicDirector.AnchorEastCargoSteamer1B,    root.transform, new Vector3( 66.00f, 0.06f,  54.00f), new Vector3(0f, 180f, 0f));
            CreateAnchor(EndingCinematicDirector.AnchorWestBathingSteps2,     root.transform, new Vector3(-62.00f, 0.55f,  58.50f), Vector3.zero);
            CreateAnchor(EndingCinematicDirector.AnchorApartmentSteps3D,      root.transform, new Vector3(  0.00f, 0.03f, -10.20f), Vector3.zero);
            CreateAnchor("V3_Apartment_WhiteSteps",                           root.transform, new Vector3(  0.00f, 0.03f, -10.20f), Vector3.zero);
            CreateAnchor(EndingCinematicDirector.AnchorBelcourtHarborOverview4, root.transform, new Vector3(-4.00f, 0.00f,  8.00f), Vector3.zero);

            // Spawn & Audit Camera Anchors (per Manifest §1.3 & §4.2)
            var spawnGo = CreateAnchor("BalconySpawn", root.transform, new Vector3(0.00f, 4.41f, -9.20f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(0.45f, 5.85f, -8.80f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(4.00f, 1.80f, 24.00f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static void BuildCorridorIronRail(Transform parent, string name, Vector3 centerBasePos, float width, Material ironMat, Material brassMat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = centerBasePos;

            MarkStatic(CreateFacetedCube("TopRail", g.transform, new Vector3(0f, 1.04f, 0f), new Vector3(width, 0.055f, 0.055f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("BotRail", g.transform, new Vector3(0f, 0.14f, 0f), new Vector3(width, 0.040f, 0.040f), Vector3.zero, ironMat, keepCollider: false));
            int posts = Mathf.Max(3, Mathf.RoundToInt(width / 0.38f));
            for (int i = 0; i <= posts; i++)
            {
                float x = -width * 0.5f + width * (i / (float)posts);
                float thick = (i == 0 || i == posts) ? 0.052f : 0.026f;
                MarkStatic(CreateFacetedCube($"Picket_{i}", g.transform, new Vector3(x, 0.52f, 0f), new Vector3(thick, 1.04f, thick), Vector3.zero, ironMat, keepCollider: false));
                if (i == 0 || i == posts)
                {
                    MarkStatic(CreateFacetedCube($"Finial_{i}", g.transform, new Vector3(x, 1.10f, 0f), new Vector3(0.08f, 0.08f, 0.08f), Vector3.zero, brassMat, keepCollider: false));
                }
            }
            AddInvisibleBoxCollider(g.transform, "RailCollider", new Vector3(0f, 0.65f, 0f), new Vector3(width, 1.30f, 0.16f));
        }

        private static void BuildApartmentDoor(Transform parent, string name, Vector3 localPos, Material woodMat, Material creamMat, Material brassMat)
        {
            var door = new GameObject(name);
            door.transform.SetParent(parent, false);
            door.transform.localPosition = localPos;
            MarkStatic(CreateFacetedCube("DoorFrame", door.transform, new Vector3(0f, 1.12f, 0f), new Vector3(1.18f, 2.24f, 0.14f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("DoorLeaf", door.transform, new Vector3(0f, 1.08f, 0.03f), new Vector3(0.96f, 2.12f, 0.10f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("DoorKnob", door.transform, new Vector3(0.34f, 1.02f, 0.10f), new Vector3(0.07f, 0.07f, 0.07f), Vector3.zero, brassMat, keepCollider: false));
        }

        private static void BuildTramShadowSilhouette(Transform parent, string name, Vector3 localPos, float yaw, Material slateMat, Material emberMat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateFacetedCube("ShadowLegs", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.28f, 0.90f, 0.22f), Vector3.zero, slateMat, keepCollider: false);
            CreateFacetedCube("ShadowTorso", g.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.38f, 0.62f, 0.24f), new Vector3(4f, 0f, 0f), slateMat, keepCollider: false);
            CreateFacetedCube("ShadowHead", g.transform, new Vector3(0f, 1.62f, 0.02f), new Vector3(0.19f, 0.24f, 0.20f), Vector3.zero, slateMat, keepCollider: false);
            CreateFacetedCube("ShadowCigEmber", g.transform, new Vector3(0.12f, 1.44f, 0.18f), new Vector3(0.03f, 0.03f, 0.05f), Vector3.zero, emberMat, keepCollider: false);
        }

        private static void AddWorldInspectionTrigger(Transform parent, string objName, Vector3 localPos, Vector3 size, string interactId, string promptLabel)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.isTrigger = true;
            go.AddComponent<WorldInteractable>().Configure(interactId, promptLabel);
        }

        private static void AddSlopedBoxCollider(Transform parent, string name, Vector3 localPos, Vector3 size, Vector3 localEuler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        private static void AddP5EventMarker(Transform parent, string eventId, Vector3 localPos, Color hdrColor, Mesh diamondMesh)
        {
            var mat = Palette.GetSignatureAccentMaterial($"P5Marker_{eventId}", hdrColor, 1.55f);
            var marker = new GameObject($"P5Marker_{eventId}");
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = localPos;
            marker.transform.localScale = Vector3.one;
            marker.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
            marker.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // =========================================================================
        // ZONE 3: V3 MASSON SEA-FACING BUNGALOW & ~160m BLINDING BEACH (Origin = (0, 0, 900))
        // Bungalow backed into rear sandstone cliff bluff with shaded veranda & stairs strictly facing +Z (Sea!)
        // =========================================================================
        private static GameObject BuildBeachZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_BlindingBeach");
            root.transform.position = BeachZoneOrigin;

            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var seaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseSea");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ironMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WroughtIron");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var coralMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var sunDiscMat = Palette.GetSignatureAccentMaterial("BlazingBeachSun", Palette.SunShaftGold, 2.2f);

            // 1. ~160m Curved Golden Mediterranean Beach Terrain (MeshCollider, X ∈ [-10, +175], Z ∈ [-26, +26])
            GameObject sandTerrain = InstantiateSceneFbx("Beach_CurvedSandTerrain.fbx", "BeachCurvedSandTerrain", root.transform, Vector3.zero, Vector3.zero, Vector3.one);
            if (sandTerrain != null)
            {
                MarkStatic(sandTerrain);
                SetLightmapScale(sandTerrain, 0.20f);
                var filters = sandTerrain.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh == null) continue;
                    var mc = filters[i].gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = filters[i].gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = filters[i].sharedMesh;
                    mc.convex = false;
                }
            }
            else
            {
                Mesh fallbackDune = FacetedMeshFactory.CreateFacetedTerrainDune("BlindingSandDunesFallback", 26, 16, 185f, 52f, 0.52f);
                var fb = CreateFacetedMesh("SandDunes", root.transform, new Vector3(82f, 0f, 0f), Vector3.one, Vector3.zero, sandMat, fallbackDune);
                fb.AddComponent<MeshCollider>().sharedMesh = fallbackDune;
                MarkStatic(fb);
                SetLightmapScale(fb, 0.20f);
            }
            // West beach extension skirt so West camera views never see a void past X=-10
            GameObject westSandExt = CreateFacetedCube("WestBeachSandExtension", root.transform, new Vector3(-28f, -0.05f, 2f), new Vector3(38f, 0.20f, 54f), Vector3.zero, sandMat, keepCollider: false);
            MarkStatic(westSandExt);
            SetLightmapScale(westSandExt, 0.20f);

            // 2. Rear Sandstone Cliff Bluff Backing Masson's Bungalow & entire 160m Beach (Z ∈ [-19, -12])
            var rearCliffs = new (Vector3 pos, float yaw, Vector3 scale)[]
            {
                (new Vector3(-26f, -0.4f, -14.5f),   8f, new Vector3(1.25f, 1.20f, 1.15f)),
                (new Vector3(-12f, -0.4f, -15.2f),  -6f, new Vector3(1.20f, 1.25f, 1.10f)),
                (new Vector3(  1f, -0.4f, -14.8f),   4f, new Vector3(1.25f, 1.30f, 1.15f)),
                (new Vector3( 16f, -0.4f, -15.6f), -12f, new Vector3(1.30f, 1.15f, 1.15f)),
                (new Vector3( 34f, -0.4f, -16.2f),  10f, new Vector3(1.45f, 1.25f, 1.20f)),
                (new Vector3( 54f, -0.4f, -16.8f),  -8f, new Vector3(1.50f, 1.20f, 1.20f)),
                (new Vector3( 76f, -0.4f, -16.4f),  14f, new Vector3(1.55f, 1.30f, 1.20f)),
                (new Vector3( 98f, -0.4f, -16.0f), -10f, new Vector3(1.50f, 1.22f, 1.20f)),
                (new Vector3(122f, -0.4f, -15.6f),   6f, new Vector3(1.55f, 1.28f, 1.20f)),
                (new Vector3(144f, -0.4f, -15.2f), -14f, new Vector3(1.45f, 1.25f, 1.20f))
            };
            for (int c = 0; c < rearCliffs.Length; c++)
            {
                MarkStatic(InstantiateSceneFbx("Beach_CoastalCliff.fbx", $"RearSandstoneBluff_{c}", root.transform, rearCliffs[c].pos, new Vector3(0f, rearCliffs[c].yaw, 0f), rearCliffs[c].scale));
            }
            AddInvisibleBoxCollider(root.transform, "RearCliffToeBoundary", new Vector3(76f, 2.5f, -9.2f), new Vector3(180f, 5.0f, 1.0f));
            AddInvisibleBoxCollider(root.transform, "WestBeachBoundary", new Vector3(-9.5f, 2.5f, 4.0f), new Vector3(1.0f, 5.0f, 34.0f));

            // 3. Masson's Sea-Facing Bungalow at (0.0, 0.0, -2.90), strictly facing +Z (North/Sea!)
            // Cabin Z∈[-6.70,-3.25], Veranda Z∈[-3.25,-1.00] (deck Y=1.150m), Front Stairs Z∈[-1.00,+1.20] descending to Y=0.000m
            GameObject bungalow = InstantiateSceneFbx("Beach_MassonBungalow.fbx", "BeachMassonBungalow", root.transform, new Vector3(0.0f, 0.0f, -2.90f), Vector3.zero, Vector3.one);
            if (bungalow != null)
            {
                MarkStatic(bungalow);
                // Walkable veranda floor deck collider (top flush at exact Y = 1.150m)
                AddInvisibleBoxCollider(bungalow.transform, "VerandaDeckCol", new Vector3(0f, 0.575f, 0.78f), new Vector3(10.2f, 1.15f, 2.26f));
                // Smooth sloped front stair ramp descending +Z from Z=+1.90 (Y=1.15) to Z=+4.10 (Y=0.00) at 27.6°
                AddSlopedBoxCollider(bungalow.transform, "VerandaFrontStairsRamp", new Vector3(0f, 0.495f, 3.00f), new Vector3(2.18f, 0.16f, 2.52f), new Vector3(27.6f, 0f, 0f));
                // Solid cabin wall & veranda railing guards (leaving central stair opening X∈[-1.15,+1.15] wide open!)
                AddInvisibleBoxCollider(bungalow.transform, "BungalowCabinSolid", new Vector3(0f, 2.60f, -2.08f), new Vector3(9.8f, 3.2f, 3.50f));
                AddInvisibleBoxCollider(bungalow.transform, "VerandaRailGuard_FL", new Vector3(-3.00f, 1.75f, 1.78f), new Vector3(3.75f, 1.25f, 0.18f));
                AddInvisibleBoxCollider(bungalow.transform, "VerandaRailGuard_FR", new Vector3( 3.00f, 1.75f, 1.78f), new Vector3(3.75f, 1.25f, 0.18f));
                AddInvisibleBoxCollider(bungalow.transform, "VerandaRailGuard_W",  new Vector3(-4.92f, 1.75f, 0.72f), new Vector3(0.18f, 1.25f, 2.20f));
                AddInvisibleBoxCollider(bungalow.transform, "VerandaRailGuard_E",  new Vector3( 4.92f, 1.75f, 0.72f), new Vector3(0.18f, 1.25f, 2.20f));
            }

            // Marie & Raymond in cool shaded veranda + Veranda Wine Table trigger
            var beachMarie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Beach_Marie", root.transform, new Vector3(-2.80f, 1.15f, -2.40f), 28f, seated: false);
            beachMarie.AddComponent<WorldInteractable>().Configure("beach_veranda_marie", "与荫凉下的玛丽闲聊");

            var beachRaymond = SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Beach_Raymond", root.transform, new Vector3(2.60f, 1.15f, -2.60f), -24f, seated: false);
            beachRaymond.AddComponent<WorldInteractable>().Configure("beach_veranda_raymond", "与露台旁的雷蒙交谈");

            AddWorldInspectionTrigger(root.transform, "Trigger_BeachVerandaWine", new Vector3(-2.10f, 1.95f, -2.40f), new Vector3(1.10f, 1.10f, 1.10f), "beach_veranda_wine", "在面海露台喝一口冷葡萄酒");

            // 4. 4× Tiled Sculpted Ocean Waves along Crescent Waterline + Massive 2000m x 1400m Seamless Mediterranean Sea + Blazing Sun
            var waveTiles = new (Vector3 pos, float yaw)[]
            {
                (new Vector3( 10.0f, -0.18f, 26.2f), 84f),
                (new Vector3( 56.0f, -0.18f, 30.6f), 88f),
                (new Vector3(104.0f, -0.18f, 30.6f), 92f),
                (new Vector3(150.0f, -0.18f, 25.8f), 97f)
            };
            for (int w = 0; w < waveTiles.Length; w++)
            {
                MarkStatic(InstantiateSceneFbx("Beach_OceanWaves.fbx", $"BeachOceanWaves_{w}", root.transform, waveTiles[w].pos, new Vector3(0f, waveTiles[w].yaw, 0f), new Vector3(1.10f, 1.05f, 1.32f)));
            }

            // V4 Phase 2 Seamless Infinite Beach Sea (2000m x 1400m, non-ContributeGI, hazy 42°C sun-haze horizon)
            Material beachSeaMat = EnsureMediterraneanSeaMaterial(
                "Mat_BeachMediterraneanSea",
                coastZ: 915.0f,
                coastBlendWidth: 36.0f,
                horizonStart: 140.0f,
                horizonEnd: 440.0f,
                horizonColor: new Color(0.89f, 0.82f, 0.56f, 1f),
                fallbackMat: seaMat);
            var beachSea = GameObject.CreatePrimitive(PrimitiveType.Quad);
            beachSea.name = "BeachMediterraneanSea";
            beachSea.transform.SetParent(root.transform, false);
            beachSea.transform.localPosition = new Vector3(80.0f, -0.26f, 708.0f);
            beachSea.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beachSea.transform.localScale = new Vector3(2000f, 1400f, 1f);
            var beachSeaRenderer = beachSea.GetComponent<MeshRenderer>();
            beachSeaRenderer.sharedMaterial = beachSeaMat;
            beachSeaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beachSeaRenderer.receiveShadows = true;
            SafeDestroy(beachSea.GetComponent<Collider>());

            // V4 Phase 2 Mid-Beach Landmarks (keeping walk corridor Z∈[-6,+10] 100% clear!)
            // 5 Sculptural Coastal Rock Outcrops along rear dune toe (X = 32, 60, 88, 114, 138; Z ∈ [-9.5, -12.5])
            var duneRocks = new (Vector3 pos, float yaw, Vector3 scale)[]
            {
                (new Vector3( 32.0f, -0.15f, -10.4f),  18f, new Vector3(0.34f, 0.40f, 0.32f)),
                (new Vector3( 60.0f, -0.15f, -11.6f), -26f, new Vector3(0.38f, 0.46f, 0.35f)),
                (new Vector3( 88.0f, -0.15f, -10.8f),  42f, new Vector3(0.35f, 0.42f, 0.33f)),
                (new Vector3(114.0f, -0.15f, -12.0f), -14f, new Vector3(0.40f, 0.48f, 0.36f)),
                (new Vector3(138.0f, -0.15f, -10.2f),  31f, new Vector3(0.34f, 0.44f, 0.32f))
            };
            for (int r = 0; r < duneRocks.Length; r++)
            {
                GameObject rockGo = InstantiateSceneFbx("Algiers_CoveBreakwaterRock.fbx", $"BeachDuneRockOutcrop_{r}", root.transform, duneRocks[r].pos, new Vector3(0f, duneRocks[r].yaw, 0f), duneRocks[r].scale);
                if (rockGo == null)
                {
                    rockGo = CreateFacetedCube($"BeachDuneRockOutcrop_{r}", root.transform, duneRocks[r].pos + Vector3.up * 0.9f, new Vector3(3.4f, 1.8f, 2.2f), new Vector3(0f, duneRocks[r].yaw, 0f), coralMat, keepCollider: false);
                }
                MarkStatic(rockGo);
            }

            // 4 Weathered Timber Mooring Posts (Mat_MahoganyWood) near the crescent surf line (X = 28, 72, 110, 136; Z ∈ [+12.5, +14.5])
            var mooringPosts = new (Vector3 pos, float yaw)[]
            {
                (new Vector3( 28.0f, -0.05f, 12.8f),  12f),
                (new Vector3( 72.0f, -0.05f, 14.2f), -18f),
                (new Vector3(110.0f, -0.05f, 14.0f),  24f),
                (new Vector3(136.0f, -0.05f, 12.6f),  -9f)
            };
            for (int mp = 0; mp < mooringPosts.Length; mp++)
            {
                BuildBeachMooringPost(root.transform, $"BeachMooringPost_{mp}", mooringPosts[mp].pos, mooringPosts[mp].yaw, woodMat, ironMat, creamMat);
            }

            // V4 Phase 2 Veranda & Spring Golden Sand-Bounce Area Lights + 2 Baked Box-Projected Reflection Probes
            AddBakedAreaLight(root.transform, "BeachVerandaBounceAreaLight", new Vector3(0.0f, 1.85f, -2.5f), new Vector3(75f, 0f, 0f), new Vector2(8.5f, 2.8f), HexColor(0xFFE4B5), 2.8f, range: 14.0f);
            AddBakedAreaLight(root.transform, "BeachSpringSandBounceLight", new Vector3(156.2f, 2.15f, 1.1f), new Vector3(20f, 94f, 0f), new Vector2(4.2f, 2.6f), HexColor(0xFFD99E), 3.0f, range: 16.0f);
            AddBakedReflectionProbe(root.transform, "BeachVerandaReflectionProbe", new Vector3(  0.0f, 2.2f, -2.5f), new Vector3(14f,  7f, 10f));
            AddBakedReflectionProbe(root.transform, "BeachSpringReflectionProbe",  new Vector3(160.0f, 2.5f,  1.0f), new Vector3(22f, 12f, 22f));

            // Surf-edge invisible safety rails following the crescent bay curve
            AddInvisibleBoxCollider(root.transform, "SurfRail_0", new Vector3( 18f, 1.5f, 15.2f), new Vector3(48f, 3.0f, 0.6f));
            AddInvisibleBoxCollider(root.transform, "SurfRail_1", new Vector3( 62f, 1.5f, 18.8f), new Vector3(46f, 3.0f, 0.6f));
            AddInvisibleBoxCollider(root.transform, "SurfRail_2", new Vector3(106f, 1.5f, 18.8f), new Vector3(46f, 3.0f, 0.6f));
            AddInvisibleBoxCollider(root.transform, "SurfRail_3", new Vector3(148f, 1.5f, 15.0f), new Vector3(42f, 3.0f, 0.6f));

            AddWorldInspectionTrigger(root.transform, "Trigger_BeachSurfWade", new Vector3(18.0f, 0.55f, 13.0f), new Vector3(5.0f, 2.0f, 3.5f), "beach_surf_wade", "踩进松石绿清凉碎浪");

            // Blazing Faceted Mediterranean Sun Disc overhead at (+78, +48, +72)
            Mesh sunDiscMesh = FacetedMeshFactory.CreateTaperedPrism("BlazingSunDisc", 10, 5.4f, 5.4f, 5.4f, 5.4f, 0.42f);
            CreateFacetedMesh("BlazingSunDisc", root.transform, new Vector3(78f, 48f, 72f), Vector3.one, new Vector3(72f, -12f, 0f), sunDiscMat, sunDiscMesh);

            // 5. Terracotta Spring Cove Headland (+166.0, -0.25, +1.5) casting deep cool shadow over spring & Musa!
            // Built-in pebble-ringed freshwater spring lands at exact (+160.5, +0.05, +1.2); Musa stance cleared at (+159.4, 0.14, +0.6)
            GameObject headland = InstantiateSceneFbx("Beach_SpringCoveHeadland.fbx", "BeachSpringCoveHeadland", root.transform, new Vector3(166.0f, -0.25f, 1.50f), Vector3.zero, Vector3.one);
            if (headland != null)
            {
                MarkStatic(headland);
                // Composite colliders enclosing cliff walls while leaving shaded spring cove mouth open
                AddInvisibleBoxCollider(headland.transform, "HeadlandEastMassifCol", new Vector3(4.2f, 5.0f, -1.5f), new Vector3(12.5f, 10.0f, 16.0f));
                AddInvisibleBoxCollider(headland.transform, "HeadlandNorthArmCol",   new Vector3(1.5f, 3.5f,  6.8f), new Vector3(13.0f,  7.0f,  6.2f));
                AddInvisibleBoxCollider(headland.transform, "HeadlandSouthFlankCol", new Vector3(-3.8f, 2.5f, -6.8f), new Vector3(10.0f, 5.0f,  5.6f));
            }

            // Freshwater Spring Climax Trigger (also discovered by OutstanderGameDirector via beach_spring!)
            AddWorldInspectionTrigger(root.transform, "BeachSpringPool", new Vector3(158.0f, 1.10f, 1.00f), new Vector3(5.2f, 2.4f, 5.2f), "beach_spring", "踏入赤红礁石泉眼阴影");

            // Musa standing at shaded spring edge (+159.4, 0.14, +0.6), yaw -96° facing West toward approaching Meursault
            var musa = SculptedActorBuilder.CreateActor(ActorArchetype.MusaArab, "Beach_Musa", root.transform, new Vector3(159.4f, 0.14f, 0.60f), -96f);
            musa.AddComponent<GazeTarget>().Set("MusaBladeGlint", "刺穿视野的刀刃白金反光");

            // 3 LightProbeGroups covering Veranda, 160m Beach Corridor, and Shaded Spring Cove
            AddLightProbeGroup(root.transform, "BeachProbes_Veranda",    new Vector3(  0.0f, 1.80f, -2.5f), new Vector3( 14f, 2.8f, 10f), 4, 2, 3);
            AddLightProbeGroup(root.transform, "BeachProbes_Corridor",   new Vector3( 78.0f, 1.50f,  4.0f), new Vector3(145f, 2.6f, 22f), 9, 2, 3);
            AddLightProbeGroup(root.transform, "BeachProbes_SpringCove", new Vector3(158.0f, 1.60f,  1.0f), new Vector3( 18f, 2.8f, 14f), 4, 2, 4);

            // Named V3 Ending Anchors (EXACT names read by EndingCinematicDirector.cs + Manifest §4.1)
            CreateAnchor("V3_Beach_MassonVeranda",                    root.transform, new Vector3(  0.00f, 1.15f, -2.40f), Vector3.zero);
            CreateAnchor(EndingCinematicDirector.AnchorBeachSpring4,  root.transform, new Vector3(160.50f, 0.14f,  1.20f), new Vector3(0f, 90f, 0f));
            CreateAnchor("V3_Beach_SpringConfrontation",              root.transform, new Vector3(155.50f, 0.14f,  0.80f), new Vector3(0f, 90f, 0f));

            // Spawn & Audit Camera Anchors (per Manifest §1.4 & §4.2)
            var spawnGo = CreateAnchor("BeachSpawn", root.transform, new Vector3(0.00f, 1.21f, -2.60f), new Vector3(0f, 24f, 0f));
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(-1.60f, 2.55f, -2.10f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(42.00f, 1.40f,  5.50f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 4: V3 AUTHENTIC FRENCH COUR D'ASSISES + STRINGS-ONLY LOCK (Origin = (0, 0, 1300))
        // - Hall 18.4m W x 21.6m D x 9.6m H with dark upper shadow ceiling (Y=6.8..9.6m)
        // - ZERO overhead wooden cross-paddles!
        // - Vertical silver strings ONLY on Judge, 2 Assessors, Clerk, Prosecutor & 12 Jurors!
        // - ZERO strings on Public Gallery friends or witnesses!
        // =========================================================================
        private static GameObject BuildCourtroomZone(
            out Transform playerSpawn,
            out MarionetteCourtStage marionetteStage,
            Transform handL,
            Transform handR)
        {
            var root = new GameObject("Zone_MarionetteCourt");
            root.transform.position = CourtZoneOrigin;

            var saffronWallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var warmPlasterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var floorMat = Palette.GetFacetedWorldMaterial("CourtCobaltFloor", Palette.CourtFloorUltramarine, Palette.CellNightBlue, outlineWidth: 0f);
            var darkCeilingVoidMat = Palette.GetFacetedWorldMaterial("CourtUpperShadowVoid", new Color(0.04f, 0.06f, 0.14f), Palette.CellNightBlue, skewFactor: 0.15f, desatResistance: 0f, outlineWidth: 0f);
            var runnerMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var brassMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_BrassGold");
            var courtSunbeamMat = Palette.CreateVolumetricSunbeamMaterial("CourtroomGoldenSunbeam", new Color(1.0f, 0.80f, 0.30f, 0.14f), intensity: 1.0f, edgePower: 1.95f);

            // 1. Realistic French Cour d'Assises Shell: 18.4m W (X∈[-9.2,+9.2]) × 21.6m D (Z∈[-6.6,+15.0]) × 9.6m H
            MarkStatic(CreateFacetedCube("CourtFloor", root.transform, new Vector3(0f, -0.10f, 4.20f), new Vector3(18.8f, 0.20f, 22.0f), Vector3.zero, floorMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtAisleRunner", root.transform, new Vector3(0f, 0.01f, 3.60f), new Vector3(2.8f, 0.02f, 13.8f), Vector3.zero, runnerMat, keepCollider: false));

            // V4 Phase 2 Luminous Warm Colonial Limestone Plaster Walls (Y = 0 -> 6.80m) above rich mahogany panelling
            MarkStatic(CreateFacetedCube("CourtNorthWall_Low", root.transform, new Vector3(0f, 3.40f, 15.10f), new Vector3(18.8f, 6.80f, 0.36f), Vector3.zero, warmPlasterMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtSouthWall_Low", root.transform, new Vector3(0f, 3.40f, -6.70f), new Vector3(18.8f, 6.80f, 0.36f), Vector3.zero, warmPlasterMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtWestWall_Low",  root.transform, new Vector3(-9.30f, 3.40f, 4.20f), new Vector3(0.36f, 6.80f, 22.0f), Vector3.zero, warmPlasterMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtEastWall_Low",  root.transform, new Vector3( 9.30f, 3.40f, 4.20f), new Vector3(0.36f, 6.80f, 22.0f), Vector3.zero, warmPlasterMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtWainscotSouth", root.transform, new Vector3(0f, 0.72f, -6.46f), new Vector3(18.4f, 1.44f, 0.14f), Vector3.zero, woodMat, keepCollider: false));

            // Dark Upper Shadow Ceiling Vault (Y = 6.80 -> 9.65m) so vertical silver strings vanish naturally into darkness above
            MarkStatic(CreateFacetedCube("CourtUpperVoid_N", root.transform, new Vector3(0f, 8.20f, 15.10f), new Vector3(18.8f, 2.90f, 0.36f), Vector3.zero, darkCeilingVoidMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtUpperVoid_S", root.transform, new Vector3(0f, 8.20f, -6.70f), new Vector3(18.8f, 2.90f, 0.36f), Vector3.zero, darkCeilingVoidMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtUpperVoid_W", root.transform, new Vector3(-9.30f, 8.20f, 4.20f), new Vector3(0.36f, 2.90f, 22.0f), Vector3.zero, darkCeilingVoidMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtUpperVoid_E", root.transform, new Vector3( 9.30f, 8.20f, 4.20f), new Vector3(0.36f, 2.90f, 22.0f), Vector3.zero, darkCeilingVoidMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtCeilingDarkCap", root.transform, new Vector3(0f, 9.65f, 4.20f), new Vector3(19.0f, 0.24f, 22.2f), Vector3.zero, darkCeilingVoidMat, keepCollider: false));
            // Subtle dark mahogany cornice belt at Y = 6.75m separating sunlit lower court from upper shadow void
            MarkStatic(CreateFacetedCube("CourtCorniceBelt_N", root.transform, new Vector3(0f, 6.75f, 14.85f), new Vector3(18.4f, 0.26f, 0.26f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtCorniceBelt_S", root.transform, new Vector3(0f, 6.75f, -6.45f), new Vector3(18.4f, 0.26f, 0.26f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtCorniceBelt_W", root.transform, new Vector3(-9.05f, 6.75f, 4.20f), new Vector3(0.26f, 0.26f, 21.6f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtCorniceBelt_E", root.transform, new Vector3( 9.05f, 6.75f, 4.20f), new Vector3(0.26f, 0.26f, 21.6f), Vector3.zero, woodMat, keepCollider: false));

            // 2 Slow Vintage Colonial Ceiling Fans hung at (-3.4, 6.80, +6.2) and (+3.4, 6.80, +6.2) (dynamic - NEVER static!)
            var fanSpecs = new (string name, Vector3 pos, float yaw, float speed)[]
            {
                ("CourtCeilingFan_L", new Vector3(-3.4f, 6.80f, 6.20f), 18f,  38f),
                ("CourtCeilingFan_R", new Vector3( 3.4f, 6.80f, 6.20f), 46f, -42f)
            };
            for (int f = 0; f < fanSpecs.Length; f++)
            {
                GameObject fanGo = InstantiateSceneFbx("Court_CeilingFan.fbx", fanSpecs[f].name, root.transform, fanSpecs[f].pos, new Vector3(0f, fanSpecs[f].yaw, 0f), Vector3.one);
                if (fanGo != null)
                {
                    fanGo.AddComponent<CeilingFanSpinner>().Configure(fanSpecs[f].speed);
                }
            }

            // Monumental Arched Judicial Backdrop behind Judge Dais (Z = +14.6) + Twin Judicial Chamber Doors (X = ±6.2)
            Mesh backArchFrame = FacetedMeshFactory.CreateArchFrameMesh("CourtBackWallArchFrame", 5.6f, 4.4f, 0.30f, 0.24f);
            MarkStatic(CreateFacetedMesh("CourtFrontArchFrame", root.transform, new Vector3(0f, 1.55f, 14.65f), Vector3.one, Vector3.zero, woodMat, backArchFrame));
            Mesh backArchPanel = FacetedMeshFactory.CreateArchPanelMesh("CourtBackWallArchPanel", 5.20f, 4.20f, 0.08f);
            MarkStatic(CreateFacetedMesh("CourtFrontPanel", root.transform, new Vector3(0f, 1.55f, 14.78f), Vector3.one, Vector3.zero, saffronWallMat, backArchPanel));
            MarkStatic(CreateFacetedCube("CourtWainscotFrontCenter", root.transform, new Vector3(0f, 0.80f, 14.72f), new Vector3(6.2f, 1.60f, 0.14f), Vector3.zero, woodMat, keepCollider: false));
            BuildApartmentDoor(root.transform, "JudicialChamberDoor_L", new Vector3(-6.20f, 0.0f, 14.84f), woodMat, creamMat, brassMat);
            BuildApartmentDoor(root.transform, "JudicialChamberDoor_R", new Vector3( 6.20f, 0.0f, 14.84f), woodMat, creamMat, brassMat);

            // Pilaster Wall Bays along East & North flanks (upgrade heavy dark red upper wall slot to luminous Mat_WarmPlaster above mahogany panelling)
            GameObject northPilasterL = InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtNorthPilaster_L", root.transform, new Vector3(-6.20f, 0f, 14.80f), new Vector3(0f, 180f, 0f), new Vector3(1.10f, 1.15f, 1.0f));
            ReplaceMaterialSlot(northPilasterL, "Mat_TerracottaDark", warmPlasterMat);
            MarkStatic(northPilasterL);
            GameObject northPilasterR = InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtNorthPilaster_R", root.transform, new Vector3( 6.20f, 0f, 14.80f), new Vector3(0f, 180f, 0f), new Vector3(1.10f, 1.15f, 1.0f));
            ReplaceMaterialSlot(northPilasterR, "Mat_TerracottaDark", warmPlasterMat);
            MarkStatic(northPilasterR);
            float[] eastBayZs = { -3.5f, 0.7f, 4.9f, 9.1f, 13.0f };
            for (int eb = 0; eb < eastBayZs.Length; eb++)
            {
                GameObject eastPilaster = InstantiateSceneFbx("Court_PilasterWallBay.fbx", $"CourtEastPilaster_{eb}", root.transform, new Vector3(9.00f, 0f, eastBayZs[eb]), new Vector3(0f, -90f, 0f), new Vector3(1.0f, 1.15f, 1.0f));
                ReplaceMaterialSlot(eastPilaster, "Mat_TerracottaDark", warmPlasterMat);
                MarkStatic(eastPilaster);
            }

            // 4 Tall Arched Colonial Windows on West Wall (X = -9.05, Z = -1.5, +2.5, +6.5, +10.5) + Volumetric Sunbeams + 4 Physical Baked Area Lights
            var courtDaySunbeamsRoot = new GameObject("CourtNormalDaySunbeams");
            courtDaySunbeamsRoot.transform.SetParent(root.transform, false);
            float[] westWinZs = { -1.5f, 2.5f, 6.5f, 10.5f };
            for (int w = 0; w < westWinZs.Length; w++)
            {
                float wz = westWinZs[w];
                MarkStatic(InstantiateSceneFbx("Court_TallWindowUnit.fbx", $"CourtTallWindow_{w}", root.transform, new Vector3(-9.02f, 1.45f, wz), new Vector3(0f, 90f, 0f), Vector3.one));
                BuildVolumetricBeamQuad(courtDaySunbeamsRoot.transform, $"CourtGoldenSunbeamA_{w}", new Vector3(-5.2f, 2.75f, wz + 0.55f), new Vector3(7.4f, 2.35f, 1f), new Vector3(8f, 10f, -34f), courtSunbeamMat);
                BuildVolumetricBeamQuad(courtDaySunbeamsRoot.transform, $"CourtGoldenSunbeamB_{w}", new Vector3(-5.2f, 2.75f, wz + 0.55f), new Vector3(7.4f, 2.10f, 1f), new Vector3(-18f, 10f, -34f), courtSunbeamMat);
                AddBakedAreaLight(root.transform, $"CourtWestWindowAreaLight_{w}", new Vector3(-8.35f, 3.30f, wz), new Vector3(18f, 90f, 0f), new Vector2(1.8f, 3.4f), HexColor(0xFFE8C4), 9.5f, range: 28.0f);
            }
            AddBakedAreaLight(root.transform, "CourtOverheadDayFill_Bench", new Vector3(0.0f, 6.10f, 8.20f), new Vector3(90f, 0f, 0f), new Vector2(10.5f, 5.2f), HexColor(0xFFF1DC), 3.0f, range: 18.0f);
            AddBakedAreaLight(root.transform, "CourtOverheadDayFill_Gallery", new Vector3(-2.60f, 5.40f, 1.50f), new Vector3(82f, 14f, 0f), new Vector2(8.5f, 5.2f), HexColor(0xF2E8D8), 2.6f, range: 16.0f);
            MarkStatic(CreateFacetedCube("CourtWainscotWest", root.transform, new Vector3(-9.06f, 0.72f, 4.20f), new Vector3(0.14f, 1.44f, 21.4f), Vector3.zero, woodMat, keepCollider: false));

            // Baked Box-Projected Courtroom Reflection Probe
            AddBakedReflectionProbe(root.transform, "CourtroomReflectionProbe", new Vector3(0.0f, 3.2f, 5.0f), new Vector3(19.0f, 8.8f, 22.0f));

            // ---------------------------------------------------------------------
            // 2. AUTHENTIC FRENCH COUR D'ASSISES FURNISHINGS (5 NEW V3 BLENDER FBXs)
            // ---------------------------------------------------------------------
            // 2-Step Chamfered Mahogany Dais (Step 1 Y=0.26m for Clerk Desk; Step 2 Y=0.78m for 3-Seat Judge Bench)
            MarkStatic(CreateFacetedCube("JudgeDaisStep1_Clerk", root.transform, new Vector3(0f, 0.13f, 11.60f), new Vector3(8.8f, 0.26f, 6.4f), Vector3.zero, woodMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("JudgeDaisStep2_Bench", root.transform, new Vector3(0f, 0.52f, 12.50f), new Vector3(8.0f, 0.52f, 4.6f), Vector3.zero, woodMat, keepCollider: true));

            // Center 3-Seat Judge + 2 Assessors Bench at (0.0, 0.78, +11.40), yaw 180° + Judge Toque
            GameObject threeSeatBench = InstantiateSceneFbx("Court_ThreeSeatJudgeBench.fbx", "CourtThreeSeatJudgeBench", root.transform, new Vector3(0.0f, 0.78f, 11.40f), new Vector3(0f, 180f, 0f), Vector3.one);
            if (threeSeatBench != null)
            {
                MarkStatic(threeSeatBench);
                AddInvisibleBoxCollider(threeSeatBench.transform, "JudgeBenchSolid", new Vector3(0f, 0.79f, 0f), new Vector3(6.80f, 1.58f, 1.85f));
                MarkStatic(InstantiateSceneFbx("Prop_JudgeToque.fbx", "JudgeBenchToque", threeSeatBench.transform, new Vector3(0.92f, 1.31f, 0.28f), new Vector3(0f, -18f, 0f), Vector3.one * 1.05f));
            }

            // Clerk Desk (Greffier) at (0.0, 0.26, +9.25), yaw 180° + Wooden Chair behind desk
            GameObject clerkDesk = InstantiateSceneFbx("Court_ClerkDesk.fbx", "CourtClerkDesk", root.transform, new Vector3(0.0f, 0.26f, 9.25f), new Vector3(0f, 180f, 0f), Vector3.one);
            if (clerkDesk != null)
            {
                MarkStatic(clerkDesk);
                AddInvisibleBoxCollider(clerkDesk.transform, "ClerkDeskSolid", new Vector3(0f, 0.48f, 0f), new Vector3(2.40f, 0.96f, 1.15f));
            }
            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_CourtClerk", root.transform, new Vector3(0.0f, 0.26f, 9.90f), new Vector3(0f, 180f, 0f), Vector3.one));

            // Right 2-Row Tiered Jury Box (Banc des Jurés) at (+6.80, 0.0, +6.70), yaw -90° -> aligns 1:1 with all 12 jurors!
            GameObject juryBox = InstantiateSceneFbx("Court_TieredJuryBox.fbx", "CourtTieredJuryBox", root.transform, new Vector3(6.80f, 0.0f, 6.70f), new Vector3(0f, -90f, 0f), Vector3.one);
            if (juryBox != null)
            {
                MarkStatic(juryBox);
                AddInvisibleBoxCollider(juryBox.transform, "JuryBoxSolid", new Vector3(0f, 0.88f, 0f), new Vector3(9.20f, 1.75f, 3.40f));
            }

            // Left Prosecutor Podium (Ministère Public) at (-4.60, 0.0, +5.40), yaw +128°
            GameObject lectern = InstantiateSceneFbx("Court_ProsecutorLectern.fbx", "ProsecutorLectern", root.transform, new Vector3(-4.60f, 0.0f, 5.40f), new Vector3(0f, 128f, 0f), Vector3.one);
            if (lectern != null)
            {
                MarkStatic(lectern);
                AddInvisibleBoxCollider(lectern.transform, "LecternSolid", new Vector3(0f, 0.65f, 0f), new Vector3(1.40f, 1.30f, 1.00f));
            }

            // Center Witness Bar (Barre des Témoins) at (0.0, 0.0, +5.80), yaw 0° + Witness Anchors
            GameObject witnessBar = InstantiateSceneFbx("Court_WitnessBar.fbx", "CourtWitnessBar", root.transform, new Vector3(0.0f, 0.0f, 5.80f), Vector3.zero, Vector3.one);
            if (witnessBar != null)
            {
                MarkStatic(witnessBar);
                AddInvisibleBoxCollider(witnessBar.transform, "WitnessBarSolid", new Vector3(0f, 0.54f, 0f), new Vector3(2.20f, 1.08f, 0.55f));
            }
            CreateAnchor("WitnessStandAnchor",     root.transform, new Vector3( 0.00f, 0f, 5.15f), Vector3.zero);
            CreateAnchor("WitnessGalleryAnchor_0", root.transform, new Vector3(-2.35f, 0f, 6.45f), new Vector3(0f, 45f, 0f));
            CreateAnchor("WitnessGalleryAnchor_1", root.transform, new Vector3(-2.35f, 0f, 7.65f), new Vector3(0f, 62f, 0f));
            CreateAnchor("WitnessGalleryAnchor_2", root.transform, new Vector3(-2.35f, 0f, 8.85f), new Vector3(0f, 75f, 0f));

            // Foreground Mahogany Defendant Dock at (0.0, 0.0, +1.40), yaw 0°
            GameObject dockGo = InstantiateSceneFbx("Court_DefendantDock.fbx", "DefendantDock", root.transform, new Vector3(0.0f, 0.0f, 1.40f), Vector3.zero, Vector3.one);
            if (dockGo == null)
            {
                dockGo = new GameObject("DefendantDock");
                dockGo.transform.SetParent(root.transform, false);
                dockGo.transform.localPosition = new Vector3(0.0f, 0.0f, 1.40f);
            }
            MarkStatic(dockGo);
            AddInvisibleBoxCollider(dockGo.transform, "DockFrontSolid", new Vector3(0f, 0.58f, 0.82f), new Vector3(2.6f, 1.16f, 0.16f));
            AddInvisibleBoxCollider(dockGo.transform, "DockLeftSolid",  new Vector3(-1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));
            AddInvisibleBoxCollider(dockGo.transform, "DockRightSolid", new Vector3( 1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));

            // Courtroom Interactables: court_dock, court_observe_hands, court_observe_gallery
            AddWorldInspectionTrigger(root.transform, "Trigger_CourtDock",           new Vector3( 0.00f, 1.05f,  2.20f), new Vector3(2.4f, 1.1f, 0.70f), "court_dock",            "双手扶上红木被告栏站定");
            AddWorldInspectionTrigger(root.transform, "Trigger_CourtObserveHands",   new Vector3(-0.75f, 1.15f,  1.80f), new Vector3(0.9f, 0.9f, 0.80f), "court_observe_hands",   "低头端详自己空无一物的双手");
            AddWorldInspectionTrigger(root.transform, "Trigger_CourtObserveGallery", new Vector3(-5.20f, 1.25f, -1.20f), new Vector3(3.4f, 1.8f, 1.40f), "court_observe_gallery", "回望旁听席上毫无丝线的亲友");

            // Public Gallery Divider Rails along Z = -1.20 (leaving center aisle X∈[-1.4,+1.4] open)
            GameObject railL = InstantiateSceneFbx("Court_GalleryDividerRail.fbx", "CourtGalleryDividerRail_L", root.transform, new Vector3(-5.20f, 0f, -1.20f), Vector3.zero, Vector3.one);
            if (railL != null)
            {
                MarkStatic(railL);
                AddInvisibleBoxCollider(railL.transform, "GalleryRailCol_L", new Vector3(0f, 0.52f, 0f), new Vector3(7.60f, 1.04f, 0.28f));
            }
            GameObject railR = InstantiateSceneFbx("Court_GalleryDividerRail.fbx", "CourtGalleryDividerRail_R", root.transform, new Vector3( 5.20f, 0f, -1.20f), Vector3.zero, Vector3.one);
            if (railR != null)
            {
                MarkStatic(railR);
                AddInvisibleBoxCollider(railR.transform, "GalleryRailCol_R", new Vector3(0f, 0.52f, 0f), new Vector3(7.60f, 1.04f, 0.28f));
            }

            // Public Gallery Benches (Left side X=-7.20 facing East + Rear Z=-3.40 facing North)
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_LeftA", root.transform, new Vector3(-7.20f, 0f,  2.60f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_LeftB", root.transform, new Vector3(-7.20f, 0f,  6.40f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_RearL", root.transform, new Vector3(-4.60f, 0f, -3.40f), Vector3.zero, Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_RearR", root.transform, new Vector3( 4.60f, 0f, -3.40f), Vector3.zero, Vector3.one));

            // ---------------------------------------------------------------------
            // 3. MARIONETTE COURT STAGE — STRICT STRINGS-ONLY JUDICIAL REGISTRATION
            //    ZERO cross-paddles! Register ONLY Judge, 2 Assessors, Clerk, Prosecutor, 12 Jurors!
            // ---------------------------------------------------------------------
            marionetteStage = root.AddComponent<MarionetteCourtStage>();
            marionetteStage.Initialize(root.transform, handL, handR, courtDaySunbeamsRoot);

            // Presiding Judge + 2 Assessors elevated +0.36m (Y=1.14m) with matching mahogany seat risers behind Court_ThreeSeatJudgeBench
            MarkStatic(CreateFacetedCube("JudgeSeatRiser_Center", root.transform, new Vector3(0.00f, 0.96f, 12.00f), new Vector3(1.10f, 0.36f, 1.05f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("JudgeSeatRiser_AssessorL", root.transform, new Vector3(-2.05f, 0.96f, 12.00f), new Vector3(1.10f, 0.36f, 1.05f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("JudgeSeatRiser_AssessorR", root.transform, new Vector3(2.05f, 0.96f, 12.00f), new Vector3(1.10f, 0.36f, 1.05f), Vector3.zero, woodMat, keepCollider: false));

            var judge = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Judge", root.transform, new Vector3(0.00f, 1.14f, 12.00f), 180f, seated: true);
            marionetteStage.RegisterJudicialPuppet(judge.transform);

            var assessorL = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Assessor_L", root.transform, new Vector3(-2.05f, 1.14f, 12.00f), 180f, seated: true);
            marionetteStage.RegisterJudicialPuppet(assessorL.transform);

            var assessorR = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Assessor_R", root.transform, new Vector3( 2.05f, 1.14f, 12.00f), 180f, seated: true);
            marionetteStage.RegisterJudicialPuppet(assessorR.transform);

            // Court Clerk (Greffier) seated behind Court_ClerkDesk
            var clerk = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, "Court_Clerk", root.transform, new Vector3(0.00f, 0.26f, 9.90f), 180f, seated: true);
            marionetteStage.RegisterJudicialPuppet(clerk.transform);

            // Standing Prosecutor at Left Podium (-5.15, 0, +5.85)
            var prosecutor = SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Court_Prosecutor", root.transform, new Vector3(-5.15f, 0.00f, 5.85f), 128f, seated: false);
            prosecutor.AddComponent<GazeTarget>().Set("ProsecutorScarletSash", "检察官的深猩红色司法绶带");
            marionetteStage.RegisterJudicialPuppet(prosecutor.transform);

            // 12 Seated Jurors in 2-Row Tiered Jury Box (Row 1 elevated +0.18m to Y=0.50m; Row 2 X=+7.30 Y=0.72m; Z = +3.2..+10.2 @ 1.4m pitch)
            for (int row = 0; row < 2; row++)
            {
                float jx = row == 0 ? 5.90f : 7.30f;
                float jy = row == 0 ? 0.50f : 0.72f;
                for (int col = 0; col < 6; col++)
                {
                    int idx = row * 6 + col;
                    float jz = 3.20f + col * 1.40f;
                    var juror = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Court_Juror_{idx}", root.transform, new Vector3(jx, jy, jz), -90f, seated: true);
                    marionetteStage.RegisterJudicialPuppet(juror.transform);
                }
            }

            // ---------------------------------------------------------------------
            // 4. STRICTLY UNSTRUNG PUBLIC GALLERY FRIENDS & BEAT 2 WITNESSES (0 STRINGS!)
            // ---------------------------------------------------------------------
            SculptedActorBuilder.CreateActor(ActorArchetype.Marie,      "Gallery_Marie",      root.transform, new Vector3(-7.20f, 0f,  2.00f), 90f, seated: true);
            SculptedActorBuilder.CreateActor(ActorArchetype.Celeste,    "Gallery_Celeste",    root.transform, new Vector3(-7.20f, 0f,  3.25f), 90f, seated: true);
            SculptedActorBuilder.CreateActor(ActorArchetype.Nurse,      "Gallery_Nurse",      root.transform, new Vector3(-7.20f, 0f,  5.75f), 90f, seated: true);
            SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Gallery_RobotWoman", root.transform, new Vector3(-7.20f, 0f,  7.00f), 90f, seated: true);
            SculptedActorBuilder.CreateActor(ActorArchetype.Salamano,   "Gallery_Salamano",   root.transform, new Vector3(-4.60f, 0f, -3.40f),  0f, seated: true);

            Vector3[] rearSpectators =
            {
                new Vector3(-3.40f, 0f, -3.40f),
                new Vector3( 3.40f, 0f, -3.40f),
                new Vector3( 4.60f, 0f, -3.40f),
                new Vector3( 5.80f, 0f, -3.40f)
            };
            for (int sp = 0; sp < rearSpectators.Length; sp++)
            {
                SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Gallery_Spectator_{sp}", root.transform, rearSpectators[sp], 0f, seated: true);
            }

            // Dynamic Trial Beat 2 Witness Actors (hidden by default; NEVER strung!)
            var witnessSpecs = new (ActorArchetype arch, string name)[]
            {
                (ActorArchetype.Celeste,   "Witness_Celeste"),
                (ActorArchetype.Marie,     "Witness_Marie"),
                (ActorArchetype.Salamano,  "Witness_Salamano"),
                (ActorArchetype.Caretaker, "Witness_Caretaker"),
                (ActorArchetype.Boss,      "Witness_Boss"),
                (ActorArchetype.Raymond,   "Witness_Raymond")
            };
            for (int w = 0; w < witnessSpecs.Length; w++)
            {
                var wObj = SculptedActorBuilder.CreateActor(witnessSpecs[w].arch, witnessSpecs[w].name, root.transform, new Vector3(0.0f, 0f, 5.15f), 0f, seated: false);
                wObj.SetActive(false);
            }

            // Light Probe Groups across Courtroom well, gallery, jury, and judge dais
            AddLightProbeGroup(root.transform, "CourtroomProbes_Main",     new Vector3(0f, 1.50f,  3.5f), new Vector3(16.0f, 2.6f, 15.0f), 6, 3, 6);
            AddLightProbeGroup(root.transform, "CourtroomProbes_DaisJury", new Vector3(2f, 2.10f, 10.2f), new Vector3(13.0f, 2.8f,  7.5f), 5, 2, 4);

            // Named V3 Ending Anchors (EXACT names read by EndingCinematicDirector.cs)
            CreateAnchor(EndingCinematicDirector.AnchorCourtDefendantDock, root.transform, new Vector3( 0.00f, 0.00f, 1.40f), Vector3.zero);
            CreateAnchor(EndingCinematicDirector.AnchorCourtPublicGallery, root.transform, new Vector3(-7.20f, 0.00f, 3.60f), new Vector3(0f, 90f, 0f));

            // Spawn & Audit Camera Anchors (per Manifest §1.5 & §4.2)
            var spawnGo = CreateAnchor("CourtSpawn", root.transform, new Vector3(0.00f, 0.06f, 0.25f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(0.00f, 2.25f, -0.45f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(0.00f, 2.05f,  9.80f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 5: V3 CONDEMNED VAULTED PRISON CELL (Origin = (0, 0, 1650))
        // Barrel-vaulted cold stone cell, barred starry window, iron cot, Czech newspaper stool, arched peephole door
        // =========================================================================
        private static GameObject BuildPrisonCellZone(out Transform playerSpawn, out Transform starSkyAnchor)
        {
            var root = new GameObject("Zone_PrisonCell");
            root.transform.position = PrisonZoneOrigin;

            var starGoldMat = Palette.GetSignatureAccentMaterial("NightStarGold", Palette.SunShaftGold, 2.0f);
            var starWhiteMat = Palette.GetSignatureAccentMaterial("NightStarWhite", Palette.BladeFlareWhite, 2.2f);
            var starCyanMat = Palette.GetSignatureAccentMaterial("NightStarCyan", Palette.TurquoiseSea, 1.8f);
            var moonMat = Palette.GetSignatureAccentMaterial("NightCrescentMoon", Palette.SunShaftGold, 2.1f);
            var nightSeaMat = Palette.GetFacetedWorldMaterial("NightMediterraneanSea", Palette.CellNightBlue, Palette.ScorchedTar, outlineWidth: 0f);
            var moonlightShaftMat = Palette.CreateVolumetricSunbeamMaterial("PrisonMoonlightShaft", new Color(0.55f, 0.78f, 1.0f, 0.085f), intensity: 0.90f, edgePower: 2.2f);

            // 1. Barrel-Vaulted Cold Blue-Stone Cell Enclosure (Prison_VaultedCellShell.fbx)
            // Clear interior X∈[-2.6,+2.6], Z∈[-2.7,+2.7], Floor top Y=0.000m, +Z window cutout, +X arched door cutout
            GameObject cellShell = InstantiateSceneFbx("Prison_VaultedCellShell.fbx", "PrisonVaultedCellShell", root.transform, Vector3.zero, Vector3.zero, Vector3.one);
            MarkStatic(cellShell);
            AddInvisibleBoxCollider(root.transform, "CellFloorCollider", new Vector3( 0.00f, -0.10f,  0.00f), new Vector3(5.8f, 0.20f, 6.0f));
            AddInvisibleBoxCollider(root.transform, "CellWallCol_South", new Vector3( 0.00f,  2.10f, -2.85f), new Vector3(5.8f, 4.20f, 0.30f));
            AddInvisibleBoxCollider(root.transform, "CellWallCol_North", new Vector3( 0.00f,  2.10f,  2.85f), new Vector3(5.8f, 4.20f, 0.30f));
            AddInvisibleBoxCollider(root.transform, "CellWallCol_West",  new Vector3(-2.75f,  2.10f,  0.00f), new Vector3(0.30f, 4.20f, 6.0f));
            AddInvisibleBoxCollider(root.transform, "CellWallCol_East",  new Vector3( 2.75f,  2.10f,  0.00f), new Vector3(0.30f, 4.20f, 6.0f));

            // 2. High Barred Starry Window fitted cleanly into +Z cutout at (0.0, 1.65, +2.80)
            GameObject windowGo = InstantiateSceneFbx("Prison_BarredWindow.fbx", "PrisonBarredWindow", root.transform, new Vector3(0f, 1.65f, 2.80f), Vector3.zero, Vector3.one);
            if (windowGo == null)
            {
                windowGo = new GameObject("PrisonBarredWindow");
                windowGo.transform.SetParent(root.transform, false);
                windowGo.transform.localPosition = new Vector3(0f, 1.65f, 2.80f);
            }
            MarkStatic(windowGo);
            AddWorldInspectionTrigger(root.transform, "Trigger_PrisonWindow", new Vector3(0.00f, 1.85f, 2.35f), new Vector3(2.40f, 2.10f, 1.10f), "prison_window", "立于高窗下仰望地中海星海听汽笛");

            // Volumetric Silver-Blue Moonlight Shafts slanting down from barred window onto floor & Czech newspaper stool
            BuildVolumetricBeamQuad(root.transform, "PrisonMoonlightShaftA", new Vector3(0.15f, 1.62f, 1.55f), new Vector3(2.3f, 3.6f, 1f), new Vector3(36f,  0f, 0f), moonlightShaftMat);
            BuildVolumetricBeamQuad(root.transform, "PrisonMoonlightShaftB", new Vector3(0.20f, 1.62f, 1.55f), new Vector3(2.1f, 3.4f, 1f), new Vector3(36f, 26f, 0f), moonlightShaftMat);

            // 3. West Wall Wrought-Iron Cot at (-1.82, 0.0, -0.35), yaw 180° so pillow sits at North end facing starry window!
            GameObject cotGo = InstantiateSceneFbx("Prison_IronCot.fbx", "PrisonIronCot", root.transform, new Vector3(-1.82f, 0f, -0.35f), new Vector3(0f, 180f, 0f), Vector3.one);
            if (cotGo != null)
            {
                MarkStatic(cotGo);
                var cotCol = cotGo.AddComponent<BoxCollider>();
                cotCol.center = new Vector3(0f, 0.42f, 0f);
                cotCol.size = new Vector3(0.96f, 0.84f, 2.05f);
                cotGo.AddComponent<WorldInteractable>().Configure("prison_cot", "躺上铁床仰望高窗星光");
            }
            else
            {
                AddWorldInspectionTrigger(root.transform, "Trigger_PrisonCot", new Vector3(-1.82f, 0.72f, -0.35f), new Vector3(1.1f, 1.0f, 2.1f), "prison_cot", "躺上铁床仰望高窗星光");
            }

            // 4. Wooden Stool with Folded Czech Traveler Newspaper at (+1.15, 0.0, +1.65), yaw -28° in moonlight edge!
            GameObject czechStool = InstantiateSceneFbx("Prison_StoolCzechPaper.fbx", "PrisonStoolCzechPaper", root.transform, new Vector3(1.15f, 0f, 1.65f), new Vector3(0f, -28f, 0f), Vector3.one);
            if (czechStool != null)
            {
                MarkStatic(czechStool);
                var stCol = czechStool.AddComponent<BoxCollider>();
                stCol.center = new Vector3(0f, 0.28f, 0f);
                stCol.size = new Vector3(0.52f, 0.56f, 0.52f);
                czechStool.AddComponent<WorldInteractable>().Configure("prison_czech_paper", "翻读木凳上的捷克旅客旧报纸残片");
            }
            else
            {
                AddWorldInspectionTrigger(root.transform, "Trigger_PrisonCzechPaper", new Vector3(1.15f, 0.65f, 1.65f), new Vector3(0.75f, 0.90f, 0.75f), "prison_czech_paper", "翻读木凳上的捷克旅客旧报纸残片");
            }

            // 5. East Wall Arched Peephole Iron Door at (+2.66, 0.0, +0.40), yaw -90° facing into cell + Warm Amber Peephole Glow
            GameObject peepholeDoor = InstantiateSceneFbx("Prison_ArchedPeepholeDoor.fbx", "PrisonArchedPeepholeDoor", root.transform, new Vector3(2.66f, 0f, 0.40f), new Vector3(0f, -90f, 0f), Vector3.one);
            if (peepholeDoor != null)
            {
                MarkStatic(peepholeDoor);
                AddInvisibleBoxCollider(peepholeDoor.transform, "PeepholeDoorSolid", new Vector3(0f, 1.22f, 0f), new Vector3(1.45f, 2.45f, 0.34f));
            }
            AddWorldInspectionTrigger(root.transform, "Trigger_PrisonDoorFootsteps", new Vector3(2.35f, 1.35f, 0.40f), new Vector3(0.90f, 2.30f, 1.60f), "prison_door_footsteps", "走向拱形铁门回应走廊脚步声");

            // 6. Chaplain at (+0.55, 0.0, +1.15), yaw -162° (runtime manages solitude visibility & RestoreDefaultStaging safety)
            SculptedActorBuilder.CreateActor(ActorArchetype.Chaplain, "Prison_Chaplain", root.transform, new Vector3(0.55f, 0f, 1.15f), -162f, seated: false);

            // V4 Phase 2 Chiaroscuro Cell Lighting: Physical Silver-Blue Moonlight Area Light + Crisp Warm Amber Peephole + Box-Projected Reflection Probe
            AddBakedAreaLight(root.transform, "PrisonMoonlightAreaLight", new Vector3(0.00f, 2.35f, 2.42f), new Vector3(28f, 180f, 0f), new Vector2(2.1f, 1.35f), HexColor(0x8BB8FF), 4.5f, range: 10.0f);
            AddPointLight(root.transform, "PrisonMoonbeamRim",   new Vector3(0.00f, 2.75f, 3.45f), HexColor(0x8BB8FF), 2.4f,  9.5f, LightmapBakeType.Mixed, LightShadows.Soft);
            AddPointLight(root.transform, "PrisonPeepholeLight", new Vector3(2.25f, 1.55f, 0.40f), HexColor(0xFFAA48), 3.0f,  5.5f, LightmapBakeType.Mixed, LightShadows.Soft);
            // Kept Realtime for EndingCinematicDirector.SetPrisonLanternEnabled() runtime control without flattening static baked chiaroscuro
            AddPointLight(root.transform, "PrisonLanternFill",   new Vector3(2.05f, 1.65f, 0.45f), HexColor(0xFFAA48), 1.6f,  6.5f, LightmapBakeType.Realtime, LightShadows.None);
            AddBakedReflectionProbe(root.transform, "PrisonCellReflectionProbe", new Vector3(0.0f, 1.8f, 0.0f), new Vector3(6.2f, 4.4f, 6.4f));

            // 7. Distant Mediterranean Starry Sky Backdrop (12 subtle celestial glints + Crescent Moon + Night Sea Horizon)
            var skyAnchor = new GameObject("StarSkyAnchor");
            skyAnchor.transform.SetParent(root.transform, false);
            skyAnchor.transform.localPosition = new Vector3(0f, 4.2f, 28f);
            starSkyAnchor = skyAnchor.transform;

            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("MediterraneanNightStar", 0.20f, 0.042f);
            Material[] starMats = { starWhiteMat, starGoldMat, starCyanMat };
            Vector3[] subtleStars =
            {
                new Vector3(-7.5f, 2.4f,  6f),
                new Vector3(-4.2f, 5.1f,  9f),
                new Vector3(-1.4f, 3.6f, 12f),
                new Vector3( 1.9f, 6.2f,  8f),
                new Vector3( 4.8f, 2.8f, 11f),
                new Vector3( 7.6f, 5.5f,  7f),
                new Vector3(-5.8f, 0.6f, 10f),
                new Vector3( 0.4f, 1.3f, 14f),
                new Vector3( 3.2f, 0.8f,  9f),
                new Vector3(-2.6f, 6.8f, 13f),
                new Vector3( 5.8f, 4.4f, 12f),
                new Vector3(-0.6f, 5.8f, 10f)
            };
            for (int i = 0; i < subtleStars.Length; i++)
            {
                float sScale = 0.55f + (i % 3) * 0.22f;
                CreateFacetedMesh(
                    $"Star_{i}",
                    skyAnchor.transform,
                    subtleStars[i],
                    Vector3.one * sScale,
                    new Vector3(i * 19f, i * 31f, i * 11f),
                    starMats[i % starMats.Length],
                    starMesh);
            }

            Mesh moonMesh = FacetedMeshFactory.CreateTaperedPrism("NightMoonDisc", 10, 1.35f, 1.35f, 1.35f, 1.35f, 0.22f);
            CreateFacetedMesh("CrescentMoon", skyAnchor.transform, new Vector3(-5.2f, 5.4f, 14f), Vector3.one, new Vector3(82f, 14f, 0f), moonMat, moonMesh);
            CreateFacetedCube("NightSeaHorizon", root.transform, new Vector3(0f, -2.5f, 52f), new Vector3(120f, 0.3f, 80f), Vector3.zero, nightSeaMat, keepCollider: false);

            // Light Probe Group inside vaulted cell
            AddLightProbeGroup(root.transform, "PrisonLightProbes", new Vector3(0f, 1.45f, 0f), new Vector3(4.4f, 2.5f, 4.6f), 4, 3, 4);

            // Named V3 Ending & Interaction Anchors (EXACT names read by EndingCinematicDirector.cs + Manifest §1.6 & §4.1)
            CreateAnchor(EndingCinematicDirector.AnchorPrisonStarryWindow,   root.transform, new Vector3( 0.00f, 1.65f,  2.65f), Vector3.zero);
            CreateAnchor("V3_Prison_PeepholeDoor",                           root.transform, new Vector3( 2.55f, 0.00f,  0.40f), new Vector3(0f, -90f, 0f));
            CreateAnchor(EndingCinematicDirector.AnchorPrisonChaplainDefault,root.transform, new Vector3( 0.55f, 0.00f,  1.15f), new Vector3(0f, -162f, 0f));
            CreateAnchor("V3_Prison_CotLiePos",                              root.transform, new Vector3(-1.82f, 0.85f,  0.30f), Vector3.zero);

            // Spawn & Audit Camera Anchors (per Manifest §1.6 & §4.2)
            var spawnGo = CreateAnchor("PrisonSpawn", root.transform, new Vector3(-0.30f, 0.06f, -1.65f), new Vector3(0f, 6f, 0f));
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(-0.35f, 1.52f, -1.95f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3( 0.15f, 1.38f,  2.00f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // STATIC GI, LIGHT PROBES, ANCHORS, TRIPO HERO & SHARED HELPERS
        // =========================================================================
        private static void MarkStatic(GameObject go)
        {
            if (go == null) return;
            var all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                GameObjectUtility.SetStaticEditorFlags(all[i].gameObject, StaticArchFlags);
            }
        }

        private static void SetLightmapScale(GameObject go, float scale)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                var so = new SerializedObject(mr);
                var prop = so.FindProperty("m_ScaleInLightmap");
                if (prop != null)
                {
                    prop.floatValue = scale;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void ReplaceMaterialSlot(GameObject go, string fromSlotName, Material replacementMat)
        {
            if (go == null || replacementMat == null || string.IsNullOrEmpty(fromSlotName)) return;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null) continue;
                Material[] mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string slot = OutstanderModelImporter.NormalizeSlotName(mats[i].name);
                    if (string.Equals(slot, fromSlotName, System.StringComparison.OrdinalIgnoreCase))
                    {
                        mats[i] = replacementMat;
                        changed = true;
                    }
                }
                if (changed)
                {
                    rend.sharedMaterials = mats;
                }
            }
        }

        private static Color HexColor(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        private static void AddLightProbeGroup(Transform parent, string name, Vector3 center, Vector3 size, int nx, int ny, int nz)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var lpg = go.AddComponent<LightProbeGroup>();

            var positions = new List<Vector3>(nx * ny * nz);
            for (int ix = 0; ix < nx; ix++)
            {
                float fx = nx > 1 ? (ix / (float)(nx - 1)) - 0.5f : 0f;
                for (int iy = 0; iy < ny; iy++)
                {
                    float fy = ny > 1 ? (iy / (float)(ny - 1)) - 0.5f : 0f;
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float fz = nz > 1 ? (iz / (float)(nz - 1)) - 0.5f : 0f;
                        positions.Add(new Vector3(fx * size.x, fy * size.y, fz * size.z));
                    }
                }
            }
            lpg.probePositions = positions.ToArray();
        }

        private static GameObject CreateAnchor(string name, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go;
        }

        private static GameObject InstantiateTripoOrFallbackFbx(
            string tripoFbxFileName,
            string fallbackSceneFbxFileName,
            string instanceName,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale)
        {
            string tripoPath = $"{TripoHeroModelsDir}/{tripoFbxFileName}";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(tripoPath);
            if (prefab != null)
            {
                GameObject go = Object.Instantiate(prefab, parent, false);
                go.name = instanceName;
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(localEuler);
                go.transform.localScale = localScale;
                OutstanderModelImporter.ApplyCanonicalMaterials(go, isFirstPerson: false);
                return go;
            }

            Debug.LogWarning($"[OutstanderSceneBuilder] TripoHero FBX missing at {tripoPath}; falling back to {fallbackSceneFbxFileName}");
            return InstantiateSceneFbx(fallbackSceneFbxFileName, instanceName, parent, localPos, localEuler, localScale);
        }

        private static GameObject InstantiateSceneFbx(
            string fbxFileName,
            string instanceName,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            bool isFirstPerson = false)
        {
            string path = $"{SceneModelsDir}/{fbxFileName}";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[OutstanderSceneBuilder] Missing Blender scene FBX at {path}");
                return null;
            }

            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = instanceName;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            OutstanderModelImporter.ApplyCanonicalMaterials(go, isFirstPerson);
            return go;
        }

        private static void BuildVolumetricBeamQuad(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material beamMat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPos;
            quad.transform.localRotation = Quaternion.Euler(localEuler);
            quad.transform.localScale = localScale;
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = beamMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            SafeDestroy(quad.GetComponent<Collider>());
        }

        private static void AddInvisibleBoxCollider(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        private static Light AddPointLight(
            Transform parent,
            string name,
            Vector3 localPos,
            Color color,
            float intensity,
            float range,
            LightmapBakeType bakeType = LightmapBakeType.Baked,
            LightShadows shadows = LightShadows.None)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightmapBakeType = bakeType;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            return light;
        }

        private static Light AddSpotLight(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localTarget,
            Color color,
            float intensity,
            float range,
            float spotAngle,
            float innerSpotAngle,
            LightmapBakeType bakeType = LightmapBakeType.Mixed,
            LightShadows shadows = LightShadows.Soft)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Vector3 dir = localTarget - localPos;
            if (dir.sqrMagnitude > 0.0001f)
            {
                go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.lightmapBakeType = bakeType;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = innerSpotAngle;
            light.shadows = shadows;
            return light;
        }

        private static Light AddBakedAreaLight(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localEuler,
            Vector2 areaSize,
            Color color,
            float intensity,
            float range = 14f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Rectangle;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
#if UNITY_EDITOR
            light.areaSize = areaSize;
#endif
            return light;
        }

        private static ReflectionProbe AddBakedReflectionProbe(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 size,
            float intensity = 0.9f,
            int resolution = 256,
            float blendDistance = 1.0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.boxProjection = true;
            probe.size = size;
            probe.resolution = resolution;
            probe.intensity = intensity;
            probe.blendDistance = blendDistance;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.hdr = true;
            return probe;
        }

        private static void BuildBeachMooringPost(
            Transform parent,
            string name,
            Vector3 localPos,
            float yaw,
            Material woodMat,
            Material ironMat,
            Material ropeMat)
        {
            var post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = localPos;
            post.transform.localRotation = Quaternion.Euler(4.5f, yaw, -3.0f);

            Mesh shaftMesh = FacetedMeshFactory.CreateTaperedPrism("BeachMooringShaft", 8, 0.135f, 0.135f, 0.115f, 0.115f, 1.48f);
            Mesh collarMesh = FacetedMeshFactory.CreateTaperedPrism("BeachMooringCollar", 8, 0.145f, 0.145f, 0.142f, 0.142f, 0.10f);
            Mesh ropeMesh = FacetedMeshFactory.CreateTaperedPrism("BeachMooringRopeCoil", 8, 0.175f, 0.175f, 0.165f, 0.165f, 0.16f);

            CreateFacetedMesh("PostShaft", post.transform, new Vector3(0f, 0.68f, 0f), Vector3.one, Vector3.zero, woodMat, shaftMesh);
            CreateFacetedMesh("PostIronBand", post.transform, new Vector3(0f, 1.24f, 0f), Vector3.one, Vector3.zero, ironMat, collarMesh);
            CreateFacetedMesh("PostRopeWrap", post.transform, new Vector3(0f, 0.96f, 0f), Vector3.one, Vector3.zero, ropeMat, ropeMesh);
            CreateFacetedCube("PostCrossPin", post.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.42f, 0.065f, 0.065f), Vector3.zero, woodMat, keepCollider: false);

            MarkStatic(post);
        }

        private static Material EnsureMediterraneanSeaMaterial(
            string assetName,
            float coastZ,
            float coastBlendWidth,
            float horizonStart,
            float horizonEnd,
            Color horizonColor,
            Material fallbackMat)
        {
            Shader seaShader = Shader.Find("Outstander/MediterraneanSea");
            if (seaShader == null)
            {
                Debug.LogWarning($"[OutstanderSceneBuilder] Shader 'Outstander/MediterraneanSea' not found; falling back to {(fallbackMat != null ? fallbackMat.name : "Mat_TurquoiseSea")}.");
                return fallbackMat;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }

            string path = $"Assets/_Project/Materials/{assetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(seaShader) { name = assetName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != seaShader)
            {
                mat.shader = seaShader;
            }

            if (mat.HasProperty("_CoastZ")) mat.SetFloat("_CoastZ", coastZ);
            if (mat.HasProperty("_CoastBlendWidth")) mat.SetFloat("_CoastBlendWidth", coastBlendWidth);
            if (mat.HasProperty("_HorizonStart")) mat.SetFloat("_HorizonStart", horizonStart);
            if (mat.HasProperty("_HorizonEnd")) mat.SetFloat("_HorizonEnd", horizonEnd);
            if (mat.HasProperty("_HorizonColor")) mat.SetColor("_HorizonColor", horizonColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject InstantiateBenchPlanterOrFallback(
            string instanceName,
            Transform parent,
            Vector3 localPos,
            float yaw,
            Material woodMat,
            Material ironMat,
            Material coralMat,
            Material emeraldMat,
            Material trunkMat)
        {
            GameObject go = InstantiateSceneFbx("Algiers_StreetBenchPlanter.fbx", instanceName, parent, localPos, new Vector3(0f, yaw, 0f), Vector3.one);
            if (go == null)
            {
                // Clean Mediterranean bench + terracotta olive planter fallback matching exact 2.60m x 0.85m x 1.15m footprint
                go = new GameObject(instanceName);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

                // Slatted timber & wrought-iron park bench (left portion X∈[-1.25, +0.45])
                CreateFacetedCube("BenchSeat", go.transform, new Vector3(-0.40f, 0.44f, 0.04f), new Vector3(1.66f, 0.06f, 0.48f), Vector3.zero, woodMat, keepCollider: false);
                CreateFacetedCube("BenchBack", go.transform, new Vector3(-0.40f, 0.74f, -0.18f), new Vector3(1.66f, 0.36f, 0.05f), new Vector3(-12f, 0f, 0f), woodMat, keepCollider: false);
                CreateFacetedCube("BenchLeg_L", go.transform, new Vector3(-1.12f, 0.36f, -0.02f), new Vector3(0.08f, 0.72f, 0.54f), Vector3.zero, ironMat, keepCollider: false);
                CreateFacetedCube("BenchLeg_R", go.transform, new Vector3( 0.32f, 0.36f, -0.02f), new Vector3(0.08f, 0.72f, 0.54f), Vector3.zero, ironMat, keepCollider: false);

                // Sculpted terracotta planter pot + tidy rounded emerald olive shrub (right portion X=+0.92)
                CreateFacetedCube("PlanterPot", go.transform, new Vector3(0.92f, 0.28f, 0.00f), new Vector3(0.56f, 0.56f, 0.56f), Vector3.zero, coralMat, keepCollider: false);
                CreateFacetedCube("PlanterRim", go.transform, new Vector3(0.92f, 0.57f, 0.00f), new Vector3(0.64f, 0.07f, 0.64f), Vector3.zero, coralMat, keepCollider: false);
                CreateFacetedCube("ShrubStem",  go.transform, new Vector3(0.92f, 0.68f, 0.00f), new Vector3(0.11f, 0.24f, 0.11f), Vector3.zero, trunkMat, keepCollider: false);
                CreateFacetedCube("ShrubCrownA", go.transform, new Vector3(0.92f, 0.92f, 0.00f), new Vector3(0.62f, 0.46f, 0.62f), new Vector3(0f, 22f, 0f), emeraldMat, keepCollider: false);
                CreateFacetedCube("ShrubCrownB", go.transform, new Vector3(0.92f, 0.98f, 0.00f), new Vector3(0.48f, 0.34f, 0.48f), new Vector3(0f, 67f, 0f), emeraldMat, keepCollider: false);
            }

            MarkStatic(go);
            AddInvisibleBoxCollider(go.transform, "BenchPlanterCol", new Vector3(0f, 0.52f, 0f), new Vector3(2.55f, 1.04f, 0.80f));
            return go;
        }

        private static GameObject InstantiateRearTownhouseOrFallback(
            string instanceName,
            Transform parent,
            Vector3 localPos,
            float yaw,
            Vector3 localScale,
            Material plasterMat,
            Material saffronMat,
            Material creamMat,
            Material coralMat,
            Material cobaltShutterMat,
            Material turqShutterMat,
            Material woodMat)
        {
            GameObject go = InstantiateSceneFbx("Algiers_RearTownhouseFacade.fbx", instanceName, parent, localPos, new Vector3(0f, yaw, 0f), localScale);
            if (go == null)
            {
                // Clean architectural fallback matching Algiers_RearTownhouseFacade (14.0m x 1.20m x 9.60m, faces +Z)
                go = new GameObject(instanceName);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = localScale;

                CreateFacetedCube("RearWallLeft",   go.transform, new Vector3(-3.50f, 4.45f, 0.00f), new Vector3(7.00f, 8.90f, 0.90f), Vector3.zero, plasterMat, keepCollider: false);
                CreateFacetedCube("RearWallRight",  go.transform, new Vector3( 3.50f, 4.45f, 0.00f), new Vector3(7.00f, 8.90f, 0.90f), Vector3.zero, saffronMat, keepCollider: false);
                CreateFacetedCube("RearBeltCourse", go.transform, new Vector3( 0.00f, 4.25f, 0.14f), new Vector3(14.02f, 0.24f, 1.06f), Vector3.zero, creamMat, keepCollider: false);
                CreateFacetedCube("RearCornice",    go.transform, new Vector3( 0.00f, 8.95f, 0.18f), new Vector3(14.06f, 0.30f, 1.18f), Vector3.zero, creamMat, keepCollider: false);
                CreateFacetedCube("RearParapet",    go.transform, new Vector3( 0.00f, 9.35f, 0.08f), new Vector3(13.96f, 0.50f, 0.88f), Vector3.zero, coralMat, keepCollider: false);
                CreateFacetedCube("RearChimney_L",  go.transform, new Vector3(-4.20f, 9.75f, 0.00f), new Vector3(0.85f, 0.90f, 0.65f), Vector3.zero, coralMat, keepCollider: false);
                CreateFacetedCube("RearChimney_R",  go.transform, new Vector3( 4.40f, 9.85f, 0.00f), new Vector3(0.75f, 1.10f, 0.60f), Vector3.zero, coralMat, keepCollider: false);
                CreateFacetedCube("RearServiceDoor",go.transform, new Vector3( 0.00f, 1.15f, 0.44f), new Vector3(1.24f, 2.30f, 0.16f), Vector3.zero, woodMat, keepCollider: false);

                float[] winXs = { -5.1f, -2.5f, 2.5f, 5.1f };
                float[] winYs = { 2.25f, 6.45f };
                for (int r = 0; r < winYs.Length; r++)
                {
                    for (int c = 0; c < winXs.Length; c++)
                    {
                        Material shMat = ((r + c) % 2 == 0) ? cobaltShutterMat : turqShutterMat;
                        CreateFacetedCube($"RearWinSill_{r}_{c}", go.transform, new Vector3(winXs[c], winYs[r] - 0.92f, 0.52f), new Vector3(1.48f, 0.14f, 0.24f), Vector3.zero, creamMat, keepCollider: false);
                        CreateFacetedCube($"RearWinShutter_{r}_{c}", go.transform, new Vector3(winXs[c], winYs[r], 0.48f), new Vector3(1.30f, 1.72f, 0.14f), Vector3.zero, shMat, keepCollider: false);
                    }
                }
            }

            MarkStatic(go);
            return go;
        }

        private static Mesh CreateParasolGoreMesh(string name, float radius, float crownRise, float valanceDrop)
        {
            const int sides = 8;
            float halfAngle = Mathf.PI / sides;
            float sinA = Mathf.Sin(halfAngle);
            float cosA = Mathf.Cos(halfAngle);

            Vector3 apex = new Vector3(0f, crownRise, 0f);
            Vector3 rimL = new Vector3(-radius * sinA, 0f, radius * cosA);
            Vector3 rimR = new Vector3( radius * sinA, 0f, radius * cosA);
            Vector3 valL = new Vector3(rimL.x, -valanceDrop, rimL.z);
            Vector3 valR = new Vector3(rimR.x, -valanceDrop, rimR.z);

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                int start = verts.Count;
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            }

            // Top canopy slope + underside
            AddTri(apex, rimR, rimL, new Vector2(0.5f, 1f), new Vector2(1f, 0.2f), new Vector2(0f, 0.2f));
            AddTri(apex, rimL, rimR, new Vector2(0.5f, 1f), new Vector2(0f, 0.2f), new Vector2(1f, 0.2f));

            // Hanging outer valance skirt + inner side
            AddTri(rimL, rimR, valR, new Vector2(0f, 0.2f), new Vector2(1f, 0.2f), new Vector2(1f, 0f));
            AddTri(rimL, valR, valL, new Vector2(0f, 0.2f), new Vector2(1f, 0f), new Vector2(0f, 0f));
            AddTri(rimR, rimL, valL, new Vector2(1f, 0.2f), new Vector2(0f, 0.2f), new Vector2(0f, 0f));
            AddTri(rimR, valL, valR, new Vector2(1f, 0.2f), new Vector2(0f, 0f), new Vector2(1f, 0f));

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildStripedCafeParasol(
            Transform parent,
            string name,
            Vector3 localPos,
            Mesh goreMesh,
            Material cobaltMat,
            Material creamMat,
            Material woodMat,
            Material ironMat,
            Material brassMat)
        {
            var parasol = new GameObject(name);
            parasol.transform.SetParent(parent, false);
            parasol.transform.localPosition = localPos;

            // Cast-iron weighted base + slender timber mast + brass finial
            Mesh baseMesh = FacetedMeshFactory.CreateTaperedPrism("ParasolBase", 8, 0.26f, 0.26f, 0.14f, 0.14f, 0.08f);
            Mesh poleMesh = FacetedMeshFactory.CreateTaperedPrism("ParasolPole", 8, 0.032f, 0.032f, 0.028f, 0.028f, 2.52f);
            CreateFacetedMesh("Base", parasol.transform, new Vector3(0f, 0.04f, 0f), Vector3.one, Vector3.zero, ironMat, baseMesh);
            CreateFacetedMesh("Pole", parasol.transform, new Vector3(0f, 1.30f, 0f), Vector3.one, Vector3.zero, woodMat, poleMesh);
            CreateFacetedCube("BrassFinial", parasol.transform, new Vector3(0f, 2.61f, 0f), new Vector3(0.08f, 0.11f, 0.08f), Vector3.zero, brassMat, keepCollider: false);

            // 8 Alternating Cobalt & Cream canopy gores
            for (int i = 0; i < 8; i++)
            {
                Material goreMat = (i % 2 == 0) ? cobaltMat : creamMat;
                CreateFacetedMesh($"Gore_{i}", parasol.transform, new Vector3(0f, 2.22f, 0f), Vector3.one, new Vector3(0f, i * 45f, 0f), goreMat, goreMesh);
            }

            MarkStatic(parasol);
        }

        private static void BuildCargoCrateStack(
            Transform parent,
            string name,
            Vector3 localPos,
            float yaw,
            Material woodMat,
            Material ochreMat,
            Material ironMat,
            Material creamMat)
        {
            var stack = new GameObject(name);
            stack.transform.SetParent(parent, false);
            stack.transform.localPosition = localPos;
            stack.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Ground-tier timber pallet + 2 banded shipping crates + canvas-wrapped Mediterranean freight bale
            CreateFacetedCube("PalletBase", stack.transform, new Vector3(0.00f, 0.06f, 0.00f), new Vector3(2.40f, 0.12f, 1.60f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("Crate_LowerL", stack.transform, new Vector3(-0.56f, 0.62f, 0.00f), new Vector3(1.12f, 1.00f, 1.12f), Vector3.zero, ochreMat, keepCollider: false);
            CreateFacetedCube("Crate_LowerL_BandA", stack.transform, new Vector3(-0.56f, 0.62f, 0.00f), new Vector3(1.15f, 0.12f, 1.15f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("Crate_LowerL_Strap", stack.transform, new Vector3(-0.56f, 0.62f, 0.00f), new Vector3(1.16f, 1.02f, 0.08f), Vector3.zero, ironMat, keepCollider: false);

            CreateFacetedCube("Crate_LowerR", stack.transform, new Vector3( 0.62f, 0.56f, 0.06f), new Vector3(0.98f, 0.88f, 1.04f), new Vector3(0f, 5f, 0f), woodMat, keepCollider: false);
            CreateFacetedCube("Crate_LowerR_TopTrim", stack.transform, new Vector3( 0.62f, 0.96f, 0.06f), new Vector3(1.02f, 0.09f, 1.08f), new Vector3(0f, 5f, 0f), ochreMat, keepCollider: false);

            // Second-tier staggered crate & cream-canvas freight bale
            CreateFacetedCube("Crate_Upper", stack.transform, new Vector3(-0.34f, 1.50f, -0.02f), new Vector3(0.86f, 0.76f, 0.86f), new Vector3(0f, -14f, 0f), woodMat, keepCollider: false);
            CreateFacetedCube("Crate_Upper_Strap", stack.transform, new Vector3(-0.34f, 1.50f, -0.02f), new Vector3(0.89f, 0.08f, 0.89f), new Vector3(0f, -14f, 0f), ironMat, keepCollider: false);
            CreateFacetedCube("CanvasBale_Upper", stack.transform, new Vector3( 0.60f, 1.30f, 0.04f), new Vector3(0.76f, 0.60f, 0.72f), new Vector3(0f, 12f, 0f), creamMat, keepCollider: false);

            MarkStatic(stack);
            AddInvisibleBoxCollider(stack.transform, "CargoStackCol", new Vector3(0f, 0.92f, 0f), new Vector3(2.40f, 1.84f, 1.55f));
        }

        private static GameObject CreateFacetedCube(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material mat,
            bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                SafeDestroy(go.GetComponent<Collider>());
            }
            return go;
        }

        private static GameObject CreateFacetedMesh(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material mat,
            Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private static T PersistAsset<T>(T obj, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(obj, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        private static void PersistSceneMeshesAndMaterials()
        {
            var meshMap = new Dictionary<Mesh, Mesh>();
            var matMap = new Dictionary<Material, Material>();
            var usedMeshNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var usedMatNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var m = mf.sharedMesh;
                if (m == null || AssetDatabase.Contains(m)) continue;
                if (!meshMap.TryGetValue(m, out var saved))
                {
                    string baseName = SanitizeAssetName(string.IsNullOrEmpty(m.name) ? "ProceduralMesh" : m.name);
                    string uniqueName = AllocateUniqueName(baseName, usedMeshNames);
                    var copy = Object.Instantiate(m);
                    copy.name = uniqueName;
                    // Generate lightmap UVs on persisted procedural static meshes so Baked GI never complains!
                    Unwrapping.GenerateSecondaryUVSet(copy);
                    saved = PersistAsset(copy, $"Assets/_Project/Meshes/{uniqueName}.asset");
                    meshMap[m] = saved;
                }
                mf.sharedMesh = saved;
            }

            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include))
            {
                var m = mc.sharedMesh;
                if (m != null && meshMap.TryGetValue(m, out var saved))
                {
                    mc.sharedMesh = saved;
                }
            }

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null || AssetDatabase.Contains(mat)) continue;
                    if (!matMap.TryGetValue(mat, out var saved))
                    {
                        string baseName = SanitizeAssetName(string.IsNullOrEmpty(mat.name) ? $"Mat_{matMap.Count}" : mat.name);
                        string uniqueName = AllocateUniqueName(baseName, usedMatNames);
                        var copy = new Material(mat) { name = uniqueName };
                        saved = PersistAsset(copy, $"Assets/_Project/Materials/{uniqueName}.mat");
                        matMap[mat] = saved;
                    }
                    mats[i] = saved;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static string SanitizeAssetName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = raw.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            for (int i = 0; i < invalid.Length; i++)
            {
                cleaned = cleaned.Replace(invalid[i].ToString(), "_");
            }
            return string.IsNullOrEmpty(cleaned) ? "Asset" : cleaned;
        }

        private static string AllocateUniqueName(string baseName, HashSet<string> used)
        {
            if (used.Add(baseName)) return baseName;
            int idx = 1;
            while (!used.Add($"{baseName}_{idx}"))
            {
                idx++;
            }
            return $"{baseName}_{idx}";
        }
    }

    internal static class GazeTargetExtensions
    {
        public static void Set(this GazeTarget target, string id, string label)
        {
            target.targetId = id;
            target.displayLabel = label;
        }
    }
}
