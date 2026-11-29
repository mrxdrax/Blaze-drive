using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class carmovement : MonoBehaviour
{
    [SerializeField] Transform car;
    [SerializeField] float offset = -5;
    void Start()
    {
        
    }

    // Update is called once per frame
    void LateUpdate()
    {
        Vector3 camerapos = transform.position;
        camerapos.z = car.position.z + offset;
        transform.position = camerapos;

    }

}
