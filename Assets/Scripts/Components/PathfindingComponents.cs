using Unity.Entities;
using Unity.Mathematics;

public struct FlowFieldGrid : IComponentData
{
    public int Width;         // Количество клеток по X
    public int Height;        // Количество клеток по Z
    public float CellSize;    // Размер одной клетки (в метрах)
    public float3 Origin;     // Мировой угол сетки (минимум X, Z)
}

/// <summary>
/// Буфер векторов направлений: размер Width * Height
/// </summary>
[InternalBufferCapacity(625)]
public struct FlowFieldDirection : IBufferElementData
{
    public float2 Direction; // Направление движения (X, Z)
}