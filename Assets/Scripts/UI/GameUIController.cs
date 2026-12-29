using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

public class GameUIController : MonoBehaviour
{
    [Header("Основные элементы интерфейса")]
    public Slider HealthSlider;
    public Text HealthText;
    public Text WaveText;

    [Header("Дополнительная статистика (опционально)")]
    public Text KillsText;
    public Text EnemiesLeftText;
    public Text TimerText;
    public Text BuffsText;

    private EntityManager _entityManager;
    private EntityQuery _playerQuery;
    private EntityQuery _waveQuery;
    private EntityQuery _statsQuery;
    private EntityQuery _buffsQuery;

    private float _lastHealth = -1f;

    private void Start()
    {
        if (World.DefaultGameObjectInjectionWorld != null)
        {
            _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

            _playerQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<PlayerTag>(),
                ComponentType.ReadOnly<Health>()
            );

            _waveQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<WaveState>()
            );

            _statsQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<GameStats>()
            );

            if (BuffsText != null) { BuffsText.horizontalOverflow = HorizontalWrapMode.Overflow; BuffsText.verticalOverflow = VerticalWrapMode.Overflow; }

            _buffsQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<PlayerBuffs>()
            );
        }
    }

    private void Update()
    {
        if (World.DefaultGameObjectInjectionWorld == null)
            return;

        if (!_playerQuery.IsEmpty)
        {
            Entity playerEntity = _playerQuery.GetSingletonEntity();
            Health playerHealth = _entityManager.GetComponentData<Health>(playerEntity);

            if (_lastHealth < 0f)
                _lastHealth = playerHealth.Current;

            if (playerHealth.Current < _lastHealth && playerHealth.Current > 0f)
            {
                if (AudioService.Instance != null && AudioService.Instance.PlayerHurtClip != null)
                {
                    AudioService.Instance.PlayAudioClipAtPoint(new AudioPlaybackData(
                        AudioService.Instance.PlayerHurtClip,
                        Vector3.zero,
                        GameAudioType.Player,
                        spatialBlend: 0f,
                        volume: 0.9f
                    ));
                }
            }
            _lastHealth = playerHealth.Current;

            if (HealthSlider != null)
            {
                HealthSlider.maxValue = playerHealth.Max;
                HealthSlider.value = Mathf.Max(0, playerHealth.Current);
            }

            if (HealthText != null)
            {
                HealthText.text = $"HP: {Mathf.CeilToInt(Mathf.Max(0, playerHealth.Current))} / {playerHealth.Max}";
            }
        }
        else
        {
            if (HealthSlider != null) HealthSlider.value = 0;
            if (HealthText != null) HealthText.text = "HP: 0";
        }

        int totalWaves = 0;
        if (!_statsQuery.IsEmpty)
        {
            GameStats stats = _entityManager.GetComponentData<GameStats>(_statsQuery.GetSingletonEntity());
            totalWaves = stats.TotalWaves;

            if (KillsText != null)
                KillsText.text = $"Убито: {stats.KilledEnemies}";

            if (EnemiesLeftText != null)
                EnemiesLeftText.text = $"Врагов: {stats.AliveEnemies}";

            if (TimerText != null)
            {
                int minutes = Mathf.FloorToInt(stats.SurvivalTime / 60f);
                int seconds = Mathf.FloorToInt(stats.SurvivalTime % 60f);
                TimerText.text = $"{minutes:00}:{seconds:00}";
            }
        }

        if (!_waveQuery.IsEmpty)
        {
            Entity waveEntity = _waveQuery.GetSingletonEntity();
            WaveState waveState = _entityManager.GetComponentData<WaveState>(waveEntity);

            if (WaveText != null)
            {
                int shownWave = totalWaves > 0
                    ? Mathf.Min(waveState.CurrentWaveIndex, totalWaves)
                    : waveState.CurrentWaveIndex;

                WaveText.text = totalWaves > 0
                    ? $"Волна: {shownWave} / {totalWaves}"
                    : $"Волна: {shownWave}";
            }
        }
        if (BuffsText != null)
        {
            if (!_buffsQuery.IsEmpty)
            {
                PlayerBuffs buffs = _entityManager.GetComponentData<PlayerBuffs>(_buffsQuery.GetSingletonEntity());
                string info = "";
                if (buffs.SpeedBoostTimer > 0f)
                    info += $"Ускорение: {Mathf.CeilToInt(buffs.SpeedBoostTimer)} с";
                if (buffs.AttackBoostTimer > 0f)
                {
                    if (info.Length > 0) info += "\n";
                    info += $"Ярость: {Mathf.CeilToInt(buffs.AttackBoostTimer)} с";
                }
                BuffsText.text = info;
            }
            else
            {
                BuffsText.text = "";
            }
        }
    }
}