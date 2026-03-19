using System.Collections.Generic;
using UnityEngine;

public class MapPoolManager : MonoBehaviour
{
    [SerializeField] private TrackChunk[] chunkPrefabs;
    [SerializeField] private int poolSize = 10;

    private readonly List<TrackChunk> pooled = new List<TrackChunk>();

    private void Awake()
    {
        // Prewarm pool with random chunks
        for (int i = 0; i < poolSize; i++)
        {
            var prefab = chunkPrefabs[Random.Range(0, chunkPrefabs.Length)];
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