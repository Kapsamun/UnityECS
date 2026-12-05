using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class EnemyAuthoring : MonoBehaviour
{
    [Header("Characteristics")]
    public float Health = 30f;
    public float Speed = 3.5f;

    [Header("Attack Settings")]
    public float AttackRadius = 1.4f;   // Дистанция, с которой враг бьет игрока
    public float AttackDamage = 10f;    // Урон за один удар
    public float AttackCooldown = 1.0f; // Удар раз в 1 секунду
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
        AddComponent(entity, new MoveSpeed { Value = authoring.Speed });
        AddComponent(entity, new Velocity { Value = float3.zero });
        AddComponent(entity, new TargetPosition { Value = float3.zero });

        // Запекаем параметры периодической атаки
        AddComponent(entity, new EnemyAttackData
        {
            Radius = authoring.AttackRadius > 0 ? authoring.AttackRadius : 1.4f,
            Damage = authoring.AttackDamage > 0 ? authoring.AttackDamage : 15f,
            Cooldown = authoring.AttackCooldown > 0 ? authoring.AttackCooldown : 1.0f,
            Timer = 0f
        });

        AddComponent<EnemyTag>(entity);

        // State Machine на Enableable компонентах
        AddComponent(entity, new EnemyIdleState());
        AddComponent(entity, new EnemyChaseState());
        AddComponent(entity, new EnemyAttackState());

        SetComponentEnabled<EnemyIdleState>(entity, false);
        SetComponentEnabled<EnemyChaseState>(entity, true); // стартовое состояние - погоня
        SetComponentEnabled<EnemyAttackState>(entity, false);
    }
}