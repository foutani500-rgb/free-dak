using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// واجهة اللعبة (Canvas واحد، واجهة Unity المدمجة + Text عادي، بلا TextMeshPro):
/// - شريط صحة ودرع، نص الذخيرة واسم السلاح، نقطة تصويب (Crosshair)، علامة إصابة.
/// - رسائل/سجل قتل بسيط، شاشة فوز وشاشة خسارة مع زر إعادة لعب.
/// - يربط أزرار اللمس بـ MobileInput بالكود، ويضبط حجم/شفافية الأزرار،
///   ويعطي تغذية راجعة بصرية عند الضغط (تصغير + تغيير لون مؤقت).
/// مناطق اللمس لا تتداخل مع منطقة السحب للكاميرا: الأزرار فوق لوحة النظر،
/// و MobileInput يتجاهل اللمسات فوق عناصر الواجهة.
/// </summary>
public class UIManager : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من مدير الواجهة.</summary>
    public static UIManager Instance { get; private set; }

    [Header("أشرطة الصحة والدرع")]
    [Tooltip("صورة شريط الصحة (Image من نوع Filled).")]
    public Image healthBar;
    [Tooltip("صورة شريط الدرع (Image من نوع Filled).")]
    public Image armorBar;
    [Tooltip("نص الصحة (اختياري).")]
    public Text healthText;

    [Header("السلاح")]
    [Tooltip("نص الذخيرة (مثال: 30 / 30).")]
    public Text ammoText;
    [Tooltip("نص اسم السلاح.")]
    public Text weaponNameText;
    [Tooltip("نقطة التصويب في منتصف الشاشة.")]
    public GameObject crosshair;
    [Tooltip("علامة الإصابة (تظهر لحظة عند إصابة هدف).")]
    public GameObject hitMarker;

    [Header("الرسائل")]
    [Tooltip("نص رسالة/سجل قتل.")]
    public Text messageText;
    [Tooltip("نص عدد البوتات المتبقية.")]
    public Text botsLeftText;

    [Header("شاشتا الفوز والخسارة")]
    [Tooltip("لوحة شاشة الفوز.")]
    public GameObject victoryPanel;
    [Tooltip("نص نتيجة الفوز (القتلى والوقت).")]
    public Text victoryText;
    [Tooltip("لوحة شاشة الخسارة.")]
    public GameObject defeatPanel;
    [Tooltip("نص نتيجة الخسارة (القتلى والوقت).")]
    public Text defeatText;
    [Tooltip("زر إعادة اللعب في شاشة الفوز.")]
    public Button victoryRestartButton;
    [Tooltip("زر إعادة اللعب في شاشة الخسارة.")]
    public Button defeatRestartButton;

    [Header("العلاج والقنابل والنقاط")]
    [Tooltip("صورة شريط تقدم العلاج (Filled).")]
    public Image healingBar;
    [Tooltip("نص عدد القنابل.")]
    public Text grenadeText;
    [Tooltip("نص النقاط.")]
    public Text scoreText;
    [Tooltip("نص مؤقت المباراة.")]
    public Text timerText;

    [Header("القائمة الرئيسية والإيقاف والإعدادات")]
    [Tooltip("لوحة القائمة الرئيسية (تُبنى بالكود إن لم توجد).")]
    public GameObject mainMenuPanel;
    [Tooltip("لوحة الإيقاف المؤقت (تُبنى بالكود إن لم توجد).")]
    public GameObject pausePanel;
    [Tooltip("لوحة الإعدادات (تُبنى بالكود إن لم توجد).")]
    public GameObject settingsPanel;
    [Tooltip("منزلق حساسية الكاميرا في الإعدادات.")]
    public Slider sensitivitySlider;
    [Tooltip("منزلق مستوى الصوت في الإعدادات.")]
    public Slider volumeSlider;
    [Tooltip("مفتاح عكس المحور العمودي في الإعدادات.")]
    public Toggle invertYToggle;
    [Tooltip("قائمة جودة الرسوميات في الإعدادات.")]
    public Dropdown qualityDropdown;
    [Tooltip("مفتاح إظهار الخريطة المصغرة في الإعدادات.")]
    public Toggle minimapToggle;

    [Header("أزرار التحكم — الحجم والشفافية")]
    [Tooltip("حجم الأزرار (مقياس موحد). 1 = الحجم الافتراضي في المشهد (كبير وسهل اللمس).")]
    public float buttonScale = 1f;
    [Tooltip("شفافية الأزرار 0..1 (1 = معتمة تماماً).")]
    [Range(0.3f, 1f)] public float buttonAlpha = 0.85f;
    [Tooltip("لون الزر عند الضغط (تغذية راجعة بصرية).")]
    public Color pressedColor = new Color(1f, 0.8f, 0.2f, 1f);
    [Tooltip("أزرار التحكم (تُسند تلقائياً بالاسم إن بقيت فارغة).")]
    public Button[] controlButtons;

    private Health playerHealth;
    private WeaponSystem weaponSystem;
    private float hitMarkerUntil;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        EnsureEventSystem();
        FindReferences();
        EnsureExtraUI();
        ApplyButtonStyle();
        WireButtons();
        WireExtraButtons();
        // أشرطة الصحة/الدرع من نوع Filled حتى يعمل fillAmount.
        if (healthBar != null) { healthBar.type = Image.Type.Filled; healthBar.fillMethod = Image.FillMethod.Horizontal; }
        if (armorBar != null) { armorBar.type = Image.Type.Filled; armorBar.fillMethod = Image.FillMethod.Horizontal; }
        if (healingBar != null) { healingBar.type = Image.Type.Filled; healingBar.fillMethod = Image.FillMethod.Horizontal; healingBar.fillAmount = 0f; }
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (hitMarker != null) hitMarker.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void Update()
    {
        // لا عمل ثقيل كل إطار: فقط إخفاء علامة الإصابة عند انتهاء وقتها وتحديث الذخيرة.
        if (hitMarker != null && hitMarker.activeSelf && Time.time > hitMarkerUntil)
            hitMarker.SetActive(false);
        UpdateAmmo();
        UpdateScoreAndTimer();
    }

    /// <summary>يحدّث نص النقاط ومؤقت المباراة (رخيص: نصان فقط).</summary>
    private void UpdateScoreAndTimer()
    {
        if (GameManager.Instance == null) return;
        if (scoreText != null) scoreText.text = "النقاط: " + GameManager.Instance.Score;
        if (timerText != null) timerText.text = FormatTime(GameManager.Instance.PlayTime);
    }

    /// <summary>يحدّث عدد القنابل في الواجهة.</summary>
    public void UpdateGrenadeCount(int count, int max)
    {
        if (grenadeText != null) grenadeText.text = "القنابل: " + count + " / " + max;
    }

    /// <summary>يحدّث شريط تقدم العلاج (0 = مخفي).</summary>
    public void UpdateHealingProgress(float progress, bool healing)
    {
        if (healingBar != null)
        {
            healingBar.fillAmount = Mathf.Clamp01(progress);
            healingBar.gameObject.SetActive(healing);
        }
    }

    /// <summary>يعرض القائمة الرئيسية (بداية اللعبة).</summary>
    public void ShowMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (crosshair != null) crosshair.SetActive(false);
    }

    /// <summary>يخفي القائمة الرئيسية عند بدء اللعب.</summary>
    public void HideMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (crosshair != null) crosshair.SetActive(true);
    }

    /// <summary>يعرض لوحة الإيقاف المؤقت.</summary>
    public void OpenPausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    /// <summary>يخفي لوحة الإيقاف المؤقت.</summary>
    public void ClosePausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>يعرض لوحة الإعدادات (فوق الإيقاف أو القائمة).</summary>
    public void OpenSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
        SyncSettingsUI();
    }

    /// <summary>يخفي لوحة الإعدادات.</summary>
    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    /// <summary>يزامن عناصر الإعدادات مع القيم المحفوظة.</summary>
    private void SyncSettingsUI()
    {
        if (SettingsManager.Instance == null) return;
        if (sensitivitySlider != null) sensitivitySlider.value = SettingsManager.Instance.Sensitivity;
        if (volumeSlider != null) volumeSlider.value = SettingsManager.Instance.Volume;
        if (invertYToggle != null) invertYToggle.isOn = SettingsManager.Instance.InvertY;
        if (qualityDropdown != null) qualityDropdown.value = SettingsManager.Instance.QualityLevel;
        if (minimapToggle != null) minimapToggle.isOn = SettingsManager.Instance.ShowMinimap;
    }

    /// <summary>يجد مراجع الصحة والسلاح والواجهة بالاسم إن لم تُسند في المشهد.</summary>
    private void FindReferences()
    {
        if (playerHealth == null)
        {
            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null) playerHealth = pc.GetComponent<Health>();
        }
        if (weaponSystem == null)
        {
            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null) weaponSystem = pc.GetComponent<WeaponSystem>();
        }
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged.AddListener(UpdateBars);
            UpdateBars();
        }
        if (healthBar == null) healthBar = FindImage("HealthBarFill");
        if (armorBar == null) armorBar = FindImage("ArmorBarFill");
        if (ammoText == null) ammoText = FindText("AmmoText");
        if (weaponNameText == null) weaponNameText = FindText("WeaponNameText");
        if (messageText == null) messageText = FindText("MessageText");
        if (botsLeftText == null) botsLeftText = FindText("BotsLeftText");
        if (crosshair == null) crosshair = GameObject.Find("Crosshair");
        if (hitMarker == null) hitMarker = GameObject.Find("HitMarker");
        if (victoryPanel == null) victoryPanel = GameObject.Find("VictoryPanel");
        if (defeatPanel == null) defeatPanel = GameObject.Find("DefeatPanel");
        if (victoryText == null) victoryText = FindText("VictoryText");
        if (defeatText == null) defeatText = FindText("DefeatText");
        if (victoryRestartButton == null) victoryRestartButton = FindButton("RestartButtonVictory");
        if (defeatRestartButton == null) defeatRestartButton = FindButton("RestartButtonDefeat");
        if (controlButtons == null || controlButtons.Length == 0)
        {
            controlButtons = new Button[]
            {
                FindButton("FireButton"), FindButton("JumpButton"), FindButton("CrouchButton"),
                FindButton("ReloadButton"), FindButton("SwitchButton")
            };
        }
    }

    /// <summary>يضمن وجود EventSystem + StandaloneInputModule لعمل أزرار اللمس (يُنشأ بالكود إن لم يكن في المشهد).</summary>
    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private Image FindImage(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.GetComponent<Image>() : null;
    }

    private Text FindText(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.GetComponent<Text>() : null;
    }

    private Button FindButton(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go == null) return null;
        // إن لم يكن الزر موجوداً في المشهد (لتجنب معرّف مزيف في YAML) أضفه بالكود.
        Button b = go.GetComponent<Button>();
        if (b == null) b = go.AddComponent<Button>();
        if (go.GetComponent<Image>() == null) go.AddComponent<Image>();
        return b;
    }

    /// <summary>يطبّق حجم وشفافية الأزرار (عدّل buttonScale/buttonAlpha من المفتش بسهولة).</summary>
    public void ApplyButtonStyle()
    {
        if (controlButtons == null) return;
        foreach (Button b in controlButtons)
        {
            if (b == null) continue;
            b.transform.localScale = Vector3.one * buttonScale;
            Image img = b.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = buttonAlpha;
                img.color = c;
            }
        }
    }

    /// <summary>يربط الأزرار بـ MobileInput بالكود (لا حاجة لربط يدوي في المشهد).</summary>
    private void WireButtons()
    {
        MobileInput input = MobileInput.Instance;
        if (input == null) input = FindObjectOfType<MobileInput>();
        if (input == null) return;
        Button fire = FindButton("FireButton");
        if (fire != null) AddHoldButton(fire, (down) => input.SetFiring(down));
        AddClickButton(FindButton("JumpButton"), input.PressJump);
        AddClickButton(FindButton("CrouchButton"), input.PressCrouch);
        AddClickButton(FindButton("ReloadButton"), input.PressReload);
        AddClickButton(FindButton("SwitchButton"), input.PressSwitch);
        if (victoryRestartButton != null) victoryRestartButton.onClick.AddListener(RestartClicked);
        if (defeatRestartButton != null) defeatRestartButton.onClick.AddListener(RestartClicked);
    }

    /// <summary>زر نقرة واحدة: عند الضغط يستدعي الفعل + تغذية راجعة بصرية.</summary>
    private void AddClickButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null) return;
        button.onClick.AddListener(action);
        AddPressFeedback(button);
    }

    /// <summary>زر مستمر (إطلاق نار): ضغط = تشغيل، رفع = إيقاف، + تغذية راجعة بصرية.</summary>
    private void AddHoldButton(Button button, System.Action<bool> action)
    {
        if (button == null || action == null) return;
        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerDown, () => { action(true); PressFeedback(button, true); });
        AddTrigger(trigger, EventTriggerType.PointerUp, () => { action(false); PressFeedback(button, false); });
        AddTrigger(trigger, EventTriggerType.PointerExit, () => { action(false); PressFeedback(button, false); });
    }

    private void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = type;
        entry.callback.AddListener((data) => action());
        trigger.triggers.Add(entry);
    }

    /// <summary>تغذية راجعة بصرية لزر النقرة: تصغير مؤقت وتغيير لون.</summary>
    private void AddPressFeedback(Button button)
    {
        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerDown, () => PressFeedback(button, true));
        AddTrigger(trigger, EventTriggerType.PointerUp, () => PressFeedback(button, false));
    }

    /// <summary>يغيّر حجم/لون الزر مؤقتاً عند الضغط ويعيده عند الرفع.</summary>
    private void PressFeedback(Button button, bool pressed)
    {
        if (button == null) return;
        button.transform.localScale = Vector3.one * buttonScale * (pressed ? 0.88f : 1f);
        Image img = button.GetComponent<Image>();
        if (img != null && pressed) img.color = pressedColor;
        else if (img != null) { Color c = img.color; c.a = buttonAlpha; img.color = c; }
    }

    /// <summary>يحدّث شريطي الصحة والدرع.</summary>
    private void UpdateBars()
    {
        if (playerHealth == null) return;
        if (healthBar != null) healthBar.fillAmount = Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.maxHealth);
        if (armorBar != null) armorBar.fillAmount = Mathf.Clamp01(playerHealth.CurrentArmor / playerHealth.maxArmor);
        if (healthText != null) healthText.text = Mathf.CeilToInt(playerHealth.CurrentHealth) + " / " + Mathf.CeilToInt(playerHealth.maxHealth);
    }

    /// <summary>يحدّث نص الذخيرة واسم السلاح (يُستدعى كل إطار — رخيص: نصان فقط).</summary>
    private void UpdateAmmo()
    {
        if (weaponSystem == null || weaponSystem.CurrentWeapon == null) return;
        if (ammoText != null)
            ammoText.text = weaponSystem.IsReloading ? "جارٍ التعبئة..." : (weaponSystem.CurrentAmmo + " / " + weaponSystem.CurrentWeapon.magazineSize);
        if (weaponNameText != null) weaponNameText.text = weaponSystem.CurrentWeapon.weaponName;
        if (botsLeftText != null && GameManager.Instance != null)
            botsLeftText.text = "البوتات المتبقية: " + GameManager.Instance.AliveBotsCount + " / " + GameManager.Instance.TotalBots;
    }

    /// <summary>يعرض علامة الإصابة لحظة قصيرة.</summary>
    public void ShowHitMarker()
    {
        if (hitMarker == null) return;
        hitMarker.SetActive(true);
        hitMarkerUntil = Time.time + 0.15f;
    }

    /// <summary>يعرض رسالة قصيرة (مثال: قتلت صقر!).</summary>
    public void ShowMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }

    /// <summary>يعرض شاشة الفوز مع عدد القتلى والوقت.</summary>
    public void ShowVictory(int kills, float playTime)
    {
        ShowVictory(kills, playTime, "");
    }

    /// <summary>يعرض شاشة الفوز مع عدد القتلى والوقت وإحصائيات المباراة.</summary>
    public void ShowVictory(int kills, float playTime, string stats)
    {
        if (victoryPanel != null) victoryPanel.SetActive(true);
        if (victoryText != null)
            victoryText.text = "فزت! قتلت البوتات الخمسة.\nالقتلى: " + kills + "\nالوقت: " + FormatTime(playTime) +
                               (string.IsNullOrEmpty(stats) ? "" : "\n" + stats);
        if (crosshair != null) crosshair.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>يعرض شاشة الخسارة مع عدد القتلى والوقت.</summary>
    public void ShowDefeat(int kills, float playTime)
    {
        ShowDefeat(kills, playTime, "");
    }

    /// <summary>يعرض شاشة الخسارة مع عدد القتلى والوقت وإحصائيات المباراة.</summary>
    public void ShowDefeat(int kills, float playTime, string stats)
    {
        if (defeatPanel != null) defeatPanel.SetActive(true);
        if (defeatText != null)
            defeatText.text = "خسرت! قُتلت في المعركة.\nالقتلى: " + kills + "\nالوقت: " + FormatTime(playTime) +
                              (string.IsNullOrEmpty(stats) ? "" : "\n" + stats);
        if (crosshair != null) crosshair.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>يبني لوحات القائمة الرئيسية والإيقاف والإعدادات بالكود إن لم تكن في المشهد.</summary>
    private void EnsureExtraUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        if (mainMenuPanel == null) mainMenuPanel = BuildSimplePanel(canvas.transform, "MainMenuPanel", "Survivors Royale\nمعركة الناجين\nاقتل البوتات الخمسة لتفوز!");
        if (pausePanel == null) pausePanel = BuildSimplePanel(canvas.transform, "PausePanel", "متوقف مؤقتاً");
        if (settingsPanel == null) settingsPanel = BuildSimplePanel(canvas.transform, "SettingsPanel", "الإعدادات");
        if (healingBar == null)
        {
            GameObject barGo = new GameObject("HealingBar");
            barGo.transform.SetParent(canvas.transform, false);
            RectTransform rt = barGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.15f);
            rt.anchorMax = new Vector2(0.5f, 0.15f);
            rt.sizeDelta = new Vector2(220f, 14f);
            healingBar = barGo.AddComponent<Image>();
            healingBar.color = Color.green;
            healingBar.gameObject.SetActive(false);
        }
        if (grenadeText == null) grenadeText = BuildLabel(canvas.transform, "GrenadeText", new Vector2(0.85f, 0.9f), "القنابل: 2 / 3");
        if (scoreText == null) scoreText = BuildLabel(canvas.transform, "ScoreText", new Vector2(0.5f, 0.95f), "النقاط: 0");
        if (timerText == null) timerText = BuildLabel(canvas.transform, "TimerText", new Vector2(0.5f, 0.9f), "0:00");
        BuildControlButtons(canvas.transform);
    }

    /// <summary>يبني لوحة بسيطة بنص عنوان في المنتصف (للقائمة/الإيقاف/الإعدادات).</summary>
    private GameObject BuildSimplePanel(Transform parent, string name, string title)
    {
        GameObject panelGo = new GameObject(name);
        panelGo.transform.SetParent(parent, false);
        RectTransform rt = panelGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image bg = panelGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.75f);
        GameObject titleGo = new GameObject(name + "Title");
        titleGo.transform.SetParent(panelGo.transform, false);
        RectTransform trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.7f);
        trt.anchorMax = new Vector2(0.5f, 0.7f);
        trt.sizeDelta = new Vector2(600f, 120f);
        Text titleText = titleGo.AddComponent<Text>();
        titleText.text = title;
        titleText.fontSize = 36;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return panelGo;
    }

    /// <summary>يبني نصاً صغيراً في موضع نسبي من الشاشة.</summary>
    private Text BuildLabel(Transform parent, string name, Vector2 anchor, string initialText)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(220f, 30f);
        Text text = go.AddComponent<Text>();
        text.text = initialText;
        text.fontSize = 20;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return text;
    }

    /// <summary>يبني أزرار التصويب والقنبلة والعلاج والإيقاف بالكود إن لم تكن في المشهد.</summary>
    private void BuildControlButtons(Transform parent)
    {
        BuildButton(parent, "AimButton", "تصويب", new Vector2(0.78f, 0.35f), null);
        BuildButton(parent, "GrenadeButton", "قنبلة", new Vector2(0.88f, 0.55f), null);
        BuildButton(parent, "HealButton", "علاج", new Vector2(0.88f, 0.4f), null);
        BuildButton(parent, "PauseButton", "||", new Vector2(0.95f, 0.95f), null);
        BuildButton(parent, "PlayButton", "العب", new Vector2(0.5f, 0.4f), mainMenuPanel != null ? mainMenuPanel.transform : parent);
    }

    /// <summary>يبني زراً واحداً بنص في موضع نسبي (يُربط لاحقاً في WireExtraButtons).</summary>
    private Button BuildButton(Transform parent, string name, string label, Vector2 anchor, Transform overrideParent)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null)
        {
            Button b = existing.GetComponent<Button>();
            if (b == null) b = existing.AddComponent<Button>();
            return b;
        }
        GameObject go = new GameObject(name);
        go.transform.SetParent(overrideParent != null ? overrideParent : parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(110f, 60f);
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.25f, 0.85f);
        Button button = go.AddComponent<Button>();
        GameObject labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        RectTransform lrt = labelGo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        Text text = labelGo.AddComponent<Text>();
        text.text = label;
        text.fontSize = 22;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return button;
    }

    /// <summary>يربط الأزرار الجديدة: تصويب (مستمر)، قنبلة، علاج، إيقاف، لعب، إعدادات.</summary>
    private void WireExtraButtons()
    {
        MobileInput input = MobileInput.Instance;
        if (input == null) input = FindObjectOfType<MobileInput>();
        if (input == null) return;
        Button aim = FindButton("AimButton");
        if (aim != null) AddHoldButton(aim, (down) => input.SetAiming(down));
        AddClickButton(FindButton("GrenadeButton"), input.PressGrenade);
        AddClickButton(FindButton("HealButton"), input.PressHeal);
        AddClickButton(FindButton("PauseButton"), input.PressPause);
        Button play = FindButton("PlayButton");
        if (play != null) play.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.StartMatch(); });
        // أزرار الإيقاف/الإعدادات داخل اللوحات (تُبنى بالكود، فتُربط بالاسم إن وُجدت).
        Button resume = FindButton("ResumeButton");
        if (resume != null) resume.onClick.AddListener(() => { if (PauseMenu.Instance != null) PauseMenu.Instance.Resume(); });
        Button restart = FindButton("RestartButtonPause");
        if (restart != null) restart.onClick.AddListener(() => { if (PauseMenu.Instance != null) PauseMenu.Instance.RestartMatch(); });
        Button settings = FindButton("SettingsButton");
        if (settings != null) settings.onClick.AddListener(() => OpenSettingsPanel());
        // منزلقات الإعدادات ومفاتيحها.
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener((v) => { if (SettingsManager.Instance != null) SettingsManager.Instance.SetSensitivity(v); });
        if (volumeSlider != null) volumeSlider.onValueChanged.AddListener((v) => { if (SettingsManager.Instance != null) SettingsManager.Instance.SetVolume(v); });
        if (invertYToggle != null) invertYToggle.onValueChanged.AddListener((v) => { if (SettingsManager.Instance != null) SettingsManager.Instance.SetInvertY(v); });
        if (qualityDropdown != null) qualityDropdown.onValueChanged.AddListener((v) => { if (SettingsManager.Instance != null) SettingsManager.Instance.SetQuality(v); });
        if (minimapToggle != null) minimapToggle.onValueChanged.AddListener((v) => { if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowMinimap(v); });
    }

    /// <summary>زر إعادة اللعب: يعيد تحميل المشهد.</summary>
    private void RestartClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>يحوّل الثواني إلى صيغة دقائق:ثوانٍ.</summary>
    private string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return m + ":" + s.ToString("D2");
    }
}
