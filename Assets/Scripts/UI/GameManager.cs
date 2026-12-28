using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI панели")]
    [Tooltip("Панель Game Over, которая включается при гибели игрока")]
    public GameObject GameOverPanel;

    [Tooltip("Панель Победы (опционально)")]
    public GameObject VictoryPanel;

    [Tooltip("Панель Паузы по клавише Esc (опционально)")]
    public GameObject PausePanel;

    private bool _isGameEnded;
    private bool _isPaused;

    private void Awake()
    {
        Time.timeScale = 1f;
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
    }

    private void Update()
    {
        if (!_isGameEnded && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        _isPaused = !_isPaused;
        Time.timeScale = _isPaused ? 0f : 1f;

        if (PausePanel != null)
            PausePanel.SetActive(_isPaused);
    }

    /// <summary>
    /// Вызывается из PlayerDeathEventSystem при гибели игрока
    /// </summary>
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

    /// <summary>
    /// Вызывается из GameStatsSystem при победе (все волны зачищены)
    /// </summary>
    public void ShowVictory()
    {
        if (_isGameEnded) return;
        _isGameEnded = true;

        Debug.Log("<color=green>[GameManager]</color> ПОБЕДА! Все волны врагов уничтожены!");

        if (VictoryPanel != null)
            VictoryPanel.SetActive(true);
        else if (GameOverPanel != null)
            GameOverPanel.SetActive(true);

        if (AudioService.Instance != null)
        {
            AudioService.Instance.StopBackgroundMusic();
        }

        Time.timeScale = 0f;
    }

    /// <summary>
    /// Кнопка перезапуска
    /// </summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (AudioService.Instance != null)
        {
            AudioService.Instance.PlayBackgroundMusic();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}