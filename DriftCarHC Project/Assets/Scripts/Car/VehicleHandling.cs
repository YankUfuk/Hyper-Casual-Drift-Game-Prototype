using UnityEngine;

/// <summary>
/// Everything that makes one car drive differently from another. Create one asset per vehicle and assign it to
/// <see cref="CarController"/>, or reference it from <see cref="CarData"/>. Speeds are m/s, angles are degrees.
/// </summary>
[CreateAssetMenu(fileName = "NewVehicleHandling", menuName = "Cone Drift/Vehicle Handling")]
public class VehicleHandling : ScriptableObject
{
    [Header("Speed")]
    [Min(1f)] public float maxSpeed = 22f;
    [Tooltip("Pull away from standstill. It fades towards maximum speed.")]
    [Min(0f)] public float acceleration = 13f;
    [Min(0f)] public float brakeDeceleration = 24f;
    [Tooltip("The car never stops completely while braking: this is an endless game.")]
    [Min(0f)] public float minimumBrakingSpeed = 7f;
    [Tooltip("How quickly speed settles when it is above the current target.")]
    [Min(0f)] public float coastDeceleration = 7f;

    [Header("Steering")]
    [Tooltip("Seconds from straight to full steering.")]
    [Range(0.01f, 0.5f)] public float steerInTime = 0.1f;
    [Tooltip("Seconds from full steering back to straight.")]
    [Range(0.01f, 0.5f)] public float steerOutTime = 0.07f;
    [Tooltip("Path turn rate with grip at low speed.")]
    [Min(0f)] public float turnRateLowSpeed = 130f;
    [Tooltip("Path turn rate with grip at maximum speed.")]
    [Min(0f)] public float turnRateHighSpeed = 72f;
    [Tooltip("Seconds the path needs to follow a new turn rate. Lower grips harder.")]
    [Range(0.01f, 0.4f)] public float gripResponse = 0.055f;
    [Tooltip("Small nose lead while cornering with grip.")]
    [Range(0f, 15f)] public float gripSlipAngle = 5f;

    [Header("Drift: starting")]
    [Min(0f)] public float minimumDriftSpeed = 9f;
    [Tooltip("Steering needed to start a drift.")]
    [Range(0.1f, 1f)] public float initiationSteer = 0.6f;
    [Tooltip("How long that steering must be held. Shorter taps stay grippy lane corrections.")]
    [Range(0f, 1f)] public float initiationTime = 0.13f;

    [Header("Drift: angle and path")]
    [Tooltip("Slip angle at the lightest drift steering.")]
    [Range(0f, 45f)] public float minimumDriftAngle = 14f;
    [Tooltip("Slip angle at full steering.")]
    [Range(5f, 70f)] public float maximumDriftAngle = 40f;
    [Tooltip("Path turn rate at maximum drift angle. Higher makes drifts tighter.")]
    [Min(0f)] public float driftTurnRate = 74f;
    [Tooltip("Share of grip steering that remains available during a drift, for corrections.")]
    [Range(0f, 1f)] public float steerShareInDrift = 0.62f;
    [Tooltip("Share of maximum speed lost at full drift intensity.")]
    [Range(0f, 0.6f)] public float driftSpeedLoss = 0.18f;

    [Header("Drift: response")]
    [Tooltip("How fast the tail steps out.")]
    [Range(1f, 20f)] public float driftInResponse = 8.5f;
    [Tooltip("How fast the car straightens after the steering is released.")]
    [Range(1f, 20f)] public float recoveryResponse = 7f;
    [Tooltip("How fast the car swings through when steering the other way.")]
    [Range(1f, 20f)] public float counterSteerResponse = 11f;
    [Tooltip("1 settles without overshoot; lower swings more.")]
    [Range(0.4f, 1.5f)] public float driftStability = 0.85f;
    [Tooltip("The drift ends when the slip angle falls below this.")]
    [Range(1f, 20f)] public float driftEndAngle = 7f;

    [Header("Assistance (0 turns each off)")]
    [Tooltip("Gently lines the car up with the road while the player is not steering, in degrees per second.")]
    [Range(0f, 90f)] public float straightenAssist = 30f;
    [Tooltip("Blends a turn towards the bend of the road when the player already steers that way.")]
    [Range(0f, 1f)] public float cornerAssist = 0.32f;
    [Tooltip("Turns the car away from the curb just before touching it, in degrees per second.")]
    [Range(0f, 120f)] public float edgeAssist = 60f;

    [Header("Collisions")]
    [Tooltip("Impact speed towards the obstacle that counts as a crash. Anything softer is a scrape.")]
    [Min(0.1f)] public float crashImpactSpeed = 12f;
    [Range(0f, 1f)] public float bounce = 0.22f;
    [Tooltip("Seconds without control after a crash that does not end the run.")]
    [Range(0f, 2f)] public float crashControlLoss = 0.45f;

    [Header("Ground")]
    [Tooltip("Stronger than real gravity keeps jumps short and snappy.")]
    [Min(0f)] public float gravity = 26f;
    [Range(0.1f, 1f)] public float offRoadSpeed = 0.55f;

    [Header("Body movement (visual only)")]
    [Range(0f, 45f)] public float frontWheelAngle = 28f;
    [Tooltip("How far the front wheels turn into the slide. 1 points them along the direction of travel.")]
    [Range(0f, 1.5f)] public float counterSteerVisual = 1f;
    [Range(0f, 15f)] public float maximumRoll = 7f;
    [Range(0f, 10f)] public float maximumPitch = 3.5f;
    [Tooltip("Extra body rotation on top of the real slip angle.")]
    [Range(0f, 0.5f)] public float driftYawExaggeration = 0.12f;
    [Range(1f, 20f)] public float bodySpring = 9f;
    [Tooltip("Lower keeps the body moving longer.")]
    [Range(0.1f, 1f)] public float bodyDamping = 0.42f;

    [Header("Camera")]
    [Tooltip("Added to the camera distance, for larger or smaller vehicles.")]
    public float cameraDistanceOffset;
    public float cameraFovOffset;

    public float TurnRateAt(float speed) => Mathf.Lerp(turnRateLowSpeed, turnRateHighSpeed, speed / maxSpeed) * Mathf.Clamp01(speed / 5f);
}
