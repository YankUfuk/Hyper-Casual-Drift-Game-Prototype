using System.Collections.Generic;
using UnityEngine;

public class MapPoolManager : MonoBehaviour
{
    [Tooltip("Chunk prefab assets. Do not use scene objects: Dreamteck's BoxColliderGenerator leaks extra road " +
             "colliders into them every time the scene is serialized, and every clone inherits those.")]
    [SerializeField] private TrackChunk[] chunkPrefabs;
    [Tooltip("Optional prefab for the very first chunk, so every run opens on an easy stretch.")]
    [SerializeField] private TrackChunk openingChunk;
    [Tooltip("The generator never uses more than its Max Active Chunks, so anything above that only costs memory and load time.")]
    [SerializeField] private int poolSize = 10;

    private readonly List<TrackChunk> pooled = new List<TrackChunk>();

    private void Awake()
    {
        // Prewarm pool with random chunks
        for (int i = 0; i < poolSize; i++)
        {
            bool isOpening = i == 0 && openingChunk != null;
            var prefab = isOpening ? openingChunk : chunkPrefabs[Random.Range(0, chunkPrefabs.Length)];
            var inst = Instantiate(prefab, Vector3.zero, Quaternion.identity, transform);
            inst.gameObject.SetActive(false);
            pooled.Add(inst);
        }
    }

    public TrackChunk GetPooledChunk()
    {
        // Prefer an inactive one
        for (int i = 0; i < pooled.Count; i++)
        {
            if (!pooled[i].gameObject.activeInHierarchy)
            {
                return pooled[i];
            }
        }

        // If all are used, expand (optional but handy)
        var prefab = chunkPrefabs[Random.Range(0, chunkPrefabs.Length)];
        var extra = Instantiate(prefab, Vector3.zero, Quaternion.identity, transform);
        extra.gameObject.SetActive(false);
        pooled.Add(extra);
        return extra;
    }
}
