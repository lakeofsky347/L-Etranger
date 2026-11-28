using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Outstander.EditorTools
{
    /// <summary>
    /// Builds and persists the shared Humanoid AnimatorController (Assets/_Project/Animations/OutstanderActorController.controller)
    /// from all retargetable FBX motion clips under Assets/_Project/Animations/SharedMotions/.
    /// </summary>
    public static class OutstanderAnimatorBuilder
    {
        public const string AnimationsDir = "Assets/_Project/Animations";
        public const string SharedMotionsDir = "Assets/_Project/Animations/SharedMotions";
        public const string ControllerPath = "Assets/_Project/Animations/OutstanderActorController.controller";

        [MenuItem("Outstander/Build Shared Animator Controller")]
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
            var sm = controller.layers[0].stateMachine;

            AnimationClip idleStand = FindBestClip(discoveredClips, "shared_idle", "standing_relax", "idle", "wait");
            AnimationClip idleSit = FindBestClip(discoveredClips, "marie_sit", "shared_sit", "sit");
            AnimationClip walkClip = FindBestClip(discoveredClips, "shared_walk", "walk");
            AnimationClip prosecutorAccuse = FindBestClip(discoveredClips, "prosecutor_accuse", "accuse", "point");
            AnimationClip chaplainHands = FindBestClip(discoveredClips, "chaplain_sit", "lookathands", "chaplain");
            AnimationClip caretakerCoffee = FindBestClip(discoveredClips, "caretaker_sit", "offercoffee", "caretaker");
            AnimationClip judgeWipeBrow = FindBestClip(discoveredClips, "judge_sit", "wipebrow", "judge");
            AnimationClip musaThreat = FindBestClip(discoveredClips, "musa_draw", "slash", "threat");
            AnimationClip musaCollapse = FindBestClip(discoveredClips, "musa_collapse", "fall");
            AnimationClip mournSob = FindBestClip(discoveredClips, "sob", "depressed");
            AnimationClip talkRestrained = FindBestClip(discoveredClips, "talk_restrained", "talk", "agree");

            // Fallbacks so every canonical state always has a valid clip if available
            if (idleStand == null && discoveredClips.Count > 0) idleStand = discoveredClips[0].clip;
            if (idleSit == null) idleSit = idleStand;
            if (walkClip == null) walkClip = idleStand;
            if (prosecutorAccuse == null) prosecutorAccuse = idleStand;
            if (chaplainHands == null) chaplainHands = idleStand;
            if (caretakerCoffee == null) caretakerCoffee = idleSit;
            if (judgeWipeBrow == null) judgeWipeBrow = idleSit;
            if (musaThreat == null) musaThreat = idleStand;
            if (musaCollapse == null) musaCollapse = idleStand;
            if (mournSob == null) mournSob = idleSit;
            if (talkRestrained == null) talkRestrained = idleStand;

            var sIdle = AddState(sm, "Idle_Stand", idleStand, new Vector3(260, 0, 0));
            sm.defaultState = sIdle;
            AddState(sm, "Idle_Sit", idleSit, new Vector3(260, 70, 0));
            AddState(sm, "Walk", walkClip, new Vector3(260, 140, 0));
            AddState(sm, "Prosecutor_Accuse", prosecutorAccuse, new Vector3(520, 0, 0));
            AddState(sm, "Chaplain_Hands", chaplainHands, new Vector3(520, 70, 0));
            AddState(sm, "Caretaker_Coffee", caretakerCoffee, new Vector3(520, 140, 0));
            AddState(sm, "Judge_WipeBrow", judgeWipeBrow, new Vector3(520, 175, 0));
            AddState(sm, "Musa_Threat", musaThreat, new Vector3(520, 210, 0));
            AddState(sm, "Musa_Collapse", musaCollapse, new Vector3(520, 280, 0));
            AddState(sm, "Mourn_Sob", mournSob, new Vector3(260, 210, 0));
            AddState(sm, "Talk_Restrained", talkRestrained, new Vector3(260, 280, 0));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OutstanderAnimatorBuilder] Built {ControllerPath} with {discoveredClips.Count} discovered Humanoid clips.");
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, Vector3 pos)
        {
            var st = sm.AddState(name, pos);
            st.motion = clip;
            return st;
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
