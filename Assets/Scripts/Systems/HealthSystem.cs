using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(MovementSystem))]
[BurstCompile]
public partial struct HealthSystem : ISystem
{
    private EntityQuery _query;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _query = SystemAPI.QueryBuilder()
            .WithAll<Health>()
            .WithNone<DeadTag>()
            .Build();

        state.RequireForUpdate(_query);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        var job = new HealthJob
        {
            ECB = ecb,
            ChildLookup = SystemAPI.GetBufferLookup<Child>(true)
        };

        state.Dependency = job.ScheduleParallel(_query, state.Dependency);
    }
}

[BurstCompile]
public partial struct HealthJob : IJobEntity
{
    public EntityCommandBuffer.ParallelWriter ECB;
    [ReadOnly] public BufferLookup<Child> ChildLookup;

    public void Execute([ChunkIndexInQuery] int chunkIndex, Entity entity, in Health health)
    {
        if (health.Current <= 0f)
        {
            ECB.AddComponent<DeadTag>(chunkIndex, entity);

            // Собираем и удаляем сущность вместе со всеми её дочерними объектами (скелет, меши)
            var toDestroy = new NativeList<Entity>(Allocator.Temp);
            toDestroy.Add(entity);

            for (int i = 0; i < toDestroy.Length; i++)
            {
                Entity current = toDestroy[i];
                if (ChildLookup.HasBuffer(current))
                {
                    var children = ChildLookup[current];
                    for (int c = 0; c < children.Length; c++)
                    {
                        toDestroy.Add(children[c].Value);
                    }
                }
                ECB.DestroyEntity(chunkIndex, current);
            }

            toDestroy.Dispose();
        }
    }
}