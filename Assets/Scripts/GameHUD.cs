using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Play Again / Main Menu / Quit buttons.
public class GameHUD : MonoBehaviour
{
    [Header("Always visible (UI > Text - TextMeshPro)")]
    [SerializeField] private TMP_Text rescuedText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text timerText;

    [Header("Stage transition message")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageSeconds = 5f;
    [SerializeField] private string stage2Message = "STAGE 2\nSomething is stalking the halls...";
    [Tooltip("Shown for messageSeconds when the game starts. {0} is replaced by the number of dogs.")]
    [SerializeField] private string objectiveMessage = "Rescue {0} trapped dogs\nand carry them to the safe zone";

    [Header("End screen (disable this panel in the scene)")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endReasonText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button endMainMenuButton;
    [SerializeField] private Button endQuitButton;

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

        // End screen buttons
        if (playAgainButton != null) playAgainButton.onClick.AddListener(GameManager.Instance.Restart);
        if (endMainMenuButton != null) endMainMenuButton.onClick.AddListener(GameManager.Instance.LoadMainMenu);
        if (endQuitButton != null) endQuitButton.onClick.AddListener(GameManager.QuitGame);

        // Remind the player of the objective as the game starts.
        if (messageText != null)
        {
            messageText.text = string.Format(objectiveMessage, GameManager.Instance.CreaturesToWin);
            messageHideTime = Time.time + messageSeconds;
        }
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
        if (timerText != null)   timerText.text   = $"Time: {FormatTime(gm.PlayTime)}";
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

        // Red flash
        if (damageFlash != null)
        {
            float timeLeft = Mathf.Max(0f, flashEndTime - Time.time);
            Color c = damageFlash.color;
            c.a = flashMaxAlpha * (timeLeft / flashSeconds);
            damageFlash.color = c;
        }

        // Stalker warning
        if (stalkerAlertText != null)
            stalkerAlertText.text = Stalker.IsChasingPlayer && gm.State == GameState.Playing ? "IT SEES YOU" : "";
    }

    private void OnLifeLost(string reason)
    {
        flashEndTime = Time.time + flashSeconds;

        // Tell the player what happened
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

        if (messageText != null) messageText.text = "";   // keep the end screen clear
        endPanel.SetActive(true);
        if (endTitleText != null)
            endTitleText.text = state == GameState.Won ? "YOU WIN!" : "GAME OVER";
        if (endReasonText != null)
        {
            var gm = GameManager.Instance;
            string bonus = gm.LivesBonus > 0 ? $"Lives bonus: +{gm.LivesBonus}\n" : "";
            endReasonText.text = $"{gm.EndMessage}\n" +
                                 $"Creatures rescued: {gm.TotalRescued}   Stage reached: {gm.Stage}   Time: {FormatTime(gm.PlayTime)}\n" +
                                 bonus +
                                 $"<b>Final score: {gm.Score}</b>";
        }
    }

    private static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    public void OnRestartButton() => GameManager.Instance.Restart();
}
