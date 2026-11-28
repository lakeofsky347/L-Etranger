using System.Collections.Generic;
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
        private const string ScenePath = "Assets/_Project/Scenes/OutstanderPrototype.unity";
        private const string SceneModelsDir = "Assets/_Project/Models/Scenes";

        [MenuItem("Outstander/Build Vertical-Slice Prototype Scene")]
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

            // Ensure all 37 frozen canonical Blender materials & shared Humanoid AnimatorController exist before instantiating FBXs
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
            OutstanderAnimatorBuilder.EnsureSharedActorController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // THREE Distinct Vibrant Skyboxes:
            // 1. Algiers Vivid Azure-Cobalt Mediterranean Sky
            // 2. 42°C Blinding Beach Scorching Golden-Orange Sky
            // 3. Prison Cell Twinkling Mediterranean Starry Night Sky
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

            // Luminous Palette-Derived Trilight Ambient Lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.62f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.45f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.52f;

            // Main Directional Key Light
            var lightGo = new GameObject("Sun Key Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.93f, 0.78f);
            dirLight.intensity = 1.42f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

            // Global Volume
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/GlobalVolumeProfile.asset");
            if (profile != null) volume.sharedProfile = profile;

            // Main Camera + CinemachineBrain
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

            // Player Rig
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

            // Sculpted First-Person Blender Hands + Cigarette + Revolver + Animator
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

            // Build ALL 5 Distinct Architectural Stage Zones using Blender FBX assets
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

            gaze.Initialize(pivotGo.transform, director.Engine);

            // EventSystem for Input System UI
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            PersistSceneMeshesAndMaterials();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            return $"Built {ScenePath} cleanly (5 Blender FBX zones + 18 Blender FBX character roster + walkable P5 Algiers hub).";
        }

        /// <summary>
        /// Builds a temporary sunlit Mediterranean arcade lineup of the core sculpted Blender characters
        /// (matching concept_characters_v2) for visual QA inspection. Does NOT overwrite OutstanderPrototype.unity.
        /// </summary>
        public static string OpenCharacterLineupShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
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
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/GlobalVolumeProfile.asset");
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

            // Mediterranean arcade backdrop
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "BackdropArcade", root.transform, new Vector3(0f, 0f, 2.4f), new Vector3(0f, 180f, 0f), Vector3.one);

            // 6 Iconic Characters facing camera (-Z, yaw = 180)
            SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Lineup_Nurse", root.transform, new Vector3(-2.65f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Lineup_Marie", root.transform, new Vector3(-1.60f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Lineup_Raymond", root.transform, new Vector3(-0.52f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Lineup_Salamano", root.transform, new Vector3(0.45f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Lineup_Prosecutor", root.transform, new Vector3(1.75f, 0f, 0f), 180f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Lineup_RobotWoman", root.transform, new Vector3(2.80f, 0f, 0f), 180f, seated: false);

            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary Character Lineup Showcase (6 sculpted characters + Salamano's dog).";
        }

        /// <summary>
        /// Tighter waist-up close-up showcase of Nurse, Marie, Raymond, Salamano+Dog, and Prosecutor
        /// so high-precision sculpted faces, collars, bandages, pleats, lapels & dog can be audited up close.
        /// </summary>
        public static string OpenCharacterCloseupShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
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
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/GlobalVolumeProfile.asset");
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

            // 5 Hero Characters + Salamano's Dog framed cleanly waist-up with breathing room on both edges
            SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Close_Nurse", root.transform, new Vector3(-1.74f, 0f, 0.04f), 172f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Close_Marie", root.transform, new Vector3(-0.94f, 0f, 0.00f), 176f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Close_Raymond", root.transform, new Vector3(-0.14f, 0f, -0.04f), 182f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Close_Salamano", root.transform, new Vector3(0.66f, 0f, 0.02f), 188f, seated: false);
            SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Close_Prosecutor", root.transform, new Vector3(1.64f, 0f, 0.08f), 192f, seated: false);

            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary Character Close-Up Showcase (Nurse, Marie, Raymond, Salamano+Dog, Prosecutor).";
        }

        /// <summary>
        /// Clean sunlit showcase framing Meursault's sculpted first-person hands holding both the high-precision
        /// faceted Revolver and lit Cigarette so fingers, knuckles, fluted cylinder & walnut grip can be inspected.
        /// </summary>
        public static string OpenFirstPersonHandsShowcase()
        {
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();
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
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/GlobalVolumeProfile.asset");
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

            // Sunlit Mediterranean beach, turquoise sea & terracotta cliff backdrop (warm golden sand behind hands for crisp contrast!)
            var root = new GameObject("FPHandsShowcaseRoot");
            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            CreateFacetedCube("BeachGround", root.transform, new Vector3(2f, -0.10f, 18f), new Vector3(68f, 0.20f, 48f), Vector3.zero, sandMat, keepCollider: false);
            InstantiateSceneFbx("Beach_OceanWaves.fbx", "ShowcaseWaves", root.transform, new Vector3(-18.5f, -0.35f, 17f), Vector3.zero, new Vector3(1.1f, 1.15f, 1.3f));
            CreateFacetedCube("DeepHorizon", root.transform, new Vector3(-48f, -0.25f, 22f), new Vector3(48f, 0.2f, 90f), Vector3.zero, deepSeaMat, keepCollider: false);
            InstantiateSceneFbx("Beach_CoastalCliff.fbx", "ShowcaseCliff", root.transform, new Vector3(10.5f, -0.25f, 19f), new Vector3(0f, 12f, 0f), Vector3.one);

            // Mount sculpted FP hands directly onto camera rig, posed slightly raised & angled to showcase revolver + cigarette
            var handsRoot = BuildFirstPersonHands(camGo.transform, out Transform lHand, out Transform rHand, out FirstPersonHandsAnimator anim);
            handsRoot.localPosition = new Vector3(0f, -0.135f, 0.355f);
            handsRoot.localScale = Vector3.one * 1.04f;
            lHand.localPosition = new Vector3(-0.155f, -0.01f, 0.04f);
            lHand.localRotation = Quaternion.Euler(4f, 24f, -14f);
            rHand.localPosition = new Vector3(0.14f, 0.01f, 0.02f);
            rHand.localRotation = Quaternion.Euler(2f, -26f, 12f);

            // Show both lit cigarette (left hand) & faceted revolver (right hand) clearly in frame
            Transform heldCig = lHand.Find("HeldCigarette");
            Transform heldRev = rHand.Find("HeldRevolver");
            if (heldCig != null)
            {
                heldCig.localPosition = new Vector3(0.020f, 0.015f, 0.095f);
                heldCig.gameObject.SetActive(true);
            }
            if (heldRev != null) heldRev.gameObject.SetActive(true);

            OutstanderModelImporter.ApplyCanonicalMaterials(handsRoot.gameObject, isFirstPerson: true);
            OutstanderModelImporter.ApplyCanonicalMaterials(root);
            return "Opened temporary First-Person Hands + Revolver & Cigarette Showcase.";
        }

        // =========================================================================
        // FIRST-PERSON SCULPTED BLENDER HANDS + CIGARETTE + REVOLVER
        // =========================================================================
        private static Transform BuildFirstPersonHands(
            Transform cameraPivot,
            out Transform leftHand,
            out Transform rightHand,
            out FirstPersonHandsAnimator animator)
        {
            var hands = new GameObject("PlayerHands_VisualRoot");
            hands.transform.SetParent(cameraPivot, false);
            // Positioned cleanly ABOVE the compact bottom subtitle area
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

            // Toggleable Blender Cigarette (left hand, filter butt at 0, glowing ember tip pointing +Z)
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

            // Toggleable Blender Faceted Revolver (right hand, grip at 0, barrel pointing +Z)
            var revObj = new GameObject("HeldRevolver");
            revObj.transform.SetParent(rHandRoot.transform, false);
            revObj.transform.localPosition = new Vector3(-0.012f, 0.032f, 0.095f);
            revObj.transform.localRotation = Quaternion.Euler(-6f, -6f, 4f);
            revObj.transform.localScale = Vector3.one * 1.10f;
            if (InstantiateSceneFbx("FP_Revolver.fbx", "FP_RevolverMesh", revObj.transform, Vector3.zero, Vector3.zero, Vector3.one, isFirstPerson: true) == null)
            {
                var gunmetalMat = Palette.GetFacetedWorldMaterial("RevolverGunmetal", Palette.GunmetalDark, Palette.UltramarineShadow, skewFactor: 0.25f, desatResistance: 0.4f, outlineWidth: 0.003f);
                CreateFacetedMesh("RevolverFrame", revObj.transform, Vector3.zero, Vector3.one, Vector3.zero, gunmetalMat, FacetedMeshFactory.CreateRevolverMesh("SculptedRevolver"));
            }

            animator = hands.AddComponent<FirstPersonHandsAnimator>();
            animator.Initialize(lHandRoot.transform, rHandRoot.transform, cigObj, revObj);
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
        // ZONE 1: MARENGO NURSING HOME VIGIL ROOM
        // =========================================================================
        private static GameObject BuildVigilZone(out Transform playerSpawn, out Transform nurseAnchor)
        {
            var root = new GameObject("Zone_MarengoVigil");
            root.transform.position = Vector3.zero;

            var wallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var coralWainscotMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var warmCeilMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var mosaicFloorMat = OutstanderModelImporter.EnsureVigilMosaicFloorMaterial();
            var sunPatchMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Accent_SunShaftGold");
            var vigilBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilShutterBeam", new Color(1.0f, 0.85f, 0.45f, 0.065f));

            // Solid Floor Collider + Seamless Mediterranean Turquoise/Ochre Mosaic Tile Floor (matching concept_vigil_room_v2)
            CreateFacetedCube("FloorBaseCollider", root.transform, new Vector3(0f, -0.10f, 0f), new Vector3(10.2f, 0.20f, 9.2f), Vector3.zero, warmCeilMat, keepCollider: true);
            var mosaicFloor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mosaicFloor.name = "VigilMosaicFloor";
            mosaicFloor.transform.SetParent(root.transform, false);
            mosaicFloor.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            mosaicFloor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mosaicFloor.transform.localScale = new Vector3(10.0f, 9.0f, 1.0f);
            mosaicFloor.GetComponent<MeshRenderer>().sharedMaterial = mosaicFloorMat;
            SafeDestroy(mosaicFloor.GetComponent<Collider>());

            // Room Enclosure: Saffron Plastered Side Walls + Sculpted Vaulted Back Wall Alcove + Ceiling Beams
            CreateFacetedCube("CeilingSlab", root.transform, new Vector3(0f, 4.35f, 0f), new Vector3(10.2f, 0.2f, 9.4f), Vector3.zero, warmCeilMat, keepCollider: false);
            for (int b = -1; b <= 1; b++)
            {
                CreateFacetedCube($"CeilingBeam_{b}", root.transform, new Vector3(0f, 4.18f, b * 2.6f), new Vector3(10.0f, 0.18f, 0.22f), Vector3.zero, woodMat, keepCollider: false);
            }

            // Light-tight backing wall + NEW V4 Sculpted Chamfered Pentagonal Vaulted Back Wall (faces -Z toward player!)
            CreateFacetedCube("WallBack", root.transform, new Vector3(0f, 2.20f, 4.66f), new Vector3(10.2f, 4.45f, 0.25f), Vector3.zero, wallMat, keepCollider: true);
            InstantiateSceneFbx("Vigil_VaultedBackWall.fbx", "VigilVaultedBackWall", root.transform, new Vector3(0f, 0f, 4.24f), new Vector3(0f, 180f, 0f), Vector3.one);

            CreateFacetedCube("WallFront", root.transform, new Vector3(0f, 2.15f, -4.5f), new Vector3(10.2f, 4.3f, 0.25f), Vector3.zero, wallMat, keepCollider: true);
            CreateFacetedCube("WallLeft", root.transform, new Vector3(-5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.4f), Vector3.zero, wallMat, keepCollider: true);
            CreateFacetedCube("WallRight", root.transform, new Vector3(5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.4f), Vector3.zero, wallMat, keepCollider: true);

            // Warm coral-terracotta wainscoting panels & mahogany chair-rail trim on front/side walls (back wall has built-in dado!)
            CreateFacetedCube("WainscotFront", root.transform, new Vector3(0f, 0.58f, -4.35f), new Vector3(9.9f, 1.16f, 0.08f), Vector3.zero, coralWainscotMat, keepCollider: false);
            CreateFacetedCube("WainscotLeft", root.transform, new Vector3(-4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false);
            CreateFacetedCube("WainscotRight", root.transform, new Vector3(4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false);

            CreateFacetedCube("TrimRailLeft", root.transform, new Vector3(-4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("TrimRailRight", root.transform, new Vector3(4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false);

            // TWO pairs of Tall High-Precision Louvered Cobalt Shutter Doors along both side walls (matching concept_vigil_room_v2)
            InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_L_Front", root.transform, new Vector3(-4.82f, 0f, -1.05f), new Vector3(0f, 90f, 0f), new Vector3(1.12f, 1.18f, 1.0f));
            InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_L_Back", root.transform, new Vector3(-4.82f, 0f, 2.25f), new Vector3(0f, 90f, 0f), new Vector3(1.04f, 1.12f, 1.0f));
            InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_R_Front", root.transform, new Vector3(4.82f, 0f, -1.05f), new Vector3(0f, -90f, 0f), new Vector3(1.12f, 1.18f, 1.0f));
            InstantiateSceneFbx("Vigil_LouveredShutterDoor.fbx", "ShutterDoor_R_Back", root.transform, new Vector3(4.82f, 0f, 2.25f), new Vector3(0f, -90f, 0f), new Vector3(1.04f, 1.12f, 1.0f));

            // Interactive Shutter Trigger Box (WorldInteractable: vigil_shutter)
            var leftShutterInteract = new GameObject("ShutterAssembly_Left");
            leftShutterInteract.transform.SetParent(root.transform, false);
            leftShutterInteract.transform.localPosition = new Vector3(-4.55f, 1.65f, 0.60f);
            var shutterCol = leftShutterInteract.AddComponent<BoxCollider>();
            shutterCol.size = new Vector3(1.2f, 3.0f, 5.2f);
            shutterCol.isTrigger = true;
            leftShutterInteract.AddComponent<WorldInteractable>().Configure("vigil_shutter", "拨开钴蓝百叶窗");

            // Warm Angled Sunlight Beams streaming diagonally from both shutter pairs + Sunlit Floor Slat Patches
            var vigilWarmBeamMat = Palette.CreateVolumetricSunbeamMaterial("VigilWarmShutterBeam", new Color(1.0f, 0.88f, 0.48f, 0.085f));
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_L_Front", new Vector3(-3.35f, 1.65f, -0.55f), new Vector3(3.1f, 1.55f, 1f), new Vector3(0f, 16f, -34f), vigilWarmBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_L_Back", new Vector3(-3.45f, 1.60f, 2.05f), new Vector3(2.8f, 1.35f, 1f), new Vector3(0f, 12f, -32f), vigilBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_R_Front", new Vector3(3.35f, 1.65f, -0.55f), new Vector3(3.1f, 1.55f, 1f), new Vector3(0f, -16f, 34f), vigilWarmBeamMat);
            BuildVolumetricBeamQuad(root.transform, "VigilLightShaft_R_Back", new Vector3(3.45f, 1.60f, 2.05f), new Vector3(2.8f, 1.35f, 1f), new Vector3(0f, -12f, 32f), vigilBeamMat);
            for (int s = 0; s < 4; s++)
            {
                CreateFacetedCube($"SunSlatPatch_{s}", root.transform, new Vector3(-2.95f + s * 0.36f, 0.008f, 0.45f + s * 0.32f), new Vector3(0.20f, 0.006f, 1.45f), new Vector3(0f, 16f, 0f), sunPatchMat, keepCollider: false);
            }

            // Sculpted Blender 20-Panel Geodesic Hanging Lantern + 3 Luminous Interior PointLights
            InstantiateSceneFbx("Vigil_GeodesicLamp.fbx", "VigilGeodesicLamp", root.transform, new Vector3(0f, 4.25f, 1.15f), Vector3.zero, Vector3.one * 1.25f);
            AddPointLight(root.transform, "VigilMainPendantLight", new Vector3(0f, 2.75f, 1.15f), new Color(1.0f, 0.85f, 0.52f), 24f, 16f);
            AddPointLight(root.transform, "VigilFrontWarmFill", new Vector3(0.3f, 2.65f, -1.6f), new Color(1.0f, 0.89f, 0.66f), 16f, 14f);
            AddPointLight(root.transform, "VigilCobaltShutterFill", new Vector3(-3.6f, 2.35f, 1.1f), new Color(0.45f, 0.74f, 1.0f), 11f, 11f);

            // Sculpted Blender French Hexagonal Amber Coffin on Twin A-Frame Mahogany Trestles + Brass Screws
            GameObject coffinGo = InstantiateSceneFbx("Vigil_CoffinAssembly.fbx", "CoffinBody", root.transform, new Vector3(0f, 0f, 1.15f), Vector3.zero, Vector3.one);
            if (coffinGo == null)
            {
                coffinGo = CreateFacetedMesh("CoffinBody", root.transform, new Vector3(0f, 0.66f, 1.15f), Vector3.one, Vector3.zero, OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_AmberCoffin"), FacetedMeshFactory.CreateBeveledCoffinMesh("FrenchHexCoffin"));
            }
            // Iconic deep Ultramarine Blue hexagonal cast shadow directly beneath the amber coffin onto the turquoise mosaic floor
            var ultraShadowPoolMat = Palette.GetFacetedWorldMaterial("VigilCoffinUltraShadow", Palette.UltramarineShadow, Palette.CellNightBlue, skewFactor: 0.5f, desatResistance: 0.25f, outlineWidth: 0f);
            Mesh coffinShadowMesh = FacetedMeshFactory.CreateBeveledCoffinMesh("CoffinCastShadowHex");
            CreateFacetedMesh("CoffinUltramarineShadowPool", root.transform, new Vector3(0.32f, 0.004f, 1.32f), new Vector3(1.08f, 0.008f, 1.16f), new Vector3(0f, -8f, 0f), ultraShadowPoolMat, coffinShadowMesh);
            var coffinCol = coffinGo.AddComponent<BoxCollider>();
            coffinCol.center = new Vector3(0f, 0.60f, 0f);
            coffinCol.size = new Vector3(2.14f, 1.20f, 0.92f);
            coffinGo.AddComponent<GazeTarget>().Set("CoffinScrews", "未拧紧的亮银色棺木螺丝");
            coffinGo.AddComponent<WorldInteractable>().Configure("vigil_coffin", "查看棺木与螺丝");

            // Blender Wooden Chairs (seat top y=0.46m) + Seated Blender Characters (pelvis underside y=0.46m!)
            // 1. Nurse behind coffin center (PURE TRUE RED #E60012 horizontal bandage)
            InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Nurse", root.transform, new Vector3(0f, 0f, 2.38f), new Vector3(0f, 180f, 0f), Vector3.one);
            var nurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Actor_Nurse", root.transform, new Vector3(0f, 0f, 2.38f), 180f, seated: true);
            nurse.AddComponent<GazeTarget>().Set("NurseRedBandage", "护士脸上的正红绷带");
            nurse.AddComponent<WorldInteractable>().Configure("vigil_nurse", "凝视守灵护士");
            nurseAnchor = nurse.transform;

            // 2. Caretaker on left + Blender Side Table with Canary Coffee Cup & Carafe
            InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Caretaker", root.transform, new Vector3(-1.40f, 0f, 2.28f), new Vector3(0f, 158f, 0f), Vector3.one);
            var caretaker = SculptedActorBuilder.CreateActor(ActorArchetype.Caretaker, "Actor_Caretaker", root.transform, new Vector3(-1.40f, 0f, 2.28f), 158f, seated: true);
            caretaker.AddComponent<GazeTarget>().Set("YellowCoffeeCup", "看门人的亮黄色热咖啡杯");

            GameObject coffeeStool = InstantiateSceneFbx("Vigil_SideTableCoffee.fbx", "VigilCoffeeStool", root.transform, new Vector3(-1.90f, 0f, 1.48f), new Vector3(0f, 22f, 0f), Vector3.one);
            if (coffeeStool == null)
            {
                coffeeStool = new GameObject("VigilCoffeeStool");
                coffeeStool.transform.SetParent(root.transform, false);
                coffeeStool.transform.localPosition = new Vector3(-1.90f, 0f, 1.48f);
            }
            var stoolCol = coffeeStool.AddComponent<BoxCollider>();
            stoolCol.center = new Vector3(0f, 0.45f, 0f);
            stoolCol.size = new Vector3(0.68f, 0.90f, 0.68f);
            coffeeStool.AddComponent<WorldInteractable>().Configure("vigil_coffee", "看门人的热牛奶咖啡");

            // 3. Old Perez on right
            InstantiateSceneFbx("Vigil_WoodenChair.fbx", "Chair_Perez", root.transform, new Vector3(1.40f, 0f, 2.28f), new Vector3(0f, -158f, 0f), Vector3.one);
            SculptedActorBuilder.CreateActor(ActorArchetype.Perez, "Actor_Perez", root.transform, new Vector3(1.40f, 0f, 2.28f), -158f, seated: true);

            // 4. Four elderly nursing home friends seated along side walls on Blender wooden chairs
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
                InstantiateSceneFbx("Vigil_WoodenChair.fbx", $"Chair_Elder_{i}", root.transform, elderPositions[i], new Vector3(0f, elderYaws[i], 0f), Vector3.one);
                SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Actor_Elder_{i}", root.transform, elderPositions[i], elderYaws[i], seated: true);
            }

            var spawnGo = new GameObject("VigilSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.06f, -2.75f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 2: WALKABLE SUNLIT MEDITERRANEAN ALGIERS STREET HUB + P5 3D MARKERS
        // =========================================================================
        private static GameObject BuildAlgiersWalkableHubZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_AlgiersBalcony");
            root.transform.position = Vector3.zero;

            var coralMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CoralTerracotta");
            var terracottaDarkMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var saffronMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var warmPlasterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmPlaster");
            var ochreMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var creamMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CreamStone");
            var cobaltShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_CobaltShutter");
            var ironMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WroughtIron");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            var emberMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Accent_NurseRed");

            // 1. Fully Walkable Unobstructed Sunlit Plaza Ground Plane (~32m x 26m centered at (0, 0, 105))
            CreateFacetedCube("PlazaGroundCollider", root.transform, new Vector3(0f, -0.10f, 105.0f), new Vector3(32f, 0.20f, 26f), Vector3.zero, warmPlasterMat, keepCollider: true);

            // Sunlit Mediterranean avenue paving bands & curbs (zero collider obstruction!)
            CreateFacetedCube("CenterAvenueBand", root.transform, new Vector3(0f, 0.005f, 105.5f), new Vector3(7.4f, 0.015f, 22.0f), Vector3.zero, ochreMat, keepCollider: false);
            CreateFacetedCube("SidewalkLeft", root.transform, new Vector3(-9.2f, 0.015f, 105.0f), new Vector3(7.6f, 0.03f, 22.5f), Vector3.zero, creamMat, keepCollider: false);
            CreateFacetedCube("SidewalkRight", root.transform, new Vector3(9.2f, 0.015f, 105.0f), new Vector3(7.6f, 0.03f, 22.5f), Vector3.zero, creamMat, keepCollider: false);
            CreateFacetedCube("HarborPromenadeStrip", root.transform, new Vector3(0f, 0.02f, 115.6f), new Vector3(28f, 0.04f, 3.2f), Vector3.zero, creamMat, keepCollider: false);

            // Dual Algiers Tram Tracks along left-center avenue (walkable flush with paving)
            CreateFacetedCube("TramTrack_L", root.transform, new Vector3(-3.3f, 0.016f, 106.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("TramTrack_R", root.transform, new Vector3(-1.9f, 0.016f, 106.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false);

            // 2. South Mediterranean Apartment Facades (3 Blender Arcade Units) + Iconic Overhanging 2nd-Floor Iron Balcony
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_L", root.transform, new Vector3(-9.24f, 0f, 92.8f), Vector3.zero, Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_C", root.transform, new Vector3(0.00f, 0f, 92.8f), Vector3.zero, Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "SouthArcade_R", root.transform, new Vector3(9.24f, 0f, 92.8f), Vector3.zero, Vector3.one);
            AddInvisibleBoxCollider(root.transform, "SouthWallCollider", new Vector3(0f, 4.6f, 93.4f), new Vector3(29f, 9.2f, 2.2f));

            // Meursault's Iconic Overhanging 2nd-Floor Diamond-Lattice Balcony
            InstantiateSceneFbx("Algiers_OverhangingBalcony.fbx", "MeursaultOverhangingBalcony", root.transform, new Vector3(-1.5f, 4.35f, 94.35f), Vector3.zero, Vector3.one);

            // 3. West Old Town Continuous Arched Canyon Row (3 Blender Arcade Units facing +X for deep Mediterranean street canyon!)
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_S", root.transform, new Vector3(-13.0f, 0f, 97.6f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_M", root.transform, new Vector3(-13.0f, 0f, 106.84f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "WestArcade_N", root.transform, new Vector3(-13.0f, 0f, 116.08f), new Vector3(0f, 90f, 0f), Vector3.one);
            AddInvisibleBoxCollider(root.transform, "WestWallCollider", new Vector3(-11.8f, 4.6f, 106.0f), new Vector3(2.0f, 9.2f, 28f));

            // 4. East Café Céleste Continuous Arched Canyon Row (3 Blender Arcade Units facing -X) + Striped Café Awning
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_S", root.transform, new Vector3(13.0f, 0f, 97.6f), new Vector3(0f, -90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_M", root.transform, new Vector3(13.0f, 0f, 106.84f), new Vector3(0f, -90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_FacadeArcadeUnit.fbx", "EastArcade_N", root.transform, new Vector3(13.0f, 0f, 116.08f), new Vector3(0f, -90f, 0f), Vector3.one);
            AddInvisibleBoxCollider(root.transform, "EastWallCollider", new Vector3(11.8f, 4.6f, 106.0f), new Vector3(2.0f, 9.2f, 28f));

            // NEW V4 Overhead Tramway Catenary Arches (twin fluted poles at x=±6.82, 100% clear of center street & all 7 NPCs!)
            InstantiateSceneFbx("Algiers_CatenaryArch.fbx", "AlgiersCatenaryArch_S", root.transform, new Vector3(0f, 0f, 103.5f), Vector3.zero, Vector3.one);
            InstantiateSceneFbx("Algiers_CatenaryArch.fbx", "AlgiersCatenaryArch_N", root.transform, new Vector3(0f, 0f, 111.5f), Vector3.zero, Vector3.one);

            // NEW V4 Fluted Wrought-Iron & Brass Mediterranean Street Lamps lining both avenue curbs (brackets projecting inward)
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_W1", root.transform, new Vector3(-6.35f, 0f, 98.8f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_W2", root.transform, new Vector3(-6.35f, 0f, 107.2f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_W3", root.transform, new Vector3(-6.35f, 0f, 114.6f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_E1", root.transform, new Vector3(6.35f, 0f, 101.8f), new Vector3(0f, -90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_E2", root.transform, new Vector3(6.35f, 0f, 108.0f), new Vector3(0f, -90f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_StreetLamp.fbx", "AlgiersStreetLamp_E3", root.transform, new Vector3(6.35f, 0f, 114.6f), new Vector3(0f, -90f, 0f), Vector3.one);

            CreateFacetedCube("CafeCelesteAwningBase", root.transform, new Vector3(10.25f, 3.25f, 107.8f), new Vector3(2.4f, 0.14f, 8.2f), new Vector3(0f, 0f, 18f), cobaltShutterMat, keepCollider: false);
            for (int st = 0; st < 5; st++)
            {
                CreateFacetedCube($"CafeAwningStripe_{st}", root.transform, new Vector3(10.23f, 3.32f, 104.5f + st * 1.65f), new Vector3(2.42f, 0.08f, 0.80f), new Vector3(0f, 0f, 18f), creamMat, keepCollider: false);
            }
            var turqShutterMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseShutter");
            CreateFacetedCube("WestTownhouseAwningBase", root.transform, new Vector3(-10.25f, 3.25f, 106.8f), new Vector3(2.3f, 0.14f, 7.6f), new Vector3(0f, 0f, -18f), turqShutterMat, keepCollider: false);
            for (int st = 0; st < 5; st++)
            {
                CreateFacetedCube($"WestAwningStripe_{st}", root.transform, new Vector3(-10.23f, 3.32f, 103.8f + st * 1.50f), new Vector3(2.32f, 0.08f, 0.72f), new Vector3(0f, 0f, -18f), creamMat, keepCollider: false);
            }
            CreateFacetedCube("CafeSignBoard", root.transform, new Vector3(11.35f, 3.98f, 107.8f), new Vector3(0.16f, 0.62f, 4.2f), Vector3.zero, cobaltShutterMat, keepCollider: false);

            // 5. North Vaulted Shipping Office Portico (for Boss) + Waterfront Seawall & Turquoise Harbor
            Mesh porticoArch = FacetedMeshFactory.CreateArchFrameMesh("ShippingPorticoArch", 3.6f, 3.8f, 0.55f, 0.34f);
            CreateFacetedMesh("ShippingOfficePortico", root.transform, new Vector3(0.5f, 0f, 114.6f), Vector3.one, Vector3.zero, creamMat, porticoArch);
            CreateFacetedCube("ShippingOfficeBackWall", root.transform, new Vector3(0.5f, 2.0f, 115.6f), new Vector3(4.0f, 4.0f, 0.45f), Vector3.zero, terracottaDarkMat, keepCollider: true);
            CreateFacetedCube("ShippingOfficeRoof", root.transform, new Vector3(0.5f, 4.05f, 115.0f), new Vector3(4.4f, 0.30f, 1.8f), Vector3.zero, saffronMat, keepCollider: false);

            // Continuous waterfront balustrade along harbor edge (z = 117.0) with solid perimeter colliders (zero falling off!)
            CreateFacetedCube("HarborSeawallLeft", root.transform, new Vector3(-8.5f, 0.52f, 117.0f), new Vector3(11.5f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);
            CreateFacetedCube("HarborSeawallCenter", root.transform, new Vector3(0.5f, 0.52f, 117.0f), new Vector3(7.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);
            CreateFacetedCube("HarborSeawallRight", root.transform, new Vector3(9.2f, 0.52f, 117.0f), new Vector3(11.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);

            // Sculpted Blender Ocean Waves Harbor + Deep Cobalt Horizon + 3 Sculpted Sailboats
            InstantiateSceneFbx("Beach_OceanWaves.fbx", "AlgiersHarborWater", root.transform, new Vector3(0f, -0.45f, 134.0f), new Vector3(0f, 90f, 0f), new Vector3(1.30f, 0.55f, 1.85f));
            CreateFacetedCube("AlgiersDeepSeaHorizon", root.transform, new Vector3(0f, -0.75f, 185f), new Vector3(180f, 0.2f, 75f), Vector3.zero, deepSeaMat, keepCollider: false);

            Vector3[] boatPos = { new Vector3(-9.5f, -0.30f, 127f), new Vector3(6.5f, -0.30f, 134f), new Vector3(-2.0f, -0.30f, 144f) };
            for (int b = 0; b < boatPos.Length; b++)
            {
                InstantiateSceneFbx("Algiers_Sailboat.fbx", $"HarborSailboat_{b}", root.transform, boatPos[b], new Vector3(0f, 25f + b * 35f, 0f), Vector3.one);
            }

            // 6. Sculpted Vintage 1940s Blender Algiers Streetcar (front cab faces -Z toward player spawn!)
            GameObject tram = InstantiateSceneFbx("Algiers_Streetcar.fbx", "AlgiersStreetcar", root.transform, new Vector3(-2.6f, 0f, 110.5f), Vector3.zero, Vector3.one);
            if (tram != null)
            {
                var tramCol = tram.AddComponent<BoxCollider>();
                tramCol.center = new Vector3(0f, 1.45f, 0f);
                tramCol.size = new Vector3(2.20f, 2.90f, 5.85f);
            }

            // 7. Sculpted Multi-Frond Blender Mediterranean Date Palms framing plaza canyon
            Vector3[] palmPositions =
            {
                new Vector3(-9.55f, 0f, 105.8f),
                new Vector3(-9.55f, 0f, 113.8f),
                new Vector3( 9.55f, 0f, 101.6f),
                new Vector3( 9.55f, 0f, 113.8f)
            };
            float[] palmScales = { 1.00f, 1.12f, 0.96f, 1.08f };
            for (int p = 0; p < palmPositions.Length; p++)
            {
                InstantiateSceneFbx("Algiers_PalmTree.fbx", $"AlgiersPalm_{p}", root.transform, palmPositions[p], new Vector3(0f, p * 42f, 0f), Vector3.one * palmScales[p]);
            }

            // 8. ALL 7 WALKABLE P5-STYLE EVENT LANDMARKS + OVERHEAD 3D DIAMOND MARKERS!
            Mesh p5DiamondMesh = FacetedMeshFactory.CreateFacetedDiamondMesh("P5DiamondMarker", 0.16f, 0.38f);

            // (1) event_marie ("玛丽 · 海滨栈道") at (-7.5, 0, 109.5)
            var marie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Street_Marie", root.transform, new Vector3(-7.5f, 0f, 109.5f), 140f);
            marie.AddComponent<GazeTarget>().Set("MarieStreet", "海滨栈道上穿红橙条纹裙的玛丽");
            marie.AddComponent<WorldInteractable>().Configure("event_marie", "玛丽 · 海滨栈道");
            AddP5EventMarker(root.transform, "event_marie", new Vector3(-7.5f, 2.45f, 109.5f), Palette.MarieStripeOrange, p5DiamondMesh);

            // (2) event_celeste ("塞莱斯特 · 餐馆露台") at (7.2, 0, 105.5)
            InstantiateSceneFbx("Algiers_BistroSet.fbx", "CelesteBistroSet", root.transform, new Vector3(8.55f, 0f, 105.5f), new Vector3(0f, 155f, 0f), Vector3.one);
            var celeste = SculptedActorBuilder.CreateActor(ActorArchetype.Celeste, "Street_Celeste", root.transform, new Vector3(7.2f, 0f, 105.5f), -95f);
            celeste.AddComponent<WorldInteractable>().Configure("event_celeste", "塞莱斯特 · 餐馆露台");
            AddP5EventMarker(root.transform, "event_celeste", new Vector3(7.2f, 2.45f, 105.5f), Palette.SunGold, p5DiamondMesh);

            // (3) event_robot ("自动人偶女人 · 餐馆角落") at (9.5, 0, 110.5) seated flush ON Blender chair (seat 0.46m)!
            InstantiateSceneFbx("Vigil_WoodenChair.fbx", "RobotCafeChair", root.transform, new Vector3(9.5f, 0f, 110.5f), new Vector3(0f, -125f, 0f), Vector3.one);
            InstantiateSceneFbx("Algiers_BistroSet.fbx", "RobotCafeTable", root.transform, new Vector3(8.55f, 0f, 109.85f), new Vector3(0f, 145f, 0f), Vector3.one);
            var robot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Street_RobotWoman", root.transform, new Vector3(9.5f, 0f, 110.5f), -125f, seated: true);
            robot.AddComponent<GazeTarget>().Set("RobotWomanHat", "戴柠檬黄礼帽的自动人偶女人");
            robot.AddComponent<WorldInteractable>().Configure("event_robot", "自动人偶女人 · 餐馆角落");
            AddP5EventMarker(root.transform, "event_robot", new Vector3(9.5f, 2.45f, 110.5f), Palette.AccentCanary, p5DiamondMesh);

            // (4) event_salamano ("老萨拉马诺与狗 · 老城拱巷") at (-8.5, 0, 102.0)
            var salamano = SculptedActorBuilder.CreateActor(ActorArchetype.Salamano, "Street_Salamano", root.transform, new Vector3(-8.5f, 0f, 102.0f), 78f);
            salamano.AddComponent<WorldInteractable>().Configure("event_salamano", "老萨拉马诺与狗 · 老城拱巷");
            AddP5EventMarker(root.transform, "event_salamano", new Vector3(-8.5f, 2.45f, 102.0f), Palette.AccentCanary, p5DiamondMesh);

            // (5) event_raymond ("雷蒙 · 公寓楼梯口") at (6.2, 0, 99.0)
            var raymond = SculptedActorBuilder.CreateActor(ActorArchetype.Raymond, "Street_Raymond", root.transform, new Vector3(6.2f, 0f, 99.0f), -42f);
            raymond.AddComponent<WorldInteractable>().Configure("event_raymond", "雷蒙 · 公寓楼梯口");
            AddP5EventMarker(root.transform, "event_raymond", new Vector3(6.2f, 2.45f, 99.0f), Palette.RaymondTieCobalt, p5DiamondMesh);

            // (6) event_boss ("货运行老板 · 拱廊办公处") at (0.5, 0, 113.0)
            var boss = SculptedActorBuilder.CreateActor(ActorArchetype.Boss, "Street_Boss", root.transform, new Vector3(0.5f, 0f, 113.0f), 180f);
            boss.AddComponent<WorldInteractable>().Configure("event_boss", "货运行老板 · 拱廊办公处");
            AddP5EventMarker(root.transform, "event_boss", new Vector3(0.5f, 2.45f, 113.0f), Palette.CoralTerracotta, p5DiamondMesh);

            // (7) event_balcony ("公寓露台椅 · 抽烟独思") at (-1.8, 0, 98.2)
            var balconySpot = new GameObject("Spot_BalconyChair");
            balconySpot.transform.SetParent(root.transform, false);
            balconySpot.transform.localPosition = new Vector3(-1.8f, 0f, 98.2f);
            InstantiateSceneFbx("Algiers_BistroSet.fbx", "SolitudeBistroSet", balconySpot.transform, Vector3.zero, new Vector3(0f, 200f, 0f), Vector3.one);
            CreateFacetedCube("JuneCalendarLedger", balconySpot.transform, new Vector3(-0.12f, 0.78f, 0.08f), new Vector3(0.24f, 0.025f, 0.30f), new Vector3(0f, -14f, 0f), creamMat, keepCollider: false);
            CreateFacetedCube("TableCigPack", balconySpot.transform, new Vector3(0.16f, 0.785f, 0.14f), new Vector3(0.08f, 0.026f, 0.11f), new Vector3(0f, 22f, 0f), emberMat, keepCollider: false);
            var spotCol = balconySpot.AddComponent<BoxCollider>();
            spotCol.center = new Vector3(0f, 0.65f, 0f);
            spotCol.size = new Vector3(1.55f, 1.30f, 1.25f);
            spotCol.isTrigger = true;
            balconySpot.AddComponent<WorldInteractable>().Configure("event_balcony", "公寓露台椅 · 抽烟独思");
            AddP5EventMarker(root.transform, "event_balcony", new Vector3(-1.8f, 2.45f, 98.2f), Palette.BladeFlareWhite, p5DiamondMesh);

            // Player Spawn at sunlit plaza entrance (0, 0.1, 100.5) facing +Z overlooking the streetcar, palms, arcades & harbor!
            var spawnGo = new GameObject("BalconySpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.10f, 100.5f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static void AddP5EventMarker(Transform parent, string eventId, Vector3 worldPos, Color hdrColor, Mesh diamondMesh)
        {
            var mat = Palette.GetSignatureAccentMaterial($"P5Marker_{eventId}", hdrColor, 1.55f);
            var marker = new GameObject($"P5Marker_{eventId}");
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = worldPos;
            // Native localScale = Vector3.one so Director pulse scaling stays exact!
            marker.transform.localScale = Vector3.one;
            marker.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
            marker.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // =========================================================================
        // ZONE 3: 42°C BLINDING BEACH CLIMAX
        // =========================================================================
        private static GameObject BuildBeachZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_BlindingBeach");
            root.transform.position = Vector3.zero;

            var sandMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SunGoldSand");
            var seaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseSea");
            var deepSeaMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_DeepOcean");
            var sunDiscMat = Palette.GetSignatureAccentMaterial("BlazingBeachSun", Palette.SunShaftGold, 2.2f);
            var starMat = Palette.GetSignatureAccentMaterial("BladeStarburst", Palette.BladeFlareWhite, 2.5f);

            // Undulating Faceted Golden Sand Dunes with MeshCollider for grounded walking
            Mesh duneMesh = FacetedMeshFactory.CreateFacetedTerrainDune("BlindingSandDunes", 22, 24, 42f, 44f, 0.52f);
            var sandGo = CreateFacetedMesh("SandDunes", root.transform, new Vector3(0f, 0f, 10f), Vector3.one, Vector3.zero, sandMat, duneMesh);
            sandGo.AddComponent<MeshCollider>().sharedMesh = duneMesh;

            // Sculpted Blender 3D Curling Turquoise Ocean Waves + Outer Deep Cobalt Sea
            InstantiateSceneFbx("Beach_OceanWaves.fbx", "BeachOceanWaves", root.transform, new Vector3(-14.6f, -0.36f, 12.0f), Vector3.zero, new Vector3(1.05f, 1.15f, 1.25f));
            CreateFacetedCube("SeaCobaltOuter", root.transform, new Vector3(-48f, -0.20f, 14f), new Vector3(44f, 0.25f, 70f), Vector3.zero, deepSeaMat, keepCollider: false);

            // Sculpted Blender Multi-Strata Fractured Terracotta & Ochre Coastal Cliffs with Shade Overhang
            InstantiateSceneFbx("Beach_CoastalCliff.fbx", "CoastalCliff_Primary", root.transform, new Vector3(7.1f, -0.25f, 13.6f), new Vector3(0f, 14f, 0f), Vector3.one);
            InstantiateSceneFbx("Beach_CoastalCliff.fbx", "CoastalCliff_Headland", root.transform, new Vector3(11.4f, -0.35f, 23.8f), new Vector3(0f, -24f, 0f), new Vector3(1.18f, 1.15f, 1.15f));

            // Blazing Low-Poly Sun Disc high above the beach horizon
            Mesh sunDiscMesh = FacetedMeshFactory.CreateTaperedPrism("BlazingSunDisc", 10, 4.2f, 4.2f, 4.2f, 4.2f, 0.35f);
            CreateFacetedMesh("BlazingSunDisc", root.transform, new Vector3(-6f, 24f, 42f), Vector3.one, new Vector3(72f, -12f, 0f), sunDiscMat, sunDiscMesh);

            // Shaded Spring Pool + Sculpted Blender Musa + Razor-Sharp HDR Blade Glint Starburst
            Mesh springPoolMesh = FacetedMeshFactory.CreateTaperedPrism("FreshwaterSpringPool", 8, 1.55f, 1.25f, 1.50f, 1.20f, 0.08f);
            var springGo = CreateFacetedMesh("BeachSpringPool", root.transform, new Vector3(1.6f, 0.03f, 9.2f), Vector3.one, Vector3.zero, seaMat, springPoolMesh);
            var springCol = springGo.AddComponent<BoxCollider>();
            springCol.center = new Vector3(-0.3f, 1.0f, -0.4f);
            springCol.size = new Vector3(3.4f, 2.2f, 3.4f);
            springCol.isTrigger = true;
            springGo.AddComponent<WorldInteractable>().Configure("beach_spring", "走向阴影下的泉水与人影");

            var musa = SculptedActorBuilder.CreateActor(ActorArchetype.MusaArab, "Beach_Musa", root.transform, new Vector3(1.2f, 0.02f, 8.6f), 192f);
            musa.AddComponent<GazeTarget>().Set("MusaBladeGlint", "刺穿视野的刀刃白金反光");
            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("BladeStarburstCrystal", 0.36f, 0.055f);
            CreateFacetedMesh("BladeStarburst", musa.transform, new Vector3(0.28f, 1.02f, 0.44f), Vector3.one, new Vector3(12f, 18f, 15f), starMat, starMesh);
            CreateFacetedCube("BladeFlareH", musa.transform, new Vector3(0.28f, 1.02f, 0.44f), new Vector3(0.84f, 0.024f, 0.024f), new Vector3(0f, 0f, 10f), starMat, keepCollider: false);
            CreateFacetedCube("BladeFlareV", musa.transform, new Vector3(0.28f, 1.02f, 0.44f), new Vector3(0.024f, 0.84f, 0.024f), new Vector3(0f, 0f, 10f), starMat, keepCollider: false);

            var spawnGo = new GameObject("BeachSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 4: MONUMENTAL FRENCH COLONIAL MARIONETTE COURTROOM
        // =========================================================================
        private static GameObject BuildCourtroomZone(
            out Transform playerSpawn,
            out MarionetteCourtStage marionetteStage,
            Transform handL,
            Transform handR)
        {
            var root = new GameObject("Zone_MarionetteCourt");
            root.transform.position = Vector3.zero;

            var saffronWallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_SaffronWall");
            var coralWallMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TerracottaDark");
            var floorMat = Palette.GetFacetedWorldMaterial("CourtCobaltFloor", Palette.CourtFloorUltramarine, Palette.CellNightBlue, outlineWidth: 0f);
            var runnerMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_WarmOchre");
            var woodMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_MahoganyWood");
            var ceilMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_TurquoiseTile");
            var windowGlowMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Accent_WindowGlow");
            var courtSunbeamMat = Palette.CreateVolumetricSunbeamMaterial("CourtroomGoldenSunbeam", new Color(1.0f, 0.80f, 0.30f, 0.20f));

            // Monumental Hall Shell (15m x 5.65m x 17m)
            CreateFacetedCube("CourtFloor", root.transform, new Vector3(0f, -0.10f, 4.5f), new Vector3(15.2f, 0.20f, 17.2f), Vector3.zero, floorMat, keepCollider: true);
            CreateFacetedCube("CourtAisleRunner", root.transform, new Vector3(0f, 0.01f, 4.8f), new Vector3(2.8f, 0.02f, 11.5f), Vector3.zero, runnerMat, keepCollider: false);
            CreateFacetedCube("CourtCeilingBacking", root.transform, new Vector3(0f, 5.72f, 4.5f), new Vector3(15.2f, 0.20f, 17.2f), Vector3.zero, ceilMat, keepCollider: false);

            // True Recessed Coffered Turquoise-and-Mahogany Ceiling Grid (4x5 seamless 3.2m Blender Coffered Ceiling Tiles!)
            float[] tileXs = { -4.80f, -1.60f, 1.60f, 4.80f };
            float[] tileZs = { -1.20f, 2.00f, 5.20f, 8.40f, 11.60f };
            for (int ix = 0; ix < tileXs.Length; ix++)
            {
                for (int iz = 0; iz < tileZs.Length; iz++)
                {
                    InstantiateSceneFbx(
                        "Court_CofferedCeilingTile.fbx",
                        $"CofferedTile_{ix}_{iz}",
                        root.transform,
                        new Vector3(tileXs[ix], 5.62f, tileZs[iz]),
                        Vector3.zero,
                        Vector3.one);
                }
            }

            // 3 Vintage 4-Blade Colonial Ceiling Fans
            InstantiateSceneFbx("Court_CeilingFan.fbx", "CourtCeilingFan_L", root.transform, new Vector3(-3.2f, 5.38f, 4.2f), new Vector3(0f, 18f, 0f), Vector3.one);
            InstantiateSceneFbx("Court_CeilingFan.fbx", "CourtCeilingFan_R", root.transform, new Vector3(3.2f, 5.38f, 4.2f), new Vector3(0f, 46f, 0f), Vector3.one);
            InstantiateSceneFbx("Court_CeilingFan.fbx", "CourtCeilingFan_C", root.transform, new Vector3(0.0f, 5.38f, 8.4f), new Vector3(0f, 32f, 0f), Vector3.one);

            CreateFacetedCube("CourtFrontWall", root.transform, new Vector3(0f, 2.8f, 12.85f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, coralWallMat, keepCollider: true);
            CreateFacetedCube("CourtBackWall", root.transform, new Vector3(0f, 2.8f, -3.8f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, saffronWallMat, keepCollider: true);
            CreateFacetedCube("CourtLeftWall", root.transform, new Vector3(-7.42f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, coralWallMat, keepCollider: true);
            CreateFacetedCube("CourtRightWall", root.transform, new Vector3(7.42f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, coralWallMat, keepCollider: true);

            // Classical Arched Saffron Back Wall Panel behind Judge + NEW V4 Fluted Pilaster & Boiserie Wall Bays (matching concept_courtroom_v2_final!)
            Mesh backArchFrame = FacetedMeshFactory.CreateArchFrameMesh("CourtBackWallArchFrame", 4.4f, 3.6f, 0.28f, 0.22f);
            CreateFacetedMesh("CourtFrontArchFrame", root.transform, new Vector3(0f, 1.45f, 12.50f), Vector3.one, Vector3.zero, woodMat, backArchFrame);
            CreateFacetedCube("CourtFrontPanel", root.transform, new Vector3(0f, 3.10f, 12.60f), new Vector3(4.1f, 3.2f, 0.06f), Vector3.zero, saffronWallMat, keepCollider: false);
            CreateFacetedCube("CourtWainscotFrontCenter", root.transform, new Vector3(0f, 0.72f, 12.56f), new Vector3(4.8f, 1.44f, 0.12f), Vector3.zero, woodMat, keepCollider: false);

            // Twin flanking Court_PilasterWallBay.fbx on Front Wall left & right of Judge arch (faces -Z)
            InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtFrontPilasterBay_L", root.transform, new Vector3(-4.72f, 0f, 12.52f), new Vector3(0f, 180f, 0f), new Vector3(1.06f, 1.0f, 1.0f));
            InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtFrontPilasterBay_R", root.transform, new Vector3( 4.72f, 0f, 12.52f), new Vector3(0f, 180f, 0f), new Vector3(1.06f, 1.0f, 1.0f));

            // 4 Seamless Court_PilasterWallBay.fbx lining the entire Right Wall behind Jury Box (faces -X)
            float[] rightBayZs = { -1.52f, 2.52f, 6.56f, 10.60f };
            for (int rb = 0; rb < rightBayZs.Length; rb++)
            {
                InstantiateSceneFbx("Court_PilasterWallBay.fbx", $"CourtRightPilasterBay_{rb}", root.transform, new Vector3(7.16f, 0f, rightBayZs[rb]), new Vector3(0f, -90f, 0f), new Vector3(0.965f, 1.0f, 1.0f));
            }

            // Left Wall foreground Pilaster Bay + fluted classical piers framing the 3 Tall Cobalt-Shuttered Windows
            InstantiateSceneFbx("Court_PilasterWallBay.fbx", "CourtLeftPilasterBay_Rear", root.transform, new Vector3(-7.16f, 0f, -1.55f), new Vector3(0f, 90f, 0f), new Vector3(0.96f, 1.0f, 1.0f));
            CreateFacetedCube("CourtWainscotLeft", root.transform, new Vector3(-7.22f, 0.72f, 6.6f), new Vector3(0.12f, 1.44f, 12.2f), Vector3.zero, woodMat, keepCollider: false);
            float[] leftPierZs = { 0.62f, 4.20f, 7.80f, 11.42f };
            for (int lp = 0; lp < leftPierZs.Length; lp++)
            {
                CreateFacetedCube($"CourtLeftPilasterPier_{lp}", root.transform, new Vector3(-7.14f, 2.70f, leftPierZs[lp]), new Vector3(0.28f, 5.40f, 0.42f), Vector3.zero, saffronWallMat, keepCollider: false);
                CreateFacetedCube($"CourtLeftPilasterCap_{lp}", root.transform, new Vector3(-7.08f, 5.26f, leftPierZs[lp]), new Vector3(0.38f, 0.24f, 0.54f), Vector3.zero, saffronWallMat, keepCollider: false);
            }

            // 3 Tall Recessed Blender French Courtroom Windows + Volumetric Golden Sunbeams + Floor Sunlight Patches (hidden during Marionette Theater Spotlight mode!)
            var courtDaySunbeamsRoot = new GameObject("CourtNormalDaySunbeams");
            courtDaySunbeamsRoot.transform.SetParent(root.transform, false);
            for (int w = 0; w < 3; w++)
            {
                float wz = 2.4f + w * 3.6f;
                InstantiateSceneFbx("Court_TallWindowUnit.fbx", $"CourtTallWindow_{w}", root.transform, new Vector3(-7.18f, 1.45f, wz), new Vector3(0f, 90f, 0f), Vector3.one);

                // Volumetric golden sunbeam streaming diagonally across gallery & aisle (matching concept_courtroom_v2_final)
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

                CreateFacetedCube($"FloorSunBeamPatch_{w}", courtDaySunbeamsRoot.transform, new Vector3(-2.3f, 0.014f, wz + 0.75f), new Vector3(3.4f, 0.01f, 1.50f), new Vector3(0f, 10f, 0f), windowGlowMat, keepCollider: false);
            }

            // 4 Balanced Interior PointLights so deep terracotta walls, warm gold wood, and ultramarine floor stay rich & dramatic
            AddPointLight(root.transform, "CourtCenterStageLight", new Vector3(0.6f, 4.45f, 4.6f), new Color(1.0f, 0.85f, 0.50f), 19f, 18f);
            AddPointLight(root.transform, "CourtJudgeDaisLight", new Vector3(0f, 4.55f, 9.6f), new Color(1.0f, 0.84f, 0.48f), 16f, 16f);
            AddPointLight(root.transform, "CourtGalleryFillLight", new Vector3(-4.2f, 4.05f, 5.6f), new Color(1.0f, 0.88f, 0.60f), 14f, 15f);
            AddPointLight(root.transform, "CourtJuryBoxFillLight", new Vector3(4.6f, 4.05f, 6.2f), new Color(1.0f, 0.86f, 0.58f), 14f, 15f);

            // Sculpted Blender Heavy Mahogany Defendant Dock framing the player (WorldInteractable: court_dock)
            GameObject dockGo = InstantiateSceneFbx("Court_DefendantDock.fbx", "DefendantDock", root.transform, new Vector3(0f, 0f, 0.15f), Vector3.zero, Vector3.one);
            if (dockGo == null)
            {
                dockGo = new GameObject("DefendantDock");
                dockGo.transform.SetParent(root.transform, false);
                dockGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            }
            AddInvisibleBoxCollider(dockGo.transform, "DockFrontSolid", new Vector3(0f, 0.58f, 0.82f), new Vector3(2.6f, 1.16f, 0.16f));
            AddInvisibleBoxCollider(dockGo.transform, "DockLeftSolid", new Vector3(-1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));
            AddInvisibleBoxCollider(dockGo.transform, "DockRightSolid", new Vector3(1.26f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 1.7f));
            var dockCol = dockGo.AddComponent<BoxCollider>();
            dockCol.center = new Vector3(0f, 0.95f, 0.80f);
            dockCol.size = new Vector3(2.5f, 0.85f, 0.55f);
            dockCol.isTrigger = true;
            dockGo.AddComponent<WorldInteractable>().Configure("court_dock", "握紧木质被告栏");

            // Monumental Paneled Mahogany Blender Judge Dais + Elevated Judge Chair
            InstantiateSceneFbx("Court_JudgeBench.fbx", "JudgeBenchDais", root.transform, new Vector3(0f, 0f, 9.55f), new Vector3(0f, 180f, 0f), Vector3.one);
            CreateFacetedCube("JudgeDaisBackPlatform", root.transform, new Vector3(0f, 0.39f, 10.75f), new Vector3(4.6f, 0.78f, 1.9f), Vector3.zero, woodMat, keepCollider: false);
            InstantiateSceneFbx("Vigil_WoodenChair.fbx", "JudgeChair", root.transform, new Vector3(0f, 0.78f, 10.72f), new Vector3(0f, 180f, 0f), new Vector3(1.12f, 1.12f, 1.12f));

            // Sculpted Blender Prosecutor Lectern with Scarlet Judicial Drape (angled beside Prosecutor so his sash & pointing arm stand unobstructed!)
            GameObject lectern = InstantiateSceneFbx("Court_ProsecutorLectern.fbx", "ProsecutorLectern", root.transform, new Vector3(2.15f, 0f, 4.95f), new Vector3(0f, -152f, 0f), Vector3.one);
            if (lectern != null)
            {
                var lCol = lectern.AddComponent<BoxCollider>();
                lCol.center = new Vector3(0f, 0.65f, 0f);
                lCol.size = new Vector3(1.40f, 1.30f, 1.00f);
            }

            // Tiered Wooden Jury Box on right (2 rows x 3 Blender Wooden Chairs)
            CreateFacetedCube("JuryBoxFrontRail", root.transform, new Vector3(3.85f, 0.56f, 6.2f), new Vector3(0.14f, 1.12f, 5.4f), Vector3.zero, woodMat, keepCollider: true);
            CreateFacetedCube("JuryBoxTierBack", root.transform, new Vector3(5.65f, 0.16f, 6.2f), new Vector3(1.35f, 0.32f, 5.4f), Vector3.zero, woodMat, keepCollider: false);

            // 4 Sculpted Blender Wooden Gallery Benches on left (seat top y=0.46m, facing +X!)
            InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_FrontA", root.transform, new Vector3(-3.65f, 0f, 4.85f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_FrontB", root.transform, new Vector3(-3.65f, 0f, 8.65f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_BackA", root.transform, new Vector3(-5.05f, 0f, 4.85f), new Vector3(0f, 90f, 0f), Vector3.one);
            InstantiateSceneFbx("Court_GalleryBench.fbx", "GalleryBench_BackB", root.transform, new Vector3(-5.05f, 0f, 8.65f), new Vector3(0f, 90f, 0f), Vector3.one);

            // Marionette Rigging Stage (overhead beams + dark canopy + golden spotlight cones + cross-paddles + silver strings)
            marionetteStage = root.AddComponent<MarionetteCourtStage>();
            marionetteStage.Initialize(root.transform, handL, handR, courtDaySunbeamsRoot);

            // Prosecutor standing boldly forward-left of his lectern pointing at player in DEEP BLOOD-SCARLET (#9E0B0F) sash!
            var prosecutor = SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Court_Prosecutor", root.transform, new Vector3(1.05f, 0f, 4.35f), -164f, seated: false);
            prosecutor.AddComponent<GazeTarget>().Set("ProsecutorScarletSash", "检察官的深猩红色司法绶带");
            marionetteStage.RegisterPuppetActor(prosecutor.GetComponent<MarionetteBindings>());

            // Judge seated cleanly ON elevated Judge chair (y = 0.78 lifts torso & gavel cleanly above 1.55m bench crest!)
            var judge = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Judge", root.transform, new Vector3(0f, 0.78f, 10.72f), 180f, seated: true);
            marionetteStage.RegisterPuppetActor(judge.GetComponent<MarionetteBindings>());

            // 6 Seated Jurors resting flush ON their 6 Blender Jury Box chairs (2 rows x 3)
            for (int r = 0; r < 2; r++)
            {
                float jx = r == 0 ? 4.55f : 5.65f;
                float jy = r == 0 ? 0f : 0.32f;
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    float jz = 4.6f + c * 1.55f;
                    InstantiateSceneFbx("Vigil_WoodenChair.fbx", $"JuryChair_{idx}", root.transform, new Vector3(jx, jy, jz), new Vector3(0f, -90f, 0f), Vector3.one);
                    var juror = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Court_Juror_{idx}", root.transform, new Vector3(jx, jy, jz), -90f, seated: true);
                    marionetteStage.RegisterPuppetActor(juror.GetComponent<MarionetteBindings>());
                }
            }

            // Left Gallery Front Benches (x = -3.65, seated flush ON bench top y = 0.46m, all 3 framed cleanly in FOV!):
            var galleryRobot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Gallery_RobotWoman", root.transform, new Vector3(-3.65f, 0f, 4.30f), 96f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryRobot.GetComponent<MarionetteBindings>());

            var galleryNurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Gallery_Nurse", root.transform, new Vector3(-3.65f, 0f, 5.75f), 92f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryNurse.GetComponent<MarionetteBindings>());

            var galleryMarie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Gallery_Marie", root.transform, new Vector3(-3.65f, 0f, 7.65f), 98f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryMarie.GetComponent<MarionetteBindings>());

            // Left Gallery Back Benches (x = -5.05): 3 seated spectators
            float[] specZs = { 4.30f, 5.75f, 7.80f };
            for (int sp = 0; sp < specZs.Length; sp++)
            {
                var spec = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Gallery_Spectator_{sp}", root.transform, new Vector3(-5.05f, 0f, specZs[sp]), 90f, seated: true);
                marionetteStage.RegisterPuppetActor(spec.GetComponent<MarionetteBindings>());
            }

            var spawnGo = new GameObject("CourtSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.06f, 0.08f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // ZONE 5: COBALT-STONE PRISON CELL + BARRED MEDITERRANEAN STARRY SKY
        // =========================================================================
        private static GameObject BuildPrisonCellZone(out Transform playerSpawn, out Transform starSkyAnchor)
        {
            var root = new GameObject("Zone_PrisonCell");
            root.transform.position = new Vector3(0f, 0f, 440f);

            var stoneMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PrisonStone");
            var stoneFloorMat = OutstanderModelImporter.GetOrCreatePersistedCanonicalMaterial("Mat_PrisonFloor");
            var starGoldMat = Palette.GetSignatureAccentMaterial("NightStarGold", Palette.SunShaftGold, 2.2f);
            var starWhiteMat = Palette.GetSignatureAccentMaterial("NightStarWhite", Palette.BladeFlareWhite, 2.4f);
            var starCyanMat = Palette.GetSignatureAccentMaterial("NightStarCyan", Palette.TurquoiseSea, 1.9f);
            var moonMat = Palette.GetSignatureAccentMaterial("NightCrescentMoon", Palette.SunShaftGold, 2.1f);
            var nightSeaMat = Palette.GetFacetedWorldMaterial("NightMediterraneanSea", Palette.CellNightBlue, Palette.ScorchedTar, outlineWidth: 0f);

            // Compact Cobalt-Stone Cell Enclosure (5.0m wide x 3.8m tall x 5.4m deep)
            CreateFacetedCube("CellFloor", root.transform, new Vector3(0f, -0.10f, 0f), new Vector3(5.2f, 0.20f, 5.6f), Vector3.zero, stoneFloorMat, keepCollider: true);
            CreateFacetedCube("CellCeiling", root.transform, new Vector3(0f, 3.85f, 0f), new Vector3(5.2f, 0.24f, 5.6f), Vector3.zero, stoneMat, keepCollider: false);
            CreateFacetedCube("CellWallBack", root.transform, new Vector3(0f, 1.90f, -2.7f), new Vector3(5.2f, 3.9f, 0.30f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("CellWallLeft", root.transform, new Vector3(-2.55f, 1.90f, 0f), new Vector3(0.30f, 3.9f, 5.6f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("CellWallRight", root.transform, new Vector3(2.55f, 1.90f, 0f), new Vector3(0.30f, 3.9f, 5.6f), Vector3.zero, stoneMat, keepCollider: true);

            // Vaulted ceiling stone ribs
            for (int r = -1; r <= 1; r++)
            {
                CreateFacetedCube($"CellRib_{r}", root.transform, new Vector3(0f, 3.65f, r * 1.65f), new Vector3(4.9f, 0.22f, 0.24f), Vector3.zero, stoneFloorMat, keepCollider: false);
            }

            // Front Wall (z = +2.65) with REAL OPEN HIGH BARRED WINDOW CUTOUT (x: [-1.22, +1.22], y: [1.50, 3.12])
            CreateFacetedCube("FrontWallLower", root.transform, new Vector3(0f, 0.75f, 2.65f), new Vector3(5.2f, 1.50f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("FrontWallUpper", root.transform, new Vector3(0f, 3.48f, 2.65f), new Vector3(5.2f, 0.74f, 0.36f), Vector3.zero, stoneMat, keepCollider: false);
            CreateFacetedCube("FrontWallPillarL", root.transform, new Vector3(-1.90f, 2.31f, 2.65f), new Vector3(1.40f, 1.64f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("FrontWallPillarR", root.transform, new Vector3( 1.90f, 2.31f, 2.65f), new Vector3(1.40f, 1.64f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);

            // Sculpted Blender Barred Prison Window + WorldInteractable ("prison_window")
            GameObject windowGo = InstantiateSceneFbx("Prison_BarredWindow.fbx", "PrisonBarredWindow", root.transform, new Vector3(0f, 1.50f, 2.62f), Vector3.zero, Vector3.one);
            if (windowGo == null)
            {
                windowGo = new GameObject("PrisonBarredWindow");
                windowGo.transform.SetParent(root.transform, false);
                windowGo.transform.localPosition = new Vector3(0f, 1.50f, 2.62f);
            }
            var winCol = windowGo.AddComponent<BoxCollider>();
            winCol.center = new Vector3(0f, 0.75f, -0.25f);
            winCol.size = new Vector3(2.50f, 2.0f, 0.95f);
            winCol.isTrigger = true;
            windowGo.AddComponent<WorldInteractable>().Configure("prison_window", "仰望铁窗外的地中海星空");

            // Sculpted Blender Wrought-Iron Cot + Folded Blanket & Pillow along left wall
            GameObject cotGo = InstantiateSceneFbx("Prison_IronCot.fbx", "PrisonIronCot", root.transform, new Vector3(-1.82f, 0f, -0.15f), Vector3.zero, Vector3.one);
            if (cotGo != null)
            {
                var cotCol = cotGo.AddComponent<BoxCollider>();
                cotCol.center = new Vector3(0f, 0.42f, 0f);
                cotCol.size = new Vector3(0.96f, 0.84f, 2.05f);
            }

            // NEW V4 Sculpted Cut-Stone Arch Door, Iron-Studded Oak Door & Hexagonal Corridor Lantern on Right Wall (clearly framed in cell view!)
            InstantiateSceneFbx("Prison_StoneDoorAndLantern.fbx", "PrisonStoneDoor", root.transform, new Vector3(2.38f, 0f, 1.08f), new Vector3(0f, -90f, 0f), Vector3.one);

            // Sculpted Blender Chaplain standing clearly between barred window and right-hand Torn Paper choices
            SculptedActorBuilder.CreateActor(ActorArchetype.Chaplain, "Prison_Chaplain", root.transform, new Vector3(0.45f, 0f, 1.35f), -164f, seated: false);

            // Warm Moonbeam Rim Light + Soft Corridor Lantern Fill radiating from sculpted wall lantern
            AddPointLight(root.transform, "PrisonMoonbeamRim", new Vector3(0f, 2.65f, 3.35f), new Color(0.58f, 0.80f, 1.0f), 18f, 14f);
            AddPointLight(root.transform, "PrisonLanternFill", new Vector3(1.85f, 1.88f, 1.68f), new Color(1.0f, 0.82f, 0.50f), 15f, 11f);

            // Blazing Mediterranean Starry Night Dome outside the barred window!
            var skyAnchor = new GameObject("StarSkyAnchor");
            skyAnchor.transform.SetParent(root.transform, false);
            skyAnchor.transform.localPosition = new Vector3(0f, 4.2f, 22f);
            starSkyAnchor = skyAnchor.transform;

            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("MediterraneanNightStar", 0.34f, 0.08f);
            Material[] starMats = { starWhiteMat, starGoldMat, starCyanMat };
            for (int i = 0; i < 68; i++)
            {
                float fi = i + 1f;
                float u = Mathf.Sin(fi * 12.9898f) * 43758.5453f;
                u = u - Mathf.Floor(u);
                float v = Mathf.Cos(fi * 78.233f) * 24634.6345f;
                v = v - Mathf.Floor(v);

                float sx = (u - 0.5f) * 42f;
                float sy = -1.2f + v * 19f;
                float sz = (i % 7) * 2.8f + 4f;
                float sScale = 0.45f + (i % 5) * 0.28f;
                CreateFacetedMesh(
                    $"Star_{i}",
                    skyAnchor.transform,
                    new Vector3(sx, sy, sz),
                    Vector3.one * sScale,
                    new Vector3(i * 19f, i * 31f, i * 11f),
                    starMats[i % starMats.Length],
                    starMesh);
            }

            // Sculpted Crescent Moon Glow + Distant Dark Sea Horizon
            Mesh moonMesh = FacetedMeshFactory.CreateTaperedPrism("NightMoonDisc", 10, 1.45f, 1.45f, 1.45f, 1.45f, 0.25f);
            CreateFacetedMesh("CrescentMoon", skyAnchor.transform, new Vector3(-5.2f, 5.4f, 14f), Vector3.one, new Vector3(82f, 14f, 0f), moonMat, moonMesh);
            CreateFacetedCube("NightSeaHorizon", root.transform, new Vector3(0f, -2.5f, 52f), new Vector3(120f, 0.3f, 80f), Vector3.zero, nightSeaMat, keepCollider: false);

            var spawnGo = new GameObject("PrisonSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(-0.35f, 0.06f, -1.35f);
            spawnGo.transform.localRotation = Quaternion.Euler(0f, 2f, 0f);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // BLENDER FBX INSTANTIATION & SHARED HELPERS
        // =========================================================================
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

        private static void AddPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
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
            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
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
