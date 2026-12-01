using UnityEngine;

/// <summary>
/// تحكم اللاعب: حركة سلسة (مشي/جري) بـ CharacterController، جاذبية، قفز، انحناء،
/// والدوران مع زاوية الكاميرا. يقرأ المدخل من MobileInput ويستخدم WeaponSystem و Health.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    [Header("الحركة")]
    [Tooltip("سرعة المشي (متر/ثانية).")]
    public float walkSpeed = 5f;
    [Tooltip("سرعة الجري (متر/ثانية) — تعمل عندما تتجاوز العصا 0.85.")]
    public float runSpeed = 9f;
    [Tooltip("سرعة الانحناء.")]
    public float crouchSpeed = 2.5f;
    [Tooltip("قوة القفز.")]
    public float jumpForce = 7f;
    [Tooltip("تسارع الجاذبية.")]
    public float gravity = 20f;
    [Tooltip("سرعة استدارة اللاعب نحو اتجاه الكاميرا.")]
    public float turnSpeed = 12f;

    [Header("الانحناء")]
    [Tooltip("ارتفاع CharacterController عند الوقوف.")]
    public float standHeight = 1.8f;
    [Tooltip("ارتفاع CharacterController عند الانحناء.")]
    public float crouchHeight = 1.1f;

    [Header("المراجع")]
    [Tooltip("الكاميرا (لأخذ زاويتها الأفقية).")]
    public Transform cameraTransform;
    [Tooltip("نظام الأسلحة.")]
    public WeaponSystem weaponSystem;
    [Tooltip("الشخصية البشرية (تُبنى تلقائياً إن لم تُسند).")]
    public HumanoidCharacter character;
    [Tooltip("تسارع الحركة (أعلى = استجابة أسرع).")]
    public float acceleration = 18f;

    /// <summary>هل اللاعب منحنٍ الآن؟</summary>
    public bool IsCrouching { get; private set; }
    /// <summary>هل اللاعب يجري الآن؟</summary>
    public bool IsRunning { get; private set; }
    /// <summary>هل يصوّب اللاعب الآن (ADS)؟</summary>
    public bool IsAiming { get; private set; }
    /// <summary>سرعة اللاعب الأفقية الحالية (لتنبؤ البوتات بحركته).</summary>
    public Vector3 Velocity { get; private set; }

    private CharacterController controller;
    private Health health;
    private float verticalVelocity;
    private Vector3 spawnPoint;
    private Vector3 currentHorizontalVelocity;
    private bool prevFiring;
    private GrenadeSystem grenadeSystem;
    private HealingSystem healingSystem;
    private FootstepSystem footstepSystem;
    private PlayerAnimation playerAnimation;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        spawnPoint = transform.position;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (weaponSystem == null) weaponSystem = GetComponent<WeaponSystem>();
        if (character == null) character = GetComponent<HumanoidCharacter>();
        if (character == null) character = gameObject.AddComponent<HumanoidCharacter>();
        grenadeSystem = GetComponent<GrenadeSystem>();
        if (grenadeSystem == null) grenadeSystem = gameObject.AddComponent<GrenadeSystem>();
        healingSystem = GetComponent<HealingSystem>();
        if (healingSystem == null) healingSystem = gameObject.AddComponent<HealingSystem>();
        footstepSystem = GetComponent<FootstepSystem>();
        if (footstepSystem == null) footstepSystem = gameObject.AddComponent<FootstepSystem>();
        playerAnimation = GetComponent<PlayerAnimation>();
        if (playerAnimation == null) playerAnimation = gameObject.AddComponent<PlayerAnimation>();
    }

    private void OnEnable()
    {
        if (health != null) health.OnDied.AddListener(OnPlayerDied);
    }

    private void OnDisable()
    {
        if (health != null) health.OnDied.RemoveListener(OnPlayerDied);
    }

    private void Update()
    {
        if (health != null && health.IsDead) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        MobileInput input = MobileInput.Instance;
        if (input == null) return;

        HandleCrouch(input);
        HandleAiming(input);
        HandleMovement(input);
        HandleActions(input);
    }

    /// <summary>التصويب: يبطئ الحركة ويقرّب الكاميرا عبر WeaponSystem.</summary>
    private void HandleAiming(MobileInput input)
    {
        IsAiming = input.IsAiming && weaponSystem != null && !weaponSystem.IsReloading;
        if (weaponSystem != null) weaponSystem.SetAiming(IsAiming);
    }

    /// <summary>يبدّل الانحناء عند الضغطة: يغيّر ارتفاع المتحكم والسرعة.</summary>
    private void HandleCrouch(MobileInput input)
    {
        if (input.CrouchPressed)
        {
            IsCrouching = !IsCrouching;
            controller.height = IsCrouching ? crouchHeight : standHeight;
            controller.center = new Vector3(0f, controller.height / 2f, 0f);
            if (character != null) character.SetCrouch(IsCrouching);
        }
    }

    /// <summary>يحرك اللاعب حسب العصا واتجاه الكاميرا، مع الجاذبية والقفز.</summary>
    private void HandleMovement(MobileInput input)
    {
        Vector2 move = input.MoveVector;
        IsRunning = move.magnitude > 0.85f && !IsCrouching && !IsAiming;
        float speed = IsCrouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed);
        // التصويب يبطئ الحركة حسب السلاح الحالي.
        if (IsAiming && weaponSystem != null && weaponSystem.CurrentWeapon != null)
            speed *= weaponSystem.CurrentWeapon.adsMoveSpeedMultiplier;

        // الاتجاه بالنسبة لزاوية الكاميرا الأفقية.
        float yaw = cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 wish = (forward * move.y + right * move.x);
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        // استدارة اللاعب نحو اتجاه الحركة (أو نحو الكاميرا عند الثبات والتصويب).
        if (wish.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(wish);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded)
        {
            verticalVelocity = -1f;
            if (input.JumpPressed && !IsCrouching)
                verticalVelocity = jumpForce;
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        // تسارع وتباطؤ سلس: تقترب السرعة الحالية من المطلوبة بسرعة، بلا تأخير محسوس.
        Vector3 targetHorizontal = wish * speed;
        currentHorizontalVelocity = Vector3.MoveTowards(currentHorizontalVelocity, targetHorizontal, acceleration * Time.deltaTime);
        Vector3 velocity = currentHorizontalVelocity;
        velocity.y = verticalVelocity;
        Velocity = new Vector3(velocity.x, 0f, velocity.z);
        controller.Move(velocity * Time.deltaTime);
        // حركة الشخصية: تأرجح الأطراف + رفع السلاح عند التصويب.
        if (character != null) character.UpdateLocomotion(currentHorizontalVelocity.magnitude, IsRunning, input.IsFiring);

        // السقوط خارج الخريطة: إعادة إلى نقطة الولادة.
        if (transform.position.y < -20f)
        {
            transform.position = spawnPoint;
            verticalVelocity = 0f;
        }
    }

    /// <summary>الإطلاق (مستمر للسلاح الأوتوماتيكي)، التعبئة، وتبديل السلاح، والقنبلة والعلاج.</summary>
    private void HandleActions(MobileInput input)
    {
        if (weaponSystem == null) return;
        // الإطلاق بلا تأخير: الأوتوماتيكي مستمر، ونصف الأوتوماتيكي طلقة واحدة عند كل ضغطة.
        if (input.IsFiring)
        {
            if (weaponSystem.CurrentWeapon != null && weaponSystem.CurrentWeapon.isAutomatic)
                weaponSystem.TryShoot();
            else if (!prevFiring)
                weaponSystem.TryShoot();
        }
        prevFiring = input.IsFiring;
        if (input.ReloadPressed) weaponSystem.Reload();
        if (input.SwitchPressed) weaponSystem.SwitchWeapon();
        if (input.GrenadePressed && grenadeSystem != null) grenadeSystem.ThrowGrenade();
        if (input.HealPressed && healingSystem != null) healingSystem.StartDefaultHeal();
        if (input.PausePressed && PauseMenu.Instance != null) PauseMenu.Instance.TogglePause();
        // حركات الشخصية الإجرائية: ميلان وانحناء ورفع سلاح (تكمل HumanoidCharacter).
        if (playerAnimation != null)
            playerAnimation.UpdatePose(Velocity.magnitude, IsRunning, IsCrouching, IsAiming,
                input.IsFiring, input.MoveVector.x, controller.isGrounded);
    }

    /// <summary>عند موت اللاعب: يوقف الحركة ويُبلغ مدير اللعبة لعرض شاشة الخسارة.</summary>
    private void OnPlayerDied()
    {
        Velocity = Vector3.zero;
        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied();
    }

    /// <summary>يعيد اللاعب إلى نقطة الولادة بصحة كاملة (لزر إعادة اللعب).</summary>
    public void Respawn()
    {
        transform.position = spawnPoint;
        transform.rotation = Quaternion.identity;
        verticalVelocity = 0f;
        IsCrouching = false;
        controller.height = standHeight;
        if (health != null) health.ResetHealth();
        if (weaponSystem != null) weaponSystem.EquipWeapon(0);
    }
}
