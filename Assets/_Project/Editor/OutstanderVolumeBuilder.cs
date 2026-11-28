using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Outstander.EditorTools
{
    public static class OutstanderVolumeBuilder
    {
        public const string GlobalVolumeProfilePath = "Assets/_Project/Settings/GlobalVolumeProfile.asset";

        [MenuItem("Outstander/Rebuild Global Volume Profile")]
        private static void RebuildGlobalVolumeProfileMenu()
        {
            EnsureGlobalVolumeProfile();
        }

        public static VolumeProfile EnsureGlobalVolumeProfile()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                AssetDatabase.CreateFolder("Assets", "_Project");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Settings"))
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GlobalVolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "GlobalVolumeProfile";
                AssetDatabase.CreateAsset(profile, GlobalVolumeProfilePath);
            }
            else
            {
                // Remove all existing sub-assets (including any orphaned VolumeComponents) so rebuild is 100% clean.
                Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(GlobalVolumeProfilePath);
                for (int i = 0; i < allAssets.Length; i++)
                {
                    Object sub = allAssets[i];
                    if (sub != null && sub != profile)
                    {
                        Object.DestroyImmediate(sub, true);
                    }
                }
            }

            if (profile.components == null)
            {
                profile.components = new System.Collections.Generic.List<VolumeComponent>();
            }
            else
            {
                profile.components.Clear();
            }

            // 1. Tonemapping (Neutral preserves Fauvist Mediterranean chroma without ACES orange-crush)
            var tonemapping = AddPersistedComponent<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            // 2. Bloom (restraint at rest; SignatureAccentHDR & vertigo climaxes glow cleanly)
            var bloom = AddPersistedComponent<Bloom>(profile);
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.62f);

            // 3. ColorAdjustments (subtle sculptural pop at rest; driven cool/desaturated by VertigoDistortionDirector)
            var colorAdjustments = AddPersistedComponent<ColorAdjustments>(profile);
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(6f);
            colorAdjustments.postExposure.Override(0f);
            colorAdjustments.colorFilter.Override(Color.white);

            // 4. Vignette (deep ultramarine-midnight framing #0D1633)
            var vignette = AddPersistedComponent<Vignette>(profile);
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.42f);
            ColorUtility.TryParseHtmlString("#0D1633", out Color vignetteColor);
            vignette.color.Override(vignetteColor);

            // 5. LensDistortion (zero at rest; restrained -0.14 / 0.97 scale at peak vertigo)
            var lensDistortion = AddPersistedComponent<LensDistortion>(profile);
            lensDistortion.intensity.Override(0f);
            lensDistortion.scale.Override(1f);

            // 6. ChromaticAberration (zero at rest; restrained 0.22 at peak vertigo)
            var chromaticAberration = AddPersistedComponent<ChromaticAberration>(profile);
            chromaticAberration.intensity.Override(0f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[OutstanderVolumeBuilder] Rebuilt {GlobalVolumeProfilePath} with {profile.components.Count} persisted VolumeComponents.");
            return profile;
        }

        private static T AddPersistedComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp = ScriptableObject.CreateInstance<T>();
            comp.name = typeof(T).Name;
            comp.active = true;
            comp.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(comp, profile);
            profile.components.Add(comp);
            EditorUtility.SetDirty(comp);
            return comp;
        }
    }
}
