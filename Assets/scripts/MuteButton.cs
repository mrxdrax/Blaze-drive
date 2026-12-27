using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shows the current mute state. The button's OnClick calls AUDIOMANAGER.ToggleMute first, then Refresh.
public class MuteButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Graphic background;
    [SerializeField] private Color onColor = new Color(0.05f, 0.07f, 0.11f, 0.62f);
    [SerializeField] private Color offColor = new Color(0.55f, 0.12f, 0.12f, 0.75f);

    private void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        bool muted = AudioListener.volume <= 0f;

        if (label != null) label.text = muted ? "SFX OFF" : "SFX ON";
        if (background != null) background.color = muted ? offColor : onColor;

        // A selected button is "clicked" again by Space, which is also the brake key.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
