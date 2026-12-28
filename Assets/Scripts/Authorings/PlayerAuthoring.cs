using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class PlayerAuthoring : MonoBehaviour
{
    [Header("Characteristics")]
    public float Health = 200f;
    public float Speed = 9f;

    [Header("Attack Settings")]
    public float AttackRadius = 6.5f;
    public float AttackDamage = 40f;
    public float AttackCooldown = 0.25f;
}

public class PlayerAuthoringBaker : Baker<PlayerAuthoring>
{
    public override void Bake(PlayerAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new Health
        {
            Current = authoring.Health > 0 ? authoring.Health : 200f,
            Max = authoring.Health > 0 ? authoring.Health : 200f
        });
        AddComponent(entity, new MoveSpeed { Value = authoring.Speed > 0 ? authoring.Speed : 9f });
        AddComponent(entity, new Velocity { Value = float3.zero });

        float radius = authoring.AttackRadius > 0 ? authoring.AttackRadius : 6.5f;
        float damage = authoring.AttackDamage > 0 ? authoring.AttackDamage : 40f;
        float cooldown = authoring.AttackCooldown > 0 ? authoring.AttackCooldown : 0.25f;

        AddComponent(entity, new AttackRadius
        {
            Value = radius,
            Damage = damage,
            Cooldown = cooldown,
            Timer = 0f,
            JustAttacked = false
        });

        AddComponent<PlayerTag>(entity);
    }
}