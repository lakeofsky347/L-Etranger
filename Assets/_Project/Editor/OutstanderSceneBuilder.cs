using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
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
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Scenes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Meshes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skybox materials from Palette
            var daySky = Palette.CreateSkyMaterial(Palette.CobaltSky, Palette.SunGold, Palette.UltramarineShadow, Palette.BladeFlareWhite, 1.15f);
            var nightSky = Palette.CreateSkyMaterial(Palette.CellNightBlue, Palette.CobaltSky * 0.45f, Palette.ScorchedTar, Palette.ActorCoolSlate, 0.7f);
            if (daySky != null)
            {
                daySky = PersistAsset(daySky, "Assets/_Project/Settings/VibrantDaySky.mat");
                RenderSettings.skybox = daySky;
            }
            if (nightSky != null)
            {
                nightSky = PersistAsset(nightSky, "Assets/_Project/Settings/StarryNightSky.mat");
            }

            // Palette-derived Gradient Ambient Lighting (per scene-lighting.md)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CobaltSky * 0.55f;
            RenderSettings.ambientEquatorColor = Palette.SaffronWall * 0.35f;
            RenderSettings.ambientGroundColor = Palette.UltramarineShadow * 0.65f;

            // Main Directional Key Light
            var lightGo = new GameObject("Sun Key Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.92f, 0.76f);
            dirLight.intensity = 1.35f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(44f, -38f, 0f);

            // Global Volume
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/GlobalVolumeProfile.asset");
            if (profile != null) volume.sharedProfile = profile;

            // Main Camera + CinemachineBrain (no Deoccluder indoors)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 300f;
            var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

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
            var lens = vcam.Lens;
            lens.FieldOfView = 60f;
            vcam.Lens = lens;

            // First-person slender cool grey-white hands (unbound & stringless by default!)
            var handsRoot = BuildFirstPersonHands(pivotGo.transform, out Transform handL, out Transform handR);

            var ordeal = playerGo.AddComponent<OrdealController>();
            var fps = playerGo.AddComponent<MeursaultFirstPersonController>();
            fps.Initialize(vcam, pivotGo.transform, handsRoot, ordeal);

            // Build 4 Distinct Stage Zones
            var vigilZone = BuildVigilZone(out Transform vigilSpawn, out Transform nurseAnchor);
            var algiersZone = BuildAlgiersBalconyZone(out Transform balconySpawn);
            var beachZone = BuildBeachZone(out Transform beachSpawn);
            var courtZone = BuildCourtroomZone(out Transform courtSpawn, out MarionetteCourtStage marionetteStage, handL, handR);

            // Game Director & Systems
            var sysGo = new GameObject("OutstanderDirector");
            var vertigo = sysGo.AddComponent<VertigoDistortionDirector>();
            vertigo.Initialize(volume, vcam, 60f);

            var gaze = sysGo.AddComponent<GazeTracker>();
            var ui = sysGo.AddComponent<OutstanderUI>();
            ui.BuildUI(cam);

            var director = sysGo.AddComponent<OutstanderGameDirector>();
            director.vigilPlayerSpawn = vigilSpawn;
            director.vigilNurseTransform = nurseAnchor;
            director.balconyPlayerSpawn = balconySpawn;
            director.beachPlayerSpawn = beachSpawn;
            director.courtPlayerSpawn = courtSpawn;
            director.vigilRoot = vigilZone.transform;
            director.algiersRoot = algiersZone.transform;
            director.beachRoot = beachZone.transform;
            director.courtRoot = courtZone.transform;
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

            gaze.Initialize(pivotGo.transform, director.Engine);

            // EventSystem for Input System UI
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            PersistSceneMeshesAndMaterials();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            return $"Built {ScenePath} cleanly.";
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
            var meshMap = new System.Collections.Generic.Dictionary<Mesh, Mesh>();
            var matMap = new System.Collections.Generic.Dictionary<Material, Material>();

            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var m = mf.sharedMesh;
                if (m == null || AssetDatabase.Contains(m)) continue;
                if (!meshMap.TryGetValue(m, out var saved))
                {
                    string safeName = string.IsNullOrEmpty(m.name) ? "ProceduralMesh" : m.name.Replace(" ", "_");
                    saved = PersistAsset(Object.Instantiate(m), $"Assets/_Project/Meshes/{safeName}.asset");
                    meshMap[m] = saved;
                }
                mf.sharedMesh = saved;
            }

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null || AssetDatabase.Contains(mat)) continue;
                    if (!matMap.TryGetValue(mat, out var saved))
                    {
                        string safeName = string.IsNullOrEmpty(mat.name) ? $"Mat_{matMap.Count}" : mat.name.Replace(" ", "_");
                        saved = PersistAsset(new Material(mat), $"Assets/_Project/Materials/{safeName}.mat");
                        matMap[mat] = saved;
                    }
                    mats[i] = saved;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static Transform BuildFirstPersonHands(Transform cameraPivot, out Transform leftHand, out Transform rightHand)
        {
            var hands = new GameObject("PlayerHands_VisualRoot");
            hands.transform.SetParent(cameraPivot, false);
            hands.transform.localPosition = new Vector3(0f, -0.22f, 0.48f);

            var bodyMat = Palette.GetActorBodyMaterial();
            var emberMat = Palette.GetSignatureAccentMaterial("CigaretteEmber", Palette.NursePureRed, 1.8f);
            var whiteMat = Palette.GetSignatureAccentMaterial("CigarettePaper", Palette.BladeFlareWhite, 1.1f);

            var lHand = CreateFacetedCube("LeftHand", hands.transform, new Vector3(-0.24f, 0.02f, 0.06f), new Vector3(0.08f, 0.045f, 0.16f), new Vector3(8f, 8f, -6f), bodyMat);
            var rHand = CreateFacetedCube("RightHand", hands.transform, new Vector3(0.24f, 0.02f, 0.06f), new Vector3(0.08f, 0.045f, 0.16f), new Vector3(8f, -8f, 6f), bodyMat);

            // Subtle cigarette on left hand (for Algiers balcony look)
            var cig = CreateFacetedCube("Cigarette", lHand.transform, new Vector3(0.02f, 0.04f, 0.09f), new Vector3(0.015f, 0.015f, 0.10f), new Vector3(-22f, 12f, 0f), whiteMat);
            CreateFacetedCube("EmberTip", cig.transform, new Vector3(0f, 0f, 0.55f), new Vector3(1.1f, 1.1f, 0.25f), Vector3.zero, emberMat);

            leftHand = lHand.transform;
            rightHand = rHand.transform;
            return hands.transform;
        }

        private static GameObject BuildVigilZone(out Transform playerSpawn, out Transform nurseAnchor)
        {
            var root = new GameObject("Zone_MarengoVigil");
            root.transform.position = Vector3.zero;

            var wallMat = Palette.GetFacetedWorldMaterial("VigilWarmWall", Palette.SaffronWall);
            var coralWallMat = Palette.GetFacetedWorldMaterial("VigilCoralTrim", Palette.CoralTerracotta);
            var floorMat = Palette.GetFacetedWorldMaterial("VigilTurquoiseTile", Palette.TurquoiseSea);
            var shutterMat = Palette.GetFacetedWorldMaterial("CobaltShutter", Palette.CobaltShutter);
            var coffinMat = Palette.GetFacetedWorldMaterial("AmberCoffin", Palette.AmberCoffin);
            var woodMat = Palette.GetFacetedWorldMaterial("TrestleWood", Palette.MahoganyWood);
            var boltMat = Palette.GetSignatureAccentMaterial("CoffinBolts", Palette.BladeFlareWhite, 1.45f);

            // Spacious room (10m x 4.2m x 9m)
            CreateFacetedCube("Floor", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 9f), Vector3.zero, floorMat);
            CreateFacetedCube("Ceiling", root.transform, new Vector3(0f, 4.3f, 0f), new Vector3(10f, 0.2f, 9f), Vector3.zero, wallMat);
            CreateFacetedCube("WallBack", root.transform, new Vector3(0f, 2.1f, 4.5f), new Vector3(10f, 4.2f, 0.25f), Vector3.zero, wallMat);
            CreateFacetedCube("WallFront", root.transform, new Vector3(0f, 2.1f, -4.5f), new Vector3(10f, 4.2f, 0.25f), Vector3.zero, wallMat);
            CreateFacetedCube("WallLeft", root.transform, new Vector3(-5f, 2.1f, 0f), new Vector3(0.25f, 4.2f, 9f), Vector3.zero, coralWallMat);
            CreateFacetedCube("WallRight", root.transform, new Vector3(5f, 2.1f, 0f), new Vector3(0.25f, 4.2f, 9f), Vector3.zero, coralWallMat);

            // Cobalt-blue louvered shutters
            CreateFacetedCube("ShutterLeft", root.transform, new Vector3(-4.82f, 2.2f, 1.2f), new Vector3(0.14f, 2.6f, 2.0f), Vector3.zero, shutterMat);
            CreateFacetedCube("ShutterRight", root.transform, new Vector3(4.82f, 2.2f, 1.2f), new Vector3(0.14f, 2.6f, 2.0f), Vector3.zero, shutterMat);

            // Hanging lamp + warm indoor amber light + cool cobalt shutter rim light
            var lampMat = Palette.GetSignatureAccentMaterial("LampShade", Palette.SunGold, 1.6f);
            CreateFacetedCube("LampCord", root.transform, new Vector3(0f, 3.65f, 1.2f), new Vector3(0.04f, 1.1f, 0.04f), Vector3.zero, woodMat);
            CreateFacetedCube("LampShade", root.transform, new Vector3(0f, 3.05f, 1.2f), new Vector3(0.75f, 0.28f, 0.75f), new Vector3(0f, 45f, 0f), lampMat);

            var warmLampLightGo = new GameObject("VigilWarmLampLight");
            warmLampLightGo.transform.SetParent(root.transform, false);
            warmLampLightGo.transform.localPosition = new Vector3(0f, 2.7f, 1.1f);
            var warmLamp = warmLampLightGo.AddComponent<Light>();
            warmLamp.type = LightType.Point;
            warmLamp.color = new Color(1.0f, 0.80f, 0.45f);
            warmLamp.intensity = 16f;
            warmLamp.range = 14f;

            var shutterBlueLightGo = new GameObject("VigilCobaltShutterLight");
            shutterBlueLightGo.transform.SetParent(root.transform, false);
            shutterBlueLightGo.transform.localPosition = new Vector3(-3.8f, 2.1f, 1.2f);
            var blueLight = shutterBlueLightGo.AddComponent<Light>();
            blueLight.type = LightType.Point;
            blueLight.color = Palette.CobaltSky;
            blueLight.intensity = 8f;
            blueLight.range = 9f;

            // Full-scale 2.1m adult amber coffin on two trestles with glinting bolts (GazeTarget!)
            var coffin = CreateFacetedCube("CoffinBody", root.transform, new Vector3(0f, 0.88f, 1.2f), new Vector3(2.15f, 0.48f, 0.78f), Vector3.zero, coffinMat);
            var screwsTarget = coffin.AddComponent<GazeTarget>();
            screwsTarget.targetId = "CoffinScrews";
            screwsTarget.displayLabel = "未拧紧的亮银色棺木螺丝";

            CreateFacetedCube("Trestle_L", root.transform, new Vector3(-0.72f, 0.34f, 1.2f), new Vector3(0.18f, 0.68f, 0.72f), Vector3.zero, woodMat);
            CreateFacetedCube("Trestle_R", root.transform, new Vector3(0.72f, 0.34f, 1.2f), new Vector3(0.18f, 0.68f, 0.72f), Vector3.zero, woodMat);
            for (int i = -1; i <= 1; i++)
            {
                CreateFacetedCube($"Bolt_{i}", root.transform, new Vector3(i * 0.78f, 1.15f, 0.85f), new Vector3(0.05f, 0.06f, 0.05f), Vector3.zero, boltMat);
            }

            // Three 8-head slender cool grey-white actors behind far side of coffin
            var nurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Actor_Nurse", root.transform, new Vector3(0f, 0f, 2.35f), 180f, seated: true);
            var nurseGaze = nurse.AddComponent<GazeTarget>();
            nurseGaze.targetId = "NurseRedBandage";
            nurseGaze.displayLabel = "护士脸上的正红绷带";
            nurseAnchor = nurse.transform;

            var caretaker = SculptedActorBuilder.CreateActor(ActorArchetype.Caretaker, "Actor_Caretaker", root.transform, new Vector3(-1.35f, 0f, 2.25f), 160f, seated: true);
            var cupGaze = caretaker.AddComponent<GazeTarget>();
            cupGaze.targetId = "YellowCoffeeCup";
            cupGaze.displayLabel = "看门人的亮黄色热咖啡杯";

            SculptedActorBuilder.CreateActor(ActorArchetype.Perez, "Actor_Perez", root.transform, new Vector3(1.35f, 0f, 2.25f), -160f, seated: true);

            var spawnGo = new GameObject("VigilSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.05f, -1.55f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static GameObject BuildAlgiersBalconyZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_AlgiersBalcony");
            root.transform.position = Vector3.zero;

            var coralMat = Palette.GetFacetedWorldMaterial("CoralFacade", Palette.CoralTerracotta);
            var saffronMat = Palette.GetFacetedWorldMaterial("SaffronFacade", Palette.SaffronWall);
            var streetMat = Palette.GetFacetedWorldMaterial("SunlitStreet", Palette.WarmPlaster);
            var shutterMat = Palette.GetFacetedWorldMaterial("TurquoiseShutters", Palette.TurquoiseSea);
            var ironMat = Palette.GetFacetedWorldMaterial("BalconyIron", Palette.ScorchedTar, skewFactor: 0.2f);
            var palmMat = Palette.GetFacetedWorldMaterial("PalmEmerald", Palette.PalmEmerald);
            var trunkMat = Palette.GetFacetedWorldMaterial("PalmTrunk", Palette.MahoganyWood);
            var tramRedMat = Palette.GetSignatureAccentMaterial("TramRed", Palette.MarieStripeCrimson, 1.15f);
            var tramGoldMat = Palette.GetSignatureAccentMaterial("TramGold", Palette.SunGold, 1.15f);

            // Elevated 2nd-floor balcony platform (Y = 5.5m!)
            CreateFacetedCube("BalconyFloor", root.transform, new Vector3(0f, 5.5f, -1.2f), new Vector3(6.5f, 0.22f, 2.4f), Vector3.zero, saffronMat);
            CreateFacetedCube("BalconyRailTop", root.transform, new Vector3(0f, 6.45f, -0.05f), new Vector3(6.5f, 0.08f, 0.08f), Vector3.zero, ironMat);
            for (int i = -6; i <= 6; i++)
            {
                CreateFacetedCube($"Baluster_{i}", root.transform, new Vector3(i * 0.5f, 6.0f, -0.05f), new Vector3(0.05f, 0.9f, 0.05f), Vector3.zero, ironMat);
            }

            // Sunlit Algiers street below (Y = 0)
            CreateFacetedCube("StreetGround", root.transform, new Vector3(0f, -0.1f, 14f), new Vector3(26f, 0.2f, 44f), Vector3.zero, streetMat);
            CreateFacetedCube("TramTrack_L", root.transform, new Vector3(-0.7f, 0.02f, 14f), new Vector3(0.08f, 0.04f, 44f), Vector3.zero, ironMat);
            CreateFacetedCube("TramTrack_R", root.transform, new Vector3(0.7f, 0.02f, 14f), new Vector3(0.08f, 0.04f, 44f), Vector3.zero, ironMat);

            // Vibrant coral & saffron apartment facades flanking street
            CreateFacetedCube("FacadeLeft", root.transform, new Vector3(-9.5f, 6.5f, 14f), new Vector3(3f, 13f, 36f), Vector3.zero, coralMat);
            CreateFacetedCube("FacadeRight", root.transform, new Vector3(9.5f, 6.5f, 14f), new Vector3(3f, 13f, 36f), Vector3.zero, saffronMat);
            for (int i = 0; i < 5; i++)
            {
                float z = 3f + i * 5.2f;
                CreateFacetedCube($"ShutterL_{i}", root.transform, new Vector3(-7.9f, 5.2f, z), new Vector3(0.15f, 2.2f, 1.5f), Vector3.zero, shutterMat);
                CreateFacetedCube($"ShutterR_{i}", root.transform, new Vector3(7.9f, 5.2f, z), new Vector3(0.15f, 2.2f, 1.5f), Vector3.zero, shutterMat);
            }

            // Emerald low-poly multi-frond palms
            for (int i = 0; i < 3; i++)
            {
                float z = 5f + i * 7.5f;
                CreateFacetedCube($"PalmTrunk_{i}", root.transform, new Vector3(-5.8f, 2.8f, z), new Vector3(0.32f, 5.6f, 0.32f), new Vector3(0f, 0f, -3f), trunkMat);
                for (int f = 0; f < 6; f++)
                {
                    float ang = f * 60f + i * 22f;
                    var frond = new GameObject($"PalmFrond_{i}_{f}");
                    frond.transform.SetParent(root.transform, false);
                    frond.transform.localPosition = new Vector3(-5.6f, 5.75f, z);
                    frond.transform.localRotation = Quaternion.Euler(22f, ang, 0f);
                    CreateFacetedMesh($"FrondMesh_{i}_{f}", frond.transform, new Vector3(0f, 0f, 1.05f), new Vector3(0.45f, 0.14f, 2.1f), new Vector3(90f, 0f, 0f), palmMat, SculptedActorBuilder.GetTaperedPrismMesh());
                }
            }

            // Sidewalk cafe table beside Robot Woman
            CreateFacetedCube("CafeTableTop", root.transform, new Vector3(5.2f, 0.78f, 7.65f), new Vector3(0.85f, 0.08f, 0.85f), new Vector3(0f, 18f, 0f), saffronMat);
            CreateFacetedCube("CafeTableLeg", root.transform, new Vector3(5.2f, 0.38f, 7.65f), new Vector3(0.10f, 0.76f, 0.10f), Vector3.zero, ironMat);

            // Red-and-gold streetcar
            CreateFacetedCube("TramBody", root.transform, new Vector3(0f, 1.25f, 14.5f), new Vector3(1.9f, 2.1f, 4.6f), Vector3.zero, tramRedMat);
            CreateFacetedCube("TramRoof", root.transform, new Vector3(0f, 2.45f, 14.5f), new Vector3(1.85f, 0.4f, 4.5f), Vector3.zero, tramGoldMat);

            // Marie & Robot Woman down on street / sidewalk café
            var marie = SculptedActorBuilder.CreateActor(ActorArchetype.Marie, "Street_Marie", root.transform, new Vector3(3.4f, 0f, 6.8f), 195f);
            marie.AddComponent<GazeTarget>().Set("MarieStreet", "街头穿红橙条纹裙的玛丽");

            var robot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Street_RobotWoman", root.transform, new Vector3(5.2f, 0f, 8.2f), -130f, seated: true);
            robot.AddComponent<GazeTarget>().Set("RobotWomanHat", "戴柠檬黄礼帽的自动人偶女人");

            var spawnGo = new GameObject("BalconySpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 5.62f, -0.65f);
            spawnGo.transform.localRotation = Quaternion.identity;
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static GameObject BuildBeachZone(out Transform playerSpawn)
        {
            var root = new GameObject("Zone_BlindingBeach");
            root.transform.position = Vector3.zero;

            var sandMat = Palette.GetFacetedWorldMaterial("SunGoldSand", Palette.SunGold);
            var seaMat = Palette.GetFacetedWorldMaterial("TurquoiseWaves", Palette.TurquoiseSea);
            var rockMat = Palette.GetFacetedWorldMaterial("RustCoastalRock", Palette.CoralTerracotta);

            CreateFacetedCube("SandFloor", root.transform, new Vector3(0f, -0.1f, 8f), new Vector3(36f, 0.2f, 36f), Vector3.zero, sandMat);
            CreateFacetedCube("SeaLeft", root.transform, new Vector3(-13f, 0.05f, 10f), new Vector3(18f, 0.35f, 36f), new Vector3(0f, 0f, -2f), seaMat);
            var waveFoamMat = Palette.GetSignatureAccentMaterial("WaveFoam", Palette.BladeFlareWhite, 1.15f);
            for (int w = 0; w < 4; w++)
            {
                CreateFacetedMesh($"WaveCrest_{w}", root.transform, new Vector3(-4.2f - w * 1.4f, 0.35f + w * 0.12f, 6f + w * 2.8f), new Vector3(1.5f, 0.65f, 4.2f), new Vector3(12f, -12f, -18f), w % 2 == 0 ? seaMat : waveFoamMat, SculptedActorBuilder.GetChiseledHeadMesh());
            }

            // Faceted icosahedron coastal rock formations (replaces boxy cubes)
            CreateFacetedMesh("RockCluster_1", root.transform, new Vector3(5.8f, 2.1f, 11.2f), new Vector3(4.8f, 5.2f, 5.4f), new Vector3(14f, 25f, -18f), rockMat, SculptedActorBuilder.GetChiseledHeadMesh());
            CreateFacetedMesh("RockCluster_2", root.transform, new Vector3(3.4f, 1.2f, 12.6f), new Vector3(3.2f, 2.9f, 3.6f), new Vector3(-12f, 42f, 14f), rockMat, SculptedActorBuilder.GetChiseledHeadMesh());
            CreateFacetedMesh("RockCluster_3", root.transform, new Vector3(4.2f, 3.8f, 13.8f), new Vector3(5.5f, 6.4f, 4.5f), new Vector3(22f, -15f, 8f), rockMat, SculptedActorBuilder.GetChiseledHeadMesh());

            var musa = SculptedActorBuilder.CreateActor(ActorArchetype.MusaArab, "Beach_Musa", root.transform, new Vector3(1.2f, 0f, 8.6f), 192f);
            musa.AddComponent<GazeTarget>().Set("MusaBladeGlint", "刺穿视野的刀刃白金反光");
            var starMat = Palette.GetSignatureAccentMaterial("BladeStarburst", Palette.BladeFlareWhite, 2.4f);
            CreateFacetedCube("BladeFlareH", musa.transform, new Vector3(0.24f, 0.98f, 0.38f), new Vector3(0.65f, 0.03f, 0.03f), new Vector3(0f, 0f, 12f), starMat);
            CreateFacetedCube("BladeFlareV", musa.transform, new Vector3(0.24f, 0.98f, 0.38f), new Vector3(0.03f, 0.65f, 0.03f), new Vector3(0f, 0f, 12f), starMat);

            var spawnGo = new GameObject("BeachSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static GameObject BuildCourtroomZone(out Transform playerSpawn, out MarionetteCourtStage marionetteStage, Transform handL, Transform handR)
        {
            var root = new GameObject("Zone_MarionetteCourt");
            root.transform.position = Vector3.zero;

            var wallMat = Palette.GetFacetedWorldMaterial("CourtTerracotta", Palette.CoralTerracotta);
            var floorMat = Palette.GetFacetedWorldMaterial("CourtCobaltFloor", Palette.CobaltSky);
            var woodMat = Palette.GetFacetedWorldMaterial("CourtWood", Palette.MahoganyWood);
            var ceilMat = Palette.GetFacetedWorldMaterial("CourtTealCeiling", Palette.TurquoiseSea);

            CreateFacetedCube("CourtFloor", root.transform, new Vector3(0f, -0.1f, 4f), new Vector3(14f, 0.2f, 16f), Vector3.zero, floorMat);
            CreateFacetedCube("CourtCeiling", root.transform, new Vector3(0f, 5.2f, 4f), new Vector3(14f, 0.2f, 16f), Vector3.zero, ceilMat);
            CreateFacetedCube("CourtFrontWall", root.transform, new Vector3(0f, 2.5f, 11.8f), new Vector3(14f, 5.2f, 0.3f), Vector3.zero, wallMat);
            CreateFacetedCube("CourtLeftWall", root.transform, new Vector3(-6.8f, 2.5f, 4f), new Vector3(0.3f, 5.2f, 16f), Vector3.zero, wallMat);
            CreateFacetedCube("CourtRightWall", root.transform, new Vector3(6.8f, 2.5f, 4f), new Vector3(0.3f, 5.2f, 16f), Vector3.zero, wallMat);

            // Defendant's dock in foreground (positioned so unbound cool grey-white hands rest visibly above bottom bar)
            CreateFacetedCube("DockRailFront", root.transform, new Vector3(0f, 1.15f, 0.72f), new Vector3(2.4f, 0.12f, 0.14f), Vector3.zero, woodMat);
            CreateFacetedCube("DockPanel", root.transform, new Vector3(0f, 0.55f, 0.72f), new Vector3(2.35f, 1.1f, 0.08f), Vector3.zero, woodMat);

            // Judge bench & theatrical stage point lights
            CreateFacetedCube("JudgeBench", root.transform, new Vector3(0f, 0.85f, 9.6f), new Vector3(3.6f, 1.6f, 1.0f), Vector3.zero, woodMat);

            var stageSpotGo = new GameObject("CourtroomStageLight");
            stageSpotGo.transform.SetParent(root.transform, false);
            stageSpotGo.transform.localPosition = new Vector3(0.8f, 4.4f, 4.2f);
            var stageSpot = stageSpotGo.AddComponent<Light>();
            stageSpot.type = LightType.Point;
            stageSpot.color = new Color(1.0f, 0.84f, 0.52f);
            stageSpot.intensity = 24f;
            stageSpot.range = 18f;

            var galleryLightGo = new GameObject("CourtroomGalleryLight");
            galleryLightGo.transform.SetParent(root.transform, false);
            galleryLightGo.transform.localPosition = new Vector3(-2.6f, 3.8f, 5.0f);
            var galleryLight = galleryLightGo.AddComponent<Light>();
            galleryLight.type = LightType.Point;
            galleryLight.color = new Color(0.95f, 0.78f, 0.55f);
            galleryLight.intensity = 14f;
            galleryLight.range = 12f;

            marionetteStage = root.AddComponent<MarionetteCourtStage>();
            marionetteStage.Initialize(root.transform, handL, handR);

            // Prosecutor with BLAZING SCARLET (#9E0B0F) sash
            var prosecutor = SculptedActorBuilder.CreateActor(ActorArchetype.Prosecutor, "Court_Prosecutor", root.transform, new Vector3(1.65f, 0f, 4.4f), -165f);
            prosecutor.AddComponent<GazeTarget>().Set("ProsecutorScarletSash", "检察官的深猩红色司法绶带");
            marionetteStage.RegisterPuppetActor(prosecutor.GetComponent<MarionetteBindings>());

            // Judge
            var judge = SculptedActorBuilder.CreateActor(ActorArchetype.Judge, "Court_Judge", root.transform, new Vector3(0f, 0.35f, 10.2f), 180f, seated: true);
            marionetteStage.RegisterPuppetActor(judge.GetComponent<MarionetteBindings>());

            // Jury row on right
            for (int i = 0; i < 4; i++)
            {
                var juror = SculptedActorBuilder.CreateActor(ActorArchetype.Juror, $"Court_Juror_{i}", root.transform, new Vector3(4.3f, 0f, 4.5f + i * 1.25f), -90f, seated: true);
                marionetteStage.RegisterPuppetActor(juror.GetComponent<MarionetteBindings>());
            }

            // Left gallery front row: Robot Woman (canary bowler hat) & Nurse (pure red bandage)
            var galleryRobot = SculptedActorBuilder.CreateActor(ActorArchetype.RobotWoman, "Gallery_RobotWoman", root.transform, new Vector3(-3.6f, 0f, 4.6f), 108f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryRobot.GetComponent<MarionetteBindings>());

            var galleryNurse = SculptedActorBuilder.CreateActor(ActorArchetype.Nurse, "Gallery_Nurse", root.transform, new Vector3(-3.6f, 0f, 6.1f), 108f, seated: true);
            marionetteStage.RegisterPuppetActor(galleryNurse.GetComponent<MarionetteBindings>());

            var spawnGo = new GameObject("CourtSpawn");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.05f, 0.1f);
            playerSpawn = spawnGo.transform;
            return root;
        }

        private static GameObject CreateFacetedCube(string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateFacetedMesh(string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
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
