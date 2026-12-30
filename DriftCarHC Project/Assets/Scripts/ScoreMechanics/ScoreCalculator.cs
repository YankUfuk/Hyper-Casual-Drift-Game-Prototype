using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreCalculator : MonoBehaviour
{
    public CarController carController; // Reference to the CarController script
    [SerializeField] private TextMeshProUGUI scoreText; // Reference to the UI TextMeshPro object
    public float scoreMultiplier = 1f; // Reduced multiplier for the score calculation

    private float driftStartTime;
    private bool isDrifting;
    private float totalScore;
    private int shownScore = -1;

    // The score used to be added once per rendered frame, so fast phones scored more. The tuning is kept at its 60 fps value.
    private const float ReferenceFrameRate = 60f;

    void Update()
    {
        // The controller is disabled on game over; a wrecked car sliding sideways must not keep scoring.
        if (carController.isActiveAndEnabled && carController.IsDrifting())
        {
            if (!isDrifting)
            {
                // Start drifting
                isDrifting = true;
                driftStartTime = Time.time;
            }
            else
            {
                // Calculate score based on drift duration and angle
                float driftDuration = Time.time - driftStartTime;
                float driftAngle = carController.GetDriftAngle();
                float score = CalculateScore(driftDuration, driftAngle);
                totalScore += score * Time.deltaTime * ReferenceFrameRate;
                UpdateScoreText();
            }
        }
        else
        {
            if (isDrifting)
            {
                // Stop drifting
                isDrifting = false;
            }
        }
    }

    // Rebuilding TextMeshPro text is expensive, so only do it when the visible number changes.
    void UpdateScoreText()
    {
        int wholeScore = Mathf.FloorToInt(totalScore);
        if (wholeScore == shownScore) return;

        shownScore = wholeScore;
        scoreText.text = "Score: " + wholeScore;
    }

    float CalculateScore(float duration, float angle)
    {
        // Reduce the score increment by dividing by a factor
        return (duration * Mathf.Abs(angle) * scoreMultiplier) / 10f;
    }

    public float GetTotalScore()
    {
        return totalScore;
    }
}
