using Latios.Kinemation;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(PlayerAttackSystem))]
[BurstCompile]
public partial struct PlayerStateMachineSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        float3 velocity = SystemAPI.GetComponentRO<Velocity>(playerEntity).ValueRO.Value;
        bool isMoving = math.lengthsq(velocity) > 0.01f;
        bool justAttacked = SystemAPI.GetComponentRO<AttackRadius>(playerEntity).ValueRO.JustAttacked;
        float dt = SystemAPI.Time.DeltaTime;

        // 1. Джоба состояния IDLE
        var idleJob = new PlayerIdleStateJob
        {
            DeltaTime = dt,
            IsMoving = isMoving,
            JustAttacked = justAttacked,
            RunLookup = SystemAPI.GetComponentLookup<PlayerRunState>(false),
            AttackLookup = SystemAPI.GetComponentLookup<PlayerAttackState>(false)
        };
        state.Dependency = idleJob.ScheduleParallel(state.Dependency);

        // 2. Джоба состояния RUN
        var runJob = new PlayerRunStateJob
        {
            DeltaTime = dt,
            IsMoving = isMoving,
            JustAttacked = justAttacked,
            IdleLookup = SystemAPI.GetComponentLookup<PlayerIdleState>(false),
            AttackLookup = SystemAPI.GetComponentLookup<PlayerAttackState>(false)
        };
        state.Dependency = runJob.ScheduleParallel(state.Dependency);

        // 3. Джоба состояния ATTACK
        var attackJob = new PlayerAttackStateJob
        {
            DeltaTime = dt,
            IsMoving = isMoving,
            IdleLookup = SystemAPI.GetComponentLookup<PlayerIdleState>(false),
            RunLookup = SystemAPI.GetComponentLookup<PlayerRunState>(false)
        };
        state.Dependency = attackJob.ScheduleParallel(state.Dependency);
    }
}

// -------------------------------------------------------------
// СОСТОЯНИЕ 1: IDLE (клип 0)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerIdleStateJob : IJobEntity
{
    public float DeltaTime;
    public bool IsMoving;
    public bool JustAttacked;

    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerRunState> RunLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerAttackState> AttackLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<PlayerIdleState> idleState,
        OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim)
    {
        if (!anim.Clips.IsCreated)
            return;

        if (JustAttacked && anim.Clips.Value.clips.Length > 2)
        {
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(idleState, attackState);
            anim.Time = 0f;
            return;
        }

        if (IsMoving)
        {
            var runState = RunLookup.GetEnabledRefRW<PlayerRunState>(entity);
            StateMachineUtility.SwitchState(idleState, runState);
            anim.Time = 0f;
            return;
        }

        anim.Time += DeltaTime;
        ref var clip = ref anim.Clips.Value.clips[0];
        clip.SamplePose(ref skeleton, clip.LoopToClipTime(anim.Time), 1f);
        skeleton.EndSamplingAndSync();
    }
}

// -------------------------------------------------------------
// СОСТОЯНИЕ 2: RUN (клип 1)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerRunStateJob : IJobEntity
{
    public float DeltaTime;
    public bool IsMoving;
    public bool JustAttacked;

    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerIdleState> IdleLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerAttackState> AttackLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<PlayerRunState> runState,
        OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim)
    {
        if (!anim.Clips.IsCreated)
            return;

        if (JustAttacked && anim.Clips.Value.clips.Length > 2)
        {
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(runState, attackState);
            anim.Time = 0f;
            return;
        }

        if (!IsMoving)
        {
            var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
            StateMachineUtility.SwitchState(runState, idleState);
            anim.Time = 0f;
            return;
        }

        anim.Time += DeltaTime;
        ref var clip = ref anim.Clips.Value.clips[1];
        clip.SamplePose(ref skeleton, clip.LoopToClipTime(anim.Time), 1f);
        skeleton.EndSamplingAndSync();
    }
}

// -------------------------------------------------------------
// СОСТОЯНИЕ 3: ATTACK (клип 2)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerAttackStateJob : IJobEntity
{
    public float DeltaTime;
    public bool IsMoving;

    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerIdleState> IdleLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerRunState> RunLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<PlayerAttackState> attackState,
        OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim)
    {
        if (!anim.Clips.IsCreated || anim.Clips.Value.clips.Length <= 2)
        {
            var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
            StateMachineUtility.SwitchState(attackState, idleState);
            return;
        }

        anim.Time += DeltaTime;
        ref var clip = ref anim.Clips.Value.clips[2];

        // Проигрываем анимацию удара до конца, затем возвращаемся в Idle или Run
        if (anim.Time >= clip.duration)
        {
            anim.Time = 0f;
            if (IsMoving)
            {
                var runState = RunLookup.GetEnabledRefRW<PlayerRunState>(entity);
                StateMachineUtility.SwitchState(attackState, runState);
            }
            else
            {
                var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
                StateMachineUtility.SwitchState(attackState, idleState);
            }
            return;
        }

        clip.SamplePose(ref skeleton, anim.Time, 1f);
        skeleton.EndSamplingAndSync();
    }
}