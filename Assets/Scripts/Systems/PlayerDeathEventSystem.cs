using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(MovementSystem))]
[UpdateBefore(typeof(HealthSystem))]   
public partial struct PlayerDeathEventSystem : ISystem
{
    private bool _gameOverFired;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
        _gameOverFired = false;
    }

    public void OnUpdate(ref SystemState state)
    {
        foreach (var health in SystemAPI.Query<RefRO<Health>>().WithAll<PlayerTag>())
        {
            if (health.ValueRO.Current <= 0f)
            {
               
                if (!_gameOverFired)
                {
                    _gameOverFired = true;

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.ShowGameOver();
                    }
                }
            }
            else
            {
                
                _gameOverFired = false;
            }
        }
    }
}