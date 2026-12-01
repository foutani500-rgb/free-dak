using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// مدخل اللمس للهاتف (Singleton).
/// - عصا التحكم اليسرى (MobileJoystick) للحركة.
/// - السحب على النصف الأيمن من الشاشة لتدوير الكاميرا والتصويب.
/// - أزرار: إطلاق (مستمر)، قفز، انحناء، تعبئة، تبديل سلاح.
/// الأحداث أحادية الضغطة (JumpPressed...) تُستهلك عند قراءتها مرة واحدة.
/// في المحرر (بدون لمس) يعمل أيضاً بالفأرة ولوحة المفاتيح للتجربة.
/// </summary>
public class MobileInput : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من المدخل.</summary>
    public static MobileInput Instance { get; private set; }

    [Header("المراجع")]
    [Tooltip("عصا التحكم الافتراضية اليسرى.")]
    public MobileJoystick joystick;
    [Tooltip("حساسية تدوير الكاميرا باللمس.")]
    public float lookSensitivity = 0.25f;

    /// <summary>اتجاه الحركة: X يمين/يسار، Y أمام/خلف (من العصا أو WASD في المحرر).</summary>
    public Vector2 MoveVector { get; private set; }
    /// <summary>هل زر الإطلاق مضغوط الآن (مستمر)؟</summary>
    public bool IsFiring { get; private set; }
    /// <summary>هل زر التصويب مضغوط الآن (ADS مستمر)؟</summary>
    public bool IsAiming { get; private set; }

    private Vector2 lookDeltaAccumulated;
    private bool jumpPressed, crouchPressed, reloadPressed, switchPressed;
    private bool grenadePressed, healPressed, pausePressed;
    private int lookFingerId = -1;
    private Vector2 lastLookPos;

    /// <summary>ضغطة قفز واحدة (تُستهلك عند القراءة).</summary>
    public bool JumpPressed { get { bool v = jumpPressed; jumpPressed = false; return v; } }
    /// <summary>ضغطة انحناء واحدة (تُستهلك عند القراءة).</summary>
    public bool CrouchPressed { get { bool v = crouchPressed; crouchPressed = false; return v; } }
    /// <summary>ضغطة تعبئة واحدة (تُستهلك عند القراءة).</summary>
    public bool ReloadPressed { get { bool v = reloadPressed; reloadPressed = false; return v; } }
    /// <summary>ضغطة تبديل سلاح واحدة (تُستهلك عند القراءة).</summary>
    public bool SwitchPressed { get { bool v = switchPressed; switchPressed = false; return v; } }
    /// <summary>ضغطة رمي قنبلة واحدة (تُستهلك عند القراءة).</summary>
    public bool GrenadePressed { get { bool v = grenadePressed; grenadePressed = false; return v; } }
    /// <summary>ضغطة علاج واحدة (تُستهلك عند القراءة).</summary>
    public bool HealPressed { get { bool v = healPressed; healPressed = false; return v; } }
    /// <summary>ضغطة إيقاف مؤقت واحدة (تُستهلك عند القراءة).</summary>
    public bool PausePressed { get { bool v = pausePressed; pausePressed = false; return v; } }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (joystick == null) joystick = FindObjectOfType<MobileJoystick>();
    }

    private void Update()
    {
        // الحركة من العصا، أو من WASD/الأسهم في المحرر للتجربة.
        Vector2 move = (joystick != null) ? joystick.Output : Vector2.zero;
        if (move == Vector2.zero)
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        MoveVector = Vector2.ClampMagnitude(move, 1f);

        HandleLookTouch();
        HandleEditorMouseLook();
        HandleEditorKeys();
    }

    /// <summary>يستهلك الكاميرا دلتا النظر المتراكمة في هذا الإطار ويصفّرها.</summary>
    public Vector2 ConsumeLookDelta()
    {
        Vector2 d = lookDeltaAccumulated;
        lookDeltaAccumulated = Vector2.zero;
        return d;
    }

    /// <summary>تُستدعى من زر الإطلاق عند الضغط/الرفع (زر مستمر).</summary>
    public void SetFiring(bool firing) { IsFiring = firing; }
    /// <summary>تُستدعى من زر القفز.</summary>
    public void PressJump() { jumpPressed = true; }
    /// <summary>تُستدعى من زر الانحناء.</summary>
    public void PressCrouch() { crouchPressed = true; }
    /// <summary>تُستدعى من زر التعبئة.</summary>
    public void PressReload() { reloadPressed = true; }
    /// <summary>تُستدعى من زر تبديل السلاح.</summary>
    public void PressSwitch() { switchPressed = true; }
    /// <summary>تُستدعى من زر التصويب عند الضغط/الرفع (تصويب مستمر).</summary>
    public void SetAiming(bool aiming) { IsAiming = aiming; }
    /// <summary>تُستدعى من زر القنبلة.</summary>
    public void PressGrenade() { grenadePressed = true; }
    /// <summary>تُستدعى من زر العلاج.</summary>
    public void PressHeal() { healPressed = true; }
    /// <summary>تُستدعى من زر الإيقاف المؤقت.</summary>
    public void PressPause() { pausePressed = true; }

    /// <summary>لمس النصف الأيمن: إصبع واحد يدوّر الكاميرا. تُتجاهل اللمسات فوق أزرار الواجهة.</summary>
    private void HandleLookTouch()
    {
        if (Input.touchCount == 0) return;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            // النصف الأيسر محجوز للعصا، وفوق عناصر الواجهة لا ندوّر الكاميرا.
            if (t.position.x < Screen.width * 0.4f) continue;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId)) continue;
            if (t.phase == TouchPhase.Began && lookFingerId == -1)
            {
                lookFingerId = t.fingerId;
                lastLookPos = t.position;
            }
            else if (t.fingerId == lookFingerId && (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary))
            {
                lookDeltaAccumulated += (t.position - lastLookPos) * lookSensitivity;
                lastLookPos = t.position;
            }
            else if (t.fingerId == lookFingerId && (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled))
            {
                lookFingerId = -1;
            }
        }
    }

    /// <summary>في المحرر: السحب بالفأرة (زر أيمن مضغوط) يدوّر الكاميرا للتجربة.</summary>
    private void HandleEditorMouseLook()
    {
#if UNITY_EDITOR
        if (Input.GetMouseButton(1))
            lookDeltaAccumulated += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 4f;
#endif
    }

    /// <summary>في المحرر: مفاتيح تجربة سريعة (مسافة=قفز، C=انحناء، R=تعبئة، Q=تبديل، زر أيسر=إطلاق).</summary>
    private void HandleEditorKeys()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
        if (Input.GetKeyDown(KeyCode.C)) crouchPressed = true;
        if (Input.GetKeyDown(KeyCode.R)) reloadPressed = true;
        if (Input.GetKeyDown(KeyCode.Q)) switchPressed = true;
        if (Input.GetKeyDown(KeyCode.G)) grenadePressed = true;
        if (Input.GetKeyDown(KeyCode.H)) healPressed = true;
        if (Input.GetKeyDown(KeyCode.P)) pausePressed = true;
        if (Input.GetMouseButton(1)) IsAiming = true;
        if (Input.GetMouseButtonUp(1)) IsAiming = false;
        if (Input.GetMouseButtonDown(0) && !IsPointerOverUI()) IsFiring = true;
        if (Input.GetMouseButtonUp(0)) IsFiring = false;
#endif
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
