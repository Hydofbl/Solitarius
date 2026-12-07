using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HoverPower : MonoBehaviour
{
    public Material hoverMat;
    public Material hoverEffect;

    [SerializeField] private GameObject[] doorActivatorsGO;
    public bool isActive;

    public GameObject[] Activators => doorActivatorsGO;

    private void Awake()
    {
        hoverMat = MaterialUtil.Instance(this, hoverMat);
        hoverEffect = MaterialUtil.Instance(this, hoverEffect);
    }

    private void Start()
    {
        CheckIsActive();
    }

    private void Update()
    {
        hoverEffect.SetFloat("_hoverEffectTime", Time.timeSinceLevelLoad);
    }

    public void CheckIsActive()
    {
        isActive = CanHoverWork();

        if (isActive)
        {
            EmisPowerOn();
        }
        else
        {
            EmisPowerOff();
        }
    }

    private bool CanHoverWork()
    {
        foreach (GameObject obj in doorActivatorsGO)
        {
            if (obj.TryGetComponent(out PressurePlate pressurePlate))
            {
                if (!pressurePlate.IsPressed)
                    return false;
            }
            else if (obj.TryGetComponent(out KeyHole keyHole))
            {
                if (!keyHole.IsActive)
                    return false;
            }
        }

        return true;
    }

    void EmisPowerOn()
    {
        hoverEffect.SetFloat("_hoverEffectEmis", 1.5f);
        hoverMat.SetFloat("_hoverCore", 1);
    }

    void EmisPowerOff()
    {
        hoverEffect.SetFloat("_hoverEffectEmis", 0f);
        hoverMat.SetFloat("_hoverCore", 0);
    }
}

