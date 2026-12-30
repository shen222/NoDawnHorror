using UnityEngine;
using UnityEngine.InputSystem;

// Reads the active gamepad alongside the existing keyboard bindings.
internal static class GamepadControls
{
    private static Gamepad Pad => Gamepad.current;
    private static bool usingPad;
    private static int sampledFrame = -1;

    internal static Vector2 Move => Pad?.leftStick.ReadValue() ?? Vector2.zero;
    internal static Vector2 Look => Pad?.rightStick.ReadValue() ?? Vector2.zero;
    internal static bool AimHeld => Pad?.leftTrigger.isPressed == true;
    internal static bool SprintHeld => Pad?.rightShoulder.isPressed == true;
    internal static bool Fire => Pad?.rightTrigger.wasPressedThisFrame == true;
    internal static bool Accept => Pad?.buttonSouth.wasPressedThisFrame == true;
    internal static bool Back => Pad?.buttonEast.wasPressedThisFrame == true;
    internal static bool QuickTurn => Pad?.rightStickButton.wasPressedThisFrame == true;
    internal static bool Reload => Pad?.buttonWest.wasPressedThisFrame == true;
    internal static bool Inspect => Pad?.buttonNorth.wasPressedThisFrame == true;
    internal static bool Shove => Pad?.leftShoulder.wasPressedThisFrame == true;
    internal static bool Pause => Pad?.startButton.wasPressedThisFrame == true;
    internal static bool Torch => Pad?.dpad.up.wasPressedThisFrame == true;
    internal static bool Up => Torch || Pad?.leftStick.up.wasPressedThisFrame == true;
    internal static bool Down => Pad?.dpad.down.wasPressedThisFrame == true || Pad?.leftStick.down.wasPressedThisFrame == true;
    internal static bool Left => Pad?.dpad.left.wasPressedThisFrame == true || Pad?.leftStick.left.wasPressedThisFrame == true;
    internal static bool Right => Pad?.dpad.right.wasPressedThisFrame == true || Pad?.leftStick.right.wasPressedThisFrame == true;
    internal static string ActionHint => UsingPad ? "A" : "E";

    internal static bool UsingPad
    {
        get
        {
            if (sampledFrame == Time.frameCount) return usingPad;
            sampledFrame = Time.frameCount;
            if (Pad == null) usingPad = false;
            else if (Move.sqrMagnitude > .04f || Look.sqrMagnitude > .04f ||
                AimHeld || SprintHeld || Fire || Accept || Back || Reload || Inspect || Shove || Pause ||
                Pad.dpad.ReadValue().sqrMagnitude > .1f) usingPad = true;
            else if (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                Mouse.current?.leftButton.wasPressedThisFrame == true ||
                (Mouse.current?.delta.ReadValue().sqrMagnitude ?? 0f) > 1f) usingPad = false;
            return usingPad;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        sampledFrame = -1;
        usingPad = false;
    }
}
