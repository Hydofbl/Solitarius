using UnityEngine;

public class DoorController : MonoBehaviour
{
    [SerializeField] private GameObject[] doorActivatorsGO;
    Animator doorAnim;
    public bool isOpen;

    public GameObject[] Activators => doorActivatorsGO;

    private void Start()
    {
        doorAnim = GetComponent<Animator>();
        CheckDoor();
    }

    private bool started;

    public void CheckDoor()
    {
        bool open = CanDoorOpen();
        if (started && open != isOpen)
            Sfx.At(open ? "sfx_door_open" : "sfx_door_close", transform.position + Vector3.up * 1.5f, 1f, 0.03f);
        started = true;

        isOpen = open;
        doorAnim.SetBool("isDoorOpened", isOpen);
    }

    private bool CanDoorOpen()
    {
        foreach(GameObject obj in doorActivatorsGO)
        {
            if(obj.TryGetComponent(out PressurePlate pressurePlate))
            {
                if (!pressurePlate.IsPressed)
                    return false;
            }
            else if(obj.TryGetComponent(out KeyHole keyHole))
            {
                if (!keyHole.IsActive)
                    return false;
            }
        }

        return true;
    }
}
