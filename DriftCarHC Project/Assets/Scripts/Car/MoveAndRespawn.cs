using System.Collections;
using UnityEngine;

/// <summary>
/// Moves scenery (e.g. the train) along a straight line and restarts it after a delay.
/// Lives on pooled track chunks, so the start point is kept in local space and the state is reset on every reuse.
/// </summary>
public class MoveAndRespawn : MonoBehaviour
{
    public float moveDistance;
    public float moveSpeed;
    public float respawnDelay;
    public Vector3 moveDirection = Vector3.forward;

    private Vector3 startingLocalPosition;
    private float traveledDistance = 0f;
    private bool isMoving = true;
    private Renderer objectRenderer;

    void Awake()
    {
        startingLocalPosition = transform.localPosition;
        objectRenderer = GetComponent<Renderer>();
        moveDirection = moveDirection.normalized;
    }

    // Disabling a recycled chunk kills the respawn coroutine, so begin a fresh run each time it is enabled.
    void OnEnable()
    {
        ResetToStart();
    }

    void Update()
    {
        if (!isMoving) return;

        float step = moveSpeed * Time.deltaTime;

        transform.Translate(moveDirection * step);
        traveledDistance += step;

        if (traveledDistance >= moveDistance)
        {
            isMoving = false;

            if (objectRenderer != null)
                objectRenderer.enabled = false;

            StartCoroutine(Respawn());
        }
    }

    IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnDelay);
        ResetToStart();
    }

    private void ResetToStart()
    {
        transform.localPosition = startingLocalPosition;
        traveledDistance = 0f;

        if (objectRenderer != null)
            objectRenderer.enabled = true;

        isMoving = true;
    }
}
