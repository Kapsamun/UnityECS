using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI элементы")]
    [Tooltip("Панель Game Over, которая включается при гибели игрока")]
    public GameObject GameOverPanel;

    private void Awake()
    {
        // Возвращаем нормальное время
        Time.timeScale = 1f;

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Панель проигрыша ВСЕГДА скрыта при старте игры
        if (GameOverPanel != null)
        {
            GameOverPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Метод вызывается из PlayerDeathEventSystem ровно при смерти игрока
    /// </summary>
    public void ShowGameOver()
    {
        Debug.Log("<color=red>[GameManager]</color> Игрок погиб! Включаем экран Game Over.");

        if (GameOverPanel != null)
        {
            GameOverPanel.SetActive(true);
        }

        // Ставим паузу на игру и врагов
        Time.timeScale = 0f;
    }

    /// <summary>
    /// Кнопка перезапуска
    /// </summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}