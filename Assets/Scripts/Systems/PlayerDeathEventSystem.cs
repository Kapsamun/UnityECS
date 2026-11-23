using Unity.Entities;
using UnityEngine;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyStateMachineSystem))] 
[UpdateBefore(typeof(HealthSystem))]       
public partial struct PlayerDeathEventSystem : ISystem
{
    private bool _gameOverTriggered;

    public void OnCreate(ref SystemState state)
    {
        _gameOverTriggered = false;

    }

    public void OnUpdate(ref SystemState state)
    {
        if (_gameOverTriggered)
            return;

        bool isPlayerDead = false;

        if (SystemAPI.TryGetSingletonEntity<PlayerTag>(out Entity playerEntity))
        {
            var health = SystemAPI.GetComponentRO<Health>(playerEntity);
            if (health.ValueRO.Current <= 0f)
            {
                isPlayerDead = true;
            }
        }
        else
        {
            isPlayerDead = true;
        }

        if (isPlayerDead)
        {
            _gameOverTriggered = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowGameOver();
            }

            state.Enabled = false;
        }
    }
}