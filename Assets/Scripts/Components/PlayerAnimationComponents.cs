using Latios.Authoring;
using Latios.Kinemation;
using Unity.Entities;

public struct PlayerAnimationClips : IComponentData
{
    public BlobAssetReference<SkeletonClipSetBlob> Clips;
    public float Time;

    // Параметры плавного перехода (Inertial Blend)
    public float BlendDuration;
    public float BlendElapsed;
    public bool IsBlending;
    public bool NeedsStartBlend;     // Флаг: нужно запустить StartNewInertialBlend после SamplePose нового клипа
    public int LastTransitionFrame;
}

[BakingType]
public struct PlayerAnimationBakeHandle : IComponentData
{
    public SmartBlobberHandle<SkeletonClipSetBlob> Handle;
}