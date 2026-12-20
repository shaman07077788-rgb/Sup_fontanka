using UnityEngine;
using UnityEngine.EventSystems;

public class SupTouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum ControlType
    {
        Left,
        Right,
        Sprint
    }

    [SerializeField] private ControlType control;
    private bool pressed;

    public void Configure(ControlType value)
    {
        control = value;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetPressed(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetPressed(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetPressed(false);
    }

    private void OnDisable()
    {
        SetPressed(false);
    }

    private void SetPressed(bool value)
    {
        if (pressed == value) return;
        pressed = value;

        switch (control)
        {
            case ControlType.Left:
                SupControlState.SetLeft(value);
                break;
            case ControlType.Right:
                SupControlState.SetRight(value);
                break;
            case ControlType.Sprint:
                SupControlState.SetSprint(value);
                break;
        }
    }
}
