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
    private int _frameCounter;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
        _frameCounter = 0;
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        _frameCounter++;

        float3 velocity = SystemAPI.GetComponentRO<Velocity>(playerEntity).ValueRO.Value;
        bool isMoving = math.lengthsq(velocity) > 0.01f;
        bool justAttacked = SystemAPI.GetComponentRO<AttackRadius>(playerEntity).ValueRO.JustAttacked;
        float dt = SystemAPI.Time.DeltaTime;

        var idleJob = new PlayerIdleStateJob
        {
            DeltaTime = dt,
            FrameCounter = _frameCounter,
            IsMoving = isMoving,
            JustAttacked = justAttacked,
            RunLookup = SystemAPI.GetComponentLookup<PlayerRunState>(false),
            AttackLookup = SystemAPI.GetComponentLookup<PlayerAttackState>(false)
        };
        state.Dependency = idleJob.ScheduleParallel(state.Dependency);

        var runJob = new PlayerRunStateJob
        {
            DeltaTime = dt,
            FrameCounter = _frameCounter,
            IsMoving = isMoving,
            JustAttacked = justAttacked,
            IdleLookup = SystemAPI.GetComponentLookup<PlayerIdleState>(false),
            AttackLookup = SystemAPI.GetComponentLookup<PlayerAttackState>(false)
        };
        state.Dependency = runJob.ScheduleParallel(state.Dependency);

        var attackJob = new PlayerAttackStateJob
        {
            DeltaTime = dt,
            FrameCounter = _frameCounter,
            IsMoving = isMoving,
            IdleLookup = SystemAPI.GetComponentLookup<PlayerIdleState>(false),
            RunLookup = SystemAPI.GetComponentLookup<PlayerRunState>(false)
        };
        state.Dependency = attackJob.ScheduleParallel(state.Dependency);
    }
}

// -------------------------------------------------------------
// Œ¡Ÿ»… BURST-’≈Àœ≈– ƒÀﬂ œÀ¿¬Õ€’ œ≈–≈’ŒƒŒ¬ (INERTIAL BLEND)
// -------------------------------------------------------------
[BurstCompile]
public static class PlayerAnimationHelper
{
    public const float DefaultBlendDuration = 0.5f;

    [BurstCompile]
    public static void StartTransition(
        ref PlayerAnimationClips anim,
        int frameCounter,
        float blendDuration = DefaultBlendDuration)
    {
        anim.Time = 0f;
        anim.BlendDuration = blendDuration;
        anim.BlendElapsed = 0f;
        anim.IsBlending = true;
        anim.NeedsStartBlend = true;
        anim.LastTransitionFrame = frameCounter;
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

        // 1. —Ì‡˜‡Î‡ Ò˝ÏÔÎËÛÂÏ ÕŒ¬€… ÍÎËÔ (‚ previousLocals Â˘∏ ÎÂÊËÚ ÒÚ‡˚È ÍÎËÔ!)
        clip.SamplePose(ref skeleton, sampleTime, 1f);

        // 2. —‡ÁÛ ÔÓÒÎÂ SamplePose Á‡ÔÛÒÍ‡ÂÏ StartNewInertialBlend ÏÂÊ‰Û ÒÚ‡˚Ï Ë ÌÓ‚˚Ï ÍÎËÔÓÏ
        if (anim.NeedsStartBlend)
        {
            float safeDt = math.max(deltaTime, 0.0001f);
            skeleton.StartNewInertialBlend(safeDt, anim.BlendDuration + safeDt);
            anim.NeedsStartBlend = false;
        }

        // 3. œËÏÂÌˇÂÏ ÔÎ‡‚ÌÓÂ ËÌÂˆËÓÌÌÓÂ ÒÏÂ¯Ë‚‡ÌËÂ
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
// —Œ—“ŒﬂÕ»≈ 1: IDLE (ÍÎËÔ 0)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerIdleStateJob : IJobEntity
{
    public float DeltaTime;
    public int FrameCounter;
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
        if (!anim.Clips.IsCreated || anim.LastTransitionFrame == FrameCounter)
            return;

        if (JustAttacked && anim.Clips.Value.clips.Length > 2)
        {
            PlayerAnimationHelper.StartTransition(ref anim, FrameCounter, 0.25f);
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(idleState, attackState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 2, DeltaTime, false);
            return;
        }

        if (IsMoving)
        {
            PlayerAnimationHelper.StartTransition(ref anim, FrameCounter);
            var runState = RunLookup.GetEnabledRefRW<PlayerRunState>(entity);
            StateMachineUtility.SwitchState(idleState, runState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 1, DeltaTime, true);
            return;
        }

        PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 0, DeltaTime, true);
    }
}

// -------------------------------------------------------------
// —Œ—“ŒﬂÕ»≈ 2: RUN (ÍÎËÔ 1)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerRunStateJob : IJobEntity
{
    public float DeltaTime;
    public int FrameCounter;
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
        if (!anim.Clips.IsCreated || anim.LastTransitionFrame == FrameCounter)
            return;

        if (JustAttacked && anim.Clips.Value.clips.Length > 2)
        {
            PlayerAnimationHelper.StartTransition(ref anim, FrameCounter, 0.25f);
            var attackState = AttackLookup.GetEnabledRefRW<PlayerAttackState>(entity);
            StateMachineUtility.SwitchState(runState, attackState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 2, DeltaTime, false);
            return;
        }

        if (!IsMoving)
        {
            PlayerAnimationHelper.StartTransition(ref anim, FrameCounter);
            var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
            StateMachineUtility.SwitchState(runState, idleState);
            PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 0, DeltaTime, true);
            return;
        }

        PlayerAnimationHelper.SampleClip(ref skeleton, ref anim, 1, DeltaTime, true);
    }
}

// -------------------------------------------------------------
// —Œ—“ŒﬂÕ»≈ 3: ATTACK (ÍÎËÔ 2)
// -------------------------------------------------------------
[BurstCompile]
public partial struct PlayerAttackStateJob : IJobEntity
{
    public float DeltaTime;
    public int FrameCounter;
    public bool IsMoving;

    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerIdleState> IdleLookup;
    [NativeDisableParallelForRestriction] public ComponentLookup<PlayerRunState> RunLookup;

    public void Execute(
        Entity entity,
        EnabledRefRW<PlayerAttackState> attackState,
        OptimizedSkeletonAspect skeleton,
        ref PlayerAnimationClips anim)
    {
        if (!anim.Clips.IsCreated || anim.LastTransitionFrame == FrameCounter)
            return;

        if (anim.Clips.Value.clips.Length <= 2)
        {
            var idleState = IdleLookup.GetEnabledRefRW<PlayerIdleState>(entity);
            StateMachineUtility.SwitchState(attackState, idleState);
            return;
        }

        ref var clip = ref anim.Clips.Value.clips[2];

        if (anim.Time + DeltaTime >= clip.duration)
        {
            PlayerAnimationHelper.StartTransition(ref anim, FrameCounter);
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