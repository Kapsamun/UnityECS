using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(HealthSystem))]
public partial struct DebugDamageSystem : ISystem
{
    private float _lastPlayerHealth;

    public void OnCreate(ref SystemState state)
    {
        _lastPlayerHealth = 100f;
    }

    public void OnUpdate(ref SystemState state)
    {
        foreach (var health in SystemAPI.Query<RefRO<Health>>().WithAll<PlayerTag>())
        {
            float current = health.ValueRO.Current;
            if (current < _lastPlayerHealth - 0.5f)
            {
                _lastPlayerHealth = current;
            }
        }

        // H — вывести текущее здоровье игрока в консоль
        if (Input.GetKeyDown(KeyCode.H))
        {
            foreach (var health in SystemAPI.Query<RefRW<Health>>().WithAll<PlayerTag>())
            {
                Debug.Log($"Player Health: {health.ValueRO.Current}");
            }
        }
    }
}