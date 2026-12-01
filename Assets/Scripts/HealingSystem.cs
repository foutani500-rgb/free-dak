using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// نظام العلاج بالتمرير (Channel):
/// - ضمادة (3 ثوانٍ، +25 صحة)، حقيبة إسعاف (5 ثوانٍ، صحة كاملة)،
///   مشروب طاقة (2 ثوانٍ، ثم +25 درع تدريجياً خلال 3 ثوانٍ).
/// - العلاج يُقاطَع عند: تلقي ضرر، أو الحركة السريعة، أو إطلاق النار.
/// - شريط تقدم العلاج يظهر في الواجهة (UIManager).
/// - أغراض العلاج تُجمع من الأرض (HealthPickup) وتُستهلك عند الاستخدام.
/// </summary>
public class HealingSystem : MonoBehaviour
{
    [Header("المخزون الابتدائي")]
    [Tooltip("عدد الضمادات عند البداية.")]
    public int startBandages = 2;
    [Tooltip("عدد حقائب الإسعاف عند البداية.")]
    public int startMedkits = 1;
    [Tooltip("عدد مشروبات الطاقة عند البداية.")]
    public int startDrinks = 1;

    [Header("أزمنة العلاج")]
    [Tooltip("زمن تمرير الضمادة بالثواني.")]
    public float bandageTime = 3f;
    [Tooltip("زمن تمرير حقيبة الإسعاف بالثواني.")]
    public float medkitTime = 5f;
    [Tooltip("زمن تمرير مشروب الطاقة بالثواني.")]
    public float drinkTime = 2f;

    [Header("القيم")]
    [Tooltip("صحة الضمادة.")]
    public float bandageHeal = 25f;
    [Tooltip("درع مشروب الطاقة (يُضاف تدريجياً).")]
    public float drinkArmor = 25f;
    [Tooltip("مدة إضافة درع المشروب تدريجياً.")]
    public float drinkOverTime = 3f;
    [Tooltip("أقصى سرعة حركة أثناء العلاج (أسرع منها يُقاطع العلاج).")]
    public float maxMoveSpeedWhileHealing = 4f;

    /// <summary>عدد الضمادات الحالي.</summary>
    public int BandageCount { get; private set; }
    /// <summary>عدد حقائب الإسعاف الحالي.</summary>
    public int MedkitCount { get; private set; }
    /// <summary>عدد مشروبات الطاقة الحالي.</summary>
    public int DrinkCount { get; private set; }
    /// <summary>هل يعالج اللاعب الآن؟</summary>
    public bool IsHealing { get; private set; }
    /// <summary>تقدم العلاج الحالي 0..1.</summary>
    public float HealingProgress { get; private set; }
    /// <summary>نوع العلاج الجاري الآن.</summary>
    public HealItemType CurrentHealType { get; private set; }

    /// <summary>يُستدعى عند تغير تقدم العلاج (لشريط التقدم في الواجهة).</summary>
    public UnityEvent<float> OnHealingProgress = new UnityEvent<float>();

    private Health health;
    private PlayerController player;
    private float healDuration;
    private float healElapsed;
    private float armorOverTimeLeft;
    private float armorPerSecond;

    private void Awake()
    {
        BandageCount = startBandages;
        MedkitCount = startMedkits;
        DrinkCount = startDrinks;
        health = GetComponent<Health>();
        player = GetComponent<PlayerController>();
    }

    private void OnEnable()
    {
        if (health != null) health.OnDamaged.AddListener(OnTookDamage);
    }

    private void OnDisable()
    {
        if (health != null) health.OnDamaged.RemoveListener(OnTookDamage);
    }

    private void Update()
    {
        // درع مشروب الطاقة يُضاف تدريجياً بعد اكتمال التمرير.
        if (armorOverTimeLeft > 0f && health != null && !health.IsDead)
        {
            float add = armorPerSecond * Time.deltaTime;
            armorOverTimeLeft -= Time.deltaTime;
            health.AddArmor(add);
        }
        if (!IsHealing) return;
        // المقاطعة: حركة سريعة أو إطلاق نار أثناء العلاج.
        if (player != null && player.Velocity.magnitude > maxMoveSpeedWhileHealing)
        {
            CancelHealing();
            return;
        }
        MobileInput input = MobileInput.Instance;
        if (input != null && input.IsFiring)
        {
            CancelHealing();
            return;
        }
        healElapsed += Time.deltaTime;
        HealingProgress = Mathf.Clamp01(healElapsed / Mathf.Max(0.1f, healDuration));
        OnHealingProgress.Invoke(HealingProgress);
        if (UIManager.Instance != null) UIManager.Instance.UpdateHealingProgress(HealingProgress, IsHealing);
        if (healElapsed >= healDuration) CompleteHealing();
    }

    /// <summary>يبدأ علاجاً إن وُجد من نوعه، وإلا يعيد false.</summary>
    public bool StartHeal(HealItemType type)
    {
        if (IsHealing || health == null || health.IsDead) return false;
        if (type == HealItemType.Bandage && BandageCount <= 0) return false;
        if (type == HealItemType.Medkit && MedkitCount <= 0) return false;
        if (type == HealItemType.EnergyDrink && DrinkCount <= 0) return false;
        // لا حاجة للعلاج إن كانت الصحة والدرع ممتلئتين (للضمادة والحقيبة).
        if (type != HealItemType.EnergyDrink && health.CurrentHealth >= health.maxHealth) return false;
        if (type == HealItemType.EnergyDrink && health.CurrentArmor >= health.maxArmor) return false;
        CurrentHealType = type;
        healDuration = type == HealItemType.Bandage ? bandageTime :
                       (type == HealItemType.Medkit ? medkitTime : drinkTime);
        healElapsed = 0f;
        HealingProgress = 0f;
        IsHealing = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayHeal();
        return true;
    }

    /// <summary>يبدأ الضمادة (الزر الافتراضي للعلاج) أو الحقيبة إن نفدت الضمادات.</summary>
    public bool StartDefaultHeal()
    {
        if (BandageCount > 0) return StartHeal(HealItemType.Bandage);
        if (MedkitCount > 0) return StartHeal(HealItemType.Medkit);
        if (DrinkCount > 0) return StartHeal(HealItemType.EnergyDrink);
        return false;
    }

    /// <summary>يكمل العلاج ويطبّق تأثيره ويستهلك الغرض.</summary>
    private void CompleteHealing()
    {
        IsHealing = false;
        HealingProgress = 0f;
        OnHealingProgress.Invoke(0f);
        if (health == null) return;
        switch (CurrentHealType)
        {
            case HealItemType.Bandage:
                BandageCount--;
                health.Heal(bandageHeal);
                break;
            case HealItemType.Medkit:
                MedkitCount--;
                health.Heal(health.maxHealth);
                break;
            case HealItemType.EnergyDrink:
                DrinkCount--;
                armorOverTimeLeft = drinkOverTime;
                armorPerSecond = drinkArmor / Mathf.Max(0.1f, drinkOverTime);
                break;
        }
        if (UIManager.Instance != null) UIManager.Instance.UpdateHealingProgress(0f, false);
        if (UIManager.Instance != null) UIManager.Instance.ShowMessage("اكتمل العلاج!");
    }

    /// <summary>يلغي العلاج الجاري (دون استهلاك الغرض) ويخفي شريط التقدم.</summary>
    public void CancelHealing()
    {
        if (!IsHealing) return;
        IsHealing = false;
        HealingProgress = 0f;
        OnHealingProgress.Invoke(0f);
        if (UIManager.Instance != null) UIManager.Instance.UpdateHealingProgress(0f, false);
        if (UIManager.Instance != null) UIManager.Instance.ShowMessage("قُاطع العلاج!");
    }

    /// <summary>عند تلقي ضرر أثناء العلاج: يُقاطع فوراً.</summary>
    private void OnTookDamage(float damage)
    {
        if (IsHealing) CancelHealing();
    }

    /// <summary>يضيف ضمادات إلى المخزون.</summary>
    public void AddBandages(int count) { if (count > 0) BandageCount += count; }
    /// <summary>يضيف حقائب إسعاف إلى المخزون.</summary>
    public void AddMedkits(int count) { if (count > 0) MedkitCount += count; }
    /// <summary>يضيف مشروبات طاقة إلى المخزون.</summary>
    public void AddDrinks(int count) { if (count > 0) DrinkCount += count; }
}
