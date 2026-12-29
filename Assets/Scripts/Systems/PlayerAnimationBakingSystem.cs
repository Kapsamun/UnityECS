using Unity.Entities;

[WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
[UpdateInGroup(typeof(PostBakingSystemGroup))]
public partial struct PlayerAnimationBakingSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (clips, handle) in SystemAPI.Query<RefRW<PlayerAnimationClips>, RefRO<PlayerAnimationBakeHandle>>())
        {
            if (clips.ValueRO.Clips.IsCreated || !handle.ValueRO.Handle.IsValid)
                continue;

            clips.ValueRW.Clips = handle.ValueRO.Handle.Resolve(state.EntityManager);
        }
    }
}