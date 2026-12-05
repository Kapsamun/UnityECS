using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(MovementSystem))]
[BurstCompile]
public partial struct EnemyStateMachineSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<FlowFieldGrid>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        float3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;
        float dt = SystemAPI.Time.DeltaTime;

        var gridEntity = SystemAPI.GetSingletonEntity<FlowFieldGrid>();
        var grid = SystemAPI.GetComponentRO<FlowFieldGrid>(gridEntity).ValueRO;
        var flowBuffer = SystemAPI.GetBuffer<FlowFieldDirection>(gridEntity).AsNativeArray();

        // джоба преследование
        var chaseJob = new EnemyChaseStateJob
        {
            PlayerPos = playerPos,
            Grid = grid,
            FlowField = flowBuffer,
            AttackStateLookup = SystemAPI.GetComponentLookup<EnemyAttackState>(false),
            IdleStateLookup = SystemAPI.GetComponentLookup<EnemyIdleState>(false)
        };
        state.Dependency = chaseJob.ScheduleParallel(state.Dependency);

        // джоба атака с кулдауном
        var attackJob = new EnemyAttackStateJob
        {
            DeltaTime = dt,
            PlayerPos = playerPos,
            PlayerEntity = playerEntity,
            ChaseStateLookup = SystemAPI.GetComponentLookup<EnemyChaseState>(false),
            HealthLookup = SystemAPI.GetComponentLookup<Health>(false)
        };
        state.Dependency = attackJob.ScheduleParallel(state.Dependency);

        // джоба покоя
        var idleJob = new EnemyIdleStateJob
        {
            PlayerPos = playerPos,
            ChaseStateLookup = SystemAPI.GetComponentLookup<EnemyChaseState>(false)
        };
        state.Dependency = idleJob.ScheduleParallel(state.Dependency);
    }
}


[BurstCompile]
[WithAll(typeof(EnemyTag))]
[WithNone(typeof(DeadTag))]
public partial struct EnemyChaseStateJob : IJobEntity
{
    public float3 PlayerPos;
    public FlowFieldGrid Grid;
    [ReadOnly] public NativeArray<FlowFieldDirection> FlowField;

    [NativeDisableParallelForRestriction] public ComponentLookup<EnemyAttackState> AttackStateLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<EnemyIdleState> IdleStateLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<EnemyChaseState> chaseState,
        ref Velocity velocity,
        in EnemyAttackData attackData,
        in LocalTransform transform,
        in MoveSpeed speed)
    {
        float distSq = math.distancesq(PlayerPos, transform.Position);

        // Если подошли на дистанцию удара -> переход в AttackState
        if (distSq <= attackData.Radius * attackData.Radius)
        {
            var attackState = AttackStateLookup.GetEnabledRefRW<EnemyAttackState>(entity);
            StateMachineUtility.SwitchState(chaseState, attackState);
            velocity.Value = float3.zero;
            return;
        }

        // Если игрок слишком далеко (> 22м) -> переход в IdleState
        if (distSq > 22f * 22f)
        {
            var idleState = IdleStateLookup.GetEnabledRefRW<EnemyIdleState>(entity);
            StateMachineUtility.SwitchState(chaseState, idleState);
            velocity.Value = float3.zero;
            return;
        }

        // Движение по Flow Field
        int cellX = (int)math.floor((transform.Position.x - Grid.Origin.x) / Grid.CellSize);
        int cellZ = (int)math.floor((transform.Position.z - Grid.Origin.z) / Grid.CellSize);

        float3 moveDir;
        if (cellX >= 0 && cellX < Grid.Width && cellZ >= 0 && cellZ < Grid.Height)
        {
            int index = cellZ * Grid.Width + cellX;
            float2 flowDir = FlowField[index].Direction;
            moveDir = new float3(flowDir.x, 0, flowDir.y);
        }
        else
        {
            moveDir = math.normalize(PlayerPos - transform.Position);
            moveDir.y = 0;
        }

        velocity.Value = moveDir * speed.Value;
    }
}


[BurstCompile]
[WithAll(typeof(EnemyTag))]
[WithNone(typeof(DeadTag))]
public partial struct EnemyAttackStateJob : IJobEntity
{
    public float DeltaTime;
    public float3 PlayerPos;
    public Entity PlayerEntity;

    [NativeDisableParallelForRestriction] public ComponentLookup<EnemyChaseState> ChaseStateLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<Health> HealthLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<EnemyAttackState> attackState,
        ref EnemyAttackData attackData,
        ref Velocity velocity,
        in LocalTransform transform)
    {
        velocity.Value = float3.zero; // Во время атаки стоим на месте

        float distSq = math.distancesq(PlayerPos, transform.Position);

        // Если игрок отошел дальше дистанции атаки -> возвращаемся в ChaseState
        if (distSq > (attackData.Radius + 0.3f) * (attackData.Radius + 0.3f))
        {
            var chaseState = ChaseStateLookup.GetEnabledRefRW<EnemyChaseState>(entity);
            StateMachineUtility.SwitchState(attackState, chaseState);
            return;
        }

        // Уменьшаем таймер кулдауна
        if (attackData.Timer > 0f)
        {
            attackData.Timer -= DeltaTime;
        }

        // Нанесение удара по кулдауну
        if (attackData.Timer <= 0f)
        {
            if (HealthLookup.HasComponent(PlayerEntity))
            {
                var playerHealth = HealthLookup[PlayerEntity];
                playerHealth.Current -= attackData.Damage;
                HealthLookup[PlayerEntity] = playerHealth;
            }

            attackData.Timer = attackData.Cooldown;
        }
    }
}

[BurstCompile]
[WithAll(typeof(EnemyTag))]
[WithNone(typeof(DeadTag))]
public partial struct EnemyIdleStateJob : IJobEntity
{
    public float3 PlayerPos;
    [NativeDisableParallelForRestriction] public ComponentLookup<EnemyChaseState> ChaseStateLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<EnemyIdleState> idleState,
        ref Velocity velocity,
        in LocalTransform transform)
    {
        velocity.Value = float3.zero;

        float distSq = math.distancesq(PlayerPos, transform.Position);

        // Если игрок подошел ближе 20м 
        if (distSq <= 20f * 20f)
        {
            var chaseState = ChaseStateLookup.GetEnabledRefRW<EnemyChaseState>(entity);
            StateMachineUtility.SwitchState(idleState, chaseState);
        }
    }
}