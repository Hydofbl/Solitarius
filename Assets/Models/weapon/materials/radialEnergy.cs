using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class radialEnergy : MonoBehaviour
{

    public Material radialMat;
    
    // Start is called before the first frame update
    void Start()
    {
        radialMat.SetFloat("_energyRadial", 0);
    }

    // Update is called once per frame
    void Update()
    {
        radialMat.SetFloat("_energyRadial", Time.timeSinceLevelLoad);
    }
}
