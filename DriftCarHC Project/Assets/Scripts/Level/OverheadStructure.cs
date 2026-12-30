using UnityEngine;

/// <summary>
/// For bridges and other structures above the road: while they would cover the car or the road right in front of it, only
/// their shadow stays visible. Collects the renderers of its children and works on pooled, moving chunks.
/// </summary>
public class OverheadStructure : MonoBehaviour
{
    [Tooltip("How far ahead of the car the road must stay visible, in meters.")]
    [SerializeField] private float clearRoadAhead = 18f;
    [Tooltip("Seconds between checks.")]
    [SerializeField] private float checkInterval = 0.08f;

    private Renderer[] renderers;
    private Bounds bounds;
    private CarController car;
    private Transform view;
    private float nextCheck;
    private bool hidden;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    // The chunk is placed before it is enabled, so the bounds are valid from here on.
    private void OnEnable()
    {
        SetHidden(false);
        nextCheck = 0f;

        bool first = true;
        foreach (Renderer part in renderers)
        {
            if (part.GetComponentInParent<MoveAndRespawn>() != null) continue; // Trains travel far beyond the structure.

            if (first) bounds = part.bounds;
            else bounds.Encapsulate(part.bounds);
            first = false;
        }
    }

    private void LateUpdate()
    {
        if (Time.time < nextCheck) return;

        nextCheck = Time.time + checkInterval;
        if (car == null) car = FindFirstObjectByType<CarController>();
        if (view == null && Camera.main != null) view = Camera.main.transform;
        if (car == null || view == null) return;

        Vector3 position = car.transform.position;
        bool covers = Covers(position)
                      || Covers(position + car.MoveDirection * (clearRoadAhead * 0.5f))
                      || Covers(position + car.MoveDirection * clearRoadAhead);
        if (covers != hidden) SetHidden(covers);
    }

    private bool Covers(Vector3 point)
    {
        Vector3 toPoint = point - view.position;
        return bounds.IntersectRay(new Ray(view.position, toPoint), out float distance) && distance < toPoint.magnitude - 1f;
    }

    private void SetHidden(bool hide)
    {
        hidden = hide;
        var mode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        foreach (Renderer part in renderers)
            part.shadowCastingMode = mode;
    }
}
