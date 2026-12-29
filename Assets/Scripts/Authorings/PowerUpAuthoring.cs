using Unity.Entities;
using UnityEngine;

public class PowerUpAuthoring : MonoBehaviour
{
    public PowerUpType Type = PowerUpType.Heal;
    public float Value = 50f;
    public float Duration = 8f;
    public float LifeTime = 25f;
}

public class PowerUpAuthoringBaker : Baker<PowerUpAuthoring>
{
    public override void Bake(PowerUpAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new PowerUpData
        {
            Type = authoring.Type,
            Value = authoring.Value,
            Duration = authoring.Duration,
            LifeTime = authoring.LifeTime
        });
    }
}