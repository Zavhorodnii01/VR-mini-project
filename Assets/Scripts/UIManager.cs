using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages all HUD elements:
///   – Fuel gauge (Slider)
///   – Countdown timer (TextMeshPro)
///   – Crates-docked counter
///   – Mission Complete / Mission Failed panels
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    public Slider    fuelSlider;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI crateCountText;

    [Header("End Screens")]
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("Win Panel Buttons")]
    public Button winRestartButton;
    public Button winMenuButton;

    [Header("Lose Panel Buttons")]
    public Button loseRestartButton;
    public Button loseMenuButton;

    // ── Reference to drone for fuel ────────────────────────────────────────
    private DroneController drone;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        drone = FindFirstObjectByType<DroneController>();

        // Hide end screens
        if (winPanel)  winPanel.SetActive(false);
        if (losePanel) losePanel.SetActive(false);

        // Wire buttons
        if (winRestartButton)  winRestartButton.onClick.AddListener(GameManager.Instance.RestartGame);
        if (winMenuButton)     winMenuButton.onClick.AddListener(GameManager.Instance.GoToMainMenu);
        if (loseRestartButton) loseRestartButton.onClick.AddListener(GameManager.Instance.RestartGame);
        if (loseMenuButton)    loseMenuButton.onClick.AddListener(GameManager.Instance.GoToMainMenu);

        // Init HUD
        UpdateCrateCount(0, GameManager.Instance != null ? GameManager.Instance.totalCrates : 3);
    }

    void Update()
    {
        // Update fuel bar every frame
        if (fuelSlider != null && drone != null)
            fuelSlider.value = drone.FuelPercent;
    }

    // ── Public update methods ──────────────────────────────────────────────
    public void UpdateTimer(float seconds)
    {
        if (timerText == null) return;
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        timerText.text = $"{m:00}:{s:00}";

        // Turn red when under 30 s
        timerText.color = seconds < 30f ? Color.red : Color.white;
    }

    public void UpdateCrateCount(int docked, int total)
    {
        if (crateCountText != null)
            crateCountText.text = $"Cargo: {docked} / {total}";
    }

    public void ShowWinScreen()
    {
        if (winPanel)  winPanel.SetActive(true);
        if (losePanel) losePanel.SetActive(false);
        Time.timeScale = 0f;   // pause
    }

    public void ShowLoseScreen()
    {
        if (losePanel) losePanel.SetActive(true);
        if (winPanel)  winPanel.SetActive(false);
        Time.timeScale = 0f;   // pause
    }

    // Re-enable time scale when restarting (called before scene reload)
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
