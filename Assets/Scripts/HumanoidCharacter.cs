using UnityEngine;

/// <summary>
/// شخصية بشرية بسيطة مبنية من أجزاء Unity الأساسية فقط (بدون أصول خارجية)،
/// بنسب واقعية: رأس + خوذة، جذع، ذراعان، ساقان، بألوان واقعية
/// (جلد، ملابس عسكرية/داكنة). تُبنى بالكود عند التشغيل، ويمكن لاحقاً
/// استبدالها بنموذج واقعي دون تغيير السكربتات (المراجع نفسها).
/// الحركات كلها بالكود: تأرجح الذراعين والساقين، ميل الجسم عند الانحناء،
/// رفع السلاح عند التصويب، واهتزاز خفيف عند إطلاق النار.
/// </summary>
public class HumanoidCharacter : MonoBehaviour
{
    [Header("الألوان (خامات واقعية)")]
    [Tooltip("لون الجلد.")]
    public Color skinColor = new Color(0.85f, 0.65f, 0.5f);
    [Tooltip("لون الملابس (عسكري/داكن). يختلف لكل بوت لتمييزه.")]
    public Color clothesColor = new Color(0.2f, 0.25f, 0.18f);
    [Tooltip("لون الخوذة.")]
    public Color helmetColor = new Color(0.15f, 0.15f, 0.15f);
    [Tooltip("لون الحذاء.")]
    public Color bootsColor = new Color(0.12f, 0.1f, 0.08f);

    /// <summary>الرأس.</summary>
    public Transform Head { get; private set; }
    /// <summary>الجذع.</summary>
    public Transform Torso { get; private set; }
    /// <summary>الذراع اليسرى.</summary>
    public Transform LeftArm { get; private set; }
    /// <summary>الذراع اليمنى (تحمل السلاح).</summary>
    public Transform RightArm { get; private set; }
    /// <summary>الساق اليسرى.</summary>
    public Transform LeftLeg { get; private set; }
    /// <summary>الساق اليمنى.</summary>
    public Transform RightLeg { get; private set; }
    /// <summary>نقطة السلاح (طرف الذراع اليمنى).</summary>
    public Transform GunPivot { get; private set; }
    /// <summary>هل الشخصية منكسرة/مائلة للانحناء؟</summary>
    public bool IsCrouching { get; private set; }
    /// <summary>هل يصوّب الآن؟</summary>
    public bool IsAiming { get; private set; }

    private Transform bodyRoot;
    private float walkPhase;
    private float shootShake;
    private float crouchLean;

    private void Awake()
    {
        BuildBody();
    }

    /// <summary>يبني أجزاء الجسم من primitives ويخفي كبسولة المشهد إن وُجدت.</summary>
    public void BuildBody()
    {
        // إن أُعيد البناء (مثلاً بعد تغيير لون الملابس) احذف الجسم القديم أولاً.
        if (bodyRoot != null) Destroy(bodyRoot.gameObject);
        // أخفِ شبكة الكبسولة الأصلية (يبقى CharacterController للفيزياء).
        MeshRenderer capsuleMesh = GetComponent<MeshRenderer>();
        if (capsuleMesh != null) capsuleMesh.enabled = false;

        bodyRoot = new GameObject("Body").transform;
        bodyRoot.parent = transform;
        bodyRoot.localPosition = Vector3.zero;
        bodyRoot.localRotation = Quaternion.identity;

        // النسب: الطول الكلي ~1.8م. مركز CharacterController عند 0.9م.
        // الساقان: من 0 إلى 0.85م. الجذع: 0.85 إلى 1.45م. الرأس: 1.45 إلى 1.8م.
        LeftLeg = MakeLimb("LeftLeg", new Vector3(-0.12f, 0.42f, 0f), new Vector3(0.16f, 0.85f, 0.18f), clothesColor, new Vector3(-0.12f, 0.85f, 0f));
        RightLeg = MakeLimb("RightLeg", new Vector3(0.12f, 0.42f, 0f), new Vector3(0.16f, 0.85f, 0.18f), clothesColor, new Vector3(0.12f, 0.85f, 0f));
        // حذاء بسيط أسفل كل ساق.
        MakePart("LeftBoot", LeftLeg, new Vector3(0f, -0.42f, 0.05f), new Vector3(0.17f, 0.1f, 0.3f), bootsColor);
        MakePart("RightBoot", RightLeg, new Vector3(0f, -0.42f, 0.05f), new Vector3(0.17f, 0.1f, 0.3f), bootsColor);

        Torso = MakePart("Torso", bodyRoot, new Vector3(0f, 1.15f, 0f), new Vector3(0.48f, 0.6f, 0.28f), clothesColor).transform;
        // سترة/حقيبة ظهر داكنة على الجذع.
        MakePart("Vest", Torso, new Vector3(0f, 0.05f, 0.12f), new Vector3(0.4f, 0.45f, 0.08f), new Color(0.1f, 0.1f, 0.1f));

        LeftArm = MakeLimb("LeftArm", new Vector3(-0.32f, 1.25f, 0f), new Vector3(0.14f, 0.62f, 0.16f), clothesColor, new Vector3(-0.32f, 1.5f, 0f));
        RightArm = MakeLimb("RightArm", new Vector3(0.32f, 1.25f, 0f), new Vector3(0.14f, 0.62f, 0.16f), clothesColor, new Vector3(0.32f, 1.5f, 0f));
        // يدان بلون الجلد أسفل الذراعين.
        MakePart("LeftHand", LeftArm, new Vector3(0f, -0.33f, 0f), new Vector3(0.13f, 0.12f, 0.14f), skinColor);
        MakePart("RightHand", RightArm, new Vector3(0f, -0.33f, 0f), new Vector3(0.13f, 0.12f, 0.14f), skinColor);

        Head = MakePart("Head", bodyRoot, new Vector3(0f, 1.65f, 0f), new Vector3(0.26f, 0.28f, 0.26f), skinColor).transform;
        // خوذة فوق الرأس.
        GameObject helmet = MakePart("Helmet", Head, new Vector3(0f, 0.08f, 0f), new Vector3(0.3f, 0.16f, 0.3f), helmetColor);
        helmet.transform.localRotation = Quaternion.identity;

        // نقطة السلاح عند اليد اليمنى.
        GunPivot = new GameObject("GunPivot").transform;
        GunPivot.parent = RightArm;
        GunPivot.localPosition = new Vector3(0f, -0.35f, 0.15f);
        GunPivot.localRotation = Quaternion.identity;
        // سلاح بسيط: صندوق داكن (بندقية) يظهر في يد الشخصية.
        GameObject gun = MakePart("Gun", GunPivot, Vector3.zero, new Vector3(0.07f, 0.07f, 0.65f), new Color(0.08f, 0.08f, 0.08f));
        gun.transform.localPosition = new Vector3(0f, 0f, 0.2f);
    }

    /// <summary>ينشئ جزءاً مكعباً بلون/خامة واقعية.</summary>
    private GameObject MakePart(string name, Transform parent, Vector3 localPos, Vector3 size, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.parent = parent;
        part.transform.localPosition = localPos;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = size;
        Renderer r = part.GetComponent<Renderer>();
        if (r != null)
        {
            r.material = new Material(Shader.Find("Standard"));
            r.material.color = color;
            // خشونة واقعية خفيفة (لا لمعان بلاستيكي).
            r.material.SetFloat("_Glossiness", 0.25f);
        }
        // أجزاء الجسم لا تحتاج Collider (الـ CharacterController يكفي).
        Collider col = part.GetComponent<Collider>();
        if (col != null) Destroy(col);
        return part;
    }

    /// <summary>ينشئ طرفاً (ذراع/ساق) يدور من مفصله العلوي: نقطة محورية في الأعلى.</summary>
    private Transform MakeLimb(string name, Vector3 pos, Vector3 size, Color color, Vector3 pivotPos)
    {
        GameObject pivot = new GameObject(name + "Pivot");
        pivot.transform.parent = bodyRoot;
        pivot.transform.localPosition = pivotPos;
        pivot.transform.localRotation = Quaternion.identity;
        GameObject limb = MakePart(name, pivot.transform, new Vector3(0f, -size.y / 2f + 0.02f, 0f), size, color);
        limb.transform.parent = pivot.transform;
        return pivot.transform;
    }

    /// <summary>تُستدعى كل إطار: تأرجح الأطراف حسب سرعة الحركة، وميل الانحناء، ورفع السلاح.</summary>
    /// <param name="speed">السرعة الأفقية الحالية.</param>
    /// <param name="isRunning">هل يجري؟ (تأرجح أسرع وأوسع).</param>
    /// <param name="isAiming">هل يصوّب/يطلق؟ (رفع الذراع اليمنى للأمام).</param>
    public void UpdateLocomotion(float speed, bool isRunning, bool isAiming)
    {
        IsAiming = isAiming;
        float speedNorm = Mathf.Clamp01(speed / 9f);
        walkPhase += Time.deltaTime * (isRunning ? 11f : 7f) * Mathf.Max(speedNorm, 0.15f) * (speedNorm > 0.02f ? 1f : 0f);
        float swing = Mathf.Sin(walkPhase) * 35f * speedNorm * (isRunning ? 1.25f : 1f);
        float legSwing = Mathf.Sin(walkPhase) * 40f * speedNorm * (isRunning ? 1.2f : 1f);
        if (LeftArm != null) LeftArm.localRotation = Quaternion.Euler(isAiming ? -70f : swing, 0f, 0f);
        if (RightArm != null) RightArm.localRotation = Quaternion.Euler(isAiming ? -80f : -swing, 0f, 0f);
        if (LeftLeg != null) LeftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
        if (RightLeg != null) RightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
        // اهتزاز خفيف عند إطلاق النار يتلاشى بسرعة.
        shootShake = Mathf.MoveTowards(shootShake, 0f, Time.deltaTime * 30f);
        if (bodyRoot != null)
        {
            float lean = IsCrouching ? -18f : 0f;
            crouchLean = Mathf.Lerp(crouchLean, lean, Time.deltaTime * 10f);
            bodyRoot.localRotation = Quaternion.Euler(crouchLean + Random.Range(-shootShake, shootShake), 0f, 0f);
            bodyRoot.localPosition = new Vector3(0f, IsCrouching ? -0.25f : 0f, 0f);
        }
    }

    /// <summary>يضبط حالة الانحناء (ميل الجسم للأمام وخفضه).</summary>
    public void SetCrouch(bool crouching) { IsCrouching = crouching; }

    /// <summary>اهتزاز خفيف عند كل طلقة (يُستدعى من WeaponSystem/EnemyAI عند الإطلاق).</summary>
    public void PlayShootShake() { shootShake = 1.2f; }
}
