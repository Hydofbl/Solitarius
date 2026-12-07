using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class energyBall : MonoBehaviour
{

    public Material ballNoise;
    
    // Start is called before the first frame update
    void Start()
    {
        ballNoise.SetFloat("_ballTime", 0);
    }

    // Update is called once per frame
    void Update()
    {
        ballNoise.SetFloat("_ballTime", Time.timeSinceLevelLoad);
    }
}
