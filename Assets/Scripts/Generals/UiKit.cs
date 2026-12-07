using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// One source for the look of every screen built in code (title, pause, overlay, crosshair):
// one typeface in two weights, four sizes, white text with a soft shadow instead of boxes,
// and a single pale-blue accent reserved for what the player can act on.
public static class UiKit
{
    // ---- colours
    public static readonly Color Accent = new Color(0.75f, 0.9f, 1f);
    public static readonly Color Text = new Color(1f, 1f, 1f, 0.94f);
    public static readonly Color TextDim = new Color(1f, 1f, 1f, 0.6f);
    public static readonly Color Ready = new Color(0.55f, 1f, 0.75f);    // teleport target, gun ready
    public static readonly Color Blocked = new Color(1f, 0.45f, 0.38f);  // gun recharging / busy
    public const string AccentHex = "#BFE6FF";

    // ---- type scale (1920x1080 reference)
    public const float Small = 20f, Body = 26f, Heading = 44f, Display = 96f;

    // ---- layout
    public const float ColumnX = 140f;

    public static GameObject ScreenCanvas(Transform parent, string name, int order, out CanvasGroup group)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        group = go.AddComponent<CanvasGroup>();
        return go;
    }

    public static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // A box anchored at one point of its parent; pivot at its top-left (bottom-left for bottom anchors).
    public static RectTransform Area(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(anchor.x, anchor.y == 0f ? 0f : 1f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
        return r;
    }

    public static Image NewImage(Transform parent, string name, Color color, Sprite sprite = null)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Label(Transform area, string text, float size, Color color, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.TopLeft, float spacing = 0f)
    {
        var t = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(area, false);
        Stretch(t.rectTransform);
        t.fontSharedMaterial = ShadowMaterial(t.font);
        t.text = text;
        t.fontSize = size;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.characterSpacing = spacing;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    // "[Right mouse] take it" -> the bracketed part drawn as a key cap.
    public static string KeyCaps(string text)
    {
        return System.Text.RegularExpressions.Regex.Replace(text, @"\[(.+?)\]",
            "<mark=#FFFFFF24 padding=\"12,12,6,6\"><b>$1</b></mark>");
    }

    // Soft drop shadow, shared by every label so the text reads over bright bloom without outlines.
    static readonly Dictionary<TMP_FontAsset, Material> shadows = new Dictionary<TMP_FontAsset, Material>();
    static Material ShadowMaterial(TMP_FontAsset font)
    {
        if (font == null) return null;
        if (!shadows.TryGetValue(font, out Material m))
        {
            m = new Material(font.material) { name = font.name + " Shadow" };
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.55f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.15f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.35f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.45f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            shadows[font] = m;
        }
        return m;
    }

    // ---- sprites made in code

    static Sprite scrim, dot;
    static readonly Dictionary<string, Sprite> rings = new Dictionary<string, Sprite>();

    // Black on the left fading to nothing, for text over the 3D scene.
    public static Sprite Scrim()
    {
        if (scrim != null) return scrim;
        const int w = 256;
        var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < w; x++)
            tex.SetPixel(x, 0, new Color(0f, 0f, 0f, 0.72f * (1f - Mathf.SmoothStep(0f, 1f, x / (w - 1f)))));
        tex.Apply();
        return scrim = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
    }

    public static Sprite Dot() => dot != null ? dot : dot = Ring(64, 32f, 0);

    // Anti-aliased ring; thickness in pixels of the 64 px texture (32 = filled disc); gaps cut it into arcs.
    public static Sprite Ring(int size, float thickness, int gaps)
    {
        string key = size + "/" + thickness + "/" + gaps;
        if (rings.TryGetValue(key, out Sprite s)) return s;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) / 2f, outer = size / 2f - 1f, inner = outer - thickness;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(outer - r + 0.5f) * Mathf.Clamp01(r - inner + 0.5f);
                if (gaps > 0)
                {
                    // gaps centred on the diagonals leave arcs at top/bottom/left/right
                    float ang = Mathf.Repeat(Mathf.Atan2(y - c, x - c) * Mathf.Rad2Deg - 45f, 360f / gaps);
                    float half = 360f / gaps * 0.22f;
                    float edge = Mathf.Min(ang, 360f / gaps - ang);
                    a *= Mathf.Clamp01((edge - half) * r * Mathf.Deg2Rad + 0.5f);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return rings[key] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // ---- controls

    // Text entry: brightens and steps right when selected or hovered.
    public static TitleMenuItem MenuEntry(RectTransform parent, string text, float top, UnityAction onClick)
    {
        var r = Area(parent, text, Vector2.up, new Vector2(0f, -top), new Vector2(420f, 52f));
        var hit = r.gameObject.AddComponent<Image>();
        hit.color = Color.clear; // raycast area only
        var button = r.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Sfx.UI("sfx_ui_click"));
        button.onClick.AddListener(onClick);

        var labelArea = Area(r, "Text", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(labelArea);
        var label = Label(labelArea, text, 34f, Color.white, align: TextAlignmentOptions.MidlineLeft);

        var item = r.gameObject.AddComponent<TitleMenuItem>();
        item.Init(labelArea, label);
        return item;
    }

    public static void Chain(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            var nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnUp = items[(i + items.Length - 1) % items.Length];
            nav.selectOnDown = items[(i + 1) % items.Length];
            items[i].navigation = nav;
        }
    }

    // Label with its value on the right, a thin track under it with a round handle.
    public static Slider SliderEntry(RectTransform parent, string text, float top, float min, float max, float value,
        System.Func<float, string> format, UnityAction<float> onChange)
    {
        var head = Area(parent, text, Vector2.up, new Vector2(0f, -top), new Vector2(420f, 30f));
        Label(head, text, Small, TextDim);
        var valueText = Label(head, format(value), Small, Accent, align: TextAlignmentOptions.TopRight);

        var row = Area(parent, text + " Slider", Vector2.up, new Vector2(0f, -top - 34f), new Vector2(420f, 28f));
        var hit = row.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var slider = row.gameObject.AddComponent<Slider>();

        var track = NewImage(row, "Track", new Color(1f, 1f, 1f, 0.18f)).rectTransform;
        track.anchorMin = new Vector2(0f, 0.5f);
        track.anchorMax = new Vector2(1f, 0.5f);
        track.sizeDelta = new Vector2(0f, 2f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(row, false);
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(0f, 2f);
        var fill = NewImage(fillArea, "Fill", Accent).rectTransform;
        fill.sizeDelta = Vector2.zero;

        var handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(row, false);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(8f, 0f);
        handleArea.offsetMax = new Vector2(-8f, 0f);
        var handle = NewImage(handleArea, "Handle", Color.white, Dot());
        // The slider stretches the handle to the row's height; shrink it back to a 16 px dot.
        handle.rectTransform.sizeDelta = new Vector2(16f, 16f - 28f);
        handle.preserveAspect = true;

        slider.fillRect = fill;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        var colors = slider.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.85f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Accent;
        colors.pressedColor = Accent;
        colors.fadeDuration = 0.08f;
        slider.colors = colors;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v => valueText.text = format(v));
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }
}
