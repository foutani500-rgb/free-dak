using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// حالة المباراة: قائمة رئيسية / لعب / إيقاف / فوز / خسارة.
/// </summary>
public enum MatchState
{
    /// <summary>القائمة الرئيسية قبل بدء اللعب.</summary>
    Menu,
    /// <summary>المباراة جارية.</summary>
    Playing,
    /// <summary>متوقفة مؤقتاً.</summary>
    Paused,
    /// <summary>انتهت بفوز اللاعب.</summary>
    Victory,
    /// <summary>انتهت بخسارة اللاعب.</summary>
    Defeat
}

/// <summary>
/// مدير اللعبة: يولّد اللاعب والأعداء، يتتبع القتلى والوقت، ويقرر الفوز والخسارة.
/// - الفوز: موت البوتات الخمسة كلهم (بلا إعادة توليد).
/// - الخسارة: موت اللاعب.
/// يعرض شاشة الفوز (مع عدد القتلى والوقت) أو شاشة الخسارة مع زر إعادة اللعب.
/// - إحصائيات المباراة: النقاط، الضرر الكلي، الطلقات والدقة.
/// - القائمة الرئيسية: تبدأ اللعبة متوقفة في القائمة حتى يضغط اللاعب «العب».
/// </summary>
public class GameManager : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من مدير اللعبة.</summary>
    public static GameManager Instance { get; private set; }

    [Header("المراجع")]
    [Tooltip("مولّد البوتات.")]
    public EnemySpawner spawner;
    [Tooltip("اللاعب.")]
    public PlayerController player;

    /// <summary>عدد القتلى (البوتات الذين قتلهم اللاعب).</summary>
    public int KillCount { get; private set; }
    /// <summary>عدد البوتات الكلي في هذه الجولة (5).</summary>
    public int TotalBots { get; private set; }
    /// <summary>زمن اللعب منذ البداية بالثواني.</summary>
    public float PlayTime { get; private set; }
    /// <summary>هل انتهت اللعبة (فوز أو خسارة)؟</summary>
    public bool IsGameOver { get { return State == MatchState.Victory || State == MatchState.Defeat; } }
    /// <summary>هل فاز اللاعب؟</summary>
    public bool IsVictory { get { return State == MatchState.Victory; } }
    /// <summary>هل اللعبة متوقفة مؤقتاً؟</summary>
    public bool IsPaused { get { return State == MatchState.Paused; } }
    /// <summary>حالة المباراة الحالية.</summary>
    public MatchState State { get; private set; }
    /// <summary>عدد البوتات الأحياء حالياً.</summary>
    public int AliveBotsCount { get { return spawner != null ? spawner.AliveCount : TotalBots - KillCount; } }

    /// <summary>نقاط اللاعب (100 لكل قتل + مكافأة دقة).</summary>
    public int Score { get; private set; }
    /// <summary>إجمالي الضرر الذي ألحقه اللاعب بالأعداء.</summary>
    public float DamageDealt { get; private set; }
    /// <summary>عدد الطلقات التي أطلقها اللاعب.</summary>
    public int ShotsFired { get; private set; }
    /// <summary>عدد الطلقات التي أصابت هدفاً.</summary>
    public int ShotsHit { get; private set; }
    /// <summary>دقة اللاعب 0..1 (إصابات ÷ طلقات).</summary>
    public float Accuracy { get { return ShotsFired > 0 ? (float)ShotsHit / ShotsFired : 0f; } }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (spawner == null) spawner = FindObjectOfType<EnemySpawner>();
        if (player == null) player = FindObjectOfType<PlayerController>();
        TotalBots = (spawner != null) ? spawner.botCount : 5;
        // تبدأ اللعبة في القائمة الرئيسية حتى يضغط اللاعب «العب».
        State = MatchState.Menu;
        Time.timeScale = 0f;
    }

    private void Start()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowMainMenu();
        if (Minimap.Instance != null && player != null) Minimap.Instance.SetPlayer(player.transform);
    }

    private void Update()
    {
        if (State == MatchState.Playing) PlayTime += Time.deltaTime;
    }

    /// <summary>يبدأ المباراة من القائمة الرئيسية: يعيد الوقت ويخفي القائمة.</summary>
    public void StartMatch()
    {
        if (State == MatchState.Playing) return;
        State = MatchState.Playing;
        Time.timeScale = 1f;
        if (UIManager.Instance != null) UIManager.Instance.HideMainMenu();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
    }

    /// <summary>يوقف اللعبة مؤقتاً (من PauseMenu).</summary>
    public void SetPaused(bool paused)
    {
        if (IsGameOver) return;
        State = paused ? MatchState.Paused : MatchState.Playing;
    }

    /// <summary>يخرج إلى القائمة الرئيسية (يعيد تحميل المشهد ثم يعرض القائمة).</summary>
    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>يسجّل طلقة أطلقها اللاعب (للدقة).</summary>
    public void RegisterShotFired()
    {
        if (State != MatchState.Playing) return;
        ShotsFired++;
    }

    /// <summary>يسجّل إصابة ناجحة وضررها (للدقة والنقاط).</summary>
    public void RegisterShotHit(float damage)
    {
        if (State != MatchState.Playing) return;
        ShotsHit++;
        DamageDealt += damage;
        Score += Mathf.RoundToInt(damage * 0.5f);
    }

    /// <summary>نص إحصائيات المباراة (للشاشة النهائية).</summary>
    public string MatchStatsText()
    {
        return "القتلى: " + KillCount + " / " + TotalBots +
               "\nالنقاط: " + Score +
               "\nالضرر: " + Mathf.RoundToInt(DamageDealt) +
               "\nالدقة: " + Mathf.RoundToInt(Accuracy * 100f) + "%" +
               "\nالوقت: " + FormatTime(PlayTime);
    }

    /// <summary>يحوّل الثواني إلى دقائق:ثوانٍ.</summary>
    private string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return m + ":" + s.ToString("D2");
    }

    /// <summary>يُستدعى عند موت بوت: يزيد القتلى، ويُبلغ المولّد، ويفحص شرط الفوز.</summary>
    public void OnEnemyKilled(EnemyAI bot)
    {
        if (IsGameOver || bot == null) return;
        KillCount++;
        Score += 100;
        if (spawner != null) spawner.NotifyBotDied(bot);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage("قتلت " + bot.botName + "! (" + KillCount + "/" + TotalBots + ")");
        if (KillFeed.Instance != null && bot != null)
            KillFeed.Instance.AddKill("أنت", bot.botName, "");
        // شرط الفوز: موت البوتات الخمسة كلهم.
        int alive = (spawner != null) ? spawner.AliveCount : 0;
        if (alive <= 0) Victory();
    }

    /// <summary>يُستدعى عند موت اللاعب: خسارة.</summary>
    public void OnPlayerDied()
    {
        if (IsGameOver) return;
        State = MatchState.Defeat;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMatchEnd(false);
        if (UIManager.Instance != null) UIManager.Instance.ShowDefeat(KillCount, PlayTime, MatchStatsText());
    }

    /// <summary>فوز اللاعب: يعرض شاشة الفوز مع عدد القتلى والوقت والإحصائيات.</summary>
    private void Victory()
    {
        State = MatchState.Victory;
        Score += 500;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMatchEnd(true);
        if (UIManager.Instance != null) UIManager.Instance.ShowVictory(KillCount, PlayTime, MatchStatsText());
    }

    /// <summary>يعيد اللعب: يعيد تحميل المشهد الحالي من البداية.</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>يعيد اللاعب إلى نقطة البداية بصحة كاملة (بديل عن إعادة التحميل إن استُخدم).</summary>
    public void RespawnPlayer()
    {
        if (player != null) player.Respawn();
    }
}
