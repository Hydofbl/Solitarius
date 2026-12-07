using UnityEngine;

// Shows a level's title the first time the player steps into it.
// Each room's floor area comes from the renderers under its level object, so moving geometry needs no update here.
public class RoomTitles : MonoBehaviour
{
    [System.Serializable]
    public class Room
    {
        public Transform level;
        public string title;
        [Tooltip("Control hint shown on first entry. [Right mouse] style brackets become key caps.")]
        [TextArea] public string hint;
    }

    [SerializeField] private Room[] rooms;

    private Bounds[] areas;
    private Transform player;
    private int shown = -1;

    private void Start()
    {
        areas = new Bounds[rooms.Length];
        for (int i = 0; i < rooms.Length; i++)
        {
            Renderer[] parts = rooms[i].level.GetComponentsInChildren<Renderer>();
            Bounds b = parts.Length > 0 ? parts[0].bounds : new Bounds(rooms[i].level.position, Vector3.zero);
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            areas[i] = b;
        }

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        InvokeRepeating(nameof(Check), 1.0f, 0.25f);
    }

    private void Check()
    {
        if (player == null || TitleScreen.Active) return;
        Vector3 pos = player.position;
        // Later rooms win, and a title is shown only when the player reaches a room further than before.
        for (int i = rooms.Length - 1; i > shown; i--)
        {
            Bounds b = areas[i];
            if (pos.x < b.min.x || pos.x > b.max.x || pos.z < b.min.z || pos.z > b.max.z) continue;
            shown = i;
            ScreenOverlay.ShowTitle("Level " + (i + 1), rooms[i].title, rooms[i].hint);
            return;
        }
    }
}
