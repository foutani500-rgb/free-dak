using UnityEngine;

/// <summary>
/// قائمة الإيقاف المؤقت (Pause):
/// - زر إيقاف في الواجهة + زر Escape في المحرر يوقفان اللعبة.
/// - الإيقاف يجمّد الوقت (Time.timeScale = 0) فتتوقف الحركة والبوتات.
/// - من القائمة: استئناف، إعادة اللعب، الإعدادات، والعودة للقائمة الرئيسية.
/// - لا يوقف الصوت الواجهة (مقاطع الواجهة قصيرة وتعمل أصلاً دون وقت).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من قائمة الإيقاف.</summary>
    public static PauseMenu Instance { get; private set; }

    /// <summary>هل اللعبة متوقفة الآن؟</summary>
    public bool IsPaused { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        // في المحرر: زر Escape يبدّل الإيقاف. على الهاتف: زر الإيقاف في الواجهة.
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameOver)
                TogglePause();
        }
    }

    /// <summary>يبدّل بين الإيقاف والاستئناف.</summary>
    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    /// <summary>يوقف اللعبة: يجمد الوقت ويعرض لوحة الإيقاف.</summary>
    public void Pause()
    {
        if (IsPaused) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        IsPaused = true;
        Time.timeScale = 0f;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
        if (UIManager.Instance != null) UIManager.Instance.OpenPausePanel();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
    }

    /// <summary>يستأنف اللعبة: يعيد الوقت لطبيعته ويخفي اللوحة.</summary>
    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        if (UIManager.Instance != null) UIManager.Instance.ClosePausePanel();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
    }

    /// <summary>يعيد اللعب من البداية (يعيد ضبط الوقت أولاً حتى لا يبقى مجمداً).</summary>
    public void RestartMatch()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>يفتح الإعدادات من داخل قائمة الإيقاف (تبقى اللعبة متوقفة).</summary>
    public void OpenSettingsFromPause()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        if (UIManager.Instance != null) UIManager.Instance.OpenSettingsPanel();
    }

    /// <summary>يغلق الإعدادات ويعود لقائمة الإيقاف.</summary>
    public void CloseSettingsToPause()
    {
        if (UIManager.Instance != null) UIManager.Instance.CloseSettingsPanel();
    }

    /// <summary>يخرج إلى القائمة الرئيسية: يعيد الوقت، ويعرض قائمة البداية.</summary>
    public void QuitToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        if (UIManager.Instance != null) UIManager.Instance.ClosePausePanel();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        if (GameManager.Instance != null) GameManager.Instance.QuitToMenu();
    }
}
