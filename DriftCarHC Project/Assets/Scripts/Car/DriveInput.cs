using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Single source of driving input. Touch, mouse and keyboard all end up in <see cref="Steer"/> and <see cref="Brake"/>, so
/// the car behaves the same on a phone and in the editor.
///
/// Touch and mouse: press anywhere and drag sideways to steer; pull straight down to brake. The centre follows the finger
/// once it is fully deflected, so changing direction always responds immediately and one thumb is enough.
/// Keyboard: A/D or the arrow keys steer; S, Down or Space brakes.
/// </summary>
[DefaultExecutionOrder(-50)]
public class DriveInput : MonoBehaviour
{
    public enum SteeringMode
    {
        [Tooltip("Drag sideways from wherever the thumb lands. One-handed.")]
        Drag,
        [Tooltip("Hold the left or right half of the screen.")]
        HoldSides
    }

    [SerializeField] private SteeringMode mode = SteeringMode.Drag;

    [Header("Drag steering")]
    [Tooltip("Thumb travel for full steering, in inches. Physical size keeps the feel equal on every resolution.")]
    [SerializeField, Range(0.1f, 1f)] private float fullSteerInches = 0.34f;
    [Tooltip("Higher needs less thumb travel.")]
    [SerializeField, Range(0.5f, 2f)] private float sensitivity = 1f;
    [Tooltip("Share of the travel ignored around the centre.")]
    [SerializeField, Range(0f, 0.4f)] private float deadZone = 0.08f;
    [Tooltip("Above 1 gives finer control near the centre.")]
    [SerializeField, Range(1f, 2.5f)] private float responseCurve = 1.2f;

    [Header("Pull-down brake")]
    [Tooltip("Downward travel before braking starts, in inches. Large enough that a steering thumb does not brake by accident.")]
    [SerializeField, Range(0.2f, 1.5f)] private float brakeStartInches = 0.45f;
    [SerializeField, Range(0.05f, 1f)] private float brakeFullInches = 0.2f;

    private const int NoPointer = -100;
    private const int MousePointer = -1;

    private int activePointer = NoPointer;
    private Vector2 origin;
    private float pointerSteer;
    private float pointerBrake;
    private int uiPointers; // Bit per finger, plus the last bit for the mouse: set while a press that began on UI lasts.

    /// <summary>-1 is full left, 1 is full right.</summary>
    public float Steer { get; private set; }
    /// <summary>0 is released, 1 is full braking.</summary>
    public float Brake { get; private set; }
    public bool IsPointerDown => activePointer != NoPointer;

    /// <summary>Replaces player input while set (x = steer, y = brake). For tutorials, replays and automated checks.</summary>
    public Vector2? Scripted { get; set; }

    private void OnDisable() => Release();

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) Release();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Release();
    }

    private void Update()
    {
        if (Scripted.HasValue)
        {
            Steer = Mathf.Clamp(Scripted.Value.x, -1f, 1f);
            Brake = Mathf.Clamp01(Scripted.Value.y);
            return;
        }

        ReadPointer();

        float keySteer = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keySteer -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keySteer += 1f;
        bool keyBrake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Space);

        Steer = Mathf.Clamp(pointerSteer + keySteer, -1f, 1f);
        Brake = keyBrake ? 1f : pointerBrake;
    }

    private void Release()
    {
        activePointer = NoPointer;
        pointerSteer = 0f;
        pointerBrake = 0f;
        Steer = 0f;
        Brake = 0f;
    }

    private void ReadPointer()
    {
        RememberPressStarts();
        if (activePointer != NoPointer && !TryGetPointer(activePointer, out _)) ReleasePointer();
        if (activePointer == NoPointer) TryCapturePointer();
        if (activePointer == NoPointer) return;

        TryGetPointer(activePointer, out Vector2 pointerPosition);
        if (mode == SteeringMode.HoldSides)
        {
            pointerSteer = pointerPosition.x < Screen.width * 0.5f ? -1f : 1f;
            pointerBrake = 0f;
        }
        else
        {
            ReadDrag(pointerPosition);
        }
    }

    private void ReleasePointer()
    {
        activePointer = NoPointer;
        pointerSteer = 0f;
        pointerBrake = 0f;
    }

    private void ReadDrag(Vector2 pointerPosition)
    {
        float radius = InchesToPixels(fullSteerInches) / sensitivity;
        Vector2 offset = pointerPosition - origin;

        // Drag the centre along: reversing direction then reacts at once instead of first travelling back to the start.
        if (Mathf.Abs(offset.x) > radius) origin.x = pointerPosition.x - Mathf.Sign(offset.x) * radius;
        if (offset.y > 0f) origin.y = pointerPosition.y;

        float amount = Mathf.Clamp((pointerPosition.x - origin.x) / radius, -1f, 1f);
        float magnitude = Mathf.InverseLerp(deadZone, 1f, Mathf.Abs(amount));
        pointerSteer = Mathf.Sign(amount) * Mathf.Pow(magnitude, responseCurve);

        float pull = origin.y - pointerPosition.y - InchesToPixels(brakeStartInches);
        pointerBrake = Mathf.Clamp01(pull / InchesToPixels(brakeFullInches));
    }

    private void TryCapturePointer()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (IsFinished(touch.phase) || BeganOnUi(touch.fingerId)) continue;

            Capture(touch.fingerId, touch.position);
            return;
        }

        // Phones also report touches as mouse events; the mouse is for the editor and desktop only.
        if (Input.touchCount == 0 && !Application.isMobilePlatform && Input.GetMouseButton(0) && !BeganOnUi(MousePointer))
            Capture(MousePointer, Input.mousePosition);
    }

    // Sliding off a button must not turn into steering, so what counts is where the press began.
    private void RememberPressStarts()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began) RememberPressStart(touch.fingerId);
        }

        if (Input.GetMouseButtonDown(0)) RememberPressStart(MousePointer);
    }

    private void RememberPressStart(int pointer)
    {
        if (IsOverUi(pointer)) uiPointers |= PointerBit(pointer);
        else uiPointers &= ~PointerBit(pointer);
    }

    private bool BeganOnUi(int pointer) => (uiPointers & PointerBit(pointer)) != 0;

    private static int PointerBit(int pointer) => 1 << (pointer & 31);

    private void Capture(int pointer, Vector2 pointerPosition)
    {
        activePointer = pointer;
        origin = pointerPosition;
    }

    private static bool TryGetPointer(int pointer, out Vector2 pointerPosition)
    {
        pointerPosition = Input.mousePosition;
        if (pointer == MousePointer) return Input.GetMouseButton(0);

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId != pointer) continue;

            pointerPosition = touch.position;
            return !IsFinished(touch.phase);
        }

        return false;
    }

    private static bool IsFinished(TouchPhase phase) => phase == TouchPhase.Ended || phase == TouchPhase.Canceled;

    private static bool IsOverUi(int pointer)
    {
        EventSystem eventSystem = EventSystem.current;
        return eventSystem != null && eventSystem.IsPointerOverGameObject(pointer);
    }

    // Some devices report no or nonsensical DPI, so the result is kept within a sensible share of the screen width.
    private static float InchesToPixels(float inches)
    {
        float shortSide = Mathf.Min(Screen.width, Screen.height);
        float pixels = Screen.dpi > 1f ? inches * Screen.dpi : inches * shortSide / 2.7f;
        return Mathf.Clamp(pixels, inches * shortSide / 4.5f, inches * shortSide / 1.8f);
    }
}
