using UnityEngine;

// Cube hitting the floor or a wall. Louder for harder hits; quiet while held by the gun.
[RequireComponent(typeof(Rigidbody))]
public class ImpactSound : MonoBehaviour
{
    [SerializeField] private float minSpeed = 1.2f;
    [SerializeField] private float fullSpeed = 8f;

    private Rigidbody rb;
    private float nextAllowed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!rb.useGravity || Time.time < nextAllowed) return; // held objects float without gravity
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minSpeed) return;

        nextAllowed = Time.time + 0.08f;
        float k = Mathf.InverseLerp(minSpeed, fullSpeed, speed);
        Sfx.At(Sfx.Variant("sfx_cube_impact_", 3), collision.GetContact(0).point, 0.3f + 0.7f * k, 0.06f);
    }
}
