using System.Runtime.InteropServices;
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
    [MarshalAs(UnmanagedType.U1)] public bool IsBlending;
    [MarshalAs(UnmanagedType.U1)] public bool NeedsStartBlend;
    public int LastTransitionFrame;
}

[BakingType]
public struct PlayerAnimationBakeHandle : IComponentData
{
    public SmartBlobberHandle<SkeletonClipSetBlob> Handle;
}