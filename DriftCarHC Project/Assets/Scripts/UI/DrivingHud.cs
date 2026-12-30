using UnityEngine;

/// <summary>Shows how to steer until the player does it, and the warning sign while braking.</summary>
public class DrivingHud : MonoBehaviour
{
    [SerializeField] private DriveInput input;
    [SerializeField] private CanvasGroup steeringHint;
    [SerializeField] private RectTransform hintThumb;
    [SerializeField] private BlinkingEffect brakeWarning;

    [SerializeField] private float hintTravel = 150f;
    [SerializeField] private float fadeTime = 0.35f;

    private bool steered;
    private Vector2 thumbRest;

    private void Awake()
    {
        if (input == null) input = FindFirstObjectByType<DriveInput>();
        if (hintThumb != null) thumbRest = hintThumb.anchoredPosition;
    }

    private void Update()
    {
        if (Mathf.Abs(input.Steer) > 0.5f) steered = true;

        UpdateHint();

        if (brakeWarning == null) return;
        if (input.Brake > 0.1f) brakeWarning.StartBlinking();
        else brakeWarning.StopBlinking();
    }

    private void UpdateHint()
    {
        if (steeringHint == null || !steeringHint.gameObject.activeSelf) return;

        steeringHint.alpha = Mathf.MoveTowards(steeringHint.alpha, steered ? 0f : 1f, Time.deltaTime / fadeTime);
        if (steered && steeringHint.alpha <= 0f)
        {
            steeringHint.gameObject.SetActive(false);
            return;
        }

        if (hintThumb != null) hintThumb.anchoredPosition = thumbRest + Vector2.right * (Mathf.Sin(Time.time * 3f) * hintTravel);
    }
}
