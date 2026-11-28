using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Outstander.Core;
using Outstander.Gameplay;

namespace Outstander.EditorTools
{
    /// <summary>
    /// Headless Unity 6 batchmode asset auditor, GI baker, schedule verifier & visual QA snapshotter.
    /// Invoked via:
    ///   Unity -batchmode -projectPath ... -executeMethod Outstander.EditorTools.OutstanderAssetAudit.RunFullAuditAndRebuild -quit
    /// </summary>
    public static class OutstanderAssetAudit
    {
        private static string BrainScreenshotDir => Environment.GetEnvironmentVariable("OUTSTANDER_QA_ARTIFACT_DIR");

        private static readonly string[] ExpectedHumanoidCharacters =
        {
            "Char_Marie.fbx",
            "Char_Nurse.fbx",
            "Char_Raymond.fbx",
            "Char_Musa.fbx",
            "Char_Salamano.fbx",
            "Char_RobotWoman.fbx",
            "Char_Celeste.fbx",
            "Char_Caretaker.fbx",
            "Char_Perez.fbx",
            "Char_Boss.fbx",
            "Char_Prosecutor.fbx",
            "Char_Judge.fbx",
            "Char_Juror.fbx",
            "Char_Chaplain.fbx"
        };

        private static readonly string[] ExpectedHeroProps =
        {
            "FP_Revolver.fbx",
            "Prop_CanaryMug.fbx",
            "Vigil_CoffinAssembly.fbx",
            "Prop_MusaKnife.fbx",
            "Prop_RaymondBoater.fbx",
            "Prop_PerezHat.fbx",
            "Prop_RadioBooklet.fbx",
            "Prop_JudgeToque.fbx",
            "Algiers_Streetcar.fbx",
            "Vigil_GeodesicLamp.fbx"
        };

        [MenuItem("Outstander/Run Full 3D Asset Audit & Rebuild")]
        public static void RunFullAuditAndRebuild()
        {
            Debug.Log("[OutstanderAssetAudit] === STARTING WAVE 2 FULL 3D ASSET AUDIT, REBUILD, GI BAKE & SCHEDULE QA ===");

            // 1. Ensure canonical materials & FacetedLowPolyLit mosaic floor exist first
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();

            // 2. Force-reimport all character models, scene/prop/FP-hand FBXs, and shared motions with updated OutstanderModelImporter rules
            AssetDatabase.ImportAsset("Assets/_Project/Models/Characters", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Project/Models/Scenes", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.IsValidFolder("Assets/_Project/Animations/SharedMotions"))
            {
                AssetDatabase.ImportAsset("Assets/_Project/Animations/SharedMotions", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3. Rebuild & assert GlobalVolumeProfile (6/6 persisted non-null VolumeComponents)
            VolumeProfile volumeProfile = OutstanderVolumeBuilder.EnsureGlobalVolumeProfile();
            int nonNullVolumeComps = volumeProfile != null && volumeProfile.components != null
                ? volumeProfile.components.Count(c => c != null)
                : 0;
            if (nonNullVolumeComps != 6)
            {
                Debug.LogError($"[AUDIT FAIL] GlobalVolumeProfile expected 6 non-null components, found {nonNullVolumeComps}!");
            }
            else
            {
                Debug.Log($"[AUDIT VOLUME] GlobalVolumeProfile verified: {nonNullVolumeComps}/6 persisted components ({string.Join(", ", volumeProfile.components.Select(c => c.GetType().Name))})");
            }

            // 4. Audit all 14 Humanoid Characters + 1 Generic Quadruped Dog + 0 animationImportWarnings
            int validHumanoid = 0;
            int missingChars = 0;
            int totalAnimWarnings = 0;

            foreach (string fname in ExpectedHumanoidCharacters)
            {
                string path = $"Assets/_Project/Models/Characters/{fname}";
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    Debug.LogError($"[AUDIT FAIL] Missing character FBX: {path}");
                    missingChars++;
                    continue;
                }
                var subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                Avatar avatar = subAssets.OfType<Avatar>().FirstOrDefault();
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
                int tris = smr != null && smr.sharedMesh != null ? smr.sharedMesh.triangles.Length / 3 : 0;
                bool ok = avatar != null && avatar.isValid && avatar.isHuman && smr != null;
                if (ok) validHumanoid++;

                string warnStr = GetAnimationImportWarnings(path);
                if (!string.IsNullOrEmpty(warnStr))
                {
                    totalAnimWarnings++;
                    Debug.LogError($"[AUDIT ANIM WARN] {fname}: {warnStr}");
                }
                Debug.Log($"[AUDIT CHAR] {fname} | Humanoid={(avatar != null && avatar.isHuman)} | Valid={(avatar != null && avatar.isValid)} | SkinnedTris={tris} | AnimWarn={(string.IsNullOrEmpty(warnStr) ? "0" : "WARN")}");
            }

            // Dog check
            {
                string dogPath = "Assets/_Project/Models/Characters/Char_SalamanoDog.fbx";
                var dogGo = AssetDatabase.LoadAssetAtPath<GameObject>(dogPath);
                var dogSmr = dogGo != null ? dogGo.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                var dogClips = AssetDatabase.LoadAllAssetsAtPath(dogPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                string dogWarn = GetAnimationImportWarnings(dogPath);
                if (!string.IsNullOrEmpty(dogWarn))
                {
                    totalAnimWarnings++;
                    Debug.LogError($"[AUDIT ANIM WARN] Char_SalamanoDog.fbx: {dogWarn}");
                }
                if (dogClips.Count < 2)
                {
                    Debug.LogError($"[AUDIT FAIL] Char_SalamanoDog.fbx expected 2 Generic clips, found {dogClips.Count}");
                }
                Debug.Log($"[AUDIT DOG] Char_SalamanoDog.fbx | Exists={dogGo != null} | Skinned={dogSmr != null} | Clips={dogClips.Count} ({string.Join(",", dogClips.Select(c => c.name))}) | AnimWarn={(string.IsNullOrEmpty(dogWarn) ? "0" : "WARN")}");
            }

            // 5. Audit all 10 Hero Props + FP Rigged Hands (12 bones each)
            int foundProps = 0;
            foreach (string pname in ExpectedHeroProps)
            {
                string path = $"Assets/_Project/Models/Scenes/{pname}";
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    Debug.LogError($"[AUDIT FAIL] Missing prop FBX: {path}");
                    continue;
                }
                foundProps++;
                var mf = go.GetComponentInChildren<MeshFilter>(true);
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                Debug.Log($"[AUDIT PROP] {pname} | Tris={tris}");
            }

            foreach (string fpName in new[] { "FP_LeftHand.fbx", "FP_RightHand.fbx" })
            {
                string fpPath = $"Assets/_Project/Models/Scenes/{fpName}";
                var fpGo = AssetDatabase.LoadAssetAtPath<GameObject>(fpPath);
                var smr = fpGo != null ? fpGo.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                int boneCount = smr != null && smr.bones != null ? smr.bones.Length : 0;
                if (boneCount < 12)
                {
                    Debug.LogError($"[AUDIT FAIL] {fpName} expected 12 Generic bones, found {boneCount}");
                }
                else
                {
                    Debug.Log($"[AUDIT FP] {fpName} | GenericBones={boneCount}");
                }
            }

            // 6. Audit all 12 Shared Motions for 0 animationImportWarnings & Rebuild Both AnimatorControllers
            int motionClipCount = 0;
            if (AssetDatabase.IsValidFolder("Assets/_Project/Animations/SharedMotions"))
            {
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Animations/SharedMotions" });
                foreach (string g in guids)
                {
                    string mpath = AssetDatabase.GUIDToAssetPath(g);
                    var clips = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                    var av = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<Avatar>().FirstOrDefault();
                    string mWarn = GetAnimationImportWarnings(mpath);
                    if (!string.IsNullOrEmpty(mWarn))
                    {
                        totalAnimWarnings++;
                        Debug.LogError($"[AUDIT ANIM WARN] {Path.GetFileName(mpath)}: {mWarn}");
                    }
                    motionClipCount += clips.Count;
                    Debug.Log($"[AUDIT MOTION] {Path.GetFileName(mpath)} | Humanoid={(av != null && av.isHuman && av.isValid)} | Clips={clips.Count} ({string.Join(",", clips.Select(c => $"{c.name}:{c.length:F1}s"))}) | AnimWarn={(string.IsNullOrEmpty(mWarn) ? "0" : "WARN")}");
                }
            }

            if (motionClipCount < 12)
            {
                Debug.LogError($"[AUDIT FAIL] SharedMotions expected 12 Humanoid clips, found {motionClipCount}");
            }

            OutstanderAnimatorBuilder.EnsureSharedActorController();
            OutstanderAnimatorBuilder.EnsureDogController();

            // 7. Rebuild OutstanderPrototype.unity
            string buildMsg = OutstanderSceneBuilder.BuildPrototypeScene();
            Debug.Log($"[AUDIT SCENE] {buildMsg}");

            // 8. Bake Baked GI Lighting across all 5 spatially isolated zones
            bool bakeOk = OutstanderSceneBuilder.BakePrototypeLighting();
            if (!bakeOk)
            {
                Debug.LogError("[AUDIT FAIL] BakePrototypeLighting() did not generate valid LightingData.asset + lightmaps!");
            }
            else
            {
                Debug.Log("[AUDIT GI] BakePrototypeLighting() verified LightingData.asset + lightmaps cleanly.");
            }

            // 9. Automated Runtime/Scene Verification Pass (Schedules, Dog Controller, Seated Poses, FP Bones)
            bool qaPass = RunAutomatedSceneAndScheduleVerification();

            // 10. Capture 5-Act + Close-up Visual QA Snapshots to BOTH project QA folder AND brain artifact folder
            CaptureAllQaSnapshots();

            Debug.Log($"[OutstanderAssetAudit] === SUMMARY: Humanoid={validHumanoid}/14 (missing={missingChars}), HeroProps={foundProps}/10, MotionClips={motionClipCount}, AnimWarnings={totalAnimWarnings}, VolumeComps={nonNullVolumeComps}/6, BakedGI={bakeOk}, AutomatedQA={qaPass} ===");
            AssetDatabase.SaveAssets();
        }

        private static string GetAnimationImportWarnings(string assetPath)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter mi)) return string.Empty;
            var so = new SerializedObject(mi);
            string err = so.FindProperty("m_AnimationImportErrors")?.stringValue ?? "";
            string warn = so.FindProperty("m_AnimationImportWarnings")?.stringValue ?? "";
            return (err + " " + warn).Trim();
        }

        private static bool RunAutomatedSceneAndScheduleVerification()
        {
            bool allOk = true;

            // A. Verify Dog Animator Controller non-null on Street_Salamano's Char_SalamanoDog
            var algiers = GameObject.Find("Zone_AlgiersBalcony");
            if (algiers != null)
            {
                Transform dogT = algiers.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Char_SalamanoDog");
                var dogAnim = dogT != null ? dogT.GetComponentInChildren<Animator>(true) : null;
                if (dogAnim == null || dogAnim.runtimeAnimatorController == null)
                {
                    Debug.LogError("[QA FAIL] Char_SalamanoDog is missing DogAnimatorController!");
                    allOk = false;
                }
                else
                {
                    Debug.Log($"[QA PASS] Char_SalamanoDog Animator verified: controller={dogAnim.runtimeAnimatorController.name}, localPos={dogT.localPosition}");
                }
            }

            // B. Verify Seated Poses count & calibration
            var allPoseInits = UnityEngine.Object.FindObjectsByType<ActorPoseInitializer>(FindObjectsInactive.Include);
            int seatedCount = allPoseInits.Count(p => p.IsSeated);
            int seatedWithOffset = allPoseInits.Count(p => p.IsSeated && p.SeatOffset.sqrMagnitude > 0.0001f);
            if (seatedCount < 19 || seatedWithOffset < seatedCount)
            {
                Debug.LogError($"[QA FAIL] Seated pose calibration mismatch: seated={seatedCount}, calibrated={seatedWithOffset}");
                allOk = false;
            }
            else
            {
                Debug.Log($"[QA PASS] Seated actors verified: {seatedWithOffset}/{seatedCount} calibrated with seatOffset.");
            }

            // C. Verify FP Hands 24 Generic bones (12L + 12R)
            var fpAnim = UnityEngine.Object.FindAnyObjectByType<FirstPersonHandsAnimator>(FindObjectsInactive.Include);
            int fpBones = fpAnim != null ? fpAnim.BoundBoneCount : 0;
            if (fpBones < 24)
            {
                Debug.LogError($"[QA FAIL] FirstPersonHandsAnimator expected 24 bones (12L+12R), found {fpBones}");
                allOk = false;
            }
            else
            {
                Debug.Log($"[QA PASS] FirstPersonHandsAnimator bound {fpBones}/24 Generic hand bones.");
            }

            // D. Verify AlgiersScheduleDirector across Day 5, Day 6, Day 10 (Slot 1 & 2), Day 11 Night (dog hidden!), Day 17, Ending 3D Reunion
            var sched = UnityEngine.Object.FindAnyObjectByType<AlgiersScheduleDirector>(FindObjectsInactive.Include);
            if (sched == null)
            {
                Debug.LogError("[QA FAIL] AlgiersScheduleDirector not found in scene!");
                return false;
            }

            var eng = new HiddenNarrativeEngine();
            eng.StartJuneSummerCalendar(); // Day 3

            // Day 5 (Mon): Boss, Salamano, Raymond, Celeste visible; Marie & RobotWoman hidden
            eng.AdvanceToNextDay(2); // Day 5
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d5Ok = sched.IsNpcVisibleInScene(NpcId.Boss)
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && sched.IsNpcVisibleInScene(NpcId.Raymond)
                && sched.IsNpcVisibleInScene(NpcId.Celeste)
                && !sched.IsNpcVisibleInScene(NpcId.Marie)
                && !sched.IsNpcVisibleInScene(NpcId.RobotWoman)
                && sched.IsSalamanoDogVisibleInScene();
            LogQaAssert("Day5_Mon", d5Ok, ref allOk);

            // Day 6 (Tue): Marie, RobotWoman, Salamano, Celeste visible; Raymond & Boss hidden
            eng.AdvanceToNextDay(1); // Day 6
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d6Ok = sched.IsNpcVisibleInScene(NpcId.Marie)
                && sched.IsNpcVisibleInScene(NpcId.RobotWoman)
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && sched.IsNpcVisibleInScene(NpcId.Celeste)
                && !sched.IsNpcVisibleInScene(NpcId.Raymond)
                && !sched.IsNpcVisibleInScene(NpcId.Boss)
                && sched.IsSalamanoDogVisibleInScene();
            LogQaAssert("Day6_Tue", d6Ok, ref allOk);

            // Day 10 (Sat Slot 1: MiddaySun, Boss visible) -> Slot 2 (SaturdayDusk, Boss hidden)
            eng.AdvanceToNextDay(4); // Day 10 (2 slots)
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d10S1Ok = sched.CurrentTimeOfDay == AlgiersTimeOfDay.MiddaySun && sched.IsNpcVisibleInScene(NpcId.Boss);
            LogQaAssert("Day10_Sat_Slot1_Midday", d10S1Ok, ref allOk);

            eng.SpendSlot(); // 1 slot left -> SaturdayDusk
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d10S2Ok = sched.CurrentTimeOfDay == AlgiersTimeOfDay.SaturdayDusk && !sched.IsNpcVisibleInScene(NpcId.Boss);
            LogQaAssert("Day10_Sat_Slot2_Dusk", d10S2Ok, ref allOk);

            // Day 11 Night: Lost Dog! Char_SalamanoDog.activeSelf MUST be false, TimeOfDay == Day11Night
            eng.AdvanceToNextDay(1); // Day 11
            eng.Day11IncidentResolved = true;
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d11Ok = sched.CurrentTimeOfDay == AlgiersTimeOfDay.Day11Night
                && !sched.IsSalamanoDogVisibleInScene()
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && !sched.IsNpcVisibleInScene(NpcId.Boss);
            LogQaAssert("Day11_Night_LostDogHidden", d11Ok, ref allOk);

            // Day 17 (Sat Slot 1): All non-finalized NPCs present, dog STILL hidden after Day 11
            eng.AdvanceToNextDay(6); // Day 17
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d17Ok = sched.IsNpcVisibleInScene(NpcId.Marie)
                && sched.IsNpcVisibleInScene(NpcId.Celeste)
                && sched.IsNpcVisibleInScene(NpcId.RobotWoman)
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && sched.IsNpcVisibleInScene(NpcId.Raymond)
                && sched.IsNpcVisibleInScene(NpcId.Boss)
                && !sched.IsSalamanoDogVisibleInScene();
            LogQaAssert("Day17_Sat_AllPresent_DogStillLost", d17Ok, ref allOk);

            // Ending 3D Reunion: ONLY Marie, Celeste, Salamano (+dog!) visible
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null, isEndingReunion: true);
            bool reunionOk = sched.IsNpcVisibleInScene(NpcId.Marie)
                && sched.IsNpcVisibleInScene(NpcId.Celeste)
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && sched.IsSalamanoDogVisibleInScene()
                && !sched.IsNpcVisibleInScene(NpcId.RobotWoman)
                && !sched.IsNpcVisibleInScene(NpcId.Raymond)
                && !sched.IsNpcVisibleInScene(NpcId.Boss);
            LogQaAssert("Ending3D_Reunion_OnlyThreeAndDog", reunionOk, ref allOk);

            // Restore baseline daytime showcase state (Day 5/17 full cast with dog visible for overview QA)
            var restoreEng = new HiddenNarrativeEngine();
            restoreEng.StartJuneSummerCalendar();
            restoreEng.AdvanceToNextDay(14); // Day 17 Slot 1, Day11IncidentResolved = false -> all 6 NPCs + dog visible in sunlit plaza!
            sched.RefreshAlgiersWorldForCurrentTime(restoreEng, null, null, isEndingReunion: false);

            return allOk;
        }

        private static void LogQaAssert(string label, bool passed, ref bool allOk)
        {
            if (passed)
            {
                Debug.Log($"[QA PASS] {label}");
            }
            else
            {
                allOk = false;
                Debug.LogError($"[QA FAIL] {label}");
            }
        }

        private static void CaptureAllQaSnapshots()
        {
            string projOutDir = Path.Combine(Directory.GetCurrentDirectory(), "Tools", "Hunyuan3D", "output", "unity_act_qa");
            Directory.CreateDirectory(projOutDir);
            if (!string.IsNullOrEmpty(BrainScreenshotDir))
                Directory.CreateDirectory(BrainScreenshotDir);

            // Build stateName -> AnimationClip map from the shared Humanoid AnimatorController
            var stateClipMap = new Dictionary<string, AnimationClip>();
            var sharedCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(OutstanderAnimatorBuilder.ControllerPath);
            if (sharedCtrl != null && sharedCtrl.layers.Length > 0)
            {
                foreach (var childState in sharedCtrl.layers[0].stateMachine.states)
                {
                    if (childState.state.motion is AnimationClip clip)
                    {
                        stateClipMap[childState.state.name] = clip;
                    }
                }
            }

            var camGo = new GameObject("AuditSnapshotCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 56f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 420f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            string[] allZones = { "Zone_MarengoVigil", "Zone_AlgiersBalcony", "Zone_BlindingBeach", "Zone_MarionetteCourt", "Zone_PrisonCell" };
            var zoneGos = new Dictionary<string, GameObject>();
            var prevActive = new Dictionary<string, bool>();
            foreach (string z in allZones)
            {
                var go = GameObject.Find(z);
                if (go != null)
                {
                    zoneGos[z] = go;
                    prevActive[z] = go.activeSelf;
                }
            }

            // CRITICAL FIX: Hide MeursaultPlayer (NOT old "PlayerRig") so FP hands NEVER photobomb third-person overview captures!
            var playerObj = GameObject.Find("MeursaultPlayer");
            bool prevPlayerActive = playerObj != null && playerObj.activeSelf;
            if (playerObj != null) playerObj.SetActive(false);

            var daySky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/VibrantDaySky.mat");
            var beachSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/BeachBlazingSky.mat");
            var nightSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/StarryNightSky.mat");
            var sunLight = GameObject.Find("Sun Key Light")?.GetComponent<Light>();
            var sched = UnityEngine.Object.FindAnyObjectByType<AlgiersScheduleDirector>(FindObjectsInactive.Include);

            // 1. Five-Act Overview Captures (driven directly by each zone's child AuditCameraAnchor & AuditLookAtAnchor!)
            var actShots = new (string file, string zone, Material sky, Color sunCol, float sunInt, Vector3 sunRot, Color ambSky, Color ambEq, Color ambGnd)[]
            {
                ("act1_vigil.png",  "Zone_MarengoVigil",    daySky,   new Color(1f, 0.90f, 0.72f), 1.25f, new Vector3(40f, -35f, 0f), new Color(0.54f,0.44f,0.30f), Outstander.Visuals.Palette.SaffronWall*0.44f, Outstander.Visuals.Palette.UltramarineShadow*0.56f),
                ("act2_algiers.png","Zone_AlgiersBalcony",  daySky,   new Color(1f, 0.94f, 0.80f), 1.48f, new Vector3(48f, -40f, 0f), Outstander.Visuals.Palette.CobaltSky*0.62f, Outstander.Visuals.Palette.SaffronWall*0.46f, Outstander.Visuals.Palette.UltramarineShadow*0.52f),
                ("act3_beach.png",  "Zone_BlindingBeach",   beachSky, new Color(1f, 0.84f, 0.42f), 1.85f, new Vector3(58f, -32f, 0f), Outstander.Visuals.Palette.BeachSkyTop*0.68f, Outstander.Visuals.Palette.BeachSkyHorizon*0.58f, Outstander.Visuals.Palette.CoralTerracotta*0.48f),
                ("act4_court.png",  "Zone_MarionetteCourt", daySky,   new Color(1f, 0.85f, 0.56f), 1.45f, new Vector3(46f, -52f, 0f), Outstander.Visuals.Palette.SaffronWall*0.48f, Outstander.Visuals.Palette.CoralTerracotta*0.38f, Outstander.Visuals.Palette.CourtFloorUltramarine*0.62f),
                ("act5_prison.png", "Zone_PrisonCell",      nightSky, new Color(0.55f, 0.72f, 1f), 0.70f, new Vector3(32f, 145f, 0f), new Color(0.14f,0.24f,0.48f), new Color(0.18f,0.26f,0.46f), Outstander.Visuals.Palette.CellNightBlue*0.88f),
            };

            foreach (var shot in actShots)
            {
                if (!zoneGos.TryGetValue(shot.zone, out var activeZone)) continue;
                SetOnlyZoneActive(zoneGos, shot.zone);

                if (shot.sky != null) RenderSettings.skybox = shot.sky;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = shot.ambSky;
                RenderSettings.ambientEquatorColor = shot.ambEq;
                RenderSettings.ambientGroundColor = shot.ambGnd;
                if (sunLight != null)
                {
                    sunLight.color = shot.sunCol;
                    sunLight.intensity = shot.sunInt;
                    sunLight.transform.rotation = Quaternion.Euler(shot.sunRot);
                }

                Transform camAnchor = activeZone.transform.Find("AuditCameraAnchor");
                Transform lookAnchor = activeZone.transform.Find("AuditLookAtAnchor");
                Vector3 cPos = camAnchor != null ? camAnchor.position : activeZone.transform.position + new Vector3(0, 1.7f, -3f);
                Vector3 lPos = lookAnchor != null ? lookAnchor.position : activeZone.transform.position + new Vector3(0, 1.2f, 3f);

                RenderZoneSnapshot(cam, camGo, rt, tex, activeZone, stateClipMap, cPos, lPos, 56f, shot.file, projOutDir);
            }

            // 2. Close-up QA: Vigil Coffin Screws + Geodesic Lamp + Nurse/Caretaker
            if (zoneGos.TryGetValue("Zone_MarengoVigil", out var vigilZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_MarengoVigil");
                if (daySky != null) RenderSettings.skybox = daySky;
                RenderSettings.ambientSkyColor = new Color(0.54f, 0.44f, 0.30f);
                RenderSettings.ambientEquatorColor = Outstander.Visuals.Palette.SaffronWall * 0.44f;
                RenderSettings.ambientGroundColor = Outstander.Visuals.Palette.UltramarineShadow * 0.56f;
                Vector3 orig = vigilZone.transform.position;
                RenderZoneSnapshot(cam, camGo, rt, tex, vigilZone, stateClipMap,
                    orig + new Vector3(-1.35f, 1.85f, -0.85f),
                    orig + new Vector3(0.05f, 1.12f, 1.35f),
                    48f, "qa_vigil_closeup.png", projOutDir);
            }

            // 3. Close-up QA: Algiers Salamano + Dog on RIGHT side + Yellow Dynamic Leash
            if (zoneGos.TryGetValue("Zone_AlgiersBalcony", out var algiersZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_AlgiersBalcony");
                if (sched != null)
                {
                    var d5 = new HiddenNarrativeEngine();
                    d5.StartJuneSummerCalendar();
                    d5.AdvanceToNextDay(2); // Day 5 sunlit afternoon, Salamano + dog active
                    sched.RefreshAlgiersWorldForCurrentTime(d5, null, null);
                }
                Transform sal = algiersZone.transform.Find("Street_Salamano");
                if (sal != null)
                {
                    Vector3 salPos = sal.position;
                    Vector3 fwd = sal.forward;
                    Vector3 right = sal.right;
                    RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                        salPos + fwd * 2.55f + right * 0.55f + Vector3.up * 1.15f,
                        salPos + right * 0.25f + Vector3.up * 0.78f,
                        44f, "qa_algiers_salamano.png", projOutDir);
                }

                // 4. Close-up QA: Algiers Day 11 Night (Night sky + Streetlamps ON + Dog HIDDEN + Salamano mourning)
                if (sched != null)
                {
                    var d11 = new HiddenNarrativeEngine();
                    d11.StartJuneSummerCalendar();
                    d11.AdvanceToNextDay(8); // Day 11
                    d11.Day11IncidentResolved = true;
                    sched.RefreshAlgiersWorldForCurrentTime(d11, null, null);
                }
                Vector3 aOrig = algiersZone.transform.position;
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(-4.8f, 1.65f, -5.6f),
                    aOrig + new Vector3(-8.1f, 0.92f, -2.8f),
                    50f, "qa_algiers_day11_night.png", projOutDir);

                // Restore Day 17 sunlit state
                if (sched != null)
                {
                    var d17 = new HiddenNarrativeEngine();
                    d17.StartJuneSummerCalendar();
                    d17.AdvanceToNextDay(14);
                    sched.RefreshAlgiersWorldForCurrentTime(d17, null, null);
                }
            }

            // 5. Close-up QA: Rigged 12-Bone First-Person Hands gripping Revolver over Sunlit Beach!
            if (zoneGos.TryGetValue("Zone_BlindingBeach", out var beachZone) && playerObj != null)
            {
                SetOnlyZoneActive(zoneGos, "Zone_BlindingBeach");
                if (beachSky != null) RenderSettings.skybox = beachSky;
                RenderSettings.ambientSkyColor = Outstander.Visuals.Palette.BeachSkyTop * 0.68f;
                RenderSettings.ambientEquatorColor = Outstander.Visuals.Palette.BeachSkyHorizon * 0.58f;
                RenderSettings.ambientGroundColor = Outstander.Visuals.Palette.CoralTerracotta * 0.48f;
                if (sunLight != null)
                {
                    sunLight.color = new Color(1f, 0.88f, 0.56f);
                    sunLight.intensity = 1.65f;
                    sunLight.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
                }

                playerObj.SetActive(true);
                Transform beachSpawn = beachZone.transform.Find("BeachSpawn");
                if (beachSpawn != null)
                {
                    playerObj.transform.position = beachSpawn.position;
                    playerObj.transform.rotation = beachSpawn.rotation;
                }

                Transform pivot = playerObj.transform.Find("CameraPivot");
                var fpHands = playerObj.GetComponentInChildren<FirstPersonHandsAnimator>(true);
                if (fpHands != null)
                {
                    fpHands.gameObject.SetActive(true);
                    fpHands.SetHeldItem(HeldItemMode.Revolver);
                    fpHands.ApplyPoseImmediate();
                }

                if (pivot != null)
                {
                    cam.fieldOfView = 56f;
                    camGo.transform.position = pivot.position;
                    camGo.transform.rotation = pivot.rotation * Quaternion.Euler(4f, 0f, 0f);
                    cam.Render();
                    SaveRenderTexture(rt, tex, "qa_fp_hands.png", projOutDir);
                }

                if (fpHands != null)
                {
                    fpHands.SetHeldItem(HeldItemMode.None);
                    fpHands.ApplyPoseImmediate();
                }
                playerObj.SetActive(false);
            }

            // Cleanup & restore original active states
            RenderTexture.active = null;
            cam.targetTexture = null;
            if (playerObj != null) playerObj.SetActive(prevPlayerActive);
            foreach (var kv in prevActive)
            {
                if (zoneGos.TryGetValue(kv.Key, out var go)) go.SetActive(kv.Value);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        private static void SetOnlyZoneActive(Dictionary<string, GameObject> zoneGos, string targetZone)
        {
            foreach (var kv in zoneGos)
            {
                kv.Value.SetActive(kv.Key == targetZone);
            }
        }

        private static void RenderZoneSnapshot(
            Camera cam,
            GameObject camGo,
            RenderTexture rt,
            Texture2D tex,
            GameObject activeZone,
            Dictionary<string, AnimationClip> stateClipMap,
            Vector3 camPos,
            Vector3 lookAt,
            float fov,
            string fileName,
            string projOutDir)
        {
            var activeGraphs = new List<PlayableGraph>();
            var poseInits = activeZone.GetComponentsInChildren<ActorPoseInitializer>(false);
            foreach (var init in poseInits)
            {
                init.ApplySeatOffsetNow();
                var anim = init.GetComponentInChildren<Animator>(false);
                if (anim == null || !anim.isHuman) continue;
                string stateName = init.InitialStateName;
                if (!stateClipMap.TryGetValue(stateName, out var clip) || clip == null)
                {
                    stateClipMap.TryGetValue("Idle_Stand", out clip);
                }
                if (clip == null) continue;

                // Ensure Animator commits Humanoid muscle poses even when the zone was just activated in EditMode
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.applyRootMotion = false;
                anim.Rebind();

                var graph = PlayableGraph.Create($"AuditPose_{init.name}");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
                var clipPlayable = AnimationClipPlayable.Create(graph, clip);
                clipPlayable.SetApplyFootIK(false);
                output.SetSourcePlayable(clipPlayable);
                float sampleTime = Mathf.Clamp(clip.length * 0.45f, 0.1f, Mathf.Max(0.1f, clip.length - 0.1f));
                graph.Play();
                clipPlayable.SetTime(sampleTime);
                graph.Evaluate(0.01f);
                if (string.Equals(fileName, "qa_algiers_day11_night.png", StringComparison.OrdinalIgnoreCase) &&
                    init.transform.parent != null &&
                    init.transform.parent.name.Contains("Salamano"))
                {
                    Transform lt = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                    Debug.Log($"[QA SALAMANO D11] state={stateName}, clip={clip.name}, seated={init.IsSeated}, hipsY={(hips != null ? hips.position.y : -1f):F2}, LThighEuler={(lt != null ? lt.localEulerAngles.ToString("F1") : "null")}");
                }
                activeGraphs.Add(graph);
            }

            // Refresh dynamic leashes AFTER PlayableGraph evaluates Salamano's RightHand bone position!
            var leashes = activeZone.GetComponentsInChildren<DynamicLeashRenderer>(false);
            for (int i = 0; i < leashes.Length; i++)
            {
                leashes[i].UpdateLeashNow();
            }

            cam.fieldOfView = fov;
            camGo.transform.position = camPos;
            camGo.transform.LookAt(lookAt);
            cam.Render();
            SaveRenderTexture(rt, tex, fileName, projOutDir);
            Debug.Log($"[AUDIT SHOT] Saved {fileName} (evaluated {activeGraphs.Count} Humanoid graphs)");

            foreach (var g in activeGraphs)
            {
                if (g.IsValid()) g.Destroy();
            }
        }

        private static void SaveRenderTexture(RenderTexture rt, Texture2D tex, string fileName, string projOutDir)
        {
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(projOutDir, fileName), png);
            if (!string.IsNullOrEmpty(BrainScreenshotDir))
                File.WriteAllBytes(Path.Combine(BrainScreenshotDir, fileName), png);
        }
    }
}
