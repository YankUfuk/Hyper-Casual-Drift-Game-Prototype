using UnityEngine;
using System.Collections;

public class BirdSpawnerSimple : MonoBehaviour
{
    [Header("References")]
    public Camera targetCamera;              // Boşsa Awake'te Camera.main alınır
    public GameObject[] birdPrefabs;         // En az 1 prefab ekle

    [Header("Spawn Timing")]
    public Vector2 spawnIntervalRange = new Vector2(0.8f, 2.2f);
    public Vector2Int birdsPerBurst = new Vector2Int(1, 2); // her seferde kaç kuş

    [Header("Spawn Area (relative to camera)")]
    public float sideOffset = 60f;           // sağ/sola mesafe
    public Vector2 altitudeRange = new Vector2(18f, 45f);   // Y
    public Vector2 depthRange = new Vector2(30f, 80f);      // kameranın önünde Z mesafesi

    [Header("Flight Params")]
    public Vector2 speedRange = new Vector2(6f, 12f);
    public Vector2 wobbleAmpRange = new Vector2(0.2f, 1.2f);
    public Vector2 wobbleFreqRange = new Vector2(1.2f, 3.5f);
    public Vector2 lifeTimeRange = new Vector2(6f, 14f);    // kuş sahnede ne kadar kalır

    [Header("Extras")]
    public Vector2 randomScaleRange = new Vector2(0.9f, 1.1f); // görsel çeşitlilik
    public float yawNoiseDeg = 6f;                              // bakışa küçük rastgelelik

    void Awake()
    {
        if (!targetCamera) targetCamera = Camera.main;
    }

    void OnEnable()
    {
        StartCoroutine(SpawnLoop());
    }

    void OnDisable()
    {
        StopAllCoroutines();
    }

    IEnumerator SpawnLoop()
    {
        while (true)
        {
            int count = Random.Range(birdsPerBurst.x, birdsPerBurst.y + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnOne();
                // aynı burst içindeki kuşlar biraz aralıklı çıksın
                yield return new WaitForSeconds(Random.Range(0.05f, 0.25f));
            }

            float wait = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            yield return new WaitForSeconds(wait);
        }
    }

    void SpawnOne()
    {
        if (birdPrefabs == null || birdPrefabs.Length == 0 || !targetCamera) return;

        bool fromRight = Random.value > 0.5f;

        // Kamera uzayı vektörleri
        Vector3 camPos = targetCamera.transform.position;
        Vector3 right = targetCamera.transform.right;
        Vector3 forward = Vector3.ProjectOnPlane(targetCamera.transform.forward, Vector3.up).normalized;
        if (forward == Vector3.zero) forward = targetCamera.transform.forward;

        // Rastgele yükseklik ve derinlik
        float altitudeY = Random.Range(altitudeRange.x, altitudeRange.y);
        float depth = Random.Range(depthRange.x, depthRange.y);

        // Başlangıç ve bitiş
        Vector3 startPos = camPos
                         + (fromRight ? right : -right) * sideOffset
                         + forward * depth
                         + Vector3.up * altitudeY;

        Vector3 endPos = camPos
                       + (fromRight ? -right : right) * sideOffset
                       + forward * depth
                       + Vector3.up * altitudeY;

        Vector3 dir = (endPos - startPos).normalized;

        // Prefab seçimi + instantiate
        var prefab = birdPrefabs[Random.Range(0, birdPrefabs.Length)];
        GameObject go = Instantiate(prefab, startPos, Quaternion.identity);

        // Küçük ölçek çeşitliliği
        if (randomScaleRange.x > 0f && randomScaleRange.y > 0f)
        {
            float s = Random.Range(randomScaleRange.x, randomScaleRange.y);
            go.transform.localScale *= s;
        }

        // Bakış yönü + hafif yaw gürültüsü
        Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
        look = Quaternion.AngleAxis(Random.Range(-yawNoiseDeg, yawNoiseDeg), Vector3.up) * look;
        go.transform.rotation = look;

        // Uçuş parametreleri
        float spd = Random.Range(speedRange.x, speedRange.y);
        float amp = Random.Range(wobbleAmpRange.x, wobbleAmpRange.y);
        float freq = Random.Range(wobbleFreqRange.x, wobbleFreqRange.y);
        float life = Random.Range(lifeTimeRange.x, lifeTimeRange.y);

        // Eğer prefab'ta kendi hareket script'in varsa (ör. BirdController),
        // aşağıda basit kurulum yapabilirsin; yoksa BirdMover ekliyoruz.
        var mover = go.GetComponent<BirdMover>();
        if (!mover) mover = go.AddComponent<BirdMover>();
        mover.Init(dir, spd, amp, freq, life);
    }
}

/// <summary>
/// Çok hafif bir "ileri + sinüs wobble" hareketi; süre dolunca Destroy.
/// </summary>
public class BirdMover : MonoBehaviour
{
    private Vector3 _dir;
    private float _speed;
    private float _amp;
    private float _freq;
    private float _life;

    private float _t;
    private float _baseY;

    public void Init(Vector3 dir, float speed, float amplitude, float frequency, float lifetime)
    {
        _dir = dir.normalized;
        _speed = speed;
        _amp = amplitude;
        _freq = frequency;
        _life = lifetime;

        _t = 0f;
        _baseY = transform.position.y;
        // Rotasyon dışarıdan veriliyor; burada dokunmuyoruz.
    }

    void Update()
    {
        _t += Time.deltaTime;

        // İleri hareket
        transform.position += _dir * _speed * Time.deltaTime;

        // Yukarı-aşağı salınım
        var p = transform.position;
        p.y = _baseY + Mathf.Sin(_t * _freq) * _amp;
        transform.position = p;

        // Ömür bitti mi?
        if (_t >= _life)
        {
            Destroy(gameObject);
        }
    }
}
