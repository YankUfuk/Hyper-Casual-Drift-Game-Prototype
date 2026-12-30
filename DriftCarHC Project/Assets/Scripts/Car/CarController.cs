using System;
using UnityEngine;

/// <summary>
/// Arcade drift model and the single source of truth about the car's state.
///
/// The car is described by its speed, the direction it travels (course) and the slip angle between that course and its
/// nose. Steering asks for a slip angle; a damped spring swings the nose there, and the path then bends according to the
/// slip actually reached. The nose leads and the path follows, which is what makes it read as a drift, and because the
/// slip angle is controlled directly the car cannot spin out. Everything runs in FixedUpdate and is frame-rate independent.
///
/// Wheel rays hold the body above the road, so it never rests on or catches road colliders.
/// Sign convention: positive steering, slip and turn rates are to the right.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    private const float CoastWithoutEngine = 9f;
    private const float SuspensionStiffness = 220f;
    private const float SuspensionDamping = 28f;
    private const float WheelProbeHeight = 0.6f;
    private const float WheelDroop = 0.14f;
    private const float AirborneGraceTime = 0.08f;
    private const float FlickWindow = 0.3f;
    private const float FlickInitiationTime = 0.04f;
    private const float CollisionReportInterval = 0.2f;
    private const float EdgeSoftZone = 2.2f;
    private const float KnockedBackwardsAngle = 100f;
    private const float ImpactRecoveryTime = 1.5f;
    private const float ImpactRecoveryTurnRate = 200f;

    [SerializeField] private VehicleHandling handling;
    [SerializeField] private DriveInput input;
    [SerializeField] private RoadGuide road;

    [Header("Body")]
    [Tooltip("Hub positions in the order front left, front right, rear left, rear right.")]
    [SerializeField] private Transform[] wheelHubs = new Transform[4];
    [Tooltip("Wheel radius in world units.")]
    [SerializeField] private float wheelRadius = 0.26f;
    [Tooltip("Half of the car's width in world units, used against the curb.")]
    [SerializeField] private float halfWidth = 0.62f;

    [Header("Ground")]
    [SerializeField] private LayerMask groundLayers = (1 << 0) | (1 << 6);
    [SerializeField] private int roadLayer = 6;

    private Rigidbody body;
    private Vector3 groundNormal = Vector3.up;
    private float courseRate;
    private float slipRate;
    private float driftBlend;
    private float initiationTimer;
    private float driftEndTimer;
    private float heldSteerSign;
    private float heldSteerTime = float.NegativeInfinity;
    private float lastFlickTime = float.NegativeInfinity;
    private float ungroundedTime;
    private float fallSpeed;
    private float controlLockTimer;
    private float lastCollisionTime = float.NegativeInfinity;
    private float previousSpeed;

    public event Action DriftStarted;
    public event Action DriftDirectionChanged;
    /// <summary>Passes how long the drift lasted in seconds.</summary>
    public event Action<float> DriftEnded;
    public event Action<VehicleCollision> Collided;
    public event Action BecameAirborne;
    /// <summary>Passes the vertical impact speed in m/s.</summary>
    public event Action<float> Landed;
    public event Action ControlLost;
    public event Action ControlRegained;

    public VehicleHandling Handling => handling;
    public Rigidbody Body => body;

    public float Speed { get; private set; }
    /// <summary>Speed relative to this vehicle's maximum, 0 to 1.</summary>
    public float NormalizedSpeed => Mathf.Clamp01(Speed / handling.maxSpeed);
    /// <summary>Smoothed steering actually applied, -1 to 1.</summary>
    public float SteeringInput { get; private set; }
    public float BrakeInput { get; private set; }
    /// <summary>Direction the car travels, which differs from where it points during a drift.</summary>
    public Vector3 MoveDirection { get; private set; } = Vector3.forward;
    /// <summary>Degrees between travel direction and nose, positive when the nose points right.</summary>
    public float DriftAngle { get; private set; }
    public bool IsDrifting { get; private set; }
    /// <summary>-1 left, 1 right, 0 when not drifting.</summary>
    public int DriftDirection { get; private set; }
    /// <summary>0 to 1, from slip angle and speed. Use it to scale effects, sound and score.</summary>
    public float DriftIntensity { get; private set; }
    public float DriftDuration { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsOnRoad { get; private set; }
    /// <summary>False during a crash or after the run has ended.</summary>
    public bool HasControl => EngineOn && controlLockTimer <= 0f;
    public bool EngineOn { get; private set; } = true;
    public VehicleCollision LastCollision { get; private set; }
    /// <summary>Acceleration along and across the direction of travel in m/s². For visuals and the camera.</summary>
    public float ForwardAcceleration { get; private set; }
    public float SideAcceleration { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false; // Applied here, once.
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.maxAngularVelocity = 30f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        MoveDirection = transform.forward;

        if (input == null) input = FindFirstObjectByType<DriveInput>();
        if (road == null) road = GetComponent<RoadGuide>();
        if (handling == null)
        {
            Debug.LogError($"{nameof(CarController)} on '{name}' has no {nameof(VehicleHandling)} assigned.", this);
            enabled = false;
        }
        else if (input == null)
        {
            Debug.LogError($"{nameof(CarController)} on '{name}' found no {nameof(DriveInput)} in the scene.", this);
        }
    }

    /// <summary>Switches to another vehicle's handling, for example after choosing a car in the garage.</summary>
    public void SetHandling(VehicleHandling newHandling)
    {
        if (newHandling != null) handling = newHandling;
    }

    /// <summary>With the engine off the car ignores input and coasts to a stop.</summary>
    public void SetEngine(bool on)
    {
        if (EngineOn == on) return;

        EngineOn = on;
        if (!on) EndDrift();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        UpdateControlLock(dt);
        UpdateInput(dt);
        UpdateGround(dt);
        if (road != null) road.Refresh(body.position);
        MeasureMotion();

        if (IsGrounded) DriveOnGround(dt);
        else FlyThroughAir(dt);

        UpdateDriftState(dt);
    }

    private void UpdateControlLock(float dt)
    {
        if (controlLockTimer <= 0f) return;

        controlLockTimer -= dt;
        if (controlLockTimer <= 0f && EngineOn) ControlRegained?.Invoke();
    }

    private void UpdateInput(float dt)
    {
        float target = HasControl && input != null ? input.Steer : 0f;
        BrakeInput = HasControl && input != null ? input.Brake : 0f;

        bool returning = Mathf.Abs(target) < Mathf.Abs(SteeringInput) || target * SteeringInput < 0f;
        float seconds = returning ? handling.steerOutTime : handling.steerInTime;
        SteeringInput = Mathf.MoveTowards(SteeringInput, target, dt / Mathf.Max(seconds, 0.001f));

        float sign = Mathf.Abs(SteeringInput) >= handling.initiationSteer ? Mathf.Sign(SteeringInput) : 0f;
        if (sign == 0f) return;

        // A flick is a quick change of sides. Steering the other way a second later is not one.
        if (sign == -heldSteerSign && Time.fixedTime - heldSteerTime < FlickWindow) lastFlickTime = Time.fixedTime;
        heldSteerSign = sign;
        heldSteerTime = Time.fixedTime;
    }

    #region Ground

    private void UpdateGround(float dt)
    {
        int contacts = 0;
        int roadContacts = 0;
        float heightSum = 0f;
        Vector3 normalSum = Vector3.zero;
        Vector3 up = transform.up.y > 0.5f ? transform.up : Vector3.up;

        for (int i = 0; i < wheelHubs.Length; i++)
        {
            Vector3 from = wheelHubs[i].position + up * WheelProbeHeight;
            float reach = WheelProbeHeight + wheelRadius + WheelDroop;
            if (!Physics.Raycast(from, -up, out RaycastHit hit, reach, groundLayers, QueryTriggerInteraction.Ignore)) continue;

            contacts++;
            if (hit.collider.gameObject.layer == roadLayer) roadContacts++;
            heightSum += hit.distance - WheelProbeHeight;
            normalSum += hit.normal;
        }

        bool touching = contacts >= 2;
        float verticalSpeed = Vector3.Dot(body.linearVelocity, groundNormal);
        IsOnRoad = touching && roadContacts * 2 >= contacts;

        if (!touching)
        {
            ungroundedTime += dt;
            fallSpeed = Mathf.Max(0f, -body.linearVelocity.y);
            groundNormal = Vector3.Slerp(groundNormal, Vector3.up, 4f * dt);
            if (IsGrounded && ungroundedTime >= AirborneGraceTime)
            {
                IsGrounded = false;
                BecameAirborne?.Invoke();
            }

            return;
        }

        groundNormal = Vector3.Slerp(groundNormal, (normalSum / contacts).normalized, 1f - Mathf.Exp(-14f * dt));

        // Critically damped spring towards the ride height, applied as velocity so it does not depend on mass.
        float compression = wheelRadius - heightSum / contacts;
        float lift = verticalSpeed + (compression * SuspensionStiffness - verticalSpeed * SuspensionDamping) * dt;
        Vector3 velocity = body.linearVelocity;
        body.linearVelocity = velocity + groundNormal * (lift - Vector3.Dot(velocity, groundNormal));

        bool wasAirborne = !IsGrounded;
        IsGrounded = true;
        ungroundedTime = 0f;
        if (wasAirborne) Landed?.Invoke(fallSpeed);
        fallSpeed = 0f;
    }

    private void FlyThroughAir(float dt)
    {
        courseRate = Mathf.MoveTowards(courseRate, 0f, 200f * dt);
        slipRate = Mathf.MoveTowards(slipRate, 0f, 400f * dt);

        body.linearVelocity += Vector3.down * (handling.gravity * dt);
        body.angularVelocity = AlignTo(Vector3.up, 3f) + Vector3.up * (courseRate * Mathf.Deg2Rad);
        ForwardAcceleration = 0f;
        SideAcceleration = 0f;
    }

    private Vector3 AlignTo(Vector3 up, float strength) => Vector3.Cross(transform.up, up) * strength;

    #endregion

    #region Driving

    private Vector3 Nose => Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized;

    // Read back from the physics result, so a deflection off an obstacle is simply the new starting point.
    private void MeasureMotion()
    {
        Vector3 planar = Vector3.ProjectOnPlane(body.linearVelocity, groundNormal);
        Speed = planar.magnitude;
        MoveDirection = Speed > 1f ? planar / Speed : Nose;
        DriftAngle = Vector3.SignedAngle(MoveDirection, Nose, groundNormal);

        // Knocked backwards: bleed off the speed instead of driving in reverse.
        if (Mathf.Abs(DriftAngle) > KnockedBackwardsAngle)
        {
            Speed = Mathf.Max(0f, Speed - 60f * Time.fixedDeltaTime);
            if (Speed < 2f)
            {
                MoveDirection = Nose;
                DriftAngle = 0f;
            }
        }
    }

    private void DriveOnGround(float dt)
    {
        float speed = UpdateSpeed(dt);
        float turnRate = UpdateCourse(speed, dt);
        UpdateSlip(speed, dt);

        Vector3 course = Quaternion.AngleAxis(turnRate * dt, groundNormal) * MoveDirection;
        Vector3 velocity = course * speed;
        velocity = HoldInsideRoad(velocity);

        float verticalSpeed = Vector3.Dot(body.linearVelocity, groundNormal);
        body.linearVelocity = velocity + groundNormal * verticalSpeed;
        body.angularVelocity = AlignTo(groundNormal, 12f) + groundNormal * ((turnRate + slipRate) * Mathf.Deg2Rad);

        Speed = velocity.magnitude;
        float smoothing = 1f - Mathf.Exp(-12f * dt);
        ForwardAcceleration = Mathf.Lerp(ForwardAcceleration, (Speed - previousSpeed) / dt, smoothing);
        SideAcceleration = Mathf.Lerp(SideAcceleration, turnRate * Mathf.Deg2Rad * Speed, smoothing);
        previousSpeed = Speed;
    }

    private float UpdateSpeed(float dt)
    {
        float maximum = handling.maxSpeed * (IsOnRoad ? 1f : handling.offRoadSpeed);
        if (!EngineOn) return Mathf.MoveTowards(Speed, 0f, CoastWithoutEngine * dt);

        float target = maximum * (1f - handling.driftSpeedLoss * DriftIntensity);
        if (BrakeInput > 0f)
        {
            float brakingTarget = Mathf.Lerp(target, handling.minimumBrakingSpeed, BrakeInput);
            if (Speed > brakingTarget)
                return Mathf.MoveTowards(Speed, brakingTarget, handling.brakeDeceleration * BrakeInput * dt);
        }

        if (Speed > target) return Mathf.MoveTowards(Speed, target, handling.coastDeceleration * dt);

        float ratio = Speed / handling.maxSpeed;
        float pull = handling.acceleration * (1f - 0.8f * ratio * ratio);
        return Mathf.MoveTowards(Speed, target, pull * dt);
    }

    /// <returns>Turn rate of the path in degrees per second.</returns>
    private float UpdateCourse(float speed, float dt)
    {
        float gripTurn = SteeringInput * handling.TurnRateAt(speed);
        float driftTurn = gripTurn * handling.steerShareInDrift
                          + Mathf.Clamp(DriftAngle / handling.maximumDriftAngle, -1.2f, 1.2f) * handling.driftTurnRate
                          * Mathf.Clamp01(speed / handling.minimumDriftSpeed);
        float wanted = Mathf.Lerp(gripTurn, driftTurn, driftBlend);

        if (road != null && road.IsValid) wanted = ApplyRoadAssist(wanted, speed);

        courseRate = Mathf.Lerp(courseRate, wanted, 1f - Mathf.Exp(-dt / handling.gripResponse));
        return courseRate;
    }

    private float ApplyRoadAssist(float wanted, float speed)
    {
        if (!road.TryGetAhead(3f + speed * 0.2f, out RoadSample ahead)) return wanted;

        float angleToRoad = Vector3.SignedAngle(MoveDirection, ahead.Forward, Vector3.up);
        float steer = Mathf.Abs(SteeringInput);

        // Hands off: drift gently back in line with the road. Never enough to take a corner alone.
        float handsOff = (1f - steer) * (1f - steer);
        wanted += Mathf.Clamp(angleToRoad * 1.6f, -1f * handling.straightenAssist, handling.straightenAssist) * handsOff;

        // Steering the way the road bends: nudge the arc towards the arc of the road.
        float roadRate = ahead.Curvature * speed;
        if (steer > 0.2f && roadRate * SteeringInput > 0f && Mathf.Abs(angleToRoad) < 50f)
            wanted = Mathf.Lerp(wanted, roadRate, handling.cornerAssist);

        // Turning away from the road's direction gets progressively harder, so nobody ends up driving backwards.
        if (wanted * angleToRoad < 0f)
            wanted *= 1f - Mathf.InverseLerp(55f, 95f, Mathf.Abs(angleToRoad));
        if (Mathf.Abs(angleToRoad) > 95f)
            wanted += Mathf.Sign(angleToRoad) * 90f;

        // Slow after an impact: swing the nose back to the road instead of pushing against the curb.
        if (Time.fixedTime - lastCollisionTime < ImpactRecoveryTime)
        {
            float slow = 1f - Mathf.InverseLerp(4f, 11f, speed);
            wanted += Mathf.Clamp(angleToRoad * 5f, -ImpactRecoveryTurnRate, ImpactRecoveryTurnRate) * slow;
        }

        // Close to the curb and still heading for it: lean away a little.
        float side = Mathf.Sign(road.Current.Lateral);
        float closeness = Mathf.InverseLerp(CurbLimit - EdgeSoftZone, CurbLimit, Mathf.Abs(road.Current.Lateral));
        if (closeness > 0f && Vector3.Dot(MoveDirection, road.Current.Right) * side > 0f)
            wanted -= side * handling.edgeAssist * closeness;

        return wanted;
    }

    private void UpdateSlip(float speed, float dt)
    {
        driftBlend = Mathf.MoveTowards(driftBlend, IsDrifting ? 1f : 0f, dt / 0.15f);

        if (Mathf.Abs(DriftAngle) > KnockedBackwardsAngle)
        {
            slipRate = Mathf.MoveTowards(slipRate, 0f, 900f * dt);
            return;
        }

        float steer = Mathf.Abs(SteeringInput);
        float driftSlip = 0f;
        if (steer > 0.05f)
        {
            float angle = Mathf.Lerp(handling.minimumDriftAngle, handling.maximumDriftAngle, steer);
            driftSlip = Mathf.Sign(SteeringInput) * angle * Mathf.Lerp(0.7f, 1f, speed / handling.maxSpeed);
        }

        float wanted = Mathf.Lerp(SteeringInput * handling.gripSlipAngle, driftSlip, driftBlend);
        wanted *= Mathf.Clamp01(speed / 4f);

        float response;
        if (wanted * DriftAngle < 0f && Mathf.Abs(wanted) > 1f) response = handling.counterSteerResponse;
        else if (Mathf.Abs(wanted) > Mathf.Abs(DriftAngle)) response = handling.driftInResponse;
        else response = handling.recoveryResponse;

        float error = Mathf.Clamp(wanted - DriftAngle, -90f, 90f);
        slipRate += (response * response * error - 2f * handling.driftStability * response * slipRate) * dt;
    }

    #endregion

    #region Drift state

    private void UpdateDriftState(float dt)
    {
        if (!IsDrifting)
        {
            DriftIntensity = 0f;
            TryStartDrift(dt);
            return;
        }

        DriftDuration += dt;
        float slip = Mathf.Abs(DriftAngle);
        float speedShare = Mathf.InverseLerp(handling.minimumDriftSpeed * 0.6f, handling.maxSpeed * 0.75f, Speed);
        DriftIntensity = Mathf.InverseLerp(handling.driftEndAngle, handling.maximumDriftAngle, slip) * speedShare;

        int side = DriftAngle >= 0f ? 1 : -1;
        if (side != DriftDirection && slip > handling.driftEndAngle)
        {
            DriftDirection = side;
            DriftDirectionChanged?.Invoke();
        }

        bool settled = slip < handling.driftEndAngle && Mathf.Abs(SteeringInput) < handling.initiationSteer * 0.5f;
        driftEndTimer = settled ? driftEndTimer + dt : 0f;

        bool tooSlow = Speed < handling.minimumDriftSpeed * 0.7f;
        if (driftEndTimer > 0.06f || tooSlow || ungroundedTime > 0.3f || !EngineOn) EndDrift();
    }

    private void TryStartDrift(float dt)
    {
        bool possible = HasControl && IsGrounded && Speed >= handling.minimumDriftSpeed
                        && Mathf.Abs(SteeringInput) >= handling.initiationSteer;
        initiationTimer = possible ? initiationTimer + dt : 0f;
        if (!possible) return;

        // Flicking from one side to the other, or steering on the brakes, breaks traction right away.
        bool flicked = Time.fixedTime - lastFlickTime < FlickWindow;
        float needed = flicked || BrakeInput > 0.5f ? FlickInitiationTime : handling.initiationTime;
        if (initiationTimer < needed) return;

        IsDrifting = true;
        DriftDirection = SteeringInput > 0f ? 1 : -1;
        DriftDuration = 0f;
        driftEndTimer = 0f;
        initiationTimer = 0f;
        DriftStarted?.Invoke();
    }

    private void EndDrift()
    {
        if (!IsDrifting) return;

        IsDrifting = false;
        DriftDirection = 0;
        DriftIntensity = 0f;
        DriftEnded?.Invoke(DriftDuration);
    }

    #endregion

    #region Curb and collisions

    private float CurbLimit => Mathf.Max(1f, road.HalfWidth - halfWidth);

    // The road colliders have no edges, so the curb is derived from the centre line. It works the same on every chunk.
    private Vector3 HoldInsideRoad(Vector3 velocity)
    {
        if (road == null || !road.IsValid || !IsOnRoad) return velocity;

        RoadSample sample = road.Current;
        float side = Mathf.Sign(sample.Lateral);
        float overshoot = Mathf.Abs(sample.Lateral) - CurbLimit;
        if (overshoot <= 0f) return velocity;

        Vector3 outward = sample.Right * side;
        float impact = Vector3.Dot(velocity, outward);

        if (impact > 0f)
        {
            velocity -= outward * (impact * (1f + handling.bounce));
            velocity *= 1f - Mathf.Clamp(impact * 0.02f, 0f, 0.35f);
            ReportCollision(sample.Center + outward * road.HalfWidth, -outward, impact, null);
        }

        // Ease back over the curb with speed instead of moving the body, which would break interpolation.
        float inward = -Vector3.Dot(velocity, outward);
        float neededInward = Mathf.Min(overshoot * 8f, 4f);
        if (inward < neededInward) velocity -= outward * (neededInward - inward);
        return velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer == roadLayer) return;

        ContactPoint contact = collision.GetContact(0);
        if (contact.normal.y > 0.7f) return; // Ground, not an obstacle.

        ReportCollision(contact.point, contact.normal, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal)), collision.collider);
    }

    private void ReportCollision(Vector3 point, Vector3 normal, float impactSpeed, Collider obstacle)
    {
        float severity = impactSpeed / handling.crashImpactSpeed;
        bool crash = severity >= 1f;
        if (impactSpeed < 1f || (!crash && Time.fixedTime - lastCollisionTime < CollisionReportInterval)) return;

        lastCollisionTime = Time.fixedTime;
        LastCollision = new VehicleCollision(point, normal, impactSpeed, severity, obstacle);

        if (crash && EngineOn)
        {
            EndDrift();
            bool hadControl = HasControl;
            controlLockTimer = handling.crashControlLoss;
            if (hadControl && !HasControl) ControlLost?.Invoke();
        }

        Collided?.Invoke(LastCollision);
    }

    #endregion
}
