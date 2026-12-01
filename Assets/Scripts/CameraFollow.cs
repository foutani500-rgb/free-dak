using UnityEngine;

/// <summary>
/// كاميرا خلف الكتف (منظور الشخص الثالث):
/// - زاوية أفقية (Yaw) وعمودية (Pitch) من سحب اللمس، مع تحديد Pitch.
/// - تصطدم بالجدران: Raycast من رأس اللاعب إلى موضع الكاميرا المطلوب، وتُسحب للداخل عند الاصطدام.
/// - حركة ناعمة (Lerp) وارتداد بسيط عند إطلاق النار.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("الهدف")]
    [Tooltip("اللاعب الذي تتبعه الكاميرا.")]
    public Transform target;
    [Tooltip("نقطة رأس اللاعب (نقطة بداية فحص الاصطدام). إن لم توجد تُستخدم نقطة فوق اللاعب.")]
    public Transform headPivot;

    [Header("المسافة والزاوية")]
    [Tooltip("المسافة خلف اللاعب.")]
    public float distance = 4.5f;
    [Tooltip("الارتفاع فوق نقطة الرأس.")]
    public float heightOffset = 1.6f;
    [Tooltip("إزاحة جانبية لكتف اللاعب (منظور خلف الكتف).")]
    public float shoulderOffset = 0.8f;
    [Tooltip("أقل زاوية عمودية (للأسفل).")]
    public float minPitch = -35f;
    [Tooltip("أعلى زاوية عمودية (للأعلى).")]
    public float maxPitch = 55f;
    [Tooltip("سرعة تنعيم حركة الكاميرا.")]
    public float smoothSpeed = 12f;

    [Header("الاصطدام")]
    [Tooltip("طبقات الجدران التي تصطدم بها الكاميرا.")]
    public LayerMask obstacleMask = -1;
    [Tooltip("نصف قطر كرة فحص الاصطدام.")]
    public float collisionRadius = 0.3f;

    /// <summary>الزاوية الأفقية الحالية.</summary>
    public float Yaw { get; private set; }
    /// <summary>الزاوية العمودية الحالية.</summary>
    public float Pitch { get; private set; }
    /// <summary>هل الكاميرا مقرّبة الآن (تصويب ADS)؟</summary>
    public bool IsAdsZoomed { get; private set; }

    private WeaponSystem weaponSystem;
    private float baseFov = 60f;
    private float targetFov = 60f;
    private Camera camComponent;

    private void Start()
    {
        if (target == null)
        {
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player != null) target = player.transform;
        }
        if (target != null) weaponSystem = target.GetComponent<WeaponSystem>();
        Yaw = target != null ? target.eulerAngles.y : 0f;
        Pitch = 10f;
        camComponent = GetComponent<Camera>();
        if (camComponent != null) baseFov = camComponent.fieldOfView;
        targetFov = baseFov;
    }

    /// <summary>يضبط تقريب التصويب: مجال رؤية أصغر (تقريب أكبر) عند التصويب.</summary>
    public void SetAdsZoom(bool zoomed, float zoomFov)
    {
        IsAdsZoomed = zoomed;
        targetFov = zoomed ? Mathf.Clamp(zoomFov, 20f, 60f) : baseFov;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        MobileInput input = MobileInput.Instance;
        if (input != null)
        {
            Vector2 look = input.ConsumeLookDelta();
            Yaw += look.x;
            // عكس المحور العمودي من الإعدادات إن فُعّل.
            float invert = (SettingsManager.Instance != null && SettingsManager.Instance.InvertY) ? 1f : -1f;
            Pitch = Mathf.Clamp(Pitch + look.y * invert, minPitch, maxPitch);
        }
        // الارتداد من إطلاق النار يرفع الكاميرا قليلاً.
        float recoil = weaponSystem != null ? weaponSystem.RecoilPitch : 0f;
        float recoilYaw = weaponSystem != null ? weaponSystem.RecoilYaw : 0f;

        // نقطة الرأس + الاتجاه المطلوب للكاميرا.
        Vector3 head = headPivot != null ? headPivot.position : target.position + Vector3.up * heightOffset;
        Quaternion rotation = Quaternion.Euler(Pitch + recoil, Yaw + recoilYaw, 0f);
        Vector3 desired = head - rotation * Vector3.forward * distance
                        + rotation * Vector3.right * shoulderOffset;

        // فحص الاصطدام: من الرأس إلى الموضع المطلوب، وإن اصطدمنا نسحب الكاميرا للداخل.
        float finalDistance = distance;
        Vector3 dir = (desired - head).normalized;
        float dist = Vector3.Distance(head, desired);
        RaycastHit hit;
        if (Physics.SphereCast(head, collisionRadius, dir, out hit, dist, obstacleMask))
        {
            finalDistance = Mathf.Max(0.5f, hit.distance - 0.2f);
            desired = head + dir * finalDistance;
        }

        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
        // اهتزاز الشاشة يُضاف بعد التنعيم حتى لا يلغيها Lerp.
        if (ScreenShake.Instance != null)
            transform.position += transform.TransformDirection(ScreenShake.Instance.GetOffset());
        // تقريب التصويب: مجال الرؤية ينتقل بسلاسة نحو الهدف.
        if (camComponent != null)
            camComponent.fieldOfView = Mathf.Lerp(camComponent.fieldOfView, targetFov, Time.deltaTime * 10f);
        float roll = ScreenShake.Instance != null ? ScreenShake.Instance.GetRoll() : 0f;
        transform.rotation = Quaternion.LookRotation(head - transform.position + Vector3.up * 0.3f) * Quaternion.Euler(0f, 0f, roll);
    }
}
