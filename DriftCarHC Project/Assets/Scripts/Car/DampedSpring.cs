using UnityEngine;

/// <summary>Small spring for visual motion. Substeps keep it stable and equally bouncy at 30, 60 or 120 fps.</summary>
[System.Serializable]
public struct DampedSpring
{
    private const float MaximumStep = 1f / 120f;

    public float Value;
    public float Velocity;

    /// <param name="frequency">Response in radians per second.</param>
    /// <param name="damping">1 settles without overshoot, lower values bounce.</param>
    public float Step(float target, float frequency, float damping, float deltaTime)
    {
        while (deltaTime > 0f)
        {
            float dt = Mathf.Min(deltaTime, MaximumStep);
            deltaTime -= dt;
            Velocity += (frequency * frequency * (target - Value) - 2f * damping * frequency * Velocity) * dt;
            Value += Velocity * dt;
        }

        return Value;
    }
}
