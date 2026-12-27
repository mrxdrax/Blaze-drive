using UnityEngine;

// Keeps a full-screen HUD container inside the phone's safe area (notch, punch-hole, rounded corners).
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform container;
    private Rect appliedArea;
    private int appliedWidth;
    private int appliedHeight;

    private void Awake()
    {
        container = (RectTransform)transform;
        Apply();
    }

    private void Update()
    {
        // Changes when the phone is rotated to the other landscape side or the window is resized.
        if (Screen.safeArea != appliedArea || Screen.width != appliedWidth || Screen.height != appliedHeight)
        {
            Apply();
        }
    }

    private void Apply()
    {
        appliedArea = Screen.safeArea;
        appliedWidth = Screen.width;
        appliedHeight = Screen.height;
        if (appliedWidth <= 0 || appliedHeight <= 0) return;

        container.anchorMin = new Vector2(appliedArea.xMin / appliedWidth, appliedArea.yMin / appliedHeight);
        container.anchorMax = new Vector2(appliedArea.xMax / appliedWidth, appliedArea.yMax / appliedHeight);
        container.offsetMin = Vector2.zero;
        container.offsetMax = Vector2.zero;
    }
}
