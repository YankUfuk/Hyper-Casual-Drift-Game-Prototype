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

    public GameObject gameOverScreen;
    public TextMeshProUGUI livesText;

    private CarController carController;
    private float offRoadTime;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        carController = GetComponent<CarController>();
    }

    private void OnEnable()
    {
        if (carController != null) carController.Collided += OnCollided;
    }

    private void OnDisable()
    {
        if (carController != null) carController.Collided -= OnCollided;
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

        offRoadTime = carController.IsGrounded && carController.IsOnRoad ? 0f : offRoadTime + Time.fixedDeltaTime;
        if (offRoadTime >= offRoadGameOverDelay) Die();
    }

    // Scrapes only cost speed. A hard hit against the curb or a Crashable obstacle costs a life.
    private void OnCollided(VehicleCollision collision)
    {
        if (!collision.IsCrash || isInvincible) return;
        if (!collision.IsRoadEdge && !collision.Obstacle.CompareTag("Crashable")) return;

        LoseLife();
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

        // The controller stays enabled: it also holds the car above the road while it rolls to a stop.
        if (carController != null) carController.SetEngine(false);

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
