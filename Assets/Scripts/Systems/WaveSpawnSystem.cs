using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

/// <summary>
/// Спавн волн из Blob через EntityCommandBuffer.
/// Префаб берётся из Singleton PrefabsHolder.
/// </summary>
[UpdateInGroup(typeof(SimulationSystemGroup))]
[BurstCompile]
public partial struct WaveSpawnSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<WavesHolder>();
        state.RequireForUpdate<PrefabsHolder>();
        state.RequireForUpdate<WaveState>();
        state.RequireForUpdate<PhysicsWorldSingleton>();

        if (!SystemAPI.HasSingleton<GameStats>())
        {
            var statsEntity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(statsEntity, new GameStats());
        }
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        var ecbSingleton = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

        var prefabs = SystemAPI.GetSingleton<PrefabsHolder>();
        var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;

        var wavesHolder = SystemAPI.GetSingleton<WavesHolder>();
        ref var wavesBlob = ref wavesHolder.WavesReference.Value;

        var statsEntity = SystemAPI.GetSingletonEntity<GameStats>();
        var stats = SystemAPI.GetComponentRW<GameStats>(statsEntity);
        stats.ValueRW.TotalWaves = wavesBlob.Waves.Length;

        float3 center = float3.zero;
        if (SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
        {
            center = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;
        }

        uint seed = (uint)(SystemAPI.Time.ElapsedTime * 1000.0 + 1);
        var random = new Random(seed);

        foreach (var waveState in SystemAPI.Query<RefRW<WaveState>>())
        {
            if (waveState.ValueRO.AllWavesDone)
                continue;

            int waveIndex = waveState.ValueRO.CurrentWaveIndex;

            if (waveIndex == 0 && waveState.ValueRO.IsWaiting && waveState.ValueRO.Timer == 0f)
            {
                stats.ValueRW.TotalSpawnedEnemies = 0;
                stats.ValueRW.AliveEnemies = 0;
                stats.ValueRW.KilledEnemies = 0;
                stats.ValueRW.SurvivalTime = 0f;
                stats.ValueRW.IsVictory = false;
            }

            if (waveIndex >= wavesBlob.Waves.Length)
            {
                waveState.ValueRW.AllWavesDone = true;
                continue;
            }

            ref var currentWave = ref wavesBlob.Waves[waveIndex];

            if (waveState.ValueRO.IsWaiting)
            {
                waveState.ValueRW.Timer += dt;
                if (waveState.ValueRO.Timer < currentWave.WaitTimeBeforeWave)
                    continue;

                waveState.ValueRW.IsWaiting = false;
                waveState.ValueRW.Timer = 0f;
            }

            for (int e = 0; e < currentWave.Enemies.Length; e++)
            {
                var enemyGroup = currentWave.Enemies[e];

                for (int i = 0; i < enemyGroup.Amount; i++)
                {
                    float3 spawnPos = center;

                    // Пытаемся до 6 раз найти точку, которая не находится внутри скалы или забора
                    for (int attempt = 0; attempt < 6; attempt++)
                    {
                        float angle = random.NextFloat(0f, math.PI * 2f);
                        float radius = waveState.ValueRO.SpawnRadius + random.NextFloat(-2f, 3f);
                        float3 offset = new float3(math.cos(angle), 0f, math.sin(angle)) * radius;
                        float3 candidate = center + offset;

                        candidate.x = math.clamp(candidate.x, -45f, 45f);
                        candidate.z = math.clamp(candidate.z, -45f, 45f);
                        candidate.y = 1f;

                        if (!collisionWorld.CheckSphere(candidate, 0.8f, CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
                        {
                            spawnPos = candidate;
                            break;
                        }
                        spawnPos = candidate;
                    }

                    Entity enemy = ecb.Instantiate(prefabs.EnemyPrefab);
                    ecb.SetComponent(enemy, LocalTransform.FromPosition(spawnPos));
                    stats.ValueRW.TotalSpawnedEnemies++;
                }
            }

            waveState.ValueRW.CurrentWaveIndex++;
            waveState.ValueRW.IsWaiting = true;
            waveState.ValueRW.Timer = 0f;
        }
    }
}