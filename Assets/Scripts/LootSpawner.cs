using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// مولّد الأغراض (Loot) في الخريطة:
/// - يولّد الأغراض مرة واحدة في بداية اللعبة في نقاط موزعة حول الخريطة.
/// - الأغراض تُعاد تلقائياً بعد التقاطها (من Pickup نفسه) — وليس البوتات.
/// - إن لم تُسند نقاط، تُولَّد تلقائياً في حلقتين حول المركز.
/// - أنواع الأغراض وأعدادها قابلة للتعديل من المفتش.
/// </summary>
public class LootSpawner : MonoBehaviour
{
    [Header("الأعداد")]
    [Tooltip("عدد صناديق الذخيرة في الخريطة.")]
    public int ammoCount = 6;
    [Tooltip("عدد أغراض العلاج (ضمادات/حقائب).")]
    public int healthCount = 4;
    [Tooltip("عدد أغراض الدرع.")]
    public int armorCount = 3;
    [Tooltip("عدد الأسلحة على الأرض.")]
    public int weaponCount = 3;
    [Tooltip("عدد القنابل على الأرض.")]
    public int grenadeCount = 2;

    [Header("الأسلحة على الأرض")]
    [Tooltip("أسلحة تُوضع على الأرض بالترتيب (SMG ثم Shotgun ثم Sniper إن وُجدت).")]
    public WeaponData[] weaponPickups;

    [Header("نقاط الظهور")]
    [Tooltip("نقاط ظهور الأغراض (تُسند في المشهد أو تُولَّد تلقائياً).")]
    public Transform[] pickupPoints;

    private List<Vector3> usedPositions = new List<Vector3>();

    private void Start()
    {
        SpawnAllPickups();
    }

    /// <summary>يولّد كل الأغراض مرة واحدة في بداية اللعبة.</summary>
    public void SpawnAllPickups()
    {
        EnsurePickupPoints();
        usedPositions.Clear();
        for (int i = 0; i < ammoCount; i++) SpawnPickup<AmmoPickup>("AmmoPickup", 30);
        for (int i = 0; i < healthCount; i++)
        {
            // تناوب: ضمادة، حقيبة، ضمادة، مشروب...
            HealthPickup hp = SpawnPickup<HealthPickup>("HealthPickup", 1);
            if (hp != null) hp.healItem = (HealItemType)(i % 3);
        }
        for (int i = 0; i < armorCount; i++) SpawnPickup<ArmorPickup>("ArmorPickup", 25);
        for (int i = 0; i < weaponCount; i++)
        {
            WeaponPickup wp = SpawnPickup<WeaponPickup>("WeaponPickup", 1);
            if (wp != null && weaponPickups != null && weaponPickups.Length > 0)
                wp.weaponData = weaponPickups[i % weaponPickups.Length];
        }
        for (int i = 0; i < grenadeCount; i++) SpawnPickup<GrenadePickup>("GrenadePickup", 1);
    }

    /// <summary>إن لم تُسند نقاط كافية، يولّد نقاطاً في حلقتين حول المركز.</summary>
    private void EnsurePickupPoints()
    {
        int needed = ammoCount + healthCount + armorCount + weaponCount + grenadeCount;
        if (pickupPoints != null && pickupPoints.Length >= needed) return;
        List<Transform> points = new List<Transform>();
        if (pickupPoints != null) points.AddRange(pickupPoints);
        int index = points.Count;
        while (points.Count < needed)
        {
            // حلقة داخلية (نصف قطر 8) ثم خارجية (نصف قطر 16).
            float radius = (index < needed / 2) ? 8f : 16f;
            float angle = (360f / Mathf.Max(1, needed)) * index * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.6f, Mathf.Sin(angle) * radius);
            GameObject go = new GameObject("PickupPoint_" + (index + 1));
            go.transform.position = pos;
            go.transform.parent = transform;
            points.Add(go.transform);
            index++;
        }
        pickupPoints = points.ToArray();
    }

    /// <summary>يولّد غرضاً من نوع معين في نقطة غير مستخدمة.</summary>
    private T SpawnPickup<T>(string baseName, int amount) where T : Pickup
    {
        Vector3 pos = NextFreePosition();
        if (pos == Vector3.zero && usedPositions.Count > 0) return null;
        GameObject go = new GameObject(baseName);
        go.transform.position = pos;
        go.transform.parent = transform;
        T pickup = go.AddComponent<T>();
        pickup.amount = amount;
        return pickup;
    }

    /// <summary>يعيد نقطة ظهور غير مستخدمة (تُستخدم النقاط بالترتيب).</summary>
    private Vector3 NextFreePosition()
    {
        if (pickupPoints == null || pickupPoints.Length == 0) return Vector3.zero;
        for (int i = 0; i < pickupPoints.Length; i++)
        {
            Vector3 pos = pickupPoints[i].position;
            bool used = false;
            foreach (Vector3 usedPos in usedPositions)
            {
                if (Vector3.Distance(usedPos, pos) < 0.5f) { used = true; break; }
            }
            if (!used) { usedPositions.Add(pos); return pos; }
        }
        return pickupPoints[Random.Range(0, pickupPoints.Length)].position;
    }
}
