using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>عصا تحكم افتراضية (Joystick) مبنية على واجهة Unity فقط.
/// تُركَّب على صورة خلفية العصا، وتحرّك مقبضها (Knob) داخل نصف قطر محدد.
/// تُستخدم من MobileInput لقراءة اتجاه الحركة. لا تحتاج أي حزمة خارجية.</summary>
public class MobileJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("المراجع")]
    [Tooltip("مقبض العصا (الصورة الداخلية) الذي يتحرك مع الإصبع.")]
    public RectTransform knob;
    [Tooltip("أقصى مسافة يتحركها المقبض بالبكسل.")]
    public float radius = 90f;

    /// <summary>اتجاه الحركة الناتج عن العصا: X يمين/يسار، Y أمام/خلف. القيمة بين -1 و 1.</summary>
    public Vector2 Output { get; private set; }

    private RectTransform background;

    private void Awake()
    {
        background = GetComponent<RectTransform>();
        if (knob == null && transform.childCount > 0)
            knob = transform.GetChild(0).GetComponent<RectTransform>();
        if (knob == null)
        {
            GameObject knobGo = GameObject.Find("JoystickKnob");
            if (knobGo != null) knob = knobGo.GetComponent<RectTransform>();
        }
    }

    /// <summary>عند لمس العصا: نبدأ السحب من موضع اللمس.</summary>
    public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }

    /// <summary>عند السحب: نحسب الإزاحة من مركز الخلفية ونقيدها داخل نصف القطر.</summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (background == null) return;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out local))
            return;
        Vector2 clamped = Vector2.ClampMagnitude(local, radius);
        if (knob != null) knob.anchoredPosition = clamped;
        Output = clamped / radius;
    }

    /// <summary>عند رفع الإصبع: نعيد المقبض إلى المركز ونصفّر الإخراج.</summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        Output = Vector2.zero;
    }
}
