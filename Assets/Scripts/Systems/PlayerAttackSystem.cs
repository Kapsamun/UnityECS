using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using Gal.Systems.Audio;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(MovementSystem))]
public partial struct PlayerAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PhysicsWorldSingleton>();
        state.RequireForUpdate<PlayerTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        bool attackPressed = Input.GetKeyDown(KeyCode.E);
        float dt = SystemAPI.Time.DeltaTime;

        if (attackPressed)
        {
            Debug.Log("<color=cyan>[PlayerAttack]</color> Нажата клавиша E! Запуск OverlapSphere...");

            if (AudioService.Instance != null && AudioService.Instance.PlayerAttackClip != null)
            {
                Vector3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(
                    SystemAPI.GetSingletonEntity<PlayerTag>()).ValueRO.Position;

                AudioService.Instance.PlayAudioClipAtPoint(new AudioPlaybackData(
                    AudioService.Instance.PlayerAttackClip,
                    playerPos,
                    GameAudioType.Player,
                    spatialBlend: 0f,
                    volume: 0.8f
                ));
            }
        }

        var physicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
        CollisionWorld collisionWorld = physicsWorld.CollisionWorld;

        var job = new PlayerAttackJob
        {
            CollisionWorld = collisionWorld,
            DeltaTime = dt,
            AttackPressed = attackPressed,
            EnemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true),
            HealthLookup = SystemAPI.GetComponentLookup<Health>(false)
        };

        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(PlayerTag))]
[WithNone(typeof(DeadTag))]
public partial struct PlayerAttackJob : IJobEntity
{
    [ReadOnly] public CollisionWorld CollisionWorld;
    public float DeltaTime;
    public bool AttackPressed;

    [ReadOnly] public ComponentLookup<EnemyTag> EnemyLookup;

    // Разрешаем параллельным потокам записывать в один компонент Health (отключаем защиту параллельного доступа)
    [NativeDisableParallelForRestriction] public ComponentLookup<Health> HealthLookup;

    public void Execute(ref AttackRadius attack, in LocalTransform transform)
    {
        attack.JustAttacked = false; // Сбрасываем флаг в начале каждого кадра

        if (attack.Timer > 0f)
        {
            attack.Timer -= DeltaTime;
            if (attack.Timer < 0f)
                attack.Timer = 0f;
        }

        if (!AttackPressed || attack.Timer > 0f)
            return;

        var filter = CollisionFilter.Default;

        var hits = new NativeList<DistanceHit>(Allocator.TempJob);

        // Поиск коллайдеров в радиусе через CollisionWorld
        if (CollisionWorld.OverlapSphere(transform.Position, attack.Value, ref hits, filter))
        {
            for (int i = 0; i < hits.Length; i++)
            {
                Entity hitEntity = hits[i].Entity;

                if (!EnemyLookup.HasComponent(hitEntity) || !HealthLookup.HasComponent(hitEntity))
                    continue;

                var enemyHealth = HealthLookup[hitEntity];
                enemyHealth.Current -= attack.Damage;
                HealthLookup[hitEntity] = enemyHealth;
            }
        }

        attack.Timer = attack.Cooldown;
        attack.JustAttacked = true; // Сообщаем State Machine, что атака только что произошла
        hits.Dispose();
    }
}