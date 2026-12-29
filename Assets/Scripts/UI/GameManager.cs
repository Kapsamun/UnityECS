using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI панели")]
    [Tooltip("Панель Главного меню при первом запуске игры")]
    public GameObject MainMenuPanel;

    [Tooltip("Панель Game Over, которая включается при гибели игрока")]
    public GameObject GameOverPanel;

    [Tooltip("Панель Победы")]
    public GameObject VictoryPanel;

    [Tooltip("Панель Паузы по клавише Esc")]
    public GameObject PausePanel;

    private static bool _skipMainMenuOnReload = false;
    private bool _isGameEnded;
    private bool _isPaused;
    private bool _isInMainMenu;

    private void Awake()
    {
        _isGameEnded = false;
        _isPaused = false;

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (GameOverPanel != null) GameOverPanel.SetActive(false);
        if (VictoryPanel != null) VictoryPanel.SetActive(false);
        if (PausePanel != null) PausePanel.SetActive(false);

        if (MainMenuPanel != null && !_skipMainMenuOnReload)
        {
            _isInMainMenu = true;
            MainMenuPanel.SetActive(true);
            Time.timeScale = 0f;
        }
        else
        {
            _isInMainMenu = false;
            if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
            Time.timeScale = 1f;
        }

        _skipMainMenuOnReload = false;
    }

    private void Update()
    {
        if (!_isGameEnded && !_isInMainMenu && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    /// <summary>
    /// Кнопка "Играть" в Главном меню
    /// </summary>
    public void StartGame()
    {
        _isInMainMenu = false;
        if (MainMenuPanel != null)
            MainMenuPanel.SetActive(false);

        Time.timeScale = 1f;

        if (AudioService.Instance != null)
            AudioService.Instance.PlayBackgroundMusic();
    }

    public void TogglePause()
    {
        _isPaused = !_isPaused;
        Time.timeScale = _isPaused ? 0f : 1f;

        if (PausePanel != null)
            PausePanel.SetActive(_isPaused);
    }

    public void ShowGameOver()
    {
        if (_isGameEnded) return;
        _isGameEnded = true;

        if (GameOverPanel != null)
            GameOverPanel.SetActive(true);

        if (AudioService.Instance != null)
        {
            AudioService.Instance.StopBackgroundMusic();

            if (AudioService.Instance.GameOverClip != null)
            {
                AudioService.Instance.PlayAudioClipAtPoint(new AudioPlaybackData(
                    AudioService.Instance.GameOverClip,
                    Vector3.zero,
                    GameAudioType.Sounds,
                    spatialBlend: 0f,
                    volume: 1.0f,
                    pitchDelta: 0f
                ));
            }
        }

        Time.timeScale = 0f;
    }

    public void ShowVictory()
    {
        if (_isGameEnded) return;
        _isGameEnded = true;

        if (VictoryPanel != null)
            VictoryPanel.SetActive(true);
        else if (GameOverPanel != null)
            GameOverPanel.SetActive(true);

        if (AudioService.Instance != null)
            AudioService.Instance.StopBackgroundMusic();

        Time.timeScale = 0f;
    }

    /// <summary>
    /// Перезапуск боя (сразу в игру, без повторного показа Главного меню)
    /// </summary>
    public void RestartGame()
    {
        _skipMainMenuOnReload = true;
        Time.timeScale = 1f;

        if (AudioService.Instance != null)
            AudioService.Instance.PlayBackgroundMusic();

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Возврат в Главное меню (из Паузы, Game Over или Победы)
    /// </summary>
    public void ReturnToMainMenu()
    {
        _skipMainMenuOnReload = false;
        Time.timeScale = 0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Кнопка "Выход"
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Выход из игры");
        Application.Quit();
    }
}