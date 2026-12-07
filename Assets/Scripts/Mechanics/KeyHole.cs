using UnityEngine;

public class KeyHole : MonoBehaviour
{
    static readonly int HasBall = Animator.StringToHash("hasBall");

    [SerializeField] private DoorController doorController;
    [SerializeField] private HoverPower hoverPower;
    [SerializeField] private MeshRenderer keyBallMR;
    [SerializeField] private Material matOpq;
    [SerializeField] private Material matTrans;

    public bool IsActive;

    private Animator socketAnim; // only the BallSocket prefab has one

    private void Start()
    {
        socketAnim = GetComponent<Animator>();
        ShowState();
    }

    // Where an inserted ball sits; guided shots fly here.
    public Vector3 BallPoint => keyBallMR.transform.position;

    // Called by a guided ball when it arrives. False if another ball got here first.
    public bool ReceiveBall()
    {
        if (IsActive) return false;
        KeyHoleTrigger(true);
        Sfx.At("sfx_key_insert", transform.position, 1f, 0.01f);
        return true;
    }

    public void getKeyBall()
    {
        KeyHoleTrigger(false);
        Sfx.At("sfx_key_take", transform.position);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("KeyBall") && !IsActive)
        {
            KeyHoleTrigger(true);
            Sfx.At("sfx_key_insert", transform.position, 1f, 0.01f);
            Destroy(other.gameObject);
        }
    }

    void KeyHoleTrigger(bool activity)
    {
        IsActive = activity;
        ShowState();

        if (doorController != null)
            doorController.CheckDoor();
        else if (hoverPower != null)
            hoverPower.CheckIsActive();
    }

    void ShowState()
    {
        keyBallMR.material = IsActive ? matOpq : matTrans;
        if (socketAnim != null)
            socketAnim.SetBool(HasBall, IsActive);
    }
}
