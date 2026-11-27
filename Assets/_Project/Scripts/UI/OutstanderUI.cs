using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Outstander.Core;
using Outstander.Visuals;

namespace Outstander.UI
{
    public static class CJKFontProvider
    {
        private static TMP_FontAsset _cachedCjkFont;
        private static Sprite _whiteSprite;

        public static TMP_FontAsset GetCjkFont()
        {
            if (_cachedCjkFont != null) return _cachedCjkFont;

            string[] pathTokens =
            {
                "Songti",
                "STHeiti Medium",
                "STHeiti Light",
                "PingFang",
                "Hiragino Sans GB",
                "msyh",
                "simhei",
                "NotoSansCJK",
                "Arial Unicode"
            };

            string[] fontPaths = Font.GetPathsToOSFonts();
            string chosenPath = null;
            foreach (string token in pathTokens)
            {
                for (int i = 0; i < fontPaths.Length; i++)
                {
                    if (fontPaths[i].IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        chosenPath = fontPaths[i];
                        break;
                    }
                }
                if (chosenPath != null) break;
            }

            if (!string.IsNullOrEmpty(chosenPath))
            {
                _cachedCjkFont = TMP_FontAsset.CreateFontAsset(
                    chosenPath,
                    0,
                    44,
                    6,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                    1024,
                    1024);
            }

            if (_cachedCjkFont == null)
            {
                string[] familyCandidates = { "Songti SC", "Heiti SC", "PingFang SC", "Microsoft YaHei", "SimHei" };
                foreach (string fam in familyCandidates)
                {
                    _cachedCjkFont = TMP_FontAsset.CreateFontAsset(fam, "Regular", 44);
                    if (_cachedCjkFont != null) break;
                }
            }

            if (_cachedCjkFont != null)
            {
                _cachedCjkFont.name = "RuntimeCJK_DynamicTMP";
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
            }

            if (_cachedCjkFont != null) return _cachedCjkFont;
            return TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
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

        public static TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = GetCjkFont();
            if (font != null) tmp.font = font;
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
    /// Unified ScreenSpaceCamera uGUI + TextMeshPro interface:
    /// - Clean cinema letterbox bars & character-level TMP heat-shimmer erosion on hypocritical Mask choices
    /// - Subtle silence breathing bar (doing nothing or looking away is a valid choice)
    /// - Persona-inspired 21-Day Algiers Temperature Calendar & Collapsed Prison Calendar
    /// - Post-game Judicial Dossier & Hidden Trajectory Reveal
    /// </summary>
    public class OutstanderUI : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        private Canvas _canvas;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private TextMeshProUGUI _gazeHintText;
        private GameObject _titleOverlay;
        private GameObject _letterboxGroup;
        private RectTransform _choicesRoot;
        private Image _silenceFill;
        private GameObject _silenceBarRoot;

        // Calendar UI
        private GameObject _calendarOverlay;
        private TextMeshProUGUI _calDayHeader;
        private TextMeshProUGUI _calTempBadge;
        private TextMeshProUGUI _calSlotsText;
        private RectTransform _calCardsRoot;
        private GameObject _prisonBarsOverlay;

        // Post-game Judicial Dossier
        private GameObject _dossierOverlay;
        private TextMeshProUGUI _dossierEndingTitle;
        private TextMeshProUGUI _dossierBodyText;

        private readonly List<Button> _activeChoiceButtons = new List<Button>();
        private readonly List<TextMeshProUGUI> _heatShimmerTexts = new List<TextMeshProUGUI>();
        private readonly List<Action> _choiceCallbacks = new List<Action>();

        private Action _onSilenceExpired;
        private float _silenceDuration;
        private float _silenceElapsed;
        private float _currentSensoryHeat;
        private bool _silenceActive;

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
                    if (Application.isPlaying) Destroy(child);
                    else DestroyImmediate(child);
                }
            }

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

            BuildLetterboxAndSubtitle(canvasGo.transform);
            BuildTitleOverlay(canvasGo.transform);
            BuildCalendarOverlay(canvasGo.transform);
            BuildDossierOverlay(canvasGo.transform);
        }

        private void BuildLetterboxAndSubtitle(Transform root)
        {
            _letterboxGroup = new GameObject("CinemaLetterbox");
            _letterboxGroup.transform.SetParent(root, false);
            var lbRect = _letterboxGroup.AddComponent<RectTransform>();
            StretchFull(lbRect);

            // Top slim cinema bar (with subtle scene beat indicator)
            var topBar = CJKFontProvider.CreatePanel("TopBar", _letterboxGroup.transform, new Color(Palette.CinemaBlack.r, Palette.CinemaBlack.g, Palette.CinemaBlack.b, 0.88f));
            var topRt = topBar.rectTransform;
            topRt.anchorMin = new Vector2(0f, 0.92f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.offsetMin = topRt.offsetMax = Vector2.zero;

            _gazeHintText = CJKFontProvider.CreateText("GazeHint", topBar.transform, "", 22f, Palette.CinemaMutedInk, TextAlignmentOptions.Center);
            StretchFull(_gazeHintText.rectTransform);

            // Bottom cinema letterbox bar (clean literary subtitles + choices)
            var botBar = CJKFontProvider.CreatePanel("BottomBar", _letterboxGroup.transform, new Color(Palette.CinemaBlack.r, Palette.CinemaBlack.g, Palette.CinemaBlack.b, 0.92f));
            var botRt = botBar.rectTransform;
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0.25f);
            botRt.offsetMin = botRt.offsetMax = Vector2.zero;

            _subtitleText = CJKFontProvider.CreateText("SubtitleText", botBar.transform, "", 28f, Palette.CinemaInk, TextAlignmentOptions.TopLeft);
            var subRt = _subtitleText.rectTransform;
            subRt.anchorMin = new Vector2(0.08f, 0.42f);
            subRt.anchorMax = new Vector2(0.92f, 0.92f);
            subRt.offsetMin = subRt.offsetMax = Vector2.zero;

            var choicesGo = new GameObject("ChoicesRow");
            choicesGo.transform.SetParent(botBar.transform, false);
            _choicesRoot = choicesGo.AddComponent<RectTransform>();
            _choicesRoot.anchorMin = new Vector2(0.08f, 0.08f);
            _choicesRoot.anchorMax = new Vector2(0.92f, 0.40f);
            _choicesRoot.offsetMin = _choicesRoot.offsetMax = Vector2.zero;
            var hlg = choicesGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            // Silence breathing bar (shows silence/look-away is also a live response)
            var silBg = CJKFontProvider.CreatePanel("SilenceBarBg", botBar.transform, new Color(Palette.ActorCoolSlate.r, Palette.ActorCoolSlate.g, Palette.ActorCoolSlate.b, 0.28f));
            _silenceBarRoot = silBg.gameObject;
            var silRt = silBg.rectTransform;
            silRt.anchorMin = new Vector2(0.08f, 0.02f);
            silRt.anchorMax = new Vector2(0.92f, 0.045f);
            silRt.offsetMin = silRt.offsetMax = Vector2.zero;

            _silenceFill = CJKFontProvider.CreatePanel("SilenceFill", silBg.transform, Palette.SunGold);
            _silenceFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _silenceFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _silenceFill.rectTransform.offsetMin = _silenceFill.rectTransform.offsetMax = Vector2.zero;
            _silenceBarRoot.SetActive(false);
        }

        private void BuildTitleOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("TitleOverlay", root, Palette.CinemaBlack);
            _titleOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            _titleText = CJKFontProvider.CreateText(
                "OpeningQuote",
                bg.transform,
                "今天，妈妈死了。也许是在昨天，我不知道。\n\n<size=24><color=#A9B3C4>《局外人》3D 交互式小说 · 盛夏垂直切片</color></size>\n\n<size=22><color=#FFA726>[ 按 空格键 / 点击开始 ]</color></size>",
                40f,
                Palette.CinemaInk,
                TextAlignmentOptions.Center);
            var trt = _titleText.rectTransform;
            trt.anchorMin = new Vector2(0.12f, 0.20f);
            trt.anchorMax = new Vector2(0.88f, 0.80f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
        }

        private void BuildCalendarOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("CalendarOverlay", root, new Color(Palette.CalendarPaper.r, Palette.CalendarPaper.g, Palette.CalendarPaper.b, 0.94f));
            _calendarOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            // Top Persona-style slanted header strip
            var header = CJKFontProvider.CreatePanel("CalendarHeader", bg.transform, Palette.CoralTerracotta);
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0.05f, 0.80f);
            hrt.anchorMax = new Vector2(0.95f, 0.93f);
            hrt.offsetMin = hrt.offsetMax = Vector2.zero;

            _calDayHeader = CJKFontProvider.CreateText("DayHeader", header.transform, "六月第 3 日 · 周六", 36f, Palette.CinemaInk, TextAlignmentOptions.Left);
            _calDayHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.1f);
            _calDayHeader.rectTransform.anchorMax = new Vector2(0.55f, 0.9f);
            _calDayHeader.rectTransform.offsetMin = _calDayHeader.rectTransform.offsetMax = Vector2.zero;

            _calTempBadge = CJKFontProvider.CreateText("TempBadge", header.transform, "31°C · 地中海晴", 32f, Palette.AccentCanary, TextAlignmentOptions.Center);
            _calTempBadge.rectTransform.anchorMin = new Vector2(0.55f, 0.1f);
            _calTempBadge.rectTransform.anchorMax = new Vector2(0.78f, 0.9f);
            _calTempBadge.rectTransform.offsetMin = _calTempBadge.rectTransform.offsetMax = Vector2.zero;

            _calSlotsText = CJKFontProvider.CreateText("SlotsText", header.transform, "今日剩余行动：2", 26f, Palette.CinemaInk, TextAlignmentOptions.Right);
            _calSlotsText.rectTransform.anchorMin = new Vector2(0.76f, 0.1f);
            _calSlotsText.rectTransform.anchorMax = new Vector2(0.97f, 0.9f);
            _calSlotsText.rectTransform.offsetMin = _calSlotsText.rectTransform.offsetMax = Vector2.zero;

            var cardsGo = new GameObject("LocationCards");
            cardsGo.transform.SetParent(bg.transform, false);
            _calCardsRoot = cardsGo.AddComponent<RectTransform>();
            _calCardsRoot.anchorMin = new Vector2(0.06f, 0.12f);
            _calCardsRoot.anchorMax = new Vector2(0.94f, 0.76f);
            _calCardsRoot.offsetMin = _calCardsRoot.offsetMax = Vector2.zero;
            var grid = cardsGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(540f, 195f);
            grid.spacing = new Vector2(24f, 22f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            // Prison collapse bars overlay (for Part 2 arrest transition)
            var bars = CJKFontProvider.CreatePanel("PrisonBars", bg.transform, new Color(Palette.CinemaBlack.r, Palette.CinemaBlack.g, Palette.CinemaBlack.b, 0.65f));
            _prisonBarsOverlay = bars.gameObject;
            StretchFull(bars.rectTransform);
            for (int i = 0; i < 7; i++)
            {
                var bar = CJKFontProvider.CreatePanel($"IronBar_{i}", bars.transform, Palette.ScorchedTar);
                float x = 0.08f + i * 0.14f;
                bar.rectTransform.anchorMin = new Vector2(x, 0f);
                bar.rectTransform.anchorMax = new Vector2(x + 0.025f, 1f);
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            }
            _prisonBarsOverlay.SetActive(false);
            _calendarOverlay.SetActive(false);
        }

        private void BuildDossierOverlay(Transform root)
        {
            var bg = CJKFontProvider.CreatePanel("JudicialDossierOverlay", root, new Color(Palette.CinemaBlack.r, Palette.CinemaBlack.g, Palette.CinemaBlack.b, 0.96f));
            _dossierOverlay = bg.gameObject;
            StretchFull(bg.rectTransform);

            _dossierEndingTitle = CJKFontProvider.CreateText("EndingTitle", bg.transform, "", 36f, Palette.SunGold, TextAlignmentOptions.Center);
            _dossierEndingTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.84f);
            _dossierEndingTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.95f);
            _dossierEndingTitle.rectTransform.offsetMin = _dossierEndingTitle.rectTransform.offsetMax = Vector2.zero;

            var card = CJKFontProvider.CreatePanel("DossierBodyPanel", bg.transform, new Color(Palette.CalendarPaper.r, Palette.CalendarPaper.g, Palette.CalendarPaper.b, 0.9f));
            card.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
            card.rectTransform.anchorMax = new Vector2(0.94f, 0.82f);
            card.rectTransform.offsetMin = card.rectTransform.offsetMax = Vector2.zero;

            _dossierBodyText = CJKFontProvider.CreateText("DossierBody", card.transform, "", 22f, Palette.CinemaInk, TextAlignmentOptions.TopLeft);
            _dossierBodyText.rectTransform.anchorMin = new Vector2(0.03f, 0.04f);
            _dossierBodyText.rectTransform.anchorMax = new Vector2(0.97f, 0.96f);
            _dossierBodyText.rectTransform.offsetMin = _dossierBodyText.rectTransform.offsetMax = Vector2.zero;

            var footer = CJKFontProvider.CreateText("DossierFooter", bg.transform, "[ 按 R 键重新开始人生轨迹 · 按 1/2/3 可直接跳转对应幕复盘 ]", 24f, Palette.TurquoiseSea, TextAlignmentOptions.Center);
            footer.rectTransform.anchorMin = new Vector2(0.08f, 0.04f);
            footer.rectTransform.anchorMax = new Vector2(0.92f, 0.12f);
            footer.rectTransform.offsetMin = footer.rectTransform.offsetMax = Vector2.zero;

            _dossierOverlay.SetActive(false);
        }

        public void ShowTitle(bool visible)
        {
            if (_titleOverlay != null) _titleOverlay.SetActive(visible);
            if (_letterboxGroup != null) _letterboxGroup.SetActive(!visible);
            if (visible)
            {
                if (_calendarOverlay != null) _calendarOverlay.SetActive(false);
                if (_dossierOverlay != null) _dossierOverlay.SetActive(false);
            }
        }

        public void SetGazeIndicator(string label)
        {
            if (_gazeHintText != null) _gazeHintText.text = label ?? "";
        }

        public void ShowSubtitleBeat(string speakerAndLine, IList<ChoiceSpec> choices, float sensoryHeat, float silenceSeconds = 0f, Action onSilence = null)
        {
            if (_calendarOverlay != null) _calendarOverlay.SetActive(false);
            if (_dossierOverlay != null) _dossierOverlay.SetActive(false);
            if (_letterboxGroup != null) _letterboxGroup.SetActive(true);

            _subtitleText.text = speakerAndLine;
            _currentSensoryHeat = sensoryHeat;

            ClearChoices();
            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    var spec = choices[i];
                    int index = i;
                    var btnImg = CJKFontProvider.CreatePanel($"Choice_{i}", _choicesRoot, new Color(Palette.CalendarPaper.r, Palette.CalendarPaper.g, Palette.CalendarPaper.b, 0.95f));
                    var btn = btnImg.gameObject.AddComponent<Button>();
                    btn.targetGraphic = btnImg;
                    var cb = btn.colors;
                    cb.highlightedColor = Palette.CobaltSky;
                    cb.pressedColor = Palette.CoralTerracotta;
                    btn.colors = cb;

                    string prefix = $"[{i + 1}] ";
                    Color textColor = spec.isHypocriticalMask ? Palette.CinemaMutedInk : Palette.CinemaInk;
                    var txt = CJKFontProvider.CreateText("Label", btnImg.transform, prefix + spec.label, 22f, textColor, TextAlignmentOptions.Center);
                    StretchFull(txt.rectTransform);

                    if (spec.isHypocriticalMask)
                    {
                        _heatShimmerTexts.Add(txt);
                    }

                    Action wrapped = () =>
                    {
                        _silenceActive = false;
                        spec.onSelected?.Invoke();
                    };
                    _choiceCallbacks.Add(wrapped);
                    btn.onClick.AddListener(() => wrapped());
                    _activeChoiceButtons.Add(btn);
                }
            }

            _silenceDuration = silenceSeconds;
            _silenceElapsed = 0f;
            _onSilenceExpired = onSilence;
            _silenceActive = silenceSeconds > 0f && onSilence != null;
            if (_silenceBarRoot != null) _silenceBarRoot.SetActive(_silenceActive);
        }

        public void ShowCalendar(HiddenNarrativeEngine engine, IList<CalendarCardSpec> cards, bool collapsedPrisonMode)
        {
            _silenceActive = false;
            if (_calendarOverlay != null) _calendarOverlay.SetActive(true);
            if (_prisonBarsOverlay != null) _prisonBarsOverlay.SetActive(collapsedPrisonMode);

            _calDayHeader.text = engine.GetDayWeekdayLabel();
            _calTempBadge.text = collapsedPrisonMode ? "铁窗 · 自由已剥夺" : $"{engine.CurrentTemperatureC}°C · 阿尔及尔盛夏";
            _calSlotsText.text = collapsedPrisonMode ? "仅余铁窗时刻" : $"今日剩余行动：{engine.RemainingSlotsToday}";

            for (int i = _calCardsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_calCardsRoot.GetChild(i).gameObject);
            }

            if (cards != null)
            {
                foreach (var c in cards)
                {
                    Color bgCol = c.locked ? new Color(Palette.ScorchedTar.r, Palette.ScorchedTar.g, Palette.ScorchedTar.b, 0.7f) : new Color(Palette.CinemaBlack.r, Palette.CinemaBlack.g, Palette.CinemaBlack.b, 0.92f);
                    var cardImg = CJKFontProvider.CreatePanel($"Card_{c.id}", _calCardsRoot, bgCol);
                    var strip = CJKFontProvider.CreatePanel("AccentStrip", cardImg.transform, c.locked ? Palette.ActorCoolSlate : c.accentColor);
                    strip.rectTransform.anchorMin = new Vector2(0f, 0f);
                    strip.rectTransform.anchorMax = new Vector2(0.035f, 1f);
                    strip.rectTransform.offsetMin = strip.rectTransform.offsetMax = Vector2.zero;

                    var btn = cardImg.gameObject.AddComponent<Button>();
                    btn.interactable = !c.locked;
                    btn.targetGraphic = cardImg;
                    var cb = btn.colors;
                    cb.highlightedColor = new Color(c.accentColor.r, c.accentColor.g, c.accentColor.b, 0.35f);
                    btn.colors = cb;
                    btn.onClick.AddListener(() => c.onSelect?.Invoke());

                    string body = $"<b>{c.locationTitle}</b>  <color=#FFA726><size=20>{c.npcTag}</size></color>\n<size=20><color=#CFD6DE>{c.summary}</color></size>";
                    var lbl = CJKFontProvider.CreateText("CardText", cardImg.transform, body, 25f, c.locked ? Palette.ActorCoolSlate : Palette.CinemaInk, TextAlignmentOptions.TopLeft);
                    lbl.rectTransform.anchorMin = new Vector2(0.07f, 0.08f);
                    lbl.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
                    lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        public void HideCalendar()
        {
            if (_calendarOverlay != null) _calendarOverlay.SetActive(false);
        }

        public void ShowJudicialDossier(EndingId ending, HiddenNarrativeEngine engine)
        {
            _silenceActive = false;
            if (_calendarOverlay != null) _calendarOverlay.SetActive(false);
            if (_letterboxGroup != null) _letterboxGroup.SetActive(false);
            if (_dossierOverlay != null) _dossierOverlay.SetActive(true);

            _dossierEndingTitle.text = HiddenNarrativeEngine.GetEndingDisplayTitle(ending);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<b>【隐藏关系与内在轨迹结算（首周目全隐藏，终幕揭晓）】</b>");
            sb.AppendLine($"内在维度：清醒度 {engine.Lucidity} · 他者连结度 {engine.Tether} · 世俗假面度 {engine.Mask} · 逃避次数 {engine.RoutineAvoidance}");
            sb.AppendLine($"凝视驻留：护士正红绷带 {engine.GetGazeTime("NurseRedBandage"):F1}s | 棺木螺丝 {engine.GetGazeTime("CoffinScrews"):F1}s | 柠檬黄咖啡杯 {engine.GetGazeTime("YellowCoffeeCup"):F1}s | 沉默次数 {engine.SilenceCount} | 移开视线 {engine.LookAwayCount}");
            sb.AppendLine();
            sb.Append("<b>群像最终羁绊状态：</b>");
            foreach (var kv in engine.Bonds)
            {
                sb.Append($"{kv.Value.displayName}({kv.Value.phase})  ");
            }
            sb.AppendLine("\n");
            sb.AppendLine("<b>【默尔索案 · 司法卷宗对照表（你的客观微行为 vs 社会的荒诞定性）】</b>");
            if (engine.Evidence.Count == 0)
            {
                sb.AppendLine("• 你几乎彻底避开了人际波澜，社会找不到把你钉上绞刑架的线索，但也悄然收走了阳光的色彩。");
            }
            else
            {
                int count = Mathf.Min(engine.Evidence.Count, 7);
                for (int i = 0; i < count; i++)
                {
                    var e = engine.Evidence[i];
                    sb.AppendLine($"• [{e.dayLabel}] 真实行为：{e.objectiveAction}  →  <color=#EE5D36>{e.witnessName}定性：{e.prosecutorSpin}</color>");
                }
            }

            _dossierBodyText.text = sb.ToString();
        }

        public bool TriggerChoiceByIndex(int index)
        {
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
                _onSilenceExpired?.Invoke();
            }
        }

        private void ClearChoices()
        {
            for (int i = 0; i < _activeChoiceButtons.Count; i++)
            {
                if (_activeChoiceButtons[i] != null) Destroy(_activeChoiceButtons[i].gameObject);
            }
            _activeChoiceButtons.Clear();
            _heatShimmerTexts.Clear();
            _choiceCallbacks.Clear();
        }

        private void Update()
        {
            if (_silenceActive)
            {
                _silenceElapsed += Time.deltaTime;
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

            // TMP character-level heat-shimmer & alpha erosion on hypocritical Mask options under high SensoryHeat!
            if (_currentSensoryHeat > 0.35f && _heatShimmerTexts.Count > 0)
            {
                float heatStrength = Mathf.InverseLerp(0.35f, 1.0f, _currentSensoryHeat);
                for (int tIdx = 0; tIdx < _heatShimmerTexts.Count; tIdx++)
                {
                    var tmp = _heatShimmerTexts[tIdx];
                    if (tmp == null) continue;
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
                        byte alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(230f, 85f, heatStrength));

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

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
