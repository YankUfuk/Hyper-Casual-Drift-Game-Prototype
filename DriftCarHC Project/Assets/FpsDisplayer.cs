using TMPro;
using UnityEngine;

public class FpsDisplayer : MonoBehaviour
{
    public TextMeshProUGUI fpsText; // Reference to the TextMeshProUGUI element
    private bool isDisplayingFps = false; // Toggle for displaying FPS
    private Coroutine fpsCoroutine; // Reference to the Coroutine

    void Update()
    {
        // Toggle FPS display when the "F" key is pressed
        if (Input.GetKeyDown(KeyCode.F))
        {
            isDisplayingFps = !isDisplayingFps;

            if (isDisplayingFps)
            {
                fpsText.gameObject.SetActive(true);
                fpsCoroutine = StartCoroutine(UpdateFps());
            }
            else
            {
                if (fpsCoroutine != null)
                {
                    StopCoroutine(fpsCoroutine);
                }
                fpsText.gameObject.SetActive(false);
            }
        }
    }

    private System.Collections.IEnumerator UpdateFps()
    {
        while (true)
        {
            float currentFps = 1.0f / Time.deltaTime;
            fpsText.text = $"FPS: {Mathf.RoundToInt(currentFps)}";
            yield return new WaitForSeconds(0.3f); // Wait for 0.5 seconds
        }
    }
}