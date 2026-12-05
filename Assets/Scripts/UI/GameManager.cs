using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gal.Systems.Audio;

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

        if (AudioService.Instance != null && AudioService.Instance.GameOverClip != null)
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