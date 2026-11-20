using TMPro;
using UnityEngine;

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

    private float messageHideTime;

    private void Start()
    {
        if (endPanel != null) endPanel.SetActive(false);
        if (messageText != null) messageText.text = "";
        GameManager.Instance.StateChanged += OnStateChanged;
        GameManager.Instance.StageChanged += OnStageChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
            GameManager.Instance.StageChanged -= OnStageChanged;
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
            endReasonText.text = $"{GameManager.Instance.EndMessage}\nFinal score: {GameManager.Instance.Score}\nPress R to play again";
    }

    public void OnRestartButton() => GameManager.Instance.Restart();
}
