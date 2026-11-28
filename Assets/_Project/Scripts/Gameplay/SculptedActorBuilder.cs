using UnityEngine;
using Outstander.Visuals;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Outstander.Gameplay
{
    public enum ActorArchetype
    {
        Nurse,
        Caretaker,
        Perez,
        Marie,
        Raymond,
        Salamano,
        RobotWoman,
        Prosecutor,
        Judge,
        Juror,
        MusaArab,
        Chaplain,
        Celeste,
        Boss
    }

    /// <summary>
    /// Instantiates medium-high precision Blender planar-faceted mannequin FBX characters
    /// inside a replaceable VisualRoot child GameObject (with procedural fallback if an FBX is missing).
    /// Automatically wires ActorIdleBreathing, CapsuleCollider, and MarionetteBindings (HeadGroup, RightArmGroup, WristAnchors).
    /// </summary>
    public static class SculptedActorBuilder
    {
        private const string CharacterModelsDir = "Assets/_Project/Models/Characters";
        private const string SceneModelsDir = "Assets/_Project/Models/Scenes";
        private const string SharedAnimatorPath = "Assets/_Project/Animations/OutstanderActorController.controller";
        private const string DogAnimatorPath = "Assets/_Project/Animations/DogAnimatorController.controller";

        public static GameObject CreateActor(
            ActorArchetype archetype,
            string name,
            Transform parent,
            Vector3 localPos,
            float yawDegrees,
            bool seated = false,
            string overrideInitialState = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, seated ? 0.72f : 0.94f, seated ? 0.14f : 0f);
            collider.height = seated ? 1.44f : 1.90f;
            collider.radius = 0.34f;

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            var bindings = root.AddComponent<MarionetteBindings>();

#if UNITY_EDITOR
            if (TryBuildFromBlenderFbx(archetype, visualRoot.transform, bindings, seated, overrideInitialState))
            {
                return root;
            }
#endif

            BuildProceduralFallback(archetype, visualRoot.transform, bindings, seated);
            return root;
        }

#if UNITY_EDITOR
        private static string GetFbxFilename(ActorArchetype archetype, bool seated)
        {
            string unified;
            switch (archetype)
            {
                case ActorArchetype.Nurse:      unified = "Char_Nurse.fbx"; break;
                case ActorArchetype.Marie:      unified = "Char_Marie.fbx"; break;
                case ActorArchetype.RobotWoman: unified = "Char_RobotWoman.fbx"; break;
                case ActorArchetype.Caretaker:  unified = "Char_Caretaker.fbx"; break;
                case ActorArchetype.Perez:      unified = "Char_Perez.fbx"; break;
                case ActorArchetype.Judge:      unified = "Char_Judge.fbx"; break;
                case ActorArchetype.Juror:      unified = "Char_Juror.fbx"; break;
                case ActorArchetype.Raymond:    unified = "Char_Raymond.fbx"; break;
                case ActorArchetype.Salamano:   unified = "Char_Salamano.fbx"; break;
                case ActorArchetype.Prosecutor: unified = "Char_Prosecutor.fbx"; break;
                case ActorArchetype.Celeste:    unified = "Char_Celeste.fbx"; break;
                case ActorArchetype.Boss:       unified = "Char_Boss.fbx"; break;
                case ActorArchetype.Chaplain:   unified = "Char_Chaplain.fbx"; break;
                case ActorArchetype.MusaArab:   unified = "Char_Musa.fbx"; break;
                default:                        unified = "Char_Juror.fbx"; break;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterModelsDir}/{unified}") != null)
            {
                return unified;
            }

            // Legacy static seated fallback if a unified Humanoid FBX has not been generated yet
            if (seated)
            {
                string seatedLegacy = unified.Replace(".fbx", "_Seated.fbx");
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterModelsDir}/{seatedLegacy}") != null)
                {
                    return seatedLegacy;
                }
            }
            return unified;
        }

        private static string GetInitialPoseState(ActorArchetype archetype, bool seated)
        {
            if (archetype == ActorArchetype.Prosecutor && !seated) return "Prosecutor_Accuse";
            if (archetype == ActorArchetype.Caretaker && seated) return "Caretaker_Coffee";
            if (archetype == ActorArchetype.Judge && seated) return "Judge_WipeBrow";
            if (archetype == ActorArchetype.Chaplain) return seated ? "Chaplain_Hands" : "Idle_Stand";
            if (archetype == ActorArchetype.Perez && seated) return "Idle_Sit";
            if (archetype == ActorArchetype.MusaArab && !seated) return "Musa_Threat";
            return seated ? "Idle_Sit" : "Idle_Stand";
        }

        private static GameObject TryAttachSocketProp(string propFbxName, string objName, Transform socket, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
        {
            if (socket == null) return null;
            GameObject propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SceneModelsDir}/{propFbxName}");
            if (propPrefab == null) return null;

            GameObject propInst = Object.Instantiate(propPrefab, socket, false);
            propInst.name = objName;
            propInst.transform.localPosition = localPos;
            propInst.transform.localRotation = Quaternion.Euler(localEuler);
            propInst.transform.localScale = localScale;
            return propInst;
        }

        private static Vector3 GetCalibratedSeatOffset(ActorArchetype archetype, bool seated)
        {
            if (!seated) return Vector3.zero;
            switch (archetype)
            {
                case ActorArchetype.Judge:
                    // Elevated chair scaled 1.12x behind JudgeBenchDais
                    return new Vector3(0f, 0.02f, 0.075f);
                case ActorArchetype.Caretaker:
                    return new Vector3(0f, -0.025f, 0.065f);
                case ActorArchetype.RobotWoman:
                    return new Vector3(0f, -0.015f, 0.06f);
                default:
                    // Vigil wooden chairs & Courtroom gallery benches have seat top y=0.46m, backrest z=-0.22m
                    return new Vector3(0f, -0.015f, 0.07f);
            }
        }

        private static bool TryBuildFromBlenderFbx(
            ActorArchetype archetype,
            Transform visualRoot,
            MarionetteBindings bindings,
            bool seated,
            string overrideInitialState)
        {
            string fbxName = GetFbxFilename(archetype, seated);
            string fbxPath = $"{CharacterModelsDir}/{fbxName}";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null)
            {
                return false;
            }

            GameObject instance = Object.Instantiate(prefab, visualRoot, false);
            instance.name = fbxName.Replace(".fbx", "");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Attach Salamano's companion dog cleanly on his RIGHT side (+0.46, 0, 0.14) matching the yellow leash coils on his right wrist!
            GameObject dogInst = null;
            if (archetype == ActorArchetype.Salamano)
            {
                GameObject dogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterModelsDir}/Char_SalamanoDog.fbx");
                if (dogPrefab != null)
                {
                    dogInst = Object.Instantiate(dogPrefab, visualRoot, false);
                    dogInst.name = "Char_SalamanoDog";
                    dogInst.transform.localPosition = new Vector3(0.46f, 0f, 0.14f);
                    dogInst.transform.localRotation = Quaternion.identity;
                    dogInst.transform.localScale = Vector3.one;

                    Animator dogAnim = dogInst.GetComponentInChildren<Animator>(true);
                    if (dogAnim == null)
                    {
                        dogAnim = dogInst.AddComponent<Animator>();
                    }
                    RuntimeAnimatorController dogCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DogAnimatorPath);
                    if (dogCtrl != null)
                    {
                        dogAnim.runtimeAnimatorController = dogCtrl;
                        dogAnim.applyRootMotion = false;
                    }
                }

                // Low wooden stool/chair activated on Day 11+ when Salamano sits grieving in Mourn_Sob (flush on Algiers SidewalkLeft y=0.03)
                GameObject griefChairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SceneModelsDir}/Vigil_WoodenChair.fbx");
                if (griefChairPrefab != null)
                {
                    GameObject griefChair = Object.Instantiate(griefChairPrefab, visualRoot, false);
                    griefChair.name = "SalamanoGriefChair";
                    griefChair.transform.localPosition = new Vector3(0f, 0.03f, -0.10f);
                    griefChair.transform.localRotation = Quaternion.identity;
                    griefChair.transform.localScale = Vector3.one;
                    griefChair.SetActive(false);
                }
            }

            Animator anim = instance.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isHuman)
            {
                bindings.isHumanoidRig = true;
                Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand) ?? anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand) ?? anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                Transform leftArm = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                Transform rightArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);

                bindings.headAnchor = headBone != null ? headBone : instance.transform;
                bindings.leftWristAnchor = leftHand;
                bindings.rightWristAnchor = rightHand;
                bindings.leftShoulderAnchor = leftArm;
                bindings.rightShoulderAnchor = rightArm;
                bindings.leftArmPivot = leftArm;
                bindings.rightArmPivot = rightArm;

                RuntimeAnimatorController sharedCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SharedAnimatorPath);
                if (sharedCtrl != null)
                {
                    anim.runtimeAnimatorController = sharedCtrl;
                }
                anim.applyRootMotion = false;

                string initState = !string.IsNullOrEmpty(overrideInitialState)
                    ? overrideInitialState
                    : GetInitialPoseState(archetype, seated);
                Vector3 seatOffset = GetCalibratedSeatOffset(archetype, seated);
                bool allowHeadLook = archetype != ActorArchetype.Prosecutor && archetype != ActorArchetype.Judge;

                var poseInit = visualRoot.gameObject.AddComponent<ActorPoseInitializer>();
                poseInit.Configure(initState, normalizedPhase: -1f, speed: 1f, seated: seated, seatLocalOffset: seatOffset, headLookAt: allowHeadLook);

                // Wire dynamic yellow leash connecting Salamano's RightHand bone to Char_SalamanoDog's collar bone
                if (archetype == ActorArchetype.Salamano && dogInst != null && rightHand != null)
                {
                    Transform collarBone = FindChildContains(dogInst.transform, "Neck")
                        ?? FindChildContains(dogInst.transform, "Head")
                        ?? FindChildContains(dogInst.transform, "Spine");
                    if (collarBone == null)
                    {
                        var collarGo = new GameObject("DogCollarAnchor");
                        collarGo.transform.SetParent(dogInst.transform, false);
                        collarGo.transform.localPosition = new Vector3(0f, 0.34f, 0.16f);
                        collarBone = collarGo.transform;
                    }

                    var leashGo = new GameObject("SalamanoDynamicLeash");
                    leashGo.transform.SetParent(visualRoot, false);
                    Material leashMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Canonical/Accent_Canary.mat")
                        ?? Palette.GetSignatureAccentMaterial("SalamanoLeash", Palette.AccentCanary, 1.36f);
                    var leash = leashGo.AddComponent<DynamicLeashRenderer>();
                    leash.Configure(rightHand, collarBone, dogInst, leashMat);
                }

                // RobotWoman retains her iconic mechanical stepped rotation tick even on Humanoid rig
                if (archetype == ActorArchetype.RobotWoman)
                {
                    var breather = visualRoot.gameObject.AddComponent<ActorIdleBreathing>();
                    breather.Configure(true);
                }

                // Attach calibrated hero props onto verified Humanoid bone sockets (Judge toque rests on Court_JudgeBench desktop!)
                switch (archetype)
                {
                    case ActorArchetype.Caretaker:
                        TryAttachSocketProp("Prop_CanaryMug.fbx", "Socket_CanaryMug", rightHand, new Vector3(0.015f, 0.065f, 0.025f), new Vector3(0f, 0f, -90f), Vector3.one * 0.85f);
                        break;
                    case ActorArchetype.MusaArab:
                    {
                        GameObject knifeGo = TryAttachSocketProp("Prop_MusaKnife.fbx", "Socket_MusaKnife", rightHand, new Vector3(0.005f, 0.06f, 0.025f), new Vector3(0f, 90f, -90f), Vector3.one);
                        if (knifeGo != null)
                        {
                            // Razor-sharp HDR blade glint tightly anchored at the tip of Prop_MusaKnife (never blocks Musa's torso)
                            var starMat = Palette.GetSignatureAccentMaterial("BladeStarburst", Palette.BladeFlareWhite, 2.4f);
                            Mesh starMesh = FacetedMeshFactory.CreateFacetedStarMesh("BladeStarburstCrystal", 0.095f, 0.016f);
                            Vector3 tipLocal = new Vector3(0f, 0.012f, 0.086f);
                            BuildPart("BladeStarburst", knifeGo.transform, tipLocal, Vector3.one, new Vector3(12f, 18f, 15f), starMat, starMesh);
                            Mesh flareBar = FacetedMeshFactory.CreateTaperedPrism("BladeFlareBar", 4, 0.5f, 0.5f, 0.5f, 0.5f, 1f);
                            BuildPart("BladeFlareH", knifeGo.transform, tipLocal, new Vector3(0.24f, 0.008f, 0.008f), new Vector3(0f, 0f, 10f), starMat, flareBar);
                            BuildPart("BladeFlareV", knifeGo.transform, tipLocal, new Vector3(0.008f, 0.24f, 0.008f), new Vector3(0f, 0f, 10f), starMat, flareBar);
                        }
                        break;
                    }
                    case ActorArchetype.RobotWoman:
                        TryAttachSocketProp("Prop_RadioBooklet.fbx", "Socket_RadioBooklet", leftHand, new Vector3(0.01f, 0.065f, 0.03f), new Vector3(82f, 0f, 90f), Vector3.one * 0.84f);
                        break;
                    case ActorArchetype.Perez:
                        TryAttachSocketProp("Prop_PerezHat.fbx", "Socket_PerezHat", leftHand, new Vector3(0.015f, 0.06f, 0.03f), new Vector3(12f, 0f, 82f), Vector3.one * 0.68f);
                        break;
                    case ActorArchetype.Raymond:
                        TryAttachSocketProp("Prop_RaymondBoater.fbx", "Socket_RaymondBoater", headBone, new Vector3(0f, 0.115f, 0.005f), new Vector3(-5f, 0f, -4f), Vector3.one * 0.96f);
                        break;
                    case ActorArchetype.Judge:
                        // Prop_JudgeToque is placed cleanly on Court_JudgeBench desktop in OutstanderSceneBuilder
                        break;
                }

                return true;
            }

            // Legacy static rigid hierarchy path
            bindings.isHumanoidRig = false;
            var legacyBreather = visualRoot.gameObject.AddComponent<ActorIdleBreathing>();
            legacyBreather.Configure(archetype == ActorArchetype.RobotWoman);

            Transform headGroup = FindChildRecursive(instance.transform, "HeadGroup");
            Transform headAnchor = FindChildRecursive(instance.transform, "HeadAnchor");
            Transform rightArmGroup = FindChildRecursive(instance.transform, "RightArmGroup");
            Transform leftWristAnchor = FindChildRecursive(instance.transform, "LeftWristAnchor");
            Transform rightWristAnchor = FindChildRecursive(instance.transform, "RightWristAnchor");

            bindings.headAnchor = headGroup != null ? headGroup : (headAnchor != null ? headAnchor : instance.transform);
            bindings.leftWristAnchor = leftWristAnchor;
            bindings.rightWristAnchor = rightWristAnchor;

            if (rightArmGroup != null)
            {
                if (archetype == ActorArchetype.Prosecutor || archetype == ActorArchetype.Judge)
                {
                    Vector3 baseStageEuler = archetype == ActorArchetype.Prosecutor
                        ? new Vector3(-110f, -14f, -8f)
                        : new Vector3(-38f, 0f, -6f);

                    var armPivot = new GameObject("MarionetteRightArmPivot");
                    armPivot.transform.SetParent(rightArmGroup.parent, false);
                    armPivot.transform.localPosition = rightArmGroup.localPosition;
                    armPivot.transform.localRotation = Quaternion.Euler(baseStageEuler);
                    armPivot.transform.localScale = Vector3.one;

                    rightArmGroup.SetParent(armPivot.transform, false);
                    rightArmGroup.localPosition = Vector3.zero;
                    rightArmGroup.localRotation = Quaternion.Inverse(Quaternion.Euler(baseStageEuler));

                    bindings.rightArmPivot = armPivot.transform;
                    bindings.rightShoulderAnchor = armPivot.transform;
                }
                else
                {
                    bindings.rightArmPivot = rightArmGroup;
                    bindings.rightShoulderAnchor = rightArmGroup;
                }
            }

            return true;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform found = FindChildRecursive(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindChildContains(Transform parent, string token)
        {
            if (parent == null || string.IsNullOrEmpty(token)) return null;
            var all = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != parent && all[i].name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return all[i];
                }
            }
            return null;
        }
#endif

        private static void BuildProceduralFallback(ActorArchetype archetype, Transform visualRoot, MarionetteBindings bindings, bool seated)
        {
            var bodyMat = Palette.GetActorBodyMaterial();
            var slateMat = Palette.GetActorSlateAccentMaterial();

            // Shared sculpted mannequin meshes (faceted, unshared vertices)
            Mesh headMesh = FacetedMeshFactory.CreateChiseledHeadMesh("ActorChiseledHead");
            Mesh torsoMesh = FacetedMeshFactory.CreateTaperedPrism("ActorTorsoPrism", 6, 0.38f, 0.24f, 0.52f, 0.30f, 1f);
            Mesh shoulderMesh = FacetedMeshFactory.CreateTaperedPrism("ActorShoulderYoke", 6, 0.50f, 0.34f, 0.42f, 0.28f, 1f);
            Mesh pelvisMesh = FacetedMeshFactory.CreateTaperedPrism("ActorPelvisBlock", 6, 0.48f, 0.34f, 0.44f, 0.30f, 1f);
            Mesh limbMesh = FacetedMeshFactory.CreateTaperedPrism("ActorSlenderLimb", 6, 0.40f, 0.42f, 0.52f, 0.52f, 1f);
            Mesh flareSkirtMesh = FacetedMeshFactory.CreateTaperedPrism("ActorFlaredSkirt", 8, 0.66f, 0.54f, 0.42f, 0.34f, 1f);
            Mesh shoeMesh = FacetedMeshFactory.CreateTaperedPrism("ActorFacetedShoe", 6, 0.48f, 0.52f, 0.36f, 0.40f, 1f);
            Mesh handMesh = FacetedMeshFactory.CreateTaperedPrism("ActorFacetedHand", 6, 0.32f, 0.22f, 0.44f, 0.30f, 1f);

            // 7.5-8 head proportions
            bool isFemale = archetype == ActorArchetype.Nurse || archetype == ActorArchetype.Marie || archetype == ActorArchetype.RobotWoman;
            float totalHeight = archetype == ActorArchetype.Prosecutor ? 2.02f :
                                archetype == ActorArchetype.Chaplain ? 1.96f :
                                isFemale ? 1.82f : 1.90f;

            float legLen = totalHeight * 0.48f;
            float torsoLen = totalHeight * 0.30f;
            float headHeight = totalHeight * 0.128f; // ~7.8 heads!
            float pelvisY = seated ? 0.48f : legLen;
            float stoopedPitch = archetype == ActorArchetype.Salamano ? 14f :
                                 archetype == ActorArchetype.Perez ? 9f : 0f;

            var torsoPivot = new GameObject("TorsoPivot");
            torsoPivot.transform.SetParent(visualRoot.transform, false);
            torsoPivot.transform.localPosition = new Vector3(0f, pelvisY, 0f);
            torsoPivot.transform.localRotation = Quaternion.Euler(stoopedPitch, 0f, 0f);

            var breather = torsoPivot.AddComponent<ActorIdleBreathing>();
            breather.Configure(archetype == ActorArchetype.RobotWoman);

            // Sculpted Pelvis & Legs (standing vs cleanly seated ON chair/bench with feet at y=0!)
            BuildPart("Pelvis", torsoPivot.transform, new Vector3(0f, 0.02f, 0f), new Vector3(isFemale ? 0.30f : 0.32f, 0.14f, 0.22f), Vector3.zero, bodyMat, pelvisMesh);

            if (seated)
            {
                // Thighs extend forward horizontally (+Z) from pelvisY=0.48, knees drop straight down to floor shoes at y=0.04!
                float thighLen = 0.43f;
                float shinLen = 0.42f;
                float hipX = 0.105f;
                BuildPart("Thigh_L", visualRoot.transform, new Vector3(-hipX, pelvisY + 0.01f, thighLen * 0.5f), new Vector3(0.115f, thighLen, 0.12f), new Vector3(92f, 2f, 0f), bodyMat, limbMesh);
                BuildPart("Thigh_R", visualRoot.transform, new Vector3( hipX, pelvisY + 0.01f, thighLen * 0.5f), new Vector3(0.115f, thighLen, 0.12f), new Vector3(92f, -2f, 0f), bodyMat, limbMesh);
                BuildPart("Knee_L", visualRoot.transform, new Vector3(-hipX, pelvisY - 0.01f, thighLen), new Vector3(0.095f, 0.095f, 0.095f), Vector3.zero, bodyMat, headMesh);
                BuildPart("Knee_R", visualRoot.transform, new Vector3( hipX, pelvisY - 0.01f, thighLen), new Vector3(0.095f, 0.095f, 0.095f), Vector3.zero, bodyMat, headMesh);
                BuildPart("Shin_L", visualRoot.transform, new Vector3(-hipX, shinLen * 0.5f + 0.04f, thighLen + 0.02f), new Vector3(0.090f, shinLen, 0.095f), new Vector3(-3f, 0f, 0f), bodyMat, limbMesh);
                BuildPart("Shin_R", visualRoot.transform, new Vector3( hipX, shinLen * 0.5f + 0.04f, thighLen + 0.02f), new Vector3(0.090f, shinLen, 0.095f), new Vector3(-3f, 0f, 0f), bodyMat, limbMesh);
                BuildPart("Shoe_L", visualRoot.transform, new Vector3(-hipX, 0.04f, thighLen + 0.08f), new Vector3(0.10f, 0.08f, 0.23f), Vector3.zero, slateMat, shoeMesh);
                BuildPart("Shoe_R", visualRoot.transform, new Vector3( hipX, 0.04f, thighLen + 0.08f), new Vector3(0.10f, 0.08f, 0.23f), Vector3.zero, slateMat, shoeMesh);
            }
            else
            {
                float thighLen = legLen * 0.50f;
                float shinLen = legLen * 0.46f;
                float hipX = 0.098f;
                BuildPart("Thigh_L", visualRoot.transform, new Vector3(-hipX, legLen - thighLen * 0.5f, 0f), new Vector3(0.118f, thighLen, 0.125f), new Vector3(0f, 0f, 1.5f), bodyMat, limbMesh);
                BuildPart("Thigh_R", visualRoot.transform, new Vector3( hipX, legLen - thighLen * 0.5f, 0f), new Vector3(0.118f, thighLen, 0.125f), new Vector3(0f, 0f, -1.5f), bodyMat, limbMesh);
                BuildPart("Shin_L", visualRoot.transform, new Vector3(-hipX - 0.01f, shinLen * 0.5f + 0.04f, -0.01f), new Vector3(0.090f, shinLen, 0.095f), new Vector3(1.5f, 0f, 0.5f), bodyMat, limbMesh);
                BuildPart("Shin_R", visualRoot.transform, new Vector3( hipX + 0.01f, shinLen * 0.5f + 0.04f, -0.01f), new Vector3(0.090f, shinLen, 0.095f), new Vector3(1.5f, 0f, -0.5f), bodyMat, limbMesh);
                BuildPart("Shoe_L", visualRoot.transform, new Vector3(-hipX - 0.01f, 0.04f, 0.055f), new Vector3(0.10f, 0.08f, 0.24f), Vector3.zero, slateMat, shoeMesh);
                BuildPart("Shoe_R", visualRoot.transform, new Vector3( hipX + 0.01f, 0.04f, 0.055f), new Vector3(0.10f, 0.08f, 0.24f), Vector3.zero, slateMat, shoeMesh);
            }

            // Tapered chiseled torso & distinct collarbone shoulder yoke
            float shoulderWidth = isFemale ? 0.34f : (archetype == ActorArchetype.Boss || archetype == ActorArchetype.Prosecutor ? 0.43f : 0.39f);
            BuildPart("Torso", torsoPivot.transform, new Vector3(0f, torsoLen * 0.50f, 0f), new Vector3(shoulderWidth * 0.88f, torsoLen, 0.24f), Vector3.zero, bodyMat, torsoMesh);
            BuildPart("CollarboneYoke", torsoPivot.transform, new Vector3(0f, torsoLen * 0.90f, 0f), new Vector3(shoulderWidth, 0.12f, 0.22f), Vector3.zero, bodyMat, shoulderMesh);

            // Sculpted Coat / Robe / Apron / Skirt silhouettes (strictly cool grey-white unless Marie)
            if (archetype == ActorArchetype.Prosecutor || archetype == ActorArchetype.Judge || archetype == ActorArchetype.Chaplain)
            {
                float robeY = seated ? -0.04f : -0.34f;
                float robeH = seated ? 0.36f : 0.92f;
                BuildPart("JudicialRobe", torsoPivot.transform, new Vector3(0f, robeY, seated ? 0.08f : 0f), new Vector3(0.46f, robeH, 0.32f), new Vector3(seated ? 18f : 0f, 0f, 0f), bodyMat, flareSkirtMesh);
            }
            else if (archetype == ActorArchetype.Nurse)
            {
                float apronY = seated ? -0.04f : -0.24f;
                float apronH = seated ? 0.34f : 0.68f;
                BuildPart("NurseApronSkirt", torsoPivot.transform, new Vector3(0f, apronY, seated ? 0.08f : 0f), new Vector3(0.42f, apronH, 0.30f), new Vector3(seated ? 16f : 0f, 0f, 0f), bodyMat, flareSkirtMesh);
            }
            else if (archetype == ActorArchetype.RobotWoman)
            {
                BuildPart("TailoredBlazerHem", torsoPivot.transform, new Vector3(0f, -0.04f, seated ? 0.04f : 0f), new Vector3(0.36f, 0.28f, 0.25f), Vector3.zero, bodyMat, flareSkirtMesh);
                if (!seated)
                {
                    BuildPart("PencilSkirt", torsoPivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.35f, 0.46f, 0.24f), Vector3.zero, slateMat, flareSkirtMesh);
                }
            }
            else if (archetype == ActorArchetype.Salamano || archetype == ActorArchetype.Perez)
            {
                float coatY = seated ? -0.02f : -0.22f;
                float coatH = seated ? 0.32f : 0.72f;
                BuildPart("TrenchCoat", torsoPivot.transform, new Vector3(0f, coatY, 0f), new Vector3(0.42f, coatH, 0.28f), Vector3.zero, bodyMat, flareSkirtMesh);
            }
            else if (archetype == ActorArchetype.Raymond || archetype == ActorArchetype.Boss || archetype == ActorArchetype.Juror || archetype == ActorArchetype.Caretaker)
            {
                BuildPart("JacketHem", torsoPivot.transform, new Vector3(0f, -0.04f, 0f), new Vector3(shoulderWidth * 0.92f, 0.26f, 0.25f), Vector3.zero, bodyMat, flareSkirtMesh);
            }

            // Sculpted Neck & Faceless Chiseled Head
            BuildPart("Neck", torsoPivot.transform, new Vector3(0f, torsoLen + 0.055f, 0f), new Vector3(0.085f, 0.12f, 0.085f), Vector3.zero, bodyMat, limbMesh);
            var head = BuildPart("Head", torsoPivot.transform, new Vector3(0f, torsoLen + 0.125f + headHeight * 0.48f, 0.01f), new Vector3(headHeight * 0.72f, headHeight, headHeight * 0.80f), new Vector3(archetype == ActorArchetype.Perez ? 15f : 2f, 0f, 0f), bodyMat, headMesh);
            bindings.headAnchor = head.transform;

            // Articulated Slender Arms (upper arm + elbow + forearm + faceted hand)
            float shoulderY = torsoLen * 0.89f;
            float armX = shoulderWidth * 0.56f;
            float upperLen = 0.29f;
            float lowerLen = 0.27f;

            var armLPivot = new GameObject("ArmPivot_L");
            armLPivot.transform.SetParent(torsoPivot.transform, false);
            armLPivot.transform.localPosition = new Vector3(-armX, shoulderY, 0f);
            armLPivot.transform.localRotation = Quaternion.Euler(seated ? -26f : -4f, 0f, 7f);
            BuildPart("UpperArm_L", armLPivot.transform, new Vector3(0f, -upperLen * 0.5f, 0f), new Vector3(0.082f, upperLen, 0.084f), Vector3.zero, bodyMat, limbMesh);
            var elbowL = new GameObject("Elbow_L");
            elbowL.transform.SetParent(armLPivot.transform, false);
            elbowL.transform.localPosition = new Vector3(0f, -upperLen, 0f);
            elbowL.transform.localRotation = Quaternion.Euler(seated ? -42f : -10f, 0f, -4f);
            BuildPart("Forearm_L", elbowL.transform, new Vector3(0f, -lowerLen * 0.5f, 0f), new Vector3(0.068f, lowerLen, 0.070f), Vector3.zero, bodyMat, limbMesh);
            var wristL = new GameObject("Wrist_L");
            wristL.transform.SetParent(elbowL.transform, false);
            wristL.transform.localPosition = new Vector3(0f, -lowerLen, 0f);
            BuildPart("Hand_L", wristL.transform, new Vector3(0f, -0.055f, 0.01f), new Vector3(0.055f, 0.11f, 0.036f), Vector3.zero, bodyMat, handMesh);

            var armRPivot = new GameObject("ArmPivot_R");
            armRPivot.transform.SetParent(torsoPivot.transform, false);
            armRPivot.transform.localPosition = new Vector3(armX, shoulderY, 0f);
            armRPivot.transform.localRotation = Quaternion.Euler(seated ? -26f : -4f, 0f, -7f);
            BuildPart("UpperArm_R", armRPivot.transform, new Vector3(0f, -upperLen * 0.5f, 0f), new Vector3(0.082f, upperLen, 0.084f), Vector3.zero, bodyMat, limbMesh);
            var elbowR = new GameObject("Elbow_R");
            elbowR.transform.SetParent(armRPivot.transform, false);
            elbowR.transform.localPosition = new Vector3(0f, -upperLen, 0f);
            elbowR.transform.localRotation = Quaternion.Euler(seated ? -42f : -10f, 0f, 4f);
            BuildPart("Forearm_R", elbowR.transform, new Vector3(0f, -lowerLen * 0.5f, 0f), new Vector3(0.068f, lowerLen, 0.070f), Vector3.zero, bodyMat, limbMesh);
            var wristR = new GameObject("Wrist_R");
            wristR.transform.SetParent(elbowR.transform, false);
            wristR.transform.localPosition = new Vector3(0f, -lowerLen, 0f);
            BuildPart("Hand_R", wristR.transform, new Vector3(0f, -0.055f, 0.01f), new Vector3(0.055f, 0.11f, 0.036f), Vector3.zero, bodyMat, handMesh);

            bindings.leftArmPivot = armLPivot.transform;
            bindings.rightArmPivot = armRPivot.transform;
            bindings.leftWristAnchor = wristL.transform;
            bindings.rightWristAnchor = wristR.transform;
            bindings.leftShoulderAnchor = armLPivot.transform;
            bindings.rightShoulderAnchor = armRPivot.transform;

            // Apply strictly ONE vivid HDR signature accent per archetype
            ApplySignatureAccent(
                archetype,
                visualRoot,
                torsoPivot.transform,
                head.transform,
                armLPivot.transform,
                armRPivot.transform,
                elbowR.transform,
                wristL.transform,
                wristR.transform,
                bodyMat,
                slateMat,
                seated);
        }

        private static void ApplySignatureAccent(
            ActorArchetype archetype,
            Transform visualRoot,
            Transform torsoPivot,
            Transform head,
            Transform armLPivot,
            Transform armRPivot,
            Transform elbowR,
            Transform wristL,
            Transform wristR,
            Material bodyMat,
            Material slateMat,
            bool seated)
        {
            Mesh prism = GetTaperedPrismMesh();
            Mesh headMesh = GetChiseledHeadMesh();
            Mesh hatBrim = FacetedMeshFactory.CreateTaperedPrism("BowlerBrim", 10, 0.52f, 0.52f, 0.48f, 0.48f, 1f);
            Mesh hatCrown = FacetedMeshFactory.CreateTaperedPrism("BowlerCrown", 10, 0.48f, 0.48f, 0.30f, 0.30f, 1f);
            Mesh cupMesh = FacetedMeshFactory.CreateTaperedPrism("CoffeeCupPrism", 8, 0.36f, 0.36f, 0.48f, 0.48f, 1f);

            switch (archetype)
            {
                case ActorArchetype.Nurse:
                {
                    // Crisp faceted cool-white nurse cap + PURE TRUE RED (#E60012) wide horizontal facial bandage across upper face/nose
                    Mesh capMesh = FacetedMeshFactory.CreateTaperedPrism("NurseCapPrism", 6, 0.52f, 0.34f, 0.44f, 0.24f, 1f);
                    BuildPart("NurseCap", head, new Vector3(0f, 0.54f, -0.06f), new Vector3(1.12f, 0.38f, 0.88f), new Vector3(-10f, 0f, 0f), bodyMat, capMesh);
                    var redMat = Palette.GetSignatureAccentMaterial("NursePureRed", Palette.NursePureRed, 1.38f);
                    Mesh bandMesh = FacetedMeshFactory.CreateTaperedPrism("NurseRedBandageMesh", 8, 0.50f, 0.54f, 0.50f, 0.54f, 1f);
                    BuildPart("PureRedBandage", head, new Vector3(0f, 0.08f, 0.05f), new Vector3(1.06f, 0.27f, 1.06f), new Vector3(0f, 0f, 1.5f), redMat, bandMesh);
                    break;
                }
                case ActorArchetype.Caretaker:
                {
                    armRPivot.localRotation = Quaternion.Euler(-48f, -12f, -4f);
                    elbowR.localRotation = Quaternion.Euler(-45f, 0f, 0f);
                    var canaryMat = Palette.GetSignatureAccentMaterial("CaretakerCup", Palette.AccentCanary, 1.34f);
                    var cup = BuildPart("CanaryCoffeeCup", wristR, new Vector3(0f, -0.02f, 0.07f), new Vector3(0.12f, 0.14f, 0.12f), new Vector3(82f, 0f, 0f), canaryMat, cupMesh);
                    var steamMat = Palette.GetSignatureAccentMaterial("CoffeeSteam", Palette.BladeFlareWhite, 1.18f);
                    BuildPart("AngularSteam", cup.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.24f, 1.15f, 0.24f), new Vector3(0f, 22f, 10f), steamMat, prism);
                    break;
                }
                case ActorArchetype.Perez:
                {
                    armRPivot.localRotation = Quaternion.Euler(-62f, 16f, 0f);
                    elbowR.localRotation = Quaternion.Euler(-50f, 0f, 0f);
                    var cobaltMat = Palette.GetSignatureAccentMaterial("PerezHandkerchief", Palette.CobaltSky, 1.28f);
                    BuildPart("CobaltHandkerchief", wristR, new Vector3(0f, -0.03f, 0.06f), new Vector3(0.14f, 0.22f, 0.06f), new Vector3(22f, 15f, -18f), cobaltMat, prism);
                    break;
                }
                case ActorArchetype.Marie:
                {
                    // Faceted cool-white bob hair + vibrant Orange (#F57C1F) & Crimson (#D92626) horizontal striped A-line summer dress
                    BuildPart("HairBob", head, new Vector3(0f, 0.10f, -0.08f), new Vector3(1.18f, 0.96f, 1.14f), Vector3.zero, bodyMat, headMesh);
                    var orangeMat = Palette.GetSignatureAccentMaterial("MarieOrange", Palette.MarieStripeOrange, 1.24f);
                    var crimsonMat = Palette.GetSignatureAccentMaterial("MarieCrimson", Palette.MarieStripeCrimson, 1.26f);
                    Mesh stripeMesh = FacetedMeshFactory.CreateTaperedPrism("MarieDressStripe", 8, 0.56f, 0.42f, 0.48f, 0.36f, 1f);
                    int stripeCount = seated ? 4 : 6;
                    for (int i = 0; i < stripeCount; i++)
                    {
                        float y = 0.44f - i * 0.135f;
                        float w = 0.31f + i * 0.044f;
                        float d = 0.24f + i * 0.028f;
                        BuildPart($"Stripe_{i}", torsoPivot, new Vector3(0f, y, seated && i >= 3 ? 0.05f : 0f), new Vector3(w, 0.132f, d), Vector3.zero, (i % 2 == 0) ? orangeMat : crimsonMat, stripeMesh);
                    }
                    break;
                }
                case ActorArchetype.Raymond:
                {
                    var tieMat = Palette.GetSignatureAccentMaterial("RaymondTie", Palette.RaymondTieCobalt, 1.30f);
                    var wrapMat = Palette.GetSignatureAccentMaterial("RaymondWrap", Palette.RaymondWrapMagenta, 1.36f);
                    BuildPart("CobaltTie", torsoPivot, new Vector3(0f, 0.34f, 0.125f), new Vector3(0.075f, 0.36f, 0.035f), Vector3.zero, tieMat, prism);
                    BuildPart("MagentaHandWrap", wristR, new Vector3(0f, -0.045f, 0.01f), new Vector3(0.095f, 0.145f, 0.095f), Vector3.zero, wrapMat, prism);
                    break;
                }
                case ActorArchetype.Salamano:
                {
                    var yellowMat = Palette.GetSignatureAccentMaterial("SalamanoLeash", Palette.AccentCanary, 1.36f);
                    BuildPart("LeashGrip", wristR, new Vector3(0f, -0.05f, 0.04f), new Vector3(0.055f, 0.13f, 0.055f), new Vector3(26f, 0f, 0f), yellowMat, prism);

                    // Sculpted angular cool grey-white dog standing beside Salamano with canary-yellow collar & taut leash
                    var dog = new GameObject("SalamanoDog");
                    dog.transform.SetParent(visualRoot, false);
                    dog.transform.localPosition = new Vector3(0.48f, 0f, 0.25f);
                    Mesh dogTorso = FacetedMeshFactory.CreateTaperedPrism("DogTorsoMesh", 6, 0.38f, 0.44f, 0.46f, 0.50f, 1f);
                    BuildPart("DogBody", dog.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.20f, 0.56f, 0.22f), new Vector3(90f, 0f, 0f), bodyMat, dogTorso);
                    BuildPart("DogNeck", dog.transform, new Vector3(0f, 0.44f, 0.22f), new Vector3(0.11f, 0.16f, 0.11f), new Vector3(32f, 0f, 0f), bodyMat, prism);
                    BuildPart("DogHead", dog.transform, new Vector3(0f, 0.52f, 0.32f), new Vector3(0.13f, 0.13f, 0.22f), new Vector3(12f, 0f, 0f), bodyMat, headMesh);
                    BuildPart("DogEar_L", dog.transform, new Vector3(-0.06f, 0.56f, 0.26f), new Vector3(0.03f, 0.11f, 0.05f), new Vector3(-15f, 0f, 16f), slateMat, prism);
                    BuildPart("DogEar_R", dog.transform, new Vector3( 0.06f, 0.56f, 0.26f), new Vector3(0.03f, 0.11f, 0.05f), new Vector3(-15f, 0f, -16f), slateMat, prism);
                    BuildPart("DogTail", dog.transform, new Vector3(0f, 0.39f, -0.32f), new Vector3(0.035f, 0.22f, 0.035f), new Vector3(-58f, 0f, 0f), bodyMat, prism);
                    BuildPart("DogLegFL", dog.transform, new Vector3(-0.065f, 0.17f, 0.19f), new Vector3(0.048f, 0.34f, 0.052f), Vector3.zero, bodyMat, prism);
                    BuildPart("DogLegFR", dog.transform, new Vector3( 0.065f, 0.17f, 0.19f), new Vector3(0.048f, 0.34f, 0.052f), Vector3.zero, bodyMat, prism);
                    BuildPart("DogLegBL", dog.transform, new Vector3(-0.065f, 0.17f, -0.19f), new Vector3(0.048f, 0.34f, 0.052f), Vector3.zero, bodyMat, prism);
                    BuildPart("DogLegBR", dog.transform, new Vector3( 0.065f, 0.17f, -0.19f), new Vector3(0.048f, 0.34f, 0.052f), Vector3.zero, bodyMat, prism);
                    BuildPart("YellowCollar", dog.transform, new Vector3(0f, 0.45f, 0.22f), new Vector3(0.15f, 0.06f, 0.15f), new Vector3(28f, 0f, 0f), yellowMat, prism);
                    BuildPart("LeashConnector", visualRoot, new Vector3(0.36f, 0.68f, 0.22f), new Vector3(0.022f, 0.58f, 0.022f), new Vector3(22f, 0f, -24f), yellowMat, prism);
                    break;
                }
                case ActorArchetype.RobotWoman:
                {
                    // Iconic sculpted CANARY-YELLOW (#F5D316) bowler hat + tiny timetable clipboard in left hand
                    var hatMat = Palette.GetSignatureAccentMaterial("RobotWomanHat", Palette.AccentCanary, 1.38f);
                    BuildPart("CanaryBowlerBrim", head, new Vector3(0f, 0.45f, 0f), new Vector3(1.62f, 0.09f, 1.62f), Vector3.zero, hatMat, hatBrim);
                    BuildPart("CanaryBowlerCrown", head, new Vector3(0f, 0.72f, 0f), new Vector3(1.12f, 0.52f, 1.12f), Vector3.zero, hatMat, hatCrown);
                    BuildPart("RadioSchedule", wristL, new Vector3(0.02f, -0.02f, 0.09f), new Vector3(0.16f, 0.02f, 0.22f), new Vector3(18f, 0f, 0f), slateMat, prism);
                    break;
                }
                case ActorArchetype.Prosecutor:
                {
                    // DEEP BLOOD-SCARLET (#9E0B0F) wide diagonal judicial sash + jabot + dramatic accusing raised arm
                    var scarletMat = Palette.GetSignatureAccentMaterial("ProsecutorScarlet", Palette.ProsecutorScarlet, 1.40f);
                    Mesh sashMesh = FacetedMeshFactory.CreateTaperedPrism("ProsecutorSashMesh", 6, 0.52f, 0.52f, 0.52f, 0.52f, 1f);
                    BuildPart("ScarletJudicialSash", torsoPivot, new Vector3(0.01f, 0.30f, 0.02f), new Vector3(0.15f, 0.68f, 0.26f), new Vector3(0f, 0f, 34f), scarletMat, sashMesh);
                    BuildPart("JabotBib", torsoPivot, new Vector3(0f, 0.52f, 0.135f), new Vector3(0.12f, 0.17f, 0.04f), Vector3.zero, bodyMat, prism);
                    armRPivot.localRotation = Quaternion.Euler(-108f, -14f, -8f);
                    elbowR.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                    break;
                }
                case ActorArchetype.Judge:
                {
                    BuildPart("JudgeJabot", torsoPivot, new Vector3(0f, 0.50f, 0.135f), new Vector3(0.14f, 0.18f, 0.04f), Vector3.zero, bodyMat, prism);
                    BuildPart("JudgeCap", head, new Vector3(0f, 0.50f, 0f), new Vector3(1.12f, 0.28f, 1.12f), Vector3.zero, slateMat, hatCrown);
                    break;
                }
                case ActorArchetype.MusaArab:
                {
                    var cyanSash = Palette.GetSignatureAccentMaterial("MusaCyanSash", Palette.TurquoiseSea, 1.32f);
                    BuildPart("CyanWaistSash", torsoPivot, new Vector3(0f, 0.06f, 0f), new Vector3(0.36f, 0.12f, 0.25f), Vector3.zero, cyanSash, prism);
                    var bladeMat = Palette.GetSignatureAccentMaterial("KnifeGlint", Palette.BladeFlareWhite, 2.3f);
                    armRPivot.localRotation = Quaternion.Euler(-48f, 0f, -14f);
                    elbowR.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                    BuildPart("GlintingBlade", wristR, new Vector3(0f, -0.02f, 0.14f), new Vector3(0.024f, 0.045f, 0.26f), new Vector3(16f, 0f, 0f), bladeMat, prism);
                    break;
                }
                case ActorArchetype.Chaplain:
                {
                    var crossMat = Palette.GetSignatureAccentMaterial("ChaplainCross", Palette.SunGold, 1.32f);
                    BuildPart("CrossV", torsoPivot, new Vector3(0f, 0.42f, 0.135f), new Vector3(0.026f, 0.16f, 0.025f), Vector3.zero, crossMat, prism);
                    BuildPart("CrossH", torsoPivot, new Vector3(0f, 0.45f, 0.135f), new Vector3(0.10f, 0.026f, 0.025f), Vector3.zero, crossMat, prism);
                    break;
                }
                case ActorArchetype.Celeste:
                {
                    // Warm café host apron & SunGold folded towel accent
                    var goldMat = Palette.GetSignatureAccentMaterial("CelesteSunTowel", Palette.SunGold, 1.28f);
                    BuildPart("CafeApron", torsoPivot, new Vector3(0f, -0.14f, 0.04f), new Vector3(0.38f, 0.62f, 0.24f), Vector3.zero, bodyMat, prism);
                    BuildPart("SunGoldTowel", armLPivot, new Vector3(0f, -0.26f, 0.06f), new Vector3(0.12f, 0.26f, 0.06f), new Vector3(12f, 0f, 0f), goldMat, prism);
                    break;
                }
                case ActorArchetype.Boss:
                {
                    var bossAccent = Palette.GetSignatureAccentMaterial("BossTerracottaTie", Palette.CoralTerracotta, 1.26f);
                    BuildPart("BossTie", torsoPivot, new Vector3(0f, 0.34f, 0.135f), new Vector3(0.075f, 0.34f, 0.035f), Vector3.zero, bossAccent, prism);
                    BuildPart("LedgerFolder", wristL, new Vector3(0.02f, -0.04f, 0.06f), new Vector3(0.05f, 0.24f, 0.18f), Vector3.zero, slateMat, prism);
                    break;
                }
            }
        }

        private static GameObject BuildPart(string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat, Mesh mesh)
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

        public static Mesh GetTaperedPrismMesh()
        {
            return FacetedMeshFactory.CreateTaperedPrism("FacetedTaperedPrism", 6, 0.50f, 0.50f, 0.44f, 0.44f, 1.0f);
        }

        public static Mesh GetChiseledHeadMesh()
        {
            return FacetedMeshFactory.CreateChiseledHeadMesh("ChiseledFacelessHead");
        }
    }
}
