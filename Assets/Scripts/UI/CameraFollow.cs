using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Настройки камеры (3D вид сзади)")]
    public float SmoothSpeed = 10f;
    public Vector3 LookAtOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Дистанция и угол (можно крутить прямо в Play Mode)")]
    public float Distance = 9f;
    public float MinDistance = 5f;
    public float MaxDistance = 18f;
    public float ZoomSpeed = 5f;

    [Range(5f, 45f)]
    public float CameraAngle = 15f;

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

        _initialized = true;
    }

    private void LateUpdate()
    {
        if (!_initialized || World.DefaultGameObjectInjectionWorld == null || _playerQuery.IsEmpty)
            return;

        if (Time.timeScale > 0f)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                Distance = Mathf.Clamp(Distance - scroll * ZoomSpeed, MinDistance, MaxDistance);
            }
        }

        Entity playerEntity = _playerQuery.GetSingletonEntity();
        Vector3 playerPos = _entityManager.GetComponentData<LocalTransform>(playerEntity).Position;
        Vector3 targetLookAt = playerPos + LookAtOffset;

        Quaternion rotation = Quaternion.Euler(CameraAngle, 0f, 0f);
        Vector3 desiredPos = targetLookAt - (rotation * Vector3.forward) * Distance;

        transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * SmoothSpeed);
        transform.LookAt(targetLookAt);
    }
}