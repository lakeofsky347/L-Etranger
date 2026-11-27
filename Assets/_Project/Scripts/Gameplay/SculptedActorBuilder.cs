using System;
using UnityEngine;
using Outstander.Visuals;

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
        Chaplain
    }

    /// <summary>
    /// Procedurally constructs 7.5-to-8-head slender, elongated, chiseled low-poly characters
    /// strictly inside a replaceable VisualRoot child GameObject (Concept Lookbook V3).
    /// Base bodies use ActorCoolWhite (#CFD6DE) and each role carries one high-saturation Signature Accent.
    /// </summary>
    public static class SculptedActorBuilder
    {
        private static Mesh _chiseledHeadMesh;
        private static Mesh _taperedPrismMesh;

        public static GameObject CreateActor(ActorArchetype archetype, string name, Transform parent, Vector3 localPos, float yawDegrees, bool seated = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, seated ? 0.72f : 0.95f, 0f);
            collider.height = seated ? 1.4f : 1.9f;
            collider.radius = 0.28f;

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            var bindings = root.AddComponent<MarionetteBindings>();
            var bodyMat = Palette.GetActorBodyMaterial();

            float totalHeight = archetype == ActorArchetype.Prosecutor ? 2.02f :
                                archetype == ActorArchetype.Marie ? 1.80f :
                                archetype == ActorArchetype.Nurse ? 1.82f : 1.90f;

            float legLen = seated ? 0.44f : totalHeight * 0.48f;
            float torsoLen = totalHeight * 0.31f;
            float headHeight = totalHeight * 0.13f; // ~7.7 heads proportion
            float hipY = seated ? 0.48f : legLen;
            float stoopedPitch = archetype == ActorArchetype.Salamano ? 14f : 0f;

            var torsoPivot = new GameObject("TorsoPivot");
            torsoPivot.transform.SetParent(visualRoot.transform, false);
            torsoPivot.transform.localPosition = new Vector3(0f, hipY, 0f);
            torsoPivot.transform.localRotation = Quaternion.Euler(stoopedPitch, 0f, 0f);

            var breather = torsoPivot.AddComponent<ActorIdleBreathing>();
            breather.Configure(archetype == ActorArchetype.RobotWoman);

            // Legs (slender tapered low-poly prisms)
            if (seated)
            {
                BuildPart("Thigh_L", torsoPivot.transform, new Vector3(-0.10f, -0.02f, 0.20f), new Vector3(0.11f, 0.11f, 0.42f), new Vector3(4f, 2f, 0f), bodyMat, GetTaperedPrismMesh());
                BuildPart("Thigh_R", torsoPivot.transform, new Vector3(0.10f, -0.02f, 0.20f), new Vector3(0.11f, 0.11f, 0.42f), new Vector3(4f, -2f, 0f), bodyMat, GetTaperedPrismMesh());
                BuildPart("Shin_L", root.transform, new Vector3(-0.10f, 0.24f, 0.40f), new Vector3(0.09f, 0.44f, 0.09f), new Vector3(-3f, 0f, 0f), bodyMat, GetTaperedPrismMesh());
                BuildPart("Shin_R", root.transform, new Vector3(0.10f, 0.24f, 0.40f), new Vector3(0.09f, 0.44f, 0.09f), new Vector3(-3f, 0f, 0f), bodyMat, GetTaperedPrismMesh());
            }
            else
            {
                BuildPart("Leg_L", visualRoot.transform, new Vector3(-0.095f, legLen * 0.5f, 0f), new Vector3(0.105f, legLen, 0.115f), new Vector3(0f, 0f, 1.5f), bodyMat, GetTaperedPrismMesh());
                BuildPart("Leg_R", visualRoot.transform, new Vector3(0.095f, legLen * 0.5f, 0f), new Vector3(0.105f, legLen, 0.115f), new Vector3(0f, 0f, -1.5f), bodyMat, GetTaperedPrismMesh());
            }

            // Slender chiseled torso
            float shoulderWidth = (archetype == ActorArchetype.Nurse || archetype == ActorArchetype.Marie || archetype == ActorArchetype.RobotWoman) ? 0.30f : 0.36f;
            BuildPart("Torso", torsoPivot.transform, new Vector3(0f, torsoLen * 0.52f, 0f), new Vector3(shoulderWidth, torsoLen, 0.18f), Vector3.zero, bodyMat, GetTaperedPrismMesh());

            // Coat / Skirt / Robe silhouette modifiers (still cool grey-white unless Marie)
            if (archetype == ActorArchetype.Prosecutor || archetype == ActorArchetype.Judge || archetype == ActorArchetype.Chaplain)
            {
                BuildPart("RobeSkirt", torsoPivot.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.40f, 0.88f, 0.24f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            }
            else if (archetype == ActorArchetype.Nurse || archetype == ActorArchetype.Perez)
            {
                BuildPart("CoatSkirt", torsoPivot.transform, new Vector3(0f, -0.08f, 0f), new Vector3(0.32f, 0.46f, 0.21f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            }
            else if (archetype == ActorArchetype.Salamano)
            {
                BuildPart("Overcoat", torsoPivot.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0.36f, 0.62f, 0.22f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            }

            // Neck & Faceless Chiseled Sculpted Head
            BuildPart("Neck", torsoPivot.transform, new Vector3(0f, torsoLen + 0.05f, 0f), new Vector3(0.08f, 0.11f, 0.08f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            var head = BuildPart("Head", torsoPivot.transform, new Vector3(0f, torsoLen + 0.12f + headHeight * 0.5f, 0.01f), new Vector3(headHeight * 0.68f, headHeight, headHeight * 0.78f), new Vector3(archetype == ActorArchetype.Perez ? 16f : 3f, 0f, 0f), bodyMat, GetChiseledHeadMesh());
            bindings.headAnchor = head.transform;

            // Slender Arms
            float shoulderY = torsoLen * 0.88f;
            float armX = shoulderWidth * 0.56f;
            var armLPivot = new GameObject("ArmPivot_L");
            armLPivot.transform.SetParent(torsoPivot.transform, false);
            armLPivot.transform.localPosition = new Vector3(-armX, shoulderY, 0f);
            armLPivot.transform.localRotation = Quaternion.Euler(seated ? -28f : -4f, 0f, 6f);
            BuildPart("ArmMesh_L", armLPivot.transform, new Vector3(0f, -0.27f, 0f), new Vector3(0.08f, 0.54f, 0.08f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            var wristL = new GameObject("Wrist_L");
            wristL.transform.SetParent(armLPivot.transform, false);
            wristL.transform.localPosition = new Vector3(0f, -0.52f, 0f);

            var armRPivot = new GameObject("ArmPivot_R");
            armRPivot.transform.SetParent(torsoPivot.transform, false);
            armRPivot.transform.localPosition = new Vector3(armX, shoulderY, 0f);
            armRPivot.transform.localRotation = Quaternion.Euler(seated ? -28f : -4f, 0f, -6f);
            BuildPart("ArmMesh_R", armRPivot.transform, new Vector3(0f, -0.27f, 0f), new Vector3(0.08f, 0.54f, 0.08f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
            var wristR = new GameObject("Wrist_R");
            wristR.transform.SetParent(armRPivot.transform, false);
            wristR.transform.localPosition = new Vector3(0f, -0.52f, 0f);

            bindings.leftArmPivot = armLPivot.transform;
            bindings.rightArmPivot = armRPivot.transform;
            bindings.leftWristAnchor = wristL.transform;
            bindings.rightWristAnchor = wristR.transform;
            bindings.leftShoulderAnchor = armLPivot.transform;
            bindings.rightShoulderAnchor = armRPivot.transform;

            // Apply Signature Vivid Accent per archetype (ONLY 1 focused trait!)
            ApplySignatureAccent(archetype, visualRoot.transform, torsoPivot.transform, head.transform, armLPivot.transform, armRPivot.transform, wristL.transform, wristR.transform, bodyMat);

            return root;
        }

        private static void ApplySignatureAccent(
            ActorArchetype archetype,
            Transform visualRoot,
            Transform torsoPivot,
            Transform head,
            Transform armLPivot,
            Transform armRPivot,
            Transform wristL,
            Transform wristR,
            Material bodyMat)
        {
            switch (archetype)
            {
                case ActorArchetype.Nurse:
                {
                    // Nurse cap (cool grey-white) + PURE TRUE RED (#E60012) horizontal bandage across faceless head!
                    BuildPart("NurseCap", head, new Vector3(0f, 0.52f, -0.05f), new Vector3(0.95f, 0.36f, 0.85f), new Vector3(-8f, 0f, 0f), bodyMat, GetTaperedPrismMesh());
                    var redMat = Palette.GetSignatureAccentMaterial("NursePureRed", Palette.NursePureRed, 1.32f);
                    BuildPart("PureRedBandage", head, new Vector3(0f, 0.08f, 0.04f), new Vector3(1.12f, 0.25f, 1.08f), new Vector3(0f, 0f, 2f), redMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.Caretaker:
                {
                    armRPivot.localRotation = Quaternion.Euler(-58f, -12f, -4f);
                    var canaryMat = Palette.GetSignatureAccentMaterial("CaretakerCup", Palette.AccentCanary, 1.30f);
                    var cup = BuildPart("CanaryCoffeeCup", wristR, new Vector3(0f, -0.04f, 0.06f), new Vector3(0.11f, 0.13f, 0.11f), Vector3.zero, canaryMat, GetTaperedPrismMesh());
                    var steamMat = Palette.GetSignatureAccentMaterial("CoffeeSteam", Palette.BladeFlareWhite, 1.15f);
                    BuildPart("AngularSteam", cup.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.28f, 1.2f, 0.28f), new Vector3(0f, 20f, 12f), steamMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.Perez:
                {
                    armRPivot.localRotation = Quaternion.Euler(-70f, 18f, 0f);
                    var cobaltMat = Palette.GetSignatureAccentMaterial("PerezHandkerchief", Palette.CobaltSky, 1.28f);
                    BuildPart("CobaltHandkerchief", wristR, new Vector3(0f, -0.03f, 0.05f), new Vector3(0.14f, 0.22f, 0.07f), new Vector3(22f, 15f, -18f), cobaltMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.Marie:
                {
                    BuildPart("HairBob", head, new Vector3(0f, 0.12f, -0.08f), new Vector3(1.18f, 0.92f, 1.12f), Vector3.zero, bodyMat, GetChiseledHeadMesh());
                    var orangeMat = Palette.GetSignatureAccentMaterial("MarieOrange", Palette.MarieStripeOrange, 1.22f);
                    var crimsonMat = Palette.GetSignatureAccentMaterial("MarieCrimson", Palette.MarieStripeCrimson, 1.24f);
                    for (int i = 0; i < 6; i++)
                    {
                        float y = 0.42f - i * 0.14f;
                        float w = 0.28f + i * 0.032f;
                        BuildPart($"Stripe_{i}", torsoPivot, new Vector3(0f, y, 0f), new Vector3(w, 0.135f, 0.20f + i * 0.015f), Vector3.zero, (i % 2 == 0) ? orangeMat : crimsonMat, GetTaperedPrismMesh());
                    }
                    break;
                }
                case ActorArchetype.Raymond:
                {
                    var tieMat = Palette.GetSignatureAccentMaterial("RaymondTie", Palette.RaymondTieCobalt, 1.25f);
                    var wrapMat = Palette.GetSignatureAccentMaterial("RaymondWrap", Palette.RaymondWrapMagenta, 1.30f);
                    BuildPart("CobaltTie", torsoPivot, new Vector3(0f, 0.34f, 0.095f), new Vector3(0.065f, 0.34f, 0.03f), Vector3.zero, tieMat, GetTaperedPrismMesh());
                    BuildPart("MagentaHandWrap", wristR, new Vector3(0f, -0.04f, 0f), new Vector3(0.105f, 0.14f, 0.105f), Vector3.zero, wrapMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.Salamano:
                {
                    var yellowMat = Palette.GetSignatureAccentMaterial("SalamanoLeash", Palette.AccentCanary, 1.32f);
                    BuildPart("LeashGrip", wristR, new Vector3(0f, -0.04f, 0.04f), new Vector3(0.06f, 0.14f, 0.06f), new Vector3(28f, 0f, 0f), yellowMat, GetTaperedPrismMesh());
                    // Lean angular cool grey-white dog at side with canary collar
                    var dog = new GameObject("SalamanoDog");
                    dog.transform.SetParent(visualRoot, false);
                    dog.transform.localPosition = new Vector3(0.42f, 0f, 0.22f);
                    BuildPart("DogBody", dog.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.16f, 0.20f, 0.52f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    BuildPart("DogHead", dog.transform, new Vector3(0f, 0.48f, 0.28f), new Vector3(0.13f, 0.15f, 0.20f), new Vector3(12f, 0f, 0f), bodyMat, GetChiseledHeadMesh());
                    BuildPart("DogLegFL", dog.transform, new Vector3(-0.06f, 0.16f, 0.18f), new Vector3(0.045f, 0.32f, 0.045f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    BuildPart("DogLegFR", dog.transform, new Vector3(0.06f, 0.16f, 0.18f), new Vector3(0.045f, 0.32f, 0.045f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    BuildPart("DogLegBL", dog.transform, new Vector3(-0.06f, 0.16f, -0.18f), new Vector3(0.045f, 0.32f, 0.045f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    BuildPart("DogLegBR", dog.transform, new Vector3(0.06f, 0.16f, -0.18f), new Vector3(0.045f, 0.32f, 0.045f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    BuildPart("YellowCollar", dog.transform, new Vector3(0f, 0.44f, 0.21f), new Vector3(0.15f, 0.06f, 0.12f), new Vector3(20f, 0f, 0f), yellowMat, GetTaperedPrismMesh());
                    BuildPart("LeashConnector", visualRoot, new Vector3(0.32f, 0.62f, 0.18f), new Vector3(0.025f, 0.56f, 0.025f), new Vector3(24f, 0f, -22f), yellowMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.RobotWoman:
                {
                    var hatMat = Palette.GetSignatureAccentMaterial("RobotWomanHat", Palette.AccentCanary, 1.35f);
                    BuildPart("CanaryBowlerBrim", head, new Vector3(0f, 0.46f, 0f), new Vector3(1.52f, 0.10f, 1.52f), Vector3.zero, hatMat, GetChiseledHeadMesh());
                    BuildPart("CanaryBowlerCrown", head, new Vector3(0f, 0.72f, 0f), new Vector3(1.02f, 0.48f, 1.02f), Vector3.zero, hatMat, GetChiseledHeadMesh());
                    break;
                }
                case ActorArchetype.Prosecutor:
                {
                    // BLAZING DEEP SCARLET (#9E0B0F) diagonal judicial sash — visibly deeper blood-scarlet than Nurse's pure red!
                    var scarletMat = Palette.GetSignatureAccentMaterial("ProsecutorScarlet", Palette.ProsecutorScarlet, 1.35f);
                    BuildPart("ScarletJudicialSash", torsoPivot, new Vector3(0.01f, 0.30f, 0.01f), new Vector3(0.13f, 0.64f, 0.21f), new Vector3(0f, 0f, 34f), scarletMat, GetTaperedPrismMesh());
                    BuildPart("JabotBib", torsoPivot, new Vector3(0f, 0.52f, 0.11f), new Vector3(0.11f, 0.16f, 0.03f), Vector3.zero, bodyMat, GetTaperedPrismMesh());
                    armRPivot.localRotation = Quaternion.Euler(-115f, -14f, -8f); // Dramatic pointing pose
                    break;
                }
                case ActorArchetype.MusaArab:
                {
                    var cyanSash = Palette.GetSignatureAccentMaterial("MusaCyanSash", Palette.TurquoiseSea, 1.32f);
                    BuildPart("CyanWaistSash", torsoPivot, new Vector3(0f, 0.05f, 0f), new Vector3(0.32f, 0.11f, 0.21f), Vector3.zero, cyanSash, GetTaperedPrismMesh());
                    var bladeMat = Palette.GetSignatureAccentMaterial("KnifeGlint", Palette.BladeFlareWhite, 2.2f);
                    armRPivot.localRotation = Quaternion.Euler(-48f, 0f, -15f);
                    BuildPart("GlintingBlade", wristR, new Vector3(0f, -0.04f, 0.14f), new Vector3(0.025f, 0.05f, 0.24f), new Vector3(15f, 0f, 0f), bladeMat, GetTaperedPrismMesh());
                    break;
                }
                case ActorArchetype.Chaplain:
                {
                    var crossMat = Palette.GetSignatureAccentMaterial("ChaplainCross", Palette.SunGold, 1.25f);
                    BuildPart("CrossV", torsoPivot, new Vector3(0f, 0.42f, 0.11f), new Vector3(0.025f, 0.14f, 0.02f), Vector3.zero, crossMat, GetTaperedPrismMesh());
                    BuildPart("CrossH", torsoPivot, new Vector3(0f, 0.45f, 0.11f), new Vector3(0.09f, 0.025f, 0.02f), Vector3.zero, crossMat, GetTaperedPrismMesh());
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
            if (_taperedPrismMesh != null) return _taperedPrismMesh;

            // Octagonal faceted prism slightly tapered at far ends so silhouettes read as sculpted planes
            var mesh = new Mesh { name = "FacetedTaperedPrism" };
            int sides = 6;
            var verts = new Vector3[(sides * 2) + (sides * 4)];
            var tris = new int[sides * 12];
            // Build discrete flat-shaded triangles directly
            var vList = new System.Collections.Generic.List<Vector3>();
            var tList = new System.Collections.Generic.List<int>();

            float rTop = 0.44f;
            float rBot = 0.50f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;

                Vector3 b0 = new Vector3(Mathf.Cos(a0) * rBot, -0.5f, Mathf.Sin(a0) * rBot);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * rBot, -0.5f, Mathf.Sin(a1) * rBot);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * rTop, 0.5f, Mathf.Sin(a0) * rTop);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * rTop, 0.5f, Mathf.Sin(a1) * rTop);

                int idx = vList.Count;
                vList.Add(b0); vList.Add(t0); vList.Add(t1); vList.Add(b1);
                tList.Add(idx); tList.Add(idx + 1); tList.Add(idx + 2);
                tList.Add(idx); tList.Add(idx + 2); tList.Add(idx + 3);

                // Top cap
                int topIdx = vList.Count;
                vList.Add(new Vector3(0f, 0.5f, 0f)); vList.Add(t1); vList.Add(t0);
                tList.Add(topIdx); tList.Add(topIdx + 1); tList.Add(topIdx + 2);

                // Bottom cap
                int botIdx = vList.Count;
                vList.Add(new Vector3(0f, -0.5f, 0f)); vList.Add(b0); vList.Add(b1);
                tList.Add(botIdx); tList.Add(botIdx + 1); tList.Add(botIdx + 2);
            }

            mesh.SetVertices(vList);
            mesh.SetTriangles(tList, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _taperedPrismMesh = mesh;
            return _taperedPrismMesh;
        }

        public static Mesh GetChiseledHeadMesh()
        {
            if (_chiseledHeadMesh != null) return _chiseledHeadMesh;

            // Faceted icosahedron-derived sculpted head
            var mesh = new Mesh { name = "ChiseledFacelessHead" };
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1, phi, 0), new Vector3(1, phi, 0), new Vector3(-1, -phi, 0), new Vector3(1, -phi, 0),
                new Vector3(0, -1, phi), new Vector3(0, 1, phi), new Vector3(0, -1, -phi), new Vector3(0, 1, -phi),
                new Vector3(phi, 0, -1), new Vector3(phi, 0, 1), new Vector3(-phi, 0, -1), new Vector3(-phi, 0, 1)
            };
            for (int i = 0; i < raw.Length; i++) raw[i] = raw[i].normalized * 0.5f;

            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var verts = new Vector3[faces.Length];
            var tris = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                verts[i] = raw[faces[i]];
                tris[i] = i;
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _chiseledHeadMesh = mesh;
            return _chiseledHeadMesh;
        }
    }
}
