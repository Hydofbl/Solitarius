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
    TextMeshProUGUI kicker, title;
    CanvasGroup titleGroup;
    Coroutine titleRoutine;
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
        titleGroup.alpha = 0f;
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

    public static void ShowTitle(string kickerText, string titleText)
    {
        if (instance == null) return;
        if (instance.titleRoutine != null) instance.StopCoroutine(instance.titleRoutine);
        instance.titleRoutine = instance.StartCoroutine(instance.TitleRoutine(kickerText, titleText));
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
