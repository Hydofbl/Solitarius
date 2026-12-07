using System.Collections;
using UnityEngine;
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

    const float FadeTime = 0.12f;

    CanvasGroup group;
    TitleMenuItem resume;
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
        if (leaving || TitleScreen.Active || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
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
        TitleMenuItem.SoundAfter = Time.unscaledTime + 0.2f; // no hover tick for the automatic selection
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resume.gameObject);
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

    public void RestartLevel()
    {
        TitleScreen.SkipNext = true; // straight back into play, no title shot
        Leave(SceneManager.GetActiveScene().name);
    }

    // The title screen lives in GameScene, so "main menu" is a reload that stops at the title.
    public void GoMainMenu() => Leave("GameScene");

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

    // ---- layout: the same left column as the title screen, over a dimmed game view

    void Build()
    {
        var root = UiKit.ScreenCanvas(transform, "PauseScreen", 500, out group);
        group.alpha = 0f;
        var r = (RectTransform)root.transform;
        UiKit.Stretch(r);

        UiKit.Stretch(UiKit.NewImage(r, "Dim", new Color(0f, 0f, 0f, 0.35f)).rectTransform);
        var scrim = UiKit.NewImage(r, "Scrim", Color.white, UiKit.Scrim()).rectTransform;
        scrim.anchorMin = Vector2.zero;
        scrim.anchorMax = new Vector2(0.62f, 1f);
        scrim.offsetMin = scrim.offsetMax = Vector2.zero;

        var column = UiKit.Area(r, "Column", new Vector2(0f, 0.5f), new Vector2(UiKit.ColumnX, 200f), new Vector2(760f, 640f));
        UiKit.Label(UiKit.Area(column, "Heading", Vector2.up, Vector2.zero, new Vector2(760f, 60f)), "Paused",
            UiKit.Heading, Color.white, true);

        resume = UiKit.MenuEntry(column, "Resume", 96f, Resume);
        var restart = UiKit.MenuEntry(column, "Restart level", 156f, RestartLevel);
        var menu = UiKit.MenuEntry(column, "Main menu", 216f, GoMainMenu);

        var sens = UiKit.SliderEntry(column, "Mouse sensitivity", 320f, GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
            GameSettings.Sensitivity, v => v.ToString("0.00") + "x", v => GameSettings.Sensitivity = v);
        var vol = UiKit.SliderEntry(column, "Volume", 410f, 0f, 1f, GameSettings.Volume,
            v => Mathf.RoundToInt(v * 100f) + "%", v => GameSettings.Volume = v);
        UiKit.Chain(resume.GetComponent<Button>(), restart.GetComponent<Button>(), menu.GetComponent<Button>(), sens, vol);

        var footer = UiKit.Area(r, "Footer", Vector2.zero, new Vector2(UiKit.ColumnX, 64f), new Vector2(760f, 34f));
        UiKit.Label(footer, UiKit.KeyCaps("[Esc]  resume"), UiKit.Small, UiKit.TextDim);
    }
}
