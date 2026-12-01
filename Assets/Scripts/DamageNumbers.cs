using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// أرقام ضرر عائمة في العالم (Floating Damage Numbers):
/// - عند إصابة هدف يظهر رقم الضرر فوقه ويصعد ويتلاشى خلال ثانية.
/// - الأرقام الحرجة (ضربة رأس أو ضرر عالٍ) أكبر وأحمر.
/// - تجمع (Pool) من 12 نصاً حتى لا يُنشأ كائن جديد مع كل طلقة.
/// - النصوص WorldSpace TextMesh، بلا أصول خارجية.
/// </summary>
public class DamageNumbers : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من أرقام الضرر.</summary>
    public static DamageNumbers Instance { get; private set; }

    [Header("التجمع")]
    [Tooltip("عدد أرقام الضرر المتزامنة في التجمع.")]
    public int poolSize = 12;
    [Tooltip("مدة بقاء الرقم على الشاشة بالثواني.")]
    public float lifetime = 1f;
    [Tooltip("سرعة صعود الرقم.")]
    public float floatSpeed = 1.5f;
    [Tooltip("عتبة الضرر الحرج (أكبر وأحمر).")]
    public float critThreshold = 50f;

    private TextMesh[] pool;
    private float[] poolAge;
    private int poolIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildPool();
    }

    private void Update()
    {
        // كل رقم يصعد ويتلاشى مع الوقت.
        for (int i = 0; i < pool.Length; i++)
        {
            if (!pool[i].gameObject.activeSelf) continue;
            poolAge[i] += Time.deltaTime;
            pool[i].transform.position += Vector3.up * floatSpeed * Time.deltaTime;
            // مواجهة الكاميرا دائماً.
            if (Camera.main != null)
                pool[i].transform.rotation = Quaternion.LookRotation(pool[i].transform.position - Camera.main.transform.position);
            float frac = 1f - Mathf.Clamp01(poolAge[i] / lifetime);
            Color c = pool[i].color;
            c.a = frac;
            pool[i].color = c;
            if (poolAge[i] >= lifetime) pool[i].gameObject.SetActive(false);
        }
    }

    /// <summary>ينشئ تجمع النصوص (مخفية في البداية).</summary>
    private void BuildPool()
    {
        pool = new TextMesh[poolSize];
        poolAge = new float[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            GameObject go = new GameObject("DamageNumber_" + i);
            go.transform.parent = transform;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.fontSize = 28;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = Color.yellow;
            go.SetActive(false);
            pool[i] = tm;
            poolAge[i] = 0f;
        }
    }

    /// <summary>يعرض رقم ضرر فوق موضع في العالم.</summary>
    public void Spawn(Vector3 worldPosition, float damage, bool isCrit)
    {
        if (pool == null || pool.Length == 0) return;
        TextMesh tm = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        tm.gameObject.SetActive(true);
        tm.transform.position = worldPosition;
        tm.text = Mathf.RoundToInt(damage).ToString();
        tm.fontSize = isCrit ? 40 : 28;
        tm.color = isCrit ? Color.red : Color.yellow;
        poolAge[poolIndex == 0 ? pool.Length - 1 : poolIndex - 1] = 0f;
    }

    /// <summary>يعرض رقم ضرر بلون مخصص (مثلاً أخضر للشفاء).</summary>
    public void SpawnColored(Vector3 worldPosition, float amount, Color color, int fontSize)
    {
        if (pool == null || pool.Length == 0) return;
        TextMesh tm = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        tm.gameObject.SetActive(true);
        tm.transform.position = worldPosition;
        tm.text = (amount > 0 ? "+" : "") + Mathf.RoundToInt(amount).ToString();
        tm.fontSize = fontSize;
        tm.color = color;
        poolAge[poolIndex == 0 ? pool.Length - 1 : poolIndex - 1] = 0f;
    }
}
