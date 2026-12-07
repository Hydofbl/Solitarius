using UnityEngine;

// Velocity-based first-person controller on a Rigidbody.
// Ground speed snaps to the input, air control is softer and never brakes momentum, jumps reach an exact
// height, and coyote time / jump buffering forgive presses that come a little early or late.
public class PlayerMovement : MonoBehaviour
{
    [Header("Assignables")]
    [SerializeField] private Transform playerCam;
    [SerializeField] private Transform orientation;
    [SerializeField] private LayerMask whatIsGround;

    [Header("Look")]
    [SerializeField] private float lookSensitivity = 0.15f; // degrees per mouse count

    [Header("Move")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float groundAcceleration = 70f;
    [SerializeField] private float groundDeceleration = 90f;
    [SerializeField] private float airAcceleration = 22f;
    [SerializeField] private float maxSlopeAngle = 40f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.3f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBuffer = 0.15f;
    [SerializeField] private float fallGravityMultiplier = 1.7f;
    [SerializeField] private float maxFallSpeed = 35f;

    [Header("Footsteps")]
    [SerializeField] private float strideLength = 2.2f;

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private Vector2 moveInput;
    private float pitch, yaw;

    private bool grounded;
    private Vector3 groundNormal = Vector3.up;
    private float lastGroundedTime = -1f, lastJumpPressTime = -1f;
    private float controlLockUntil; // launch pads: no steering until then
    private float groundLockUntil;  // right after a jump or launch, don't snap back to the ground

    private float strideTravel, airTime, fallSpeed;
    private bool wasGrounded = true;

    private bool Paused => GameManager.isGamePaused;
    public bool Grounded => grounded;
    public float FallGravity => -Physics.gravity.y * fallGravityMultiplier;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;   // smooth camera at any frame rate
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.freezeRotation = true;

        // Speed is set directly, so friction would only glue the player to walls mid-jump.
        capsule.material = new PhysicsMaterial("PlayerFrictionless")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounciness = 0f,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yaw = playerCam.localEulerAngles.y; // keep the facing the scene was saved with, but start level
        pitch = 0f;
        ApplyLook();
    }

    // ---- input (called by InputManager)

    public void OnJumpPressed()
    {
        if (!Paused) lastJumpPressTime = Time.time;
    }

    public void ReceiveMovementInput(Vector2 input)
    {
        moveInput = Paused ? Vector2.zero : Vector2.ClampMagnitude(input, 1f);
    }

    public void ReceiveMouseInput(Vector2 delta)
    {
        if (Paused) return;
        float s = lookSensitivity * GameSettings.Sensitivity;
        yaw += delta.x * s;
        pitch = Mathf.Clamp(pitch - delta.y * s, -89f, 89f);
        ApplyLook();
    }

    private void ApplyLook()
    {
        playerCam.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        orientation.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // ---- simulation

    private void FixedUpdate()
    {
        CheckGround();
        Move();
        TryJump();
        ApplyGravity();
        Footsteps();
    }

    private void CheckGround()
    {
        grounded = false;
        if (Time.time < groundLockUntil) return;

        Bounds b = capsule.bounds;
        float radius = b.extents.x * 0.95f;
        float distance = b.extents.y - radius + 0.12f;
        // Default is included too: some level blocks live there, and on a frictionless body an
        // "airborne" block top would feel like ice. Walls never count thanks to the slope limit.
        int mask = whatIsGround | (1 << 0);
        if (Physics.SphereCast(b.center, radius, Vector3.down, out RaycastHit hit, distance, mask, QueryTriggerInteraction.Ignore)
            && Vector3.Angle(hit.normal, Vector3.up) <= maxSlopeAngle)
        {
            grounded = true;
            groundNormal = hit.normal;
            lastGroundedTime = Time.time;
        }
    }

    private void Move()
    {
        Vector3 v = rb.linearVelocity;
        Vector3 horizontal = new Vector3(v.x, 0f, v.z);
        Vector3 wish = orientation.forward * moveInput.y + orientation.right * moveInput.x;
        Vector3 target = wish * walkSpeed;
        float dt = Time.fixedDeltaTime;

        if (Time.time >= controlLockUntil)
        {
            if (grounded)
            {
                float accel = target.sqrMagnitude > 0.01f ? groundAcceleration : groundDeceleration;
                horizontal = Vector3.MoveTowards(horizontal, target, accel * dt);
            }
            else if (target.sqrMagnitude > 0.01f)
            {
                // Air: steer toward the input, but never shed speed gained from a jump pad or a fall.
                float keep = Mathf.Max(horizontal.magnitude, walkSpeed);
                horizontal = Vector3.ClampMagnitude(Vector3.MoveTowards(horizontal, target, airAcceleration * dt), keep);
            }
        }

        if (grounded)
        {
            // Follow the ground plane so slopes don't launch or float the player.
            Vector3 along = Vector3.ProjectOnPlane(horizontal, groundNormal);
            rb.linearVelocity = along.sqrMagnitude > 0.0001f ? along.normalized * horizontal.magnitude : Vector3.zero;
        }
        else
        {
            rb.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
        }
    }

    private void TryJump()
    {
        bool buffered = Time.time - lastJumpPressTime <= jumpBuffer;
        bool coyote = Time.time - lastGroundedTime <= coyoteTime;
        if (!buffered || !coyote || Time.time < groundLockUntil) return;

        Vector3 v = rb.linearVelocity;
        v.y = Mathf.Sqrt(2f * -Physics.gravity.y * jumpHeight);
        rb.linearVelocity = v;

        lastJumpPressTime = -1f;
        lastGroundedTime = -1f;
        groundLockUntil = Time.time + 0.15f;
        grounded = false;
        Sfx.At(Sfx.Variant("sfx_step_concrete_", 5), transform.position + Vector3.down, 0.45f, 0.05f);
    }

    private void ApplyGravity()
    {
        if (grounded) return;
        Vector3 v = rb.linearVelocity;
        if (v.y < 0f) rb.AddForce(Physics.gravity * (fallGravityMultiplier - 1f), ForceMode.Acceleration);
        if (v.y < -maxFallSpeed) rb.linearVelocity = new Vector3(v.x, -maxFallSpeed, v.z);
    }

    // A step every stride while walking on the ground, and a heavier one when landing after a fall.
    private void Footsteps()
    {
        Vector3 feet = transform.position + Vector3.down;
        if (grounded)
        {
            if (!wasGrounded && airTime > 0.25f)
            {
                float impact = Mathf.Clamp01(fallSpeed / 14f);
                Sfx.At(Sfx.Variant("sfx_step_concrete_", 5), feet, 0.6f + 0.6f * impact, 0.03f);
                Sfx.At(Sfx.Variant("sfx_cube_impact_", 3), feet, 0.35f * impact, 0.05f);
                strideTravel = 0f;
            }
            airTime = 0f;
            fallSpeed = 0f;

            Vector3 v = rb.linearVelocity; v.y = 0f;
            strideTravel += v.magnitude * Time.fixedDeltaTime;
            if (strideTravel >= strideLength)
            {
                strideTravel = 0f;
                Sfx.At(Sfx.Variant("sfx_step_concrete_", 5), feet, Mathf.Lerp(0.5f, 0.9f, v.magnitude / walkSpeed), 0.06f);
            }
        }
        else
        {
            airTime += Time.fixedDeltaTime;
            fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y);
        }
        wasGrounded = grounded;
    }

    // ---- used by other systems

    // Launch pads: set the velocity outright and hold steering off while the arc plays out.
    public void Launch(Vector3 velocity, float noControlTime)
    {
        rb.linearVelocity = velocity;
        controlLockUntil = Time.time + noControlTime;
        groundLockUntil = Time.time + 0.2f;
        lastGroundedTime = -1f;
        grounded = false;
    }

    public void Teleport(Vector3 teleportPos)
    {
        rb.position = teleportPos;
        transform.position = teleportPos;
        rb.linearVelocity = Vector3.zero;
    }
}
