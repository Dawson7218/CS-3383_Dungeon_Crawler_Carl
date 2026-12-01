using UnityEngine;
using UnityEngine.EventSystems;

public class MobileDashButton : MonoBehaviour, IPointerDownHandler
{
    private bool dashPressed = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        dashPressed = true;
    }

    public bool ConsumePress()
    {
        if (!dashPressed)
            return false;

        dashPressed = false;
        return true;
    }
}
