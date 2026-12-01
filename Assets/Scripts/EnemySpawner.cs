using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// يولّد البوتات الخمسة المحترفين في بداية اللعبة فقط — بلا إعادة توليد أبداً.
/// - 5 نقاط spawn مختلفة حول الخريطة (تُسند في المشهد أو تُولَّد تلقائياً إن لم توجد).
/// - أسماء مختلفة لكل بوت تظهر فوق رأسه: صقر، ذئب، نمر، ثعلب، أسد.
/// - البوت الذي يموت لا يعود أبداً، والعدد ينقص مع كل قتل حتى الفوز.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("العدد")]
    [Tooltip("عدد البوتات في بداية اللعبة (5 حسب التصميم). غيّره هنا لتغيير العدد.")]
    public int botCount = 5;

    [Header("نقاط الولادة")]
    [Tooltip("نقاط spawn الخمس حول الخريطة (أسندها في المشهد). إن بقيت فارغة تُولَّد تلقائياً في دائرة حول المركز.")]
    public Transform[] spawnPoints;

    [Header("البوت")]
    [Tooltip("Prefab البوت (أو اتركه فارغاً ليُبنى بوت كبسولة بسيط تلقائياً).")]
    public GameObject enemyPrefab;
    [Tooltip("أسماء البوتات الخمسة (بالترتيب).")]
    public string[] botNames = new string[] { "صقر", "ذئب", "نمر", "ثعلب", "أسد" };

    [Header("الصعوبة والأسلحة")]
    [Tooltip("ملفات صعوبة البوتات بالترتيب (Pro/Elite) — إن بقيت فارغة تُنشأ افتراضياً: 3 محترفين + نخبتان.")]
    public BotDifficulty[] difficultyProfiles;
    [Tooltip("أسلحة البوتات المتاحة (بندقية للبعيد، صيد للقريب).")]
    public WeaponData[] botWeapons;

    /// <summary>البوتات الأحياء حالياً.</summary>
    public List<EnemyAI> AliveBots { get { return aliveBots; } }
    /// <summary>عدد البوتات الأحياء.</summary>
    public int AliveCount { get { return aliveBots.Count; } }

    private List<EnemyAI> aliveBots = new List<EnemyAI>();
    private List<EnemyAI> allBots = new List<EnemyAI>();

    private void Start()
    {
        SpawnAllBots();
    }

    /// <summary>يولّد كل البوتات مرة واحدة في بداية اللعبة في نقاط مختلفة.</summary>
    public void SpawnAllBots()
    {
        EnsureSpawnPoints();
        int count = Mathf.Min(botCount, spawnPoints.Length);
        for (int i = 0; i < count; i++)
        {
            string name = (botNames != null && i < botNames.Length) ? botNames[i] : ("بوت " + (i + 1));
            SpawnBot(i, spawnPoints[i].position, name);
        }
    }

    /// <summary>إن لم تُسند نقاط spawn، يولّد 5 نقاط في دائرة حول المركز (نصف قطر 18).</summary>
    private void EnsureSpawnPoints()
    {
        if (spawnPoints != null && spawnPoints.Length >= botCount) return;
        List<Transform> points = new List<Transform>();
        if (spawnPoints != null) points.AddRange(spawnPoints);
        for (int i = points.Count; i < botCount; i++)
        {
            float angle = (360f / botCount) * i * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 18f, 0.5f, Mathf.Sin(angle) * 18f);
            GameObject go = new GameObject("SpawnPoint_" + (i + 1));
            go.transform.position = pos;
            go.transform.parent = transform;
            points.Add(go.transform);
        }
        spawnPoints = points.ToArray();
    }

    /// <summary>يولّد بوتاً واحداً في نقطة مع اسم، مع شريط صحة واسم فوق رأسه.</summary>
    private void SpawnBot(int index, Vector3 position, string botName)
    {
        GameObject bot;
        if (enemyPrefab != null)
        {
            bot = Instantiate(enemyPrefab, position, Quaternion.identity);
        }
        else
        {
            bot = BuildPrimitiveBot(position);
        }
        bot.name = "Enemy_" + botName;
        EnemyAI ai = bot.GetComponent<EnemyAI>();
        if (ai == null) ai = bot.AddComponent<EnemyAI>();
        ai.botName = botName;
        // ملف الصعوبة: 3 محترفين + نخبتان (صقر ونمر نخبة)، أو الملفات المسندة.
        BotDifficulty profile = GetDifficultyForBot(index);
        if (profile != null) ai.ApplyDifficultyProfile(profile);
        else
        {
            // تنويع بسيط في المهارة بين البوتات (كلهم محترفون، بفروق طفيفة).
            ai.accuracy = 0.72f + (index % 3) * 0.02f; // 0.72 - 0.76
            ai.reactionTime = 0.22f + (index % 3) * 0.03f; // 0.22 - 0.28 ثانية
        }
        // أسلحة البوت: بندقية للبعيد وصيد للقريب (يبدّل بينهما حسب المسافة).
        ai.botWeapons = botWeapons;
        if (botWeapons != null && botWeapons.Length > 0)
        {
            ai.botWeapon = botWeapons[0];
            ai.damagePerShot = botWeapons[0].damage;
            ai.fireInterval = botWeapons[0].fireRate;
        }
        // تسجيل البوت في الخريطة المصغرة (نقطة حمراء عند رؤيته).
        if (Minimap.Instance != null) Minimap.Instance.RegisterBot(ai);
        Health health = bot.GetComponent<Health>();
        if (health == null) health = bot.AddComponent<Health>();
        SetupNameAndHealthBar(bot, ai, health);
        aliveBots.Add(ai);
        allBots.Add(ai);
    }

    /// <summary>يعيد ملف صعوبة البوت بالمؤشر: نخبة للمؤشرين 0 و 2، ومحترف للباقين.</summary>
    private BotDifficulty GetDifficultyForBot(int index)
    {
        if (difficultyProfiles != null && index < difficultyProfiles.Length && difficultyProfiles[index] != null)
            return difficultyProfiles[index];
        DifficultyTier tier = (index == 0 || index == 2) ? DifficultyTier.Elite : DifficultyTier.Pro;
        return BotDifficulty.CreateProfile(tier);
    }

    /// <summary>ألوان ملابس مختلفة لكل بوت لتمييزهم (عسكرية داكنة متنوعة).</summary>
    private static readonly Color[] botClothesColors = new Color[]
    {
        new Color(0.20f, 0.25f, 0.18f), // صقر: أخضر عسكري
        new Color(0.25f, 0.25f, 0.28f), // ذئب: رمادي
        new Color(0.30f, 0.22f, 0.15f), // نمر: بني
        new Color(0.15f, 0.20f, 0.28f), // ثعلب: كحلي
        new Color(0.28f, 0.15f, 0.15f), // أسد: أحمر داكن
    };

    /// <summary>يبني بوتاً بشخصية بشرية كاملة (رأس/جذع/أطراف/خوذة) من primitives، بلون ملابس مميز.</summary>
    private GameObject BuildPrimitiveBot(Vector3 position)
    {
        GameObject bot = new GameObject("Bot");
        bot.transform.position = position;
        CharacterController cc = bot.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        bot.AddComponent<Health>();
        bot.AddComponent<EnemyAI>();
        HumanoidCharacter character = bot.AddComponent<HumanoidCharacter>();
        int colorIndex = allBots.Count % botClothesColors.Length;
        character.clothesColor = botClothesColors[colorIndex];
        character.BuildBody(); // إعادة بناء باللون المميز لهذا البوت.
        // وسم العدو لتمييزه في فحص خط الرؤية.
        bot.tag = "Enemy";
        return bot;
    }

    /// <summary>ينشئ لوحة اسم + شريط صحة فوق رأس البوت (Canvas عالمية).</summary>
    private void SetupNameAndHealthBar(GameObject bot, EnemyAI ai, Health health)
    {
        GameObject canvasGo = new GameObject("NameCanvas");
        canvasGo.transform.parent = bot.transform;
        canvasGo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(120f, 40f);

        GameObject nameGo = new GameObject("BotName");
        nameGo.transform.parent = canvasGo.transform;
        TextMesh tm = nameGo.AddComponent<TextMesh>();
        tm.text = ai.botName;
        tm.fontSize = 24;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = Color.white;
        nameGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        ai.nameText = tm;

        // شريط صحة بسيط: خلفية سوداء + مقدمة خضراء (مقياسها يتغير مع الصحة).
        GameObject barBg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        barBg.name = "HealthBarBg";
        barBg.transform.parent = canvasGo.transform;
        barBg.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        barBg.transform.localScale = new Vector3(1.2f, 0.15f, 1f);
        Renderer bgR = barBg.GetComponent<Renderer>();
        if (bgR != null) { bgR.material = new Material(Shader.Find("Unlit/Color")); bgR.material.color = Color.black; }

        GameObject barFg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        barFg.name = "HealthBarFg";
        barFg.transform.parent = canvasGo.transform;
        barFg.transform.localPosition = new Vector3(0f, -0.15f, 0.01f);
        barFg.transform.localScale = new Vector3(1.2f, 0.15f, 1f);
        Renderer fgR = barFg.GetComponent<Renderer>();
        if (fgR != null) { fgR.material = new Material(Shader.Find("Unlit/Color")); fgR.material.color = Color.green; }
        // تحديث شريط الصحة عند تغير الصحة.
        health.OnHealthChanged.AddListener(() =>
        {
            if (barFg != null)
            {
                float frac = Mathf.Clamp01(health.CurrentHealth / health.maxHealth);
                barFg.transform.localScale = new Vector3(1.2f * frac, 0.15f, 1f);
                barFg.transform.localPosition = new Vector3(-0.6f * (1f - frac), -0.15f, 0.01f);
                if (fgR != null) fgR.material.color = frac > 0.5f ? Color.green : (frac > 0.25f ? Color.yellow : Color.red);
            }
        });
    }

    /// <summary>يُستدعى عند موت بوت: يزيله من قائمة الأحياء. لا إعادة توليد أبداً.</summary>
    public void NotifyBotDied(EnemyAI bot)
    {
        if (bot == null) return;
        aliveBots.Remove(bot);
    }
}
