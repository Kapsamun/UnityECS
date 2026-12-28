using Unity.Entities;

public enum PowerUpType : byte
{
    Heal = 0,        // +50 HP (зелёный)
    SpeedBoost = 1,  // +45% к скорости на 8 сек (голубой)
    AttackBoost = 2  // +45% к радиусу атаки и быстрее перезарядка на 8 сек (золотой)
}

public struct PowerUpData : IComponentData
{
    public PowerUpType Type;
    public float Value;
    public float Duration;
    public float LifeTime;
}

public struct PlayerBuffs : IComponentData
{
    public float BaseSpeed;
    public float BaseAttackRadius;
    public float BaseAttackCooldown;
    public float SpeedBoostTimer;
    public float AttackBoostTimer;
    public bool Initialized;
}

public struct PowerUpSpawnerState : IComponentData
{
    public float Timer;
    public float Interval;
}