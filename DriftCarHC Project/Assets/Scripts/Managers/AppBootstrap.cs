using UnityEngine;

/// <summary>
/// Application-wide runtime settings, applied once before the first scene loads.
/// </summary>
public static class AppBootstrap
{
    // Android falls back to 30 fps when this is not set, and vSync settings are ignored there.
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Application.targetFrameRate = TargetFrameRate;
    }
}
