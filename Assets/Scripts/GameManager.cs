using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

/// Game state, rescue count, score, lives, stages, and win/lose logic.
/// Stage 1: rescue creaturesToWin creatures. Stage 2 then switches on and the player
/// must rescue stage2CreaturesToWin more. The game is only won after Stage 2.
///
/// Prototype III: LifeLost event (the HUD flashes red), TotalRescued, and a bonus for every
/// life left when the player wins, so the end screen can show a final score breakdown.

[DefaultExecutionOrder(-100)]   // runs before other scripts so Instance is ready for them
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

    public event Action<GameState> StateChanged;
    public event Action<int> StageChanged;
    public event Action<string> LifeLost;   // the reason, e.g. "IMPALED!"

    private void Awake()
    {
        Instance = this;
        Lives = startingLives;
        State = GameState.Playing;
        Stage = 1;

        if (stage2Root != null) stage2Root.SetActive(false);
    }

    private void Update()
    {
        if (State != GameState.Playing && SimpleInput.RestartPressed)
            Restart();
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

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
