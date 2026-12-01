using UnityEngine;

/// <summary>
/// أنواع الأغراض القابلة للالتقاط من الأرض.
/// </summary>
public enum PickupType
{
    /// <summary>ذخيرة احتياطية.</summary>
    Ammo,
    /// <summary>علاج (ضمادة/حقيبة إسعاف/مشروب طاقة).</summary>
    Health,
    /// <summary>درع إضافي.</summary>
    Armor,
    /// <summary>سلاح جديد.</summary>
    Weapon,
    /// <summary>قنابل يدوية.</summary>
    Grenade
}

/// <summary>
/// أساس كل غرض قابل للالتقاط:
/// - يطفو ويدور فوق الأرض حتى يلفت النظر، ويُضاء بلون نوعه.
/// - عند دخول اللاعب منطقة الالتقاط يُطبَّق التأثير ويختفي.
/// - يُعاد ظهوره بعد زمن (الأغراض فقط — وليس البوتات).
/// - تُبنى الأشكال من primitives، بلا أصول خارجية.
/// </summary>
public abstract class Pickup : MonoBehaviour
{
    [Header("النوع")]
    [Tooltip("نوع الغرض (ذخيرة/علاج/درع/سلاح/قنبلة).")]
    public PickupType pickupType = PickupType.Ammo;
    [Tooltip("كمية الغرض (طلقات/صحة/درع/قنابل).")]
    public int amount = 30;

    [Header("إعادة الظهور")]
    [Tooltip("هل يعود الغرض بعد التقاطه؟ (الأغراض نعم، والبوتات لا).")]
    public bool respawns = true;
    [Tooltip("زمن إعادة الظهور بالثواني بعد الالتقاط.")]
    public float respawnTime = 30f;

    [Header("الحركة والشكل")]
    [Tooltip("ارتفاع الطفو عن الأرض.")]
    public float bobHeight = 0.25f;
    [Tooltip("سرعة الطفو والدوران.")]
    public float bobSpeed = 2f;
    [Tooltip("لون الغرض (يُحدد حسب النوع إن لم يُضبط).")]
    public Color pickupColor = Color.yellow;

    /// <summary>هل الغرض متاح للالتقاط الآن؟</summary>
    public bool IsAvailable { get; private set; }

    private Vector3 basePosition;
    private float bobPhase;
    private float respawnAt;
    private Renderer visualRenderer;
    private Collider triggerCollider;

    protected virtual void Awake()
    {
        basePosition = transform.position;
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        IsAvailable = true;
        BuildVisual();
        EnsureTrigger();
    }

    private void Update()
    {
        // إعادة الظهور بعد انتهاء المؤقت.
        if (!IsAvailable && respawns && Time.time >= respawnAt)
            Respawn();
        if (!IsAvailable) return;
        // طفو ودوران مستمران.
        bobPhase += Time.deltaTime * bobSpeed;
        transform.position = basePosition + Vector3.up * (Mathf.Sin(bobPhase) * bobHeight + bobHeight);
        transform.Rotate(Vector3.up, 45f * Time.deltaTime, Space.World);
    }

    /// <summary>يبني الشكل المرئي للغرض (يُستبدل في الأصناف الفرعية).</summary>
    protected virtual void BuildVisual()
    {
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "PickupVisual";
        visual.transform.parent = transform;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        visualRenderer = visual.GetComponent<Renderer>();
        if (visualRenderer != null)
        {
            visualRenderer.material = new Material(Shader.Find("Standard"));
            visualRenderer.material.color = pickupColor;
            visualRenderer.material.SetFloat("_Glossiness", 0.4f);
            visualRenderer.material.EnableKeyword("_EMISSION");
            visualRenderer.material.SetColor("_EmissionColor", pickupColor * 0.4f);
        }
        Collider col = visual.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    /// <summary>يضمن وجود Collider كمشغّل (Trigger) للالتقاط عند الاقتراب.</summary>
    private void EnsureTrigger()
    {
        triggerCollider = GetComponent<Collider>();
        if (triggerCollider == null) triggerCollider = gameObject.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        BoxCollider box = triggerCollider as BoxCollider;
        if (box != null) box.size = new Vector3(1.6f, 1.6f, 1.6f);
    }

    /// <summary>عند دخول اللاعب منطقة الالتقاط: يُطبَّق التأثير إن كان متاحاً.</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!IsAvailable) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        Health health = player.GetComponent<Health>();
        if (health != null && health.IsDead) return;
        if (ApplyEffect(player))
            Collect(player);
    }

    /// <summary>يطبّق تأثير الغرض على اللاعب. يعيد false إن لم يكن اللاعب بحاجته (فلا يُستهلك).</summary>
    protected abstract bool ApplyEffect(PlayerController player);

    /// <summary>بعد الالتقاط الناجح: صوت + إخفاء + جدولة إعادة الظهور.</summary>
    protected virtual void Collect(PlayerController player)
    {
        IsAvailable = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();
        if (UIManager.Instance != null) UIManager.Instance.ShowMessage(PickupMessage());
        gameObject.SetActive(false);
        if (respawns) respawnAt = Time.time + respawnTime;
        else respawnAt = float.MaxValue;
    }

    /// <summary>رسالة الالتقاط الظاهرة للاعب (تُستبدل في الأصناف الفرعية).</summary>
    protected virtual string PickupMessage()
    {
        return "التقطت غرضاً!";
    }

    /// <summary>يعيد ظهور الغرض في مكانه الأصلي.</summary>
    public virtual void Respawn()
    {
        IsAvailable = true;
        transform.position = basePosition;
        gameObject.SetActive(true);
    }
}
