using UnityEngine;

public static class SupControlState
{
    private static bool leftHeld;
    private static bool rightHeld;
    private static bool sprintHeld;

    public static bool AutoMove
    {
        get { return true; }
    }

    public static float Steering
    {
        get
        {
            float keyboard = Input.GetAxisRaw("Horizontal");
            float touch = (rightHeld ? 1f : 0f) - (leftHeld ? 1f : 0f);
            return Mathf.Clamp(keyboard + touch, -1f, 1f);
        }
    }

    public static bool SprintHeld
    {
        get
        {
            return sprintHeld || Input.GetKey(KeyCode.LeftShift) ||
                   Input.GetKey(KeyCode.RightShift) || Input.GetButton("Fire3");
        }
    }

    public static void SetLeft(bool pressed)
    {
        leftHeld = pressed;
    }

    public static void SetRight(bool pressed)
    {
        rightHeld = pressed;
    }

    public static void SetSprint(bool pressed)
    {
        sprintHeld = pressed;
    }

    public static void Reset()
    {
        leftHeld = false;
        rightHeld = false;
        sprintHeld = false;
    }
}
