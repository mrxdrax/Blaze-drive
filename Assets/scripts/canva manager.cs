using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class canvamanager : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI speedtext;
    [SerializeField] TextMeshProUGUI scoretext;
    [SerializeField] carscripts carscripts;
    [SerializeField] Transform cartransform;
    private float speed = 0f;
    public float score = 0f;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        speed = carscripts.findspeed();
        speedtext.text = speed.ToString("0" + "km/h");
        score = cartransform.position.z * 6;
        scoretext.text = score.ToString("0");
    }
    void scoreui()
    {
       
        
    }
    void speedui()
    {
        
    }
}
