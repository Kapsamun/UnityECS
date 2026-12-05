using Latios.Authoring;
using Latios.Kinemation;
using Unity.Entities;

public struct PlayerAnimationClips : IComponentData
{
    public BlobAssetReference<SkeletonClipSetBlob> Clips;
    public float Time;
}

[BakingType]
public struct PlayerAnimationBakeHandle : IComponentData
{
    public SmartBlobberHandle<SkeletonClipSetBlob> Handle;
}