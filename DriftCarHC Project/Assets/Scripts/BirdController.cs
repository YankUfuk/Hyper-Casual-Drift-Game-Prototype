using UnityEngine;

public class BirdController : MonoBehaviour
{
    public float speed = 5f;          // Kuşun ileri hareket hızı
    public float amplitude = 1f;      // Yukarı-aşağı salınım miktarı
    public float frequency = 2f;      // Yukarı-aşağı salınım hızı

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position; // Başlangıç konumu
    }

    void Update()
    {
        // İleri doğru hareket
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // Yukarı aşağı hareket (sinüs ile dalgalanma efekti)
        float newY = startPos.y + Mathf.Sin(Time.time * frequency) * amplitude;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }
}
