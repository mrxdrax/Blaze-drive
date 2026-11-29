using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class trafficmanager : MonoBehaviour
{
    [SerializeField] Transform[] lane;
    [SerializeField] GameObject[] gaadi;
    [SerializeField] carscripts carscripts;
    private float dynamictimer =2f;

    void Start()
    {
        StartCoroutine(traffic());
    }
    IEnumerator traffic()
    {
        yield return new WaitForSeconds(2f);
        while (true)
        {
            if (carscripts.findspeed() > 25f)
            {
                dynamictimer= Random.Range(30f,50f) / carscripts.findspeed();
                spawntraffic();
            }
            yield return new WaitForSeconds(2f);
        }
    }
    void spawntraffic()
    {

        int randomlane = Random.Range(0, lane.Length);
        int randomgaadi = Random.Range(0, gaadi.Length);
        Instantiate(gaadi[randomgaadi], lane[randomlane].position, Quaternion.identity);
    }
   
}
