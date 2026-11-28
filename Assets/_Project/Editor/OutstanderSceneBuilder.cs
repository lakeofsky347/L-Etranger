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
        private const string LightingSettingsPath = "Assets/_Project/Settings/OutstanderLightingSettings.lighting";

        // 5-Zone Spatial Isolation (≥120m spacing so Baked GI lightmaps NEVER bleed between zones)
        public static readonly Vector3 VigilZoneOrigin  = new Vector3(0f, 0f, 0f);
        public static readonly Vector3 AlgiersZoneOrigin = new Vector3(0f, 0f, 120f);
        public static readonly Vector3 BeachZoneOrigin  = new Vector3(0f, 0f, 280f);
        public static readonly Vector3 CourtZoneOrigin  = new Vector3(0f, 0f, 420f);
        public static readonly Vector3 PrisonZoneOrigin = new Vector3(0f, 0f, 560f);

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

            // Luminous Palette-Derived Trilight Ambient Lighting + Subtle Mediterranean Fog
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.62f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.45f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.64f, 0.82f, 0.96f);
            RenderSettings.fogDensity = 0.0045f;

            // Main Directional Key Light (Mixed so static architecture bakes GI bounce & shadowmask while actors get crisp shadows)
            var lightGo = new GameObject("Sun Key Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.lightmapBakeType = LightmapBakeType.Mixed;
            dirLight.color = new Color(1f, 0.93f, 0.78f);
            dirLight.intensity = 1.42f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            RenderSettings.sun = dirLight;

            // Global Volume wired to persisted 6-component GlobalVolumeProfile
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // Main Camera + CinemachineBrain (renderPostProcessing = true)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 420f;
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

            // Build ALL 5 Spatially Isolated Architectural Stage Zones
            var vigilZone = BuildVigilZone(out Transform vigilSpawn, out Transform nurseAnchor);
            var algiersZone = BuildAlgiersWalkableHubZone(out Transform balconySpawn);
            var beachZone = BuildBeachZone(out Transform beachSpawn);
            var courtZone = BuildCourtroomZone(out Transform courtSpawn, out MarionetteCourtStage marionetteStage, handL, handR);
            var prisonZone = BuildPrisonCellZone(out Transform prisonSpawn, out Transform starSkyAnchor);

            // Guarantee canonical URP materials across all instantiated Blender scene & character FBXs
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

            return $"Built {ScenePath} cleanly (5 spatially isolated zones [z=0/120/280/420/560], GI static flags, LightProbeGroups, rigged 12-bone FP hands, AlgiersScheduleDirector).";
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

            // Keep dynamic actors/player out of baked lightmap occlusion issues during bake by ensuring none are static
            // (already enforced at creation time). Save before baking so Unity knows the scene path for LightingData.asset.
            EditorSceneManager.SaveScene(activeScene, ScenePath);

            Debug.Log("[OutstanderSceneBuilder] Starting Lightmapping.Bake() across all 5 spatially isolated zones...");
            Lightmapping.Clear();
            bool bakeOk = Lightmapping.Bake();

            // Restore initial zone active states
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
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.mixedBakeMode = MixedLightingMode.Shadowmask;
            settings.lightmapResolution = 6f;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 128;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 2;
            settings.ao = true;
            settings.aoMaxDistance = 1.2f;
            settings.aoExponentDirect = 0.55f;
            settings.aoExponentIndirect = 1.0f;
            settings.autoGenerate = false;

            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
            return settings;
        }

        /// <summary>
        /// Builds a temporary sunlit Mediterranean arcade lineup of the core sculpted Blender characters
        /// (matching concept_characters_v2) for visual QA inspection. Does NOT overwrite OutstanderPrototype.unity.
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

            // Toggleable Blender Cigarette (left hand, ONLY active during smoking / balcony contemplation)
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

            // Toggleable Blender Canary Coffee Mug (right hand, active during Vigil coffee offer)
            var mugObj = new GameObject("HeldCoffeeMug");
            mugObj.transform.SetParent(rHandRoot.transform, false);
            mugObj.transform.localPosition = new Vector3(-0.022f, -0.028f, 0.092f);
            mugObj.transform.localRotation = Quaternion.Euler(4f, -24f, 8f);
            mugObj.transform.localScale = Vector3.one * 0.92f;
            InstantiateSceneFbx("Prop_CanaryMug.fbx", "FP_CoffeeMugMesh", mugObj.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true);

            // Toggleable Blender Faceted Revolver (right hand, walnut grip seated snugly in palm web inside curled middle/ring/pinky fingers)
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
        // ZONE 1: MARENGO NURSING HOME VIGIL ROOM (z = 0)
        // =========================================================================
        private static GameObject BuildVigilZone(out Transform playerSpawn, out Transform nurseAnchor)
        {
            var root = new GameObject("Zone_MarengoVigil");
            root.transform.position = VigilZoneOrigin;

            var wallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var coralWainscotMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var warmCeilMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var mosaicFloorMat = OutstanderModelImporter.EnsureVigilMosaicFloorMaterial();
            var vigilBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilShutterBeam", new Color(1.0f, 0.85f, 0.45f, 0.07f), intensity: 0.95f, edgePower: 2.0f);
            var vigilWarmBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilWarmShutterBeam", new Color(1.0f, 0.88f, 0.48f, 0.09f), intensity: 1.05f, edgePower: 1.9f);

            // Solid Floor Collider + FacetedLowPolyLit Mediterranean Turquoise Mosaic Tile Floor
            MarkStatic(CreateFacetedCube("FloorBaseCollider", root.transform, new Vector3(0f, -0.10f, 0f), new Vector3(10.2f, 0.20f, 9.2f), Vector3.zero, warmCeilMat, keepCollider: true));
            var mosaicFloor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mosaicFloor.name = "VigilMosaicFloor";
            mosaicFloor.transform.SetParent(root.transform, false);
            mosaicFloor.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            mosaicFloor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mosaicFloor.transform.localScale = new Vector3(10.0f, 9.0f, 1.0f);
            mosaicFloor.GetComponent<MeshRenderer>().sharedMaterial = mosaicFloorMat;
            SafeDestroy(mosaicFloor.GetComponent<Collider>());
            MarkStatic(mosaicFloor);

            // Room Enclosure: Saffron Plastered Walls + Vaulted Back Wall Alcove + Ceiling Beams
            MarkStatic(CreateFacetedCube("CeilingSlab", root.transform, new Vector3(0f, 4.35f, 0f), new Vector3(10.2f, 0.2f, 9.4f), Vector3.zero, warmCeilMat, keepCollider: false));
            for (int b = -1; b <= 1; b++)
            {
                MarkStatic(CreateFacetedCube($"CeilingBeam_{b}", root.transform, new Vector3(0f, 4.18f, b * 2.6f), new Vector3(10.0f, 0.18f, 0.22f), Vector3.zero, woodMat, keepCollider: false));
            }

            MarkStatic(CreateFacetedCube("WallBack", root.transform, new Vector3(0f, 2.20f, 4.66f), new Vector3(10.2f, 4.45f, 0.25f), Vector3.zero, wallMat, keepCollider: true));
            MarkStatic(InstantiateSceneFbx("Vigil_VaultedBackWall.fbx", "VigilVaultedBackWall", root.transform, new Vector3(0f, 0f, 4.24f), new Vector3(0f, 180f, 0f), Vector3.one));

            MarkStatic(CreateFacetedCube("WallFront", root.transform, new Vector3(0f, 2.15f, -4.5f), new Vector3(10.2f, 4.3f, 0.25f), Vector3.zero, wallMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("WallLeft", root.transform, new Vector3(-5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.4f), Vector3.zero, wallMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("WallRight", root.transform, new Vector3(5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.4f), Vector3.zero, wallMat, keepCollider: true));

            MarkStatic(CreateFacetedCube("WainscotFront", root.transform, new Vector3(0f, 0.58f, -4.35f), new Vector3(9.9f, 1.16f, 0.08f), Vector3.zero, coralWainscotMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("WainscotLeft", root.transform, new Vector3(-4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("WainscotRight", root.transform, new Vector3(4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false));

            MarkStatic(CreateFacetedCube("TrimRailLeft", root.transform, new Vector3(-4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TrimRailRight", root.transform, new Vector3(4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false));

            // Louvered Cobalt Shutter Doors
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_L_Front", root.transform, new Vector3(-4.82f, 0f, -1.05f), new Vector3(0f, 90f, 0f), new Vector3(1.12f, 1.18f, 1.0f)));
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_L_Back", root.transform, new Vector3(-4.82f, 0f, 2.25f), new Vector3(0f, 90f, 0f), new Vector3(1.04f, 1.12f, 1.0f)));
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_R_Front", root.transform, new Vector3(4.82f, 0f, -1.05f), new Vector3(0f, -90f, 0f), new Vector3(1.12f, 1.18f, 1.0f)));
            MarkStatic(InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_R_Back", root.transform, new Vector3(4.82f, 0f, 2.25f), new Vector3(0f, -90f, 0f), new Vector3(1.04f, 1.12f, 1.0f)));

            // Interactive Shutter Trigger Box
            var leftShutterInteract = new GameObject("ShutterAssembly_Left");
            leftShutterInteract.transform.SetParent(root.transform, false);
            leftShutterInteract.transform.localPosition = new Vector3(-4.55f, 1.65f, 0.60f);
            var shutterCol = leftShutterInteract.AddComponent<BoxCollider>();
            shutterCol.size = new Vector3(1.2f, 3.0f, 5.2f);
            shutterCol.isTrigger = true;
            leftShutterInteract.AddComponent<WorldInteractable>().Configure("vigil_shutter", "拨开钴蓝百叶窗");

            // Soft Volumetric Sunlight Beams streaming diagonally from both shutter pairs (fake SunSlatPatch geometry removed!)
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_L_Front", new Vector3(-3.35f, 1.65f, -0.55f), new Vector3(3.1f, 1.55f, 1f), new Vector3(0f, 16f, -34f), vigilWarmBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_L_Back", new Vector3(-3.45f, 1.60f, 2.05f), new Vector3(2.8f, 1.35f, 1f), new Vector3(0f, 12f, -32f), vigilBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_R_Front", new Vector3(3.35f, 1.65f, -0.55f), new Vector3(3.1f, 1.55f, 1f), new Vector3(0f, -16f, 34f), vigilWarmBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_R_Back", new Vector3(3.45f, 1.60f, 2.05f), new Vector3(2.8f, 1.35f, 1f), new Vector3(0f, -12f, 32f), vigilBeamMat);

            // Rebuilt 20-Panel Geodesic Hanging Lantern (canopy at y=4.25, hangs cleanly down to y=3.09m over coffin!)
            MarkStatic(InstantiateSceneFbx("Vigil_GeodesicLamp.fbx", "VigilGeodesicLamp", root.transform, new Vector3(0f, 4.25f, 1.15f), Vector3.zero, Vector3.one));

            // Rebalanced Interior Lights (Mixed shadow-casting pendant + Baked warm/cobalt fills)
            AddPointLight(root.transform, "VigilMainPendantLight", new Vector3(0f, 2.95f, 1.15f), new Color(1.0f, 0.90f, 0.62f), 9.0f, 14f, LightmapBakeType.Mixed, LightShadows.Soft);
            AddPointLight(root.transform, "VigilFrontWarmFill", new Vector3(0.3f, 2.65f, -1.6f), new Color(1.0f, 0.92f, 0.72f), 5.6f, 12f, LightmapBakeType.Baked, LightShadows.None);
            AddPointLight(root.transform, "VigilCobaltShutterFill", new Vector3(-3.6f, 2.35f, 1.1f), new Color(0.45f, 0.74f, 1.0f), 4.0f, 10f, LightmapBakeType.Baked, LightShadows.None);

            // Rebuilt French Hexagonal Amber Coffin on Twin A-Frame Trestles + 4 Prominent Unscrewed Lid Screws (fake CoffinUltramarineShadowPool removed!)
            GameObject coffinGo = InstantiateSceneFbx("Vigil_CoffinAssembly.fbx", "CoffinBody", root.transform, new Vector3(0f, 0f, 1.15f), Vector3.zero, Vector3.one);
            if (coffinGo == null)
            {
                coffinGo = CreateFacetedMesh("CoffinBody", root.transform, new Vector3(0f, 0.66f, 1.15f), Vector3.one, Vector3.zero, OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_AmberCoffin"), FacetedMeshFactory.CreateBeveledCoffinMesh("FrenchHexCoffin"));
            }
            MarkStatic(coffinGo);
            var coffinCol = coffinGo.AddComponent<BoxCollider>();
            coffinCol.center = new Vector3(0f, 0.60f, 0f);
            coffinCol.size = new Vector3(2.14f, 1.20f, 0.92f);
            coffinGo.AddComponent<GazeTarget>().Set("CoffinScrews", "未拧紧的亮银色棺木螺丝");
            coffinGo.AddComponent<WorldInteractable>().Configure("vigil_coffin", "查看棺木与螺丝");

            // Wooden Chairs (static) + Seated Humanoid Actors (dynamic)
            // Place Nurse beside the tapered right end of the coffin (opposite Caretaker) so her pure-red facial bandage (#E60012) is 100% unobstructed in Act 1!
            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Nurse", root.transform, new Vector3(1.38f, 0f, 2.08f), new Vector3(0f, -154f, 0f), Vector3.one));
            var nurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Actor_Nurse", root.transform, new Vector3(1.38f, 0f, 2.08f), -154f, seated: true);
            nurse.AddComponent<GazeTarget>().Set("NurseRedBandage", "护士脸上的正红绷带");
            nurse.AddComponent<WorldInteractable>().Configure("vigil_nurse", "凝视守灵护士");
            nurseAnchor = nurse.transform;

            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Caretaker", root.transform, new Vector3(-1.58f, 0f, 2.18f), new Vector3(0f, 152f, 0f), Vector3.one));
            var caretaker = SculptedActorBuilder.CreateActor(ActorArchetype.Caretaker, "Actor_Caretaker", root.transform, new Vector3(-1.58f, 0f, 2.18f), 152f, seated: true);
            caretaker.AddComponent<GazeTarget>().Set("YellowCoffeeCup", "看门人的亮黄色热咖啡杯");

            GameObject coffeeStool = InstantiateSceneFbx("Vigil_SideTableCoffee.fbx", "VigilCoffeeStool", root.transform, new Vector3(-2.12f, 0f, 1.42f), new Vector3(0f, 22f, 0f), Vector3.one);
            if (coffeeStool == null)
            {
                coffeeStool = new GameObject("VigilCoffeeStool");
                coffeeStool.transform.SetParent(root.transform, false);
                coffeeStool.transform.localPosition = new Vector3(-2.12f, 0f, 1.42f);
            }
            MarkStatic(coffeeStool);
            var stoolCol = coffeeStool.AddComponent<BoxCollider>();
            stoolCol.center = new Vector3(0f, 0.45f, 0f);
            stoolCol.size = new Vector3(0.68f, 0.90f, 0.68f);
            coffeeStool.AddComponent<WorldInteractable>().Configure("vigil_coffee", "看门人的热牛奶咖啡");

            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Perez", root.transform, new Vector3(2.45f, 0f, 1.48f), new Vector3(0f, -128f, 0f), Vector3.one));
            SculptedActorBuilder.CreateActor(ActorArchetype.Perez, "Actor_Perez", root.transform, new Vector3(2.45f, 0f, 1.48f), -128f, seated: true);

            // 4 elderly nursing home friends (mix of Idle_Sit and Mourn_Sob for natural mourning variety!)
            Vector3[] elderPositions =
            {
                new Vector3(-3.82f, 0f, -0.25f),
                new Vector3(-3.82f, 0f, 2.15f),
                new Vector3( 3.82f, 0f, -0.25f),
                new Vector3( 3.82f, 0f, 2.15f)
            };
            float[] elderYaws = { 90f, 102f, -90f, -102f };
            for (int i = 0; i < elderPositions.Length; i++)
            {
                MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", $"Chair_Elder_{i}", root.transform, elderPositions[i], new Vector3(0f, elderYaws[i], 0f), Vector3.one));
                string elderState = (i == 1 || i == 3) ? "Mourn_Sob" : "Idle_Sit";
                SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Actor_Elder_{i}", root.transform, elderPositions[i], elderYaws[i], seated: true, overrideInitialState: elderState);
            }

            // Light Probe Group covering y = 0.2m ~ 2.4m across gameplay & NPC area
            AddLightProbeGroup(root.transform, "VigilLightProbes", new Vector3(0f, 1.30f, 0f), new Vector3(8.4f, 2.2f, 7.6f), 5, 3, 5);

            // Spawn & Audit Camera Anchors (child Transforms so coordinates never drift)
            var spawnGo = CreateAnchor("VigilSpawn", root.transform, new Vector3(0f, 0.06f, -2.75f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(0.0f, 1.92f, -2.90f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(0.08f, 1.08f, 1.85f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 2: WALKABLE SUNLIT MEDITERRANEAN ALGIERS STREET HUB (z = 120)
        // All internal local Z coordinates centered around 0 (shifted -105 from v6)
        // =========================================================================
        private static GameObject BuildAlgiersWalkableHubZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_AlgiersBalcony");
            root.transform.position = AlgiersZoneOrigin;

            var terracottaDarkMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var saffronMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var warmPlasterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var ochreMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var cobaltShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CobaltShutter");
            var turqShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseShutter");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ironMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WroughtIron");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            var emberMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Accent_NurseRed");
            var brassMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_BrassGold");

            // 1. Walkable Unobstructed Sunlit Plaza Ground Plane (~32m x 26m centered at local (0, 0, 0))
            MarkStatic(CreateFacetedCube("PlazaGroundCollider", root.transform, new Vector3(0f, -0.10f, 0.0f), new Vector3(32f, 0.20f, 26f), Vector3.zero, warmPlasterMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CenterAvenueBand", root.transform, new Vector3(0f, 0.005f, 0.5f), new Vector3(7.4f, 0.015f, 22.0f), Vector3.zero, ochreMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("SidewalkLeft", root.transform, new Vector3(-9.2f, 0.015f, 0.0f), new Vector3(7.6f, 0.03f, 22.5f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("SidewalkRight", root.transform, new Vector3(9.2f, 0.015f, 0.0f), new Vector3(7.6f, 0.03f, 22.5f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("HarborPromenadeStrip", root.transform, new Vector3(0f, 0.02f, 10.6f), new Vector3(28f, 0.04f, 3.2f), Vector3.zero, creamMat, keepCollider: false));

            // Dual Algiers Tram Tracks along left-center avenue
            MarkStatic(CreateFacetedCube("TramTrack_L", root.transform, new Vector3(-3.3f, 0.016f, 1.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TramTrack_R", root.transform, new Vector3(-1.9f, 0.016f, 1.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false));

            // 2. South Mediterranean Apartment Facades + Overhanging 2nd-Floor Iron Balcony + Entry Steps
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_L", root.transform, new Vector3(-9.24f, 0f, -12.2f), Vector3.zero, Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_C", root.transform, new Vector3(0.00f, 0f, -12.2f), Vector3.zero, Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_R", root.transform, new Vector3(9.24f, 0f, -12.2f), Vector3.zero, Vector3.one));
            AddInvisibleBoxCollider(root.transform, "SouthWallCollider", new Vector3(0f, 4.6f, -11.6f), new Vector3(29f, 9.2f, 2.2f));
            MarkStatic(InstantiateSceneFbx("Algiers_OverhangingBalcony.fbx", "MeursaultOverhangingBalcony", root.transform, new Vector3(-1.5f, 4.35f, -10.65f), Vector3.zero, Vector3.one));
            // White stone apartment entry steps (Ending 3D reunion landmark)
            MarkStatic(CreateFacetedCube("ApartmentWhiteStep_1", root.transform, new Vector3(-1.5f, 0.08f, -9.8f), new Vector3(3.8f, 0.16f, 1.2f), Vector3.zero, creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("ApartmentWhiteStep_2", root.transform, new Vector3(-1.5f, 0.18f, -10.3f), new Vector3(3.4f, 0.16f, 0.65f), Vector3.zero, creamMat, keepCollider: false));

            // 3. West Old Town Continuous Arched Canyon Row (Salamano apartment side)
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_S", root.transform, new Vector3(-13.0f, 0f, -7.4f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_M", root.transform, new Vector3(-13.0f, 0f, 1.84f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_N", root.transform, new Vector3(-13.0f, 0f, 11.08f), new Vector3(0f, 90f, 0f), Vector3.one));
            AddInvisibleBoxCollider(root.transform, "WestWallCollider", new Vector3(-11.8f, 4.6f, 1.0f), new Vector3(2.0f, 9.2f, 28f));

            // 4. East Café Céleste & Raymond Billiard Bar Continuous Arched Canyon Row
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_S", root.transform, new Vector3(13.0f, 0f, -7.4f), new Vector3(0f, -90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_M", root.transform, new Vector3(13.0f, 0f, 1.84f), new Vector3(0f, -90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_N", root.transform, new Vector3(13.0f, 0f, 11.08f), new Vector3(0f, -90f, 0f), Vector3.one));
            AddInvisibleBoxCollider(root.transform, "EastWallCollider", new Vector3(11.8f, 4.6f, 1.0f), new Vector3(2.0f, 9.2f, 28f));

            // Overhead Tramway Catenary Arches (contact wire at exact y=3.850m over x=-2.60, spanning z∈[-5.8, +10.8])
            MarkStatic(InstantiateSceneFbx("Algiers_CatenaryArch.fbx", "AlgiersCatenaryArch_S", root.transform, new Vector3(0f, 0f, -1.5f), Vector3.zero, Vector3.one));
            MarkStatic(InstantiateSceneFbx("Algiers_CatenaryArch.fbx", "AlgiersCatenaryArch_N", root.transform, new Vector3(0f, 0f, 6.5f), Vector3.zero, Vector3.one));

            // Fluted Wrought-Iron & Brass Mediterranean Street Lamps + Toggleable Dusk/Night Point Lights
            var lampSpecs = new (string name, Vector3 pos, float yaw, Vector3 lightOffset)[]
            {
                ("W1", new Vector3(-6.35f, 0f, -6.2f),  90f, new Vector3( 0.64f, 3.85f, 0f)),
                ("W2", new Vector3(-6.35f, 0f,  2.2f),  90f, new Vector3( 0.64f, 3.85f, 0f)),
                ("W3", new Vector3(-6.35f, 0f,  9.6f),  90f, new Vector3( 0.64f, 3.85f, 0f)),
                ("E1", new Vector3( 6.35f, 0f, -3.2f), -90f, new Vector3(-0.64f, 3.85f, 0f)),
                ("E2", new Vector3( 6.35f, 0f,  3.0f), -90f, new Vector3(-0.64f, 3.85f, 0f)),
                ("E3", new Vector3( 6.35f, 0f,  9.6f), -90f, new Vector3(-0.64f, 3.85f, 0f)),
            };
            for (int i = 0; i < lampSpecs.Length; i++)
            {
                var ls = lampSpecs[i];
                MarkStatic(InstantiateSceneFbx("Algiers_StreetLamp.fbx", $"AlgiersStreetLamp_{ls.name}", root.transform, ls.pos, new Vector3(0f, ls.yaw, 0f), Vector3.one));
                var lampLight = AddPointLight(root.transform, $"StreetLampLight_{ls.name}", ls.pos + ls.lightOffset, new Color(1.0f, 0.78f, 0.42f), 5.5f, 9.5f, LightmapBakeType.Realtime, LightShadows.None);
                lampLight.enabled = false; // Enabled automatically at Dusk / Night by AlgiersScheduleDirector
            }

            // Café Céleste Striped Cobalt Awning, Signboard, Menu Board & Dusk Warm Interior Glow
            MarkStatic(CreateFacetedCube("CafeCelesteAwningBase", root.transform, new Vector3(10.25f, 3.25f, 2.8f), new Vector3(2.4f, 0.14f, 8.2f), new Vector3(0f, 0f, 18f), cobaltShutterMat, keepCollider: false));
            for (int st = 0; st < 5; st++)
            {
                MarkStatic(CreateFacetedCube($"CafeAwningStripe_{st}", root.transform, new Vector3(10.23f, 3.32f, -0.5f + st * 1.65f), new Vector3(2.42f, 0.08f, 0.80f), new Vector3(0f, 0f, 18f), creamMat, keepCollider: false));
            }
            MarkStatic(CreateFacetedCube("CafeSignBoard", root.transform, new Vector3(11.35f, 3.98f, 2.8f), new Vector3(0.16f, 0.62f, 4.2f), Vector3.zero, cobaltShutterMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CafeMenuEasel", root.transform, new Vector3(9.85f, 0.65f, -0.75f), new Vector3(0.08f, 1.15f, 0.62f), new Vector3(0f, -18f, 8f), woodMat, keepCollider: false));
            var celesteGlow = AddPointLight(root.transform, "CafeCelesteWarmLight", new Vector3(9.4f, 2.65f, 2.2f), new Color(1.0f, 0.76f, 0.36f), 6.0f, 9.5f, LightmapBakeType.Realtime, LightShadows.None);
            celesteGlow.enabled = false;

            // Raymond's Billiard Bar Awning & Brass Sign Landmark on Southeast Arcade (near x=+7.5, z=-6.0)
            MarkStatic(CreateFacetedCube("RaymondBarAwning", root.transform, new Vector3(10.35f, 3.18f, -6.2f), new Vector3(2.1f, 0.14f, 4.6f), new Vector3(0f, 0f, 16f), terracottaDarkMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("RaymondBarSign", root.transform, new Vector3(11.35f, 3.86f, -6.2f), new Vector3(0.16f, 0.50f, 2.8f), Vector3.zero, brassMat, keepCollider: false));

            // West Townhouse Awning + Salamano Stairwell Porch Light (Day 11 Night beacon)
            MarkStatic(CreateFacetedCube("WestTownhouseAwningBase", root.transform, new Vector3(-10.25f, 3.25f, 1.8f), new Vector3(2.3f, 0.14f, 7.6f), new Vector3(0f, 0f, -18f), turqShutterMat, keepCollider: false));
            for (int st = 0; st < 5; st++)
            {
                MarkStatic(CreateFacetedCube($"WestAwningStripe_{st}", root.transform, new Vector3(-10.23f, 3.32f, -1.2f + st * 1.50f), new Vector3(2.32f, 0.08f, 0.72f), new Vector3(0f, 0f, -18f), creamMat, keepCollider: false));
            }
            var porchLight = AddPointLight(root.transform, "SalamanoPorchLight", new Vector3(-9.5f, 2.55f, -3.0f), new Color(1.0f, 0.74f, 0.32f), 5.8f, 8.5f, LightmapBakeType.Realtime, LightShadows.None);
            porchLight.enabled = false;

            // 5. PHASE 2B FIX: Move ShippingOfficePortico from center street to NORTHEAST SIDE ARCADE (x=+7.6, z=+8.8)
            // opening the entire central avenue vista directly to the turquoise Mediterranean Sea & 3 sailboats!
            var shippingRoot = new GameObject("ShippingOfficeCorner");
            shippingRoot.transform.SetParent(root.transform, false);
            shippingRoot.transform.localPosition = new Vector3(7.6f, 0f, 8.8f);
            shippingRoot.transform.localRotation = Quaternion.Euler(0f, -65f, 0f);
            Mesh porticoArch = FacetedMeshFactory.CreateArchFrameMesh("ShippingPorticoArch", 3.4f, 3.6f, 0.50f, 0.32f);
            MarkStatic(CreateFacetedMesh("ShippingOfficePortico", shippingRoot.transform, Vector3.zero, Vector3.one, Vector3.zero, creamMat, porticoArch));
            MarkStatic(CreateFacetedCube("ShippingOfficeBackWall", shippingRoot.transform, new Vector3(0f, 1.9f, 0.95f), new Vector3(3.7f, 3.8f, 0.40f), Vector3.zero, terracottaDarkMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("ShippingOfficeRoof", shippingRoot.transform, new Vector3(0f, 3.85f, 0.45f), new Vector3(4.0f, 0.28f, 1.6f), Vector3.zero, saffronMat, keepCollider: false));

            // Continuous waterfront balustrade along harbor edge (local z = 12.0)
            MarkStatic(CreateFacetedCube("HarborSeawallLeft", root.transform, new Vector3(-8.5f, 0.52f, 12.0f), new Vector3(11.5f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("HarborSeawallCenter", root.transform, new Vector3(0.5f, 0.52f, 12.0f), new Vector3(7.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("HarborSeawallRight", root.transform, new Vector3(9.2f, 0.52f, 12.0f), new Vector3(11.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true));

            // Open Mediterranean Harbor Water + Deep Cobalt Horizon + 3 Sculpted Sailboats clearly visible down center avenue!
            MarkStatic(InstantiateSceneFbx("Beach_OceanWaves.fbx", "AlgiersHarborWater", root.transform, new Vector3(0f, -0.45f, 29.0f), new Vector3(0f, 90f, 0f), new Vector3(1.30f, 0.55f, 1.85f)));
            MarkStatic(CreateFacetedCube("AlgiersDeepSeaHorizon", root.transform, new Vector3(0f, -0.75f, 75f), new Vector3(180f, 0.2f, 70f), Vector3.zero, deepSeaMat, keepCollider: false));

            Vector3[] boatPos = { new Vector3(-6.2f, -0.30f, 22f), new Vector3(3.8f, -0.30f, 28f), new Vector3(-0.8f, -0.30f, 36f) };
            for (int b = 0; b < boatPos.Length; b++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_Sailboat.fbx", $"HarborSailboat_{b}", root.transform, boatPos[b], new Vector3(0f, 25f + b * 35f, 0f), Vector3.one));
            }

            // 6. Vintage 1940s Algiers Streetcar (pantograph meets CatenaryArch wire at y=3.850m) + StreetcarPatrol (dynamic - NEVER static!)
            GameObject tram = InstantiateSceneFbx("Algiers_Streetcar.fbx", "AlgiersStreetcar", root.transform, new Vector3(-2.6f, 0f, 5.5f), Vector3.zero, Vector3.one);
            if (tram != null)
            {
                var tramCol = tram.AddComponent<BoxCollider>();
                tramCol.center = new Vector3(0f, 1.45f, 0f);
                tramCol.size = new Vector3(2.20f, 2.90f, 5.85f);
                var patrol = tram.AddComponent<StreetcarPatrol>();
                patrol.Configure(-2.2f, 6.4f, 1.45f, 5.2f);
            }

            // 7. Mediterranean Date Palms framing plaza canyon
            Vector3[] palmPositions =
            {
                new Vector3(-9.55f, 0f,  0.8f),
                new Vector3(-9.55f, 0f,  8.8f),
                new Vector3( 9.55f, 0f, -3.4f),
                new Vector3( 9.55f, 0f,  8.8f)
            };
            float[] palmScales = { 1.00f, 1.12f, 0.96f, 1.08f };
            for (int p = 0; p < palmPositions.Length; p++)
            {
                MarkStatic(InstantiateSceneFbx("Algiers_PalmTree.fbx", $"AlgiersPalm_{p}", root.transform, palmPositions[p], new Vector3(0f, p * 42f, 0f), Vector3.one * palmScales[p]));
            }

            // 8. ALL 7 WALKABLE P5-STYLE EVENT LANDMARKS + OVERHEAD 3D DIAMOND MARKERS
            Mesh p5DiamondMesh = FacetedMeshFactory.CreateFacetedDiamondMesh("P5DiamondMarker", 0.16f, 0.38f);

            // (1) event_marie at (-7.5, 0, 4.5)
            var marie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Street_Marie", root.transform, new Vector3(-7.5f, 0f, 4.5f), 140f);
            marie.AddComponent<GazeTarget>().Set("MarieStreet", "海滨栈道上穿红橙条纹裙的玛丽");
            marie.AddComponent<WorldInteractable>().Configure("event_marie", "玛丽 · 海滨栈道");
            AddP5EventMarker(root.transform, "event_marie", new Vector3(-7.5f, 2.45f, 4.5f), Palette.MarieStripeOrange, p5DiamondMesh);

            // (2) event_celeste at (7.2, 0, 0.5)
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "CelesteBistroSet", root.transform, new Vector3(8.55f, 0f, 0.5f), new Vector3(0f, 155f, 0f), Vector3.one));
            var celeste = SculptedActorBuilder.CreateActor(ActorArchetype.Celeste, "Street_Celeste", root.transform, new Vector3(7.2f, 0f, 0.5f), -95f);
            celeste.AddComponent<WorldInteractable>().Configure("event_celeste", "塞莱斯特 · 餐馆露台");
            AddP5EventMarker(root.transform, "event_celeste", new Vector3(7.2f, 2.45f, 0.5f), Palette.SunGold, p5DiamondMesh);

            // (3) PHASE 2B FIX: Delete duplicate RobotCafeChair; align Street_RobotWoman directly onto Algiers_BistroSet's built-in chair (local offset (0.744, 0, -0.12))!
            Vector3 robotBistroPos = new Vector3(8.65f, 0f, 4.85f);
            float robotBistroYaw = -105f;
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "RobotCafeTable", root.transform, robotBistroPos, new Vector3(0f, robotBistroYaw, 0f), Vector3.one));
            Vector3 robotChairSeatPos = robotBistroPos + Quaternion.Euler(0f, robotBistroYaw, 0f) * new Vector3(0.744f, 0f, -0.12f);
            var robot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Street_RobotWoman", root.transform, robotChairSeatPos, robotBistroYaw, seated: true);
            robot.AddComponent<GazeTarget>().Set("RobotWomanHat", "戴柠檬黄礼帽的自动人偶女人");
            robot.AddComponent<WorldInteractable>().Configure("event_robot", "自动人偶女人 · 餐馆角落");
            AddP5EventMarker(root.transform, "event_robot", robotChairSeatPos + Vector3.up * 2.45f, Palette.AccentCanary, p5DiamondMesh);

            // (4) event_salamano at (-8.5, 0, -3.0) with dog on RIGHT side + yellow dynamic leash
            var salamano = SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Street_Salamano", root.transform, new Vector3(-8.5f, 0f, -3.0f), 78f);
            salamano.AddComponent<WorldInteractable>().Configure("event_salamano", "老萨拉马诺与狗 · 老城拱巷");
            AddP5EventMarker(root.transform, "event_salamano", new Vector3(-8.5f, 2.45f, -3.0f), Palette.AccentCanary, p5DiamondMesh);

            // (5) event_raymond at (6.2, 0, -6.0)
            var raymond = SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Street_Raymond", root.transform, new Vector3(6.2f, 0f, -6.0f), -42f);
            raymond.AddComponent<WorldInteractable>().Configure("event_raymond", "雷蒙 · 公寓楼梯口");
            AddP5EventMarker(root.transform, "event_raymond", new Vector3(6.2f, 2.45f, -6.0f), Palette.RaymondTieCobalt, p5DiamondMesh);

            // (6) event_boss relocated to Northeast Shipping Office Portico (x=+6.5, z=+7.6)
            var boss = SculptedActorBuilder.CreateActor(ActorArchetype.Boss, "Street_Boss", root.transform, new Vector3(6.5f, 0f, 7.6f), -135f);
            boss.AddComponent<WorldInteractable>().Configure("event_boss", "货运行老板 · 港口办事处");
            AddP5EventMarker(root.transform, "event_boss", new Vector3(6.5f, 2.45f, 7.6f), Palette.CoralTerracotta, p5DiamondMesh);

            // (7) event_balcony at (-1.8, 0, -6.8)
            var balconySpot = new GameObject("Spot_BalconyChair");
            balconySpot.transform.SetParent(root.transform, false);
            balconySpot.transform.localPosition = new Vector3(-1.8f, 0f, -6.8f);
            MarkStatic(InstantiateSceneFbx("Algiers_BistroSet.fbx", "SolitudeBistroSet", balconySpot.transform, Vector3.zero, new Vector3(0f, 200f, 0f), Vector3.one));
            MarkStatic(CreateFacetedCube("JuneCalendarLedger", balconySpot.transform, new Vector3(-0.12f, 0.78f, 0.08f), new Vector3(0.24f, 0.025f, 0.30f), new Vector3(0f, -14f, 0f), creamMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("TableCigPack", balconySpot.transform, new Vector3(0.16f, 0.785f, 0.14f), new Vector3(0.08f, 0.026f, 0.11f), new Vector3(0f, 22f, 0f), emberMat, keepCollider: false));
            var spotCol = balconySpot.AddComponent<BoxCollider>();
            spotCol.center = new Vector3(0f, 0.65f, 0f);
            spotCol.size = new Vector3(1.55f, 1.30f, 1.25f);
            spotCol.isTrigger = true;
            balconySpot.AddComponent<WorldInteractable>().Configure("event_balcony", "公寓露台椅 · 抽烟独思");
            AddP5EventMarker(root.transform, "event_balcony", new Vector3(-1.8f, 2.45f, -6.8f), Palette.BladeFlareWhite, p5DiamondMesh);

            // Light Probe Group covering entire walkable Algiers plaza (y = 0.2m ~ 2.4m)
            AddLightProbeGroup(root.transform, "AlgiersLightProbes", new Vector3(0f, 1.30f, 0.5f), new Vector3(21f, 2.2f, 21f), 6, 3, 6);

            // Spawn & Audit Camera Anchors
            var spawnGo = CreateAnchor("BalconySpawn", root.transform, new Vector3(0f, 0.10f, -4.5f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(0.0f, 2.20f, -7.0f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(0.0f, 1.45f, 6.5f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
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
        // ZONE 3: 42°C BLINDING BEACH CLIMAX (z = 280)
        // =========================================================================
        private static GameObject BuildBeachZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_BlindingBeach");
            root.transform.position = BeachZoneOrigin;

            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var seaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseSea");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            var pebbleMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var ochreRockMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var sunDiscMat = Palette.GetSignatureAccentMaterial("BlazingBeachSun", Palette.SunShaftGold, 2.2f);

            // Undulating Faceted Golden Sand Dunes with MeshCollider
            Mesh duneMesh = FacetedMeshFactory.CreateFacetedTerrainDune("BlindingSandDunes", 22, 24, 42f, 44f, 0.52f);
            var sandGo = CreateFacetedMesh("SandDunes", root.transform, new Vector3(0f, 0f, 10f), Vector3.one, Vector3.zero, sandMat, duneMesh);
            sandGo.AddComponent<MeshCollider>().sharedMesh = duneMesh;
            MarkStatic(sandGo);

            // Sculpted Blender Plunging Shoreline Ocean Waves (clean foam waterline cutting cleanly through sand dunes with zero Z-clipping!)
            MarkStatic(InstantiateSceneFbx("Beach_OceanWaves.fbx", "BeachOceanWaves", root.transform, new Vector3(-15.5f, -0.18f, 12.0f), Vector3.zero, new Vector3(1.05f, 1.15f, 1.25f)));
            MarkStatic(CreateFacetedCube("SeaCobaltOuter", root.transform, new Vector3(-48f, -0.20f, 14f), new Vector3(44f, 0.25f, 70f), Vector3.zero, deepSeaMat, keepCollider: false));

            // Stepped Terracotta & Ochre Mediterranean Headland Cliffs
            MarkStatic(InstantiateSceneFbx("Beach_CoastalCliff.fbx", "CoastalCliff_Primary", root.transform, new Vector3(7.1f, -0.25f, 13.6f), new Vector3(0f, 14f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Beach_CoastalCliff.fbx", "CoastalCliff_Headland", root.transform, new Vector3(11.4f, -0.35f, 23.8f), new Vector3(0f, -24f, 0f), new Vector3(1.18f, 1.15f, 1.15f)));

            // Blazing Low-Poly Sun Disc high above horizon
            Mesh sunDiscMesh = FacetedMeshFactory.CreateTaperedPrism("BlazingSunDisc", 10, 4.2f, 4.2f, 4.2f, 4.2f, 0.35f);
            CreateFacetedMesh("BlazingSunDisc", root.transform, new Vector3(-6f, 24f, 42f), Vector3.one, new Vector3(72f, -12f, 0f), sunDiscMat, sunDiscMesh);

            // PHASE 2B FIX: Shallow Recessed Freshwater Spring Basin ringed by low faceted pebbles (raised cleanly above local dune crest!)
            var springRoot = new GameObject("BeachSpringPool");
            springRoot.transform.SetParent(root.transform, false);
            springRoot.transform.localPosition = new Vector3(1.85f, 0.14f, 9.35f);

            Mesh basinWaterMesh = FacetedMeshFactory.CreateTaperedPrism("FreshwaterSpringBasin", 10, 1.48f, 1.18f, 1.38f, 1.10f, 0.06f);
            MarkStatic(CreateFacetedMesh("SpringWaterSurface", springRoot.transform, new Vector3(0f, 0.03f, 0f), Vector3.one, Vector3.zero, seaMat, basinWaterMesh));

            // 10 low faceted coastal pebbles framing the shallow spring basin
            for (int p = 0; p < 10; p++)
            {
                float a = (p / 10f) * Mathf.PI * 2f + 0.18f;
                float rx = 1.45f + (p % 3) * 0.10f;
                float rz = 1.18f + ((p + 1) % 3) * 0.09f;
                Vector3 pPos = new Vector3(Mathf.Cos(a) * rx, 0.02f, Mathf.Sin(a) * rz);
                Mesh rockMesh = FacetedMeshFactory.CreateFacetedRockMesh($"SpringPebble_{p}", 31 + p * 7, 0.26f + (p % 3) * 0.08f, 0.11f + (p % 2) * 0.05f, 0.22f + ((p + 2) % 3) * 0.07f);
                MarkStatic(CreateFacetedMesh($"SpringPebble_{p}", springRoot.transform, pPos, Vector3.one, new Vector3(0f, p * 37f, 0f), (p % 2 == 0) ? pebbleMat : ochreRockMat, rockMesh));
            }

            var springCol = springRoot.AddComponent<BoxCollider>();
            springCol.center = new Vector3(-0.3f, 1.0f, -0.4f);
            springCol.size = new Vector3(3.4f, 2.2f, 3.4f);
            springCol.isTrigger = true;
            springRoot.AddComponent<WorldInteractable>().Configure("beach_spring", "走向阴影下的泉水与人影");

            // Musa standing at the shaded edge of the spring basin — BladeStarburst is now mounted cleanly on Prop_MusaKnife's blade tip inside Socket_MusaKnife!
            var musa = SculptedActorBuilder.CreateActor(ActorArchetype.MusaArab, "Beach_Musa", root.transform, new Vector3(1.25f, 0.02f, 8.20f), 192f);
            musa.AddComponent<GazeTarget>().Set("MusaBladeGlint", "刺穿视野的刀刃白金反光");

            // Light Probe Group across beach walking lane & spring confrontation area
            AddLightProbeGroup(root.transform, "BeachLightProbes", new Vector3(0.5f, 1.30f, 5.5f), new Vector3(10f, 2.2f, 14f), 4, 3, 5);

            var spawnGo = CreateAnchor("BeachSpawn", root.transform, new Vector3(0f, 0.14f, 0f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(-0.2f, 1.65f, 4.0f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(1.25f, 1.10f, 8.5f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 4: MONUMENTAL FRENCH COLONIAL MARIONETTE COURTROOM (z = 420)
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
            var coralWallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var floorMat = Palette.GetFacetedWorldMaterial("CourtCobaltFloor", Palette.CourtFloorUltramarine, Palette.CellNightBlue, outlineWidth: 0f);
            var runnerMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ceilMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseTile");
            var courtSunbeamMat = Palette.CreateVolumetricSunbeamMaterial("CourtroomGoldenSunbeam", new Color(1.0f, 0.80f, 0.30f, 0.16f), intensity: 1.0f, edgePower: 1.95f);

            // Monumental Hall Shell
            MarkStatic(CreateFacetedCube("CourtFloor", root.transform, new Vector3(0f, -0.10f, 4.5f), new Vector3(15.2f, 0.20f, 17.2f), Vector3.zero, floorMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtAisleRunner", root.transform, new Vector3(0f, 0.01f, 4.8f), new Vector3(2.8f, 0.02f, 11.5f), Vector3.zero, runnerMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CourtCeilingBacking", root.transform, new Vector3(0f, 5.72f, 4.5f), new Vector3(15.2f, 0.20f, 17.2f), Vector3.zero, ceilMat, keepCollider: false));

            // Coffered Turquoise-and-Mahogany Ceiling Grid (static)
            float[] tileXs = { -4.80f, -1.60f, 1.60f, 4.80f };
            float[] tileZs = { -1.20f, 2.00f, 5.20f, 8.40f, 11.60f };
            for (int ix = 0; ix < tileXs.Length; ix++)
            {
                for (int iz = 0; iz < tileZs.Length; iz++)
                {
                    MarkStatic(InstantiateSceneFbx(
                        "Court_CofferedCeilingTile.fbx",
                        $"CofferedTile_{ix}_{iz}",
                        root.transform,
                        new Vector3(tileXs[ix], 5.62f, tileZs[iz]),
                        Vector3.zero,
                        Vector3.one));
                }
            }

            // 3 Vintage 4-Blade Colonial Ceiling Fans with CeilingFanSpinner (dynamic - NEVER static!)
            var fanPositions = new (string name, Vector3 pos, float yaw, float speed)[]
            {
                ("CourtCeilingFan_L", new Vector3(-3.2f, 5.38f, 4.2f), 18f, 48f),
                ("CourtCeilingFan_R", new Vector3( 3.2f, 5.38f, 4.2f), 46f, -54f),
                ("CourtCeilingFan_C", new Vector3( 0.0f, 5.38f, 8.4f), 32f, 52f)
            };
            for (int f = 0; f < fanPositions.Length; f++)
            {
                var fp = fanPositions[f];
                GameObject fanGo = InstantiateSceneFbx("Court_CeilingFan.fbx", fp.name, root.transform, fp.pos, new Vector3(0f, fp.yaw, 0f), Vector3.one);
                if (fanGo != null)
                {
                    fanGo.AddComponent<CeilingFanSpinner>().Configure(fp.speed);
                }
            }

            MarkStatic(CreateFacetedCube("CourtFrontWall", root.transform, new Vector3(0f, 2.8f, 12.85f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, coralWallMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtBackWall", root.transform, new Vector3(0f, 2.8f, -3.8f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, saffronWallMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtLeftWall", root.transform, new Vector3(-7.42f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, coralWallMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CourtRightWall", root.transform, new Vector3(7.42f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, coralWallMat, keepCollider: true));

            // PHASE 2B FIX: Replace rectangular CourtFrontPanel with procedural arched mesh fitting cleanly inside CourtFrontArchFrame (zero protruding corners!)
            Mesh backArchFrame = FacetedMeshFactory.CreateArchFrameMesh("CourtBackWallArchFrame", 4.4f, 3.6f, 0.28f, 0.22f);
            MarkStatic(CreateFacetedMesh("CourtFrontArchFrame", root.transform, new Vector3(0f, 1.45f, 12.50f), Vector3.one, Vector3.zero, woodMat, backArchFrame));
            Mesh backArchPanel = FacetedMeshFactory.CreateArchPanelMesh("CourtBackWallArchPanel", 4.00f, 3.40f, 0.08f);
            MarkStatic(CreateFacetedMesh("CourtFrontPanel", root.transform, new Vector3(0f, 1.45f, 12.60f), Vector3.one, Vector3.zero, saffronWallMat, backArchPanel));
            MarkStatic(CreateFacetedCube("CourtWainscotFrontCenter", root.transform, new Vector3(0f, 0.72f, 12.56f), new Vector3(4.8f, 1.44f, 0.12f), Vector3.zero, woodMat, keepCollider: false));

            // Pilaster Wall Bays
            MarkStatic(InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtFrontPilasterBay_L", root.transform, new Vector3(-4.72f, 0f, 12.52f), new Vector3(0f, 180f, 0f), new Vector3(1.06f, 1.0f, 1.0f)));
            MarkStatic(InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtFrontPilasterBay_R", root.transform, new Vector3( 4.72f, 0f, 12.52f), new Vector3(0f, 180f, 0f), new Vector3(1.06f, 1.0f, 1.0f)));

            float[] rightBayZs = { -1.52f, 2.52f, 6.56f, 10.60f };
            for (int rb = 0; rb < rightBayZs.Length; rb++)
            {
                MarkStatic(InstantiateSceneFbx("Court_PilasterWallBay.fbx", $"CourtRightPilasterBay_{rb}", root.transform, new Vector3(7.16f, 0f, rightBayZs[rb]), new Vector3(0f, -90f, 0f), new Vector3(0.965f, 1.0f, 1.0f)));
            }

            MarkStatic(InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtLeftPilasterBay_Rear", root.transform, new Vector3(-7.16f, 0f, -1.55f), new Vector3(0f, 90f, 0f), new Vector3(0.96f, 1.0f, 1.0f)));
            MarkStatic(CreateFacetedCube("CourtWainscotLeft", root.transform, new Vector3(-7.22f, 0.72f, 6.6f), new Vector3(0.12f, 1.44f, 12.2f), Vector3.zero, woodMat, keepCollider: false));
            float[] leftPierZs = { 0.62f, 4.20f, 7.80f, 11.42f };
            for (int lp = 0; lp < leftPierZs.Length; lp++)
            {
                MarkStatic(CreateFacetedCube($"CourtLeftPilasterPier_{lp}", root.transform, new Vector3(-7.14f, 2.70f, leftPierZs[lp]), new Vector3(0.28f, 5.40f, 0.42f), Vector3.zero, saffronWallMat, keepCollider: false));
                MarkStatic(CreateFacetedCube($"CourtLeftPilasterCap_{lp}", root.transform, new Vector3(-7.08f, 5.26f, leftPierZs[lp]), new Vector3(0.38f, 0.24f, 0.54f), Vector3.zero, saffronWallMat, keepCollider: false));
            }

            // 3 Tall Windows + Soft Volumetric Sunbeams (fake FloorSunBeamPatch_* cubes removed!)
            var courtDaySunbeamsRoot = new GameObject("CourtNormalDaySunbeams");
            courtDaySunbeamsRoot.transform.SetParent(root.transform, false);
            for (int w = 0; w < 3; w++)
            {
                float wz = 2.4f + w * 3.6f;
                MarkStatic(InstantiateSceneFbx("Court_TallWindowUnit.fbx", $"CourtTallWindow_{w}", root.transform, new Vector3(-7.18f, 1.45f, wz), new Vector3(0f, 90f, 0f), Vector3.one));

                BuildVolumetricBeamQuad(
                    courtDaySunbeamsRoot.transform,
                    $"CourtGoldenSunbeamA_{w}",
                    new Vector3(-4.2f, 2.55f, wz + 0.55f),
                    new Vector3(6.8f, 2.35f, 1f),
                    new Vector3(8f, 10f, -34f),
                    courtSunbeamMat);
                BuildVolumetricBeamQuad(
                    courtDaySunbeamsRoot.transform,
                    $"CourtGoldenSunbeamB_{w}",
                    new Vector3(-4.2f, 2.55f, wz + 0.55f),
                    new Vector3(6.8f, 2.10f, 1f),
                    new Vector3(-18f, 10f, -34f),
                    courtSunbeamMat);
            }

            // Rebalanced Baked Interior PointLights (warm golden Mediterranean judicial warmth, never blown out!)
            AddPointLight(root.transform, "CourtCenterStageLight", new Vector3(0.6f, 4.45f, 4.6f), new Color(1.0f, 0.88f, 0.56f), 8.2f, 17f, LightmapBakeType.Baked, LightShadows.None);
            AddPointLight(root.transform, "CourtJudgeDaisLight", new Vector3(0f, 4.55f, 9.6f), new Color(1.0f, 0.87f, 0.54f), 7.6f, 15f, LightmapBakeType.Baked, LightShadows.None);
            AddPointLight(root.transform, "CourtGalleryFillLight", new Vector3(-4.2f, 4.05f, 5.6f), new Color(1.0f, 0.90f, 0.64f), 6.2f, 14f, LightmapBakeType.Baked, LightShadows.None);
            AddPointLight(root.transform, "CourtJuryBoxFillLight", new Vector3(4.6f, 4.05f, 6.2f), new Color(1.0f, 0.88f, 0.62f), 6.2f, 14f, LightmapBakeType.Baked, LightShadows.None);

            // Heavy Mahogany Defendant Dock framing the player
            GameObject dockGo = InstantiateSceneFbx("Court_DefendantDock.fbx", "DefendantDock", root.transform, new Vector3(0f, 0f, 0.15f), Vector3.zero, Vector3.one);
            if (dockGo == null)
            {
                dockGo = new GameObject("DefendantDock");
                dockGo.transform.SetParent(root.transform, false);
                dockGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            }
            MarkStatic(dockGo);
            AddInvisibleBoxCollider(dockGo.transform, "DockFrontSolid", new Vector3(0f, 0.58f, 0.82f), new Vector3(2.6f, 1.16f, 0.16f));
            AddInvisibleBoxCollider(dockGo.transform, "DockLeftSolid", new Vector3(-1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));
            AddInvisibleBoxCollider(dockGo.transform, "DockRightSolid", new Vector3(1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));
            var dockCol = dockGo.AddComponent<BoxCollider>();
            dockCol.center = new Vector3(0f, 0.95f, 0.80f);
            dockCol.size = new Vector3(2.5f, 0.85f, 0.55f);
            dockCol.isTrigger = true;
            dockGo.AddComponent<WorldInteractable>().Configure("court_dock", "握紧木质被告栏");

            // Monumental Paneled Mahogany Judge Dais + Prop_JudgeToque resting cleanly on bench desktop (y=1.55m)!
            GameObject judgeBench = InstantiateSceneFbx("Court_JudgeBench.fbx", "JudgeBenchDais", root.transform, new Vector3(0f, 0f, 9.55f), new Vector3(0f, 180f, 0f), Vector3.one);
            MarkStatic(judgeBench);
            if (judgeBench != null)
            {
                MarkStatic(InstantiateSceneFbx("Prop_JudgeToque.fbx", "JudgeBenchToque", judgeBench.transform, new Vector3(1.10f, 1.55f, 0.12f), new Vector3(0f, -18f, 0f), Vector3.one * 1.05f));
            }
            MarkStatic(CreateFacetedCube("JudgeDaisBackPlatform", root.transform, new Vector3(0f, 0.39f, 10.75f), new Vector3(4.6f, 0.78f, 1.9f), Vector3.zero, woodMat, keepCollider: false));
            MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", "JudgeChair", root.transform, new Vector3(0f, 0.78f, 10.72f), new Vector3(0f, 180f, 0f), new Vector3(1.12f, 1.12f, 1.12f)));

            // Prosecutor Lectern
            GameObject lectern = InstantiateSceneFbx("Court_ProsecutorLectern.fbx", "ProsecutorLectern", root.transform, new Vector3(2.15f, 0f, 4.95f), new Vector3(0f, -152f, 0f), Vector3.one);
            if (lectern != null)
            {
                MarkStatic(lectern);
                var lCol = lectern.AddComponent<BoxCollider>();
                lCol.center = new Vector3(0f, 0.65f, 0f);
                lCol.size = new Vector3(1.40f, 1.30f, 1.00f);
            }

            // Tiered Jury Box + 4 Gallery Benches (static)
            MarkStatic(CreateFacetedCube("JuryBoxFrontRail", root.transform, new Vector3(3.85f, 0.56f, 6.2f), new Vector3(0.14f, 1.12f, 5.4f), Vector3.zero, woodMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("JuryBoxTierBack", root.transform, new Vector3(5.65f, 0.16f, 6.2f), new Vector3(1.35f, 0.32f, 5.4f), Vector3.zero, woodMat, keepCollider: false));

            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_FrontA", root.transform, new Vector3(-3.65f, 0f, 4.85f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_FrontB", root.transform, new Vector3(-3.65f, 0f, 8.65f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_BackA", root.transform, new Vector3(-5.05f, 0f, 4.85f), new Vector3(0f, 90f, 0f), Vector3.one));
            MarkStatic(InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_BackB", root.transform, new Vector3(-5.05f, 0f, 8.65f), new Vector3(0f, 90f, 0f), Vector3.one));

            // Witness Stand Rail + Dynamic Witness Anchors for Trial Beat 2 (tucked neatly beside left gallery aisle edge)
            MarkStatic(CreateFacetedCube("WitnessStandRail", root.transform, new Vector3(-2.10f, 0.52f, 5.85f), new Vector3(0.95f, 1.04f, 0.14f), new Vector3(0f, 34f, 0f), woodMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("WitnessStandCap", root.transform, new Vector3(-2.10f, 1.06f, 5.85f), new Vector3(1.02f, 0.08f, 0.22f), new Vector3(0f, 34f, 0f), runnerMat, keepCollider: false));
            CreateAnchor("WitnessStandAnchor", root.transform, new Vector3(-2.30f, 0f, 5.30f), new Vector3(0f, 48f, 0f));
            CreateAnchor("WitnessGalleryAnchor_0", root.transform, new Vector3(-2.35f, 0f, 6.95f), new Vector3(0f, 75f, 0f));
            CreateAnchor("WitnessGalleryAnchor_1", root.transform, new Vector3(-2.35f, 0f, 8.20f), new Vector3(0f, 85f, 0f));
            CreateAnchor("WitnessGalleryAnchor_2", root.transform, new Vector3(-2.35f, 0f, 9.35f), new Vector3(0f, 95f, 0f));

            // Dynamic Trial Beat 2 Witness Actors (hidden by default; revealed & placed by AlgiersScheduleDirector during trialStep == 2)
            var witnessSpecs = new (ActorArchetype arch, string name)[]
            {
                (ActorArchetype.Celeste, "Witness_Celeste"),
                (ActorArchetype.Marie, "Witness_Marie"),
                (ActorArchetype.Salamano, "Witness_Salamano"),
                (ActorArchetype.Caretaker, "Witness_Caretaker"),
                (ActorArchetype.Boss, "Witness_Boss"),
                (ActorArchetype.Raymond, "Witness_Raymond")
            };
            for (int w = 0; w < witnessSpecs.Length; w++)
            {
                var wObj = SculptedActorBuilder.CreateActor(witnessSpecs[w].arch, witnessSpecs[w].name, root.transform, new Vector3(-1.68f, 0f, 5.05f), 48f, seated: false);
                wObj.SetActive(false);
            }

            // Marionette Rigging Stage
            marionetteStage = root.AddComponent<MarionetteCourtStage>();
            marionetteStage.Initialize(root.transform, handL, handR, courtDaySunbeamsRoot);

            var prosecutor = SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Court_Prosecutor", root.transform, new Vector3(1.05f, 0f, 4.35f), -164f, seated: false);
            prosecutor.AddComponent<GazeTarget>().Set("ProsecutorScarletSash", "检察官的深猩红色司法绶带");
            marionetteStage.RegisterPuppetActor(prosecutor.GetComponent<MarionetteBindings>());

            var judge = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Judge", root.transform, new Vector3(0f, 0.78f, 10.72f), 180f, seated: true);
            marionetteStage.RegisterPuppetActor(judge.GetComponent<MarionetteBindings>());

            for (int r = 0; r < 2; r++)
            {
                float jx = r == 0 ? 4.55f : 5.65f;
                float jy = r == 0 ? 0f : 0.32f;
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    float jz = 4.6f + c * 1.55f;
                    MarkStatic(InstantiateSceneFbx("Vigil_WoodenChair.fbx", $"JuryChair_{idx}", root.transform, new Vector3(jx, jy, jz), new Vector3(0f, -90f, 0f), Vector3.one));
                    var juror = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Court_Juror_{idx}", root.transform, new Vector3(jx, jy, jz), -90f, seated: true);
                    marionetteStage.RegisterPuppetActor(juror.GetComponent<MarionetteBindings>());
                }
            }

            var galleryRobot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Gallery_RobotWoman", root.transform, new Vector3(-3.65f, 0f, 4.30f), 96f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryRobot.GetComponent<MarionetteBindings>());

            var galleryNurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Gallery_Nurse", root.transform, new Vector3(-3.65f, 0f, 5.75f), 92f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryNurse.GetComponent<MarionetteBindings>());

            var galleryMarie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Gallery_Marie", root.transform, new Vector3(-3.65f, 0f, 7.65f), 98f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryMarie.GetComponent<MarionetteBindings>());

            float[] specZs = { 4.30f, 5.75f, 7.80f };
            for (int sp = 0; sp < specZs.Length; sp++)
            {
                var spec = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Gallery_Spectator_{sp}", root.transform, new Vector3(-5.05f, 0f, specZs[sp]), 90f, seated: true);
                marionetteStage.RegisterPuppetActor(spec.GetComponent<MarionetteBindings>());
            }

            // Light Probe Group across entire Courtroom floor, gallery, jury, and judge dais
            AddLightProbeGroup(root.transform, "CourtroomLightProbes", new Vector3(0f, 1.35f, 5.5f), new Vector3(12.5f, 2.3f, 13.0f), 5, 3, 5);

            var spawnGo = CreateAnchor("CourtSpawn", root.transform, new Vector3(0f, 0.06f, 0.08f), Vector3.zero);
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(0.0f, 1.85f, 0.2f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(0.0f, 1.45f, 7.5f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 5: COBALT-STONE PRISON CELL + BARRED MEDITERRANEAN STARRY SKY (z = 560)
        // =========================================================================
        private static GameObject BuildPrisonCellZone(out Transform playerSpawn, out Transform starSkyAnchor)
        {
            var root = new GameObject("Zone_PrisonCell");
            root.transform.position = PrisonZoneOrigin;

            var stoneMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PrisonStone");
            var stoneFloorMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PrisonFloor");
            var starGoldMat = Palette.GetSignatureAccentMaterial("NightStarGold", Palette.SunShaftGold, 2.0f);
            var starWhiteMat = Palette.GetSignatureAccentMaterial("NightStarWhite", Palette.BladeFlareWhite, 2.2f);
            var starCyanMat = Palette.GetSignatureAccentMaterial("NightStarCyan", Palette.TurquoiseSea, 1.8f);
            var moonMat = Palette.GetSignatureAccentMaterial("NightCrescentMoon", Palette.SunShaftGold, 2.1f);
            var nightSeaMat = Palette.GetFacetedWorldMaterial("NightMediterraneanSea", Palette.CellNightBlue, Palette.ScorchedTar, outlineWidth: 0f);
            var moonlightShaftMat = Palette.CreateVolumetricSunbeamMaterial("PrisonMoonlightShaft", new Color(0.55f, 0.78f, 1.0f, 0.085f), intensity: 0.90f, edgePower: 2.2f);

            // Compact Cobalt-Stone Cell Enclosure (static)
            MarkStatic(CreateFacetedCube("CellFloor", root.transform, new Vector3(0f, -0.10f, 0f), new Vector3(5.2f, 0.20f, 5.6f), Vector3.zero, stoneFloorMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CellCeiling", root.transform, new Vector3(0f, 3.85f, 0f), new Vector3(5.2f, 0.24f, 5.6f), Vector3.zero, stoneMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("CellWallBack", root.transform, new Vector3(0f, 1.90f, -2.7f), new Vector3(5.2f, 3.9f, 0.30f), Vector3.zero, stoneMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CellWallLeft", root.transform, new Vector3(-2.55f, 1.90f, 0f), new Vector3(0.30f, 3.9f, 5.6f), Vector3.zero, stoneMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("CellWallRight", root.transform, new Vector3(2.55f, 1.90f, 0f), new Vector3(0.30f, 3.9f, 5.6f), Vector3.zero, stoneMat, keepCollider: true));

            for (int r = -1; r <= 1; r++)
            {
                MarkStatic(CreateFacetedCube($"CellRib_{r}", root.transform, new Vector3(0f, 3.65f, r * 1.65f), new Vector3(4.9f, 0.22f, 0.24f), Vector3.zero, stoneFloorMat, keepCollider: false));
            }

            // Front Wall (z = +2.65) with open barred window cutout sealed by rebuilt Prison_BarredWindow.fbx spandrels
            MarkStatic(CreateFacetedCube("FrontWallLower", root.transform, new Vector3(0f, 0.75f, 2.65f), new Vector3(5.2f, 1.50f, 0.36f), Vector3.zero, stoneMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("FrontWallUpper", root.transform, new Vector3(0f, 3.48f, 2.65f), new Vector3(5.2f, 0.74f, 0.36f), Vector3.zero, stoneMat, keepCollider: false));
            MarkStatic(CreateFacetedCube("FrontWallPillarL", root.transform, new Vector3(-1.90f, 2.31f, 2.65f), new Vector3(1.40f, 1.64f, 0.36f), Vector3.zero, stoneMat, keepCollider: true));
            MarkStatic(CreateFacetedCube("FrontWallPillarR", root.transform, new Vector3( 1.90f, 2.31f, 2.65f), new Vector3(1.40f, 1.64f, 0.36f), Vector3.zero, stoneMat, keepCollider: true));

            GameObject windowGo = InstantiateSceneFbx("Prison_BarredWindow.fbx", "PrisonBarredWindow", root.transform, new Vector3(0f, 1.50f, 2.62f), Vector3.zero, Vector3.one);
            if (windowGo == null)
            {
                windowGo = new GameObject("PrisonBarredWindow");
                windowGo.transform.SetParent(root.transform, false);
                windowGo.transform.localPosition = new Vector3(0f, 1.50f, 2.62f);
            }
            MarkStatic(windowGo);
            var winCol = windowGo.AddComponent<BoxCollider>();
            winCol.center = new Vector3(0f, 0.75f, -0.25f);
            winCol.size = new Vector3(2.50f, 2.0f, 0.95f);
            winCol.isTrigger = true;
            windowGo.AddComponent<WorldInteractable>().Configure("prison_window", "仰望铁窗外的地中海星空");

            // Soft volumetric moonlight shaft angling down through barred window into the cell
            BuildVolumetricBeamQuad(root.transform, "PrisonMoonlightShaftA", new Vector3(0f, 1.55f, 1.45f), new Vector3(2.2f, 3.4f, 1f), new Vector3(36f, 0f, 0f), moonlightShaftMat);
            BuildVolumetricBeamQuad(root.transform, "PrisonMoonlightShaftB", new Vector3(0f, 1.55f, 1.45f), new Vector3(2.0f, 3.2f, 1f), new Vector3(36f, 24f, 0f), moonlightShaftMat);

            // Wrought-Iron Cot + Cut-Stone Door & Lantern (static)
            GameObject cotGo = InstantiateSceneFbx("Prison_IronCot.fbx", "PrisonIronCot", root.transform, new Vector3(-1.82f, 0f, -0.15f), Vector3.zero, Vector3.one);
            if (cotGo != null)
            {
                MarkStatic(cotGo);
                var cotCol = cotGo.AddComponent<BoxCollider>();
                cotCol.center = new Vector3(0f, 0.42f, 0f);
                cotCol.size = new Vector3(0.96f, 0.84f, 2.05f);
            }

            MarkStatic(InstantiateSceneFbx("Prison_StoneDoorAndLantern.fbx", "PrisonStoneDoor", root.transform, new Vector3(2.38f, 0f, 1.08f), new Vector3(0f, -90f, 0f), Vector3.one));

            // Chaplain standing cleanly in cell (dynamic)
            SculptedActorBuilder.CreateActor(ActorArchetype.Chaplain, "Prison_Chaplain", root.transform, new Vector3(0.45f, 0f, 1.35f), -164f, seated: false);

            // Rebalanced Moonbeam Rim (Mixed shadows) + Soft Corridor Lantern Fill (Baked)
            AddPointLight(root.transform, "PrisonMoonbeamRim", new Vector3(0f, 2.65f, 3.35f), new Color(0.58f, 0.80f, 1.0f), 6.5f, 12f, LightmapBakeType.Mixed, LightShadows.Soft);
            AddPointLight(root.transform, "PrisonLanternFill", new Vector3(1.85f, 1.88f, 1.68f), new Color(1.0f, 0.82f, 0.50f), 5.2f, 9.5f, LightmapBakeType.Baked, LightShadows.None);

            // PHASE 2B FIX: Trim 68 plastic floating stars down to 10 subtle distant celestial glints so StarryNightSky + moonlight shaft shine cleanly!
            var skyAnchor = new GameObject("StarSkyAnchor");
            skyAnchor.transform.SetParent(root.transform, false);
            skyAnchor.transform.localPosition = new Vector3(0f, 4.2f, 28f);
            starSkyAnchor = skyAnchor.transform;

            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("MediterraneanNightStar", 0.20f, 0.042f);
            Material[] starMats = { starWhiteMat, starGoldMat, starCyanMat };
            Vector3[] subtleStars =
            {
                new Vector3(-7.5f, 2.4f, 6f),
                new Vector3(-4.2f, 5.1f, 9f),
                new Vector3(-1.4f, 3.6f, 12f),
                new Vector3( 1.9f, 6.2f, 8f),
                new Vector3( 4.8f, 2.8f, 11f),
                new Vector3( 7.6f, 5.5f, 7f),
                new Vector3(-5.8f, 0.6f, 10f),
                new Vector3( 0.4f, 1.3f, 14f),
                new Vector3( 3.2f, 0.8f, 9f),
                new Vector3(-2.6f, 6.8f, 13f)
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
            MarkStatic(CreateFacetedCube("NightSeaHorizon", root.transform, new Vector3(0f, -2.5f, 52f), new Vector3(120f, 0.3f, 80f), Vector3.zero, nightSeaMat, keepCollider: false));

            // Light Probe Group inside cell covering y = 0.2m ~ 2.4m
            AddLightProbeGroup(root.transform, "PrisonLightProbes", new Vector3(0f, 1.30f, 0f), new Vector3(4.0f, 2.2f, 4.4f), 4, 3, 4);

            var spawnGo = CreateAnchor("PrisonSpawn", root.transform, new Vector3(-0.35f, 0.06f, -1.35f), new Vector3(0f, 2f, 0f));
            CreateAnchor("AuditCameraAnchor", root.transform, new Vector3(-0.40f, 1.50f, -1.60f), Vector3.zero);
            CreateAnchor("AuditLookAtAnchor", root.transform, new Vector3(0.35f, 1.35f, 1.80f), Vector3.zero);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // STATIC GI, LIGHT PROBES, ANCHORS & SHARED HELPERS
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
