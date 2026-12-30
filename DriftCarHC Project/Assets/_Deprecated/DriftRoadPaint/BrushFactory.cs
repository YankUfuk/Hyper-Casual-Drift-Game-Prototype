using UnityEngine;

public static class BrushFactory
{
    public static Texture2D MakeSoftBrush(int size = 256, float hardness = 0.25f)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];

        float cx = (size - 1) * 0.5f, cy = (size - 1) * 0.5f;
        float r = Mathf.Min(cx, cy), hard = Mathf.Clamp01(hardness);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - cx) / r, dy = (y - cy) / r;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01((1f - d) / Mathf.Max(0.0001f, 1f - hard));
            a = a * a * (3f - 2f * a); 
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }
}