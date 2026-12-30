using UnityEngine;

/// <summary>
/// Drives the main camera from a follow point on the car. This must be the only component that moves it.
/// </summary>
public class CarCamera : MonoBehaviour
{
    public float distance = 6.0f;
    public float height = 4.0f;
    public float damping = 5.0f;
    public bool smoothRotation = true;
    public bool followBehind = true;
    public float rotationDamping = 10.0f;

    [Header("Pull-back (camera space)")]
    [Tooltip("Constant pull along the camera's own axes. The gameplay framing used to come from a second CarCamera " +
             "sitting on the camera itself; its height/distance/damping now live here so one component owns the camera.")]
    public Vector3 pullBackOffset = Vector3.zero;
    public float pullBackDamping = 0f;

    private Camera cam;

    void FixedUpdate()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }

        Transform camTransform = cam.transform;

        Vector3 wantedPosition = transform.TransformPoint(0, height, followBehind ? -distance : distance);
        camTransform.position = Vector3.Lerp(camTransform.position, wantedPosition, Time.deltaTime * damping);

        if (smoothRotation)
        {
            Vector3 direction = transform.position - camTransform.position;
            if (direction != Vector3.zero)
            {
                Quaternion wantedRotation = Quaternion.LookRotation(direction, transform.up);
                Vector3 eulerRotation = wantedRotation.eulerAngles;

                eulerRotation.z = 0; // Keep the camera upright
                wantedRotation = Quaternion.Euler(eulerRotation);

                camTransform.rotation = Quaternion.Slerp(
                    camTransform.rotation,
                    wantedRotation,
                    Time.deltaTime * rotationDamping
                );
            }
        }
        else
        {
            camTransform.LookAt(transform, transform.up);
        }

        if (pullBackDamping > 0f)
            camTransform.position += camTransform.rotation * pullBackOffset * Mathf.Clamp01(Time.deltaTime * pullBackDamping);
    }
}
