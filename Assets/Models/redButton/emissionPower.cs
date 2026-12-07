using UnityEngine;

public class emissionPower : MonoBehaviour
{
    public Material redButtonMat;

    private void Awake()
    {
        redButtonMat = MaterialUtil.Instance(this, redButtonMat);
    }

    public void SetLit(bool lit)
    {
        redButtonMat.SetFloat("_emisPower", lit ? 1 : 0);
    }
}
