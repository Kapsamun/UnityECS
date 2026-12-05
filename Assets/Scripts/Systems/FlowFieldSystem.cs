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
    private const int GridWidth = 40;
    private const int GridHeight = 40;
    private const float CellSize = 1.5f; 
    private const float OriginX = -30f;
    private const float OriginZ = -30f;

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
            Origin = new float3(OriginX, 0, OriginZ)
        });

        var buffer = state.EntityManager.AddBuffer<FlowFieldDirection>(gridEntity);
        buffer.ResizeUninitialized(GridWidth * GridHeight); //сразу выделяет память ровно, чтобы каждый кадр потом не тратить время на расширение массива, а просто перезаписывать готовые ячейки.
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        float3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;

        var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        var playerLookup = SystemAPI.GetComponentLookup<PlayerTag>(true);
        var enemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true);

        var gridEntity = SystemAPI.GetSingletonEntity<FlowFieldGrid>();
        var directionsBuffer = SystemAPI.GetBuffer<FlowFieldDirection>(gridEntity);

        int totalCells = GridWidth * GridHeight;
        var isBlocked = new NativeArray<bool>(totalCells, Allocator.Temp);
        var integrationField = new NativeArray<int>(totalCells, Allocator.Temp);

        for (int i = 0; i < totalCells; i++)
        {
            integrationField[i] = int.MaxValue;
        }

        var filter = new CollisionFilter
        {
            BelongsTo = ~0u,
            CollidesWith = ~0u,
            GroupIndex = 0
        };

        var hits = new NativeList<DistanceHit>(Allocator.Temp);

        // --- 1. СКАНИРОВАНИЕ ПРЕПЯТСТВИЙ ---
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
                // Было:
                // if (collisionWorld.OverlapSphere(cellCenter, CellSize * 0.4f, ref hits, filter))

                // Стало (учитываем габариты врага, чтобы он не цеплял края кубов):
                if (collisionWorld.OverlapSphere(cellCenter, CellSize * 0.65f, ref hits, filter))
                {
                    for (int h = 0; h < hits.Length; h++)
                    {
                        Entity hitEntity = hits[h].Entity;
                        if (!playerLookup.HasComponent(hitEntity) && !enemyLookup.HasComponent(hitEntity))
                        {
                            isBlocked[index] = true;
                            break;
                        }
                    }
                }
            }
        }
        hits.Dispose();

        // --- 2. ЦЕЛЕВАЯ КЛЕТКА (ИГРОК) ---
        int targetX = (int)math.floor((playerPos.x - OriginX) / CellSize);
        int targetZ = (int)math.floor((playerPos.z - OriginZ) / CellSize);
        targetX = math.clamp(targetX, 0, GridWidth - 1);
        targetZ = math.clamp(targetZ, 0, GridHeight - 1);

        int targetIndex = targetZ * GridWidth + targetX;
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
                    if (!isBlocked[neighborIndex])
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

                // Если клетка заблокирована — ищем ближайшего свободного соседа, чтобы вывести врага наружу, а не стопорить
                int minCost = isBlocked[index] ? int.MaxValue : integrationField[index];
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
                        if (isBlocked[neighborIndex])
                            continue;

                        // Запрещаем срезать угол по диагонали, если хотя бы одна из прилегающих прямых клеток занята кубом
                        if (!isBlocked[index] && dx != 0 && dz != 0)
                        {
                            int side1 = z * GridWidth + (x + dx);
                            int side2 = (z + dz) * GridWidth + x;
                            if (isBlocked[side1] || isBlocked[side2])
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

        isBlocked.Dispose();
        integrationField.Dispose();
    }
}