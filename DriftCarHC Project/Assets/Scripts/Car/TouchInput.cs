using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// On-screen control button. All buttons publish into one shared steering/brake state read by <see cref="CarController"/>.
/// Note: CarController negates steeringValue, so in the gameplay scene the right-hand button is set to
/// <see cref="ButtonType.Left"/> and vice versa. Fix both together when input is reworked in Phase 02.
/// </summary>
public class TouchInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum ButtonType { Left, Right, Brake }
    public ButtonType buttonType;
    public static float steeringValue = 0f; // -1 (left) to 1 (right)
    public static bool braking = false;

    // Buttons held right now, oldest first: the latest press wins and releasing it falls back to the other thumb.
    private static readonly List<TouchInput> heldSteering = new List<TouchInput>();

    private BlinkingEffect blinkingEffect;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        heldSteering.Clear();
        steeringValue = 0f;
        braking = false;
    }

    private void Start()
    {
        if (buttonType == ButtonType.Brake) blinkingEffect = FindFirstObjectByType<BlinkingEffect>();
    }

    // Static state outlives the scene: a button held while the run restarts would otherwise stay pressed.
    private void OnDisable()
    {
        Release();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (buttonType == ButtonType.Brake)
        {
            braking = true;
            if (blinkingEffect != null) blinkingEffect.StartBlinking();
            return;
        }

        if (!heldSteering.Contains(this)) heldSteering.Add(this);
        ApplySteering();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    private void Release()
    {
        if (buttonType == ButtonType.Brake)
        {
            braking = false;
            if (blinkingEffect != null) blinkingEffect.StopBlinking();
            return;
        }

        if (heldSteering.Remove(this)) ApplySteering();
    }

    private static void ApplySteering()
    {
        if (heldSteering.Count == 0)
        {
            steeringValue = 0f;
            return;
        }

        steeringValue = heldSteering[heldSteering.Count - 1].buttonType == ButtonType.Left ? -1f : 1f;
    }
}
