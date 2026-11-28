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

namespace Outstander.EditorTools
{
    /// <summary>
    /// Headless Unity 6 batchmode asset auditor & 5-Act visual snapshotter for Outstander Route A.
    /// Invoked via:
    ///   Unity -batchmode -projectPath ... -executeMethod Outstander.EditorTools.OutstanderAssetAudit.RunFullAuditAndRebuild -quit
    /// </summary>
    public static class OutstanderAssetAudit
    {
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
            Debug.Log("[OutstanderAssetAudit] === STARTING FULL 3D ASSET AUDIT & REBUILD ===");

            // 1. Ensure canonical materials exist first
            OutstanderModelImporter.EnsureAllCanonicalMaterialAssets();

            // 2. Force-reimport all character models, hero props, and shared motions with updated OutstanderModelImporter rules
            AssetDatabase.ImportAsset("Assets/_Project/Models/Characters", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Project/Models/Scenes", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.IsValidFolder("Assets/_Project/Animations/SharedMotions"))
            {
                AssetDatabase.ImportAsset("Assets/_Project/Animations/SharedMotions", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3. Audit all 14 Humanoid Characters + 1 Generic Quadruped Dog
            int validHumanoid = 0;
            int missingChars = 0;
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
                Debug.Log($"[AUDIT CHAR] {fname} | Humanoid={(avatar != null && avatar.isHuman)} | Valid={(avatar != null && avatar.isValid)} | SkinnedTris={tris} | Mats={(smr != null ? string.Join(",", smr.sharedMaterials.Select(m => m != null ? m.name : "NULL")) : "NONE")}");
            }

            // Dog check
            {
                string dogPath = "Assets/_Project/Models/Characters/Char_SalamanoDog.fbx";
                var dogGo = AssetDatabase.LoadAssetAtPath<GameObject>(dogPath);
                var dogSmr = dogGo != null ? dogGo.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                var dogClips = AssetDatabase.LoadAllAssetsAtPath(dogPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                Debug.Log($"[AUDIT DOG] Char_SalamanoDog.fbx | Exists={dogGo != null} | Skinned={dogSmr != null} | Clips={dogClips.Count} ({string.Join(",", dogClips.Select(c => c.name))})");
            }

            // 4. Audit all 10 Hero Props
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
                var mr = go.GetComponentInChildren<MeshRenderer>(true);
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                Debug.Log($"[AUDIT PROP] {pname} | Tris={tris} | Mats={(mr != null ? string.Join(",", mr.sharedMaterials.Select(m => m != null ? m.name : "NULL")) : "NONE")}");
            }

            // 5. Audit Shared Motions & Rebuild AnimatorController
            int motionClipCount = 0;
            if (AssetDatabase.IsValidFolder("Assets/_Project/Animations/SharedMotions"))
            {
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Animations/SharedMotions" });
                foreach (string g in guids)
                {
                    string mpath = AssetDatabase.GUIDToAssetPath(g);
                    var clips = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                    var av = AssetDatabase.LoadAllAssetsAtPath(mpath).OfType<Avatar>().FirstOrDefault();
                    motionClipCount += clips.Count;
                    Debug.Log($"[AUDIT MOTION] {Path.GetFileName(mpath)} | Humanoid={(av != null && av.isHuman && av.isValid)} | Clips={clips.Count} ({string.Join(",", clips.Select(c => $"{c.name}:{c.length:F1}s"))})");
                }
            }

            OutstanderAnimatorBuilder.EnsureSharedActorController();

            // 6. Rebuild OutstanderPrototype.unity
            string buildMsg = OutstanderSceneBuilder.BuildPrototypeScene();
            Debug.Log($"[AUDIT SCENE] {buildMsg}");

            // 7. Capture 5-Act In-Engine Visual Verification Snapshots
            CaptureFiveActSnapshots();

            Debug.Log($"[OutstanderAssetAudit] === SUMMARY: Humanoid={validHumanoid}/14 (missing={missingChars}), HeroProps={foundProps}/10, MotionClips={motionClipCount} ===");
            AssetDatabase.SaveAssets();
        }

        private static void CaptureFiveActSnapshots()
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Tools", "Hunyuan3D", "output", "unity_act_qa");
            Directory.CreateDirectory(outDir);

            // Build stateName -> AnimationClip map from the shared AnimatorController so EditMode PlayableGraph evaluates Humanoid retargeting!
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
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 420f;
            cam.clearFlags = CameraClearFlags.Skybox;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            var shots = new (string name, string zoneName, Vector3 pos, Vector3 lookAt)[]
            {
                ("act1_vigil.png",  "Zone_MarengoVigil",    new Vector3(0.0f, 1.55f, -2.9f),  new Vector3(0.0f, 1.15f, 1.8f)),
                ("act2_algiers.png","Zone_AlgiersBalcony",  new Vector3(0.0f, 2.20f, 98.0f),  new Vector3(0.0f, 1.45f, 110.5f)),
                ("act3_beach.png",  "Zone_BlindingBeach",   new Vector3(-0.2f, 1.65f, 4.2f),  new Vector3(1.2f, 1.10f, 8.6f)),
                ("act4_court.png",  "Zone_MarionetteCourt", new Vector3(0.0f, 1.85f, 0.2f),   new Vector3(0.0f, 1.45f, 7.5f)),
                ("act5_prison.png", "Zone_PrisonCell",      new Vector3(-0.4f, 1.50f, 438.4f),new Vector3(0.35f, 1.35f, 441.8f)),
            };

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

            // Hide PlayerRig during third-person act overview snapshots so FP hands don't photobomb Act I!
            var playerRig = GameObject.Find("PlayerRig");
            bool prevPlayerActive = playerRig != null && playerRig.activeSelf;
            if (playerRig != null) playerRig.SetActive(false);

            foreach (var shot in shots)
            {
                foreach (var kv in zoneGos)
                {
                    kv.Value.SetActive(kv.Key == shot.zoneName);
                }

                // Evaluate Humanoid pose clips via EditMode PlayableGraph for every actor in the active zone
                var activeGraphs = new List<PlayableGraph>();
                if (zoneGos.TryGetValue(shot.zoneName, out var activeZone))
                {
                    var poseInits = activeZone.GetComponentsInChildren<Outstander.Gameplay.ActorPoseInitializer>(false);
                    foreach (var init in poseInits)
                    {
                        var anim = init.GetComponentInChildren<Animator>(false);
                        if (anim == null || !anim.isHuman) continue;
                        string stateName = init.InitialStateName;
                        if (!stateClipMap.TryGetValue(stateName, out var clip) || clip == null)
                        {
                            stateClipMap.TryGetValue("Idle_Stand", out clip);
                        }
                        if (clip == null) continue;
                        var graph = PlayableGraph.Create($"AuditPose_{init.name}");
                        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
                        var clipPlayable = AnimationClipPlayable.Create(graph, clip);
                        output.SetSourcePlayable(clipPlayable);
                        float sampleTime = Mathf.Clamp(clip.length * 0.45f, 0.1f, Mathf.Max(0.1f, clip.length - 0.1f));
                        clipPlayable.SetTime(sampleTime);
                        graph.Evaluate(0f);
                        activeGraphs.Add(graph);
                    }
                }

                camGo.transform.position = shot.pos;
                camGo.transform.LookAt(shot.lookAt);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, shot.name), tex.EncodeToPNG());
                Debug.Log($"[AUDIT SHOT] Saved {shot.name} (evaluated {activeGraphs.Count} Humanoid graphs)");

                foreach (var g in activeGraphs)
                {
                    if (g.IsValid()) g.Destroy();
                }
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            if (playerRig != null) playerRig.SetActive(prevPlayerActive);
            foreach (var kv in prevActive)
            {
                if (zoneGos.TryGetValue(kv.Key, out var go)) go.SetActive(kv.Value);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
