using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The station's look: a dim cool ambient, a faint haze for depth, and ceiling lights in every room.
// The lights sit at a low emergency level until the room's doors or jump ring are powered; each one powered
// for the first time brings them up a step, with a fluorescent flicker, so a solved room reads as restored.
// Tall rooms also get glowing ribs up their walls and a strip along the top edge, dark until the room is first
// powered, so the height and shape of the space appear when the power comes back.
// The panels and lights are built at play time from the room boxes below (drawn as gizmos when selected).
public class StationAtmosphere : MonoBehaviour
{
    [System.Serializable]
    public class Room
    {
        public string name;
        [Tooltip("World-space floor corner.")] public Vector3 min;
        [Tooltip("World-space ceiling corner.")] public Vector3 max;
        [Tooltip("Doors and jump rings in this room.")] public MonoBehaviour[] poweredBy;
        [Tooltip("Tall rooms split by inner walls: one box per part, so the inner walls get ribs and a strip too. " +
                 "Empty uses the whole room.")]
        public Box[] trim;
    }

    [System.Serializable]
    public class Box
    {
        public Vector3 min, max;
    }

    [Header("Ambient and haze")]
    [SerializeField] private Color skyAmbient = new Color(0.3f, 0.34f, 0.42f);
    [SerializeField] private Color equatorAmbient = new Color(0.19f, 0.21f, 0.25f);
    [SerializeField] private Color groundAmbient = new Color(0.08f, 0.08f, 0.09f);
    [SerializeField] private bool haze = true;
    [SerializeField] private Color hazeColor = new Color(0.07f, 0.08f, 0.1f);
    [SerializeField] private float hazeDensity = 0.01f;
    [Tooltip("What shiny surfaces reflect. Without this they mirror Unity's default bright sky, which flattens every room.")]
    [SerializeField] private Cubemap reflection;
    [SerializeField, Range(0f, 1f)] private float reflectionIntensity = 0.35f;

    [Header("Ceiling lights")]
    [SerializeField] private Material panelMaterial;
    [SerializeField] private Room[] rooms;
    [SerializeField] private int lightsPerRoom = 6;
    [Tooltip("Light on the floor under a lamp, before any falloff.")]
    [SerializeField] private float brightness = 1.4f;
    [SerializeField, Range(0f, 1f)] private float emergencyLevel = 0.35f;
    [SerializeField] private Color emergencyColor = new Color(0.55f, 0.7f, 1f);
    [SerializeField] private Color restoredColor = new Color(1f, 0.9f, 0.76f);

    [Header("Tall rooms")]
    [Tooltip("Rooms at least this high get wall ribs and a ceiling-edge strip.")]
    [SerializeField] private float tallRoom = 6f;
    [SerializeField] private float ribSpacing = 6f;
    [Tooltip("Glow of ribs and strip relative to a ceiling panel.")]
    [SerializeField, Range(0f, 1f)] private float trimGlow = 0.45f;
    [Tooltip("Rooms at least this high get rows of unlit strips like the ceiling lamps, so the ceiling reads.")]
    [SerializeField] private float tallCeiling = 10f;
    [Tooltip("Distance between rows of strips, across the room's long side.")]
    [SerializeField] private float ceilingRowGap = 5f;
    [Tooltip("Gap between two strips in the same row.")]
    [SerializeField] private float ceilingStripGap = 4f;
    [Tooltip("Glow of the ceiling strips relative to a ceiling lamp.")]
    [SerializeField, Range(0f, 1f)] private float ceilingGlow = 0.2f;

    class Lamp { public Light light; public Material panel; public bool emergency; public float full; public float level; public Color color; public float glow = 1f; }
    class RoomState { public Room room; public Lamp[] lamps; public bool[] powered; public int count; }

    readonly List<RoomState> states = new List<RoomState>();

    public Room[] Rooms => rooms;

    // The room's wall areas: its trim boxes if it is split by inner walls, else the room box itself.
    public static Box[] Areas(Room room) =>
        room.trim != null && room.trim.Length > 0 ? room.trim : new[] { new Box { min = room.min, max = room.max } };

    private void Awake() => ApplyEnvironment();

    // Keeps the editor's Lighting settings in step while the values are tuned here.
    private void OnValidate() => ApplyEnvironment();

    void ApplyEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyAmbient;
        RenderSettings.ambientEquatorColor = equatorAmbient;
        RenderSettings.ambientGroundColor = groundAmbient;
        RenderSettings.fog = haze;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = hazeColor;
        RenderSettings.fogDensity = hazeDensity;

        // The scene has no baked lighting, so the ambient probe and the default reflection were still the ones
        // computed from Unity's default sky. Set both directly instead of relying on a lighting bake.
        SphericalHarmonicsL2 probe = TrilightProbe(skyAmbient, equatorAmbient, groundAmbient);
        if (Application.isPlaying)
        {
            // In Trilight mode Unity recomputes the probe from the colours itself (about 5x dimmer) and
            // overwrites this one; Custom keeps it. Play only, so the scene file keeps a normal Lighting setting.
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = probe;
        }
        if (reflection != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflection;
        }
        RenderSettings.reflectionIntensity = reflectionIntensity;
    }

    // A probe that gives exactly these colours to surfaces facing up, sideways and down. Built from three basis
    // probes (uniform, light from above, light from below) whose weights are solved per colour channel.
    static SphericalHarmonicsL2 TrilightProbe(Color sky, Color equator, Color ground)
    {
        var basis = new SphericalHarmonicsL2[3];
        basis[0].AddAmbientLight(Color.white);
        basis[1].AddDirectionalLight(Vector3.up, Color.white, 1f);
        basis[2].AddDirectionalLight(Vector3.down, Color.white, 1f);
        var dirs = new[] { Vector3.up, Vector3.right, Vector3.down };
        var m = new float[3, 3]; // m[direction, basis]
        var seen = new Color[3];
        for (int b = 0; b < 3; b++)
        {
            basis[b].Evaluate(dirs, seen);
            for (int d = 0; d < 3; d++) m[d, b] = seen[d].r;
        }

        var probe = new SphericalHarmonicsL2();
        for (int c = 0; c < 3; c++)
        {
            float[] w = Solve(m, sky[c], equator[c], ground[c]);
            for (int i = 0; i < 9; i++)
                probe[c, i] = w[0] * basis[0][0, i] + w[1] * basis[1][0, i] + w[2] * basis[2][0, i];
        }
        return probe;
    }

    // Cramer's rule for m * w = (a, b, c).
    static float[] Solve(float[,] m, float a, float b, float c)
    {
        float Det(float[,] k) =>
            k[0, 0] * (k[1, 1] * k[2, 2] - k[1, 2] * k[2, 1]) -
            k[0, 1] * (k[1, 0] * k[2, 2] - k[1, 2] * k[2, 0]) +
            k[0, 2] * (k[1, 0] * k[2, 1] - k[1, 1] * k[2, 0]);
        float det = Det(m);
        var w = new float[3];
        var rhs = new[] { a, b, c };
        for (int col = 0; col < 3; col++)
        {
            var k = (float[,])m.Clone();
            for (int row = 0; row < 3; row++) k[row, col] = rhs[row];
            w[col] = Det(k) / det;
        }
        return w;
    }

    private void Start()
    {
        foreach (Room room in rooms)
        {
            var lamps = new List<Lamp>(BuildLamps(room));
            lamps.AddRange(BuildTrim(room));
            lamps.AddRange(BuildCeiling(room, lamps));
            var s = new RoomState { room = room, lamps = lamps.ToArray(), powered = new bool[room.poweredBy.Length] };
            Count(s);
            foreach (Lamp lamp in s.lamps) Show(lamp, Level(s, lamp), Tint(s, lamp));
            states.Add(s);
        }
    }

    private void Update()
    {
        foreach (RoomState s in states)
        {
            int before = s.count;
            Count(s);
            if (s.count > before)
                for (int i = 0; i < s.lamps.Length; i++)
                    StartCoroutine(FlickerTo(s.lamps[i], Level(s, s.lamps[i]), Tint(s, s.lamps[i]), 0.1f + i * 0.14f));
        }
    }

    // Counts the room's doors and rings that have been powered at least once; it never goes back down.
    void Count(RoomState s)
    {
        for (int i = 0; i < s.powered.Length; i++)
        {
            MonoBehaviour m = s.room.poweredBy[i];
            if (s.powered[i] || m == null) continue;
            if ((m is DoorController door && door.isOpen) || (m is HoverPower ring && ring.isActive))
            {
                s.powered[i] = true;
                s.count++;
            }
        }
    }

    static float Restored(RoomState s) => s.powered.Length == 0 ? 1f : (float)s.count / s.powered.Length;

    // Without power only every other lamp burns, dim and cold; the rest are dark until the room is restored.
    float Level(RoomState s, Lamp lamp) =>
        lamp.emergency ? Mathf.Lerp(emergencyLevel, 1f, Restored(s)) : Restored(s);

    Color Tint(RoomState s, Lamp lamp) =>
        lamp.emergency ? Color.Lerp(emergencyColor, restoredColor, Restored(s)) : restoredColor;

    Lamp[] BuildLamps(Room room)
    {
        Vector3 size = room.max - room.min;
        float height = Mathf.Max(2f, size.y);
        int nx = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(lightsPerRoom * size.x / Mathf.Max(1f, size.z))));
        int nz = Mathf.Max(1, Mathf.RoundToInt((float)lightsPerRoom / nx));
        Vector2 cell = new Vector2(size.x / nx, size.z / nz);
        float reach = 0.65f * cell.magnitude; // radius each lamp has to cover on the floor

        var root = new GameObject(room.name + " Lights").transform;
        root.SetParent(transform, false);
        var lamps = new Lamp[nx * nz];
        for (int ix = 0; ix < nx; ix++)
            for (int iz = 0; iz < nz; iz++)
            {
                Vector3 p = new Vector3(room.min.x + cell.x * (ix + 0.5f), room.max.y, room.min.z + cell.y * (iz + 0.5f));

                // Panel: a thin strip flush with the ceiling, long side along the room's longer axis.
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "Panel";
                Destroy(panel.GetComponent<Collider>());
                panel.transform.SetParent(root, false);
                panel.transform.position = p + Vector3.down * 0.04f;
                float length = LampLength(height);
                panel.transform.localScale = size.x >= size.z ? new Vector3(length, 0.06f, 0.3f) : new Vector3(0.3f, 0.06f, length);
                var r = panel.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                Material m = panelMaterial != null ? new Material(panelMaterial) : r.material;
                r.sharedMaterial = m;

                // Light: a wide spot straight down, so it stays inside the room instead of leaking through walls.
                var lightGo = new GameObject("Lamp");
                lightGo.transform.SetParent(root, false);
                lightGo.transform.position = p + Vector3.down * 0.15f;
                lightGo.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = Mathf.Clamp(2f * Mathf.Atan2(reach, height) * Mathf.Rad2Deg, 40f, 150f);
                light.innerSpotAngle = light.spotAngle * 0.45f;
                light.range = Mathf.Sqrt(height * height + reach * reach) * 1.25f;
                light.shadows = LightShadows.Soft; // walls stop it reaching the next room, blocks get shadows
                light.shadowStrength = 0.9f;

                // Strength set by what is right below, so a tower top under a lamp gets the same light
                // as the floor under another one instead of burning white.
                float below = SurfaceBelow(lightGo.transform.position, height);
                lamps[ix * nz + iz] = new Lamp { light = light, panel = m, emergency = (ix + iz) % 2 == 0, full = brightness * below * below };
            }
        return lamps;
    }

    // Ribs up the walls every few metres and a strip along the top edge of the walls, all sharing one material
    // per kind so they switch together. Placed only where the wall is flat over the whole height, and never
    // across a door.
    Lamp[] BuildTrim(Room room)
    {
        Vector3 size = room.max - room.min;
        if (size.y < tallRoom) return new Lamp[0];

        var doors = new List<Bounds>();
        foreach (DoorController d in FindObjectsByType<DoorController>(FindObjectsSortMode.None))
            foreach (Renderer r in d.GetComponentsInChildren<Renderer>())
            {
                Bounds b = r.bounds;
                b.Expand(1f);
                doors.Add(b);
            }

        var root = new GameObject(room.name + " Trim").transform;
        root.SetParent(transform, false);
        Material ribs = TrimMaterial(), edge = TrimMaterial();
        float bottom = room.min.y + 2.2f, top = room.max.y - 0.5f, edgeY = room.max.y - 0.3f;

        Box[] boxes = Areas(room);
        foreach (Box box in boxes)
        for (int wall = 0; wall < 4; wall++)
        {
            bool alongX = wall < 2;
            Vector3 outward = alongX ? new Vector3(0f, 0f, wall == 0 ? -1f : 1f) : new Vector3(wall == 2 ? -1f : 1f, 0f, 0f);
            float from = alongX ? box.min.x : box.min.z, to = alongX ? box.max.x : box.max.z;
            float face = alongX ? (wall == 0 ? box.min.z : box.max.z) : (wall == 2 ? box.min.x : box.max.x);
            Vector3 At(float t, float y) => (alongX ? new Vector3(t, y, face) : new Vector3(face, y, t)) - outward;

            // Ribs: the wall must be found at the same depth at the bottom, middle and top of the rib.
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / ribSpacing));
            float gap = (to - from) / count;
            for (int i = 1; i < count; i++)
            {
                float t = from + gap * i;
                if (!WallAt(At(t, bottom), outward, doors, out Vector3 low) ||
                    !WallAt(At(t, (bottom + top) / 2f), outward, doors, out Vector3 mid) ||
                    !WallAt(At(t, top), outward, doors, out Vector3 high) ||
                    Mathf.Abs(Vector3.Dot(low - high, outward)) > 0.05f || Mathf.Abs(Vector3.Dot(low - mid, outward)) > 0.05f ||
                    Covered(low - outward * 0.2f, top - bottom))
                    continue;
                Bar(root, ribs, (low + high) / 2f, outward, 0.12f, top - bottom);
            }

            // Edge strip: runs of samples on the same plane, broken where the wall steps or a door is.
            const float step = 0.5f;
            Vector3 start = default, end = default;
            bool inRun = false;
            for (float t = from + step / 2f; t <= to + 0.01f; t += step)
            {
                bool ok = WallAt(At(t, edgeY), outward, doors, out Vector3 hit);
                if (ok && inRun && Mathf.Abs(Vector3.Dot(hit - end, outward)) < 0.03f) { end = hit; continue; }
                if (inRun) Run(root, edge, start, end, outward, step);
                inRun = ok;
                start = end = hit;
            }
            if (inRun) Run(root, edge, start, end, outward, step);
        }

        return new[]
        {
            new Lamp { panel = ribs, glow = trimGlow },
            new Lamp { panel = edge, glow = trimGlow },
        };
    }

    // Rows of strips shaped and laid out like the ceiling lamps, but giving no light and glowing dimmer.
    // Skips the lamps and anything built lower (a room inside this one). Without power every other strip
    // burns dim and cold like the emergency lamps.
    Lamp[] BuildCeiling(Room room, List<Lamp> lamps)
    {
        Vector3 size = room.max - room.min;
        if (size.y < tallCeiling) return new Lamp[0];

        bool alongX = size.x >= size.z;                   // the lamps' long side follows the room's
        Vector3 along = alongX ? Vector3.right : Vector3.forward, across = alongX ? Vector3.forward : Vector3.right;
        float length = LampLength(size.y), alongSize = alongX ? size.x : size.z, acrossSize = alongX ? size.z : size.x;
        float pitch = length + ceilingStripGap;
        int na = Mathf.Max(1, Mathf.FloorToInt((alongSize - ceilingStripGap) / pitch));
        int nc = Mathf.Max(1, Mathf.FloorToInt(acrossSize / ceilingRowGap));
        float ma = (alongSize - (na - 1) * pitch) / 2f, mc = (acrossSize - (nc - 1) * ceilingRowGap) / 2f;

        var root = new GameObject(room.name + " Ceiling").transform;
        root.SetParent(transform, false);
        Material emergency = TrimMaterial(), rest = TrimMaterial();
        Vector3 corner = new Vector3(room.min.x, room.max.y - 2.5f, room.min.z);
        for (int ia = 0; ia < na; ia++)
            for (int ic = 0; ic < nc; ic++)
            {
                Vector3 p = corner + along * (ma + ia * pitch) + across * (mc + ic * ceilingRowGap);
                if (NearLamp(p, lamps, along, length) ||
                    !CeilingAt(p, room.max.y, out Vector3 at) ||
                    !CeilingAt(p - along * length / 2f, room.max.y, out _) || !CeilingAt(p + along * length / 2f, room.max.y, out _))
                    continue;

                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Ceiling Strip";
                Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(root, false);
                strip.transform.position = at + Vector3.down * 0.04f;
                strip.transform.localScale = alongX ? new Vector3(length, 0.06f, 0.3f) : new Vector3(0.3f, 0.06f, length);
                var r = strip.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.sharedMaterial = (ia + ic) % 2 == 0 ? emergency : rest;
            }

        return new[]
        {
            new Lamp { panel = emergency, emergency = true, glow = ceilingGlow },
            new Lamp { panel = rest, glow = ceilingGlow },
        };
    }

    static float LampLength(float height) => Mathf.Clamp(height * 0.35f, 1.6f, 4f);

    // True if a strip centred here would run into a lamp's panel (same row, overlapping or nearly).
    static bool NearLamp(Vector3 p, List<Lamp> lamps, Vector3 along, float length)
    {
        foreach (Lamp l in lamps)
        {
            if (l.light == null) continue;
            Vector3 d = l.light.transform.position - p;
            d.y = 0f;
            float a = Mathf.Abs(Vector3.Dot(d, along));
            if (a < length + 1f && (d - along * Vector3.Dot(d, along)).magnitude < 1.5f) return true;
        }
        return false;
    }

    // The room's own ceiling straight above, with open space under it.
    static bool CeilingAt(Vector3 from, float top, out Vector3 point)
    {
        point = default;
        float nearest = float.MaxValue;
        Vector3 normal = Vector3.zero;
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.attachedRigidbody == null && h.distance < nearest)
            {
                nearest = h.distance;
                point = h.point;
                normal = h.normal;
            }
        if (nearest == float.MaxValue || normal.y > -0.9f || point.y < top - 0.6f) return false;
        foreach (RaycastHit h in Physics.RaycastAll(point + Vector3.down * 0.1f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.attachedRigidbody == null) return false;
        return true;
    }

    Material TrimMaterial() => panelMaterial != null ? new Material(panelMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));

    void Run(Transform root, Material m, Vector3 a, Vector3 b, Vector3 outward, float step)
    {
        float length = Vector3.Distance(a, b) + step;
        if (length < 1f) return;
        Bar(root, m, (a + b) / 2f, outward, length, 0.08f);
    }

    // A thin glowing bar standing on the wall: width along the wall, height up it.
    static void Bar(Transform root, Material m, Vector3 onWall, Vector3 outward, float width, float height)
    {
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "Trim";
        Destroy(bar.GetComponent<Collider>());
        bar.transform.SetParent(root, false);
        bar.transform.SetPositionAndRotation(onWall - outward * 0.03f, Quaternion.LookRotation(outward, Vector3.up));
        bar.transform.localScale = new Vector3(width, height, 0.06f);
        var r = bar.GetComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = m;
    }

    // True if something static is overhead before the given height, such as the roof of a room built inside
    // this one: a rib there would run through it.
    static bool Covered(Vector3 from, float height)
    {
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.up, height, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.attachedRigidbody == null) return true;
        return false;
    }

    // Casts from a point 1 m inside the room towards the wall; true on a wall facing the room, away from doors.
    static bool WallAt(Vector3 inside, Vector3 outward, List<Bounds> doors, out Vector3 point)
    {
        point = default;
        float nearest = float.MaxValue;
        Vector3 normal = Vector3.zero;
        foreach (RaycastHit h in Physics.RaycastAll(inside, outward, 3f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.attachedRigidbody == null && h.distance < nearest)
            {
                nearest = h.distance;
                point = h.point;
                normal = h.normal;
            }
        if (nearest == float.MaxValue || Vector3.Dot(normal, -outward) < 0.95f) return false;
        foreach (Bounds b in doors) if (b.Contains(point)) return false;
        return true;
    }

    // Distance to the first static surface below; the player, cubes and balls (rigidbodies) are skipped.
    static float SurfaceBelow(Vector3 from, float fallback)
    {
        float best = fallback;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, fallback + 1f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider.attachedRigidbody == null && hit.distance < best)
                best = hit.distance;
        return Mathf.Max(1.5f, best);
    }

    void Show(Lamp lamp, float level, Color color)
    {
        lamp.level = level;
        lamp.color = color;
        if (lamp.light != null)
        {
            lamp.light.color = color;
            lamp.light.intensity = lamp.full * level;
            lamp.light.enabled = level > 0.01f; // a dark lamp costs no shadow map
        }
        Color glow = level > 0.01f ? color * (0.3f + 3.2f * level) * lamp.glow : new Color(0.05f, 0.055f, 0.06f); // dead tube
        glow.a = 1f;
        lamp.panel.SetColor("_BaseColor", glow);
    }

    // A tube starting up: two short blinks, a dark gap, then on.
    IEnumerator FlickerTo(Lamp lamp, float level, Color color, float delay)
    {
        yield return new WaitForSeconds(delay);
        float from = lamp.level;
        Color fromColor = lamp.color;
        float[] steps = { 0.05f, 0.07f, 0.04f, 0.16f };
        for (int i = 0; i < steps.Length; i++)
        {
            Show(lamp, i % 2 == 0 ? level : from * 0.3f, i % 2 == 0 ? color : fromColor);
            yield return new WaitForSeconds(steps[i]);
        }
        Show(lamp, level, color);
    }

    private void OnDrawGizmosSelected()
    {
        if (rooms == null) return;
        Gizmos.color = new Color(1f, 0.9f, 0.6f, 0.6f);
        foreach (Room room in rooms)
            Gizmos.DrawWireCube((room.min + room.max) * 0.5f, room.max - room.min);
    }
}
