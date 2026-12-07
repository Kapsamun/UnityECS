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
// ОБЩИЙ BURST-ХЕЛПЕР ДЛЯ ПЛАВНЫХ ПЕРЕХОДОВ (INERTIAL BLEND)
// -------------------------------------------------------------
[BurstCompile]
public static class PlayerAnimationHelper
{
    public const float DefaultBlendDuration = 0.2f;

    [BurstCompile]
    public static void StartTransition(
        ref OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim,
        int prevClipIndex,
        bool prevLoop,
        float deltaTime,
        float blendDuration = DefaultBlendDuration)
    {
        // Сэмплируем последний кадр предыдущего клипа, чтобы зафиксировать инерцию костей
        ref var prevClip = ref anim.Clips.Value.clips[prevClipIndex];
        float prevTime = prevLoop
            ? prevClip.LoopToClipTime(anim.Time)
            : math.min(anim.Time, prevClip.duration);

        prevClip.SamplePose(ref skeleton, prevTime, 1f);
        skeleton.StartNewInertialBlend(math.max(deltaTime, 0.0001f), blendDuration);

        anim.Time = 0f;
        anim.BlendDuration = blendDuration;
        anim.BlendElapsed = 0f;
        anim.IsBlending = true;
    }

    [BurstCompile]
    public static void SampleClip(
        ref OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim,
        int clipIndex,
        float deltaTime,
        bool loop)
    {
        anim.Time += deltaTime;
        ref var clip = ref anim.Clips.Value.clips[clipIndex];

        float sampleTime = loop
            ? clip.LoopToClipTime(anim.Time)
            : math.min(anim.Time, clip.duration);

        clip.SamplePose(ref skeleton, sampleTime, 1f);

        // Если активен плавный переход — накладываем инерционное смешивание
        if (anim.IsBlending)
        {
            anim.BlendElapsed += deltaTime;
            skeleton.InertialBlend(anim.BlendElapsed);

            if (anim.BlendElapsed >= anim.BlendDuration)
                anim.IsBlending = false;
        }

        skeleton.EndSamplingAndSync();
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
            PlayerAnimationHelper.StartTransition(ref skeleton, ref anim, 0, true, DeltaTime, 0.1f);
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(idleState, attackState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 2, DeltaTime, false);
            return;
        }

        if (IsMoving)
        {
            PlayerAnimationHelper.StartTransition(ref skeleton, ref anim, 0, true, DeltaTime);
            var runState = RunLookup.GetEnabledRefRW<PlayerRunState>(entity);
            StateMachineUtility.SwitchState(idleState, runState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 1, DeltaTime, true);
            return;
        }

        PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 0, DeltaTime, true);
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
            PlayerAnimationHelper.StartTransition(ref skeleton, ref anim, 1, true, DeltaTime, 0.1f);
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(runState, attackState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 2, DeltaTime, false);
            return;
        }

        if (!IsMoving)
        {
            PlayerAnimationHelper.StartTransition(ref skeleton, ref anim, 1, true, DeltaTime);
            var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
            StateMachineUtility.SwitchState(runState, idleState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 0, DeltaTime, true);
            return;
        }

        PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 1, DeltaTime, true);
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

        ref var clip = ref anim.Clips.Value.clips[2];

        // Если анимация атаки завершилась -> плавно переходим в Run или Idle
        if (anim.Time + DeltaTime >= clip.duration)
        {
            PlayerAnimationHelper.StartTransition(ref skeleton, ref anim, 2, false, DeltaTime);
            if (IsMoving)
            {
                var runState = RunLookup.GetEnabledRefRW<PlayerRunState>(entity);
                StateMachineUtility.SwitchState(attackState, runState);
                PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 1, DeltaTime, true);
            }
            else
            {
                var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
                StateMachineUtility.SwitchState(attackState, idleState);
                PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 0, DeltaTime, true);
            }
            return;
        }

        PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 2, DeltaTime, false);
    }
}