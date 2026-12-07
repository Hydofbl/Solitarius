using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The station's look: a dim cool ambient, a faint haze for depth, and ceiling lights in every room.
// The lights sit at a low emergency level until the room's doors or jump ring are powered; each one powered
// for the first time brings them up a step, with a fluorescent flicker, so a solved room reads as restored.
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

    class Lamp { public Light light; public Material panel; public bool emergency; public float full; public float level; public Color color; }
    class RoomState { public Room room; public Lamp[] lamps; public bool[] powered; public int count; }

    readonly List<RoomState> states = new List<RoomState>();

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
            var s = new RoomState { room = room, lamps = BuildLamps(room), powered = new bool[room.poweredBy.Length] };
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
                float length = Mathf.Clamp(height * 0.35f, 1.6f, 4f);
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
        lamp.light.color = color;
        lamp.light.intensity = lamp.full * level;
        lamp.light.enabled = level > 0.01f; // a dark lamp costs no shadow map
        Color glow = level > 0.01f ? color * (0.3f + 3.2f * level) : new Color(0.05f, 0.055f, 0.06f); // dead tube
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
