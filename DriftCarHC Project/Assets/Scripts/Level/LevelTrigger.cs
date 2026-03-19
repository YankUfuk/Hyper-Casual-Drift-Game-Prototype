using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LevelTrigger : MonoBehaviour
{
    [HideInInspector] public ProceduralLevelGenerator levelGenerator;
    [HideInInspector] public TrackChunk ownerChunk;

    private bool fired;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnEnable()  { fired = false; }
    private void OnDisable() { fired = false; }

    public void Rearm() { fired = false; }

    private void OnTriggerEnter(Collider other)
    {
        if (fired) return;
        if (!other.transform.root.CompareTag("Player")) return;

        // Ask the generator; it will ignore us unless we're the TAIL
        if (levelGenerator != null && ownerChunk != null)
        {
            bool accepted = levelGenerator.TrySpawnFromTail(ownerChunk);
            if (accepted) fired = true;  // only consume if we actually spawned
        }
    }
}