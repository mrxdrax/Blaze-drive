using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ENDMENU : MonoBehaviour
{
    public Animator animator;
    public GameObject fadeout;
    
    void Start()
    {
        StartCoroutine(fadout());
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    IEnumerator fadout()
    {
        animator.SetBool("out",true);
        yield return new WaitForSeconds(1f);
        animator.SetBool("out", false);
        fadeout.SetActive(false);
    }
}
