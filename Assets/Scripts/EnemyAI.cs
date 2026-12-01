using UnityEngine;

/// <summary>
/// ذكاء اصطناعي محترف للبوت (بدون NavMesh — توجيه بسيط مع تجنب العوائق).
/// البوت:
/// - يتنبأ بحركة اللاعب ويستهدف نقطة أمامه حسب سرعته واتجاهه، لا موقعه الحالي فقط.
/// - يختار أقرب غطاء ويطلق النار من خلفه، ويغيّر الغطاء إذا كُشف موقعه.
/// - ينسحب ويعيد التعبئة عندما تنخفض صحته أو يفرغ مخزنه، ولا يعيد التعبئة في العراء.
/// - يهاجم من زوايا مختلفة ولا يتجمع مع البوتات الأخرى، ويحافظ على مسافة قتال مثالية.
/// - يتوقف عن إطلاق النار إذا فقد خط الرؤية، ويبحث عن اللاعب في آخر موقع معروف له.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    [Header("الهوية")]
    [Tooltip("اسم البوت الظاهر فوق رأسه (مثل: صقر، ذئب...).")]
    public string botName = "بوت";
    [Tooltip("نص الاسم فوق الرأس (يُسند تلقائياً إن وُجد).")]
    public TextMesh nameText;

    [Header("مستوى المهارة — قيم احترافية")]
    [Tooltip("دقة التصويب 0..1 (0.75 = إصابة عالية لكن ليست 100٪).")]
    [Range(0f, 1f)] public float accuracy = 0.75f;
    [Tooltip("زمن رد الفعل بالثواني قبل أول طلقة عند رؤية اللاعب (0.25 = سريع جداً).")]
    public float reactionTime = 0.25f;
    [Tooltip("قوة التنبؤ بحركة اللاعب 0..1 (1 = استهداف كامل لنقطة أمام اللاعب).")]
    [Range(0f, 1f)] public float prediction = 0.8f;
    [Tooltip("هل يستخدم الغطاء؟")]
    public bool useCover = true;
    [Tooltip("العدوانية 0..1 (أعلى = تقدم أكثر وتراجع أقل).")]
    [Range(0f, 1f)] public float aggression = 0.7f;
    [Tooltip("هل يبحث عن اللاعب في آخر موقع معروف بعد فقدان الرؤية؟")]
    public bool searchAfterLostSight = true;
    [Tooltip("زمن البحث في آخر موقع معروف قبل العودة للدورية.")]
    public float searchDuration = 4f;

    [Header("ملف الصعوبة والسلاح")]
    [Tooltip("ملف صعوبة البوت (Pro/Elite) — يُسند من EnemySpawner، أو يُنشأ افتراضياً.")]
    public BotDifficulty difficulty;
    [Tooltip("سلاح البوت الحالي (يُبدَّل حسب المسافة: صيد قريب، بندقية بعيد).")]
    public WeaponData botWeapon;
    [Tooltip("أسلحة البوت المتاحة للتبديل (بندقية/صيد).")]
    public WeaponData[] botWeapons;
    [Tooltip("فرصة رمي قنبلة عند القتال (النخبة فقط، 0.2 = نادراً).")]
    [Range(0f, 1f)] public float grenadeChance = 0f;
    [Tooltip("عتبة الصحة التي يبدأ عندها العلاج خلف الغطاء.")]
    public float healThreshold = 35f;
    [Tooltip("كم يعالج نفسه خلف الغطاء في كل مرة؟")]
    public float healAmount = 30f;

    [Header("القتال")]
    [Tooltip("الضرر لكل طلقة يصيب بها البوت اللاعب.")]
    public float damagePerShot = 12f;
    [Tooltip("الزمن بين طلقات البوت.")]
    public float fireInterval = 0.45f;
    [Tooltip("مدى رؤية وإطلاق البوت.")]
    public float sightRange = 45f;
    [Tooltip("مسافة القتال المثالية التي يحافظ عليها (لا يقترب كثيراً ولا يبتعد كثيراً).")]
    public float idealFightDistance = 16f;
    [Tooltip("عدد الطلقات في مخزن البوت قبل إعادة التعبئة.")]
    public int magazineSize = 20;
    [Tooltip("زمن إعادة تعبئة البوت.")]
    public float reloadTime = 1.6f;

    [Header("الحركة")]
    [Tooltip("سرعة حركة البوت.")]
    public float moveSpeed = 5.5f;
    [Tooltip("سرعة الحركة الجانبية (Strafe) أثناء إطلاق النار.")]
    public float strafeSpeed = 3.5f;
    [Tooltip("سرعة الاستدارة نحو الهدف.")]
    public float turnSpeed = 8f;
    [Tooltip("المسافة التي يعتبر عندها أنه وصل إلى الغطاء/الهدف.")]
    public float arriveDistance = 1.5f;

    /// <summary>هل البوت حي؟</summary>
    public bool IsAlive { get { return health != null && !health.IsDead; } }

    private enum State { Patrol, Chase, Combat, TakeCover, Reloading, Search }
    private State state = State.Patrol;

    private CharacterController controller;
    private Health health;
    private HumanoidCharacter character;
    private float lastMoveSpeed;
    private Transform player;
    private PlayerController playerController;
    private Health playerHealth;
    private Vector3 lastKnownPlayerPos;
    private bool hasLastKnownPos;
    private float lastSeenTime = -100f;
    private float firstSeenTime = -100f;
    private float nextShotTime;
    private int ammo;
    private float reloadEndTime;
    private float strafeDir = 1f;
    private float strafeChangeTime;
    private float coverChangeTime;
    private Transform currentCover;
    private Vector3 patrolTarget;
    private float searchEndTime;
    private float verticalVelocity;
    private float lowHealthThreshold = 35f;
    private System.Random rng = new System.Random();
    private float lastGrenadeTime = -100f;
    private bool isHealingBot;
    private float botHealEndTime;
    private float grenadeCheckTime;

    /// <summary>يطبّق ملف صعوبة على البوت (يُستدعى من EnemySpawner عند الولادة).</summary>
    public void ApplyDifficultyProfile(BotDifficulty profile)
    {
        if (profile == null) return;
        profile.ApplyTo(this);
    }

    /// <summary>يختار سلاح البوت حسب المسافة: صيد إن اقترب اللاعب، وبندقية إن ابتعد.</summary>
    public void ChooseWeaponForDistance(float distance)
    {
        if (botWeapons == null || botWeapons.Length == 0) return;
        WeaponData best = botWeapons[0];
        foreach (WeaponData w in botWeapons)
        {
            if (w == null) continue;
            if (distance < 12f && w.weaponType == WeaponType.Shotgun) { best = w; break; }
            if (distance >= 12f && w.weaponType == WeaponType.Rifle) { best = w; break; }
            if (distance > 40f && w.weaponType == WeaponType.Sniper) { best = w; break; }
        }
        if (best != botWeapon)
        {
            botWeapon = best;
            damagePerShot = best.damage;
            fireInterval = best.fireRate;
            magazineSize = best.magazineSize;
        }
    }

    /// <summary>يحاول رمي قنبلة على اللاعب (النخبة فقط، وبفترة تهدئة طويلة).</summary>
    private void TryThrowGrenade()
    {
        if (grenadeChance <= 0f || player == null) return;
        if (Time.time - lastGrenadeTime < 12f) return;
        if (Time.time < grenadeCheckTime) return;
        grenadeCheckTime = Time.time + 1f;
        if (Random.value > grenadeChance) return;
        lastGrenadeTime = Time.time;
        Vector3 origin = transform.position + Vector3.up * 1.4f;
        Vector3 dir = (PredictPlayerPosition() - origin).normalized;
        Grenade.Create(origin, dir * 13f + Vector3.up * 4f, gameObject, 60f, 6f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayThrow();
    }

    /// <summary>يبدأ العلاج خلف الغطاء: يعالج نفسه تدريجياً إن لم يُقاطَع.</summary>
    private void StartBotHeal()
    {
        if (isHealingBot || health == null) return;
        if (health.CurrentHealth >= health.maxHealth) return;
        isHealingBot = true;
        botHealEndTime = Time.time + 3f;
    }

    /// <summary>يكمل علاج البوت خلف الغطاء (يُستدعى كل إطار أثناء العلاج).</summary>
    private void UpdateBotHeal()
    {
        if (!isHealingBot) return;
        if (health == null || health.IsDead) { isHealingBot = false; return; }
        if (Time.time >= botHealEndTime)
        {
            health.Heal(healAmount);
            isHealingBot = false;
        }
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        character = GetComponent<HumanoidCharacter>();
        if (character == null) character = gameObject.AddComponent<HumanoidCharacter>();
        ammo = magazineSize;
        patrolTarget = transform.position;
    }

    private void OnEnable()
    {
        if (health != null) health.OnDied.AddListener(OnDied);
    }

    private void OnDisable()
    {
        if (health != null) health.OnDied.RemoveListener(OnDied);
    }

    private void Start()
    {
        FindPlayer();
        if (nameText != null) nameText.text = botName;
    }

    /// <summary>يبحث عن اللاعب في المشهد ويربط مراجعه.</summary>
    private void FindPlayer()
    {
        PlayerController pc = FindObjectOfType<PlayerController>();
        if (pc != null)
        {
            player = pc.transform;
            playerController = pc;
            playerHealth = pc.GetComponent<Health>();
        }
    }

    private void Update()
    {
        if (!IsAlive) return;
        if (player == null) { FindPlayer(); if (player == null) return; }
        if (playerHealth != null && playerHealth.IsDead) { IdlePatrol(); return; }

        bool canSee = CanSeePlayer();
        if (canSee)
        {
            lastSeenTime = Time.time;
            lastKnownPlayerPos = player.position;
            hasLastKnownPos = true;
            if (firstSeenTime < 0f) firstSeenTime = Time.time;
        }

        // قرار الغطاء: صحة منخفضة + غطاء متاح + لم يُكشف موقعه منذ فترة.
        if (useCover && health.CurrentHealth < lowHealthThreshold && state != State.TakeCover && state != State.Reloading)
        {
            Transform cover = FindNearestCover();
            if (cover != null) { currentCover = cover; state = State.TakeCover; coverChangeTime = Time.time + 3f; }
        }
        // إعادة التعبئة: مخزن فارغ، ولا نعيد التعبئة في العراء إن أمكن.
        if (ammo <= 0 && state != State.Reloading)
        {
            if (useCover && currentCover != null && !IsBehindCover()) state = State.TakeCover;
            else StartReload();
        }

        switch (state)
        {
            case State.Patrol: UpdatePatrol(canSee); break;
            case State.Chase: UpdateChase(canSee); break;
            case State.Combat: UpdateCombat(canSee); break;
            case State.TakeCover: UpdateTakeCover(canSee); break;
            case State.Reloading: UpdateReloading(canSee); break;
            case State.Search: UpdateSearch(canSee); break;
        }

        if (character != null) character.UpdateLocomotion(lastMoveSpeed, lastMoveSpeed > 5f, state == State.Combat || state == State.TakeCover);
        ApplyGravity();
    }

    /// <summary>هل يرى البوت اللاعب؟ ضمن المدى + خط رؤية مباشر بدون جدار بينهما.</summary>
    private bool CanSeePlayer()
    {
        if (player == null) return false;
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > sightRange) return false;
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 targetPos = player.position + Vector3.up * 1.2f;
        Vector3 dir = targetPos - eye;
        RaycastHit hit;
        if (Physics.Raycast(eye, dir.normalized, out hit, dist))
        {
            // جدار بينهما إن كان المصاب ليس اللاعب ولا جزءاً منه.
            if (hit.collider.transform != player && hit.collider.GetComponentInParent<PlayerController>() == null)
                return false;
        }
        return true;
    }

    /// <summary>يتنبأ بموقع اللاعب: موقعه الحالي + سرعته × زمن وصول الطلقة × قوة التنبؤ.</summary>
    private Vector3 PredictPlayerPosition()
    {
        if (player == null) return lastKnownPlayerPos;
        Vector3 pos = player.position;
        if (playerController != null && prediction > 0f)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            float bulletTime = dist / 60f; // زمن تقريبي لوصول الطلقة
            pos += playerController.Velocity * bulletTime * prediction;
        }
        return pos;
    }

    /// <summary>يجد أقرب غطاء (صندوق/جدار بوسم Cover) إلى البوت.</summary>
    private Transform FindNearestCover()
    {
        GameObject[] covers = GameObject.FindGameObjectsWithTag("Cover");
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (GameObject c in covers)
        {
            float d = Vector3.Distance(transform.position, c.transform.position);
            if (d < bestDist) { bestDist = d; best = c.transform; }
        }
        return best;
    }

    /// <summary>هل البوت خلف غطاء بالنسبة للاعب؟ (الغطاء بينه وبين اللاعب).</summary>
    private bool IsBehindCover()
    {
        if (currentCover == null || player == null) return false;
        Vector3 toPlayer = (player.position - transform.position).normalized;
        Vector3 toCover = (currentCover.position - transform.position).normalized;
        return Vector3.Dot(toPlayer, toCover) > 0.5f &&
               Vector3.Distance(transform.position, currentCover.position) < 3f;
    }

    /// <summary>يختار نقطة إطلاق خلف الغطاء: جانب الغطاء الأقرب للاعب مع إبقاء الغطاء بينهما جزئياً.</summary>
    private Vector3 CoverFirePosition()
    {
        if (currentCover == null) return transform.position;
        Vector3 dirToPlayer = (player.position - currentCover.position).normalized;
        // نقف على جانب الغطاء المواجه للاعب، بزاوية جانبية حتى لا نتجمع في نقطة واحدة.
        float side = (GetInstanceID() % 2 == 0) ? 1f : -1f;
        Vector3 sideDir = Vector3.Cross(Vector3.up, dirToPlayer) * side;
        return currentCover.position + dirToPlayer * 1.2f + sideDir * 1.5f;
    }

    private void UpdatePatrol(bool canSee)
    {
        if (canSee) { state = State.Chase; firstSeenTime = Time.time; return; }
        if (Vector3.Distance(transform.position, patrolTarget) < arriveDistance)
            patrolTarget = transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
        MoveTowards(patrolTarget, moveSpeed * 0.5f);
    }

    private void UpdateChase(bool canSee)
    {
        if (character != null) character.SetCrouch(false);
        if (!canSee)
        {
            if (searchAfterLostSight && hasLastKnownPos) { state = State.Search; searchEndTime = Time.time + searchDuration; }
            else state = State.Patrol;
            return;
        }
        float dist = Vector3.Distance(transform.position, player.position);
        // مسافة مثالية: إن اقتربنا كثيراً نتراجع، وإن ابتعدنا نتقدم.
        if (dist < idealFightDistance * 0.6f) MoveAwayFrom(player.position, moveSpeed);
        else if (dist > idealFightDistance * 1.4f) MoveTowards(player.position, moveSpeed);
        else state = State.Combat;
        FaceTarget(player.position);
    }

    private void UpdateCombat(bool canSee)
    {
        if (character != null) character.SetCrouch(false);
        if (!canSee)
        {
            if (searchAfterLostSight && hasLastKnownPos) { state = State.Search; searchEndTime = Time.time + searchDuration; }
            else state = State.Chase;
            return;
        }
        float dist = Vector3.Distance(transform.position, player.position);
        // اختيار السلاح حسب المسافة قبل القتال (صيد قريب / بندقية بعيد).
        ChooseWeaponForDistance(dist);
        // النخبة قد ترمي قنبلة نادراً أثناء القتال.
        TryThrowGrenade();
        // حركة جانبية (Strafe) أثناء القتال + تعديل المسافة نحو المثالية.
        if (Time.time > strafeChangeTime)
        {
            strafeDir = (Random.value > 0.5f) ? 1f : -1f;
            strafeChangeTime = Time.time + Random.Range(0.7f, 1.6f);
        }
        Vector3 toPlayer = (player.position - transform.position).normalized;
        Vector3 strafe = Vector3.Cross(Vector3.up, toPlayer) * strafeDir;
        Vector3 radial = Vector3.zero;
        if (dist < idealFightDistance * 0.7f) radial = -toPlayer; // تراجع
        else if (dist > idealFightDistance * 1.3f) radial = toPlayer * (0.5f + aggression * 0.5f); // تقدم
        Vector3 move = (strafe * strafeSpeed + radial * moveSpeed) * Time.deltaTime;
        controller.Move(new Vector3(move.x, 0f, move.z));
        FaceTarget(PredictPlayerPosition());
        // إطلاق النار بعد زمن رد الفعل، وبدقة عالية لكن ليست 100٪.
        if (Time.time >= firstSeenTime + reactionTime && Time.time >= nextShotTime)
        {
            nextShotTime = Time.time + fireInterval;
            ShootAtPlayer();
        }
    }

    private void UpdateTakeCover(bool canSee)
    {
        if (currentCover == null) { state = State.Chase; return; }
        Vector3 coverPos = CoverFirePosition();
        MoveTowards(coverPos, moveSpeed);
        if (character != null) character.SetCrouch(true);
        if (Vector3.Distance(transform.position, coverPos) < arriveDistance)
        {
            // وصلنا الغطاء: نعالج أنفسنا إن كانت الصحة منخفضة، ثم نطلق من خلفه.
            if (health.CurrentHealth < healThreshold) StartBotHeal();
            UpdateBotHeal();
            // وصلنا الغطاء: نطلق من خلفه إن رأينا اللاعب، وإلا ننتظر.
            FaceTarget(player.position);
            if (canSee && ammo > 0 && Time.time >= nextShotTime)
            {
                nextShotTime = Time.time + fireInterval;
                ShootAtPlayer();
            }
            // إن انخفضت الصحة مجدداً أو كُشف الموقع (مر وقت) نغيّر الغطاء.
            if (Time.time > coverChangeTime)
            {
                Transform other = FindNearestCover();
                if (other != null && other != currentCover) { currentCover = other; coverChangeTime = Time.time + 3f; }
                else if (health.CurrentHealth > lowHealthThreshold) state = State.Combat;
            }
            if (ammo <= 0) StartReload();
        }
        else if (character != null) character.SetCrouch(true);
    }

    private void UpdateReloading(bool canSee)
    {
        // أثناء التعبئة نتراجع قليلاً نحو الغطاء إن وُجد، ولا نقف في العراء.
        if (useCover && currentCover != null && !IsBehindCover())
            MoveTowards(currentCover.position, moveSpeed * 0.7f);
        else if (player != null)
            MoveAwayFrom(player.position, moveSpeed * 0.5f);
        if (Time.time >= reloadEndTime)
        {
            ammo = magazineSize;
            state = State.Combat;
        }
    }

    private void UpdateSearch(bool canSee)
    {
        if (canSee) { state = State.Chase; firstSeenTime = Time.time; return; }
        if (Time.time > searchEndTime) { state = State.Patrol; hasLastKnownPos = false; return; }
        MoveTowards(lastKnownPlayerPos, moveSpeed);
        FaceTarget(lastKnownPlayerPos);
    }

    /// <summary>يتحرك نحو نقطة مع تجنب بسيط للعوائق (Raycast أمامي يغيّر الاتجاه).</summary>
    private void MoveTowards(Vector3 targetPos, float speed)
    {
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        dir.Normalize();
        // تجنب العوائق: إن كان جدار أمامنا، ننحرف يميناً/يساراً.
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.9f, dir, out hit, 2f))
        {
            if (hit.collider.GetComponentInParent<PlayerController>() == null &&
                hit.collider.GetComponentInParent<EnemyAI>() == null)
                dir = Quaternion.Euler(0f, 45f, 0f) * dir;
        }
        lastMoveSpeed = speed;
        controller.Move(dir * speed * Time.deltaTime);
        FaceTarget(transform.position + dir);
    }

    /// <summary>يبتعد عن نقطة (تراجع تكتيكي).</summary>
    private void MoveAwayFrom(Vector3 fromPos, float speed)
    {
        Vector3 dir = transform.position - fromPos;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
        dir.Normalize();
        lastMoveSpeed = speed;
        controller.Move(dir * speed * Time.deltaTime);
        FaceTarget(player != null ? player.position : transform.position + dir);
    }

    /// <summary>دورية بلا هدف عند موت اللاعب (يتوقف عن الهجوم).</summary>
    private void IdlePatrol()
    {
        if (Vector3.Distance(transform.position, patrolTarget) < arriveDistance)
            patrolTarget = transform.position + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
        MoveTowards(patrolTarget, moveSpeed * 0.4f);
    }

    /// <summary>يستدير بسلاسة نحو نقطة.</summary>
    private void FaceTarget(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    /// <summary>يطلق طلقة على اللاعب: يصيب حسب الدقة مع تشتت، ويستهلك طلقة من المخزن.</summary>
    private void ShootAtPlayer()
    {
        if (playerHealth == null || playerHealth.IsDead || ammo <= 0) return;
        ammo--;
        Vector3 aimPoint = PredictPlayerPosition() + Vector3.up * 1.2f;
        // الدقة: احتمال الإصابة = accuracy، والخطأ يزيد مع المسافة.
        float dist = Vector3.Distance(transform.position, player.position);
        bool hitChance = Random.value < accuracy;
        if (hitChance)
        {
            // تشتت صغير حتى مع الإصابة المحتملة (ليست 100٪ مضمونة).
            float miss = (1f - accuracy) * dist * 0.05f;
            aimPoint += new Vector3(Random.Range(-miss, miss), Random.Range(-miss, miss), 0f);
            playerHealth.TakeDamage(damagePerShot, gameObject);
            if (character != null) character.PlayShootShake();
        }
        // إن نفد المخزن نبدأ التعبئة (في الغطاء إن أمكن).
        if (ammo <= 0) StartReload();
    }

    /// <summary>يبدأ إعادة التعبئة (يُكملها UpdateReloading).</summary>
    private void StartReload()
    {
        if (state == State.Reloading) return;
        state = State.Reloading;
        reloadEndTime = Time.time + reloadTime;
    }

    /// <summary>جاذبية بسيطة للبوت.</summary>
    private void ApplyGravity()
    {
        if (controller.isGrounded) verticalVelocity = -1f;
        else verticalVelocity -= 20f * Time.deltaTime;
        controller.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
    }

    /// <summary>عند الموت: يسقط البوت (يدور على جنبه) ويُبلغ مدير اللعبة. لا إعادة توليد أبداً.</summary>
    private void OnDied()
    {
        state = State.Patrol;
        isHealingBot = false;
        // إزالة نقطة البوت من الخريطة المصغرة.
        if (Minimap.Instance != null) Minimap.Instance.UnregisterBot(this);
        // سقوط بسيط: إمالة الجسم وإيقاف المتحكم.
        transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
        if (controller != null) controller.enabled = false;
        if (GameManager.Instance != null) GameManager.Instance.OnEnemyKilled(this);
    }
}
