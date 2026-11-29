using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Outstander.Visuals;

namespace Outstander.EditorTools
{
    /// <summary>
    /// Enforces consistent Unity 6 / URP 17.5 FBX import settings for all Blender models under Assets/_Project/Models/
    /// and maps every frozen Blender material slot name directly to persisted canonical URP FacetedLowPolyLit / SignatureAccentHDR materials.
    /// </summary>
    public class OutstanderModelImporter : AssetPostprocessor
    {
        public const string ModelsRoot = "Assets/_Project/Models/";
        public const string CharactersRoot = "Assets/_Project/Models/Characters/";
        public const string ScenesModelsRoot = "Assets/_Project/Models/Scenes/";
        public const string TripoHeroRoot = "Assets/_Project/Models/TripoHero/";
        public const string PropsModelsRoot = "Assets/_Project/Models/Props/";
        public const string SharedMotionsRoot = "Assets/_Project/Animations/SharedMotions/";
        public const string CanonicalMaterialsDir = "Assets/_Project/Materials/Canonical";
        public const string PainterlyTexturesDir = "Assets/_Project/Textures/Painterly";
        public const string VigilMosaicTexPath = "Assets/_Project/Materials/VigilMosaicFloor.png";
        public const string VigilMosaicMatPath = "Assets/_Project/Materials/Mat_VigilMosaicFloor.mat";

        private static readonly string[] PainterlyTextureKinds =
        {
            "plaster",
            "terracotta",
            "wood",
            "stone",
            "sand"
        };

        private static readonly Dictionary<string, (string kind, Vector2 tiling)> PainterlyMaterialMap =
            new Dictionary<string, (string kind, Vector2 tiling)>(StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_WarmPlaster", ("plaster", new Vector2(2.5f, 2.5f)) },
                { "Mat_SaffronWall", ("plaster", new Vector2(2.5f, 2.5f)) },
                { "Mat_CoralTerracotta", ("terracotta", new Vector2(3.0f, 3.0f)) },
                { "Mat_TerracottaDark", ("terracotta", new Vector2(3.0f, 3.0f)) },
                { "Mat_MahoganyWood", ("wood", new Vector2(2.5f, 2.5f)) },
                { "Mat_AmberCoffin", ("wood", new Vector2(2.0f, 2.0f)) },
                { "Mat_CreamStone", ("stone", new Vector2(3.0f, 3.0f)) },
                { "Mat_WarmOchre", ("stone", new Vector2(3.0f, 3.0f)) },
                { "Mat_SunGoldSand", ("sand", new Vector2(4.0f, 4.0f)) },
                { "Mat_PrisonStone", ("stone", new Vector2(2.5f, 2.5f)) },
                { "Mat_PrisonFloor", ("stone", new Vector2(3.0f, 3.0f)) }
            };

        private static readonly HashSet<string> CanonicalSlotNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // World Faceted Lit (24)
            "Mat_SaffronWall",
            "Mat_CoralTerracotta",
            "Mat_TerracottaDark",
            "Mat_WarmPlaster",
            "Mat_WarmOchre",
            "Mat_CreamStone",
            "Mat_TurquoiseTile",
            "Mat_TurquoiseSea",
            "Mat_DeepOcean",
            "Mat_CobaltShutter",
            "Mat_TurquoiseShutter",
            "Mat_MahoganyWood",
            "Mat_AmberCoffin",
            "Mat_BrassGold",
            "Mat_WroughtIron",
            "Mat_PalmEmerald",
            "Mat_PalmTrunk",
            "Mat_SunGoldSand",
            "Mat_PrisonStone",
            "Mat_PrisonFloor",
            "Mat_Gunmetal",
            "Mat_RevolverGrip",
            "Mat_ActorCoolWhite",
            "Mat_ActorCoolSlate",

            // Vivid HDR Signature Accents (15)
            "Accent_BladeWhite",
            "Accent_SunGold",
            "Accent_TramRed",
            "Accent_TramGold",
            "Accent_Canary",
            "Accent_NurseRed",
            "Accent_ProsecutorScarlet",
            "Accent_MarieOrange",
            "Accent_MarieCrimson",
            "Accent_RaymondCobalt",
            "Accent_RaymondMagenta",
            "Accent_SunShaftGold",
            "Accent_WindowGlow",
            "Accent_BossTerracotta",
            "Accent_MusaCyan"
        };

        private void OnPreprocessModel()
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            bool isModelAsset = assetPath.StartsWith(ModelsRoot, StringComparison.OrdinalIgnoreCase);
            bool isSharedMotion = assetPath.StartsWith(SharedMotionsRoot, StringComparison.OrdinalIgnoreCase);
            if (!isModelAsset && !isSharedMotion)
            {
                return;
            }

            if (!(assetImporter is ModelImporter importer)) return;

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.normalSmoothingAngle = 0f;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialSearch = ModelImporterMaterialSearch.Local;
            importer.isReadable = true;

            if (isSharedMotion)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.resampleCurves = true;
                importer.generateSecondaryUV = false;
                return;
            }

            string fileName = Path.GetFileName(assetPath);
            bool isRiggedFpHand =
                string.Equals(fileName, "FP_LeftHand.fbx", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "FP_RightHand.fbx", StringComparison.OrdinalIgnoreCase);

            if (assetPath.StartsWith(CharactersRoot, StringComparison.OrdinalIgnoreCase))
            {
                // V4 silky-smooth sculptural white-plaster actors (60deg smoothing angle eliminates triangle speckles)
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 60f;
                importer.generateSecondaryUV = false;
                if (string.Equals(fileName, "Char_SalamanoDog.fbx", StringComparison.OrdinalIgnoreCase))
                {
                    importer.animationType = ModelImporterAnimationType.Generic;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importAnimation = true;
                    importer.resampleCurves = true;
                }
                else if (fileName.IndexOf("_Seated", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    importer.animationType = ModelImporterAnimationType.None;
                    importer.importAnimation = false;
                }
                else
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importAnimation = true;
                }
            }
            else if (isRiggedFpHand)
            {
                // Preserve the 12-bone Generic skeleton on FP_LeftHand / FP_RightHand with smooth plaster normals
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 60f;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.generateSecondaryUV = false;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;

                bool isTripoHero = assetPath.StartsWith(TripoHeroRoot, StringComparison.OrdinalIgnoreCase);
                bool isRushChair = string.Equals(fileName, "Vigil_RushChair_Tripo.fbx", StringComparison.OrdinalIgnoreCase);
                bool isStaticSceneOrProp =
                    assetPath.StartsWith(ScenesModelsRoot, StringComparison.OrdinalIgnoreCase) ||
                    assetPath.StartsWith(PropsModelsRoot, StringComparison.OrdinalIgnoreCase) ||
                    isTripoHero;

                if (isStaticSceneOrProp)
                {
                    // V4 angle-adaptive normals: 60deg smooth organic turned wood/rush chair; 32deg crisp 90deg corners + smooth curved arches/hulls
                    importer.importNormals = ModelImporterNormals.Calculate;
                    importer.normalSmoothingAngle = isRushChair ? 60f : 32f;
                    importer.generateSecondaryUV = true;
                    importer.secondaryUVHardAngle = 88f;
                    importer.secondaryUVPackMargin = 4f;
                    importer.secondaryUVAngleDistortion = 8f;
                    importer.secondaryUVAreaDistortion = 15f;
                }
                else
                {
                    importer.generateSecondaryUV = false;
                }
            }
        }

        private void OnPreprocessAnimation()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            bool isSharedMotion = assetPath.StartsWith(SharedMotionsRoot, StringComparison.OrdinalIgnoreCase);
            bool isDog = assetPath.EndsWith("Char_SalamanoDog.fbx", StringComparison.OrdinalIgnoreCase);
            if (!isSharedMotion && !isDog) return;

            if (!(assetImporter is ModelImporter importer)) return;

            // Always pull fresh defaultClipAnimations from the FBX so newly exported takes never get masked by stale .meta clip names
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.clipAnimations;
            }
            if (clips == null || clips.Length == 0) return;

            string fileStem = Path.GetFileNameWithoutExtension(assetPath);
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                string lower = (fileStem + "_" + clip.name).ToLowerInvariant();
                if (isDog)
                {
                    // Both Dog_Idle_Breathe and Dog_Walk_Slow loop cleanly on Generic rig
                    clip.loopTime = true;
                    clip.loopPose = false;
                }
                else
                {
                    bool isOneShot = lower.Contains("collapse") || lower.Contains("fall")
                        || lower.Contains("recoil") || lower.Contains("stagger");
                    clip.loopTime = !isOneShot;
                    clip.loopPose = !isOneShot;
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootPositionXZ = true;
                    clip.keepOriginalOrientation = true;
                    clip.keepOriginalPositionY = true;
                    clip.keepOriginalPositionXZ = true;
                }
                clips[i] = clip;
            }
            importer.clipAnimations = clips;
        }

        private Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            if (string.IsNullOrEmpty(assetPath) ||
                !assetPath.StartsWith(ModelsRoot, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (material == null) return null;

            string canonicalName = NormalizeSlotName(material.name);
            if (!CanonicalSlotNames.Contains(canonicalName))
            {
                if (assetPath.StartsWith(TripoHeroRoot, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogError($"[OutstanderModelImporter] Non-canonical material slot '{material.name}' on TripoHero asset '{assetPath}'.");
                }
                return null;
            }

            // Read-only lookup inside AssetPostprocessor (Unity 6 forbids AssetDatabase.CreateAsset during import).
            // Pre-generated canonical materials are bound automatically; OutstanderSceneBuilder also calls ApplyCanonicalMaterials.
            string path = $"{CanonicalMaterialsDir}/{canonicalName}.mat";
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        /// <summary>
        /// Returns true when the raw or Blender-suffixed material name matches one of the 39 frozen canonical slots.
        /// </summary>
        public static bool IsCanonicalSlotName(string rawName)
        {
            string normalized = NormalizeSlotName(rawName);
            return !string.IsNullOrEmpty(normalized) && CanonicalSlotNames.Contains(normalized);
        }

        /// <summary>
        /// Strips Blender numeric duplicate suffixes (e.g. "Mat_MahoganyWood.001" -> "Mat_MahoganyWood").
        /// </summary>
        public static string NormalizeSlotName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return string.Empty;

            string cleaned = rawName.Trim();
            int dotIdx = cleaned.LastIndexOf('.');
            if (dotIdx > 0 && dotIdx < cleaned.Length - 1)
            {
                bool allDigits = true;
                for (int i = dotIdx + 1; i < cleaned.Length; i++)
                {
                    if (!char.IsDigit(cleaned[i]))
                    {
                        allDigits = false;
                        break;
                    }
                }
                if (allDigits)
                {
                    cleaned = cleaned.Substring(0, dotIdx);
                }
            }

            // Strip " (Instance)" suffix if present
            const string instSuffix = " (Instance)";
            if (cleaned.EndsWith(instSuffix, StringComparison.Ordinal))
            {
                cleaned = cleaned.Substring(0, cleaned.Length - instSuffix.Length);
            }

            return cleaned;
        }

        [MenuItem("Outstander/Ensure Canonical FBX Materials")]
        public static void EnsureAllCanonicalMaterialAssets()
        {
            EnsureCanonicalFolders();
            EnsureAllPainterlyTextures(forceRegenerate: true);
            foreach (string slot in CanonicalSlotNames)
            {
                GetOrCreatePersistedCanonicalMaterial(slot, forceRefresh: true);
                string fpPath = $"{CanonicalMaterialsDir}/{slot}_FP.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(fpPath) != null)
                {
                    GetOrCreateFirstPersonMaterial(slot, forceRefresh: true);
                }
            }
            EnsureVigilMosaicFloorMaterial();
            AssetDatabase.SaveAssets();
        }

        public static void EnsurePersistedMaterials()
        {
            EnsureAllCanonicalMaterialAssets();
        }

        /// <summary>
        /// Re-applies canonical URP materials to every Renderer on an instantiated Blender FBX hierarchy.
        /// </summary>
        public static void ApplyCanonicalMaterials(GameObject root, bool isFirstPerson = false)
        {
            if (root == null) return;
            EnsureCanonicalFolders();

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null) continue;

                Material[] mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string slot = NormalizeSlotName(mats[i].name);
                    if (!CanonicalSlotNames.Contains(slot)) continue;

                    Material canonical = isFirstPerson
                        ? GetOrCreateFirstPersonMaterial(slot)
                        : GetOrCreatePersistedCanonicalMaterial(slot);

                    if (canonical != null && mats[i] != canonical)
                    {
                        mats[i] = canonical;
                        changed = true;
                    }
                }

                if (changed)
                {
                    rend.sharedMaterials = mats;
                }
            }
        }

        public static Material GetOrCreatePersistedCanonicalMaterial(string slotName, bool forceRefresh = false)
        {
            string normalized = NormalizeSlotName(slotName);
            if (!CanonicalSlotNames.Contains(normalized))
            {
                return null;
            }

            EnsureCanonicalFolders();
            string path = $"{CanonicalMaterialsDir}/{normalized}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && !forceRefresh)
            {
                return existing;
            }

            Material built = Palette.CreateCanonicalMaterial(normalized);
            if (built == null) return existing;

            built.name = normalized;
            ApplyV4MaterialCalibration(built, normalized);
            if (existing != null)
            {
                EditorUtility.CopySerialized(built, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(built);
                return existing;
            }

            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        private static Material GetOrCreateFirstPersonMaterial(string slotName, bool forceRefresh = false)
        {
            string normalized = NormalizeSlotName(slotName);
            string fpName = $"{normalized}_FP";
            EnsureCanonicalFolders();
            string path = $"{CanonicalMaterialsDir}/{fpName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && !forceRefresh) return existing;

            Material built = Palette.CreateCanonicalMaterial(normalized);
            if (built == null) return existing;

            built.name = fpName;
            ApplyV4MaterialCalibration(built, normalized);
            // Clean monolithic sculptural first-person hands & revolver (zero black outline clutter)
            if (built.HasProperty("_OutlineWidth"))
            {
                built.SetFloat("_OutlineWidth", 0.0f);
            }
            if (built.HasProperty("_SkewFactor"))
            {
                built.SetFloat("_SkewFactor", 0.20f);
            }

            if (existing != null)
            {
                EditorUtility.CopySerialized(built, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(built);
                return existing;
            }

            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        private static void ApplyV4MaterialCalibration(Material mat, string slotName)
        {
            if (mat == null) return;

            bool isActor =
                string.Equals(slotName, "Mat_ActorCoolWhite", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(slotName, "Mat_ActorCoolSlate", StringComparison.OrdinalIgnoreCase);

            Palette.GetCalibratedPbrProperties(slotName, out float metallic, out float smoothness);
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }
            if (mat.HasProperty("_OcclusionStrength"))
            {
                mat.SetFloat("_OcclusionStrength", 1.0f);
            }
            if (mat.HasProperty("_FlatFacetWeight"))
            {
                mat.SetFloat("_FlatFacetWeight", 0.0f);
            }
            if (mat.HasProperty("_OutlineWidth"))
            {
                mat.SetFloat("_OutlineWidth", 0.0f);
            }
            if (mat.HasProperty("_CelSoftness"))
            {
                mat.SetFloat("_CelSoftness", isActor ? 0.12f : 0.085f);
            }
            if (mat.HasProperty("_MicroSpec"))
            {
                mat.SetFloat("_MicroSpec", GetCalibratedMicroSpec(slotName, isActor));
            }

            if (PainterlyMaterialMap.TryGetValue(slotName, out var texSpec) && mat.HasProperty("_BaseMap"))
            {
                Texture2D painterlyTex = EnsurePainterlyTextureAsset(texSpec.kind, forceRegenerate: false);
                if (painterlyTex != null)
                {
                    mat.SetTexture("_BaseMap", painterlyTex);
                    mat.SetTextureScale("_BaseMap", texSpec.tiling);
                    if (mat.HasProperty("_UseBaseMap"))
                    {
                        mat.SetFloat("_UseBaseMap", 1f);
                    }
                    mat.EnableKeyword("_USE_BASEMAP");
                }
            }
        }

        private static float GetCalibratedMicroSpec(string slotName, bool isActor)
        {
            if (isActor) return 0.06f;
            if (string.Equals(slotName, "Mat_BrassGold", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(slotName, "Mat_Gunmetal", StringComparison.OrdinalIgnoreCase))
            {
                return 0.45f;
            }
            if (string.Equals(slotName, "Mat_TurquoiseTile", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(slotName, "Mat_TurquoiseSea", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(slotName, "Mat_DeepOcean", StringComparison.OrdinalIgnoreCase))
            {
                return 0.28f;
            }
            return 0.10f;
        }

        public static void EnsureAllPainterlyTextures(bool forceRegenerate = false)
        {
            EnsurePainterlyTextureFolders();
            for (int i = 0; i < PainterlyTextureKinds.Length; i++)
            {
                EnsurePainterlyTextureAsset(PainterlyTextureKinds[i], forceRegenerate);
            }
        }

        public static Texture2D EnsurePainterlyTextureAsset(string kind, bool forceRegenerate = false)
        {
            EnsurePainterlyTextureFolders();
            string cleanKind = string.IsNullOrEmpty(kind) ? "plaster" : kind.Trim().ToLowerInvariant();
            string assetPath = $"{PainterlyTexturesDir}/Painterly_{cleanKind}.png";

            if (!forceRegenerate)
            {
                Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            Texture2D generated = Palette.CreatePainterlyTexture(cleanKind, 256);
            byte[] pngBytes = generated.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(generated);

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            string dir = Path.GetDirectoryName(diskPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(diskPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 4;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>
        /// Generates and persists a crisp Mediterranean turquoise-and-ochre geometric mosaic floor texture + URP Lit material
        /// matching concept_vigil_room_v2.
        /// </summary>
        public static Material EnsureVigilMosaicFloorMaterial()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), VigilMosaicTexPath);
            // Always regenerate calm turquoise-teal geometric tile texture so Palette updates propagate cleanly
            Texture2D generated = Palette.CreateVigilMosaicFloorTexture(512);
            byte[] pngBytes = generated.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(generated);

            string dir = Path.GetDirectoryName(diskPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(diskPath, pngBytes);
            AssetDatabase.ImportAsset(VigilMosaicTexPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(VigilMosaicTexPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 8;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(VigilMosaicTexPath);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(VigilMosaicMatPath);
            Shader facetedShader = Shader.Find("Outstander/FacetedLowPolyLit");
            if (facetedShader == null)
            {
                facetedShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (mat == null)
            {
                mat = new Material(facetedShader) { name = "Mat_VigilMosaicFloor" };
                ConfigureMosaicMaterial(mat, tex);
                AssetDatabase.CreateAsset(mat, VigilMosaicMatPath);
            }
            else
            {
                if (mat.shader != facetedShader) mat.shader = facetedShader;
                ConfigureMosaicMaterial(mat, tex);
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static void ConfigureMosaicMaterial(Material mat, Texture2D tex)
        {
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_UseBaseMap"))
            {
                mat.SetFloat("_UseBaseMap", 1f);
            }
            mat.EnableKeyword("_USE_BASEMAP");

            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", new Vector2(4.5f, 4.5f));
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", 0.0f);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.52f);
            }
            if (mat.HasProperty("_OcclusionStrength"))
            {
                mat.SetFloat("_OcclusionStrength", 1.0f);
            }
            if (mat.HasProperty("_ShadowTint"))
            {
                mat.SetColor("_ShadowTint", Palette.UltramarineShadow);
            }
            if (mat.HasProperty("_FlatFacetWeight"))
            {
                mat.SetFloat("_FlatFacetWeight", 0.0f);
            }
            if (mat.HasProperty("_CelSoftness"))
            {
                mat.SetFloat("_CelSoftness", 0.085f);
            }
            if (mat.HasProperty("_MicroSpec"))
            {
                mat.SetFloat("_MicroSpec", 0.28f);
            }
            if (mat.HasProperty("_OutlineWidth"))
            {
                mat.SetFloat("_OutlineWidth", 0.0f);
            }
            if (mat.HasProperty("_SkewFactor"))
            {
                mat.SetFloat("_SkewFactor", 1.0f);
            }
            if (mat.HasProperty("_AmbientStrength"))
            {
                mat.SetFloat("_AmbientStrength", 0.28f);
            }
            if (mat.HasProperty("_FacetContrast"))
            {
                mat.SetFloat("_FacetContrast", 0.12f);
            }
        }

        private static void EnsureCanonicalFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }
            if (!AssetDatabase.IsValidFolder(CanonicalMaterialsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Canonical");
            }
        }

        private static void EnsurePainterlyTextureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Textures"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Textures");
            }
            if (!AssetDatabase.IsValidFolder(PainterlyTexturesDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Textures", "Painterly");
            }
        }
    }
}
