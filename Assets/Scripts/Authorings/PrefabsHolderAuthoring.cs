using Unity.Entities;
using UnityEngine;

/// <summary>
/// Authoring для Singleton-хранилища префабов.
/// </summary>
public class PrefabsHolderAuthoring : MonoBehaviour
{
    [Tooltip("Префаб врага (GameObject с EnemyAuthoring)")]
    public GameObject EnemyPrefab;

    [Tooltip("Префаб бонуса/усилителя (GameObject с PowerUpAuthoring)")]
    public GameObject PowerUpPrefab;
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
                : Entity.Null
        });
    }
}