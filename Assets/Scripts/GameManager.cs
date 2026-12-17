using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }


[DefaultExecutionOrder(-100)]   
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Rules (tune these for your design goal)")]
    [Tooltip("Creatures to rescue in Stage 1")]
    [SerializeField] private int creaturesToWin = 5;
    [Tooltip("Creatures to rescue in Stage 2 (this is what ends the game)")]
    [SerializeField] private int stage2CreaturesToWin = 3;
    [SerializeField] private int startingLives = 3;
    [SerializeField] private int pointsPerRescue = 100;
    [Tooltip("Bonus points for each life left when the player wins")]
    [SerializeField] private int pointsPerLifeLeft = 200;

    [Header("Scenes")]
    [Tooltip("Must match the menu scene's name and be in the Build Profiles scene list")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Stages")]
    [Tooltip("Parent object holding the Stage 2 walls, traps and stalker. Leave it inactive in the scene.")]
    [SerializeField] private GameObject stage2Root;
    [SerializeField] private GameObject[] removeInStage2;

    public GameState State { get; private set; } = GameState.Playing;
    public int Stage { get; private set; } = 1;
    public int RescuedCount { get; private set; }   // rescued in the current stage
    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int CreaturesToWin => Stage == 1 ? creaturesToWin : stage2CreaturesToWin;
    public string EndMessage { get; private set; } = "";
    public int TotalRescued { get; private set; }   // both stages together
    public int LivesBonus { get; private set; }
    public float PlayTime { get; private set; }     // seconds spent playing (stops while paused)
    public bool IsPaused { get; private set; }

    ///not paused, not over
    public bool IsPlaying => State == GameState.Playing && !IsPaused;

    public event Action<GameState> StateChanged;
    public event Action<int> StageChanged;
    public event Action<string> LifeLost;   

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;   // a fresh start is never paused
        IsPaused = false;
        PlayTime = 0f;
        Lives = startingLives;
        State = GameState.Playing;
        Stage = 1;

        if (stage2Root != null) stage2Root.SetActive(false);
    }

    private void Update()
    {
        if (IsPlaying) PlayTime += Time.deltaTime;

        if (State != GameState.Playing && SimpleInput.RestartPressed)
            Restart();
    }

    /// Pause or resume. freezes movement, physics, traps and the stalker.
    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        // Free the mouse so the menu buttons can be clicked; lock it again for playing.
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    /// Called when a creature reaches the safe zone.
    public void RegisterRescue()
    {
        if (State != GameState.Playing) return;

        RescuedCount++;
        TotalRescued++;
        Score += pointsPerRescue;
        Debug.Log($"Stage {Stage}: rescued {RescuedCount}/{CreaturesToWin}  Score: {Score}");

        if (RescuedCount < CreaturesToWin) return;

        if (Stage == 1) StartStage2();
        else
        {
            LivesBonus = Lives * pointsPerLifeLeft;
            Score += LivesBonus;
            SetState(GameState.Won, "You brought every creature to safety!");
        }
    }

    private void StartStage2()
    {
        Stage = 2;
        RescuedCount = 0;   // the HUD counts the new stage from 0
        if (stage2Root != null) stage2Root.SetActive(true);

        foreach (GameObject obj in removeInStage2)
        if (obj != null) obj.SetActive(false);

        Debug.Log("Stage 2 started");
        StageChanged?.Invoke(Stage);
    }

    /// Called when the player dies.
    public void LoseLife(string reason)
    {
        if (State != GameState.Playing) return;

        Lives--;
        Debug.Log($"Lost a life ({reason}). Lives left: {Lives}");
        LifeLost?.Invoke(reason);

        if (Lives <= 0)
        {
            Lives = 0;
            SetState(GameState.Lost, $"Out of lives! Cause: {reason}");
        }
    }

    private void SetState(GameState newState, string message)
    {
        State = newState;
        EndMessage = message;
        Debug.Log($"Game state -> {State}. {message}");
        StateChanged?.Invoke(State);
    }

    /// Reloads the game scene
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// Closes the game
    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
