using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
public class canvamanager : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI speedtext;
    [SerializeField] TextMeshProUGUI scoretext;
    [SerializeField] carscripts carscripts;
    [SerializeField] Transform cartransform;
    private float speed = 0f;
    public float score = 0f;

    private const string HighScoreKey = "BlazeDrive_HighScore";

    public int FinalScore => Mathf.Max(0, Mathf.FloorToInt(score));
    public int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);

    // Returns true only when the current score beats the saved best.
    public bool TrySaveHighScore()
    {
        if (FinalScore <= HighScore) return false;

        PlayerPrefs.SetInt(HighScoreKey, FinalScore);
        PlayerPrefs.Save();
        return true;
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        // Android Back button is reported as Escape.
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TrySaveHighScore();
            Time.timeScale = 1f;
            SceneManager.LoadScene(0);
            return;
        }

        speed = carscripts.findspeed();
        speedtext.SetText("{0:0} <size=55%>km/h</size>", speed);
        score = cartransform.position.z * 6;
        scoretext.SetText("{0:0}", score);
    }
    void scoreui()
    {
       
        
    }
    void speedui()
    {
        
    }
}
