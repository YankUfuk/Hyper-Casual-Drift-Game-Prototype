using Dreamteck.Splines;
using UnityEngine;

public class TrackChunk : MonoBehaviour
{
    [Header("Sockets")]
    public Transform StartSocket;
    public Transform EndSocket;
    public LevelTrigger endTrigger;

    [Header("Roadblock (optional)")]
    [Tooltip("Disabled child object with a solid collider. Will be enabled only AFTER the player passes this chunk.")]
    public GameObject backBlocker;                // keep disabled in prefab
    [Tooltip("If set, blocker will be placed here; otherwise EndSocket is used.")]
    public Transform BackBlockerSocket;

    [Header("Driving")]
    [Tooltip("Distance from the centre line to the curb in meters. The asphalt is drawn 7 m wide on each side.")]
    [SerializeField] private float drivableHalfWidth = 7f;

    private RoadPath path;

    public float DrivableHalfWidth => drivableHalfWidth;

    /// <summary>Neighbours on the current road, maintained by the level generator.</summary>
    public TrackChunk Next { get; private set; }
    public TrackChunk Previous { get; private set; }

    /// <summary>Road centre line, built on first use while the chunk is active.</summary>
    public RoadPath Path => path ??= RoadPath.Build(transform, GetComponentInChildren<SplineComputer>(true));

    public void LinkAfter(TrackChunk previous)
    {
        Previous = previous;
        if (previous != null) previous.Next = this;
    }

    public void Unlink()
    {
        if (Previous != null && Previous.Next == this) Previous.Next = null;
        if (Next != null && Next.Previous == this) Next.Previous = null;
        Next = null;
        Previous = null;
    }

    void Awake()
    {
        AutoWireBackBlocker();
        // Ensure off at runtime start
        DeactivateBackBlocker();
    }

    private void OnValidate()
    {
        if (endTrigger == null) endTrigger = GetComponentInChildren<LevelTrigger>(true);
        if (endTrigger) endTrigger.ownerChunk = this;

        AutoWireBackBlocker();
        // Keep it off in edit-time previews too
        if (Application.isPlaying == false) DeactivateBackBlocker();
    }

    private void AutoWireBackBlocker()
    {
        if (backBlocker == null)
        {
            // 1) Try child named "BackBlocker"
            var t = transform.Find("BackBlocker");
            if (t != null) backBlocker = t.gameObject;
            else
            {
                // 2) Try any child tagged "BackBlocker"
                var tagged = GetComponentsInChildren<Transform>(true);
                foreach (var tr in tagged)
                {
                    if (tr != null && tr.CompareTag("BackBlocker"))
                    {
                        backBlocker = tr.gameObject;
                        break;
                    }
                }
            }
        }
    }

    // ---- Blocker helpers ----
    public void ActivateBackBlocker(float insetMeters)
    {
        if (backBlocker == null) return;
        var socket = BackBlockerSocket != null ? BackBlockerSocket : EndSocket;
        if (socket == null) return;

        Vector3 pos = socket.position - socket.forward * Mathf.Max(0f, insetMeters);
        Quaternion rot = Quaternion.LookRotation(-socket.forward, socket.up); // face back
        backBlocker.transform.SetPositionAndRotation(pos, rot);
        backBlocker.SetActive(true);
    }

    public void DeactivateBackBlocker()
    {
        if (backBlocker != null && backBlocker.activeSelf) backBlocker.SetActive(false);
    }
}
