using UnityEngine;
using UnityEngine.UI;

public class WrongWayChecker : MonoBehaviour
{
    public Transform carTransform; // Aracın Transform referansı
    public Image targetImage;      // "Wrong Way" tabelası Image referansı
    public float scaleSpeed = 2f;  // Ölçeklendirme hızı
    public float minScale = 0.8f;  // Minimum ölçek
    public float maxScale = 1.2f;  // Maksimum ölçek

    private bool isScalingUp = true; // Ölçek büyütme kontrolü
    private bool isScaling = false;  // Yanıp sönme kontrolü

    
    private void Start()
    {
        if (targetImage != null)
        {
            targetImage.enabled = false; // Başlangıçta görseli devre dışı bırak
            ResetScale();
        }
    }
    private void Update()
    {
        if (carTransform != null && IsWrongWay())
        {
            if (!isScaling)
            {
                isScaling = true;
                targetImage.enabled = true; // Görseli etkinleştir
            }
            ApplyScaleEffect();
        }
        else
        {
            if (isScaling)
            {
                isScaling = false;
                ResetScale();
                targetImage.enabled = false; // Görseli devre dışı bırak
            }
        }
    }

    private bool IsWrongWay()
    {
        float yRotation = carTransform.eulerAngles.y;
        //Debug.Log("Car Y Rotation: " + yRotation);

        // Y rotasyonu sola -60° veya sağa 250° dışında ise yanlış yönde
        return yRotation > 210 && yRotation < 320;
    }

    private void ApplyScaleEffect()
    {
        Vector3 currentScale = targetImage.rectTransform.localScale;

        if (isScalingUp)
        {
            currentScale += Vector3.one * scaleSpeed * Time.deltaTime;
            if (currentScale.x >= maxScale)
            {
                currentScale = Vector3.one * maxScale;
                isScalingUp = false;
            }
        }
        else
        {
            currentScale -= Vector3.one * scaleSpeed * Time.deltaTime;
            if (currentScale.x <= minScale)
            {
                currentScale = Vector3.one * minScale;
                isScalingUp = true;
            }
        }

        targetImage.rectTransform.localScale = currentScale;
    }

    private void ResetScale()
    {
        targetImage.rectTransform.localScale = Vector3.one; // Varsayılan ölçeğe sıfırla
    }
}