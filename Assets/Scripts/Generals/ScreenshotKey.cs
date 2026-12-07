#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// Editor only: F12 saves the game's own frame to Screenshots/ in the project folder, for store pages.
// At least 1080 pixels tall whatever the Game view size; nothing from the desktop gets in.
public class ScreenshotKey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Screenshot Key");
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenshotKey>();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f12Key.wasPressedThisFrame) return;
        Directory.CreateDirectory("Screenshots");
        string path = Path.Combine("Screenshots", $"solitarius_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        ScreenCapture.CaptureScreenshot(path, Mathf.Max(1, Mathf.CeilToInt(1080f / Screen.height)));
        Debug.Log("Screenshot saved: " + Path.GetFullPath(path));
    }
}
#endif
