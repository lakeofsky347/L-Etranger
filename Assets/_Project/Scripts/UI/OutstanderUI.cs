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

        public static Material GetOpenAirOutlineMaterial()
        {
            if (_openAirOutlineMat != null) return _openAirOutlineMat;
            var font = GetCjkFont();
            if (font == null || font.material == null) return null;

            _openAirOutlineMat = new Material(font.material) { name = "RuntimeTMP_OpenAirOutline" };
            _openAirOutlineMat.EnableKeyword("OUTLINE_ON");
            _openAirOutlineMat.EnableKeyword("UNDERLAY_ON");

            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.21f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                _openAirOutlineMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(10, 18, 42, 255));
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_FaceDilate))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.16f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayColor))
                _openAirOutlineMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(8, 14, 34, 245));
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.50f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.60f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.42f);
            if (_openAirOutlineMat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                _openAirOutlineMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.22f);

            return _openAirOutlineMat;
        }

        public static Material GetGraphicOutlineMaterial()
        {
            if (_graphicOutlineMat != null) return _graphicOutlineMat;
            var font = GetCjkFont();
            if (font == null || font.material == null) return null;

            _graphicOutlineMat = new Material(font.material) { name = "RuntimeTMP_GraphicOutline" };
            _graphicOutlineMat.EnableKeyword("OUTLINE_ON");
            _graphicOutlineMat.EnableKeyword("UNDERLAY_ON");

            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.26f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                _graphicOutlineMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(14, 24, 52, 255));
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayColor))
                _graphicOutlineMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(10, 18, 42, 225));
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.55f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.65f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.28f);
            if (_graphicOutlineMat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                _graphicOutlineMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.28f);

            return _graphicOutlineMat;
        }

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
                    float inner = Mathf.Clamp01((0.72f - r) * 16f);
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
                tmp.fontStyle |= FontStyles.Bold;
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
        public Action onSelected;
    }

    public class CalendarCardSpec
    {
        public string id;
        public string locationTitle;
        public string npcTag;
        public string summary;
        public Color accentColor;
        public bool locked;
        public Action onSelect;
    }

    /// <summary>
    /// Open-Air Mediterranean Editorial + Detroit: Become Human + Persona 5 District Map UI:
    /// - ZERO opaque black letterbox slabs or heavy black modal boxes
    /// - Open-air outlined ivory subtitles + top-left P5 tilted Date/Temp/Pips graphic ribbon
    /// - Detroit: Become Human floating geometric diamond hub & radiating hairline choice cluster
    /// - Persona 5 stylized interactive Algiers Waterfront District Event Map with pulsing pins
    /// - Diegetic floating [E] interaction diamond, Hold-to-Act gauge, Pause/Audio modal & 2-column Dossier
    /// </summary>
    public class OutstanderUI : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;

        public bool IsPauseMenuOpen { get; private set; }

        // Palette extensions for bright Mediterranean open-air & parchment editorial UI
        private static readonly Color OpenAirIvory = Palette.Hex("#FFFDF7");
        private static readonly Color DeepUltramarineInk = Palette.Hex("#14224A");
        private static readonly Color WarmParchment = Palette.Hex("#F8F1E1");
        private static readonly Color ParchmentCard = Palette.Hex("#FFFBF0");
        private static readonly Color MapCobaltWash = new Color(0.08f, 0.21f, 0.45f, 0.76f);
        private static readonly Color PrisonBlueprintBg = new Color(0.07f, 0.14f, 0.34f, 0.90f);
        private static readonly Color MaskRoseInk = Palette.Hex("#FFD8D0");

        private Canvas _canvas;

        // Layer roots (managed strictly via RefreshLayerVisibility for zero overlap)
        private GameObject _letterboxGroup; // Open-air gameplay HUD root (zero black slabs)
        private GameObject _titleOverlay;
        private GameObject _calendarOverlay;
        private GameObject _dossierOverlay;
        private GameObject _pauseOverlay;
        private GameObject _interactPromptRoot;
        private GameObject _holdPromptRoot;
        private GameObject _dayTransitionRoot;
        private GameObject _closeMapBtnObj;

        // Open-Air Gameplay HUD elements
        private TextMeshProUGUI _hudDateText;
        private TextMeshProUGUI _hudTempText;
        private Image _hudTempBadgeImg;
        private readonly List<Image> _hudSlotPips = new List<Image>();
        private GameObject _hudPipsRow;
        private TextMeshProUGUI _gazeHintText;
        private TextMeshProUGUI _subtitleText;
        private RectTransform _subtitleRect;
        private GameObject _subtitleAccentBar;
        private RectTransform _detroitClusterRoot;
        private RectTransform _detroitHubDiamond;
        private RectTransform _detroitChoicesContainer;
        private GameObject _silenceBarRoot;
        private Image _silenceFill;

        // Diegetic [E] Prompt & Hold-to-Act Gauge
        private TextMeshProUGUI _interactPromptText;
        private RectTransform _interactDiamond;
        private TextMeshProUGUI _holdLabelText;
        private Image _holdFillImg;
        private RectTransform _holdLeftCap;
        private RectTransform _holdRightCap;

        // P5 Animated Diagonal Day Transition Banner
        private CanvasGroup _dayTransGroup;
        private RectTransform _dayTransRibbon;
        private TextMeshProUGUI _dayTransHeaderText;
        private TextMeshProUGUI _dayTransTempText;
        private Image _dayTransTempBadge;
        private TextMeshProUGUI _dayTransSublineText;
        private float _dayTransTimer;
        private bool _dayTransActive;
        private const float DayTransDuration = 2.1f;

        // Title screen
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _titlePromptText;

        // Persona 5 Interactive Algiers District Event Map
        private Image _mapBoardBg;
        private GameObject _mapStreetArtRoot;
        private TextMeshProUGUI _calDayHeader;
        private TextMeshProUGUI _calTempBadge;
        private Image _calTempBadgeBg;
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

        // Two-Column Editorial Judicial Dossier
        private TextMeshProUGUI _dossierEndingTitle;
        private TextMeshProUGUI _dossierLeftText;
        private RectTransform _dossierStatsBarsRoot;
        private TextMeshProUGUI _dossierRightText;
        private ScrollRect _dossierScrollRect;

        // Choice / Silence / Heat Shimmer state
        private readonly List<GameObject> _activeChoiceObjects = new List<GameObject>();
        private readonly List<TextMeshProUGUI> _heatShimmerTexts = new List<TextMeshProUGUI>();
        private readonly List<Action> _choiceCallbacks = new List<Action>();

        private Action _onSilenceExpired;
        private float _silenceDuration;
        private float _silenceElapsed;
        private float _currentSensoryHeat;
        private bool _silenceActive;

        // Modal visibility flags (zero-overlap state machine)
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

        public void BuildUI(Camera mainCam)
        {
            targetCamera = mainCam;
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

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildOpenAirGameplayHud(canvasGo.transform);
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
            RefreshLayerVisibility();
        }

        // =====================================================================
        // 1. OPEN-AIR GAMEPLAY HUD (ZERO BLACK BACKING + DETROIT CHOICE CLUSTER)
        // =====================================================================

        private void BuildOpenAirGameplayHud(Transform root)
        {
            _letterboxGroup = new GameObject("OpenAirGameplayHUD");
            _letterboxGroup.transform.SetParent(root, false);
            var hudRect = _letterboxGroup.AddComponent<RectTransform>();
            StretchFull(hudRect);

            // --- TOP-LEFT PERSONA 5 FLOATING GRAPHIC RIBBON (ZERO BLACK SLAB) ---
            var ribbonAnchor = new GameObject("P5DateRibbonAnchor");
            ribbonAnchor.transform.SetParent(_letterboxGroup.transform, false);
            var rRt = ribbonAnchor.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 1f);
            rRt.anchorMax = new Vector2(0f, 1f);
            rRt.pivot = new Vector2(0f, 1f);
            rRt.anchoredPosition = new Vector2(38f, -26f);
            rRt.sizeDelta = new Vector2(470f, 118f);

            // Slanted Cobalt offset architectural backing strip
            var dateShadow = CJKFontProvider.CreatePanel("DateRibbonShadow", rRt, Palette.CobaltSky);
            dateShadow.raycastTarget = false;
            dateShadow.rectTransform.anchorMin = new Vector2(0f, 1f);
            dateShadow.rectTransform.anchorMax = new Vector2(0f, 1f);
            dateShadow.rectTransform.pivot = new Vector2(0f, 1f);
            dateShadow.rectTransform.anchoredPosition = new Vector2(7f, -7f);
            dateShadow.rectTransform.sizeDelta = new Vector2(314f, 46f);
            dateShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2.4f);

            // Slanted SunGold primary ribbon
            var dateStrip = CJKFontProvider.CreatePanel("DateRibbonGold", rRt, Palette.SunGold);
            dateStrip.raycastTarget = false;
            dateStrip.rectTransform.anchorMin = new Vector2(0f, 1f);
            dateStrip.rectTransform.anchorMax = new Vector2(0f, 1f);
            dateStrip.rectTransform.pivot = new Vector2(0f, 1f);
            dateStrip.rectTransform.anchoredPosition = Vector2.zero;
            dateStrip.rectTransform.sizeDelta = new Vector2(314f, 46f);
            dateStrip.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2.4f);

            _hudDateText = CJKFontProvider.CreateText("HudDateText", dateStrip.transform, "序章 · 马朗戈养老院", 24f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _hudDateText.fontStyle = FontStyles.Bold;
            _hudDateText.rectTransform.anchorMin = new Vector2(0.05f, 0.05f);
            _hudDateText.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
            _hudDateText.rectTransform.offsetMin = _hudDateText.rectTransform.offsetMax = Vector2.zero;

            // Angled Temperature graphic stamp beside date ribbon
            var tempShadow = CJKFontProvider.CreatePanel("TempStampShadow", rRt, Palette.UltramarineShadow);
            tempShadow.raycastTarget = false;
            tempShadow.rectTransform.anchorMin = new Vector2(0f, 1f);
            tempShadow.rectTransform.anchorMax = new Vector2(0f, 1f);
            tempShadow.rectTransform.pivot = new Vector2(0f, 1f);
            tempShadow.rectTransform.anchoredPosition = new Vector2(328f, -12f);
            tempShadow.rectTransform.sizeDelta = new Vector2(106f, 42f);
            tempShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3.0f);

            _hudTempBadgeImg = CJKFontProvider.CreatePanel("TempStampFill", rRt, Palette.CoralTerracotta);
            _hudTempBadgeImg.raycastTarget = false;
            _hudTempBadgeImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            _hudTempBadgeImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hudTempBadgeImg.rectTransform.pivot = new Vector2(0f, 1f);
            _hudTempBadgeImg.rectTransform.anchoredPosition = new Vector2(322f, -6f);
            _hudTempBadgeImg.rectTransform.sizeDelta = new Vector2(106f, 42f);
            _hudTempBadgeImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3.0f);

            _hudTempText = CJKFontProvider.CreateText("HudTempText", _hudTempBadgeImg.transform, "32°C", 24f, OpenAirIvory, TextAlignmentOptions.Center, openAirOutline: true);
            _hudTempText.fontStyle = FontStyles.Bold;
            StretchFull(_hudTempText.rectTransform);

            // Floating Daily Action Slot Pips (under ribbon, shown during Algiers calendar days)
            _hudPipsRow = new GameObject("HudActionPips");
            _hudPipsRow.transform.SetParent(rRt, false);
            var pipsRt = _hudPipsRow.AddComponent<RectTransform>();
            pipsRt.anchorMin = new Vector2(0f, 1f);
            pipsRt.anchorMax = new Vector2(0f, 1f);
            pipsRt.pivot = new Vector2(0f, 1f);
            pipsRt.anchoredPosition = new Vector2(8f, -58f);
            pipsRt.sizeDelta = new Vector2(260f, 24f);

            var pipsLabel = CJKFontProvider.CreateText("PipsLabel", pipsRt, "行动", 18f, OpenAirIvory, TextAlignmentOptions.Left, openAirOutline: true);
            pipsLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            pipsLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
            pipsLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            pipsLabel.rectTransform.anchoredPosition = Vector2.zero;
            pipsLabel.rectTransform.sizeDelta = new Vector2(48f, 24f);

            for (int i = 0; i < 3; i++)
            {
                var pip = CJKFontProvider.CreateShape($"SlotPip_{i}", pipsRt, CJKFontProvider.GetCircleSprite(), Palette.SunGold);
                pip.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                pip.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                pip.rectTransform.anchoredPosition = new Vector2(64f + i * 24f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(14f, 14f);
                _hudSlotPips.Add(pip);
            }
            _hudPipsRow.SetActive(false);

            // Open-air Gaze / Scene Context Indicator (outlined ivory, ZERO dark box!)
            _gazeHintText = CJKFontProvider.CreateText("GazeHint", _letterboxGroup.transform, "", 21f, OpenAirIvory, TextAlignmentOptions.Left, openAirOutline: true);
            var gazeRt = _gazeHintText.rectTransform;
            gazeRt.anchorMin = new Vector2(0f, 1f);
            gazeRt.anchorMax = new Vector2(0f, 1f);
            gazeRt.pivot = new Vector2(0f, 1f);
            gazeRt.anchoredPosition = new Vector2(44f, -112f);
            gazeRt.sizeDelta = new Vector2(680f, 36f);

            // Top-right unobtrusive open-air key legend (no black box)
            var keyHint = CJKFontProvider.CreateText("KeyLegend", _letterboxGroup.transform, "[M]/[Tab] 阿尔及尔地图    [Esc] 菜单设置", 19f, new Color(1f, 0.99f, 0.96f, 0.92f), TextAlignmentOptions.Right, openAirOutline: true);
            var khRt = keyHint.rectTransform;
            khRt.anchorMin = new Vector2(1f, 1f);
            khRt.anchorMax = new Vector2(1f, 1f);
            khRt.pivot = new Vector2(1f, 1f);
            khRt.anchoredPosition = new Vector2(-36f, -28f);
            khRt.sizeDelta = new Vector2(420f, 34f);

            // --- DIEGETIC CENTER RETICLE (6px crisp ivory dot + subtle ultramarine halo) ---
            var reticleHalo = CJKFontProvider.CreateShape("ReticleHalo", _letterboxGroup.transform, CJKFontProvider.GetCircleSprite(), new Color(0.08f, 0.14f, 0.32f, 0.42f));
            reticleHalo.rectTransform.anchorMin = reticleHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticleHalo.rectTransform.sizeDelta = new Vector2(11f, 11f);

            var reticleDot = CJKFontProvider.CreateShape("ReticleDot", _letterboxGroup.transform, CJKFontProvider.GetCircleSprite(), OpenAirIvory);
            reticleDot.rectTransform.anchorMin = reticleDot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticleDot.rectTransform.sizeDelta = new Vector2(6f, 6f);

            // --- OPEN-AIR FLOATING LITERARY SUBTITLES (ZERO BLACK BOX) ---
            var subAnchor = new GameObject("OpenAirSubtitleAnchor");
            subAnchor.transform.SetParent(_letterboxGroup.transform, false);
            _subtitleRect = subAnchor.AddComponent<RectTransform>();
            _subtitleRect.anchorMin = new Vector2(0.10f, 0.045f);
            _subtitleRect.anchorMax = new Vector2(0.86f, 0.21f);
            _subtitleRect.offsetMin = _subtitleRect.offsetMax = Vector2.zero;

            // Delicate 3px SunGold vertical editorial hairline on left of active subtitle
            var accentLine = CJKFontProvider.CreatePanel("SubtitleGoldHairline", _subtitleRect, Palette.SunGold);
            accentLine.raycastTarget = false;
            accentLine.rectTransform.anchorMin = new Vector2(0f, 0.18f);
            accentLine.rectTransform.anchorMax = new Vector2(0f, 0.88f);
            accentLine.rectTransform.pivot = new Vector2(0f, 0.5f);
            accentLine.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
            accentLine.rectTransform.sizeDelta = new Vector2(3.5f, 0f);
            _subtitleAccentBar = accentLine.gameObject;
            _subtitleAccentBar.SetActive(false);

            _subtitleText = CJKFontProvider.CreateText("SubtitleText", _subtitleRect, "", 28f, OpenAirIvory, TextAlignmentOptions.BottomLeft, openAirOutline: true);
            _subtitleText.lineSpacing = 8f;
            StretchFull(_subtitleText.rectTransform);

            // --- DETROIT: BECOME HUMAN FLOATING GEOMETRIC CHOICE CLUSTER (RIGHT-CENTER) ---
            var detroitGo = new GameObject("DetroitChoiceCluster");
            detroitGo.transform.SetParent(_letterboxGroup.transform, false);
            _detroitClusterRoot = detroitGo.AddComponent<RectTransform>();
            _detroitClusterRoot.anchorMin = new Vector2(0.53f, 0.16f);
            _detroitClusterRoot.anchorMax = new Vector2(0.96f, 0.74f);
            _detroitClusterRoot.offsetMin = _detroitClusterRoot.offsetMax = Vector2.zero;

            // Central Geometric Hub Diamond
            var hubOuter = CJKFontProvider.CreateShape("DetroitHubOuter", _detroitClusterRoot, CJKFontProvider.GetHollowDiamondSprite(), OpenAirIvory);
            _detroitHubDiamond = hubOuter.rectTransform;
            _detroitHubDiamond.anchorMin = _detroitHubDiamond.anchorMax = new Vector2(0f, 0.5f);
            _detroitHubDiamond.pivot = new Vector2(0.5f, 0.5f);
            _detroitHubDiamond.anchoredPosition = new Vector2(56f, 0f);
            _detroitHubDiamond.sizeDelta = new Vector2(38f, 38f);

            var hubInner = CJKFontProvider.CreateShape("DetroitHubCore", _detroitHubDiamond, CJKFontProvider.GetDiamondSprite(), Palette.SunGold);
            hubInner.rectTransform.anchorMin = hubInner.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hubInner.rectTransform.sizeDelta = new Vector2(12f, 12f);

            // Radiating Choices Container (anchored at same center-left origin as hub!)
            var choicesGo = new GameObject("RadiatingChoices");
            choicesGo.transform.SetParent(_detroitClusterRoot, false);
            _detroitChoicesContainer = choicesGo.AddComponent<RectTransform>();
            _detroitChoicesContainer.anchorMin = _detroitChoicesContainer.anchorMax = new Vector2(0f, 0.5f);
            _detroitChoicesContainer.pivot = new Vector2(0f, 0.5f);
            _detroitChoicesContainer.anchoredPosition = new Vector2(56f, 0f);
            _detroitChoicesContainer.sizeDelta = new Vector2(760f, 520f);

            // Sleek Open-Air Silence Countdown Hairline directly beneath Hub (NO dark slab)
            var silRootGo = new GameObject("SilenceCountdown");
            silRootGo.transform.SetParent(_detroitClusterRoot, false);
            _silenceBarRoot = silRootGo;
            var silRt = silRootGo.AddComponent<RectTransform>();
            silRt.anchorMin = silRt.anchorMax = new Vector2(0f, 0.5f);
            silRt.pivot = new Vector2(0.5f, 1f);
            silRt.anchoredPosition = new Vector2(56f, -32f);
            silRt.sizeDelta = new Vector2(130f, 32f);

            var silTrack = CJKFontProvider.CreatePanel("SilenceTrack", silRt, new Color(1f, 0.99f, 0.96f, 0.28f));
            silTrack.raycastTarget = false;
            silTrack.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            silTrack.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            silTrack.rectTransform.offsetMin = silTrack.rectTransform.offsetMax = Vector2.zero;

            _silenceFill = CJKFontProvider.CreatePanel("SilenceFill", silTrack.transform, Palette.SunGold);
            _silenceFill.raycastTarget = false;
            StretchFull(_silenceFill.rectTransform);

            var silLabel = CJKFontProvider.CreateText("SilenceHint", silRt, "沉默 · 凝视", 15f, OpenAirIvory, TextAlignmentOptions.Center, openAirOutline: true);
            silLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            silLabel.rectTransform.anchorMax = new Vector2(1f, 0.72f);
            silLabel.rectTransform.offsetMin = silLabel.rectTransform.offsetMax = Vector2.zero;

            _silenceBarRoot.SetActive(false);
            _detroitClusterRoot.gameObject.SetActive(false);
        }

        // =====================================================================
        // 2. DIEGETIC FLOATING [E] PROMPT & SLUGGISH HOLD-TO-ACT GAUGE
        // =====================================================================

        private void BuildInteractAndHoldPrompts(Transform root)
        {
            // Floating [E] Diamond Badge + Label right beside screen center reticle (NO dark box!)
            _interactPromptRoot = new GameObject("DiegeticInteractPrompt");
            _interactPromptRoot.transform.SetParent(root, false);
            var iRt = _interactPromptRoot.AddComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(26f, -22f);
            iRt.sizeDelta = new Vector2(420f, 44f);

            // Thin crisp diagonal connector from reticle toward [E] diamond
            var leadLine = CJKFontProvider.CreatePanel("ReticleConnector", iRt, new Color(1f, 0.99f, 0.96f, 0.85f));
            leadLine.raycastTarget = false;
            leadLine.rectTransform.anchorMin = leadLine.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            leadLine.rectTransform.pivot = new Vector2(0f, 0.5f);
            leadLine.rectTransform.anchoredPosition = new Vector2(-18f, 10f);
            leadLine.rectTransform.sizeDelta = new Vector2(22f, 1.8f);
            leadLine.rectTransform.localEulerAngles = new Vector3(0f, 0f, -28f);

            var diamondBg = CJKFontProvider.CreateShape("InteractDiamondFill", iRt, CJKFontProvider.GetDiamondSprite(), Palette.SunGold);
            _interactDiamond = diamondBg.rectTransform;
            _interactDiamond.anchorMin = _interactDiamond.anchorMax = new Vector2(0f, 0.5f);
            _interactDiamond.pivot = new Vector2(0.5f, 0.5f);
            _interactDiamond.anchoredPosition = new Vector2(18f, 0f);
            _interactDiamond.sizeDelta = new Vector2(36f, 36f);

            var diamondRing = CJKFontProvider.CreateShape("InteractDiamondRing", _interactDiamond, CJKFontProvider.GetHollowDiamondSprite(), OpenAirIvory);
            diamondRing.rectTransform.anchorMin = diamondRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            diamondRing.rectTransform.sizeDelta = new Vector2(44f, 44f);

            var keyE = CJKFontProvider.CreateText("KeyE", _interactDiamond, "E", 20f, DeepUltramarineInk, TextAlignmentOptions.Center);
            keyE.fontStyle = FontStyles.Bold;
            StretchFull(keyE.rectTransform);

            _interactPromptText = CJKFontProvider.CreateText("PromptLabel", iRt, "", 23f, OpenAirIvory, TextAlignmentOptions.Left, openAirOutline: true);
            _interactPromptText.fontStyle = FontStyles.Bold;
            _interactPromptText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _interactPromptText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _interactPromptText.rectTransform.offsetMin = new Vector2(48f, 0f);
            _interactPromptText.rectTransform.offsetMax = Vector2.zero;

            _interactPromptRoot.SetActive(false);

            // Sluggish Hold-to-Act Geometric Progress Gauge (42C Beach Trigger & Chaplain Catharsis, NO dark box!)
            _holdPromptRoot = new GameObject("HoldActionGauge");
            _holdPromptRoot.transform.SetParent(root, false);
            var hRt = _holdPromptRoot.AddComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.28f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(480f, 76f);

            _holdLabelText = CJKFontProvider.CreateText("HoldLabel", hRt, "[长按 空格键]", 24f, Palette.SunGold, TextAlignmentOptions.Center, graphicOutline: true);
            _holdLabelText.fontStyle = FontStyles.Bold;
            _holdLabelText.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            _holdLabelText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _holdLabelText.rectTransform.offsetMin = _holdLabelText.rectTransform.offsetMax = Vector2.zero;

            var barOutline = CJKFontProvider.CreatePanel("HoldBarTrack", hRt, new Color(1f, 0.99f, 0.96f, 0.30f));
            barOutline.raycastTarget = false;
            barOutline.rectTransform.anchorMin = new Vector2(0.10f, 0.14f);
            barOutline.rectTransform.anchorMax = new Vector2(0.90f, 0.34f);
            barOutline.rectTransform.offsetMin = barOutline.rectTransform.offsetMax = Vector2.zero;

            // Crisp top & bottom ivory hairlines
            var topBorder = CJKFontProvider.CreatePanel("TopBorder", barOutline.transform, OpenAirIvory);
            topBorder.raycastTarget = false;
            topBorder.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBorder.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBorder.rectTransform.sizeDelta = new Vector2(0f, 2f);

            var botBorder = CJKFontProvider.CreatePanel("BotBorder", barOutline.transform, OpenAirIvory);
            botBorder.raycastTarget = false;
            botBorder.rectTransform.anchorMin = new Vector2(0f, 0f);
            botBorder.rectTransform.anchorMax = new Vector2(1f, 0f);
            botBorder.rectTransform.sizeDelta = new Vector2(0f, 2f);

            _holdFillImg = CJKFontProvider.CreatePanel("HoldFill", barOutline.transform, Palette.SunGold);
            _holdFillImg.raycastTarget = false;
            _holdFillImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            _holdFillImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            _holdFillImg.rectTransform.offsetMin = new Vector2(2f, 2f);
            _holdFillImg.rectTransform.offsetMax = new Vector2(-2f, -2f);

            var leftCap = CJKFontProvider.CreateShape("HoldCapL", barOutline.transform, CJKFontProvider.GetDiamondSprite(), OpenAirIvory);
            _holdLeftCap = leftCap.rectTransform;
            _holdLeftCap.anchorMin = _holdLeftCap.anchorMax = new Vector2(0f, 0.5f);
            _holdLeftCap.sizeDelta = new Vector2(16f, 16f);

            var rightCap = CJKFontProvider.CreateShape("HoldCapR", barOutline.transform, CJKFontProvider.GetDiamondSprite(), OpenAirIvory);
            _holdRightCap = rightCap.rectTransform;
            _holdRightCap.anchorMin = _holdRightCap.anchorMax = new Vector2(1f, 0.5f);
            _holdRightCap.sizeDelta = new Vector2(16f, 16f);

            _holdPromptRoot.SetActive(false);
        }

        // =====================================================================
        // 3. PERSONA 5 ANIMATED DIAGONAL DAY / TEMPERATURE TRANSITION BANNER
        // =====================================================================

        private void BuildDayTransitionBanner(Transform root)
        {
            _dayTransitionRoot = new GameObject("P5DayTransitionBanner");
            _dayTransitionRoot.transform.SetParent(root, false);
            var dtRt = _dayTransitionRoot.AddComponent<RectTransform>();
            StretchFull(dtRt);

            _dayTransGroup = _dayTransitionRoot.AddComponent<CanvasGroup>();
            _dayTransGroup.interactable = false;
            _dayTransGroup.blocksRaycasts = false;
            _dayTransGroup.alpha = 0f;

            var ribbonGo = new GameObject("SlantedRibbon");
            ribbonGo.transform.SetParent(dtRt, false);
            _dayTransRibbon = ribbonGo.AddComponent<RectTransform>();
            _dayTransRibbon.anchorMin = _dayTransRibbon.anchorMax = new Vector2(0.5f, 0.68f);
            _dayTransRibbon.pivot = new Vector2(0.5f, 0.5f);
            _dayTransRibbon.sizeDelta = new Vector2(920f, 128f);
            _dayTransRibbon.localEulerAngles = new Vector3(0f, 0f, -3.2f);

            // Cobalt offset accent slab
            var backBand = CJKFontProvider.CreatePanel("CobaltBackBand", _dayTransRibbon, Palette.CobaltSky);
            backBand.raycastTarget = false;
            backBand.rectTransform.anchorMin = Vector2.zero;
            backBand.rectTransform.anchorMax = Vector2.one;
            backBand.rectTransform.offsetMin = new Vector2(12f, -12f);
            backBand.rectTransform.offsetMax = new Vector2(12f, -12f);

            // Vibrant SunGold main diagonal banner
            var frontBand = CJKFontProvider.CreatePanel("SunGoldFrontBand", _dayTransRibbon, Palette.SunGold);
            frontBand.raycastTarget = false;
            StretchFull(frontBand.rectTransform);

            // Crisp ivory diagonal trim bar
            var trim = CJKFontProvider.CreatePanel("IvoryTrim", frontBand.transform, OpenAirIvory);
            trim.raycastTarget = false;
            trim.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            trim.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            trim.rectTransform.offsetMin = trim.rectTransform.offsetMax = Vector2.zero;

            _dayTransHeaderText = CJKFontProvider.CreateText("DayTransHeader", frontBand.transform, "六月第 3 日 · 周六", 42f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _dayTransHeaderText.fontStyle = FontStyles.Bold;
            _dayTransHeaderText.rectTransform.anchorMin = new Vector2(0.05f, 0.36f);
            _dayTransHeaderText.rectTransform.anchorMax = new Vector2(0.72f, 0.88f);
            _dayTransHeaderText.rectTransform.offsetMin = _dayTransHeaderText.rectTransform.offsetMax = Vector2.zero;

            _dayTransSublineText = CJKFontProvider.CreateText("DayTransSubline", frontBand.transform, "", 22f, new Color(0.09f, 0.16f, 0.36f, 0.92f), TextAlignmentOptions.Left);
            _dayTransSublineText.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _dayTransSublineText.rectTransform.anchorMax = new Vector2(0.74f, 0.38f);
            _dayTransSublineText.rectTransform.offsetMin = _dayTransSublineText.rectTransform.offsetMax = Vector2.zero;

            _dayTransTempBadge = CJKFontProvider.CreatePanel("DayTransTempBadge", frontBand.transform, Palette.CoralTerracotta);
            _dayTransTempBadge.raycastTarget = false;
            _dayTransTempBadge.rectTransform.anchorMin = new Vector2(0.76f, 0.14f);
            _dayTransTempBadge.rectTransform.anchorMax = new Vector2(0.96f, 0.84f);
            _dayTransTempBadge.rectTransform.offsetMin = _dayTransTempBadge.rectTransform.offsetMax = Vector2.zero;
            _dayTransTempBadge.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4.5f);

            _dayTransTempText = CJKFontProvider.CreateText("DayTransTempText", _dayTransTempBadge.transform, "31°C", 38f, OpenAirIvory, TextAlignmentOptions.Center, graphicOutline: true);
            _dayTransTempText.fontStyle = FontStyles.Bold;
            StretchFull(_dayTransTempText.rectTransform);

            _dayTransitionRoot.SetActive(false);
        }

        // =====================================================================
        // 4. PERSONA 5 STYLIZED INTERACTIVE ALGIERS DISTRICT EVENT MAP
        // =====================================================================

        private void BuildAlgiersEventMapOverlay(Transform root)
        {
            // Translucent vibrant Mediterranean Cobalt blueprint backdrop (ZERO opaque black!)
            var bg = CJKFontProvider.CreatePanel("AlgiersDistrictMapOverlay", root, MapCobaltWash);
            _calendarOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Architectural Map Board (Bright Warm Mediterranean Parchment)
            _mapBoardBg = CJKFontProvider.CreatePanel("AlgiersMapBoard", bg.transform, WarmParchment);
            var boardRt = _mapBoardBg.rectTransform;
            boardRt.anchorMin = new Vector2(0.055f, 0.065f);
            boardRt.anchorMax = new Vector2(0.945f, 0.925f);
            boardRt.offsetMin = boardRt.offsetMax = Vector2.zero;

            // Crisp Cobalt border frame around the parchment map board
            AddBorderFrame(boardRt, Palette.CobaltSky, 4f);

            // Stylized Architectural Algiers Waterfront Vector Map Graphics
            BuildAlgiersVectorMapArtwork(boardRt);

            // Interactive Pulsing Pins Layer (sits right on top of the Algiers map!)
            var pinsGo = new GameObject("DistrictEventPins");
            pinsGo.transform.SetParent(boardRt, false);
            _calPinsRoot = pinsGo.AddComponent<RectTransform>();
            StretchFull(_calPinsRoot);

            // Prison Collapse Bars Overlay (stark translucent cobalt + diagonal crimson/white iron bars)
            var barsGo = new GameObject("PrisonCollapseOverlay");
            barsGo.transform.SetParent(boardRt, false);
            _prisonBarsOverlay = barsGo;
            var barsRt = barsGo.AddComponent<RectTransform>();
            StretchFull(barsRt);
            for (int i = 0; i < 8; i++)
            {
                float x = 0.06f + i * 0.125f;
                var bar = CJKFontProvider.CreatePanel($"PrisonBar_{i}", barsRt, i % 2 == 0 ? new Color(0.86f, 0.10f, 0.15f, 0.34f) : new Color(0.92f, 0.95f, 1f, 0.22f));
                bar.raycastTarget = false;
                bar.rectTransform.anchorMin = new Vector2(x, -0.05f);
                bar.rectTransform.anchorMax = new Vector2(x + 0.016f, 1.05f);
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
                bar.rectTransform.localEulerAngles = new Vector3(0f, 0f, -6f);
            }
            _prisonBarsOverlay.SetActive(false);

            // --- BOLD ANGLED PERSONA 5 TOP-LEFT HEADER RIBBON (Date + Mercury Thermometer + Pips) ---
            var headerAnchor = new GameObject("P5MapHeader");
            headerAnchor.transform.SetParent(bg.transform, false);
            var hRt = headerAnchor.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.035f, 0.84f);
            hRt.anchorMax = new Vector2(0.62f, 0.97f);
            hRt.offsetMin = hRt.offsetMax = Vector2.zero;
            hRt.localEulerAngles = new Vector3(0f, 0f, -2.0f);

            var hdrShadow = CJKFontProvider.CreatePanel("MapHeaderShadow", hRt, Palette.CobaltSky);
            hdrShadow.raycastTarget = false;
            hdrShadow.rectTransform.anchorMin = Vector2.zero;
            hdrShadow.rectTransform.anchorMax = Vector2.one;
            hdrShadow.rectTransform.offsetMin = new Vector2(9f, -9f);
            hdrShadow.rectTransform.offsetMax = new Vector2(9f, -9f);

            var hdrGold = CJKFontProvider.CreatePanel("MapHeaderGold", hRt, Palette.SunGold);
            hdrGold.raycastTarget = false;
            StretchFull(hdrGold.rectTransform);

            _calDayHeader = CJKFontProvider.CreateText("MapDayHeader", hdrGold.transform, "六月第 3 日 · 周六", 36f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _calDayHeader.fontStyle = FontStyles.Bold;
            _calDayHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.42f);
            _calDayHeader.rectTransform.anchorMax = new Vector2(0.56f, 0.94f);
            _calDayHeader.rectTransform.offsetMin = _calDayHeader.rectTransform.offsetMax = Vector2.zero;

            // Action slot pips row inside bottom-left of P5 header
            _calSlotsText = CJKFontProvider.CreateText("MapSlotsText", hdrGold.transform, "今日剩余行动：", 21f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _calSlotsText.fontStyle = FontStyles.Bold;
            _calSlotsText.rectTransform.anchorMin = new Vector2(0.03f, 0.08f);
            _calSlotsText.rectTransform.anchorMax = new Vector2(0.32f, 0.42f);
            _calSlotsText.rectTransform.offsetMin = _calSlotsText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 3; i++)
            {
                var pip = CJKFontProvider.CreateShape($"MapPip_{i}", hdrGold.transform, CJKFontProvider.GetCircleSprite(), DeepUltramarineInk);
                pip.rectTransform.anchorMin = new Vector2(0.165f, 0.25f);
                pip.rectTransform.anchorMax = new Vector2(0.165f, 0.25f);
                pip.rectTransform.anchoredPosition = new Vector2(i * 26f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(16f, 16f);
                _calSlotPips.Add(pip);
            }

            // Dynamic Temperature Stamp + Visual Mercury Thermometer Bar
            _calTempBadgeBg = CJKFontProvider.CreatePanel("MapTempBadge", hdrGold.transform, Palette.CoralTerracotta);
            _calTempBadgeBg.raycastTarget = false;
            _calTempBadgeBg.rectTransform.anchorMin = new Vector2(0.57f, 0.14f);
            _calTempBadgeBg.rectTransform.anchorMax = new Vector2(0.97f, 0.88f);
            _calTempBadgeBg.rectTransform.offsetMin = _calTempBadgeBg.rectTransform.offsetMax = Vector2.zero;

            _calTempBadge = CJKFontProvider.CreateText("MapTempText", _calTempBadgeBg.transform, "31°C · 阿尔及尔盛夏", 25f, OpenAirIvory, TextAlignmentOptions.Left, openAirOutline: true);
            _calTempBadge.fontStyle = FontStyles.Bold;
            _calTempBadge.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
            _calTempBadge.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            _calTempBadge.rectTransform.offsetMin = _calTempBadge.rectTransform.offsetMax = Vector2.zero;

            // Thermometer glass tube + mercury bulb + glowing mercury fill
            var thermTrack = CJKFontProvider.CreatePanel("MercuryTrack", _calTempBadgeBg.transform, new Color(1f, 0.98f, 0.94f, 0.35f));
            thermTrack.raycastTarget = false;
            thermTrack.rectTransform.anchorMin = new Vector2(0.10f, 0.18f);
            thermTrack.rectTransform.anchorMax = new Vector2(0.94f, 0.36f);
            thermTrack.rectTransform.offsetMin = thermTrack.rectTransform.offsetMax = Vector2.zero;

            _calMercuryFill = CJKFontProvider.CreatePanel("MercuryFill", thermTrack.transform, Palette.SunGold);
            _calMercuryFill.raycastTarget = false;
            _calMercuryFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _calMercuryFill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            _calMercuryFill.rectTransform.offsetMin = _calMercuryFill.rectTransform.offsetMax = Vector2.zero;

            var thermBulb = CJKFontProvider.CreateShape("MercuryBulb", _calTempBadgeBg.transform, CJKFontProvider.GetCircleSprite(), OpenAirIvory);
            thermBulb.rectTransform.anchorMin = new Vector2(0.08f, 0.27f);
            thermBulb.rectTransform.anchorMax = new Vector2(0.08f, 0.27f);
            thermBulb.rectTransform.sizeDelta = new Vector2(18f, 18f);

            // --- TOP-RIGHT ANGLED CLOSE / RETURN TO STREET BUTTON ---
            var closeBtnImg = CJKFontProvider.CreatePanel("CloseMapBtn", bg.transform, Palette.CobaltSky);
            _closeMapBtnObj = closeBtnImg.gameObject;
            closeBtnImg.rectTransform.anchorMin = new Vector2(0.76f, 0.885f);
            closeBtnImg.rectTransform.anchorMax = new Vector2(0.955f, 0.955f);
            closeBtnImg.rectTransform.offsetMin = closeBtnImg.rectTransform.offsetMax = Vector2.zero;
            closeBtnImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.8f);
            AddBorderFrame(closeBtnImg.rectTransform, Palette.SunGold, 3f);

            var closeBtn = closeBtnImg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBtnImg;
            var closeColors = closeBtn.colors;
            closeColors.highlightedColor = Palette.CoralTerracotta;
            closeColors.pressedColor = Palette.SunGold;
            closeBtn.colors = closeColors;
            closeBtn.onClick.AddListener(() =>
            {
                PlayUiTickSafe();
                var cb = _calendarOnClose;
                HideCalendar();
                cb?.Invoke();
            });

            var closeLbl = CJKFontProvider.CreateText("CloseMapLabel", closeBtnImg.transform, "[M]/[Tab] 回到街道自由行走", 22f, OpenAirIvory, TextAlignmentOptions.Center, openAirOutline: true);
            closeLbl.fontStyle = FontStyles.Bold;
            StretchFull(closeLbl.rectTransform);

            // --- BOTTOM-RIGHT SLANTED BRIGHT IVORY P5 EVENT PREVIEW CARD ---
            var previewShadow = CJKFontProvider.CreatePanel("PreviewCardShadow", bg.transform, Palette.CobaltSky);
            previewShadow.raycastTarget = false;
            previewShadow.rectTransform.anchorMin = new Vector2(0.615f, 0.045f);
            previewShadow.rectTransform.anchorMax = new Vector2(0.965f, 0.295f);
            previewShadow.rectTransform.offsetMin = new Vector2(8f, -8f);
            previewShadow.rectTransform.offsetMax = new Vector2(8f, -8f);
            previewShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.3f);

            var previewCard = CJKFontProvider.CreatePanel("EventPreviewCard", bg.transform, ParchmentCard);
            previewCard.rectTransform.anchorMin = new Vector2(0.615f, 0.045f);
            previewCard.rectTransform.anchorMax = new Vector2(0.965f, 0.295f);
            previewCard.rectTransform.offsetMin = previewCard.rectTransform.offsetMax = Vector2.zero;
            previewCard.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.3f);
            AddBorderFrame(previewCard.rectTransform, Palette.CobaltSky, 2.5f);

            _previewAccentBar = CJKFontProvider.CreatePanel("PreviewAccentStripe", previewCard.transform, Palette.CoralTerracotta);
            _previewAccentBar.raycastTarget = false;
            _previewAccentBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            _previewAccentBar.rectTransform.anchorMax = new Vector2(0.022f, 1f);
            _previewAccentBar.rectTransform.offsetMin = _previewAccentBar.rectTransform.offsetMax = Vector2.zero;

            _previewTitleText = CJKFontProvider.CreateText("PreviewTitle", previewCard.transform, "阿尔及尔滨海街区地图", 25f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _previewTitleText.fontStyle = FontStyles.Bold;
            _previewTitleText.rectTransform.anchorMin = new Vector2(0.055f, 0.72f);
            _previewTitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            _previewTitleText.rectTransform.offsetMin = _previewTitleText.rectTransform.offsetMax = Vector2.zero;

            _previewNpcText = CJKFontProvider.CreateText("PreviewNpc", previewCard.transform, "悬停或点击地标查看事件", 19f, Palette.CoralTerracotta, TextAlignmentOptions.Left);
            _previewNpcText.fontStyle = FontStyles.Bold;
            _previewNpcText.rectTransform.anchorMin = new Vector2(0.055f, 0.56f);
            _previewNpcText.rectTransform.anchorMax = new Vector2(0.96f, 0.72f);
            _previewNpcText.rectTransform.offsetMin = _previewNpcText.rectTransform.offsetMax = Vector2.zero;

            _previewSummaryText = CJKFontProvider.CreateText("PreviewSummary", previewCard.transform, "在地图上查看阿尔及尔今日可触发的人物与事件，点击标记后走近交互。", 19f, new Color(0.14f, 0.20f, 0.36f, 0.94f), TextAlignmentOptions.TopLeft);
            _previewSummaryText.rectTransform.anchorMin = new Vector2(0.055f, 0.21f);
            _previewSummaryText.rectTransform.anchorMax = new Vector2(0.96f, 0.55f);
            _previewSummaryText.rectTransform.offsetMin = _previewSummaryText.rectTransform.offsetMax = Vector2.zero;

            _previewActionHintText = CJKFontProvider.CreateText("PreviewHint", previewCard.transform, "→ 点击设为步行目标，回到街道走近按 [E] 交互", 18f, Palette.CobaltSky, TextAlignmentOptions.Left);
            _previewActionHintText.fontStyle = FontStyles.Bold;
            _previewActionHintText.rectTransform.anchorMin = new Vector2(0.055f, 0.04f);
            _previewActionHintText.rectTransform.anchorMax = new Vector2(0.96f, 0.20f);
            _previewActionHintText.rectTransform.offsetMin = _previewActionHintText.rectTransform.offsetMax = Vector2.zero;

            _calendarOverlay.SetActive(false);
        }

        private void BuildAlgiersVectorMapArtwork(RectTransform boardRt)
        {
            var artGo = new GameObject("AlgiersVectorArtwork");
            artGo.transform.SetParent(boardRt, false);
            _mapStreetArtRoot = artGo;
            var artRt = artGo.AddComponent<RectTransform>();
            StretchFull(artRt);

            // Subtle cobalt architectural drafting grid
            Color gridCol = new Color(0.08f, 0.36f, 0.72f, 0.09f);
            for (int gx = 1; gx < 10; gx++)
            {
                var vl = CJKFontProvider.CreatePanel($"GridV_{gx}", artRt, gridCol);
                vl.raycastTarget = false;
                float x = gx * 0.1f;
                vl.rectTransform.anchorMin = new Vector2(x, 0f);
                vl.rectTransform.anchorMax = new Vector2(x, 1f);
                vl.rectTransform.sizeDelta = new Vector2(1.5f, 0f);
            }
            for (int gy = 1; gy < 6; gy++)
            {
                var hl = CJKFontProvider.CreatePanel($"GridH_{gy}", artRt, gridCol);
                hl.raycastTarget = false;
                float y = gy * 0.16f;
                hl.rectTransform.anchorMin = new Vector2(0f, y);
                hl.rectTransform.anchorMax = new Vector2(1f, y);
                hl.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            }

            // North Mediterranean Sea Bay (Turquoise + Cobalt deep band)
            var seaDeep = CJKFontProvider.CreatePanel("SeaDeep", artRt, Palette.CobaltSky);
            seaDeep.raycastTarget = false;
            seaDeep.rectTransform.anchorMin = new Vector2(0f, 0.85f);
            seaDeep.rectTransform.anchorMax = new Vector2(1f, 1f);
            seaDeep.rectTransform.offsetMin = seaDeep.rectTransform.offsetMax = Vector2.zero;

            var seaShore = CJKFontProvider.CreatePanel("SeaTurquoise", artRt, Palette.TurquoiseSea);
            seaShore.raycastTarget = false;
            seaShore.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            seaShore.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            seaShore.rectTransform.offsetMin = seaShore.rectTransform.offsetMax = Vector2.zero;

            // Stylized white wave accents + harbor pier
            for (int w = 0; w < 4; w++)
            {
                var wave = CJKFontProvider.CreatePanel($"Wave_{w}", artRt, new Color(1f, 1f, 1f, 0.55f));
                wave.raycastTarget = false;
                float wx = 0.12f + w * 0.22f;
                wave.rectTransform.anchorMin = new Vector2(wx, 0.79f + (w % 2) * 0.035f);
                wave.rectTransform.anchorMax = new Vector2(wx + 0.11f, 0.797f + (w % 2) * 0.035f);
                wave.rectTransform.offsetMin = wave.rectTransform.offsetMax = Vector2.zero;
            }

            var pier = CJKFontProvider.CreatePanel("HarborPier", artRt, Palette.WarmPlaster);
            pier.raycastTarget = false;
            pier.rectTransform.anchorMin = new Vector2(0.17f, 0.71f);
            pier.rectTransform.anchorMax = new Vector2(0.28f, 0.84f);
            pier.rectTransform.offsetMin = pier.rectTransform.offsetMax = Vector2.zero;

            var seaLabel = CJKFontProvider.CreateText("SeaTitle", artRt, "地中海 · 阿尔及尔海湾与海滨浴场", 21f, OpenAirIvory, TextAlignmentOptions.Center, openAirOutline: true);
            seaLabel.fontStyle = FontStyles.Bold;
            seaLabel.rectTransform.anchorMin = new Vector2(0.32f, 0.77f);
            seaLabel.rectTransform.anchorMax = new Vector2(0.72f, 0.85f);
            seaLabel.rectTransform.offsetMin = seaLabel.rectTransform.offsetMax = Vector2.zero;

            // Sunlit Coastal Boulevard & Parallel Tramway Tracks
            var mainRoad = CJKFontProvider.CreatePanel("MainBoulevard", artRt, new Color(0.95f, 0.82f, 0.58f, 0.92f));
            mainRoad.raycastTarget = false;
            mainRoad.rectTransform.anchorMin = new Vector2(0.02f, 0.44f);
            mainRoad.rectTransform.anchorMax = new Vector2(0.98f, 0.55f);
            mainRoad.rectTransform.offsetMin = mainRoad.rectTransform.offsetMax = Vector2.zero;

            var tramTrack1 = CJKFontProvider.CreatePanel("TramTrack1", artRt, new Color(0.08f, 0.40f, 0.75f, 0.65f));
            tramTrack1.raycastTarget = false;
            tramTrack1.rectTransform.anchorMin = new Vector2(0.02f, 0.486f);
            tramTrack1.rectTransform.anchorMax = new Vector2(0.98f, 0.493f);
            tramTrack1.rectTransform.offsetMin = tramTrack1.rectTransform.offsetMax = Vector2.zero;

            var tramTrack2 = CJKFontProvider.CreatePanel("TramTrack2", artRt, new Color(0.93f, 0.36f, 0.21f, 0.70f));
            tramTrack2.raycastTarget = false;
            tramTrack2.rectTransform.anchorMin = new Vector2(0.02f, 0.506f);
            tramTrack2.rectTransform.anchorMax = new Vector2(0.98f, 0.513f);
            tramTrack2.rectTransform.offsetMin = tramTrack2.rectTransform.offsetMax = Vector2.zero;

            // Cross streets
            var crossL = CJKFontProvider.CreatePanel("CrossStreetL", artRt, new Color(0.95f, 0.84f, 0.64f, 0.85f));
            crossL.raycastTarget = false;
            crossL.rectTransform.anchorMin = new Vector2(0.28f, 0.12f);
            crossL.rectTransform.anchorMax = new Vector2(0.34f, 0.74f);
            crossL.rectTransform.offsetMin = crossL.rectTransform.offsetMax = Vector2.zero;

            var crossR = CJKFontProvider.CreatePanel("CrossStreetR", artRt, new Color(0.95f, 0.84f, 0.64f, 0.85f));
            crossR.raycastTarget = false;
            crossR.rectTransform.anchorMin = new Vector2(0.62f, 0.14f);
            crossR.rectTransform.anchorMax = new Vector2(0.68f, 0.74f);
            crossR.rectTransform.offsetMin = crossR.rectTransform.offsetMax = Vector2.zero;

            // Architectural Mediterranean District Blocks (flat vivid pop-art blocks!)
            CreateMapBlock(artRt, "Block_Cinema", new Vector2(0.06f, 0.58f), new Vector2(0.25f, 0.70f), new Color(0.96f, 0.62f, 0.24f, 0.50f), "海滨浴场 · 滑稽影院");
            CreateMapBlock(artRt, "Block_Celeste", new Vector2(0.36f, 0.58f), new Vector2(0.58f, 0.70f), new Color(0.00f, 0.71f, 0.85f, 0.30f), "塞莱斯特餐馆");
            CreateMapBlock(artRt, "Block_Boss", new Vector2(0.71f, 0.58f), new Vector2(0.93f, 0.71f), new Color(0.08f, 0.40f, 0.75f, 0.32f), "阿尔及尔货运行");
            CreateMapBlock(artRt, "Block_OldTown", new Vector2(0.06f, 0.15f), new Vector2(0.25f, 0.39f), new Color(0.97f, 0.78f, 0.31f, 0.52f), "老城港口 · 公寓走廊");
            CreateMapBlock(artRt, "Block_Meursault", new Vector2(0.37f, 0.26f), new Vector2(0.59f, 0.42f), new Color(0.93f, 0.36f, 0.21f, 0.38f), "默尔索二楼阳台（你在这里）");
            CreateMapBlock(artRt, "Block_Raymond", new Vector2(0.70f, 0.31f), new Vector2(0.93f, 0.42f), new Color(0.76f, 0.09f, 0.36f, 0.26f), "街角台球吧与楼道");

            // Subtle compass / map title stamp bottom-left
            var mapTag = CJKFontProvider.CreateText("DistrictStamp", artRt, "ALGIERS · 贝尔库尔街区动线图", 18f, new Color(0.08f, 0.21f, 0.45f, 0.52f), TextAlignmentOptions.Left);
            mapTag.fontStyle = FontStyles.Bold;
            mapTag.rectTransform.anchorMin = new Vector2(0.03f, 0.02f);
            mapTag.rectTransform.anchorMax = new Vector2(0.45f, 0.08f);
            mapTag.rectTransform.offsetMin = mapTag.rectTransform.offsetMax = Vector2.zero;
        }

        private static void CreateMapBlock(RectTransform parent, string name, Vector2 min, Vector2 max, Color fill, string label)
        {
            var block = CJKFontProvider.CreatePanel(name, parent, fill);
            block.raycastTarget = false;
            block.rectTransform.anchorMin = min;
            block.rectTransform.anchorMax = max;
            block.rectTransform.offsetMin = block.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(block.rectTransform, new Color(0.08f, 0.21f, 0.45f, 0.35f), 2f);

            var lbl = CJKFontProvider.CreateText("BlockLabel", block.transform, label, 17f, new Color(0.08f, 0.16f, 0.36f, 0.72f), TextAlignmentOptions.BottomRight);
            lbl.fontStyle = FontStyles.Bold;
            lbl.rectTransform.anchorMin = new Vector2(0.05f, 0.06f);
            lbl.rectTransform.anchorMax = new Vector2(0.95f, 0.48f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // 5. TITLE SCREEN (TRANSLUCENT MEDITERRANEAN VEIL, ZERO OPAQUE BLACK)
        // =====================================================================

        private void BuildTitleOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("TitleOverlay", root, new Color(0.08f, 0.17f, 0.36f, 0.46f));
            _titleOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Subtle warm SunGold editorial rule across center
            var goldRule = CJKFontProvider.CreatePanel("TitleGoldRule", bg.transform, Palette.SunGold);
            goldRule.raycastTarget = false;
            goldRule.rectTransform.anchorMin = new Vector2(0.28f, 0.465f);
            goldRule.rectTransform.anchorMax = new Vector2(0.72f, 0.470f);
            goldRule.rectTransform.offsetMin = goldRule.rectTransform.offsetMax = Vector2.zero;

            _titleText = CJKFontProvider.CreateText(
                "OpeningQuote",
                bg.transform,
                "今天，妈妈死了。也许是在昨天，我不知道。\n\n<size=25><color=#FFE5B4>《局外人》3D 交互式小说 · 阿尔及尔盛夏</color></size>",
                44f,
                OpenAirIvory,
                TextAlignmentOptions.Center,
                graphicOutline: true);
            _titleText.fontStyle = FontStyles.Bold;
            _titleText.rectTransform.anchorMin = new Vector2(0.10f, 0.46f);
            _titleText.rectTransform.anchorMax = new Vector2(0.90f, 0.80f);
            _titleText.rectTransform.offsetMin = _titleText.rectTransform.offsetMax = Vector2.zero;

            _titlePromptText = CJKFontProvider.CreateText(
                "StartPrompt",
                bg.transform,
                "◆  按 空格键 或 点击画面进入盛夏  ◆",
                26f,
                Palette.SunGold,
                TextAlignmentOptions.Center,
                graphicOutline: true);
            _titlePromptText.fontStyle = FontStyles.Bold;
            _titlePromptText.rectTransform.anchorMin = new Vector2(0.20f, 0.28f);
            _titlePromptText.rectTransform.anchorMax = new Vector2(0.80f, 0.40f);
            _titlePromptText.rectTransform.offsetMin = _titlePromptText.rectTransform.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // 6. CLEAN PAUSE & AUDIO SETTINGS OVERLAY (BRIGHT EDITORIAL PARCHMENT)
        // =====================================================================

        private void BuildPauseOverlay(Transform root)
        {
            var veil = CJKFontProvider.CreatePanel("PauseOverlay", root, new Color(0.08f, 0.18f, 0.38f, 0.62f));
            _pauseOverlay = veil.gameObject;
            StretchFull(veil.rectTransform);

            // Offset Cobalt shadow card
            var cardShadow = CJKFontProvider.CreatePanel("PauseCardShadow", veil.transform, Palette.CobaltSky);
            cardShadow.raycastTarget = false;
            cardShadow.rectTransform.anchorMin = cardShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cardShadow.rectTransform.anchoredPosition = new Vector2(10f, -10f);
            cardShadow.rectTransform.sizeDelta = new Vector2(760f, 590f);

            // Bright Warm Parchment Editorial Card (NO dark black modal!)
            var card = CJKFontProvider.CreatePanel("PauseCard", veil.transform, WarmParchment);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(760f, 590f);
            AddBorderFrame(card.rectTransform, Palette.CobaltSky, 3f);

            // Slanted SunGold top header ribbon
            var headerRibbon = CJKFontProvider.CreatePanel("PauseHeaderRibbon", card.transform, Palette.SunGold);
            headerRibbon.raycastTarget = false;
            headerRibbon.rectTransform.anchorMin = new Vector2(-0.03f, 0.87f);
            headerRibbon.rectTransform.anchorMax = new Vector2(0.66f, 0.99f);
            headerRibbon.rectTransform.offsetMin = headerRibbon.rectTransform.offsetMax = Vector2.zero;
            headerRibbon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -1.8f);

            var hdrTitle = CJKFontProvider.CreateText("PauseTitle", headerRibbon.transform, "暂停与声景设置  ·  PAUSE", 28f, DeepUltramarineInk, TextAlignmentOptions.Left);
            hdrTitle.fontStyle = FontStyles.Bold;
            hdrTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            hdrTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            hdrTitle.rectTransform.offsetMin = hdrTitle.rectTransform.offsetMax = Vector2.zero;

            // Resume Primary Button
            CreateEditorialButton(card.transform, "BtnResume", "继续体验  [Esc]", new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.82f), Palette.CobaltSky, OpenAirIvory, () =>
            {
                PlayUiTickSafe();
                SetPauseMenuVisible(false);
                _onPauseResume?.Invoke();
            });

            // Audio Sliders Section
            _ambienceSlider = CreateEditorialSlider(card.transform, "AmbienceSlider", "环境音景音量", 0.72f, 0.60f, out _ambiencePctText, val =>
            {
                if (_ambiencePctText != null) _ambiencePctText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                ApplyVolumeChange();
            });

            _sfxSlider = CreateEditorialSlider(card.transform, "SfxSlider", "交互音效音量", 0.85f, 0.47f, out _sfxPctText, val =>
            {
                if (_sfxPctText != null) _sfxPctText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                ApplyVolumeChange();
            });

            // Quick Chapter Jump Section
            var jumpHdr = CJKFontProvider.CreateText("JumpHeader", card.transform, "快速章节跳转", 20f, Palette.CobaltSky, TextAlignmentOptions.Left);
            jumpHdr.fontStyle = FontStyles.Bold;
            jumpHdr.rectTransform.anchorMin = new Vector2(0.08f, 0.35f);
            jumpHdr.rectTransform.anchorMax = new Vector2(0.92f, 0.41f);
            jumpHdr.rectTransform.offsetMin = jumpHdr.rectTransform.offsetMax = Vector2.zero;

            string[] stageNames = { "序章守灵", "阿尔及尔日程", "42°C 海滩", "木偶法庭" };
            for (int i = 0; i < stageNames.Length; i++)
            {
                int stageIdx = i;
                float x0 = 0.08f + i * 0.215f;
                float x1 = x0 + 0.195f;
                CreateEditorialButton(card.transform, $"BtnJump_{i}", stageNames[i], new Vector2(x0, 0.23f), new Vector2(x1, 0.33f), ParchmentCard, DeepUltramarineInk, () =>
                {
                    PlayUiTickSafe();
                    SetPauseMenuVisible(false);
                    _onPauseJumpStage?.Invoke(stageIdx);
                }, borderColor: Palette.CobaltSky);
            }

            // Restart Run Button
            CreateEditorialButton(card.transform, "BtnRestart", "重新开始人生轨迹", new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.17f), Palette.CoralTerracotta, OpenAirIvory, () =>
            {
                PlayUiTickSafe();
                SetPauseMenuVisible(false);
                _onPauseRestart?.Invoke();
            });

            _pauseOverlay.SetActive(false);
        }

        // =====================================================================
        // 7. UPGRADED TWO-COLUMN EDITORIAL POST-GAME JUDICIAL DOSSIER
        // =====================================================================

        private void BuildDossierOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("JudicialDossierOverlay", root, new Color(0.08f, 0.17f, 0.36f, 0.84f));
            _dossierOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Top Editorial Banner (Angled SunGold & Crimson Stamp)
            var titleRibbon = CJKFontProvider.CreatePanel("DossierTitleRibbon", bg.transform, Palette.SunGold);
            titleRibbon.raycastTarget = false;
            titleRibbon.rectTransform.anchorMin = new Vector2(0.05f, 0.875f);
            titleRibbon.rectTransform.anchorMax = new Vector2(0.95f, 0.965f);
            titleRibbon.rectTransform.offsetMin = titleRibbon.rectTransform.offsetMax = Vector2.zero;
            titleRibbon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -0.7f);
            AddBorderFrame(titleRibbon.rectTransform, Palette.CobaltSky, 3f);

            var stamp = CJKFontProvider.CreatePanel("JudicialStamp", titleRibbon.transform, Palette.ProsecutorScarlet);
            stamp.raycastTarget = false;
            stamp.rectTransform.anchorMin = new Vector2(0.015f, 0.16f);
            stamp.rectTransform.anchorMax = new Vector2(0.145f, 0.84f);
            stamp.rectTransform.offsetMin = stamp.rectTransform.offsetMax = Vector2.zero;
            var stampTxt = CJKFontProvider.CreateText("StampText", stamp.transform, "终审卷宗", 22f, OpenAirIvory, TextAlignmentOptions.Center);
            stampTxt.fontStyle = FontStyles.Bold;
            StretchFull(stampTxt.rectTransform);

            _dossierEndingTitle = CJKFontProvider.CreateText("EndingTitle", titleRibbon.transform, "", 34f, DeepUltramarineInk, TextAlignmentOptions.Left);
            _dossierEndingTitle.fontStyle = FontStyles.Bold;
            _dossierEndingTitle.rectTransform.anchorMin = new Vector2(0.165f, 0.08f);
            _dossierEndingTitle.rectTransform.anchorMax = new Vector2(0.98f, 0.92f);
            _dossierEndingTitle.rectTransform.offsetMin = _dossierEndingTitle.rectTransform.offsetMax = Vector2.zero;

            // --- LEFT COLUMN (41% width): Hidden Psychological Trajectory & 6 NPC Bonds ---
            var leftSheet = CJKFontProvider.CreatePanel("DossierLeftSheet", bg.transform, WarmParchment);
            leftSheet.rectTransform.anchorMin = new Vector2(0.05f, 0.145f);
            leftSheet.rectTransform.anchorMax = new Vector2(0.455f, 0.855f);
            leftSheet.rectTransform.offsetMin = leftSheet.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(leftSheet.rectTransform, Palette.CobaltSky, 2.5f);

            var leftHdr = CJKFontProvider.CreatePanel("LeftHeaderBar", leftSheet.transform, Palette.CobaltSky);
            leftHdr.raycastTarget = false;
            leftHdr.rectTransform.anchorMin = new Vector2(0f, 0.91f);
            leftHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftHdr.rectTransform.offsetMin = leftHdr.rectTransform.offsetMax = Vector2.zero;
            var leftHdrTxt = CJKFontProvider.CreateText("LeftHdrTxt", leftHdr.transform, "隐藏内在维度 & 六人群像终局", 22f, OpenAirIvory, TextAlignmentOptions.Left);
            leftHdrTxt.fontStyle = FontStyles.Bold;
            leftHdrTxt.rectTransform.anchorMin = new Vector2(0.04f, 0f);
            leftHdrTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            leftHdrTxt.rectTransform.offsetMin = leftHdrTxt.rectTransform.offsetMax = Vector2.zero;

            // Visual hidden stats bars container (revealed ONLY here in post-game dossier!)
            var barsGo = new GameObject("HiddenStatsBars");
            barsGo.transform.SetParent(leftSheet.transform, false);
            _dossierStatsBarsRoot = barsGo.AddComponent<RectTransform>();
            _dossierStatsBarsRoot.anchorMin = new Vector2(0.04f, 0.62f);
            _dossierStatsBarsRoot.anchorMax = new Vector2(0.96f, 0.89f);
            _dossierStatsBarsRoot.offsetMin = _dossierStatsBarsRoot.offsetMax = Vector2.zero;

            _dossierLeftText = CJKFontProvider.CreateText("DossierLeftText", leftSheet.transform, "", 20f, DeepUltramarineInk, TextAlignmentOptions.TopLeft);
            _dossierLeftText.lineSpacing = 6f;
            _dossierLeftText.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
            _dossierLeftText.rectTransform.anchorMax = new Vector2(0.96f, 0.60f);
            _dossierLeftText.rectTransform.offsetMin = _dossierLeftText.rectTransform.offsetMax = Vector2.zero;

            // --- RIGHT COLUMN (51% width): Scrollable Micro-Interactions vs Prosecutor Distortion ---
            var rightSheet = CJKFontProvider.CreatePanel("DossierRightSheet", bg.transform, ParchmentCard);
            rightSheet.rectTransform.anchorMin = new Vector2(0.475f, 0.145f);
            rightSheet.rectTransform.anchorMax = new Vector2(0.95f, 0.855f);
            rightSheet.rectTransform.offsetMin = rightSheet.rectTransform.offsetMax = Vector2.zero;
            AddBorderFrame(rightSheet.rectTransform, Palette.ProsecutorScarlet, 2.5f);

            var rightHdr = CJKFontProvider.CreatePanel("RightHeaderBar", rightSheet.transform, Palette.ProsecutorScarlet);
            rightHdr.raycastTarget = false;
            rightHdr.rectTransform.anchorMin = new Vector2(0f, 0.91f);
            rightHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightHdr.rectTransform.offsetMin = rightHdr.rectTransform.offsetMax = Vector2.zero;
            var rightHdrTxt = CJKFontProvider.CreateText("RightHdrTxt", rightHdr.transform, "客观微行为档案  vs  检察官荒诞定性（可滚动）", 22f, OpenAirIvory, TextAlignmentOptions.Left);
            rightHdrTxt.fontStyle = FontStyles.Bold;
            rightHdrTxt.rectTransform.anchorMin = new Vector2(0.035f, 0f);
            rightHdrTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            rightHdrTxt.rectTransform.offsetMin = rightHdrTxt.rectTransform.offsetMax = Vector2.zero;

            // ScrollRect + RectMask2D Viewport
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
            vlg.padding = new RectOffset(8, 12, 8, 18);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _dossierRightText = CJKFontProvider.CreateText("DossierRightBody", contentRt, "", 20f, DeepUltramarineInk, TextAlignmentOptions.TopLeft);
            _dossierRightText.lineSpacing = 7f;

            _dossierScrollRect.viewport = vpRt;
            _dossierScrollRect.content = contentRt;

            // --- BOTTOM ACTION BAR (Clickable Restart + Chapter Replay Buttons) ---
            CreateEditorialButton(bg.transform, "DossierRestartBtn", "重新开始人生轨迹 [R]", new Vector2(0.05f, 0.045f), new Vector2(0.31f, 0.115f), Palette.CoralTerracotta, OpenAirIvory, () =>
            {
                PlayUiTickSafe();
                _onPauseRestart?.Invoke();
            });

            string[] replayLabels = { "[1] 序章守灵", "[2] 阿尔及尔日程", "[3] 42°C海滩", "[4] 木偶法庭" };
            for (int i = 0; i < replayLabels.Length; i++)
            {
                int idx = i;
                float x0 = 0.335f + i * 0.155f;
                CreateEditorialButton(bg.transform, $"DossierReplay_{i}", replayLabels[i], new Vector2(x0, 0.045f), new Vector2(x0 + 0.145f, 0.115f), WarmParchment, DeepUltramarineInk, () =>
                {
                    PlayUiTickSafe();
                    _onPauseJumpStage?.Invoke(idx);
                }, borderColor: Palette.SunGold);
            }

            _dossierOverlay.SetActive(false);
        }

        // =====================================================================
        // PUBLIC API (ALL EXISTING + ALL FROZEN V2 + USER PIVOT METHODS)
        // =====================================================================

        public void ShowTitle(bool visible)
        {
            _isTitleVisible = visible;
            if (visible)
            {
                _silenceActive = false;
                _isCalendarVisible = false;
                _isDossierVisible = false;
                IsPauseMenuOpen = false;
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
            if (_hudDateText != null && !string.IsNullOrEmpty(dayHeader))
            {
                _hudDateText.text = dayHeader;
            }
            if (_hudTempText != null)
            {
                _hudTempText.text = $"{tempC}°C";
            }
            if (_hudTempBadgeImg != null)
            {
                _hudTempBadgeImg.color = GetHeatColor(tempC);
            }
            if (_hudPipsRow != null)
            {
                bool showPips = remainingSlots >= 0;
                _hudPipsRow.SetActive(showPips);
                if (showPips)
                {
                    for (int i = 0; i < _hudSlotPips.Count; i++)
                    {
                        bool visiblePip = i < Mathf.Max(2, remainingSlots);
                        _hudSlotPips[i].gameObject.SetActive(visiblePip);
                        bool filled = i < remainingSlots;
                        _hudSlotPips[i].sprite = filled ? CJKFontProvider.GetCircleSprite() : CJKFontProvider.GetHollowCircleSprite();
                        _hudSlotPips[i].color = filled ? Palette.SunGold : new Color(1f, 0.99f, 0.96f, 0.55f);
                    }
                }
            }
        }

        public void ShowSubtitleBeat(string speakerAndLine, IList<ChoiceSpec> choices, float sensoryHeat, float silenceSeconds = 0f, Action onSilence = null)
        {
            _isTitleVisible = false;
            _isCalendarVisible = false;
            _isDossierVisible = false;

            if (_subtitleText != null)
            {
                _subtitleText.text = speakerAndLine ?? "";
            }
            bool hasText = !string.IsNullOrWhiteSpace(speakerAndLine);
            if (_subtitleAccentBar != null)
            {
                _subtitleAccentBar.SetActive(hasText);
            }

            _currentSensoryHeat = sensoryHeat;
            ClearChoices();

            bool hasChoices = choices != null && choices.Count > 0;
            if (_subtitleRect != null)
            {
                // Keep subtitle cleanly on left-center when Detroit choice cluster occupies right-center
                _subtitleRect.anchorMin = hasChoices ? new Vector2(0.055f, 0.045f) : new Vector2(0.14f, 0.045f);
                _subtitleRect.anchorMax = hasChoices ? new Vector2(0.51f, 0.24f) : new Vector2(0.86f, 0.22f);
            }

            if (_detroitClusterRoot != null)
            {
                _detroitClusterRoot.gameObject.SetActive(hasChoices);
            }

            if (hasChoices)
            {
                BuildDetroitRadiatingChoices(choices);
            }

            _silenceDuration = silenceSeconds;
            _silenceElapsed = 0f;
            _onSilenceExpired = onSilence;
            _silenceActive = silenceSeconds > 0f && onSilence != null;
            if (_silenceBarRoot != null)
            {
                _silenceBarRoot.SetActive(_silenceActive && hasChoices);
            }

            RefreshLayerVisibility();
        }

        public void UpdateSubtitleTextOnly(string speakerAndLine)
        {
            if (_subtitleText != null)
            {
                _subtitleText.text = speakerAndLine ?? "";
            }
            bool hasText = !string.IsNullOrWhiteSpace(speakerAndLine);
            if (_subtitleAccentBar != null)
            {
                _subtitleAccentBar.SetActive(hasText);
            }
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
                _mapBoardBg.color = isPrisonCollapse ? PrisonBlueprintBg : WarmParchment;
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

            Color heatCol = isPrisonCollapse ? Palette.ProsecutorScarlet : GetHeatColor(tempC);
            if (_calTempBadgeBg != null) _calTempBadgeBg.color = heatCol;
            if (_calTempBadge != null)
            {
                _calTempBadge.text = isPrisonCollapse ? "铁窗 · 自由已剥夺" : $"{tempC}°C · 地中海晴";
            }
            if (_calMercuryFill != null)
            {
                float heatNorm = isPrisonCollapse ? 0.15f : Mathf.Clamp01(Mathf.InverseLerp(28f, 43f, tempC));
                _calMercuryFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.12f, heatNorm), 1f);
                _calMercuryFill.color = isPrisonCollapse ? Palette.ActorCoolSlate : Color.Lerp(Palette.SunGold, OpenAirIvory, heatNorm * 0.45f);
            }

            if (_calSlotsText != null)
            {
                _calSlotsText.text = isPrisonCollapse ? "铁窗无日程" : "今日行动：";
            }
            for (int i = 0; i < _calSlotPips.Count; i++)
            {
                bool show = !isPrisonCollapse && i < Mathf.Max(2, remainingSlots);
                _calSlotPips[i].gameObject.SetActive(show);
                if (show)
                {
                    bool filled = i < remainingSlots;
                    _calSlotPips[i].sprite = filled ? CJKFontProvider.GetCircleSprite() : CJKFontProvider.GetHollowCircleSprite();
                    _calSlotPips[i].color = filled ? DeepUltramarineInk : new Color(0.08f, 0.14f, 0.29f, 0.35f);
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
            _silenceActive = false;
            _isTitleVisible = false;
            _isCalendarVisible = false;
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
                    _holdLabelText.color = Color.Lerp(Palette.SunGold, Palette.NursePureRed, p);
                }
                if (_holdFillImg != null)
                {
                    _holdFillImg.rectTransform.anchorMax = new Vector2(p, 1f);
                    _holdFillImg.color = Color.Lerp(Palette.SunGold, Palette.NursePureRed, p);
                }
            }
            RefreshLayerVisibility();
        }

        public void ShowDayTransition(string dayHeader, int tempC, string subline)
        {
            if (_hudDateText != null && !string.IsNullOrEmpty(dayHeader)) _hudDateText.text = dayHeader;
            if (_hudTempText != null) _hudTempText.text = $"{tempC}°C";
            if (_hudTempBadgeImg != null) _hudTempBadgeImg.color = GetHeatColor(tempC);
            if (_dayTransitionRoot == null) return;

            if (_dayTransHeaderText != null) _dayTransHeaderText.text = dayHeader ?? "";
            if (_dayTransTempText != null) _dayTransTempText.text = $"{tempC}°C";
            if (_dayTransTempBadge != null) _dayTransTempBadge.color = GetHeatColor(tempC);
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
                var audio = FindAnyObjectByType<PhysiologicalAudioDirector>();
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
            if (index >= 0 && index < _choiceCallbacks.Count)
            {
                _choiceCallbacks[index]?.Invoke();
                return true;
            }
            return false;
        }

        public void TriggerSilenceNow()
        {
            if (_silenceActive)
            {
                _silenceActive = false;
                if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
                _onSilenceExpired?.Invoke();
            }
        }

        // =====================================================================
        // DETROIT: BECOME HUMAN FLOATING GEOMETRIC CHOICE BUILDER
        // =====================================================================

        private void BuildDetroitRadiatingChoices(IList<ChoiceSpec> choices)
        {
            if (_detroitChoicesContainer == null || choices == null) return;

            int count = Mathf.Min(choices.Count, 4);
            Vector2[] offsets = GetDetroitChoiceOffsets(count);

            for (int i = 0; i < count; i++)
            {
                var spec = choices[i];
                Vector2 targetPos = offsets[i];

                // 1. Razor-thin hairline connector from central diamond hub (0,0) to choice diamond badge
                float dist = targetPos.magnitude;
                float angleDeg = Mathf.Atan2(targetPos.y, targetPos.x) * Mathf.Rad2Deg;
                float trimStart = 22f;
                float trimEnd = 22f;
                float lineLen = Mathf.Max(12f, dist - trimStart - trimEnd);
                Vector2 dir = dist > 0.01f ? targetPos / dist : Vector2.right;

                var lineImg = CJKFontProvider.CreatePanel(
                    $"Connector_{i}",
                    _detroitChoicesContainer,
                    spec.isHypocriticalMask ? new Color(0.95f, 0.25f, 0.28f, 0.85f) : new Color(1f, 0.99f, 0.96f, 0.82f));
                lineImg.raycastTarget = false;
                lineImg.rectTransform.anchorMin = lineImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                lineImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                lineImg.rectTransform.anchoredPosition = dir * trimStart;
                lineImg.rectTransform.sizeDelta = new Vector2(lineLen, 1.8f);
                lineImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, angleDeg);
                _activeChoiceObjects.Add(lineImg.gameObject);

                // 2. Open-Air Floating Choice Node (NO opaque black button box!)
                var nodeGo = new GameObject($"DetroitChoice_{i}");
                nodeGo.transform.SetParent(_detroitChoicesContainer, false);
                var nodeRt = nodeGo.AddComponent<RectTransform>();
                nodeRt.anchorMin = nodeRt.anchorMax = new Vector2(0f, 0.5f);
                nodeRt.pivot = new Vector2(0f, 0.5f);
                nodeRt.anchoredPosition = targetPos;
                nodeRt.sizeDelta = new Vector2(540f, 64f);
                _activeChoiceObjects.Add(nodeGo);

                // Invisible hit target at rest (alpha 0); ultra-subtle luminous frost (alpha 0.16) on hover
                var hitImg = nodeGo.AddComponent<Image>();
                hitImg.sprite = CJKFontProvider.GetSolidSprite();
                hitImg.color = Color.white;

                var btn = nodeGo.AddComponent<Button>();
                btn.targetGraphic = hitImg;
                var cb = btn.colors;
                cb.normalColor = new Color(1f, 0.98f, 0.92f, 0.0f);
                cb.highlightedColor = new Color(1f, 0.97f, 0.88f, 0.16f);
                cb.pressedColor = new Color(1f, 0.72f, 0.22f, 0.24f);
                cb.selectedColor = new Color(1f, 0.97f, 0.88f, 0.12f);
                cb.colorMultiplier = 1f;
                cb.fadeDuration = 0.1f;
                btn.colors = cb;

                // Angular rotated diamond key badge (1/2/3/4)
                Color badgeColor = spec.isHypocriticalMask ? Palette.NursePureRed : Palette.SunGold;
                var badgeFill = CJKFontProvider.CreateShape("KeyDiamond", nodeRt, spec.isHypocriticalMask ? CJKFontProvider.GetHollowDiamondSprite() : CJKFontProvider.GetDiamondSprite(), badgeColor);
                badgeFill.rectTransform.anchorMin = badgeFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                badgeFill.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                badgeFill.rectTransform.anchoredPosition = Vector2.zero;
                badgeFill.rectTransform.sizeDelta = new Vector2(36f, 36f);

                var badgeOuter = CJKFontProvider.CreateShape("KeyDiamondOutline", badgeFill.transform, CJKFontProvider.GetHollowDiamondSprite(), OpenAirIvory);
                badgeOuter.rectTransform.anchorMin = badgeOuter.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                badgeOuter.rectTransform.sizeDelta = new Vector2(42f, 42f);

                var numTxt = CJKFontProvider.CreateText("KeyNum", badgeFill.transform, (i + 1).ToString(), 19f, spec.isHypocriticalMask ? OpenAirIvory : DeepUltramarineInk, TextAlignmentOptions.Center, openAirOutline: spec.isHypocriticalMask);
                numTxt.fontStyle = FontStyles.Bold;
                StretchFull(numTxt.rectTransform);

                // Crisp Open-Air Floating Label Text (NO black box!)
                Color textCol = spec.isHypocriticalMask ? MaskRoseInk : OpenAirIvory;
                var labelTxt = CJKFontProvider.CreateText("ChoiceLabel", nodeRt, spec.label, 23f, textCol, TextAlignmentOptions.MidlineLeft, openAirOutline: true);
                labelTxt.fontStyle = FontStyles.Bold;
                labelTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                labelTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                labelTxt.rectTransform.offsetMin = new Vector2(32f, 4f);
                labelTxt.rectTransform.offsetMax = new Vector2(-8f, -4f);

                // Angled SunGold/Cobalt hover underline (starts faint, flares bright on hover)
                var underline = CJKFontProvider.CreatePanel("HoverUnderline", nodeRt, spec.isHypocriticalMask ? Palette.NursePureRed : Palette.SunGold);
                underline.raycastTarget = false;
                underline.rectTransform.anchorMin = new Vector2(0f, 0f);
                underline.rectTransform.anchorMax = new Vector2(0.82f, 0f);
                underline.rectTransform.offsetMin = new Vector2(32f, 4f);
                underline.rectTransform.offsetMax = new Vector2(0f, 6.5f);
                underline.color = new Color(underline.color.r, underline.color.g, underline.color.b, 0.22f);

                // Hover visual polish via EventTrigger (no extra MonoBehaviour!)
                var trig = nodeGo.AddComponent<EventTrigger>();
                var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enterEntry.callback.AddListener(_ =>
                {
                    underline.color = spec.isHypocriticalMask ? Palette.NursePureRed : Palette.SunGold;
                    badgeFill.rectTransform.localScale = Vector3.one * 1.16f;
                    labelTxt.color = spec.isHypocriticalMask ? Palette.CoralTerracotta : Palette.SunGold;
                });
                trig.triggers.Add(enterEntry);

                var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exitEntry.callback.AddListener(_ =>
                {
                    underline.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.22f);
                    badgeFill.rectTransform.localScale = Vector3.one;
                    labelTxt.color = textCol;
                });
                trig.triggers.Add(exitEntry);

                if (spec.isHypocriticalMask)
                {
                    _heatShimmerTexts.Add(labelTxt);
                }

                Action wrapped = () =>
                {
                    _silenceActive = false;
                    if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
                    spec.onSelected?.Invoke();
                };
                _choiceCallbacks.Add(wrapped);
                btn.onClick.AddListener(() => wrapped());
            }
        }

        private static Vector2[] GetDetroitChoiceOffsets(int count)
        {
            switch (count)
            {
                case 1:
                    return new[] { new Vector2(126f, 0f) };
                case 2:
                    return new[] { new Vector2(118f, 68f), new Vector2(138f, -68f) };
                case 3:
                    return new[] { new Vector2(110f, 118f), new Vector2(150f, 0f), new Vector2(110f, -118f) };
                default:
                    return new[] { new Vector2(100f, 152f), new Vector2(146f, 52f), new Vector2(146f, -52f), new Vector2(100f, -152f) };
            }
        }

        // =====================================================================
        // PERSONA 5 ALGIERS DISTRICT EVENT MAP PIN BUILDER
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

            // Default preview to first unlocked card (or first card)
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
                    ? new Vector2(0.45f, 0.52f)
                    : ResolveDistrictPinPosition(c.id, i, fallbackSlots);

                var pinRoot = new GameObject($"MapPin_{c.id}");
                pinRoot.transform.SetParent(_calPinsRoot, false);
                var pRt = pinRoot.AddComponent<RectTransform>();
                pRt.anchorMin = pRt.anchorMax = normPos;
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = Vector2.zero;
                pRt.sizeDelta = new Vector2(56f, 56f);

                Color pinCol = c.locked ? Palette.ActorCoolSlate : c.accentColor;

                // Subtle pulsing radial beacon for active unlocked pins
                if (!c.locked)
                {
                    var pulseRing = CJKFontProvider.CreateShape("PulseGlow", pRt, CJKFontProvider.GetSoftRadialGlowSprite(), new Color(pinCol.r, pinCol.g, pinCol.b, 0.65f));
                    pulseRing.rectTransform.anchorMin = pulseRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    pulseRing.rectTransform.sizeDelta = new Vector2(88f, 88f);
                    _pulsingPinRings.Add(pulseRing.rectTransform);
                }

                // Crisp white outer diamond frame + vivid signature diamond core
                var outerDia = CJKFontProvider.CreateShape("PinOuter", pRt, CJKFontProvider.GetDiamondSprite(), OpenAirIvory);
                outerDia.rectTransform.anchorMin = outerDia.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                outerDia.rectTransform.sizeDelta = new Vector2(46f, 46f);

                var coreDia = CJKFontProvider.CreateShape("PinCore", pRt, CJKFontProvider.GetDiamondSprite(), pinCol);
                coreDia.rectTransform.anchorMin = coreDia.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                coreDia.rectTransform.sizeDelta = new Vector2(36f, 36f);

                bool isMilestone = !string.IsNullOrEmpty(c.locationTitle) && c.locationTitle.Contains("突破");
                string markerGlyph = c.locked ? "×" : (isMilestone ? "!" : "◆");
                var glyphTxt = CJKFontProvider.CreateText("PinGlyph", coreDia.transform, markerGlyph, 21f, OpenAirIvory, TextAlignmentOptions.Center, openAirOutline: true);
                glyphTxt.fontStyle = FontStyles.Bold;
                StretchFull(glyphTxt.rectTransform);

                // Angled Persona 5 floating graphic callout tag beside the pin
                var tagShadow = CJKFontProvider.CreatePanel("TagShadow", pRt, Palette.CobaltSky);
                tagShadow.raycastTarget = false;
                tagShadow.rectTransform.anchorMin = tagShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tagShadow.rectTransform.pivot = new Vector2(0f, 0.5f);
                tagShadow.rectTransform.anchoredPosition = new Vector2(28f, -4f);
                tagShadow.rectTransform.sizeDelta = new Vector2(252f, 66f);
                tagShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2.0f);

                string tagObjName = isPrisonCollapse ? "PrisonCollapseCardBtn" : "PinCalloutTag";
                var tagBg = CJKFontProvider.CreatePanel(tagObjName, pRt, c.locked ? new Color(0.84f, 0.86f, 0.90f, 0.92f) : ParchmentCard);
                tagBg.rectTransform.anchorMin = tagBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tagBg.rectTransform.pivot = new Vector2(0f, 0.5f);
                tagBg.rectTransform.anchoredPosition = new Vector2(24f, 0f);
                tagBg.rectTransform.sizeDelta = new Vector2(252f, 66f);
                tagBg.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2.0f);

                // Vivid 6px NPC signature accent stripe
                var stripe = CJKFontProvider.CreatePanel("NpcStripe", tagBg.transform, pinCol);
                stripe.raycastTarget = false;
                stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
                stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
                stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
                stripe.rectTransform.sizeDelta = new Vector2(7f, 0f);

                string statusBadge = c.locked ? "<color=#6E7A8E>[闭锁]</color>" : (isMilestone ? "<color=#D92626>[突破]</color>" : "<color=#1565C0>[可前往]</color>");
                string shortNpc = c.npcTag != null && c.npcTag.Length > 10 ? c.npcTag.Substring(0, 10) : (c.npcTag ?? "");
                string shortLoc = c.locationTitle != null && c.locationTitle.Length > 13 ? c.locationTitle.Substring(0, 13) + "…" : (c.locationTitle ?? "");
                string tagBody = $"<b>{shortNpc}</b> {statusBadge}\n<size=14>{shortLoc}</size>";

                var tagTxt = CJKFontProvider.CreateText("TagText", tagBg.transform, tagBody, 16.5f, c.locked ? Palette.ActorCoolSlate : DeepUltramarineInk, TextAlignmentOptions.MidlineLeft);
                tagTxt.overflowMode = TextOverflowModes.Ellipsis;
                tagTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
                tagTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.94f);
                tagTxt.rectTransform.offsetMin = tagTxt.rectTransform.offsetMax = Vector2.zero;

                // Button covers both the pin and its callout tag via tagBg + pin hit button
                var hitBtn = tagBg.gameObject.AddComponent<Button>();
                hitBtn.interactable = !c.locked;
                hitBtn.targetGraphic = tagBg;
                var cb = hitBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1f, 0.96f, 0.84f, 1f);
                cb.pressedColor = Palette.SunGold;
                cb.disabledColor = new Color(0.85f, 0.86f, 0.88f, 0.85f);
                hitBtn.colors = cb;

                CalendarCardSpec captured = c;
                hitBtn.onClick.AddListener(() =>
                {
                    PlayUiTickSafe();
                    captured.onSelect?.Invoke();
                });

                // Also allow clicking directly on the diamond icon itself
                var iconHit = outerDia.gameObject.AddComponent<Button>();
                outerDia.raycastTarget = true;
                iconHit.interactable = !c.locked;
                iconHit.targetGraphic = outerDia;
                iconHit.onClick.AddListener(() =>
                {
                    PlayUiTickSafe();
                    captured.onSelect?.Invoke();
                });

                // Hover updates the Bottom-Right P5 Event Preview Card immediately
                AttachPinHoverPreview(tagBg.gameObject, captured, isPrisonCollapse, pRt);
                AttachPinHoverPreview(outerDia.gameObject, captured, isPrisonCollapse, pRt);
            }
        }

        private void AttachPinHoverPreview(GameObject target, CalendarCardSpec spec, bool isPrisonCollapse, RectTransform scaleTarget)
        {
            var trig = target.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                UpdateMapPreviewCard(spec, isPrisonCollapse);
                if (!spec.locked && scaleTarget != null) scaleTarget.localScale = Vector3.one * 1.07f;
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
            if (spec == null)
            {
                if (_previewTitleText != null) _previewTitleText.text = "阿尔及尔滨海街区";
                if (_previewNpcText != null) _previewNpcText.text = "暂无待触发日程";
                if (_previewSummaryText != null) _previewSummaryText.text = "按 [Tab] 返回街道自由观察。";
                if (_previewActionHintText != null) _previewActionHintText.text = "";
                return;
            }

            if (_previewAccentBar != null) _previewAccentBar.color = spec.locked ? Palette.ActorCoolSlate : spec.accentColor;
            if (_previewTitleText != null) _previewTitleText.text = spec.locationTitle ?? "";
            if (_previewNpcText != null) _previewNpcText.text = spec.npcTag ?? "";
            if (_previewSummaryText != null) _previewSummaryText.text = spec.summary ?? "";
            if (_previewActionHintText != null)
            {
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
            if (id.Contains("marie") || id.Contains("beach") || id.Contains("cinema")) return new Vector2(0.11f, 0.72f);
            if (id.Contains("robot")) return new Vector2(0.55f, 0.56f);
            if (id.Contains("celeste") || id.Contains("cafe")) return new Vector2(0.33f, 0.66f);
            if (id.Contains("boss") || id.Contains("office") || id.Contains("shipping")) return new Vector2(0.73f, 0.70f);
            if (id.Contains("salamano") || id.Contains("oldtown") || id.Contains("musa")) return new Vector2(0.11f, 0.27f);
            if (id.Contains("balcony") || id.Contains("home") || id.Contains("sleep") || id.Contains("apartment")) return new Vector2(0.37f, 0.36f);
            if (id.Contains("raymond") || id.Contains("billiard")) return new Vector2(0.69f, 0.38f);
            if (id.Contains("prison") || id.Contains("trial") || id.Contains("court")) return new Vector2(0.44f, 0.52f);
            return fallbackSlots[fallbackIndex % fallbackSlots.Length];
        }

        // =====================================================================
        // JUDICIAL DOSSIER DATA FORMATTING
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
                ("清醒度 (Lucidity)", engine.Lucidity, 8, Palette.CobaltSky),
                ("他者羁绊 (Tether)", engine.Tether, 8, Palette.TurquoiseSea),
                ("世俗假面 (Mask)", engine.Mask, 6, Palette.ProsecutorScarlet),
                ("逃避惯性 (Avoidance)", engine.RoutineAvoidance, 6, Palette.ActorCoolSlate)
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

                var lbl = CJKFontProvider.CreateText("Lbl", rRt, $"{metrics[i].label}  <b>{metrics[i].value}</b>", 18f, DeepUltramarineInk, TextAlignmentOptions.MidlineLeft);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(0.52f, 1f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

                var track = CJKFontProvider.CreatePanel("Track", rRt, new Color(0.08f, 0.16f, 0.35f, 0.14f));
                track.raycastTarget = false;
                track.rectTransform.anchorMin = new Vector2(0.54f, 0.26f);
                track.rectTransform.anchorMax = new Vector2(1f, 0.74f);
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
                left.AppendLine("<b><color=#1565C0>【六位人物最终关系走向】</color></b>");
                foreach (var kv in engine.Bonds)
                {
                    var b = kv.Value;
                    string phaseCn = TranslateRelationshipPhase(b.phase);
                    string phaseColor = b.phase == RelationshipPhase.AuthenticBond
                        ? "#0E7A5F"
                        : (b.phase >= RelationshipPhase.FalseEngagement ? "#9E0B0F" : "#4A5975");
                    left.AppendLine($"• <b>{b.displayName}</b>：<color={phaseColor}>{phaseCn}</color>（共处 {b.casualHangouts} 次）");
                }

                if (engine.IsAuthenticMarieLockedByMask() || engine.IsMusaRouteLockedByRaymond())
                {
                    left.AppendLine();
                    left.AppendLine("<b><color=#9E0B0F>【交叉理念锁死记录】</color></b>");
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
                right.AppendLine("<b><color=#1565C0>【静默身体与凝视观测】</color></b>");
                right.AppendLine($"• 正红绷带护士凝视：{engine.GetGazeTime("NurseRedBandage"):F1}s  |  棺木螺丝：{engine.GetGazeTime("CoffinScrews"):F1}s  |  黄色咖啡杯：{engine.GetGazeTime("YellowCoffeeCup"):F1}s");
                right.AppendLine($"• 保持沉默：{engine.SilenceCount} 次  |  对话移开视线：{engine.LookAwayCount} 次");
                right.AppendLine($"• 关键事实：{(engine.RefusedCoffinView ? "拒绝开棺" : "曾看棺木")} · {(engine.DrankCoffeeAtVigil ? "灵前喝过咖啡" : "未喝咖啡")} · {(engine.MetMusaInOldTown ? "老城见过穆萨" : "未识穆萨")} · {(engine.BurstAtChaplain ? "向神父爆发清醒" : "未向神父爆发")}");
                right.AppendLine();
                right.AppendLine("<b><color=#9E0B0F>【庭审对照：你的真实行为 → 社会的荒诞定性】</color></b>");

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
                        right.AppendLine($"   <color=#9E0B0F>→ {e.witnessName}定性：{e.prosecutorSpin}</color>\n");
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
                case RelationshipPhase.MilestoneUnlocked: return "临近转折";
                case RelationshipPhase.AuthenticBond: return "真实羁绊";
                case RelationshipPhase.FalseEngagement: return "虚假婚约";
                case RelationshipPhase.HeartbrokenDistance: return "心碎疏离";
                case RelationshipPhase.ViolentComplicity: return "暴力共谋";
                case RelationshipPhase.ColdRupture: return "冰冷决裂";
                case RelationshipPhase.NumbBystander: return "麻木旁观";
                case RelationshipPhase.ClockworkAssimilation: return "发条同化";
                case RelationshipPhase.RegimeConformity: return "体制驯化";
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
            if (_interactPromptRoot != null) _interactPromptRoot.SetActive(gameplayHudAllowed && _interactPromptRequested);
            if (_holdPromptRoot != null) _holdPromptRoot.SetActive(gameplayHudAllowed && _holdPromptRequested);
        }

        private void ClearChoices()
        {
            for (int i = 0; i < _activeChoiceObjects.Count; i++)
            {
                SafeDestroy(_activeChoiceObjects[i]);
            }
            _activeChoiceObjects.Clear();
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
                FindAnyObjectByType<PhysiologicalAudioDirector>()?.SetVolumes(amb, sfx);
            }
        }

        private void PlayUiTickSafe()
        {
            FindAnyObjectByType<PhysiologicalAudioDirector>()?.PlayUiTick();
        }

        // =====================================================================
        // FRAME UPDATE: SILENCE BAR, DAY TRANSITION, PIN PULSE & HEAT SHIMMER
        // =====================================================================

        private void Update()
        {
            float dt = Time.deltaTime;
            float udt = Mathf.Min(0.1f, Time.unscaledDeltaTime);

            // 1. Silence breathing bar (only ticks during active unpaused gameplay)
            if (_silenceActive && !IsPauseMenuOpen && !_isCalendarVisible && !_isTitleVisible && !_isDossierVisible)
            {
                _silenceElapsed += dt;
                float remain01 = 1f - Mathf.Clamp01(_silenceElapsed / Mathf.Max(0.1f, _silenceDuration));
                if (_silenceFill != null)
                {
                    _silenceFill.rectTransform.anchorMax = new Vector2(remain01, 1f);
                }
                if (_silenceElapsed >= _silenceDuration)
                {
                    _silenceActive = false;
                    if (_silenceBarRoot != null) _silenceBarRoot.SetActive(false);
                    _onSilenceExpired?.Invoke();
                }
            }

            // 2. Subtle geometric breathing on Detroit hub diamond & [E] diamond & Title prompt
            if (_detroitHubDiamond != null && _detroitClusterRoot != null && _detroitClusterRoot.gameObject.activeInHierarchy)
            {
                float s = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3.0f);
                _detroitHubDiamond.localScale = new Vector3(s, s, 1f);
            }
            if (_interactDiamond != null && _interactPromptRoot != null && _interactPromptRoot.activeInHierarchy)
            {
                float s = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4.2f);
                _interactDiamond.localScale = new Vector3(s, s, 1f);
            }
            if (_titlePromptText != null && _isTitleVisible)
            {
                float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 2.4f);
                _titlePromptText.color = new Color(Palette.SunGold.r, Palette.SunGold.g, Palette.SunGold.b, a);
            }

            // 3. Pulsing P5 Algiers Map Pins
            if (_isCalendarVisible && _pulsingPinRings.Count > 0)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < _pulsingPinRings.Count; i++)
                {
                    var ring = _pulsingPinRings[i];
                    if (ring == null) continue;
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 3.4f + i * 0.9f);
                    float scale = Mathf.Lerp(0.86f, 1.24f, wave);
                    ring.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 4. Persona 5 Animated Diagonal Day/Temperature Transition Banner (2.1s non-blocking)
            if (_dayTransActive && _dayTransitionRoot != null)
            {
                _dayTransTimer += udt;
                float t = _dayTransTimer;
                if (t >= DayTransDuration)
                {
                    _dayTransActive = false;
                    _dayTransitionRoot.SetActive(false);
                }
                else if (_dayTransGroup != null && _dayTransRibbon != null)
                {
                    if (t < 0.30f)
                    {
                        float u = Mathf.SmoothStep(0f, 1f, t / 0.30f);
                        _dayTransGroup.alpha = u;
                        _dayTransRibbon.anchoredPosition = new Vector2(Mathf.Lerp(-360f, 0f, u), 0f);
                    }
                    else if (t < 1.65f)
                    {
                        _dayTransGroup.alpha = 1f;
                        _dayTransRibbon.anchoredPosition = Vector2.zero;
                    }
                    else
                    {
                        float u = Mathf.SmoothStep(0f, 1f, (t - 1.65f) / (DayTransDuration - 1.65f));
                        _dayTransGroup.alpha = 1f - u;
                        _dayTransRibbon.anchoredPosition = new Vector2(Mathf.Lerp(0f, 340f, u), 0f);
                    }
                }
            }

            // 5. TMP per-character heat-shimmer & alpha erosion on hypocritical Mask options
            if (_currentSensoryHeat > 0.35f && _heatShimmerTexts.Count > 0 && _letterboxGroup != null && _letterboxGroup.activeInHierarchy)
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

                        float jitterX = Mathf.Sin(Time.time * 18f + i * 1.4f) * (2.6f * heatStrength);
                        float jitterY = Mathf.Cos(Time.time * 22f + i * 0.9f) * (3.2f * heatStrength);
                        Vector3 offset = new Vector3(jitterX, jitterY, 0f);
                        byte alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(235f, 92f, heatStrength));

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

        // =====================================================================
        // UI CONSTRUCTION HELPERS
        // =====================================================================

        private static Color GetHeatColor(int tempC)
        {
            if (tempC >= 40) return Palette.NursePureRed;
            if (tempC >= 36) return Palette.CoralTerracotta;
            return Color.Lerp(Palette.SunGold, Palette.CoralTerracotta, Mathf.InverseLerp(30f, 36f, tempC));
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
            var img = CJKFontProvider.CreatePanel(name, parent, Color.white);
            img.rectTransform.anchorMin = anchorMin;
            img.rectTransform.anchorMax = anchorMax;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;

            if (borderColor.HasValue)
            {
                AddBorderFrame(img.rectTransform, borderColor.Value, 2.5f);
            }

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Palette.SunGold, 0.26f);
            cb.pressedColor = Palette.SunGold;
            cb.selectedColor = bgColor;
            cb.colorMultiplier = 1f;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CJKFontProvider.CreateText("Label", img.transform, label, 21f, textColor, TextAlignmentOptions.Center);
            txt.fontStyle = FontStyles.Bold;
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
            rowRt.anchorMin = new Vector2(0.08f, yAnchor);
            rowRt.anchorMax = new Vector2(0.92f, yAnchor + 0.085f);
            rowRt.offsetMin = rowRt.offsetMax = Vector2.zero;

            var lbl = CJKFontProvider.CreateText("SliderLabel", rowRt, label, 21f, DeepUltramarineInk, TextAlignmentOptions.MidlineLeft);
            lbl.fontStyle = FontStyles.Bold;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

            pctText = CJKFontProvider.CreateText("SliderPct", rowRt, $"{Mathf.RoundToInt(initialValue * 100f)}%", 20f, Palette.CobaltSky, TextAlignmentOptions.MidlineRight);
            pctText.fontStyle = FontStyles.Bold;
            pctText.rectTransform.anchorMin = new Vector2(0.86f, 0f);
            pctText.rectTransform.anchorMax = new Vector2(1f, 1f);
            pctText.rectTransform.offsetMin = pctText.rectTransform.offsetMax = Vector2.zero;

            var sliderGo = new GameObject("SliderControl");
            sliderGo.transform.SetParent(rowRt, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.34f, 0.22f);
            sRt.anchorMax = new Vector2(0.84f, 0.78f);
            sRt.offsetMin = sRt.offsetMax = Vector2.zero;

            var bgTrack = CJKFontProvider.CreatePanel("TrackBg", sRt, new Color(0.08f, 0.20f, 0.44f, 0.22f));
            bgTrack.rectTransform.anchorMin = new Vector2(0f, 0.32f);
            bgTrack.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            bgTrack.rectTransform.offsetMin = bgTrack.rectTransform.offsetMax = Vector2.zero;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sRt, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.32f);
            faRt.anchorMax = new Vector2(1f, 0.68f);
            faRt.offsetMin = faRt.offsetMax = Vector2.zero;

            var fillImg = CJKFontProvider.CreatePanel("Fill", faRt, Palette.CobaltSky);
            fillImg.raycastTarget = false;
            StretchFull(fillImg.rectTransform);

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sRt, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            StretchFull(haRt);

            var handleImg = CJKFontProvider.CreateShape("Handle", haRt, CJKFontProvider.GetDiamondSprite(), Palette.SunGold);
            handleImg.raycastTarget = true;
            handleImg.rectTransform.sizeDelta = new Vector2(26f, 26f);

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
