using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton game manager.
/// Tracks the countdown timer, how many crates have been docked,
/// and triggers win / loss conditions.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ── Singleton ──────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Settings ───────────────────────────────────────────────────────────
    [Header("Game Rules")]
    public float missionTime       = 120f;  // seconds
    public int   totalCrates       = 3;     // how many crates must be docked to win

    // ── State ──────────────────────────────────────────────────────────────
    private float timeRemaining;
    private int   cratesDocked;
    private bool  gameOver;

    public float TimeRemaining  => timeRemaining;
    public int   CratesDocked   => cratesDocked;
    public bool  IsPlaying      => !gameOver;

    // ── Unity ──────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Zero gravity globally
        Physics.gravity  = Vector3.zero;
        timeRemaining    = missionTime;
        cratesDocked     = 0;
        gameOver         = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    void Update()
    {
        if (gameOver) return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            TriggerLoss();
        }

        UIManager.Instance?.UpdateTimer(timeRemaining);
    }

    // ── Public API ─────────────────────────────────────────────────────────
    /// <summary>Called by DockingZone when a crate is successfully docked.</summary>
    public void OnCrateDocked()
    {
        cratesDocked++;
        UIManager.Instance?.UpdateCrateCount(cratesDocked, totalCrates);

        if (cratesDocked >= totalCrates)
            TriggerWin();
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene(0);   // Build index 0 = MainMenu scene
    }

    // ── Win / Loss ─────────────────────────────────────────────────────────
    void TriggerWin()
    {
        gameOver = true;
        Debug.Log("[GameManager] MISSION COMPLETE");
        UIManager.Instance?.ShowWinScreen();
    }

    void TriggerLoss()
    {
        gameOver = true;
        Debug.Log("[GameManager] MISSION FAILED – time out");
        UIManager.Instance?.ShowLoseScreen();
    }
}
