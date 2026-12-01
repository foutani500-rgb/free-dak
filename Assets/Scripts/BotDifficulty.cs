using UnityEngine;

/// <summary>
/// مستوى صعوبة البوت: مبتدئ / محترف / نخبة.
/// - ScriptableObject: أنشئ أصولاً من: Create > Survivors Royale > Bot Difficulty.
/// - ملفات الصعوبة في اللعبة: Pro (لثلاثة بوتات) و Elite (لبوتين).
/// - تُطبَّق على البوت عبر ApplyTo: تضبط الدقة ورد الفعل والتنبؤ والعدوانية
///   والصحة والضرر والسرعة وفرصة رمي القنبلة وعتبة العلاج خلف الغطاء.
/// </summary>
public enum DifficultyTier
{
    /// <summary>مبتدئ: بطيء الرد، دقة منخفضة، لا قنابل.</summary>
    Rookie,
    /// <summary>محترف: رد سريع ودقة عالية (مستوى البوتات الافتراضي).</summary>
    Pro,
    /// <summary>نخبة: الأصعب — أسرع رد وأعلى دقة ويستخدم القنابل.</summary>
    Elite
}

[CreateAssetMenu(fileName = "NewDifficulty", menuName = "Survivors Royale/Bot Difficulty")]
public class BotDifficulty : ScriptableObject
{
    [Header("المستوى")]
    [Tooltip("مستوى الصعوبة: مبتدئ / محترف / نخبة.")]
    public DifficultyTier tier = DifficultyTier.Pro;
    [Tooltip("اسم المستوى الظاهر في الواجهة أو السجلات.")]
    public string displayName = "محترف";

    [Header("التصويب ورد الفعل")]
    [Tooltip("دقة التصويب 0..1.")]
    [Range(0f, 1f)] public float accuracy = 0.75f;
    [Tooltip("زمن رد الفعل بالثواني قبل أول طلقة.")]
    public float reactionTime = 0.25f;
    [Tooltip("قوة التنبؤ بحركة اللاعب 0..1.")]
    [Range(0f, 1f)] public float prediction = 0.8f;
    [Tooltip("العدوانية 0..1 (أعلى = تقدم أكثر).")]
    [Range(0f, 1f)] public float aggression = 0.7f;

    [Header("الصحة والضرر والسرعة")]
    [Tooltip("مضاعف صحة البوت (1 = طبيعية، 1.25 = أصعب قليلاً).")]
    public float healthMultiplier = 1f;
    [Tooltip("مضاعف ضرر طلقات البوت.")]
    public float damageMultiplier = 1f;
    [Tooltip("مضاعف سرعة حركة البوت.")]
    public float moveSpeedMultiplier = 1f;

    [Header("التكتيكات")]
    [Tooltip("هل يستخدم الغطاء؟")]
    public bool useCover = true;
    [Tooltip("زمن البحث في آخر موقع معروف بعد فقدان الرؤية.")]
    public float searchDuration = 4f;
    [Tooltip("فرصة رمي قنبلة عند القتال (0 = أبداً، 0.2 = نادراً). النخبة فقط.")]
    [Range(0f, 1f)] public float grenadeChance = 0f;
    [Tooltip("عتبة الصحة التي يبدأ عندها العلاج خلف الغطاء (من أصل 100).")]
    public float healThreshold = 35f;
    [Tooltip("كم يعالج نفسه خلف الغطاء في كل مرة؟")]
    public float healAmount = 30f;

    /// <summary>يطبّق هذه الصعوبة على بوت (يضبط حقول EnemyAI والضرر والصحة).</summary>
    public void ApplyTo(EnemyAI bot)
    {
        if (bot == null) return;
        bot.difficulty = this;
        bot.accuracy = accuracy;
        bot.reactionTime = reactionTime;
        bot.prediction = prediction;
        bot.aggression = aggression;
        bot.useCover = useCover;
        bot.searchDuration = searchDuration;
        bot.grenadeChance = grenadeChance;
        bot.healThreshold = healThreshold;
        bot.healAmount = healAmount;
        bot.moveSpeed *= moveSpeedMultiplier;
        bot.damagePerShot *= damageMultiplier;
        Health health = bot.GetComponent<Health>();
        if (health != null && healthMultiplier != 1f)
        {
            health.maxHealth = 100f * healthMultiplier;
            health.ResetHealth();
        }
    }

    /// <summary>ينشئ ملف صعوبة مؤقتاً بالكود (للبوتات التي بلا أصل مسند).</summary>
    public static BotDifficulty CreateProfile(DifficultyTier tier)
    {
        BotDifficulty profile = ScriptableObject.CreateInstance<BotDifficulty>();
        profile.tier = tier;
        if (tier == DifficultyTier.Rookie)
        {
            profile.displayName = "مبتدئ";
            profile.accuracy = 0.45f; profile.reactionTime = 0.6f;
            profile.prediction = 0.3f; profile.aggression = 0.4f;
            profile.healthMultiplier = 0.9f; profile.damageMultiplier = 0.8f;
            profile.moveSpeedMultiplier = 0.9f; profile.grenadeChance = 0f;
            profile.healThreshold = 25f; profile.healAmount = 20f;
        }
        else if (tier == DifficultyTier.Elite)
        {
            profile.displayName = "نخبة";
            profile.accuracy = 0.85f; profile.reactionTime = 0.18f;
            profile.prediction = 0.95f; profile.aggression = 0.85f;
            profile.healthMultiplier = 1.25f; profile.damageMultiplier = 1.15f;
            profile.moveSpeedMultiplier = 1.1f; profile.grenadeChance = 0.2f;
            profile.healThreshold = 45f; profile.healAmount = 40f;
        }
        else
        {
            profile.displayName = "محترف";
            profile.accuracy = 0.75f; profile.reactionTime = 0.25f;
            profile.prediction = 0.8f; profile.aggression = 0.7f;
            profile.healthMultiplier = 1f; profile.damageMultiplier = 1f;
            profile.moveSpeedMultiplier = 1f; profile.grenadeChance = 0.05f;
            profile.healThreshold = 35f; profile.healAmount = 30f;
        }
        return profile;
    }
}
