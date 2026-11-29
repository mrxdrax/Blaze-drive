using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ENDLESSCITY : MonoBehaviour
{
    [SerializeField] Transform CAR;
    [SerializeField] Transform CITY;
    [SerializeField] float HALFWAY=0f;

    
    void Start()
    {
        
    }

   
    void Update()
    {
        if (CAR.transform.position.z > transform.position.z+HALFWAY+10f)

        {
            transform.position = new Vector3(0, 0, CITY.transform.position.z + HALFWAY * 2 - 10f);
        }
    }
}
