using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen layer above every UI: fades between scenes and shows level titles.
// Built in code once and kept across scene loads, so no scene needs to set it up.
public class ScreenOverlay : MonoBehaviour
{
    const float FadeInTime = 0.9f;
    const float FadeOutTime = 0.6f;

    static ScreenOverlay instance;

    Image black;
    TextMeshProUGUI kicker, title, hint, endKicker, endTitle, endLine;
    CanvasGroup titleGroup, hintGroup, endGroup;
    Coroutine titleRoutine, hintRoutine;
    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("ScreenOverlay");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenOverlay>();
        instance.Build();
        SceneManager.sceneLoaded += (_, __) => instance.OnSceneLoaded();
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        black = new GameObject("Fade", typeof(RectTransform)).AddComponent<Image>();
        black.transform.SetParent(transform, false);
        Stretch(black.rectTransform);
        black.color = Color.black;
        black.raycastTarget = false;

        var group = new GameObject("Title", typeof(RectTransform));
        group.transform.SetParent(transform, false);
        var groupRect = (RectTransform)group.transform;
        groupRect.anchorMin = new Vector2(0f, 0.62f);
        groupRect.anchorMax = new Vector2(1f, 0.82f);
        groupRect.offsetMin = groupRect.offsetMax = Vector2.zero;
        titleGroup = group.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        titleGroup.blocksRaycasts = false;

        kicker = Label(group.transform, "Kicker", 26f, 0.55f, 1f, new Color(0.75f, 0.9f, 1f, 0.75f), 18f);
        title = Label(group.transform, "Name", 72f, 0f, 0.55f, Color.white, 14f);
        Outline(kicker); Outline(title);

        // Control hint in the lower third, clear of the crosshair.
        hintGroup = Group("Hint", 0.13f, 0.2f);
        hint = Label(hintGroup.transform, "Text", 28f, 0f, 1f, new Color(1f, 1f, 1f, 0.92f), 3f);
        Outline(hint);

        // End card, centred on black.
        endGroup = Group("Ending", 0.38f, 0.66f);
        endKicker = Label(endGroup.transform, "Kicker", 26f, 0.72f, 1f, new Color(0.75f, 0.9f, 1f, 0.75f), 18f);
        endTitle = Label(endGroup.transform, "Name", 88f, 0.3f, 0.72f, Color.white, 18f);
        endLine = Label(endGroup.transform, "Line", 26f, 0f, 0.28f, new Color(1f, 1f, 1f, 0.7f), 6f);
    }

    CanvasGroup Group(string name, float yMin, float yMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0f, yMin);
        r.anchorMax = new Vector2(1f, yMax);
        r.offsetMin = r.offsetMax = Vector2.zero;
        var g = go.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;
        return g;
    }

    // Thin dark edge so text stays readable over bright bloom and moving geometry.
    static void Outline(TextMeshProUGUI text)
    {
        text.outlineWidth = 0.18f;
        text.outlineColor = new Color32(0, 0, 0, 160);
    }

    static TextMeshProUGUI Label(Transform parent, string name, float size, float yMin, float yMax, Color color, float spacing)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        var r = text.rectTransform;
        r.anchorMin = new Vector2(0f, yMin);
        r.anchorMax = new Vector2(1f, yMax);
        r.offsetMin = r.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.characterSpacing = spacing;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void OnSceneLoaded()
    {
        loading = false;
        if (titleRoutine != null) StopCoroutine(titleRoutine);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        titleGroup.alpha = hintGroup.alpha = endGroup.alpha = 0f;
        StartCoroutine(FadeBlack(1f, 0f, FadeInTime));
    }

    // Fade to black, then load. Ignores repeat calls while a load is already under way.
    public static void LoadScene(int buildIndex)
    {
        if (instance == null) { SceneManager.LoadScene(buildIndex); return; }
        if (instance.loading) return;
        instance.loading = true;
        instance.StartCoroutine(instance.FadeAndLoad(() => SceneManager.LoadScene(buildIndex)));
    }

    public static void LoadScene(string sceneName)
    {
        if (instance == null) { SceneManager.LoadScene(sceneName); return; }
        if (instance.loading) return;
        instance.loading = true;
        instance.StartCoroutine(instance.FadeAndLoad(() => SceneManager.LoadScene(sceneName)));
    }

    IEnumerator FadeAndLoad(System.Action load)
    {
        yield return FadeBlack(black.color.a, 1f, FadeOutTime);
        load();
    }

    IEnumerator FadeBlack(float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / time);
            black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, k));
            yield return null;
        }
        black.color = new Color(0f, 0f, 0f, to);
    }

    public static void ShowTitle(string kickerText, string titleText, string hintText = null)
    {
        if (instance == null) return;
        if (instance.titleRoutine != null) instance.StopCoroutine(instance.titleRoutine);
        instance.titleRoutine = instance.StartCoroutine(instance.TitleRoutine(kickerText, titleText));
        if (!string.IsNullOrEmpty(hintText)) ShowHint(hintText, 1.2f);
    }

    // A short control hint that stays long enough to read and try out.
    public static void ShowHint(string text, float delay = 0f)
    {
        if (instance == null) return;
        if (instance.hintRoutine != null) instance.StopCoroutine(instance.hintRoutine);
        instance.hintRoutine = instance.StartCoroutine(instance.HintRoutine(text, delay));
    }

    IEnumerator HintRoutine(string text, float delay)
    {
        if (hintGroup.alpha > 0f)
            for (float a = hintGroup.alpha; a > 0f; a -= Time.unscaledDeltaTime / 0.2f) { hintGroup.alpha = a; yield return null; }
        hintGroup.alpha = 0f;
        yield return new WaitForSecondsRealtime(delay);
        hint.text = text;
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { hintGroup.alpha = t / 0.5f; yield return null; }
        hintGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(6f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { hintGroup.alpha = 1f - t; yield return null; }
        hintGroup.alpha = 0f;
        hintRoutine = null;
    }

    // Game over screen: fade to black, hold an end card, then load.
    public static void EndAndLoad(int buildIndex, string kickerText, string titleText, string line)
    {
        if (instance == null) { SceneManager.LoadScene(buildIndex); return; }
        if (instance.loading) return;
        instance.loading = true;
        instance.StartCoroutine(instance.EndRoutine(buildIndex, kickerText, titleText, line));
    }

    IEnumerator EndRoutine(int buildIndex, string kickerText, string titleText, string line)
    {
        if (titleRoutine != null) StopCoroutine(titleRoutine);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        titleGroup.alpha = hintGroup.alpha = 0f;
        yield return FadeBlack(black.color.a, 1f, 1.4f);
        endKicker.text = kickerText;
        endTitle.text = titleText;
        endLine.text = line;
        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { endGroup.alpha = t / 1.2f; yield return null; }
        endGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(4.5f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { endGroup.alpha = 1f - t; yield return null; }
        endGroup.alpha = 0f;
        SceneManager.LoadScene(buildIndex);
    }

    IEnumerator TitleRoutine(string kickerText, string titleText)
    {
        kicker.text = kickerText;
        title.text = titleText;
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { titleGroup.alpha = t / 0.7f; yield return null; }
        titleGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.2f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { titleGroup.alpha = 1f - t; yield return null; }
        titleGroup.alpha = 0f;
        titleRoutine = null;
    }
}
