using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Shows which socket or plate powers which door or jump ring.
// Each level mesh has a red cable strip modelled into the floor. It glows faintly while its source is off,
// so the line from plate to door can be read before anything happens, and flares up when the source
// switches on. Sources that sit right next to what they power have no cable; a spark jumps across instead.
public class PowerLinks : MonoBehaviour
{
    [System.Serializable]
    public class Cable
    {
        public Renderer renderer;
        [Tooltip("The socket or plate whose state this cable shows.")]
        public GameObject source;
    }

    [SerializeField] private Cable[] cables;
    [Tooltip("The cables' own red glow material; the spark is drawn with a copy of it.")]
    [SerializeField] private Material sparkMaterial;
    [SerializeField] private float idleGlow = 0.12f;
    [SerializeField] private float onGlow = 1.2f;
    [SerializeField] private float flashGlow = 4f;
    [Tooltip("Sources closer than this to their door or ring get a spark when they switch on.")]
    [SerializeField] private float sparkMaxDistance = 6f;

    static readonly int EmisPower = Shader.PropertyToID("_emisPower");
    static readonly Color SparkLight = new Color(1f, 0.28f, 0.22f);

    class Link
    {
        public GameObject source;
        public Material cable;      // glow driven by the source, or
        public Transform target;    // a spark flies here when the source switches on
        public bool on;
        public float glow, flash;
    }

    readonly List<Link> links = new List<Link>();
    Material spark;

    private void Start()
    {
        foreach (Cable c in cables)
        {
            Material m = GlowSlot(c.renderer);
            if (m == null || c.source == null) continue;
            var link = new Link { source = c.source, cable = m, on = IsOn(c.source) };
            link.glow = link.on ? onGlow : idleGlow;
            m.SetFloat(EmisPower, link.glow);
            links.Add(link);
        }

        foreach (DoorController door in FindObjectsByType<DoorController>(FindObjectsSortMode.None))
            AddSparks(door.Activators, door.transform);
        foreach (HoverPower ring in FindObjectsByType<HoverPower>(FindObjectsSortMode.None))
            AddSparks(ring.Activators, ring.transform);

        if (sparkMaterial != null)
        {
            spark = new Material(sparkMaterial) { name = "Spark" };
            spark.SetFloat(EmisPower, 6f);
        }
    }

    // Copies the renderer's glow material so only this cable changes.
    static Material GlowSlot(Renderer r)
    {
        if (r == null) return null;
        Material[] mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null || !mats[i].HasProperty(EmisPower)) continue;
            mats[i] = new Material(mats[i]);
            r.sharedMaterials = mats;
            return mats[i];
        }
        return null;
    }

    void AddSparks(GameObject[] sources, Transform target)
    {
        if (sources == null) return;
        foreach (GameObject s in sources)
        {
            if (s == null || Vector3.Distance(SourcePoint(s), target.position) > sparkMaxDistance) continue;
            links.Add(new Link { source = s, target = target, on = IsOn(s) });
        }
    }

    static bool IsOn(GameObject g)
    {
        if (g.TryGetComponent(out KeyHole hole)) return hole.IsActive;
        if (g.TryGetComponent(out PressurePlate plate)) return plate.IsPressed;
        return false;
    }

    static Vector3 SourcePoint(GameObject g) =>
        g.TryGetComponent(out KeyHole hole) ? hole.BallPoint : g.transform.position + Vector3.up * 0.1f;

    private void Update()
    {
        float dt = Time.deltaTime;
        foreach (Link l in links)
        {
            bool now = IsOn(l.source);
            if (now != l.on)
            {
                l.on = now;
                if (now)
                {
                    l.flash = 1f;
                    if (l.target != null && spark != null) StartCoroutine(Spark(SourcePoint(l.source), l.target.position));
                }
            }
            if (l.cable == null) continue;

            l.glow = Mathf.MoveTowards(l.glow, l.on ? onGlow : idleGlow, dt * (l.on ? 4f : 2f));
            l.flash = Mathf.Max(0f, l.flash - dt / 0.6f);
            l.cable.SetFloat(EmisPower, Mathf.Lerp(l.glow, flashGlow, l.flash * l.flash));
        }
    }

    IEnumerator Spark(Vector3 from, Vector3 to)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "PowerSpark";
        DestroyImmediate(go.GetComponent<Collider>()); // must not press plates or block shots
        go.transform.position = from;
        go.transform.localScale = Vector3.one * 0.12f;

        var body = go.GetComponent<MeshRenderer>();
        body.sharedMaterial = spark;
        body.shadowCastingMode = ShadowCastingMode.Off;

        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = spark;
        trail.time = 0.18f;
        trail.startWidth = 0.09f;
        trail.endWidth = 0f;
        trail.numCapVertices = 2;
        trail.shadowCastingMode = ShadowCastingMode.Off;

        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = SparkLight;
        light.range = 2.5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;

        float dist = Vector3.Distance(from, to);
        Vector3 mid = (from + to) * 0.5f + Vector3.up * (0.3f + 0.15f * dist);
        float duration = 0.22f + dist * 0.05f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float k = t * t * (3f - 2f * t);
            go.transform.position = Vector3.Lerp(Vector3.Lerp(from, mid, k), Vector3.Lerp(mid, to, k), k);
            yield return null;
        }
        go.transform.position = to;

        // Arrival: the sphere goes, its light flares on the door or ring and fades.
        body.enabled = false;
        light.range = 4f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            light.intensity = Mathf.Lerp(6f, 0f, t);
            yield return null;
        }
        Destroy(go);
    }
}
