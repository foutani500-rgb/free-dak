using UnityEngine;

/// <summary>
/// اهتزاز الشاشة (Screen Shake) بنظام الصدمة (Trauma):
/// - كل حدث يضيف صدمة (0..1)، وتتلاشى مع الوقت تلقائياً.
/// - شدة الاهتزاز = مربع الصدمة (صدمة صغيرة شبه غير محسوسة، وكبيرة قوية).
/// - يستخدم ضجيج Perlin حتى يبدو الاهتزاز طبيعياً لا عشوائياً بالكامل.
/// - تقرأ CameraFollow الإزاحة كل إطار وتضيفها لموضع الكاميرا.
/// </summary>
public class ScreenShake : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من مهتز الشاشة.</summary>
    public static ScreenShake Instance { get; private set; }

    [Header("الحدود")]
    [Tooltip("أقصى إزاحة للكاميرا بالمتر عند صدمة كاملة.")]
    public float maxOffset = 0.35f;
    [Tooltip("أقصى ميلان للكاميرا بالدرجات عند صدمة كاملة.")]
    public float maxRoll = 2f;
    [Tooltip("سرعة تلاشي الصدمة في الثانية.")]
    public float decayRate = 1.6f;
    [Tooltip("سرعة تغير الضجيج (أعلى = اهتزاز أسرع).")]
    public float noiseSpeed = 28f;

    /// <summary>الصدمة الحالية 0..1.</summary>
    public float Trauma { get; private set; }

    private float noiseTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        // الصدمة تتلاشى تدريجياً حتى تعود الشاشة ثابتة.
        if (Trauma > 0f)
        {
            Trauma = Mathf.Max(0f, Trauma - decayRate * Time.deltaTime);
            noiseTime += Time.deltaTime * noiseSpeed;
        }
    }

    /// <summary>يضيف صدمة (تُجمع مع الحالية حتى 1).</summary>
    public void AddTrauma(float amount)
    {
        if (amount <= 0f) return;
        Trauma = Mathf.Clamp01(Trauma + amount);
    }

    /// <summary>اهتزاز مباشر بشدة ومدة (الشدة تُحوَّل إلى صدمة).</summary>
    public void Shake(float intensity, float duration)
    {
        if (intensity <= 0f) return;
        // مدة أطول تعني صدمة أكبر قليلاً؛ الشدة هي الأساس.
        float amount = Mathf.Clamp01(intensity) * Mathf.Clamp01(0.5f + duration);
        AddTrauma(amount);
    }

    /// <summary>اهتزاز خفيف لإطلاق النار.</summary>
    public void ShakeShoot() { AddTrauma(0.12f); }

    /// <summary>اهتزاز متوسط لانفجار قريب.</summary>
    public void ShakeExplosion(float distance, float blastRadius)
    {
        if (blastRadius <= 0f) return;
        float closeness = 1f - Mathf.Clamp01(distance / blastRadius);
        AddTrauma(0.35f + 0.6f * closeness);
    }

    /// <summary>اهتزاز عند تلقي ضرر (يتناسب مع الضرر).</summary>
    public void ShakeDamage(float damage)
    {
        if (damage <= 0f) return;
        AddTrauma(Mathf.Clamp01(damage / 100f) * 0.5f);
    }

    /// <summary>إزاحة الكاميرا الحالية (تُضاف لموضع الكاميرا في CameraFollow).</summary>
    public Vector3 GetOffset()
    {
        if (Trauma <= 0f) return Vector3.zero;
        float shake = Trauma * Trauma;
        float x = (Mathf.PerlinNoise(noiseTime, 0f) - 0.5f) * 2f * maxOffset * shake;
        float y = (Mathf.PerlinNoise(0f, noiseTime) - 0.5f) * 2f * maxOffset * shake;
        return new Vector3(x, y, 0f);
    }

    /// <summary>ميلان الكاميرا الحالي بالدرجات (يُضاف لدوران الكاميرا).</summary>
    public float GetRoll()
    {
        if (Trauma <= 0f) return 0f;
        float shake = Trauma * Trauma;
        return (Mathf.PerlinNoise(noiseTime * 0.7f, noiseTime * 0.7f) - 0.5f) * 2f * maxRoll * shake;
    }

    /// <summary>يوقف الاهتزاز فوراً (مثلاً عند إعادة اللعب).</summary>
    public void StopShake()
    {
        Trauma = 0f;
    }
}
