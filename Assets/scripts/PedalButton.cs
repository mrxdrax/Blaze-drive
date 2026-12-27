using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Press-and-hold pedal. Gas sets the axis key to "Vertical"; the brake leaves it empty and is read through IsPressed.
public class PedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const int NoPointer = int.MinValue;

    public SimpleInput.AxisInput axis = new SimpleInput.AxisInput();

    [SerializeField] private float pressedScale = 0.92f;
    [SerializeField] private float pressedShade = 0.7f;

    private Graphic graphic;
    private Color normalColor;
    private Vector3 normalScale;
    private int activePointer = NoPointer;

    public bool IsPressed => activePointer != NoPointer;

    private void Awake()
    {
        graphic = GetComponent<Graphic>();
        normalColor = graphic.color;
        normalScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (axis.IsKeyValid()) axis.StartTracking();
    }

    private void OnDisable()
    {
        activePointer = NoPointer;
        ApplyState();
        if (axis.IsKeyValid()) axis.StopTracking();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPressed) return;

        activePointer = eventData.pointerId;
        ApplyState();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer) return;

        activePointer = NoPointer;
        ApplyState();
    }

    private void ApplyState()
    {
        axis.value = IsPressed ? 1f : 0f;
        transform.localScale = IsPressed ? normalScale * pressedScale : normalScale;

        Color shaded = new Color(normalColor.r * pressedShade, normalColor.g * pressedShade, normalColor.b * pressedShade, normalColor.a);
        graphic.color = IsPressed ? shaded : normalColor;
    }
}
