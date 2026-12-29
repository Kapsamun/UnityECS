using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(HealthSystem))]
public partial struct GameStatsSystem : ISystem
{
    private EntityQuery _enemyQuery;

    public void OnCreate(ref SystemState state)
    {
        _enemyQuery = SystemAPI.QueryBuilder()
            .WithAll<EnemyTag>()
            .WithNone<DeadTag>()
            .Build();

        state.RequireForUpdate<GameStats>();
        state.RequireForUpdate<WaveState>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var statsEntity = SystemAPI.GetSingletonEntity<GameStats>();
        var stats = SystemAPI.GetComponentRW<GameStats>(statsEntity);

        var waveStateCheck = SystemAPI.GetSingleton<WaveState>();
        if (stats.ValueRO.IsVictory && waveStateCheck.CurrentWaveIndex == 0 && !waveStateCheck.AllWavesDone)
        {
            stats.ValueRW.IsVictory = false;
            stats.ValueRW.TotalSpawnedEnemies = 0;
            stats.ValueRW.SurvivalTime = 0f;
        }

        if (stats.ValueRO.IsVictory)
            return;

        // Время выживания считается, пока игрок жив
        if (SystemAPI.HasSingleton<PlayerTag>())
        {
            stats.ValueRW.SurvivalTime += SystemAPI.Time.DeltaTime;
        }

        int alive = _enemyQuery.CalculateEntityCount();
        stats.ValueRW.AliveEnemies = alive;
        stats.ValueRW.KilledEnemies = math.max(0, stats.ValueRO.TotalSpawnedEnemies - alive);

        var waveState = SystemAPI.GetSingleton<WaveState>();

        // Условие победы: все волны прошли и на арене не осталось ни одного врага
        if (waveState.AllWavesDone && alive == 0 && stats.ValueRO.TotalSpawnedEnemies > 0 && SystemAPI.HasSingleton<PlayerTag>())
        {
            stats.ValueRW.IsVictory = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowVictory();
            }
        }
    }
}