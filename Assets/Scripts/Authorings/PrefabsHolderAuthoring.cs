using Unity.Entities;
using UnityEngine;

/// <summary>
/// Authoring для Singleton-хранилища префабов.
/// </summary>
public class PrefabsHolderAuthoring : MonoBehaviour
{
    [Tooltip("Префаб врага (GameObject с EnemyAuthoring)")]
    public GameObject EnemyPrefab;

    [Tooltip("Запасной префаб бонуса (если отдельные зелья не заданы)")]
    public GameObject PowerUpPrefab;

    [Header("3D-зелья для бонусов")]
    [Tooltip("Зелье лечения (+50 HP)")]
    public GameObject HealPotionPrefab;

    [Tooltip("Зелье ускорения (+45% скорости)")]
    public GameObject SpeedPotionPrefab;

    [Tooltip("Зелье ярости (больше радиус и быстрее атака)")]
    public GameObject AttackPotionPrefab;
}

public class PrefabsHolderAuthoringBaker : Baker<PrefabsHolderAuthoring>
{
    public override void Bake(PrefabsHolderAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new PrefabsHolder
        {
            EnemyPrefab = authoring.EnemyPrefab != null
                ? GetEntity(authoring.EnemyPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null,
            PowerUpPrefab = authoring.PowerUpPrefab != null
                ? GetEntity(authoring.PowerUpPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null,
            HealPotionPrefab = authoring.HealPotionPrefab != null
                ? GetEntity(authoring.HealPotionPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null,
            SpeedPotionPrefab = authoring.SpeedPotionPrefab != null
                ? GetEntity(authoring.SpeedPotionPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null,
            AttackPotionPrefab = authoring.AttackPotionPrefab != null
                ? GetEntity(authoring.AttackPotionPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null
        });
    }
}