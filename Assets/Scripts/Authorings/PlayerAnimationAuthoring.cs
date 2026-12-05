using Latios.Authoring;
using Latios.Kinemation;
using Latios.Kinemation.Authoring;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationAuthoring : MonoBehaviour
{
    [Tooltip("Анимация покоя (индекс 0)")]
    public AnimationClip IdleClip;

    [Tooltip("Анимация бега (индекс 1)")]
    public AnimationClip RunClip;

    [Tooltip("Анимация атаки (индекс 2)")]
    public AnimationClip AttackClip;
}

public class PlayerAnimationBaker : Baker<PlayerAnimationAuthoring>
{
    public override void Bake(PlayerAnimationAuthoring authoring)
    {
        var animator = GetComponent<Animator>();
        if (animator == null || authoring.IdleClip == null || authoring.RunClip == null)
            return;

        int clipCount = authoring.AttackClip != null ? 3 : 2;
        var clips = new NativeArray<SkeletonClipConfig>(clipCount, Allocator.Temp);

        clips[0] = new SkeletonClipConfig
        {
            clip = authoring.IdleClip,
            settings = SkeletonClipCompressionSettings.kDefaultSettings
        };
        clips[1] = new SkeletonClipConfig
        {
            clip = authoring.RunClip,
            settings = SkeletonClipCompressionSettings.kDefaultSettings
        };

        if (authoring.AttackClip != null)
        {
            clips[2] = new SkeletonClipConfig
            {
                clip = authoring.AttackClip,
                settings = SkeletonClipCompressionSettings.kDefaultSettings
            };
        }

        var handle = this.RequestCreateBlobAsset(animator, clips);
        clips.Dispose();

        var entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity, new PlayerAnimationBakeHandle { Handle = handle });
        AddComponent(entity, new PlayerAnimationClips { Time = 0f });

        // Добавляем State Machine на Enableable-компонентах
        AddComponent(entity, new PlayerIdleState());
        AddComponent(entity, new PlayerRunState());
        AddComponent(entity, new PlayerAttackState());

        // Начальное состояние — Idle
        SetComponentEnabled<PlayerIdleState>(entity, true);
        SetComponentEnabled<PlayerRunState>(entity, false);
        SetComponentEnabled<PlayerAttackState>(entity, false);
    }
}