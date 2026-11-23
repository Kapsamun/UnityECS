using Unity.Entities;

public interface IStateTag { }

public struct EnemyIdleState : IComponentData, IEnableableComponent, IStateTag { }

public struct EnemyChaseState : IComponentData, IEnableableComponent, IStateTag { }

public struct EnemyAttackState : IComponentData, IEnableableComponent, IStateTag { }


public struct EnemyAttackData : IComponentData
{
    public float Damage;    // Урон за один удар 
    public float Cooldown;  // Кулдаун между ударами
    public float Timer;     // Текущий таймер отката
    public float Radius;    // Радиус атаки 
}