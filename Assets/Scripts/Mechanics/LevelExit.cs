using UnityEngine;
using UnityEngine.SceneManagement;

// Trigger placed after a level's last door. Loads the next scene in Build
// Settings; after the last scene it goes back to the main menu (index 0).
public class LevelExit : MonoBehaviour
{
    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        Sfx.UI("stg_level_complete", 1f, 0f, persist: true);
        ScreenOverlay.LoadScene(next < SceneManager.sceneCountInBuildSettings ? next : 0);
    }
}
