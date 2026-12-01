using UnityEngine;

/// <summary>
/// سلاح على الأرض: يظهر كسلاح داكن مع لون مميز حسب نوعه.
/// - إن لم يكن اللاعب يملك هذا السلاح: يضيفه إلى قائمة أسلحته ويجهّزه.
/// - إن كان يملكه أصلاً: يعطيه ذخيرة احتياطية بدلاً منه (فلا يضيع الغرض).
/// - السلاح الملتقط يبقى في القائمة حتى نهاية الجولة (لا يُفقد عند التبديل).
/// </summary>
public class WeaponPickup : Pickup
{
    [Header("السلاح")]
    [Tooltip("بيانات السلاح الموجود على الأرض (أسند أصلاً من Assets/Data).")]
    public WeaponData weaponData;
    [Tooltip("ذخيرة احتياطية تُعطى إن كان اللاعب يملك السلاح أصلاً.")]
    public int ammoIfOwned = 30;

    protected override void Awake()
    {
        pickupType = PickupType.Weapon;
        pickupColor = new Color(0.9f, 0.7f, 0.2f);
        base.Awake();
    }

    /// <summary>يبني شكل السلاح: صندوق طويل داكن يشبه البندقية.</summary>
    protected override void BuildVisual()
    {
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "WeaponVisual";
        visual.transform.parent = transform;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = new Vector3(0.15f, 0.15f, 1.1f);
        Renderer r = visual.GetComponent<Renderer>();
        if (r != null)
        {
            r.material = new Material(Shader.Find("Standard"));
            r.material.color = new Color(0.1f, 0.1f, 0.1f);
            r.material.SetFloat("_Glossiness", 0.5f);
        }
        Collider col = visual.GetComponent<Collider>();
        if (col != null) Destroy(col);
        // شريط ملون يميز نوع السلاح.
        GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stripe.name = "WeaponStripe";
        stripe.transform.parent = visual.transform;
        stripe.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        stripe.transform.localScale = new Vector3(1.2f, 0.4f, 1.2f);
        Renderer sr = stripe.GetComponent<Renderer>();
        if (sr != null)
        {
            sr.material = new Material(Shader.Find("Unlit/Color"));
            sr.material.color = pickupColor;
        }
        Collider scol = stripe.GetComponent<Collider>();
        if (scol != null) Destroy(scol);
    }

    /// <summary>يلتقط السلاح أو يعطي ذخيرة إن كان مملوكاً.</summary>
    protected override bool ApplyEffect(PlayerController player)
    {
        if (player == null || weaponData == null) return false;
        WeaponSystem weapons = player.GetComponent<WeaponSystem>();
        if (weapons == null) return false;
        if (weapons.HasWeapon(weaponData))
        {
            int index = weapons.IndexOfWeapon(weaponData);
            if (index >= 0) weapons.AddReserveAmmo(index, ammoIfOwned);
            return true;
        }
        weapons.PickupWeapon(weaponData);
        return true;
    }

    protected override string PickupMessage()
    {
        string name = weaponData != null ? weaponData.weaponName : "سلاح";
        return "التقطت سلاح: " + name;
    }
}
