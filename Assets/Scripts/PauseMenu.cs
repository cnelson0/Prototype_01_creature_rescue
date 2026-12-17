using UnityEngine;
using UnityEngine.UI;

/// Pause menu 
public class PauseMenu : MonoBehaviour
{
    [Tooltip("HUD > PausePanel (leave it disabled in the scene)")]
    [SerializeField] private GameObject pausePanel;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

    private void Start()
    {
        pausePanel.SetActive(false);

        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(GameManager.Instance.Restart);
        mainMenuButton.onClick.AddListener(GameManager.Instance.LoadMainMenu);
        quitButton.onClick.AddListener(GameManager.QuitGame);
    }

    private void Update()
    {
        if (GameManager.Instance.State != GameState.Playing) return;

        if (SimpleInput.PausePressed)
        {
            if (GameManager.Instance.IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        GameManager.Instance.SetPaused(true);
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        GameManager.Instance.SetPaused(false);
        pausePanel.SetActive(false);
    }
}
