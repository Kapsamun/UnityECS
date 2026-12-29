using System.Collections;
using UnityEngine;

public class MagicAttackVFX : MonoBehaviour
{
    public static MagicAttackVFX Instance { get; private set; }

    [Header("Необязательно: свой префаб VFX из Asset Store")]
    [SerializeField] private GameObject customVfxPrefab;
    [SerializeField] private float customVfxScale = 1f;
    [SerializeField] private float customVfxLifetime = 2.5f;

    [Header("Настройки встроенного эффекта")]
    [SerializeField] private Color primaryColor = new Color(0.45f, 0.25f, 1f, 1f);
    [SerializeField] private Color secondaryColor = new Color(0.2f, 0.9f, 1f, 1f);
    [SerializeField] private float duration = 0.35f;

    private Material ringMaterial;
    private Material particleMaterial;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitMaterials();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    public static void PlayAt(Vector3 position, float radius)
    {
        if (Instance == null)
        {
            var go = new GameObject("MagicAttackVFX");
            Instance = go.AddComponent<MagicAttackVFX>();
        }

        Instance.SpawnEffect(position, radius);
    }

    private void InitMaterials()
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                          ?? Shader.Find("Universal Render Pipeline/Unlit")
                          ?? Shader.Find("Sprites/Default");

        ringMaterial = new Material(unlitShader);
        ringMaterial.color = secondaryColor;

        particleMaterial = new Material(unlitShader);
        particleMaterial.color = Color.white;
    }

    private void SpawnEffect(Vector3 position, float radius)
    {
        Vector3 spawnPos = new Vector3(position.x, position.y + 0.35f, position.z);

        if (customVfxPrefab != null)
        {
            GameObject vfx = Instantiate(customVfxPrefab, spawnPos, Quaternion.identity);
            vfx.transform.localScale = Vector3.one * customVfxScale;
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Play();
            }
            Destroy(vfx, customVfxLifetime);
            return;
        }

        StartCoroutine(PlayProceduralMagicWave(spawnPos, radius));
    }

    private IEnumerator PlayProceduralMagicWave(Vector3 center, float maxRadius)
    {
        if (ringMaterial == null) InitMaterials();

        // 1. Расширяющееся магическое кольцо (LineRenderer)
        var ringObj = new GameObject("MagicWaveRing");
        ringObj.transform.position = center;
        var lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 48;
        lr.startWidth = 0.35f;
        lr.endWidth = 0.35f;
        lr.material = new Material(ringMaterial);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        // 2. Вспышка света
        var lightObj = new GameObject("MagicFlashLight");
        lightObj.transform.position = center + Vector3.up * 0.8f;
        var pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = secondaryColor;
        pointLight.range = maxRadius * 1.4f;
        pointLight.intensity = 6f;

        // 3. Магические искры (ParticleSystem)
        var psObj = new GameObject("MagicSparks");
        psObj.transform.position = center;
        var ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(maxRadius * 1.1f, maxRadius * 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
        main.startColor = new ParticleSystem.MinMaxGradient(primaryColor, secondaryColor);
        main.gravityModifier = -0.3f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = particleMaterial;

        ps.Play();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            float currentRadius = Mathf.Lerp(0.5f, maxRadius, easeOut);
            for (int i = 0; i < 48; i++)
            {
                float angle = (i / 48f) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * currentRadius, 0f, Mathf.Sin(angle) * currentRadius));
            }

            float alpha = 1f - t;
            Color c = Color.Lerp(secondaryColor, primaryColor, t);
            c.a = alpha;
            lr.startColor = c;
            lr.endColor = c;
            lr.startWidth = Mathf.Lerp(0.4f, 0.05f, t);
            lr.endWidth = lr.startWidth;

            pointLight.intensity = Mathf.Lerp(6f, 0f, t);

            yield return null;
        }

        Destroy(ringObj);
        Destroy(lightObj);
        Destroy(psObj, 0.6f);
    }
}