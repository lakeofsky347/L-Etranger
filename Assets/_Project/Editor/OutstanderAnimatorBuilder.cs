using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Outstander.EditorTools
{
    /// <summary>
    /// Builds and persists:
    /// 1. Shared Humanoid AnimatorController (Assets/_Project/Animations/OutstanderActorController.controller)
    ///    covering all 12 canonical T-Pose motion clips under Assets/_Project/Animations/SharedMotions/.
    /// 2. Generic Quadruped AnimatorController (Assets/_Project/Animations/DogAnimatorController.controller)
    ///    for Char_SalamanoDog.fbx (Dog_Idle_Breathe <-> Dog_Walk_Slow).
    /// </summary>
    public static class OutstanderAnimatorBuilder
    {
        public const string AnimationsDir = "Assets/_Project/Animations";
        public const string SharedMotionsDir = "Assets/_Project/Animations/SharedMotions";
        public const string ControllerPath = "Assets/_Project/Animations/OutstanderActorController.controller";
        public const string DogControllerPath = "Assets/_Project/Animations/DogAnimatorController.controller";
        public const string DogFbxPath = "Assets/_Project/Models/Characters/Char_SalamanoDog.fbx";

        [MenuItem("Outstander/Build Shared Animator Controller")]
        private static void BuildSharedActorControllerMenu() => EnsureSharedActorController();

        public static RuntimeAnimatorController EnsureSharedActorController()
        {
            if (!AssetDatabase.IsValidFolder(AnimationsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Animations");
            }

            var discoveredClips = DiscoverSharedClips();

            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ControllerPath)))
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsStooped", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSeated", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsMourning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWaving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("TriggerCollapse", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("TriggerRecoilStagger", AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;

            AnimationClip idleStand = FindBestClip(discoveredClips, "shared_idle_stand", "shared_idle", "standing_relax", "idle");
            AnimationClip idleSit = FindBestClip(discoveredClips, "marie_sit_courtgallery", "marie_sit", "shared_sit", "sit");
            AnimationClip walkClip = FindBestClip(discoveredClips, "shared_walk_slow", "walk_slow");
            AnimationClip walkStooped = FindBestClip(discoveredClips, "shared_walk_stooped", "walk_stooped", "stooped");
            AnimationClip prosecutorAccuse = FindBestClip(discoveredClips, "prosecutor_accuse_point", "prosecutor_accuse", "accuse", "point");
            AnimationClip chaplainHands = FindBestClip(discoveredClips, "chaplain_sit_lookathands", "chaplain_sit", "lookathands");
            AnimationClip chaplainRecoil = FindBestClip(discoveredClips, "chaplain_recoil_stagger", "recoil_stagger", "stagger");
            AnimationClip caretakerCoffee = FindBestClip(discoveredClips, "caretaker_sit_offercoffee", "caretaker_sit", "offercoffee", "caretaker");
            AnimationClip judgeWipeBrow = FindBestClip(discoveredClips, "judge_sit_wipebrow", "judge_sit", "wipebrow", "judge");
            AnimationClip musaThreat = FindBestClip(discoveredClips, "musa_draw_knife", "musa_draw", "threat");
            AnimationClip musaCollapse = FindBestClip(discoveredClips, "musa_collapse", "collapse", "fall");
            AnimationClip mournSob = FindBestClip(discoveredClips, "mourn_sob", "sob", "mourn");
            AnimationClip talkRestrained = FindBestClip(discoveredClips, "shared_talk_restrained", "talk_restrained", "talk");
            AnimationClip npcWaveGreet = FindBestClip(discoveredClips, "npc_wave_greet", "wave_greet", "wave");

            // Fallbacks so every canonical state always has a valid clip
            if (idleStand == null && discoveredClips.Count > 0) idleStand = discoveredClips[0].clip;
            if (idleSit == null) idleSit = idleStand;
            if (walkClip == null) walkClip = idleStand;
            if (walkStooped == null) walkStooped = walkClip;
            if (prosecutorAccuse == null) prosecutorAccuse = idleStand;
            if (chaplainHands == null) chaplainHands = idleStand;
            if (chaplainRecoil == null) chaplainRecoil = chaplainHands;
            if (caretakerCoffee == null) caretakerCoffee = idleSit;
            if (judgeWipeBrow == null) judgeWipeBrow = idleSit;
            if (musaThreat == null) musaThreat = idleStand;
            if (musaCollapse == null) musaCollapse = idleStand;
            if (mournSob == null) mournSob = idleSit;
            if (talkRestrained == null) talkRestrained = idleStand;
            if (npcWaveGreet == null) npcWaveGreet = idleStand;

            var sIdle = AddState(sm, "Idle_Stand", idleStand, new Vector3(260, 0, 0));
            sm.defaultState = sIdle;
            var sSit = AddState(sm, "Idle_Sit", idleSit, new Vector3(260, 70, 0));
            var sWalk = AddState(sm, "Walk", walkClip, new Vector3(260, 140, 0));
            var sWalkStooped = AddState(sm, "Walk_Stooped", walkStooped, new Vector3(260, 210, 0));
            var sMourn = AddState(sm, "Mourn_Sob", mournSob, new Vector3(260, 280, 0));
            var sTalk = AddState(sm, "Talk_Restrained", talkRestrained, new Vector3(260, 350, 0));
            var sWave = AddState(sm, "NPC_Wave_Greet", npcWaveGreet, new Vector3(260, 420, 0));

            AddState(sm, "Prosecutor_Accuse", prosecutorAccuse, new Vector3(540, 0, 0));
            AddState(sm, "Chaplain_Hands", chaplainHands, new Vector3(540, 70, 0));
            AddState(sm, "Caretaker_Coffee", caretakerCoffee, new Vector3(540, 140, 0));
            AddState(sm, "Judge_WipeBrow", judgeWipeBrow, new Vector3(540, 210, 0));
            AddState(sm, "Musa_Threat", musaThreat, new Vector3(540, 280, 0));
            var sCollapse = AddState(sm, "Musa_Collapse", musaCollapse, new Vector3(540, 350, 0));
            var sChaplainRecoil = AddState(sm, "Chaplain_Recoil_Stagger", chaplainRecoil, new Vector3(540, 420, 0));

            // Smooth parameter-driven transitions alongside direct CrossFadeInFixedTime PlayState() calls
            AddBoolTransition(sIdle, sWalk, "IsWalking", true, 0.22f);
            AddBoolTransition(sWalk, sIdle, "IsWalking", false, 0.22f);

            var tStoop = sIdle.AddTransition(sWalkStooped);
            tStoop.hasExitTime = false;
            tStoop.duration = 0.22f;
            tStoop.AddCondition(AnimatorConditionMode.If, 0f, "IsWalking");
            tStoop.AddCondition(AnimatorConditionMode.If, 0f, "IsStooped");
            AddBoolTransition(sWalkStooped, sIdle, "IsWalking", false, 0.22f);

            AddBoolTransition(sIdle, sTalk, "IsTalking", true, 0.20f);
            AddBoolTransition(sTalk, sIdle, "IsTalking", false, 0.22f);

            AddBoolTransition(sIdle, sSit, "IsSeated", true, 0.25f);
            AddBoolTransition(sSit, sIdle, "IsSeated", false, 0.25f);

            AddBoolTransition(sIdle, sMourn, "IsMourning", true, 0.25f);
            AddBoolTransition(sMourn, sIdle, "IsMourning", false, 0.25f);

            AddBoolTransition(sIdle, sWave, "IsWaving", true, 0.22f);
            AddBoolTransition(sWave, sIdle, "IsWaving", false, 0.24f);

            var anyCollapse = sm.AddAnyStateTransition(sCollapse);
            anyCollapse.hasExitTime = false;
            anyCollapse.duration = 0.14f;
            anyCollapse.canTransitionToSelf = false;
            anyCollapse.AddCondition(AnimatorConditionMode.If, 0f, "TriggerCollapse");

            var anyRecoil = sm.AddAnyStateTransition(sChaplainRecoil);
            anyRecoil.hasExitTime = false;
            anyRecoil.duration = 0.08f;
            anyRecoil.canTransitionToSelf = false;
            anyRecoil.AddCondition(AnimatorConditionMode.If, 0f, "TriggerRecoilStagger");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OutstanderAnimatorBuilder] Built {ControllerPath} with {discoveredClips.Count} discovered Humanoid clips (14 states).");
            return controller;
        }

        [MenuItem("Outstander/Build Dog Animator Controller")]
        private static void BuildDogControllerMenu() => EnsureDogController();

        public static RuntimeAnimatorController EnsureDogController()
        {
            if (!AssetDatabase.IsValidFolder(AnimationsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Animations");
            }

            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), DogControllerPath)))
            {
                AssetDatabase.DeleteAsset(DogControllerPath);
            }

            var dogClips = new List<DiscoveredClip>();
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(DogFbxPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    {
                        dogClips.Add(new DiscoveredClip { key = clip.name.ToLowerInvariant(), clip = clip });
                    }
                }
            }

            AnimationClip idleClip = FindBestClip(dogClips, "dog_idle_breathe", "idle", "breathe");
            AnimationClip walkClip = FindBestClip(dogClips, "dog_walk_slow", "walk");
            if (idleClip == null && dogClips.Count > 0) idleClip = dogClips[0].clip;
            if (walkClip == null) walkClip = idleClip;

            var controller = AnimatorController.CreateAnimatorControllerAtPath(DogControllerPath);
            controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            var sIdle = AddState(sm, "Dog_Idle_Breathe", idleClip, new Vector3(260, 40, 0));
            sm.defaultState = sIdle;
            var sWalk = AddState(sm, "Dog_Walk_Slow", walkClip, new Vector3(260, 140, 0));

            AddBoolTransition(sIdle, sWalk, "IsWalking", true, 0.20f);
            AddBoolTransition(sWalk, sIdle, "IsWalking", false, 0.20f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OutstanderAnimatorBuilder] Built {DogControllerPath} with {dogClips.Count} Generic dog clips (idle={idleClip?.name}, walk={walkClip?.name}).");
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, Vector3 pos)
        {
            var st = sm.AddState(name, pos);
            st.motion = clip;
            return st;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }

        private struct DiscoveredClip
        {
            public string key;
            public AnimationClip clip;
        }

        private static List<DiscoveredClip> DiscoverSharedClips()
        {
            var results = new List<DiscoveredClip>();
            if (!AssetDatabase.IsValidFolder(SharedMotionsDir))
            {
                return results;
            }

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SharedMotionsDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string stem = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (int j = 0; j < subAssets.Length; j++)
                {
                    if (subAssets[j] is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    {
                        string key = $"{stem}|{clip.name.ToLowerInvariant()}";
                        results.Add(new DiscoveredClip { key = key, clip = clip });
                    }
                }
            }

            return results;
        }

        private static AnimationClip FindBestClip(List<DiscoveredClip> clips, params string[] needles)
        {
            for (int n = 0; n < needles.Length; n++)
            {
                string needle = needles[n].ToLowerInvariant();
                for (int i = 0; i < clips.Count; i++)
                {
                    if (clips[i].key.Contains(needle))
                    {
                        return clips[i].clip;
                    }
                }
            }
            return null;
        }
    }
}
