using UnityEngine;

/// <summary>
/// نظام القنابل للاعب:
/// - مخزون قنابل (يبدأ بقنبلتين، والحد 3)، يُزاد من الأرض (GrenadePickup).
/// - الرمي بزر القنبلة: يعرض خط القوس المتوقع أولاً ثم يرمي.
/// - خط القوس: LineRenderer بنقاط محسوبة من معادلة المقذوف (بلا فيزياء حقيقية).
/// - الرمي له فترة تهدئة قصيرة حتى لا تُرمى قنبلتان في نفس اللحظة.
/// </summary>
public class GrenadeSystem : MonoBehaviour
{
    [Header("المخزون")]
    [Tooltip("عدد القنابل عند البداية.")]
    public int startGrenades = 2;
    [Tooltip("أقصى عدد قنابل يحمله اللاعب.")]
    public int maxGrenades = 3;

    [Header("الرمي")]
    [Tooltip("قوة الرمي (سرعة القنبلة الابتدائية).")]
    public float throwForce = 14f;
    [Tooltip("زاوية الرمي للأعلى بالدرجات.")]
    public float throwUpAngle = 25f;
    [Tooltip("فترة التهدئة بين رميتين بالثواني.")]
    public float throwCooldown = 0.8f;
    [Tooltip("ضرر القنبلة.")]
    public float grenadeDamage = 80f;
    [Tooltip("نصف قطر انفجار القنبلة.")]
    public float blastRadius = 6f;

    [Header("خط القوس")]
    [Tooltip("عدد نقاط خط القوس المتوقع.")]
    public int arcPointCount = 20;
    [Tooltip("مدة عرض خط القوس قبل الرمي.")]
    public float arcPreviewTime = 0.35f;

    /// <summary>عدد القنابل الحالي.</summary>
    public int GrenadeCount { get; private set; }
    /// <summary>أقصى عدد قنابل (للقراءة من الواجهة).</summary>
    public int MaxGrenades { get { return maxGrenades; } }
    /// <summary>هل خط القوس معروض الآن؟</summary>
    public bool IsPreviewing { get; private set; }

    private Camera playerCamera;
    private LineRenderer arcLine;
    private float lastThrowTime = -10f;
    private float previewUntil;

    private void Awake()
    {
        GrenadeCount = startGrenades;
        if (maxGrenades < 1) maxGrenades = 1;
        GrenadeCount = Mathf.Clamp(GrenadeCount, 0, maxGrenades);
        playerCamera = Camera.main;
        SetupArcLine();
    }

    private void Update()
    {
        // إخفاء خط القوس بعد انتهاء مدته.
        if (IsPreviewing && Time.time > previewUntil)
        {
            IsPreviewing = false;
            if (arcLine != null) arcLine.enabled = false;
        }
    }

    /// <summary>ينشئ LineRenderer لخط القوس (نقاط صفراء متقطعة الشكل).</summary>
    private void SetupArcLine()
    {
        GameObject go = new GameObject("GrenadeArc");
        go.transform.parent = transform;
        arcLine = go.AddComponent<LineRenderer>();
        arcLine.positionCount = arcPointCount;
        arcLine.startWidth = 0.06f;
        arcLine.endWidth = 0.06f;
        arcLine.enabled = false;
        arcLine.material = new Material(Shader.Find("Unlit/Color"));
        arcLine.material.color = Color.yellow;
    }

    /// <summary>يرمي قنبلة إن وُجدت وإن انتهت فترة التهدئة.</summary>
    public void ThrowGrenade()
    {
        if (GrenadeCount <= 0) return;
        if (Time.time - lastThrowTime < throwCooldown) return;
        Camera cam = playerCamera != null ? playerCamera : Camera.main;
        if (cam == null) return;
        // اتجاه الرمي: أمام الكاميرا مع ميل للأعلى.
        Vector3 dir = cam.transform.forward;
        dir = Quaternion.Euler(-throwUpAngle, 0f, 0f) * dir;
        Vector3 origin = transform.position + Vector3.up * 1.4f + cam.transform.forward * 0.6f;
        ShowArcPreview(origin, dir.normalized * throwForce);
        Grenade.Create(origin, dir.normalized * throwForce, gameObject, grenadeDamage, blastRadius);
        GrenadeCount--;
        lastThrowTime = Time.time;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayThrow();
        if (UIManager.Instance != null) UIManager.Instance.UpdateGrenadeCount(GrenadeCount, maxGrenades);
    }

    /// <summary>يعرض خط القوس المتوقع من نقطة وسرعة ابتدائية (معادلة المقذوف).</summary>
    public void ShowArcPreview(Vector3 origin, Vector3 velocity)
    {
        if (arcLine == null) return;
        float step = 0.08f;
        Vector3 pos = origin;
        Vector3 vel = velocity;
        for (int i = 0; i < arcPointCount; i++)
        {
            arcLine.SetPosition(i, pos);
            vel += Physics.gravity * step;
            pos += vel * step;
            // توقف الخط عند اصطدامه بالأرض.
            if (pos.y < 0.1f) { arcLine.SetPosition(i, new Vector3(pos.x, 0.1f, pos.z)); break; }
        }
        arcLine.enabled = true;
        IsPreviewing = true;
        previewUntil = Time.time + arcPreviewTime;
    }

    /// <summary>يضيف قنابل إلى المخزون (حتى الحد الأقصى).</summary>
    public void AddGrenades(int count)
    {
        if (count <= 0) return;
        GrenadeCount = Mathf.Clamp(GrenadeCount + count, 0, maxGrenades);
        if (UIManager.Instance != null) UIManager.Instance.UpdateGrenadeCount(GrenadeCount, maxGrenades);
    }
}
