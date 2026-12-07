using UnityEngine;

// A shot key ball: flies a short curved path into its socket, then hands itself over.
// Physics and colliders stay off during the flight so nothing can knock it astray or let it tunnel.
public class KeyBallFlight : MonoBehaviour
{
    private KeyHole target;
    private Vector3 start, bend;
    private float t, duration;

    public void Fly(KeyHole hole)
    {
        target = hole;
        start = transform.position;
        Vector3 end = hole.BallPoint;
        float distance = Vector3.Distance(start, end);
        duration = Mathf.Clamp(distance / 14f, 0.12f, 0.45f);
        bend = (start + end) * 0.5f + Vector3.up * (distance * 0.12f);

        if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    private void Update()
    {
        if (target == null) { Release(); return; }

        t = Mathf.Min(1f, t + Time.deltaTime / duration);
        Vector3 end = target.BallPoint;
        float u = 1f - t;
        transform.position = u * u * start + 2f * u * t * bend + t * t * end; // quadratic curve
        if (t < 1f) return;

        if (target.ReceiveBall()) Destroy(gameObject);
        else Release();
    }

    // Socket already filled: drop the ball as a normal physics object the player can pick up again.
    private void Release()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = true;
        if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = false;
        Destroy(this);
    }
}
