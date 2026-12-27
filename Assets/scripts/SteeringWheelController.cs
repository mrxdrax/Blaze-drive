using UnityEngine;
using UnityEngine.EventSystems;

// Drag-to-rotate wheel that feeds the SimpleInput "Horizontal" axis, so keyboard steering keeps working alongside it.
[RequireComponent(typeof(RectTransform))]
public class SteeringWheelController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const int NoPointer = int.MinValue;
    private const float CentreDeadRadius = 20f;

    [SerializeField] private float maxWheelAngle = 160f;
    [SerializeField] private float returnSmoothTime = 0.12f;

    public SimpleInput.AxisInput axis = new SimpleInput.AxisInput("Horizontal");

    private RectTransform wheel;
    private int activePointer = NoPointer;
    private float wheelAngle;
    private float returnVelocity;
    private float lastPointerAngle;

    private void Awake()
    {
        wheel = (RectTransform)transform;
    }

    private void OnEnable()
    {
        axis.StartTracking();
    }

    private void OnDisable()
    {
        activePointer = NoPointer;
        wheelAngle = returnVelocity = 0f;
        ApplyAngle();
        axis.StopTracking();
    }

    private void Update()
    {
        if (activePointer == NoPointer && wheelAngle != 0f)
        {
            wheelAngle = Mathf.SmoothDamp(wheelAngle, 0f, ref returnVelocity, returnSmoothTime);
            if (Mathf.Abs(wheelAngle) < 0.5f)
            {
                wheelAngle = returnVelocity = 0f;
            }
        }

        ApplyAngle();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Only the first finger on the wheel steers it.
        if (activePointer != NoPointer) return;

        activePointer = eventData.pointerId;
        returnVelocity = 0f;
        lastPointerAngle = PointerAngle(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer) return;

        float pointerAngle = PointerAngle(eventData);

        // Angles are unstable right at the hub, so ignore movement there.
        if (PointerOffset(eventData).sqrMagnitude >= CentreDeadRadius * CentreDeadRadius)
        {
            wheelAngle = Mathf.Clamp(wheelAngle + Mathf.DeltaAngle(lastPointerAngle, pointerAngle), -maxWheelAngle, maxWheelAngle);
        }

        lastPointerAngle = pointerAngle;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointer)
        {
            activePointer = NoPointer;
        }
    }

    private Vector2 PointerOffset(PointerEventData eventData)
    {
        return eventData.position - RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, wheel.position);
    }

    // Clockwise from straight up, so turning right is positive.
    private float PointerAngle(PointerEventData eventData)
    {
        Vector2 offset = PointerOffset(eventData);
        return Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
    }

    private void ApplyAngle()
    {
        wheel.localEulerAngles = new Vector3(0f, 0f, -wheelAngle);
        axis.value = wheelAngle / maxWheelAngle;
    }
}
