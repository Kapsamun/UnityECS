using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(EnemyStateMachineSystem))]
[BurstCompile]
public partial struct FlowFieldSystem : ISystem
{
    private const int GridWidth = 50;
    private const int GridHeight = 50;
    private const float CellSize = 2.0f;  // Сетка 100x100 метров
    private const float OriginX = -50f;
    private const float OriginZ = -50f;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PhysicsWorldSingleton>();
        state.RequireForUpdate<PlayerTag>();

        var gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(gridEntity, new FlowFieldGrid
        {
            Width = GridWidth,
            Height = GridHeight,
            CellSize = CellSize,
            Origin = new float3(OriginX, 0, OriginZ),
            LastTargetIndex = -1,
            ObstaclesBaked = false
        });

        int totalCells = GridWidth * GridHeight;
        var dirBuffer = state.EntityManager.AddBuffer<FlowFieldDirection>(gridEntity);
        dirBuffer.ResizeUninitialized(totalCells);

        var blockedBuffer = state.EntityManager.AddBuffer<FlowFieldBlocked>(gridEntity);
        blockedBuffer.ResizeUninitialized(totalCells);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        float3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;

        var gridEntity = SystemAPI.GetSingletonEntity<FlowFieldGrid>();
        var grid = SystemAPI.GetComponentRW<FlowFieldGrid>(gridEntity);
        var blockedBuffer = SystemAPI.GetBuffer<FlowFieldBlocked>(gridEntity);

        int totalCells = GridWidth * GridHeight;

        // --- 1. СКАНИРУЕМ СТАТИЧЕСКИЕ ПРЕПЯТСТВИЯ ТОЛЬКО 1 РАЗ ---
        if (!grid.ValueRO.ObstaclesBaked)
        {
            var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
            var hits = new NativeList<DistanceHit>(Allocator.Temp);

            for (int z = 0; z < GridHeight; z++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    int index = z * GridWidth + x;
                    float3 cellCenter = new float3(
                        OriginX + (x + 0.5f) * CellSize,
                        1.0f,
                        OriginZ + (z + 0.5f) * CellSize
                    );

                    hits.Clear();
                    bool blocked = false;

                    // IgnoreTriggers игнорирует коллайдеры игрока и врагов, проверяя только твёрдые стены
                    if (collisionWorld.OverlapSphere(cellCenter, CellSize * 0.85f, ref hits,
                        CollisionFilter.Default, QueryInteraction.IgnoreTriggers))
                    {
                        if (hits.Length > 0)
                            blocked = true;
                    }

                    blockedBuffer[index] = new FlowFieldBlocked { IsBlocked = blocked };
                }
            }

            hits.Dispose();
            grid.ValueRW.ObstaclesBaked = true;
        }

        // --- 2. ЦЕЛЕВАЯ КЛЕТКА (ИГРОК) ---
        int targetX = (int)math.floor((playerPos.x - OriginX) / CellSize);
        int targetZ = (int)math.floor((playerPos.z - OriginZ) / CellSize);
        targetX = math.clamp(targetX, 0, GridWidth - 1);
        targetZ = math.clamp(targetZ, 0, GridHeight - 1);

        int targetIndex = targetZ * GridWidth + targetX;

        // Если игрок остался в той же клетке, поле направлений уже актуально — экономим ~99% CPU!
        if (targetIndex == grid.ValueRO.LastTargetIndex)
            return;

        grid.ValueRW.LastTargetIndex = targetIndex;

        var directionsBuffer = SystemAPI.GetBuffer<FlowFieldDirection>(gridEntity);
        var integrationField = new NativeArray<int>(totalCells, Allocator.Temp);

        for (int i = 0; i < totalCells; i++)
        {
            integrationField[i] = int.MaxValue;
        }
        integrationField[targetIndex] = 0;

        // --- 3. ВОЛНОВОЙ АЛГОРИТМ (BFS) ---
        var queue = new NativeQueue<int>(Allocator.Temp);
        queue.Enqueue(targetIndex);

        int4 dX = new int4(0, 0, -1, 1);
        int4 dZ = new int4(1, -1, 0, 0);

        while (!queue.IsEmpty())
        {
            int currentIndex = queue.Dequeue();
            int curX = currentIndex % GridWidth;
            int curZ = currentIndex / GridWidth;
            int currentCost = integrationField[currentIndex];

            for (int i = 0; i < 4; i++)
            {
                int nX = curX + dX[i];
                int nZ = curZ + dZ[i];

                if (nX >= 0 && nX < GridWidth && nZ >= 0 && nZ < GridHeight)
                {
                    int neighborIndex = nZ * GridWidth + nX;
                    if (!blockedBuffer[neighborIndex].IsBlocked)
                    {
                        int newCost = currentCost + 1;
                        if (newCost < integrationField[neighborIndex])
                        {
                            integrationField[neighborIndex] = newCost;
                            queue.Enqueue(neighborIndex);
                        }
                    }
                }
            }
        }
        queue.Dispose();

        // --- 4. РАСЧЕТ ПОЛЯ ВЕКТОРОВ ---
        for (int z = 0; z < GridHeight; z++)
        {
            for (int x = 0; x < GridWidth; x++)
            {
                int index = z * GridWidth + x;

                if (x == targetX && z == targetZ)
                {
                    directionsBuffer[index] = new FlowFieldDirection { Direction = float2.zero };
                    continue;
                }

                bool selfBlocked = blockedBuffer[index].IsBlocked;
                int minCost = selfBlocked ? int.MaxValue : integrationField[index];
                float2 bestDir = float2.zero;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;

                        int nX = x + dx;
                        int nZ = z + dz;

                        if (nX < 0 || nX >= GridWidth || nZ < 0 || nZ >= GridHeight)
                            continue;

                        int neighborIndex = nZ * GridWidth + nX;
                        if (blockedBuffer[neighborIndex].IsBlocked)
                            continue;

                        if (!selfBlocked && dx != 0 && dz != 0)
                        {
                            int side1 = z * GridWidth + (x + dx);
                            int side2 = (z + dz) * GridWidth + x;
                            if (blockedBuffer[side1].IsBlocked || blockedBuffer[side2].IsBlocked)
                                continue;
                        }

                        if (integrationField[neighborIndex] < minCost)
                        {
                            minCost = integrationField[neighborIndex];
                            bestDir = new float2(dx, dz);
                        }
                    }
                }

                if (math.lengthsq(bestDir) > 0.001f)
                {
                    bestDir = math.normalize(bestDir);
                }

                directionsBuffer[index] = new FlowFieldDirection { Direction = bestDir };
            }
        }

        integrationField.Dispose();
    }
}