using Unity.Entities;
using Unity.Mathematics;

/// <summary>
/// Синглтон параметров навигационной сетки
/// </summary>
public struct FlowFieldGrid : IComponentData
{
    public int Width;         // 40 клеток
    public int Height;        // 40 клеток
    public float CellSize;    // 1.5 метра
    public float3 Origin;     // Мировой угол сетки (-30, 0, -30)
}

/// <summary>
/// Буфер векторов направлений для каждой клетки
/// </summary>
[InternalBufferCapacity(0)]
public struct FlowFieldDirection : IBufferElementData
{
    public float2 Direction; // Направление движения из клетки
}