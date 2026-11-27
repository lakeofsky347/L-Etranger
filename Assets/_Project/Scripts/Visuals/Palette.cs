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
        public static readonly Color PalmEmerald = Hex("#2ECC40");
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

        // Faceted cool grey-white characters (strictly desaturated alabaster-slate)
        public static readonly Color ActorCoolWhite = Hex("#CFD6DE");
        public static readonly Color ActorCoolSlate = Hex("#8E99AA");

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
                desatResistance: 0.70f,
                outlineWidth: 0.0065f);
        }

        public static Material GetActorSlateAccentMaterial()
        {
            return GetFacetedWorldMaterial(
                "ActorCoolSlate",
                ActorCoolSlate,
                UltramarineShadow,
                skewFactor: 0.42f,
                desatResistance: 0.70f,
                outlineWidth: 0.0055f);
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

            Material mat = new Material(shader) { name = starDensity > 0.01f ? "Mat_StarryNightSky" : "Mat_VibrantSky" };
            mat.SetColor("_TopColor", top);
            mat.SetColor("_HorizonColor", horizon);
            mat.SetColor("_BottomColor", bottom);
            mat.SetColor("_SunColor", sun);
            mat.SetFloat("_Exposure", exposure);
            if (mat.HasProperty("_StarDensity"))
                mat.SetFloat("_StarDensity", starDensity);
            return mat;
        }
    }
}
