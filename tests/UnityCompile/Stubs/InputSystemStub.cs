// YALNIZCA derleme kontrolü içindir; Unity projesine kopyalanmaz.
// Input System paketinin kullandığımız küçük API yüzeyini taklit eder.
#if DK_INPUT_SYSTEM
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool isPressed => false; public bool wasPressedThisFrame => false; }
    public class Vector2Control { public UnityEngine.Vector2 ReadValue() => default; }
    public class IntegerControl { public int ReadValue() => 0; }
    public class TouchControl { public ButtonControl press = new ButtonControl(); public Vector2Control position = new Vector2Control(); public IntegerControl touchId = new IntegerControl(); }
}
namespace UnityEngine.InputSystem.Utilities
{
    public struct ReadOnlyArray<T> { public int Count => 0; public T this[int i] => default; }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    using UnityEngine.InputSystem.Utilities;
    public class Touchscreen { public static Touchscreen current; public ReadOnlyArray<TouchControl> touches; }
    public class Keyboard { public static Keyboard current; public ButtonControl escapeKey; }
    public class Mouse { public static Mouse current; public ButtonControl leftButton, rightButton; public Vector2Control position, scroll; }
}
#endif
