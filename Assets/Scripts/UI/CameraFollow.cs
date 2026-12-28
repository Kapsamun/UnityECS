using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Настройки слежения камеры")]
    public Vector3 Offset = new Vector3(0f, 14f, -11f);
    public float SmoothSpeed = 8f;
    public bool UseInitialOffset = true;

    private EntityManager _entityManager;
    private EntityQuery _playerQuery;
    private bool _initialized;

    private void Start()
    {
        if (World.DefaultGameObjectInjectionWorld != null)
        {
            _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            _playerQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<PlayerTag>(),
                ComponentType.ReadOnly<LocalTransform>()
            );
        }

        if (UseInitialOffset)
        {
            // Сохраняем текущий угол и смещение камеры относительно центра арены (0, 1, 0)
            Offset = transform.position - new Vector3(0f, 1f, 0f);
        }
        _initialized = true;
    }

    private void LateUpdate()
    {
        if (!_initialized || World.DefaultGameObjectInjectionWorld == null || _playerQuery.IsEmpty)
            return;

        Entity playerEntity = _playerQuery.GetSingletonEntity();
        Vector3 playerPos = _entityManager.GetComponentData<LocalTransform>(playerEntity).Position;

        Vector3 targetPos = playerPos + Offset;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * SmoothSpeed);
    }
}