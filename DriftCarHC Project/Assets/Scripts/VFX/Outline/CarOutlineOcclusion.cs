using System.Collections.Generic;
using UnityEngine;

public class CarOutlineOcclusion : MonoBehaviour
{
    [Header("What to control")]
    [Tooltip("The SAME material you use in the URP Render Objects override (OutlineShaderGraph).")]
    public Material outlineMaterial;

    [Header("Thickness values")]
    public float visibleThickness = 0f;
    public float occludedThickness = 0.1f;

    [Header("Occlusion test")]
    [Tooltip("Layers that can block the view between camera and car.")]
    public LayerMask occluderLayers = ~0;
    [Range(0f, 1f)]
    [Tooltip("Consider the car occluded if this fraction of sample rays is blocked.")]
    public float coveredFractionToTrigger = 0.5f;
    [Tooltip("Shorten rays slightly so they don’t hit the car surface.")]
    public float raycastPadding = 0.03f;
    public bool debugRays = false;

    static readonly int OutlineThicknessID = Shader.PropertyToID("_OutlineThickness");
    Camera cam;
    Transform carRoot;
    // Meshes only: smoke and tire marks stretch far behind the car and would distort the visibility test.
    MeshRenderer[] renderers;
    bool lastOccluded = false;

    // 15 rays per check: a few checks per second are enough, and the buffers are reused.
    const float CheckInterval = 0.1f;
    float nextCheckTime;
    readonly Plane[] frustumPlanes = new Plane[6];
    readonly List<Vector3> samplePoints = new List<Vector3>(15);

    void Awake()
    {
        cam = Camera.main;
        carRoot = transform.root;
        renderers = GetComponentsInChildren<MeshRenderer>(true);

        if (outlineMaterial == null)
            Debug.LogWarning($"{nameof(CarOutlineOcclusion)}: Assign your OutlineShaderGraph material (same one used by the URP feature).");

        ApplyThickness(visibleThickness, force:true);
    }

    void LateUpdate()
    {
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + CheckInterval;

        if (!cam) { cam = Camera.main; if (!cam) return; }

        Bounds b = CalculateBounds();
        if (b.size == Vector3.zero) return;

        if (!IsInFrustum(cam, b))
        {
            if (lastOccluded) { lastOccluded = false; ApplyThickness(visibleThickness); }
            return;
        }

        bool occluded = IsOccluded(cam, b);

        if (occluded != lastOccluded)
        {
            lastOccluded = occluded;
            ApplyThickness(occluded ? occludedThickness : visibleThickness);
        }
    }
    
    void ApplyThickness(float value, bool force = false)
    {
        if (outlineMaterial != null)
            outlineMaterial.SetFloat(OutlineThicknessID, value);
        
        var block = new MaterialPropertyBlock();
        block.SetFloat(OutlineThicknessID, value);
        foreach (var r in renderers)
            if (r) r.SetPropertyBlock(block);
    }

    Bounds CalculateBounds()
    {
        Bounds? merged = null;
        foreach (var r in renderers)
        {
            if (!r) continue;
            merged = merged == null ? r.bounds : Encaps(merged.Value, r.bounds);
        }
        return merged ?? new Bounds(transform.position, Vector3.zero);

        static Bounds Encaps(Bounds a, Bounds b) { a.Encapsulate(b); return a; }
    }

    bool IsInFrustum(Camera c, Bounds b)
    {
        GeometryUtility.CalculateFrustumPlanes(c, frustumPlanes);
        return GeometryUtility.TestPlanesAABB(frustumPlanes, b);
    }

    bool IsOccluded(Camera c, Bounds b)
    {
        List<Vector3> pts = SamplePoints(b);
        int blocked = 0;
        Vector3 origin = c.transform.position;

        foreach (var p in pts)
        {
            Vector3 dir = p - origin;
            float dist = dir.magnitude - Mathf.Max(0f, raycastPadding);
            if (dist <= 0.0001f) continue;
            dir /= (dir.magnitude + 1e-6f);

            if (debugRays) Debug.DrawRay(origin, dir * dist, Color.magenta, 0f, false);

            if (Physics.Raycast(origin, dir, out RaycastHit hit, dist, occluderLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.root != carRoot)
                    blocked++;
            }
        }

        float frac = (float)blocked / Mathf.Max(1, pts.Count);
        return frac >= coveredFractionToTrigger;
    }

    List<Vector3> SamplePoints(Bounds b)
    {
        List<Vector3> pts = samplePoints;
        pts.Clear();
        Vector3 c = b.center;
        Vector3 e = b.extents;

        // Center + 6 axis midpoints
        pts.Add(c);
        pts.Add(c + new Vector3( e.x, 0, 0));
        pts.Add(c + new Vector3(-e.x, 0, 0));
        pts.Add(c + new Vector3(0,  e.y, 0));
        pts.Add(c + new Vector3(0, -e.y, 0));
        pts.Add(c + new Vector3(0, 0,  e.z));
        pts.Add(c + new Vector3(0, 0, -e.z));

        // 8 corners
        for (int xi=-1; xi<=1; xi+=2)
        for (int yi=-1; yi<=1; yi+=2)
        for (int zi=-1; zi<=1; zi+=2)
            pts.Add(c + Vector3.Scale(e, new Vector3(xi, yi, zi)));

        return pts;
    }
}
