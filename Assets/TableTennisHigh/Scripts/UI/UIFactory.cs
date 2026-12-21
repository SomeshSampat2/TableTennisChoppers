using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TableTennisHigh
{
    public static class UIFonts
    {
        public static Font Display, DisplaySemi, Heading, HeadingSemi, Body, BodyRegular, BodySemi, BodyBold, Num, NumSemi, Icon;
        static bool loaded;
        static Font Load(string name) => Resources.Load<Font>("Fonts/" + name);

        public static void Init()
        {
            if (loaded) return;
            loaded = true;
            Display = Load("Fredoka-Bold");
            DisplaySemi = Load("Fredoka-SemiBold");
            Heading = Load("Fredoka-Bold");
            HeadingSemi = Load("Fredoka-SemiBold");
            Body = Load("Nunito-Bold");
            BodyRegular = Load("Nunito-SemiBold");
            BodySemi = Load("Nunito-Bold");
            BodyBold = Load("Nunito-ExtraBold");
            Num = Load("Fredoka-SemiBold");
            NumSemi = Load("Nunito-Bold");
            Icon = Load("MaterialIconsRound-Regular");
            if (Icon == null) Icon = Load("MaterialIcons-Regular");
            if (Display == null)
            {
                Display = Load("BarlowCondensed-ExtraBoldItalic");
                Heading = Display; DisplaySemi = Display; HeadingSemi = Display;
                Body = Load("Barlow-Bold"); BodyRegular = Load("Barlow-Medium"); BodySemi = Load("Barlow-SemiBold"); BodyBold = Body;
                Num = Load("Rajdhani-Bold"); NumSemi = Num;
                Debug.LogWarning("[UI] Fredoka missing — using legacy fonts");
            }
        }
    }

    /// <summary>Natural club palette: warm paper cards, deep forest ink, sunlit gold accents — crisp and high contrast.</summary>
    public static class UITheme
    {
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static readonly Color Forest = Hex("18483B");
        public static readonly Color ForestMid = Hex("266454");
        public static readonly Color ForestDark = Hex("0B2A22");
        public static readonly Color Ink = Hex("1E2D27");
        public static readonly Color InkSoft = Hex("3C4E46");
        public static readonly Color Cream = Hex("FCF8EE");
        public static readonly Color CreamDark = Hex("ECE4D2");
        public static readonly Color Gold = Hex("FFC83F");
        public static readonly Color GoldDark = Hex("B87510");
        public static readonly Color GoldText = Hex("4E3508");
        public static readonly Color Green = Hex("2E9F63");
        public static readonly Color Teal = Hex("1FA7A0");
        public static readonly Color Coral = Hex("F36E55");
        public static readonly Color Blue = Hex("3D8BDA");
        public static readonly Color White = Hex("FFFDF8");
        public static readonly Color Muted = Hex("6C7C73");
        public static readonly Color Dim = Hex("9BA79F");
        public static readonly Color DarkText = Ink;
        public static readonly Color Lime = Hex("8BC34A");
        public static readonly Color Magenta = Hex("8E64D8");
        public static readonly Color TextOnDark = Hex("FBF6EA");
        public static readonly Color TextOnDarkMuted = new Color(0.98f, 0.95f, 0.89f, 0.72f);
    }

    public class UIBtnFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.035f, pressScale = 0.955f;
        public bool hoverSfx = true;
        public bool liftOnHover = false;
        bool hover;
        Vector3 target = Vector3.one;
        Vector2 basePos; bool hasBase;
        Selectable sel;

        void Awake() { sel = GetComponent<Selectable>(); }
        void Start() { CaptureBase(); }
        void CaptureBase()
        {
            if (hasBase) return;
            var rt = transform as RectTransform;
            if (rt != null) { basePos = rt.anchoredPosition; hasBase = true; }
        }
        bool Ok => sel == null || sel.interactable;
        public void OnPointerEnter(PointerEventData e)
        {
            if (!Ok) return;
            hover = true; target = Vector3.one * hoverScale;
            if (hoverSfx) AudioManager.I?.Ui("hover", 0.28f);
        }
        public void OnPointerExit(PointerEventData e) { hover = false; target = Vector3.one; }
        public void OnPointerDown(PointerEventData e)
        {
            if (!Ok) return;
            target = Vector3.one * pressScale; AudioManager.I?.Ui("click", 0.45f);
        }
        public void OnPointerUp(PointerEventData e) { target = Vector3.one * (hover && Ok ? hoverScale : 1f); }
        void OnDisable() { hover = false; target = Vector3.one; transform.localScale = Vector3.one; if (hasBase && transform is RectTransform rt) rt.anchoredPosition = basePos; }
        void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f));
            if (liftOnHover && hasBase && transform is RectTransform rt)
            {
                float lift = hover && Ok ? 4f : 0f;
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, basePos + new Vector2(0, lift), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 16f));
            }
        }
    }

    public class SimpleToggle : MonoBehaviour
    {
        public bool value;
        public Image bg, knob;
        public Text stateText;
        public Action<bool> onChange;
        RectTransform knobRt;
        float anim = 0f;
        public void Setup(bool v, Action<bool> cb)
        {
            value = v; onChange = cb; knobRt = knob.rectTransform; anim = v ? 1f : 0f;
            Apply();
        }
        public void Toggle()
        {
            value = !value; Apply();
            onChange?.Invoke(value);
        }
        void Apply()
        {
            if (bg != null)
            {
                bg.sprite = UIFactory.S(value ? "UI/ui_chip_green" : "UI/ui_chip_dark");
                bg.color = Color.white;
            }
            if (stateText != null)
            {
                stateText.text = value ? "ON" : "OFF";
                stateText.color = value ? UITheme.Forest : UITheme.TextOnDark;
                stateText.rectTransform.anchoredPosition = new Vector2(value ? -23f : 23f, 0f);
            }
            if (knob != null) knob.color = Color.white;
        }
        void Update()
        {
            anim = Mathf.MoveTowards(anim, value ? 1f : 0f, Time.unscaledDeltaTime * 9f);
            if (knobRt != null)
            {
                knobRt.anchorMin = new Vector2(anim, 0.5f);
                knobRt.anchorMax = new Vector2(anim, 0.5f);
                // knob sits at right when ON, left when OFF (leaving room for ON/OFF text)
                knobRt.anchoredPosition = new Vector2(Mathf.Lerp(22f, -22f, anim), 0f);
            }
        }
    }

    public static class UIFactory
    {
        public static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), TC = new Vector2(0.5f, 1);
        public static readonly Vector2 BL = new Vector2(0, 0), BR = new Vector2(1, 0), BC = new Vector2(0.5f, 0), C = new Vector2(0.5f, 0.5f), ML = new Vector2(0, 0.5f), MR = new Vector2(1, 0.5f);
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        public static Sprite S(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (spriteCache.TryGetValue(path, out var sp)) return sp;
            sp = Resources.Load<Sprite>("Sprites/" + path);
            if (sp == null) Debug.LogWarning("[UI] Missing sprite " + path);
            spriteCache[path] = sp;
            return sp;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Vector2 FixTopY(Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            if (anchor.y >= 0.999f && pivot.y >= 0.999f) pos.y = -Mathf.Abs(pos.y);
            return pos;
        }

        public static RectTransform Pin(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = FixTopY(anchor, pivot, pos); rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Pin(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            Vector2 a = (anchorMin.y >= 0.999f && anchorMax.y >= 0.999f) ? Vector2.up : anchorMin;
            rt.anchoredPosition = FixTopY(a, pivot, pos); rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static bool IsSliced(string sprite)
        {
            if (string.IsNullOrEmpty(sprite)) return false;
            return sprite.StartsWith("UI/ui_btn_") || sprite.StartsWith("UI/ui_card") || sprite.StartsWith("UI/ui_chip") ||
                   sprite.StartsWith("UI/ui_outline") || sprite.StartsWith("UI/ui_bar_") || sprite.StartsWith("UI/ui_r") || sprite == "UI/ui_pill";
        }

        public static Image Img(Transform parent, string name, string sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, bool sliced = false, bool raycast = false)
        {
            var rt = NewRect(name, parent);
            rt.Pin(anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = S(sprite);
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced || IsSliced(sprite)) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image ImgFull(Transform parent, string name, string sprite, Color color, bool raycast = false)
        {
            var rt = NewRect(name, parent);
            rt.Stretch();
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = S(sprite);
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Pre-coloured sprite image helper (sprite colours are kept intact).</summary>
        public static Image Art(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, bool raycast = false)
        {
            return Img(parent, name, sprite, Color.white, anchor, pivot, pos, size, IsSliced(sprite), raycast);
        }

        public static Text Txt(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, bool wrap = false)
        {
            var rt = NewRect(name, parent);
            rt.Pin(anchor, pivot, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text TxtFull(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align)
        {
            var rt = NewRect(name, parent);
            rt.Stretch();
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, Vector2 pos, Vector2 box, bool wrap = false)
        {
            return Txt(parent, name, text, font, size, color, align, TL, TL, pos, box, wrap);
        }

        public static void Shadow(Text t, float x = 2f, float y = -3f, float alpha = 0.45f, Color? col = null)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            Color c = col ?? new Color(0.05f, 0.12f, 0.09f, 1f);
            c.a = alpha;
            s.effectColor = c;
            s.effectDistance = new Vector2(x, y);
        }

        public static void Outline(Text t, Color c, float d = 1.5f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = c; o.effectDistance = new Vector2(d, -d);
        }

        public static Button Btn(Transform parent, string name, string sprite, Color bgColor, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, float hoverScale = 1.035f, bool sfxHover = true)
        {
            var rt = NewRect(name, parent);
            rt.Pin(anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = S(sprite);
            img.color = bgColor;
            img.raycastTarget = true;
            if (IsSliced(sprite)) img.type = Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.88f, 0.88f, 0.86f, 1f); cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.72f, 0.72f, 0.70f, 0.62f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            var fx = rt.gameObject.AddComponent<UIBtnFx>();
            fx.hoverScale = hoverScale; fx.hoverSfx = sfxHover;
            return b;
        }

        public static Button ArtBtn(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, float hoverScale = 1.04f)
        {
            return Btn(parent, name, sprite, Color.white, anchor, pivot, pos, size, onClick, hoverScale);
        }

        public static Button BtnFull(Transform parent, string name, string sprite, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var rt = NewRect(name, parent);
            rt.Stretch();
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = S(sprite); img.color = bgColor; img.raycastTarget = true;
            if (IsSliced(sprite)) img.type = Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.9f, 0.9f, 0.88f, 1f); cb.selectedColor = Color.white; cb.fadeDuration = 0.06f;
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIBtnFx>();
            return b;
        }

        public static CanvasGroup Group(GameObject go, bool interactable = true)
        {
            var g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            g.interactable = interactable; g.blocksRaycasts = interactable;
            return g;
        }

        public static SimpleToggle MakeToggle(Transform parent, Vector2 pos, bool value, Action<bool> onChange)
        {
            var rt = NewRect("Toggle", parent);
            rt.Pin(TL, TL, pos, new Vector2(112, 56));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = S("UI/ui_chip_dark"); bg.type = Image.Type.Sliced; bg.color = Color.white; bg.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f); cb.fadeDuration = 0.06f; b.colors = cb;
            var knob = Img(rt, "Knob", "UI/ui_orb_cream", Color.white, C, C, Vector2.zero, new Vector2(40, 40));
            var knobRt = knob.rectTransform;
            knobRt.anchorMin = knobRt.anchorMax = new Vector2(0, 0.5f); knobRt.pivot = new Vector2(0.5f, 0.5f); knobRt.sizeDelta = new Vector2(40, 40); knobRt.anchoredPosition = new Vector2(22, 0);
            knob.raycastTarget = false;
            var st = Txt(rt, "State", "OFF", UIFonts.BodyBold, 19, UITheme.TextOnDark, TextAnchor.MiddleCenter, C, C, new Vector2(23, 0), new Vector2(48, 46));
            var tg = rt.gameObject.AddComponent<SimpleToggle>();
            tg.bg = bg; tg.knob = knob; tg.stateText = st;
            tg.Setup(value, onChange);
            b.onClick.AddListener(() => tg.Toggle());
            var fx = rt.gameObject.AddComponent<UIBtnFx>(); fx.hoverScale = 1.04f;
            return tg;
        }

        public static Slider MakeSlider(Transform parent, Vector2 pos, float width, float value, Action<float> onChange, out Text valueText)
        {
            var rt = NewRect("Slider", parent);
            rt.Pin(TL, TL, pos, new Vector2(width, 44));
            var slider = rt.gameObject.AddComponent<Slider>();

            var bgRt = NewRect("Background", rt); bgRt.anchorMin = new Vector2(0, 0.5f); bgRt.anchorMax = new Vector2(1, 0.5f); bgRt.pivot = new Vector2(0.5f, 0.5f); bgRt.anchoredPosition = Vector2.zero; bgRt.sizeDelta = new Vector2(0, 22);
            var bg = bgRt.gameObject.AddComponent<Image>(); bg.sprite = S("UI/ui_bar_track"); bg.type = Image.Type.Sliced; bg.color = Color.white; bg.raycastTarget = true;

            var fillArea = NewRect("Fill Area", rt); fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.pivot = new Vector2(0.5f, 0.5f); fillArea.anchoredPosition = Vector2.zero; fillArea.sizeDelta = new Vector2(-22, 22);
            var fill = NewRect("Fill", fillArea); fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.pivot = new Vector2(0.5f, 0.5f); fill.offsetMin = new Vector2(0, 0); fill.offsetMax = new Vector2(0, 0);
            var fillImg = fill.gameObject.AddComponent<Image>(); fillImg.sprite = S("UI/ui_bar_fill"); fillImg.type = Image.Type.Sliced; fillImg.color = Color.white; fillImg.raycastTarget = false;

            var handleArea = NewRect("Handle Slide Area", rt); handleArea.anchorMin = new Vector2(0, 0); handleArea.anchorMax = new Vector2(1, 1); handleArea.offsetMin = new Vector2(16, 0); handleArea.offsetMax = new Vector2(-16, 0);
            var handle = NewRect("Handle", handleArea); handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.pivot = new Vector2(0.5f, 0.5f); handle.sizeDelta = new Vector2(38, 0); handle.anchoredPosition = Vector2.zero;
            var handleImg = handle.gameObject.AddComponent<Image>(); handleImg.sprite = S("UI/ui_orb_cream"); handleImg.color = Color.white; handleImg.raycastTarget = true;

            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f; slider.wholeNumbers = false;
            slider.value = Mathf.Clamp01(value);
            var vt = Txt(parent, "SliderValue", Mathf.RoundToInt(value * 100) + "%", UIFonts.Num, 28, UITheme.Ink, TextAnchor.MiddleLeft, TL, TL, pos + new Vector2(width + 20, -2), new Vector2(90, 42));
            valueText = vt;
            slider.onValueChanged.AddListener(v =>
            {
                vt.text = Mathf.RoundToInt(v * 100) + "%";
                onChange?.Invoke(v);
            });
            return slider;
        }

        public static string Money(int n) => n.ToString("N0");
    }
}
