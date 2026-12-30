using System.Collections.Generic;
using UnityEngine;

public class ProceduralLevelGenerator : MonoBehaviour
{
    [Header("Pool & Start")]
    [SerializeField] private MapPoolManager mapPool;
    [SerializeField] private TrackChunk startingChunk;
    [SerializeField] private int initialChunks = 4;

    [Header("Runtime Limits")]
    [SerializeField] private int maxActiveChunks = 10;

    [Header("Roadblock")]
    [Tooltip("How far the blocker sits inside the previous chunk from the seam (meters).")]
    [SerializeField] private float backBlockerInset = 0.25f;

    [Tooltip("Place a simple fallback blocker when a chunk has no child backBlocker.")]
    [SerializeField] private bool useGlobalBlockerFallback = false;           
    [SerializeField] private GameObject blockerPrefab;                         
    [SerializeField] private int maxLiveGlobalBlockers = 2;                    
    [SerializeField] private bool debugBlockers = false;

    private readonly Queue<TrackChunk> active = new Queue<TrackChunk>();
    private TrackChunk tail;   

    private readonly Queue<GameObject> globalPool = new Queue<GameObject>();
    private readonly List<GameObject> activeGlobals = new List<GameObject>();

    private void Start()
    {
        if (startingChunk == null)
        {
            startingChunk = mapPool.GetPooledChunk();
            startingChunk.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            startingChunk.gameObject.SetActive(true);
        }

        startingChunk.DeactivateBackBlocker();

        RegisterAsTail(startingChunk, placeBlockOnPrev:false);

        for (int i = 0; i < Mathf.Max(0, initialChunks - 1); i++)
            SpawnNextAtTail(placeBlockOnPrev:false);
    }

    public bool TrySpawnFromTail(TrackChunk requester)
    {
        if (requester != tail) return false;
        SpawnNextAtTail(placeBlockOnPrev:true);
        return true;
    }

    /// <summary>The active chunk whose road runs closest to a position, or null when there is none.</summary>
    public TrackChunk FindClosestChunk(Vector3 worldPosition)
    {
        TrackChunk closest = null;
        float closestDistance = float.MaxValue;
        foreach (TrackChunk chunk in active)
        {
            if (chunk == null || !chunk.isActiveAndEnabled) continue;

            Vector3 local = chunk.transform.InverseTransformPoint(worldPosition);
            RoadSample sample = chunk.Path.Sample(chunk.transform, chunk.Path.Locate(local, -1f));
            float distance = (sample.Center - worldPosition).sqrMagnitude;
            if (distance >= closestDistance) continue;

            closestDistance = distance;
            closest = chunk;
        }

        return closest;
    }

    private void SpawnNextAtTail(bool placeBlockOnPrev)
    {
        // Choose next chunk (reuse oldest if at cap)
        TrackChunk next;
        if (active.Count >= maxActiveChunks)
        {
            next = active.Dequeue();               
            next.Unlink();
            next.DeactivateBackBlocker();          
            if (next.gameObject.activeSelf) next.gameObject.SetActive(false);
            if (next.endTrigger) next.endTrigger.Rearm();
        }
        else
        {
            next = mapPool.GetPooledChunk();      
            next.DeactivateBackBlocker();          
        }

        AlignChunkToTail(next, tail);

        if (!next.gameObject.activeSelf) next.gameObject.SetActive(true);
        RegisterAsTail(next, placeBlockOnPrev);
    }

    private void AlignChunkToTail(TrackChunk next, TrackChunk from)
    {
        Quaternion targetRot = Quaternion.LookRotation(from.EndSocket.forward, from.EndSocket.up);
        next.transform.rotation = targetRot;

        Vector3 startWorldPos = next.StartSocket.position; 
        Vector3 offset = from.EndSocket.position - startWorldPos;
        next.transform.position += offset;
    }

    private void RegisterAsTail(TrackChunk newTail, bool placeBlockOnPrev)
    {
        TrackChunk prevTail = tail;

        active.Enqueue(newTail);
        newTail.LinkAfter(prevTail);

        if (prevTail != null && prevTail.endTrigger != null)
            prevTail.endTrigger.gameObject.SetActive(false);

        tail = newTail;

        if (newTail.endTrigger != null)
        {
            newTail.endTrigger.levelGenerator = this;
            newTail.endTrigger.ownerChunk = newTail;
            newTail.endTrigger.gameObject.SetActive(true);
            newTail.endTrigger.Rearm();
        }

        if (placeBlockOnPrev && prevTail != null)
        {
            bool placed = false;

            if (prevTail.backBlocker != null)
            {
                prevTail.ActivateBackBlocker(backBlockerInset);
                placed = true;
            }
            else if (useGlobalBlockerFallback && blockerPrefab != null)
            {
                PlaceGlobalBlocker(prevTail.EndSocket, backBlockerInset);
                placed = true;
            }

            if (debugBlockers)
                Debug.Log(placed
                    ? $"[LevelGen] Blocker placed behind '{prevTail.name}'."
                    : $"[LevelGen] No blocker available behind '{prevTail.name}'.");
        }

        // Current tail must never have a blocker on
        newTail.DeactivateBackBlocker();
    }

    private void PlaceGlobalBlocker(Transform seam, float inset)
    {
        if (blockerPrefab == null) return;

        GameObject blocker = null;
        if (globalPool.Count > 0) blocker = globalPool.Dequeue();
        else blocker = Instantiate(blockerPrefab);

        blocker.transform.SetPositionAndRotation(
            seam.position - seam.forward * Mathf.Max(0f, inset),
            Quaternion.LookRotation(-seam.forward, seam.up)
        );
        blocker.SetActive(true);

        activeGlobals.Add(blocker);
        if (activeGlobals.Count > maxLiveGlobalBlockers)
        {
            var old = activeGlobals[0];
            activeGlobals.RemoveAt(0);
            if (old)
            {
                old.SetActive(false);
                globalPool.Enqueue(old);
            }
        }
    }
}
