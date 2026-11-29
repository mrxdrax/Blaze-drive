using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameOverManager : MonoBehaviour
{
    public GameObject gameOverUI; 

    void Start()
    {
       
        if (gameOverUI != null)
        {
            gameOverUI.SetActive(false);
        }
    }

    void OnTriggerEnter(Collider other)
    {
    
        if (other.CompareTag("CAR") || other.CompareTag("DEATH"))
        {
            Debug.Log("COLLIDING");
        }
    }
}
