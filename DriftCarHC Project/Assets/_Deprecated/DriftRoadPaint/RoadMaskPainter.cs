using UnityEngine;

public class RoadMaskPainter : MonoBehaviour
{
    [Header("Mask Target")]
    public RenderTexture paintMask;  
    public Material roadMaterial;    
    [Tooltip("Shader Graph properties")]
    public string maskPropertyName = "_PaintMask";
    public string offsetScaleProperty = "_MaskOffsetScale";

    [Header("World Mapping (XZ bounds that cover your drivable area)")]
    public Vector2 worldMinXZ = new Vector2(-200, -200);
    public Vector2 worldMaxXZ = new Vector2( 200,  200);

    [Header("Brush")]
    public Texture2D brushTex;        
    public Material brushMat;         
    public float brushRadiusMeters = 1.2f;
    public float brushStrength = 1.0f;
    public float brushRandomRotation = 0.4f; 

    [Header("Decay (optional)")]
    public Material decayMat;        
    public float decayPerSecond = 0.08f;
    public bool runDecay = true;

    Vector2 _scale, _offset;

    void Awake()
    {
        Vector2 size = worldMaxXZ - worldMinXZ;
        _scale = new Vector2(1f / Mathf.Max(0.0001f, size.x), 1f / Mathf.Max(0.0001f, size.y));
        _offset = new Vector2(-worldMinXZ.x * _scale.x, -worldMinXZ.y * _scale.y);

        if (roadMaterial)
        {
            roadMaterial.SetTexture(maskPropertyName, paintMask);
            roadMaterial.SetVector(offsetScaleProperty, new Vector4(_offset.x, _offset.y, _scale.x, _scale.y));
        }

        if (paintMask)
        {
            var active = RenderTexture.active;
            RenderTexture.active = paintMask;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = active;
        }

        if (brushMat && brushTex) brushMat.SetTexture("_BrushTex", brushTex);
        if (decayMat) decayMat.SetFloat("_Decay", decayPerSecond);
    }

    void Update()
    {
        if (runDecay && decayMat && paintMask)
        {
            decayMat.SetFloat("_Delta", Time.deltaTime);
            Graphics.Blit(paintMask, paintMask, decayMat);
        }
    }

    public void StampAtWorld(Vector3 worldPos, float rotationRad = 0f, float radiusMeters = -1f, float strength = -1f)
    {
        if (!paintMask || !brushMat) return;

        // world -> UV
        Vector2 uv = new Vector2(
            (worldPos.x - worldMinXZ.x) * _scale.x,
            (worldPos.z - worldMinXZ.y) * _scale.y
        );

        float rMeters = (radiusMeters > 0f) ? radiusMeters : brushRadiusMeters;
        float uvRadius = rMeters * Mathf.Max(_scale.x, _scale.y);
        float s = (strength > 0f) ? strength : brushStrength;

        brushMat.SetVector("_Center", new Vector4(uv.x, uv.y, 0, 0));
        brushMat.SetFloat("_Radius", uvRadius);
        brushMat.SetFloat("_Strength", s);
        float rot = rotationRad + Random.Range(-brushRandomRotation, brushRandomRotation);
        brushMat.SetFloat("_Rotation", rot);

        Graphics.Blit(paintMask, paintMask, brushMat);
    }

    public void SetBoundsFromRenderer(Renderer r)
    {
        var b = r.bounds;
        worldMinXZ = new Vector2(b.min.x, b.min.z);
        worldMaxXZ = new Vector2(b.max.x, b.max.z);
    }
}
