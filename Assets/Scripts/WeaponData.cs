using UnityEngine;

/// <summary>
/// نوع السلاح (يحدد سلوك الإطلاق والتصويب).
/// </summary>
public enum WeaponType
{
    /// <summary>بندقية هجومية (متوازنة).</summary>
    Rifle,
    /// <summary>مسدس (نصف أوتوماتيكي).</summary>
    Pistol,
    /// <summary>رشاش خفيف SMG (سريع، ضرر منخفض).</summary>
    SMG,
    /// <summary>بندقية صيد Shotgun (عدة كريات، مدى قصير).</summary>
    Shotgun,
    /// <summary>قناصة (ضرر عالٍ، بطيئة، مع منظار).</summary>
    Sniper
}

/// <summary>
/// إعدادات سلاح واحد (ScriptableObject).
/// أنشئ أصلاً جديداً من: Create &gt; Survivors Royale &gt; Weapon Data
/// واملأ القيم، ثم أسنده في WeaponSystem.
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Survivors Royale/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("الهوية")]
    [Tooltip("اسم السلاح الظاهر في الواجهة.")]
    public string weaponName = "Rifle";
    [Tooltip("نوع السلاح (بندقية/مسدس/SMG/صيد/قناصة).")]
    public WeaponType weaponType = WeaponType.Rifle;
    [Tooltip("هل السلاح أوتوماتيكي (إطلاق مستمر) أم نصف أوتوماتيكي؟")]
    public bool isAutomatic = true;

    [Header("الضرر والمدى")]
    [Tooltip("الضرر لكل طلقة (لكل كرية في الصيد).")]
    public float damage = 25f;
    [Tooltip("أقصى مدى للطلقة بالمتر.")]
    public float range = 100f;
    [Tooltip("تشتت الطلقة بالدرجات (كلما زاد قلّت الدقة).")]
    public float spread = 1.5f;
    [Tooltip("مضاعف ضرر ضربة الرأس (مثال: 2 = ضعف الضرر).")]
    public float headshotMultiplier = 2f;
    [Tooltip("عدد الكريات في الطلقة (1 للعادي، 8 للصيد).")]
    public int pelletCount = 1;

    [Header("سرعة الإطلاق والتعبئة")]
    [Tooltip("الزمن بين طلقتين بالثواني (أصغر = أسرع).")]
    public float fireRate = 0.12f;
    [Tooltip("عدد الطلقات في المخزن.")]
    public int magazineSize = 30;
    [Tooltip("زمن إعادة التعبئة بالثواني.")]
    public float reloadTime = 1.8f;
    [Tooltip("أقصى ذخيرة احتياطية لهذا السلاح.")]
    public int reserveAmmoMax = 120;

    [Header("التصويب (ADS)")]
    [Tooltip("هل السلاح له منظار (القناصة)؟")]
    public bool isScoped = false;
    [Tooltip("مجال رؤية الكاميرا عند التصويب (FOV) — أصغر = تقريب أكبر.")]
    public float zoomFov = 50f;
    [Tooltip("مضاعف التشتت عند التصويب (0.5 = أدق للنصف).")]
    public float aimSpreadMultiplier = 0.5f;
    [Tooltip("مضاعف سرعة الحركة عند التصويب (0.6 = أبطأ).")]
    public float adsMoveSpeedMultiplier = 0.6f;

    [Header("الارتداد والتمايل")]
    [Tooltip("قوة ارتداد الكاميرا (درجات) عند كل طلقة.")]
    public float recoil = 0.6f;
    [Tooltip("ارتداد جانبي (يمين/يسار) يتغير مع نمط الارتداد.")]
    public float recoilSide = 0.2f;
    [Tooltip("مقدار تمايل السلاح (Sway) مع حركة اللاعب.")]
    public float swayAmount = 0.02f;
    [Tooltip("مقدار اهتزاز السلاح (Bob) مع المشي.")]
    public float bobAmount = 0.03f;
    [Tooltip("لون خط الطلقة (Tracer).")]
    public Color tracerColor = Color.yellow;

    [Header("الصوت (اختياري)")]
    [Tooltip("صوت الطلقة (يمكن تركه فارغاً، فلن يصدر صوت).")]
    public AudioClip shootClip;
    [Tooltip("صوت إعادة التعبئة (يمكن تركه فارغاً).")]
    public AudioClip reloadClip;
    [Tooltip("صوت المخزن الفارغ (يمكن تركه فارغاً).")]
    public AudioClip emptyClip;
}
