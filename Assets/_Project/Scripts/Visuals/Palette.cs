using System.Collections.Generic;
using UnityEngine;

namespace Outstander.Visuals
{
    /// <summary>
    /// Single source of truth for the V3 Vibrant Faceted Low-Poly Mediterranean Art Bible.
    /// World environments stay high-saturation; characters stay cool grey-white with one vivid signature accent.
    /// </summary>
    public static class Palette
    {
        // High-saturation Mediterranean world
        public static readonly Color SunGold = Hex("#FFA726");
        public static readonly Color CoralTerracotta = Hex("#EE5D36");
        public static readonly Color TerracottaDark = Hex("#B83B22");
        public static readonly Color SaffronWall = Hex("#F9C74F");
        public static readonly Color WarmPlaster = Hex("#F7D488");
        public static readonly Color CreamTile = Hex("#FAF3E0");
        public static readonly Color WarmOchre = Hex("#E69F32");
        public static readonly Color TurquoiseSea = Hex("#00B4D8");
        public static readonly Color DeepOceanBlue = Hex("#0A4F8F");
        public static readonly Color CobaltSky = Hex("#1565C0");
        public static readonly Color CobaltShutter = Hex("#1B4FD8");
        public static readonly Color TurquoiseShutter = Hex("#00BFA5");
        public static readonly Color PalmEmerald = Hex("#2ECC40");
        public static readonly Color PalmTrunkBrown = Hex("#8B4D20");
        public static readonly Color UltramarineShadow = Hex("#182B68");
        public static readonly Color OutlineUltramarine = Hex("#142048");
        public static readonly Color ScorchedTar = Hex("#1C1B1A");
        public static readonly Color MahoganyWood = Hex("#9E5318");
        public static readonly Color AmberCoffin = Hex("#E8921F");
        public static readonly Color BrassGold = Hex("#E5B53B");
        public static readonly Color SunShaftGold = Hex("#FFE082");
        public static readonly Color CellNightBlue = Hex("#0F1D3A");
        public static readonly Color PrisonStone = Hex("#2B416E");
        public static readonly Color PrisonIron = Hex("#161D2C");
        public static readonly Color GunmetalDark = Hex("#2C3545");
        public static readonly Color RevolverGripWood = Hex("#6E3A18");

        // Faceted cool grey-white characters (strictly desaturated alabaster-slate with crisp planar shadow contrast)
        public static readonly Color ActorCoolWhite = Hex("#D4DCE6");
        public static readonly Color ActorCoolSlate = Hex("#7989A3");
        public static readonly Color ActorCoolSlateBase = Hex("#8C9BB4");
        public static readonly Color ActorCoolSlateShadow = Hex("#4B5B7D");

        // Strictly distinct character signature accents (HDR-isolated)
        public static readonly Color NursePureRed = Hex("#E60012");       // Pure true red horizontal facial bandage
        public static readonly Color ProsecutorScarlet = Hex("#9E0B0F");  // Deep blood-scarlet judicial sash
        public static readonly Color MarieStripeOrange = Hex("#F57C1F");  // Warm tangerine dress stripe
        public static readonly Color MarieStripeCrimson = Hex("#D92626"); // Crimson dress stripe
        public static readonly Color RaymondTieCobalt = Hex("#1E56E8");   // Cobalt tie
        public static readonly Color RaymondWrapMagenta = Hex("#C2185B"); // Magenta hand wrap
        public static readonly Color AccentCanary = Hex("#F5D316");       // Salamano leash, Robot Woman bowler hat, Caretaker cup
        public static readonly Color BladeFlareWhite = Hex("#FFFDF5");    // Knife glint, coffin bolts, cigarette ember
        public static readonly Color PuppetStringSilver = Hex("#E4ECF7"); // Marionette strings

        // UI Palette (dark cinema letterbox + warm sunlit ink)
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
            float outlineWidth = 0.007f)
        {
            string emHex = emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "NONE";
            string cacheKey = $"W_{key}_{ColorUtility.ToHtmlStringRGBA(baseColor)}_{skewFactor:F2}_{desatResistance:F2}_{outlineWidth:F4}_{emHex}";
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
                skewFactor: 0.42f,
                desatResistance: 0.72f,
                outlineWidth: 0.0046f);
        }

        public static Material GetActorSlateAccentMaterial()
        {
            return GetFacetedWorldMaterial(
                "ActorCoolSlate",
                ActorCoolSlateBase,
                ActorCoolSlateShadow,
                skewFactor: 0.42f,
                desatResistance: 0.72f,
                outlineWidth: 0.0044f);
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
                mat.SetColor("_ShadowTint", vividColor * 0.58f);
            if (mat.HasProperty("_HDRBoost"))
                mat.SetFloat("_HDRBoost", hdrBoost);
            if (mat.HasProperty("_OutlineColor"))
                mat.SetColor("_OutlineColor", OutlineUltramarine);

            MaterialCache[cacheKey] = mat;
            return mat;
        }

        public static Material CreateSkyMaterial(Color top, Color horizon, Color bottom, Color sun, float exposure = 1.15f, float starDensity = 0f)
        {
            Shader shader = Shader.Find("Outstander/VibrantGradientSky");
            if (shader == null) return null;

            Material mat = new Material(shader) { name = starDensity > 0.01f ? "StarryNightSky" : "VibrantDaySky" };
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
        /// Used by OutstanderModelImporter and runtime fallbacks.
        /// </summary>
        public static Material CreateCanonicalMaterial(string slotName)
        {
            switch (slotName)
            {
                // World Faceted Lit (24)
                case "Mat_SaffronWall":
                    return BuildFreshFacetedWorldMaterial(slotName, SaffronWall, UltramarineShadow, 1f, 0f, 0.0032f, ambientStrength: 0.38f, facetContrast: 0.14f);
                case "Mat_CoralTerracotta":
                    return BuildFreshFacetedWorldMaterial(slotName, CoralTerracotta, UltramarineShadow, 1f, 0f, 0.0034f, ambientStrength: 0.36f, facetContrast: 0.15f);
                case "Mat_TerracottaDark":
                    return BuildFreshFacetedWorldMaterial(slotName, TerracottaDark, UltramarineShadow, 1f, 0f, 0.0036f, ambientStrength: 0.34f, facetContrast: 0.15f);
                case "Mat_WarmPlaster":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmPlaster, UltramarineShadow, 1f, 0f, 0.0034f, ambientStrength: 0.38f, facetContrast: 0.14f);
                case "Mat_WarmOchre":
                    return BuildFreshFacetedWorldMaterial(slotName, WarmOchre, UltramarineShadow, 1f, 0f, 0.0032f, ambientStrength: 0.36f, facetContrast: 0.15f);
                case "Mat_CreamStone":
                    return BuildFreshFacetedWorldMaterial(slotName, CreamTile, UltramarineShadow, 1f, 0f, 0.0036f, ambientStrength: 0.34f, facetContrast: 0.15f);
                case "Mat_TurquoiseTile":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, UltramarineShadow, 1f, 0f, 0.0032f, ambientStrength: 0.36f, facetContrast: 0.14f);
                case "Mat_TurquoiseSea":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseSea, DeepOceanBlue, 1f, 0f, 0.0020f, ambientStrength: 0.36f, facetContrast: 0.16f);
                case "Mat_DeepOcean":
                    return BuildFreshFacetedWorldMaterial(slotName, DeepOceanBlue, UltramarineShadow, 1f, 0f, 0f, ambientStrength: 0.34f, facetContrast: 0.12f);
                case "Mat_CobaltShutter":
                    return BuildFreshFacetedWorldMaterial(slotName, CobaltShutter, UltramarineShadow, 1f, 0f, 0.0038f, ambientStrength: 0.30f, facetContrast: 0.18f);
                case "Mat_TurquoiseShutter":
                    return BuildFreshFacetedWorldMaterial(slotName, TurquoiseShutter, DeepOceanBlue, 1f, 0f, 0.0038f, ambientStrength: 0.30f, facetContrast: 0.18f);
                case "Mat_MahoganyWood":
                    return BuildFreshFacetedWorldMaterial(slotName, MahoganyWood, UltramarineShadow, 1f, 0f, 0.0040f, ambientStrength: 0.30f, facetContrast: 0.18f);
                case "Mat_AmberCoffin":
                    return BuildFreshFacetedWorldMaterial(slotName, AmberCoffin, UltramarineShadow, 1f, 0f, 0.0044f, ambientStrength: 0.28f, facetContrast: 0.20f);
                case "Mat_BrassGold":
                    return BuildFreshFacetedWorldMaterial(slotName, BrassGold, UltramarineShadow, 0.85f, 0.1f, 0.0020f, ambientStrength: 0.32f, facetContrast: 0.18f);
                case "Mat_WroughtIron":
                    return BuildFreshFacetedWorldMaterial(slotName, ScorchedTar, UltramarineShadow, 0.35f, 0.2f, 0.0024f, ambientStrength: 0.28f, facetContrast: 0.14f);
                case "Mat_PalmEmerald":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmEmerald, UltramarineShadow, 0.9f, 0f, 0.0036f, ambientStrength: 0.32f, facetContrast: 0.18f);
                case "Mat_PalmTrunk":
                    return BuildFreshFacetedWorldMaterial(slotName, PalmTrunkBrown, UltramarineShadow, 0.9f, 0f, 0.0040f, ambientStrength: 0.30f, facetContrast: 0.18f);
                case "Mat_SunGoldSand":
                    return BuildFreshFacetedWorldMaterial(slotName, SunGold, UltramarineShadow, 1f, 0f, 0.0024f, ambientStrength: 0.36f, facetContrast: 0.15f);
                case "Mat_PrisonStone":
                    return BuildFreshFacetedWorldMaterial(slotName, PrisonStone, CellNightBlue, 1f, 0f, 0.0038f, ambientStrength: 0.36f, facetContrast: 0.18f);
                case "Mat_PrisonFloor":
                    return BuildFreshFacetedWorldMaterial(slotName, UltramarineShadow, CellNightBlue, 1f, 0f, 0.0026f, ambientStrength: 0.34f, facetContrast: 0.14f);
                case "Mat_Gunmetal":
                    return BuildFreshFacetedWorldMaterial(slotName, GunmetalDark, UltramarineShadow, 0.25f, 0.45f, 0.0022f, ambientStrength: 0.28f, facetContrast: 0.20f);
                case "Mat_RevolverGrip":
                    return BuildFreshFacetedWorldMaterial(slotName, RevolverGripWood, UltramarineShadow, 0.25f, 0.45f, 0.0022f, ambientStrength: 0.28f, facetContrast: 0.18f);
                case "Mat_ActorCoolWhite":
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolWhite, ActorCoolSlate, 0.42f, 0.72f, 0.0044f, ambientStrength: 0.22f, facetContrast: 0.22f);
                case "Mat_ActorCoolSlate":
                    return BuildFreshFacetedWorldMaterial(slotName, ActorCoolSlateBase, ActorCoolSlateShadow, 0.42f, 0.72f, 0.0040f, ambientStrength: 0.22f, facetContrast: 0.20f);

                // Vivid HDR Signature Accents (13)
                case "Accent_BladeWhite":
                    return BuildFreshSignatureAccentMaterial(slotName, BladeFlareWhite, 1.55f, 0.0005f);
                case "Accent_SunGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunGold, 1.48f, 0.0005f);
                case "Accent_TramRed":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeCrimson, 1.18f, 0.0032f);
                case "Accent_TramGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunGold, 1.18f, 0.0032f);
                case "Accent_Canary":
                    return BuildFreshSignatureAccentMaterial(slotName, AccentCanary, 1.38f, 0.0032f);
                case "Accent_NurseRed":
                    return BuildFreshSignatureAccentMaterial(slotName, NursePureRed, 1.42f, 0.0032f);
                case "Accent_ProsecutorScarlet":
                    return BuildFreshSignatureAccentMaterial(slotName, ProsecutorScarlet, 1.42f, 0.0032f);
                case "Accent_MarieOrange":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeOrange, 1.24f, 0.0030f);
                case "Accent_MarieCrimson":
                    return BuildFreshSignatureAccentMaterial(slotName, MarieStripeCrimson, 1.26f, 0.0030f);
                case "Accent_RaymondCobalt":
                    return BuildFreshSignatureAccentMaterial(slotName, RaymondTieCobalt, 1.32f, 0.0030f);
                case "Accent_RaymondMagenta":
                    return BuildFreshSignatureAccentMaterial(slotName, RaymondWrapMagenta, 1.38f, 0.0026f);
                case "Accent_SunShaftGold":
                    return BuildFreshSignatureAccentMaterial(slotName, SunShaftGold, 1.28f, 0.0005f);
                case "Accent_WindowGlow":
                    return BuildFreshSignatureAccentMaterial(slotName, SunShaftGold, 1.45f, 0.0005f);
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
            float ambientStrength = 0.34f,
            float facetContrast = 0.15f)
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
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineUltramarine);
            if (mat.HasProperty("_AmbientStrength")) mat.SetFloat("_AmbientStrength", ambientStrength);
            if (mat.HasProperty("_FacetContrast")) mat.SetFloat("_FacetContrast", facetContrast);
            return mat;
        }

        private static Material BuildFreshSignatureAccentMaterial(string matName, Color vividColor, float hdrBoost, float outlineWidth = 0.0032f)
        {
            Shader shader = Shader.Find("Outstander/SignatureAccentHDR");
            if (shader == null)
            {
                shader = Shader.Find("Outstander/FacetedLowPolyLit");
            }

            var mat = new Material(shader) { name = matName };
            mat.SetColor("_BaseColor", vividColor);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", vividColor * 0.58f);
            if (mat.HasProperty("_HDRBoost")) mat.SetFloat("_HDRBoost", hdrBoost);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineUltramarine);
            return mat;
        }

        /// <summary>
        /// Creates a translucent URP Unlit volumetric sunbeam material for golden courtroom shafts & vigil window rays.
        /// </summary>
        public static Material CreateVolumetricSunbeamMaterial(string key, Color beamColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader) { name = $"Mat_Sunbeam_{key}" };
            mat.SetColor("_BaseColor", beamColor);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);     // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);       // Double-sided
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        /// <summary>
        /// Procedurally synthesizes a seamless 2x2 tile Mediterranean turquoise, seafoam, ochre, and terracotta
        /// geometric mosaic floor texture matching concept_vigil_room_v2.
        /// </summary>
        public static Texture2D CreateVigilMosaicFloorTexture(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "VigilMosaicFloor",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color grout = Hex("#1C5B73");
            Color turqBase = Hex("#19A7BE");
            Color turqLight = Hex("#48CAE4");
            Color turqDeep = Hex("#0E7C98");
            Color ochreTile = Hex("#E8A444");
            Color coralInlay = Hex("#D96B43");
            Color creamDiamond = Hex("#F5E6C4");

            var pixels = new Color[size * size];
            int tilesPerSide = 2;
            float tileSize = size / (float)tilesPerSide;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int tx = Mathf.FloorToInt(x / tileSize);
                    int ty = Mathf.FloorToInt(y / tileSize);
                    float u = (x % tileSize) / tileSize; // 0..1
                    float v = (y % tileSize) / tileSize; // 0..1
                    float cx = Mathf.Abs(u - 0.5f) * 2f; // 0 at center, 1 at edge
                    float cy = Mathf.Abs(v - 0.5f) * 2f;
                    float manhattan = cx + cy;           // diamond metric (0..2)
                    float maxAxis = Mathf.Max(cx, cy);   // square metric (0..1)
                    bool alt = ((tx + ty) & 1) == 0;

                    Color col = alt ? turqBase : turqLight;

                    // Outer tile grout border
                    if (maxAxis > 0.945f)
                    {
                        col = grout;
                    }
                    // Outer warm ochre frame band
                    else if (maxAxis > 0.855f)
                    {
                        col = alt ? ochreTile : coralInlay;
                    }
                    // Subtle inner grout ring
                    else if (maxAxis > 0.825f)
                    {
                        col = grout;
                    }
                    // Corner terracotta/ochre triangles
                    else if (manhattan > 1.24f)
                    {
                        col = alt ? coralInlay : ochreTile;
                    }
                    // Inner diamond border line
                    else if (Mathf.Abs(manhattan - 0.72f) < 0.045f)
                    {
                        col = grout;
                    }
                    // Central 8-point Mediterranean star / diamond medallion
                    else if (manhattan < 0.72f)
                    {
                        float starMetric = Mathf.Max(cx * 0.72f + cy * 0.72f, maxAxis * 0.92f);
                        if (starMetric < 0.24f)
                        {
                            col = alt ? coralInlay : ochreTile;
                        }
                        else if (starMetric < 0.44f)
                        {
                            col = creamDiamond;
                        }
                        else
                        {
                            col = turqDeep;
                        }
                    }
                    // Geometric cross spokes linking corners
                    else if (cx < 0.08f || cy < 0.08f)
                    {
                        col = creamDiamond;
                    }

                    // Gentle artisanal ceramic grain
                    float grain = (Mathf.Sin(x * 0.31f + y * 0.17f) * Mathf.Cos(y * 0.29f - x * 0.13f)) * 0.025f;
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
