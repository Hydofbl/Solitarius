using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class socketEffect : MonoBehaviour
{

    public Material socketMat;

    private void Awake()
    {
        socketMat = MaterialUtil.Instance(this, socketMat);
    }

    // Called by animation events on the ballSocket clips.
    void EmisPowerOn()
    {
        socketMat.SetFloat("_socketPower", 5f);
    }

    void EmisPowerOff()
    {
        socketMat.SetFloat("_socketPower", 0f);
    }

    private void Update()
    {
        socketMat.SetFloat("_socketTime", Time.timeSinceLevelLoad);
    }
}

