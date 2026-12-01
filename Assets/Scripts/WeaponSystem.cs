using UnityEngine;

/// <summary>
/// نظام الأسلحة: إطلاق Raycast من منتصف الكاميرا، ارتداد، خط طلقة (Tracer)
/// بـ LineRenderer، وميض فوهة، صوت، تعبئة، وتبديل بين سلاحين.
/// يُركَّب على اللاعب، ويحتاج مرجع الكاميرا ونقطة الفوهة.
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    [Header("الأسلحة")]
    [Tooltip("قائمة الأسلحة المتاحة (أسند أصول Rifle و Pistol من Assets/Data).")]
    public WeaponData[] weapons;
    [Tooltip("مؤشر السلاح الحالي في القائمة.")]
    public int currentWeaponIndex = 0;

    [Header("المراجع")]
    [Tooltip("الكاميرا التي يُطلق من منتصفها.")]
    public Camera playerCamera;
    [Tooltip("نقطة خروج الطلقة (طرف السلاح).")]
    public Transform muzzlePoint;
    [Tooltip("ضوء وميض الفوهة (اختياري).")]
    public Light muzzleFlashLight;
    [Tooltip("مصدر الصوت (يُنشأ تلقائياً إن لم يوجد).")]
    public AudioSource audioSource;

    [Header("خط الطلقة")]
    [Tooltip("مادة خط الطلقة (إن لم توجد تُنشأ مادة بيضاء).")]
    public Material tracerMaterial;

    /// <summary>السلاح الحالي.</summary>
    public WeaponData CurrentWeapon { get { return (weapons != null && weapons.Length > 0) ? weapons[currentWeaponIndex] : null; } }
    /// <summary>الطلقات المتبقية في مخزن السلاح الحالي.</summary>
    public int CurrentAmmo { get; private set; }
    /// <summary>الذخيرة الاحتياطية لكل سلاح (بنفس ترتيب weapons).</summary>
    public int[] ReserveAmmo { get; private set; }
    /// <summary>هل يعيد التعبئة الآن؟</summary>
    public bool IsReloading { get; private set; }
    /// <summary>هل يصوّب اللاعب الآن (ADS)؟</summary>
    public bool IsAiming { get; private set; }
    /// <summary>ارتداد متراكم يُطبَّق على الكاميرا (يقرؤه CameraFollow).</summary>
    public float RecoilPitch { get; private set; }
    /// <summary>ارتداد جانبي متراكم (يمين/يسار).</summary>
    public float RecoilYaw { get; private set; }
    /// <summary>تشتت الطلقة الحالي مع التصويب والحركة.</summary>
    public float CurrentSpread { get; private set; }

    private float lastShotTime;
    private float reloadEndTime;
    private LineRenderer tracer;
    private float tracerUntil;
    private float flashUntil;
    private int recoilPatternIndex;
    private Vector3 weaponSwayOffset;
    private float bobPhase;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        // إن لم تُسند نقطة الفوهة، استخدم نقطة السلاح في الشخصية البشرية.
        if (muzzlePoint == null)
        {
            HumanoidCharacter hc = GetComponent<HumanoidCharacter>();
            if (hc != null && hc.GunPivot != null) muzzlePoint = hc.GunPivot;
        }
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        SetupTracer();
        InitReserveAmmo();
        if (muzzleFlashLight != null) muzzleFlashLight.enabled = false;
    }

    /// <summary>يهيئ الذخيرة الاحتياطية لكل سلاح (نصف الحد الأقصى عند البداية).</summary>
    private void InitReserveAmmo()
    {
        if (weapons == null || weapons.Length == 0) { ReserveAmmo = new int[0]; return; }
        ReserveAmmo = new int[weapons.Length];
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] == null) continue;
            int max = Mathf.Max(1, weapons[i].reserveAmmoMax);
            ReserveAmmo[i] = max / 2;
        }
    }

    /// <summary>ذخيرة السلاح الاحتياطية بالمؤشر (0 إن كان المؤشر خارج النطاق).</summary>
    public int GetReserveAmmo(int index)
    {
        if (ReserveAmmo == null || index < 0 || index >= ReserveAmmo.Length) return 0;
        return ReserveAmmo[index];
    }

    /// <summary>يضيف ذخيرة احتياطية لسلاح (حتى حده الأقصى).</summary>
    public void AddReserveAmmo(int index, int count)
    {
        if (ReserveAmmo == null || index < 0 || index >= ReserveAmmo.Length || count <= 0) return;
        if (weapons == null || weapons[index] == null) return;
        ReserveAmmo[index] = Mathf.Min(weapons[index].reserveAmmoMax, ReserveAmmo[index] + count);
    }

    /// <summary>هل يملك اللاعب هذا السلاح أصلاً؟</summary>
    public bool HasWeapon(WeaponData weapon)
    {
        return IndexOfWeapon(weapon) >= 0;
    }

    /// <summary>مؤشر سلاح في القائمة (-1 إن لم يوجد).</summary>
    public int IndexOfWeapon(WeaponData weapon)
    {
        if (weapons == null || weapon == null) return -1;
        for (int i = 0; i < weapons.Length; i++)
            if (weapons[i] == weapon) return i;
        return -1;
    }

    /// <summary>يلتقط سلاحاً جديداً من الأرض: يضيفه للقائمة ويجهّزه فوراً.</summary>
    public void PickupWeapon(WeaponData weapon)
    {
        if (weapon == null) return;
        if (HasWeapon(weapon)) { AddReserveAmmo(IndexOfWeapon(weapon), weapon.magazineSize); return; }
        if (weapons == null || weapons.Length == 0)
        {
            weapons = new WeaponData[] { weapon };
            ReserveAmmo = new int[] { weapon.magazineSize };
            EquipWeapon(0);
            return;
        }
        WeaponData[] expanded = new WeaponData[weapons.Length + 1];
        for (int i = 0; i < weapons.Length; i++) expanded[i] = weapons[i];
        expanded[weapons.Length] = weapon;
        weapons = expanded;
        int[] newReserve = new int[ReserveAmmo.Length + 1];
        for (int i = 0; i < ReserveAmmo.Length; i++) newReserve[i] = ReserveAmmo[i];
        newReserve[ReserveAmmo.Length] = weapon.magazineSize;
        ReserveAmmo = newReserve;
        EquipWeapon(weapons.Length - 1);
    }

    /// <summary>يضبط حالة التصويب (ADS): يقرّب الكاميرا ويقلل التشتت والسرعة.</summary>
    public void SetAiming(bool aiming)
    {
        if (IsAiming == aiming) return;
        IsAiming = aiming;
        if (Camera.main != null && CurrentWeapon != null)
        {
            CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
            if (cam != null) cam.SetAdsZoom(aiming, CurrentWeapon.zoomFov);
        }
    }

    /// <summary>التشتت الحالي: أساسي × مضاعف التصويب × مضاعف الحركة.</summary>
    public float GetCurrentSpread()
    {
        if (CurrentWeapon == null) return 1f;
        float spread = CurrentWeapon.spread;
        if (IsAiming) spread *= CurrentWeapon.aimSpreadMultiplier;
        PlayerController pc = GetComponent<PlayerController>();
        if (pc != null && pc.Velocity.magnitude > 4f) spread *= 1.5f;
        if (pc != null && pc.IsCrouching) spread *= 0.8f;
        return Mathf.Max(0.1f, spread);
    }

    private void Start()
    {
        // إعادة محاولة ربط نقطة الفوهة (قد تكون الشخصية بُنيت بعد Awake).
        if (muzzlePoint == null)
        {
            HumanoidCharacter hc = GetComponent<HumanoidCharacter>();
            if (hc != null && hc.GunPivot != null) muzzlePoint = hc.GunPivot;
        }
        EquipWeapon(0);
    }

    private void Update()
    {
        // إنهاء التعبئة عند انتهاء وقتها: يُعبَّأ من الذخيرة الاحتياطية فقط.
        if (IsReloading && Time.time >= reloadEndTime)
        {
            IsReloading = false;
            if (CurrentWeapon != null)
            {
                int need = CurrentWeapon.magazineSize - CurrentAmmo;
                int take = Mathf.Min(need, GetReserveAmmo(currentWeaponIndex));
                CurrentAmmo += take;
                if (ReserveAmmo != null && currentWeaponIndex >= 0 && currentWeaponIndex < ReserveAmmo.Length)
                    ReserveAmmo[currentWeaponIndex] -= take;
            }
        }
        // إخفاء خط الطلقة ووميض الفوهة بعد وقت قصير.
        if (tracer != null && Time.time > tracerUntil) tracer.enabled = false;
        if (muzzleFlashLight != null && Time.time > flashUntil) muzzleFlashLight.enabled = false;
        // الارتداد يعود تدريجياً إلى الصفر.
        RecoilPitch = Mathf.MoveTowards(RecoilPitch, 0f, Time.deltaTime * 4f);
        RecoilYaw = Mathf.MoveTowards(RecoilYaw, 0f, Time.deltaTime * 4f);
        // تمايل السلاح واهتزازه مع الحركة (Sway/Bob) — يُقرأ من الشخصية.
        UpdateWeaponSway();
    }

    /// <summary>تمايل السلاح واهتزازه مع الحركة (Bob) — لا يستهلك دلتا النظر (للكاميرا).</summary>
    private void UpdateWeaponSway()
    {
        if (CurrentWeapon == null || muzzlePoint == null) return;
        PlayerController pc = GetComponent<PlayerController>();
        float speed = pc != null ? pc.Velocity.magnitude : 0f;
        bobPhase += Time.deltaTime * (2f + speed);
        float bob = Mathf.Sin(bobPhase) * CurrentWeapon.bobAmount * Mathf.Clamp01(speed / 9f);
        // تمايل خفيف مع الحركة فقط؛ دلتا النظر تبقى للكاميرا ولا تُستهلك هنا.
        weaponSwayOffset = Vector3.Lerp(weaponSwayOffset,
            new Vector3(0f, bob, 0f), Time.deltaTime * 8f);
        CurrentSpread = GetCurrentSpread();
    }

    /// <summary>ينشئ LineRenderer لخط الطلقة إن لم يكن موجوداً.</summary>
    private void SetupTracer()
    {
        tracer = GetComponent<LineRenderer>();
        if (tracer == null) tracer = gameObject.AddComponent<LineRenderer>();
        tracer.positionCount = 2;
        tracer.startWidth = 0.03f;
        tracer.endWidth = 0.03f;
        tracer.enabled = false;
        if (tracerMaterial != null) tracer.material = tracerMaterial;
        else
        {
            tracer.material = new Material(Shader.Find("Unlit/Color"));
            tracer.material.color = Color.yellow;
        }
    }

    /// <summary>يجهّز سلاحاً بالمؤشر: يملأ المخزن ويلغي التعبئة.</summary>
    public void EquipWeapon(int index)
    {
        if (weapons == null || weapons.Length == 0) return;
        currentWeaponIndex = Mathf.Clamp(index, 0, weapons.Length - 1);
        IsReloading = false;
        if (CurrentWeapon != null) CurrentAmmo = CurrentWeapon.magazineSize;
    }

    /// <summary>يبدّل إلى السلاح التالي في القائمة.</summary>
    public void SwitchWeapon()
    {
        if (weapons == null || weapons.Length < 2 || IsReloading) return;
        EquipWeapon((currentWeaponIndex + 1) % weapons.Length);
    }

    /// <summary>يبدأ إعادة التعبئة إن كان المخزن غير ممتلئ وكانت هناك ذخيرة احتياطية.</summary>
    public void Reload()
    {
        if (CurrentWeapon == null || IsReloading) return;
        if (CurrentAmmo >= CurrentWeapon.magazineSize) return;
        if (GetReserveAmmo(currentWeaponIndex) <= 0) return;
        IsReloading = true;
        reloadEndTime = Time.time + CurrentWeapon.reloadTime;
        PlayClip(CurrentWeapon.reloadClip);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReload(CurrentWeapon);
    }

    /// <summary>يحاول إطلاق طلقة واحدة (يحترم سرعة الإطلاق والتعبئة والمخزن).</summary>
    public void TryShoot()
    {
        if (CurrentWeapon == null || IsReloading) return;
        if (Time.time - lastShotTime < CurrentWeapon.fireRate) return;
        if (CurrentAmmo <= 0)
        {
            PlayClip(CurrentWeapon.emptyClip);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayEmptyClick(CurrentWeapon);
            lastShotTime = Time.time;
            Reload();
            return;
        }
        lastShotTime = Time.time;
        CurrentAmmo--;
        if (GameManager.Instance != null) GameManager.Instance.RegisterShotFired();
        ShootRaycast();
        ApplyRecoilPattern();
        PlayClip(CurrentWeapon.shootClip);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayShoot(CurrentWeapon);
        if (ScreenShake.Instance != null) ScreenShake.Instance.ShakeShoot();
        if (CrosshairSpread.Instance != null) CrosshairSpread.Instance.OnShotFired();
        if (muzzleFlashLight != null)
        {
            muzzleFlashLight.enabled = true;
            flashUntil = Time.time + 0.05f;
        }
    }

    /// <summary>نمط الارتداد: كل طلقة ترفع الكاميرا، والاتجاه الجانبي يتناوب في نمط ثابت.</summary>
    private void ApplyRecoilPattern()
    {
        if (CurrentWeapon == null) return;
        recoilPatternIndex++;
        // نمط جانبي: يمين، يسار، يمين، يسار... بقوة recoilSide.
        float side = (recoilPatternIndex % 2 == 0) ? CurrentWeapon.recoilSide : -CurrentWeapon.recoilSide;
        RecoilPitch += CurrentWeapon.recoil;
        RecoilYaw += side;
        HumanoidCharacter hc = GetComponent<HumanoidCharacter>();
        if (hc != null) hc.PlayShootShake();
    }

    /// <summary>يطلق Raycast من منتصف الكاميرا مع التشتت، ويضرّ أول كائن يصيبه، ويرسم خط الطلقة.</summary>
    private void ShootRaycast()
    {
        if (playerCamera == null || CurrentWeapon == null) return;
        int pellets = Mathf.Max(1, CurrentWeapon.pelletCount);
        for (int i = 0; i < pellets; i++)
            ShootOnePellet();
    }

    /// <summary>طلقة/كرية واحدة: Raycast بتشتت مستقل، وضرر ورقم ضرر وعلامة إصابة.</summary>
    private void ShootOnePellet()
    {
        Vector3 origin = playerCamera.transform.position;
        float spread = GetCurrentSpread();
        Vector3 dir = playerCamera.transform.forward;
        // التشتت: إزاحة عشوائية صغيرة في الاتجاه (تقل عند التصويب).
        dir = Quaternion.Euler(Random.Range(-spread, spread),
                               Random.Range(-spread, spread), 0f) * dir;
        Vector3 end = origin + dir * CurrentWeapon.range;
        RaycastHit hit;
        if (Physics.Raycast(origin, dir, out hit, CurrentWeapon.range))
        {
            end = hit.point;
            // إصابة صحة (لاعب أو بوت) إن وُجدت على الكائن المصاب أو أحد آبائه.
            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null && health.gameObject != gameObject)
            {
                // ضربة رأس: إن أصابت الطلقة رأس البوت (وسم/اسم Head) يضاعف الضرر.
                bool headshot = hit.collider.gameObject.name.Contains("Head");
                float finalDamage = CurrentWeapon.damage * (headshot ? CurrentWeapon.headshotMultiplier : 1f);
                health.TakeDamage(finalDamage, gameObject);
                if (GameManager.Instance != null) GameManager.Instance.RegisterShotHit(finalDamage);
                if (DamageNumbers.Instance != null)
                    DamageNumbers.Instance.Spawn(hit.point, finalDamage, headshot);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHit();
                // إصابة ناجحة: أخبر الواجهة بعرض علامة الإصابة.
                if (UIManager.Instance != null) UIManager.Instance.ShowHitMarker();
                if (KillFeed.Instance != null && health.IsDead)
                {
                    EnemyAI bot = health.GetComponent<EnemyAI>();
                    KillFeed.Instance.AddKill("أنت", bot != null ? bot.botName : "عدو", CurrentWeapon.weaponName);
                }
            }
        }
        DrawTracer(muzzlePoint != null ? muzzlePoint.position : origin, end);
    }

    /// <summary>يرسم خط الطلقة من الفوهة إلى نقطة الإصابة بلون السلاح.</summary>
    private void DrawTracer(Vector3 from, Vector3 to)
    {
        if (tracer == null) return;
        tracer.material.color = CurrentWeapon.tracerColor;
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        tracerUntil = Time.time + 0.06f;
    }

    /// <summary>يشغّل مقطعاً صوتياً إن وُجد (بدون صوت إن كان فارغاً).</summary>
    private void PlayClip(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }
}
