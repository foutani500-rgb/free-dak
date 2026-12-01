using UnityEngine;

/// <summary>
/// حركات اللاعب الإجرائية (Procedural Animation) — منفصل عن بناء الجسم:
/// - يحوّل حالة اللاعب (سرعة/جري/انحناء/تصويب/قفز/حركة جانبية) إلى وضعيات.
/// - ميلان الجسم عند الحركة الجانبية (Lean)، وانحناء للأمام عند الجري.
/// - رفع السلاح عند التصويب، وخفضه عند المشي العادي.
/// - وضعية قفز: ثني الساقين ورفع الذراعين قليلاً.
/// - يعمل فوق HumanoidCharacter.UpdateLocomotion (يكملها ولا يستبدلها).
/// </summary>
public class PlayerAnimation : MonoBehaviour
{
    [Header("الميلان والانحناء")]
    [Tooltip("أقصى ميلان جانبي عند الحركة الجانبية بالدرجات.")]
    public float maxLeanAngle = 12f;
    [Tooltip("أقصى انحناء للأمام عند الجري بالدرجات.")]
    public float maxRunLean = 10f;
    [Tooltip("سرعة الانتقال بين الوضعيات.")]
    public float poseLerpSpeed = 10f;
    [Tooltip("ارتفاع السلاح عند التصويب (يُرفع للأمام والكتف).")]
    public float aimRaiseAmount = 0.15f;

    private HumanoidCharacter character;
    private PlayerController player;
    private float currentLean;
    private float currentForwardLean;
    private float currentAimRaise;

    private void Awake()
    {
        character = GetComponent<HumanoidCharacter>();
        player = GetComponent<PlayerController>();
        if (character == null) character = gameObject.AddComponent<HumanoidCharacter>();
    }

    private void Update()
    {
        if (player == null || character == null) return;
        Vector2 move = MobileInput.Instance != null ? MobileInput.Instance.MoveVector : Vector2.zero;
        bool aiming = false;
        WeaponSystem weapons = GetComponent<WeaponSystem>();
        if (weapons != null) aiming = weapons.IsAiming;
        UpdatePose(player.Velocity.magnitude, player.IsRunning, player.IsCrouching,
                   aiming, false, move.x, IsGrounded());
    }

    /// <summary>هل اللاعب على الأرض؟ (من CharacterController).</summary>
    private bool IsGrounded()
    {
        CharacterController cc = GetComponent<CharacterController>();
        return cc != null && cc.isGrounded;
    }

    /// <summary>يحدّث وضعية الجسم: ميلان جانبي + انحناء أمامي + رفع السلاح.</summary>
    public void UpdatePose(float speed, bool isRunning, bool isCrouching, bool isAiming,
                           bool isFiring, float strafe, bool isGrounded)
    {
        if (character == null) return;
        // الميلان الجانبي: يمين/يسار حسب اتجاه الحركة الجانبية.
        float targetLean = Mathf.Clamp(strafe, -1f, 1f) * maxLeanAngle;
        currentLean = Mathf.Lerp(currentLean, targetLean, Time.deltaTime * poseLerpSpeed);
        // الانحناء للأمام عند الجري، وأكثر عند التصويب أثناء الحركة.
        float targetForward = isRunning ? maxRunLean : (isAiming ? 4f : 0f);
        if (isCrouching) targetForward = -6f;
        currentForwardLean = Mathf.Lerp(currentForwardLean, targetForward, Time.deltaTime * poseLerpSpeed);
        // رفع السلاح عند التصويب.
        float targetRaise = isAiming ? aimRaiseAmount : 0f;
        currentAimRaise = Mathf.Lerp(currentAimRaise, targetRaise, Time.deltaTime * poseLerpSpeed);
        ApplyPose(isGrounded, isCrouching, speed);
    }

    /// <summary>يطبّق الوضعية على جذر الجسم (ميلان + رفع + وضعية قفز).</summary>
    private void ApplyPose(bool isGrounded, bool isCrouching, float speed)
    {
        if (character.Torso == null) return;
        // ميلان الجذع جانبياً وأمامياً (يُضاف فوق حركة HumanoidCharacter).
        character.Torso.localRotation = Quaternion.Euler(currentForwardLean, 0f, -currentLean);
        // عند القفز: رفع الساقين قليلاً (ثني الركب) عبر تدوير الساقين.
        if (!isGrounded)
        {
            if (character.LeftLeg != null)
                character.LeftLeg.localRotation = Quaternion.Euler(25f, 0f, 0f);
            if (character.RightLeg != null)
                character.RightLeg.localRotation = Quaternion.Euler(-15f, 0f, 0f);
        }
    }

    /// <summary>ميلان الجسم الحالي (للقراءة من أنظمة أخرى إن احتاجت).</summary>
    public float CurrentLean { get { return currentLean; } }
    /// <summary>انحناء الجسم للأمام الحالي.</summary>
    public float CurrentForwardLean { get { return currentForwardLean; } }
}
