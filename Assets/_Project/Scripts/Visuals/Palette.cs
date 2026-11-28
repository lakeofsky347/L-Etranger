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
        }

        public static Material GetFacetedWorldMaterial(
            string key,
            Color baseColor,
            Color? shadowTint = null,
            float skewFactor = 1f,
            float desatResistance = 0f,
            Color? emission = null,
            float outlineWidth = 0f,
            float vertigoPopBoost = 0f)
        {
            string emHex = emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "NONE";
            string cacheKey = $"W_{key}_{ColorUtility.ToHtmlStringRGBA(baseColor)}_{skewFactor:F2}_{desatResistance:F2}_{vertigoPopBoost:F2}_{outlineWidth:F4}_{emHex}";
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
                // World Faceted Lit (24) — Clean sculptural surfaces (outline = 0f, deep ultramarine shadows!)
                case "Mat_SaffronWall":
                    return BuildFreshFacetedWorldMaterial(slotName, SaffronWall, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.16f);
                case "Mat_CoralTerracotta":
                    return BuildFreshFacetedWorldMaterial(slotName, CoralTerracotta, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.16f);
                case "Mat_TerracottaDark":
                    return BuildFreshFacetedWorldMaterial(slotName, TerracottaDark, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.26f, facetContrast: 0.17f);
                case "Mat_WarmPlaster":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmPlaster, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.15f);
                case "Mat_WarmOchre":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmOchre, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.16f);
                case "Mat_CreamStone":
                    return BuildFreshFacetedWorldMaterial(slotName, CreamTile, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.26f, facetContrast: 0.15f);
                case "Mat_TurquoiseTile":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, UltramarineShadow, 1f, 0.18f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f);
                case "Mat_TurquoiseSea":
                    // Key important Mediterranean scene color: stays vivid & pops during beach climax!
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, DeepOceanBlue, 1f, 0.85f, 0f, ambientStrength: 0.32f, facetContrast: 0.18f, vertigoPopBoost: 0.95f);
                case "Mat_DeepOcean":
                    return BuildFreshFacetedWorldMaterial(slotName, DeepOceanBlue, UltramarineShadow, 1f, 0.65f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f, vertigoPopBoost: 0.55f);
                case "Mat_CobaltShutter":
                    // Key Mediterranean architectural accent
                    return BuildFreshFacetedWorldMaterial(slotName, CobaltShutter, UltramarineShadow, 1f, 0.78f, 0f, ambientStrength: 0.26f, facetContrast: 0.18f, vertigoPopBoost: 0.75f);
                case "Mat_TurquoiseShutter":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseShutter, DeepOceanBlue, 1f, 0.75f, 0f, ambientStrength: 0.26f, facetContrast: 0.18f, vertigoPopBoost: 0.70f);
                case "Mat_MahoganyWood":
                    // Courtroom defendant dock, podium & marionette paddles keep warm presence under spotlights
                    return BuildFreshFacetedWorldMaterial(slotName, MahoganyWood, UltramarineShadow, 1f, 0.42f, 0f, ambientStrength: 0.26f, facetContrast: 0.19f, vertigoPopBoost: 0.35f);
                case "Mat_AmberCoffin":
                    // Key Vigil centerpiece: amber coffin stays warmly vivid as the vigil room drains during heatwave vertigo!
                    return BuildFreshFacetedWorldMaterial(slotName, AmberCoffin, UltramarineShadow, 1f, 0.88f, 0f, ambientStrength: 0.26f, facetContrast: 0.20f, vertigoPopBoost: 1.05f);
                case "Mat_BrassGold":
                    return BuildFreshFacetedWorldMaterial(slotName, BrassGold, UltramarineShadow, 0.85f, 0.82f, 0f, ambientStrength: 0.30f, facetContrast: 0.18f, vertigoPopBoost: 0.85f);
                case "Mat_WroughtIron":
                    return BuildFreshFacetedWorldMaterial(slotName, ScorchedTar, UltramarineShadow, 0.35f, 0.20f, 0f, ambientStrength: 0.22f, facetContrast: 0.14f);
                case "Mat_PalmEmerald":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmEmerald, UltramarineShadow, 0.9f, 0.35f, 0f, ambientStrength: 0.28f, facetContrast: 0.18f, vertigoPopBoost: 0.25f);
                case "Mat_PalmTrunk":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmTrunkBrown, UltramarineShadow, 0.9f, 0f, 0f, ambientStrength: 0.26f, facetContrast: 0.18f);
                case "Mat_SunGoldSand":
                    return BuildFreshFacetedWorldMaterial(slotName, BeachSandBlaze, UltramarineShadow, 1f, 0.12f, 0f, ambientStrength: 0.30f, facetContrast: 0.16f);
                case "Mat_PrisonStone":
                    return BuildFreshFacetedWorldMaterial(slotName, PrisonStone, CellNightBlue, 1f, 0f, 0f, ambientStrength: 0.30f, facetContrast: 0.18f);
                case "Mat_PrisonFloor":
                    return BuildFreshFacetedWorldMaterial(slotName, UltramarineShadow, CellNightBlue, 1f, 0f, 0f, ambientStrength: 0.28f, facetContrast: 0.14f);
                case "Mat_Gunmetal":
                    return BuildFreshFacetedWorldMaterial(slotName, GunmetalDark, UltramarineShadow, 0.25f, 0.65f, 0f, ambientStrength: 0.26f, facetContrast: 0.20f);
                case "Mat_RevolverGrip":
                    return BuildFreshFacetedWorldMaterial(slotName, RevolverGripWood, UltramarineShadow, 0.25f, 0.65f, 0f, ambientStrength: 0.26f, facetContrast: 0.18f);
                case "Mat_ActorCoolWhite":
                    // Sculptural cool alabaster characters: clean broad facets, zero noisy outline!
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolWhite, ActorCoolSlate, 0.40f, 0.78f, 0f, ambientStrength: 0.20f, facetContrast: 0.22f);
                case "Mat_ActorCoolSlate":
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolSlateBase, ActorCoolSlateShadow, 0.40f, 0.78f, 0f, ambientStrength: 0.20f, facetContrast: 0.20f);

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

        private static Material BuildFreshFacetedWorldMaterial(
            string matName,
            Color baseColor,
            Color shadowTint,
            float skewFactor,
            float desatResistance,
            float outlineWidth,
            float ambientStrength = 0.28f,
            float facetContrast = 0.16f,
            float vertigoPopBoost = 0f)
        {
            Shader shader = Shader.Find("Outstander/FacetedLowPolyLit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            var mat = new Material(shader) { name = matName };
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_SkewFactor")) mat.SetFloat("_SkewFactor", skewFactor);
            if (mat.HasProperty("_DesatResistance")) mat.SetFloat("_DesatResistance", desatResistance);
            if (mat.HasProperty("_VertigoPopBoost")) mat.SetFloat("_VertigoPopBoost", vertigoPopBoost);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineUltramarine);
            if (mat.HasProperty("_AmbientStrength")) mat.SetFloat("_AmbientStrength", ambientStrength);
            if (mat.HasProperty("_FacetContrast")) mat.SetFloat("_FacetContrast", facetContrast);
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
        /// Calm, refined Mediterranean turquoise-teal & slate geometric ceramic floor tiles
        /// matching concept_vigil_room_v2 and ref_scenes_vigil_algiers (clean, never noisy!).
        /// </summary>
        public static Texture2D CreateVigilMosaicFloorTexture(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "VigilMosaicFloor",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color grout = Hex("#184C66");
            Color turqMid = Hex("#2B8EA2");
            Color turqLight = Hex("#4DAFC0");
            Color turqSoft = Hex("#72C2CE");
            Color slateTeal = Hex("#1F6B82");

            var pixels = new Color[size * size];
            int tilesPerSide = 2;
            float tileSize = size / (float)tilesPerSide;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int tx = Mathf.FloorToInt(x / tileSize);
                    int ty = Mathf.FloorToInt(y / tileSize);
                    float u = (x % tileSize) / tileSize;
                    float v = (y % tileSize) / tileSize;
                    float cx = Mathf.Abs(u - 0.5f) * 2f;
                    float cy = Mathf.Abs(v - 0.5f) * 2f;
                    float manhattan = cx + cy;
                    float maxAxis = Mathf.Max(cx, cy);
                    bool alt = ((tx + ty) & 1) == 0;

                    Color col = alt ? turqMid : turqLight;

                    if (maxAxis > 0.96f)
                    {
                        col = grout;
                    }
                    else if (manhattan > 1.38f)
                    {
                        col = slateTeal;
                    }
                    else if (Mathf.Abs(manhattan - 0.78f) < 0.03f)
                    {
                        col = grout;
                    }
                    else if (manhattan < 0.78f)
                    {
                        col = alt ? turqSoft : turqMid;
                    }

                    float grain = (Mathf.Sin(x * 0.21f + y * 0.13f) * Mathf.Cos(y * 0.19f - x * 0.11f)) * 0.014f;
                    col.r = Mathf.Clamp01(col.r + grain);
                    col.g = Mathf.Clamp01(col.g + grain);
                    col.b = Mathf.Clamp01(col.b + grain);
                    col.a = 1f;

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }
    }
}
