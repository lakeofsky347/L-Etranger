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
using UnityEngine.SceneManagement;
using Outstander.Core;
using Outstander.Gameplay;
using Outstander.Scenes;
using Outstander.Visuals;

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

        private static readonly string[] ExpectedBelcourtLandmarks =
        {
            "Algiers_ExteriorStaircase.fbx",
            "Algiers_TramBusStop.fbx",
            "Algiers_NewsstandKiosk.fbx",
            "Algiers_CinemaFacade.fbx",
            "Algiers_BathingJettyRaft.fbx",
            "Algiers_BathingRaft.fbx",
            "Algiers_HarborCranePier.fbx",
            "Algiers_AlleyArchBridge.fbx",
            "Algiers_CornerFountain.fbx",
            "Algiers_GrocerStall.fbx"
        };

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

        private static readonly string[] ExpectedTripoHeroModels =
        {
            "Algiers_CargoSteamer_Tripo.fbx",
            "Algiers_BelcourtTram_Tripo.fbx",
            "Algiers_HarborCrane_Tripo.fbx",
            "Algiers_ColonialBus_Tripo.fbx",
            "Vigil_RushChair_Tripo.fbx"
        };

        private static readonly string[] ForbiddenCourtCrossPaddleTokens =
        {
            "CrossPaddle",
            "CrossBar",
            "CrossBeam",
            "RigBeam"
        };

        [MenuItem("Outstander/Run Full 3D Asset Audit & Rebuild")]
        public static void RunFullAuditAndRebuild()
        {
            Debug.Log("[OutstanderAssetAudit] === STARTING V3 FULL 3D ASSET AUDIT, REBUILD, GI BAKE & SCHEDULE QA ===");

            // 1. Ensure canonical materials & FacetedLowPolyLit mosaic floor exist first
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();

            // 2. Force-reimport all character models, scene/prop/FP-hand FBXs, TripoHero FBXs, and shared motions with updated OutstanderModelImporter rules
            AssetDatabase.ImportAsset("Assets/_Project/Models/Characters", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Project/Models/Scenes", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.IsValidFolder("Assets/_Project/Models/TripoHero"))
            {
                AssetDatabase.ImportAsset("Assets/_Project/Models/TripoHero", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }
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

            // 5B. Audit all 10 NEW V2 Belcourt Landmark FBXs (valid mesh + generateSecondaryUV == true)
            int foundBelcourt = 0;
            foreach (string bname in ExpectedBelcourtLandmarks)
            {
                string path = $"Assets/_Project/Models/Scenes/{bname}";
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (go == null || mi == null)
                {
                    Debug.LogError($"[AUDIT FAIL] Missing Belcourt landmark FBX: {path}");
                    continue;
                }
                if (!mi.generateSecondaryUV)
                {
                    Debug.LogError($"[AUDIT FAIL] {bname} missing generateSecondaryUV=true!");
                }
                foundBelcourt++;
                var mf = go.GetComponentInChildren<MeshFilter>(true);
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                Debug.Log($"[AUDIT BELCOURT] {bname} | Tris={tris} | LightmapUV={mi.generateSecondaryUV}");
            }

            // 5C. Audit all 5 V3 TripoHero Sculptural FBXs (exist + V3 faceted importer settings + 0 non-canonical materials)
            int validTripoHero = 0;
            int tripoNonCanonicalMats = 0;
            foreach (string tname in ExpectedTripoHeroModels)
            {
                string path = $"{OutstanderModelImporter.TripoHeroRoot}{tname}";
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (go == null || mi == null)
                {
                    Debug.LogError($"[AUDIT FAIL] Missing TripoHero FBX: {path}");
                    continue;
                }

                int totalTris = 0;
                var meshFilters = go.GetComponentsInChildren<MeshFilter>(true);
                for (int m = 0; m < meshFilters.Length; m++)
                {
                    if (meshFilters[m] != null && meshFilters[m].sharedMesh != null)
                    {
                        totalTris += meshFilters[m].sharedMesh.triangles.Length / 3;
                    }
                }

                int totalMatSlots = 0;
                int badMatCount = 0;
                var badMatNames = new List<string>();
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    var mats = renderers[r] != null ? renderers[r].sharedMaterials : null;
                    if (mats == null) continue;
                    for (int s = 0; s < mats.Length; s++)
                    {
                        totalMatSlots++;
                        Material mat = mats[s];
                        if (mat == null)
                        {
                            badMatCount++;
                            badMatNames.Add("<null>");
                            continue;
                        }

                        string matAssetPath = AssetDatabase.GetAssetPath(mat);
                        bool isPersistedCanonical =
                            OutstanderModelImporter.IsCanonicalSlotName(mat.name) &&
                            !string.IsNullOrEmpty(matAssetPath) &&
                            matAssetPath.StartsWith(OutstanderModelImporter.CanonicalMaterialsDir, StringComparison.OrdinalIgnoreCase);

                        if (!isPersistedCanonical)
                        {
                            badMatCount++;
                            badMatNames.Add($"{mat.name}({(string.IsNullOrEmpty(matAssetPath) ? "embedded" : matAssetPath)})");
                        }
                    }
                }

                tripoNonCanonicalMats += badMatCount;

                float expectedSmoothAngle = tname.StartsWith("Vigil_RushChair_Tripo", StringComparison.OrdinalIgnoreCase) ? 60f : 32f;
                bool importerOk =
                    mi.generateSecondaryUV &&
                    mi.importNormals == ModelImporterNormals.Calculate &&
                    Mathf.Abs(mi.normalSmoothingAngle - expectedSmoothAngle) <= 1f &&
                    mi.isReadable &&
                    mi.materialImportMode == ModelImporterMaterialImportMode.ImportStandard;

                if (!importerOk)
                {
                    Debug.LogError($"[AUDIT FAIL] TripoHero {tname} V4 importer mismatch: LightmapUV={mi.generateSecondaryUV}, Normals={mi.importNormals}, SmoothAngle={mi.normalSmoothingAngle:F1} (expected {expectedSmoothAngle:F0}), Readable={mi.isReadable}, MatMode={mi.materialImportMode}");
                }
                if (badMatCount > 0)
                {
                    Debug.LogError($"[AUDIT FAIL] TripoHero {tname} has {badMatCount} non-canonical material(s): {string.Join(", ", badMatNames)}");
                }
                if (totalTris <= 0 || totalMatSlots <= 0)
                {
                    Debug.LogError($"[AUDIT FAIL] TripoHero {tname} invalid geometry/materials: Tris={totalTris}, MatSlots={totalMatSlots}");
                }

                if (importerOk && badMatCount == 0 && totalTris > 0 && totalMatSlots > 0)
                {
                    validTripoHero++;
                }

                Debug.Log($"[AUDIT TRIPO] {tname} | Tris={totalTris} | LightmapUV={mi.generateSecondaryUV} | Normals={mi.importNormals}({mi.normalSmoothingAngle:F0}deg) | MatSlots={totalMatSlots} | NonCanonicalMats={badMatCount}");
            }

            if (validTripoHero != ExpectedTripoHeroModels.Length || tripoNonCanonicalMats > 0)
            {
                Debug.LogError($"[AUDIT FAIL] TripoHero={validTripoHero}/{ExpectedTripoHeroModels.Length} (NonCanonicalMats={tripoNonCanonicalMats})");
            }
            else
            {
                Debug.Log($"[AUDIT PASS] TripoHero={validTripoHero}/{ExpectedTripoHeroModels.Length} verified with 0 non-canonical materials.");
            }

            // 6. Audit all 14 Shared Motions for 0 animationImportWarnings & Rebuild Both AnimatorControllers
            int motionClipCount = 0;
            if (AssetDatabase.IsValidFolder("Assets/_Project/Animations/SharedMotions"))
            {
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Animations/SharedMotions" });
                foreach (string g in guids)
                {
                    string mpath = AssetDatabase.GUIDToAssetPath(g);
                    string fname = Path.GetFileName(mpath);
                    var clips = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                    var av = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<Avatar>().FirstOrDefault();
                    string mWarn = GetAnimationImportWarnings(mpath);
                    if (!string.IsNullOrEmpty(mWarn))
                    {
                        totalAnimWarnings++;
                        Debug.LogError($"[AUDIT ANIM WARN] {fname}: {mWarn}");
                    }
                    bool expectOneShot = fname.IndexOf("Collapse", StringComparison.OrdinalIgnoreCase) >= 0
                        || fname.IndexOf("Recoil_Stagger", StringComparison.OrdinalIgnoreCase) >= 0;
                    foreach (var cl in clips)
                    {
                        if (expectOneShot && cl.isLooping)
                        {
                            Debug.LogError($"[AUDIT FAIL] {fname} clip {cl.name} MUST be non-looping!");
                        }
                        else if (!expectOneShot && !cl.isLooping)
                        {
                            Debug.LogError($"[AUDIT FAIL] {fname} clip {cl.name} expected looping=true!");
                        }
                    }
                    motionClipCount += clips.Count;
                    Debug.Log($"[AUDIT MOTION] {fname} | Humanoid={(av != null && av.isHuman && av.isValid)} | Clips={clips.Count} ({string.Join(",", clips.Select(c => $"{c.name}:{c.length:F1}s:loop={c.isLooping}"))}) | AnimWarn={(string.IsNullOrEmpty(mWarn) ? "0" : "WARN")}");
                }
            }

            if (motionClipCount < 14)
            {
                Debug.LogError($"[AUDIT FAIL] SharedMotions expected 14 Humanoid clips, found {motionClipCount}");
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

            // 9. Automated Runtime/Scene Verification Pass (6-District Town, 2F Balcony, 8 Inspections, Dynamic Relocation, 8 Endings, CourtCrossPaddles=0)
            bool qaPass = RunAutomatedSceneAndScheduleVerification(out int courtCrossPaddles);

            // 10. Capture FULL V3 Screenshot Matrix (5 Acts + 6 Belcourt Views + 16 V3 Landmark Shots + 8 Ending Keyframes)
            CaptureAllQaSnapshots();

            Debug.Log($"[OutstanderAssetAudit] === SUMMARY: Humanoid={validHumanoid}/14 (missing={missingChars}), HeroProps={foundProps}/10, BelcourtLandmarks={foundBelcourt}/10, TripoHero={validTripoHero}/{ExpectedTripoHeroModels.Length}, TripoNonCanonicalMats={tripoNonCanonicalMats}, CourtCrossPaddles={courtCrossPaddles}, MotionClips={motionClipCount}, AnimWarnings={totalAnimWarnings}, VolumeComps={nonNullVolumeComps}/6, BakedGI={bakeOk}, AutomatedQA={qaPass} ===");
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

        private static bool RunAutomatedSceneAndScheduleVerification(out int courtCrossPaddles)
        {
            bool allOk = true;
            courtCrossPaddles = 0;

            // A. Verify Dog Animator Controller non-null on Street_Salamano's Char_SalamanoDog
            var algiers = FindSceneRootByName("Zone_AlgiersBalcony");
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

            // Day 11 Night: Lost Dog! Char_SalamanoDog.activeSelf MUST be false, TimeOfDay == Day11Night, Kerosene Lamp ON!
            eng.AdvanceToNextDay(1); // Day 11
            eng.Day11IncidentResolved = true;
            sched.RefreshAlgiersWorldForCurrentTime(eng, null, null);
            bool d11Ok = sched.CurrentTimeOfDay == AlgiersTimeOfDay.Day11Night
                && !sched.IsSalamanoDogVisibleInScene()
                && sched.IsNpcVisibleInScene(NpcId.Salamano)
                && sched.IsOldTownKeroseneLightLit()
                && !sched.IsNpcVisibleInScene(NpcId.Boss);
            LogQaAssert("Day11_Night_LostDogHidden_KeroseneLit", d11Ok, ref allOk);

            // E. Verify 2F Real Balcony height >= 4.2m, all 6 Belcourt districts, and all 8 new [E] inspection triggers
            if (algiers != null)
            {
                Transform balSpot = algiers.transform.Find("Spot_BalconyChair");
                bool balHeightOk = balSpot != null && balSpot.localPosition.y >= 4.2f;
                LogQaAssert($"Belcourt_2F_Balcony_Height({(balSpot != null ? balSpot.localPosition.y : -1f):F2}m)", balHeightOk, ref allOk);

                string[] requiredLandmarks =
                {
                    "MeursaultExteriorStaircase", "MeursaultOverhangingBalcony", "AlgiersTramBusStop",
                    "AlgiersNewsstandKiosk", "AlgiersCornerFountain", "AlgiersCinemaFernandel",
                    "AlgiersGrocerStall", "AlgiersWestBathingJetty", "AlgiersFloatingBathingRaft",
                    "AlgiersHarborCranePier", "AlgiersAlleyArch_Main", "AlgiersAlleyArch_North"
                };
                bool allLandmarksPresent = requiredLandmarks.All(n => algiers.transform.Find(n) != null);
                LogQaAssert("Belcourt_6Districts_AllLandmarksPresent", allLandmarksPresent, ref allOk);

                var interIds = new HashSet<string>(
                    algiers.GetComponentsInChildren<WorldInteractable>(true).Select(w => w.interactId),
                    StringComparer.OrdinalIgnoreCase);
                string[] requiredInspections =
                {
                    "belcourt_cinema", "belcourt_raft", "belcourt_newsstand", "belcourt_fountain",
                    "belcourt_grocer", "belcourt_crane", "belcourt_kerosene", "belcourt_busstop"
                };
                bool allInspOk = requiredInspections.All(id => interIds.Contains(id));
                LogQaAssert("Belcourt_8NewInspectionsPresent", allInspOk, ref allOk);
            }

            // F. Verify Dynamic NPC Relocation across Beats (Raymond 3 stages, RobotWoman 2 stages, Marie 2 stages + Milestone)
            {
                var relEng = new HiddenNarrativeEngine();
                relEng.StartJuneSummerCalendar();
                relEng.AdvanceToNextDay(14); // Day 17 Sat Slot 1 (all NPCs present)
                sched.RefreshAlgiersWorldForCurrentTime(relEng, null, null);
                Vector3 ray0 = sched.GetNpcLocalPosition(NpcId.Raymond);
                Vector3 rob0 = sched.GetNpcLocalPosition(NpcId.RobotWoman);
                Vector3 mar0 = sched.GetNpcLocalPosition(NpcId.Marie);

                relEng.RecordCasualHangout(NpcId.Raymond); // 1 -> Tram Stop shadow
                relEng.RecordCasualHangout(NpcId.RobotWoman); // 1 -> Tram Stop standing
                relEng.RecordCasualHangout(NpcId.Marie); // 1 -> Cinema Fernandel
                sched.RefreshAlgiersWorldForCurrentTime(relEng, null, null);
                Vector3 ray1 = sched.GetNpcLocalPosition(NpcId.Raymond);
                Vector3 rob1 = sched.GetNpcLocalPosition(NpcId.RobotWoman);
                Vector3 mar1 = sched.GetNpcLocalPosition(NpcId.Marie);
                bool tramShadowsOn = sched.IsTramShadowFiguresVisible();

                relEng.RecordCasualHangout(NpcId.Raymond); // 2 -> Milestone on 2F Apartment landing!
                relEng.RecordCasualHangout(NpcId.Marie);   // 2
                relEng.RecordCasualHangout(NpcId.Marie);   // 3 -> Milestone back on West Bathing Jetty!
                sched.RefreshAlgiersWorldForCurrentTime(relEng, null, null);
                Vector3 ray2 = sched.GetNpcLocalPosition(NpcId.Raymond);
                Vector3 marMs = sched.GetNpcLocalPosition(NpcId.Marie);

                bool relocOk = ray0.x > 10f && ray1.x < -4f && tramShadowsOn && ray2.y >= 4.2f
                    && rob0.x > 12f && rob1.x < -4f
                    && mar0.z > 30f && mar1.x > 5f && mar1.z < 20f && marMs.z > 30f;
                LogQaAssert("Belcourt_DynamicNpcRelocation_AllBeats", relocOk, ref allOk);
            }

            // G. Verify Act 4 Strings-Only Absolute Lock (CourtCrossPaddles=0 on Zone_MarionetteCourt)
            var courtZone = FindSceneRootByName("Zone_MarionetteCourt");
            if (courtZone == null)
            {
                Debug.LogError("[QA FAIL] Zone_MarionetteCourt not found in scene for CourtCrossPaddles=0 audit!");
                allOk = false;
            }
            else
            {
                var baseOffenders = new List<string>();
                courtCrossPaddles = CountForbiddenCourtCrossPaddles(courtZone, baseOffenders);
                if (courtCrossPaddles > 0)
                {
                    Debug.LogError($"[QA FAIL] CourtCrossPaddles={courtCrossPaddles} on Zone_MarionetteCourt (MUST BE 0): {string.Join(", ", baseOffenders)}");
                }
                LogQaAssert($"CourtCrossPaddles=0(found={courtCrossPaddles})", courtCrossPaddles == 0, ref allOk);
            }

            // H. Verify All 8 Endings Cinematic Keyframe Staging via EndingCinematicDirector
            var endDir = UnityEngine.Object.FindAnyObjectByType<EndingCinematicDirector>(FindObjectsInactive.Include);
            if (endDir == null)
            {
                Debug.LogError("[QA FAIL] EndingCinematicDirector not found in scene!");
                allOk = false;
            }
            else
            {
                EndingId[] allEndings =
                {
                    EndingId.EternalSunday_1A, EndingId.GreyParis_1B, EndingId.DarkSea_2,
                    EndingId.GentleIndifference_3A, EndingId.IsolatedScapegoat_3B,
                    EndingId.MarionetteMask_3C, EndingId.ThreeYearsLight_3D, EndingId.InvincibleSummer_4
                };
                bool endingsOk = true;
                foreach (var eId in allEndings)
                {
                    if (!endDir.ConfigureEndingKeyFrame(eId, out var zGo, out _, out _, out _) || zGo == null)
                    {
                        Debug.LogError($"[QA FAIL] EndingCinematicDirector failed staging for {eId}");
                        endingsOk = false;
                    }
                    else if (eId == EndingId.MarionetteMask_3C)
                    {
                        var ending3cOffenders = new List<string>();
                        int ending3cPaddles = CountForbiddenCourtCrossPaddles(zGo, ending3cOffenders);
                        if (ending3cPaddles > 0)
                        {
                            courtCrossPaddles += ending3cPaddles;
                            Debug.LogError($"[QA FAIL] Ending 3C MarionetteMask spawned {ending3cPaddles} forbidden cross-paddle(s): {string.Join(", ", ending3cOffenders)}");
                            endingsOk = false;
                        }
                    }
                }
                endDir.RestoreDefaultStaging();
                Transform restoredChaplain = endDir.prisonRoot != null ? endDir.prisonRoot.Find("Prison_Chaplain") : null;
                Vector3 expectedChaplainLocal = new Vector3(0.45f, 0f, 1.35f);
                Transform chaplainAnchor = endDir.prisonRoot != null ? endDir.prisonRoot.Find("V3_Prison_ChaplainSpawn") : null;
                if (chaplainAnchor != null)
                {
                    expectedChaplainLocal = endDir.prisonRoot.InverseTransformPoint(chaplainAnchor.position);
                }
                bool chaplainRestored = restoredChaplain != null
                    && restoredChaplain.gameObject.activeSelf
                    && Vector3.Distance(restoredChaplain.localPosition, expectedChaplainLocal) < 0.05f;
                LogQaAssert("EndingCinematicDirector_All8EndingsStaged_AndRestored", endingsOk && chaplainRestored, ref allOk);
            }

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

        private static GameObject FindSceneRootByName(string rootName)
        {
            foreach (GameObject rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (string.Equals(rootGo.name, rootName, StringComparison.Ordinal))
                {
                    return rootGo;
                }
            }
            return null;
        }

        private static int CountForbiddenCourtCrossPaddles(GameObject courtZone, List<string> offenders = null)
        {
            if (courtZone == null) return 0;
            int count = 0;
            var transforms = courtZone.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                string goName = transforms[i].name;
                for (int t = 0; t < ForbiddenCourtCrossPaddleTokens.Length; t++)
                {
                    if (goName.IndexOf(ForbiddenCourtCrossPaddleTokens[t], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        count++;
                        offenders?.Add(goName);
                        break;
                    }
                }
            }
            return count;
        }

        private static void ApplyZoneLighting(
            Material sky,
            Color sunCol,
            float sunInt,
            Vector3 sunRot,
            Color ambSky,
            Color ambEq,
            Color ambGnd,
            Light sunLight)
        {
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGnd;
            if (sunLight != null)
            {
                sunLight.color = sunCol;
                sunLight.intensity = sunInt;
                sunLight.transform.rotation = Quaternion.Euler(sunRot);
            }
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
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            string[] allZones = { "Zone_MarengoVigil", "Zone_AlgiersBalcony", "Zone_BlindingBeach", "Zone_MarionetteCourt", "Zone_PrisonCell" };
            var zoneSet = new HashSet<string>(allZones, StringComparer.Ordinal);
            var zoneGos = new Dictionary<string, GameObject>();
            var prevActive = new Dictionary<string, bool>();
            GameObject playerObj = null;
            Light sunLight = null;
            foreach (GameObject rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (zoneSet.Contains(rootGo.name))
                {
                    zoneGos[rootGo.name] = rootGo;
                    prevActive[rootGo.name] = rootGo.activeSelf;
                }
                else if (rootGo.name == "MeursaultPlayer")
                {
                    playerObj = rootGo;
                }
                else if (rootGo.name == "Sun Key Light")
                {
                    sunLight = rootGo.GetComponent<Light>();
                }
            }

            // CRITICAL FIX: Hide MeursaultPlayer so FP hands NEVER photobomb third-person overview captures!
            bool prevPlayerActive = playerObj != null && playerObj.activeSelf;
            if (playerObj != null) playerObj.SetActive(false);

            var daySky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/VibrantDaySky.mat");
            var beachSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/BeachBlazingSky.mat");
            var nightSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Settings/StarryNightSky.mat");
            var sched = UnityEngine.Object.FindAnyObjectByType<AlgiersScheduleDirector>(FindObjectsInactive.Include);
            var marionetteStage = UnityEngine.Object.FindAnyObjectByType<MarionetteCourtStage>(FindObjectsInactive.Include);
            Palette.ResetGlobalVisualState();

            // Canonical lighting presets per Act
            var vigilLight = (sky: daySky, sunCol: new Color(1f, 0.90f, 0.72f), sunInt: 1.25f, sunRot: new Vector3(40f, -35f, 0f), ambSky: new Color(0.54f, 0.44f, 0.30f), ambEq: Palette.SaffronWall * 0.44f, ambGnd: Palette.UltramarineShadow * 0.56f);
            var algiersLight = (sky: daySky, sunCol: new Color(1f, 0.94f, 0.80f), sunInt: 1.48f, sunRot: new Vector3(48f, -40f, 0f), ambSky: Palette.CobaltSky * 0.62f, ambEq: Palette.SaffronWall * 0.46f, ambGnd: Palette.UltramarineShadow * 0.52f);
            var beachLight = (sky: beachSky, sunCol: new Color(1f, 0.84f, 0.42f), sunInt: 1.85f, sunRot: new Vector3(58f, -32f, 0f), ambSky: Palette.BeachSkyTop * 0.68f, ambEq: Palette.BeachSkyHorizon * 0.58f, ambGnd: Palette.CoralTerracotta * 0.48f);
            var courtLight = (sky: daySky, sunCol: new Color(1f, 0.85f, 0.56f), sunInt: 1.45f, sunRot: new Vector3(46f, -52f, 0f), ambSky: Palette.SaffronWall * 0.48f, ambEq: Palette.CoralTerracotta * 0.38f, ambGnd: Palette.CourtFloorUltramarine * 0.62f);
            var prisonLight = (sky: nightSky, sunCol: new Color(0.55f, 0.72f, 1f), sunInt: 0.70f, sunRot: new Vector3(32f, 145f, 0f), ambSky: new Color(0.14f, 0.24f, 0.48f), ambEq: new Color(0.18f, 0.26f, 0.46f), ambGnd: Palette.CellNightBlue * 0.88f);

            // 1. Five Primary Act Overview Captures (driven directly by each zone's child AuditCameraAnchor & AuditLookAtAnchor!)
            var actShots = new (string file, string zone, float fov, Material sky, Color sunCol, float sunInt, Vector3 sunRot, Color ambSky, Color ambEq, Color ambGnd)[]
            {
                ("act1_vigil.png",  "Zone_MarengoVigil",    56f, vigilLight.sky,   vigilLight.sunCol,   vigilLight.sunInt,   vigilLight.sunRot,   vigilLight.ambSky,   vigilLight.ambEq,   vigilLight.ambGnd),
                ("act2_algiers.png","Zone_AlgiersBalcony",  58f, algiersLight.sky, algiersLight.sunCol, algiersLight.sunInt, algiersLight.sunRot, algiersLight.ambSky, algiersLight.ambEq, algiersLight.ambGnd),
                ("act3_beach.png",  "Zone_BlindingBeach",   58f, beachLight.sky,   beachLight.sunCol,   beachLight.sunInt,   beachLight.sunRot,   beachLight.ambSky,   beachLight.ambEq,   beachLight.ambGnd),
                ("act4_court.png",  "Zone_MarionetteCourt", 58f, courtLight.sky,   courtLight.sunCol,   courtLight.sunInt,   courtLight.sunRot,   courtLight.ambSky,   courtLight.ambEq,   courtLight.ambGnd),
                ("act5_prison.png", "Zone_PrisonCell",      58f, prisonLight.sky,  prisonLight.sunCol,  prisonLight.sunInt,  prisonLight.sunRot,  prisonLight.ambSky,  prisonLight.ambEq,  prisonLight.ambGnd),
            };

            foreach (var shot in actShots)
            {
                if (!zoneGos.TryGetValue(shot.zone, out var activeZone)) continue;
                SetOnlyZoneActive(zoneGos, shot.zone);
                ApplyZoneLighting(shot.sky, shot.sunCol, shot.sunInt, shot.sunRot, shot.ambSky, shot.ambEq, shot.ambGnd, sunLight);

                bool isCourtAct = shot.zone == "Zone_MarionetteCourt";
                if (isCourtAct)
                {
                    marionetteStage?.SetTheaterActive(true, 1.0f);
                }

                Transform camAnchor = activeZone.transform.Find("AuditCameraAnchor");
                Transform lookAnchor = activeZone.transform.Find("AuditLookAtAnchor");
                Vector3 cPos = camAnchor != null ? camAnchor.position : activeZone.transform.position + new Vector3(0, 1.7f, -3f);
                Vector3 lPos = lookAnchor != null ? lookAnchor.position : activeZone.transform.position + new Vector3(0, 1.2f, 3f);

                RenderZoneSnapshot(cam, camGo, rt, tex, activeZone, stateClipMap, cPos, lPos, shot.fov, shot.file, projOutDir);

                if (isCourtAct)
                {
                    marionetteStage?.SetTheaterActive(false);
                }
            }

            // 2. SIX Preserved Belcourt Coastal Town Showcase Captures (Sunlit Day 17 cast + Day 11 Lost Dog Night!)
            if (zoneGos.TryGetValue("Zone_AlgiersBalcony", out var algiersZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_AlgiersBalcony");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(algiersLight.sky, algiersLight.sunCol, algiersLight.sunInt, algiersLight.sunRot, algiersLight.ambSky, algiersLight.ambEq, algiersLight.ambGnd, sunLight);
                if (sched != null)
                {
                    var d17 = new HiddenNarrativeEngine();
                    d17.StartJuneSummerCalendar();
                    d17.AdvanceToNextDay(14); // Day 17 Slot 1: all 6 NPCs + dog visible in sunlit town
                    sched.RefreshAlgiersWorldForCurrentTime(d17, null, null);
                }

                Vector3 aOrig = algiersZone.transform.position;

                // (1) Sweeping Town Overview from elevated South-West overlooking Rue de Lyon, 2F Balcony, Cinema, Café, Tram & Sea
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(-13.5f, 15.5f, -20.5f),
                    aOrig + new Vector3(4.5f, 1.5f, 14.0f),
                    58f, "town_overview.png", projOutDir);

                // (2) Real 2F Balcony View (y = 4.35m + eye height 1.50m) looking down Rue de Lyon, Streetcar & Cinéma Fernandel
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(0.55f, 5.85f, -18.55f),
                    aOrig + new Vector3(2.5f, 2.2f, 5.5f),
                    58f, "town_balcony_view.png", projOutDir);

                // (3) Cinéma Fernandel Art-Deco Marquee + Café Céleste Terrace + Grocer Stall + Billiard Bar (clear of catenary poles!)
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(9.8f, 3.2f, -12.4f),
                    aOrig + new Vector3(20.0f, 3.2f, -2.8f),
                    56f, "town_cinema_cafe.png", projOutDir);

                // (4) West Port Bathing Jetty with Striped Cabanas, Marie, Floating Bathing Raft & Sailboats
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(-22.2f, 4.4f, 26.2f),
                    aOrig + new Vector3(-17.4f, 0.9f, 35.6f),
                    54f, "town_bathing_jetty.png", projOutDir);

                // (5) East Harbor Shipping Office + 7.7m Lattice Cargo Crane Pier + Newsstand Kiosk + Boss
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(9.8f, 4.2f, 15.8f),
                    aOrig + new Vector3(22.2f, 2.8f, 25.6f),
                    54f, "town_harbor_crane.png", projOutDir);

                // (6) Day 11 Lost Dog Night inside Old-Town Casbah Alley: Arch Bridge, Glowing Wall Kerosene Lantern & Stooped Salamano (Dog Hidden!)
                if (sched != null)
                {
                    var d11 = new HiddenNarrativeEngine();
                    d11.StartJuneSummerCalendar();
                    d11.AdvanceToNextDay(8); // Day 11
                    d11.Day11IncidentResolved = true;
                    sched.RefreshAlgiersWorldForCurrentTime(d11, null, null);
                }
                RenderZoneSnapshot(cam, camGo, rt, tex, algiersZone, stateClipMap,
                    aOrig + new Vector3(-11.2f, 2.15f, 2.35f),
                    aOrig + new Vector3(-18.2f, 1.45f, 0.40f),
                    54f, "town_old_alley_night.png", projOutDir);

                // Restore Day 17 sunlit state
                if (sched != null)
                {
                    var d17r = new HiddenNarrativeEngine();
                    d17r.StartJuneSummerCalendar();
                    d17r.AdvanceToNextDay(14);
                    sched.RefreshAlgiersWorldForCurrentTime(d17r, null, null);
                }
            }

            // 2B. SIXTEEN V3 Architectural Landmark QA Camera Captures (Docs/V3_SCENE_DECOMPOSITION_AND_MANIFEST.md Section 4.2B)
            // Zone 1 — Act 1: Marengo Courtyard, Veranda & Pure Indoor Director Corridor (#1 - #2)
            if (zoneGos.TryGetValue("Zone_MarengoVigil", out var v3VigilZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_MarengoVigil");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(vigilLight.sky, vigilLight.sunCol, vigilLight.sunInt, vigilLight.sunRot, vigilLight.ambSky, vigilLight.ambEq, vigilLight.ambGnd, sunLight);
                Vector3 z1Orig = v3VigilZone.transform.position;

                // #1 Sunlit cypress courtyard, 3-arch colonial veranda & cobalt French doors
                RenderZoneSnapshot(cam, camGo, rt, tex, v3VigilZone, stateClipMap,
                    z1Orig + new Vector3(-20.20f, 2.10f, -4.80f),
                    z1Orig + new Vector3(-7.20f, 1.90f, 0.60f),
                    56f, "v3_act1_courtyard_veranda.png", projOutDir);

                // #2 Half-open solid wood back doorway into pure-interior whitewashed Director corridor
                RenderZoneSnapshot(cam, camGo, rt, tex, v3VigilZone, stateClipMap,
                    z1Orig + new Vector3(0.60f, 1.70f, 3.20f),
                    z1Orig + new Vector3(0.60f, 1.55f, 11.40f),
                    52f, "v3_act1_indoor_corridor.png", projOutDir);
            }

            // Zone 2 — Act 2: Belcourt 220m x 180m 3-Tier Coastal Port Town (#3 - #9)
            if (zoneGos.TryGetValue("Zone_AlgiersBalcony", out var v3AlgiersZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_AlgiersBalcony");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(algiersLight.sky, algiersLight.sunCol, algiersLight.sunInt, algiersLight.sunRot, algiersLight.ambSky, algiersLight.ambEq, algiersLight.ambGnd, sunLight);
                if (sched != null)
                {
                    var d17 = new HiddenNarrativeEngine();
                    d17.StartJuneSummerCalendar();
                    d17.AdvanceToNextDay(14); // Day 17 Midday sunlit cast
                    sched.RefreshAlgiersWorldForCurrentTime(d17, null, null);
                }
                Vector3 z2Orig = v3AlgiersZone.transform.position;

                // #3 Full 220m x 180m 3-tier parallel port master aerial
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(-82.00f, 68.00f, -76.00f),
                    z2Orig + new Vector3(10.00f, 0.00f, 24.00f),
                    52f, "v3_act2_master_aerial.png", projOutDir);

                // #4 Rock-shielded West Bathing Cove, 6 cabanas, timber jetty, Marie & floating raft
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(-46.00f, 9.50f, 36.00f),
                    z2Orig + new Vector3(-66.00f, 0.50f, 56.00f),
                    54f, "v3_act2_west_bathing_cove.png", projOutDir);

                // #5 East Commercial Cargo Port: 2x CargoSteamer_Tripo, HarborCrane_Tripo, lighthouse, warehouses & Shipping Office
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(42.00f, 11.50f, 34.00f),
                    z2Orig + new Vector3(72.00f, 3.80f, 62.00f),
                    54f, "v3_act2_east_cargo_port.png", projOutDir);

                // #6 Horizontal E-W Rue de Lyon tram strip, BelcourtTram_Tripo, ColonialBus_Tripo, Cinema, Café & Grocer
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(-26.00f, 3.80f, -3.50f),
                    z2Orig + new Vector3(16.00f, 2.80f, 10.50f),
                    56f, "v3_act2_ruelyon_tram_strip.png", projOutDir);

                // #7 View from Meursault's 2F balcony down Central Palm Sea-Alley to sailboats & horizon
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(-0.20f, 5.75f, -9.00f),
                    z2Orig + new Vector3(-4.00f, 1.80f, 48.00f),
                    52f, "v3_act2_balcony_sea_alley.png", projOutDir);

                // #9 South hillside stepped residences looking toward NE Classical Courthouse Dome skyline & bay
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(32.00f, 7.20f, -48.00f),
                    z2Orig + new Vector3(72.00f, 18.00f, -56.00f),
                    50f, "v3_act2_hillside_courthouse.png", projOutDir);

                // #8 Day 11 Lost Dog Night inside SW Casbah flying arch alley (dog hidden, kerosene lamp lit)
                if (sched != null)
                {
                    var d11 = new HiddenNarrativeEngine();
                    d11.StartJuneSummerCalendar();
                    d11.AdvanceToNextDay(8); // Day 11
                    d11.Day11IncidentResolved = true;
                    sched.RefreshAlgiersWorldForCurrentTime(d11, null, null);
                }
                RenderZoneSnapshot(cam, camGo, rt, tex, v3AlgiersZone, stateClipMap,
                    z2Orig + new Vector3(-28.50f, 2.15f, -16.50f),
                    z2Orig + new Vector3(-34.20f, 1.75f, -24.50f),
                    54f, "v3_act2_casbah_night.png", projOutDir);

                // Restore Day 17 sunlit state cleanly
                if (sched != null)
                {
                    var d17r = new HiddenNarrativeEngine();
                    d17r.StartJuneSummerCalendar();
                    d17r.AdvanceToNextDay(14);
                    sched.RefreshAlgiersWorldForCurrentTime(d17r, null, null);
                }
            }

            // Zone 3 — Act 3: Masson Sea-Facing Bungalow & 160m Blinding Beach Spring Headland (#10 - #11)
            if (zoneGos.TryGetValue("Zone_BlindingBeach", out var v3BeachZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_BlindingBeach");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(beachLight.sky, beachLight.sunCol, beachLight.sunInt, beachLight.sunRot, beachLight.ambSky, beachLight.ambEq, beachLight.ambGnd, sunLight);
                Vector3 z3Orig = v3BeachZone.transform.position;

                // #10 Masson's Bungalow anchored into rear sandstone cliff bluff with veranda & stairs facing seaward (+Z)
                RenderZoneSnapshot(cam, camGo, rt, tex, v3BeachZone, stateClipMap,
                    z3Orig + new Vector3(14.00f, 4.20f, 10.50f),
                    z3Orig + new Vector3(-1.00f, 2.40f, -6.50f),
                    54f, "v3_act3_bungalow_cliff_back.png", projOutDir);

                // #11 Stepped terracotta spring headland overhang, shadow cove, spring basin & Musa blade glint
                RenderZoneSnapshot(cam, camGo, rt, tex, v3BeachZone, stateClipMap,
                    z3Orig + new Vector3(148.50f, 1.85f, 3.20f),
                    z3Orig + new Vector3(160.20f, 1.15f, 0.90f),
                    52f, "v3_act3_spring_headland.png", projOutDir);
            }

            // Zone 4 — Act 4: Realistic French Cour d'Assises Strings-Only & Unstrung Gallery Verification (#12 - #13)
            if (zoneGos.TryGetValue("Zone_MarionetteCourt", out var v3CourtZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_MarionetteCourt");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(courtLight.sky, courtLight.sunCol, courtLight.sunInt, courtLight.sunRot, courtLight.ambSky, courtLight.ambEq, courtLight.ambGnd, sunLight);
                marionetteStage?.SetTheaterActive(true, 1.0f);
                Vector3 z4Orig = v3CourtZone.transform.position;

                // #12 High-angle strings-only close-up on Judge+Assessors, Clerk & 12 Jurors (ZERO wooden cross-paddles)
                RenderZoneSnapshot(cam, camGo, rt, tex, v3CourtZone, stateClipMap,
                    z4Orig + new Vector3(-2.40f, 2.90f, 4.20f),
                    z4Orig + new Vector3(3.20f, 3.60f, 8.80f),
                    56f, "v3_act4_strings_only_closeup.png", projOutDir);

                // #13 Public Gallery verification confirming friends & spectators have ZERO marionette strings
                RenderZoneSnapshot(cam, camGo, rt, tex, v3CourtZone, stateClipMap,
                    z4Orig + new Vector3(1.80f, 2.10f, 3.20f),
                    z4Orig + new Vector3(-6.20f, 1.45f, 2.60f),
                    56f, "v3_act4_gallery_unstrung.png", projOutDir);

                marionetteStage?.SetTheaterActive(false);
            }

            // Zone 5 — Act 5: Condemned Prison Cell Solitude, Cot Starry Window & Chaplain Entry (#14 - #16)
            if (zoneGos.TryGetValue("Zone_PrisonCell", out var v3PrisonZone))
            {
                SetOnlyZoneActive(zoneGos, "Zone_PrisonCell");
                Palette.ResetGlobalVisualState();
                ApplyZoneLighting(prisonLight.sky, prisonLight.sunCol, prisonLight.sunInt, prisonLight.sunRot, prisonLight.ambSky, prisonLight.ambEq, prisonLight.ambGnd, sunLight);
                Vector3 z5Orig = v3PrisonZone.transform.position;

                Transform chaplainT = v3PrisonZone.transform.Find("Prison_Chaplain");
                if (chaplainT == null)
                {
                    chaplainT = v3PrisonZone.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Prison_Chaplain");
                }
                bool prevChaplainActive = chaplainT != null && chaplainT.gameObject.activeSelf;

                // #14 Pre-Chaplain solitude: Czech newspaper on stool in moonlight + glowing arched peephole door
                if (chaplainT != null) chaplainT.gameObject.SetActive(false);
                RenderZoneSnapshot(cam, camGo, rt, tex, v3PrisonZone, stateClipMap,
                    z5Orig + new Vector3(-1.35f, 1.45f, -1.65f),
                    z5Orig + new Vector3(1.15f, 0.85f, 1.55f),
                    56f, "v3_act5_cell_solitude.png", projOutDir);

                // #15 First-person SmoothLieOnCot vantage gazing up through barred window into starry sky
                RenderZoneSnapshot(cam, camGo, rt, tex, v3PrisonZone, stateClipMap,
                    z5Orig + new Vector3(-1.82f, 0.92f, 0.25f),
                    z5Orig + new Vector3(0.00f, 2.45f, 2.65f),
                    58f, "v3_act5_cot_starry_window.png", projOutDir);

                // #16 Chaplain entered standing cleanly in moonlight shaft
                if (chaplainT != null) chaplainT.gameObject.SetActive(true);
                RenderZoneSnapshot(cam, camGo, rt, tex, v3PrisonZone, stateClipMap,
                    z5Orig + new Vector3(-0.80f, 1.55f, -1.65f),
                    z5Orig + new Vector3(0.55f, 1.35f, 1.15f),
                    54f, "v3_act5_chaplain_entry.png", projOutDir);

                if (chaplainT != null) chaplainT.gameObject.SetActive(prevChaplainActive);
            }

            // 3. ALL 8 BESPOKE 3D ENDING KEYFRAME CAPTURES (via EndingCinematicDirector.ConfigureEndingKeyFrame!)
            var endingDir = UnityEngine.Object.FindAnyObjectByType<EndingCinematicDirector>(FindObjectsInactive.Include);
            if (endingDir != null)
            {
                var endingShots = new (EndingId id, string file)[]
                {
                    (EndingId.EternalSunday_1A,      "ending_1a.png"),
                    (EndingId.GreyParis_1B,          "ending_1b.png"),
                    (EndingId.DarkSea_2,             "ending_2.png"),
                    (EndingId.GentleIndifference_3A, "ending_3a.png"),
                    (EndingId.IsolatedScapegoat_3B,  "ending_3b.png"),
                    (EndingId.MarionetteMask_3C,     "ending_3c.png"),
                    (EndingId.ThreeYearsLight_3D,    "ending_3d.png"),
                    (EndingId.InvincibleSummer_4,    "ending_4.png")
                };

                foreach (var es in endingShots)
                {
                    if (endingDir.ConfigureEndingKeyFrame(es.id, out GameObject activeEndingZone, out Vector3 eCamPos, out Vector3 eLookAt, out float eFov) && activeEndingZone != null)
                    {
                        RenderZoneSnapshot(cam, camGo, rt, tex, activeEndingZone, stateClipMap, eCamPos, eLookAt, eFov, es.file, projOutDir);
                    }
                    else
                    {
                        Debug.LogError($"[AUDIT SHOT FAIL] Could not stage ending keyframe {es.id}");
                    }
                }
            }

            // Reset all ending staging mutations cleanly after ending shots
            if (endingDir != null)
            {
                endingDir.RestoreDefaultStaging();
            }
            else
            {
                Palette.ResetGlobalVisualState();
                var mStage = UnityEngine.Object.FindAnyObjectByType<MarionetteCourtStage>(FindObjectsInactive.Include);
                mStage?.SetTheaterActive(false);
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
