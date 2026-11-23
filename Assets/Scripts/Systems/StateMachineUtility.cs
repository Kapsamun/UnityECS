using Unity.Burst;
using Unity.Entities;

[BurstCompile]
public static class StateMachineUtility
{
    /// <summary>
    /// выключает текущее состояние и включает новое
    /// </summary>
    [BurstCompile]
    public static void SwitchState<TFrom, TTo>(EnabledRefRW<TFrom> fromTag, EnabledRefRW<TTo> toTag)
        where TFrom : unmanaged, IComponentData, IEnableableComponent, IStateTag
        where TTo : unmanaged, IComponentData, IEnableableComponent, IStateTag
    {
        fromTag.ValueRW = false;
        toTag.ValueRW = true;
    }
}