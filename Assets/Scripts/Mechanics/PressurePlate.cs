using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    [SerializeField] private DoorController doorController;
    private bool _isPressed;
    private Animator pressPlateAnim;
    private emissionPower buttonGlow; // red button light, only on the newer pad prefab
    private int activatorCount;

    public bool IsPressed => _isPressed;

    void Start()
    {
        pressPlateAnim = transform.GetComponentInChildren<Animator>();
        buttonGlow = GetComponentInChildren<emissionPower>();
        ShowState();
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player") || other.CompareTag("Cube"))
        {
            if (!_isPressed) Sfx.At("sfx_plate_press", transform.position);
            _isPressed = true;
            activatorCount++;
            ShowState();
            doorController.CheckDoor();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("Cube"))
        {
            activatorCount--;
            if (activatorCount <= 0)
            {
                activatorCount = 0;
                if (_isPressed) Sfx.At("sfx_plate_release", transform.position);
                _isPressed = false;
            }

            ShowState();
            doorController.CheckDoor();
        }
    }

    void ShowState()
    {
        pressPlateAnim.SetBool("isPlatePressed", _isPressed);
        if (buttonGlow != null)
            buttonGlow.SetLit(_isPressed);
    }
}
