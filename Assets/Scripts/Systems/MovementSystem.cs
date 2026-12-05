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
        float3 delta = velocity.Value * DeltaTime;
        float distSq = math.lengthsq(delta);

        if (distSq > 1e-8f)
        {
            float dist = math.sqrt(distSq);
            float3 dir = delta / dist;
            const float radius = 0.5f; // Радиус капсулы игрока/врага

            // Проверяем, есть ли впереди твёрдая стена (IgnoreTriggers пропускает врагов и самого игрока)
            if (CollisionWorld.SphereCast(transform.Position, radius, dir, dist + 0.05f,
                out ColliderCastHit hit, CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
            {
                float3 normal = hit.SurfaceNormal;
                normal.y = 0f;

                if (math.lengthsq(normal) > 0.001f)
                {
                    normal = math.normalize(normal);
                    float intoWall = math.dot(delta, normal);

                    // Убираем составляющую движения, направленную внутрь стены (скользим вдоль неё)
                    if (intoWall < 0f)
                        delta -= normal * intoWall;
                }

                // Повторная проверка для внутренних углов, чтобы не застрять между двумя стенами
                float newDistSq = math.lengthsq(delta);
                if (newDistSq > 1e-8f)
                {
                    float newDist = math.sqrt(newDistSq);
                    if (CollisionWorld.SphereCast(transform.Position, radius, delta / newDist, newDist + 0.05f,
                        out _, CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
                    {
                        delta = float3.zero;
                    }
                }
            }
        }

        transform.Position += delta;
    }
}