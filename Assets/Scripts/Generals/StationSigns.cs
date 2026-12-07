using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Signage that tells the player where they are and where a door leads.
// Above every door, on both sides, a backlit plate names the room on the other side ("02 WEIGHT"), with a
// status line over it: red while the door has no power, green once it opens. Just past each door the room's
// number is painted on the floor, and yellow hazard stripes mark the threshold.
// Everything is built at play time from the doors' own bounds and the surfaces found around them, so moving
// a door moves its signs. All art comes from one atlas (Materials/Station/SignAtlas.png).
public class StationSigns : MonoBehaviour
{
    public enum Plate { None, TheKey01, Weight02, Blink03, Ascent04, Storage04B, Exit }

    [System.Serializable]
    public class DoorSign
    {
        public DoorController door;
        [Tooltip("Points from the door towards the side the player comes from.")]
        public Vector3 approach = Vector3.forward;
        [Tooltip("Plate above the door on the approach side: where the door leads.")]
        public Plate ahead;
        [Tooltip("Plate above the door on the far side: the room left behind.")]
        public Plate behind;
        [Tooltip("Paint the number of the room ahead on the floor just past the door.")]
        public bool floorNumber = true;
    }

    [Tooltip("Lit, alpha-clipped: floor paint.")]
    [SerializeField] private Material paint;
    [Tooltip("Unlit, alpha-clipped: backlit plates and status lines.")]
    [SerializeField] private Material backlit;
    [SerializeField] private DoorSign[] doors;
    [Tooltip("Where the first room's number is painted, and which way its top points.")]
    [SerializeField] private Vector3 firstRoomMark = new Vector3(13.2f, 0f, 3.6f);
    [SerializeField] private Vector3 firstRoomUp = Vector3.forward;
    [SerializeField] private float plateWidth = 2.2f;
    [SerializeField] private float floorNumberWidth = 1.8f;
    [SerializeField] private Color lockedColor = new Color(1.6f, 0.22f, 0.16f);
    [SerializeField] private Color openColor = new Color(0.45f, 1.5f, 0.8f);

    const float Atlas = 2048f;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    class Status { public DoorController door; public Renderer[] lines; public bool? shown; }
    readonly List<Status> statuses = new List<Status>();
    MaterialPropertyBlock block;

    private void Start()
    {
        block = new MaterialPropertyBlock();
        foreach (DoorSign s in doors)
            if (s.door != null) Build(s);

        if (Floor(firstRoomMark + Vector3.up * 3f, 6f, out RaycastHit hit))
            FloorPaint("Floor 01", FloorRect(Plate.TheKey01), hit.point, firstRoomUp, floorNumberWidth, floorNumberWidth / 2f);
    }

    void Build(DoorSign s)
    {
        Vector3 toward = Flat(s.approach);
        Vector3 along = Vector3.Cross(Vector3.up, toward).normalized;
        Bounds b = DoorBounds(s.door);
        float width = Mathf.Abs(Vector3.Dot(b.size, Abs(along)));
        float halfDepth = Mathf.Abs(Vector3.Dot(b.extents, Abs(toward)));

        var status = new Status { door = s.door };
        var lines = new List<Renderer>();
        AddPlate(s.ahead, b, toward, lines);
        AddPlate(s.behind, b, -toward, lines);
        status.lines = lines.ToArray();
        statuses.Add(status);

        // Hazard stripes on both sides of the threshold.
        float stripeWidth = Mathf.Min(width * 0.8f, 3.2f);
        foreach (Vector3 side in new[] { toward, -toward })
        {
            Vector3 p = b.center + side * (halfDepth + 0.24f);
            if (Floor(p, b.size.y, out RaycastHit hit) && hit.point.y < b.min.y + 0.4f)
                FloorPaint("Threshold", StripeRect(stripeWidth), hit.point, side, stripeWidth, 0.32f);
        }

        if (s.floorNumber && s.ahead != Plate.None && s.ahead != Plate.Exit)
        {
            Vector3 p = b.center - toward * (halfDepth + 2.4f);
            float w = floorNumberWidth, h = w / 2f;
            // Only on open floor: all four corners must land on the same level, below the door's sill.
            if (Floor(p, b.size.y, out RaycastHit hit) && hit.point.y < b.min.y + 0.4f && Level(hit.point, along, -toward, w, h))
                FloorPaint("Floor " + s.ahead, FloorRect(s.ahead), hit.point, -toward, w, h);
        }
    }

    void AddPlate(Plate plate, Bounds b, Vector3 facing, List<Renderer> lines)
    {
        if (plate == Plate.None) return;
        float h = plateWidth / 4f;
        float y = b.max.y + 0.1f + h / 2f;
        // Keep it under the ceiling.
        if (Cast(new Vector3(b.center.x, b.max.y - 0.2f, b.center.z) + facing * 0.6f, Vector3.up, 6f, out RaycastHit ceiling))
            y = Mathf.Min(y, ceiling.point.y - h / 2f - 0.16f);

        Vector3 from = new Vector3(b.center.x, y, b.center.z) + facing * 1.5f;
        if (!Cast(from, -facing, 3f, out RaycastHit wall) || Vector3.Dot(wall.normal, facing) < 0.7f)
        {
            Debug.LogWarning("StationSigns: no wall above " + name + " for " + plate, this);
            return;
        }
        Vector3 at = wall.point + facing * 0.015f;
        var rot = Quaternion.LookRotation(-facing, Vector3.up);
        Quad("Plate " + plate, backlit, PlateRect(plate), at, rot, plateWidth, h, false);

        var line = Quad("Status", backlit, WhiteRect(), at + Vector3.up * (h / 2f + 0.07f) + facing * 0.002f, rot,
            plateWidth * 0.86f, 0.05f, false);
        lines.Add(line);
    }

    void FloorPaint(string label, Rect uv, Vector3 point, Vector3 up, float w, float h)
    {
        var rot = Quaternion.LookRotation(Vector3.down, Flat(up));
        Quad(label, paint, uv, point + Vector3.up * 0.006f, rot, w, h, true);
    }

    private void Update()
    {
        foreach (Status s in statuses)
        {
            bool open = s.door.isOpen;
            if (s.shown == open) continue;
            s.shown = open;
            block.SetColor(BaseColor, open ? openColor : lockedColor);
            foreach (Renderer r in s.lines) r.SetPropertyBlock(block);
        }
    }

    // ---- atlas layout (see SignAtlas.png)

    static Rect Pixels(float x, float y, float w, float h)
    {
        const float inset = 2f;
        x += inset; y += inset; w -= inset * 2f; h -= inset * 2f;
        return new Rect(x / Atlas, 1f - (y + h) / Atlas, w / Atlas, h / Atlas);
    }

    static Rect PlateRect(Plate p)
    {
        int i = (int)p - 1;
        return Pixels(i % 2 * 1024f, i / 2 * 256f, 1024f, 256f);
    }

    static Rect FloorRect(Plate p)
    {
        int i = (int)p - 1;
        return Pixels(i % 4 * 512f, 768f + i / 4 * 256f, 512f, 256f);
    }

    // The stripe strip is 1024 px for 2.88 m at 0.32 m tall; take as much of it as the width needs.
    static Rect StripeRect(float width) => Pixels(0f, 1280f, Mathf.Min(1024f, width / 2.88f * 1024f), 128f);

    static Rect WhiteRect() => Pixels(1032f, 1288f, 48f, 48f);

    // ---- building

    Renderer Quad(string label, Material mat, Rect uv, Vector3 position, Quaternion rotation, float w, float h, bool receiveShadows)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, true);
        go.transform.SetPositionAndRotation(position, rotation);

        float x = w / 2f, y = h / 2f;
        var mesh = new Mesh { name = label };
        mesh.vertices = new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(-x, y), new Vector3(x, y) };
        mesh.uv = new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax) };
        mesh.triangles = new[] { 0, 2, 3, 0, 3, 1 }; // faces local -Z
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = receiveShadows;
        return r;
    }

    static Bounds DoorBounds(DoorController door)
    {
        Renderer[] parts = door.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) return new Bounds(door.transform.position, Vector3.one * 3f);
        Bounds b = parts[0].bounds;
        foreach (Renderer r in parts) b.Encapsulate(r.bounds);
        return b;
    }

    bool Level(Vector3 centre, Vector3 right, Vector3 up, float w, float h)
    {
        foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
        {
            Vector3 p = centre + right * (c.x * w / 2f) + up * (c.y * h / 2f) + Vector3.up * 1.5f;
            if (!Floor(p, 3f, out RaycastHit hit) || Mathf.Abs(hit.point.y - centre.y) > 0.06f) return false;
        }
        return true;
    }

    static bool Floor(Vector3 from, float distance, out RaycastHit hit)
        => Cast(from, Vector3.down, distance + 1f, out hit) && hit.normal.y > 0.9f;

    // Nearest hit on level geometry: skips triggers and anything with a rigidbody (cubes, the player).
    static bool Cast(Vector3 from, Vector3 dir, float distance, out RaycastHit best)
    {
        best = default;
        float nearest = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(from, dir, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.rigidbody != null || h.collider.GetComponentInParent<CharacterController>() != null) continue;
            if (h.distance < nearest) { nearest = h.distance; best = h; }
        }
        return nearest < float.MaxValue;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }
    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
}
