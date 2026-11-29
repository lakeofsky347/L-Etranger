using System.Collections.Generic;
using UnityEngine;

namespace Outstander.Visuals
{
    /// <summary>
    /// Single source of truth for the Vibrant Faceted Low-Poly Mediterranean Art Bible
    /// aligned strictly to the earliest approved concept art:
    /// - Normal scenes: High-saturation sunlit Mediterranean facets × Deep Ultramarine Blue (#10308C) hard shadows, clean sculptural planes (zero noisy outlines).
    /// - Emotional climaxes: Architecture fades & darkens while character signature accents AND key important scene accents pop even more vividly!
    /// </summary>
    public static class Palette
    {
        // High-saturation Mediterranean world (matching earliest concept art & modular kits)
        public static readonly Color SunGold = Hex("#FFA51F");
        public static readonly Color BeachSandBlaze = Hex("#FFB32B");
        public static readonly Color CoralTerracotta = Hex("#F05B32");
        public static readonly Color TerracottaDark = Hex("#B23224");
        public static readonly Color SaffronWall = Hex("#F9BE44");
        public static readonly Color WarmPlaster = Hex("#F8D894");
        public static readonly Color CreamTile = Hex("#FBF4E4");
        public static readonly Color WarmOchre = Hex("#EA9628");
        public static readonly Color TurquoiseSea = Hex("#00BBD6");
        public static readonly Color DeepOceanBlue = Hex("#0B4AA6");
        public static readonly Color CobaltSky = Hex("#0F62E0");
        public static readonly Color AzureHorizon = Hex("#6DD5FA");
        public static readonly Color BeachSkyTop = Hex("#FF7E0D");
        public static readonly Color BeachSkyHorizon = Hex("#FFD65C");
        public static readonly Color CobaltShutter = Hex("#154DE0");
        public static readonly Color TurquoiseShutter = Hex("#00BFA5");
        public static readonly Color PalmEmerald = Hex("#24BA52");
        public static readonly Color PalmTrunkBrown = Hex("#8C4B1F");
        public static readonly Color UltramarineShadow = Hex("#10308C");
        public static readonly Color CourtFloorUltramarine = Hex("#13328A");
        public static readonly Color OutlineUltramarine = Hex("#102870");
        public static readonly Color ScorchedTar = Hex("#1E2028");
        public static readonly Color MahoganyWood = Hex("#A65419");
        public static readonly Color AmberCoffin = Hex("#EB8A1C");
        public static readonly Color BrassGold = Hex("#EAB832");
        public static readonly Color SunShaftGold = Hex("#FFE078");
        public static readonly Color CellNightBlue = Hex("#0D1C42");
        public static readonly Color PrisonStone = Hex("#273E6E");
        public static readonly Color PrisonIron = Hex("#161D2C");
        public static readonly Color GunmetalDark = Hex("#2B3548");
        public static readonly Color RevolverGripWood = Hex("#6B3818");

        // Faceted cool grey-white sculptural characters (clean alabaster lit planes vs cool slate-blue shadow planes)
        public static readonly Color ActorCoolWhite = Hex("#DCE4EE");
        public static readonly Color ActorCoolSlate = Hex("#6D82A8");
        public static readonly Color ActorCoolSlateBase = Hex("#8D9EB8");
        public static readonly Color ActorCoolSlateShadow = Hex("#485B82");

        // Strictly distinct character signature accents (HDR-isolated, blaze vividly during vertigo)
        public static readonly Color NursePureRed = Hex("#E60012");       // Pure true red horizontal facial bandage
        public static readonly Color ProsecutorScarlet = Hex("#9E0B0F");  // Deep blood-scarlet judicial sash
        public static readonly Color MarieStripeOrange = Hex("#F57A1A");  // Warm tangerine dress stripe
        public static readonly Color MarieStripeCrimson = Hex("#D92328"); // Crimson dress stripe
        public static readonly Color RaymondTieCobalt = Hex("#1D56E8");   // Cobalt tie
        public static readonly Color RaymondWrapMagenta = Hex("#D11760"); // Right-hand magenta wrap
        public static readonly Color AccentCanary = Hex("#F5D316");       // Salamano leash/collar, Robot Woman bowler hat, Caretaker cup
        public static readonly Color BladeFlareWhite = Hex("#FFFDF5");    // Knife glint, coffin bolts, cigarette ember
        public static readonly Color PuppetStringSilver = Hex("#E8F0FA"); // Marionette strings

        // UI Palette
        public static readonly Color CinemaBlack = Hex("#0D101A");
        public static readonly Color CinemaInk = Hex("#F4EFE6");
        public static readonly Color CinemaMutedInk = Hex("#A9B3C4");
        public static readonly Color CalendarPaper = Hex("#17213B");

        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> PainterlyTextureCache = new Dictionary<string, Texture2D>();

        private static readonly int GlobalDesatId = Shader.PropertyToID("_GlobalWorldDesaturation");
        private static readonly int GlobalSkewId = Shader.PropertyToID("_GlobalSpatialSkew");
        private static readonly int GlobalVertigoId = Shader.PropertyToID("_GlobalVertigoHighlight");

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        public static void SetGlobalVertigoState(float desaturation, Vector3 spatialSkew, float signatureHighlight)
        {
            Shader.SetGlobalFloat(GlobalDesatId, Mathf.Clamp01(desaturation));
            Shader.SetGlobalVector(GlobalSkewId, new Vector4(spatialSkew.x, spatialSkew.y, spatialSkew.z, 0f));
            Shader.SetGlobalFloat(GlobalVertigoId, Mathf.Clamp01(signatureHighlight));
        }

        public static void ResetGlobalVisualState()
        {
            SetGlobalVertigoState(0f, Vector3.zero, 0f);
        }

        public static void ClearCaches()
        {
            MaterialCache.Clear();
            PainterlyTextureCache.Clear();
        }

        public static Material GetFacetedWorldMaterial(
            string key,
            Color baseColor,
            Color? shadowTint = null,
            float skewFactor = 1f,
            float desatResistance = 0f,
            Color? emission = null,
            float outlineWidth = 0f,
            float vertigoPopBoost = 0f,
            float metallic = 0f,
            float smoothness = 0.22f)
        {
            string emHex = emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "NONE";
            string cacheKey = $"W_{key}_{ColorUtility.ToHtmlStringRGBA(baseColor)}_{skewFactor:F2}_{desatResistance:F2}_{vertigoPopBoost:F2}_{outlineWidth:F4}_{metallic:F2}_{smoothness:F2}_{emHex}";
            if (MaterialCache.TryGetValue(cacheKey, out Material mat) && mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Outstander/FacetedLowPolyLit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            mat = new Material(shader) { name = $"Mat_{key}" };
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            if (mat.HasProperty("_OcclusionStrength"))
                mat.SetFloat("_OcclusionStrength", 1.0f);
            if (mat.HasProperty("_ShadowTint"))
                mat.SetColor("_ShadowTint", shadowTint ?? UltramarineShadow);
            if (mat.HasProperty("_SkewFactor"))
                mat.SetFloat("_SkewFactor", skewFactor);
            if (mat.HasProperty("_DesatResistance"))
                mat.SetFloat("_DesatResistance", desatResistance);
            if (mat.HasProperty("_VertigoPopBoost"))
                mat.SetFloat("_VertigoPopBoost", vertigoPopBoost);
            if (mat.HasProperty("_OutlineWidth"))
                mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor"))
                mat.SetColor("_OutlineColor", OutlineUltramarine);
            if (mat.HasProperty("_FlatFacetWeight"))
                mat.SetFloat("_FlatFacetWeight", 0f);
            if (mat.HasProperty("_CelSoftness"))
                mat.SetFloat("_CelSoftness", 0.085f);
            if (mat.HasProperty("_MicroSpec"))
                mat.SetFloat("_MicroSpec", 0.10f);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission.Value);

            MaterialCache[cacheKey] = mat;
            return mat;
        }

        public static Material GetActorBodyMaterial()
        {
            return GetFacetedWorldMaterial(
                "ActorCoolGrey",
                ActorCoolWhite,
                ActorCoolSlate,
                skewFactor: 0.40f,
                desatResistance: 0.78f,
                outlineWidth: 0f,
                vertigoPopBoost: 0f);
        }

        public static Material GetActorSlateAccentMaterial()
        {
            return GetFacetedWorldMaterial(
                "ActorCoolSlate",
                ActorCoolSlateBase,
                ActorCoolSlateShadow,
                skewFactor: 0.40f,
                desatResistance: 0.78f,
                outlineWidth: 0f,
                vertigoPopBoost: 0f);
        }

        public static Material GetSignatureAccentMaterial(string key, Color vividColor, float hdrBoost = 1.28f)
        {
            string cacheKey = $"A_{key}_{ColorUtility.ToHtmlStringRGBA(vividColor)}_{hdrBoost:F2}";
            if (MaterialCache.TryGetValue(cacheKey, out Material mat) && mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Outstander/SignatureAccentHDR");
            if (shader == null)
            {
                shader = Shader.Find("Outstander/FacetedLowPolyLit");
            }

            mat = new Material(shader) { name = $"Mat_Accent_{key}" };
            mat.SetColor("_BaseColor", vividColor);
            if (mat.HasProperty("_ShadowTint"))
                mat.SetColor("_ShadowTint", vividColor * 0.56f);
            if (mat.HasProperty("_HDRBoost"))
                mat.SetFloat("_HDRBoost", hdrBoost);
            if (mat.HasProperty("_OutlineWidth"))
                mat.SetFloat("_OutlineWidth", 0f);
            if (mat.HasProperty("_OutlineColor"))
                mat.SetColor("_OutlineColor", OutlineUltramarine);

            MaterialCache[cacheKey] = mat;
            return mat;
        }

        public static Material CreateSkyMaterial(Color top, Color horizon, Color bottom, Color sun, float exposure = 1.15f, float starDensity = 0f, string matName = null)
        {
            Shader shader = Shader.Find("Outstander/VibrantGradientSky");
            if (shader == null) return null;

            string resolvedName = !string.IsNullOrEmpty(matName)
                ? matName
                : (starDensity > 0.01f ? "StarryNightSky" : "VibrantDaySky");
            Material mat = new Material(shader) { name = resolvedName };
            mat.SetColor("_TopColor", top);
            mat.SetColor("_HorizonColor", horizon);
            mat.SetColor("_BottomColor", bottom);
            mat.SetColor("_SunColor", sun);
            mat.SetFloat("_Exposure", exposure);
            if (mat.HasProperty("_StarDensity"))
                mat.SetFloat("_StarDensity", starDensity);
            return mat;
        }

        /// <summary>
        /// Creates a fresh URP FacetedLowPolyLit or SignatureAccentHDR material matching one of the 37 frozen Blender slot names.
        /// Key important scene accents (coffin amber, cobalt/turquoise shutters, turquoise sea, brass gold, mahogany wood)
        /// receive partial DesatResistance + VertigoPopBoost so they pop vividly alongside character signature colors
        /// while ordinary walls & floors drain away during intense emotional climaxes!
        /// </summary>
        public static Material CreateCanonicalMaterial(string slotName)
        {
            switch (slotName)
            {
                // World Faceted Lit (24) — V4 high-key clean sculptural surfaces (_FlatFacetWeight=0, _OutlineWidth=0, calibrated sheen)
                case "Mat_SaffronWall":
                    return BuildFreshFacetedWorldMaterial(slotName, SaffronWall, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.14f, microSpec: 0.10f);
                case "Mat_CoralTerracotta":
                    return BuildFreshFacetedWorldMaterial(slotName, CoralTerracotta, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f, microSpec: 0.10f);
                case "Mat_TerracottaDark":
                    return BuildFreshFacetedWorldMaterial(slotName, TerracottaDark, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.26f, facetContrast: 0.15f, microSpec: 0.10f);
                case "Mat_WarmPlaster":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmPlaster, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.13f, microSpec: 0.10f);
                case "Mat_WarmOchre":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmOchre, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f, microSpec: 0.10f);
                case "Mat_CreamStone":
                    return BuildFreshFacetedWorldMaterial(slotName, CreamTile, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.13f, microSpec: 0.10f);
                case "Mat_TurquoiseTile":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, UltramarineShadow, 1f, 0.18f, 0f, ambientStrength: 0.28f, facetContrast: 0.12f, microSpec: 0.28f);
                case "Mat_TurquoiseSea":
                    // Key important Mediterranean scene color: stays vivid & pops during beach climax!
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, DeepOceanBlue, 1f, 0.85f, 0f, ambientStrength: 0.32f, facetContrast: 0.14f, vertigoPopBoost: 0.95f, microSpec: 0.28f);
                case "Mat_DeepOcean":
                    return BuildFreshFacetedWorldMaterial(slotName, DeepOceanBlue, UltramarineShadow, 1f, 0.65f, 0f, ambientStrength: 0.28f, facetContrast: 0.12f, vertigoPopBoost: 0.55f, microSpec: 0.28f);
                case "Mat_CobaltShutter":
                    // Key Mediterranean architectural accent
                    return BuildFreshFacetedWorldMaterial(slotName, CobaltShutter, UltramarineShadow, 1f, 0.78f, 0f, ambientStrength: 0.26f, facetContrast: 0.15f, vertigoPopBoost: 0.75f, microSpec: 0.12f);
                case "Mat_TurquoiseShutter":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseShutter, DeepOceanBlue, 1f, 0.75f, 0f, ambientStrength: 0.26f, facetContrast: 0.15f, vertigoPopBoost: 0.70f, microSpec: 0.12f);
                case "Mat_MahoganyWood":
                    // Courtroom defendant dock, podium & furniture keep warm presence under spotlights
                    return BuildFreshFacetedWorldMaterial(slotName, MahoganyWood, UltramarineShadow, 1f, 0.42f, 0f, ambientStrength: 0.26f, facetContrast: 0.16f, vertigoPopBoost: 0.35f, microSpec: 0.10f);
                case "Mat_AmberCoffin":
                    // Key Vigil centerpiece: amber coffin stays warmly vivid as the vigil room drains during heatwave vertigo!
                    return BuildFreshFacetedWorldMaterial(slotName, AmberCoffin, UltramarineShadow, 1f, 0.88f, 0f, ambientStrength: 0.26f, facetContrast: 0.16f, vertigoPopBoost: 1.05f, microSpec: 0.12f);
                case "Mat_BrassGold":
                    return BuildFreshFacetedWorldMaterial(slotName, BrassGold, UltramarineShadow, 0.85f, 0.82f, 0f, ambientStrength: 0.30f, facetContrast: 0.16f, vertigoPopBoost: 0.85f, microSpec: 0.45f);
                case "Mat_WroughtIron":
                    return BuildFreshFacetedWorldMaterial(slotName, ScorchedTar, UltramarineShadow, 0.35f, 0.20f, 0f, ambientStrength: 0.22f, facetContrast: 0.12f, microSpec: 0.22f);
                case "Mat_PalmEmerald":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmEmerald, UltramarineShadow, 0.9f, 0.35f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f, vertigoPopBoost: 0.25f, microSpec: 0.08f);
                case "Mat_PalmTrunk":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmTrunkBrown, UltramarineShadow, 0.9f, 0f, 0f, ambientStrength: 0.26f, facetContrast: 0.14f, microSpec: 0.08f);
                case "Mat_SunGoldSand":
                    return BuildFreshFacetedWorldMaterial(slotName, BeachSandBlaze, UltramarineShadow, 1f, 0.12f, 0f, ambientStrength: 0.30f, facetContrast: 0.12f, microSpec: 0.10f);
                case "Mat_PrisonStone":
                    return BuildFreshFacetedWorldMaterial(slotName, PrisonStone, CellNightBlue, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.14f, microSpec: 0.10f);
                case "Mat_PrisonFloor":
                    return BuildFreshFacetedWorldMaterial(slotName, UltramarineShadow, CellNightBlue, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.12f, microSpec: 0.10f);
                case "Mat_Gunmetal":
                    return BuildFreshFacetedWorldMaterial(slotName, GunmetalDark, UltramarineShadow, 0.25f, 0.65f, 0f, ambientStrength: 0.26f, facetContrast: 0.16f, microSpec: 0.45f);
                case "Mat_RevolverGrip":
                    return BuildFreshFacetedWorldMaterial(slotName, RevolverGripWood, UltramarineShadow, 0.25f, 0.65f, 0f, ambientStrength: 0.26f, facetContrast: 0.14f, microSpec: 0.10f);
                case "Mat_ActorCoolWhite":
                    // Silky-smooth museum alabaster plaster actors (zero triangle speckles!)
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolWhite, ActorCoolSlate, 0.40f, 0.78f, 0f, ambientStrength: 0.22f, facetContrast: 0.10f, celSoftness: 0.12f, microSpec: 0.06f);
                case "Mat_ActorCoolSlate":
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolSlateBase, ActorCoolSlateShadow, 0.40f, 0.78f, 0f, ambientStrength: 0.22f, facetContrast: 0.10f, celSoftness: 0.12f, microSpec: 0.06f);

                // Vivid HDR Signature Accents (13) — Zero black outlines, pure vivid color that blazes in vertigo!
                case "Accent_BladeWhite":
                    return BuildFreshSignatureAccentMaterial(slotName, BladeFlareWhite, 1.55f, 0f, skewFactor: 0.40f);
                case "Accent_SunGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunGold, 1.48f, 0f, skewFactor: 1.0f);
                case "Accent_TramRed":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeCrimson, 1.22f, 0f, skewFactor: 1.0f);
                case "Accent_TramGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunGold, 1.22f, 0f, skewFactor: 1.0f);
                case "Accent_Canary":
                    return BuildFreshSignatureAccentMaterial(slotName, AccentCanary, 1.38f, 0f, skewFactor: 0.40f);
                case "Accent_NurseRed":
                    return BuildFreshSignatureAccentMaterial(slotName, NursePureRed, 1.44f, 0f, skewFactor: 0.40f);
                case "Accent_ProsecutorScarlet":
                    return BuildFreshSignatureAccentMaterial(slotName, ProsecutorScarlet, 1.44f, 0f, skewFactor: 0.40f);
                case "Accent_MarieOrange":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeOrange, 1.26f, 0f, skewFactor: 0.40f);
                case "Accent_MarieCrimson":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeCrimson, 1.28f, 0f, skewFactor: 0.40f);
                case "Accent_RaymondCobalt":
                    return BuildFreshSignatureAccentMaterial(slotName, RaymondTieCobalt, 1.34f, 0f, skewFactor: 0.40f);
                case "Accent_RaymondMagenta":
                    return BuildFreshSignatureAccentMaterial(slotName, RaymondWrapMagenta, 1.40f, 0f, skewFactor: 0.40f);
                case "Accent_SunShaftGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunShaftGold, 1.32f, 0f, skewFactor: 1.0f);
                case "Accent_WindowGlow":
                    return BuildFreshSignatureAccentMaterial(slotName, SunShaftGold, 1.48f, 0f, skewFactor: 1.0f);
                case "Accent_BossTerracotta":
                    // The patron's terracotta tie on a plaster-white figure.
                    return BuildFreshSignatureAccentMaterial(slotName, CoralTerracotta, 1.30f, 0f, skewFactor: 0.40f);
                case "Accent_MusaCyan":
                    // Musa's turquoise sash on a plaster-white figure.
                    return BuildFreshSignatureAccentMaterial(slotName, TurquoiseSea, 1.32f, 0f, skewFactor: 0.40f);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Single source of truth for URP 17.5 PBR metallic &amp; smoothness calibration across all canonical slots.
        /// </summary>
        public static void GetCalibratedPbrProperties(string slotName, out float metallic, out float smoothness)
        {
            if (string.IsNullOrEmpty(slotName))
            {
                metallic = 0.0f;
                smoothness = 0.22f;
                return;
            }

            switch (slotName)
            {
                case "Mat_BrassGold":
                    metallic = 0.88f;
                    smoothness = 0.72f;
                    return;
                case "Mat_Gunmetal":
                case "Mat_WroughtIron":
                    metallic = 0.78f;
                    smoothness = 0.46f;
                    return;
                case "Mat_DeepOcean":
                case "Mat_TurquoiseSea":
                    metallic = 0.12f;
                    smoothness = 0.84f;
                    return;
                case "Mat_TurquoiseTile":
                case "Mat_VigilMosaicFloor":
                    metallic = 0.0f;
                    smoothness = 0.52f;
                    return;
                case "Mat_MahoganyWood":
                case "Mat_AmberCoffin":
                case "Mat_RevolverGrip":
                    metallic = 0.0f;
                    smoothness = 0.40f;
                    return;
                case "Mat_ActorCoolWhite":
                case "Mat_ActorCoolSlate":
                    metallic = 0.0f;
                    smoothness = 0.22f;
                    return;
                case "Mat_CobaltShutter":
                case "Mat_TurquoiseShutter":
                    metallic = 0.0f;
                    smoothness = 0.24f;
                    return;
                case "Mat_PalmEmerald":
                case "Mat_PalmTrunk":
                    metallic = 0.0f;
                    smoothness = 0.26f;
                    return;
                case "Mat_WarmPlaster":
                case "Mat_SaffronWall":
                case "Mat_CoralTerracotta":
                case "Mat_TerracottaDark":
                case "Mat_WarmOchre":
                case "Mat_CreamStone":
                case "Mat_SunGoldSand":
                case "Mat_PrisonStone":
                case "Mat_PrisonFloor":
                    metallic = 0.0f;
                    smoothness = 0.14f;
                    return;
                default:
                    metallic = 0.0f;
                    smoothness = 0.22f;
                    return;
            }
        }

        private static Material BuildFreshFacetedWorldMaterial(
            string matName,
            Color baseColor,
            Color shadowTint,
            float skewFactor,
            float desatResistance,
            float outlineWidth,
            float ambientStrength = 0.28f,
            float facetContrast = 0.16f,
            float vertigoPopBoost = 0f,
            float celSoftness = 0.085f,
            float microSpec = 0.10f)
        {
            Shader shader = Shader.Find("Outstander/FacetedLowPolyLit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            GetCalibratedPbrProperties(matName, out float metallic, out float smoothness);

            var mat = new Material(shader) { name = matName };
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 1.0f);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_SkewFactor")) mat.SetFloat("_SkewFactor", skewFactor);
            if (mat.HasProperty("_DesatResistance")) mat.SetFloat("_DesatResistance", desatResistance);
            if (mat.HasProperty("_VertigoPopBoost")) mat.SetFloat("_VertigoPopBoost", vertigoPopBoost);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineUltramarine);
            if (mat.HasProperty("_AmbientStrength")) mat.SetFloat("_AmbientStrength", ambientStrength);
            if (mat.HasProperty("_FacetContrast")) mat.SetFloat("_FacetContrast", facetContrast);
            if (mat.HasProperty("_FlatFacetWeight")) mat.SetFloat("_FlatFacetWeight", 0f);
            if (mat.HasProperty("_CelSoftness")) mat.SetFloat("_CelSoftness", celSoftness);
            if (mat.HasProperty("_MicroSpec")) mat.SetFloat("_MicroSpec", microSpec);
            return mat;
        }

        private static Material BuildFreshSignatureAccentMaterial(string matName, Color vividColor, float hdrBoost, float outlineWidth = 0f, float skewFactor = 0.40f)
        {
            Shader shader = Shader.Find("Outstander/SignatureAccentHDR");
            if (shader == null)
            {
                shader = Shader.Find("Outstander/FacetedLowPolyLit");
            }

            var mat = new Material(shader) { name = matName };
            mat.SetColor("_BaseColor", vividColor);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", vividColor * 0.56f);
            if (mat.HasProperty("_HDRBoost")) mat.SetFloat("_HDRBoost", hdrBoost);
            if (mat.HasProperty("_SkewFactor")) mat.SetFloat("_SkewFactor", skewFactor);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineUltramarine);
            return mat;
        }

        public static Material CreateVolumetricSunbeamMaterial(string key, Color beamColor, float intensity = 1.0f, float edgePower = 1.85f)
        {
            Shader softShader = Shader.Find("Outstander/SoftVolumetricSunbeam");
            if (softShader != null)
            {
                var softMat = new Material(softShader) { name = $"Mat_Sunbeam_{key}" };
                softMat.SetColor("_Color", beamColor);
                if (softMat.HasProperty("_Intensity")) softMat.SetFloat("_Intensity", intensity);
                if (softMat.HasProperty("_EdgePower")) softMat.SetFloat("_EdgePower", edgePower);
                softMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return softMat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader) { name = $"Mat_Sunbeam_{key}" };
            mat.SetColor("_BaseColor", beamColor);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        /// <summary>
        /// Fine-scale delicate 1940s Mediterranean turquoise &amp; ivory-cream encaustic floor tiles
        /// (soft sage-turquoise #5AB8BD, warm ivory-cream #EDE5D0, thin gentle #3B8691 grout — zero heavy navy lines).
        /// </summary>
        public static Texture2D CreateVigilMosaicFloorTexture(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "VigilMosaicFloor",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color sageTurq = Hex("#5AB8BD");
            Color sageLight = Hex("#70C6CA");
            Color sageSoft = Hex("#4BA5AC");
            Color ivoryCream = Hex("#EDE5D0");
            Color ivoryBright = Hex("#F4EFE0");
            Color gentleGrout = Hex("#3B8691");

            var pixels = new Color[size * size];
            int tilesPerSide = 4;
            float tileSize = size / (float)tilesPerSide;

            for (int y = 0; y < size; y++)
            {
                float vf = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float uf = x / (float)size;
                    int tx = Mathf.FloorToInt(x / tileSize);
                    int ty = Mathf.FloorToInt(y / tileSize);
                    float u = (x % tileSize) / tileSize;
                    float v = (y % tileSize) / tileSize;

                    float cx = Mathf.Abs(u - 0.5f) * 2f; // 0..1
                    float cy = Mathf.Abs(v - 0.5f) * 2f; // 0..1
                    float manhattan = cx + cy;           // 0..2
                    float radial = Mathf.Sqrt(cx * cx + cy * cy);
                    float maxAxis = Mathf.Max(cx, cy);
                    bool alt = ((tx + ty) & 1) == 0;

                    // Base alternating delicate ivory-cream & sage-turquoise ground
                    Color col = alt ? ivoryCream : sageTurq;

                    // Subtle geometric 1940s colonial encaustic medallion & corner petals
                    if (manhattan < 0.70f)
                    {
                        col = alt ? sageTurq : ivoryCream;
                        if (radial < 0.24f)
                        {
                            col = alt ? ivoryBright : sageLight;
                        }
                    }
                    else if (manhattan > 1.38f)
                    {
                        col = alt ? sageSoft : ivoryBright;
                    }
                    else if (cx > 0.74f && cy > 0.74f)
                    {
                        col = alt ? sageLight : ivoryCream;
                    }

                    // Thin delicate hairline motif & tile grout (#3B8691 blended gently so it stays refined)
                    float motifLine = 1f - Mathf.Clamp01(Mathf.Abs(manhattan - 0.70f) / 0.028f);
                    float cornerLine = 1f - Mathf.Clamp01(Mathf.Abs(manhattan - 1.38f) / 0.024f);
                    float borderGrout = Mathf.Clamp01((maxAxis - 0.962f) / 0.038f);
                    float lineWeight = Mathf.Max(borderGrout * 0.72f, Mathf.Max(motifLine * 0.36f, cornerLine * 0.28f));
                    if (lineWeight > 0.001f)
                    {
                        col = Color.Lerp(col, gentleGrout, lineWeight);
                    }

                    // Subtle seamless ceramic glaze warmth (+/- 1.5%)
                    float glaze = (PeriodicNoise2D(uf, vf, 8, 8, 17) - 0.5f) * 0.026f;
                    col.r = Mathf.Clamp01(col.r + glaze);
                    col.g = Mathf.Clamp01(col.g + glaze * 0.92f);
                    col.b = Mathf.Clamp01(col.b + glaze * 0.85f);
                    col.a = 1f;

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Returns a cached, seamlessly tileable 256x256 high-key painterly micro-texture
        /// ("plaster", "terracotta", "wood", "stone", "sand") with gentle +/-4-6% tonal variation.
        /// </summary>
        public static Texture2D GetPainterlyTexture(string kind)
        {
            string normalized = NormalizePainterlyKind(kind);
            if (PainterlyTextureCache.TryGetValue(normalized, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = CreatePainterlyTexture(normalized, 256);
            PainterlyTextureCache[normalized] = tex;
            return tex;
        }

        /// <summary>
        /// Generates a fresh, seamlessly tileable low-contrast painterly surface map suitable for runtime or PNG persistence.
        /// Keeps average luminance near pure white (~0.96-0.98) so _BaseColor stays luminous and high-key.
        /// </summary>
        public static Texture2D CreatePainterlyTexture(string kind, int size = 256)
        {
            string normalized = NormalizePainterlyKind(kind);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = $"Painterly_{normalized}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[size * size];
            const float TwoPi = Mathf.PI * 2f;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float luma = 0.975f;
                    float warmShift = 0f;

                    switch (normalized)
                    {
                        case "plaster":
                        {
                            // Soft limewash / gouache broad trowel clouding (+/- 4.5% gentle tonal sway)
                            float broad = PeriodicNoise2D(u, v, 4, 4, 101);
                            float stroke = PeriodicNoise2D(u, v, 8, 12, 137);
                            float fine = PeriodicNoise2D(u, v, 16, 16, 179);
                            float brushWave = Mathf.Sin((u * 3f + v * 1f) * TwoPi + broad * 2.2f) * 0.5f + 0.5f;
                            float h = broad * 0.48f + stroke * 0.30f + fine * 0.12f + brushWave * 0.10f;
                            luma = Mathf.Lerp(0.942f, 1.000f, h);
                            warmShift = (broad - 0.5f) * 0.016f;
                            break;
                        }
                        case "terracotta":
                        {
                            // Sun-baked clay wash with very delicate roof-tile / kiln coursing (+/- 5.5%)
                            float broad = PeriodicNoise2D(u, v, 4, 4, 211);
                            float mottling = PeriodicNoise2D(u, v, 10, 10, 241);
                            float courseWave = Mathf.Sin(v * 6f * TwoPi + broad * 0.45f) * 0.5f + 0.5f;
                            float seam = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(v * 6f * Mathf.PI)), 10f);
                            float h = broad * 0.42f + mottling * 0.36f + courseWave * 0.22f;
                            luma = Mathf.Lerp(0.938f, 1.000f, h) - seam * 0.022f;
                            warmShift = (mottling - 0.45f) * 0.020f;
                            break;
                        }
                        case "wood":
                        {
                            // Refined architectural timber grain with subtle plank variation (+/- 6%)
                            float plankIdx = Mathf.Floor(u * 4f);
                            float plankLocalU = (u * 4f) - plankIdx;
                            float plankTone = (HashInt((int)plankIdx, 7, 307) - 0.5f) * 0.024f;
                            float warp = PeriodicNoise2D(u, v, 4, 2, 313) * 0.35f;
                            float grain = Mathf.Sin((u * 24f + warp * 3.5f) * TwoPi) * 0.5f + 0.5f;
                            float fiber = PeriodicNoise2D(u, v, 24, 4, 353);
                            float seamDist = Mathf.Min(plankLocalU, 1f - plankLocalU);
                            float plankSeam = 1f - Mathf.Clamp01(seamDist / 0.032f);
                            float h = grain * 0.45f + fiber * 0.55f;
                            luma = Mathf.Lerp(0.932f, 0.996f, h) + plankTone - plankSeam * 0.028f;
                            warmShift = (fiber - 0.5f) * 0.018f;
                            break;
                        }
                        case "stone":
                        {
                            // Clean Mediterranean limestone ashlar blocks with faint mortar & subtle mineral wash (+/- 5.5%)
                            int rows = 4;
                            int cols = 2;
                            float rowF = v * rows;
                            int rowIdx = Mathf.FloorToInt(rowF) % rows;
                            float rowLocal = rowF - Mathf.Floor(rowF);
                            float staggeredU = (u + ((rowIdx & 1) == 1 ? 0.25f : 0f)) % 1f;
                            float colF = staggeredU * cols;
                            int colIdx = Mathf.FloorToInt(colF) % cols;
                            float colLocal = colF - Mathf.Floor(colF);

                            float blockTint = (HashInt(colIdx, rowIdx, 409) - 0.5f) * 0.028f;
                            float mineral = PeriodicNoise2D(u, v, 6, 6, 433) * 0.65f + PeriodicNoise2D(u, v, 16, 16, 461) * 0.35f;
                            float edgeV = Mathf.Min(rowLocal, 1f - rowLocal);
                            float edgeU = Mathf.Min(colLocal, 1f - colLocal);
                            float mortar = Mathf.Max(
                                1f - Mathf.Clamp01(edgeV / 0.036f),
                                1f - Mathf.Clamp01(edgeU / 0.022f)
                            );
                            luma = Mathf.Lerp(0.944f, 0.996f, mineral) + blockTint - mortar * 0.024f;
                            warmShift = (mineral - 0.5f) * 0.014f;
                            break;
                        }
                        case "sand":
                        default:
                        {
                            // Delicate sunlit Mediterranean beach ripples & luminous fine grain (+/- 4.5%)
                            float dune = PeriodicNoise2D(u, v, 4, 4, 503);
                            float ripple = Mathf.Sin((u * 5f + v * 3f) * TwoPi + dune * 2.6f) * 0.5f + 0.5f;
                            float micro = PeriodicNoise2D(u, v, 32, 32, 541);
                            float h = ripple * 0.52f + dune * 0.28f + micro * 0.20f;
                            luma = Mathf.Lerp(0.946f, 1.000f, h);
                            warmShift = (ripple - 0.5f) * 0.015f;
                            break;
                        }
                    }

                    Color c = new Color(
                        Mathf.Clamp01(luma + warmShift),
                        Mathf.Clamp01(luma + warmShift * 0.35f),
                        Mathf.Clamp01(luma - warmShift * 0.65f),
                        1f);
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static string NormalizePainterlyKind(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return "plaster";
            string lower = kind.Trim().ToLowerInvariant();
            switch (lower)
            {
                case "plaster":
                case "terracotta":
                case "wood":
                case "stone":
                case "sand":
                    return lower;
                default:
                    return "plaster";
            }
        }

        private static float HashInt(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                n ^= (n >> 16);
                return (n & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float PeriodicNoise2D(float u, float v, int periodX, int periodY, int seed)
        {
            float gx = u * periodX;
            float gy = v * periodY;
            int x0 = Mathf.FloorToInt(gx);
            int y0 = Mathf.FloorToInt(gy);
            float fx = gx - x0;
            float fy = gy - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int ix0 = ((x0 % periodX) + periodX) % periodX;
            int iy0 = ((y0 % periodY) + periodY) % periodY;
            int ix1 = (ix0 + 1) % periodX;
            int iy1 = (iy0 + 1) % periodY;

            float n00 = HashInt(ix0, iy0, seed);
            float n10 = HashInt(ix1, iy0, seed);
            float n01 = HashInt(ix0, iy1, seed);
            float n11 = HashInt(ix1, iy1, seed);

            return Mathf.Lerp(Mathf.Lerp(n00, n10, sx), Mathf.Lerp(n01, n11, sx), sy);
        }
    }
}
