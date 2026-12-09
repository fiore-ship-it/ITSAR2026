using UnityEngine;

public class CameraShake : MonoBehaviour
{
    private static CameraShake instance;

    [SerializeField, Tooltip("Frequenza del rumore: più alta = scossa più nervosa")]
    private float frequency = 25f;

    [SerializeField, Tooltip("Limite massimo di intensità, per evitare scosse esagerate")]
    private float maxMagnitude = 1f;

    [Header("Rotazione (opzionale)")]
    [SerializeField, Tooltip("Gradi massimi di rollio (rotazione su Z) per ogni 1 di intensità. 0 = disattivato")]
    private float rollPerMagnitude = 0f;

    private Quaternion baseRotation;
    private Vector3 lastShakeOffset;

    private float magnitude;
    private float duration;
    private float remaining;
    private float seed;

    private void Awake()
    {
        instance = this;
        baseRotation = transform.localRotation;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Shake(float magnitude, float duration)
    {
        if (instance == null) return;
        instance.StartShake(magnitude, duration);
    }

    private void StartShake(float newMagnitude, float newDuration)
    {
        newMagnitude = Mathf.Min(newMagnitude, maxMagnitude);
        float currentStrength = duration > 0f ? magnitude * (remaining / duration) : 0f;

        if (newMagnitude >= currentStrength)
        {
            magnitude = newMagnitude;
            duration = Mathf.Max(0.01f, newDuration);
            remaining = duration;
            seed = Random.value * 100f;
        }
    }

    private void LateUpdate()
    {
        // Rimuove lo spostamento del frame precedente senza bloccare CameraFollow
        transform.position -= lastShakeOffset;
        lastShakeOffset = Vector3.zero;

        if (remaining <= 0f)
        {
            transform.localRotation = baseRotation;
            return;
        }

        remaining -= Time.unscaledDeltaTime;
        float strength = magnitude * Mathf.Clamp01(remaining / duration);

        float t = Time.unscaledTime * frequency;
        float x = (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f;
        float y = (Mathf.PerlinNoise(seed + 50f, t) - 0.5f) * 2f;

        lastShakeOffset = new Vector3(x, y, 0f) * strength;
        transform.position += lastShakeOffset;

        if (rollPerMagnitude != 0f)
        {
            float roll = (Mathf.PerlinNoise(seed + 100f, t) - 0.5f) * 2f;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, roll * strength * rollPerMagnitude);
        }
    }
}