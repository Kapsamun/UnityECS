using Unity.Entities;
using Unity.Mathematics;

public struct Health : IComponentData
{
    public float Current;
    public float Max;
}

public struct MoveSpeed : IComponentData
{
    public float Value;
}

public struct Velocity : IComponentData
{
    public float3 Value;
}

public struct PlayerTag : IComponentData { }

public struct EnemyTag : IComponentData { }

public struct TargetPosition : IComponentData
{
    public float3 Value;
}


public struct PrefabsHolder : IComponentData
{
    public Entity EnemyPrefab;
    public Entity PowerUpPrefab;
    public Entity HealPotionPrefab;
    public Entity SpeedPotionPrefab;
    public Entity AttackPotionPrefab;
}

public enum EnemyType : byte
{
    Basic = 0,
    Fast = 1
}

public struct WavesBlob
{
    public BlobArray<Wave> Waves;
}

/// <summary>
/// ���� �����: ����� ����� ������� + ������ ����� ������.
/// </summary>
public struct Wave
{
    public float WaitTimeBeforeWave;
    public BlobArray<EnemyInWave> Enemies;
}

/// <summary>
/// ������� ������ ������ ���� �������� � �����.
/// </summary>
public struct EnemyInWave
{
    public EnemyType EnemyType;
    public int Amount;
}

/// <summary>
/// ���������-��������� ������ �� Blob
/// </summary>
public struct WavesHolder : IComponentData
{
    public BlobAssetReference<WavesBlob> WavesReference;
}

/// <summary>
/// Runtime-��������� ����������� ���� (����� ����� �����, ������).
/// </summary>
public struct WaveState : IComponentData
{
    public int CurrentWaveIndex;
    public float Timer;
    public bool IsWaiting;      // ��� WaitTimeBeforeWave
    public bool AllWavesDone;
    public float SpawnRadius;   // ������ ������ ������ ������
}

/// <summary>
/// �����: entity ������ ���� ����������.
/// HealthSystem ������ ���, DeathSystem ���������� ����� ECB.
/// </summary>
public struct DeadTag : IComponentData { }

/// <summary>
/// Глобальная статистика игровой сессии (Синглтон).
/// </summary>
public struct GameStats : IComponentData
{
    public int TotalSpawnedEnemies;
    public int AliveEnemies;
    public int KilledEnemies;
    public int TotalWaves;
    public float SurvivalTime;
    public bool IsVictory;
}