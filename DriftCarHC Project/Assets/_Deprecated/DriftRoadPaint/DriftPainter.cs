using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DriftPainter : MonoBehaviour
{
    public RoadMaskPainter painter;
    public Transform[] wheelPoints;
    public float minSpeed = 8f;
    public float minDriftAngle = 15f;  
    public float stampInterval = 0.06f;

    Rigidbody _rb;
    float _t;

    void Awake() => _rb = GetComponent<Rigidbody>();

    bool IsDrifting()
    {
        Vector3 v = _rb.linearVelocity; v.y = 0;
        if (v.sqrMagnitude < minSpeed * minSpeed) return false;
        float angle = Vector3.Angle(transform.forward, v.normalized);
        return angle >= minDriftAngle;
    }

    void Update()
    {
        _t += Time.deltaTime;
        if (_t < stampInterval) return;
        if (!IsDrifting()) return;
        _t = 0f;

        foreach (var w in wheelPoints)
        {
            if (!w) continue;

            // Raycast down so stamps sit on the road
            Vector3 p = w.position;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 2f))
                p = hit.point;

            painter.StampAtWorld(p);
        }
    }
}