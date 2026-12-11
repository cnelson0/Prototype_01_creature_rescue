using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Prototype III additions:
///  - DamageFlash: a full-screen red Image that flashes and fades when a life is lost.
///  - StalkerAlertText: "IT SEES YOU" while the stalker is chasing the player.
///  - The end screen shows a final score breakdown.
public class GameHUD : MonoBehaviour
{
    [Header("Always visible (UI > Text - TextMeshPro)")]
    [SerializeField] private TMP_Text rescuedText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text stageText;

    [Header("Stage transition message")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageSeconds = 5f;
    [SerializeField] private string stage2Message = "STAGE 2\nSomething is stalking the halls...";

    [Header("End screen (disable this panel in the scene)")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endReasonText;

    [Header("Prototype III feedback")]
    [Tooltip("Full-screen red Image (HUD > DamageFlash). Its alpha starts at 0.")]
    [SerializeField] private Image damageFlash;
    [SerializeField] private float flashSeconds = 0.6f;
    [SerializeField] private float flashMaxAlpha = 0.5f;
    [Tooltip("Text near the top of the screen (HUD > StalkerAlertText)")]
    [SerializeField] private TMP_Text stalkerAlertText;

    private float messageHideTime;
    private float flashEndTime;

    private void Start()
    {
        if (endPanel != null) endPanel.SetActive(false);
        if (messageText != null) messageText.text = "";
        GameManager.Instance.StateChanged += OnStateChanged;
        GameManager.Instance.StageChanged += OnStageChanged;
        GameManager.Instance.LifeLost += OnLifeLost;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
            GameManager.Instance.StageChanged -= OnStageChanged;
            GameManager.Instance.LifeLost -= OnLifeLost;
        }
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        var player = FirstPersonController.Instance;
        if (gm == null) return;

        if (rescuedText != null) rescuedText.text = $"Rescued: {gm.RescuedCount} / {gm.CreaturesToWin}";
        if (scoreText != null)   scoreText.text   = $"Score: {gm.Score}";
        if (livesText != null)   livesText.text   = $"Lives: {gm.Lives}";
        if (stageText != null)   stageText.text   = $"Stage: {gm.Stage}";

        // Hide the transition message after a few seconds.
        if (messageText != null && Time.time > messageHideTime) messageText.text = "";

        if (promptText != null && player != null)
        {
            if (gm.State != GameState.Playing)           promptText.text = "";
            else if (player.CarriedCreature != null)     promptText.text = "Bring it to the safe zone!";
            else if (player.CreatureInReach != null)     promptText.text = "Press E to pick up";
            else                                         promptText.text = "Find the creature!";
        }

        // Red flash: fades from flashMaxAlpha to 0 over flashSeconds after a life is lost.
        if (damageFlash != null)
        {
            float timeLeft = Mathf.Max(0f, flashEndTime - Time.time);
            Color c = damageFlash.color;
            c.a = flashMaxAlpha * (timeLeft / flashSeconds);
            damageFlash.color = c;
        }

        // Stalker warning: only while it is chasing and the game is still going.
        if (stalkerAlertText != null)
            stalkerAlertText.text = Stalker.IsChasingPlayer && gm.State == GameState.Playing ? "IT SEES YOU" : "";
    }

    private void OnLifeLost(string reason)
    {
        flashEndTime = Time.time + flashSeconds;

        // Tell the player what happened (the end screen covers the last life).
        if (messageText != null && GameManager.Instance.Lives > 0)
        {
            messageText.text = $"{reason}\nLives left: {GameManager.Instance.Lives}";
            messageHideTime = Time.time + 2f;
        }
    }

    private void OnStageChanged(int stage)
    {
        if (messageText == null || stage != 2) return;

        messageText.text = stage2Message;
        messageHideTime = Time.time + messageSeconds;
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Playing || endPanel == null) return;

        endPanel.SetActive(true);
        if (endTitleText != null)
            endTitleText.text = state == GameState.Won ? "YOU WIN!" : "GAME OVER";
        if (endReasonText != null)
        {
            var gm = GameManager.Instance;
            string bonus = gm.LivesBonus > 0 ? $"Lives bonus: +{gm.LivesBonus}\n" : "";
            endReasonText.text = $"{gm.EndMessage}\n" +
                                 $"Creatures rescued: {gm.TotalRescued}   Stage reached: {gm.Stage}\n" +
                                 bonus +
                                 $"Final score: {gm.Score}\n" +
                                 "Press R to play again";
        }
    }

    public void OnRestartButton() => GameManager.Instance.Restart();
}
