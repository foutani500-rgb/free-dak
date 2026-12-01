using UnityEngine;

/// <summary>
/// أنواع العلاج القابل للالتقاط.
/// </summary>
public enum HealItemType
{
    /// <summary>ضمادة: علاج سريع (+25) عبر نظام العلاج.</summary>
    Bandage,
    /// <summary>حقيبة إسعاف: علاج كامل عبر نظام العلاج.</summary>
    Medkit,
    /// <summary>مشروب طاقة: درع مؤقت عبر نظام العلاج.</summary>
    EnergyDrink
}

/// <summary>
/// غرض علاج: صندوق أبيض بعلامة حمراء.
/// - الضمادة والحقيبة والمشروب تُضاف إلى مخزون العلاج في HealingSystem،
///   ويستخدمها اللاعب بزر العلاج (لا تُستهلك فوراً حتى يختار اللاعب وقتها).
/// - إن كان مخزون العلاج ممتلئاً لا يُستهلك الغرض ويبقى على الأرض.
/// </summary>
public class HealthPickup : Pickup
{
    [Header("نوع العلاج")]
    [Tooltip("نوع غرض العلاج: ضمادة / حقيبة إسعاف / مشروب طاقة.")]
    public HealItemType healItem = HealItemType.Bandage;
    [Tooltip("أقصى عدد من أغراض العلاج التي يحملها اللاعب.")]
    public int maxCarried = 5;

    protected override void Awake()
    {
        pickupType = PickupType.Health;
        pickupColor = Color.white;
        if (amount <= 0) amount = 1;
        base.Awake();
    }

    /// <summary>يضيف غرض علاج إلى مخزون اللاعب إن لم يكن ممتلئاً.</summary>
    protected override bool ApplyEffect(PlayerController player)
    {
        if (player == null) return false;
        HealingSystem healing = player.GetComponent<HealingSystem>();
        if (healing == null) return false;
        int carried = CountCarried(healing);
        if (carried >= maxCarried) return false;
        switch (healItem)
        {
            case HealItemType.Bandage: healing.AddBandages(amount); break;
            case HealItemType.Medkit: healing.AddMedkits(amount); break;
            case HealItemType.EnergyDrink: healing.AddDrinks(amount); break;
        }
        return true;
    }

    /// <summary>عدد أغراض العلاج التي يحملها اللاعب من هذا النوع.</summary>
    private int CountCarried(HealingSystem healing)
    {
        if (healing == null) return 0;
        switch (healItem)
        {
            case HealItemType.Bandage: return healing.BandageCount;
            case HealItemType.Medkit: return healing.MedkitCount;
            default: return healing.DrinkCount;
        }
    }

    protected override string PickupMessage()
    {
        string name = healItem == HealItemType.Bandage ? "ضمادة" :
                      (healItem == HealItemType.Medkit ? "حقيبة إسعاف" : "مشروب طاقة");
        return "التقطت " + name + " (+" + amount + ")";
    }
}
