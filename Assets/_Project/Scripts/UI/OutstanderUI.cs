using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Outstander.Audio;
using Outstander.Core;
using Outstander.Visuals;

namespace Outstander.UI
{
    public enum ChoicePresentation
    {
        TactileCard,
        TornPaper
    }

    public static class CJKFontProvider
    {
        private static TMP_FontAsset _cachedCjkFont;
        private static Material _openAirOutlineMat;
        private static Material _graphicOutlineMat;

        private static Sprite _whiteSprite;
        private static Sprite _diamondSprite;
        private static Sprite _hollowDiamondSprite;
        private static Sprite _circleSprite;
        private static Sprite _hollowCircleSprite;
        private static Sprite _radialGlowSprite;

        // French Editorial Cotton Stationery & Torn Paper procedural sprites
        private static Sprite _cottonPaperSprite;
        private static Sprite _archivalMapPaperSprite;
        private static Sprite _softShadowSprite;
        private static Sprite _bottomScrimSprite;
        private static Sprite _waxSealSprite;
        private static Sprite _editorialRingSprite;
        private static readonly Sprite[] _tornPaperFullSprites = new Sprite[4];
        private static readonly Sprite[] _tornPaperHaloSprites = new Sprite[4];
        private static readonly Sprite[] _tornPaperLeftSprites = new Sprite[4];
        private static readonly Sprite[] _tornPaperRightSprites = new Sprite[4];
        private static readonly Sprite[] _paperShredSprites = new Sprite[3];
        private static readonly Sprite[] _emberAshSprites = new Sprite[3];
        private static Sprite _liftedCornerSprite;

        public static TMP_FontAsset GetCjkFont()
        {
            if (_cachedCjkFont != null) return _cachedCjkFont;

            string[] primaryTokens =
            {
                "Hiragino Sans GB",
                "STHeiti Medium",
                "PingFang",
                "Songti",
                "STHeiti Light",
                "msyh",
                "simhei",
                "NotoSansCJK",
                "Arial Unicode"
            };

            string[] fontPaths = Font.GetPathsToOSFonts();
            string chosenPath = FindFirstMatchingFontPath(fontPaths, primaryTokens, null);

            if (!string.IsNullOrEmpty(chosenPath))
            {
                _cachedCjkFont = CreateDynamicFontAsset(chosenPath, "RuntimeCJK_PrimaryTMP");
            }

            if (_cachedCjkFont == null)
            {
                string[] familyCandidates = { "Hiragino Sans GB", "Heiti SC", "PingFang SC", "Songti SC", "Microsoft YaHei", "SimHei" };
                foreach (string fam in familyCandidates)
                {
                    _cachedCjkFont = TMP_FontAsset.CreateFontAsset(fam, "Regular", 36);
                    if (_cachedCjkFont != null)
                    {
                        _cachedCjkFont.isMultiAtlasTexturesEnabled = true;
                        _cachedCjkFont.name = "RuntimeCJK_PrimaryTMP";
                        break;
                    }
                }
            }

            if (_cachedCjkFont != null)
            {
                AttachFallbackFonts(_cachedCjkFont, fontPaths, chosenPath);

                if (TMP_Settings.instance != null)
                {
                    if (TMP_Settings.fallbackFontAssets == null)
                    {
                        TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();
                    }
                    if (!TMP_Settings.fallbackFontAssets.Contains(_cachedCjkFont))
                    {
                        TMP_Settings.fallbackFontAssets.Insert(0, _cachedCjkFont);
                    }
                }
                return _cachedCjkFont;
            }

            return TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
        }

        private static string FindFirstMatchingFontPath(string[] fontPaths, string[] tokens, HashSet<string> excluded)
        {
            if (fontPaths == null || tokens == null) return null;
            foreach (string token in tokens)
            {
                for (int i = 0; i < fontPaths.Length; i++)
                {
                    string path = fontPaths[i];
                    if (excluded != null && excluded.Contains(path)) continue;
                    if (path.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return path;
                    }
                }
            }
            return null;
        }

        private static TMP_FontAsset CreateDynamicFontAsset(string path, string assetName)
        {
            try
            {
                var fontAsset = TMP_FontAsset.CreateFontAsset(
                    path,
                    0,
                    36,
                    4,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                    2048,
                    2048);
                if (fontAsset != null)
                {
                    fontAsset.isMultiAtlasTexturesEnabled = true;
                    fontAsset.name = assetName;
                }
                return fontAsset;
            }
            catch
            {
                return null;
            }
        }

        private static void AttachFallbackFonts(TMP_FontAsset primary, string[] fontPaths, string primaryPath)
        {
            if (primary == null || fontPaths == null) return;
            if (primary.fallbackFontAssetTable == null)
            {
                primary.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(primaryPath)) used.Add(primaryPath);

            string[][] fallbackGroups =
            {
                new[] { "Songti", "STHeiti Light" },
                new[] { "Arial Unicode", "CJKSymbolsFallback" },
                new[] { "Apple Symbols", "Helvetica", "Arial.ttf" }
            };

            for (int g = 0; g < fallbackGroups.Length; g++)
            {
                string fbPath = FindFirstMatchingFontPath(fontPaths, fallbackGroups[g], used);
                if (string.IsNullOrEmpty(fbPath)) continue;
                used.Add(fbPath);
                var fb = CreateDynamicFontAsset(fbPath, $"RuntimeCJK_Fallback_{g}");
                if (fb != null)
                {
                    primary.fallbackFontAssetTable.Add(fb);
                }
            }
        }

        /// <summary>
        /// Refined French cinema subtitle outline: crisp deep Mediterranean indigo rim + soft atmospheric shadow,
        /// effortlessly readable over blazing 42C yellow sand and starry nocturnal skies without heavy cartoon stroke.
        /// </summary>
        public static Material GetOpenAirOutlineMaterial()
        {
            if (_openAirOutlineMat != null) return _openAirOutlineMat;
            var font = GetCjkFont();
            if (font == null || font.material == null) return null;

            _openAirOutlineMat = new Material(font.material) { name = "RuntimeTMP_EditorialOpenAir" };
            _openAirOutlineMat.EnableKeyword("OUTLINE_ON");
            _openAirOutlineMat.EnableKeyword("UNDERLAY_ON");

            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.21f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                _openAirOutlineMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(12, 18, 36, 255));
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_FaceDilate))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.14f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayColor))
                _openAirOutlineMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(8, 12, 26, 245));
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.44f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.58f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.28f);

            return _openAirOutlineMat;
        }

        public static Material GetGraphicOutlineMaterial()
        {
            if (_graphicOutlineMat != null) return _graphicOutlineMat;
            var font = GetCjkFont();
            if (font == null || font.material == null) return null;

            _graphicOutlineMat = new Material(font.material) { name = "RuntimeTMP_EditorialDisplay" };
            _graphicOutlineMat.EnableKeyword("OUTLINE_ON");
            _graphicOutlineMat.EnableKeyword("UNDERLAY_ON");

            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                _graphicOutlineMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(15, 22, 42, 240));
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayColor))
                _graphicOutlineMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(10, 14, 28, 210));
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.42f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.58f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.28f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.42f);

            return _graphicOutlineMat;
        }

        // =====================================================================
        // PROCEDURAL COTTON PAPER, TORN PAPER & PRINTMAKING SPRITES
        // =====================================================================

        public static Sprite GetSolidSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            _whiteSprite.name = "SolidWhiteSprite";
            return _whiteSprite;
        }

        /// <summary>
        /// High-resolution handmade Mediterranean cotton stationery grain texture (256x256):
        /// subtle laid-paper ribs, warm linen fibers, micro-flecks, and gentle edge patina.
        /// Tints cleanly via Image.color to warm ivory (#FAF4E6) or archival cream (#F3EAD6).
        /// </summary>
        public static Sprite GetCottonPaperSprite()
        {
            if (_cottonPaperSprite != null) return _cottonPaperSprite;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float laidRib = Mathf.Sin(y * 0.62f) * 0.008f;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float grain = EvaluateCottonGrain(x, y, 17);
                    float edgeDist = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float vignette = Mathf.Lerp(0.955f, 1.0f, Mathf.Clamp01(edgeDist / 0.14f));

                    float luma = Mathf.Clamp(vignette + grain + laidRib, 0.88f, 1.0f);
                    // Subtle warm paper speck
                    float speck = Hash01(x * 3 + 11, y * 5 + 29, 91);
                    float r = luma;
                    float g = luma * (speck > 0.992f ? 0.965f : 0.994f);
                    float b = luma * (speck > 0.992f ? 0.915f : 0.982f);

                    pixels[y * size + x] = new Color(r, g, b, 1f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _cottonPaperSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _cottonPaperSprite.name = "CottonPaperGrainSprite";
            return _cottonPaperSprite;
        }

        /// <summary>
        /// Authentic 1942 French architectural folding map paper (512x320):
        /// handmade cotton grain + subtle vertical & horizontal accordion fold creases + aged perimeter vignette.
        /// </summary>
        public static Sprite GetArchivalMapPaperSprite()
        {
            if (_archivalMapPaperSprite != null) return _archivalMapPaperSprite;
            const int w = 512;
            const int h = 320;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[w * h];
            float[] vFolds = { 0.25f, 0.50f, 0.75f };

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float hFoldDelta = v - 0.50f;
                float hCrease = -0.042f * Mathf.Exp(-(hFoldDelta * hFoldDelta) / 0.000045f)
                              + 0.022f * Mathf.Exp(-((hFoldDelta - 0.006f) * (hFoldDelta - 0.006f)) / 0.000060f);

                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float grain = EvaluateCottonGrain(x, y, 43) * 1.15f;

                    // Vertical accordion fold creases (alternating valley/mountain shading)
                    float vCrease = 0f;
                    for (int f = 0; f < vFolds.Length; f++)
                    {
                        float d = u - vFolds[f];
                        float dir = (f % 2 == 0) ? 1f : -1f;
                        vCrease += (-0.048f * Mathf.Exp(-(d * d) / 0.000032f)
                                  + 0.024f * Mathf.Exp(-((d - 0.005f * dir) * (d - 0.005f * dir)) / 0.000050f));
                    }

                    // Gentle aged perimeter darkening
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);
                    float vig = Mathf.Lerp(1.0f, 0.91f, Mathf.Clamp01((radial - 0.72f) / 0.65f));

                    float luma = Mathf.Clamp(vig + grain + vCrease + hCrease, 0.82f, 1.0f);
                    pixels[y * w + x] = new Color(luma, luma * 0.992f, luma * 0.976f, 1f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _archivalMapPaperSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _archivalMapPaperSprite.name = "ArchivalFoldingMapSprite";
            return _archivalMapPaperSprite;
        }

        /// <summary>
        /// 9-sliced feathered soft rectangular drop shadow so stationery cards & slips float naturally.
        /// </summary>
        public static Sprite GetSoftShadowSprite()
        {
            if (_softShadowSprite != null) return _softShadowSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            float innerBox = 12f;
            float feather = 18f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Max(0f, Mathf.Abs(x - half) - innerBox);
                    float py = Mathf.Max(0f, Mathf.Abs(y - half) - innerBox);
                    float d = Mathf.Sqrt(px * px + py * py) / feather;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.15f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, false);
            _softShadowSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(22f, 22f, 22f, 22f));
            _softShadowSprite.name = "SoftFloatingShadowSprite";
            return _softShadowSprite;
        }

        /// <summary>
        /// Whisper-soft feathered atmospheric bottom scrim (max alpha 0.21 at bottom edge fading to 0.0),
        /// giving effortless subtitle legibility over 42C sand and night skies with ZERO opaque bar feel.
        /// </summary>
        public static Sprite GetBottomScrimSprite()
        {
            if (_bottomScrimSprite != null) return _bottomScrimSprite;
            const int w = 4;
            const int h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float a = Mathf.Pow(1f - v, 2.0f) * 0.38f;
                var col = new Color(0.050f, 0.075f, 0.155f, a);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, false);
            _bottomScrimSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _bottomScrimSprite.name = "FeatheredBottomScrimSprite";
            return _bottomScrimSprite;
        }

        /// <summary>
        /// Hand-pressed circular wax/enamel seal sprite with subtle organic rim bevel.
        /// </summary>
        public static Sprite GetWaxSealSprite()
        {
            if (_waxSealSprite != null) return _waxSealSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float angle = Mathf.Atan2(dy, dx);
                    float wobble = 0.032f * Mathf.Sin(angle * 3f + 0.7f) + 0.018f * Mathf.Cos(angle * 5f - 0.4f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) + wobble;

                    float alpha = Mathf.Clamp01((0.92f - r) * 14f);
                    // Subtle embossed wax rim bevel & top-left highlight
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.085f, 2f)) * 0.12f;
                    float light = Mathf.Clamp(-dx * 0.06f + dy * 0.08f, -0.08f, 0.08f);
                    float shade = Mathf.Clamp(0.94f + rim + light, 0.78f, 1.0f);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }
            tex.Apply(false, false);
            _waxSealSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _waxSealSprite.name = "WaxSealSprite";
            return _waxSealSprite;
        }

        /// <summary>
        /// Ultra-fine minimalist editorial timepiece ring for radial silence countdown.
        /// </summary>
        public static Sprite GetEditorialRingSprite()
        {
            if (_editorialRingSprite != null) return _editorialRingSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Clamp01((0.94f - r) * 20f);
                    float inner = Mathf.Clamp01((0.82f - r) * 20f);
                    float a = Mathf.Clamp01(outer - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, false);
            _editorialRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _editorialRingSprite.name = "EditorialRingSprite";
            return _editorialRingSprite;
        }

        // Exact torn-paper geometry constants so Full, LeftHalf, and RightHalf interlock pixel-for-pixel!
        public const int TornPaperWidth = 384;
        public const int TornPaperHeight = 112;
        public const int TornHalfWidth = 212;
        public const int TornRightOffsetX = TornPaperWidth - TornHalfWidth; // 172

        public static Sprite GetTornPaperFullSprite(int variant)
        {
            int idx = ((variant % 4) + 4) % 4;
            if (_tornPaperFullSprites[idx] != null) return _tornPaperFullSprites[idx];

            var tex = new Texture2D(TornPaperWidth, TornPaperHeight, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[TornPaperWidth * TornPaperHeight];

            for (int y = 0; y < TornPaperHeight; y++)
            {
                float v = y / (float)(TornPaperHeight - 1);
                float leftEdge = ComputeTornLeftEdgeX(v, idx);
                float rightEdge = ComputeTornRightEdgeX(v, idx);
                float centerTear = ComputeTornCenterSeamX(v, idx);

                for (int x = 0; x < TornPaperWidth; x++)
                {
                    float u = x / (float)(TornPaperWidth - 1);
                    float botEdge = ComputeTornBottomEdgeY(u, idx);
                    float topEdge = ComputeTornTopEdgeY(u, idx);

                    float distL = x - leftEdge;
                    float distR = rightEdge - x;
                    float distB = y - botEdge;
                    float distT = topEdge - y;

                    float edgeAlpha = Mathf.Clamp01(distL * 0.85f)
                                    * Mathf.Clamp01(distR * 0.85f)
                                    * Mathf.Clamp01(distB * 1.15f)
                                    * Mathf.Clamp01(distT * 1.15f);

                    if (edgeAlpha <= 0.004f)
                    {
                        pixels[y * TornPaperWidth + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    // Organic cotton grain + deckle fibrous highlight right along torn edges
                    float grain = EvaluateCottonGrain(x, y, 71 + idx * 19);
                    float deckleDist = Mathf.Min(distL, distR);
                    float fiberPulp = Mathf.Clamp01(1f - deckleDist / 5.5f) * 0.045f;
                    // Subtle micro-fringe roughness at deckle boundary
                    if (deckleDist < 3.5f)
                    {
                        float fNoise = Hash01(x, y, 131 + idx);
                        edgeAlpha *= Mathf.Lerp(0.55f + 0.45f * fNoise, 1f, Mathf.Clamp01(deckleDist / 3.5f));
                    }

                    // Subtle lifted right-edge curl shading (hints at pulling inward from screen edge!)
                    float rightEdgeDist = rightEdge - x;
                    float curlHighlight = 0f;
                    if (rightEdgeDist < 34f)
                    {
                        float curlU = 1f - Mathf.Clamp01(rightEdgeDist / 34f);
                        // Gentle shadow dip just inside the lifted lip, then bright warm highlight on the raised tip
                        curlHighlight = -0.028f * Mathf.Exp(-Mathf.Pow((curlU - 0.35f) / 0.22f, 2f))
                                      + 0.042f * Mathf.Pow(curlU, 1.8f);
                    }

                    float luma = Mathf.Clamp(0.982f + grain + fiberPulp + curlHighlight, 0.85f, 1.0f);
                    pixels[y * TornPaperWidth + x] = new Color(luma, luma * 0.993f, luma * 0.980f, Mathf.Clamp01(edgeAlpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _tornPaperFullSprites[idx] = Sprite.Create(tex, new Rect(0, 0, TornPaperWidth, TornPaperHeight), new Vector2(0.5f, 0.5f));
            _tornPaperFullSprites[idx].name = $"TornPaperFull_{idx}";
            return _tornPaperFullSprites[idx];
        }

        /// <summary>
        /// Soft feathered outer halo sprite conforming to the exact hand-torn deckle silhouette
        /// of TornPaperFull, giving pivotal choices a subtle, refined luminous outer ring.
        /// </summary>
        public static Sprite GetTornPaperHaloSprite(int variant)
        {
            int idx = ((variant % 4) + 4) % 4;
            if (_tornPaperHaloSprites[idx] != null) return _tornPaperHaloSprites[idx];

            const int pad = 34;
            int w = TornPaperWidth + pad * 2;
            int h = TornPaperHeight + pad * 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];

            for (int py = 0; py < h; py++)
            {
                float sy = py - pad;
                float vClamped = Mathf.Clamp01(sy / (TornPaperHeight - 1));
                float leftEdge = ComputeTornLeftEdgeX(vClamped, idx);
                float rightEdge = ComputeTornRightEdgeX(vClamped, idx);

                for (int px = 0; px < w; px++)
                {
                    float sx = px - pad;
                    float uClamped = Mathf.Clamp01(sx / (TornPaperWidth - 1));
                    float botEdge = ComputeTornBottomEdgeY(uClamped, idx);
                    float topEdge = ComputeTornTopEdgeY(uClamped, idx);

                    // Signed distance outside the jagged paper silhouette (0 inside, >0 outside)
                    float dx = Mathf.Max(0f, Mathf.Max(leftEdge - sx, sx - rightEdge));
                    float dy = Mathf.Max(0f, Mathf.Max(botEdge - sy, sy - topEdge));
                    float outDist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Crisp luminous rim right along silhouette + smooth atmospheric outer halo falloff
                    float norm = Mathf.Clamp01(outDist / pad);
                    float haloAlpha = Mathf.Pow(1f - norm, 1.55f);
                    if (outDist <= 0.5f)
                    {
                        float inDist = Mathf.Min(Mathf.Min(sx - leftEdge, rightEdge - sx), Mathf.Min(sy - botEdge, topEdge - sy));
                        haloAlpha *= Mathf.Lerp(0.95f, 0.45f, Mathf.Clamp01(inDist / 18f));
                    }

                    byte aByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(haloAlpha) * 255f);
                    pixels[py * w + px] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _tornPaperHaloSprites[idx] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _tornPaperHaloSprites[idx].name = $"TornPaperHalo_{idx}";
            return _tornPaperHaloSprites[idx];
        }

        /// <summary>
        /// Delicate lifted/curled right-edge corner fold accent (with soft underside shadow)
        /// signaling that the screen-edge side of the paper strip can be pulled inward.
        /// </summary>
        public static Sprite GetLiftedCornerSprite()
        {
            if (_liftedCornerSprite != null) return _liftedCornerSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 bottom, 1 top
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1); // 0 left, 1 right
                    // Diagonal fold curve from (0.16, 1.0) down-right to (1.0, 0.10)
                    float foldLine = (1f - u) * 0.90f + 0.12f + Mathf.Sin(u * 3.14159f) * 0.08f;
                    float distFromFold = v - foldLine;

                    if (distFromFold >= 0f)
                    {
                        // Upper-right curled-back flap: bright cream paper underside with clear cylindrical shading
                        float roll = Mathf.Clamp01(distFromFold / 0.50f);
                        float shade = Mathf.Lerp(0.76f, 1.0f, Mathf.Sin(roll * 1.57f));
                        float edgeSoft = Mathf.Clamp01(distFromFold * 20f)
                                       * Mathf.Clamp01((1f - u) * 24f)
                                       * Mathf.Clamp01((1f - v) * 24f);
                        tex.SetPixel(x, y, new Color(shade, shade * 0.975f, shade * 0.91f, edgeSoft * 0.96f));
                    }
                    else
                    {
                        // Distinct curved cast shadow directly beneath the lifted lip so the curl reads immediately
                        float sh = Mathf.Clamp01(1f + distFromFold / 0.30f);
                        float shadowAlpha = sh * sh * 0.54f * Mathf.Clamp01(u * 2.5f) * Mathf.Clamp01(v * 2.5f);
                        tex.SetPixel(x, y, new Color(0.06f, 0.08f, 0.16f, shadowAlpha));
                    }
                }
            }

            tex.Apply(false, false);
            _liftedCornerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(1f, 1f));
            _liftedCornerSprite.name = "LiftedPaperCornerSprite";
            return _liftedCornerSprite;
        }

        /// <summary>
        /// Irregular organic ash flake / ember spark sprite for the rapid smolder-to-ash dissolve.
        /// </summary>
        public static Sprite GetEmberAshSprite(int variant)
        {
            int idx = ((variant % 3) + 3) % 3;
            if (_emberAshSprites[idx] != null) return _emberAshSprites[idx];

            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float ang = Mathf.Atan2(dy, dx);
                    float sx = idx == 0 ? 1.0f : (idx == 1 ? 1.45f : 0.80f);
                    float sy = idx == 0 ? 1.25f : (idx == 1 ? 0.72f : 1.40f);
                    float r = Mathf.Sqrt((dx * sx) * (dx * sx) + (dy * sy) * (dy * sy));
                    float jag = 0.20f * Mathf.Sin(ang * (3f + idx) + idx * 1.4f) + 0.12f * Mathf.Cos(ang * 6f - 0.5f);
                    float a = Mathf.Clamp01((0.72f + jag - r) * 6.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply(false, false);
            _emberAshSprites[idx] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _emberAshSprites[idx].name = $"EmberAsh_{idx}";
            return _emberAshSprites[idx];
        }

        public static Sprite GetTornPaperHalfSprite(int variant, bool isLeftHalf)
        {
            int idx = ((variant % 4) + 4) % 4;
            Sprite[] cache = isLeftHalf ? _tornPaperLeftSprites : _tornPaperRightSprites;
            if (cache[idx] != null) return cache[idx];

            var tex = new Texture2D(TornHalfWidth, TornPaperHeight, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[TornHalfWidth * TornPaperHeight];

            int srcOffsetX = isLeftHalf ? 0 : TornRightOffsetX;

            for (int y = 0; y < TornPaperHeight; y++)
            {
                float v = y / (float)(TornPaperHeight - 1);
                float leftEdge = ComputeTornLeftEdgeX(v, idx);
                float rightEdge = ComputeTornRightEdgeX(v, idx);
                float centerTear = ComputeTornCenterSeamX(v, idx);

                for (int lx = 0; lx < TornHalfWidth; lx++)
                {
                    int x = lx + srcOffsetX;
                    float u = x / (float)(TornPaperWidth - 1);
                    float botEdge = ComputeTornBottomEdgeY(u, idx);
                    float topEdge = ComputeTornTopEdgeY(u, idx);

                    float distL = isLeftHalf ? (x - leftEdge) : (x - centerTear);
                    float distR = isLeftHalf ? (centerTear - x) : (rightEdge - x);
                    float distB = y - botEdge;
                    float distT = topEdge - y;

                    float edgeAlpha = Mathf.Clamp01(distL * 0.90f)
                                    * Mathf.Clamp01(distR * 0.90f)
                                    * Mathf.Clamp01(distB * 1.15f)
                                    * Mathf.Clamp01(distT * 1.15f);

                    if (edgeAlpha <= 0.004f)
                    {
                        pixels[y * TornHalfWidth + lx] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float grain = EvaluateCottonGrain(x, y, 71 + idx * 19);
                    float freshTearDist = isLeftHalf ? distR : distL;
                    // Freshly ripped raw white cotton edge along the torn center seam!
                    float rawPulp = Mathf.Clamp01(1f - freshTearDist / 6.5f) * 0.065f;
                    if (freshTearDist < 4.0f)
                    {
                        float fNoise = Hash01(x * 2, y * 2, 197 + idx);
                        edgeAlpha *= Mathf.Lerp(0.45f + 0.55f * fNoise, 1f, Mathf.Clamp01(freshTearDist / 4.0f));
                    }

                    float outerDeckle = isLeftHalf ? distL : distR;
                    if (outerDeckle < 3.5f)
                    {
                        float oNoise = Hash01(x, y, 131 + idx);
                        edgeAlpha *= Mathf.Lerp(0.55f + 0.45f * oNoise, 1f, Mathf.Clamp01(outerDeckle / 3.5f));
                    }

                    float luma = Mathf.Clamp(0.985f + grain + rawPulp, 0.86f, 1.0f);
                    pixels[y * TornHalfWidth + lx] = new Color(luma, luma * 0.994f, luma * 0.984f, Mathf.Clamp01(edgeAlpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            cache[idx] = Sprite.Create(tex, new Rect(0, 0, TornHalfWidth, TornPaperHeight), new Vector2(0.5f, 0.5f));
            cache[idx].name = isLeftHalf ? $"TornPaperLeft_{idx}" : $"TornPaperRight_{idx}";
            return cache[idx];
        }

        public static Sprite GetPaperShredSprite(int variant)
        {
            int idx = ((variant % 3) + 3) % 3;
            if (_paperShredSprites[idx] != null) return _paperShredSprites[idx];

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float ang = Mathf.Atan2(dy, dx);
                    float elongX = idx == 0 ? 1.0f : (idx == 1 ? 1.55f : 0.72f);
                    float elongY = idx == 0 ? 1.45f : (idx == 1 ? 0.78f : 1.35f);
                    float r = Mathf.Sqrt((dx * elongX) * (dx * elongX) + (dy * elongY) * (dy * elongY));
                    float jag = 0.22f * Mathf.Sin(ang * (4f + idx) + idx * 1.7f)
                              + 0.14f * Mathf.Cos(ang * (7f + idx * 2) - 0.8f);
                    float a = Mathf.Clamp01((0.76f + jag - r) * 9f);
                    float grain = EvaluateCottonGrain(x * 3, y * 3, 211 + idx);
                    float l = Mathf.Clamp(0.98f + grain, 0.88f, 1.0f);
                    tex.SetPixel(x, y, new Color(l, l * 0.99f, l * 0.97f, a));
                }
            }
            tex.Apply(false, false);
            _paperShredSprites[idx] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _paperShredSprites[idx].name = $"PaperShred_{idx}";
            return _paperShredSprites[idx];
        }

        private static float ComputeTornLeftEdgeX(float v, int variant)
        {
            float p = variant * 1.9f;
            float jagged = Mathf.Sin(v * 21f + p) * 3.8f
                         + Mathf.Sin(v * 53f + p * 2.1f) * 2.2f
                         + Mathf.Cos(v * 119f - p) * 1.3f;
            float macroTilt = (v - 0.5f) * (variant % 2 == 0 ? 5.5f : -4.8f);
            return 13.5f + macroTilt + jagged;
        }

        private static float ComputeTornRightEdgeX(float v, int variant)
        {
            float p = variant * 2.7f + 0.8f;
            float jagged = Mathf.Sin(v * 25f + p) * 4.1f
                         + Mathf.Cos(v * 61f - p * 1.5f) * 2.3f
                         + Mathf.Sin(v * 131f + p) * 1.4f;
            float macroTilt = (v - 0.5f) * (variant % 2 == 0 ? -5.0f : 5.2f);
            return (TornPaperWidth - 13.5f) + macroTilt + jagged;
        }

        private static float ComputeTornCenterSeamX(float v, int variant)
        {
            float p = variant * 3.1f + 0.4f;
            float slope = (v - 0.5f) * (variant % 2 == 0 ? 11.5f : -10.5f);
            float jag = Mathf.Sin(v * 29f + p) * 4.2f
                      + Mathf.Sin(v * 73f - p * 1.8f) * 2.5f
                      + Mathf.Cos(v * 149f + p) * 1.4f;
            return Mathf.Clamp(TornPaperWidth * 0.5f + slope + jag, TornRightOffsetX + 8f, TornHalfWidth - 8f);
        }

        private static float ComputeTornBottomEdgeY(float u, int variant)
        {
            float p = variant * 1.4f;
            return 3.6f + Mathf.Sin(u * 17f + p) * 1.1f + Mathf.Cos(u * 49f - p) * 0.65f;
        }

        private static float ComputeTornTopEdgeY(float u, int variant)
        {
            float p = variant * 2.3f + 0.5f;
            return (TornPaperHeight - 3.6f) + Mathf.Sin(u * 19f - p) * 1.1f + Mathf.Cos(u * 53f + p) * 0.65f;
        }

        private static float EvaluateCottonGrain(int x, int y, int seed)
        {
            float fine = (Hash01(x, y, seed) - 0.5f) * 0.026f;
            float fiberH = (Hash01(x / 6, y, seed + 7) - 0.5f) * 0.015f;
            float fiberV = (Hash01(x, y / 5, seed + 13) - 0.5f) * 0.012f;
            return fine + fiberH + fiberV;
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / 2147483647f;
            }
        }

        public static Sprite GetDiamondSprite()
        {
            if (_diamondSprite != null) return _diamondSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half;
                    float a = Mathf.Clamp01((0.94f - d) * 14f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _diamondSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _diamondSprite.name = "DiamondSolidSprite";
            return _diamondSprite;
        }

        public static Sprite GetHollowDiamondSprite()
        {
            if (_hollowDiamondSprite != null) return _hollowDiamondSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half;
                    float outer = Mathf.Clamp01((0.95f - d) * 16f);
                    float inner = Mathf.Clamp01((0.76f - d) * 16f);
                    float a = Mathf.Clamp01(outer - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _hollowDiamondSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _hollowDiamondSprite.name = "DiamondHollowSprite";
            return _hollowDiamondSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((0.92f - r) * 14f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _circleSprite.name = "CircleSolidSprite";
            return _circleSprite;
        }

        public static Sprite GetHollowCircleSprite()
        {
            if (_hollowCircleSprite != null) return _hollowCircleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Clamp01((0.94f - r) * 16f);
                    float inner = Mathf.Clamp01((0.76f - r) * 16f);
                    float a = Mathf.Clamp01(outer - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _hollowCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _hollowCircleSprite.name = "CircleHollowSprite";
            return _hollowCircleSprite;
        }

        public static Sprite GetSoftRadialGlowSprite()
        {
            if (_radialGlowSprite != null) return _radialGlowSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _radialGlowSprite.name = "RadialGlowSprite";
            return _radialGlowSprite;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left,
            bool openAirOutline = false,
            bool graphicOutline = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = GetCjkFont();
            if (font != null) tmp.font = font;

            if (graphicOutline)
            {
                var mat = GetGraphicOutlineMaterial();
                if (mat != null) tmp.fontSharedMaterial = mat;
            }
            else if (openAirOutline)
            {
                var mat = GetOpenAirOutlineMaterial();
                if (mat != null) tmp.fontSharedMaterial = mat;
            }

            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = GetSolidSprite();
            img.color = color;
            return img;
        }

        public static Image CreatePaperPanel(string name, Transform parent, Color paperTint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = GetCottonPaperSprite();
            img.color = paperTint;
            return img;
        }

        public static Image CreateSoftShadow(string name, Transform parent, Color shadowColor, Vector2 expandDelta, Vector2 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = GetSoftShadowSprite();
            img.type = Image.Type.Sliced;
            img.color = shadowColor;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-expandDelta.x + offset.x, -expandDelta.y + offset.y);
            rt.offsetMax = new Vector2(expandDelta.x + offset.x, expandDelta.y + offset.y);
            return img;
        }

        public static Image CreateShape(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : GetSolidSprite();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
    }

    public class ChoiceSpec
    {
        public string label;
        public bool isHypocriticalMask;
        public ChoicePresentation presentation = ChoicePresentation.TactileCard;
        public Action onSelected;
    }

    public class CalendarCardSpec
    {
        public string id;
        public string locationTitle;
        public string npcTag;
        public string summary;
        public string distanceLabel;
        public Color accentColor;
        public bool locked;
        public Vector2? customMapPinPos;
        public Action onSelect;
        public Action onFastTravel;
    }

    /// <summary>
    /// Bespoke Gallimard Folio x Mediterranean Handmade Cotton Stationery UI:
    /// - ZERO opaque black slabs anywhere; luminous open-air subtitles with whisper-soft feathered atmospheric scrim
    /// - Mode A (TornPaper): Deckle-edged hand-torn paper slips for pivotal choices with full split-in-half rip & fiber-shred burst
    /// - Mode B (TactileCard): Physical cotton calling cards for conversational choices gliding into bottom spoken subtitles
    /// - Sleek folded cotton-paper date/weather bookmark, 1942 French architectural folding street map,
    ///   minimalist circular silence timepiece, refined pause modal & two-column archival judicial dossier
    /// </summary>
    public class OutstanderUI : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;

        public bool IsPauseMenuOpen { get; private set; }
        public bool IsChoiceTransitioning => _transitionMode != ChoiceTransitionMode.None;
        public bool IsFreeExplorationMode => _freeExplorationMode;

        // =====================================================================
        // GALLIMARD FOLIO x MEDITERRANEAN COTTON STATIONERY PALETTE
        // =====================================================================
        private static readonly Color PaperIvory = Palette.Hex("#FAF4E6");
        private static readonly Color PaperArchival = Palette.Hex("#F3EAD6");
        private static readonly Color PaperAgedMask = Palette.Hex("#F5E7D7");
        private static readonly Color SubtitleIvory = Palette.Hex("#FCF8EE");
        private static readonly Color IndigoInk = Palette.Hex("#18233C");
        private static readonly Color IndigoInkSoft = new Color(0.094f, 0.137f, 0.235f, 0.72f);
        private static readonly Color IndigoHairline = new Color(0.094f, 0.137f, 0.235f, 0.22f);
        private static readonly Color TerracottaFoil = Palette.Hex("#C84B2B");
        private static readonly Color CrimsonSeal = Palette.Hex("#A81B22");
        private static readonly Color AntiqueGold = Palette.Hex("#C9922E");
        private static readonly Color MediterraneanCobalt = Palette.Hex("#1E4E8C");
        private static readonly Color SoftShadowUmber = new Color(0.085f, 0.115f, 0.205f, 0.30f);
        private static readonly Color SoftShadowDeep = new Color(0.065f, 0.090f, 0.165f, 0.42f);
        private static readonly Color MapIndigoVeil = new Color(0.075f, 0.125f, 0.245f, 0.68f);
        private static readonly Color PrisonBlueprintBg = new Color(0.095f, 0.145f, 0.275f, 0.94f);

        private static readonly string[] RomanNumerals = { "I", "II", "III", "IV" };

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private PhysiologicalAudioDirector _cachedAudio;

        // Layer roots (strictly managed via RefreshLayerVisibility for zero overlap)
        private GameObject _letterboxGroup; // Open-air gameplay HUD root
        private RectTransform _choiceTransitionRoot;
        private GameObject _titleOverlay;
        private GameObject _calendarOverlay;
        private GameObject _dossierOverlay;
        private GameObject _pauseOverlay;
        private GameObject _interactPromptRoot;
        private GameObject _holdPromptRoot;
        private GameObject _dayTransitionRoot;
        private GameObject _closeMapBtnObj;

        // Top-Left Cotton Bookmark & Open-Air HUD
        private GameObject _hudBookmarkRoot;
        private GameObject _hudKeyLegendObj;
        private GameObject _hudReticleHaloObj;
        private GameObject _hudReticleDotObj;
        private bool _hudChromeVisible = true;
        private bool _freeExplorationMode;
        private bool _hudPipsRequested;
        private TextMeshProUGUI _hudDateText;
        private TextMeshProUGUI _hudTempText;
        private Image _hudTempSealImg;
        private GameObject _hudTempDividerObj;
        private readonly List<Image> _hudSlotPips = new List<Image>();
        private GameObject _hudPipsRow;
        private TextMeshProUGUI _gazeHintText;

        // 3D Ending Cinematic Editorial Overlay (translucent letterbox + lower-third ivory title & epigraph)
        private GameObject _endingCinematicOverlay;
        private CanvasGroup _endingOverlayGroup;
        private TextMeshProUGUI _endingOverlayTitleText;
        private TextMeshProUGUI _endingOverlayEpigraphText;
        private GameObject _endingOverlayDividerObj;
        private bool _endingOverlayVisible;

        // Open-Air Subtitles + Whisper-Soft Feathered Scrim
        private Image _subtitleScrimImg;
        private CanvasGroup _subtitleGroup;
        private TextMeshProUGUI _subtitleText;
        private RectTransform _subtitleRect;
        private GameObject _subtitleAccentBar;

        // Choice Composition Cluster (hosts either TornPaper strips or TactileCard fan)
        private RectTransform _choiceClusterRoot;
        private RectTransform _choicesContainer;

        // Minimalist Editorial Silence Timepiece
        private GameObject _silenceBarRoot;
        private Image _silenceRingFill;
        private Image _silenceHairlineFill;

        // Diegetic [E] Prompt & Hold-to-Act Editorial Gauge
        private TextMeshProUGUI _interactPromptText;
        private RectTransform _interactBadgeRt;
        private TextMeshProUGUI _holdLabelText;
        private Image _holdFillImg;

        // Literary Chapter Slip Day Transition Banner
        private CanvasGroup _dayTransGroup;
        private RectTransform _dayTransSlip;
        private TextMeshProUGUI _dayTransHeaderText;
        private TextMeshProUGUI _dayTransTempText;
        private Image _dayTransTempSeal;
        private TextMeshProUGUI _dayTransSublineText;
        private float _dayTransTimer;
        private bool _dayTransActive;
        private const float DayTransDuration = 3.60f;
        private const float DayTransFadeInDuration = 0.65f;
        private const float DayTransHoldDuration = 2.15f;
        private const float DayTransFadeOutDuration = 0.80f;

        // Title Screen
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _titlePromptText;

        // 1942 French Architectural Folding Algiers Street Map
        private Image _mapBoardBg;
        private GameObject _mapStreetArtRoot;
        private TextMeshProUGUI _calDayHeader;
        private TextMeshProUGUI _calTempBadge;
        private Image _calTempSealBg;
        private Image _calMercuryFill;
        private TextMeshProUGUI _calSlotsText;
        private readonly List<Image> _calSlotPips = new List<Image>();
        private RectTransform _calPinsRoot;
        private GameObject _prisonBarsOverlay;
        private Image _previewAccentBar;
        private TextMeshProUGUI _previewTitleText;
        private TextMeshProUGUI _previewNpcText;
        private TextMeshProUGUI _previewSummaryText;
        private TextMeshProUGUI _previewActionHintText;
        private GameObject _previewActionButtonsRoot;
        private Button _previewWalkBtn;
        private Button _previewFastTravelBtn;
        private CalendarCardSpec _activePreviewSpec;
        private Action _calendarOnClose;
        private readonly List<RectTransform> _pulsingPinRings = new List<RectTransform>();

        // Pause & Audio Settings
        private Slider _ambienceSlider;
        private Slider _sfxSlider;
        private TextMeshProUGUI _ambiencePctText;
        private TextMeshProUGUI _sfxPctText;
        private Action _onPauseResume;
        private Action _onPauseRestart;
        private Action<int> _onPauseJumpStage;
        private Action<float, float> _onPauseVolumeChanged;

        // Two-Column Archival Judicial Dossier
        private TextMeshProUGUI _dossierEndingTitle;
        private TextMeshProUGUI _dossierLeftText;
        private RectTransform _dossierStatsBarsRoot;
        private TextMeshProUGUI _dossierRightText;
        private ScrollRect _dossierScrollRect;

        // Active Choice Interactive Items (for gentle paper breath & hover spring animation)
        private sealed class ActiveChoiceVisual
        {
            public GameObject root;
            public RectTransform rt;
            public CanvasGroup group;
            public Image haloImg;
            public RectTransform liftedCornerRt;
            public Image shadowImg;
            public Image highlightRule;
            public TextMeshProUGUI labelText;
            public ChoiceSpec spec;
            public ChoicePresentation mode;
            public int variant;
            public int index;
            public Vector2 basePos;
            public float baseAngle;
            public float hoverTarget;
            public float hoverCurrent;
            public float phase;
            public Vector2 size;
            public Color accentColor;
            public Color haloColor;
        }

        private readonly List<ActiveChoiceVisual> _activeChoiceVisuals = new List<ActiveChoiceVisual>();
        private readonly List<GameObject> _activeChoiceObjects = new List<GameObject>();
        private readonly List<TextMeshProUGUI> _heatShimmerTexts = new List<TextMeshProUGUI>();
        private readonly List<Action> _choiceCallbacks = new List<Action>();

        // =====================================================================
        // SIGNATURE CHOICE TRANSITION STATE MACHINE (TORN RIP + CARD FLIGHT)
        // =====================================================================
        private enum ChoiceTransitionMode
        {
            None,
            TornPaperRip,
            CardToSubtitleFlight
        }

        private sealed class PaperShredState
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public Vector2 vel;
            public float rot;
            public float rotSpeed;
            public float flutterPhase;
            public float flutterAmp;
            public float life;
            public float maxLife;
        }

        private ChoiceTransitionMode _transitionMode = ChoiceTransitionMode.None;
        private float _transitionTimer;
        private Action _pendingChoiceCallback;
        private readonly List<CanvasGroup> _fadingUnselectedGroups = new List<CanvasGroup>();
        private readonly List<RectTransform> _fadingUnselectedRts = new List<RectTransform>();
        private readonly List<Vector2> _fadingUnselectedStartPos = new List<Vector2>();

        // Mode A — Full-Screen Trapezoid Tear + Smoldering Ember Transition (V3 3.20s art-cinema breathing cadence)
        private const float TornRipDuration = 3.20f;
        private const float AnticipationDuration = 0.45f;
        private const float TearPhaseDuration = 1.05f;
        private const float BurnStartTime = 1.35f;
        private const float TornSettleDuration = 0.35f;
        private const float TornSkipReadyTime = 2.10f;
        private const float UnselectedFadeDuration = 0.45f;
        private GameObject _canvasTearOverlayObj;
        private RawImage _canvasTearRawImg;
        private Material _canvasTearMat;
        private RenderTexture _capturedSceneRt;
        private RectTransform _leadingStripRt;
        private CanvasGroup _leadingStripGroup;
        private Vector2 _leadingStripStartPos;
        private float _leadingStripStartAngle;
        private Color _tearPaperTint = PaperIvory;
        private Vector2 _tearChosenSize = new Vector2(544f, 102f);
        private int _tearChosenIndex;
        private float _tearStripCenterY = 0.5f;
        private float _tearStripHalfH = 0.052f;
        private float _tearSeed = 1.0f;
        private bool _tearShredsSpawned;
        private bool _emberParticlesSpawned;
        private bool _suppressCancelDuringCanvasTear;
        private readonly List<PaperShredState> _ripShreds = new List<PaperShredState>();

        private static readonly int ShaderPropTearProgress = Shader.PropertyToID("_TearProgress");
        private static readonly int ShaderPropBurnProgress = Shader.PropertyToID("_BurnProgress");
        private static readonly int ShaderPropStripCenterY = Shader.PropertyToID("_StripCenterY");
        private static readonly int ShaderPropStripHalfH = Shader.PropertyToID("_StripHalfH");
        private static readonly int ShaderPropFlareTop = Shader.PropertyToID("_FlareTop");
        private static readonly int ShaderPropFlareBot = Shader.PropertyToID("_FlareBot");
        private static readonly int ShaderPropSeed = Shader.PropertyToID("_Seed");

        // Mode B — CardToSubtitleFlight actors (V3 1.85s total: 0.75s flight + 1.10s serene hold)
        private const float CardFlightDuration = 0.75f;
        private const float CardHoldDuration = 1.10f;
        private GameObject _flyingCardObj;
        private RectTransform _flyingCardRt;
        private CanvasGroup _flyingCardBackingGroup;
        private CanvasGroup _flyingCardWholeGroup;
        private TextMeshProUGUI _flyingCardText;
        private Vector2 _cardStartPos;
        private Vector2 _cardTargetPos;
        private float _cardStartAngle;
        private Color _cardStartInkColor = IndigoInk;
        private string _cardSpokenFormatted;
        private bool _cardSettledIntoSubtitle;

        // Silence / Heat / Visibility state (V3: disable default hurried 9-11s timeouts; only explicit >= 30s courtroom pressure)
        private const float MinExplicitPressureSilenceSeconds = 30.0f;
        private Action _onSilenceExpired;
        private float _silenceDuration;
        private float _silenceElapsed;
        private float _currentSensoryHeat;
        private bool _silenceActive;

        private bool _isTitleVisible;
        private bool _isCalendarVisible;
        private bool _isDossierVisible;
        private bool _interactPromptRequested;
        private bool _holdPromptRequested;

        private void Awake()
        {
            if (Application.isPlaying)
            {
                BuildUI(targetCamera != null ? targetCamera : Camera.main);
            }
        }

        private void OnDestroy()
        {
            ReleaseCanvasTearResources();
            if (_canvasTearMat != null)
            {
                SafeDestroy(_canvasTearMat);
                _canvasTearMat = null;
            }
        }

        public void BuildUI(Camera mainCam)
        {
            targetCamera = mainCam;
            CancelActiveChoiceTransition();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name == "OutstanderCanvas")
                {
                    SafeDestroy(child);
                }
            }

            _hudSlotPips.Clear();
            _calSlotPips.Clear();
            _pulsingPinRings.Clear();
            _activeChoiceVisuals.Clear();
            _activeChoiceObjects.Clear();
            _heatShimmerTexts.Clear();
            _choiceCallbacks.Clear();

            var canvasGo = new GameObject("OutstanderCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = mainCam;
            _canvas.planeDistance = 0.35f;
            _canvas.sortingOrder = 50;
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildEditorialGameplayHud(canvasGo.transform);
            BuildEndingCinematicOverlay(canvasGo.transform);
            BuildInteractAndHoldPrompts(canvasGo.transform);
            BuildDayTransitionBanner(canvasGo.transform);
            BuildAlgiersEventMapOverlay(canvasGo.transform);
            BuildDossierOverlay(canvasGo.transform);
            BuildPauseOverlay(canvasGo.transform);
            BuildTitleOverlay(canvasGo.transform);

            _isTitleVisible = false;
            _isCalendarVisible = false;
            _isDossierVisible = false;
            IsPauseMenuOpen = false;
            _interactPromptRequested = false;
            _holdPromptRequested = false;
            _hudChromeVisible = true;
            _freeExplorationMode = false;
            _hudPipsRequested = false;
            _endingOverlayVisible = false;
            // Pre-warm the full-screen trapezoid tear & ember material at startup to avoid first-click Metal shader hitch
            GetOrCreateCanvasTearMaterial();
            RefreshLayerVisibility();
        }

        // =====================================================================
        // 1. EDITORIAL STATIONERY GAMEPLAY HUD (ZERO BLACK SLABS)
        // =====================================================================

        private void BuildEditorialGameplayHud(Transform root)
        {
            _letterboxGroup = new GameObject("EditorialGameplayHUD");
            _letterboxGroup.transform.SetParent(root, false);
            var hudRect = _letterboxGroup.AddComponent<RectTransform>();
            StretchFull(hudRect);

            // --- WHISPER-SOFT FEATHERED BOTTOM ATMOSPHERIC SCRIM (MAX ALPHA 0.38, ZERO BAR LOOK) ---
            _subtitleScrimImg = CJKFontProvider.CreateShape("FeatheredSubtitleScrim", _letterboxGroup.transform, CJKFontProvider.GetBottomScrimSprite(), Color.white);
            _subtitleScrimImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            _subtitleScrimImg.rectTransform.anchorMax = new Vector2(1f, 0.27f);
            _subtitleScrimImg.rectTransform.offsetMin = _subtitleScrimImg.rectTransform.offsetMax = Vector2.zero;
            _subtitleScrimImg.gameObject.SetActive(false);

            // --- TOP-LEFT FOLDED COTTON-PAPER DATE & WEATHER BOOKMARK ---
            var bookmarkAnchor = new GameObject("EditorialDateBookmark");
            _hudBookmarkRoot = bookmarkAnchor;
            bookmarkAnchor.transform.SetParent(_letterboxGroup.transform, false);
            var bRt = bookmarkAnchor.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(36f, -24f);
            bRt.sizeDelta = new Vector2(468f, 108f);

            var cardGo = new GameObject("BookmarkSlip");
            cardGo.transform.SetParent(bRt, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0f, 1f);
            cardRt.anchorMax = new Vector2(0f, 1f);
            cardRt.pivot = new Vector2(0f, 1f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(436f, 56f);

            // Soft layered paper shadow
            CJKFontProvider.CreateSoftShadow("BookmarkShadow", cardRt, SoftShadowUmber, new Vector2(12f, 12f), new Vector2(4f, -6f));

            // Warm handmade cotton paper slip
            var paperBg = CJKFontProvider.CreatePaperPanel("BookmarkPaper", cardRt, PaperIvory);
            paperBg.raycastTarget = false;
            StretchFull(paperBg.rectTransform);

            // Subtle 1px inset editorial hairline frame
            AddInsetHairlineFrame(paperBg.rectTransform, IndigoHairline, 4f, 1f);

            // Refined 3.5px left Terracotta bookbinding spine
            var spine = CJKFontProvider.CreatePanel("BookmarkSpine", paperBg.transform, TerracottaFoil);
            spine.raycastTarget = false;
            spine.rectTransform.anchorMin = new Vector2(0f, 0f);
            spine.rectTransform.anchorMax = new Vector2(0f, 1f);
            spine.rectTransform.pivot = new Vector2(0f, 0.5f);
            spine.rectTransform.sizeDelta = new Vector2(4f, 0f);

            _hudDateText = CJKFontProvider.CreateText("HudDateText", paperBg.transform, "序章 · 马朗戈养老院", 21.5f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _hudDateText.fontStyle = FontStyles.Bold;
            _hudDateText.characterSpacing = 1.6f;
            _hudDateText.textWrappingMode = TextWrappingModes.NoWrap;
            _hudDateText.overflowMode = TextOverflowModes.Ellipsis;
            _hudDateText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hudDateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _hudDateText.rectTransform.offsetMin = new Vector2(18f, 2f);
            _hudDateText.rectTransform.offsetMax = new Vector2(-114f, -2f);

            // Vertical hairline divider before weather seal
            var div = CJKFontProvider.CreatePanel("TempDivider", paperBg.transform, IndigoHairline);
            _hudTempDividerObj = div.gameObject;
            div.raycastTarget = false;
            div.rectTransform.anchorMin = new Vector2(1f, 0.22f);
            div.rectTransform.anchorMax = new Vector2(1f, 0.78f);
            div.rectTransform.pivot = new Vector2(1f, 0.5f);
            div.rectTransform.anchoredPosition = new Vector2(-104f, 0f);
            div.rectTransform.sizeDelta = new Vector2(1f, 0f);

            // Minimalist circular terracotta/gold temperature wax dot + single-line temperature figure
            _hudTempSealImg = CJKFontProvider.CreateShape("TempDot", paperBg.transform, CJKFontProvider.GetCircleSprite(), TerracottaFoil);
            _hudTempSealImg.rectTransform.anchorMin = _hudTempSealImg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _hudTempSealImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _hudTempSealImg.rectTransform.anchoredPosition = new Vector2(-89f, 0f);
            _hudTempSealImg.rectTransform.sizeDelta = new Vector2(10f, 10f);

            _hudTempText = CJKFontProvider.CreateText("HudTempText", paperBg.transform, "32°C", 19.5f, IndigoInk, TextAlignmentOptions.MidlineRight);
            _hudTempText.fontStyle = FontStyles.Bold;
            _hudTempText.characterSpacing = 0.5f;
            _hudTempText.textWrappingMode = TextWrappingModes.NoWrap;
            _hudTempText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _hudTempText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _hudTempText.rectTransform.pivot = new Vector2(1f, 0.5f);
            _hudTempText.rectTransform.anchoredPosition = new Vector2(-14f, 0f);
            _hudTempText.rectTransform.sizeDelta = new Vector2(72f, 0f);

            // Understated Daily Action Pips beneath bookmark (Algiers calendar days)
            _hudPipsRow = new GameObject("HudActionPips");
            _hudPipsRow.transform.SetParent(bRt, false);
            var pipsRt = _hudPipsRow.AddComponent<RectTransform>();
            pipsRt.anchorMin = new Vector2(0f, 1f);
            pipsRt.anchorMax = new Vector2(0f, 1f);
            pipsRt.pivot = new Vector2(0f, 1f);
            pipsRt.anchoredPosition = new Vector2(6f, -64f);
            pipsRt.sizeDelta = new Vector2(260f, 24f);

            var pipsLabel = CJKFontProvider.CreateText("PipsLabel", pipsRt, "今日行动", 16.5f, SubtitleIvory, TextAlignmentOptions.MidlineLeft, openAirOutline: true);
            pipsLabel.characterSpacing = 1.5f;
            pipsLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            pipsLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
            pipsLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            pipsLabel.rectTransform.anchoredPosition = Vector2.zero;
            pipsLabel.rectTransform.sizeDelta = new Vector2(76f, 24f);

            for (int i = 0; i < 3; i++)
            {
                var pip = CJKFontProvider.CreateShape($"SlotPip_{i}", pipsRt, CJKFontProvider.GetCircleSprite(), PaperIvory);
                pip.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                pip.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                pip.rectTransform.anchoredPosition = new Vector2(90f + i * 22f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(12f, 12f);
                _hudSlotPips.Add(pip);
            }
            _hudPipsRow.SetActive(false);

            // Open-air Gaze / Scene Context Indicator (outlined ivory, ZERO dark box!)
            _gazeHintText = CJKFontProvider.CreateText("GazeHint", _letterboxGroup.transform, "", 18.5f, new Color(0.99f, 0.97f, 0.93f, 0.94f), TextAlignmentOptions.Left, openAirOutline: true);
            _gazeHintText.characterSpacing = 1.0f;
            var gazeRt = _gazeHintText.rectTransform;
            gazeRt.anchorMin = new Vector2(0f, 1f);
            gazeRt.anchorMax = new Vector2(0f, 1f);
            gazeRt.pivot = new Vector2(0f, 1f);
            gazeRt.anchoredPosition = new Vector2(40f, -118f);
            gazeRt.sizeDelta = new Vector2(700f, 34f);

            // Top-right understated open-air key legend
            var keyHint = CJKFontProvider.CreateText("KeyLegend", _letterboxGroup.transform, "[M] / [Tab]  阿尔及尔地图      [Esc]  菜单设置", 17.5f, new Color(0.99f, 0.97f, 0.93f, 0.88f), TextAlignmentOptions.Right, openAirOutline: true);
            _hudKeyLegendObj = keyHint.gameObject;
            keyHint.characterSpacing = 1.2f;
            var khRt = keyHint.rectTransform;
            khRt.anchorMin = new Vector2(1f, 1f);
            khRt.anchorMax = new Vector2(1f, 1f);
            khRt.pivot = new Vector2(1f, 1f);
            khRt.anchoredPosition = new Vector2(-36f, -28f);
            khRt.sizeDelta = new Vector2(460f, 32f);

            // --- DIEGETIC CENTER RETICLE (crisp ivory pinpoint + faint indigo rim) ---
            var reticleHalo = CJKFontProvider.CreateShape("ReticleHalo", _letterboxGroup.transform, CJKFontProvider.GetCircleSprite(), new Color(0.09f, 0.14f, 0.24f, 0.36f));
            _hudReticleHaloObj = reticleHalo.gameObject;
            reticleHalo.rectTransform.anchorMin = reticleHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticleHalo.rectTransform.sizeDelta = new Vector2(9f, 9f);

            var reticleDot = CJKFontProvider.CreateShape("ReticleDot", _letterboxGroup.transform, CJKFontProvider.GetCircleSprite(), SubtitleIvory);
            _hudReticleDotObj = reticleDot.gameObject;
            reticleDot.rectTransform.anchorMin = reticleDot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticleDot.rectTransform.sizeDelta = new Vector2(5f, 5f);

            // --- OPEN-AIR FLOATING LITERARY SUBTITLES ---
            var subAnchor = new GameObject("OpenAirSubtitleAnchor");
            subAnchor.transform.SetParent(_letterboxGroup.transform, false);
            _subtitleRect = subAnchor.AddComponent<RectTransform>();
            _subtitleRect.anchorMin = new Vector2(0.12f, 0.042f);
            _subtitleRect.anchorMax = new Vector2(0.88f, 0.21f);
            _subtitleRect.offsetMin = _subtitleRect.offsetMax = Vector2.zero;
            _subtitleGroup = subAnchor.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 1f;

            // Delicate 2px Antique Gold vertical editorial rule beside active subtitle
            var accentLine = CJKFontProvider.CreatePanel("SubtitleGoldHairline", _subtitleRect, AntiqueGold);
            accentLine.raycastTarget = false;
            accentLine.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            accentLine.rectTransform.anchorMax = new Vector2(0f, 0.86f);
            accentLine.rectTransform.pivot = new Vector2(0f, 0.5f);
            accentLine.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
            accentLine.rectTransform.sizeDelta = new Vector2(2.2f, 0f);

            var accentFinial = CJKFontProvider.CreateShape("SubtitleFinial", accentLine.transform, CJKFontProvider.GetDiamondSprite(), AntiqueGold);
            accentFinial.rectTransform.anchorMin = accentFinial.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            accentFinial.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            accentFinial.rectTransform.sizeDelta = new Vector2(7f, 7f);

            _subtitleAccentBar = accentLine.gameObject;
            _subtitleAccentBar.SetActive(false);

            _subtitleText = CJKFontProvider.CreateText("SubtitleText", _subtitleRect, "", 27f, SubtitleIvory, TextAlignmentOptions.BottomLeft, openAirOutline: true);
            _subtitleText.fontStyle = FontStyles.Bold;
            _subtitleText.lineSpacing = 11f;
            _subtitleText.characterSpacing = 0.8f;
            StretchFull(_subtitleText.rectTransform);

            // --- RIGHT-SIDE EDITORIAL CHOICE COMPOSITION CLUSTER (TORN PAPER / TACTILE CARDS) ---
            var clusterGo = new GameObject("EditorialChoiceCluster");
            clusterGo.transform.SetParent(_letterboxGroup.transform, false);
            _choiceClusterRoot = clusterGo.AddComponent<RectTransform>();
            _choiceClusterRoot.anchorMin = new Vector2(0.515f, 0.16f);
            _choiceClusterRoot.anchorMax = new Vector2(0.965f, 0.80f);
            _choiceClusterRoot.offsetMin = _choiceClusterRoot.offsetMax = Vector2.zero;

            var choicesGo = new GameObject("ChoiceItemsContainer");
            choicesGo.transform.SetParent(_choiceClusterRoot, false);
            _choicesContainer = choicesGo.AddComponent<RectTransform>();
            StretchFull(_choicesContainer);

            // --- WHISPER-THIN MINIMALIST SILENCE TIMEPIECE (TOP-RIGHT OF CHOICE CLUSTER) ---
            var silRootGo = new GameObject("SilenceTimepiece");
            silRootGo.transform.SetParent(_choiceClusterRoot, false);
            _silenceBarRoot = silRootGo;
            var silRt = silRootGo.AddComponent<RectTransform>();
            silRt.anchorMin = silRt.anchorMax = new Vector2(1f, 1f);
            silRt.pivot = new Vector2(1f, 1f);
            silRt.anchoredPosition = new Vector2(-18f, 22f);
            silRt.sizeDelta = new Vector2(210f, 36f);

            var ringTrack = CJKFontProvider.CreateShape("TimepieceTrack", silRt, CJKFontProvider.GetEditorialRingSprite(), new Color(0.98f, 0.96f, 0.90f, 0.28f));
            ringTrack.rectTransform.anchorMin = ringTrack.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            ringTrack.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ringTrack.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
            ringTrack.rectTransform.sizeDelta = new Vector2(28f, 28f);

            _silenceRingFill = CJKFontProvider.CreateShape("TimepieceArc", ringTrack.transform, CJKFontProvider.GetEditorialRingSprite(), AntiqueGold);
            _silenceRingFill.type = Image.Type.Filled;
            _silenceRingFill.fillMethod = Image.FillMethod.Radial360;
            _silenceRingFill.fillOrigin = (int)Image.Origin360.Top;
            _silenceRingFill.fillClockwise = false;
            _silenceRingFill.fillAmount = 1f;
            StretchFull(_silenceRingFill.rectTransform);

            var silLabel = CJKFontProvider.CreateText("SilenceHint", silRt, "沉默 · 凝视", 15.5f, SubtitleIvory, TextAlignmentOptions.MidlineRight, openAirOutline: true);
            silLabel.characterSpacing = 2.2f;
            silLabel.rectTransform.anchorMin = new Vector2(0f, 0.34f);
            silLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            silLabel.rectTransform.offsetMin = Vector2.zero;
            silLabel.rectTransform.offsetMax = new Vector2(-38f, 0f);

            var hairTrack = CJKFontProvider.CreatePanel("SilenceHairlineTrack", silRt, new Color(0.98f, 0.96f, 0.90f, 0.22f));
            hairTrack.raycastTarget = false;
            hairTrack.rectTransform.anchorMin = new Vector2(0.18f, 0.16f);
            hairTrack.rectTransform.anchorMax = new Vector2(1f, 0.16f);
            hairTrack.rectTransform.pivot = new Vector2(1f, 0.5f);
            hairTrack.rectTransform.offsetMin = new Vector2(0f, -0.75f);
            hairTrack.rectTransform.offsetMax = new Vector2(-38f, 0.75f);

            _silenceHairlineFill = CJKFontProvider.CreatePanel("SilenceHairlineFill", hairTrack.transform, AntiqueGold);
            _silenceHairlineFill.raycastTarget = false;
            StretchFull(_silenceHairlineFill.rectTransform);

            _silenceBarRoot.SetActive(false);
            _choiceClusterRoot.gameObject.SetActive(false);

            // --- FULL-CANVAS TRANSITION LAYER (TORN HALVES, PAPER SHREDS, FLYING CARD) ---
            var transGo = new GameObject("ChoiceTransitionOverlay");
            transGo.transform.SetParent(_letterboxGroup.transform, false);
            _choiceTransitionRoot = transGo.AddComponent<RectTransform>();
            StretchFull(_choiceTransitionRoot);
        }

        // =====================================================================
        // 1B. 3D ENDING CINEMATIC EDITORIAL LETTERBOX & LOWER-THIRD OVERLAY
        // =====================================================================

        private void BuildEndingCinematicOverlay(Transform root)
        {
            var overlayGo = new GameObject("EndingCinematicOverlay");
            overlayGo.transform.SetParent(root, false);
            _endingCinematicOverlay = overlayGo;
            var rt = overlayGo.AddComponent<RectTransform>();
            StretchFull(rt);

            _endingOverlayGroup = overlayGo.AddComponent<CanvasGroup>();
            _endingOverlayGroup.alpha = 1f;
            _endingOverlayGroup.interactable = false;
            _endingOverlayGroup.blocksRaycasts = false;

            // Understated editorial translucent-scrim top letterbox bar
            Color scrimBarCol = new Color(0.048f, 0.072f, 0.140f, 0.72f);
            Color goldHairlineCol = new Color(AntiqueGold.r, AntiqueGold.g, AntiqueGold.b, 0.45f);

            var topBar = CJKFontProvider.CreatePanel("EndingLetterboxTop", rt, scrimBarCol);
            topBar.raycastTarget = false;
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.905f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = topBar.rectTransform.offsetMax = Vector2.zero;

            var topRule = CJKFontProvider.CreatePanel("EndingTopRule", topBar.transform, goldHairlineCol);
            topRule.raycastTarget = false;
            topRule.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            topRule.rectTransform.anchorMax = new Vector2(0.94f, 0f);
            topRule.rectTransform.pivot = new Vector2(0.5f, 0f);
            topRule.rectTransform.sizeDelta = new Vector2(0f, 1f);

            // Soft feathered atmospheric gradient lifting gently above lower-third title
            var lowerScrim = CJKFontProvider.CreateShape("EndingLowerScrim", rt, CJKFontProvider.GetBottomScrimSprite(), Color.white);
            lowerScrim.raycastTarget = false;
            lowerScrim.rectTransform.anchorMin = new Vector2(0f, 0.135f);
            lowerScrim.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            lowerScrim.rectTransform.offsetMin = lowerScrim.rectTransform.offsetMax = Vector2.zero;

            // Understated editorial translucent-scrim bottom letterbox bar
            var botBar = CJKFontProvider.CreatePanel("EndingLetterboxBottom", rt, new Color(0.048f, 0.072f, 0.140f, 0.78f));
            botBar.raycastTarget = false;
            botBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            botBar.rectTransform.anchorMax = new Vector2(1f, 0.135f);
            botBar.rectTransform.offsetMin = botBar.rectTransform.offsetMax = Vector2.zero;

            var botRule = CJKFontProvider.CreatePanel("EndingBottomRule", botBar.transform, goldHairlineCol);
            botRule.raycastTarget = false;
            botRule.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            botRule.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            botRule.rectTransform.pivot = new Vector2(0.5f, 1f);
            botRule.rectTransform.sizeDelta = new Vector2(0f, 1f);

            // Centered lower-third ivory ending title
            _endingOverlayTitleText = CJKFontProvider.CreateText(
                "EndingOverlayTitle",
                rt,
                "",
                36f,
                SubtitleIvory,
                TextAlignmentOptions.Center,
                openAirOutline: true);
            _endingOverlayTitleText.fontStyle = FontStyles.Bold;
            _endingOverlayTitleText.characterSpacing = 3.2f;
            _endingOverlayTitleText.rectTransform.anchorMin = new Vector2(0.12f, 0.158f);
            _endingOverlayTitleText.rectTransform.anchorMax = new Vector2(0.88f, 0.242f);
            _endingOverlayTitleText.rectTransform.offsetMin = _endingOverlayTitleText.rectTransform.offsetMax = Vector2.zero;

            // Delicate centered antique-gold rule separating title and epigraph
            var midRule = CJKFontProvider.CreatePanel("EndingTitleDivider", rt, new Color(AntiqueGold.r, AntiqueGold.g, AntiqueGold.b, 0.72f));
            midRule.raycastTarget = false;
            _endingOverlayDividerObj = midRule.gameObject;
            midRule.rectTransform.anchorMin = new Vector2(0.41f, 0.148f);
            midRule.rectTransform.anchorMax = new Vector2(0.59f, 0.151f);
            midRule.rectTransform.offsetMin = midRule.rectTransform.offsetMax = Vector2.zero;

            // Centered lower-third ivory literary epigraph
            _endingOverlayEpigraphText = CJKFontProvider.CreateText(
                "EndingOverlayEpigraph",
                rt,
                "",
                21.5f,
                new Color(0.97f, 0.94f, 0.87f, 0.94f),
                TextAlignmentOptions.Center,
                openAirOutline: true);
            _endingOverlayEpigraphText.lineSpacing = 7f;
            _endingOverlayEpigraphText.characterSpacing = 1.4f;
            _endingOverlayEpigraphText.rectTransform.anchorMin = new Vector2(0.14f, 0.024f);
            _endingOverlayEpigraphText.rectTransform.anchorMax = new Vector2(0.86f, 0.132f);
            _endingOverlayEpigraphText.rectTransform.offsetMin = _endingOverlayEpigraphText.rectTransform.offsetMax = Vector2.zero;

            _endingCinematicOverlay.SetActive(false);
        }

        // =====================================================================
        // 2. DIEGETIC [E] STATIONERY STAMP & MINIMALIST HOLD-TO-ACT GAUGE
        // =====================================================================

        private void BuildInteractAndHoldPrompts(Transform root)
        {
            _interactPromptRoot = new GameObject("DiegeticInteractPrompt");
            _interactPromptRoot.transform.SetParent(root, false);
            var iRt = _interactPromptRoot.AddComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(26f, -20f);
            iRt.sizeDelta = new Vector2(430f, 44f);

            // Delicate hairline connector from center reticle
            var leadLine = CJKFontProvider.CreatePanel("ReticleConnector", iRt, new Color(0.99f, 0.97f, 0.93f, 0.78f));
            leadLine.raycastTarget = false;
            leadLine.rectTransform.anchorMin = leadLine.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            leadLine.rectTransform.pivot = new Vector2(0f, 0.5f);
            leadLine.rectTransform.anchoredPosition = new Vector2(-18f, 9f);
            leadLine.rectTransform.sizeDelta = new Vector2(20f, 1.2f);
            leadLine.rectTransform.localEulerAngles = new Vector3(0f, 0f, -26f);

            // Crisp cotton-ivory tactile key tile with hairline border
            var badgeHolder = new GameObject("KeyBadge");
            badgeHolder.transform.SetParent(iRt, false);
            _interactBadgeRt = badgeHolder.AddComponent<RectTransform>();
            _interactBadgeRt.anchorMin = _interactBadgeRt.anchorMax = new Vector2(0f, 0.5f);
            _interactBadgeRt.pivot = new Vector2(0.5f, 0.5f);
            _interactBadgeRt.anchoredPosition = new Vector2(17f, 0f);
            _interactBadgeRt.sizeDelta = new Vector2(32f, 32f);

            CJKFontProvider.CreateSoftShadow("KeyBadgeShadow", _interactBadgeRt, SoftShadowUmber, new Vector2(6f, 6f), new Vector2(2f, -3f));
            var keyPaper = CJKFontProvider.CreatePaperPanel("KeyBadgePaper", _interactBadgeRt, PaperIvory);
            keyPaper.raycastTarget = false;
            StretchFull(keyPaper.rectTransform);
            AddInsetHairlineFrame(keyPaper.rectTransform, IndigoInk, 2.5f, 1f);

            var keyE = CJKFontProvider.CreateText("KeyE", _interactBadgeRt, "E", 17.5f, IndigoInk, TextAlignmentOptions.Center);
            keyE.fontStyle = FontStyles.Bold;
            StretchFull(keyE.rectTransform);

            _interactPromptText = CJKFontProvider.CreateText("PromptLabel", iRt, "", 21.5f, SubtitleIvory, TextAlignmentOptions.MidlineLeft, openAirOutline: true);
            _interactPromptText.characterSpacing = 1.0f;
            _interactPromptText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _interactPromptText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _interactPromptText.rectTransform.offsetMin = new Vector2(44f, 0f);
            _interactPromptText.rectTransform.offsetMax = Vector2.zero;

            _interactPromptRoot.SetActive(false);

            // Minimalist Editorial Hold-Space Gauge (42C Beach Trigger & Chaplain Catharsis)
            _holdPromptRoot = new GameObject("HoldActionGauge");
            _holdPromptRoot.transform.SetParent(root, false);
            var hRt = _holdPromptRoot.AddComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.28f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(520f, 70f);

            _holdLabelText = CJKFontProvider.CreateText("HoldLabel", hRt, "[长按 空格键]", 22f, SubtitleIvory, TextAlignmentOptions.Center, graphicOutline: true);
            _holdLabelText.fontStyle = FontStyles.Bold;
            _holdLabelText.characterSpacing = 1.5f;
            _holdLabelText.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            _holdLabelText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _holdLabelText.rectTransform.offsetMin = _holdLabelText.rectTransform.offsetMax = Vector2.zero;

            var barTrack = CJKFontProvider.CreatePanel("HoldBarTrack", hRt, new Color(0.99f, 0.97f, 0.93f, 0.28f));
            barTrack.raycastTarget = false;
            barTrack.rectTransform.anchorMin = new Vector2(0.10f, 0.22f);
            barTrack.rectTransform.anchorMax = new Vector2(0.90f, 0.28f);
            barTrack.rectTransform.offsetMin = barTrack.rectTransform.offsetMax = Vector2.zero;

            _holdFillImg = CJKFontProvider.CreatePanel("HoldFill", barTrack.transform, AntiqueGold);
            _holdFillImg.raycastTarget = false;
            _holdFillImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            _holdFillImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            _holdFillImg.rectTransform.offsetMin = _holdFillImg.rectTransform.offsetMax = Vector2.zero;

            var leftCap = CJKFontProvider.CreateShape("HoldCapL", barTrack.transform, CJKFontProvider.GetDiamondSprite(), SubtitleIvory);
            leftCap.rectTransform.anchorMin = leftCap.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            leftCap.rectTransform.sizeDelta = new Vector2(10f, 10f);

            var rightCap = CJKFontProvider.CreateShape("HoldCapR", barTrack.transform, CJKFontProvider.GetDiamondSprite(), SubtitleIvory);
            rightCap.rectTransform.anchorMin = rightCap.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            rightCap.rectTransform.sizeDelta = new Vector2(10f, 10f);

            _holdPromptRoot.SetActive(false);
        }

        // =====================================================================
        // 3. FRENCH LITERARY CHAPTER SLIP — DAY / TEMPERATURE TRANSITION BANNER
        // =====================================================================

        private void BuildDayTransitionBanner(Transform root)
        {
            _dayTransitionRoot = new GameObject("EditorialDayTransition");
            _dayTransitionRoot.transform.SetParent(root, false);
            var dtRt = _dayTransitionRoot.AddComponent<RectTransform>();
            StretchFull(dtRt);

            _dayTransGroup = _dayTransitionRoot.AddComponent<CanvasGroup>();
            _dayTransGroup.interactable = false;
            _dayTransGroup.blocksRaycasts = false;
            _dayTransGroup.alpha = 0f;

            var slipGo = new GameObject("ChapterSlip");
            slipGo.transform.SetParent(dtRt, false);
            _dayTransSlip = slipGo.AddComponent<RectTransform>();
            _dayTransSlip.anchorMin = _dayTransSlip.anchorMax = new Vector2(0.5f, 0.72f);
            _dayTransSlip.pivot = new Vector2(0.5f, 0.5f);
            _dayTransSlip.sizeDelta = new Vector2(820f, 112f);

            CJKFontProvider.CreateSoftShadow("SlipShadow", _dayTransSlip, SoftShadowDeep, new Vector2(18f, 18f), new Vector2(0f, -10f));

            var paper = CJKFontProvider.CreatePaperPanel("SlipPaper", _dayTransSlip, PaperIvory);
            paper.raycastTarget = false;
            StretchFull(paper.rectTransform);
            AddInsetHairlineFrame(paper.rectTransform, IndigoHairline, 6f, 1f);

            // Top & bottom thin antique gold editorial rules
            var topGold = CJKFontProvider.CreatePanel("SlipTopRule", paper.transform, AntiqueGold);
            topGold.raycastTarget = false;
            topGold.rectTransform.anchorMin = new Vector2(0.03f, 0.92f);
            topGold.rectTransform.anchorMax = new Vector2(0.97f, 0.935f);
            topGold.rectTransform.offsetMin = topGold.rectTransform.offsetMax = Vector2.zero;

            var leftAccent = CJKFontProvider.CreatePanel("SlipLeftFoil", paper.transform, TerracottaFoil);
            leftAccent.raycastTarget = false;
            leftAccent.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftAccent.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftAccent.rectTransform.pivot = new Vector2(0f, 0.5f);
            leftAccent.rectTransform.sizeDelta = new Vector2(5f, 0f);

            _dayTransHeaderText = CJKFontProvider.CreateText("DayTransHeader", paper.transform, "六月第 3 日 · 周六", 34f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _dayTransHeaderText.fontStyle = FontStyles.Bold;
            _dayTransHeaderText.characterSpacing = 2.4f;
            _dayTransHeaderText.rectTransform.anchorMin = new Vector2(0.05f, 0.42f);
            _dayTransHeaderText.rectTransform.anchorMax = new Vector2(0.77f, 0.88f);
            _dayTransHeaderText.rectTransform.offsetMin = _dayTransHeaderText.rectTransform.offsetMax = Vector2.zero;

            _dayTransSublineText = CJKFontProvider.CreateText("DayTransSubline", paper.transform, "", 19.5f, IndigoInkSoft, TextAlignmentOptions.MidlineLeft);
            _dayTransSublineText.characterSpacing = 1.0f;
            _dayTransSublineText.rectTransform.anchorMin = new Vector2(0.05f, 0.12f);
            _dayTransSublineText.rectTransform.anchorMax = new Vector2(0.77f, 0.42f);
            _dayTransSublineText.rectTransform.offsetMin = _dayTransSublineText.rectTransform.offsetMax = Vector2.zero;

            // Circular wax/enamel temperature seal on the right
            _dayTransTempSeal = CJKFontProvider.CreateShape("DayTransTempSeal", paper.transform, CJKFontProvider.GetWaxSealSprite(), TerracottaFoil);
            _dayTransTempSeal.rectTransform.anchorMin = _dayTransTempSeal.rectTransform.anchorMax = new Vector2(0.89f, 0.5f);
            _dayTransTempSeal.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _dayTransTempSeal.rectTransform.sizeDelta = new Vector2(78f, 78f);

            var sealRing = CJKFontProvider.CreateShape("TempSealRing", _dayTransTempSeal.transform, CJKFontProvider.GetEditorialRingSprite(), PaperIvory);
            sealRing.rectTransform.anchorMin = sealRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sealRing.rectTransform.sizeDelta = new Vector2(66f, 66f);

            _dayTransTempText = CJKFontProvider.CreateText("DayTransTempText", _dayTransTempSeal.transform, "31°C", 23f, PaperIvory, TextAlignmentOptions.Center);
            _dayTransTempText.fontStyle = FontStyles.Bold;
            StretchFull(_dayTransTempText.rectTransform);

            _dayTransitionRoot.SetActive(false);
        }

        // =====================================================================
        // 4. 1942 FRENCH ARCHITECTURAL FOLDING ALGIERS STREET MAP (P5 LOGIC)
        // =====================================================================

        private void BuildAlgiersEventMapOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("AlgiersDistrictMapOverlay", root, MapIndigoVeil);
            _calendarOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Soft deep floating drop shadow beneath the folded archival map
            var boardHolder = new GameObject("ArchivalMapHolder");
            boardHolder.transform.SetParent(bg.transform, false);
            var holderRt = boardHolder.AddComponent<RectTransform>();
            holderRt.anchorMin = new Vector2(0.055f, 0.065f);
            holderRt.anchorMax = new Vector2(0.945f, 0.925f);
            holderRt.offsetMin = holderRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("MapBoardShadow", holderRt, SoftShadowDeep, new Vector2(22f, 22f), new Vector2(0f, -12f));

            // Archival 1942 Folding Cotton Map Board (with authentic fold creases!)
            _mapBoardBg = CJKFontProvider.CreateShape("AlgiersMapBoard", holderRt, CJKFontProvider.GetArchivalMapPaperSprite(), PaperArchival);
            _mapBoardBg.raycastTarget = true;
            var boardRt = _mapBoardBg.rectTransform;
            StretchFull(boardRt);

            // Double hairline cartographic border (outer indigo 1.5px + inner antique gold 1px)
            AddBorderFrame(boardRt, new Color(0.094f, 0.137f, 0.235f, 0.55f), 1.5f);
            AddInsetHairlineFrame(boardRt, new Color(0.788f, 0.573f, 0.180f, 0.45f), 8f, 1f);

            // Refined 1942 Algiers Architectural Cartography Artwork
            BuildAlgiersVectorMapArtwork(boardRt);

            // Interactive Brass-Ringed Enamel Pins Layer
            var pinsGo = new GameObject("DistrictEventPins");
            pinsGo.transform.SetParent(boardRt, false);
            _calPinsRoot = pinsGo.AddComponent<RectTransform>();
            StretchFull(_calPinsRoot);

            // Prison Collapse Bars Overlay (stark architectural Prussian blueprint + crimson/iron bars)
            var barsGo = new GameObject("PrisonCollapseOverlay");
            barsGo.transform.SetParent(boardRt, false);
            _prisonBarsOverlay = barsGo;
            var barsRt = barsGo.AddComponent<RectTransform>();
            StretchFull(barsRt);
            for (int i = 0; i < 8; i++)
            {
                float x = 0.06f + i * 0.125f;
                var bar = CJKFontProvider.CreatePanel($"PrisonBar_{i}", barsRt, i % 2 == 0 ? new Color(0.66f, 0.11f, 0.13f, 0.34f) : new Color(0.94f, 0.92f, 0.88f, 0.18f));
                bar.raycastTarget = false;
                bar.rectTransform.anchorMin = new Vector2(x, -0.02f);
                bar.rectTransform.anchorMax = new Vector2(x + 0.011f, 1.02f);
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            }
            _prisonBarsOverlay.SetActive(false);

            // --- TOP-LEFT ARCHIVAL FOLIO HEADER (DATE + MERCURY CAPILLARY + ACTION PIPS) ---
            var headerAnchor = new GameObject("EditorialMapHeader");
            headerAnchor.transform.SetParent(bg.transform, false);
            var hRt = headerAnchor.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.042f, 0.855f);
            hRt.anchorMax = new Vector2(0.60f, 0.965f);
            hRt.offsetMin = hRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("MapHeaderShadow", hRt, SoftShadowDeep, new Vector2(14f, 14f), new Vector2(4f, -7f));

            var hdrPaper = CJKFontProvider.CreatePaperPanel("MapHeaderPaper", hRt, PaperIvory);
            hdrPaper.raycastTarget = false;
            StretchFull(hdrPaper.rectTransform);
            AddInsetHairlineFrame(hdrPaper.rectTransform, IndigoHairline, 5f, 1f);

            var hdrSpine = CJKFontProvider.CreatePanel("MapHeaderSpine", hdrPaper.transform, TerracottaFoil);
            hdrSpine.raycastTarget = false;
            hdrSpine.rectTransform.anchorMin = new Vector2(0f, 0f);
            hdrSpine.rectTransform.anchorMax = new Vector2(0f, 1f);
            hdrSpine.rectTransform.pivot = new Vector2(0f, 0.5f);
            hdrSpine.rectTransform.sizeDelta = new Vector2(5f, 0f);

            _calDayHeader = CJKFontProvider.CreateText("MapDayHeader", hdrPaper.transform, "六月第 3 日 · 周六", 31f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _calDayHeader.fontStyle = FontStyles.Bold;
            _calDayHeader.characterSpacing = 1.8f;
            _calDayHeader.rectTransform.anchorMin = new Vector2(0.032f, 0.44f);
            _calDayHeader.rectTransform.anchorMax = new Vector2(0.56f, 0.92f);
            _calDayHeader.rectTransform.offsetMin = _calDayHeader.rectTransform.offsetMax = Vector2.zero;

            _calSlotsText = CJKFontProvider.CreateText("MapSlotsText", hdrPaper.transform, "今日行动", 17.5f, IndigoInkSoft, TextAlignmentOptions.MidlineLeft);
            _calSlotsText.fontStyle = FontStyles.Bold;
            _calSlotsText.characterSpacing = 1.5f;
            _calSlotsText.rectTransform.anchorMin = new Vector2(0.032f, 0.08f);
            _calSlotsText.rectTransform.anchorMax = new Vector2(0.24f, 0.42f);
            _calSlotsText.rectTransform.offsetMin = _calSlotsText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 3; i++)
            {
                var pip = CJKFontProvider.CreateShape($"MapPip_{i}", hdrPaper.transform, CJKFontProvider.GetCircleSprite(), IndigoInk);
                pip.rectTransform.anchorMin = new Vector2(0.155f, 0.25f);
                pip.rectTransform.anchorMax = new Vector2(0.155f, 0.25f);
                pip.rectTransform.anchoredPosition = new Vector2(i * 22f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(13f, 13f);
                _calSlotPips.Add(pip);
            }

            // Vertical divider before mercury weather block
            var hdrDiv = CJKFontProvider.CreatePanel("HdrDiv", hdrPaper.transform, IndigoHairline);
            hdrDiv.raycastTarget = false;
            hdrDiv.rectTransform.anchorMin = new Vector2(0.565f, 0.16f);
            hdrDiv.rectTransform.anchorMax = new Vector2(0.565f, 0.84f);
            hdrDiv.rectTransform.sizeDelta = new Vector2(1f, 0f);

            // Weather & Capillary Thermometer Block
            var tempBlock = new GameObject("MapWeatherBlock");
            tempBlock.transform.SetParent(hdrPaper.transform, false);
            var tbRt = tempBlock.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.585f, 0.12f);
            tbRt.anchorMax = new Vector2(0.97f, 0.88f);
            tbRt.offsetMin = tbRt.offsetMax = Vector2.zero;

            _calTempSealBg = CJKFontProvider.CreateShape("MapTempDot", tbRt, CJKFontProvider.GetCircleSprite(), TerracottaFoil);
            _calTempSealBg.rectTransform.anchorMin = _calTempSealBg.rectTransform.anchorMax = new Vector2(0.04f, 0.70f);
            _calTempSealBg.rectTransform.sizeDelta = new Vector2(12f, 12f);

            _calTempBadge = CJKFontProvider.CreateText("MapTempText", tbRt, "31°C · 阿尔及尔盛夏", 20.5f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _calTempBadge.fontStyle = FontStyles.Bold;
            _calTempBadge.characterSpacing = 1.0f;
            _calTempBadge.rectTransform.anchorMin = new Vector2(0.10f, 0.44f);
            _calTempBadge.rectTransform.anchorMax = new Vector2(0.98f, 0.94f);
            _calTempBadge.rectTransform.offsetMin = _calTempBadge.rectTransform.offsetMax = Vector2.zero;

            var thermTrack = CJKFontProvider.CreatePanel("MercuryTrack", tbRt, new Color(0.094f, 0.137f, 0.235f, 0.14f));
            thermTrack.raycastTarget = false;
            thermTrack.rectTransform.anchorMin = new Vector2(0.10f, 0.20f);
            thermTrack.rectTransform.anchorMax = new Vector2(0.95f, 0.30f);
            thermTrack.rectTransform.offsetMin = thermTrack.rectTransform.offsetMax = Vector2.zero;

            _calMercuryFill = CJKFontProvider.CreatePanel("MercuryFill", thermTrack.transform, TerracottaFoil);
            _calMercuryFill.raycastTarget = false;
            _calMercuryFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _calMercuryFill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            _calMercuryFill.rectTransform.offsetMin = _calMercuryFill.rectTransform.offsetMax = Vector2.zero;

            var thermBulb = CJKFontProvider.CreateShape("MercuryBulb", tbRt, CJKFontProvider.GetCircleSprite(), TerracottaFoil);
            thermBulb.rectTransform.anchorMin = thermBulb.rectTransform.anchorMax = new Vector2(0.075f, 0.25f);
            thermBulb.rectTransform.sizeDelta = new Vector2(14f, 14f);

            // --- TOP-RIGHT EDITORIAL CLOSE / RETURN TO STREET BUTTON ---
            var closeWrap = new GameObject("CloseMapWrap");
            closeWrap.transform.SetParent(bg.transform, false);
            var cwRt = closeWrap.AddComponent<RectTransform>();
            cwRt.anchorMin = new Vector2(0.765f, 0.888f);
            cwRt.anchorMax = new Vector2(0.952f, 0.952f);
            cwRt.offsetMin = cwRt.offsetMax = Vector2.zero;
            _closeMapBtnObj = closeWrap;

            CJKFontProvider.CreateSoftShadow("CloseMapShadow", cwRt, SoftShadowDeep, new Vector2(10f, 10f), new Vector2(3f, -5f));
            var closeBtnImg = CJKFontProvider.CreatePaperPanel("CloseMapBtn", cwRt, PaperIvory);
            StretchFull(closeBtnImg.rectTransform);
            AddInsetHairlineFrame(closeBtnImg.rectTransform, IndigoInk, 3.5f, 1f);

            var closeBtn = closeBtnImg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBtnImg;
            var closeColors = closeBtn.colors;
            closeColors.normalColor = PaperIvory;
            closeColors.highlightedColor = Palette.Hex("#EFE3C8");
            closeColors.pressedColor = Palette.Hex("#E3D2AE");
            closeBtn.colors = closeColors;
            closeBtn.onClick.AddListener(() =>
            {
                PlayUiTickSafe();
                var cb = _calendarOnClose;
                HideCalendar();
                cb?.Invoke();
            });

            var closeLbl = CJKFontProvider.CreateText("CloseMapLabel", closeBtnImg.transform, "[M]/[Tab]  回到街道行走", 19.5f, IndigoInk, TextAlignmentOptions.Center);
            closeLbl.fontStyle = FontStyles.Bold;
            closeLbl.characterSpacing = 1.2f;
            StretchFull(closeLbl.rectTransform);

            // --- BOTTOM-RIGHT ARCHIVAL COTTON-PAPER EVENT PREVIEW CARD ---
            var prevHolder = new GameObject("EventPreviewHolder");
            prevHolder.transform.SetParent(bg.transform, false);
            var phRt = prevHolder.AddComponent<RectTransform>();
            phRt.anchorMin = new Vector2(0.615f, 0.048f);
            phRt.anchorMax = new Vector2(0.958f, 0.292f);
            phRt.offsetMin = phRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("PreviewCardShadow", phRt, SoftShadowDeep, new Vector2(16f, 16f), new Vector2(4f, -8f));

            var previewCard = CJKFontProvider.CreatePaperPanel("EventPreviewCard", phRt, PaperIvory);
            StretchFull(previewCard.rectTransform);
            AddInsetHairlineFrame(previewCard.rectTransform, IndigoHairline, 6f, 1f);

            _previewAccentBar = CJKFontProvider.CreatePanel("PreviewAccentStripe", previewCard.transform, TerracottaFoil);
            _previewAccentBar.raycastTarget = false;
            _previewAccentBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            _previewAccentBar.rectTransform.anchorMax = new Vector2(0f, 1f);
            _previewAccentBar.rectTransform.pivot = new Vector2(0f, 0.5f);
            _previewAccentBar.rectTransform.sizeDelta = new Vector2(5f, 0f);

            _previewTitleText = CJKFontProvider.CreateText("PreviewTitle", previewCard.transform, "阿尔及尔滨海街区地图", 23f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _previewTitleText.fontStyle = FontStyles.Bold;
            _previewTitleText.characterSpacing = 1.2f;
            _previewTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.72f);
            _previewTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.93f);
            _previewTitleText.rectTransform.offsetMin = _previewTitleText.rectTransform.offsetMax = Vector2.zero;

            _previewNpcText = CJKFontProvider.CreateText("PreviewNpc", previewCard.transform, "悬停或点击地标查看事件", 17.5f, TerracottaFoil, TextAlignmentOptions.MidlineLeft);
            _previewNpcText.fontStyle = FontStyles.Bold;
            _previewNpcText.characterSpacing = 1.0f;
            _previewNpcText.rectTransform.anchorMin = new Vector2(0.05f, 0.56f);
            _previewNpcText.rectTransform.anchorMax = new Vector2(0.95f, 0.71f);
            _previewNpcText.rectTransform.offsetMin = _previewNpcText.rectTransform.offsetMax = Vector2.zero;

            var prevRule = CJKFontProvider.CreatePanel("PreviewRule", previewCard.transform, IndigoHairline);
            prevRule.raycastTarget = false;
            prevRule.rectTransform.anchorMin = new Vector2(0.05f, 0.545f);
            prevRule.rectTransform.anchorMax = new Vector2(0.95f, 0.550f);
            prevRule.rectTransform.offsetMin = prevRule.rectTransform.offsetMax = Vector2.zero;

            _previewSummaryText = CJKFontProvider.CreateText("PreviewSummary", previewCard.transform, "在地图上查看阿尔及尔今日可触发的人物与事件，点击标记后走近交互。", 17.0f, IndigoInkSoft, TextAlignmentOptions.TopLeft);
            _previewSummaryText.lineSpacing = 4.5f;
            _previewSummaryText.rectTransform.anchorMin = new Vector2(0.05f, 0.27f);
            _previewSummaryText.rectTransform.anchorMax = new Vector2(0.95f, 0.53f);
            _previewSummaryText.rectTransform.offsetMin = _previewSummaryText.rectTransform.offsetMax = Vector2.zero;

            _previewActionHintText = CJKFontProvider.CreateText("PreviewHint", previewCard.transform, "→ 点击地标标定步行，或快速前往对应街区", 15.5f, MediterraneanCobalt, TextAlignmentOptions.MidlineLeft);
            _previewActionHintText.fontStyle = FontStyles.Bold;
            _previewActionHintText.rectTransform.anchorMin = new Vector2(0.05f, 0.05f);
            _previewActionHintText.rectTransform.anchorMax = new Vector2(0.95f, 0.22f);
            _previewActionHintText.rectTransform.offsetMin = _previewActionHintText.rectTransform.offsetMax = Vector2.zero;

            // Compact dual action buttons inside preview card: [标定步行] + [快速前往]
            _previewActionButtonsRoot = new GameObject("PreviewActionButtons");
            _previewActionButtonsRoot.transform.SetParent(previewCard.transform, false);
            var actRt = _previewActionButtonsRoot.AddComponent<RectTransform>();
            actRt.anchorMin = new Vector2(0.05f, 0.055f);
            actRt.anchorMax = new Vector2(0.95f, 0.235f);
            actRt.offsetMin = actRt.offsetMax = Vector2.zero;

            var walkImg = CJKFontProvider.CreatePaperPanel("PreviewWalkBtn", actRt, PaperArchival);
            walkImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            walkImg.rectTransform.anchorMax = new Vector2(0.48f, 1f);
            walkImg.rectTransform.offsetMin = walkImg.rectTransform.offsetMax = Vector2.zero;
            AddInsetHairlineFrame(walkImg.rectTransform, IndigoInk, 2f, 1f);
            _previewWalkBtn = walkImg.gameObject.AddComponent<Button>();
            _previewWalkBtn.targetGraphic = walkImg;
            _previewWalkBtn.onClick.AddListener(() =>
            {
                if (_activePreviewSpec != null && !_activePreviewSpec.locked)
                {
                    PlayUiTickSafe();
                    _activePreviewSpec.onSelect?.Invoke();
                }
            });
            var walkLbl = CJKFontProvider.CreateText("WalkBtnLbl", walkImg.transform, "标定步行", 16f, IndigoInk, TextAlignmentOptions.Center);
            walkLbl.fontStyle = FontStyles.Bold;
            StretchFull(walkLbl.rectTransform);

            var ftImg = CJKFontProvider.CreatePaperPanel("PreviewFastTravelBtn", actRt, MediterraneanCobalt);
            ftImg.rectTransform.anchorMin = new Vector2(0.52f, 0f);
            ftImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            ftImg.rectTransform.offsetMin = ftImg.rectTransform.offsetMax = Vector2.zero;
            AddInsetHairlineFrame(ftImg.rectTransform, AntiqueGold, 2f, 1f);
            _previewFastTravelBtn = ftImg.gameObject.AddComponent<Button>();
            _previewFastTravelBtn.targetGraphic = ftImg;
            _previewFastTravelBtn.onClick.AddListener(() =>
            {
                if (_activePreviewSpec != null && !_activePreviewSpec.locked)
                {
                    PlayUiTickSafe();
                    if (_activePreviewSpec.onFastTravel != null) _activePreviewSpec.onFastTravel.Invoke();
                    else _activePreviewSpec.onSelect?.Invoke();
                }
            });
            var ftLbl = CJKFontProvider.CreateText("FastTravelBtnLbl", ftImg.transform, "快速前往", 16f, PaperIvory, TextAlignmentOptions.Center);
            ftLbl.fontStyle = FontStyles.Bold;
            StretchFull(ftLbl.rectTransform);

            _previewActionButtonsRoot.SetActive(false);

            _calendarOverlay.SetActive(false);
        }

        private void BuildAlgiersVectorMapArtwork(RectTransform boardRt)
        {
            var artGo = new GameObject("AlgiersVectorArtwork");
            artGo.transform.SetParent(boardRt, false);
            _mapStreetArtRoot = artGo;
            var artRt = artGo.AddComponent<RectTransform>();
            StretchFull(artRt);

            // Delicate 1942 French cartographer drafting grid (ultra-thin ink rules)
            Color gridCol = new Color(0.094f, 0.137f, 0.235f, 0.065f);
            for (int gx = 1; gx < 12; gx++)
            {
                var vl = CJKFontProvider.CreatePanel($"GridV_{gx}", artRt, gridCol);
                vl.raycastTarget = false;
                float x = gx / 12f;
                vl.rectTransform.anchorMin = new Vector2(x, 0.02f);
                vl.rectTransform.anchorMax = new Vector2(x, 0.98f);
                vl.rectTransform.sizeDelta = new Vector2(1f, 0f);
            }
            for (int gy = 1; gy < 7; gy++)
            {
                var hl = CJKFontProvider.CreatePanel($"GridH_{gy}", artRt, gridCol);
                hl.raycastTarget = false;
                float y = gy / 7f;
                hl.rectTransform.anchorMin = new Vector2(0.02f, y);
                hl.rectTransform.anchorMax = new Vector2(0.98f, y);
                hl.rectTransform.sizeDelta = new Vector2(0f, 1f);
            }

            // Mediterranean Bay watercolor-print wash (muted archival cerulean + turquoise coastal band)
            var seaDeep = CJKFontProvider.CreatePaperPanel("SeaDeep", artRt, Palette.Hex("#2B5C8F"));
            seaDeep.raycastTarget = false;
            seaDeep.rectTransform.anchorMin = new Vector2(0.01f, 0.855f);
            seaDeep.rectTransform.anchorMax = new Vector2(0.99f, 0.99f);
            seaDeep.rectTransform.offsetMin = seaDeep.rectTransform.offsetMax = Vector2.zero;

            var seaShore = CJKFontProvider.CreatePaperPanel("SeaTurquoise", artRt, Palette.Hex("#589BB4"));
            seaShore.raycastTarget = false;
            seaShore.rectTransform.anchorMin = new Vector2(0.01f, 0.745f);
            seaShore.rectTransform.anchorMax = new Vector2(0.99f, 0.862f);
            seaShore.rectTransform.offsetMin = seaShore.rectTransform.offsetMax = Vector2.zero;

            // Fine engraved coastline ink rule
            var shoreRule = CJKFontProvider.CreatePanel("ShorelineInk", artRt, new Color(0.094f, 0.137f, 0.235f, 0.45f));
            shoreRule.raycastTarget = false;
            shoreRule.rectTransform.anchorMin = new Vector2(0.01f, 0.743f);
            shoreRule.rectTransform.anchorMax = new Vector2(0.99f, 0.746f);
            shoreRule.rectTransform.offsetMin = shoreRule.rectTransform.offsetMax = Vector2.zero;

            // Delicate engraved wave hatching
            for (int w = 0; w < 5; w++)
            {
                var wave = CJKFontProvider.CreatePanel($"Wave_{w}", artRt, new Color(0.98f, 0.96f, 0.91f, 0.38f));
                wave.raycastTarget = false;
                float wx = 0.08f + w * 0.19f;
                wave.rectTransform.anchorMin = new Vector2(wx, 0.785f + (w % 2) * 0.032f);
                wave.rectTransform.anchorMax = new Vector2(wx + 0.09f, 0.788f + (w % 2) * 0.032f);
                wave.rectTransform.offsetMin = wave.rectTransform.offsetMax = Vector2.zero;
            }

            // West Bathing Jetty + Floating Raft & East Harbor Cargo Crane Pier jutting into the bay
            var westJetty = CJKFontProvider.CreatePaperPanel("WestBathingJetty", artRt, Palette.Hex("#DEC9A2"));
            westJetty.raycastTarget = false;
            westJetty.rectTransform.anchorMin = new Vector2(0.14f, 0.744f);
            westJetty.rectTransform.anchorMax = new Vector2(0.19f, 0.828f);
            westJetty.rectTransform.offsetMin = westJetty.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(westJetty.rectTransform, new Color(0.094f, 0.137f, 0.235f, 0.35f), 1f);

            var raftSquare = CJKFontProvider.CreatePaperPanel("FloatingRaftArt", artRt, Palette.Hex("#E7DBBF"));
            raftSquare.raycastTarget = false;
            raftSquare.rectTransform.anchorMin = new Vector2(0.095f, 0.805f);
            raftSquare.rectTransform.anchorMax = new Vector2(0.125f, 0.835f);
            raftSquare.rectTransform.offsetMin = raftSquare.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(raftSquare.rectTransform, new Color(0.094f, 0.137f, 0.235f, 0.35f), 1f);

            var pier = CJKFontProvider.CreatePaperPanel("HarborPier", artRt, Palette.Hex("#E7DBBF"));
            pier.raycastTarget = false;
            pier.rectTransform.anchorMin = new Vector2(0.81f, 0.744f);
            pier.rectTransform.anchorMax = new Vector2(0.91f, 0.812f);
            pier.rectTransform.offsetMin = pier.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(pier.rectTransform, new Color(0.094f, 0.137f, 0.235f, 0.35f), 1f);

            var seaLabel = CJKFontProvider.CreateText("SeaTitle", artRt, "MEDITERRANEE  ·  地中海贝尔库尔湾", 18.5f, PaperIvory, TextAlignmentOptions.Center);
            seaLabel.characterSpacing = 3.2f;
            seaLabel.rectTransform.anchorMin = new Vector2(0.28f, 0.780f);
            seaLabel.rectTransform.anchorMax = new Vector2(0.76f, 0.855f);
            seaLabel.rectTransform.offsetMin = seaLabel.rectTransform.offsetMax = Vector2.zero;

            // Harbor Promenade Boulevard (horizontal) + Central Rue de Lyon North-South Tramway Avenue!
            var mainRoad = CJKFontProvider.CreatePanel("MainBoulevard", artRt, new Color(0.89f, 0.82f, 0.67f, 0.75f));
            mainRoad.raycastTarget = false;
            mainRoad.rectTransform.anchorMin = new Vector2(0.02f, 0.675f);
            mainRoad.rectTransform.anchorMax = new Vector2(0.98f, 0.743f);
            mainRoad.rectTransform.offsetMin = mainRoad.rectTransform.offsetMax = Vector2.zero;

            var rueDeLyon = CJKFontProvider.CreatePanel("RueDeLyonAvenue", artRt, new Color(0.89f, 0.82f, 0.67f, 0.78f));
            rueDeLyon.raycastTarget = false;
            rueDeLyon.rectTransform.anchorMin = new Vector2(0.415f, 0.145f);
            rueDeLyon.rectTransform.anchorMax = new Vector2(0.515f, 0.743f);
            rueDeLyon.rectTransform.offsetMin = rueDeLyon.rectTransform.offsetMax = Vector2.zero;

            var tramTrack1 = CJKFontProvider.CreatePanel("TramTrack1", artRt, new Color(0.12f, 0.30f, 0.55f, 0.52f));
            tramTrack1.raycastTarget = false;
            tramTrack1.rectTransform.anchorMin = new Vector2(0.448f, 0.165f);
            tramTrack1.rectTransform.anchorMax = new Vector2(0.452f, 0.705f);
            tramTrack1.rectTransform.offsetMin = tramTrack1.rectTransform.offsetMax = Vector2.zero;

            var tramTrack2 = CJKFontProvider.CreatePanel("TramTrack2", artRt, new Color(0.78f, 0.29f, 0.17f, 0.58f));
            tramTrack2.raycastTarget = false;
            tramTrack2.rectTransform.anchorMin = new Vector2(0.464f, 0.165f);
            tramTrack2.rectTransform.anchorMax = new Vector2(0.468f, 0.705f);
            tramTrack2.rectTransform.offsetMin = tramTrack2.rectTransform.offsetMax = Vector2.zero;

            // West Old-Town Casbah Stepped Alley branching west to the West Bathing Jetty
            var casbahAlley = CJKFontProvider.CreatePanel("CasbahAlleyPath", artRt, new Color(0.89f, 0.82f, 0.68f, 0.68f));
            casbahAlley.raycastTarget = false;
            casbahAlley.rectTransform.anchorMin = new Vector2(0.145f, 0.425f);
            casbahAlley.rectTransform.anchorMax = new Vector2(0.415f, 0.478f);
            casbahAlley.rectTransform.offsetMin = casbahAlley.rectTransform.offsetMax = Vector2.zero;

            var casbahLegN = CJKFontProvider.CreatePanel("CasbahAlleyNorth", artRt, new Color(0.89f, 0.82f, 0.68f, 0.68f));
            casbahLegN.raycastTarget = false;
            casbahLegN.rectTransform.anchorMin = new Vector2(0.145f, 0.425f);
            casbahLegN.rectTransform.anchorMax = new Vector2(0.195f, 0.743f);
            casbahLegN.rectTransform.offsetMin = casbahLegN.rectTransform.offsetMax = Vector2.zero;

            // 6 Canonical 1:1 Camus Belcourt Districts
            CreateMapBlock(artRt, "Block_WestJetty",  new Vector2(0.035f, 0.515f), new Vector2(0.390f, 0.665f), new Color(0.24f, 0.56f, 0.66f, 0.18f), "⑤ 西港浴场栈桥 · 浮筏与喷泉");
            CreateMapBlock(artRt, "Block_OldTown",    new Vector2(0.035f, 0.165f), new Vector2(0.390f, 0.405f), new Color(0.82f, 0.65f, 0.30f, 0.24f), "⑥ 老城卡斯巴拱巷 · 煤油壁灯");
            CreateMapBlock(artRt, "Block_EastHarbor", new Vector2(0.545f, 0.560f), new Vector2(0.950f, 0.665f), new Color(0.15f, 0.32f, 0.56f, 0.18f), "⑤ 东港货运行 · 吊机码头与报刊亭");
            CreateMapBlock(artRt, "Block_Celeste",    new Vector2(0.545f, 0.415f), new Vector2(0.950f, 0.540f), new Color(0.22f, 0.62f, 0.64f, 0.20f), "③ 塞莱斯特餐馆 · 临窗露台");
            CreateMapBlock(artRt, "Block_CinemaBar",  new Vector2(0.545f, 0.295f), new Vector2(0.950f, 0.400f), new Color(0.85f, 0.50f, 0.30f, 0.22f), "④ 费尔南德尔影院 · 台球吧与杂货铺");
            CreateMapBlock(artRt, "Block_Meursault",  new Vector2(0.325f, 0.095f), new Vector2(0.605f, 0.225f), new Color(0.78f, 0.31f, 0.18f, 0.22f), "① 默尔索二楼公寓 · 外阶与铁艺阳台");

            // Minimalist Cartographic Compass & Edition Colophon (bottom-left)
            var compass = CJKFontProvider.CreateShape("CompassRing", artRt, CJKFontProvider.GetEditorialRingSprite(), new Color(0.094f, 0.137f, 0.235f, 0.36f));
            compass.rectTransform.anchorMin = compass.rectTransform.anchorMax = new Vector2(0.045f, 0.068f);
            compass.rectTransform.sizeDelta = new Vector2(36f, 36f);
            var compassN = CJKFontProvider.CreateText("CompassN", compass.transform, "N", 13f, IndigoInkSoft, TextAlignmentOptions.Center);
            compassN.fontStyle = FontStyles.Bold;
            StretchFull(compassN.rectTransform);

            var mapTag = CJKFontProvider.CreateText("DistrictStamp", artRt, "PLAN D'ALGER · 1942 · 贝尔库尔街区折叠手绘图", 15.5f, new Color(0.094f, 0.137f, 0.235f, 0.56f), TextAlignmentOptions.MidlineLeft);
            mapTag.characterSpacing = 2.0f;
            mapTag.rectTransform.anchorMin = new Vector2(0.070f, 0.036f);
            mapTag.rectTransform.anchorMax = new Vector2(0.55f, 0.095f);
            mapTag.rectTransform.offsetMin = mapTag.rectTransform.offsetMax = Vector2.zero;
        }

        private static void CreateMapBlock(RectTransform parent, string name, Vector2 min, Vector2 max, Color fill, string label)
        {
            var block = CJKFontProvider.CreatePanel(name, parent, fill);
            block.raycastTarget = false;
            block.rectTransform.anchorMin = min;
            block.rectTransform.anchorMax = max;
            block.rectTransform.offsetMin = block.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(block.rectTransform, new Color(0.094f, 0.137f, 0.235f, 0.26f), 1f);

            var lbl = CJKFontProvider.CreateText("BlockLabel", block.transform, label, 15.5f, new Color(0.094f, 0.137f, 0.235f, 0.66f), TextAlignmentOptions.BottomRight);
            lbl.characterSpacing = 0.8f;
            lbl.rectTransform.anchorMin = new Vector2(0.05f, 0.06f);
            lbl.rectTransform.anchorMax = new Vector2(0.95f, 0.46f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // 5. FRENCH LITERARY TITLE SCREEN (TRANSLUCENT MEDITERRANEAN DUSK VEIL)
        // =====================================================================

        private void BuildTitleOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("TitleOverlay", root, new Color(0.075f, 0.118f, 0.228f, 0.44f));
            _titleOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Refined double antique-gold editorial rules framing the Gallimard title block
            var topRule = CJKFontProvider.CreatePanel("TitleTopRule", bg.transform, new Color(0.788f, 0.573f, 0.180f, 0.72f));
            topRule.raycastTarget = false;
            topRule.rectTransform.anchorMin = new Vector2(0.32f, 0.745f);
            topRule.rectTransform.anchorMax = new Vector2(0.68f, 0.747f);
            topRule.rectTransform.offsetMin = topRule.rectTransform.offsetMax = Vector2.zero;

            var midRule = CJKFontProvider.CreatePanel("TitleMidRule", bg.transform, new Color(0.788f, 0.573f, 0.180f, 0.80f));
            midRule.raycastTarget = false;
            midRule.rectTransform.anchorMin = new Vector2(0.36f, 0.455f);
            midRule.rectTransform.anchorMax = new Vector2(0.64f, 0.457f);
            midRule.rectTransform.offsetMin = midRule.rectTransform.offsetMax = Vector2.zero;

            var editionTag = CJKFontProvider.CreateText(
                "EditionTag",
                bg.transform,
                "L'ETRANGER  ·  ALGER  ·  JUIN",
                17f,
                new Color(0.95f, 0.88f, 0.74f, 0.86f),
                TextAlignmentOptions.Center,
                openAirOutline: true);
            editionTag.characterSpacing = 7.5f;
            editionTag.rectTransform.anchorMin = new Vector2(0.20f, 0.755f);
            editionTag.rectTransform.anchorMax = new Vector2(0.80f, 0.81f);
            editionTag.rectTransform.offsetMin = editionTag.rectTransform.offsetMax = Vector2.zero;

            _titleText = CJKFontProvider.CreateText(
                "OpeningQuote",
                bg.transform,
                "今天，妈妈死了。也许是在昨天，我不知道。\n\n<size=23><color=#EBD9B7>《局外人》交互式文学影像  ·  阿尔及尔盛夏</color></size>",
                42f,
                SubtitleIvory,
                TextAlignmentOptions.Center,
                graphicOutline: true);
            _titleText.lineSpacing = 12f;
            _titleText.characterSpacing = 1.6f;
            _titleText.rectTransform.anchorMin = new Vector2(0.10f, 0.46f);
            _titleText.rectTransform.anchorMax = new Vector2(0.90f, 0.74f);
            _titleText.rectTransform.offsetMin = _titleText.rectTransform.offsetMax = Vector2.zero;

            _titlePromptText = CJKFontProvider.CreateText(
                "StartPrompt",
                bg.transform,
                "按 空格键 或 点击画面进入盛夏",
                22.5f,
                PaperIvory,
                TextAlignmentOptions.Center,
                openAirOutline: true);
            _titlePromptText.characterSpacing = 4.2f;
            _titlePromptText.rectTransform.anchorMin = new Vector2(0.20f, 0.30f);
            _titlePromptText.rectTransform.anchorMax = new Vector2(0.80f, 0.40f);
            _titlePromptText.rectTransform.offsetMin = _titlePromptText.rectTransform.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // 6. ARCHIVAL COTTON STATIONERY PAUSE & AUDIO SETTINGS MODAL
        // =====================================================================

        private void BuildPauseOverlay(Transform root)
        {
            var veil = CJKFontProvider.CreatePanel("PauseOverlay", root, new Color(0.075f, 0.118f, 0.225f, 0.62f));
            _pauseOverlay = veil.gameObject;
            StretchFull(veil.rectTransform);

            var cardHolder = new GameObject("PauseCardHolder");
            cardHolder.transform.SetParent(veil.transform, false);
            var chRt = cardHolder.AddComponent<RectTransform>();
            chRt.anchorMin = chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.sizeDelta = new Vector2(740f, 575f);

            CJKFontProvider.CreateSoftShadow("PauseCardShadow", chRt, SoftShadowDeep, new Vector2(20f, 20f), new Vector2(0f, -12f));

            var card = CJKFontProvider.CreatePaperPanel("PauseCard", chRt, PaperIvory);
            StretchFull(card.rectTransform);
            AddBorderFrame(card.rectTransform, new Color(0.094f, 0.137f, 0.235f, 0.45f), 1.2f);
            AddInsetHairlineFrame(card.rectTransform, IndigoHairline, 8f, 1f);

            var leftSpine = CJKFontProvider.CreatePanel("PauseSpine", card.transform, TerracottaFoil);
            leftSpine.raycastTarget = false;
            leftSpine.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftSpine.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftSpine.rectTransform.pivot = new Vector2(0f, 0.5f);
            leftSpine.rectTransform.sizeDelta = new Vector2(5f, 0f);

            var hdrTitle = CJKFontProvider.CreateText("PauseTitle", card.transform, "暂停与声景  ·  PAUSE", 27f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            hdrTitle.fontStyle = FontStyles.Bold;
            hdrTitle.characterSpacing = 2.4f;
            hdrTitle.rectTransform.anchorMin = new Vector2(0.075f, 0.855f);
            hdrTitle.rectTransform.anchorMax = new Vector2(0.925f, 0.945f);
            hdrTitle.rectTransform.offsetMin = hdrTitle.rectTransform.offsetMax = Vector2.zero;

            var hdrRule = CJKFontProvider.CreatePanel("PauseHdrRule", card.transform, AntiqueGold);
            hdrRule.raycastTarget = false;
            hdrRule.rectTransform.anchorMin = new Vector2(0.075f, 0.845f);
            hdrRule.rectTransform.anchorMax = new Vector2(0.925f, 0.848f);
            hdrRule.rectTransform.offsetMin = hdrRule.rectTransform.offsetMax = Vector2.zero;

            // Resume Primary Button
            CreateEditorialButton(card.transform, "BtnResume", "继续体验  [Esc]", new Vector2(0.075f, 0.715f), new Vector2(0.925f, 0.81f), IndigoInk, PaperIvory, () =>
            {
                PlayUiTickSafe();
                SetPauseMenuVisible(false);
                _onPauseResume?.Invoke();
            });

            // Audio Sliders
            _ambienceSlider = CreateEditorialSlider(card.transform, "AmbienceSlider", "环境音景音量", 0.72f, 0.595f, out _ambiencePctText, val =>
            {
                if (_ambiencePctText != null) _ambiencePctText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                ApplyVolumeChange();
            });

            _sfxSlider = CreateEditorialSlider(card.transform, "SfxSlider", "纸张与交互音效", 0.85f, 0.470f, out _sfxPctText, val =>
            {
                if (_sfxPctText != null) _sfxPctText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                ApplyVolumeChange();
            });

            // Quick Chapter Jump Section
            var jumpHdr = CJKFontProvider.CreateText("JumpHeader", card.transform, "章节快速跳转", 18.5f, IndigoInkSoft, TextAlignmentOptions.MidlineLeft);
            jumpHdr.fontStyle = FontStyles.Bold;
            jumpHdr.characterSpacing = 2.0f;
            jumpHdr.rectTransform.anchorMin = new Vector2(0.075f, 0.355f);
            jumpHdr.rectTransform.anchorMax = new Vector2(0.925f, 0.415f);
            jumpHdr.rectTransform.offsetMin = jumpHdr.rectTransform.offsetMax = Vector2.zero;

            string[] stageNames = { "序章守灵", "阿尔及尔", "42°C 海滩", "木偶法庭" };
            for (int i = 0; i < stageNames.Length; i++)
            {
                int stageIdx = i;
                float x0 = 0.075f + i * 0.217f;
                float x1 = x0 + 0.198f;
                CreateEditorialButton(card.transform, $"BtnJump_{i}", stageNames[i], new Vector2(x0, 0.235f), new Vector2(x1, 0.330f), PaperArchival, IndigoInk, () =>
                {
                    PlayUiTickSafe();
                    SetPauseMenuVisible(false);
                    _onPauseJumpStage?.Invoke(stageIdx);
                }, borderColor: IndigoHairline);
            }

            // Restart Run Button
            CreateEditorialButton(card.transform, "BtnRestart", "重新开始人生轨迹", new Vector2(0.075f, 0.075f), new Vector2(0.925f, 0.170f), TerracottaFoil, PaperIvory, () =>
            {
                PlayUiTickSafe();
                SetPauseMenuVisible(false);
                _onPauseRestart?.Invoke();
            });

            _pauseOverlay.SetActive(false);
        }

        // =====================================================================
        // 7. TWO-COLUMN ARCHIVAL COTTON-PAPER POST-GAME JUDICIAL DOSSIER
        // =====================================================================

        private void BuildDossierOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("JudicialDossierOverlay", root, new Color(0.075f, 0.118f, 0.225f, 0.80f));
            _dossierOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Top Archival Folio Header Strip
            var titleWrap = new GameObject("DossierHeaderWrap");
            titleWrap.transform.SetParent(bg.transform, false);
            var twRt = titleWrap.AddComponent<RectTransform>();
            twRt.anchorMin = new Vector2(0.05f, 0.875f);
            twRt.anchorMax = new Vector2(0.95f, 0.962f);
            twRt.offsetMin = twRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("DossierTitleShadow", twRt, SoftShadowDeep, new Vector2(14f, 14f), new Vector2(0f, -8f));
            var titleRibbon = CJKFontProvider.CreatePaperPanel("DossierTitleRibbon", twRt, PaperIvory);
            titleRibbon.raycastTarget = false;
            StretchFull(titleRibbon.rectTransform);
            AddInsetHairlineFrame(titleRibbon.rectTransform, IndigoHairline, 5f, 1f);

            var stamp = CJKFontProvider.CreatePanel("JudicialStamp", titleRibbon.transform, CrimsonSeal);
            stamp.raycastTarget = false;
            stamp.rectTransform.anchorMin = new Vector2(0.015f, 0.18f);
            stamp.rectTransform.anchorMax = new Vector2(0.135f, 0.82f);
            stamp.rectTransform.offsetMin = stamp.rectTransform.offsetMax = Vector2.zero;
            AddInsetHairlineFrame(stamp.rectTransform, new Color(0.98f, 0.95f, 0.88f, 0.55f), 3f, 1f);
            var stampTxt = CJKFontProvider.CreateText("StampText", stamp.transform, "终审卷宗", 20f, PaperIvory, TextAlignmentOptions.Center);
            stampTxt.fontStyle = FontStyles.Bold;
            stampTxt.characterSpacing = 2.4f;
            StretchFull(stampTxt.rectTransform);

            _dossierEndingTitle = CJKFontProvider.CreateText("EndingTitle", titleRibbon.transform, "", 31f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            _dossierEndingTitle.fontStyle = FontStyles.Bold;
            _dossierEndingTitle.characterSpacing = 1.6f;
            _dossierEndingTitle.rectTransform.anchorMin = new Vector2(0.155f, 0.08f);
            _dossierEndingTitle.rectTransform.anchorMax = new Vector2(0.98f, 0.92f);
            _dossierEndingTitle.rectTransform.offsetMin = _dossierEndingTitle.rectTransform.offsetMax = Vector2.zero;

            // --- LEFT COLUMN (41% width): Hidden Psychological Trajectory & 6 NPC Bonds ---
            var leftWrap = new GameObject("DossierLeftWrap");
            leftWrap.transform.SetParent(bg.transform, false);
            var lwRt = leftWrap.AddComponent<RectTransform>();
            lwRt.anchorMin = new Vector2(0.05f, 0.145f);
            lwRt.anchorMax = new Vector2(0.455f, 0.852f);
            lwRt.offsetMin = lwRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("LeftSheetShadow", lwRt, SoftShadowDeep, new Vector2(14f, 14f), new Vector2(0f, -8f));
            var leftSheet = CJKFontProvider.CreatePaperPanel("DossierLeftSheet", lwRt, PaperArchival);
            StretchFull(leftSheet.rectTransform);
            AddInsetHairlineFrame(leftSheet.rectTransform, IndigoHairline, 6f, 1f);

            var leftHdr = CJKFontProvider.CreatePanel("LeftHeaderBar", leftSheet.transform, IndigoInk);
            leftHdr.raycastTarget = false;
            leftHdr.rectTransform.anchorMin = new Vector2(0f, 0.915f);
            leftHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftHdr.rectTransform.offsetMin = leftHdr.rectTransform.offsetMax = Vector2.zero;
            var leftHdrTxt = CJKFontProvider.CreateText("LeftHdrTxt", leftHdr.transform, "内在轨迹维度  &  六人群像终局", 20f, PaperIvory, TextAlignmentOptions.MidlineLeft);
            leftHdrTxt.fontStyle = FontStyles.Bold;
            leftHdrTxt.characterSpacing = 1.5f;
            leftHdrTxt.rectTransform.anchorMin = new Vector2(0.04f, 0f);
            leftHdrTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            leftHdrTxt.rectTransform.offsetMin = leftHdrTxt.rectTransform.offsetMax = Vector2.zero;

            // Visual hidden stats bars container (revealed ONLY here in post-game dossier!)
            var barsGo = new GameObject("HiddenStatsBars");
            barsGo.transform.SetParent(leftSheet.transform, false);
            _dossierStatsBarsRoot = barsGo.AddComponent<RectTransform>();
            _dossierStatsBarsRoot.anchorMin = new Vector2(0.045f, 0.62f);
            _dossierStatsBarsRoot.anchorMax = new Vector2(0.955f, 0.89f);
            _dossierStatsBarsRoot.offsetMin = _dossierStatsBarsRoot.offsetMax = Vector2.zero;

            _dossierLeftText = CJKFontProvider.CreateText("DossierLeftText", leftSheet.transform, "", 19.5f, IndigoInk, TextAlignmentOptions.TopLeft);
            _dossierLeftText.lineSpacing = 7f;
            _dossierLeftText.rectTransform.anchorMin = new Vector2(0.045f, 0.035f);
            _dossierLeftText.rectTransform.anchorMax = new Vector2(0.955f, 0.60f);
            _dossierLeftText.rectTransform.offsetMin = _dossierLeftText.rectTransform.offsetMax = Vector2.zero;

            // --- RIGHT COLUMN (51% width): Scrollable Micro-Interactions vs Prosecutor Distortion ---
            var rightWrap = new GameObject("DossierRightWrap");
            rightWrap.transform.SetParent(bg.transform, false);
            var rwRt = rightWrap.AddComponent<RectTransform>();
            rwRt.anchorMin = new Vector2(0.475f, 0.145f);
            rwRt.anchorMax = new Vector2(0.95f, 0.852f);
            rwRt.offsetMin = rwRt.offsetMax = Vector2.zero;

            CJKFontProvider.CreateSoftShadow("RightSheetShadow", rwRt, SoftShadowDeep, new Vector2(14f, 14f), new Vector2(0f, -8f));
            var rightSheet = CJKFontProvider.CreatePaperPanel("DossierRightSheet", rwRt, PaperIvory);
            StretchFull(rightSheet.rectTransform);
            AddInsetHairlineFrame(rightSheet.rectTransform, new Color(0.659f, 0.106f, 0.133f, 0.25f), 6f, 1f);

            var rightHdr = CJKFontProvider.CreatePanel("RightHeaderBar", rightSheet.transform, CrimsonSeal);
            rightHdr.raycastTarget = false;
            rightHdr.rectTransform.anchorMin = new Vector2(0f, 0.915f);
            rightHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightHdr.rectTransform.offsetMin = rightHdr.rectTransform.offsetMax = Vector2.zero;
            var rightHdrTxt = CJKFontProvider.CreateText("RightHdrTxt", rightHdr.transform, "客观微行为档案  vs  检察官荒诞定性（可滚动）", 20f, PaperIvory, TextAlignmentOptions.MidlineLeft);
            rightHdrTxt.fontStyle = FontStyles.Bold;
            rightHdrTxt.characterSpacing = 1.4f;
            rightHdrTxt.rectTransform.anchorMin = new Vector2(0.035f, 0f);
            rightHdrTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            rightHdrTxt.rectTransform.offsetMin = rightHdrTxt.rectTransform.offsetMax = Vector2.zero;

            var scrollGo = new GameObject("EvidenceScrollView");
            scrollGo.transform.SetParent(rightSheet.transform, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.025f, 0.03f);
            scrollRt.anchorMax = new Vector2(0.975f, 0.89f);
            scrollRt.offsetMin = scrollRt.offsetMax = Vector2.zero;
            _dossierScrollRect = scrollGo.AddComponent<ScrollRect>();
            _dossierScrollRect.horizontal = false;
            _dossierScrollRect.vertical = true;
            _dossierScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _dossierScrollRect.scrollSensitivity = 36f;

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollRt, false);
            var vpRt = viewportGo.AddComponent<RectTransform>();
            StretchFull(vpRt);
            viewportGo.AddComponent<RectMask2D>();
            var vpRay = viewportGo.AddComponent<Image>();
            vpRay.sprite = CJKFontProvider.GetSolidSprite();
            vpRay.color = new Color(1f, 1f, 1f, 0.002f);

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(vpRt, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 400f);

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 14, 10, 18);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _dossierRightText = CJKFontProvider.CreateText("DossierRightBody", contentRt, "", 19.5f, IndigoInk, TextAlignmentOptions.TopLeft);
            _dossierRightText.lineSpacing = 8f;

            _dossierScrollRect.viewport = vpRt;
            _dossierScrollRect.content = contentRt;

            // --- BOTTOM ACTION BAR ---
            CreateEditorialButton(bg.transform, "DossierRestartBtn", "重新开始人生轨迹  [R]", new Vector2(0.05f, 0.045f), new Vector2(0.31f, 0.115f), TerracottaFoil, PaperIvory, () =>
            {
                PlayUiTickSafe();
                _onPauseRestart?.Invoke();
            });

            string[] replayLabels = { "[1] 序章守灵", "[2] 阿尔及尔", "[3] 42°C 海滩", "[4] 木偶法庭" };
            for (int i = 0; i < replayLabels.Length; i++)
            {
                int idx = i;
                float x0 = 0.335f + i * 0.155f;
                CreateEditorialButton(bg.transform, $"DossierReplay_{i}", replayLabels[i], new Vector2(x0, 0.045f), new Vector2(x0 + 0.145f, 0.115f), PaperIvory, IndigoInk, () =>
                {
                    PlayUiTickSafe();
                    _onPauseJumpStage?.Invoke(idx);
                }, borderColor: AntiqueGold);
            }

            _dossierOverlay.SetActive(false);
        }

        // =====================================================================
        // PUBLIC API (PRESERVED + NEW CHOICE PRESENTATION MODES)
        // =====================================================================

        public void ShowTitle(bool visible)
        {
            if (visible)
            {
                CancelActiveChoiceTransition();
                _silenceActive = false;
                _isCalendarVisible = false;
                _isDossierVisible = false;
                _endingOverlayVisible = false;
                _freeExplorationMode = false;
                IsPauseMenuOpen = false;
            }
            _isTitleVisible = visible;
            ApplyGameplayChromeVisibility();
            RefreshLayerVisibility();
        }

        /// <summary>
        /// Toggles top-left bookmark/gaze/pips, key legend, reticle, and interact/hold prompts cleanly
        /// during 3D ending cinematics without hiding the canvas or breaking subtitles/dossier.
        /// </summary>
        public void SetGameplayHudChromeVisible(bool visible)
        {
            _hudChromeVisible = visible;
            ApplyGameplayChromeVisibility();
            RefreshLayerVisibility();
        }

        /// <summary>
        /// V3 Pure Free-Exploration HUD Mode:
        /// When freeExplore == true, hides bottom dialogue panel, choice cards, silence timepiece, and
        /// day-action pressure chrome completely, keeping ONLY the restrained French paper gaze tag [E] ...
        /// (plus pinpoint reticle) when looking at an interactable.
        /// </summary>
        public void SetFreeExplorationMode(bool freeExplore)
        {
            _freeExplorationMode = freeExplore;
            if (freeExplore)
            {
                _silenceActive = false;
            }
            ApplyGameplayChromeVisibility();
            RefreshLayerVisibility();
        }

        private void ApplyGameplayChromeVisibility()
        {
            bool showFullChrome = _hudChromeVisible && !_freeExplorationMode;
            if (_hudBookmarkRoot != null) _hudBookmarkRoot.SetActive(showFullChrome);
            if (_hudPipsRow != null) _hudPipsRow.SetActive(showFullChrome && _hudPipsRequested);
            if (_gazeHintText != null) _gazeHintText.gameObject.SetActive(showFullChrome);
            if (_hudKeyLegendObj != null) _hudKeyLegendObj.SetActive(showFullChrome);
            if (_hudReticleHaloObj != null) _hudReticleHaloObj.SetActive(_hudChromeVisible);
            if (_hudReticleDotObj != null) _hudReticleDotObj.SetActive(_hudChromeVisible);

            if (_freeExplorationMode)
            {
                if (_subtitleRect != null) _subtitleRect.gameObject.SetActive(false);
                if (_subtitleScrimImg != null) _subtitleScrimImg.gameObject.SetActive(false);
                if (_subtitleAccentBar != null) _subtitleAccentBar.SetActive(false);
                if (_choiceClusterRoot != null) _choiceClusterRoot.gameObject.SetActive(false);
                if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
            }
            else
            {
                if (_subtitleRect != null) _subtitleRect.gameObject.SetActive(true);
                bool hasText = _subtitleText != null && !string.IsNullOrWhiteSpace(_subtitleText.text);
                if (_subtitleScrimImg != null) _subtitleScrimImg.gameObject.SetActive(hasText);
                if (_subtitleAccentBar != null) _subtitleAccentBar.SetActive(hasText);
                bool hasChoices = _activeChoiceObjects.Count > 0;
                if (_choiceClusterRoot != null) _choiceClusterRoot.gameObject.SetActive(hasChoices);
                if (_silenceBarRoot != null) _silenceBarRoot.SetActive(_silenceActive && hasChoices);
            }
        }

        /// <summary>
        /// Displays or hides the understated editorial translucent-scrim letterbox + centered lower-third
        /// ivory title & epigraph overlay so full-screen 3D ending cinematography shines cleanly.
        /// </summary>
        public void ShowEndingCinematicOverlay(bool visible, string title = "", string epigraph = "", float alpha = 1f)
        {
            if (_endingCinematicOverlay == null && _canvas != null)
            {
                BuildEndingCinematicOverlay(_canvas.transform);
                if (_endingCinematicOverlay != null && _letterboxGroup != null)
                {
                    _endingCinematicOverlay.transform.SetSiblingIndex(_letterboxGroup.transform.GetSiblingIndex() + 1);
                }
            }

            _endingOverlayVisible = visible;
            if (_endingOverlayGroup != null)
            {
                _endingOverlayGroup.alpha = Mathf.Clamp01(alpha);
            }
            if (visible)
            {
                bool hasTitle = !string.IsNullOrWhiteSpace(title);
                bool hasEpigraph = !string.IsNullOrWhiteSpace(epigraph);
                if (_endingOverlayTitleText != null)
                {
                    _endingOverlayTitleText.text = title ?? "";
                    _endingOverlayTitleText.gameObject.SetActive(hasTitle);
                }
                if (_endingOverlayEpigraphText != null)
                {
                    _endingOverlayEpigraphText.text = epigraph ?? "";
                    _endingOverlayEpigraphText.gameObject.SetActive(hasEpigraph);
                }
                if (_endingOverlayDividerObj != null)
                {
                    _endingOverlayDividerObj.SetActive(hasTitle && hasEpigraph);
                }
            }
            RefreshLayerVisibility();
        }

        public void SetGazeIndicator(string label)
        {
            if (_gazeHintText != null)
            {
                _gazeHintText.text = label ?? "";
            }
        }

        public void SetHudDayInfo(string dayHeader, int tempC, int remainingSlots = -1)
        {
            UpdateBookmarkHeader(dayHeader, tempC);
            bool showPips = remainingSlots >= 0;
            _hudPipsRequested = showPips;
            if (_hudPipsRow != null)
            {
                _hudPipsRow.SetActive(showPips && _hudChromeVisible && !_freeExplorationMode);
                if (showPips)
                {
                    for (int i = 0; i < _hudSlotPips.Count; i++)
                    {
                        bool visiblePip = i < Mathf.Max(2, remainingSlots);
                        _hudSlotPips[i].gameObject.SetActive(visiblePip);
                        bool filled = i < remainingSlots;
                        _hudSlotPips[i].sprite = filled ? CJKFontProvider.GetCircleSprite() : CJKFontProvider.GetHollowCircleSprite();
                        _hudSlotPips[i].color = filled ? PaperIvory : new Color(0.98f, 0.96f, 0.90f, 0.45f);
                    }
                }
            }
        }

        private void UpdateBookmarkHeader(string dayHeader, int tempC)
        {
            bool isPrison = !string.IsNullOrEmpty(dayHeader) && dayHeader.Contains("铁窗");
            if (_hudDateText != null && !string.IsNullOrEmpty(dayHeader))
            {
                string display = isPrison ? dayHeader.Replace("失去日历的夏末", "重罪法庭") : dayHeader;
                _hudDateText.text = display;
                _hudDateText.rectTransform.offsetMax = isPrison ? new Vector2(-18f, -2f) : new Vector2(-114f, -2f);
            }
            if (_hudTempDividerObj != null) _hudTempDividerObj.SetActive(!isPrison);
            if (_hudTempSealImg != null)
            {
                _hudTempSealImg.gameObject.SetActive(!isPrison);
                _hudTempSealImg.color = GetHeatColor(tempC);
            }
            if (_hudTempText != null)
            {
                _hudTempText.gameObject.SetActive(!isPrison);
                _hudTempText.text = $"{tempC}°C";
            }
        }

        public void ShowSubtitleBeat(string speakerAndLine, IList<ChoiceSpec> choices, float sensoryHeat, float silenceSeconds = 0f, Action onSilence = null)
        {
            ChoicePresentation inferred = ChoicePresentation.TactileCard;
            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    if (choices[i] != null && choices[i].presentation == ChoicePresentation.TornPaper)
                    {
                        inferred = ChoicePresentation.TornPaper;
                        break;
                    }
                }
            }
            ShowSubtitleBeat(speakerAndLine, choices, sensoryHeat, inferred, silenceSeconds, onSilence);
        }

        public void ShowSubtitleBeat(
            string speakerAndLine,
            IList<ChoiceSpec> choices,
            float sensoryHeat,
            ChoicePresentation presentation,
            float silenceSeconds = 0f,
            Action onSilence = null)
        {
            if (!_suppressCancelDuringCanvasTear)
            {
                CancelActiveChoiceTransition();
            }

            _isTitleVisible = false;
            _isCalendarVisible = false;
            _isDossierVisible = false;

            if (_subtitleGroup != null) _subtitleGroup.alpha = 1f;
            if (_subtitleText != null)
            {
                _subtitleText.text = speakerAndLine ?? "";
            }
            bool hasText = !string.IsNullOrWhiteSpace(speakerAndLine);
            if (_subtitleAccentBar != null)
            {
                _subtitleAccentBar.SetActive(hasText);
            }
            if (_subtitleScrimImg != null)
            {
                _subtitleScrimImg.gameObject.SetActive(hasText);
            }

            _currentSensoryHeat = sensoryHeat;
            ClearChoices();

            bool hasChoices = choices != null && choices.Count > 0;
            if (_subtitleRect != null)
            {
                _subtitleRect.anchorMin = hasChoices ? new Vector2(0.055f, 0.042f) : new Vector2(0.12f, 0.042f);
                _subtitleRect.anchorMax = hasChoices ? new Vector2(0.50f, 0.235f) : new Vector2(0.88f, 0.215f);
            }

            if (_choiceClusterRoot != null)
            {
                _choiceClusterRoot.gameObject.SetActive(hasChoices);
            }

            if (hasChoices)
            {
                if (presentation == ChoicePresentation.TornPaper)
                {
                    BuildTornPaperChoices(choices);
                }
                else
                {
                    BuildTactileCardChoices(choices);
                }
            }

            // V3 Pacing: remove default hurried 9-11s silence auto-timeouts.
            // Only activate a calm courtroom pressure countdown when explicitly requested with >= 30f seconds;
            // otherwise wait patiently for the player without hurrying.
            bool allowPressureTimer = silenceSeconds >= MinExplicitPressureSilenceSeconds && onSilence != null && hasChoices;
            _silenceDuration = allowPressureTimer ? silenceSeconds : 0f;
            _silenceElapsed = 0f;
            _onSilenceExpired = allowPressureTimer ? onSilence : null;
            _silenceActive = allowPressureTimer;
            if (_silenceBarRoot != null)
            {
                _silenceBarRoot.SetActive(_silenceActive && hasChoices && !_freeExplorationMode);
                if (_silenceRingFill != null) _silenceRingFill.fillAmount = 1f;
                if (_silenceHairlineFill != null) _silenceHairlineFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            }

            ApplyGameplayChromeVisibility();
            RefreshLayerVisibility();
        }

        public void UpdateSubtitleTextOnly(string speakerAndLine)
        {
            if (_transitionMode != ChoiceTransitionMode.None) return;
            if (_subtitleText != null)
            {
                _subtitleText.text = speakerAndLine ?? "";
            }
            bool hasText = !string.IsNullOrWhiteSpace(speakerAndLine) && !_freeExplorationMode;
            if (_subtitleAccentBar != null) _subtitleAccentBar.SetActive(hasText);
            if (_subtitleScrimImg != null) _subtitleScrimImg.gameObject.SetActive(hasText);
        }

        public void ShowCalendar(HiddenNarrativeEngine engine, IList<CalendarCardSpec> cards, bool collapsedPrisonMode, Action onClose = null)
        {
            if (engine == null)
            {
                ShowCalendar("六月盛夏", 32, 1, cards, collapsedPrisonMode, onClose);
                return;
            }
            string header = collapsedPrisonMode
                ? $"铁窗第 {Mathf.Max(1, engine.PrisonMonth)} 个月 · 失去日历的夏末"
                : engine.GetDayWeekdayLabel();
            ShowCalendar(header, engine.CurrentTemperatureC, engine.RemainingSlotsToday, cards, collapsedPrisonMode, onClose);
        }

        public void ShowCalendar(string dayHeader, int tempC, int remainingSlots, IList<CalendarCardSpec> cards, bool isPrisonCollapse, Action onClose = null)
        {
            CancelActiveChoiceTransition();
            _silenceActive = false;
            _isCalendarVisible = true;
            _calendarOnClose = onClose;

            if (_closeMapBtnObj != null)
            {
                _closeMapBtnObj.SetActive(!isPrisonCollapse);
            }

            SetHudDayInfo(dayHeader, tempC, isPrisonCollapse ? -1 : remainingSlots);

            if (_mapBoardBg != null)
            {
                _mapBoardBg.color = isPrisonCollapse ? PrisonBlueprintBg : PaperArchival;
            }
            if (_mapStreetArtRoot != null)
            {
                _mapStreetArtRoot.SetActive(!isPrisonCollapse);
            }
            if (_prisonBarsOverlay != null)
            {
                _prisonBarsOverlay.SetActive(isPrisonCollapse);
            }

            if (_calDayHeader != null)
            {
                _calDayHeader.text = string.IsNullOrEmpty(dayHeader) ? "阿尔及尔盛夏" : dayHeader;
            }

            Color heatCol = isPrisonCollapse ? CrimsonSeal : GetHeatColor(tempC);
            if (_calTempSealBg != null) _calTempSealBg.color = heatCol;
            if (_calTempBadge != null)
            {
                _calTempBadge.text = isPrisonCollapse ? "铁窗 · 自由已剥夺" : $"{tempC}°C · 地中海晴";
            }
            if (_calMercuryFill != null)
            {
                float heatNorm = isPrisonCollapse ? 0.14f : Mathf.Clamp01(Mathf.InverseLerp(28f, 43f, tempC));
                _calMercuryFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.10f, heatNorm), 1f);
                _calMercuryFill.color = heatCol;
            }

            if (_calSlotsText != null)
            {
                _calSlotsText.text = isPrisonCollapse ? "铁窗无日程" : "今日行动";
            }
            for (int i = 0; i < _calSlotPips.Count; i++)
            {
                bool show = !isPrisonCollapse && i < Mathf.Max(2, remainingSlots);
                _calSlotPips[i].gameObject.SetActive(show);
                if (show)
                {
                    bool filled = i < remainingSlots;
                    _calSlotPips[i].sprite = filled ? CJKFontProvider.GetCircleSprite() : CJKFontProvider.GetHollowCircleSprite();
                    _calSlotPips[i].color = filled ? IndigoInk : new Color(0.094f, 0.137f, 0.235f, 0.34f);
                }
            }

            RebuildDistrictMapPins(cards, isPrisonCollapse);
            RefreshLayerVisibility();
        }

        public void HideCalendar()
        {
            _isCalendarVisible = false;
            _calendarOnClose = null;
            RefreshLayerVisibility();
        }

        public void ShowDossier(EndingId ending, HiddenNarrativeEngine engine)
        {
            ShowJudicialDossier(ending, engine);
        }

        public void ShowJudicialDossier(EndingId ending, HiddenNarrativeEngine engine)
        {
            CancelActiveChoiceTransition();
            _silenceActive = false;
            _isTitleVisible = false;
            _isCalendarVisible = false;
            _endingOverlayVisible = false;
            IsPauseMenuOpen = false;
            _isDossierVisible = true;

            if (_dossierEndingTitle != null)
            {
                _dossierEndingTitle.text = HiddenNarrativeEngine.GetEndingDisplayTitle(ending);
            }

            if (engine != null)
            {
                PopulateDossierHiddenStatsBars(engine);
                PopulateDossierColumns(engine);
            }

            if (_dossierScrollRect != null)
            {
                _dossierScrollRect.verticalNormalizedPosition = 1f;
            }

            RefreshLayerVisibility();
        }

        public void ShowInteractPrompt(string prompt)
        {
            bool valid = !string.IsNullOrWhiteSpace(prompt);
            _interactPromptRequested = valid;
            if (_interactPromptText != null && valid)
            {
                _interactPromptText.text = prompt;
            }
            RefreshLayerVisibility();
        }

        public void HideInteractPrompt()
        {
            _interactPromptRequested = false;
            RefreshLayerVisibility();
        }

        public void SetHoldActionPrompt(bool visible, string label = "", float progress01 = 0f)
        {
            _holdPromptRequested = visible;
            if (visible)
            {
                float p = Mathf.Clamp01(progress01);
                if (_holdLabelText != null)
                {
                    _holdLabelText.text = string.IsNullOrEmpty(label) ? "[长按 空格键]" : label;
                    _holdLabelText.color = Color.Lerp(SubtitleIvory, TerracottaFoil, p * 0.7f);
                }
                if (_holdFillImg != null)
                {
                    _holdFillImg.rectTransform.anchorMax = new Vector2(p, 1f);
                    _holdFillImg.color = Color.Lerp(AntiqueGold, CrimsonSeal, p);
                }
            }
            RefreshLayerVisibility();
        }

        public void ShowDayTransition(string dayHeader, int tempC, string subline)
        {
            UpdateBookmarkHeader(dayHeader, tempC);
            if (_dayTransitionRoot == null) return;

            if (_dayTransHeaderText != null) _dayTransHeaderText.text = dayHeader ?? "";
            if (_dayTransTempText != null) _dayTransTempText.text = $"{tempC}°C";
            if (_dayTransTempSeal != null) _dayTransTempSeal.color = GetHeatColor(tempC);
            if (_dayTransSublineText != null) _dayTransSublineText.text = subline ?? "";

            _dayTransTimer = 0f;
            _dayTransActive = true;
            _dayTransitionRoot.SetActive(true);
            if (_dayTransGroup != null) _dayTransGroup.alpha = 0f;
        }

        public void SetPauseMenuVisible(bool visible)
        {
            IsPauseMenuOpen = visible;
            if (visible)
            {
                var audio = GetAudioDirector();
                if (audio != null)
                {
                    if (_ambienceSlider != null) _ambienceSlider.SetValueWithoutNotify(audio.AmbienceVolume);
                    if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
                    if (_ambiencePctText != null) _ambiencePctText.text = $"{Mathf.RoundToInt(audio.AmbienceVolume * 100f)}%";
                    if (_sfxPctText != null) _sfxPctText.text = $"{Mathf.RoundToInt(audio.SfxVolume * 100f)}%";
                }
            }
            RefreshLayerVisibility();
        }

        public void BindPauseCallbacks(Action onResume, Action onRestart, Action<int> onJumpStage, Action<float, float> onVolumeChanged)
        {
            _onPauseResume = onResume;
            _onPauseRestart = onRestart;
            _onPauseJumpStage = onJumpStage;
            _onPauseVolumeChanged = onVolumeChanged;
        }

        public bool TriggerChoiceByIndex(int index)
        {
            if (_isTitleVisible || _isCalendarVisible || _isDossierVisible || IsPauseMenuOpen) return false;
            if (_transitionMode != ChoiceTransitionMode.None) return false;
            if (index >= 0 && index < _choiceCallbacks.Count)
            {
                _choiceCallbacks[index]?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Allows Space/Click advance once a physical calling card has settled into Meursault's spoken subtitle,
        /// or once a TornPaperRip has cleared anticipation and core fibrous tear (>= 2.10s).
        /// </summary>
        public bool SkipCardHoldIfReady()
        {
            if (_transitionMode == ChoiceTransitionMode.CardToSubtitleFlight &&
                _cardSettledIntoSubtitle &&
                _transitionTimer >= CardFlightDuration + 0.08f)
            {
                CompleteActiveChoiceTransition();
                return true;
            }
            if (_transitionMode == ChoiceTransitionMode.TornPaperRip &&
                _transitionTimer >= TornSkipReadyTime)
            {
                CompleteActiveChoiceTransition();
                return true;
            }
            return false;
        }

        public void CancelActiveChoiceTransition()
        {
            if (_suppressCancelDuringCanvasTear) return;

            _transitionMode = ChoiceTransitionMode.None;
            _transitionTimer = 0f;
            _pendingChoiceCallback = null;
            _cardSettledIntoSubtitle = false;
            _tearShredsSpawned = false;
            _emberParticlesSpawned = false;

            ReleaseCanvasTearResources();
            _ripShreds.Clear();

            if (_flyingCardObj != null)
            {
                SafeDestroy(_flyingCardObj);
                _flyingCardObj = null;
            }
            _flyingCardRt = null;
            _flyingCardBackingGroup = null;
            _flyingCardWholeGroup = null;
            _flyingCardText = null;

            _fadingUnselectedGroups.Clear();
            _fadingUnselectedRts.Clear();
            _fadingUnselectedStartPos.Clear();
        }

        private void ReleaseCanvasTearResources()
        {
            if (_canvasTearOverlayObj != null)
            {
                SafeDestroy(_canvasTearOverlayObj);
                _canvasTearOverlayObj = null;
            }
            _canvasTearRawImg = null;
            _leadingStripRt = null;
            _leadingStripGroup = null;

            if (_capturedSceneRt != null)
            {
                if (_capturedSceneRt.IsCreated())
                {
                    _capturedSceneRt.Release();
                }
                SafeDestroy(_capturedSceneRt);
                _capturedSceneRt = null;
            }
        }

        public void TriggerSilenceNow()
        {
            if (_silenceActive && _transitionMode == ChoiceTransitionMode.None)
            {
                _silenceActive = false;
                if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
                _onSilenceExpired?.Invoke();
            }
        }

        // =====================================================================
        // MODE A — PIVOTAL CHOICES: OUTER-HALO LIFTED STRIPS + TRAPEZOID TEAR & EMBER ASH
        // =====================================================================

        private void BuildTornPaperChoices(IList<ChoiceSpec> choices)
        {
            if (_choicesContainer == null || choices == null) return;

            int count = Mathf.Min(choices.Count, 4);
            float stripW = 544f;
            float stripH = count >= 4 ? 90f : 102f;
            float spacingY = count >= 4 ? 104f : 122f;
            float[] tilts = { -1.65f, 1.30f, -1.15f, 1.50f };
            float[] xJitter = { -6f, 2f, -4f, 4f };

            float totalH = (count - 1) * spacingY;
            float topY = totalH * 0.5f - 14f;

            for (int i = 0; i < count; i++)
            {
                var spec = choices[i];
                int variant = i % 4;
                // Anchored tightly against the right screen edge so the outer side invites pulling inward
                Vector2 basePos = new Vector2(-10f + xJitter[i], topY - i * spacingY);
                float baseAngle = tilts[i];

                var rootGo = new GameObject($"TornPaperChoice_{i}");
                rootGo.transform.SetParent(_choicesContainer, false);
                var rt = rootGo.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = basePos;
                rt.sizeDelta = new Vector2(stripW, stripH);
                rt.localEulerAngles = new Vector3(0f, 0f, baseAngle);

                var cg = rootGo.AddComponent<CanvasGroup>();
                cg.alpha = 1f;
                _activeChoiceObjects.Add(rootGo);

                // Subtle luminous outer halo distinguishing pivotal stage choices from normal cards
                Color haloCol = spec.isHypocriticalMask
                    ? new Color(0.92f, 0.38f, 0.28f, 0.68f)   // Warm amber-crimson aura for Mask choices
                    : new Color(0.98f, 0.80f, 0.40f, 0.72f);  // Luminous sunlit antique-gold halo for pivotal choices
                var haloImg = CJKFontProvider.CreateShape("OuterHaloGlow", rt, CJKFontProvider.GetTornPaperHaloSprite(variant), haloCol);
                haloImg.raycastTarget = false;
                haloImg.rectTransform.anchorMin = Vector2.zero;
                haloImg.rectTransform.anchorMax = Vector2.one;
                haloImg.rectTransform.offsetMin = new Vector2(-34f, -28f);
                haloImg.rectTransform.offsetMax = new Vector2(34f, 28f);

                // Soft warm paper shadow behind torn silhouette
                var shadowImg = CJKFontProvider.CreateShape("TornShadow", rt, CJKFontProvider.GetTornPaperFullSprite(variant), SoftShadowUmber);
                shadowImg.rectTransform.anchorMin = Vector2.zero;
                shadowImg.rectTransform.anchorMax = Vector2.one;
                shadowImg.rectTransform.offsetMin = new Vector2(5f, -7f);
                shadowImg.rectTransform.offsetMax = new Vector2(5f, -7f);

                // Hand-torn cotton paper slip body
                Color paperTint = spec.isHypocriticalMask ? PaperAgedMask : PaperIvory;
                var paperImg = CJKFontProvider.CreateShape("TornPaperBody", rt, CJKFontProvider.GetTornPaperFullSprite(variant), paperTint);
                paperImg.raycastTarget = true;
                StretchFull(paperImg.rectTransform);

                // Delicate lifted/curled right-edge corner (near screen edge) inviting inward tear
                var liftedCornerImg = CJKFontProvider.CreateShape("LiftedRightCorner", paperImg.transform, CJKFontProvider.GetLiftedCornerSprite(), Color.white);
                liftedCornerImg.raycastTarget = false;
                var liftedRt = liftedCornerImg.rectTransform;
                liftedRt.anchorMin = liftedRt.anchorMax = new Vector2(1f, 1f);
                liftedRt.pivot = new Vector2(1f, 1f);
                liftedRt.anchoredPosition = new Vector2(-10f, -2f);
                liftedRt.sizeDelta = new Vector2(52f, 52f);

                // Stamped Roman wax-ink seal badge on left (I / II / III / IV)
                Color sealCol = spec.isHypocriticalMask ? CrimsonSeal : TerracottaFoil;
                var waxSeal = CJKFontProvider.CreateShape("RomanWaxSeal", paperImg.transform, CJKFontProvider.GetWaxSealSprite(), sealCol);
                waxSeal.rectTransform.anchorMin = waxSeal.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                waxSeal.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                waxSeal.rectTransform.anchoredPosition = new Vector2(52f, 0f);
                waxSeal.rectTransform.sizeDelta = new Vector2(36f, 36f);

                var romanTxt = CJKFontProvider.CreateText("RomanNum", waxSeal.transform, RomanNumerals[i], 16f, PaperIvory, TextAlignmentOptions.Center);
                romanTxt.fontStyle = FontStyles.Bold;
                StretchFull(romanTxt.rectTransform);

                // Tiny hairline rule next to wax seal
                var vRule = CJKFontProvider.CreatePanel("TagRule", paperImg.transform, IndigoHairline);
                vRule.raycastTarget = false;
                vRule.rectTransform.anchorMin = new Vector2(0f, 0.22f);
                vRule.rectTransform.anchorMax = new Vector2(0f, 0.78f);
                vRule.rectTransform.anchoredPosition = new Vector2(82f, 0f);
                vRule.rectTransform.sizeDelta = new Vector2(1f, 0f);

                // Deep Indigo Ink (or Crimson Mask Ink) literary prose
                Color inkCol = spec.isHypocriticalMask ? CrimsonSeal : IndigoInk;
                var labelTxt = CJKFontProvider.CreateText("ChoiceLabel", paperImg.transform, spec.label, 20.5f, inkCol, TextAlignmentOptions.MidlineLeft);
                labelTxt.lineSpacing = 4f;
                labelTxt.characterSpacing = 0.6f;
                labelTxt.rectTransform.anchorMin = Vector2.zero;
                labelTxt.rectTransform.anchorMax = Vector2.one;
                labelTxt.rectTransform.offsetMin = new Vector2(96f, 10f);
                labelTxt.rectTransform.offsetMax = new Vector2(-42f, -10f);

                // Button & tactile hover triggers
                var btn = paperImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = paperImg;
                var cb = btn.colors;
                cb.normalColor = paperTint;
                cb.highlightedColor = Color.Lerp(paperTint, Color.white, 0.35f);
                cb.pressedColor = PaperArchival;
                cb.selectedColor = paperTint;
                cb.fadeDuration = 0.08f;
                btn.colors = cb;

                var visual = new ActiveChoiceVisual
                {
                    root = rootGo,
                    rt = rt,
                    group = cg,
                    haloImg = haloImg,
                    liftedCornerRt = liftedRt,
                    shadowImg = shadowImg,
                    highlightRule = null,
                    labelText = labelTxt,
                    spec = spec,
                    mode = ChoicePresentation.TornPaper,
                    variant = variant,
                    index = i,
                    basePos = basePos,
                    baseAngle = baseAngle,
                    phase = i * 1.45f,
                    size = new Vector2(stripW, stripH),
                    accentColor = sealCol,
                    haloColor = haloCol
                };
                _activeChoiceVisuals.Add(visual);

                AttachChoiceHoverTriggers(paperImg.gameObject, visual);

                if (spec.isHypocriticalMask)
                {
                    _heatShimmerTexts.Add(labelTxt);
                }

                ActiveChoiceVisual capturedVis = visual;
                Action wrapped = () => BeginTornPaperRipTransition(capturedVis);
                _choiceCallbacks.Add(wrapped);
                btn.onClick.AddListener(() => wrapped());
            }
        }

        private void BeginTornPaperRipTransition(ActiveChoiceVisual chosen)
        {
            if (chosen == null || _transitionMode != ChoiceTransitionMode.None) return;

            _transitionMode = ChoiceTransitionMode.TornPaperRip;
            _transitionTimer = 0f;
            _pendingChoiceCallback = null;
            _tearShredsSpawned = false;
            _emberParticlesSpawned = false;

            _silenceActive = false;
            if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);

            // Immediately fire authentic fibrous paper-tear SFX!
            GetAudioDirector()?.PlayPaperTear();

            // Compute chosen strip's exact canvas-local center & normalized UV Y before switching scenes
            Vector2 canvasCenterPos = GetRectCenterInTargetSpace(chosen.rt, _canvasRect);
            float canvasH = _canvasRect != null && _canvasRect.rect.height > 1f ? _canvasRect.rect.height : 1080f;
            _tearStripCenterY = Mathf.Clamp((canvasCenterPos.y / canvasH) + 0.5f, 0.14f, 0.86f);
            _tearStripHalfH = Mathf.Clamp((chosen.size.y * 0.5f) / canvasH, 0.036f, 0.085f);
            _tearSeed = 1.37f + chosen.index * 3.91f + (Time.unscaledTime % 19.7f);

            float startAngle = chosen.rt.localEulerAngles.z;
            if (startAngle > 180f) startAngle -= 360f;
            _leadingStripStartPos = canvasCenterPos;
            _leadingStripStartAngle = startAngle;

            // Capture current 3D scene cleanly into a RenderTexture BEFORE switching to the new stage
            ReleaseCanvasTearResources();
            _capturedSceneRt = CaptureCurrentSceneTexture();

            // Create top-level full-screen canvas tear & ember overlay directly under _canvas (last sibling)
            _canvasTearOverlayObj = new GameObject("FullScreenTrapezoidTearOverlay");
            _canvasTearOverlayObj.transform.SetParent(_canvas != null ? _canvas.transform : _choiceTransitionRoot, false);
            _canvasTearOverlayObj.transform.SetAsLastSibling();
            var overlayRt = _canvasTearOverlayObj.AddComponent<RectTransform>();
            StretchFull(overlayRt);

            if (_capturedSceneRt != null)
            {
                var mat = GetOrCreateCanvasTearMaterial();
                var rawGo = new GameObject("CapturedOldCanvas");
                rawGo.transform.SetParent(overlayRt, false);
                var rawRt = rawGo.AddComponent<RectTransform>();
                StretchFull(rawRt);

                _canvasTearRawImg = rawGo.AddComponent<RawImage>();
                _canvasTearRawImg.texture = _capturedSceneRt;
                _canvasTearRawImg.color = Color.white;
                _canvasTearRawImg.raycastTarget = false;
                if (mat != null)
                {
                    mat.SetFloat(ShaderPropTearProgress, 0f);
                    mat.SetFloat(ShaderPropBurnProgress, 0f);
                    mat.SetFloat(ShaderPropStripCenterY, _tearStripCenterY);
                    mat.SetFloat(ShaderPropStripHalfH, _tearStripHalfH);
                    // Right-narrow (matches strip height) -> left-wide irregular trapezoid flare!
                    float maxTopFlare = Mathf.Clamp(0.96f - (_tearStripCenterY + _tearStripHalfH), 0.18f, 0.44f);
                    float maxBotFlare = Mathf.Clamp((_tearStripCenterY - _tearStripHalfH) - 0.04f, 0.18f, 0.44f);
                    mat.SetFloat(ShaderPropFlareTop, maxTopFlare);
                    mat.SetFloat(ShaderPropFlareBot, maxBotFlare);
                    mat.SetFloat(ShaderPropSeed, _tearSeed);
                    _canvasTearRawImg.material = mat;
                }
            }

            // Preserve unselected torn strips on top of the frozen canvas so they fade & drift cleanly over 0.28s
            _fadingUnselectedGroups.Clear();
            _fadingUnselectedRts.Clear();
            _fadingUnselectedStartPos.Clear();
            for (int i = 0; i < _activeChoiceVisuals.Count; i++)
            {
                var vis = _activeChoiceVisuals[i];
                if (vis == null || vis == chosen || vis.root == null || vis.rt == null) continue;
                Vector2 posInOverlay = GetRectCenterInTargetSpace(vis.rt, overlayRt);
                float visAngle = vis.rt.localEulerAngles.z;
                Vector2 visSize = vis.rt.sizeDelta;
                Vector3 visScale = vis.rt.localScale;

                _activeChoiceObjects.Remove(vis.root);
                vis.rt.SetParent(overlayRt, false);
                vis.rt.anchorMin = vis.rt.anchorMax = new Vector2(0.5f, 0.5f);
                vis.rt.pivot = new Vector2(0.5f, 0.5f);
                vis.rt.sizeDelta = visSize;
                vis.rt.anchoredPosition = posInOverlay;
                vis.rt.localEulerAngles = new Vector3(0f, 0f, visAngle);
                vis.rt.localScale = visScale;

                if (vis.group != null)
                {
                    vis.group.interactable = false;
                    vis.group.blocksRaycasts = false;
                    _fadingUnselectedGroups.Add(vis.group);
                    _fadingUnselectedRts.Add(vis.rt);
                    _fadingUnselectedStartPos.Add(posInOverlay);
                }
            }

            // Build the intact leading paper strip that tensions during anticipation (0.00->0.16s), then whips leftward
            Color paperTint = chosen.spec.isHypocriticalMask ? PaperAgedMask : PaperIvory;
            Color inkCol = chosen.spec.isHypocriticalMask ? CrimsonSeal : IndigoInk;
            Color sealCol = chosen.spec.isHypocriticalMask ? CrimsonSeal : TerracottaFoil;
            _tearPaperTint = paperTint;
            _tearChosenSize = chosen.size;
            _tearChosenIndex = chosen.index;

            _leadingStripRt = BuildLeadingTearStrip(
                overlayRt,
                chosen.variant,
                chosen.size,
                canvasCenterPos,
                startAngle,
                paperTint,
                sealCol,
                inkCol,
                chosen.index,
                chosen.spec.label,
                out _leadingStripGroup);

            // Clear shreds; fiber burst will fire crisply as the tear initiates at t >= AnticipationDuration (0.16s)
            _ripShreds.Clear();

            // Immediately execute the choice callback so the brand-new 3D stage/scene is LIVE underneath
            // on frame 1 of the trapezoid rip — zero waiting!
            var cb = chosen.spec.onSelected;
            _suppressCancelDuringCanvasTear = true;
            try
            {
                cb?.Invoke();
            }
            finally
            {
                _suppressCancelDuringCanvasTear = false;
            }

            // Ensure our tear overlay stays strictly on top of any newly opened UI/HUD
            if (_canvasTearOverlayObj != null)
            {
                _canvasTearOverlayObj.transform.SetAsLastSibling();
            }
        }

        private void SpawnTearFiberShreds()
        {
            if (_canvasTearOverlayObj == null) return;
            var overlayRt = _canvasTearOverlayObj.GetComponent<RectTransform>();
            if (overlayRt == null) return;

            float canvasW = _canvasRect != null && _canvasRect.rect.width > 1f ? _canvasRect.rect.width : 1920f;
            float canvasH = _canvasRect != null && _canvasRect.rect.height > 1f ? _canvasRect.rect.height : 1080f;
            var rng = new System.Random(1942 + _tearChosenIndex * 53 + Mathf.RoundToInt(_tearSeed * 100f));

            const int initialShreds = 14;
            for (int s = 0; s < initialShreds; s++)
            {
                bool upperCrack = (s % 2 == 0);
                var shImg = CJKFontProvider.CreateShape($"TearFiberShred_{s}", overlayRt, CJKFontProvider.GetPaperShredSprite(s % 3), Color.Lerp(_tearPaperTint, Color.white, 0.45f));
                var shRt = shImg.rectTransform;
                shRt.anchorMin = shRt.anchorMax = new Vector2(0.5f, 0.5f);
                shRt.pivot = new Vector2(0.5f, 0.5f);

                float sz = Mathf.Lerp(8f, 18f, (float)rng.NextDouble());
                shRt.sizeDelta = new Vector2(sz, sz * Mathf.Lerp(0.55f, 1.25f, (float)rng.NextDouble()));

                float xFrac = Mathf.Lerp(0.18f, 0.50f, (float)rng.NextDouble());
                float yOff = (upperCrack ? 1f : -1f) * (_tearChosenSize.y * 0.48f + (0.50f - xFrac) * canvasH * 0.28f);
                Vector2 startPos = new Vector2(xFrac * canvasW, _leadingStripStartPos.y + yOff);
                shRt.anchoredPosition = startPos;

                float vx = -Mathf.Lerp(190f, 470f, (float)rng.NextDouble());
                float vy = (upperCrack ? 1f : -1f) * Mathf.Lerp(55f, 165f, (float)rng.NextDouble());

                _ripShreds.Add(new PaperShredState
                {
                    rt = shRt,
                    img = shImg,
                    pos = startPos,
                    vel = new Vector2(vx, vy),
                    rot = (float)rng.NextDouble() * 360f,
                    rotSpeed = ((float)rng.NextDouble() > 0.5f ? 1f : -1f) * Mathf.Lerp(180f, 460f, (float)rng.NextDouble()),
                    flutterPhase = (float)rng.NextDouble() * 6.28f,
                    flutterAmp = Mathf.Lerp(26f, 64f, (float)rng.NextDouble()),
                    life = 0f,
                    maxLife = Mathf.Lerp(2.40f, 3.20f, (float)rng.NextDouble())
                });
            }
        }

        private RenderTexture CaptureCurrentSceneTexture()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return null;

            int w = Mathf.Clamp(Screen.width, 320, 1920);
            int h = Mathf.Clamp(Screen.height, 180, 1080);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                name = "OutstanderCanvasTearCapture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();

            bool hudWasActive = _letterboxGroup != null && _letterboxGroup.activeSelf;
            if (hudWasActive) _letterboxGroup.SetActive(false);

            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
            }
            finally
            {
                cam.targetTexture = prevTarget;
                if (hudWasActive && _letterboxGroup != null) _letterboxGroup.SetActive(true);
            }

            return rt;
        }

        private Material GetOrCreateCanvasTearMaterial()
        {
            if (_canvasTearMat != null) return _canvasTearMat;
            Shader shader = Resources.Load<Shader>("CanvasTrapezoidTearEmber");
            if (shader == null)
            {
                shader = Shader.Find("Outstander/UI/CanvasTrapezoidTearEmber");
            }
            if (shader == null) return null;

            _canvasTearMat = new Material(shader) { name = "Runtime_CanvasTrapezoidTearEmber" };
            return _canvasTearMat;
        }

        private RectTransform BuildLeadingTearStrip(
            RectTransform parent,
            int variant,
            Vector2 fullSize,
            Vector2 startCenterPos,
            float startAngle,
            Color paperTint,
            Color sealColor,
            Color inkColor,
            int romanIndex,
            string label,
            out CanvasGroup group)
        {
            var go = new GameObject("LeadingTornStrip");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = startCenterPos;
            rt.sizeDelta = fullSize;
            rt.localEulerAngles = new Vector3(0f, 0f, startAngle);

            group = go.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = false;

            var shadow = CJKFontProvider.CreateShape("LeadShadow", rt, CJKFontProvider.GetTornPaperFullSprite(variant), SoftShadowDeep);
            shadow.rectTransform.anchorMin = Vector2.zero;
            shadow.rectTransform.anchorMax = Vector2.one;
            shadow.rectTransform.offsetMin = new Vector2(8f, -10f);
            shadow.rectTransform.offsetMax = new Vector2(8f, -10f);

            var bg = CJKFontProvider.CreateShape("LeadPaper", rt, CJKFontProvider.GetTornPaperFullSprite(variant), paperTint);
            StretchFull(bg.rectTransform);

            var waxSeal = CJKFontProvider.CreateShape("LeadWaxSeal", rt, CJKFontProvider.GetWaxSealSprite(), sealColor);
            waxSeal.rectTransform.anchorMin = waxSeal.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            waxSeal.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            waxSeal.rectTransform.anchoredPosition = new Vector2(52f, 0f);
            waxSeal.rectTransform.sizeDelta = new Vector2(36f, 36f);

            var romanTxt = CJKFontProvider.CreateText("LeadRoman", waxSeal.transform, RomanNumerals[Mathf.Clamp(romanIndex, 0, 3)], 16f, PaperIvory, TextAlignmentOptions.Center);
            romanTxt.fontStyle = FontStyles.Bold;
            StretchFull(romanTxt.rectTransform);

            var txt = CJKFontProvider.CreateText("LeadLabel", rt, label, 20.5f, inkColor, TextAlignmentOptions.MidlineLeft);
            txt.lineSpacing = 4f;
            txt.characterSpacing = 0.6f;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(96f, 10f);
            txt.rectTransform.offsetMax = new Vector2(-42f, -10f);

            return rt;
        }

        private void SpawnTrapezoidEmberAshParticles()
        {
            if (_canvasTearOverlayObj == null) return;
            var overlayRt = _canvasTearOverlayObj.GetComponent<RectTransform>();
            if (overlayRt == null) return;

            float canvasW = _canvasRect != null && _canvasRect.rect.width > 1f ? _canvasRect.rect.width : 1920f;
            float canvasH = _canvasRect != null && _canvasRect.rect.height > 1f ? _canvasRect.rect.height : 1080f;
            var rng = new System.Random(4242 + Mathf.RoundToInt(_tearSeed * 100f));

            const int ashCount = 28;
            for (int i = 0; i < ashCount; i++)
            {
                bool upperEdge = (i % 2 == 0);
                bool isGlowingSpark = (i % 3 == 0);
                float u = Mathf.Lerp(0.05f, 0.96f, (float)rng.NextDouble());
                float distFromRight = 1f - u;
                float flare = Mathf.Pow(Mathf.Clamp01((distFromRight - 0.12f) / 0.88f), 1.28f);

                float edgeUvY = upperEdge
                    ? Mathf.Clamp01(_tearStripCenterY + _tearStripHalfH + 0.34f * flare)
                    : Mathf.Clamp01(_tearStripCenterY - _tearStripHalfH - 0.34f * flare);

                Color col = isGlowingSpark
                    ? Color.Lerp(new Color(1f, 0.48f, 0.10f, 0.95f), new Color(1f, 0.85f, 0.38f, 0.95f), (float)rng.NextDouble())
                    : new Color(0.11f, 0.09f, 0.09f, Mathf.Lerp(0.62f, 0.88f, (float)rng.NextDouble()));

                var img = CJKFontProvider.CreateShape($"EmberAsh_{i}", overlayRt, CJKFontProvider.GetEmberAshSprite(i % 3), col);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                float sz = isGlowingSpark
                    ? Mathf.Lerp(4.5f, 9f, (float)rng.NextDouble())
                    : Mathf.Lerp(6f, 15f, (float)rng.NextDouble());
                rt.sizeDelta = new Vector2(sz, sz * Mathf.Lerp(0.65f, 1.35f, (float)rng.NextDouble()));

                Vector2 startPos = new Vector2((u - 0.5f) * canvasW, (edgeUvY - 0.5f) * canvasH);
                rt.anchoredPosition = startPos;

                // Ash & embers drift softly upward and outward with light thermal convection
                float vx = Mathf.Lerp(-85f, 45f, (float)rng.NextDouble());
                float vy = (upperEdge ? Mathf.Lerp(65f, 195f, (float)rng.NextDouble()) : Mathf.Lerp(-90f, 110f, (float)rng.NextDouble()));

                _ripShreds.Add(new PaperShredState
                {
                    rt = rt,
                    img = img,
                    pos = startPos,
                    vel = new Vector2(vx, vy),
                    rot = (float)rng.NextDouble() * 360f,
                    rotSpeed = ((float)rng.NextDouble() > 0.5f ? 1f : -1f) * Mathf.Lerp(90f, 340f, (float)rng.NextDouble()),
                    flutterPhase = (float)rng.NextDouble() * 6.28f,
                    flutterAmp = Mathf.Lerp(18f, 52f, (float)rng.NextDouble()),
                    life = 0f,
                    maxLife = Mathf.Lerp(1.55f, 2.35f, (float)rng.NextDouble())
                });
            }
        }

        // =====================================================================
        // MODE B — STANDARD CHOICES: PHYSICAL TACTILE CARDS + SUBTITLE FLIGHT
        // =====================================================================

        private void BuildTactileCardChoices(IList<ChoiceSpec> choices)
        {
            if (_choicesContainer == null || choices == null) return;

            int count = Mathf.Min(choices.Count, 4);
            float cardW = 475f;
            float cardH = count >= 4 ? 80f : 88f;
            float spacingY = count >= 4 ? 94f : 106f;

            // Elegant fanned calling-card hand on the right-lower editorial quadrant
            float[] fanAngles = count == 1
                ? new[] { 0.4f }
                : (count == 2 ? new[] { 1.1f, -0.9f }
                : (count == 3 ? new[] { 1.5f, 0.1f, -1.3f }
                : new[] { 1.8f, 0.6f, -0.6f, -1.7f }));

            float[] fanOffsetX = count == 1
                ? new[] { -22f }
                : (count == 2 ? new[] { -34f, -16f }
                : (count == 3 ? new[] { -40f, -24f, -12f }
                : new[] { -44f, -30f, -18f, -10f }));

            float totalH = (count - 1) * spacingY;
            float topY = totalH * 0.5f - 28f;

            Color[] honestFoils = { TerracottaFoil, MediterraneanCobalt, AntiqueGold, TerracottaFoil };

            for (int i = 0; i < count; i++)
            {
                var spec = choices[i];
                Vector2 basePos = new Vector2(fanOffsetX[i], topY - i * spacingY);
                float baseAngle = fanAngles[i];
                Color foilColor = spec.isHypocriticalMask ? CrimsonSeal : honestFoils[i % honestFoils.Length];
                Color cardTint = spec.isHypocriticalMask ? PaperAgedMask : PaperIvory;

                var rootGo = new GameObject($"TactileCardChoice_{i}");
                rootGo.transform.SetParent(_choicesContainer, false);
                var rt = rootGo.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = basePos;
                rt.sizeDelta = new Vector2(cardW, cardH);
                rt.localEulerAngles = new Vector3(0f, 0f, baseAngle);

                var cg = rootGo.AddComponent<CanvasGroup>();
                cg.alpha = 1f;
                _activeChoiceObjects.Add(rootGo);

                // Multi-layer soft floating paper drop shadow
                var shadowImg = CJKFontProvider.CreateSoftShadow("CardShadow", rt, SoftShadowUmber, new Vector2(14f, 14f), new Vector2(5f, -8f));

                // Physical cotton-stock calling card body
                var cardBg = CJKFontProvider.CreatePaperPanel("CardStock", rt, cardTint);
                cardBg.raycastTarget = true;
                StretchFull(cardBg.rectTransform);

                // Delicate 1px inset hairline frame
                var insetFrameHolder = new GameObject("InsetHairline");
                insetFrameHolder.transform.SetParent(cardBg.transform, false);
                var ifRt = insetFrameHolder.AddComponent<RectTransform>();
                StretchFull(ifRt);
                AddInsetHairlineFrame(ifRt, IndigoHairline, 5f, 1f);

                // Subtle 4px left editorial foil bar
                var leftFoil = CJKFontProvider.CreatePanel("CardFoilBar", cardBg.transform, foilColor);
                leftFoil.raycastTarget = false;
                leftFoil.rectTransform.anchorMin = new Vector2(0f, 0f);
                leftFoil.rectTransform.anchorMax = new Vector2(0f, 1f);
                leftFoil.rectTransform.pivot = new Vector2(0f, 0.5f);
                leftFoil.rectTransform.sizeDelta = new Vector2(4.5f, 0f);

                // Tiny refined top-left index number ("01" / "02") + micro-rule
                var idxTxt = CJKFontProvider.CreateText("CardIndex", cardBg.transform, $"0{i + 1}", 12.5f, foilColor, TextAlignmentOptions.TopLeft);
                idxTxt.fontStyle = FontStyles.Bold;
                idxTxt.characterSpacing = 2.0f;
                idxTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
                idxTxt.rectTransform.anchorMax = new Vector2(0f, 1f);
                idxTxt.rectTransform.pivot = new Vector2(0f, 1f);
                idxTxt.rectTransform.anchoredPosition = new Vector2(18f, -9f);
                idxTxt.rectTransform.sizeDelta = new Vector2(32f, 18f);

                var microRule = CJKFontProvider.CreatePanel("CardMicroRule", cardBg.transform, new Color(foilColor.r, foilColor.g, foilColor.b, 0.45f));
                microRule.raycastTarget = false;
                microRule.rectTransform.anchorMin = new Vector2(0f, 1f);
                microRule.rectTransform.anchorMax = new Vector2(0f, 1f);
                microRule.rectTransform.pivot = new Vector2(0f, 0.5f);
                microRule.rectTransform.anchoredPosition = new Vector2(44f, -17f);
                microRule.rectTransform.sizeDelta = new Vector2(22f, 1f);

                // Crisp dark Mediterranean indigo ink prose
                Color inkCol = spec.isHypocriticalMask ? CrimsonSeal : IndigoInk;
                var labelTxt = CJKFontProvider.CreateText("ChoiceLabel", cardBg.transform, spec.label, 19.5f, inkCol, TextAlignmentOptions.MidlineLeft);
                labelTxt.lineSpacing = 3.5f;
                labelTxt.characterSpacing = 0.5f;
                labelTxt.rectTransform.anchorMin = Vector2.zero;
                labelTxt.rectTransform.anchorMax = Vector2.one;
                labelTxt.rectTransform.offsetMin = new Vector2(20f, 8f);
                labelTxt.rectTransform.offsetMax = new Vector2(-18f, -22f);

                var btn = cardBg.gameObject.AddComponent<Button>();
                btn.targetGraphic = cardBg;
                var cb = btn.colors;
                cb.normalColor = cardTint;
                cb.highlightedColor = Color.Lerp(cardTint, Color.white, 0.45f);
                cb.pressedColor = PaperArchival;
                cb.selectedColor = cardTint;
                cb.fadeDuration = 0.08f;
                btn.colors = cb;

                var visual = new ActiveChoiceVisual
                {
                    root = rootGo,
                    rt = rt,
                    group = cg,
                    shadowImg = shadowImg,
                    highlightRule = microRule,
                    labelText = labelTxt,
                    spec = spec,
                    mode = ChoicePresentation.TactileCard,
                    variant = i % 4,
                    index = i,
                    basePos = basePos,
                    baseAngle = baseAngle,
                    phase = i * 1.15f,
                    size = new Vector2(cardW, cardH),
                    accentColor = foilColor
                };
                _activeChoiceVisuals.Add(visual);

                AttachChoiceHoverTriggers(cardBg.gameObject, visual);

                if (spec.isHypocriticalMask)
                {
                    _heatShimmerTexts.Add(labelTxt);
                }

                ActiveChoiceVisual capturedVis = visual;
                Action wrapped = () => BeginCardToSubtitleTransition(capturedVis);
                _choiceCallbacks.Add(wrapped);
                btn.onClick.AddListener(() => wrapped());
            }
        }

        private void BeginCardToSubtitleTransition(ActiveChoiceVisual chosen)
        {
            if (chosen == null || _transitionMode != ChoiceTransitionMode.None) return;

            _transitionMode = ChoiceTransitionMode.CardToSubtitleFlight;
            _transitionTimer = 0f;
            _cardSettledIntoSubtitle = false;
            _pendingChoiceCallback = chosen.spec.onSelected;
            _cardSpokenFormatted = FormatMeursaultSpokenLine(chosen.spec.label);

            _silenceActive = false;
            if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);

            // Immediately play tactile thick cardstock snap & velvet slide SFX!
            GetAudioDirector()?.PlayCardSelect();

            // Fade out unselected cards gently
            PrepareUnselectedFade(chosen);

            // Capture starting center in transition overlay space
            _cardStartPos = GetRectCenterInTargetSpace(chosen.rt, _choiceTransitionRoot);
            _cardStartAngle = chosen.rt.localEulerAngles.z;
            if (_cardStartAngle > 180f) _cardStartAngle -= 360f;

            // Compute exact target landing spot aligned with the settled bottom subtitle slot!
            if (_canvasRect != null)
            {
                float cw = _canvasRect.rect.width;
                float ch = _canvasRect.rect.height;
                _cardTargetPos = new Vector2(-cw * 0.38f + chosen.size.x * 0.5f, -ch * 0.395f);
            }
            else
            {
                _cardTargetPos = new Vector2(-460f, -415f);
            }

            // Hide original card
            chosen.root.SetActive(false);

            // Spawn graceful gliding physical card inside full-canvas transition overlay
            _flyingCardObj = new GameObject("FlyingTactileCard");
            _flyingCardObj.transform.SetParent(_choiceTransitionRoot, false);
            _flyingCardRt = _flyingCardObj.AddComponent<RectTransform>();
            _flyingCardRt.anchorMin = _flyingCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _flyingCardRt.pivot = new Vector2(0.5f, 0.5f);
            _flyingCardRt.anchoredPosition = _cardStartPos;
            _flyingCardRt.sizeDelta = chosen.size;
            _flyingCardRt.localEulerAngles = new Vector3(0f, 0f, _cardStartAngle);

            _flyingCardWholeGroup = _flyingCardObj.AddComponent<CanvasGroup>();
            _flyingCardWholeGroup.alpha = 1f;

            // Separate CanvasGroup for the physical paper backing so it dissolves smoothly as prose lands into subtitle!
            var backingGo = new GameObject("CardBackingGroup");
            backingGo.transform.SetParent(_flyingCardRt, false);
            var backingRt = backingGo.AddComponent<RectTransform>();
            StretchFull(backingRt);
            _flyingCardBackingGroup = backingGo.AddComponent<CanvasGroup>();
            _flyingCardBackingGroup.alpha = 1f;

            CJKFontProvider.CreateSoftShadow("FlyingCardShadow", backingRt, SoftShadowDeep, new Vector2(18f, 18f), new Vector2(6f, -12f));
            Color cardTint = chosen.spec.isHypocriticalMask ? PaperAgedMask : PaperIvory;
            var bgImg = CJKFontProvider.CreatePaperPanel("FlyingCardPaper", backingRt, cardTint);
            bgImg.raycastTarget = false;
            StretchFull(bgImg.rectTransform);
            AddInsetHairlineFrame(bgImg.rectTransform, IndigoHairline, 5f, 1f);

            var foil = CJKFontProvider.CreatePanel("FlyingCardFoil", backingRt, chosen.accentColor);
            foil.raycastTarget = false;
            foil.rectTransform.anchorMin = new Vector2(0f, 0f);
            foil.rectTransform.anchorMax = new Vector2(0f, 1f);
            foil.rectTransform.pivot = new Vector2(0f, 0.5f);
            foil.rectTransform.sizeDelta = new Vector2(4.5f, 0f);

            // Flying card prose text (morphs smoothly from indigo/crimson ink to luminous ivory subtitle!)
            _cardStartInkColor = chosen.spec.isHypocriticalMask ? CrimsonSeal : IndigoInk;
            _flyingCardText = CJKFontProvider.CreateText("FlyingCardText", _flyingCardRt, chosen.spec.label, 20.5f, _cardStartInkColor, TextAlignmentOptions.MidlineLeft, openAirOutline: false);
            _flyingCardText.lineSpacing = 4f;
            _flyingCardText.rectTransform.anchorMin = Vector2.zero;
            _flyingCardText.rectTransform.anchorMax = Vector2.one;
            _flyingCardText.rectTransform.offsetMin = new Vector2(20f, 8f);
            _flyingCardText.rectTransform.offsetMax = new Vector2(-18f, -12f);
        }

        private void PrepareUnselectedFade(ActiveChoiceVisual chosen)
        {
            _fadingUnselectedGroups.Clear();
            _fadingUnselectedRts.Clear();
            _fadingUnselectedStartPos.Clear();

            for (int i = 0; i < _activeChoiceVisuals.Count; i++)
            {
                var vis = _activeChoiceVisuals[i];
                if (vis == null || vis == chosen || vis.root == null) continue;
                if (vis.group != null)
                {
                    vis.group.interactable = false;
                    vis.group.blocksRaycasts = false;
                    _fadingUnselectedGroups.Add(vis.group);
                    _fadingUnselectedRts.Add(vis.rt);
                    _fadingUnselectedStartPos.Add(vis.rt.anchoredPosition);
                }
            }
        }

        private void AttachChoiceHoverTriggers(GameObject target, ActiveChoiceVisual visual)
        {
            var trig = target.AddComponent<EventTrigger>();

            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (_transitionMode != ChoiceTransitionMode.None) return;
                visual.hoverTarget = 1f;
                PlayUiTickSafe();
            });
            trig.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                visual.hoverTarget = 0f;
            });
            trig.triggers.Add(exit);
        }

        private static string FormatMeursaultSpokenLine(string rawLabel)
        {
            if (string.IsNullOrWhiteSpace(rawLabel)) return "";
            string s = rawLabel.Trim();

            // If label already contains a direct quotation 『...』, elevate that direct speech cleanly!
            int openQ = s.IndexOf('『');
            int closeQ = s.LastIndexOf('』');
            if (openQ >= 0 && closeQ > openQ + 1)
            {
                string spoken = s.Substring(openQ + 1, closeQ - openQ - 1).Trim();
                return $"<color=#E6C17A><b>默尔索</b></color>　「{spoken}」";
            }

            // Strip optional leading 【...】 tactical tag if present
            if (s.StartsWith("【"))
            {
                int endTag = s.IndexOf('】');
                if (endTag > 0 && endTag + 1 < s.Length)
                {
                    s = s.Substring(endTag + 1).Trim();
                }
            }

            return $"<color=#E6C17A><b>默尔索</b></color>　「{s}」";
        }

        private Vector2 GetRectCenterInTargetSpace(RectTransform source, RectTransform targetSpace)
        {
            if (source == null || targetSpace == null) return Vector2.zero;
            Vector3 worldCenter = source.TransformPoint(source.rect.center);
            Vector3 localInTarget = targetSpace.InverseTransformPoint(worldCenter);
            return new Vector2(localInTarget.x, localInTarget.y);
        }

        private void CompleteActiveChoiceTransition()
        {
            var cb = _pendingChoiceCallback;
            CancelActiveChoiceTransition();
            cb?.Invoke();
        }

        // =====================================================================
        // 1942 ARCHIVAL FOLDING STREET MAP PIN BUILDER
        // =====================================================================

        private void RebuildDistrictMapPins(IList<CalendarCardSpec> cards, bool isPrisonCollapse)
        {
            if (_calPinsRoot == null) return;
            for (int i = _calPinsRoot.childCount - 1; i >= 0; i--)
            {
                SafeDestroy(_calPinsRoot.GetChild(i).gameObject);
            }
            _pulsingPinRings.Clear();

            if (cards == null || cards.Count == 0)
            {
                UpdateMapPreviewCard(null, isPrisonCollapse);
                return;
            }

            CalendarCardSpec defaultPreview = cards[0];
            for (int i = 0; i < cards.Count; i++)
            {
                if (!cards[i].locked)
                {
                    defaultPreview = cards[i];
                    break;
                }
            }
            UpdateMapPreviewCard(defaultPreview, isPrisonCollapse);

            Vector2[] fallbackSlots =
            {
                new Vector2(0.18f, 0.65f),
                new Vector2(0.44f, 0.65f),
                new Vector2(0.77f, 0.65f),
                new Vector2(0.16f, 0.30f),
                new Vector2(0.46f, 0.36f),
                new Vector2(0.75f, 0.37f)
            };

            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                Vector2 normPos = isPrisonCollapse && cards.Count == 1
                    ? new Vector2(0.44f, 0.52f)
                    : (c.customMapPinPos.HasValue ? c.customMapPinPos.Value : ResolveDistrictPinPosition(c.id, i, fallbackSlots));

                var pinRoot = new GameObject($"MapPin_{c.id}");
                pinRoot.transform.SetParent(_calPinsRoot, false);
                var pRt = pinRoot.AddComponent<RectTransform>();
                pRt.anchorMin = pRt.anchorMax = normPos;
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = Vector2.zero;
                pRt.sizeDelta = new Vector2(50f, 50f);

                Color pinCol = c.locked ? Palette.ActorCoolSlate : c.accentColor;

                // Subtle brass-warm pulsing halo for active unlocked pins
                if (!c.locked)
                {
                    var pulseRing = CJKFontProvider.CreateShape("PulseGlow", pRt, CJKFontProvider.GetSoftRadialGlowSprite(), new Color(pinCol.r, pinCol.g, pinCol.b, 0.48f));
                    pulseRing.rectTransform.anchorMin = pulseRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    pulseRing.rectTransform.sizeDelta = new Vector2(78f, 78f);
                    _pulsingPinRings.Add(pulseRing.rectTransform);
                }

                // Brass outer ring + wax/enamel seal pin core
                var brassRing = CJKFontProvider.CreateShape("PinOuter", pRt, CJKFontProvider.GetCircleSprite(), AntiqueGold);
                brassRing.rectTransform.anchorMin = brassRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                brassRing.rectTransform.sizeDelta = new Vector2(40f, 40f);

                var sealCore = CJKFontProvider.CreateShape("PinCore", pRt, CJKFontProvider.GetWaxSealSprite(), pinCol);
                sealCore.rectTransform.anchorMin = sealCore.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                sealCore.rectTransform.sizeDelta = new Vector2(33f, 33f);

                bool isMilestone = !string.IsNullOrEmpty(c.locationTitle) && (c.locationTitle.Contains("突破") || c.locationTitle.Contains("转折"));
                string markerGlyph = c.locked ? "×" : (isMilestone ? "!" : "●");
                var glyphTxt = CJKFontProvider.CreateText("PinGlyph", sealCore.transform, markerGlyph, isMilestone ? 18f : 12f, PaperIvory, TextAlignmentOptions.Center);
                glyphTxt.fontStyle = FontStyles.Bold;
                StretchFull(glyphTxt.rectTransform);

                // Clean Cotton-Stock Archival Callout Tag beside the pin
                var tagHolder = new GameObject("TagHolder");
                tagHolder.transform.SetParent(pRt, false);
                var thRt = tagHolder.AddComponent<RectTransform>();
                thRt.anchorMin = thRt.anchorMax = new Vector2(0.5f, 0.5f);
                thRt.pivot = new Vector2(0f, 0.5f);
                thRt.anchoredPosition = new Vector2(22f, 0f);
                thRt.sizeDelta = new Vector2(246f, 62f);

                CJKFontProvider.CreateSoftShadow("TagShadow", thRt, SoftShadowUmber, new Vector2(10f, 10f), new Vector2(3f, -5f));

                string tagObjName = isPrisonCollapse ? "PrisonCollapseCardBtn" : "PinCalloutTag";
                Color tagTint = c.locked ? new Color(0.86f, 0.85f, 0.82f, 0.90f) : PaperIvory;
                var tagBg = CJKFontProvider.CreatePaperPanel(tagObjName, thRt, tagTint);
                StretchFull(tagBg.rectTransform);
                AddInsetHairlineFrame(tagBg.rectTransform, IndigoHairline, 3.5f, 1f);

                // Subtle 4px NPC signature foil stripe
                var stripe = CJKFontProvider.CreatePanel("NpcStripe", tagBg.transform, pinCol);
                stripe.raycastTarget = false;
                stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
                stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
                stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
                stripe.rectTransform.sizeDelta = new Vector2(4.5f, 0f);

                string statusBadge = c.locked ? "<color=#6E7A8E>闭锁</color>" : (isMilestone ? "<color=#A81B22>转折</color>" : "<color=#1E4E8C>前往</color>");
                string distSuffix = (!c.locked && !string.IsNullOrEmpty(c.distanceLabel)) ? $" <size=12><color=#5E6C84>{c.distanceLabel}</color></size>" : "";
                string shortNpc = c.npcTag != null && c.npcTag.Length > 10 ? c.npcTag.Substring(0, 10) : (c.npcTag ?? "");
                string shortLoc = c.locationTitle != null && c.locationTitle.Length > 13 ? c.locationTitle.Substring(0, 13) + "…" : (c.locationTitle ?? "");
                string tagBody = $"<b>{shortNpc}</b>  <size=13>[{statusBadge}]</size>{distSuffix}\n<size=13.5><color=#4B5770>{shortLoc}</color></size>";

                var tagTxt = CJKFontProvider.CreateText("TagText", tagBg.transform, tagBody, 15.5f, c.locked ? Palette.ActorCoolSlate : IndigoInk, TextAlignmentOptions.MidlineLeft);
                tagTxt.overflowMode = TextOverflowModes.Ellipsis;
                tagTxt.lineSpacing = 3f;
                tagTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                tagTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
                tagTxt.rectTransform.offsetMin = tagTxt.rectTransform.offsetMax = Vector2.zero;

                var hitBtn = tagBg.gameObject.AddComponent<Button>();
                hitBtn.interactable = !c.locked;
                hitBtn.targetGraphic = tagBg;
                var cb = hitBtn.colors;
                cb.normalColor = tagTint;
                cb.highlightedColor = Color.Lerp(tagTint, Color.white, 0.45f);
                cb.pressedColor = PaperArchival;
                cb.disabledColor = new Color(0.84f, 0.83f, 0.80f, 0.86f);
                hitBtn.colors = cb;

                CalendarCardSpec captured = c;
                hitBtn.onClick.AddListener(() =>
                {
                    PlayUiTickSafe();
                    captured.onSelect?.Invoke();
                });

                var iconHit = brassRing.gameObject.AddComponent<Button>();
                brassRing.raycastTarget = true;
                iconHit.interactable = !c.locked;
                iconHit.targetGraphic = brassRing;
                iconHit.onClick.AddListener(() =>
                {
                    PlayUiTickSafe();
                    captured.onSelect?.Invoke();
                });

                AttachPinHoverPreview(tagBg.gameObject, captured, isPrisonCollapse, pRt);
                AttachPinHoverPreview(brassRing.gameObject, captured, isPrisonCollapse, pRt);
            }
        }

        private void AttachPinHoverPreview(GameObject target, CalendarCardSpec spec, bool isPrisonCollapse, RectTransform scaleTarget)
        {
            var trig = target.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                UpdateMapPreviewCard(spec, isPrisonCollapse);
                if (!spec.locked && scaleTarget != null) scaleTarget.localScale = Vector3.one * 1.06f;
            });
            trig.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                if (scaleTarget != null) scaleTarget.localScale = Vector3.one;
            });
            trig.triggers.Add(exit);
        }

        private void UpdateMapPreviewCard(CalendarCardSpec spec, bool isPrisonCollapse)
        {
            _activePreviewSpec = spec;
            if (spec == null)
            {
                if (_previewTitleText != null) _previewTitleText.text = "贝尔库尔滨海六区地图";
                if (_previewNpcText != null) _previewNpcText.text = "暂无待触发日程";
                if (_previewSummaryText != null) _previewSummaryText.text = "按 [Tab] 返回街道自由观察。";
                if (_previewActionHintText != null)
                {
                    _previewActionHintText.text = "";
                    _previewActionHintText.gameObject.SetActive(true);
                }
                if (_previewActionButtonsRoot != null) _previewActionButtonsRoot.SetActive(false);
                return;
            }

            if (_previewAccentBar != null) _previewAccentBar.color = spec.locked ? Palette.ActorCoolSlate : spec.accentColor;
            if (_previewTitleText != null) _previewTitleText.text = spec.locationTitle ?? "";
            string distTag = (!spec.locked && !string.IsNullOrEmpty(spec.distanceLabel)) ? $"  ·  {spec.distanceLabel}" : "";
            if (_previewNpcText != null) _previewNpcText.text = (spec.npcTag ?? "") + distTag;
            if (_previewSummaryText != null) _previewSummaryText.text = spec.summary ?? "";

            bool showDualBtns = !spec.locked && !isPrisonCollapse && spec.onFastTravel != null;
            if (_previewActionButtonsRoot != null) _previewActionButtonsRoot.SetActive(showDualBtns);
            if (_previewActionHintText != null)
            {
                _previewActionHintText.gameObject.SetActive(!showDualBtns);
                if (spec.locked)
                    _previewActionHintText.text = "× 该人物路线已闭锁，无法前往";
                else if (isPrisonCollapse)
                    _previewActionHintText.text = "→ 点击步入重罪木偶法庭";
                else
                    _previewActionHintText.text = "→ 点击设为步行目标，回到街道走近按 [E] 交互";
            }
        }

        private static Vector2 ResolveDistrictPinPosition(string cardId, int fallbackIndex, Vector2[] fallbackSlots)
        {
            string id = (cardId ?? "").Trim().ToLowerInvariant();
            if (id.Contains("marie") || id.Contains("beach") || id.Contains("jetty")) return new Vector2(0.15f, 0.72f);
            if (id.Contains("cinema")) return new Vector2(0.62f, 0.36f);
            if (id.Contains("robot")) return new Vector2(0.63f, 0.49f);
            if (id.Contains("celeste") || id.Contains("cafe")) return new Vector2(0.56f, 0.50f);
            if (id.Contains("boss") || id.Contains("office") || id.Contains("shipping") || id.Contains("crane")) return new Vector2(0.74f, 0.64f);
            if (id.Contains("salamano") || id.Contains("oldtown") || id.Contains("musa")) return new Vector2(0.14f, 0.34f);
            if (id.Contains("balcony") || id.Contains("home") || id.Contains("sleep") || id.Contains("apartment")) return new Vector2(0.36f, 0.18f);
            if (id.Contains("raymond") || id.Contains("billiard")) return new Vector2(0.71f, 0.34f);
            if (id.Contains("prison") || id.Contains("trial") || id.Contains("court")) return new Vector2(0.44f, 0.52f);
            return fallbackSlots[fallbackIndex % fallbackSlots.Length];
        }

        // =====================================================================
        // JUDICIAL DOSSIER DATA FORMATTING (HIDDEN STATS REVEALED ONLY HERE!)
        // =====================================================================

        private void PopulateDossierHiddenStatsBars(HiddenNarrativeEngine engine)
        {
            if (_dossierStatsBarsRoot == null) return;
            for (int i = _dossierStatsBarsRoot.childCount - 1; i >= 0; i--)
            {
                SafeDestroy(_dossierStatsBarsRoot.GetChild(i).gameObject);
            }

            (string label, int value, int maxRef, Color col)[] metrics =
            {
                ("清醒度 (Lucidity)", engine.Lucidity, 16, MediterraneanCobalt),
                ("他者羁绊 (Tether)", engine.Tether, 14, Palette.Hex("#2C7A7B")),
                ("世俗假面 (Mask)", engine.Mask, 10, CrimsonSeal),
                ("逃避惯性 (Avoidance)", engine.RoutineAvoidance, 10, Palette.ActorCoolSlate)
            };

            for (int i = 0; i < metrics.Length; i++)
            {
                float yTop = 1f - i * 0.245f;
                float yBot = yTop - 0.20f;
                var row = new GameObject($"StatBar_{i}");
                row.transform.SetParent(_dossierStatsBarsRoot, false);
                var rRt = row.AddComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0f, yBot);
                rRt.anchorMax = new Vector2(1f, yTop);
                rRt.offsetMin = rRt.offsetMax = Vector2.zero;

                var lbl = CJKFontProvider.CreateText("Lbl", rRt, $"{metrics[i].label}  <b>{metrics[i].value}</b>", 17.5f, IndigoInk, TextAlignmentOptions.MidlineLeft);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(0.54f, 1f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

                var track = CJKFontProvider.CreatePanel("Track", rRt, new Color(0.094f, 0.137f, 0.235f, 0.12f));
                track.raycastTarget = false;
                track.rectTransform.anchorMin = new Vector2(0.56f, 0.34f);
                track.rectTransform.anchorMax = new Vector2(1f, 0.66f);
                track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;

                float norm = Mathf.Clamp01(metrics[i].value / (float)Mathf.Max(1, metrics[i].maxRef));
                var fill = CJKFontProvider.CreatePanel("Fill", track.transform, metrics[i].col);
                fill.raycastTarget = false;
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, norm), 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            }
        }

        private void PopulateDossierColumns(HiddenNarrativeEngine engine)
        {
            if (_dossierLeftText != null)
            {
                var left = new StringBuilder();
                left.AppendLine("<b><color=#1E4E8C>【六位人物最终关系走向】</color></b>");
                foreach (var kv in engine.Bonds)
                {
                    var b = kv.Value;
                    string phaseCn = TranslateRelationshipPhase(b.phase);
                    string phaseColor = b.phase == RelationshipPhase.AuthenticBond
                        ? "#1E6F5C"
                        : (b.phase >= RelationshipPhase.FalseEngagement ? "#A81B22" : "#4A5975");
                    left.AppendLine($"• <b>{b.displayName}</b>：<color={phaseColor}>{phaseCn}</color>（共处 {b.casualHangouts} 次）");
                }

                if (engine.IsAuthenticMarieLockedByMask() || engine.IsMusaRouteLockedByRaymond())
                {
                    left.AppendLine();
                    left.AppendLine("<b><color=#A81B22>【交叉理念锁死记录】</color></b>");
                    if (engine.IsAuthenticMarieLockedByMask())
                        left.AppendLine("• 世俗假面过深，玛丽的真实共情分支被悄然锁死。");
                    if (engine.IsMusaRouteLockedByRaymond())
                        left.AppendLine("• 因替雷蒙执笔设局信，老城港口与穆萨的相遇契机被阻断。");
                }
                _dossierLeftText.text = left.ToString();
            }

            if (_dossierRightText != null)
            {
                var right = new StringBuilder();
                right.AppendLine("<b><color=#1E4E8C>【静默身体与凝视观测】</color></b>");
                right.AppendLine($"• 正红绷带护士凝视：{engine.GetGazeTime("NurseRedBandage"):F1}s  |  棺木螺丝：{engine.GetGazeTime("CoffinScrews"):F1}s  |  咖啡杯：{engine.GetGazeTime("YellowCoffeeCup"):F1}s");
                right.AppendLine($"• 街区与高潮凝视：玛丽 {engine.GetGazeTime("MarieStreet"):F1}s  |  人偶礼帽 {engine.GetGazeTime("RobotWomanHat"):F1}s  |  刀锋反光 {engine.GetGazeTime("MusaBladeGlint"):F1}s  |  检察官绶带 {engine.GetGazeTime("ProsecutorScarletSash"):F1}s");
                right.AppendLine($"• 保持沉默：{engine.SilenceCount} 次  |  对话移开视线：{engine.LookAwayCount} 次  |  真实羁绊证人：{engine.CountAuthenticWitnesses()}/3");
                right.AppendLine($"• 关键事实：{(engine.RefusedCoffinView ? "拒绝开棺" : "曾看棺木")} · {(engine.DrankCoffeeAtVigil ? "灵前喝过咖啡" : "未喝咖啡")} · {(engine.MetMusaInOldTown ? "老城见过穆萨" : "未识穆萨")} · {(engine.BurstAtChaplain ? "向神父爆发清醒" : "未向神父爆发")}");
                right.AppendLine();
                right.AppendLine("<b><color=#A81B22>【庭审对照：你的真实行为 → 社会的荒诞定性】</color></b>");

                if (engine.Evidence.Count == 0)
                {
                    right.AppendLine("• 你几乎避开了所有人际波澜，社会找不到把你钉上绞刑架的把柄，但也悄然抽走了盛夏的色彩。");
                }
                else
                {
                    for (int i = 0; i < engine.Evidence.Count; i++)
                    {
                        var e = engine.Evidence[i];
                        right.AppendLine($"<b>[{e.dayLabel}]</b> 真实行为：{e.objectiveAction}");
                        right.AppendLine($"   <color=#A81B22>→ {e.witnessName}定性：{e.prosecutorSpin}</color>\n");
                    }
                }
                _dossierRightText.text = right.ToString();
            }
        }

        private static string TranslateRelationshipPhase(RelationshipPhase phase)
        {
            switch (phase)
            {
                case RelationshipPhase.Initial: return "擦肩初识";
                case RelationshipPhase.Familiar: return "日常熟稔";
                case RelationshipPhase.IntimateFriction: return "暗流渐起";
                case RelationshipPhase.MilestoneUnlocked: return "临近转折";
                case RelationshipPhase.AuthenticBond: return "真实羁绊";
                case RelationshipPhase.FalseEngagement: return "虚假婚约";
                case RelationshipPhase.HeartbrokenDistance: return "心碎疏离";
                case RelationshipPhase.ViolentComplicity: return "暴力共谋";
                case RelationshipPhase.ColdRupture: return "冰冷决裂";
                case RelationshipPhase.NumbBystander: return "麻木旁观";
                case RelationshipPhase.ClockworkAssimilation: return "发条同化";
                case RelationshipPhase.RegimeConformity: return "体制驯化";
                case RelationshipPhase.PoliteDistance: return "礼貌疏离";
                default: return phase.ToString();
            }
        }

        // =====================================================================
        // LAYER VISIBILITY STATE MACHINE (ZERO UI OVERLAP GUARANTEE)
        // =====================================================================

        private void RefreshLayerVisibility()
        {
            bool gameplayHudAllowed = !_isTitleVisible && !_isCalendarVisible && !_isDossierVisible && !IsPauseMenuOpen;

            if (_titleOverlay != null) _titleOverlay.SetActive(_isTitleVisible);
            if (_dossierOverlay != null) _dossierOverlay.SetActive(_isDossierVisible && !_isTitleVisible);
            if (_calendarOverlay != null) _calendarOverlay.SetActive(_isCalendarVisible && !_isTitleVisible && !_isDossierVisible);
            if (_pauseOverlay != null) _pauseOverlay.SetActive(IsPauseMenuOpen && !_isTitleVisible && !_isDossierVisible);

            if (_letterboxGroup != null) _letterboxGroup.SetActive(gameplayHudAllowed);
            if (_endingCinematicOverlay != null)
            {
                _endingCinematicOverlay.SetActive(_endingOverlayVisible && !_isTitleVisible && !_isDossierVisible && !_isCalendarVisible);
            }
            if (_interactPromptRoot != null) _interactPromptRoot.SetActive(gameplayHudAllowed && _hudChromeVisible && _interactPromptRequested);
            if (_holdPromptRoot != null) _holdPromptRoot.SetActive(gameplayHudAllowed && _hudChromeVisible && _holdPromptRequested);
        }

        private void ClearChoices()
        {
            for (int i = 0; i < _activeChoiceObjects.Count; i++)
            {
                SafeDestroy(_activeChoiceObjects[i]);
            }
            _activeChoiceObjects.Clear();
            _activeChoiceVisuals.Clear();
            _heatShimmerTexts.Clear();
            _choiceCallbacks.Clear();
        }

        private void ApplyVolumeChange()
        {
            float amb = _ambienceSlider != null ? _ambienceSlider.value : 0.72f;
            float sfx = _sfxSlider != null ? _sfxSlider.value : 0.85f;
            if (_onPauseVolumeChanged != null)
            {
                _onPauseVolumeChanged.Invoke(amb, sfx);
            }
            else
            {
                GetAudioDirector()?.SetVolumes(amb, sfx);
            }
        }

        private PhysiologicalAudioDirector GetAudioDirector()
        {
            if (_cachedAudio == null)
            {
                _cachedAudio = FindAnyObjectByType<PhysiologicalAudioDirector>();
            }
            return _cachedAudio;
        }

        private void PlayUiTickSafe()
        {
            GetAudioDirector()?.PlayUiTick();
        }

        // =====================================================================
        // FRAME UPDATE: TORN RIP, CARD FLIGHT, PAPER BREATH, TIMEPIECE & SHIMMER
        // =====================================================================

        private void Update()
        {
            float dt = Time.deltaTime;
            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);

            // 1. Active Choice Signature Transition Animations (Torn Paper Rip OR Card-to-Subtitle Flight)
            if (_transitionMode != ChoiceTransitionMode.None && !IsPauseMenuOpen)
            {
                UpdateActiveChoiceTransition(udt);
            }

            // 2. Minimalist Silence Timepiece countdown (pauses cleanly when modal or transition active)
            if (_silenceActive && _transitionMode == ChoiceTransitionMode.None &&
                !IsPauseMenuOpen && !_isCalendarVisible && !_isTitleVisible && !_isDossierVisible)
            {
                _silenceElapsed += dt;
                float remain01 = 1f - Mathf.Clamp01(_silenceElapsed / Mathf.Max(0.1f, _silenceDuration));
                if (_silenceRingFill != null) _silenceRingFill.fillAmount = remain01;
                if (_silenceHairlineFill != null) _silenceHairlineFill.rectTransform.anchorMax = new Vector2(remain01, 1f);

                if (_silenceElapsed >= _silenceDuration)
                {
                    _silenceActive = false;
                    if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
                    _onSilenceExpired?.Invoke();
                }
            }

            // 3. Organic ambient paper breath sway & spring hover elevation on active choices
            if (_transitionMode == ChoiceTransitionMode.None && _activeChoiceVisuals.Count > 0 &&
                _choiceClusterRoot != null && _choiceClusterRoot.gameObject.activeInHierarchy)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < _activeChoiceVisuals.Count; i++)
                {
                    var vis = _activeChoiceVisuals[i];
                    if (vis == null || vis.rt == null || !vis.root.activeSelf) continue;

                    vis.hoverCurrent = Mathf.Lerp(vis.hoverCurrent, vis.hoverTarget, 1f - Mathf.Exp(-14f * udt));
                    float h = vis.hoverCurrent;

                    if (vis.mode == ChoicePresentation.TornPaper)
                    {
                        float swayY = Mathf.Sin(t * 1.85f + vis.phase) * 2.2f;
                        float swayAng = Mathf.Cos(t * 1.45f + vis.phase) * 0.36f;
                        // Pulls slightly inward on hover to anticipate the right-to-left rip
                        vis.rt.anchoredPosition = vis.basePos + new Vector2(-18f * h, swayY + 3f * h);
                        vis.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(vis.baseAngle + swayAng, vis.baseAngle * 0.25f, h));
                        float sc = 1f + 0.028f * h;
                        vis.rt.localScale = new Vector3(sc, sc, 1f);

                        if (vis.haloImg != null)
                        {
                            float breath = 0.5f + 0.5f * Mathf.Sin(t * 2.4f + vis.phase);
                            float restAlpha = Mathf.Lerp(0.56f, 0.78f, breath);
                            float alpha = Mathf.Lerp(restAlpha, 0.96f, h);
                            vis.haloImg.color = new Color(vis.haloColor.r, vis.haloColor.g, vis.haloColor.b, alpha);
                            float haloSc = Mathf.Lerp(1.00f + 0.018f * breath, 1.055f, h);
                            vis.haloImg.rectTransform.localScale = new Vector3(haloSc, haloSc, 1f);
                        }
                        if (vis.liftedCornerRt != null)
                        {
                            float curlSc = Mathf.Lerp(0.92f + 0.06f * Mathf.Sin(t * 2.1f + vis.phase), 1.24f, h);
                            vis.liftedCornerRt.localScale = new Vector3(curlSc, curlSc, 1f);
                            vis.liftedCornerRt.anchoredPosition = new Vector2(Mathf.Lerp(-10f, -14f, h), -3f);
                        }
                        if (vis.shadowImg != null)
                        {
                            float ox = Mathf.Lerp(5f, 10f, h);
                            float oy = Mathf.Lerp(-7f, -13f, h);
                            vis.shadowImg.rectTransform.offsetMin = new Vector2(ox, oy);
                            vis.shadowImg.rectTransform.offsetMax = new Vector2(ox, oy);
                        }
                    }
                    else
                    {
                        float floatY = Mathf.Sin(t * 1.55f + vis.phase) * 1.4f;
                        vis.rt.anchoredPosition = vis.basePos + new Vector2(-16f * h, floatY + 8f * h);
                        vis.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(vis.baseAngle, 0f, h * 0.85f));
                        float sc = 1f + 0.034f * h;
                        vis.rt.localScale = new Vector3(sc, sc, 1f);

                        if (vis.shadowImg != null)
                        {
                            float ox = Mathf.Lerp(5f, 9f, h);
                            float oy = Mathf.Lerp(-8f, -15f, h);
                            vis.shadowImg.rectTransform.offsetMin = new Vector2(-14f + ox, -14f + oy);
                            vis.shadowImg.rectTransform.offsetMax = new Vector2(14f + ox, 14f + oy);
                            vis.shadowImg.color = Color.Lerp(SoftShadowUmber, SoftShadowDeep, h);
                        }
                        if (vis.highlightRule != null)
                        {
                            vis.highlightRule.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(22f, 52f, h), 1.2f);
                        }
                    }
                }
            }

            // 4. Subtle ambient breathing on [E] badge & Title prompt
            if (_interactBadgeRt != null && _interactPromptRoot != null && _interactPromptRoot.activeInHierarchy)
            {
                float s = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 3.8f);
                _interactBadgeRt.localScale = new Vector3(s, s, 1f);
            }
            if (_titlePromptText != null && _isTitleVisible)
            {
                float a = 0.62f + 0.38f * Mathf.Sin(Time.unscaledTime * 2.1f);
                _titlePromptText.color = new Color(PaperIvory.r, PaperIvory.g, PaperIvory.b, a);
            }

            // 5. Pulsing Archival Map Pins
            if (_isCalendarVisible && _pulsingPinRings.Count > 0)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < _pulsingPinRings.Count; i++)
                {
                    var ring = _pulsingPinRings[i];
                    if (ring == null) continue;
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 3.0f + i * 0.9f);
                    float scale = Mathf.Lerp(0.88f, 1.22f, wave);
                    ring.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 6. Literary Chapter Slip Day Transition (V3 3.60s: 0.65s fade-in, 2.15s serene hold, 0.80s fade-out)
            if (_dayTransActive && _dayTransitionRoot != null)
            {
                _dayTransTimer += udt;
                float t = _dayTransTimer;
                float holdEnd = DayTransFadeInDuration + DayTransHoldDuration;
                if (t >= DayTransDuration)
                {
                    _dayTransActive = false;
                    _dayTransitionRoot.SetActive(false);
                }
                else if (_dayTransGroup != null && _dayTransSlip != null)
                {
                    if (t < DayTransFadeInDuration)
                    {
                        float u = EaseOutCubic(t / DayTransFadeInDuration);
                        _dayTransGroup.alpha = u;
                        _dayTransSlip.anchoredPosition = new Vector2(0f, Mathf.Lerp(26f, 0f, u));
                    }
                    else if (t < holdEnd)
                    {
                        _dayTransGroup.alpha = 1f;
                        _dayTransSlip.anchoredPosition = Vector2.zero;
                    }
                    else
                    {
                        float u = Mathf.SmoothStep(0f, 1f, (t - holdEnd) / Mathf.Max(0.05f, DayTransFadeOutDuration));
                        _dayTransGroup.alpha = 1f - u;
                        _dayTransSlip.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, -18f, u));
                    }
                }
            }

            // 7. TMP per-character heat-shimmer & erosion on hypocritical Mask options
            if (_transitionMode == ChoiceTransitionMode.None && _currentSensoryHeat > 0.35f &&
                _heatShimmerTexts.Count > 0 && _letterboxGroup != null && _letterboxGroup.activeInHierarchy)
            {
                float heatStrength = Mathf.InverseLerp(0.35f, 1.0f, _currentSensoryHeat);
                for (int tIdx = 0; tIdx < _heatShimmerTexts.Count; tIdx++)
                {
                    var tmp = _heatShimmerTexts[tIdx];
                    if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
                    tmp.ForceMeshUpdate();
                    var textInfo = tmp.textInfo;
                    for (int i = 0; i < textInfo.characterCount; i++)
                    {
                        var charInfo = textInfo.characterInfo[i];
                        if (!charInfo.isVisible) continue;

                        int matIdx = charInfo.materialReferenceIndex;
                        int vIdx = charInfo.vertexIndex;
                        Vector3[] verts = textInfo.meshInfo[matIdx].vertices;
                        Color32[] cols = textInfo.meshInfo[matIdx].colors32;

                        float jitterX = Mathf.Sin(Time.time * 16f + i * 1.3f) * (2.0f * heatStrength);
                        float jitterY = Mathf.Cos(Time.time * 20f + i * 0.9f) * (2.5f * heatStrength);
                        Vector3 offset = new Vector3(jitterX, jitterY, 0f);
                        byte alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(235f, 118f, heatStrength));

                        for (int k = 0; k < 4; k++)
                        {
                            verts[vIdx + k] += offset;
                            cols[vIdx + k].a = alpha;
                        }
                    }
                    tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
                }
            }
        }

        private void UpdateActiveChoiceTransition(float udt)
        {
            _transitionTimer += udt;

            // Fade & drift unselected choices out cleanly over 0.28s
            float unFade = Mathf.Clamp01(_transitionTimer / UnselectedFadeDuration);
            float unEase = EaseOutCubic(unFade);
            for (int i = 0; i < _fadingUnselectedGroups.Count; i++)
            {
                var grp = _fadingUnselectedGroups[i];
                if (grp != null) grp.alpha = 1f - unEase;
                if (i < _fadingUnselectedRts.Count && _fadingUnselectedRts[i] != null)
                {
                    _fadingUnselectedRts[i].anchoredPosition = _fadingUnselectedStartPos[i] + new Vector2(22f * unEase, -26f * unEase);
                }
            }

            if (_transitionMode == ChoiceTransitionMode.TornPaperRip)
            {
                // Phase 0 (0.00s - 0.45s): Breath-held anticipation tension — strip scales up (1.0 -> 1.045) & lifts +6px before whipping leftward
                bool inAnticipation = _transitionTimer < AnticipationDuration;
                float anticRaw = Mathf.Clamp01(_transitionTimer / AnticipationDuration);
                float anticEase = EaseOutCubic(anticRaw);

                // Phase 1 (0.45s - 1.50s): Deliberate fibrous right-to-left rip along strip flaring into irregular trapezoid
                float tearRaw = inAnticipation
                    ? 0f
                    : Mathf.Clamp01((_transitionTimer - AnticipationDuration) / TearPhaseDuration);
                float tearU = 1f - (1f - tearRaw) * (1f - tearRaw); // Smooth EaseOutQuad

                // Phase 2 (1.35s - 2.85s): Smoldering ember ignition burning remaining old canvas to ash,
                // followed by a calm 0.35s breathing settle (2.85s - 3.20s) while fibers/ash gently fade out.
                float burnEnd = Mathf.Max(BurnStartTime + 0.1f, TornRipDuration - TornSettleDuration);
                float burnRaw = Mathf.Clamp01((_transitionTimer - BurnStartTime) / (burnEnd - BurnStartTime));
                float burnU = burnRaw * burnRaw * (3f - 2f * burnRaw);

                if (_canvasTearMat != null)
                {
                    _canvasTearMat.SetFloat(ShaderPropTearProgress, tearU);
                    _canvasTearMat.SetFloat(ShaderPropBurnProgress, burnU);
                }

                // Spawn cotton-fiber shreds right as the tear phase initiates at t >= AnticipationDuration (0.45s)
                if (!inAnticipation && !_tearShredsSpawned)
                {
                    _tearShredsSpawned = true;
                    SpawnTearFiberShreds();
                }

                // Animate the leading wax-seal strip: tension & lift during anticipation, then whip & curl leftward
                if (_leadingStripRt != null)
                {
                    if (inAnticipation)
                    {
                        float sc = Mathf.Lerp(1.0f, 1.045f, anticEase);
                        _leadingStripRt.anchoredPosition = _leadingStripStartPos + new Vector2(4f * anticEase, 6f * anticEase);
                        _leadingStripRt.localEulerAngles = new Vector3(0f, 0f, _leadingStripStartAngle - 1.5f * anticEase);
                        _leadingStripRt.localScale = new Vector3(sc, sc, 1f);
                        if (_leadingStripGroup != null) _leadingStripGroup.alpha = 1f;
                    }
                    else
                    {
                        float canvasW = _canvasRect != null && _canvasRect.rect.width > 1f ? _canvasRect.rect.width : 1920f;
                        float travelX = Mathf.Lerp(4f, -(canvasW * 0.92f), tearU);
                        float liftY = Mathf.Lerp(6f, 0f, tearU) + Mathf.Sin(tearU * Mathf.PI) * 34f;
                        _leadingStripRt.anchoredPosition = _leadingStripStartPos + new Vector2(travelX, liftY);
                        _leadingStripRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(_leadingStripStartAngle - 1.5f, _leadingStripStartAngle + 14f, tearU));
                        // Subtle horizontal curl foreshortening as the strip rolls back during the pull
                        float curlScaleX = Mathf.Lerp(1.045f, 0.64f, tearU);
                        float curlScaleY = Mathf.Lerp(1.045f, 1.05f, tearU);
                        _leadingStripRt.localScale = new Vector3(curlScaleX, curlScaleY, 1f);
                        if (_leadingStripGroup != null)
                        {
                            _leadingStripGroup.alpha = tearRaw > 0.62f ? 1f - Mathf.SmoothStep(0f, 1f, (tearRaw - 0.62f) / 0.38f) : 1f;
                        }
                    }
                }

                // Trigger ember & ash drift particles the instant smoldering ignites along the trapezoid edges
                if (!_emberParticlesSpawned && burnRaw > 0.02f)
                {
                    _emberParticlesSpawned = true;
                    SpawnTrapezoidEmberAshParticles();
                }

                // Animate fluttering cotton-fiber shreds (Phase 1) & rising ember/ash flecks (Phase 2)
                for (int i = 0; i < _ripShreds.Count; i++)
                {
                    var sh = _ripShreds[i];
                    if (sh == null || sh.rt == null) continue;
                    sh.life += udt;
                    float su = Mathf.Clamp01(sh.life / sh.maxLife);

                    sh.vel.x *= Mathf.Exp(-2.1f * udt);
                    sh.vel.y *= Mathf.Exp(-0.95f * udt);
                    float flutterX = Mathf.Sin(_transitionTimer * 14f + sh.flutterPhase) * sh.flutterAmp * udt;
                    sh.pos += sh.vel * udt + new Vector2(flutterX, 0f);
                    sh.rot += sh.rotSpeed * udt;

                    sh.rt.anchoredPosition = sh.pos;
                    sh.rt.localEulerAngles = new Vector3(0f, 0f, sh.rot);
                    if (sh.img != null)
                    {
                        var c = sh.img.color;
                        c.a = su > 0.45f ? 1f - Mathf.SmoothStep(0f, 1f, (su - 0.45f) / 0.55f) : 1f;
                        sh.img.color = c;
                    }
                }

                if (_transitionTimer >= TornRipDuration)
                {
                    CompleteActiveChoiceTransition();
                }
                return;
            }

            if (_transitionMode == ChoiceTransitionMode.CardToSubtitleFlight)
            {
                if (_transitionTimer < CardFlightDuration)
                {
                    float u = Mathf.Clamp01(_transitionTimer / CardFlightDuration);
                    float ease = EaseOutCubic(u);

                    // Gently fade out previous NPC subtitle while card glides downward
                    if (_subtitleGroup != null)
                    {
                        _subtitleGroup.alpha = Mathf.Clamp01(1f - u * 2.4f);
                    }

                    // Graceful upward-lift arc gliding smoothly down into bottom subtitle slot
                    Vector2 pos = Vector2.Lerp(_cardStartPos, _cardTargetPos, ease);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 38f;

                    if (_flyingCardRt != null)
                    {
                        _flyingCardRt.anchoredPosition = pos;
                        _flyingCardRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(_cardStartAngle, 0f, ease));
                        float sc = Mathf.Lerp(1.04f, 1.0f, ease);
                        _flyingCardRt.localScale = new Vector3(sc, sc, 1f);
                    }

                    // Dissolve cotton paper backing in second half of glide as text morphs into spoken ivory subtitle
                    if (_flyingCardBackingGroup != null)
                    {
                        float backAlpha = u < 0.35f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.35f) / 0.60f);
                        _flyingCardBackingGroup.alpha = backAlpha;
                    }
                    if (_flyingCardText != null)
                    {
                        float colorBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.92f, u));
                        _flyingCardText.color = Color.Lerp(_cardStartInkColor, SubtitleIvory, colorBlend);
                        _flyingCardText.fontSize = Mathf.Lerp(20.5f, 26f, ease);
                    }
                }
                else
                {
                    // Settle cleanly into bottom subtitle as Meursault's spoken line!
                    if (!_cardSettledIntoSubtitle)
                    {
                        _cardSettledIntoSubtitle = true;
                        if (_flyingCardObj != null)
                        {
                            SafeDestroy(_flyingCardObj);
                            _flyingCardObj = null;
                        }
                        if (_subtitleRect != null)
                        {
                            _subtitleRect.anchorMin = new Vector2(0.12f, 0.042f);
                            _subtitleRect.anchorMax = new Vector2(0.88f, 0.215f);
                        }
                        if (_subtitleText != null) _subtitleText.text = _cardSpokenFormatted;
                        if (_subtitleAccentBar != null) _subtitleAccentBar.SetActive(true);
                        if (_subtitleScrimImg != null) _subtitleScrimImg.gameObject.SetActive(true);
                    }

                    float holdT = _transitionTimer - CardFlightDuration;
                    if (_subtitleGroup != null)
                    {
                        _subtitleGroup.alpha = Mathf.Clamp01(holdT / 0.12f);
                    }

                    if (holdT >= CardHoldDuration)
                    {
                        CompleteActiveChoiceTransition();
                    }
                }
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        // =====================================================================
        // EDITORIAL UI CONSTRUCTION HELPERS
        // =====================================================================

        private static Color GetHeatColor(int tempC)
        {
            if (tempC >= 40) return CrimsonSeal;
            if (tempC >= 36) return TerracottaFoil;
            return Color.Lerp(AntiqueGold, TerracottaFoil, Mathf.InverseLerp(30f, 36f, tempC));
        }

        private static Button CreateEditorialButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            Color textColor,
            Action onClick,
            Color? borderColor = null)
        {
            var img = CJKFontProvider.CreatePaperPanel(name, parent, bgColor);
            img.rectTransform.anchorMin = anchorMin;
            img.rectTransform.anchorMax = anchorMax;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;

            if (borderColor.HasValue)
            {
                AddBorderFrame(img.rectTransform, borderColor.Value, 1.2f);
            }

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, AntiqueGold, 0.22f);
            cb.pressedColor = Color.Lerp(bgColor, IndigoInk, 0.16f);
            cb.selectedColor = bgColor;
            cb.colorMultiplier = 1f;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CJKFontProvider.CreateText("Label", img.transform, label, 19.5f, textColor, TextAlignmentOptions.Center);
            txt.fontStyle = FontStyles.Bold;
            txt.characterSpacing = 1.4f;
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static Slider CreateEditorialSlider(
            Transform parent,
            string name,
            string label,
            float initialValue,
            float yAnchor,
            out TextMeshProUGUI pctText,
            Action<float> onChanged)
        {
            var rowGo = new GameObject(name);
            rowGo.transform.SetParent(parent, false);
            var rowRt = rowGo.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.075f, yAnchor);
            rowRt.anchorMax = new Vector2(0.925f, yAnchor + 0.082f);
            rowRt.offsetMin = rowRt.offsetMax = Vector2.zero;

            var lbl = CJKFontProvider.CreateText("SliderLabel", rowRt, label, 19.5f, IndigoInk, TextAlignmentOptions.MidlineLeft);
            lbl.fontStyle = FontStyles.Bold;
            lbl.characterSpacing = 1.0f;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.34f, 1f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

            pctText = CJKFontProvider.CreateText("SliderPct", rowRt, $"{Mathf.RoundToInt(initialValue * 100f)}%", 18.5f, TerracottaFoil, TextAlignmentOptions.MidlineRight);
            pctText.fontStyle = FontStyles.Bold;
            pctText.rectTransform.anchorMin = new Vector2(0.86f, 0f);
            pctText.rectTransform.anchorMax = new Vector2(1f, 1f);
            pctText.rectTransform.offsetMin = pctText.rectTransform.offsetMax = Vector2.zero;

            var sliderGo = new GameObject("SliderControl");
            sliderGo.transform.SetParent(rowRt, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.36f, 0.24f);
            sRt.anchorMax = new Vector2(0.84f, 0.76f);
            sRt.offsetMin = sRt.offsetMax = Vector2.zero;

            var bgTrack = CJKFontProvider.CreatePanel("TrackBg", sRt, new Color(0.094f, 0.137f, 0.235f, 0.18f));
            bgTrack.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            bgTrack.rectTransform.anchorMax = new Vector2(1f, 0.58f);
            bgTrack.rectTransform.offsetMin = bgTrack.rectTransform.offsetMax = Vector2.zero;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sRt, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.42f);
            faRt.anchorMax = new Vector2(1f, 0.58f);
            faRt.offsetMin = faRt.offsetMax = Vector2.zero;

            var fillImg = CJKFontProvider.CreatePanel("Fill", faRt, IndigoInk);
            fillImg.raycastTarget = false;
            StretchFull(fillImg.rectTransform);

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sRt, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            StretchFull(haRt);

            var handleImg = CJKFontProvider.CreateShape("Handle", haRt, CJKFontProvider.GetWaxSealSprite(), TerracottaFoil);
            handleImg.raycastTarget = true;
            handleImg.rectTransform.sizeDelta = new Vector2(22f, 22f);

            var slider = sliderGo.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fillImg.rectTransform;
            slider.handleRect = handleImg.rectTransform;
            slider.targetGraphic = handleImg;
            slider.SetValueWithoutNotify(initialValue);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            return slider;
        }

        private static void AddInsetHairlineFrame(RectTransform target, Color color, float insetPx, float thickness)
        {
            var holder = new GameObject("InsetBorder");
            holder.transform.SetParent(target, false);
            var rt = holder.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(insetPx, insetPx);
            rt.offsetMax = new Vector2(-insetPx, -insetPx);
            AddBorderFrame(rt, color, thickness);
        }

        private static void AddBorderFrame(RectTransform target, Color color, float thickness)
        {
            var top = CJKFontProvider.CreatePanel("BorderTop", target, color);
            top.raycastTarget = false;
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, thickness);

            var bot = CJKFontProvider.CreatePanel("BorderBot", target, color);
            bot.raycastTarget = false;
            bot.rectTransform.anchorMin = new Vector2(0f, 0f);
            bot.rectTransform.anchorMax = new Vector2(1f, 0f);
            bot.rectTransform.pivot = new Vector2(0.5f, 0f);
            bot.rectTransform.sizeDelta = new Vector2(0f, thickness);

            var left = CJKFontProvider.CreatePanel("BorderLeft", target, color);
            left.raycastTarget = false;
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.sizeDelta = new Vector2(thickness, 0f);

            var right = CJKFontProvider.CreatePanel("BorderRight", target, color);
            right.raycastTarget = false;
            right.rectTransform.anchorMin = new Vector2(1f, 0f);
            right.rectTransform.anchorMax = new Vector2(1f, 1f);
            right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.sizeDelta = new Vector2(thickness, 0f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
