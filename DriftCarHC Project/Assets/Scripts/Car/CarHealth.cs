using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Single owner of the player's lives, crash invincibility and the game-over flow.
/// There must be exactly one per car: it is added in the scene, where the UI references exist.
/// </summary>
[DisallowMultipleComponent]
public class CarHealth : MonoBehaviour
{
    public int maxLives = 3;
    private int currentLives;
    private bool isInvincible = false;
    public float invincibilityTime = 5f;

    [Tooltip("Seconds without touching the road before the run ends. The terrain lies below the road, so a car " +
             "that leaves it cannot drive back. 0 disables the check.")]
    public float offRoadGameOverDelay = 2f;

    [Tooltip("Rigidbody damping applied once the run is over.")]
    public float wreckDamping = 2f;

    public GameObject gameOverScreen;
    public TextMeshProUGUI livesText;

    private CarController carController;
    private float offRoadTime;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        carController = GetComponent<CarController>();
    }

    private void Start()
    {
        if (gameOverScreen == null || livesText == null)
            Debug.LogError($"{nameof(CarHealth)} on '{name}' is missing its UI references; assign them in the scene.", this);

        currentLives = maxLives;
        UpdateLivesUI();
        if (gameOverScreen != null) gameOverScreen.SetActive(false);
    }

    private void FixedUpdate()
    {
        if (IsDead || offRoadGameOverDelay <= 0f || carController == null) return;

        offRoadTime = carController.WheelsGrounded() ? 0f : offRoadTime + Time.fixedDeltaTime;
        if (offRoadTime >= offRoadGameOverDelay) Die();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Crashable") && !isInvincible)
        {
            LoseLife();
        }
    }

    void LoseLife()
    {
        if (IsDead) return;

        currentLives--;
        UpdateLivesUI();

        if (currentLives <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(StartInvincibility());
        }
    }

    IEnumerator StartInvincibility()
    {
        isInvincible = true;

        float elapsed = 0f;
        float blinkRate = 0.2f;
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        WaitForSeconds blinkWait = new WaitForSeconds(blinkRate);

        while (elapsed < invincibilityTime)
        {
            foreach (Renderer r in renderers)
                r.enabled = false;

            yield return blinkWait;

            foreach (Renderer r in renderers)
                r.enabled = true;

            yield return blinkWait;
            elapsed += blinkRate * 2;
        }

        isInvincible = false;
    }

    void UpdateLivesUI()
    {
        if (livesText != null) livesText.text = "Lives: " + currentLives;
    }

    void Die()
    {
        IsDead = true;

        // Without this the car kept driving (and scoring) behind the game-over screen.
        if (carController != null) carController.enabled = false;

        // The controller also provided all of the drag and the car rolls freely on its wheel colliders: slow the wreck down.
        if (TryGetComponent(out Rigidbody body)) body.linearDamping = wreckDamping;

        if (gameOverScreen != null) gameOverScreen.SetActive(true);
        if (livesText != null) livesText.gameObject.SetActive(false);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
