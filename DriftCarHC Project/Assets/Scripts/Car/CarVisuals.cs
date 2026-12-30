using UnityEngine;

/// <summary>
/// Brings the car model to life: rolling and steering wheels, counter-steer, body roll, pitch, bounce and impact reactions.
/// Purely cosmetic. It only moves mesh transforms, never the Rigidbody or its collider.
/// </summary>
[DefaultExecutionOrder(50)]
public class CarVisuals : MonoBehaviour
{
    [SerializeField] private CarController car;
    [SerializeField] private Transform bodyMesh;
    [Tooltip("Wheel meshes in the order front left, front right, rear left, rear right.")]
    [SerializeField] private Transform[] wheels = new Transform[4];
    [Tooltip("Wheel radius in world units.")]
    [SerializeField] private float wheelRadius = 0.26f;

    private Vector3 bodyRestPosition;
    private Quaternion bodyRestRotation;
    private float frontSpin;
    private float rearSpin;
    private float steerAngle;
    private DampedSpring roll;
    private DampedSpring pitch;
    private DampedSpring heave;
    private DampedSpring yaw;

    private void Awake()
    {
        if (car == null) car = GetComponentInParent<CarController>();
        bodyRestPosition = bodyMesh.localPosition;
        bodyRestRotation = bodyMesh.localRotation;
    }

    private void OnEnable()
    {
        car.Landed += OnLanded;
        car.Collided += OnCollided;
        car.DriftStarted += OnDriftStarted;
    }

    private void OnDisable()
    {
        car.Landed -= OnLanded;
        car.Collided -= OnCollided;
        car.DriftStarted -= OnDriftStarted;
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (dt <= 0f) return;

        AnimateWheels(dt);
        AnimateBody(dt);
    }

    private void AnimateWheels(float dt)
    {
        VehicleHandling handling = car.Handling;

        float rolling = car.Speed * Mathf.Cos(car.DriftAngle * Mathf.Deg2Rad) / wheelRadius * Mathf.Rad2Deg;
        float braking = 1f - 0.85f * car.BrakeInput;
        frontSpin = Mathf.Repeat(frontSpin + rolling * braking * dt, 360f);
        rearSpin = Mathf.Repeat(rearSpin + rolling * braking * (1f + 0.6f * car.DriftIntensity) * dt, 360f);

        // With grip the front wheels follow the player; in a drift they point where the car travels, as a driver would.
        float gripSteer = car.SteeringInput * handling.frontWheelAngle;
        float driftSteer = -car.DriftAngle * handling.counterSteerVisual + car.SteeringInput * 8f;
        float target = Mathf.Lerp(gripSteer, driftSteer, Mathf.Clamp01(car.DriftIntensity * 3f));
        target = Mathf.Clamp(target, -42f, 42f);
        steerAngle = Mathf.Lerp(steerAngle, target, 1f - Mathf.Exp(-16f * dt));

        Quaternion front = Quaternion.Euler(0f, steerAngle, 0f) * Quaternion.Euler(frontSpin, 0f, 0f);
        Quaternion rear = Quaternion.Euler(rearSpin, 0f, 0f);
        wheels[0].localRotation = front;
        wheels[1].localRotation = front;
        wheels[2].localRotation = rear;
        wheels[3].localRotation = rear;
    }

    private void AnimateBody(float dt)
    {
        VehicleHandling handling = car.Handling;

        // Weight moves to the outside of a corner, to the rear under power and to the front under braking.
        float rollTarget = Mathf.Clamp(car.SideAcceleration / 28f, -1f, 1f) * handling.maximumRoll;
        float pitchTarget = Mathf.Clamp(-car.ForwardAcceleration / 16f, -1.4f, 1.4f) * handling.maximumPitch;
        float yawTarget = car.IsDrifting ? car.DriftAngle * handling.driftYawExaggeration : 0f;
        float heaveTarget = car.IsGrounded ? -0.02f * car.DriftIntensity : 0.06f;

        roll.Step(rollTarget, handling.bodySpring, handling.bodyDamping, dt);
        pitch.Step(pitchTarget, handling.bodySpring, handling.bodyDamping, dt);
        yaw.Step(yawTarget, handling.bodySpring, 0.8f, dt);
        heave.Step(heaveTarget, handling.bodySpring * 1.4f, handling.bodyDamping, dt);

        roll.Value = Mathf.Clamp(roll.Value, -2f * handling.maximumRoll, 2f * handling.maximumRoll);
        pitch.Value = Mathf.Clamp(pitch.Value, -2.5f * handling.maximumPitch, 2.5f * handling.maximumPitch);
        heave.Value = Mathf.Clamp(heave.Value, -0.12f, 0.2f);

        bodyMesh.localRotation = Quaternion.Euler(pitch.Value, yaw.Value, roll.Value) * bodyRestRotation;
        bodyMesh.localPosition = bodyRestPosition + Vector3.up * heave.Value;
    }

    private void OnDriftStarted()
    {
        // The weight visibly tips over as the tail lets go.
        roll.Velocity += car.DriftDirection * 25f;
    }

    private void OnLanded(float impactSpeed)
    {
        heave.Velocity -= Mathf.Min(impactSpeed * 0.18f, 1.6f);
        pitch.Velocity += Mathf.Min(impactSpeed * 4f, 40f);
    }

    private void OnCollided(VehicleCollision collision)
    {
        float strength = Mathf.Clamp01(collision.Severity);
        Vector3 local = transform.InverseTransformDirection(collision.Normal);
        roll.Velocity += local.x * strength * 90f;
        pitch.Velocity -= local.z * strength * 60f;
        heave.Velocity += strength * 0.8f;
    }
}
