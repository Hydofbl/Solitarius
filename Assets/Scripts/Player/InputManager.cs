using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour {
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] Gun gun;

    PlayerControls controls;
    PlayerControls.PlayerInputActions playerInput;


    Coroutine fireCoroutine;

    private void Awake ()
    {
        controls = new PlayerControls();
        playerInput = controls.PlayerInput;

        playerInput.Jump.performed += _ => playerMovement.OnJumpPressed();

        playerInput.Shoot.started += _ => StartFiring();
        playerInput.Shoot.canceled += _ => StopFiring();

        playerInput.Pull.started += _ => StartPickingUp();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Poll every frame: event-cached values went stale when the mouse or keys stopped.
    private void Update ()
    {
        playerMovement.ReceiveMovementInput(playerInput.HorizontalMovement.ReadValue<Vector2>());
        playerMovement.ReceiveMouseInput(new Vector2(playerInput.MouseX.ReadValue<float>(), playerInput.MouseY.ReadValue<float>()));
    }

    void StartFiring()
    {
        if (GameManager.isGamePaused) return;
        fireCoroutine = StartCoroutine(gun.FireTeleport());
    }

    void StopFiring()
    {
        if (fireCoroutine != null) {
            StopCoroutine(fireCoroutine);
        }
    }

    void StartPickingUp()
    {
        if (GameManager.isGamePaused) return;
        gun.PickUp();
    }

    private void OnEnable ()
    {
        controls.Enable();
    }

    private void OnDestroy ()
    {
        controls.Disable();
    }
}