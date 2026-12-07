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
    TextMeshProUGUI levelLabel, levelName, hint, endTitle, endLine, endNote;
    RectTransform levelCard;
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
        var root = UiKit.ScreenCanvas(transform, "Overlay", 1000, out CanvasGroup rootGroup).transform;
        rootGroup.blocksRaycasts = false;
        rootGroup.interactable = false;

        black = UiKit.NewImage(root, "Fade", Color.black);
        UiKit.Stretch(black.rectTransform);

        // Level card in the lower-left corner, out of the way of the room the player is looking at.
        levelCard = UiKit.Area(root, "Level", Vector2.zero, new Vector2(UiKit.ColumnX, 132f), new Vector2(900f, 90f));
        titleGroup = Group(levelCard);
        levelLabel = UiKit.Label(UiKit.Area(levelCard, "Number", Vector2.up, Vector2.zero, new Vector2(900f, 28f)),
            "", UiKit.Small, new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.9f));
        levelName = UiKit.Label(UiKit.Area(levelCard, "Name", Vector2.up, new Vector2(0f, -28f), new Vector2(900f, 60f)),
            "", UiKit.Heading, UiKit.Text);

        // Control hint, bottom centre.
        var hintArea = UiKit.Area(root, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(1400f, 44f));
        hintGroup = Group(hintArea);
        hint = UiKit.Label(hintArea, "", UiKit.Body, UiKit.Text, align: TextAlignmentOptions.Bottom);

        // End card, centred on black: the same title as the title screen, then the run time.
        var endArea = UiKit.Area(root, "Ending", new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1400f, 240f));
        endGroup = Group(endArea);
        endTitle = UiKit.Label(UiKit.Area(endArea, "Name", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1400f, 110f)),
            "", UiKit.Display, Color.white, true, TextAlignmentOptions.Top, 4f);
        endLine = UiKit.Label(UiKit.Area(endArea, "Line", new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(1400f, 40f)),
            "", UiKit.Body, UiKit.Text, align: TextAlignmentOptions.Top);
        endNote = UiKit.Label(UiKit.Area(endArea, "Note", new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(1400f, 30f)),
            "", UiKit.Small, UiKit.TextDim, align: TextAlignmentOptions.Top);
    }

    static CanvasGroup Group(RectTransform r)
    {
        var g = r.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;
        return g;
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

    public static void ShowTitle(string label, string titleText, string hintText = null)
    {
        if (instance == null) return;
        if (instance.titleRoutine != null) instance.StopCoroutine(instance.titleRoutine);
        instance.titleRoutine = instance.StartCoroutine(instance.TitleRoutine(label, titleText));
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
        hint.text = UiKit.KeyCaps(text);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { hintGroup.alpha = t / 0.5f; yield return null; }
        hintGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(6f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { hintGroup.alpha = 1f - t; yield return null; }
        hintGroup.alpha = 0f;
        hintRoutine = null;
    }

    // Game over screen: fade to black, hold an end card, then load.
    public static void EndAndLoad(int buildIndex, string titleText, string line, string note)
    {
        if (instance == null) { SceneManager.LoadScene(buildIndex); return; }
        if (instance.loading) return;
        instance.loading = true;
        instance.StartCoroutine(instance.EndRoutine(buildIndex, titleText, line, note));
    }

    IEnumerator EndRoutine(int buildIndex, string titleText, string line, string note)
    {
        if (titleRoutine != null) StopCoroutine(titleRoutine);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        titleGroup.alpha = hintGroup.alpha = 0f;
        yield return FadeBlack(black.color.a, 1f, 1.4f);
        endTitle.text = titleText;
        endLine.text = line;
        endNote.text = note;
        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { endGroup.alpha = t / 1.2f; yield return null; }
        endGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(4.5f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { endGroup.alpha = 1f - t; yield return null; }
        endGroup.alpha = 0f;
        SceneManager.LoadScene(buildIndex);
    }

    // The level card rises a few pixels as it fades in, holds, then fades out.
    IEnumerator TitleRoutine(string label, string titleText)
    {
        levelLabel.text = label;
        levelName.text = titleText;
        Vector2 home = new Vector2(UiKit.ColumnX, 132f);
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            float e = 1f - Mathf.Pow(1f - t / 0.6f, 3f);
            titleGroup.alpha = e;
            levelCard.anchoredPosition = home + new Vector2(0f, -12f * (1f - e));
            yield return null;
        }
        titleGroup.alpha = 1f;
        levelCard.anchoredPosition = home;
        yield return new WaitForSecondsRealtime(3f);
        for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { titleGroup.alpha = 1f - t / 0.8f; yield return null; }
        titleGroup.alpha = 0f;
        titleRoutine = null;
    }
}
