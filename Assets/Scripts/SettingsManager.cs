using UnityEngine;

/// <summary>
/// مدير الإعدادات: حساسية الكاميرا، مستوى الصوت، عكس المحور العمودي،
/// جودة الرسوميات، وإظهار الخريطة المصغرة.
/// - تُحفظ كل القيم في PlayerPrefs فتبقى بعد إغلاق اللعبة.
/// - تُطبَّق فوراً: الجودة عبر QualitySettings، والصوت عبر AudioManager،
///   والحساسية عبر MobileInput، وعكس المحور عبر CameraFollow.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من مدير الإعدادات.</summary>
    public static SettingsManager Instance { get; private set; }

    // مفاتيح الحفظ في PlayerPrefs (ثابتة حتى لا تتغير بالخطأ).
    private const string KeySensitivity = "SR_Sensitivity";
    private const string KeyVolume = "SR_Volume";
    private const string KeyInvertY = "SR_InvertY";
    private const string KeyQuality = "SR_Quality";
    private const string KeyMinimap = "SR_ShowMinimap";
    private const string KeyMuted = "SR_Muted";

    [Header("القيم الافتراضية")]
    [Tooltip("الحساسية الافتراضية للكاميرا.")]
    public float defaultSensitivity = 0.25f;
    [Tooltip("مستوى الصوت الافتراضي.")]
    public float defaultVolume = 0.8f;
    [Tooltip("جودة الرسوميات الافتراضية: 0 منخفضة، 1 متوسطة، 2 عالية.")]
    public int defaultQuality = 1;

    /// <summary>حساسية تدوير الكاميرا (0.05 بطيئة .. 1 سريعة جداً).</summary>
    public float Sensitivity { get; private set; }
    /// <summary>مستوى الصوت العام (0..1).</summary>
    public float Volume { get; private set; }
    /// <summary>هل المحور العمودي معكوس (السحب لأعلى ينظر للأسفل)؟</summary>
    public bool InvertY { get; private set; }
    /// <summary>مستوى جودة الرسوميات: 0 منخفضة، 1 متوسطة، 2 عالية.</summary>
    public int QualityLevel { get; private set; }
    /// <summary>هل تظهر الخريطة المصغرة؟</summary>
    public bool ShowMinimap { get; private set; }

    /// <summary>أسماء مستويات الجودة الظاهرة في القائمة المنسدلة.</summary>
    public static readonly string[] QualityNames = new string[] { "منخفضة", "متوسطة", "عالية" };

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        LoadSettings();
        ApplySettings();
    }

    /// <summary>يقرأ الإعدادات المحفوظة (أو الافتراضية إن لم توجد).</summary>
    public void LoadSettings()
    {
        Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySensitivity, defaultSensitivity), 0.05f, 1f);
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolume, defaultVolume));
        InvertY = PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
        QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, defaultQuality), 0, 2);
        ShowMinimap = PlayerPrefs.GetInt(KeyMinimap, 1) == 1;
    }

    /// <summary>يحفظ الإعدادات الحالية في PlayerPrefs.</summary>
    public void SaveSettings()
    {
        PlayerPrefs.SetFloat(KeySensitivity, Sensitivity);
        PlayerPrefs.SetFloat(KeyVolume, Volume);
        PlayerPrefs.SetInt(KeyInvertY, InvertY ? 1 : 0);
        PlayerPrefs.SetInt(KeyQuality, QualityLevel);
        PlayerPrefs.SetInt(KeyMinimap, ShowMinimap ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>يطبّق الإعدادات على الأنظمة: الجودة والصوت والحساسية.</summary>
    public void ApplySettings()
    {
        // جودة الرسوميات: مستويات Unity الافتراضية (0..5) — نربط 0/1/2 بها.
        int unityQuality = QualityLevel == 0 ? 0 : (QualityLevel == 1 ? 2 : 5);
        QualitySettings.SetQualityLevel(unityQuality, true);
        if (AudioManager.Instance != null) AudioManager.Instance.SetVolume(Volume);
        MobileInput input = MobileInput.Instance;
        if (input == null) input = FindObjectOfType<MobileInput>();
        if (input != null) input.lookSensitivity = Sensitivity;
        if (Minimap.Instance != null) Minimap.Instance.SetVisible(ShowMinimap);
    }

    /// <summary>يضبط الحساسية ويحفظها ويطبّقها فوراً.</summary>
    public void SetSensitivity(float value)
    {
        Sensitivity = Mathf.Clamp(value, 0.05f, 1f);
        MobileInput input = MobileInput.Instance;
        if (input != null) input.lookSensitivity = Sensitivity;
        SaveSettings();
    }

    /// <summary>يضبط مستوى الصوت ويحفظه ويطبّقه فوراً.</summary>
    public void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        if (AudioManager.Instance != null) AudioManager.Instance.SetVolume(Volume);
        SaveSettings();
    }

    /// <summary>يبدّل عكس المحور العمودي ويحفظه.</summary>
    public void SetInvertY(bool invert)
    {
        InvertY = invert;
        SaveSettings();
    }

    /// <summary>يضبط مستوى جودة الرسوميات ويطبّقه فوراً.</summary>
    public void SetQuality(int level)
    {
        QualityLevel = Mathf.Clamp(level, 0, 2);
        ApplySettings();
        SaveSettings();
    }

    /// <summary>يبدّل إظهار الخريطة المصغرة.</summary>
    public void SetShowMinimap(bool show)
    {
        ShowMinimap = show;
        if (Minimap.Instance != null) Minimap.Instance.SetVisible(show);
        SaveSettings();
    }

    /// <summary>يعيد كل الإعدادات إلى القيم الافتراضية.</summary>
    public void ResetToDefaults()
    {
        Sensitivity = defaultSensitivity;
        Volume = defaultVolume;
        InvertY = false;
        QualityLevel = defaultQuality;
        ShowMinimap = true;
        ApplySettings();
        SaveSettings();
    }
}
