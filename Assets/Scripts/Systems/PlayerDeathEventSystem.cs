using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(MovementSystem))] // Выполняется ПОСЛЕ урона и движения
[UpdateBefore(typeof(HealthSystem))]   // И строго ДО того, как HealthSystem уничтожит игрока
public partial struct PlayerDeathEventSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        // Система не запустится, пока игрок не появится на сцене (защита от открытия меню на старте)
        state.RequireForUpdate<PlayerTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        foreach (var health in SystemAPI.Query<RefRO<Health>>().WithAll<PlayerTag>())
        {
            // Игрок погибает только при 0 или отрицательном здоровье
            if (health.ValueRO.Current <= 0f)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ShowGameOver();
                }

                // Отключаем систему, чтобы событие сработало ровно один раз
                state.Enabled = false;
                break;
            }
        }
    }
}