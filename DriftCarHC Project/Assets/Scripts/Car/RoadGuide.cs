using UnityEngine;

/// <summary>
/// Tells the car, its camera and its driving assistance where the road is: how far the car is from the centre line, which
/// way the road runs and what comes next. Reads the existing chunks and never moves the car itself.
/// </summary>
public class RoadGuide : MonoBehaviour
{
    [Tooltip("Farther from the centre line than this and the car is no longer considered to be on this road.")]
    [SerializeField] private float maxDistanceFromRoad = 20f;
    [SerializeField] private float maxHeightDifference = 8f;

    private ProceduralLevelGenerator generator;
    private bool searchedForGenerator;
    private TrackChunk chunk;
    private float position = -1f;

    public bool IsValid { get; private set; }
    public RoadSample Current { get; private set; }
    /// <summary>Distance from the centre line to the curb, in meters.</summary>
    public float HalfWidth => chunk != null ? chunk.DrivableHalfWidth : 0f;

    public void Refresh(Vector3 worldPosition)
    {
        IsValid = false;

        if (chunk == null || !chunk.isActiveAndEnabled)
        {
            chunk = FindChunk(worldPosition);
            position = -1f;
        }

        if (chunk == null) return;

        Locate(worldPosition);
        FollowChunkLinks(worldPosition);

        RoadSample sample = chunk.Path.Sample(chunk.transform, position);
        Vector3 offset = worldPosition - sample.Center;
        sample.Lateral = Vector3.Dot(offset, sample.Right);

        if (Mathf.Abs(sample.Lateral) > maxDistanceFromRoad || Mathf.Abs(offset.y) > maxHeightDifference)
        {
            chunk = null; // Teleported or lost: search again on the next refresh.
            return;
        }

        Current = sample;
        IsValid = true;
    }

    /// <summary>Centre line some meters ahead of the car, across chunk borders. Clamps to the end of the known road.</summary>
    public bool TryGetAhead(float distance, out RoadSample sample)
    {
        sample = default;
        if (!IsValid || chunk == null) return false;

        TrackChunk at = chunk;
        float target = Current.Distance + distance;
        while (target > at.Path.Length && at.Next != null && at.Next.isActiveAndEnabled)
        {
            target -= at.Path.Length;
            at = at.Next;
        }

        sample = at.Path.Sample(at.transform, at.Path.ToPosition(target));
        return true;
    }

    private void Locate(Vector3 worldPosition)
    {
        position = chunk.Path.Locate(chunk.transform.InverseTransformPoint(worldPosition), position);
    }

    private void FollowChunkLinks(Vector3 worldPosition)
    {
        TrackChunk neighbour = null;
        if (position >= chunk.Path.SegmentCount - 0.001f) neighbour = chunk.Next;
        else if (position <= 0.001f) neighbour = chunk.Previous;

        if (neighbour == null || !neighbour.isActiveAndEnabled) return;

        // Only cross over once the car is really past the seam, otherwise it would flip between both chunks.
        float neighbourPosition = neighbour.Path.Locate(neighbour.transform.InverseTransformPoint(worldPosition), -1f);
        if (neighbourPosition <= 0.001f || neighbourPosition >= neighbour.Path.SegmentCount - 0.001f) return;

        chunk = neighbour;
        position = neighbourPosition;
    }

    private TrackChunk FindChunk(Vector3 worldPosition)
    {
        if (!searchedForGenerator)
        {
            generator = FindFirstObjectByType<ProceduralLevelGenerator>();
            searchedForGenerator = true;
        }

        return generator != null ? generator.FindClosestChunk(worldPosition) : null;
    }
}
