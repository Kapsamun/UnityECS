using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[BurstCompile]
public partial struct PowerUpSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PrefabsHolder>();
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<PhysicsWorldSingleton>();

        if (!SystemAPI.HasSingleton<PowerUpSpawnerState>())
        {
            var spawner = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(spawner, new PowerUpSpawnerState
            {
                Timer = 3f,
                Interval = 7f
            });
        }
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;
        float elapsed = (float)SystemAPI.Time.ElapsedTime;

        Entity playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        float3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;

        if (!SystemAPI.HasComponent<PlayerBuffs>(playerEntity))
        {
            var speed = SystemAPI.GetComponentRO<MoveSpeed>(playerEntity).ValueRO.Value;
            var attack = SystemAPI.GetComponentRO<AttackRadius>(playerEntity).ValueRO;
            state.EntityManager.AddComponentData(playerEntity, new PlayerBuffs
            {
                BaseSpeed = speed,
                BaseAttackRadius = attack.Value,
                BaseAttackCooldown = attack.Cooldown,
                SpeedBoostTimer = 0f,
                AttackBoostTimer = 0f,
                Initialized = true
            });
        }

        var buffs = SystemAPI.GetComponentRW<PlayerBuffs>(playerEntity);
        var moveSpeed = SystemAPI.GetComponentRW<MoveSpeed>(playerEntity);
        var attackRadius = SystemAPI.GetComponentRW<AttackRadius>(playerEntity);
        var playerHealth = SystemAPI.GetComponentRW<Health>(playerEntity);

        if (buffs.ValueRO.SpeedBoostTimer > 0f)
        {
            buffs.ValueRW.SpeedBoostTimer = math.max(0f, buffs.ValueRO.SpeedBoostTimer - dt);
            moveSpeed.ValueRW.Value = buffs.ValueRO.BaseSpeed * 1.45f;
        }
        else
        {
            moveSpeed.ValueRW.Value = buffs.ValueRO.BaseSpeed;
        }

        if (buffs.ValueRO.AttackBoostTimer > 0f)
        {
            buffs.ValueRW.AttackBoostTimer = math.max(0f, buffs.ValueRO.AttackBoostTimer - dt);
            attackRadius.ValueRW.Value = buffs.ValueRO.BaseAttackRadius * 1.45f;
            attackRadius.ValueRW.Cooldown = buffs.ValueRO.BaseAttackCooldown * 0.6f;
        }
        else
        {
            attackRadius.ValueRW.Value = buffs.ValueRO.BaseAttackRadius;
            attackRadius.ValueRW.Cooldown = buffs.ValueRO.BaseAttackCooldown;
        }

        var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

        // --- 1. СПАВН 3D-ЗЕЛИЙ ---
        var prefabs = SystemAPI.GetSingleton<PrefabsHolder>();
        bool hasAnyPotion = prefabs.HealPotionPrefab != Entity.Null
                         || prefabs.SpeedPotionPrefab != Entity.Null
                         || prefabs.AttackPotionPrefab != Entity.Null
                         || prefabs.PowerUpPrefab != Entity.Null;

        if (hasAnyPotion)
        {
            var spawner = SystemAPI.GetSingletonRW<PowerUpSpawnerState>();
            spawner.ValueRW.Timer -= dt;

            if (spawner.ValueRO.Timer <= 0f)
            {
                spawner.ValueRW.Timer = spawner.ValueRO.Interval;

                uint seed = (uint)(elapsed * 1000.0 + 77);
                var random = new Random(seed);

                int typeRoll = random.NextInt(0, 3);
                PowerUpType pType = (PowerUpType)typeRoll;

                Entity prefabToSpawn = pType switch
                {
                    PowerUpType.Heal => prefabs.HealPotionPrefab,
                    PowerUpType.SpeedBoost => prefabs.SpeedPotionPrefab,
                    _ => prefabs.AttackPotionPrefab
                };

                if (prefabToSpawn == Entity.Null)
                    prefabToSpawn = prefabs.PowerUpPrefab;

                if (prefabToSpawn != Entity.Null)
                {
                    var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
                    float3 spawnPos = playerPos;
                    for (int attempt = 0; attempt < 6; attempt++)
                    {
                        float angle = random.NextFloat(0f, math.PI * 2f);
                        float dist = random.NextFloat(6f, 15f);
                        float3 candidate = new float3(
                            math.clamp(playerPos.x + math.cos(angle) * dist, -44f, 44f),
                            0.8f,
                            math.clamp(playerPos.z + math.sin(angle) * dist, -44f, 44f)
                        );
                        if (!collisionWorld.CheckSphere(candidate, 0.9f, CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
                        {
                            spawnPos = candidate;
                            break;
                        }
                        spawnPos = candidate;
                    }

                    Entity bonus = ecb.Instantiate(prefabToSpawn);
                    float prefabScale = SystemAPI.GetComponentRO<LocalTransform>(prefabToSpawn).ValueRO.Scale;
                    ecb.SetComponent(bonus, LocalTransform.FromPositionRotationScale(spawnPos, quaternion.identity, prefabScale));
                    ecb.SetComponent(bonus, new PowerUpData
                    {
                        Type = pType,
                        Value = pType == PowerUpType.Heal ? 50f : 1.45f,
                        Duration = 8f,
                        LifeTime = 25f
                    });
                }
            }
        }

        // --- 2. ВРАЩЕНИЕ И ПОДБОР ИГРОКОМ ---
        foreach (var (powerUp, transform, entity) in
                 SystemAPI.Query<RefRW<PowerUpData>, RefRW<LocalTransform>>().WithEntityAccess())
        {
            powerUp.ValueRW.LifeTime -= dt;
            if (powerUp.ValueRO.LifeTime <= 0f)
            {
                ecb.DestroyEntity(entity);
                continue;
            }

            transform.ValueRW.Rotation = math.mul(transform.ValueRO.Rotation, quaternion.RotateY(dt * 2.5f));
            transform.ValueRW.Position.y = 0.8f + math.sin(elapsed * 3f) * 0.2f;

            float2 diff = new float2(playerPos.x - transform.ValueRO.Position.x, playerPos.z - transform.ValueRO.Position.z);
            if (math.lengthsq(diff) <= 1.8f * 1.8f)
            {
                switch (powerUp.ValueRO.Type)
                {
                    case PowerUpType.Heal:
                        playerHealth.ValueRW.Current = math.min(
                            playerHealth.ValueRO.Max,
                            playerHealth.ValueRO.Current + powerUp.ValueRO.Value);
                        break;
                    case PowerUpType.SpeedBoost:
                        buffs.ValueRW.SpeedBoostTimer = powerUp.ValueRO.Duration;
                        break;
                    case PowerUpType.AttackBoost:
                        buffs.ValueRW.AttackBoostTimer = powerUp.ValueRO.Duration;
                        break;
                }

                ecb.DestroyEntity(entity);
            }
        }
    }
}