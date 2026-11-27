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

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Vibrant Mediterranean Day Sky + Twinkling Starry Night Sky
            var daySky = Palette.CreateSkyMaterial(
                Palette.CobaltSky,
                Palette.SunGold,
                Palette.UltramarineShadow,
                Palette.BladeFlareWhite,
                exposure: 1.18f,
                starDensity: 0f);
            var nightSky = Palette.CreateSkyMaterial(
                Palette.CellNightBlue,
                Palette.CobaltSky * 0.42f,
                Palette.ScorchedTar,
                Palette.SunShaftGold,
                exposure: 0.96f,
                starDensity: 1.35f);

            if (daySky != null)
            {
                daySky = PersistAsset(daySky, "Assets/_Project/Settings/VibrantDaySky.mat");
                RenderSettings.skybox = daySky;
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

            // Sculpted First-Person Hands + Cigarette + Faceted Revolver + Animator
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

            // Build ALL 5 Distinct Architectural Stage Zones
            var vigilZone = BuildVigilZone(out Transform vigilSpawn, out Transform nurseAnchor);
            var algiersZone = BuildAlgiersWalkableHubZone(out Transform balconySpawn);
            var beachZone = BuildBeachZone(out Transform beachSpawn);
            var courtZone = BuildCourtroomZone(out Transform courtSpawn, out MarionetteCourtStage marionetteStage, handL, handR);
            var prisonZone = BuildPrisonCellZone(out Transform prisonSpawn, out Transform starSkyAnchor);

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

            return $"Built {ScenePath} cleanly (5 architectural zones + walkable P5 Algiers hub).";
        }

        // =========================================================================
        // FIRST-PERSON SCULPTED HANDS + CIGARETTE + REVOLVER
        // =========================================================================
        private static Transform BuildFirstPersonHands(
            Transform cameraPivot,
            out Transform leftHand,
            out Transform rightHand,
            out FirstPersonHandsAnimator animator)
        {
            var hands = new GameObject("PlayerHands_VisualRoot");
            hands.transform.SetParent(cameraPivot, false);
            // Positioned cleanly ABOVE the compact bottom letterbox bar
            hands.transform.localPosition = new Vector3(0f, -0.25f, 0.44f);
            hands.transform.localScale = Vector3.one * 0.78f;

            var bodyMat = Palette.GetActorBodyMaterial();
            var cuffMat = Palette.GetActorSlateAccentMaterial();
            var emberMat = Palette.GetSignatureAccentMaterial("CigaretteEmber", Palette.NursePureRed, 1.95f);
            var whiteMat = Palette.GetSignatureAccentMaterial("CigarettePaper", Palette.BladeFlareWhite, 1.15f);
            var gunmetalMat = Palette.GetFacetedWorldMaterial("RevolverGunmetal", Palette.GunmetalDark, Palette.UltramarineShadow, skewFactor: 0.25f, desatResistance: 0.4f, outlineWidth: 0.003f);
            var gripMat = Palette.GetFacetedWorldMaterial("RevolverWoodGrip", Palette.RevolverGripWood, Palette.UltramarineShadow, skewFactor: 0.25f, desatResistance: 0.4f, outlineWidth: 0.003f);

            var lHandRoot = BuildSculptedFPHand("LeftHand", hands.transform, new Vector3(-0.27f, -0.02f, 0.05f), new Vector3(12f, 16f, -10f), -1f, bodyMat, cuffMat);
            var rHandRoot = BuildSculptedFPHand("RightHand", hands.transform, new Vector3( 0.27f, -0.02f, 0.05f), new Vector3(12f, -16f, 10f),  1f, bodyMat, cuffMat);

            // Toggleable Cigarette (left hand, held between index & middle fingers)
            Mesh cigMesh = FacetedMeshFactory.CreateTaperedPrism("CigaretteBody", 6, 0.0055f, 0.0055f, 0.0055f, 0.0055f, 0.095f);
            Mesh emberMesh = FacetedMeshFactory.CreateTaperedPrism("CigaretteEmberTip", 6, 0.0060f, 0.0060f, 0.0048f, 0.0048f, 0.018f);
            var cigObj = new GameObject("HeldCigarette");
            cigObj.transform.SetParent(lHandRoot.transform, false);
            cigObj.transform.localPosition = new Vector3(0.032f, 0.032f, 0.115f);
            cigObj.transform.localRotation = Quaternion.Euler(68f, 18f, -12f);
            CreateFacetedMesh("CigarettePaper", cigObj.transform, Vector3.zero, Vector3.one, Vector3.zero, whiteMat, cigMesh);
            CreateFacetedMesh("CigaretteEmber", cigObj.transform, new Vector3(0f, 0.052f, 0f), Vector3.one, Vector3.zero, emberMat, emberMesh);

            // Toggleable Sculpted Faceted Revolver (right hand)
            Mesh revMesh = FacetedMeshFactory.CreateRevolverMesh("SculptedRevolver");
            Mesh gripPlateMesh = FacetedMeshFactory.CreateTaperedPrism("RevolverGripPlate", 4, 0.017f, 0.022f, 0.015f, 0.020f, 0.088f);
            var revObj = new GameObject("HeldRevolver");
            revObj.transform.SetParent(rHandRoot.transform, false);
            revObj.transform.localPosition = new Vector3(-0.012f, 0.036f, 0.095f);
            revObj.transform.localRotation = Quaternion.Euler(-4f, -6f, 4f);
            CreateFacetedMesh("RevolverFrame", revObj.transform, Vector3.zero, Vector3.one, Vector3.zero, gunmetalMat, revMesh);
            CreateFacetedMesh("RevolverGrip", revObj.transform, new Vector3(0f, -0.040f, -0.036f), Vector3.one, new Vector3(22f, 0f, 0f), gripMat, gripPlateMesh);

            animator = hands.AddComponent<FirstPersonHandsAnimator>();
            animator.Initialize(lHandRoot.transform, rHandRoot.transform, cigObj, revObj);
            animator.SetHeldItem(HeldItemMode.None);

            leftHand = lHandRoot.transform;
            rightHand = rHandRoot.transform;
            return hands.transform;
        }

        private static GameObject BuildSculptedFPHand(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            float sideSign,
            Material bodyMat,
            Material cuffMat)
        {
            var handRoot = new GameObject(name);
            handRoot.transform.SetParent(parent, false);
            handRoot.transform.localPosition = localPos;
            handRoot.transform.localRotation = Quaternion.Euler(localEuler);

            Mesh cuffMesh = FacetedMeshFactory.CreateTaperedPrism("FPShirtCuff", 6, 0.038f, 0.030f, 0.044f, 0.034f, 0.14f);
            Mesh palmMesh = FacetedMeshFactory.CreateTaperedPrism("FPHandPalm", 6, 0.036f, 0.018f, 0.043f, 0.020f, 0.105f);
            Mesh fingerMesh = FacetedMeshFactory.CreateTaperedPrism("FPFingerSegment", 6, 0.0085f, 0.0085f, 0.0062f, 0.0062f, 0.068f);
            Mesh thumbMesh = FacetedMeshFactory.CreateTaperedPrism("FPThumbSegment", 6, 0.010f, 0.0095f, 0.0072f, 0.0072f, 0.056f);

            // Forearm shirt cuff extending back toward camera
            CreateFacetedMesh("ShirtCuff", handRoot.transform, new Vector3(0f, -0.012f, -0.095f), Vector3.one, new Vector3(88f, 0f, 0f), cuffMat, cuffMesh);
            // Sculpted palm
            CreateFacetedMesh("Palm", handRoot.transform, new Vector3(0f, 0f, 0.025f), Vector3.one, new Vector3(90f, 0f, 0f), bodyMat, palmMesh);

            // 4 slightly curled angled fingers
            float[] fX = { -0.028f, -0.009f, 0.010f, 0.028f };
            float[] fLenScale = { 0.94f, 1.04f, 0.98f, 0.80f };
            for (int i = 0; i < 4; i++)
            {
                float x = fX[i] * sideSign;
                CreateFacetedMesh(
                    $"Finger_{i}",
                    handRoot.transform,
                    new Vector3(x, -0.006f, 0.098f + (fLenScale[i] - 0.9f) * 0.025f),
                    new Vector3(1f, fLenScale[i], 1f),
                    new Vector3(106f + i * 3f, -sideSign * (i - 1.5f) * 2.5f, 0f),
                    bodyMat,
                    fingerMesh);
            }

            // Opposable thumb on inward edge
            CreateFacetedMesh(
                "Thumb",
                handRoot.transform,
                new Vector3(-sideSign * 0.044f, 0.006f, 0.056f),
                Vector3.one,
                new Vector3(78f, -sideSign * 34f, sideSign * 14f),
                bodyMat,
                thumbMesh);

            return handRoot;
        }

        // =========================================================================
        // ZONE 1: MARENGO NURSING HOME VIGIL ROOM
        // =========================================================================
        private static GameObject BuildVigilZone(out Transform playerSpawn, out Transform nurseAnchor)
        {
            var root = new GameObject("Zone_MarengoVigil");
            root.transform.position = Vector3.zero;

            var wallMat = Palette.GetFacetedWorldMaterial("VigilSaffronWall", Palette.SaffronWall);
            var coralWainscotMat = Palette.GetFacetedWorldMaterial("VigilCoralWainscot", Palette.CoralTerracotta);
            var warmCeilMat = Palette.GetFacetedWorldMaterial("VigilWarmCeiling", Palette.WarmPlaster, outlineWidth: 0.004f);
            var tileTurqMat = Palette.GetFacetedWorldMaterial("VigilTileTurquoise", Palette.TurquoiseSea, outlineWidth: 0.003f);
            var tileCreamMat = Palette.GetFacetedWorldMaterial("VigilTileCream", Palette.CreamTile, outlineWidth: 0.003f);
            var shutterMat = Palette.GetFacetedWorldMaterial("VigilCobaltShutter", Palette.CobaltShutter);
            var coffinMat = Palette.GetFacetedWorldMaterial("AmberCoffin", Palette.AmberCoffin);
            var woodMat = Palette.GetFacetedWorldMaterial("VigilMahoganyWood", Palette.MahoganyWood);
            var brassMat = Palette.GetFacetedWorldMaterial("VigilBrass", Palette.BrassGold);
            var boltMat = Palette.GetSignatureAccentMaterial("CoffinBolts", Palette.BladeFlareWhite, 1.55f);
            var lampMat = Palette.GetSignatureAccentMaterial("LampShade", Palette.SunGold, 1.75f);
            var sunPatchMat = Palette.GetSignatureAccentMaterial("VigilSunShaftPatch", Palette.SunShaftGold, 1.18f);

            // Solid base floor collider + Patterned Turquoise & Warm Cream Checkerboard Tiles (10m x 9m)
            var floorColliderGo = CreateFacetedCube("FloorBaseCollider", root.transform, new Vector3(0f, -0.11f, 0f), new Vector3(10.2f, 0.2f, 9.2f), Vector3.zero, tileCreamMat, keepCollider: true);
            const int tilesX = 10;
            const int tilesZ = 9;
            for (int ix = 0; ix < tilesX; ix++)
            {
                for (int iz = 0; iz < tilesZ; iz++)
                {
                    float tx = -4.5f + ix * 1.0f;
                    float tz = -4.0f + iz * 1.0f;
                    bool turq = ((ix + iz) & 1) == 0;
                    CreateFacetedCube(
                        $"FloorTile_{ix}_{iz}",
                        root.transform,
                        new Vector3(tx, -0.005f, tz),
                        new Vector3(0.985f, 0.02f, 0.985f),
                        Vector3.zero,
                        turq ? tileTurqMat : tileCreamMat,
                        keepCollider: false);
                }
            }

            // Room Enclosure: Saffron Plastered Walls + Coral Wainscoting + Trim Moldings + Coffered Ceiling
            CreateFacetedCube("CeilingSlab", root.transform, new Vector3(0f, 4.35f, 0f), new Vector3(10.2f, 0.2f, 9.2f), Vector3.zero, warmCeilMat, keepCollider: false);
            for (int b = -1; b <= 1; b++)
            {
                CreateFacetedCube($"CeilingBeam_{b}", root.transform, new Vector3(0f, 4.18f, b * 2.6f), new Vector3(10.0f, 0.18f, 0.22f), Vector3.zero, woodMat, keepCollider: false);
            }

            CreateFacetedCube("WallBack", root.transform, new Vector3(0f, 2.15f, 4.5f), new Vector3(10.2f, 4.3f, 0.25f), Vector3.zero, wallMat, keepCollider: true);
            CreateFacetedCube("WallFront", root.transform, new Vector3(0f, 2.15f, -4.5f), new Vector3(10.2f, 4.3f, 0.25f), Vector3.zero, wallMat, keepCollider: true);
            CreateFacetedCube("WallLeft", root.transform, new Vector3(-5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.2f), Vector3.zero, wallMat, keepCollider: true);
            CreateFacetedCube("WallRight", root.transform, new Vector3(5.0f, 2.15f, 0f), new Vector3(0.25f, 4.3f, 9.2f), Vector3.zero, wallMat, keepCollider: true);

            // Coral-terracotta wainscoting panels & mahogany chair-rail trim around all 4 walls
            CreateFacetedCube("WainscotBack", root.transform, new Vector3(0f, 0.58f, 4.35f), new Vector3(9.9f, 1.16f, 0.08f), Vector3.zero, coralWainscotMat, keepCollider: false);
            CreateFacetedCube("WainscotFront", root.transform, new Vector3(0f, 0.58f, -4.35f), new Vector3(9.9f, 1.16f, 0.08f), Vector3.zero, coralWainscotMat, keepCollider: false);
            CreateFacetedCube("WainscotLeft", root.transform, new Vector3(-4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false);
            CreateFacetedCube("WainscotRight", root.transform, new Vector3(4.85f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 8.9f), Vector3.zero, coralWainscotMat, keepCollider: false);

            CreateFacetedCube("TrimRailBack", root.transform, new Vector3(0f, 1.18f, 4.32f), new Vector3(9.9f, 0.08f, 0.12f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("TrimRailLeft", root.transform, new Vector3(-4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("TrimRailRight", root.transform, new Vector3(4.82f, 1.18f, 0f), new Vector3(0.12f, 0.08f, 8.9f), Vector3.zero, woodMat, keepCollider: false);

            // Louvered Cobalt-Blue Shutters with Real Angled Slats + Warm Diagonal Sun Shafts
            Mesh shutterMesh = FacetedMeshFactory.CreateLouveredShutterMesh("VigilLouveredShutter", 1.12f, 2.55f, 12);
            Mesh archFrameMesh = FacetedMeshFactory.CreateArchFrameMesh("VigilWindowArch", 2.35f, 2.85f, 0.24f, 0.18f);

            // Left interactive shutter assembly (WorldInteractable: vigil_shutter)
            var leftShutterGroup = new GameObject("ShutterAssembly_Left");
            leftShutterGroup.transform.SetParent(root.transform, false);
            leftShutterGroup.transform.localPosition = new Vector3(-4.80f, 2.35f, 1.1f);
            leftShutterGroup.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateFacetedMesh("WindowArch_L", leftShutterGroup.transform, new Vector3(0f, -1.35f, 0f), Vector3.one, Vector3.zero, warmCeilMat, archFrameMesh);
            CreateFacetedMesh("ShutterLeaf_L1", leftShutterGroup.transform, new Vector3(-0.56f, 0f, 0.06f), Vector3.one, new Vector3(0f, 14f, 0f), shutterMat, shutterMesh);
            CreateFacetedMesh("ShutterLeaf_L2", leftShutterGroup.transform, new Vector3( 0.56f, 0f, 0.06f), Vector3.one, new Vector3(0f, -14f, 0f), shutterMat, shutterMesh);
            var shutterCol = leftShutterGroup.AddComponent<BoxCollider>();
            shutterCol.size = new Vector3(2.4f, 2.7f, 0.65f);
            shutterCol.isTrigger = true;
            leftShutterGroup.AddComponent<WorldInteractable>().Configure("vigil_shutter", "拨开钴蓝百叶窗");

            // Diagonal sunlit slat patches spilling across floor from left shutters
            for (int s = 0; s < 4; s++)
            {
                CreateFacetedCube($"SunSlatPatch_{s}", root.transform, new Vector3(-2.85f + s * 0.42f, 0.012f, 0.55f + s * 0.35f), new Vector3(0.24f, 0.008f, 1.55f), new Vector3(0f, 18f, 0f), sunPatchMat, keepCollider: false);
            }

            // Right louvered shutter assembly
            var rightShutterGroup = new GameObject("ShutterAssembly_Right");
            rightShutterGroup.transform.SetParent(root.transform, false);
            rightShutterGroup.transform.localPosition = new Vector3(4.80f, 2.35f, 1.1f);
            rightShutterGroup.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            CreateFacetedMesh("WindowArch_R", rightShutterGroup.transform, new Vector3(0f, -1.35f, 0f), Vector3.one, Vector3.zero, warmCeilMat, archFrameMesh);
            CreateFacetedMesh("ShutterLeaf_R1", rightShutterGroup.transform, new Vector3(-0.56f, 0f, 0.06f), Vector3.one, new Vector3(0f, 6f, 0f), shutterMat, shutterMesh);
            CreateFacetedMesh("ShutterLeaf_R2", rightShutterGroup.transform, new Vector3( 0.56f, 0f, 0.06f), Vector3.one, new Vector3(0f, -6f, 0f), shutterMat, shutterMesh);

            // Hanging Pendant Lamp Fixture + 3 Luminous Interior PointLights
            Mesh shadeMesh = FacetedMeshFactory.CreateTaperedPrism("VigilLampShade", 8, 0.46f, 0.46f, 0.14f, 0.14f, 0.34f);
            Mesh cordMesh = FacetedMeshFactory.CreateTaperedPrism("VigilLampCord", 6, 0.022f, 0.022f, 0.022f, 0.022f, 1.15f);
            CreateFacetedMesh("LampCord", root.transform, new Vector3(0f, 3.62f, 1.2f), Vector3.one, Vector3.zero, brassMat, cordMesh);
            CreateFacetedMesh("LampShade", root.transform, new Vector3(0f, 3.00f, 1.2f), Vector3.one, Vector3.zero, lampMat, shadeMesh);
            CreateFacetedMesh("LampBulb", root.transform, new Vector3(0f, 2.86f, 1.2f), new Vector3(0.18f, 0.18f, 0.18f), Vector3.zero, boltMat, FacetedMeshFactory.CreateChiseledHeadMesh("LampBulbMesh"));

            AddPointLight(root.transform, "VigilMainPendantLight", new Vector3(0f, 2.75f, 1.15f), new Color(1.0f, 0.84f, 0.50f), 22f, 16f);
            AddPointLight(root.transform, "VigilFrontWarmFill", new Vector3(0.4f, 2.65f, -1.6f), new Color(1.0f, 0.88f, 0.64f), 15f, 14f);
            AddPointLight(root.transform, "VigilCobaltShutterFill", new Vector3(-3.6f, 2.35f, 1.1f), new Color(0.42f, 0.72f, 1.0f), 10f, 11f);

            // Beveled Hexagonal French Amber Coffin on Angled Mahogany A-Frame Trestles + HDR Bolts
            Mesh coffinMesh = FacetedMeshFactory.CreateBeveledCoffinMesh("FrenchHexCoffin");
            var coffinGo = CreateFacetedMesh("CoffinBody", root.transform, new Vector3(0f, 0.66f, 1.15f), Vector3.one, Vector3.zero, coffinMat, coffinMesh);
            var coffinCol = coffinGo.AddComponent<BoxCollider>();
            coffinCol.center = new Vector3(0f, 0.28f, 0f);
            coffinCol.size = new Vector3(2.22f, 0.60f, 0.88f);
            var screwsTarget = coffinGo.AddComponent<GazeTarget>();
            screwsTarget.Set("CoffinScrews", "未拧紧的亮银色棺木螺丝");
            coffinGo.AddComponent<WorldInteractable>().Configure("vigil_coffin", "查看棺木与螺丝");

            // Two angled A-frame mahogany trestles grounding the coffin to Y=0
            BuildAFrameTrestle(root.transform, "Trestle_L", new Vector3(-0.68f, 0f, 1.15f), woodMat);
            BuildAFrameTrestle(root.transform, "Trestle_R", new Vector3( 0.68f, 0f, 1.15f), woodMat);

            // 6 HDR gleaming coffin lid bolts
            float[] boltX = { -0.82f, -0.25f, 0.78f };
            for (int i = 0; i < boltX.Length; i++)
            {
                CreateFacetedCube($"BoltFront_{i}", root.transform, new Vector3(boltX[i], 1.14f, 0.88f), new Vector3(0.045f, 0.065f, 0.045f), Vector3.zero, boltMat, keepCollider: false);
                CreateFacetedCube($"BoltBack_{i}", root.transform, new Vector3(boltX[i], 1.14f, 1.42f), new Vector3(0.045f, 0.065f, 0.045f), Vector3.zero, boltMat, keepCollider: false);
            }

            // Wooden Chairs + Seated Actors (ZERO floating bodies!)
            Mesh chairMesh = FacetedMeshFactory.CreateWoodenChairMesh("VigilWoodenChair");

            // 1. Nurse behind coffin center (PURE TRUE RED #E60012 horizontal bandage)
            CreateFacetedMesh("Chair_Nurse", root.transform, new Vector3(0f, 0f, 2.48f), Vector3.one, new Vector3(0f, 180f, 0f), woodMat, chairMesh);
            var nurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Actor_Nurse", root.transform, new Vector3(0f, 0f, 2.48f), 180f, seated: true);
            nurse.AddComponent<GazeTarget>().Set("NurseRedBandage", "护士脸上的正红绷带");
            nurse.AddComponent<WorldInteractable>().Configure("vigil_nurse", "凝视守灵护士");
            nurseAnchor = nurse.transform;

            // 2. Caretaker on left + side coffee stool with hot canary-yellow coffee cup
            CreateFacetedMesh("Chair_Caretaker", root.transform, new Vector3(-1.45f, 0f, 2.38f), Vector3.one, new Vector3(0f, 158f, 0f), woodMat, chairMesh);
            var caretaker = SculptedActorBuilder.CreateActor(ActorArchetype.Caretaker, "Actor_Caretaker", root.transform, new Vector3(-1.45f, 0f, 2.38f), 158f, seated: true);
            caretaker.AddComponent<GazeTarget>().Set("YellowCoffeeCup", "看门人的亮黄色热咖啡杯");

            var coffeeStool = new GameObject("VigilCoffeeStool");
            coffeeStool.transform.SetParent(root.transform, false);
            coffeeStool.transform.localPosition = new Vector3(-1.82f, 0f, 1.55f);
            CreateFacetedCube("StoolTop", coffeeStool.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.44f, 0.05f, 0.44f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("StoolLeg", coffeeStool.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.10f, 0.56f, 0.10f), Vector3.zero, woodMat, keepCollider: false);
            var canaryCupMat = Palette.GetSignatureAccentMaterial("StoolCoffeeCup", Palette.AccentCanary, 1.38f);
            Mesh cupMesh = FacetedMeshFactory.CreateTaperedPrism("VigilCoffeeCupMesh", 8, 0.055f, 0.055f, 0.072f, 0.072f, 0.13f);
            CreateFacetedMesh("StoolCanaryCup", coffeeStool.transform, new Vector3(0.06f, 0.65f, 0f), Vector3.one, Vector3.zero, canaryCupMat, cupMesh);
            CreateFacetedMesh("CoffeeThermos", coffeeStool.transform, new Vector3(-0.08f, 0.72f, -0.05f), new Vector3(0.11f, 0.28f, 0.11f), Vector3.zero, brassMat, SculptedActorBuilder.GetTaperedPrismMesh());
            var stoolCol = coffeeStool.AddComponent<BoxCollider>();
            stoolCol.center = new Vector3(0f, 0.45f, 0f);
            stoolCol.size = new Vector3(0.68f, 0.90f, 0.68f);
            coffeeStool.AddComponent<WorldInteractable>().Configure("vigil_coffee", "看门人的热牛奶咖啡");

            // 3. Old Perez on right
            CreateFacetedMesh("Chair_Perez", root.transform, new Vector3(1.45f, 0f, 2.38f), Vector3.one, new Vector3(0f, -158f, 0f), woodMat, chairMesh);
            SculptedActorBuilder.CreateActor(ActorArchetype.Perez, "Actor_Perez", root.transform, new Vector3(1.45f, 0f, 2.38f), -158f, seated: true);

            // 4. Four elderly nursing home friends seated along side walls on wooden chairs!
            Vector3[] elderPositions =
            {
                new Vector3(-3.85f, 0f, -0.2f),
                new Vector3(-3.85f, 0f, 2.2f),
                new Vector3( 3.85f, 0f, -0.2f),
                new Vector3( 3.85f, 0f, 2.2f)
            };
            float[] elderYaws = { 90f, 102f, -90f, -102f };
            for (int i = 0; i < elderPositions.Length; i++)
            {
                CreateFacetedMesh($"Chair_Elder_{i}", root.transform, elderPositions[i], Vector3.one, new Vector3(0f, elderYaws[i], 0f), woodMat, chairMesh);
                SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Actor_Elder_{i}", root.transform, elderPositions[i], elderYaws[i], seated: true);
            }

            var spawnGo = new GameObject("VigilSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.06f, -3.35f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static void BuildAFrameTrestle(Transform parent, string name, Vector3 pos, Material woodMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            CreateFacetedCube("TopBar", go.transform, new Vector3(0f, 0.64f, 0f), new Vector3(0.14f, 0.08f, 0.84f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("LegFront", go.transform, new Vector3(0f, 0.32f, -0.30f), new Vector3(0.11f, 0.68f, 0.10f), new Vector3(14f, 0f, 0f), woodMat, keepCollider: false);
            CreateFacetedCube("LegBack", go.transform, new Vector3(0f, 0.32f,  0.30f), new Vector3(0.11f, 0.68f, 0.10f), new Vector3(-14f, 0f, 0f), woodMat, keepCollider: false);
            CreateFacetedCube("CrossBrace", go.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.08f, 0.07f, 0.68f), Vector3.zero, woodMat, keepCollider: false);
        }

        // =========================================================================
        // ZONE 2: WALKABLE SUNLIT MEDITERRANEAN ALGIERS STREET HUB + P5 3D MARKERS
        // =========================================================================
        private static GameObject BuildAlgiersWalkableHubZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_AlgiersBalcony");
            root.transform.position = Vector3.zero;

            var coralMat = Palette.GetFacetedWorldMaterial("AlgiersCoralFacade", Palette.CoralTerracotta);
            var terracottaDarkMat = Palette.GetFacetedWorldMaterial("AlgiersTerracottaDark", Palette.TerracottaDark);
            var saffronMat = Palette.GetFacetedWorldMaterial("AlgiersSaffronFacade", Palette.SaffronWall);
            var warmPlasterMat = Palette.GetFacetedWorldMaterial("AlgiersWarmPlaster", Palette.WarmPlaster);
            var ochreMat = Palette.GetFacetedWorldMaterial("AlgiersOchrePaving", Palette.WarmOchre, outlineWidth: 0.003f);
            var creamMat = Palette.GetFacetedWorldMaterial("AlgiersCreamStone", Palette.CreamTile, outlineWidth: 0.004f);
            var turqShutterMat = Palette.GetFacetedWorldMaterial("AlgiersTurquoiseShutter", Palette.TurquoiseSea);
            var cobaltShutterMat = Palette.GetFacetedWorldMaterial("AlgiersCobaltShutter", Palette.CobaltShutter);
            var ironMat = Palette.GetFacetedWorldMaterial("AlgiersWroughtIron", Palette.ScorchedTar, skewFactor: 0.25f, outlineWidth: 0.003f);
            var woodMat = Palette.GetFacetedWorldMaterial("AlgiersCafeWood", Palette.MahoganyWood);
            var palmMat = Palette.GetFacetedWorldMaterial("AlgiersPalmEmerald", Palette.PalmEmerald, outlineWidth: 0.004f);
            var trunkMat = Palette.GetFacetedWorldMaterial("AlgiersPalmTrunk", Palette.MahoganyWood);
            var seaMat = Palette.GetFacetedWorldMaterial("AlgiersHarborSea", Palette.TurquoiseSea, Palette.DeepOceanBlue, outlineWidth: 0.002f);
            var deepSeaMat = Palette.GetFacetedWorldMaterial("AlgiersDeepOcean", Palette.DeepOceanBlue, Palette.UltramarineShadow, outlineWidth: 0f);
            var tramRedMat = Palette.GetSignatureAccentMaterial("AlgiersTramRed", Palette.MarieStripeCrimson, 1.18f);
            var tramGoldMat = Palette.GetSignatureAccentMaterial("AlgiersTramGold", Palette.SunGold, 1.18f);
            var sailWhiteMat = Palette.GetSignatureAccentMaterial("HarborSailWhite", Palette.BladeFlareWhite, 1.15f);

            // 1. Fully Walkable Unobstructed Sunlit Plaza Ground Plane (~30m x 24m centered at (0, 0, 105))
            CreateFacetedCube("PlazaGroundCollider", root.transform, new Vector3(0f, -0.10f, 105.0f), new Vector3(32f, 0.20f, 26f), Vector3.zero, warmPlasterMat, keepCollider: true);

            // Decorative sunlit Mediterranean avenue paving bands & curbs (zero collider obstruction!)
            CreateFacetedCube("CenterAvenueBand", root.transform, new Vector3(0f, 0.005f, 105.5f), new Vector3(7.2f, 0.015f, 21.5f), Vector3.zero, ochreMat, keepCollider: false);
            CreateFacetedCube("SidewalkLeft", root.transform, new Vector3(-9.2f, 0.015f, 105.0f), new Vector3(7.6f, 0.03f, 22f), Vector3.zero, creamMat, keepCollider: false);
            CreateFacetedCube("SidewalkRight", root.transform, new Vector3(9.2f, 0.015f, 105.0f), new Vector3(7.6f, 0.03f, 22f), Vector3.zero, creamMat, keepCollider: false);
            CreateFacetedCube("HarborPromenadeStrip", root.transform, new Vector3(0f, 0.02f, 115.6f), new Vector3(28f, 0.04f, 3.2f), Vector3.zero, creamMat, keepCollider: false);

            // Dual Algiers Tram Tracks along left-center avenue (walkable flush with paving)
            CreateFacetedCube("TramTrack_L", root.transform, new Vector3(-3.3f, 0.016f, 106.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("TramTrack_R", root.transform, new Vector3(-1.9f, 0.016f, 106.5f), new Vector3(0.08f, 0.02f, 22f), Vector3.zero, ironMat, keepCollider: false);

            // 2. Ornate South Coral Apartment Building + Iconic Overhanging 2nd-Floor Iron Balcony (z = 94.0)
            CreateFacetedCube("MeursaultApartmentFacade", root.transform, new Vector3(0f, 5.2f, 94.0f), new Vector3(28f, 10.4f, 2.4f), Vector3.zero, coralMat, keepCollider: true);
            CreateFacetedCube("ApartmentRoofCornice", root.transform, new Vector3(0f, 10.55f, 94.2f), new Vector3(28.6f, 0.42f, 2.9f), Vector3.zero, creamMat, keepCollider: false);

            // Iconic overhanging 2nd-floor balcony right above player entrance!
            CreateFacetedCube("OverhangingBalconySlab", root.transform, new Vector3(-1.5f, 4.35f, 96.1f), new Vector3(6.8f, 0.24f, 2.0f), Vector3.zero, saffronMat, keepCollider: false);
            CreateFacetedCube("OverhangingBalconyRail", root.transform, new Vector3(-1.5f, 5.28f, 97.02f), new Vector3(6.8f, 0.08f, 0.08f), Vector3.zero, ironMat, keepCollider: false);
            for (int i = -6; i <= 6; i++)
            {
                CreateFacetedCube($"BalconyBaluster_{i}", root.transform, new Vector3(-1.5f + i * 0.52f, 4.82f, 97.02f), new Vector3(0.045f, 0.90f, 0.045f), Vector3.zero, ironMat, keepCollider: false);
            }
            Mesh shutterMesh = FacetedMeshFactory.CreateLouveredShutterMesh("AlgiersShutter", 0.85f, 2.1f, 9);
            Mesh archDoorMesh = FacetedMeshFactory.CreateArchFrameMesh("AlgiersArchDoor", 2.4f, 3.2f, 0.42f, 0.24f);
            CreateFacetedMesh("BalconyFrenchShutter_L", root.transform, new Vector3(-2.6f, 5.65f, 95.28f), Vector3.one, new Vector3(0f, 22f, 0f), cobaltShutterMat, shutterMesh);
            CreateFacetedMesh("BalconyFrenchShutter_R", root.transform, new Vector3(-0.4f, 5.65f, 95.28f), Vector3.one, new Vector3(0f, -22f, 0f), cobaltShutterMat, shutterMesh);

            // Apartment ground-floor stairwell doorway near Raymond (x=6.2, z=95.3) & main door (x=-1.5, z=95.3)
            CreateFacetedMesh("ApartmentMainArch", root.transform, new Vector3(-1.5f, 0f, 95.35f), Vector3.one, Vector3.zero, creamMat, archDoorMesh);
            CreateFacetedMesh("RaymondStairwellArch", root.transform, new Vector3(6.2f, 0f, 95.35f), Vector3.one, Vector3.zero, creamMat, archDoorMesh);
            CreateFacetedCube("RaymondStairwellRecess", root.transform, new Vector3(6.2f, 1.45f, 95.15f), new Vector3(1.85f, 2.85f, 0.16f), Vector3.zero, terracottaDarkMat, keepCollider: false);

            // 3. West Old Town Coral & Saffron Facades + Old Town Archway (x = -13.8)
            CreateFacetedCube("WestFacadeSouth", root.transform, new Vector3(-13.8f, 5.0f, 99.5f), new Vector3(3.0f, 10.0f, 10.5f), Vector3.zero, saffronMat, keepCollider: true);
            CreateFacetedCube("WestFacadeNorth", root.transform, new Vector3(-13.8f, 4.4f, 109.5f), new Vector3(3.0f, 8.8f, 9.5f), Vector3.zero, coralMat, keepCollider: true);
            CreateFacetedMesh("OldTownArchway", root.transform, new Vector3(-11.8f, 0f, 102.0f), new Vector3(1.15f, 1.15f, 1.15f), new Vector3(0f, 90f, 0f), creamMat, archDoorMesh);
            for (int w = 0; w < 3; w++)
            {
                float wz = 98.5f + w * 4.8f;
                CreateFacetedMesh($"WestShutter_{w}", root.transform, new Vector3(-12.2f, 5.2f, wz), Vector3.one, new Vector3(0f, 90f, 0f), w % 2 == 0 ? cobaltShutterMat : turqShutterMat, shutterMesh);
                CreateFacetedCube($"WestAwning_{w}", root.transform, new Vector3(-11.6f, 3.1f, wz), new Vector3(1.5f, 0.12f, 2.4f), new Vector3(0f, 0f, -18f), w % 2 == 0 ? turqShutterMat : coralMat, keepCollider: false);
            }

            // 4. East Café Céleste Facade + Striped Awning + Bistro Terrace (x = +13.8)
            CreateFacetedCube("EastFacadeCafe", root.transform, new Vector3(13.8f, 4.8f, 105.5f), new Vector3(3.0f, 9.6f, 22.0f), Vector3.zero, saffronMat, keepCollider: true);
            CreateFacetedCube("CafeCelesteAwningBase", root.transform, new Vector3(11.1f, 3.15f, 107.8f), new Vector3(2.8f, 0.14f, 8.8f), new Vector3(0f, 0f, 18f), coralMat, keepCollider: false);
            for (int st = 0; st < 5; st++)
            {
                CreateFacetedCube($"CafeAwningStripe_{st}", root.transform, new Vector3(11.08f, 3.22f, 104.2f + st * 1.8f), new Vector3(2.82f, 0.08f, 0.85f), new Vector3(0f, 0f, 18f), creamMat, keepCollider: false);
            }
            CreateFacetedCube("CafeSignBoard", root.transform, new Vector3(12.22f, 3.95f, 107.5f), new Vector3(0.16f, 0.65f, 4.4f), Vector3.zero, cobaltShutterMat, keepCollider: false);
            for (int w = 0; w < 4; w++)
            {
                float wz = 98.5f + w * 4.6f;
                CreateFacetedMesh($"EastShutter_{w}", root.transform, new Vector3(12.2f, 5.6f, wz), Vector3.one, new Vector3(0f, -90f, 0f), turqShutterMat, shutterMesh);
            }

            // 5. North Vaulted Shipping Office Portico (for Boss at (0.5, 0, 113.0)) + Waterfront Seawall & Turquoise Harbor!
            Mesh porticoArch = FacetedMeshFactory.CreateArchFrameMesh("ShippingPorticoArch", 3.6f, 3.8f, 0.55f, 0.34f);
            CreateFacetedMesh("ShippingOfficePortico", root.transform, new Vector3(0.5f, 0f, 114.6f), Vector3.one, Vector3.zero, creamMat, porticoArch);
            CreateFacetedCube("ShippingOfficeBackWall", root.transform, new Vector3(0.5f, 2.0f, 115.6f), new Vector3(4.0f, 4.0f, 0.45f), Vector3.zero, terracottaDarkMat, keepCollider: true);
            CreateFacetedCube("ShippingOfficeRoof", root.transform, new Vector3(0.5f, 4.05f, 115.0f), new Vector3(4.4f, 0.30f, 1.8f), Vector3.zero, saffronMat, keepCollider: false);

            // Low waterfront balustrade along the harbor edge (z = 117.0, framing turquoise sea with continuous perimeter collider)
            CreateFacetedCube("HarborSeawallLeft", root.transform, new Vector3(-8.5f, 0.52f, 117.0f), new Vector3(11.5f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);
            CreateFacetedCube("HarborSeawallCenter", root.transform, new Vector3(0.5f, 0.52f, 117.0f), new Vector3(7.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);
            CreateFacetedCube("HarborSeawallRight", root.transform, new Vector3(9.2f, 0.52f, 117.0f), new Vector3(11.0f, 1.04f, 0.45f), Vector3.zero, creamMat, keepCollider: true);

            // Vibrant Faceted Turquoise Mediterranean Harbor + Deep Cobalt Horizon + Crisp White Sailboats!
            Mesh harborMesh = FacetedMeshFactory.CreateFacetedOceanGrid("AlgiersHarborWaves", 18, 12, 66f, 36f, 0.24f);
            CreateFacetedMesh("AlgiersHarborWater", root.transform, new Vector3(0f, -0.45f, 135.5f), Vector3.one, Vector3.zero, seaMat, harborMesh);
            CreateFacetedCube("AlgiersDeepSeaHorizon", root.transform, new Vector3(0f, -0.75f, 185f), new Vector3(180f, 0.2f, 75f), Vector3.zero, deepSeaMat, keepCollider: false);

            // 3 charming faceted Mediterranean sailboats out on the turquoise harbor
            Vector3[] boatPos = { new Vector3(-9.5f, -0.2f, 127f), new Vector3(6.5f, -0.2f, 134f), new Vector3(-2.0f, -0.2f, 144f) };
            Mesh hullMesh = FacetedMeshFactory.CreateTaperedPrism("SailboatHull", 6, 0.55f, 1.4f, 0.72f, 1.75f, 0.55f);
            Mesh sailMesh = FacetedMeshFactory.CreateTaperedPrism("SailboatSail", 3, 0.08f, 1.15f, 0.04f, 0.06f, 2.8f);
            for (int b = 0; b < boatPos.Length; b++)
            {
                var boat = new GameObject($"HarborSailboat_{b}");
                boat.transform.SetParent(root.transform, false);
                boat.transform.localPosition = boatPos[b];
                boat.transform.localRotation = Quaternion.Euler(0f, 25f + b * 35f, 0f);
                CreateFacetedMesh("Hull", boat.transform, Vector3.zero, Vector3.one, Vector3.zero, b % 2 == 0 ? coralMat : saffronMat, hullMesh);
                CreateFacetedMesh("Sail", boat.transform, new Vector3(0f, 1.65f, 0f), Vector3.one, Vector3.zero, sailWhiteMat, sailMesh);
            }

            // 6. Detailed Faceted Red-and-Gold Algiers Streetcar (parked cleanly along tracks at (-2.6, 0, 111.0), leaving walkways wide open!)
            BuildAlgiersStreetcar(root.transform, new Vector3(-2.6f, 0f, 111.0f), tramRedMat, tramGoldMat, ironMat, cobaltShutterMat);

            // 7. Sculpted Multi-Frond Emerald Palm Trees framing the plaza perimeter (zero walkway interference!)
            Vector3[] palmPositions =
            {
                new Vector3(-11.2f, 0f, 106.5f),
                new Vector3(-11.2f, 0f, 114.5f),
                new Vector3( 11.4f, 0f, 100.8f),
                new Vector3( 11.4f, 0f, 114.5f)
            };
            for (int p = 0; p < palmPositions.Length; p++)
            {
                BuildSculptedPalmTree(root.transform, $"AlgiersPalm_{p}", palmPositions[p], 5.6f + (p % 2) * 0.7f, trunkMat, palmMat, p * 28f);
            }

            // 8. ALL 7 WALKABLE P5-STYLE EVENT LANDMARKS + OVERHEAD 3D DIAMOND MARKERS!
            Mesh chairMesh = FacetedMeshFactory.CreateWoodenChairMesh("AlgiersBistroChair");
            Mesh bistroTopMesh = FacetedMeshFactory.CreateTaperedPrism("BistroTableTop", 8, 0.46f, 0.46f, 0.48f, 0.48f, 0.06f);
            Mesh p5DiamondMesh = FacetedMeshFactory.CreateFacetedDiamondMesh("P5DiamondMarker", 0.16f, 0.38f);

            // (1) event_marie ("玛丽 · 海滨栈道") at (-7.5, 0, 109.5)
            var marie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Street_Marie", root.transform, new Vector3(-7.5f, 0f, 109.5f), 140f);
            marie.AddComponent<GazeTarget>().Set("MarieStreet", "海滨栈道上穿红橙条纹裙的玛丽");
            marie.AddComponent<WorldInteractable>().Configure("event_marie", "玛丽 · 海滨栈道");
            AddP5EventMarker(root.transform, "event_marie", new Vector3(-7.5f, 2.45f, 109.5f), Palette.MarieStripeOrange, p5DiamondMesh);

            // (2) event_celeste ("塞莱斯特 · 餐馆露台") at (7.2, 0, 105.5)
            BuildBistroTable(root.transform, "CelesteTable", new Vector3(8.25f, 0f, 105.5f), saffronMat, ironMat, bistroTopMesh);
            var celeste = SculptedActorBuilder.CreateActor(ActorArchetype.Celeste, "Street_Celeste", root.transform, new Vector3(7.2f, 0f, 105.5f), -95f);
            celeste.AddComponent<WorldInteractable>().Configure("event_celeste", "塞莱斯特 · 餐馆露台");
            AddP5EventMarker(root.transform, "event_celeste", new Vector3(7.2f, 2.45f, 105.5f), Palette.SunGold, p5DiamondMesh);

            // (3) event_robot ("自动人偶女人 · 餐馆角落") at (9.5, 0, 110.5) seated cleanly ON a café chair!
            CreateFacetedMesh("RobotCafeChair", root.transform, new Vector3(9.5f, 0f, 110.5f), Vector3.one, new Vector3(0f, -125f, 0f), woodMat, chairMesh);
            BuildBistroTable(root.transform, "RobotCafeTable", new Vector3(8.75f, 0f, 109.9f), creamMat, ironMat, bistroTopMesh);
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

            // (7) event_balcony ("公寓露台椅 · 抽烟独思") at (-1.8, 0, 98.2) — sunlit Mediterranean bistro chair + ashtray/cigarette/ledger table
            var balconySpot = new GameObject("Spot_BalconyChair");
            balconySpot.transform.SetParent(root.transform, false);
            balconySpot.transform.localPosition = new Vector3(-1.8f, 0f, 98.2f);
            CreateFacetedMesh("SolitudeChair", balconySpot.transform, new Vector3(-0.42f, 0f, 0f), Vector3.one, new Vector3(0f, 28f, 0f), woodMat, chairMesh);
            BuildBistroTable(balconySpot.transform, "SolitudeTable", new Vector3(0.28f, 0f, 0.12f), saffronMat, ironMat, bistroTopMesh);
            // Ashtray + cigarette pack + June calendar ledger on table
            var emberMat = Palette.GetSignatureAccentMaterial("TableCigEmber", Palette.NursePureRed, 1.7f);
            CreateFacetedCube("JuneCalendarLedger", balconySpot.transform, new Vector3(0.18f, 0.80f, 0.14f), new Vector3(0.28f, 0.03f, 0.34f), new Vector3(0f, -14f, 0f), creamMat, keepCollider: false);
            CreateFacetedCube("Ashtray", balconySpot.transform, new Vector3(0.42f, 0.80f, 0.06f), new Vector3(0.14f, 0.035f, 0.14f), Vector3.zero, cobaltShutterMat, keepCollider: false);
            CreateFacetedCube("TableCigPack", balconySpot.transform, new Vector3(0.38f, 0.805f, 0.24f), new Vector3(0.08f, 0.028f, 0.11f), new Vector3(0f, 22f, 0f), emberMat, keepCollider: false);
            var spotCol = balconySpot.AddComponent<BoxCollider>();
            spotCol.center = new Vector3(0f, 0.65f, 0f);
            spotCol.size = new Vector3(1.45f, 1.30f, 1.15f);
            spotCol.isTrigger = true;
            balconySpot.AddComponent<WorldInteractable>().Configure("event_balcony", "公寓露台椅 · 抽烟独思");
            AddP5EventMarker(root.transform, "event_balcony", new Vector3(-1.8f, 2.45f, 98.2f), Palette.BladeFlareWhite, p5DiamondMesh);

            // Player Spawn at sunlit plaza entrance (0, 0.1, 100.5) facing +Z overlooking the vibrant street, tram, palms & harbor!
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

        private static void BuildBistroTable(Transform parent, string name, Vector3 pos, Material topMat, Material ironMat, Mesh topMesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            CreateFacetedMesh("TableTop", go.transform, new Vector3(0f, 0.76f, 0f), Vector3.one, Vector3.zero, topMat, topMesh);
            CreateFacetedCube("TablePedestal", go.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.08f, 0.74f, 0.08f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("TableBaseX", go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.56f, 0.05f, 0.08f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("TableBaseZ", go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.05f, 0.56f), Vector3.zero, ironMat, keepCollider: false);
        }

        private static void BuildAlgiersStreetcar(Transform parent, Vector3 pos, Material redMat, Material goldMat, Material ironMat, Material windowMat)
        {
            var tram = new GameObject("AlgiersStreetcar");
            tram.transform.SetParent(parent, false);
            tram.transform.localPosition = pos;

            // Lower crimson body + upper sunlit gold cabin + vaulted roof
            CreateFacetedCube("TramLowerHull", tram.transform, new Vector3(0f, 0.88f, 0f), new Vector3(1.88f, 1.10f, 4.9f), Vector3.zero, redMat, keepCollider: true);
            CreateFacetedCube("TramUpperBand", tram.transform, new Vector3(0f, 1.88f, 0f), new Vector3(1.82f, 0.92f, 4.7f), Vector3.zero, goldMat, keepCollider: false);
            CreateFacetedCube("TramRoof", tram.transform, new Vector3(0f, 2.48f, 0f), new Vector3(1.66f, 0.28f, 4.5f), Vector3.zero, goldMat, keepCollider: false);

            // Recessed cobalt windows along both sides
            for (int i = -1; i <= 1; i++)
            {
                float wz = i * 1.25f;
                CreateFacetedCube($"WindowL_{i}", tram.transform, new Vector3(-0.92f, 1.88f, wz), new Vector3(0.06f, 0.62f, 0.92f), Vector3.zero, windowMat, keepCollider: false);
                CreateFacetedCube($"WindowR_{i}", tram.transform, new Vector3( 0.92f, 1.88f, wz), new Vector3(0.06f, 0.62f, 0.92f), Vector3.zero, windowMat, keepCollider: false);
            }
            // Front & back windshields + bumper
            CreateFacetedCube("WindshieldFront", tram.transform, new Vector3(0f, 1.88f, -2.36f), new Vector3(1.38f, 0.64f, 0.06f), Vector3.zero, windowMat, keepCollider: false);
            CreateFacetedCube("BumperFront", tram.transform, new Vector3(0f, 0.38f, -2.55f), new Vector3(1.80f, 0.16f, 0.22f), Vector3.zero, ironMat, keepCollider: false);

            // Roof pantograph trolley pole
            CreateFacetedCube("PantographA", tram.transform, new Vector3(0f, 2.86f, -0.25f), new Vector3(0.06f, 0.68f, 0.06f), new Vector3(28f, 0f, 0f), ironMat, keepCollider: false);
            CreateFacetedCube("PantographB", tram.transform, new Vector3(0f, 2.86f,  0.25f), new Vector3(0.06f, 0.68f, 0.06f), new Vector3(-28f, 0f, 0f), ironMat, keepCollider: false);
            CreateFacetedCube("PantographBar", tram.transform, new Vector3(0f, 3.16f, 0f), new Vector3(1.25f, 0.06f, 0.08f), Vector3.zero, ironMat, keepCollider: false);

            // 4 wheels resting cleanly on tracks
            Mesh wheelMesh = FacetedMeshFactory.CreateTaperedPrism("TramWheel", 8, 0.26f, 0.26f, 0.26f, 0.26f, 0.12f);
            float[] wx = { -0.74f, 0.74f };
            float[] wzs = { -1.45f, 1.45f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    CreateFacetedMesh($"Wheel_{ix}_{iz}", tram.transform, new Vector3(wx[ix], 0.28f, wzs[iz]), Vector3.one, new Vector3(0f, 0f, 90f), ironMat, wheelMesh);
                }
            }
        }

        private static void BuildSculptedPalmTree(Transform parent, string name, Vector3 pos, float height, Material trunkMat, Material frondMat, float yawOffset)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;

            // Segmented gently curving faceted palm trunk
            const int segs = 5;
            float segH = height / segs;
            Mesh segMesh = FacetedMeshFactory.CreateTaperedPrism("PalmTrunkSeg", 6, 0.24f, 0.24f, 0.19f, 0.19f, 1f);
            Vector3 cursor = Vector3.zero;
            for (int s = 0; s < segs; s++)
            {
                float t = s / (float)segs;
                float lean = (s - 1.5f) * 3.2f;
                float scaleR = Mathf.Lerp(1.05f, 0.62f, t);
                CreateFacetedMesh(
                    $"TrunkSeg_{s}",
                    tree.transform,
                    cursor + new Vector3(0f, segH * 0.5f, 0f),
                    new Vector3(scaleR, segH * 1.06f, scaleR),
                    new Vector3(0f, yawOffset, lean),
                    trunkMat,
                    segMesh);
                cursor += new Vector3(-Mathf.Sin(lean * Mathf.Deg2Rad) * segH, segH, 0f);
            }

            // 8 graceful arched faceted emerald fronds radiating from crown
            Mesh frondMesh = FacetedMeshFactory.CreatePalmFrondMesh("AlgiersPalmFrond", 2.45f, 0.62f, 0.85f);
            for (int f = 0; f < 8; f++)
            {
                float ang = f * 45f + yawOffset;
                float pitch = (f % 2 == 0) ? -14f : 4f;
                CreateFacetedMesh($"Frond_{f}", tree.transform, cursor, Vector3.one, new Vector3(pitch, ang, 0f), frondMat, frondMesh);
            }
        }

        // =========================================================================
        // ZONE 3: 42°C BLINDING BEACH CLIMAX
        // =========================================================================
        private static GameObject BuildBeachZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_BlindingBeach");
            root.transform.position = Vector3.zero;

            var sandMat = Palette.GetFacetedWorldMaterial("SunGoldSand", Palette.SunGold, Palette.UltramarineShadow, outlineWidth: 0.003f);
            var seaMat = Palette.GetFacetedWorldMaterial("TurquoiseWaves", Palette.TurquoiseSea, Palette.DeepOceanBlue, outlineWidth: 0.002f);
            var deepSeaMat = Palette.GetFacetedWorldMaterial("DeepMediterraneanSea", Palette.DeepOceanBlue, Palette.UltramarineShadow, outlineWidth: 0f);
            var cliffMat = Palette.GetFacetedWorldMaterial("CoastalCliffTerracotta", Palette.CoralTerracotta, Palette.UltramarineShadow);
            var ochreCliffMat = Palette.GetFacetedWorldMaterial("CoastalCliffOchre", Palette.WarmOchre, Palette.UltramarineShadow);
            var waveFoamMat = Palette.GetSignatureAccentMaterial("WaveFoam", Palette.BladeFlareWhite, 1.22f);
            var sunDiscMat = Palette.GetSignatureAccentMaterial("BlazingBeachSun", Palette.SunShaftGold, 2.2f);
            var starMat = Palette.GetSignatureAccentMaterial("BladeStarburst", Palette.BladeFlareWhite, 2.5f);

            // Undulating Faceted Golden Sand Dunes with MeshCollider for grounded walking
            Mesh duneMesh = FacetedMeshFactory.CreateFacetedTerrainDune("BlindingSandDunes", 22, 24, 42f, 44f, 0.55f);
            var sandGo = CreateFacetedMesh("SandDunes", root.transform, new Vector3(0f, 0f, 10f), Vector3.one, Vector3.zero, sandMat, duneMesh);
            sandGo.AddComponent<MeshCollider>().sharedMesh = duneMesh;

            // Multi-layered Faceted Turquoise Sea + Outer Cobalt Sea + Crisp White HDR Foam Crests
            Mesh oceanMesh = FacetedMeshFactory.CreateFacetedOceanGrid("BlindingTurquoiseSea", 16, 22, 26f, 48f, 0.34f);
            CreateFacetedMesh("SeaTurquoiseLayer", root.transform, new Vector3(-16.5f, 0.10f, 12f), Vector3.one, new Vector3(0f, 0f, -1.5f), seaMat, oceanMesh);
            CreateFacetedCube("SeaCobaltOuter", root.transform, new Vector3(-48f, -0.15f, 14f), new Vector3(44f, 0.25f, 70f), Vector3.zero, deepSeaMat, keepCollider: false);

            Mesh foamCrestMesh = FacetedMeshFactory.CreateTaperedPrism("WaveFoamCrest", 5, 0.35f, 2.1f, 0.14f, 1.8f, 0.32f);
            for (int w = 0; w < 6; w++)
            {
                CreateFacetedMesh(
                    $"WaveFoamCrest_{w}",
                    root.transform,
                    new Vector3(-5.8f - (w % 2) * 1.6f, 0.20f, -2f + w * 4.6f),
                    new Vector3(1.1f, 0.7f, 1.3f),
                    new Vector3(0f, -8f + w * 4f, -14f),
                    waveFoamMat,
                    foamCrestMesh);
            }

            // Angular Ochre & Coral-Terracotta Coastal Cliffs framing the right side & casting shadow over the spring
            CreateFacetedMesh("CoastalCliff_1", root.transform, new Vector3(6.8f, 2.2f, 11.4f), Vector3.one, new Vector3(8f, 22f, -12f), cliffMat,
                FacetedMeshFactory.CreateFacetedRockMesh("CliffRockA", 11, 3.8f, 4.4f, 3.9f));
            CreateFacetedMesh("CoastalCliff_2", root.transform, new Vector3(3.8f, 1.3f, 12.8f), Vector3.one, new Vector3(-6f, 45f, 10f), ochreCliffMat,
                FacetedMeshFactory.CreateFacetedRockMesh("CliffRockB", 23, 2.6f, 2.8f, 2.8f));
            CreateFacetedMesh("CoastalCliff_3", root.transform, new Vector3(5.2f, 4.2f, 14.5f), Vector3.one, new Vector3(14f, -18f, 6f), cliffMat,
                FacetedMeshFactory.CreateFacetedRockMesh("CliffRockC", 37, 4.6f, 5.8f, 4.2f));
            CreateFacetedMesh("CoastalCliff_Overhang", root.transform, new Vector3(2.2f, 2.6f, 11.2f), Vector3.one, new Vector3(0f, 12f, -18f), ochreCliffMat,
                FacetedMeshFactory.CreateFacetedRockMesh("CliffRockOverhang", 51, 2.2f, 1.5f, 2.0f));

            // Blazing Low-Poly Sun Disc high above the beach horizon
            Mesh sunDiscMesh = FacetedMeshFactory.CreateTaperedPrism("BlazingSunDisc", 10, 4.2f, 4.2f, 4.2f, 4.2f, 0.35f);
            CreateFacetedMesh("BlazingSunDisc", root.transform, new Vector3(-6f, 24f, 42f), Vector3.one, new Vector3(72f, -12f, 0f), sunDiscMat, sunDiscMesh);

            // Shaded Spring Pool + Musa / Arab Figure + Razor-Sharp HDR Blade Glint Starburst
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
            CreateFacetedMesh("BladeStarburst", musa.transform, new Vector3(0.24f, 0.98f, 0.38f), Vector3.one, new Vector3(12f, 18f, 15f), starMat, starMesh);
            CreateFacetedCube("BladeFlareH", musa.transform, new Vector3(0.24f, 0.98f, 0.38f), new Vector3(0.82f, 0.025f, 0.025f), new Vector3(0f, 0f, 10f), starMat, keepCollider: false);
            CreateFacetedCube("BladeFlareV", musa.transform, new Vector3(0.24f, 0.98f, 0.38f), new Vector3(0.025f, 0.82f, 0.025f), new Vector3(0f, 0f, 10f), starMat, keepCollider: false);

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

            var saffronWallMat = Palette.GetFacetedWorldMaterial("CourtSaffronWall", Palette.SaffronWall);
            var coralWallMat = Palette.GetFacetedWorldMaterial("CourtCoralWall", Palette.CoralTerracotta);
            var floorMat = Palette.GetFacetedWorldMaterial("CourtCobaltFloor", Palette.CobaltSky, outlineWidth: 0.003f);
            var runnerMat = Palette.GetFacetedWorldMaterial("CourtAisleRunner", Palette.WarmPlaster, outlineWidth: 0.003f);
            var woodMat = Palette.GetFacetedWorldMaterial("CourtMahoganyWood", Palette.MahoganyWood);
            var ceilMat = Palette.GetFacetedWorldMaterial("CourtTurquoiseCeiling", Palette.TurquoiseSea, outlineWidth: 0.004f);
            var windowFrameMat = Palette.GetFacetedWorldMaterial("CourtWindowCobalt", Palette.CobaltShutter);
            var windowGlowMat = Palette.GetSignatureAccentMaterial("CourtWindowSunGlow", Palette.SunShaftGold, 1.35f);
            var scarletTrimMat = Palette.GetSignatureAccentMaterial("CourtLecternScarlet", Palette.ProsecutorScarlet, 1.25f);
            var brassMat = Palette.GetFacetedWorldMaterial("CourtBrass", Palette.BrassGold);

            // Monumental Hall Shell (15m x 5.6m x 17m)
            CreateFacetedCube("CourtFloor", root.transform, new Vector3(0f, -0.10f, 4.5f), new Vector3(15.2f, 0.20f, 17.2f), Vector3.zero, floorMat, keepCollider: true);
            CreateFacetedCube("CourtAisleRunner", root.transform, new Vector3(0f, 0.01f, 4.8f), new Vector3(2.8f, 0.02f, 11.5f), Vector3.zero, runnerMat, keepCollider: false);
            CreateFacetedCube("CourtCeiling", root.transform, new Vector3(0f, 5.65f, 4.5f), new Vector3(15.2f, 0.22f, 17.2f), Vector3.zero, ceilMat, keepCollider: false);

            // Coffered turquoise-and-gold ceiling beams
            for (int c = 0; c < 5; c++)
            {
                CreateFacetedCube($"CofferedBeam_{c}", root.transform, new Vector3(0f, 5.42f, -1.5f + c * 3.2f), new Vector3(14.8f, 0.26f, 0.28f), Vector3.zero, saffronWallMat, keepCollider: false);
            }

            CreateFacetedCube("CourtFrontWall", root.transform, new Vector3(0f, 2.8f, 12.8f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, coralWallMat, keepCollider: true);
            CreateFacetedCube("CourtBackWall", root.transform, new Vector3(0f, 2.8f, -3.8f), new Vector3(15.2f, 5.7f, 0.35f), Vector3.zero, saffronWallMat, keepCollider: true);
            CreateFacetedCube("CourtLeftWall", root.transform, new Vector3(-7.4f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, saffronWallMat, keepCollider: true);
            CreateFacetedCube("CourtRightWall", root.transform, new Vector3(7.4f, 2.8f, 4.5f), new Vector3(0.35f, 5.7f, 17.2f), Vector3.zero, saffronWallMat, keepCollider: true);

            // Mahogany wainscoting + classical pilasters
            CreateFacetedCube("CourtWainscotFront", root.transform, new Vector3(0f, 0.72f, 12.58f), new Vector3(14.8f, 1.44f, 0.12f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("CourtWainscotLeft", root.transform, new Vector3(-7.18f, 0.72f, 4.5f), new Vector3(0.12f, 1.44f, 16.6f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("CourtWainscotRight", root.transform, new Vector3(7.18f, 0.72f, 4.5f), new Vector3(0.12f, 1.44f, 16.6f), Vector3.zero, woodMat, keepCollider: false);

            // Tall Cobalt-Framed Arched Courtroom Windows along left wall + golden sunlight floor patches!
            Mesh courtArchMesh = FacetedMeshFactory.CreateArchFrameMesh("CourtTallWindowArch", 2.0f, 3.4f, 0.26f, 0.20f);
            for (int w = 0; w < 3; w++)
            {
                float wz = 2.4f + w * 3.6f;
                CreateFacetedMesh($"CourtArchWindow_{w}", root.transform, new Vector3(-7.16f, 1.55f, wz), Vector3.one, new Vector3(0f, 90f, 0f), windowFrameMat, courtArchMesh);
                CreateFacetedCube($"WindowSunPane_{w}", root.transform, new Vector3(-7.22f, 3.05f, wz), new Vector3(0.06f, 2.85f, 1.55f), Vector3.zero, windowGlowMat, keepCollider: false);
                CreateFacetedCube($"FloorSunBeamPatch_{w}", root.transform, new Vector3(-2.6f, 0.014f, wz + 0.35f), new Vector3(3.4f, 0.01f, 1.45f), new Vector3(0f, 14f, 0f), windowGlowMat, keepCollider: false);
            }

            // 4 Strong Interior PointLights so walls, benches, jury box, and faces glow vividly (NEVER muddy/dark!)
            AddPointLight(root.transform, "CourtCenterStageLight", new Vector3(0.6f, 4.55f, 4.6f), new Color(1.0f, 0.87f, 0.56f), 28f, 20f);
            AddPointLight(root.transform, "CourtJudgeDaisLight", new Vector3(0f, 4.65f, 9.6f), new Color(1.0f, 0.85f, 0.54f), 22f, 18f);
            AddPointLight(root.transform, "CourtGalleryFillLight", new Vector3(-4.2f, 4.10f, 5.6f), new Color(1.0f, 0.90f, 0.65f), 20f, 16f);
            AddPointLight(root.transform, "CourtJuryBoxFillLight", new Vector3(4.6f, 4.10f, 6.2f), new Color(1.0f, 0.88f, 0.62f), 20f, 16f);

            // Wooden Defendant Dock directly in front of player (WorldInteractable: court_dock)
            var dockGo = new GameObject("DefendantDock");
            dockGo.transform.SetParent(root.transform, false);
            dockGo.transform.localPosition = new Vector3(0f, 0f, 0.72f);
            CreateFacetedCube("DockRailFront", dockGo.transform, new Vector3(0f, 1.12f, 0f), new Vector3(2.45f, 0.12f, 0.16f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("DockPanelFront", dockGo.transform, new Vector3(0f, 0.54f, 0f), new Vector3(2.35f, 1.08f, 0.10f), Vector3.zero, woodMat, keepCollider: true);
            CreateFacetedCube("DockSideL", dockGo.transform, new Vector3(-1.18f, 0.54f, -0.55f), new Vector3(0.10f, 1.08f, 1.15f), Vector3.zero, woodMat, keepCollider: true);
            CreateFacetedCube("DockSideR", dockGo.transform, new Vector3( 1.18f, 0.54f, -0.55f), new Vector3(0.10f, 1.08f, 1.15f), Vector3.zero, woodMat, keepCollider: true);
            var dockCol = dockGo.AddComponent<BoxCollider>();
            dockCol.center = new Vector3(0f, 0.95f, 0f);
            dockCol.size = new Vector3(2.4f, 0.75f, 0.48f);
            dockCol.isTrigger = true;
            dockGo.AddComponent<WorldInteractable>().Configure("court_dock", "握紧木质被告栏");

            // Elevated Judge Dais + Carved Judge Bench + Gavel + Tall Wooden Judge Chair
            Mesh chairMesh = FacetedMeshFactory.CreateWoodenChairMesh("CourtWoodenChair");
            CreateFacetedCube("JudgeDaisStep", root.transform, new Vector3(0f, 0.22f, 10.3f), new Vector3(4.8f, 0.44f, 2.8f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("JudgeBenchDesk", root.transform, new Vector3(0f, 1.02f, 9.55f), new Vector3(3.8f, 1.20f, 0.95f), Vector3.zero, woodMat, keepCollider: true);
            CreateFacetedCube("JudgeGavelBlock", root.transform, new Vector3(0.75f, 1.66f, 9.52f), new Vector3(0.24f, 0.08f, 0.24f), Vector3.zero, brassMat, keepCollider: false);
            CreateFacetedCube("JudgeGavelHandle", root.transform, new Vector3(0.62f, 1.72f, 9.52f), new Vector3(0.32f, 0.045f, 0.045f), new Vector3(0f, 22f, 0f), woodMat, keepCollider: false);
            CreateFacetedMesh("JudgeChair", root.transform, new Vector3(0f, 0.44f, 10.45f), new Vector3(1.12f, 1.15f, 1.12f), new Vector3(0f, 180f, 0f), woodMat, chairMesh);

            // Prosecutor's Draped Lectern / Podium on right-center
            CreateFacetedCube("ProsecutorLecternBody", root.transform, new Vector3(1.55f, 0.62f, 3.85f), new Vector3(0.95f, 1.24f, 0.62f), new Vector3(0f, -18f, 0f), woodMat, keepCollider: true);
            CreateFacetedCube("ProsecutorLecternTop", root.transform, new Vector3(1.55f, 1.26f, 3.85f), new Vector3(1.08f, 0.08f, 0.72f), new Vector3(12f, -18f, 0f), woodMat, keepCollider: false);
            CreateFacetedCube("ProsecutorLecternDrape", root.transform, new Vector3(1.44f, 0.78f, 3.54f), new Vector3(0.76f, 0.72f, 0.06f), new Vector3(0f, -18f, 0f), scarletTrimMat, keepCollider: false);

            // Tiered Wooden Jury Box on far right (2 rows x 3 chairs = 6 grounded wooden chairs!)
            CreateFacetedCube("JuryBoxFrontRail", root.transform, new Vector3(3.85f, 0.56f, 6.2f), new Vector3(0.14f, 1.12f, 5.2f), Vector3.zero, woodMat, keepCollider: true);
            CreateFacetedCube("JuryBoxTierBack", root.transform, new Vector3(5.65f, 0.16f, 6.2f), new Vector3(1.35f, 0.32f, 5.2f), Vector3.zero, woodMat, keepCollider: false);

            // Two Long Wooden Gallery Benches on left (seat top cleanly at y = 0.45m!)
            Mesh galleryBenchMesh = FacetedMeshFactory.CreateBenchMesh("CourtGalleryBench", 5.6f);
            CreateFacetedMesh("GalleryBench_Front", root.transform, new Vector3(-3.65f, 0f, 5.8f), Vector3.one, new Vector3(0f, 90f, 0f), woodMat, galleryBenchMesh);
            CreateFacetedMesh("GalleryBench_Back", root.transform, new Vector3(-4.95f, 0f, 5.8f), Vector3.one, new Vector3(0f, 90f, 0f), woodMat, galleryBenchMesh);

            // Marionette Rigging Stage (overhead beams + cross-paddles + silver strings)
            marionetteStage = root.AddComponent<MarionetteCourtStage>();
            marionetteStage.Initialize(root.transform, handL, handR);

            // Prosecutor standing behind draped lectern pointing at player in DEEP BLOOD-SCARLET (#9E0B0F) sash
            var prosecutor = SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Court_Prosecutor", root.transform, new Vector3(1.72f, 0f, 4.48f), -162f, seated: false);
            prosecutor.AddComponent<GazeTarget>().Set("ProsecutorScarletSash", "检察官的深猩红色司法绶带");
            marionetteStage.RegisterPuppetActor(prosecutor.GetComponent<MarionetteBindings>());

            // Judge seated cleanly ON elevated Judge chair (y = 0.44 matches dais!)
            var judge = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Judge", root.transform, new Vector3(0f, 0.44f, 10.45f), 180f, seated: true);
            marionetteStage.RegisterPuppetActor(judge.GetComponent<MarionetteBindings>());

            // 6 Seated Jurors resting cleanly ON their 6 wooden Jury Box chairs (2 rows x 3)
            for (int r = 0; r < 2; r++)
            {
                float jx = r == 0 ? 4.55f : 5.65f;
                float jy = r == 0 ? 0f : 0.32f;
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    float jz = 4.6f + c * 1.55f;
                    CreateFacetedMesh($"JuryChair_{idx}", root.transform, new Vector3(jx, jy, jz), Vector3.one, new Vector3(0f, -90f, 0f), woodMat, chairMesh);
                    var juror = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Court_Juror_{idx}", root.transform, new Vector3(jx, jy, jz), -90f, seated: true);
                    marionetteStage.RegisterPuppetActor(juror.GetComponent<MarionetteBindings>());
                }
            }

            // Left Gallery Front Bench (x = -3.65, seated cleanly ON bench top y = 0.45, feet on floor y = 0!):
            // Robot Woman (canary hat), Nurse (pure red bandage), Marie (orange/crimson striped dress)
            var galleryRobot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Gallery_RobotWoman", root.transform, new Vector3(-3.65f, 0f, 4.2f), 94f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryRobot.GetComponent<MarionetteBindings>());

            var galleryNurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Gallery_Nurse", root.transform, new Vector3(-3.65f, 0f, 5.8f), 92f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryNurse.GetComponent<MarionetteBindings>());

            var galleryMarie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Gallery_Marie", root.transform, new Vector3(-3.65f, 0f, 7.4f), 98f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryMarie.GetComponent<MarionetteBindings>());

            // Left Gallery Back Bench (x = -4.95): 3 seated spectators
            for (int sp = 0; sp < 3; sp++)
            {
                var spec = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Gallery_Spectator_{sp}", root.transform, new Vector3(-4.95f, 0f, 4.3f + sp * 1.5f), 90f, seated: true);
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

            var stoneMat = Palette.GetFacetedWorldMaterial("PrisonCobaltStone", Palette.PrisonStone, Palette.CellNightBlue, outlineWidth: 0.005f);
            var stoneFloorMat = Palette.GetFacetedWorldMaterial("PrisonFloorStone", Palette.UltramarineShadow, Palette.CellNightBlue, outlineWidth: 0.003f);
            var ironMat = Palette.GetFacetedWorldMaterial("PrisonBarIron", Palette.PrisonIron, Palette.ScorchedTar, skewFactor: 0.25f, outlineWidth: 0.004f);
            var woodMat = Palette.GetFacetedWorldMaterial("PrisonDoorWood", Palette.MahoganyWood, Palette.CellNightBlue);
            var blanketMat = Palette.GetActorBodyMaterial();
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

            // Front Wall (z = +2.65) with REAL OPEN HIGH BARRED WINDOW CUTOUT (x: [-1.15, +1.15], y: [1.55, 3.05])
            CreateFacetedCube("FrontWallLower", root.transform, new Vector3(0f, 0.775f, 2.65f), new Vector3(5.2f, 1.55f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("FrontWallUpper", root.transform, new Vector3(0f, 3.45f, 2.65f), new Vector3(5.2f, 0.80f, 0.36f), Vector3.zero, stoneMat, keepCollider: false);
            CreateFacetedCube("FrontWallPillarL", root.transform, new Vector3(-1.875f, 2.30f, 2.65f), new Vector3(1.45f, 1.50f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("FrontWallPillarR", root.transform, new Vector3( 1.875f, 2.30f, 2.65f), new Vector3(1.45f, 1.50f, 0.36f), Vector3.zero, stoneMat, keepCollider: true);
            CreateFacetedCube("WindowSill", root.transform, new Vector3(0f, 1.54f, 2.58f), new Vector3(2.45f, 0.12f, 0.52f), Vector3.zero, stoneFloorMat, keepCollider: false);

            // Iron Bars + WorldInteractable ("prison_window")
            var windowInteract = new GameObject("PrisonBarredWindow");
            windowInteract.transform.SetParent(root.transform, false);
            windowInteract.transform.localPosition = new Vector3(0f, 2.30f, 2.62f);
            for (int b = -3; b <= 3; b++)
            {
                CreateFacetedCube($"IronBarV_{b}", windowInteract.transform, new Vector3(b * 0.32f, 0f, 0f), new Vector3(0.045f, 1.52f, 0.045f), Vector3.zero, ironMat, keepCollider: false);
            }
            CreateFacetedCube("IronBarH_1", windowInteract.transform, new Vector3(0f, -0.35f, 0f), new Vector3(2.32f, 0.045f, 0.055f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("IronBarH_2", windowInteract.transform, new Vector3(0f,  0.35f, 0f), new Vector3(2.32f, 0.045f, 0.055f), Vector3.zero, ironMat, keepCollider: false);
            var winCol = windowInteract.AddComponent<BoxCollider>();
            winCol.center = new Vector3(0f, -0.25f, -0.25f);
            winCol.size = new Vector3(2.45f, 2.0f, 0.95f);
            winCol.isTrigger = true;
            windowInteract.AddComponent<WorldInteractable>().Configure("prison_window", "仰望铁窗外的地中海星空");

            // Iron Cot + Folded Cool-Grey Blanket along left wall
            CreateFacetedCube("IronCotFrame", root.transform, new Vector3(-1.78f, 0.42f, -0.15f), new Vector3(0.92f, 0.10f, 2.05f), Vector3.zero, ironMat, keepCollider: true);
            CreateFacetedCube("IronCotHeadboard", root.transform, new Vector3(-1.78f, 0.72f, -1.16f), new Vector3(0.92f, 0.70f, 0.06f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("IronCotLegFL", root.transform, new Vector3(-2.18f, 0.21f,  0.82f), new Vector3(0.06f, 0.42f, 0.06f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("IronCotLegFR", root.transform, new Vector3(-1.38f, 0.21f,  0.82f), new Vector3(0.06f, 0.42f, 0.06f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("CotMattress", root.transform, new Vector3(-1.78f, 0.54f, -0.15f), new Vector3(0.86f, 0.14f, 1.96f), Vector3.zero, blanketMat, keepCollider: false);
            CreateFacetedCube("CotPillow", root.transform, new Vector3(-1.78f, 0.65f, -0.82f), new Vector3(0.56f, 0.12f, 0.34f), new Vector3(8f, 0f, 0f), blanketMat, keepCollider: false);

            // Heavy Iron-Studded Cell Door on right wall
            CreateFacetedCube("CellDoor", root.transform, new Vector3(2.38f, 1.15f, -0.35f), new Vector3(0.12f, 2.30f, 1.15f), Vector3.zero, woodMat, keepCollider: false);
            CreateFacetedCube("CellDoorBandTop", root.transform, new Vector3(2.31f, 1.85f, -0.35f), new Vector3(0.04f, 0.12f, 1.12f), Vector3.zero, ironMat, keepCollider: false);
            CreateFacetedCube("CellDoorBandBot", root.transform, new Vector3(2.31f, 0.45f, -0.35f), new Vector3(0.04f, 0.12f, 1.12f), Vector3.zero, ironMat, keepCollider: false);

            // Chaplain standing near cell door facing player
            SculptedActorBuilder.CreateActor(ActorArchetype.Chaplain, "Prison_Chaplain", root.transform, new Vector3(1.38f, 0f, 0.85f), -126f, seated: false);

            // Warm Moonbeam Rim Light + Soft Corridor Lantern Fill so cell & Chaplain read vividly
            AddPointLight(root.transform, "PrisonMoonbeamRim", new Vector3(0f, 2.65f, 3.35f), new Color(0.58f, 0.80f, 1.0f), 18f, 14f);
            AddPointLight(root.transform, "PrisonLanternFill", new Vector3(1.45f, 2.45f, -0.65f), new Color(1.0f, 0.82f, 0.52f), 13f, 11f);

            // Blazing Mediterranean Starry Night Dome outside the barred window!
            var skyAnchor = new GameObject("StarSkyAnchor");
            skyAnchor.transform.SetParent(root.transform, false);
            skyAnchor.transform.localPosition = new Vector3(0f, 4.2f, 22f);
            starSkyAnchor = skyAnchor.transform;

            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("MediterraneanNightStar", 0.34f, 0.08f);
            Material[] starMats = { starWhiteMat, starGoldMat, starCyanMat };
            for (int i = 0; i < 68; i++)
            {
                // Deterministic golden-angle dome distribution visible directly through the high window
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
            spawnGo.transform.localPosition = new Vector3(-0.25f, 0.06f, -1.05f);
            spawnGo.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
            playerSpawn = spawnGo.transform;
            return root;
        }

        // =========================================================================
        // SHARED HELPERS & COLLISION-SAFE ASSET PERSISTENCE
        // =========================================================================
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

            // Also ensure MeshColliders referencing procedural meshes point to persisted assets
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
