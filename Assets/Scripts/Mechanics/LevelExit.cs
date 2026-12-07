using UnityEngine;
using UnityEngine.SceneManagement;

// Trigger placed after a level's last door. Loads the next scene in Build
// Settings; after the last scene it shows an end card and goes back to the main menu (index 0).
public class LevelExit : MonoBehaviour
{
    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        Sfx.UI("stg_level_complete", 1f, 0f, persist: true);
        if (next < SceneManager.sceneCountInBuildSettings)
        {
            ScreenOverlay.LoadScene(next);
            return;
        }

        // Last scene: an end card with the run time (pause time excluded), then back to the menu.
        int seconds = Mathf.FloorToInt(Time.timeSinceLevelLoad);
        ScreenOverlay.EndAndLoad(0, "THANKS FOR PLAYING", "SOLITARIUS", $"FINISHED IN {seconds / 60}:{seconds % 60:00}");
    }
}
