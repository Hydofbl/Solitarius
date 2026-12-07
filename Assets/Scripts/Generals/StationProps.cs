using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Station hardware that gives the rooms scale and a use: tank groups and racks in the corners, pipe runs up
// the walls, and a workstation (console, chair, wall screen) in each room.
// Models are Kenney's Space Station Kit (CC0) in Resources/Props, drawn with one recoloured palette material.
// Everything is placed at play time from the room boxes on the Station object, only where the floor is flat
// and free, and never near anything the puzzles use (sockets, plates, rings, doors, cubes, the player's start).
public class StationProps : MonoBehaviour
{
    [SerializeField] private StationAtmosphere station;
    [SerializeField] private Material material;
    [Tooltip("Metres per kit unit. The kit's walls are 1 unit high and its chair 0.55.")]
    [SerializeField] private float kitScale = 2.2f;
    [Tooltip("Yaw added to every model if the kit's front turns out not to be +Z.")]
    [SerializeField] private float modelFront = 0f;
    [Tooltip("Nothing is placed closer than this to a socket, plate, ring, door, cube or the player's start.")]
    [SerializeField] private float keepClear = 3.2f;
    [SerializeField] private float pipeSpacing = 8f;
    [SerializeField] private int seed = 7;

    // Corner groups in metres from the corner: x along one wall, z along the other.
    struct Item { public string model; public float x, z, yaw; public Item(string m, float x, float z, float yaw = 0f) { model = m; this.x = x; this.z = z; this.yaw = yaw; } }
    static readonly Item[][] CornerGroups =
    {
        new[] { new Item("container-tall", 0.8f, 0.8f), new Item("container", 2.0f, 0.7f, 30f), new Item("container-wide", 0.75f, 2.0f, 60f) },
        new[] { new Item("structure-barrier-high", 1.3f, 1.3f), new Item("container-tall", 1.3f, 1.3f), new Item("container-flat", 3.2f, 0.75f, 90f) },
        new[] { new Item("skip-rocks", 0.9f, 1.6f), new Item("container-wide", 2.3f, 0.75f, 15f) },
        new[] { new Item("structure", 1.2f, 1.2f), new Item("container-flat", 1.2f, 1.2f, 90f), new Item("container", 2.6f, 0.7f) },
    };

    readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    readonly List<Vector3> keepOut = new List<Vector3>();
    float unit = 1f; // scale that turns one imported unit into one kit unit
    Transform root;
    System.Random rng;

    private IEnumerator Start()
    {
        yield return null; // let the signs and lights scan the bare rooms first
        if (station == null || Load("container-tall") == null) yield break;

        unit = 0.9f / Mathf.Max(0.001f, ImportedHeight(Load("container-tall")));
        rng = new System.Random(seed);
        root = new GameObject("Props").transform;
        root.SetParent(transform, false);
        CollectKeepOut();

        foreach (StationAtmosphere.Room room in station.Rooms)
        {
            foreach (StationAtmosphere.Box box in StationAtmosphere.Areas(room))
            {
                Corners(box);
                Pipes(box);
            }
            Workstation(StationAtmosphere.Areas(room));
        }
    }

    // ---- what goes where

    void Corners(StationAtmosphere.Box box)
    {
        for (int c = 0; c < 4; c++)
        {
            float sx = c % 2 == 0 ? -1f : 1f, sz = c < 2 ? -1f : 1f; // which corner of the box
            Vector3 u = new Vector3(-sx, 0f, 0f), v = new Vector3(0f, 0f, -sz); // into the room along each wall
            Vector3 boxCorner = new Vector3(sx < 0 ? box.min.x : box.max.x, box.min.y, sz < 0 ? box.min.z : box.max.z);
            Vector3 probe = boxCorner + (u + v) * 3f + Vector3.up * 1f;

            // The real walls and floor near this corner of the box.
            if (!Cast(probe, -u, 5f, out RaycastHit wallU) || !Cast(probe, -v, 5f, out RaycastHit wallV) ||
                !Cast(probe, Vector3.down, 3f, out RaycastHit floor) || floor.normal.y < 0.9f)
                continue;
            var corner = new Vector3(wallU.point.x, floor.point.y, wallV.point.z);

            Item[] group = CornerGroups[rng.Next(CornerGroups.Length)];
            Vector3 centre = corner + (u + v) * 1.9f;
            if (!Clear(centre, new Vector3(3.4f, 2.6f, 3.4f), corner.y) || Near(centre, keepClear + 1.8f)) continue;

            foreach (Item it in group)
                Place(it.model, corner + u * it.x + v * it.z, corner.y, Quaternion.LookRotation(v) * Quaternion.Euler(0f, it.yaw, 0f));
        }
    }

    void Pipes(StationAtmosphere.Box box)
    {
        float seg = 0.5f * kitScale;
        for (int wall = 0; wall < 4; wall++)
        {
            bool alongX = wall < 2;
            Vector3 outward = alongX ? new Vector3(0f, 0f, wall == 0 ? -1f : 1f) : new Vector3(wall == 2 ? -1f : 1f, 0f, 0f);
            float from = alongX ? box.min.x : box.min.z, to = alongX ? box.max.x : box.max.z;
            float face = alongX ? (wall == 0 ? box.min.z : box.max.z) : (wall == 2 ? box.min.x : box.max.x);
            int placed = 0;
            for (float t = from + pipeSpacing * 0.5f + (float)rng.NextDouble() * 2f; t < to - 1.5f && placed < 3; t += pipeSpacing)
            {
                Vector3 inside = (alongX ? new Vector3(t, 0f, face) : new Vector3(face, 0f, t)) - outward * 1.5f;
                if (!Cast(inside + Vector3.up * 1.5f, Vector3.down, 4f, out RaycastHit floor) || floor.normal.y < 0.9f) continue;
                float bottom = floor.point.y;
                if (!Cast(inside + Vector3.up * (bottom - inside.y + 1f), Vector3.up, 30f, out RaycastHit ceiling)) continue;
                float top = ceiling.point.y;

                // Flat wall from bottom to top, nothing in the way, away from the puzzles.
                if (!Wall(inside, outward, bottom + 1f, out Vector3 low) || !Wall(inside, outward, top - 0.5f, out Vector3 high) ||
                    !Wall(inside, outward, (bottom + top) / 2f, out Vector3 mid) ||
                    Mathf.Abs(Vector3.Dot(low - high, outward)) > 0.05f || Mathf.Abs(Vector3.Dot(low - mid, outward)) > 0.05f)
                    continue;
                Vector3 at = low - outward * 0.42f;
                at.y = bottom;
                if (!Clear(at, new Vector3(0.7f, top - bottom - 0.3f, 0.7f), bottom) || Near(at, keepClear))
                    continue;
                // Sink the run into the wall so no gap shows behind it; the flanges go in deepest.
                at = low - outward * 0.2f;
                at.y = bottom;

                var facing = Quaternion.LookRotation(-outward);
                int count = Mathf.FloorToInt((top - bottom - 0.2f) / seg);
                for (int i = 0; i < count; i++)
                {
                    string part = i == 0 ? "pipe-end" : i % 3 == 0 ? "pipe-ring" : "pipe";
                    Place(part, at, bottom + i * seg, facing);
                }
                // A flange where the pipe meets the ceiling.
                Place("pipe-end", at, top - seg, facing * Quaternion.Euler(180f, 0f, 0f), false, top);
                placed++;
            }
        }
    }

    // One console against a wall with a chair in front of it and a screen on the wall above.
    void Workstation(StationAtmosphere.Box[] boxes)
    {
        var spots = new List<(Vector3 inside, Vector3 outward)>();
        foreach (StationAtmosphere.Box box in boxes)
            for (int wall = 0; wall < 4; wall++)
            {
                bool alongX = wall < 2;
                Vector3 outward = alongX ? new Vector3(0f, 0f, wall == 0 ? -1f : 1f) : new Vector3(wall == 2 ? -1f : 1f, 0f, 0f);
                float from = alongX ? box.min.x : box.min.z, to = alongX ? box.max.x : box.max.z;
                float face = alongX ? (wall == 0 ? box.min.z : box.max.z) : (wall == 2 ? box.min.x : box.max.x);
                for (float t = from + 2f; t < to - 2f; t += 2.5f)
                    spots.Add(((alongX ? new Vector3(t, box.min.y, face) : new Vector3(face, box.min.y, t)) - outward * 1.5f, outward));
            }

        for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
        foreach (var (inside, outward) in spots)
        {
            if (!Cast(inside + Vector3.up * 1.5f, Vector3.down, 4f, out RaycastHit floor) || floor.normal.y < 0.9f) continue;
            float y = floor.point.y;
            if (!Wall(inside, outward, y + 0.8f, out Vector3 low) || !Wall(inside, outward, y + 2.7f, out Vector3 high) ||
                Mathf.Abs(Vector3.Dot(low - high, outward)) > 0.05f)
                continue;
            Vector3 foot = new Vector3(low.x, y, low.z);
            Vector3 centre = foot - outward * 1.3f;
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            if (!Clear(centre, AxisSize(side, 2.6f, outward, 2.4f, 2.4f), y) || Near(centre, keepClear + 1f)) continue;

            var toRoom = Quaternion.LookRotation(-outward);
            Place("computer-wide", foot - outward * 0.6f, y, toRoom);
            Place("chair", foot - outward * 1.75f, y, Quaternion.LookRotation(outward) * Quaternion.Euler(0f, 8f, 0f));
            Place("display-wall-wide", foot - outward * 0.32f, y + 2.3f, toRoom, false);
            return;
        }
    }

    // ---- placing

    GameObject Load(string name)
    {
        if (!models.TryGetValue(name, out GameObject m))
            models[name] = m = Resources.Load<GameObject>("Props/" + name);
        return m;
    }

    float ImportedHeight(GameObject prefab)
    {
        var probe = Instantiate(prefab);
        probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        probe.transform.localScale = Vector3.one;
        float h = Bounds(probe).size.y;
        Destroy(probe);
        return h;
    }

    // Instantiates a model at kit scale, standing on the floor height given (or with its top at `topAt`),
    // centred on the point given, in the palette material, with a box collider unless it is wall-mounted trim.
    void Place(string name, Vector3 at, float floorY, Quaternion rotation, bool solid = true, float topAt = float.NaN)
    {
        GameObject prefab = Load(name);
        if (prefab == null) return;
        var go = Instantiate(prefab, root);
        go.name = name;
        go.transform.localScale = Vector3.one * (kitScale * unit);
        go.transform.rotation = rotation * Quaternion.Euler(0f, modelFront, 0f);
        go.transform.position = at;

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (material != null)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                r.sharedMaterials = mats;
            }
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        Bounds b = Bounds(go);
        float targetY = float.IsNaN(topAt) ? floorY - b.min.y : topAt - b.max.y;
        go.transform.position += new Vector3(at.x - b.center.x, targetY, at.z - b.center.z);

        if (solid)
        {
            var col = go.AddComponent<BoxCollider>();
            Bounds local = LocalBounds(go);
            col.center = local.center;
            col.size = local.size;
        }
        Physics.SyncTransforms();
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Bounds of all meshes in the root's own space, for a collider that turns with the model.
    static Bounds LocalBounds(GameObject go)
    {
        Matrix4x4 toRoot = go.transform.worldToLocalMatrix;
        bool any = false;
        var b = new Bounds();
        foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
        {
            if (f.sharedMesh == null) continue;
            Bounds m = f.sharedMesh.bounds;
            Matrix4x4 m2r = toRoot * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = m.center + Vector3.Scale(m.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one);
                p = m2r.MultiplyPoint3x4(p);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    // ---- checks

    void CollectKeepOut()
    {
        foreach (KeyHole k in FindObjectsByType<KeyHole>(FindObjectsSortMode.None)) keepOut.Add(k.transform.position);
        foreach (PressurePlate p in FindObjectsByType<PressurePlate>(FindObjectsSortMode.None)) keepOut.Add(p.transform.position);
        foreach (HoverPower h in FindObjectsByType<HoverPower>(FindObjectsSortMode.None)) keepOut.Add(h.transform.position);
        foreach (DoorController d in FindObjectsByType<DoorController>(FindObjectsSortMode.None)) keepOut.Add(d.transform.position);
        foreach (Rigidbody r in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) keepOut.Add(r.position);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) keepOut.Add(player.transform.position);
    }

    bool Near(Vector3 p, float distance)
    {
        foreach (Vector3 k in keepOut)
        {
            Vector2 d = new Vector2(k.x - p.x, k.z - p.z);
            if (d.sqrMagnitude < distance * distance && Mathf.Abs(k.y - p.y) < 6f) return true;
        }
        return false;
    }

    // Nothing solid in the box standing on the floor, and the floor under its corners at the same height.
    static bool Clear(Vector3 centre, Vector3 size, float floorY)
    {
        Vector3 c = new Vector3(centre.x, floorY + 0.1f + size.y / 2f, centre.z);
        if (Physics.CheckBox(c, size / 2f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = new Vector3(centre.x + (i % 2 == 0 ? -1 : 1) * size.x / 2f, floorY + 1f, centre.z + (i < 2 ? -1 : 1) * size.z / 2f);
            if (!Cast(p, Vector3.down, 2f, out RaycastHit h) || Mathf.Abs(h.point.y - floorY) > 0.06f) return false;
        }
        return true;
    }

    static Vector3 AxisSize(Vector3 along, float alongSize, Vector3 across, float acrossSize, float height)
    {
        Vector3 a = new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z)) * alongSize;
        Vector3 b = new Vector3(Mathf.Abs(across.x), 0f, Mathf.Abs(across.z)) * acrossSize;
        return new Vector3(a.x + b.x, height, a.z + b.z);
    }

    // The wall in front of a point inside the room, at the height given, if it faces the room.
    // Teleport walls are left bare so nothing stands in the way of a shot at them.
    static bool Wall(Vector3 inside, Vector3 outward, float y, out Vector3 point)
    {
        point = default;
        inside.y = y;
        if (!Cast(inside, outward, 3f, out RaycastHit h) || Vector3.Dot(h.normal, -outward) < 0.95f ||
            h.collider.gameObject.layer == LayerMask.NameToLayer("Teleportable"))
            return false;
        point = h.point;
        return true;
    }

    // Nearest hit on static geometry; triggers, rigidbodies and the player are skipped.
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
}
