using UnityEngine;

/// <summary>Everything other systems need to react to an impact: damage, shields, effects, sound, haptics, score.</summary>
public readonly struct VehicleCollision
{
    public readonly Vector3 Point;
    /// <summary>Points away from the obstacle, towards the car.</summary>
    public readonly Vector3 Normal;
    /// <summary>Speed straight into the obstacle in m/s. Sliding along it does not count.</summary>
    public readonly float ImpactSpeed;
    /// <summary>0 is a touch, 1 or more is a crash.</summary>
    public readonly float Severity;
    /// <summary>What was hit, or null for the curb at the edge of the road.</summary>
    public readonly Collider Obstacle;

    public bool IsCrash => Severity >= 1f;
    public bool IsRoadEdge => Obstacle == null;

    public VehicleCollision(Vector3 point, Vector3 normal, float impactSpeed, float severity, Collider obstacle)
    {
        Point = point;
        Normal = normal;
        ImpactSpeed = impactSpeed;
        Severity = severity;
        Obstacle = obstacle;
    }
}
