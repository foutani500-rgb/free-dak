using UnityEngine;

/// <summary>
/// درع إضافي: صندوق أزرق.
/// - يضيف درعاً فورياً (حتى الحد الأقصى للدرع).
/// - إن كان الدرع ممتلئاً لا يُستهلك الغرض ويبقى على الأرض.
/// </summary>
public class ArmorPickup : Pickup
{
    protected override void Awake()
    {
        pickupType = PickupType.Armor;
        pickupColor = new Color(0.2f, 0.5f, 1f);
        if (amount <= 0) amount = 25;
        base.Awake();
    }

    /// <summary>يضيف درعاً إن لم يكن درع اللاعب ممتلئاً.</summary>
    protected override bool ApplyEffect(PlayerController player)
    {
        if (player == null) return false;
        Health health = player.GetComponent<Health>();
        if (health == null || health.IsDead) return false;
        if (health.CurrentArmor >= health.maxArmor) return false;
        health.AddArmor(amount);
        return true;
    }

    protected override string PickupMessage()
    {
        return "التقطت درعاً (+" + amount + ")";
    }
}
