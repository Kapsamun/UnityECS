using Unity.Entities;

public interface IStateTag { }

// --- Состояния Врагов ---
public struct EnemyIdleState : IComponentData, IEnableableComponent, IStateTag { }
public struct EnemyChaseState : IComponentData, IEnableableComponent, IStateTag { }
public struct EnemyAttackState : IComponentData, IEnableableComponent, IStateTag { }

public struct EnemyAttackData : IComponentData
{
    public float Damage;
    public float Cooldown;
    public float Timer;
    public float Radius;
}

// --- Состояния Игрока ---
public struct PlayerIdleState : IComponentData, IEnableableComponent, IStateTag { }
public struct PlayerRunState : IComponentData, IEnableableComponent, IStateTag { }
public struct PlayerAttackState : IComponentData, IEnableableComponent, IStateTag { }