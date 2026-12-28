using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class EnemyAuthoring : MonoBehaviour
{
    [Header("Characteristics")]
    public float Health = 30f;
    public float Speed = 2.6f;

    [Header("Attack Settings")]
    public float AttackRadius = 1.4f;
    public float AttackDamage = 5f;
    public float AttackCooldown = 1.0f;
    public float ContactDamage = 0.5f;
}

public class EnemyAuthoringBaker : Baker<EnemyAuthoring>
{
    public override void Bake(EnemyAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new Health
        {
            Current = authoring.Health,
            Max = authoring.Health
        });
        AddComponent(entity, new MoveSpeed { Value = authoring.Speed > 0 ? authoring.Speed : 2.6f });
        AddComponent(entity, new Velocity { Value = float3.zero });
        AddComponent(entity, new TargetPosition { Value = float3.zero });
        AddComponent(entity, new ContactDamage
        {
            Value = authoring.ContactDamage > 0 ? authoring.ContactDamage : 0.5f
        });

        AddComponent(entity, new EnemyAttackData
        {
            Radius = authoring.AttackRadius > 0 ? authoring.AttackRadius : 1.4f,
            Damage = authoring.AttackDamage > 0 ? authoring.AttackDamage : 5f,
            Cooldown = authoring.AttackCooldown > 0 ? authoring.AttackCooldown : 1.0f,
            Timer = 0f
        });

        AddComponent<EnemyTag>(entity);

        AddComponent(entity, new EnemyIdleState());
        AddComponent(entity, new EnemyChaseState());
        AddComponent(entity, new EnemyAttackState());

        SetComponentEnabled<EnemyIdleState>(entity, false);
        SetComponentEnabled<EnemyChaseState>(entity, true);
        SetComponentEnabled<EnemyAttackState>(entity, false);
    }
}