using UnityEngine;

// Jump ring. When powered it throws the player along an arc that lands on a chosen spot, the same way every
// time; steering is held off until just before landing. Unpowered, it answers with a dull "denied" blip.
public class JumpPadController : MonoBehaviour
{
    [Tooltip("Where the player's feet land, relative to the pad in world axes. Zero means straight up.")]
    [SerializeField] private Vector3 landingOffset = Vector3.zero;
    [Tooltip("How far the arc's peak rises above the landing spot.")]
    [SerializeField] private float apexClearance = 2f;
    [Tooltip("Rise height when there is no landing spot.")]
    [SerializeField] private float straightUpHeight = 6f;
    [SerializeField] private float cooldown = 0.6f;

    private HoverPower hoverPower;
    private float nextLaunch, nextDenied;

    private bool Powered => hoverPower == null || hoverPower.isActive;

    private void Start()
    {
        hoverPower = GetComponent<HoverPower>();
    }

    private void OnCollisionEnter(Collision collision) => Touch(collision, true);
    private void OnCollisionStay(Collision collision) => Touch(collision, false); // power can come on while standing here

    private void Touch(Collision collision, bool entered)
    {
        if (!collision.gameObject.CompareTag("Player")) return;

        if (!Powered)
        {
            if (entered && Time.time >= nextDenied)
            {
                nextDenied = Time.time + 1f;
                Sfx.At("sfx_teleport_denied", transform.position, 0.8f);
            }
            return;
        }
        if (Time.time < nextLaunch) return;

        var mover = collision.gameObject.GetComponent<PlayerMovement>();
        var capsule = collision.gameObject.GetComponent<CapsuleCollider>();
        if (mover == null || capsule == null) return;
        nextLaunch = Time.time + cooldown;

        Vector3 start = collision.rigidbody.position;
        float up = -Physics.gravity.y;

        if (landingOffset == Vector3.zero)
        {
            mover.Launch(new Vector3(0f, Mathf.Sqrt(2f * up * straightUpHeight), 0f), 0.3f);
        }
        else
        {
            // Rise under normal gravity, fall under the controller's heavier fall gravity.
            Vector3 target = transform.position + landingOffset + Vector3.up * capsule.bounds.extents.y;
            float apex = Mathf.Max(start.y, target.y) + apexClearance;
            float vy = Mathf.Sqrt(2f * up * (apex - start.y));
            float time = vy / up + Mathf.Sqrt(2f * (apex - target.y) / mover.FallGravity);
            Vector3 flat = target - start; flat.y = 0f;
            mover.Launch(flat / time + Vector3.up * vy, time * 0.85f);
        }
        Sfx.At("sfx_jump_ring", transform.position, 1f, 0.03f);
    }

    private void OnDrawGizmosSelected()
    {
        if (landingOffset == Vector3.zero) return;
        Gizmos.color = Color.cyan;
        Vector3 land = transform.position + landingOffset;
        Gizmos.DrawWireSphere(land, 0.5f);
        Gizmos.DrawLine(transform.position, land);
    }
}
