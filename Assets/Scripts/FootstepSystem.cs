using UnityEngine;

/// <summary>
/// نظام خطوات الأقدام:
/// - يصدر صوت خطوة كلما قطع اللاعب مسافة معينة أثناء المشي/الجري.
/// - الفاصل أقصر عند الجري، وأطول عند المشي، ولا خطوات عند الوقوف.
/// - الخطوات تُسمَع فقط عندما يكون اللاعب على الأرض (متصل بالأرض).
/// - الصوت عبر AudioManager (مقاطع اختيارية — بلا صوت إن كانت فارغة).
/// </summary>
public class FootstepSystem : MonoBehaviour
{
    [Header("المسافات")]
    [Tooltip("المسافة بالمتر بين خطوتين أثناء المشي.")]
    public float stepDistanceWalk = 1.8f;
    [Tooltip("المسافة بالمتر بين خطوتين أثناء الجري.")]
    public float stepDistanceRun = 2.4f;
    [Tooltip("أقل سرعة تُحسب كحركة (أبطأ منها = وقوف، بلا خطوات).")]
    public float minSpeedForSteps = 0.5f;

    private PlayerController player;
    private CharacterController controller;
    private float distanceSinceStep;
    private Vector3 lastPosition;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (player == null || controller == null) return;
        // لا خطوات في الهواء (قفز) أو عند الوقوف.
        if (!controller.isGrounded) { lastPosition = transform.position; return; }
        float speed = player.Velocity.magnitude;
        if (speed < minSpeedForSteps) { lastPosition = transform.position; distanceSinceStep = 0f; return; }
        float moved = Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
        distanceSinceStep += moved;
        float stepDistance = player.IsRunning ? stepDistanceRun : stepDistanceWalk;
        if (distanceSinceStep >= stepDistance)
        {
            distanceSinceStep = 0f;
            PlayStep(speed);
        }
    }

    /// <summary>يشغّل صوت خطوة (أعلى قليلاً عند الجري).</summary>
    private void PlayStep(float speed)
    {
        if (AudioManager.Instance == null) return;
        float speedNorm = Mathf.Clamp01(speed / 9f);
        AudioManager.Instance.PlayFootstep(speedNorm);
    }

    /// <summary>يعيد ضبط عداد المسافة (مثلاً بعد النقل الفوري للاعب).</summary>
    public void ResetSteps()
    {
        distanceSinceStep = 0f;
        lastPosition = transform.position;
    }
}
