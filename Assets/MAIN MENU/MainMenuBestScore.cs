using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class MainMenuBestScore : MonoBehaviour
{
    private void Start()
    {
        GetComponent<TextMeshProUGUI>().SetText("BEST: {0}", PlayerPrefs.GetInt(canvamanager.HighScoreKey, 0));
    }
}
