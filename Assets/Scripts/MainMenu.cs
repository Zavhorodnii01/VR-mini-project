using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles the Main Menu scene.
/// Attach to a GameObject in the MainMenu scene.
/// Wire the buttons in the Inspector.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Buttons")]
    public Button startButton;
    public Button quitButton;

    void Start()
    {
        // Reset time scale in case player returned from a paused game scene
        Time.timeScale = 1f;
        Physics.gravity = Vector3.zero;

        if (startButton) startButton.onClick.AddListener(StartGame);
        if (quitButton)  quitButton.onClick.AddListener(QuitGame);
    }

    void StartGame()
    {
        // Build index 1 = Game scene
        SceneManager.LoadScene(1);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
