using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Main menu      
public class MainMenu : MonoBehaviour
{
    [Tooltip("Must match the game scene's name and be in File > Build Profiles > Scene List")]
    [SerializeField] private string gameSceneName = "Creature_Rescue";

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject howToPlayPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backButton;

    private void Start()
    {
        // Coming back from the game
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Connect each button to the method it runs
        playButton.onClick.AddListener(Play);
        howToPlayButton.onClick.AddListener(ShowHowToPlay);
        quitButton.onClick.AddListener(Quit);
        backButton.onClick.AddListener(ShowMainPanel);

        ShowMainPanel();
    }

    public void Play() => SceneManager.LoadScene(gameSceneName);

    public void ShowHowToPlay()
    {
        mainPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
    }

    public void ShowMainPanel()
    {
        howToPlayPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void Quit() => GameManager.QuitGame();
}
