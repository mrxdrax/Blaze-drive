using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class trafficmanager : MonoBehaviour
{
    [SerializeField] Transform[] lane;
    [SerializeField] GameObject[] gaadi;
    [SerializeField] carscripts carscripts;
    private float dynamictimer =2f;
    private float[] laneXPositions;

    void Start()
    {
        // Lane X positions, ordered left to right. The lanes only move along Z.
        laneXPositions = new float[lane.Length];
        for (int i = 0; i < lane.Length; i++)
        {
            laneXPositions[i] = lane[i].position.x;
        }
        System.Array.Sort(laneXPositions);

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
        GameObject spawned = Instantiate(gaadi[randomgaadi], lane[randomlane].position, Quaternion.identity);

        gaadi vehicle = spawned.GetComponentInChildren<gaadi>();
        if (vehicle != null)
        {
            int laneIndex = System.Array.IndexOf(laneXPositions, lane[randomlane].position.x);
            vehicle.SetUpLanes(laneXPositions, laneIndex, carscripts.transform);
        }
    }
   
}
