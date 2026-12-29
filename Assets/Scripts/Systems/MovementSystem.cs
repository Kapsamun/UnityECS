using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[BurstCompile]
public partial struct MovementSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PhysicsWorldSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;

        var job = new MovementJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            CollisionWorld = collisionWorld
        };
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithNone(typeof(DeadTag))]
public partial struct MovementJob : IJobEntity
{
    public float DeltaTime;
    [ReadOnly] public CollisionWorld CollisionWorld;

    public void Execute(ref LocalTransform transform, in Velocity velocity)
    {
        // Плавный поворот персонажа и врагов по направлению движения
        float3 horizontalVel = new float3(velocity.Value.x, 0f, velocity.Value.z);
        if (math.lengthsq(horizontalVel) > 0.01f)
        {
            quaternion targetRot = quaternion.LookRotationSafe(math.normalize(horizontalVel), math.up());
            transform.Rotation = math.slerp(transform.Rotation, targetRot, math.saturate(DeltaTime * 12f));
        }

        float3 delta = velocity.Value * DeltaTime;
        if (math.lengthsq(delta) <= 1e-8f)
            return;

        float3 nextPos = transform.Position + delta;
        const float radius = 0.55f;

        var hits = new NativeList<DistanceHit>(Allocator.TempJob);

        // Проверяем все твёрдые коллайдеры (стены, скалы, заборы) в новой позиции
        if (CollisionWorld.OverlapSphere(nextPos, radius, ref hits,
            CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
        {
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit.Distance >= radius)
                    continue;

                float penetration = radius - hit.Distance;
                float3 pushNormal = new float3(hit.SurfaceNormal.x, 0f, hit.SurfaceNormal.z);

                if (math.lengthsq(pushNormal) < 0.001f)
                {
                    pushNormal = new float3(nextPos.x - hit.Position.x, 0f, nextPos.z - hit.Position.z);
                }

                if (math.lengthsq(pushNormal) > 0.0001f)
                {
                    pushNormal = math.normalize(pushNormal);
                    nextPos += pushNormal * penetration;
                }
            }
        }

        hits.Dispose();
        transform.Position = nextPos;
    }
}