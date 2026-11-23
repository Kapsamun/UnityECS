using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(EnemyStateMachineSystem))]
[BurstCompile]
public partial struct FlowFieldSystem : ISystem
{
    private const int GridWidth = 25;
    private const int GridHeight = 25;
    private const float CellSize = 2f; // Сетка 50x50 метров (от -25 до +25)
    private const float OriginX = -25f;
    private const float OriginZ = -25f;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();

        // Создаем синглтон сетки, если его еще нет
        var gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(gridEntity, new FlowFieldGrid
        {
            Width = GridWidth,
            Height = GridHeight,
            CellSize = CellSize,
            Origin = new float3(OriginX, 0, OriginZ)
        });

        // Создаем буфер векторов для всех клеток
        var buffer = state.EntityManager.AddBuffer<FlowFieldDirection>(gridEntity);
        buffer.ResizeUninitialized(GridWidth * GridHeight);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
            return;

        float3 playerPos = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position;

        // Определяем, в какой клетке сетки стоит игрок (цель)
        int targetX = (int)math.floor((playerPos.x - OriginX) / CellSize);
        int targetZ = (int)math.floor((playerPos.z - OriginZ) / CellSize);

        targetX = math.clamp(targetX, 0, GridWidth - 1);
        targetZ = math.clamp(targetZ, 0, GridHeight - 1);

        var gridEntity = SystemAPI.GetSingletonEntity<FlowFieldGrid>();
        var directionsBuffer = SystemAPI.GetBuffer<FlowFieldDirection>(gridEntity);

        // Расчет поля направлений Flow Field: для каждой клетки определяем вектор к целевой клетке игрока
        for (int z = 0; z < GridHeight; z++)
        {
            for (int x = 0; x < GridWidth; x++)
            {
                int index = z * GridWidth + x;
                float2 dir = float2.zero;

                if (x != targetX || z != targetZ)
                {
                    float2 toTarget = new float2(targetX - x, targetZ - z);
                    dir = math.normalize(toTarget);
                }

                directionsBuffer[index] = new FlowFieldDirection { Direction = dir };
            }
        }
    }
}