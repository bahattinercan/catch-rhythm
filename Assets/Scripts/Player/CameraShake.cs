using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    [Header("Shake Settings")]
    [Tooltip("Trauma exponent for non-linear decay")]
    public float traumaExponent = 2f;
    [Tooltip("Rate at which trauma decays per second")]
    public float decayRate = 1.6f;
    [Tooltip("Perlin noise frequency")]
    public float frequency = 25f;

    [Header("Maximum Offsets")]
    public Vector3 maxOffset = new Vector3(0.45f, 0.45f, 0.1f);
    public float maxAngleRoll = 4.0f;

    private float trauma = 0f;
    private float timeSeed;
    private int lastHp = 2;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        timeSeed = Random.Range(0f, 100f);
    }

    private void Start()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnHpChanged += HandleHpChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnHpChanged -= HandleHpChanged;
        }
    }

    private void HandleHpChanged(int currentHp)
    {
        if (currentHp < lastHp)
        {
            // Damage trauma
            InduceStress(0.85f);
        }
        lastHp = currentHp;
    }

    /// <summary>
    /// Adds trauma to the camera [0.0, 1.0].
    /// </summary>
    public void InduceStress(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    private void LateUpdate()
    {
        if (trauma <= 0.001f)
            return;

        float shake = Mathf.Pow(trauma, traumaExponent);
        float time = (Time.time + timeSeed) * frequency;

        float offsetX = maxOffset.x * shake * (Mathf.PerlinNoise(time, 0f) * 2f - 1f);
        float offsetY = maxOffset.y * shake * (Mathf.PerlinNoise(0f, time) * 2f - 1f);
        float offsetZ = maxOffset.z * shake * (Mathf.PerlinNoise(time, time) * 2f - 1f);

        float roll = maxAngleRoll * shake * (Mathf.PerlinNoise(time + 10f, time + 20f) * 2f - 1f);

        transform.position += new Vector3(offsetX, offsetY, offsetZ);
        transform.rotation *= Quaternion.Euler(0f, 0f, roll);

        trauma = Mathf.Clamp01(trauma - decayRate * Time.unscaledDeltaTime);
    }
}
