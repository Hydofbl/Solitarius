using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Title screen inside GameScene. The player's own camera lifts off to a slowly drifting shot of the
// first room; Play glides it back down to the player's eyes and hands over control, with no scene load.
// The shot is found at runtime with raycasts from the spawn point, so it always sits in open space.
public class TitleScreen : MonoBehaviour
{
    // Set before reloading the scene to start playing right away (pause menu "Restart Level").
    public static bool SkipNext;
    public static bool Active { get; private set; }

    [Tooltip("Optional: an exact shot to use instead of the automatic one (its position and forward).")]
    [SerializeField] private Transform shotOverride;
    [SerializeField] private float shotFov = 50f;
    [SerializeField] private float driftPeriod = 40f;
    [SerializeField] private float glideTime = 1.8f;

    PlayerMovement player;
    Transform cam, camParent;
    Camera fpsCamera, gunCamera;
    Canvas hud;
    Vector3 camLocalPos;
    Quaternion camLocalRot;
    float playerFov;

    Vector3 shotPos, shotRight, lookTarget;
    float sway;
    bool gliding;

    RectTransform ui;
    CanvasGroup uiGroup, mainGroup, creditsGroup;
    TitleMenuItem firstMain, firstCredits;
    Coroutine swap;
    readonly List<RectTransform> introParts = new List<RectTransform>();

    private void Start()
    {
        player = FindFirstObjectByType<PlayerMovement>();
        if (player == null || SkipNext)
        {
            SkipNext = false;
            Destroy(gameObject);
            return;
        }

        foreach (Camera c in player.GetComponentsInChildren<Camera>(true))
        {
            if (c.transform.parent == player.transform) fpsCamera = c;
            else gunCamera = c;
        }
        if (fpsCamera == null) { Destroy(gameObject); return; }

        Active = true;
        GameManager.isGamePaused = true;
        var pause = FindFirstObjectByType<PauseMenu>();
        if (pause != null) hud = pause.GetComponentInParent<Canvas>();
        if (hud != null) hud.enabled = false;
        if (gunCamera != null) gunCamera.enabled = false;

        cam = fpsCamera.transform;
        camParent = cam.parent;
        camLocalPos = cam.localPosition;
        camLocalRot = Quaternion.Euler(0f, cam.localEulerAngles.y, 0f); // the controller starts level
        playerFov = fpsCamera.fieldOfView;
        cam.SetParent(null, true);
        fpsCamera.fieldOfView = shotFov;

        FindShot();
        BuildUI();
        ShowCredits(false, true);
        TitleMenuItem.SoundAfter = Time.unscaledTime + 0.5f;
        Select(firstMain);
        StartCoroutine(Intro());
    }

    private void OnDestroy()
    {
        if (Active) Active = false;
    }

    // ---- camera

    // Up from the player's eyes toward the ceiling, then back over the shoulder into the farther corner,
    // looking the way the player will start out.
    void FindShot()
    {
        if (shotOverride != null)
        {
            shotPos = shotOverride.position;
            lookTarget = shotPos + shotOverride.forward * 10f;
            shotRight = shotOverride.right;
            sway = 0.6f;
            return;
        }

        int mask = ~0;
        Vector3 eye = cam.position;
        Vector3 fwd = Vector3.ProjectOnPlane(camParent.rotation * camLocalRot * Vector3.forward, Vector3.up).normalized;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;

        float up = Free(eye, Vector3.up, 8f, mask);
        Vector3 raised = eye + Vector3.up * Mathf.Clamp(up - 0.9f, 0.3f, 3.2f);

        Vector3 best = raised;
        float bestDist = 0f;
        foreach (float angle in new[] { 155f, -155f, 180f })
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * fwd;
            float d = Free(raised, dir, 12f, mask);
            if (d > bestDist) { bestDist = d; best = raised + dir * Mathf.Clamp(d - 0.9f, 0f, 7f); }
        }
        shotPos = best;
        lookTarget = eye + fwd * 7f - Vector3.up * 0.6f;

        Vector3 look = (lookTarget - shotPos).normalized;
        shotRight = Vector3.Cross(Vector3.up, look).normalized;
        sway = Mathf.Min(1.2f, Free(shotPos, shotRight, 3f, mask) - 0.7f, Free(shotPos, -shotRight, 3f, mask) - 0.7f);
        sway = Mathf.Max(0f, sway);
    }

    static float Free(Vector3 from, Vector3 dir, float max, int mask)
    {
        return Physics.SphereCast(from, 0.3f, dir, out RaycastHit hit, max, mask, QueryTriggerInteraction.Ignore) ? hit.distance : max;
    }

    void DriftPose(out Vector3 pos, out Quaternion rot)
    {
        float t = Time.unscaledTime * Mathf.PI * 2f / driftPeriod;
        pos = shotPos + shotRight * (Mathf.Sin(t) * sway) + Vector3.up * (Mathf.Sin(t * 0.7f) * 0.12f);
        Vector3 target = lookTarget + shotRight * (Mathf.Sin(t * 0.8f + 1f) * 0.8f);
        rot = Quaternion.LookRotation(target - pos, Vector3.up);
    }

    private void LateUpdate()
    {
        if (!Active || gliding) return;
        DriftPose(out Vector3 pos, out Quaternion rot);
        cam.SetPositionAndRotation(pos, rot);
        if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        if (creditsGroup.interactable && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ShowCredits(false);
    }

    // ---- actions

    public void Play()
    {
        if (gliding) return;
        gliding = true;
        SetInteractable(mainGroup, false);
        StartCoroutine(Glide());
    }

    IEnumerator Glide()
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { uiGroup.alpha = 1f - t / 0.25f; yield return null; }
        uiGroup.alpha = 0f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector3 fromPos = cam.position;
        Quaternion fromRot = cam.rotation;
        float fromFov = fpsCamera.fieldOfView;
        for (float t = 0f; t < glideTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / glideTime);
            k = Mathf.SmoothStep(0f, 1f, k);  // slower start and landing
            Vector3 toPos = camParent.TransformPoint(camLocalPos);
            Quaternion toRot = camParent.rotation * camLocalRot;
            cam.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
            fpsCamera.fieldOfView = Mathf.Lerp(fromFov, playerFov, k);
            yield return null;
        }

        cam.SetParent(camParent, false);
        cam.localPosition = camLocalPos;
        cam.localRotation = camLocalRot;
        fpsCamera.fieldOfView = playerFov;
        if (gunCamera != null) gunCamera.enabled = true;
        if (hud != null) hud.enabled = true;
        GameManager.isGamePaused = false;
        Active = false;
        Destroy(gameObject);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    void ShowCredits(bool show, bool instant = false)
    {
        if (swap != null) StopCoroutine(swap);
        if (instant)
        {
            mainGroup.alpha = show ? 0f : 1f;
            creditsGroup.alpha = show ? 1f : 0f;
            SetInteractable(mainGroup, !show);
            SetInteractable(creditsGroup, show);
            return;
        }
        swap = StartCoroutine(Swap(show ? mainGroup : creditsGroup, show ? creditsGroup : mainGroup));
        Select(show ? firstCredits : firstMain);
    }

    IEnumerator Swap(CanvasGroup from, CanvasGroup to)
    {
        SetInteractable(from, false);
        for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime) { from.alpha = 1f - t / 0.15f; yield return null; }
        from.alpha = 0f;
        SetInteractable(to, true);
        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) { to.alpha = t / 0.2f; yield return null; }
        to.alpha = 1f;
    }

    static void SetInteractable(CanvasGroup g, bool on)
    {
        g.interactable = on;
        g.blocksRaycasts = on;
    }

    static void Select(TitleMenuItem item)
    {
        if (EventSystem.current != null && item != null) EventSystem.current.SetSelectedGameObject(item.gameObject);
    }

    // The title and entries fade and slide in one after another once the scene has faded up.
    IEnumerator Intro()
    {
        var start = new Vector2[introParts.Count];
        var groups = new CanvasGroup[introParts.Count];
        for (int i = 0; i < introParts.Count; i++)
        {
            start[i] = introParts[i].anchoredPosition;
            groups[i] = introParts[i].gameObject.AddComponent<CanvasGroup>();
            groups[i].alpha = 0f;
        }
        float t0 = Time.unscaledTime;
        bool done = false;
        while (!done)
        {
            done = true;
            for (int i = 0; i < introParts.Count; i++)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - t0 - 0.8f - i * 0.08f) / 0.5f);
                if (k < 1f) done = false;
                float e = 1f - Mathf.Pow(1f - k, 3f);
                groups[i].alpha = e;
                introParts[i].anchoredPosition = start[i] + new Vector2(-16f * (1f - e), 0f);
            }
            yield return null;
        }
    }

    // ---- UI (1920x1080 reference, shared look from UiKit)

    void BuildUI()
    {
        var go = UiKit.ScreenCanvas(transform, "TitleUI", 400, out uiGroup);
        ui = (RectTransform)go.transform;

        // Darken the left side only, so the text reads over any part of the room.
        var scrim = UiKit.NewImage(ui, "Scrim", Color.white, UiKit.Scrim()).rectTransform;
        scrim.anchorMin = Vector2.zero;
        scrim.anchorMax = new Vector2(0.62f, 1f);
        scrim.offsetMin = scrim.offsetMax = Vector2.zero;

        var column = UiKit.Area(ui, "Column", new Vector2(0f, 0.5f), new Vector2(UiKit.ColumnX, 160f), new Vector2(760f, 700f));
        var title = UiKit.Area(column, "Title", Vector2.up, Vector2.zero, new Vector2(900f, 110f));
        UiKit.Label(title, "SOLITARIUS", UiKit.Display, Color.white, true, spacing: 4f);

        var mainArea = UiKit.Area(column, "Main", Vector2.up, new Vector2(0f, -150f), new Vector2(760f, 300f));
        mainGroup = mainArea.gameObject.AddComponent<CanvasGroup>();
        firstMain = UiKit.MenuEntry(mainArea, "Play", 0f, Play);
        var credits = UiKit.MenuEntry(mainArea, "Credits", 60f, () => ShowCredits(true));
#if UNITY_WEBGL
        // A browser tab cannot be quit from inside the game.
        UiKit.Chain(firstMain.GetComponent<Button>(), credits.GetComponent<Button>());
        introParts.AddRange(new[] { title, (RectTransform)firstMain.transform, (RectTransform)credits.transform });
#else
        var quit = UiKit.MenuEntry(mainArea, "Quit", 120f, QuitGame);
        UiKit.Chain(firstMain.GetComponent<Button>(), credits.GetComponent<Button>(), quit.GetComponent<Button>());
        introParts.AddRange(new[] { title, (RectTransform)firstMain.transform, (RectTransform)credits.transform, (RectTransform)quit.transform });
#endif

        var creditsArea = UiKit.Area(column, "Credits", Vector2.up, new Vector2(0f, -150f), new Vector2(760f, 600f));
        creditsGroup = creditsArea.gameObject.AddComponent<CanvasGroup>();
        float y = 0f;
        Credit(creditsArea, "Game developer", "Hidayet Furkan Birel", ref y);
        Credit(creditsArea, "3D artist", "Eren İnce", ref y);
        Credit(creditsArea, "Game designer", "Burak Şahingöz", ref y);
        Credit(creditsArea, "Sound", "Kenney, Sonniss GDC Game Audio Bundle", ref y);
        Credit(creditsArea, "Station props", "Kenney Space Station Kit", ref y);
        Credit(creditsArea, "Made at", "Parma Game Jam", ref y);
        firstCredits = UiKit.MenuEntry(creditsArea, "Back", y + 16f, () => ShowCredits(false));
        UiKit.Chain(firstCredits.GetComponent<Button>());
    }

    static void Credit(RectTransform parent, string role, string name, ref float y)
    {
        UiKit.Label(UiKit.Area(parent, role, Vector2.up, new Vector2(0f, -y), new Vector2(760f, 26f)), role, UiKit.Small,
            new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.85f));
        UiKit.Label(UiKit.Area(parent, name, Vector2.up, new Vector2(0f, -y - 26f), new Vector2(760f, 40f)), name, 30f, UiKit.Text);
        y += 80f;
    }
}
