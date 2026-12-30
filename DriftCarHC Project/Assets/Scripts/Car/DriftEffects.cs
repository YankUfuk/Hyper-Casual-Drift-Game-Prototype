using UnityEngine;

/// <summary>
/// Tire smoke, tire marks and impact particles. Strength follows drift intensity, speed and surface instead of switching on
/// and off. The systems always keep running and are only fed, so nothing accumulates or needs restarting.
/// </summary>
public class DriftEffects : MonoBehaviour
{
    [SerializeField] private CarController car;

    [Header("Smoke")]
    [SerializeField] private ParticleSystem[] tireSmoke;
    [Tooltip("Puffs per meter, so the trail is equally dense at any speed and frame rate.")]
    [SerializeField] private float smokePerMeter = 1.7f;
    [SerializeField] private Vector2 smokeSize = new Vector2(1.7f, 3.2f);
    [SerializeField] private Color roadSmoke = new Color(0.92f, 0.94f, 1f, 0.36f);
    [SerializeField] private Color offRoadDust = new Color(0.55f, 0.45f, 0.33f, 0.5f);

    [Header("Tire marks")]
    [SerializeField] private TrailRenderer[] tireMarks;
    [SerializeField] private Vector2 markWidth = new Vector2(0.14f, 0.3f);
    [SerializeField, Range(0f, 1f)] private float markOpacity = 0.7f;
    [SerializeField, Range(0f, 1f)] private float markThreshold = 0.08f;

    [Header("Impacts")]
    [SerializeField] private ParticleSystem impactParticles;
    [SerializeField] private int maximumImpactParticles = 18;

    private float intensity;
    private bool marking;

    private void OnEnable()
    {
        car.Collided += OnCollided;
        car.Landed += OnLanded;
        SetMarking(false);
    }

    private void OnDisable()
    {
        car.Collided -= OnCollided;
        car.Landed -= OnLanded;
        FeedSmoke(0f);
        SetMarking(false);
    }

    private void Update()
    {
        float target = car.IsGrounded ? Mathf.Max(car.DriftIntensity, BrakingSlip()) : 0f;
        // Builds quickly, fades a little slower: short grip changes do not make the effects flicker.
        float rate = target > intensity ? 9f : 5f;
        intensity = Mathf.Lerp(intensity, target, 1f - Mathf.Exp(-rate * Time.deltaTime));

        FeedSmoke(intensity);
        UpdateMarks();
    }

    private float BrakingSlip() => car.BrakeInput * Mathf.InverseLerp(8f, 18f, car.Speed) * 0.5f;

    private void FeedSmoke(float amount)
    {
        amount = amount < 0.03f ? 0f : amount;
        Color color = car.IsOnRoad ? roadSmoke : offRoadDust;
        color.a *= Mathf.Lerp(0.15f, 1f, amount); // Light drifts leave thin smoke, not separate puffs.

        for (int i = 0; i < tireSmoke.Length; i++)
        {
            ParticleSystem.EmissionModule emission = tireSmoke[i].emission;
            emission.rateOverDistanceMultiplier = amount > 0f ? smokePerMeter * Mathf.Lerp(0.8f, 1f, amount) : 0f;
            ParticleSystem.MainModule main = tireSmoke[i].main;
            main.startSizeMultiplier = Mathf.Lerp(smokeSize.x, smokeSize.y, amount);
            main.startColor = color;
        }
    }

    private void UpdateMarks()
    {
        bool wanted = car.IsGrounded && car.IsOnRoad && intensity > (marking ? markThreshold * 0.6f : markThreshold);
        if (wanted != marking) SetMarking(wanted);
        if (!marking) return;

        float width = Mathf.Lerp(markWidth.x, markWidth.y, intensity);
        for (int i = 0; i < tireMarks.Length; i++)
            tireMarks[i].widthMultiplier = Mathf.Max(width, Mathf.Lerp(tireMarks[i].widthMultiplier, width, 0.1f));
    }

    private void SetMarking(bool on)
    {
        marking = on;
        for (int i = 0; i < tireMarks.Length; i++)
        {
            tireMarks[i].emitting = on;
            if (!on) continue;

            Color dark = new Color(0.03f, 0.03f, 0.04f, markOpacity);
            tireMarks[i].startColor = dark;
            dark.a = 0f;
            tireMarks[i].endColor = dark;
        }
    }

    private void OnCollided(VehicleCollision collision)
    {
        EmitImpact(collision.Point, collision.Severity);
    }

    private void OnLanded(float impactSpeed)
    {
        if (impactSpeed > 3f) EmitImpact(car.transform.position, impactSpeed / 14f);
    }

    private void EmitImpact(Vector3 point, float strength)
    {
        if (impactParticles == null) return;

        impactParticles.transform.position = point + Vector3.up * 0.25f;
        impactParticles.Emit(Mathf.CeilToInt(maximumImpactParticles * Mathf.Clamp01(strength)));
    }
}
