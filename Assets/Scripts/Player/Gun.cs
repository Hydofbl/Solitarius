using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Gun : MonoBehaviour {

    Camera cam => Camera.main;
    Transform camTransform => cam.transform;
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] Image crosshair;
    Crosshair reticle;
    [Header("LayerMasks")]
    [SerializeField] private string teleportableLayerName;
    [SerializeField] private string pullableObjectLayer;

    [Header("General Stats")]
    [SerializeField] float range = 50f;
    [SerializeField] float reloadTime;
    WaitForSeconds reloadWait;
    [SerializeField] float offsetDistance = 1.5f;

    [Header("TeleportLaser")]
    [SerializeField] MeshRenderer mRTeleport;
    [SerializeField] Transform muzzle;
    [SerializeField] bool canTeleport;

    [Header("Pickup Settings")]
    [Header("Cube")]
    [SerializeField] MeshRenderer mRPickup;
    [SerializeField] Transform holdArea;
    private GameObject heldObj;
    private Rigidbody heldRB;

    [Header("KeyBall")]
    [SerializeField] private Animator GunBallHolderAnim;
    [SerializeField] GameObject keyBallPref;
    [SerializeField] bool canGetKeyBall;
    [SerializeField] bool isHoldingObject;

    [Header("Physics Parameters")]
    [SerializeField] private float pickupRange = 5.0f;
    [Tooltip("Top speed of a carried cube chasing the hold point.")]
    [SerializeField] private float carrySpeed = 18f;
    [Tooltip("A carried cube snagged further than this from the hold point is dropped.")]
    [SerializeField] private float carryBreakDistance = 2.5f;
    private Collider[] playerColliders, heldColliders;


    Ray ray => cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

    private void Awake ()
    {
        reloadWait = new WaitForSeconds(reloadTime);
    }

    private void Start()
    {
        if (crosshair != null) reticle = crosshair.gameObject.AddComponent<Crosshair>();
        ChangeMatColor(mRPickup, Color.white);
        ChangeMatColor(mRTeleport, UiKit.Ready);
        canTeleport = true;
        canGetKeyBall = true;
        isHoldingObject = false;
    }

    private void Update()
    {
        // Ring: something to grab within reach. Corners: a surface the teleport shot would land on.
        Crosshair.State aim = Crosshair.State.Idle;
        if (Physics.Raycast(camTransform.position, ray.direction, out RaycastHit hit, range))
        {
            int layer = hit.collider.gameObject.layer;
            if (layer == LayerMask.NameToLayer(pullableObjectLayer) && hit.distance <= pickupRange)
                aim = Crosshair.State.Grab;
            else if (layer == LayerMask.NameToLayer(teleportableLayerName) && canTeleport)
                aim = Crosshair.State.Teleport;
        }
        if (reticle != null) reticle.Set(aim);
    }

    public void ShootTeleport ()
    {
        RaycastHit hit;
        Vector3 shootingDir = GetShootingDirection();
        if (Physics.Raycast(camTransform.position, shootingDir, out hit, range))
        {
            if (hit.collider.gameObject.layer == LayerMask.NameToLayer(teleportableLayerName))
            {
                playerMovement.Teleport(hit.point + hit.normal * offsetDistance);
                ChangeMatColor(mRTeleport, UiKit.Blocked);
                Sfx.UI("sfx_teleport");
                StartCoroutine(FovKick());
            }
            else
            {
                Sfx.UI("sfx_teleport_denied");
            }
        }
        else
        {
            Sfx.UI("sfx_teleport_denied");
        }

        canTeleport = false;
    }

    // The shot is always aimed at a known empty socket within reach, so the ball flies a guided arc into it
    // instead of a fast physics throw that could slip through the socket's trigger or a wall.
    public void ShootKeyBall(KeyHole target)
    {
        Sfx.UI("sfx_key_shoot");
        GameObject keyBallObj = Instantiate(keyBallPref, muzzle.position, Quaternion.identity);
        keyBallObj.AddComponent<KeyBallFlight>().Fly(target);

        canGetKeyBall = true;
        isHoldingObject = false;

        ChangeMatColor(mRPickup, Color.white);
    }

    public void PickUp()
    {
        if (heldObj == null)
        {
            RaycastHit hit;
            if (Physics.Raycast(camTransform.position, ray.direction, out hit, pickupRange))
            {
                if(hit.collider.gameObject.layer == LayerMask.NameToLayer(pullableObjectLayer))
                {
                    GameObject hitObj = hit.collider.gameObject;
                    if (hitObj.CompareTag("Cube"))
                    {
                        // Pickup
                        PickupObject(hit.transform.gameObject);

                        canTeleport = false;
                        isHoldingObject = true;

                        ChangeMatColor(mRTeleport, UiKit.Blocked);
                    }
                    else if (hitObj.CompareTag("KeyBall") && canGetKeyBall)
                    {
                        // Get Keyball from ground
                        canGetKeyBall = false;
                        Sfx.UI("sfx_key_take", 0.8f);
                        ChangeMatColor(mRPickup, UiKit.Accent);
                        Destroy(hitObj);
                        isHoldingObject = true;
                        // Set Animations
                    }
                    else if (hitObj.CompareTag("KeyHole"))
                    {
                        KeyHole keyHoleScr = hitObj.transform.GetComponentInParent<KeyHole>();
                        if (keyHoleScr.IsActive && canGetKeyBall)
                        {
                            // Get Keyball
                            canGetKeyBall = false;
                            ChangeMatColor(mRPickup, UiKit.Accent);
                            keyHoleScr.getKeyBall();
                            isHoldingObject = true;
                        }
                        else if(!keyHoleScr.IsActive && !canGetKeyBall) // Second condition additionally means if we have keyball
                        {
                            ShootKeyBall(keyHoleScr);
                        }
                    }
                }
            }
        }
        else
        {
            // Drop
            DropObject();

            canTeleport = true;
            isHoldingObject = false;

            ChangeMatColor(mRTeleport, UiKit.Ready);
        }
        GunBallHolderAnim.SetBool("isHoldingObject", isHoldingObject);
    }

    public IEnumerator FireTeleport()
    {
        if (canTeleport) {
            ShootTeleport();
            StartCoroutine(Reload());
        }
        else
        {
            Sfx.UI("sfx_teleport_denied", 0.7f); // holding the cube or still recharging
            yield return null;
        }
    }

    // Teleport arrival: the view punches wide and settles back.
    [Header("Teleport Feel")]
    [SerializeField] float fovKick = 14f;
    [SerializeField] float fovKickTime = 0.35f;
    float baseFov;
    IEnumerator FovKick()
    {
        if (baseFov <= 0f) baseFov = cam.fieldOfView;
        for (float t = 0f; t < fovKickTime; t += Time.deltaTime)
        {
            float k = 1f - t / fovKickTime;
            cam.fieldOfView = baseFov + fovKick * k * k;
            yield return null;
        }
        cam.fieldOfView = baseFov;
    }

    IEnumerator Reload()
    {
        if (canTeleport) 
        {
            yield return null;
        }
        yield return reloadWait;
        if (heldObj != null) yield break; // dropping the cube re-enables teleport
        canTeleport = true;

        ChangeMatColor(mRTeleport, UiKit.Ready);
        yield return null;
    }

    Vector3 GetShootingDirection()
    {
        Vector3 targetPos = camTransform.position + camTransform.forward * range;
        Vector3 direction = targetPos - camTransform.position;

        return direction.normalized;
    }

    // Carried cubes stay real physics bodies: each physics step their velocity is set toward the hold
    // point, so they slide along walls instead of being dragged through them by a parent transform.
    void PickupObject(GameObject pickObj)
    {
        if (!pickObj.TryGetComponent(out heldRB)) return;
        heldObj = pickObj;
        heldRB.useGravity = false;
        heldRB.linearDamping = 0f;
        heldRB.angularDamping = 5f;
        heldRB.interpolation = RigidbodyInterpolation.Interpolate;
        heldRB.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // The cube must not push the player around (or carry them if they stand on it).
        if (playerColliders == null) playerColliders = playerMovement.GetComponentsInChildren<Collider>();
        heldColliders = pickObj.GetComponentsInChildren<Collider>();
        SetPlayerCollision(false);
        Sfx.UI("sfx_cube_grab");
    }

    private void FixedUpdate()
    {
        if (heldRB == null) return;
        Vector3 gap = holdArea.position - heldRB.position;
        if (gap.magnitude > carryBreakDistance)
        {
            DropHeld(); // caught behind a wall or a ledge
            return;
        }
        heldRB.linearVelocity = Vector3.ClampMagnitude(gap / Time.fixedDeltaTime * 0.5f, carrySpeed);
        heldRB.angularVelocity = Vector3.MoveTowards(heldRB.angularVelocity, Vector3.zero, 20f * Time.fixedDeltaTime);
    }

    void DropObject()
    {
        Sfx.UI("sfx_cube_release");
        heldRB.useGravity = true;
        heldRB.linearDamping = 0.5f;
        heldRB.angularDamping = 0.05f;
        heldRB.linearVelocity = Vector3.ClampMagnitude(heldRB.linearVelocity, 5f); // a set-down, not a throw
        SetPlayerCollision(true);
        heldObj = null;
        heldRB = null;
    }

    // Lost the cube without the player letting go: same state change as pressing drop.
    void DropHeld()
    {
        DropObject();
        canTeleport = true;
        isHoldingObject = false;
        ChangeMatColor(mRTeleport, UiKit.Ready);
        GunBallHolderAnim.SetBool("isHoldingObject", false);
    }

    void SetPlayerCollision(bool on)
    {
        if (playerColliders == null || heldColliders == null) return;
        foreach (Collider p in playerColliders)
            foreach (Collider c in heldColliders)
                Physics.IgnoreCollision(p, c, !on);
    }

    void ChangeMatColor(MeshRenderer mr, Color color)
    {
        mr.material.color = color;
    }
}