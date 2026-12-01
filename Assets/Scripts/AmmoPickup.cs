using UnityEngine;

/// <summary>
/// ذخيرة احتياطية: صندوق أخضر صغير.
/// - يضيف طلقات إلى مخزون السلاح الحالي الاحتياطي.
/// - إن كان المخزون الاحتياطي ممتلئاً لا يُستهلك (يبقى على الأرض).
/// </summary>
public class AmmoPickup : Pickup
{
    [Header("الذخيرة")]
    [Tooltip("أقصى ذخيرة احتياطية لكل سلاح.")]
    public int maxReserveAmmo = 120;

    protected override void Awake()
    {
        pickupType = PickupType.Ammo;
        pickupColor = new Color(0.2f, 0.8f, 0.3f);
        if (amount <= 0) amount = 30;
        base.Awake();
    }

    /// <summary>يضيف ذخيرة للسلاح الحالي إن لم يكن مخزونه ممتلئاً.</summary>
    protected override bool ApplyEffect(PlayerController player)
    {
        if (player == null) return false;
        WeaponSystem weapons = player.GetComponent<WeaponSystem>();
        if (weapons == null || weapons.CurrentWeapon == null) return false;
        int currentReserve = weapons.GetReserveAmmo(weapons.currentWeaponIndex);
        if (currentReserve >= maxReserveAmmo) return false;
        weapons.AddReserveAmmo(weapons.currentWeaponIndex, amount);
        return true;
    }

    protected override string PickupMessage()
    {
        return "التقطت ذخيرة (+" + amount + " طلقة)";
    }
}
