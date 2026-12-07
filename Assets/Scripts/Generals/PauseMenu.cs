using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Esc pause screen: resume, restart, main menu, and the two settings players look for first
// (mouse sensitivity and volume). Built in code so its look matches the fade/title overlay.
public class PauseMenu : MonoBehaviour
{
    [Tooltip("The old jam panel. Kept hidden; the screen below replaces it.")]
    [SerializeField] private GameObject pauseMenu;

    static readonly Color Accent = new Color(0.75f, 0.9f, 1f);
    const float FadeTime = 0.12f;

    CanvasGroup group;
    TextMeshProUGUI sensitivityValue, volumeValue;
    bool leaving;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameManager.isGamePaused = false;
        if (pauseMenu != null) pauseMenu.SetActive(false);
        Build();
        group.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (leaving || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (GameManager.isGamePaused) Resume(); else Pause();
    }

    void Pause()
    {
        GameManager.isGamePaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        group.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Fade(1f));
        Sfx.UI("sfx_ui_click", 0.8f);
    }

    public void Resume()
    {
        GameManager.isGamePaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        StopAllCoroutines();
        group.alpha = 0f;
        group.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void RestartLevel() => Leave(SceneManager.GetActiveScene().name);
    public void GoMainMenu() => Leave("MainMenuScene");

    // Time runs again so nothing stays frozen in the next scene; input stays blocked until the load.
    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        Time.timeScale = 1f;
        group.interactable = false;
        ScreenOverlay.LoadScene(scene);
    }

    IEnumerator Fade(float to)
    {
        float from = group.alpha;
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }
        group.alpha = to;
    }

    // ---- layout (1920x1080 reference, 8 px spacing scale)

    void Build()
    {
        var root = new GameObject("PauseScreen", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        Stretch((RectTransform)root.transform);

        var dim = NewImage(root.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
        Stretch(dim.rectTransform);

        var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
        column.SetParent(root.transform, false);
        column.anchorMin = column.anchorMax = new Vector2(0.5f, 0.5f);
        column.sizeDelta = new Vector2(520f, 760f);

        float y = 0f;
        Text(column, "SOLITARIUS", 22f, 18f, new Color(Accent.r, Accent.g, Accent.b, 0.75f), ref y, 32f);
        Text(column, "PAUSED", 64f, 14f, Color.white, ref y, 80f);
        y += 24f;
        Button(column, "RESUME", true, Resume, ref y);
        Button(column, "RESTART LEVEL", false, RestartLevel, ref y);
        Button(column, "MAIN MENU", false, GoMainMenu, ref y);
        y += 32f;
        sensitivityValue = SliderRow(column, "MOUSE SENSITIVITY", GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
            GameSettings.Sensitivity, v => { GameSettings.Sensitivity = v; sensitivityValue.text = v.ToString("0.00") + "x"; }, ref y);
        sensitivityValue.text = GameSettings.Sensitivity.ToString("0.00") + "x";
        volumeValue = SliderRow(column, "VOLUME", 0f, 1f, GameSettings.Volume,
            v => { GameSettings.Volume = v; volumeValue.text = Mathf.RoundToInt(v * 100f) + "%"; }, ref y);
        volumeValue.text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%";
        y += 24f;
        Text(column, "ESC  RESUME", 18f, 8f, new Color(1f, 1f, 1f, 0.45f), ref y, 24f);
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image NewImage(Transform parent, string name, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(parent, false);
        img.color = color;
        return img;
    }

    // A full-width row of the column, placed top-down.
    static RectTransform Row(RectTransform column, string name, float height, ref float y)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(column, false);
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, -y);
        r.sizeDelta = new Vector2(0f, height);
        y += height;
        return r;
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, float spacing, Color color, TextAlignmentOptions align)
    {
        var t = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        Stretch(t.rectTransform);
        t.text = text;
        t.fontSize = size;
        t.characterSpacing = spacing;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static void Text(RectTransform column, string text, float size, float spacing, Color color, ref float y, float height)
    {
        Label(Row(column, text, height, ref y), text, size, spacing, color, TextAlignmentOptions.Center);
    }

    static void Button(RectTransform column, string text, bool primary, UnityAction onClick, ref float y)
    {
        var row = Row(column, text, 64f, ref y);
        y += 8f;
        var bg = row.gameObject.AddComponent<Image>();
        bg.color = Color.white;
        var button = row.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var colors = button.colors;
        colors.normalColor = primary ? new Color(Accent.r, Accent.g, Accent.b, 0.16f) : new Color(1f, 1f, 1f, 0.05f);
        colors.highlightedColor = new Color(Accent.r, Accent.g, Accent.b, 0.3f);
        colors.pressedColor = new Color(Accent.r, Accent.g, Accent.b, 0.45f);
        colors.selectedColor = colors.normalColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => Sfx.UI("sfx_ui_click"));
        button.onClick.AddListener(onClick);
        Hover(row.gameObject);

        Label(row, text, 26f, 8f, primary ? Color.white : new Color(1f, 1f, 1f, 0.82f), TextAlignmentOptions.Center);
    }

    static void Hover(GameObject go)
    {
        var trigger = go.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => Sfx.UI("sfx_ui_hover", 0.6f));
        trigger.triggers.Add(entry);
    }

    // Label and value on one line, the slider under them. Returns the value text.
    static TextMeshProUGUI SliderRow(RectTransform column, string text, float min, float max, float value,
        UnityAction<float> onChange, ref float y)
    {
        var head = Row(column, text, 32f, ref y);
        Label(head, text, 20f, 6f, new Color(1f, 1f, 1f, 0.82f), TextAlignmentOptions.Left);
        var valueText = Label(head, "", 20f, 2f, Accent, TextAlignmentOptions.Right);

        var row = Row(column, text + " Slider", 32f, ref y);
        y += 16f;
        var slider = row.gameObject.AddComponent<Slider>();

        var track = NewImage(row, "Track", new Color(1f, 1f, 1f, 0.15f));
        track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        track.rectTransform.sizeDelta = new Vector2(0f, 4f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(row, false);
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(0f, 4f);
        var fill = NewImage(fillArea, "Fill", Accent);
        fill.rectTransform.sizeDelta = Vector2.zero;

        var handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(row, false);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(7f, 0f);
        handleArea.offsetMax = new Vector2(-7f, 0f);
        var handle = NewImage(handleArea, "Handle", Color.white);
        handle.rectTransform.sizeDelta = new Vector2(14f, 0f);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        var colors = slider.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.85f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = Accent;
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.08f;
        slider.colors = colors;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChange);
        Hover(row.gameObject);
        return valueText;
    }
}
