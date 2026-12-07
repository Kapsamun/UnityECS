using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(MovementSystem))]
[BurstCompile]
public partial struct PlayerInputSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // ѕровер€ем, находитс€ ли игрок сейчас в состо€нии атаки
        bool isAttacking = false;
        foreach (var _ in SystemAPI.Query<RefRO<PlayerAttackState>>())
        {
            isAttacking = true;
            break;
        }

        // ≈сли игрок атакует Ч запрещаем движение (скорость = 0)
        if (isAttacking)
        {
            foreach (var velocity in SystemAPI.Query<RefRW<Velocity>>().WithAll<PlayerTag>())
            {
                velocity.ValueRW.Value = float3.zero;
            }
            return;
        }

        float2 input = float2.zero;

        if (Input.GetKey(KeyCode.W))
            input.y += 1;
        if (Input.GetKey(KeyCode.S))
            input.y -= 1;
        if (Input.GetKey(KeyCode.A))
            input.x -= 1;
        if (Input.GetKey(KeyCode.D))
            input.x += 1;

        if (math.lengthsq(input) > 0)
            input = math.normalize(input);

        foreach (var (velocity, speed) in
                 SystemAPI.Query<RefRW<Velocity>, RefRO<MoveSpeed>>()
                          .WithAll<PlayerTag>())
        {
            velocity.ValueRW.Value = new float3(input.x, 0, input.y) * speed.ValueRO.Value;
        }
    }
}