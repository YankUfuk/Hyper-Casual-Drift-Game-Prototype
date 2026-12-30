using UnityEngine;

/// <summary>
/// Driving camera. Looks along the direction of travel blended with the road ahead rather than along the car's nose, so a
/// drift is visible as the car turning within a steady frame, and corners open up before the car reaches them.
/// Lives on the camera and must be the only component that moves it.
/// </summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Camera))]
public class ChaseCamera : MonoBehaviour
{
    [SerializeField] private CarController car;
    [SerializeField] private RoadGuide road;

    [Header("Framing")]
    [SerializeField] private float distance = 27f;
    [Tooltip("Downward angle in degrees. Higher shows more road shape, lower more speed.")]
    [SerializeField, Range(20f, 80f)] private float pitch = 53f;
    [Tooltip("Lowers the camera angle a little at full speed.")]
    [SerializeField, Range(0f, 15f)] private float speedPitch = 4f;

    [Header("Look-ahead")]
    [Tooltip("How far in front of the car the view is centred, at standstill and at full speed.")]
    [SerializeField] private Vector2 lookAhead = new Vector2(6f, 10.5f);
    [Tooltip("0 follows the car's travel only, 1 follows the road only.")]
    [SerializeField, Range(0f, 1f)] private float roadInfluence = 0.65f;
    [Tooltip("How far along the road the camera anticipates, at standstill and at full speed.")]
    [SerializeField] private Vector2 roadAnticipation = new Vector2(12f, 30f);

    [Header("Smoothness")]
    [Tooltip("Seconds the view needs to turn. Higher is calmer, lower shows corners earlier.")]
    [SerializeField, Range(0.05f, 1f)] private float turnTime = 0.34f;
    [SerializeField, Range(30f, 360f)] private float maximumTurnSpeed = 150f;
    [SerializeField, Range(0.05f, 1f)] private float offsetTime = 0.35f;

    [Header("Speed")]
    [SerializeField, Range(20f, 100f)] private float fieldOfView = 50f;
    [SerializeField, Range(0f, 30f)] private float speedFieldOfView = 8f;
    [Tooltip("The car pulls away under power and comes closer under braking, in meters per m/s² of acceleration.")]
    [SerializeField, Range(0f, 0.3f)] private float accelerationLag = 0.1f;

    [Header("Drift")]
    [Tooltip("Degrees of tilt at full drift intensity.")]
    [SerializeField, Range(0f, 8f)] private float driftTilt = 2.2f;
    [Tooltip("Meters the view moves towards the inside of the drift.")]
    [SerializeField, Range(0f, 4f)] private float driftShift = 1.6f;

    [Header("Impacts")]
    [SerializeField, Range(0f, 2f)] private float impactStrength = 0.45f;

    private Camera cam;
    private float yaw;
    private float yawVelocity;
    private float lookDistance;
    private float lookVelocity;
    private float shift;
    private float shiftVelocity;
    private float tilt;
    private float tiltVelocity;
    private float speedShare;
    private float speedShareVelocity;
    private float height;
    private float heightVelocity;
    private DampedSpring lag;
    private DampedSpring impactX;
    private DampedSpring impactY;
    private DampedSpring impactZ;
    private Vector3 lastCarPosition;
    private bool subscribed;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (car == null) car = FindFirstObjectByType<CarController>();
        if (road == null && car != null) road = car.GetComponent<RoadGuide>();
        if (car == null)
        {
            Debug.LogError($"{nameof(ChaseCamera)} on '{name}' found no car to follow.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (car == null) return;

        car.Collided += OnCollided;
        subscribed = true;
    }

    private void OnDisable()
    {
        if (subscribed && car != null) car.Collided -= OnCollided;
        subscribed = false;
    }

    private void Start() => SnapToCar();

    /// <summary>Jumps to the ideal view at once, for example after a respawn.</summary>
    public void SnapToCar()
    {
        yaw = HeadingOf(car.transform.forward);
        yawVelocity = 0f;
        lookDistance = lookAhead.x;
        shift = tilt = speedShare = 0f;
        height = car.transform.position.y;
        lastCarPosition = car.transform.position;
        lag = impactX = impactY = impactZ = default;
        Place(0f);
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (dt <= 0f) return;

        if ((car.transform.position - lastCarPosition).sqrMagnitude > 400f) SnapToCar();
        lastCarPosition = car.transform.position;

        Place(dt);
    }

    private void Place(float dt)
    {
        Vector3 carPosition = car.transform.position;
        if (dt > 0f)
        {
            float normalizedSpeed = car.NormalizedSpeed;
            speedShare = Mathf.SmoothDamp(speedShare, normalizedSpeed, ref speedShareVelocity, 0.5f, Mathf.Infinity, dt);
            yaw = Mathf.SmoothDampAngle(yaw, HeadingOf(WantedDirection(carPosition)), ref yawVelocity, turnTime, maximumTurnSpeed, dt);
            lookDistance = Mathf.SmoothDamp(lookDistance, Mathf.Lerp(lookAhead.x, lookAhead.y, normalizedSpeed), ref lookVelocity, offsetTime, Mathf.Infinity, dt);

            float drift = car.DriftDirection * car.DriftIntensity;
            shift = Mathf.SmoothDamp(shift, drift * driftShift, ref shiftVelocity, offsetTime, Mathf.Infinity, dt);
            tilt = Mathf.SmoothDamp(tilt, -drift * driftTilt, ref tiltVelocity, offsetTime, Mathf.Infinity, dt);
            height = Mathf.SmoothDamp(height, carPosition.y, ref heightVelocity, 0.18f, Mathf.Infinity, dt);

            lag.Step(Mathf.Clamp(-car.ForwardAcceleration * accelerationLag, -1.2f, 1.6f), 6f, 0.9f, dt);
            impactX.Step(0f, 24f, 0.45f, dt);
            impactY.Step(0f, 24f, 0.45f, dt);
            impactZ.Step(0f, 24f, 0.45f, dt);
        }

        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        Vector3 focus = new Vector3(carPosition.x, height, carPosition.z)
                        + heading * new Vector3(shift, 0f, lookDistance - lag.Value);

        Quaternion rotation = Quaternion.Euler(pitch - speedPitch * speedShare, yaw, tilt);
        float range = distance + car.Handling.cameraDistanceOffset;
        Vector3 impact = new Vector3(impactX.Value, impactY.Value, impactZ.Value);

        transform.SetPositionAndRotation(focus - rotation * Vector3.forward * range + impact, rotation);
        cam.fieldOfView = fieldOfView + car.Handling.cameraFovOffset + speedFieldOfView * speedShare;
    }

    private Vector3 WantedDirection(Vector3 carPosition)
    {
        Vector3 travel = car.MoveDirection;
        if (road == null) return travel;

        float anticipation = Mathf.Lerp(roadAnticipation.x, roadAnticipation.y, car.NormalizedSpeed);
        if (!road.TryGetAhead(anticipation, out RoadSample ahead)) return travel;

        Vector3 towardsRoad = Vector3.ProjectOnPlane(ahead.Center - carPosition, Vector3.up).normalized;
        return Vector3.Slerp(travel, towardsRoad, roadInfluence);
    }

    private static float HeadingOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

    private void OnCollided(VehicleCollision collision)
    {
        Vector3 kick = collision.Normal * (Mathf.Clamp(collision.Severity, 0f, 1.3f) * impactStrength * 24f);
        impactX.Velocity += kick.x;
        impactY.Velocity -= kick.magnitude * 0.35f;
        impactZ.Velocity += kick.z;
    }
}
