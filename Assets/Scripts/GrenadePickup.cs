using UnityEngine;

/// <summary>
/// قنابل يدوية على الأرض: كرة خضراء داكنة.
/// - تضيف قنابل إلى مخزون GrenadeSystem.
/// - إن كان مخزون القنابل ممتلئاً لا يُستهلك الغرض ويبقى على الأرض.
/// </summary>
public class GrenadePickup : Pickup
{
    protected override void Awake()
    {
        pickupType = PickupType.Grenade;
        pickupColor = new Color(0.15f, 0.45f, 0.15f);
        if (amount <= 0) amount = 1;
        base.Awake();
    }

    /// <summary>يبني شكل القنبلة: كرة صغيرة خضراء.</summary>
    protected override void BuildVisual()
    {
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "GrenadeVisual";
        visual.transform.parent = transform;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
        Renderer r = visual.GetComponent<Renderer>();
        if (r != null)
        {
            r.material = new Material(Shader.Find("Standard"));
            r.material.color = pickupColor;
            r.material.SetFloat("_Glossiness", 0.5f);
        }
        Collider col = visual.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    /// <summary>يضيف قنابل إن لم يكن المخزون ممتلئاً.</summary>
    protected override bool ApplyEffect(PlayerController player)
    {
        if (player == null) return false;
        GrenadeSystem grenades = player.GetComponent<GrenadeSystem>();
        if (grenades == null) return false;
        if (grenades.GrenadeCount >= grenades.MaxGrenades) return false;
        grenades.AddGrenades(amount);
        return true;
    }

    protected override string PickupMessage()
    {
        return "التقطت قنبلة (+" + amount + ")";
    }
}
