using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("Joystick Objects")]
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;

    [Header("Joystick Settings")]
    [SerializeField] private float handleRange = 0.6f;

    private Vector2 inputDirection = Vector2.zero;
    private int activePointerId = -1;

    public Vector2 Direction
    {
        get { return inputDirection; }
    }

    private void Start()
    {
        if (background == null)
            background = GetComponent<RectTransform>();

        ResetJoystick();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != -1)
            return;

        activePointerId = eventData.pointerId;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        Vector2 localPoint;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background,
            eventData.position,
            eventData.pressEventCamera,
            out localPoint))
        {
            float radius = Mathf.Min(
                background.rect.width,
                background.rect.height) / 2f;

            inputDirection = Vector2.ClampMagnitude(
                localPoint / radius, 1f);

            if (handle != null)
            {
                handle.anchoredPosition =
                    inputDirection * radius * handleRange;
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        activePointerId = -1;
        ResetJoystick();
    }

    private void ResetJoystick()
    {
        inputDirection = Vector2.zero;

        if (handle != null)
            handle.anchoredPosition = Vector2.zero;
    }
}
