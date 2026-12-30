using Dreamteck.Splines;
using UnityEngine;

/// <summary>A point on the road centre line, in world space.</summary>
public struct RoadSample
{
    public Vector3 Center;
    public Vector3 Forward;
    public Vector3 Right;
    /// <summary>Signed distance from the centre line in meters, positive to the right.</summary>
    public float Lateral;
    /// <summary>Distance from the start of the chunk in meters.</summary>
    public float Distance;
    /// <summary>Signed bend in degrees per meter, positive to the right.</summary>
    public float Curvature;
}

/// <summary>
/// Evenly spaced, lightly smoothed copy of a chunk's road centre line. It is stored in the chunk's local space, so it is
/// built once and stays valid however often the pooled chunk is moved. Queries do not allocate or touch the spline.
/// </summary>
public sealed class RoadPath
{
    private const float Spacing = 2f;
    private const int SmoothingPasses = 3;
    private const int LocalSearchRange = 8;

    private readonly Vector3[] points;
    private readonly Vector3[] directions;
    private readonly float[] curvatures;
    private readonly float step;

    public float Length { get; }

    private RoadPath(Vector3[] points, Vector3[] directions, float[] curvatures, float step)
    {
        this.points = points;
        this.directions = directions;
        this.curvatures = curvatures;
        this.step = step;
        Length = step * (points.Length - 1);
    }

    public static RoadPath Build(Transform root, SplineComputer spline)
    {
        float length = spline.CalculateLength();
        int segments = Mathf.Max(4, Mathf.RoundToInt(length / Spacing));

        Vector3[] points = ResampleEvenly(root, spline, segments);
        for (int pass = 0; pass < SmoothingPasses; pass++) Smooth(points);

        var directions = new Vector3[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 delta = points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)];
            directions[i] = delta.normalized;
        }

        float step = length / segments;
        var curvatures = new float[points.Length];
        for (int i = 1; i < points.Length - 1; i++)
            curvatures[i] = Vector3.SignedAngle(directions[i - 1], directions[i + 1], Vector3.up) / (2f * step);
        for (int i = 1; i < points.Length - 1; i++)
            curvatures[i] = (curvatures[i - 1] + 2f * curvatures[i] + curvatures[i + 1]) * 0.25f;

        return new RoadPath(points, directions, curvatures, step);
    }

    /// <summary>Finds the closest point on the road. Pass a hint below zero to search the whole path.</summary>
    /// <returns>Position along the path in segments; 0 is the start and <see cref="SegmentCount"/> the end.</returns>
    public float Locate(Vector3 localPosition, float hint)
    {
        int from = 0;
        int to = points.Length - 2;
        if (hint >= 0f)
        {
            from = Mathf.Max(0, (int)hint - LocalSearchRange);
            to = Mathf.Min(to, (int)hint + LocalSearchRange);
        }

        float bestDistance = float.MaxValue;
        float best = 0f;
        for (int i = from; i <= to; i++)
        {
            Vector3 a = points[i];
            Vector3 ab = points[i + 1] - a;
            float t = Mathf.Clamp01(Vector3.Dot(localPosition - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            float distance = (a + ab * t - localPosition).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = i + t;
        }

        return best;
    }

    public int SegmentCount => points.Length - 1;

    public float ToDistance(float position) => position * step;

    public float ToPosition(float distance) => distance / step;

    public RoadSample Sample(Transform root, float position)
    {
        position = Mathf.Clamp(position, 0f, SegmentCount);
        int i = Mathf.Min((int)position, points.Length - 2);
        float t = position - i;

        Vector3 forward = root.TransformDirection(Vector3.Slerp(directions[i], directions[i + 1], t)).normalized;
        return new RoadSample
        {
            Center = root.TransformPoint(Vector3.Lerp(points[i], points[i + 1], t)),
            Forward = forward,
            Right = Vector3.Cross(Vector3.up, forward).normalized,
            Distance = ToDistance(position),
            Curvature = Mathf.Lerp(curvatures[i], curvatures[i + 1], t)
        };
    }

    private static Vector3[] ResampleEvenly(Transform root, SplineComputer spline, int segments)
    {
        int fineCount = segments * 6 + 1;
        var fine = new Vector3[fineCount];
        var travelled = new float[fineCount];
        var sample = new SplineSample();
        for (int i = 0; i < fineCount; i++)
        {
            spline.Evaluate((double)i / (fineCount - 1), ref sample);
            fine[i] = root.InverseTransformPoint(sample.position);
            if (i > 0) travelled[i] = travelled[i - 1] + Vector3.Distance(fine[i - 1], fine[i]);
        }

        var result = new Vector3[segments + 1];
        int cursor = 0;
        for (int i = 0; i <= segments; i++)
        {
            float target = travelled[fineCount - 1] * i / segments;
            while (cursor < fineCount - 2 && travelled[cursor + 1] < target) cursor++;
            float span = Mathf.Max(travelled[cursor + 1] - travelled[cursor], 1e-6f);
            result[i] = Vector3.Lerp(fine[cursor], fine[cursor + 1], (target - travelled[cursor]) / span);
        }

        return result;
    }

    // The ends stay fixed so neighbouring chunks still meet exactly.
    private static void Smooth(Vector3[] points)
    {
        Vector3 previous = points[0];
        for (int i = 1; i < points.Length - 1; i++)
        {
            Vector3 current = points[i];
            points[i] = (previous + 2f * current + points[i + 1]) * 0.25f;
            previous = current;
        }
    }
}
