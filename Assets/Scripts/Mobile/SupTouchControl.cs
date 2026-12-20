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
    private bool pointerPressed;
    private bool touchPressed;
    private bool pressed;
    private RectTransform rectTransform;

    public void Configure(ControlType value)
    {
        control = value;
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        if (Input.touchCount > 0)
        {
            touchPressed = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    continue;

                if (RectTransformUtility.RectangleContainsScreenPoint(rectTransform, touch.position, null))
                {
                    touchPressed = true;
                    break;
                }
            }
        }
        else
        {
            touchPressed = false;
        }

        ApplyPressed(pointerPressed || touchPressed);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerPressed = true;
        ApplyPressed(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pointerPressed = false;
        ApplyPressed(touchPressed);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerPressed = false;
        ApplyPressed(touchPressed);
    }

    private void OnDisable()
    {
        pointerPressed = false;
        touchPressed = false;
        ApplyPressed(false);
    }

    private void ApplyPressed(bool value)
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
